using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

class BtPower {
 public string Id,Name;
 public int Level;
 public override string ToString(){return Name+"   ·   "+Level+"%";}
 [StructLayout(LayoutKind.Sequential)]struct Info {public int size;public Guid kind;public int instance;public IntPtr reserved;}
 [StructLayout(LayoutKind.Sequential)]struct Key {public Guid guid;public int pid;}
 [DllImport("setupapi.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern IntPtr SetupDiGetClassDevs(IntPtr g,string e,IntPtr w,int flags);
 [DllImport("setupapi.dll")]static extern bool SetupDiEnumDeviceInfo(IntPtr h,int i,ref Info d);
 [DllImport("setupapi.dll")]static extern bool SetupDiDestroyDeviceInfoList(IntPtr h);
 [DllImport("setupapi.dll",CharSet=CharSet.Unicode)]static extern bool SetupDiGetDevicePropertyW(IntPtr h,ref Info d,ref Key k,out int type,[Out]byte[] b,int len,out int need,int flags);
 static byte[] Prop(IntPtr h,Info d,string guid,int id,int want){
 var key=new Key{guid=new Guid(guid),pid=id};int t,n;var bytes=new byte[want==18?1024:16];
 if(!SetupDiGetDevicePropertyW(h,ref d,ref key,out t,bytes,bytes.Length,out n,0)||t!=want||n<=0)return null;
 Array.Resize(ref bytes,n);return bytes;
 }
 public static List<BtPower> Scan(){
 var list=new List<BtPower>();var h=SetupDiGetClassDevs(IntPtr.Zero,null,IntPtr.Zero,6);
 if(h==new IntPtr(-1))throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
 try{
 var d=new Info{size=Marshal.SizeOf(typeof(Info))};
 for(int i=0;SetupDiEnumDeviceInfo(h,i,ref d);i++){
 var b=Prop(h,d,"104ea319-6ee2-4701-bd47-8ddbf425bbe5",2,3);
 if(b==null||b[0]>100)continue;
 var connected=Prop(h,d,"78c34fc8-104a-4aca-9ea4-524d52996e57",55,17);
 if(connected!=null&&connected[0]==0)continue;
 var container=Prop(h,d,"8c7ed206-3f8a-4827-b3ab-ae9e1faefc6c",2,13);
 if(container==null||container.Length!=16)continue;
 string id=new Guid(container).ToString("N");
 if(id==Guid.Empty.ToString("N")||list.Exists(x=>x.Id==id))continue;
 const string names="a45c254e-df1c-4efd-8020-67d146a850e0";
 var name=Prop(h,d,names,14,18)??Prop(h,d,names,2,18);
 string label=name==null?"Bluetooth":System.Text.Encoding.Unicode.GetString(name).TrimEnd('\0').Replace("\r"," ").Replace("\n"," ");
 list.Add(new BtPower{Id=id,Name=label+" · "+id.Substring(28),Level=b[0]});
 }
 }finally{SetupDiDestroyDeviceInfoList(h);}
 return list;
 }
}
partial class Dock{
 bool btEnabled=Flag("BtPower",true),btBusy;
 DateTime btNext;
 List<BtPower> btList=new List<BtPower>();
 string btMessage="";
 ToolStripMenuItem btMenu;
 Dictionary<Slot,DateTime> btTimes=new Dictionary<Slot,DateTime>();
 string BtKey(int i){return "BtSlot_"+(i<3?i.ToString():slots[i].path.ToLowerInvariant());}
 void ClearBt(){
 foreach(var row in btTimes){DateTime at;if(updated.TryGetValue(row.Key,out at)&&at==row.Value){charge.Remove(row.Key);updated.Remove(row.Key);}}
 btTimes.Clear();
 }
 bool PreferNova(Slot slot){
 int i=PadIndex();
 return readPad&&i>=3&&slots[i]==slot&&latestPad!=null&&latestPad.Fresh&&latestPad.Source!="Windows"&&(slot.name+" "+slot.path).IndexOf("gamesir",StringComparison.OrdinalIgnoreCase)>=0;
 }
 void ApplyBt(){
 ClearBt();if(!btEnabled)return;
 for(int i=0;i<slots.Length;i++){
 var slot=slots[i];if(!slot.listed||slot.category!=0)continue;
 string key=Read(BtKey(i),"");var device=btList.Find(x=>x.Id==key);
 if(device==null||PreferNova(slot))continue;
 DateTime t;
 t=DateTime.UtcNow;updated[slot]=t;charge[slot]=device.Level;btTimes[slot]=t;
 }
 }
 void ScanBt(bool force=false){
 if(!btEnabled||btBusy||(!force&&DateTime.UtcNow<btNext))return;
 btBusy=true;btNext=DateTime.UtcNow.AddSeconds(25);
 System.Threading.ThreadPool.QueueUserWorkItem(delegate{
 var result=new List<BtPower>();string error="";
 try{result=BtPower.Scan();}catch(Exception){error="Falha ao consultar o Windows.";}
 try{BeginInvoke(new Action(delegate{
 btBusy=false;if(exiting||IsDisposed||!btEnabled)return;
 btList=result;btMessage=error;ApplyBt();ui.Invalidate();
 }));}catch(InvalidOperationException){}
 });
 }
 void BtTray(){
 btMenu.Visible=btEnabled;
 while(btMenu.DropDownItems.Count>0)btMenu.DropDownItems[0].Dispose();
 foreach(var row in btList)Item(btMenu.DropDownItems,row.ToString().Replace("&","&&"),null);
 Item(btMenu.DropDownItems,"Configurar Bluetooth…",delegate{Restore();BluetoothDialog();});
 }
 void BluetoothDialog(){
 using(var f=new Form{Text="Baterias Bluetooth",ClientSize=new Size(580,416),StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,BackColor=panel,ForeColor=Color.White,Font=new Font("Segoe UI",10)})
 using(var clock=new Timer{Interval=500}){
 var enable=new CheckBox{Text="Ler as baterias Bluetooth informadas pelo Windows",Checked=btEnabled,Bounds=new Rectangle(20,12,530,32)};
 var status=new Label{Bounds=new Rectangle(20,50,540,45),ForeColor=gold};
 var list=new ListBox{Bounds=new Rectangle(20,96,540,114),BackColor=bg,ForeColor=Color.White};
 var target=new ComboBox{Bounds=new Rectangle(20,246,540,32),DropDownStyle=ComboBoxStyle.DropDownList};
 var ids=new List<int>();
 for(int i=0;i<slots.Length;i++)if(slots[i].listed&&slots[i].category==0){ids.Add(i);target.Items.Add(i<3?models[i]:slots[i].name);}
 if(ids.Count>0)target.SelectedIndex=0;
 var note=new Label{Bounds=new Rectangle(20,284,540,46)};
 var bind=new Button{Text="Vincular",Bounds=new Rectangle(20,350,120,40),BackColor=gold,ForeColor=bg,FlatStyle=FlatStyle.Flat};
 var clear=new Button{Text="Desvincular",Bounds=new Rectangle(150,350,124,40),FlatStyle=FlatStyle.Flat};
 var refresh=new Button{Text="Atualizar",Bounds=new Rectangle(284,350,130,40),FlatStyle=FlatStyle.Flat};
 var back=new Button{Text="Voltar",Bounds=new Rectangle(424,350,136,40),FlatStyle=FlatStyle.Flat,DialogResult=DialogResult.OK};
 f.Controls.AddRange(new Control[]{enable,status,list,new Label{Text="Cartão do painel · prioridade para o Windows",Bounds=new Rectangle(20,218,540,25)},target,note,bind,clear,refresh,back});
 List<BtPower> shown=null;
 Action draw=delegate{
 if(shown!=btList){shown=btList;var selected=list.SelectedItem as BtPower;list.Items.Clear();foreach(var r in shown)list.Items.Add(r);if(selected!=null)list.SelectedIndex=shown.FindIndex(x=>x.Id==selected.Id);}
 status.Text=!btEnabled?"Ative a leitura para procurar dispositivos.":btBusy?"Consultando o Windows…":btMessage!=""?btMessage:shown.Count==0?"Nenhuma bateria informada. Confira a conexão e o nível nas configurações Bluetooth do Windows.":"Escolha o dispositivo e o cartão correspondente. Os quatro caracteres finais distinguem dispositivos com o mesmo nome.";
 string id=target.SelectedIndex<0?"":Read(BtKey(ids[target.SelectedIndex]),"");
 var match=shown.Find(x=>x.Id==id);
 note.Text=id==""?"Sem vínculo":match==null?"Vínculo salvo · sem leitura disponível":"Vinculado a "+match;
 bind.Enabled=btEnabled&&target.SelectedIndex>=0&&list.SelectedIndex>=0;clear.Enabled=id!="";refresh.Enabled=btEnabled&&!btBusy;
 };
 enable.CheckedChanged+=delegate{btEnabled=enable.Checked;Write("BtPower",btEnabled);if(!btEnabled){ClearBt();btList=new List<BtPower>();}else ScanBt(true);draw();ui.Invalidate();};
 bind.Click+=delegate{var row=list.SelectedItem as BtPower;if(row==null)return;int idx=ids[target.SelectedIndex];foreach(int j in ids)if(j!=idx&&Read(BtKey(j),"")==row.Id){MessageBox.Show(f,"Desvincule primeiro o cartão anterior.","WelHub");return;}Write(BtKey(idx),row.Id);ApplyBt();draw();ui.Invalidate();};
 clear.Click+=delegate{Write(BtKey(ids[target.SelectedIndex]),"");ApplyBt();draw();ui.Invalidate();};
 refresh.Click+=delegate{ScanBt(true);draw();};
 target.SelectedIndexChanged+=delegate{draw();};list.SelectedIndexChanged+=delegate{draw();};
 clock.Tick+=delegate{draw();};clock.Start();ScanBt(true);draw();f.ShowDialog(Form.ActiveForm??this);
 }}
}


