using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
partial class Dock{
 bool keyUsb,usbReady,usbChecking;
 DateTime nextInventory,lastSample;
 Dictionary<string,string> inventory=new Dictionary<string,string>();
 Dictionary<Slot,List<Tuple<DateTime,int>>> history=new Dictionary<Slot,List<Tuple<DateTime,int>>>();
 int chosenBattery,usbOffset,clickTest;
 readonly Timer usbClock=new Timer{Interval=120};
 System.Threading.Tasks.Task<Dictionary<string,string>> scanJob;
 DateTime scanStarted;
 string scanError="";
 static string UsbLink(Slot slot){return "UsbMatch_"+NormalizeDevice(slot.name+" "+slot.path);}
 string UsbMatch(Slot slot){
 if(!usbReady||slot.category!=0)return "";
 int i=Array.IndexOf(slots,slot);if(i<0)return "";
 string manual=Read(UsbLink(slot),"");
 if(manual!="")return inventory.ContainsKey(manual)?manual:"";
 string model=NormalizeDevice(i<3?models[i]:slot.name);
 string brand=NormalizeDevice(slot.name+" "+slot.path);
 int kind=i<3?i+2:slot.symbol;
 string winner="";int best=0;
 foreach(var item in inventory){
 string id=item.Key,text=NormalizeDevice(item.Value.Split('[')[0]);
 int score=0;
 if(model.Length>=4&&(text==model||text.EndsWith(model)||text.StartsWith(model)))score=4;
 if(i==0&&id=="VID_3837&PID_6011"||i==1&&Receiver.MouseId(id.ToLowerInvariant()+"&")||i==2&&id=="VID_3151&PID_502D")score=5;
 if(brand.Contains("gamesir")&&id.StartsWith("VID_3537&")&&score<4&&Array.FindAll(slots,z=>z.category==0&&NormalizeDevice(z.name+" "+z.path).Contains("gamesir")).Length==1)score=id=="VID_3537&PID_2106"?3:2;
 if(score==0&&i>=3&&(kind==3||kind==4)&&item.Value.Contains(kind==3?"[Mouse]":"[Keyboard]")&&!item.Value.Contains(kind==3?"[Keyboard]":"[Mouse]")&&Array.FindAll(slots,z=>z.category==0&&z.listed&&(z.symbol==kind||z==slots[kind-2])).Length==1)score=1;
 if(score==0&&kind==5&&item.Value.Contains("[Gamepad]")&&Array.FindAll(slots,z=>z.category==0&&z.symbol==5).Length==1)score=1;
 if(score==0)continue;
 bool claimed=false;
 foreach(var z in slots)if(z!=slot&&z.category==0&&(Read(UsbLink(z),"")==id||score==1&&NormalizeDevice(z.name).Length>=4&&text.Contains(NormalizeDevice(z.name)))){claimed=true;break;}
 if(claimed)continue;
 if(score>best){best=score;winner=id;}else if(score==best)winner="";
 }
 return winner;
 }
 string Connection(Slot s){
 var id=UsbMatch(s);
 if(id!=""){
 var text=inventory[id].ToLowerInvariant();
 if(id=="VID_3837&PID_6011"||id=="VID_24AE&PID_1416"||id=="VID_3537&PID_1098"||id=="VID_3537&PID_100F"||text.Contains("receiver")||text.Contains("dongle"))return "RX";
 return "USB";}
 if(PadIndex()>=3&&Array.IndexOf(slots,s)==PadIndex()&&padOnline)return "ON";
 return "—";
 }
 void MapUsb(string id,int x,int y){
 Pop(x,y,delegate(ToolStripItemCollection menu){
 Item(menu,"Automático",delegate{foreach(var z in slots)if(Read(UsbLink(z),"")==id)Write(UsbLink(z),"");keyUsb=UsbMatch(slots[2])!="";ui.Invalidate();});
 foreach(var z in slots){if(z.category!=0)continue;var target=z;
 Item(menu,(Read(UsbLink(z),"")==id?"✓ ":"")+z.name.Replace("&","&&"),delegate{
 foreach(var other in slots)if(Read(UsbLink(other),"")==id)Write(UsbLink(other),"");
 Write(UsbLink(target),id);keyUsb=UsbMatch(slots[2])!="";ui.Invalidate();
 });}
 });
 }
 bool padOnline; void CheckUsb(){
 if(exiting||IsDisposed||!IsHandleCreated||usbChecking||DateTime.UtcNow<nextInventory)return;
 if(scanJob!=null&&!scanJob.IsCompleted){scanError="Tempo esgotado · aguarde ou tente novamente";return;}
 usbChecking=true;scanStarted=DateTime.UtcNow;
 scanJob=System.Threading.Tasks.Task.Run(()=>{try{return UsbInfo.List();}catch(Exception){return null;}});
 usbClock.Tick-=FinishUsb;usbClock.Tick+=FinishUsb;usbClock.Start();
 }
 void FinishUsb(object sender,EventArgs args){
 if(!scanJob.IsCompleted&&(DateTime.UtcNow-scanStarted).TotalSeconds<6)return;
 usbClock.Stop();usbChecking=false;nextInventory=DateTime.UtcNow.AddSeconds(5);
 if(exiting||IsDisposed)return;
 var items=scanJob.Status==System.Threading.Tasks.TaskStatus.RanToCompletion?scanJob.Result:null;
 scanError=items!=null?"":scanJob.IsCompleted?"Consulta USB indisponível":"Tempo esgotado · aguardando resposta";
 usbReady=items!=null;
 if(usbReady){
 inventory=items;
 keyUsb=UsbMatch(slots[2])!="";
 }
 ui.Invalidate();if(bar!=null&&bar.Visible)bar.Invalidate();
 } string logRoot=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"WelHub","BatteryHistory");
 Point graphCursor=new Point(-1,-1);
 int periodDays=1;
 bool logError;
 string HistoryDir(Slot slot){
 int index=Array.IndexOf(slots,slot);
 string id=index>=0&&index<3?"builtin-"+index:slot.name.Trim().ToLowerInvariant()+"|"+System.IO.Path.GetFileName(slot.path).ToLowerInvariant();
 using(var hash=System.Security.Cryptography.SHA256.Create())return System.IO.Path.Combine(logRoot,BitConverter.ToString(hash.ComputeHash(System.Text.Encoding.UTF8.GetBytes(id))).Replace("-",""));
 }
 List<Tuple<DateTime,int>> LoadLevels(Slot slot,DateTime now){
 List<Tuple<DateTime,int>> list;if(history.TryGetValue(slot,out list))return list;
 list=new List<Tuple<DateTime,int>>();
 try{
 string dir=HistoryDir(slot);var cutoff=now.AddDays(-30);
 if(System.IO.Directory.Exists(dir)){
 var files=System.IO.Directory.GetFiles(dir,"*.csv");Array.Sort(files,StringComparer.Ordinal);
 foreach(string file in files){
 DateTime day;if(!DateTime.TryParseExact(System.IO.Path.GetFileNameWithoutExtension(file),"yyyyMMdd",System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out day))continue;
 if(day<cutoff.Date){System.IO.File.Delete(file);continue;}
 foreach(string line in System.IO.File.ReadLines(file)){
 var fields=line.Split(',');long t;int n;
 if(fields.Length!=2||!long.TryParse(fields[0],out t)||!int.TryParse(fields[1],out n)||n<0||n>100||t<cutoff.Ticks||t>now.Ticks||list.Count>0&&t<=list[list.Count-1].Item1.Ticks)continue;
 list.Add(Tuple.Create(new DateTime(t,DateTimeKind.Utc),n));
 }}}
 history[slot]=list;
 }catch(Exception){logError=true;}
 return list;
 }
 void RecordLevel(Slot slot,DateTime at,int n,DateTime now){
 if(n<0||n>100||at>now)return;
 var data=LoadLevels(slot,now);
 if(data.Count>0&&data[data.Count-1].Item1>=at)return;
 try{
 var dir=HistoryDir(slot);System.IO.Directory.CreateDirectory(dir);
 var file=System.IO.Path.Combine(dir,at.ToString("yyyyMMdd",System.Globalization.CultureInfo.InvariantCulture)+".csv");
 System.IO.File.AppendAllText(file,at.Ticks+","+n+"\r\n",System.Text.Encoding.ASCII);
 }catch(Exception){logError=true;}
 data.Add(Tuple.Create(at,n));
 if(data.Count>0&&data[0].Item1<now.AddDays(-31))history.Remove(slot);
 }
 void TrackLevels(){
 var now=DateTime.UtcNow;if((now-lastSample).TotalSeconds<15)return;lastSample=now;
 foreach(var slot in slots){
 int n;DateTime at;
 if(!charge.TryGetValue(slot,out n)||!updated.TryGetValue(slot,out at)||(now-at).TotalMinutes>=5)continue;
 RecordLevel(slot,at,CardLevel(slot,n),now);
 }} void MonitorPage(int x,int w,int h){
 bool diag=page==-13;
 T(diag?"Diagnóstico":"Baterias",x,15,w-350,52,34,Color.White,true);
 if(diag){
 Btn("USB e mouse",x+w-474,24,148,delegate{padPage=false;PadSync();ui.Invalidate();},!padPage);
 Btn("Controle",x+w-316,24,130,delegate{padPage=true;PadSync();ui.Invalidate();},padPage);
 if(padPage){Btn("Voltar ao início",x+w-176,24,176,()=>Go(0));ControllerPage(x,w,h);return;}
 }
 Btn(diag?"Atualizar USB":"Fontes de leitura",x+w-176,24,176,delegate{if(diag){nextInventory=DateTime.MinValue;CheckUsb();}else UsbDialog();},true);
 if(diag){
 int width=w*58/100,b=x+width+16,c=w-width-16;
 Box(new Rectangle(x,91,width,h-126),panel,Color.FromArgb(95,gold));
 T("Conexões USB",x+20,107,width-40,35,21,Color.White,true);
 T(usbChecking&&!usbReady?"Verificando…":!usbReady?scanError:inventory.Count+" dispositivos encontrados",x+20,148,width-40,28,15,dim);
 int cap=Math.Max(1,(h-292)/62),y=184;
 if(usbOffset>=inventory.Count)usbOffset=0;
 var rows=new List<string>(inventory.Keys);rows.Sort();
 for(int k=usbOffset;k<Math.Min(rows.Count,usbOffset+cap);k++){
 string id=rows[k],title=inventory[id];int yy=y;var link=Array.Find(slots,z=>UsbMatch(z)==id);if(link!=null)title=link.name+" · "+title;Btn("Associar",x+width-120,y,102,()=>MapUsb(id,x+width-120,yy+39));
 T(title==""?"Dispositivo USB":title,x+20,y,width-155,28,16,Color.White,true);
 T(id.Replace("&","  ·  "),x+20,y+26,width-40,23,13,gold);y+=62;
 }
 if(rows.Count>cap)Btn("Mais dispositivos",x+20,h-92,180,delegate{usbOffset+=cap;ui.Invalidate();});
 Box(new Rectangle(b,91,c,135),panel,Color.FromArgb(95,gold));
 T("Teclado R82HE",b+18,109,c-36,35,20,Color.White,true);
 T(!usbReady?(usbChecking?"Verificando USB":"Indisponível"):keyUsb?"USB conectado":"USB não detectado",b+18,151,c-36,37,16,keyUsb?gold:dim,true);
 Box(new Rectangle(b,242,c,h-277),panel,Color.FromArgb(95,gold));
 T("Teste de cliques",b+18,256,c-36,38,20,Color.White,true);
 T("Cliques registrados aqui",b+18,302,c-36,27,15,dim);
 T(clickTest.ToString(),b+18,336,c-36,57,38,gold,true,true);
 Btn("Clique para testar",b+18,403,c-36,delegate{clickTest++;ui.Invalidate();},true);
 Btn("Zerar",b+18,452,c-36,delegate{clickTest=0;ui.Invalidate();});return;
 }
 var ids=Listed();ids.RemoveAll(i=>i==2&&!charge.ContainsKey(slots[i]));
 if(ids.Count==0){T("Nenhum periférico com bateria cadastrado.",x,105,w,48,18,dim);return;}
 chosenBattery=Math.Min(chosenBattery,ids.Count-1);
 int first=chosenBattery/3*3,card=(w-24)/3;
 for(int k=first;k<Math.Min(ids.Count,first+3);k++){
 int idx=ids[k],pos=k,l=x+(k-first)*(card+12);
 var rect=new Rectangle(l,87,card,96);
 Box(rect,panel,pos==chosenBattery?gold:Color.FromArgb(75,gold));
 T(idx<3?models[idx]:slots[idx].name,l+17,98,card-34,34,18,Color.White,true);
 Battery(slots[idx],l+42,142);Hit(rect,delegate{chosenBattery=pos;ui.Invalidate();});
 }
 int idSel=ids[chosenBattery];var s=slots[idSel];
 Box(new Rectangle(x,201,w,h-233),panel,Color.FromArgb(95,gold));
 T("Histórico  ·  "+ShortName(idSel),x+20,212,w-204,37,19,Color.White,true);
 if(ids.Count>3)Btn("Mais dispositivos",x+w-188,209,168,delegate{chosenBattery=first+3>=ids.Count?0:first+3;ui.Invalidate();});
 int top=320,low=h-112,left=x+76,right=x+w-60;
 int button=x+18;
 foreach(int days in new[]{1,7,30}){int d=days;Btn(days==1?"24 h":days+" dias",button,252,81,delegate{periodDays=d;ui.Invalidate();},days==periodDays);button+=87;}
 T(logError?"Falha ao acessar o histórico local":w<830?"Passe o mouse nos pontos":"Passe o mouse nos pontos  ·  Tracejado indica pausa na leitura",button+6,256,w-310,30,13,logError?C("FF827C"):dim);
 var now=DateTime.UtcNow;var all=LoadLevels(s,now);var cutoff=now.AddDays(-periodDays);
 int from=all.FindIndex(v=>v.Item1>=cutoff);
 if(from<0){T(all.Count==0?"Aguardando a primeira leitura":"Sem leituras neste período. Selecione um intervalo maior.",left,top,right-left,low-top,16,Color.White,false,true);return;}
 var points=all.GetRange(from,all.Count-from);
 var start=points[0].Item1;var end=points[points.Count-1].Item1;
 if(points.Count==1){start=start.AddSeconds(-30);end=end.AddSeconds(30);}
 double span=(end-start).TotalSeconds;
 int min=100,max=0;foreach(var point in points){min=Math.Min(min,point.Item2);max=Math.Max(max,point.Item2);}
 int floor=Math.Max(0,min-4),ceil=Math.Min(100,max+4);
 if(ceil-floor<20){floor=Math.Max(0,(min+max)/2-10);ceil=Math.Min(100,floor+20);floor=ceil-20;}
 using(var grid=new Pen(Color.FromArgb(55,dim))){
 for(int k=0;k<=4;k++){
 int y=top+(low-top)*k/4;
 g.DrawLine(grid,left,y,right,y);T((ceil-(ceil-floor)*k/4.0).ToString("0.#")+"%",x+10,y-12,63,24,13,dim,false,true);
 int xx=left+(right-left)*k/4;
 g.DrawLine(grid,xx,top,xx,low);
 T(start.AddSeconds(span*k/4).ToLocalTime().ToString(span>=86400||start.ToLocalTime().Date!=end.ToLocalTime().Date?"dd/MM HH:mm":"HH:mm:ss"),xx-54,low+12,108,25,13,dim,false,true);
 }}
 int near=-1;double best=17*17;PointF focus=PointF.Empty;
 using(var ink=new SolidBrush(gold))using(var solid=new Pen(gold,2.4f))using(var gap=new Pen(Color.FromArgb(135,gold),1.6f)){
 gap.DashStyle=System.Drawing.Drawing2D.DashStyle.Dash;
 PointF prev=PointF.Empty;float lastMark=-100;
 for(int k=0;k<points.Count;k++){
 var item=points[k];var pt=new PointF(left+(float)((item.Item1-start).TotalSeconds/span)*(right-left),low-(low-top)*(item.Item2-floor)/(float)(ceil-floor));
 double dx=graphCursor.X-pt.X,dy=graphCursor.Y-pt.Y,dist=dx*dx+dy*dy;
 if(dist<=best){best=dist;near=k;focus=pt;}
 bool missed=k>0&&(item.Item1-points[k-1].Item1).TotalSeconds>90;
 if(k>0&&!missed&&pt.X-prev.X<0.8f&&pt.Y==prev.Y&&k<points.Count-1&&(points[k+1].Item1-item.Item1).TotalSeconds<=90&&points[k+1].Item2==item.Item2)continue;
 if(k>0)g.DrawLine(missed?gap:solid,prev,pt);
 if(missed)g.FillEllipse(ink,prev.X-3,prev.Y-3,6,6);
 if(missed||pt.X-lastMark>=26||k==points.Count-1){g.FillEllipse(ink,pt.X-4,pt.Y-4,8,8);lastMark=pt.X;}prev=pt;
 }
 if(near>=0){
 var sample=points[near];int px=(int)Math.Round(focus.X),py=(int)Math.Round(focus.Y);
 g.DrawLine(gap,px,top,px,low);g.FillEllipse(ink,px-7,py-7,14,14);g.FillEllipse(Brushes.White,px-3,py-3,6,6);
 int tx=Math.Max(x+8,Math.Min(x+w-202,px-97)),ty=py<top+84?py+16:py-82;
 Box(new Rectangle(tx,ty,194,67),C("151619"),gold);
 T(sample.Item2+"%",tx+4,ty+3,186,32,21,gold,true,true);
 T(sample.Item1.ToLocalTime().ToString("dd/MM/yyyy  HH:mm:ss"),tx+4,ty+34,186,26,14,Color.White,false,true);
 }}
 T("Mínima "+min+"%      Máxima "+max+"%      Última leitura "+points[points.Count-1].Item2+"%",x+18,low+43,w-36,27,14,gold,true,true);
 }
}
