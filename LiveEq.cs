using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Text;
using Microsoft.Win32;
partial class Dock{
 const string startEq="\r\n# WelHub EQ begin v1\r\n",stopEq="# WelHub EQ end v1\r\n";
 string apoFile=ConfigFile();
 string eqTarget="",eqName="Selecionar saída",presetLabel="Plano";
 bool eqLive,eqAvailable;
 int dragBand=-1;
 Rectangle[] tracks=new Rectangle[10];
 readonly Timer delayEq=new Timer{Interval=80};
 static readonly string[] profilesEQ={"Plano","FPS","Música","Filmes","Meu ajuste"};
 static readonly int[][] filtersEQ={new int[10],new[]{-4,-3,-2,-1,0,1,3,3,1,0},new[]{2,2,1,0,-1,0,1,1,2,1},new[]{3,3,1,0,-1,1,2,1,1,0}};
 static Dictionary<string,string> Outputs(){
 var map=new Dictionary<string,string>();
 using(var root=Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\MMDevices\Audio\Render")){
 if(root!=null)foreach(string key in root.GetSubKeyNames()){
 Guid id;if(!Guid.TryParse(key,out id))continue;
 using(var node=root.OpenSubKey(key)){
 if(node==null||!Object.Equals(node.GetValue("DeviceState"),1))continue;
 using(var p=node.OpenSubKey("Properties")){
 if(p==null)continue;
 string name=Convert.ToString(p.GetValue("{b3f8fa53-0004-438e-9003-51a46e139bfc},6"));
 string port=Convert.ToString(p.GetValue("{a45c254e-df1c-4efd-8020-67d146a850e0},2"));
 map[id.ToString("D")]=(name==""?port:name+" · "+port);
 }
 }}}
 return map;
 }
 static int[] ParseEq(string s){
 var a=s.Split(',');var result=new int[10];if(a.Length!=10)return result;
 for(int i=0;i<10;i++)if(!int.TryParse(a[i],out result[i])||Math.Abs((long)result[i])>12)return new int[10];return result;
 }
 static string PackEq(int[] a){return String.Join(",",Array.ConvertAll(a,v=>v.ToString()));}
 static string ValidBlock(string s){
 int a=s.IndexOf(startEq,StringComparison.Ordinal),b=s.IndexOf(stopEq,StringComparison.Ordinal);
 if(a<0&&b<0&&!s.Contains("# WelHub EQ"))return "";
 if(a<0||b<a||b+stopEq.Length!=s.Length||s.LastIndexOf(startEq,StringComparison.Ordinal)!=a)throw new IOException("Bloco WelHub alterado. Confira o config.txt no editor do APO.");
 string part=s.Substring(a+startEq.Length,b-a-startEq.Length);
 if(!System.Text.RegularExpressions.Regex.IsMatch(part,@"\ADevice: (?:\{[a-fA-F0-9-]{36}\}|[a-fA-F0-9-]{36})\r\nPreamp: -?[0-9]+ dB\r\nGraphicEQ: [0-9 ;\-]+\r\n\z"))throw new IOException("O bloco do WelHub contém alterações externas.");
 return s.Substring(a);
 }
 static string ReadApo(string file){
 var info=new FileInfo(file);if(info.Length>2097152||(info.Attributes&FileAttributes.ReparsePoint)!=0)throw new IOException("Configuração incompatível.");
 string s=Encoding.GetEncoding(28591).GetString(File.ReadAllBytes(file));
 if(s.IndexOf((char)0)>=0)throw new IOException("Use uma configuração ANSI ou UTF-8.");
 return s;
 }
 static void SetApo(string file,string target,string profile,bool enable,bool first){
 string text=ReadApo(file),old=ValidBlock(text);
 if(!first&&old.Length==0)throw new IOException("O bloco do WelHub foi removido externamente.");
 string next=text.Substring(0,text.Length-old.Length);
 if(enable){
 string block=startEq+"Device: "+Guid.Parse(target).ToString("B")+"\r\n"+profile+stopEq;
 ValidBlock(block);next+=block;
 }
 if(next==text)return;
 string temp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
 try{
 File.WriteAllBytes(temp,Encoding.GetEncoding(28591).GetBytes(next));
 if(ReadApo(file)!=text)throw new IOException("O arquivo foi alterado por outro programa. Tente novamente.");
 File.Replace(temp,file,first?file+".WelHub-"+Guid.NewGuid().ToString("N")+".bak":null);
 }finally{if(File.Exists(temp))File.Delete(temp);}
 }
 bool eqProblem,legacyEq; void EqInit(){
 gains=ParseEq(Read("EQGains",""));presetLabel=Read("EQLabel","Plano");
 try{
 var devices=Outputs();string prior=Read("EQOutput","");
 foreach(var item in devices)if(item.Key==prior||eqTarget==""&&item.Value.IndexOf("V9 Pro 2",StringComparison.OrdinalIgnoreCase)>=0){eqTarget=item.Key;eqName=item.Value;}
 }catch(Exception){}
 InspectEq();
 delayEq.Tick+=delegate{delayEq.Stop();if(eqLive)ApplyEq(true,false);};
 FormClosed+=delegate{delayEq.Dispose();};
 ui.MouseDown+=(o,e)=>{if(page!=-14||!eqTab||e.Button!=MouseButtons.Left)return;for(int i=0;i<10;i++)if(tracks[i].Contains(e.Location)){dragBand=i;ui.Capture=true;MoveBand(e.Y);break;}};
 ui.MouseMove+=(o,e)=>{if(dragBand>=0&&ui.Capture)MoveBand(e.Y);};
 ui.MouseUp+=(o,e)=>{if(dragBand<0)return;dragBand=-1;ui.Capture=false;SaveEq();if(delayEq.Enabled){delayEq.Stop();if(eqLive)ApplyEq(true,false);}};
 }
 void InspectEq(){
 legacyEq=false;eqProblem=false;eqAvailable=File.Exists(apoFile);eqLive=false;
 if(!eqAvailable)return;
 try{
 string block=ValidBlock(ReadApo(apoFile));if(block.Length==0)return;
 legacyEq=!block.StartsWith(startEq+"Device: {");string id=Guid.Parse(block.Substring(startEq.Length+8).Split('\r')[0]).ToString("D");
 eqTarget=id;var devices=Outputs();eqName=devices.ContainsKey(id)?devices[id]:"Saída desconectada";
 var parts=block.Split(new[]{"GraphicEQ: "},StringSplitOptions.None)[1].Split('\r')[0].Split(';');
 if(parts.Length!=10)throw new IOException();
 for(int i=0;i<10;i++)gains[i]=Math.Max(-12,Math.Min(12,int.Parse(parts[i].Trim().Split(' ')[1])));
 eqLive=true;}catch(Exception){eqProblem=true;}
 }
 void MoveBand(int y){
 Rectangle r=tracks[dragBand];int val=Math.Max(-12,Math.Min(12,(int)Math.Round(12-24.0*(y-r.Y)/r.Height)));
 if(gains[dragBand]==val)return;
 gains[dragBand]=val;presetLabel="Manual";ui.Invalidate();
 if(eqLive&&!delayEq.Enabled)delayEq.Start();
 }
 void SaveEq(){Write("EQGains",PackEq(gains));Write("EQLabel",presetLabel);ui.Invalidate();}
 void ApplyEq(bool enable,bool first){
 try{
 if(enable&&!Outputs().ContainsKey(eqTarget))throw new IOException("Selecione uma saída conectada.");
 SetApo(apoFile,eqTarget,ProfileText(),enable,first);eqLive=enable;legacyEq=false;
 }catch(Exception ex){InspectEq();MessageBox.Show(this,ex.Message,"WelHub · Equalizer APO");}
 ui.Invalidate();
 }
 void SwitchEq(){
 InspectEq();ui.Invalidate();
 if(eqProblem){MessageBox.Show(this,"Não foi possível ler a configuração do APO. Nenhum filtro foi gravado.");return;}if(!eqLive){try{if(!PrepareMotor())return;}catch(Exception ex){MessageBox.Show(this,ex.Message,"WelHub");return;}}
 if(!eqLive&&eqTarget==""){MessageBox.Show(this,"Selecione uma saída de áudio.");return;}
 if(!eqLive&&Read("EQApproved","")!=eqTarget&&MessageBox.Show(this,(eqLive?"Remover os filtros do WelHub de ":"Adicionar filtros a ")+eqName+"?\n\nPara evitar efeitos sobrepostos, confira o EQ e o THX do fabricante. O WelHub salvará uma cópia do config.txt. O APO precisa estar ativo nesta saída. Os filtros permanecem após fechar o WelHub.","Equalizer APO",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
 delayEq.Stop();ApplyEq(!eqLive,true);if(eqLive&&!legacyEq)Write("EQApproved",eqTarget);
 }
 void ChooseOutput(int x,int y){
 if(eqLive){MessageBox.Show(this,"Desative o filtro antes de trocar a saída.");return;}
 Pop(x,y,delegate(ToolStripItemCollection menu){
 foreach(var item in Outputs()){var d=item;Item(menu,d.Value.Replace("&","&&"),delegate{eqTarget=d.Key;eqName=d.Value;Write("EQOutput",eqTarget);ui.Invalidate();});}
 if(menu.Count==0)Item(menu,"Nenhuma saída ativa",null).Enabled=false;
 });
 }
 static SortedDictionary<string,string> SoundProfiles(){
 var map=new SortedDictionary<string,string>(StringComparer.OrdinalIgnoreCase);
 foreach(string row in Read("EQNamed","").Split('\n')){
 int n=row.IndexOf('|');if(n>0)map[row.Substring(0,n)]=row.Substring(n+1);
 }return map;
 }
 static void StoreSound(string name,int[] values){
 var map=SoundProfiles();map[name]=PackEq(values);
 var lines=new List<string>();foreach(var p in map)lines.Add(p.Key+"|"+p.Value);
 Write("EQNamed",String.Join("\n",lines));
 }
 void NameSound(){
 using(var box=new Form{Text="Salvar perfil de som",ClientSize=new Size(375,119),StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,BackColor=Color.FromArgb(26,26,26),Font=Font}){
 var input=new TextBox{Left=16,Top=17,Width=342,MaxLength=24,Text=SoundProfiles().ContainsKey(presetLabel)?presetLabel:"",AccessibleName="Nome do perfil"};
 var ok=new Button{Text="Salvar",Left=238,Top=63,Width=120,Height=38,BackColor=gold,DialogResult=DialogResult.OK};
 var cancel=new Button{Text="Cancelar",Left=107,Top=63,Width=120,Height=38,BackColor=Color.WhiteSmoke,DialogResult=DialogResult.Cancel};
 box.Controls.AddRange(new Control[]{input,ok,cancel});box.AcceptButton=ok;box.CancelButton=cancel;
 while(box.ShowDialog(this)==DialogResult.OK){
 string name=input.Text.Trim();
 if(name.Length==0||name.IndexOfAny(new[]{'|','\n','\r'})>=0||Array.Exists(profilesEQ,p=>String.Equals(p,name,StringComparison.OrdinalIgnoreCase))||String.Equals(name,"Manual",StringComparison.OrdinalIgnoreCase)){MessageBox.Show(this,"Escolha outro nome para o perfil.");continue;}
 if(SoundProfiles().ContainsKey(name)&&MessageBox.Show(this,"Substituir o perfil "+name+"?","WelHub",MessageBoxButtons.YesNo)!=DialogResult.Yes)continue;
 StoreSound(name,gains);presetLabel=name;SaveEq();break;
 }
 }}
 void LoadSound(string label,int[] values){
 delayEq.Stop();gains=(int[])values.Clone();presetLabel=label;SaveEq();if(eqLive)ApplyEq(true,false);
 }
 void PickEq(int x,int y){
 Pop(x,y,delegate(ToolStripItemCollection menu){
 for(int i=0;i<5;i++){int k=i;Item(menu,profilesEQ[k],()=>LoadSound(profilesEQ[k],k==4?ParseEq(Read("EQPersonal","")):filtersEQ[k]));}
 var map=SoundProfiles();if(map.Count>0)menu.Add(new ToolStripSeparator());
 foreach(var p in map){var entry=p;Item(menu,entry.Key.Replace("&","&&"),()=>LoadSound(entry.Key,ParseEq(entry.Value)));}
 });
 }
 void DrawEQ(int a,int c,int h){
 T("Equalizer APO",a,101,c-195,39,19,Color.White,true);
 if(bundled&&apoFile==Path.Combine(MotorConfig,"config.txt"))Btn("Desvincular",a+c-351,101,165,DetachMotor);Btn(eqLive?"Desligar":"Ligar",a+c-173,101,173,SwitchEq,eqLive); Btn(eqName+"  ▾",a,151,c-218,()=>ChooseOutput(a,190));
 Btn(presetLabel+"  ▾",a+c-205,151,205,()=>PickEq(a+c-205,190));
 int peak=0;foreach(int v in gains)peak=Math.Max(v,peak);
 T((legacyEq?"Filtro antigo · desligue e ligue novamente":eqLive?"Ligado · filtro configurado":eqAvailable?"Desligado · APO encontrado":bundled?"Desligado · motor incluído":"Desligado · requer Equalizer APO")+"     |     Pré-amplificação  "+(-peak)+" dB",a,197,c,30,14,dim);
 int bw=c/10,top=276,low=h-165;
 for(int i=0;i<10;i++){
 int k=i,l=a+i*bw,mid=l+bw/2;
 T(hz[i]>=1000?hz[i]/1000+" kHz":hz[i]+" Hz",l,230,bw,25,14,Color.White,true,true);
 tracks[i]=new Rectangle(l+5,top,bw-10,low-top);
 int pos=top+(12-gains[i])*(low-top)/24,zero=(top+low)/2;
 using(var pen=new Pen(Color.FromArgb(115,dim),4)){g.DrawLine(pen,mid,top,mid,low);g.DrawLine(pen,mid-7,zero,mid+7,zero);pen.Color=gold;g.DrawLine(pen,mid,zero,mid,pos);}
 using(var brush=new SolidBrush(gold))g.FillEllipse(brush,mid-8,pos-8,16,16);
 T(gains[i]+" dB",l,low+13,bw,24,14,gold,true,true);
 }
 T("Arraste as bandas para ajustar de −12 a +12 dB.",a,low+44,c,26,14,dim);
 Btn("Zerar",a,h-82,112,delegate{Array.Clear(gains,0,10);presetLabel="Plano";SaveEq();if(eqLive)ApplyEq(true,false);});
 Btn("Salvar perfil",a+c-360,h-82,174,NameSound,true);Btn("Exportar perfil",a+c-174,h-82,174,ExportEQ);
 }
}





