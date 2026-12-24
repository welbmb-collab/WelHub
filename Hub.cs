using System;
using System.IO;
using System.Drawing;
using System.Diagnostics;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Text;
using I=System.IntPtr;
partial class Dock : Form {
 [DllImport(U)] static extern bool RedrawWindow(I h,I rect,I region,int flags);
 static bool elevated=new System.Security.Principal.WindowsPrincipal(System.Security.Principal.WindowsIdentity.GetCurrent()).IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
 
 const string U="user32.dll";
 [DllImport(U)] static extern bool SetProcessDPIAware();
 [DllImport(U)] static extern bool IsWindow(I h);
 [DllImport(U)] static extern bool IsWindowVisible(I h);
 [DllImport(U)] static extern bool IsIconic(I h);
 [DllImport(U)] static extern bool IsZoomed(I h);
 [DllImport(U)] static extern bool ShowWindow(I h,int n);
 [DllImport(U)] static extern bool SetForegroundWindow(I h);
 [DllImport(U)] static extern I GetParent(I h);
 [DllImport(U,SetLastError=true)] static extern I SetParent(I h,I p);
 [DllImport(U)] static extern int GetWindowLong(I h,int n);
 [DllImport(U,SetLastError=true)] static extern int SetWindowLong(I h,int n,int v);
 [DllImport(U)] static extern bool SetWindowPos(I h,I z,int x,int y,int w,int a,int f);
 [DllImport(U)] static extern int GetWindowThreadProcessId(I h,out int p);
 [DllImport(U)] static extern bool GetWindowRect(I h,out R r);
 [DllImport(U,CharSet=CharSet.Unicode)] static extern int GetWindowText(I h,StringBuilder b,int n);
 delegate bool EnumProc(I h,I l);
 [DllImport(U)] static extern bool EnumWindows(EnumProc cb,I l);
 [DllImport("kernel32")] static extern I OpenProcess(int a,bool b,int id);
 [DllImport("kernel32")] static extern bool CloseHandle(I h);
 [DllImport("kernel32",CharSet=CharSet.Unicode)] static extern bool QueryFullProcessImageName(I p,int f,StringBuilder b,ref int l);
 struct R {public int x,y,r,b; public int W{get{return r-x;}} public int H{get{return b-y;}}}
 [DllImport(U)] static extern bool IsChild(I p,I w);
 class Slot { public int category; public bool listed=true; public int symbol,cover; public Bitmap badge; public bool checkedIcon; public void ClearBadge(){if(badge!=null)badge.Dispose();badge=null;checkedIcon=false;}
 public string name,path,msg="Pronto para abrir";
 public I h; public int style,restore,pid; public R r; public bool linked,waiting,denied; public int ex; public DateTime until;
 class Surface:Panel{public Surface(){DoubleBuffered=true;ResizeRedraw=true;}}
 public Panel host=new Surface(); 
 public Slot(string n,string p){name=n;path=Environment.ExpandEnvironmentVariables(p);}
 public bool Alive(){int p;return IsWindow(h)&&GetWindowThreadProcessId(h,out p)!=0&&p==pid;}
 public bool starting,scanning,fromButton,closing;
  public int generation;
 public bool reopen,queuedMini,replacement;
 public I candidate;
  public DateTime settle,verify,watchUntil,probeAt;
 public bool headset,probing;
 public int repairs;
 public int retries;
 public bool Spotify{get{return Path.GetFileName(path).Equals("Spotify.exe",StringComparison.OrdinalIgnoreCase)||name.Equals("Spotify",StringComparison.OrdinalIgnoreCase);}}
 public I Find(bool includeTray=false){
 I best=I.Zero; long score=0;
 EnumWindows(delegate(I w,I l){
 bool visible=IsWindowVisible(w);
 if((!visible&&!includeTray)||GetParent(w)!=I.Zero)return true;
 int id;GetWindowThreadProcessId(w,out id);
 I ph=OpenProcess(4096,false,id);if(ph==I.Zero)return true;
 var b=new StringBuilder(2048);int len=b.Capacity;
 bool ok=QueryFullProcessImageName(ph,0,b,ref len);CloseHandle(ph);
 if(!ok||!String.Equals(b.ToString(),path,StringComparison.OrdinalIgnoreCase))return true;
 R box;GetWindowRect(w,out box);b.Clear();GetWindowText(w,b,2048);
 long s=(long)box.W*box.H;
 bool title=b.ToString().IndexOf(name,StringComparison.OrdinalIgnoreCase)>=0||(headset&&b.ToString().IndexOf("MCHOSE",StringComparison.OrdinalIgnoreCase)>=0);
 if(!visible&&!(w==h&&id==pid)&&!Spotify&&(!title||box.W<500||box.H<300))return true;if(!visible&&w==h&&id==pid)s+=80000000;
 if(headset&&!IsIconic(w)&&(box.W<550||box.H<340))return true;if(title)s+=100000000;if(Spotify&&!IsIconic(w)&&(box.W<500||box.H<300||!IsWindowEnabled(w)))return true;if(!visible&&Spotify&&w!=h&&b.Length==0)return true;if(Spotify&&w==h&&id==pid)s+=50000000;
 if(visible)s+=200000000;
 if(s>score && (IsIconic(w)|| (box.W>=350&&box.H>=220))){score=s;best=w;}
 return true;},I.Zero);return best;
 }
 [DllImport(U,ExactSpelling=true,SetLastError=true)] static extern I SetWindowLongPtrW(I h,int index,I value);
 [DllImport(U)] static extern I GetWindow(I h,int cmd);
 [DllImport("gdi32.dll")] static extern I CreateRectRgn(int a,int b,int c,int d);
 [DllImport("gdi32.dll")] static extern bool DeleteObject(I obj);
 [DllImport("gdi32.dll")] static extern int CombineRgn(I dest,I a,I b,int op);
 [DllImport(U)] static extern int SetWindowRgn(I w,I region,bool redraw);
 [DllImport(U)] static extern int GetWindowRgn(I w,I region);
 // A HUB renders in a separate native window. During a system move/size
 // loop keep the visible panel inside the form, then realign only once.
 [DllImport(U)] public static extern I WindowFromPoint(Point pt);
 [DllImport(U)] public static extern I GetAncestor(I w,int flag);
 [DllImport(U)] static extern I GetDC(I w);
 [DllImport(U)] static extern int ReleaseDC(I w,I dc);
 [DllImport("gdi32.dll")] static extern bool BitBlt(I dst,int x,int y,int width,int height,I src,int sx,int sy,uint flags);
 public bool dragging;
 Bitmap still;
 bool CanCopy(Rectangle rect){
 if(!SystemInformation.VirtualScreen.Contains(rect)||rect.Width<16||rect.Height<16||
    (long)rect.Width*rect.Height>20000000)return false;
 for(int i=0;i<5;i++)for(int j=0;j<4;j++){
 var p=new Point(rect.Left+(2*i+1)*rect.Width/10,rect.Top+(2*j+1)*rect.Height/8);
 if(GetAncestor(WindowFromPoint(p),2)!=h)return false;
 }
 return true;
 }
 public void BeginDrag(){
 if(dragging||!native||!pinned||!linked||hidden||!frame.Visible||!Alive()||!IsWindowVisible(h))return;
 var box=host.RectangleToScreen(host.ClientRectangle);
 R rect;if(!GetWindowRect(h,out rect))return;
 var part=Rectangle.Intersect(box,Rectangle.FromLTRB(rect.x,rect.y,rect.r,rect.b));
 dragging=true;
 try{
 if(CanCopy(part)){
 still=new Bitmap(box.Width,box.Height,System.Drawing.Imaging.PixelFormat.Format32bppRgb);
 using(var g=Graphics.FromImage(still)){
 g.Clear(host.BackColor);
 I source=GetDC(I.Zero);
 try{
 I target=g.GetHdc();
 try{if(source==I.Zero||!BitBlt(target,part.Left-box.Left,part.Top-box.Top,part.Width,part.Height,source,part.Left,part.Top,0x40CC0020))throw new InvalidOperationException();}
 finally{g.ReleaseHdc(target);}
 }finally{if(source!=I.Zero)ReleaseDC(I.Zero,source);}
 }
 host.BackgroundImageLayout=ImageLayout.Stretch;
 host.BackgroundImage=still;
 host.Refresh();
 }
 }catch(Exception){DropImage();}
 if(Spotify){Park();Clip(Rectangle.Empty);}else if(!Clip(Rectangle.Empty))Park();
 }
 void DropImage(){
 if(still!=null){host.BackgroundImage=null;still.Dispose();still=null;}
 }
 public void EndDrag(bool restore){
 if(!dragging)return;
 dragging=false;
 try{if(restore&&linked&&Alive()){Fit();if(lastClip==Rectangle.Empty)Clip(null);}}
 finally{DropImage();}
 }
 public bool native,pinned,original,hidden,updating;
 I savedRegion;
 Rectangle? lastClip;
 public Panel frame=new Panel();
 public HScrollBar sx=new HScrollBar();
 public VScrollBar sy=new VScrollBar();
 public void Setup(){
 frame.Controls.AddRange(new Control[]{host,sx,sy});
 frame.Dock=DockStyle.Fill;
 sx.Visible=sy.Visible=false;
 sx.ValueChanged+=delegate{Fit();};sy.ValueChanged+=delegate{Fit();};
 frame.Resize+=delegate{Fit();};
 }
 void RememberShape(){
 savedRegion=CreateRectRgn(0,0,0,0);
 if(GetWindowRgn(h,savedRegion)==0){DeleteObject(savedRegion);savedRegion=I.Zero;}
 }
 [DllImport("gdi32.dll")] static extern I CreateRoundRectRgn(int l,int t,int r,int b,int ew,int eh);
 bool Clip(Rectangle? clip){
 if(lastClip==clip)return true;
 I region=I.Zero;
 if(clip.HasValue){
 var c=clip.Value;
 region=c.IsEmpty?CreateRectRgn(0,0,0,0):CreateRoundRectRgn(c.Left,c.Top,c.Right+1,c.Bottom+1,23,23);
 if(savedRegion!=I.Zero)CombineRgn(region,region,savedRegion,1);
 }else if(savedRegion!=I.Zero){
 region=CreateRectRgn(0,0,0,0);CombineRgn(region,savedRegion,I.Zero,5);
 }
 if(SetWindowRgn(h,region,true)==0){if(region!=I.Zero)DeleteObject(region);return false;}
 lastClip=clip;return true;
 }
 public void Park(){
 if(!native||!linked||!Alive())return;
 hidden=true;
 if((GetWindowLong(h,-16)&0x10000000)!=0)ShowWindow(h,0);
 }
 public bool Unpin(bool keepHidden=false){
 EndDrag(false);
 if(Alive()){
 if(pinned){
 SetWindowLongPtrW(h,-8,I.Zero);
 if(GetWindow(h,4)==host.FindForm().Handle)return false;
 }
 Clip(null);
 SetWindowPos(h,I.Zero,r.x,r.y,r.W,r.H,keepHidden?0x94:0x54);
 if(!keepHidden&&restore!=1)ShowWindow(h,restore);
 }
 if(savedRegion!=I.Zero){DeleteObject(savedRegion);savedRegion=I.Zero;}
 pinned=hidden=false;lastClip=null;
 return true;
 }
 static void Range(ScrollBar bar,int content,int page){
 bar.Maximum=Math.Max(0,content-1);bar.LargeChange=Math.Max(1,page);
 bar.SmallChange=36;bar.Value=Math.Min(bar.Value,Math.Max(0,content-page));
 }
 public void PositionNative(bool activate){Fit();if(activate&&pinned&&!hidden)SetForegroundWindow(h);}
 // Follow only the embedded M HUB window, keeping every manufacturer control clickable.
 delegate void WinEvent(I hook,uint ev,I window,int obj,int child,uint thread,uint time);
 [DllImport(U)] static extern I SetWinEventHook(uint first,uint last,I mod,WinEvent cb,uint process,uint thread,uint flags);
 [DllImport(U)] static extern bool UnhookWinEvent(I hook);
 [DllImport(U)] static extern bool PostMessage(I w,int msg,I wp,I lp);
 I positionHook,moveHook;
 WinEvent handler;
 Point anchor;Size anchoredSize;
 bool anchored,correcting;
 public void StopLock(){
 anchored=false;
 if(positionHook!=I.Zero)UnhookWinEvent(positionHook);
 if(moveHook!=I.Zero)UnhookWinEvent(moveHook);
 positionHook=moveHook=I.Zero;
 }
 void LockWindow(){
 StopLock();if(name!="M HUB"&&!Spotify)return;
 handler=delegate(I hook,uint ev,I win,int obj,int child,uint thread,uint time){
 if(win!=h||!linked||!anchored||updating||correcting||host.IsDisposed||!host.Visible)return;
 if(ev==10){PostMessage(win,31,I.Zero,I.Zero);return;}
 if(obj==0&&child==0){if(native&&Spotify){if(!dragging&&!hidden&&IsWindowVisible(h)&&GetWindow(h,4)==host.FindForm().Handle)Fit();}else Align();}
 };
 positionHook=SetWinEventHook(0x800B,0x800B,I.Zero,handler,(uint)pid,0,0);
 moveHook=SetWinEventHook(10,10,I.Zero,handler,(uint)pid,0,0);
 }
 public void Align(){
 if(native||!anchored||!linked||updating||correcting||!host.Visible||!Alive()||GetParent(h)!=host.Handle||IsIconic(h)||host.FindForm().WindowState==FormWindowState.Minimized)return;
 R rr;if(!GetWindowRect(h,out rr))return;
 Point dest=host.PointToScreen(anchor);
 bool resize=Spotify&&(rr.W!=anchoredSize.Width||rr.H!=anchoredSize.Height);if(!resize&&rr.x==dest.X&&rr.y==dest.Y)return;if(IsHungAppWindow(h))return;
 correcting=true;
 try{SetWindowPos(h,I.Zero,anchor.X,anchor.Y,anchoredSize.Width,anchoredSize.Height,resize?0x14:0x15);}
 finally{correcting=false;}
 }
 public void Fit(){
 if(dragging||updating||!linked||!Alive()||IsHungAppWindow(h))return;
 var f=frame.FindForm();
 if(f==null||f.Disposing)return;
 if(!frame.Visible||f.WindowState==FormWindowState.Minimized){Park();return;}
 int w=frame.ClientSize.Width,a=frame.ClientSize.Height;
 if(w<100||a<100)return;
 updating=true;
 try{
 if(native&&pinned&&GetWindow(h,4)!=f.Handle)pinned=false;if(native&&!pinned){
 SetWindowLongPtrW(h,-8,f.Handle);
 int error=Marshal.GetLastWin32Error();
 pinned=GetWindow(h,4)==f.Handle;
 if(!pinned){Unpin();linked=false;denied=error==5;msg="Não foi possível fixar a janela.";return;}
 }
 if(native&&(IsIconic(h)||IsZoomed(h)))ShowWindow(h,9);
 int minW=Math.Min(r.W,Spotify?720:native?1310:1360),minH=Math.Min(r.H,Spotify?470:native?820:760);
 int availW=w,availH=a;
 if(a<minH)availW-=SystemInformation.VerticalScrollBarWidth;
 if(availW<minW)availH-=SystemInformation.HorizontalScrollBarHeight;
 if(availH<minH)availW=w-SystemInformation.VerticalScrollBarWidth;
 int tw=original?r.W:Math.Max(minW,availW),th=original?r.H:Math.Max(minH,availH);
 R now;GetWindowRect(h,out now);
 if(now.W!=tw||now.H!=th){
 SetWindowPos(h,I.Zero,0,0,tw,th,0x16);
 GetWindowRect(h,out now);
 }
 int cw=now.W,ch=now.H;
 int bw=SystemInformation.VerticalScrollBarWidth,bh=SystemInformation.HorizontalScrollBarHeight;
 bool hor=cw>w,ver=ch>a;
 if(ver&&cw>w-bw)hor=true;
 if(hor&&ch>a-bh)ver=true;
 if(ver)w-=bw;if(hor)a-=bh;
 host.SetBounds(0,0,w,a);
 sx.SetBounds(0,a,w,bh);sy.SetBounds(w,0,bw,a);
 sx.Visible=hor;sy.Visible=ver;
 Range(sx,cw,w);Range(sy,ch,a);
 int dx=Math.Max(0,(w-cw)/2)-sx.Value,dy=Math.Max(0,(a-ch)/2)-sy.Value;
 Point target=new Point(dx,dy);
 if(name=="M HUB"||Spotify){anchor=target;anchoredSize=new Size(cw,ch);anchored=true;}
 if(native){
 target=host.PointToScreen(target);
 Rectangle? cut=null;
 cut=new Rectangle(-Math.Min(dx,0),-Math.Min(dy,0),Math.Min(w,cw),Math.Min(a,ch));
 if(lastClip==Rectangle.Empty||hidden){SetWindowPos(h,I.Zero,target.X,target.Y,0,0,0x15);GetWindowRect(h,out now);}
 if(!Clip(cut)){Park();msg="Maximize o WelHub para exibir o A HUB.";return;}
 }
 Point screen=native?target:host.PointToScreen(target);
 if(now.x!=screen.X||now.y!=screen.Y||hidden||!IsWindowVisible(h)){
 SetWindowPos(h,I.Zero,target.X,target.Y,0,0,0x51);
 }
 hidden=false;
 msg=hor||ver?"Use as barras para acessar toda a janela":native?"Modo nativo":"Integrado";
 }finally{updating=false;}
 } public void Attach(I w){
  if(!IsWindow(w)||IsHungAppWindow(w)){waiting=false;msg="Janela indisponível. Tente reconectar.";return;}
 EndDrag(false);StopLock();anchored=hidden=updating=correcting=false;
 original=false;sx.Value=sy.Value=0;
 waiting=denied=false;h=w;GetWindowThreadProcessId(h,out pid);
 restore=IsIconic(h)?2:IsZoomed(h)?3:1;
 if(restore!=1)ShowWindow(h,9);else if(!IsWindowVisible(h))ShowWindow(h,4);
 if(fromButton&&restore==2)restore=1;
 GetWindowRect(h,out r);style=GetWindowLong(h,-16);ex=GetWindowLong(h,-20);
 native=name=="A HUB"||Spotify;
 if(native){RememberShape();linked=true;if(Spotify)LockWindow();msg="Janela pronta";PositionNative(!fromButton);return;}
 ShowWindow(h,0);SetWindowLong(h,-20,(ex&~0x40000)|0x80);int child=(style&~unchecked((int)0x80CF0000))|0x40000000;
 I parent=host.Handle;
 int err=0;
 int prev=SetWindowLong(h,-16,child);
 if(prev==0)err=Marshal.GetLastWin32Error();
 bool changed=(GetWindowLong(h,-16)&0x40000000)!=0;
 if(changed){
 I old=SetParent(h,parent);
 err=old==I.Zero?Marshal.GetLastWin32Error():0;
 }
 linked=changed&&GetParent(h)==parent&&IsChild(parent,h);
 if(!linked){
 if(GetParent(h)==parent||IsChild(parent,h))SetParent(h,I.Zero);
 if(GetWindowLong(h,-16)!=style)SetWindowLong(h,-16,style);SetWindowLong(h,-20,ex);ShowWindow(h,restore);
 denied=err==5;
 msg=denied?(elevated?"Acesso negado mesmo no modo administrador.":"Acesso negado (5). Clique em Administrador para reconectar os programas abertos."):(err!=0?"Falha de integração do Windows ("+err+").":"A janela recusou a integração. Restaure o aplicativo e tente novamente.");
 return;
 } ShowWindow(h,4);LockWindow();Fit();
 }
 public bool Release(bool keepHidden=false){
 StopLock();
 watchUntil=DateTime.MinValue;probing=false;generation++;starting=scanning=fromButton=reopen=false;candidate=I.Zero;verify=DateTime.MinValue;
 if(native){linked=false;if(!Unpin(keepHidden)){linked=true;return false;}native=waiting=denied=false;msg="Janela externa";return true;}
 if(linked&&Alive()){
 SetParent(h,I.Zero);if(GetParent(h)==host.Handle||IsChild(host.Handle,h))return false;
 SetWindowLong(h,-16,style);
 if(GetWindowLong(h,-20)!=ex)SetWindowLong(h,-20,ex);
 SetWindowPos(h,I.Zero,r.x,r.y,r.W,r.H,0x34);ShowWindow(h,keepHidden?0:restore);
 }
 linked=denied=waiting=false;msg="Janela externa";return true;
 }
 } Slot[] slots={new Slot("M HUB",@"%ProgramFiles%\M HUB\MCHOSE HUB.exe"),new Slot("A HUB",@"%ProgramFiles%\A HUB\A HUB.exe"),new Slot("Attack Shark",@"%USERPROFILE%\AppData\Local\Programs\Attack Shark Driver v4\Attack Shark Driver v4.exe")};
 int current=1,theme;
 Slot S{get{return slots[current];}}
 Timer poll=new Timer();
 Canvas empty=new Canvas();
 Panel area=new Panel();
 void SelectSlot(int i){Go(i+1);} // Execute installed apps in the interactive Explorer session when WelHub is elevated.
 static bool LocalExecutable(string file){
 try{
 if(String.IsNullOrWhiteSpace(file)||file.Length<7||!Char.IsLetter(file[0])||file[1]!=':'||file[2]!=Path.DirectorySeparatorChar||file.IndexOf(':',2)>=0)return false;
 return String.Equals(Path.GetExtension(file),".exe",StringComparison.OrdinalIgnoreCase)
 &&new DriveInfo(Path.GetPathRoot(file)).DriveType!=DriveType.Network;
 }catch(Exception){return false;}
 }
 static void Launch(string file,bool minimized){
 if(!LocalExecutable(file))throw new InvalidOperationException("Selecione um executável .exe em um disco local.");
 if(!File.Exists(file))throw new FileNotFoundException("Executável não encontrado. Verifique a instalação.");
 string folder=Path.GetDirectoryName(file);
 if(!elevated){
 using(Process p=Process.Start(new ProcessStartInfo(file){WorkingDirectory=folder,UseShellExecute=true,WindowStyle=minimized?ProcessWindowStyle.Minimized:ProcessWindowStyle.Normal})){}
 return;
 }
 dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
 dynamic windows=shell.Windows();
 object desktop=0,emptyArg=Type.Missing;
 int hwnd=0;
 dynamic app=null;
 try{
 dynamic view=windows.FindWindowSW(ref desktop,ref emptyArg,8,out hwnd,1);
 if(view!=null)app=view.Document.Application;
 }catch{}
 if(app==null){
 foreach(dynamic item in windows){
 try{
 if(String.Equals((string)item.FullName,Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"),StringComparison.OrdinalIgnoreCase)){
 app=item.Document.Application;break;
 }
 }catch{}
 }
 }
 if(app==null)throw new InvalidOperationException("Abra uma pasta no Explorador e clique em Abrir os 3 minimizados.");
 app.ShellExecute(file,"",folder,"open",minimized?7:1);
 }
 void StartSlot(Slot s,bool embed,bool minimized=false,bool scanOnly=false){
  if(s.closing){
 if(embed&&!scanOnly){s.reopen=true;s.queuedMini=minimized;s.msg="Reabertura agendada…";}
 return;}
 CheckLink(s);
 if(s.linked||s.starting||s.waiting)return;
  s.headset=s==slots[0];
 if(s.headset&&embed){s.watchUntil=DateTime.UtcNow.AddSeconds(60);s.repairs=0;s.probeAt=DateTime.MinValue;}
 s.fromButton=minimized;s.denied=false;s.replacement=false;s.retries=0;s.candidate=I.Zero;
 I win=s.Find(embed||minimized);
 if(win!=I.Zero){
 if(embed){
 if(Device&&s==S){empty.Visible=false;s.frame.Visible=true;s.frame.BringToFront();}
  if(s.Spotify||!IsWindowVisible(win)||IsIconic(win)){
 if(!IsWindowVisible(win))ShowWindowAsync(win,4);if(IsIconic(win))ShowWindowAsync(win,9);
 s.waiting=true;s.candidate=win;s.settle=DateTime.UtcNow.AddMilliseconds(s.Spotify?650:280);
 s.until=DateTime.UtcNow.AddSeconds(12);s.msg="Restaurando a janela…";return;
 }
 Bind(s,win);
 }else{ShowWindow(win,9);SetForegroundWindow(win);s.msg="Janela externa";}
 return;
 }
 if(scanOnly){s.watchUntil=DateTime.MinValue;s.msg="Use Integrar para iniciar este programa.";return;}
 int ticket=++s.generation;
 string file=s.path;
 s.starting=s.waiting=true;s.msg="Iniciando…";
 var launchThread=new System.Threading.Thread(delegate(){
 string failure=null;
 try{Launch(file,minimized);}catch(Exception e){failure=e.Message;}
 try{
 BeginInvoke(new Action(delegate{
 if(IsDisposed||s.generation!=ticket)return;
 s.starting=false;
 s.waiting=failure==null&&embed;if(failure!=null&&s.category==2&&!minimized)MessageBox.Show(this,failure,"WelHub");
 s.msg=failure??(embed?"Aguardando a janela…":"Aberto em modo externo");
 s.until=DateTime.UtcNow.AddSeconds(45);
 RefreshState();
 }));
 }catch(InvalidOperationException){}
 });
 launchThread.IsBackground=true;launchThread.SetApartmentState(System.Threading.ApartmentState.STA);launchThread.Start();
 }
 [DllImport(U)]static extern bool ShowWindowAsync(I win,int cmd);
 void Bind(Slot s,I win){
 s.candidate=I.Zero;
 s.Attach(win);
 if(s.linked){
 s.verify=DateTime.UtcNow.AddSeconds(s.headset?9:s.Spotify?8:4);if(s.headset)s.watchUntil=DateTime.UtcNow.AddSeconds(45);
 RefreshState();s.Fit();
 }else if(!s.denied&&s.retries++<2){
 s.waiting=true;s.until=DateTime.UtcNow.AddSeconds(6);s.msg="Revalidando janela…";
 }
 }
 void Scan(Slot s){
 if(s.scanning||s.starting||s.closing)return;
 if(DateTime.UtcNow>s.until){s.waiting=false;s.msg="Janela indisponível. Verifique a bandeja do Windows.";return;}
 s.scanning=true;
 int ticket=s.generation;bool tray=!s.replacement;
 System.Threading.ThreadPool.QueueUserWorkItem(delegate{
 I found=I.Zero;
 try{found=s.Find(tray);}catch{}
 try{BeginInvoke(new Action(delegate{
 if(IsDisposed||ticket!=s.generation)return;
 s.scanning=false;
 if(!s.waiting||found==I.Zero||!IsWindow(found))return;
  if(s.candidate!=found){s.candidate=found;s.settle=DateTime.UtcNow.AddMilliseconds(s.Spotify?600:250);if(s.Spotify&&(!IsWindowVisible(found)||IsIconic(found)))ShowWindowAsync(found,9);return;}
 if(DateTime.UtcNow<s.settle||IsHungAppWindow(found)||!IsWindowEnabled(found))return;
 Bind(s,found);RefreshState();
 }));}catch(InvalidOperationException){}
 });
 }
 void InspectHeadset(Slot s){
 if(!s.headset||s.denied||s.closing||s.starting||s.waiting||s.probing||s.repairs>=4||DateTime.UtcNow>s.watchUntil||DateTime.UtcNow<s.probeAt)return;
 s.probeAt=DateTime.UtcNow.AddMilliseconds(s.linked?1400:500);
 int gen=s.generation;s.probing=true;
 System.Threading.ThreadPool.QueueUserWorkItem(delegate{
 I found=I.Zero;try{found=s.Find(false);}catch{}
 try{BeginInvoke(new Action(delegate{
 if(IsDisposed||s.generation!=gen)return;
 s.probing=false;
 if(s.closing||s.waiting||s.starting||found==I.Zero||!IsWindowVisible(found)||GetParent(found)!=I.Zero||IsHungAppWindow(found)||!IsWindowEnabled(found))return;
 if(s.linked&&s.h==found)return;
 R bounds;if(!GetWindowRect(found,out bounds)||(!IsIconic(found)&&(bounds.W<550||bounds.H<340)))return;
 if(s.linked){
 if(s.Alive()&&(!IsWindowEnabled(s.h)||IsHungAppWindow(s.h)))return;
 if(!s.Release(true))return;
 }
 s.repairs++;s.fromButton=true;s.retries=0;s.replacement=true;
 s.candidate=found;s.settle=DateTime.UtcNow.AddMilliseconds(180);s.waiting=true;
 s.until=DateTime.UtcNow.AddSeconds(6);s.watchUntil=DateTime.UtcNow.AddSeconds(30);
 s.msg="Reconectando M HUB…";RefreshState();
 }));}catch(InvalidOperationException){}
 });
 }
 void CheckLink(Slot s){
 bool before=s.linked;DateTime limit=s.watchUntil;
 ValidateLink(s);
 if(s.headset&&before&&!s.linked&&!s.closing){
 s.watchUntil=DateTime.UtcNow.AddSeconds(30);s.probeAt=DateTime.MinValue;
 if(limit<DateTime.UtcNow)s.repairs=0;
 }
 }
 void ValidateLink(Slot s){
 if(!s.linked||s.updating||s.dragging)return;
 if(!s.Alive()){s.Release();s.msg="Janela fechada. Clique em Abrir.";return;}
 if(IsHungAppWindow(s.h))return;
 int style=GetWindowLong(s.h,-16);
 if(!s.native&&(GetParent(s.h)!=s.host.Handle||(style&0x40000000)==0)){
 if(s.Release()){s.msg="A janela mudou. Clique em Reconectar.";if(s.Spotify&&s.retries++<3){s.replacement=true;s.waiting=true;s.until=DateTime.UtcNow.AddSeconds(5);s.msg="Restaurando Spotify…";}}
 return;
 }
 if(!s.native){
 int ex=GetWindowLong(s.h,-20);
 if((ex&0x40000)!=0)SetWindowLong(s.h,-20,(ex&~0x40000)|0x80);
 }
 if((s.headset||s.Spotify)&&!s.hidden&&IsIconic(s.h)){ShowWindowAsync(s.h,9);return;}if((!s.native||!s.hidden)&&((style&0x10000000)==0||IsIconic(s.h))){
 bool hide=(style&0x10000000)==0;
 if(s.Release(hide)){
 if(hide&&s.Alive())ShowWindow(s.h,0);
 s.msg="Janela recolhida. Clique em Abrir para reconectar.";}
 }
 }
 void Connect(){foreach(var s in slots)if(s.listed&&s.category!=2)StartSlot(s,true,false,true);RefreshState();S.Fit();}
 void OpenThree(){OpenThree(false);}
 void OpenThree(bool startup){
 Tick();
 for(int i=0;i<(startup?3:slots.Length);i++)if(slots[i].listed&&slots[i].category!=2&&(!startup||!OnDemand(slots[i])))StartSlot(slots[i],true,true);
 RefreshState();S.Fit();
 } void Tick(){CheckUsb();TrackLevels();if(page<=-10&&Visible)ui.Invalidate();if(bar!=null&&bar.Visible)bar.Invalidate();BatteryTray();ScanVisibleMouse();

 foreach(var s in slots){
 if(s.closing&&(!s.Alive()||DateTime.UtcNow>s.until)){
 if(s.reopen){
 if(s.Alive()&&IsWindowVisible(s.h)&&!IsWindowEnabled(s.h)){s.reopen=s.closing=false;s.msg="Verifique o diálogo do aplicativo.";continue;}
 s.reopen=s.closing=false;StartSlot(s,true,s.queuedMini);continue;
 }
 s.closing=false;s.msg=!s.Alive()?"Janela fechada. Clique em Abrir.":IsWindowVisible(s.h)?"Fechamento pendente. Verifique o aplicativo.":"Janela recolhida. O aplicativo pode estar na bandeja.";
 }
 bool wasLinked=s.linked&&(!s.Alive()||(!s.native&&GetParent(s.h)!=s.host.Handle));DateTime verify=s.verify;bool mini=s.fromButton;
 CheckLink(s);
 if(s.headset)InspectHeadset(s);if(!s.headset&&wasLinked&&!s.linked&&!s.waiting&&DateTime.UtcNow<verify&&s.retries++<2&&!s.closing){
 s.replacement=true;s.fromButton=mini;s.waiting=true;s.until=DateTime.UtcNow.AddSeconds(4);s.msg="Procurando a janela substituta…";
 }
 if(s.linked&&IsHungAppWindow(s.h))continue;
 if(s.native&&s.linked&&s.dragging&&s.Spotify&&IsWindowVisible(s.h))s.Park();if(s.native&&s.linked&&!s.dragging){if(Visible&&Device&&s==S&&WindowState!=FormWindowState.Minimized)s.Fit();else if(!s.hidden||IsWindowVisible(s.h))s.Park();} if(s.waiting)Scan(s);
 if(Visible&&s.linked&&Device&&s==S&&(s.headset||s.Spotify))s.Align();
 }
 RefreshState();
 }
 void RestartAdmin(){
 if(elevated)return;
 try{
 Process.Start(new ProcessStartInfo(Application.ExecutablePath,"--conectar"){UseShellExecute=true,Verb="runas"});
 ExitNow();
 }catch(Exception e){MessageBox.Show(e.Message);}
 }
}


























