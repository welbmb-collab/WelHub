using System;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
partial class Dock{
 DateTime nextUsb,lastPacket;
 bool usbBusy;
 string[] usbState={"Aguardando","Aguardando"};
 string packetKey="";
 byte[] packet;
 int[] direct={-1,-1};
 DateTime[] directAt=new DateTime[2];
 int reference=-1;DateTime referenceTime;
 string calibration="";string candidateKey="";int candidateValue=-1,candidatePos=-1;
 void MouseReference(int v,DateTime at){
 if(v<0||v>100||at<referenceTime)return;
 reference=v;referenceTime=at;if(monitorUSB&&watching&&(DateTime.UtcNow-directAt[1]).TotalSeconds<45)return;SaveLevel(slots[1],v,at,true);
 if(packet!=null&&(at-lastPacket).Duration().TotalSeconds<25)Learn();
 else if(monitorUSB&&!usbBusy&&DateTime.UtcNow>=nextUsb)QueryUsb(true);
 }
 void Learn(){
 if(packetKey=="Rapoo_1416_7_19")return; if(packet==null||reference<0||(referenceTime-lastPacket).Duration().TotalSeconds>25)return;
 if(MouseValue()==reference){calibration="Leitura USB compatível com o A HUB";return;}
 int pos=Receiver.Match(packet,reference);
 if(pos<1){calibration="Valor do A HUB sem campo USB único";return;}
 if(candidateKey==packetKey&&candidatePos==pos&&reference!=candidateValue){
 try{Write(packetKey,pos);calibration="Campo confirmado em duas cargas";}catch(Exception){calibration="Não foi possível salvar";}return;}
 candidatePos=pos;candidateKey=packetKey;candidateValue=reference;
 calibration="Abra o menu novamente quando a carga mudar.";
 }
 int MouseValue(){
 if(packetKey=="Rapoo_1416_7_19")return Receiver.Vt7(packet); int pos;if(packet==null||!int.TryParse(Read(packetKey,"-1"),out pos)||pos<1||pos>=packet.Length||packet[pos]>100)return -1;
 return packet[pos];
 }
 void Publish(int i,int percent){
 if(percent<0||percent>100)return;
 direct[i]=percent;directAt[i]=DateTime.UtcNow;SaveLevel(slots[i],percent,directAt[i],true);ui.Invalidate();
 }
 bool headCharging; int vtStatus=-1; volatile bool watching;
 volatile string watchPath="";
 volatile string vtInfo="";
 void WatchVt7(){
 if(watching||!monitorUSB)return;
 vtStatus=-1;watching=true;vtInfo="Aguardando sinal USB 07";
 System.Threading.ThreadPool.QueueUserWorkItem(delegate{
 try{
 var paths=Receiver.Paths().FindAll(Receiver.MouseId);
 if(paths.Count!=1||!paths[0].Contains("pid_1416"))return;
 string p=paths[0];watchPath=p;
 Receiver.Listen(p,()=>watching&&monitorUSB&&!IsDisposed,(v,status)=>{
 BeginInvoke(new Action(delegate{
 if(!monitorUSB||IsDisposed||watchPath!=p)return;
 vtStatus=status;vtInfo="Rapoo USB 07 · Estado "+status;Publish(1,v);
 }));
 });
 }catch(System.ComponentModel.Win32Exception ex){vtInfo="Erro USB "+ex.NativeErrorCode;}
 catch(Exception){vtInfo="USB indisponível";}
 finally{watchPath="";watching=false;}
 });
 }
 void QueryUsb(bool force=false){
 if(usbBusy||(!force&&(DateTime.UtcNow<nextUsb)))return;
 WatchVt7();usbBusy=true;nextUsb=DateTime.UtcNow.AddSeconds(6);
 System.Threading.ThreadPool.QueueUserWorkItem(delegate{
 var state=new[]{"Receptor não encontrado","Receptor não encontrado"};
 int level=-1;bool chargingNow=false;byte[] mouse=null;string key="";
 try{
 var paths=Receiver.Paths();paths.Sort((a,b)=>b.Contains("vid_3837").CompareTo(a.Contains("vid_3837")));
 bool multi=paths.FindAll(Receiver.MouseId).Count>1;foreach(string path in paths){
 int id=path.Contains("vid_3837")?0:1;
 if(id==1&&!multi&&monitorUSB&&path.Contains("pid_1416")){state[1]="Aguardando USB 07";continue;} if(id==1&&multi){state[id]="Vários receptores • use apenas um";continue;}if(id==1&&mouse!=null)continue;
 try{
 byte[] data;int v=Receiver.Query(path,out data,out state[id]);
 if(id==0){level=v;chargingNow=Receiver.HeadCharging(data);}
 else if(data!=null){mouse=data;key="Rapoo_"+(path.Contains("pid_1416")?"1416":"4616")+"_"+data[0]+"_"+data.Length;}
 }catch(Exception ex){state[id]="Leitura indisponível • "+ex.GetType().Name;}
 }
 }catch(Exception){state[0]=state[1]="Consulta USB indisponível";}
 try{BeginInvoke(new Action(delegate{
 if(IsDisposed)return;
 usbState=state;usbBusy=false;packet=mouse;packetKey=key;lastPacket=DateTime.UtcNow;
 offlineHead=level==-2;headCharging=chargingNow;if(level==-2&&!btTimes.ContainsKey(slots[0])){direct[0]=-1;charge.Remove(slots[0]);updated.Remove(slots[0]);}Publish(0,level);Learn();if((DateTime.UtcNow-referenceTime).TotalSeconds>28||MouseValue()==reference)Publish(1,MouseValue());
 }));}catch(InvalidOperationException){}
 });
 }
 bool rawHeadset=Flag("RawHeadset",false);
 static int MHubLevel(int percent){
 if(percent<0||percent>100)return -1;
 return Math.Max(10,10*((percent+5)/10));
 }
 int CardLevel(Slot s,int percent){
 if(btTimes.ContainsKey(s)||s!=slots[0]||rawHeadset)return percent;
 return MHubLevel(percent);
 }
 string Summary(int i){
 bool valid=direct[i]>=0&&(DateTime.UtcNow-directAt[i]).TotalSeconds<60;
 if(btTimes.ContainsKey(slots[i])&&charge.ContainsKey(slots[i]))return models[i]+" · Windows Bluetooth · "+charge[slots[i]]+"%";if(i==1&&monitorUSB&&vtInfo.StartsWith("Erro USB"))return "VT7 MAX   "+vtInfo; if(i==1&&monitorUSB&&watching&&watchPath!="")return "VT7 MAX   "+(valid?direct[1]+"%   ":"")+vtInfo; if(i==1&&(DateTime.UtcNow-referenceTime).TotalMinutes<5)return "Mouse • A HUB "+reference+"%   |   "+usbState[1];if(!valid&&!monitorUSB&&!usbBusy&&usbState[i]=="Aguardando")return (i==0?"V9 Pro 2":"VT7 MAX")+"   •   Consulta USB desativada";if(i==0&&valid)return "V9 Pro 2     USB bruto "+direct[0]+"%     •     Escala M HUB "+MHubLevel(direct[0])+"%"+(headCharging?" · carregando":"");return (i==0?"V9 Pro 2     ":"VT7 MAX     ")+(valid?direct[i]+"%   •   ":"")+usbState[i]+(i==1&&packet!=null&&MouseValue()<0?"   •   Calibrar":"");
 }
 void UsbDialog(){
 using(var form=new Form{Text="Baterias e permissões",ClientSize=new Size(600,560),BackColor=panel,ForeColor=Color.White,Font=Font,StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false})
 using(var clock=new Timer{Interval=300}){
   var mouseMode=new CheckBox{Bounds=new Rectangle(276,489,310,56),Text="Ler a carga na área visível do A HUB (reconhecimento local)",Checked=visualMouse};
 mouseMode.CheckedChanged+=delegate{Write("ReadVisibleMouse",mouseMode.Checked);visualMouse=mouseMode.Checked;nextMouse=DateTime.MinValue;ui.Invalidate();};
 form.Controls.Add(mouseMode);
 var all=new Button{Text="Ativar USB e GameSir",Bounds=new Rectangle(22,498,236,40),BackColor=gold,ForeColor=bg,FlatStyle=FlatStyle.Flat};
 form.Controls.Add(all);
 var game=new CheckBox{Bounds=new Rectangle(22,337,554,28),Text="Controle · Windows, USB e GameSir Connect",Checked=readPad};
 var detail=new Label{Bounds=new Rectangle(22,370,554,26),ForeColor=gold};
 var usb=new CheckBox{Bounds=new Rectangle(22,403,554,28),Text="Consultar automaticamente o fone e o mouse por USB",Checked=monitorUSB};
 var trayRead=new CheckBox{Bounds=new Rectangle(22,440,554,40),Text="Ler a bandeja e reconhecer texto na imagem do menu do A HUB",Checked=monitorMenus};
 form.Controls.AddRange(new Control[]{game,detail,usb,trayRead});
 game.CheckedChanged+=delegate{Write("ReadPad",game.Checked);readPad=game.Checked;padNext=DateTime.MinValue;latestPad=null;int i=PadIndex();if(i>=3){charge.Remove(slots[i]);updated.Remove(slots[i]);}UpdatePad();ui.Invalidate();};
 usb.CheckedChanged+=delegate{Write("MonitorUSB",usb.Checked);monitorUSB=usb.Checked;if(!monitorUSB)vtInfo="";if(monitorUSB)QueryUsb(true);ui.Invalidate();};
 trayRead.CheckedChanged+=delegate{Write("MonitorMenus",trayRead.Checked);monitorMenus=trayRead.Checked;if(monitorMenus){nextRead=DateTime.MinValue;ReadCharge();}ui.Invalidate();};
  all.Click+=delegate{usb.Checked=true;game.Checked=true;QueryUsb(true);padNext=DateTime.MinValue;UpdatePad();};
 var status=new Label{Bounds=new Rectangle(20,15,560,64)};
 var exact=new CheckBox{Bounds=new Rectangle(22,78,555,28),Text="Mostrar a leitura USB bruta do fone no painel",Checked=rawHeadset};
 exact.CheckedChanged+=delegate{Write("RawHeadset",exact.Checked);rawHeadset=exact.Checked;ui.Invalidate();};
 form.Controls.Add(exact);
 var help=new Label{Bounds=new Rectangle(20,112,562,68),Text="VT7 MAX sem fio: ative a consulta USB e abra o A HUB. Se necessário, recarregue o A HUB online. O relatório 07 de 19 bytes dispensa calibração."};
 var value=new TextBox{Bounds=new Rectangle(22,191,67,30),MaxLength=3};
 var set=new Button{Text="Calibrar mouse",Bounds=new Rectangle(126,185,164,39),FlatStyle=FlatStyle.Flat,BackColor=gold,ForeColor=bg};
 var clear=new Button{Text="Limpar calibração",Bounds=new Rectangle(308,185,172,39),FlatStyle=FlatStyle.Flat};
 var refresh=new Button{Text="Atualizar USB",Bounds=new Rectangle(22,281,154,40),FlatStyle=FlatStyle.Flat};
 var bluetooth=new Button{Text="Bluetooth",Bounds=new Rectangle(190,281,150,40),FlatStyle=FlatStyle.Flat};bluetooth.Click+=delegate{BluetoothDialog();};form.Controls.Add(bluetooth); var msg=new Label{Bounds=new Rectangle(20,231,565,46),ForeColor=gold};
 var done=new Button{Text="Voltar",DialogResult=DialogResult.OK,Bounds=new Rectangle(455,281,121,40),FlatStyle=FlatStyle.Flat};
 form.Controls.AddRange(new Control[]{status,help,value,new Label{Text="%",Bounds=new Rectangle(92,194,32,27)},set,clear,refresh,msg,done});
 Action update=delegate{
 detail.Text=PadSummary();all.Enabled=!usb.Checked||!game.Checked;status.Text=Summary(0)+"\n\n"+Summary(1);if(msg.Text==""||msg.Tag!=null){msg.Text=visualMouse?mouseResult:calibration;msg.Tag=true;}
 refresh.Enabled=!usbBusy;refresh.Text=usbBusy?"Consultando…":"Atualizar leituras";
 clear.Enabled=!usbBusy&&packet!=null;set.Enabled=clear.Enabled&&(DateTime.UtcNow-lastPacket).TotalSeconds<=30;};
 refresh.Click+=delegate{padNext=DateTime.MinValue;UpdatePad();QueryUsb(true);update();};
 set.Click+=delegate{msg.Tag=null;int n;if(!int.TryParse(value.Text,out n)||n<0||n>100){msg.Text="Informe uma porcentagem de 0 a 100.";return;}
 int pos=Receiver.Match(packet,n);if(pos<0){msg.Text="O valor está ausente ou se repete. Calibração não salva.";return;}
 Write(packetKey,pos);Publish(1,MouseValue());msg.Text="Calibração salva. Confira a próxima mudança de carga no A HUB.";update();};
 clear.Click+=delegate{msg.Tag=null;candidateKey="";calibration="";Write(packetKey,-1);direct[1]=-1;updated.Remove(slots[1]);charge.Remove(slots[1]);msg.Text="Calibração removida para esta conexão.";ui.Invalidate();update();};
 clock.Tick+=delegate{update();};clock.Start();UpdatePad();update();form.ShowDialog(this);
 }}
}
















