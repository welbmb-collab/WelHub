using System;
using System.Drawing;
partial class Dock{
 [STAThread]public static void TestRender(){
 using(var f=new Dock()){
 var json="[{ 'tag_name':'v2.0-beta19','assets':[{'name':'WelHub-2.0-beta19.zip','browser_download_url':'"+ReleasesUrl+"/download/v2.0-beta19/WelHub-2.0-beta19.zip'}]}]".Replace("'","\"");
 json=json.Replace("'","\"");
 if(Newer(System.Text.Encoding.UTF8.GetBytes(json)).version!=19||Newer(System.Text.Encoding.UTF8.GetBytes(json.Replace("beta19","beta18")))!=null||Newer(System.Text.Encoding.UTF8.GetBytes(json.Replace("github.com","example.org")))!=null)throw new Exception("Release rules");
 using(var pack=new System.IO.MemoryStream()){
 using(var zip=new System.IO.Compression.ZipArchive(pack,System.IO.Compression.ZipArchiveMode.Create,true))
 using(var file=zip.CreateEntry("WelHub.exe").Open()){
 var bytes=System.IO.File.ReadAllBytes(System.Windows.Forms.Application.ExecutablePath);file.Write(bytes,0,bytes.Length);}
 var zipContent=pack.ToArray();var payload=ReadBuild(zipContent,PackageHash(zipContent));bool rejected=false;
 try{ReadBuild(zipContent,"invalid");}catch(System.IO.InvalidDataException){rejected=true;}
 if(!rejected)throw new Exception("Digest");
 var dest=System.IO.Path.GetTempFileName();
 try{var copy=InstallBuild(payload,dest);if(!System.IO.File.Exists(copy)||new System.IO.FileInfo(dest).Length!=payload.Length)throw new Exception("Backup");System.IO.File.Delete(copy);}
 finally{System.IO.File.Delete(dest);}
 Console.WriteLine("Release selection, origin, digest, ZIP and backup OK");}
 if(f.slots.Length!=4||f.slots[3].name!="GameSir")throw new Exception("Filter failed");Console.WriteLine("Migration OK");f.wm=2; if(f.usbChecking)throw new Exception("Premature check");
  f.logRoot=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"WelHubHistoryTest-"+Guid.NewGuid().ToString("N"));
 var moment=DateTime.UtcNow;var aSlot=f.slots[0];var bSlot=f.slots[1];
 f.RecordLevel(aSlot,moment.AddDays(-8),71,moment);
 f.RecordLevel(aSlot,moment.AddMinutes(-1),53,moment);
 f.RecordLevel(aSlot,moment.AddMinutes(-1),53,moment);
 f.RecordLevel(bSlot,moment.AddSeconds(-5),0,moment);
 var folder=f.HistoryDir(aSlot);
 System.IO.File.WriteAllText(System.IO.Path.Combine(folder,"20010101.csv"),"bad");
 System.IO.File.AppendAllText(System.IO.Directory.GetFiles(folder,"*.csv")[0],"bad\r\n");
 f.history.Clear();
 var restored=f.LoadLevels(aSlot,moment);
 if(restored.Count!=2||restored[0].Item2!=71||restored[1].Item2!=53||f.LoadLevels(bSlot,moment)[0].Item2!=0||System.IO.File.Exists(System.IO.Path.Combine(folder,"20010101.csv")))throw new Exception("History");
 Console.WriteLine("History persistence, duplicates, isolation, retention OK");
 f.history.Clear();
 if(Hz(250,.25)!=1000||Hz(2000,.25)!=8000||Hz(0,0)!=0)throw new Exception("Polling");
 if(MicMeter.Peak(new short[]{0,-32768,32767},3)!=100||MicMeter.Peak(new short[]{0,16384},2)!=50)throw new Exception("Peak");
 foreach(int side in new[]{-1,1}){
 var wave=Wave(side);int power=0;
 for(int i=44;i<wave.Length;i+=4){
 if(BitConverter.ToInt16(wave,i+(side<0?2:0))!=0)throw new Exception("Channel leak");
 power+=Math.Abs(BitConverter.ToInt16(wave,i+(side<0?0:2)));}
 if(power==0||wave.Length!=192044)throw new Exception("Tone");}
 f.PressTestKey(87,true);f.PressTestKey(87,true);f.PressTestKey(160,true);f.PressTestKey(32,true);f.PressTestKey(32,false);
 if(f.held.Count!=2||f.maxHeld!=3||f.tested.Count!=3)throw new Exception("Rollover");
 Console.WriteLine("Polling, rollover, stereo isolation and mic peaks OK");
 var handle=f.Handle;
 if(!f.WatchMouse(true)||!f.WatchMouse(false))throw new Exception("Raw Input");
 Console.WriteLine("Raw Input registration and release OK");
 for(int run=0;run<3;run++){
 f.nextInventory=DateTime.MinValue;f.CheckUsb();var clock=System.Diagnostics.Stopwatch.StartNew();
 while(f.usbChecking&&clock.ElapsedMilliseconds<8000){System.Windows.Forms.Application.DoEvents();System.Threading.Thread.Sleep(10);}
 if(!f.usbReady||f.usbChecking)throw new Exception("USB failed");
 if(run==0)foreach(var pair in f.inventory)Console.WriteLine(pair.Key+" "+pair.Value);Console.WriteLine("USB "+run+" count="+f.inventory.Count+" R82HE="+f.keyUsb+" ms="+clock.ElapsedMilliseconds);
 }var pad=f.slots[f.slots.Length-1];pad.category=0;
 foreach(var slot in f.slots)Console.WriteLine(slot.name+" = "+f.Connection(slot));
 var actual=f.inventory;var prevObs=f.observation;
 f.inventory=new System.Collections.Generic.Dictionary<string,string>();
 f.observation=new Presence{sampled=DateTime.UtcNow,noPads=true};
 string pid="VID_3537&PID_2106";
 f.inventory[pid]="";f.readPad=true;
 if(f.Connection(pad)!="OFF")throw new Exception("Idle USB");
 f.SaveLevel(pad,67,DateTime.UtcNow.AddSeconds(-2));
 int testValue;DateTime testAt;
 if(f.ActiveLevel(pad,out testValue,out testAt))throw new Exception("Stale level");
 f.observation.noPads=false;f.observation.pads[pid]="USB";
 if(f.Connection(pad)!="USB")throw new Exception("Cable");
 f.observation.pads[pid]="RX";
 if(f.Connection(pad)!="RX")throw new Exception("Radio");
 f.updated[pad]=DateTime.UtcNow.AddSeconds(-31);
 if(f.ActiveLevel(pad,out testValue,out testAt))throw new Exception("Old battery");
 f.charge.Remove(pad);f.updated.Remove(pad);
 f.usbReady=false;if(f.Connection(pad)!="-")throw new Exception("Failed USB scan");f.usbReady=true;
 if(f.Connection(pad)!="ON")throw new Exception("Radio without percentage");
 f.observation.pads.Clear();f.inventory.Clear();
 f.inventory["VID_ABCD&PID_0042"]="[Gamepad]";
 if(f.Connection(pad)!="-")throw new Exception("Unrelated gamepad");
 f.inventory[pid]="";f.inventory["VID_3537&PID_1098"]="dongle";
 if(f.Connection(pad)!="-")throw new Exception("Ambiguous");
 f.inventory["VID_3837&PID_6011"]="MCHOSE";
 f.inventory["VID_24AE&PID_1416"]="Rapoo";
 f.inventory["VID_3151&PID_502D"]="R82HE";
 if(f.Connection(f.slots[0])!="-"||f.Connection(f.slots[1])!="-"||f.Connection(f.slots[2])!="USB")throw new Exception("RX or keyboard");
 f.monitorUSB=true;f.offlineHead=true;
 if(f.Connection(f.slots[0])!="OFF")throw new Exception("Head off");
 f.offlineHead=false;f.monitorUSB=false;
 if(LocalExecutable(@"\\host\a.exe")||LocalExecutable(@"C:\x.cmd")||LocalExecutable(@"C:\a:bad.exe")||!LocalExecutable(System.Windows.Forms.Application.ExecutablePath))throw new Exception("Path");
 f.inventory=actual;f.observation=prevObs;Console.WriteLine("Presence, freshness and launch tests OK"); f.slots[0].listed=f.slots[1].listed=true;

  bool activePad;var windowsPad=GameSirBattery.WindowsLevel(true,out activePad);
 var local=GameSirBattery.Read(System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"gamesir_connect"));
 int usbPad=Receiver.Nova();
 var chosen=GameSirBattery.ChooseNova(usbPad,local,windowsPad);
 Console.WriteLine("Current USB="+usbPad+" app="+(local==null?"none":local.Level.ToString())+" result="+(chosen==null?"none":chosen.Source+" "+chosen.Level));
 var win=new PadReading{Level=100,At=DateTime.UtcNow,Source="Windows"};
 var app=new PadReading{Level=74,At=DateTime.UtcNow,Source="GameSir Connect"};
 if(GameSirBattery.ChooseNova(-1,app,win)!=app||GameSirBattery.ChooseNova(100,app,win)!=app||GameSirBattery.ChooseNova(73,app,win).Level!=73||GameSirBattery.ChooseNova(-1,null,win)!=null||GameSirBattery.ChooseNova(100,null,win).Level!=100||!GameSirBattery.ChooseNova(255,app,win).Charging)throw new Exception("Nova priority");
 app.At=DateTime.UtcNow.AddMinutes(-6);if(GameSirBattery.ChooseNova(-1,app,win)!=null)throw new Exception("Expired");
 Console.WriteLine("7 Nova checks OK");
 f.readPad=true;f.btEnabled=true;
 var probe=f.slots[0];f.btTimes[probe]=DateTime.UtcNow;f.charge[probe]=47;f.updated[probe]=f.btTimes[probe];f.SaveLevel(probe,91,DateTime.UtcNow,true);
 if(f.charge[probe]!=47||f.CardLevel(probe,47)!=47)throw new Exception("Windows precedence");
 f.ClearBt();f.SaveLevel(probe,91,DateTime.UtcNow,true);if(f.charge[probe]!=91)throw new Exception("Fallback");
 if(Math.Abs(ConvertSense(1,800,800,0,1)-0.314285714)>0.00001)throw new Exception("Sensitivity");
  for(int a=0;a<yaw.Length;a++)for(int b=0;b<yaw.Length;b++){
 double value=ConvertSense(5,800,1600,a,b);
 if(Math.Abs(ConvertSense(value,1600,800,b,a)-5)>1e-8)throw new Exception("Round trip");}
 if(Math.Abs(Distance(1,800,0)-51.95454545)>0.00001||Math.Abs(Fov(90,9.0/16)-58.7155)>0.001||Math.Abs(Distance(30,800,BF6)-21.01)>.02||Allowed(-1,BF6))throw new Exception("Metrics");
 if(Math.Abs(MatchAngle(90,0,5)-106.260205)>0.001||LimitAngle(1,106)!=103||LimitAngle(3,106)!=103||LimitAngle(0,103)!=90)throw new Exception("FOV");
 var sorted=SortedGames();for(int z=1;z<sorted.Length;z++)if(StringComparer.OrdinalIgnoreCase.Compare(gameNames[sorted[z-1]],gameNames[sorted[z]])>=0)throw new Exception("Sort");
 Console.WriteLine("324 round trips + cm, FOV, BF6 OK");
 f.monitorUSB=true;f.headCharging=true;f.directAt[0]=DateTime.UtcNow;
 f.SaveLevel(f.slots[0],56,DateTime.UtcNow,true);f.SaveLevel(f.slots[1],55,DateTime.UtcNow,true);bool connected;var vr=GameSirBattery.WindowsLevel(true,out connected);Console.WriteLine("Windows pad "+connected+" percentage "+(vr==null?"unavailable":vr.Level.ToString()));f.history[f.slots[0]]=new System.Collections.Generic.List<Tuple<DateTime,int>>();for(int q=0;q<=12;q++)f.history[f.slots[0]].Add(Tuple.Create(DateTime.UtcNow.AddMinutes(q-12-(q<6?6:0)),72-q));
  f.slots[2].listed=true;
  if(Axis(short.MinValue)!=-1||Axis(short.MaxValue)!=1||Axis(0)!=0)throw new Exception("Axis");
 if(System.Runtime.InteropServices.Marshal.SizeOf(typeof(PadState))!=16)throw new Exception("XInput layout");
 PadState raw;for(uint p=0;p<4;p++)Console.WriteLine("XInput slot "+p+" result "+ReadX(p,out raw));
 f.drift.Add(new PadState());f.drift.Add(new PadState{lx=-16384,ry=32767});
 if(f.drift.left!=25||f.drift.right!=50||f.drift.maxL!=50||f.drift.maxR!=100)throw new Exception("Drift");
 f.ResetDrift();
 foreach(var dims in new[]{new Size(980,590),new Size(1400,820)}){
 f.WindowState=System.Windows.Forms.FormWindowState.Normal;f.ClientSize=dims;f.ui.Size=dims;f.compact=false;f.Arrange();
 foreach(int pageId in new[]{0,-10,7,6,-12,-13,-14}){
  f.page=pageId;if(pageId==-12)f.graphCursor=new Point(dims.Width-90,dims.Height-112-(dims.Height-432)*4/20);
 if(pageId==-13){
 f.padPage=true;f.userPad=0;f.input=new PadState{lx=4500,ly=3000,rx=-1000,ry=500,lt=88,rt=225,keys=4096|256};
 f.ResetDrift();for(int k=0;k<150;k++)f.drift.Add(new PadState{lx=(short)(200+k),ry=(short)(-440+k)});
 f.resultNote="Teste concluído · 150 amostras";
 using(var b=new Bitmap(dims.Width,dims.Height,System.Drawing.Imaging.PixelFormat.Format24bppRgb))using(var c=Graphics.FromImage(b)){f.Render(f.ui,new System.Windows.Forms.PaintEventArgs(c,new Rectangle(Point.Empty,dims)));b.Save("Pad"+dims.Width+".png");}
 f.padPage=false;f.userPad=-1;
 for(int l=1;l<=3;l++){f.lab=l;
 using(var b=new Bitmap(dims.Width,dims.Height,System.Drawing.Imaging.PixelFormat.Format24bppRgb))using(var c=Graphics.FromImage(b)){f.Render(f.ui,new System.Windows.Forms.PaintEventArgs(c,new Rectangle(Point.Empty,dims)));b.Save("Bench"+l+"-"+dims.Width+".png");}}
 f.lab=0;
 }
 using(var image=new Bitmap(dims.Width,dims.Height,System.Drawing.Imaging.PixelFormat.Format24bppRgb))using(var c=Graphics.FromImage(image)){
 f.Render(f.ui,new System.Windows.Forms.PaintEventArgs(c,new Rectangle(Point.Empty,dims)));
 image.Save("Screen"+pageId+"-"+dims.Width+".png");if(pageId==-14){for(int toolId=1;toolId<=4;toolId++){f.tool=toolId;f.Render(f.ui,new System.Windows.Forms.PaintEventArgs(c,new Rectangle(Point.Empty,dims)));image.Save("Tool"+toolId+"-"+dims.Width+".png");}f.tool=0;}}
 }}
 using(var bm=new Bitmap(998,350))using(var ctx=Graphics.FromImage(bm)){
 ctx.Clear(Color.FromArgb(22,22,24));int x=10;
 for(int i=0;i<3;i++){f.wm=i;var state=ctx.Save();ctx.TranslateTransform(x,(350-f.WidgetSize().Height)/2);f.DrawWidget(ctx,1);ctx.Restore(state);x+=f.WidgetSize().Width+18;}
 bm.Save("Widgets.png");}
 for(int q=0;q<8;q++){f.AddSlot("Mouse "+q,@"C:\mouse"+q+".exe");f.slots[f.slots.Length-1].category=0;}if(f.VisibleWidgets().Count!=11)throw new Exception("Widget list");Console.WriteLine("11 devices OK");for(int i=0;i<3;i++)for(int m=1;m<=7;m++)for(int j=0;j<3;j++){f.wm=i;f.mask=m;f.theme=j;using(var bm=new Bitmap(600,600))using(var ctx=Graphics.FromImage(bm))f.DrawWidget(ctx,1.5f);}
 Console.WriteLine("63 renders OK");
 }
 }
}
class PreviewEntry{[STAThread]static void Main(){Dock.TestRender();}}

























