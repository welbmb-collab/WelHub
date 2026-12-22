using System;
using System.Drawing;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;
partial class Dock{
 [StructLayout(LayoutKind.Sequential)]struct PadState{
 public uint sequence; public ushort keys;public byte lt,rt;public short lx,ly,rx,ry;
 }
 [DllImport("xinput1_4.dll",EntryPoint="XInputGetState")]static extern uint ReadX(uint index,out PadState state);
 static double Axis(short v){return v<0?v/32768.0:v/32767.0;}
 static double Radius(short x,short y){return 100*Math.Sqrt(Axis(x)*Axis(x)+Axis(y)*Axis(y));}
 class DriftRun{
 public int samples; public double left,right,maxL,maxR;
 public void Add(PadState p){
 double l=Radius(p.lx,p.ly),r=Radius(p.rx,p.ry);
 samples++;left+=(l-left)/samples;right+=(r-right)/samples;
 maxL=Math.Max(maxL,l);maxR=Math.Max(maxR,r);
 }
 }
 readonly Timer padClock=new Timer();
 readonly Stopwatch driftClock=new Stopwatch();
 DriftRun drift=new DriftRun();
 PadState input;
 int userPad=-1;
 bool padPage,missingX;
 string resultNote="";
 void ResetDrift(){driftClock.Reset();drift=new DriftRun();resultNote="";}
 void PadInit(){
 padClock.Tick+=delegate{ReadController();};
 VisibleChanged+=delegate{PadSync();};Resize+=delegate{PadSync();};
 FormClosed+=delegate{padClock.Dispose();};
 }
 void PadSync(){
 if(exiting||IsDisposed)return;
 bool run=page==-13&&padPage&&Visible&&WindowState!=FormWindowState.Minimized;
 if(!run){padClock.Stop();if(driftClock.IsRunning)ResetDrift();return;}
 if(!padClock.Enabled){ReadController();padClock.Start();}
 }
 void ReadController(){
 if(exiting||!Visible||page!=-13||!padPage||WindowState==FormWindowState.Minimized){padClock.Stop();return;}
 int before=userPad;var old=input;PadState state=new PadState();
 try{
 if(userPad<0||ReadX((uint)userPad,out state)!=0){
 userPad=-1;
 for(uint i=0;i<4;i++)if(ReadX(i,out state)==0){userPad=(int)i;break;}
 }
 }catch(DllNotFoundException){missingX=true;userPad=-1;}catch(EntryPointNotFoundException){missingX=true;userPad=-1;}
 input=userPad<0?new PadState():state;
 int interval=userPad<0?900:32;if(padClock.Interval!=interval)padClock.Interval=interval;
 if(before!=userPad)ResetDrift();
 bool measuring=driftClock.IsRunning;
 if(measuring){
 drift.Add(input);
 if(driftClock.ElapsedMilliseconds>=5000){
 driftClock.Stop();
 resultNote=drift.samples<30?"Poucas amostras. Repita o teste.":Math.Max(drift.maxL,drift.maxR)>25?"Movimento amplo. Repita em repouso.":"Teste concluído · "+drift.samples+" amostras";
 }}
 if(measuring||before!=userPad||old.sequence!=input.sequence||missingX)ui.Invalidate();
 }
 void NextController(){
 if(missingX)return;
 for(int i=1;i<=4;i++){
 int idx=(userPad+i)%4;PadState value;
 if(ReadX((uint)idx,out value)==0){userPad=idx;input=value;ResetDrift();ui.Invalidate();return;}
 }
 ReadController();
 }
 void Stick(int x,int y,int w,int h,short sx,short sy,bool left){
 int mid=x+w/2,r=Math.Max(26,Math.Min(w/2-15,(h-66)/2)),cy=y+30+r;
 T(left?"Analógico esquerdo":"Analógico direito",x,y,w,26,15,Color.White,true,true);
 using(var pen=new Pen(Color.FromArgb(78,gold))){
 for(int k=1;k<=4;k++){int a=k*r/4;g.DrawEllipse(pen,mid-a,cy-a,2*a,2*a);}
 g.DrawLine(pen,mid-r,cy,mid+r,cy);g.DrawLine(pen,mid,cy-r,mid,cy+r);
 pen.Color=gold;g.DrawEllipse(pen,mid-r,cy-r,2*r,2*r);
 }
 if(userPad>=0){
 float px=mid+(float)Axis(sx)*r,py=cy-(float)Axis(sy)*r;
 using(var brush=new SolidBrush(gold))g.FillEllipse(brush,px-5,py-5,10,10);
 }
 T(userPad<0?"—":String.Format("X {0:0.0}%   Y {1:0.0}%",100*Axis(sx),100*Axis(sy)),x,cy+r+4,w,26,13,dim,false,true);
 }
 void Trigger(string title,byte value,int x,int y,int w){
 T(title,x,y,38,28,15,Color.White,true);
 int length=w-105;
 using(var p=new Pen(Color.FromArgb(65,dim),6)){
 g.DrawLine(p,x+38,y+14,x+38+length,y+14);
 if(value>0){p.Color=gold;g.DrawLine(p,x+38,y+14,x+38+length*value/255,y+14);}
 }
 T(userPad<0?"—":Math.Round(value*100.0/255)+"%",x+w-61,y,61,28,14,gold,true,true);
 }
 void ControllerPage(int x,int w,int h){
 bool live=userPad>=0;int right=x+w,top=91,bottom=h-24,wide=Math.Min(515,w*45/100),l=right-wide,main=w-wide-16;
 Box(new Rectangle(x,top,main,bottom-top),panel,Color.FromArgb(95,gold));
 Box(new Rectangle(l,top,wide,bottom-top),panel,Color.FromArgb(95,gold));
 int part=bottom-top,sticks=Math.Min(305,part*45/100),art=Math.Min(340,part-sticks-60);
 T(live?"Controle "+(userPad+1)+"  ·  XInput":"Controle  ·  XInput",x+15,top+8,main-153,38,main<480?16:20,Color.White,true);
 T(live?"●  Conectado":"Desconectado",x+main-143,top+8,140,38,14,live?C("80E5AE"):dim,true,true);
 Product(3,theme,new Rectangle(x+(main-art)/2,top+46,art,art));
 Stick(x+4,bottom-sticks-4,main/2-6,sticks,input.lx,input.ly,true);
 Stick(x+main/2+2,bottom-sticks-4,main/2-6,sticks,input.rx,input.ry,false);
 int a=l+18,c=wide-36,step=Math.Min(66,(part-36)/10);
 T("Teste de drift",a,top+10,c-138,37,22,Color.White,true);
 Btn("Trocar controle",right-154,top+10,136,NextController);
 int y=top+12+step;
 T(!live?(missingX?"XInput indisponível":"Ligue o controle no modo XInput."):driftClock.IsRunning?"Solte os analógicos · "+Math.Max(0,5-driftClock.Elapsed.TotalSeconds).ToString("0.0")+" s":resultNote!=""?resultNote:"Solte os analógicos durante 5 segundos.",a,y,c,30,14,dim);
 y+=step;
 Btn(!live?"Procurar controle":driftClock.IsRunning?"Cancelar teste":drift.samples>0?"Repetir teste":"Iniciar teste",a,y,c,delegate{
 if(userPad<0){ReadController();ui.Invalidate();return;}
 bool cancel=driftClock.IsRunning;ResetDrift();if(!cancel)driftClock.Start();ui.Invalidate();},true);
 y+=step;
 T("Desvio médio / pico",a,y,c,29,15,Color.White,true);
 y+=step;
 T("Esq.  "+(drift.samples==0?"—":String.Format("{0:0.0}% / {1:0.0}%",drift.left,drift.maxL)),a,y,c/2,25,14,gold,true);
 T("Dir.  "+(drift.samples==0?"—":String.Format("{0:0.0}% / {1:0.0}%",drift.right,drift.maxR)),a+c/2,y,c/2,25,14,gold,true);
 y+=step;Trigger("LT",input.lt,a,y,c);y+=step;Trigger("RT",input.rt,a,y,c);
 y+=step;
 string[] labels={"A","B","X","Y","LB","RB","L3","R3","↑","↓","←","→","Back","Start"};
 int[] bits={4096,8192,16384,32768,256,512,64,128,1,2,4,8,32,16};
 int bw=c/7,bh=Math.Min(step-5,40);
 for(int i=0;i<14;i++){
 bool down=live&&(input.keys&bits[i])!=0;
 int bx=a+(i%7)*bw,by=y+i/7*step;
 Box(new Rectangle(bx,by,bw-4,bh),down?gold:bg,Color.FromArgb(85,gold));
 T(labels[i],bx,by,bw-4,bh,13,down?bg:Color.White,true,true);
 }
 T("Botões pressionados ficam destacados.",a,y+2*step,c,23,13,dim);
 }
}
