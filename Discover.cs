using System;
using System.IO;
using System.Drawing;
using System.Diagnostics;
using Microsoft.Win32;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Collections.Generic;
partial class Dock{
 [StructLayout(LayoutKind.Sequential)]struct DevInfo{public int size;public Guid guid;public uint id;public IntPtr reserved;}
 [DllImport("setupapi.dll",CharSet=CharSet.Unicode)]static extern IntPtr SetupDiGetClassDevs(IntPtr guid,string enumerator,IntPtr owner,uint flags);
 [DllImport("setupapi.dll")]static extern bool SetupDiEnumDeviceInfo(IntPtr set,uint index,ref DevInfo info);
 [DllImport("setupapi.dll",CharSet=CharSet.Unicode)]static extern bool SetupDiGetDeviceRegistryProperty(IntPtr set,ref DevInfo info,uint property,out uint kind,byte[] data,uint size,out uint required);
 [DllImport("setupapi.dll")]static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);
 static string Prop(IntPtr set,ref DevInfo info,uint key){
 uint type,n;byte[] buf=new byte[4096];
 if(!SetupDiGetDeviceRegistryProperty(set,ref info,key,out type,buf,(uint)buf.Length,out n)||n>buf.Length||type!=1)return "";
 return System.Text.Encoding.Unicode.GetString(buf,0,(int)n).TrimEnd('\0').Trim();
 }
 static void Hardware(Dictionary<string,Found> dict){
 var set=SetupDiGetClassDevs(IntPtr.Zero,null,IntPtr.Zero,6);if(set==new IntPtr(-1))return;
 try{
 var info=new DevInfo{size=Marshal.SizeOf(typeof(DevInfo))};
 for(uint i=0;SetupDiEnumDeviceInfo(set,i,ref info);i++){
 string type=Prop(set,ref info,7).ToLowerInvariant();
 if(Array.IndexOf(new[]{"hidclass","keyboard","mouse","audioendpoint","media","monitor","camera","image","bluetooth","printer","printqueue","usb","usbdevice","xnacomposite","xboxperipheral","sensor","ports","smartcardreader","biometric","wpd"},type)<0)continue;
 string name=Prop(set,ref info,12);if(name=="")name=Prop(set,ref info,0);
 if(name!="")dict["dev:"+name]=new Found{title=name,path=""};
 }
 }finally{SetupDiDestroyDeviceInfoList(set);}
 }
 class Found{
 public string title,path;
 public override string ToString(){return title+"    ·    "+(path==""?"Dispositivo conectado":Path.GetFileName(path));}
 }
 static List<Found> Discover(){
 var dict=new Dictionary<string,Found>(StringComparer.OrdinalIgnoreCase);
 Action<string,string> add=delegate(string name,string file){
 if(String.IsNullOrWhiteSpace(name)||String.IsNullOrEmpty(file))return;
 int end=file.IndexOf(".exe",StringComparison.OrdinalIgnoreCase);if(end<0)return;
 file=Environment.ExpandEnvironmentVariables(file.Substring(0,end+4).Trim().Trim('"'));
 if(!Valid(file)||!File.Exists(file)||dict.ContainsKey(file))return;
 string low=Path.GetFileName(file).ToLowerInvariant();
 if(low.Contains("unins")||low.Contains("setup")||low.Contains("updater")||low.Contains("crashpad")||low.StartsWith("welhub")||file.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.Windows)+"\\",StringComparison.OrdinalIgnoreCase))return;
 dict[file]=new Found{title=name,path=file};
 };
 int ownId;using(var thisProc=Process.GetCurrentProcess())ownId=thisProc.Id;foreach(var proc in Process.GetProcesses())using(proc)try{if(proc.MainWindowHandle!=IntPtr.Zero&&proc.Id!=ownId)add(proc.ProcessName,proc.MainModule.FileName);}catch{}
 foreach(var root in new[]{Registry.CurrentUser,Registry.LocalMachine})
 foreach(string parent in new[]{@"Software\Microsoft\Windows\CurrentVersion\Uninstall",@"Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"})try{
 using(var k=root.OpenSubKey(parent)){if(k==null)continue;
 foreach(string sub in k.GetSubKeyNames())try{using(var app=k.OpenSubKey(sub))add(app.GetValue("DisplayName") as string,app.GetValue("DisplayIcon") as string);}catch{}}
 }catch{}
 foreach(string path in new[]{@"%ProgramFiles%\LGHUB\lghub.exe",@"%ProgramFiles%\SteelSeries\GG\SteelSeriesGG.exe"})
 add(Path.GetFileNameWithoutExtension(path),path);
 try{Hardware(dict);}catch{} var result=new List<Found>(dict.Values);result.Sort((a,b)=>String.Compare(a.title,b.title,true));return result;
 }
 void Detect(){
 try{
 using(var dlg=new Form{Text="Adicionar dispositivo",StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(686,493),BackColor=panel,ForeColor=Color.White,Font=Font,MaximizeBox=false,FormBorderStyle=FormBorderStyle.FixedDialog}){
 var info=new Label{Bounds=new Rectangle(20,12,640,49),Text="Procurando aplicativos e dispositivos conectados…"};
 var filter=new TextBox{Bounds=new Rectangle(20,68,390,32)};
 var type=new ComboBox{Bounds=new Rectangle(423,68,242,32),DropDownStyle=ComboBoxStyle.DropDownList};
 type.Items.AddRange(new[]{"Programas encontrados","Periféricos conectados"});type.SelectedIndex=1;
 var list=new ListBox{Bounds=new Rectangle(20,107,645,254),BackColor=bg,ForeColor=Color.White,HorizontalScrollbar=true,IntegralHeight=false};
 var detail=new Label{Bounds=new Rectangle(20,370,645,56),ForeColor=dim};
 var ok=new Button{Text="Continuar",Bounds=new Rectangle(493,434,172,40),BackColor=gold,ForeColor=bg,FlatStyle=FlatStyle.Flat,Enabled=false,DialogResult=DialogResult.OK};
 var manual=new Button{Text="Cadastro manual",Bounds=new Rectangle(20,434,172,40),FlatStyle=FlatStyle.Flat,DialogResult=DialogResult.Retry};
 dlg.Controls.AddRange(new Control[]{info,filter,type,list,detail,ok,manual});
 var rows=new List<Found>();
 Action refresh=delegate{list.BeginUpdate();list.Items.Clear();foreach(var row in rows)if((row.path==""||Guess(row.title+" "+row.path)==0)&&(row.path=="")==(type.SelectedIndex==1)&&row.ToString().IndexOf(filter.Text,StringComparison.OrdinalIgnoreCase)>=0)list.Items.Add(row);
 list.EndUpdate();info.Text=type.SelectedIndex==0?"Selecione um programa instalado ou aberto. Confira o caminho antes de salvar.":"Selecione um periférico e indique o .exe do fabricante na próxima etapa.";
 detail.Text=list.Items.Count+" resultados";ok.Enabled=false;};
 filter.TextChanged+=delegate{refresh();};type.SelectedIndexChanged+=delegate{refresh();};
 list.SelectedIndexChanged+=delegate{var item=list.SelectedItem as Found;ok.Enabled=item!=null;if(item!=null){detail.Text=item.path==""?item.title:item.path;ok.Text=item.path==""?"Associar programa":"Continuar";}};
 dlg.Shown+=async delegate{try{var found=await System.Threading.Tasks.Task.Run(()=>Discover());if(!dlg.IsDisposed&&dlg.Visible){rows=found;refresh();}}catch(Exception err){if(!dlg.IsDisposed)info.Text=err.Message;}};
 var answer=dlg.ShowDialog(this);if(answer==DialogResult.Retry){Edit(-1);return;}
 var hit=list.SelectedItem as Found;if(answer!=DialogResult.OK||hit==null)return;
 if(hit.path!="")for(int i=0;i<slots.Length;i++)if(String.Equals(slots[i].path,hit.path,StringComparison.OrdinalIgnoreCase)){if(i<3)Go(i+1);else Edit(i);return;}
 Edit(-1,hit.title.Substring(0,Math.Min(36,hit.title.Length)),hit.path,hit.path==""?0:Guess(hit.title+" "+hit.path));
 }}catch(Exception ex){MessageBox.Show(this,ex.Message,"WelHub");}
 }
}




