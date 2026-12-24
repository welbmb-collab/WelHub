using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.IO;
using System.Media;

partial class Dock : IMessageFilter {
 int lab;
 readonly Timer benchTimer=new Timer{Interval=50};
 readonly Stopwatch runTime=new Stopwatch();
 string feedback="";
 int maxHeld;
 readonly HashSet<int> held=new HashSet<int>();
 readonly HashSet<int> tested=new HashSet<int>();
 readonly List<int> rates=new List<int>();
 int batch,peakHz,totalReports;
 IntPtr mouseSource;
 bool registered;
 readonly byte[] rawBytes=new byte[128];
 SoundPlayer tone;
 MemoryStream soundData;
 MicMeter meter;
 int volume,maximum;
 [StructLayout(LayoutKind.Sequential)] struct RawDevice {
 public ushort page,usage;public uint flags;public IntPtr target;
 }
 [DllImport("user32.dll")] static extern bool RegisterRawInputDevices(RawDevice[] devices,uint count,uint size);
 [DllImport("user32.dll")] static extern uint GetRawInputData(IntPtr input,uint command,[Out]byte[] data,ref uint size,uint header);
 bool WatchMouse(bool start){
 var d=new RawDevice{page=1,usage=2,flags=start?0u:1u,target=start?Handle:IntPtr.Zero};
 return RegisterRawInputDevices(new[]{d},1,(uint)Marshal.SizeOf(typeof(RawDevice)));
 }
 protected override void WndProc(ref Message m){
 if(m.Msg==255&&registered&&m.WParam==IntPtr.Zero&&lab==1&&runTime.IsRunning){
 uint size=(uint)rawBytes.Length;
 // RAWINPUTHEADER is 24 bytes in this x64 build.
 uint read=GetRawInputData(m.LParam,0x10000003,rawBytes,ref size,24);
 if(read>=48&&read<=rawBytes.Length&&BitConverter.ToInt32(rawBytes,0)==0&&
 (BitConverter.ToInt32(rawBytes,36)!=0||BitConverter.ToInt32(rawBytes,40)!=0)){
 var id=new IntPtr(BitConverter.ToInt64(rawBytes,8));
 if(mouseSource==IntPtr.Zero)mouseSource=id;
 if(mouseSource==id)batch++;
 }}
 base.WndProc(ref m);
 }
 static int Hz(int count,double seconds){return seconds>0?(int)Math.Round(count/seconds):0;}
 double windowStart;
 void TickBench(){
 double t=runTime.Elapsed.TotalSeconds;
 if(lab==1){
 double delta=t-windowStart;
 if(delta<.25)return;
 totalReports+=batch;int rate=Hz(batch,delta);rates.Add(rate);peakHz=Math.Max(rate,peakHz);
 batch=0;windowStart=t;
 if(t>=10)EndBench(peakHz>0?"Medição concluída. Pausas reduzem a média.":"Nenhum movimento recebido. Tente novamente.");
 }else if(meter!=null){
 try{volume=meter.Poll();maximum=Math.Max(volume,maximum);}
 catch(Exception){EndBench("O microfone ficou indisponível.");}
 if(t>=20)EndBench(maximum==0?"Sem sinal. Confira a entrada padrão e as permissões.":"Teste concluído. Pico registrado em memória.");
 }else if(tone!=null&&t>=1.25)EndBench("Teste concluído. Confira de qual lado veio o som.");
 ui.Invalidate();
 }
 void BenchInit(){
 benchTimer.Tick+=delegate{TickBench();};
 Deactivate+=delegate{if(runTime.IsRunning)EndBench("Teste interrompido ao perder o foco.");};
 VisibleChanged+=delegate{if(!Visible)EndBench("");};
 Resize+=delegate{if(WindowState==FormWindowState.Minimized)EndBench("");};
 FormClosing+=delegate{EndBench("");};
 FormClosed+=delegate{benchTimer.Dispose();};
 
 }
 void EndBench(string msg){
 if(lab==2)Application.RemoveMessageFilter(this);benchTimer.Stop();runTime.Reset();
 if(registered){WatchMouse(false);registered=false;}
 held.Clear();
 if(tone!=null){tone.Stop();tone.Dispose();tone=null;}
 if(soundData!=null){soundData.Dispose();soundData=null;}
 if(meter!=null){meter.Dispose();meter=null;}
 volume=0;feedback=msg;if(!IsDisposed)ui.Invalidate();
 }
 void SelectBench(int n){
 EndBench("");tested.Clear();maxHeld=0;lab=n;padPage=n==4;PadSync();ui.Invalidate();
 }
 void StartBench(int channel){
 EndBench("");
 try{
 if(lab==1){
 rates.Clear();totalReports=peakHz=batch=0;windowStart=0;mouseSource=IntPtr.Zero;
 registered=WatchMouse(true);if(!registered)throw new InvalidOperationException();
 feedback="Mova um único mouse em círculos rápidos durante 10 segundos.";
 }else if(lab==2){
 Application.AddMessageFilter(this);tested.Clear();maxHeld=0;feedback="Segure várias teclas juntas. Esc encerra o teste.";
 }else if(channel==0){
 maximum=0;meter=new MicMeter();meter.Start();feedback="Fale normalmente. O teste termina em 20 segundos.";
 }else{
 soundData=new MemoryStream(Wave(channel));tone=new SoundPlayer(soundData);
 tone.Load();tone.Play();feedback=channel<0?"Reproduzindo à esquerda":"Reproduzindo à direita";
 }
 runTime.Restart();if(lab!=2)benchTimer.Start();
 }catch(Exception){EndBench(lab==1?"Não foi possível iniciar o mouse.":"Dispositivo indisponível. Confira o áudio padrão e as permissões.");}
 ui.Invalidate();
 }
 // Only process key messages destined for the focused test window.
 public bool PreFilterMessage(ref Message m){
 if(lab==2&&page==-13&&runTime.IsRunning&&ContainsFocus&&
 (m.Msg==256||m.Msg==257||m.Msg==260||m.Msg==261)){
 int key=m.WParam.ToInt32();int scan=(int)((m.LParam.ToInt64()>>16)&511);
 if(key==115&&m.Msg==260)return false;
 if(key==27){EndBench("Teste encerrado.");return true;}
 if(key==16)key=scan==54?161:160;
 if(key==17)key=scan>255?163:162;
 if(key==18)key=scan>255?165:164;
 if(key==13&&scan>255)key=256;
 PressTestKey(key,m.Msg==256||m.Msg==260);return true;
 }
 return false;
 }
 void PressTestKey(int key,bool down){
 if(down){if(!held.Add(key))return;tested.Add(key);maxHeld=Math.Max(maxHeld,held.Count);}
 else held.Remove(key);
 ui.Invalidate();
 }
 static string KeyName(int v){
 if(v>=48&&v<=57)return ((char)v).ToString();
 switch(v){case 256:return "Enter num";case 13:return "Enter";case 32:return "Espaço";case 160:return "Shift E";case 161:return "Shift D";case 162:return "Ctrl E";case 163:return "Ctrl D";case 164:return "Alt E";case 165:return "Alt D";}
 return ((Keys)v).ToString();
 }
 static byte[] Wave(int side){
 const int frames=48000;
 using(var ms=new MemoryStream())using(var wr=new BinaryWriter(ms)){
 wr.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));wr.Write(36+frames*4);
 wr.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));wr.Write(16);wr.Write((short)1);wr.Write((short)2);
 wr.Write(frames);wr.Write(frames*4);wr.Write((short)4);wr.Write((short)16);
 wr.Write(System.Text.Encoding.ASCII.GetBytes("data"));wr.Write(frames*4);
 for(int i=0;i<frames;i++){
 double gain=Math.Min(1,Math.Min(i,frames-1-i)/2400.0);
 short v=(short)(2600*gain*Math.Sin(2*Math.PI*440*i/frames));
 wr.Write(side<0?v:(short)0);wr.Write(side>0?v:(short)0);
 }return ms.ToArray();}
 }

 sealed class MicMeter:IDisposable{
 [StructLayout(LayoutKind.Sequential,Pack=2)] struct Format{
 public ushort tag,ch;public uint rate,bytes;public ushort align,bits,extra;}
 [StructLayout(LayoutKind.Sequential)] struct Header{
 public IntPtr data;public uint size,recorded;public IntPtr user;public uint flags,loops;public IntPtr next,reserved;}
 [DllImport("winmm.dll")] static extern int waveInOpen(out IntPtr h,uint device,ref Format format,IntPtr callback,IntPtr instance,uint flags);
 [DllImport("winmm.dll")] static extern int waveInPrepareHeader(IntPtr h,IntPtr p,int n);
 [DllImport("winmm.dll")] static extern int waveInAddBuffer(IntPtr h,IntPtr p,int n);
 [DllImport("winmm.dll")] static extern int waveInStart(IntPtr h);
 [DllImport("winmm.dll")] static extern int waveInReset(IntPtr h);
 [DllImport("winmm.dll")] static extern int waveInUnprepareHeader(IntPtr h,IntPtr p,int n);
 [DllImport("winmm.dll")] static extern int waveInClose(IntPtr h);
 static readonly int size=Marshal.SizeOf(typeof(Header));
 IntPtr handle;
 readonly List<IntPtr> blocks=new List<IntPtr>();
 readonly short[] samples=new short[800];
 static void Check(int rc){if(rc!=0)throw new InvalidOperationException();}
 internal void Start(){
 var fmt=new Format{tag=1,ch=1,rate=16000,bytes=32000,align=2,bits=16};
 Check(waveInOpen(out handle,uint.MaxValue,ref fmt,IntPtr.Zero,IntPtr.Zero,0));
 for(int i=0;i<6;i++){
 var p=Marshal.AllocHGlobal(size+1600);
 Marshal.StructureToPtr(new Header{data=IntPtr.Add(p,size),size=1600},p,false);
 if(waveInPrepareHeader(handle,p,size)!=0){Marshal.FreeHGlobal(p);throw new InvalidOperationException();}
 blocks.Add(p);Check(waveInAddBuffer(handle,p,size));
 }Check(waveInStart(handle));
 }
 internal static int Peak(short[] data,int count){
 int peak=0;for(int i=0;i<count;i++)peak=Math.Max(peak,Math.Abs((int)data[i]));
 return (int)Math.Round(peak*100.0/32768);
 }
 internal int Poll(){
 int value=0;
 foreach(var p in blocks){
 var head=(Header)Marshal.PtrToStructure(p,typeof(Header));
 if((head.flags&1)==0)continue;
 int used=(int)Math.Min(800u,head.recorded/2);
 Marshal.Copy(IntPtr.Add(p,size),samples,0,used);
 value=Math.Max(value,Peak(samples,used));
 Check(waveInAddBuffer(handle,p,size));
 }return value;
 }
 public void Dispose(){
 if(handle==IntPtr.Zero)return;
 waveInReset(handle);
 foreach(var p in blocks)if(waveInUnprepareHeader(handle,p,size)==0)Marshal.FreeHGlobal(p);
 blocks.Clear();Array.Clear(samples,0,samples.Length);waveInClose(handle);handle=IntPtr.Zero;
 }
 }
 void BenchPage(int x,int w,int h){
 bool running=runTime.IsRunning;
 int a=x+24,c=w-48,half=(c-12)/2;
 Box(new Rectangle(x,91,w,h-116),panel,Color.FromArgb(95,gold));
 string title=lab==1?"Polling rate do mouse":lab==2?"Teclas e anti-ghosting":"Áudio estéreo e microfone";
 T(title,a,105,c,40,24,Color.White,true);
 T(lab==1?"Eventos de movimento recebidos pelo Windows. A taxa pode variar com a carga do PC.":lab==2?"Compare as teclas que você segura com as exibidas. Atalhos do Windows podem interferir.":"Usa os dispositivos padrão do Windows. Comece com o volume baixo.",a,148,c,30,14,dim);
 if(lab==3){
 Btn("◀   Esquerdo",a,190,half,()=>StartBench(-1));
 Btn("Direito   ▶",a+half+12,190,half,()=>StartBench(1));
 T("Entrada do microfone",a,248,c-140,34,17,Color.White,true);
 T("Pico   "+maximum+"%",a+c-135,248,135,34,16,gold,true,true);
 for(int i=0;i<50;i++){
 int width=Math.Max(2,c/50-3);
 using(var brush=new SolidBrush(i*2>=volume?Color.FromArgb(40,dim):i>=46?C("FF646A"):i>=36?gold:C("76DFAB")))g.FillRectangle(brush,a+i*c/50,294,width,27);
 }
 T("O microfone só é usado durante o teste. Nenhum áudio é salvo.",a,332,c,30,14,dim);
 }else{
 int col=c/3;
 string[] titles=lab==1?new[]{"Atual","Média","Pico"}:new[]{"Pressionadas","Máximo simultâneo","Teclas testadas"};
 int[] nums=lab==1?new[]{rates.Count==0?0:rates[rates.Count-1],Hz(totalReports,windowStart),peakHz}:new[]{held.Count,maxHeld,tested.Count};
 for(int i=0;i<3;i++){
 T(titles[i],a+i*col,192,col,28,15,dim,true,true);
 T(nums[i]+(lab==1?" Hz":""),a+i*col,220,col,47,29,gold,true,true);}
 int top=284,depth=Math.Min(310,h-435);
 if(lab==1){
 int stride=Math.Max(1,c/41);
 using(var fill=new SolidBrush(gold))for(int j=0;j<rates.Count&&j<41;j++){
 int length=(int)(depth*(double)rates[j]/Math.Max(1,peakHz));
 g.FillRectangle(fill,a+stride*j,top+depth-length,stride-3,length);}
 if(rates.Count==0)T("Mova o mouse continuamente após iniciar.",a,top,c,depth,16,dim,false,true);
 }else{
 int k=0,cols=Math.Max(1,c/104);
 foreach(int key in held){
 if(k/cols*38+34>depth){T("+"+(held.Count-k),a+c-54,top+depth-30,54,30,14,gold,true,true);break;}
 int l=a+k%cols*104,y=top+k/cols*38;
 Box(new Rectangle(l,y,98,33),Color.FromArgb(35,gold),gold);
 T(KeyName(key),l,y,98,33,13,Color.White,true,true);k++;}
 if(k==0)T(running?"Aguardando teclas…":"Experimente W + Shift + Espaço.",a,top,c,depth,16,dim,false,true);
 }}
  if(running&&lab!=2&&tone==null){
 double duration=lab==1?10:20;
 int progress=(int)(c*Math.Min(1,runTime.Elapsed.TotalSeconds/duration));
 using(var brush=new SolidBrush(gold))g.FillRectangle(brush,a,h-143,progress,3);
 }
 T(feedback,a,h-136,c,33,15,gold,false,true);
 Btn(running?"Parar":lab==3?"Testar microfone":lab==2?"Iniciar teste":"Medir por 10 segundos",a+(c-244)/2,h-86,244,delegate{if(running)EndBench("Teste encerrado.");else StartBench(0);},true);
 }
}



