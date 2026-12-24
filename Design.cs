using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.Win32;
using System.Reflection;
partial class Dock{
 [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
 static extern int DwmSetWindowAttribute(IntPtr w,int attr,ref int val,int size);
 void Caption(){
 if(!IsHandleCreated||theme<0||theme>2)return;
 int dark=1,fill=ColorTranslator.ToWin32(bg),ink=ColorTranslator.ToWin32(Color.White),line=ColorTranslator.ToWin32(panel),rounded=2;
 DwmSetWindowAttribute(Handle,20,ref dark,4);
 DwmSetWindowAttribute(Handle,35,ref fill,4);
 DwmSetWindowAttribute(Handle,36,ref ink,4);
 DwmSetWindowAttribute(Handle,34,ref line,4);
 DwmSetWindowAttribute(Handle,33,ref rounded,4);
 }
 protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);Caption();}
 void Divider(int y){
 using(var brush=new LinearGradientBrush(new Rectangle(17,y,rail-34,2),Color.FromArgb(55,gold),Color.FromArgb(180,gold),0f)){
 brush.Blend=new Blend{Positions=new float[]{0,.5f,1},Factors=new float[]{0,1,0}};
 g.FillRectangle(brush,17,y,rail-34,1.25f);
 }}
 void Mask(){
 if(area.Width<30||area.Height<30)return;
 using(var p=Shape(area.ClientRectangle)){area.Region=new Region(p);}
 }
 const string key=@"HKEY_CURRENT_USER\Software\WelHub\V1";
 static bool Flag(string k,bool d){return Read(k,d.ToString())=="True";}
 class Canvas:Panel{public Canvas(){DoubleBuffered=true;ResizeRedraw=true;}}
 Canvas ui=new Canvas();
 int page,rail,hover=-1;
 bool compact=Flag("Compact",false),sync=Flag("Sync",true),auto=Flag("Auto",false),trayClose=Flag("Tray",false),admin=Flag("Admin",false),mini=Flag("Mini",false);
 string[] nav={"Início","Headset","Mouse","Teclado","Perfis","Aparência","Configurações","Gerenciadores"};
 string[] glyph={"\uE80F","\uE7F6","\uE962","\uE765","\uE8F1","\uE790","\uE713","\uE710"};
 string[] models={"V9 Pro 2","VT7 MAX","R82HE"},themes={"Black Gold","Aurora Gaming","Cyber Glass"};
 string[] accent={"EAC17B","42F399","73E4FF","AE88FF","F27AC4","FFFFFF"};
 int custom=-1;
 List<string> profiles=new List<string>();
 int active,selected;
 NotifyIcon tray=new NotifyIcon();
 bool exiting;
 Icon[] icons=new Icon[3];

 Color C(string hex){return ColorTranslator.FromHtml("#"+hex);}
 Color gold{get{return C(accent[custom<0?theme:custom]);}}
 Color bg{get{return C(new[]{"101011","0B1110","10132B"}[theme]);}}
 Color panel{get{return C(new[]{"1A1919","14221F","242344"}[theme]);}}
 Color dim=Color.FromArgb(181,184,195);
 Graphics g;
 List<Tuple<Rectangle,Action>> hits=new List<Tuple<Rectangle,Action>>();
 GraphicsPath Shape(Rectangle r){
 var p=new GraphicsPath();int d=Math.Min(Math.Min(r.Width,r.Height),theme==1?14:theme==2?28:22);
 foreach(int i in new[]{0,1,2,3})p.AddArc(i==0||i==3?r.X:r.Right-d,i<2?r.Y:r.Bottom-d,d,d,180+i*90,90);
 p.CloseFigure();return p;
 }
 void Box(Rectangle r,Color fill,Color edge){
 using(var p=Shape(r))using(var b=new SolidBrush(fill))using(var pen=new Pen(edge)){pen.LineJoin=LineJoin.Round;g.FillPath(b,p);g.DrawPath(pen,p);}
 }
 void T(string txt,int x,int y,int w,int h,int size,Color col,bool bold=false,bool center=false,string face="Segoe UI"){
 using(var font=new Font(face,size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
 TextRenderer.DrawText(g,txt,font,new Rectangle(x,y,w,h),col,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|(center?TextFormatFlags.HorizontalCenter:0));
 }
 void Hit(Rectangle r,Action a){hits.Add(Tuple.Create(r,a));}
 void Btn(string title,int x,int y,int w,Action a,bool primary=false){
 var r=new Rectangle(x,y,w,38);bool hot=hits.Count==hover;
 Box(r,primary?gold:hot?ControlPaint.Light(panel,.15f):panel,primary||hot?gold:Color.FromArgb(105,gold));
 T(title,x,y,w,38,15,primary?bg:Color.White,primary,true,"Segoe UI Semibold");Hit(r,a);
 }
 void Go(int next){if(page!=next)EndBench("");if(Device&&next!=page&&OnDemand(S)){if(S.linked)CloseApp(S);else if(S.waiting&&!S.starting)S.Release();}bootPanel=false;
 if(Device&&S.native&&next!=page){S.EndDrag(false);S.Park();}
 if(page!=next)FreeArt();empty.Tag=null;page=next;PadSync();if(Device){current=next>7?next-5:next-1;CheckLink(S);}
 selected=active;hover=-1;Arrange();RefreshState();ui.Refresh();
 if(Device){if(S.native)S.PositionNative(true);else S.Fit();}
 }
 bool Device{get{return (page>=1&&page<=3)||page>=8;}}
 void Arrange(){
 rail=compact||ClientSize.Width<1120?74:218;
 area.SetBounds(rail+14,84,Math.Max(1,ClientSize.Width-rail-28),Math.Max(1,ClientSize.Height-98));
 Mask();area.Visible=Device;
 if(Device)S.Fit();ui.Invalidate();
 }
 string last="";
 void RefreshState(){ScanBt();UpdatePad();if(monitorUSB)QueryUsb();if(monitorMenus)ReadCharge();
 bool busy=Array.Exists(slots,s=>s.waiting||s.closing||s.verify>DateTime.UtcNow);poll.Interval=busy?300:!Visible||WindowState==FormWindowState.Minimized?5000:Device?950:2000;
 string stamp="";
 foreach(var s in slots){s.frame.Visible=Device&&s==S&&s.linked;stamp+=s.msg+s.closing+s.linked+s.waiting+s.denied+s.original;}
 empty.Visible=Device&&!S.linked;
 if(Device&&!S.linked){if(last!=stamp||empty.Tag!=S){empty.Tag=S;LayoutEmpty();}empty.BringToFront();}
 if(last!=stamp){last=stamp;ui.Invalidate();}
 }
 void Theme(int n){
 theme=n;Write("Theme",theme);custom=-1;Write("Color",custom);Apply();
 }
 void Apply(){
 BackColor=ui.BackColor=bg;area.BackColor=empty.BackColor=panel;empty.ForeColor=Color.White;
 Caption();Mask();Icon=icons[sync?theme:0];tray.Icon=Icon;
 foreach(var s in slots)s.host.BackColor=bg;
 ui.Invalidate();
 }
 void Render(object sender,PaintEventArgs e){
 g=e.Graphics;hits.Clear();g.SmoothingMode=SmoothingMode.AntiAlias;g.InterpolationMode=InterpolationMode.HighQualityBicubic;
 int width=ui.Width,H=ui.Height;
 if(width<920||H<520)return;
 int x=rail+30,w=width-x-30,right=x+w;
 using(var b=new LinearGradientBrush(new Rectangle(0,0,width,H),bg,theme==2?C("331339"):C("090B0E"),32f))g.FillRectangle(b,0,0,width,H);
 if(page==0)Waves(rail,width-rail,H);if(!Device&&page!=0&&page!=6)for(int k=0;k<19;k++)using(var pen=new Pen(Color.FromArgb(15+k*2,theme==2?C("CD58FF"):gold),1))g.DrawBezier(pen,x+w/4,88+k,right-360,8-k,right-300,130-k*5,right,-50+k*2);
 using(var brush=new SolidBrush(panel))g.FillRectangle(brush,0,0,rail,H);
 using(var pen=new Pen(Color.FromArgb(90,gold)))g.DrawLine(pen,rail,0,rail,H);
  using(var brand=new LinearGradientBrush(new Rectangle(14,25,46,31),Color.White,gold,65f)){
 g.FillPolygon(brand,new Point[]{new Point(14,27),new Point(22,31),new Point(31,44),new Point(27,54)});
 g.FillPolygon(brand,new Point[]{new Point(60,27),new Point(52,31),new Point(43,44),new Point(47,54)});
 g.FillPolygon(brand,new Point[]{new Point(27,54),new Point(37,34),new Point(47,54),new Point(37,46)});
 }
 if(rail>100)T("WelHub",64,17,133,46,27,Color.White,true);
 T(rail>100?"‹":"›",rail-28,0,25,30,23,gold,false,true);
 Hit(new Rectangle(0,0,rail,80),delegate{compact=!compact;Write("Compact",compact);Arrange();});
 Sidebar(H);
 Divider(H-66);T(rail>100?"WelHub  2.0 β18":"2.0 β18",14,H-53,rail-14,32,15,dim);
 if(Device){
 Box(new Rectangle(area.Left-3,area.Top-3,area.Width+5,area.Height+5),bg,Color.FromArgb(190,gold));
 T(current<3?models[current]:S.name,x,6,w-575,43,w<940?28:33,Color.White,true);
 T((current<3?S.name:"Gerenciador")+"   •   "+(S.linked?(OnDemand(S)?"Sob demanda":"Integrado"):S.closing?"Fechando":S.waiting?"Abrindo":"Desconectado"),x,48,w-575,25,16,dim);
 if(S.category!=2)AppButtons(right);return;
 }
 if(page==-14){ToolsPage(x,w,H);return;} if(page==-12||page==-13){MonitorPage(x,w,H);return;} if(page==-10){WidgetPage(x,w,H);return;} if(page!=0)T(bootPanel?"Inicialização":nav[page],x,21,w-385,53,w<1000?29:38,Color.White,true);
 if(page==4||page==5)Btn("‹ Configurações",right-338,30,170,()=>Go(6));if(page==7){Managers(x,w,H);return;}
 if(page==0){
 PanelHeader(x,w);
  var main=new List<int>();for(int idx=0;idx<3;idx++)if(slots[idx].listed)main.Add(idx);
 int controller=PadIndex();if(controller>=3)main.Add(controller);if(main.Count==0){CommunityHome(x,w,H);return;}
 int strip=slots.Length>(controller>=3?4:3)?(H<720?80:104):0;if(strip>0)Shortcuts(x,H-120-strip+12,w,strip-12);int y=125,h=H-245-strip,cw=Math.Min(590,(w-18*(main.Count-1))/main.Count);
 for(int pos=0;pos<main.Count;pos++){
 int i=main[pos],j=i,l=x+pos*(cw+18);var s=slots[i];Rectangle card=new Rectangle(l,y,cw,h);
 var tint=theme==2&&i<3?C(new[]{"50ECFF","B695FF","FC73D7"}[i]):gold;
 Box(card,Color.FromArgb(186,panel),Color.FromArgb(hits.Count==hover?255:145,tint));
 T(i<3?models[i]:"Controle",l+15,y+12,cw-30,36,cw<320?21:26,Color.White,true);
 T(s.name,l+12,y+49,Math.Max(1,cw-124),22,cw<225?12:15,dim);Battery(s,l+cw-80,y+48);Hit(new Rectangle(l+cw-87,y+40,86,35),delegate{if(j==1&&visualMouse&&!charge.ContainsKey(s))Go(2);else UsbDialog();});
 int ah=h-168,sz=Math.Min(cw-4,ah);Product(Math.Min(i,3),theme,new Rectangle(l+(cw-sz)/2,y+76+(ah-sz)/2,sz,sz)); T("●  "+(s.linked?"Integrado":s.closing?"Fechando…":s.denied?"Permissão necessária":s.waiting?"Abrindo…":"Disponível para abrir"),l+14,y+h-85,cw-24,24,14,s.linked?C("87EBA7"):dim);
 CardActions(j,l+10,y+h-51,cw-20);
 }
 Box(new Rectangle(x,H-98,w,70),Color.FromArgb(180,panel),Color.FromArgb(90,gold));
 Btn("Baterias",x+16,H-82,118,()=>Go(-12));Btn("Diagnóstico",x+146,H-82,140,()=>Go(-13)); Btn("Gerenciadores",right-333,H-82,160,()=>Go(7));
 Btn("Integrar todos",right-160,H-82,145,Connect);
 }else Details(x,w,H);
 }
 void EnterDevice(int i){CheckLink(slots[i]);Go(Target(i));if(!S.linked&&!S.denied&&!S.waiting){StartSlot(S,true);RefreshState();S.Fit();}}
 void Toggle(string label,int x,int y,int w,bool on,Action action){
 Rectangle row=new Rectangle(x,y,w,53);
 Box(row,panel,Color.FromArgb(55,gold));T(label,x+16,y,w-95,53,16,Color.White);
 Box(new Rectangle(x+w-72,y+12,53,28),on?gold:bg,dim);g.FillEllipse(on?Brushes.Black:Brushes.White,x+w-(on?43:68),y+16,20,20);
 Hit(row,delegate{action();ui.Invalidate();});
 }
 string Ask(string title,string value){
 using(var dlg=new Form{Text=title,ClientSize=new Size(420,120),StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,BackColor=panel}){
 var field=new TextBox{Text=value,Left=20,Top=20,Width=380,MaxLength=80,Font=Font};
 var ok=new Button{Text="Salvar",Left=285,Top=67,Width=115,Height=34,DialogResult=DialogResult.OK,BackColor=gold,FlatStyle=FlatStyle.Flat};
 dlg.Controls.Add(field);dlg.Controls.Add(ok);dlg.AcceptButton=ok;
 return dlg.ShowDialog(this)==DialogResult.OK?field.Text.Trim().Replace("|",""):null;
 }}
 const string run=@"Software\Microsoft\Windows\CurrentVersion\Run";
 
 bool Startup(){try{using(var k=Registry.CurrentUser.OpenSubKey(run))return k!=null&&k.GetValue("WelHub")!=null;}catch(UnauthorizedAccessException){return false;}catch(System.Security.SecurityException){return false;}}
 void Details(int x,int w,int H){
 int right=x+w;
 if(page==5){
 int cw=(w-32)/3,hh=Math.Min((H-340),cw+44);
 for(int i=0;i<3;i++){
 int j=i,l=x+i*(cw+16);
 var rect=new Rectangle(l,96,cw,hh);
 Box(rect,panel,theme==i?gold:Color.DimGray);
 var previous=g.Save();using(var cut=Shape(new Rectangle(l+6,102,cw-12,hh-56)))g.SetClip(cut,CombineMode.Intersect);Preview(i,l+6,102,cw-12,hh-56);g.Restore(previous);
 T((i==theme?"●   ":"○   ")+themes[i],l+12,96+hh-48,cw-20,46,17,i==theme?gold:Color.White,true);
 Hit(rect,()=>Theme(j));
 }
 int y=hh+121;
 T("Cor de destaque",x,y,200,40,17,Color.White,true);
 for(int i=0;i<accent.Length;i++){int j=i;var r=new Rectangle(x+220+i*60,y,46,38);Box(r,C(accent[i]),dim);if(gold==C(accent[i]))T("✓",r.X,y,46,38,20,bg,true,true);Hit(r,delegate{custom=j;Write("Color",j);Apply();});}
 Toggle("Ícone da janela acompanha o tema",x,y+64,w,sync,delegate{sync=!sync;Write("Sync",sync);Apply();});
 Btn("Restaurar cor do tema",x,y+137,205,()=>Theme(theme));return;
 }
 if(page==6){Preferences(x,w,H);return;}
 }  void ExitNow(){exiting=true;Close();if(!IsDisposed)exiting=false;} public Dock(){
 Text="WelHub 2.0 β18"+(elevated?"   •   Administrador":"");Font=new Font("Segoe UI",10);
 MinimumSize=new Size(980,625);Size=new Size(1450,955);StartPosition=FormStartPosition.CenterScreen;WindowState=FormWindowState.Maximized;
 var asm=Assembly.GetExecutingAssembly();
 for(int i=0;i<3;i++){
 
 icons[i]=new Icon(asm.GetManifestResourceStream("w"+i+".ico"),64,64);
 if(!elevated)slots[i].path=Read("Path"+i,slots[i].path);
 }
 profiles.AddRange(Read("Profiles","Desktop|Trabalho|Estudo|Personalizado").Split('|'));
 int.TryParse(Read("Active","0"),out active);if(active<0||active>=profiles.Count)active=0;
 int.TryParse(Read("Theme","0"),out theme);if(theme<0||theme>2)theme=0;
 int.TryParse(Read("Color","-1"),out custom);if(custom<0||custom>=accent.Length)custom=-1;
 Controls.Add(ui);ui.Dock=DockStyle.Fill;ui.Controls.Add(area);
 SetupEmpty();
 for(int idx=0;idx<3;idx++)slots[idx].listed=File.Exists(slots[idx].path);LoadExtras();ReadLooks();slots=Array.FindAll(slots,s=>s.category==0);foreach(var s in slots){s.Setup();area.Controls.Add(s.frame);}
 PadInit();BenchInit();WatchMenus();WidgetEvents();ui.Paint+=Render;ui.Resize+=delegate{Arrange();};
 ui.MouseLeave+=delegate{graphCursor=new Point(-1,-1);if(page==-12)ui.Invalidate();};
 ui.MouseMove+=delegate(object sender,MouseEventArgs e){if(page==-12){graphCursor=e.Location;ui.Invalidate();}int i=hits.FindIndex(t=>t.Item1.Contains(e.Location));if(i!=hover){if(hover>=0&&hover<hits.Count)ui.Invalidate(Rectangle.Inflate(hits[hover].Item1,3,3));hover=i;ui.Cursor=i<0?Cursors.Default:Cursors.Hand;if(i>=0)ui.Invalidate(Rectangle.Inflate(hits[i].Item1,3,3));}};
 ui.MouseClick+=delegate(object sender,MouseEventArgs e){if(e.Button!=MouseButtons.Left)return;var item=hits.Find(t=>t.Item1.Contains(e.Location));if(item!=null)try{item.Item2();}catch(Exception err){MessageBox.Show(err.Message);}};
 Apply();Go(0);
 SetupTray();FormClosed+=delegate{usbClock.Dispose();if(bar!=null)bar.Dispose();if(goldArt!=null)goldArt.Dispose();};
 LocationChanged+=delegate{if(Device&&S.native&&S.pinned&&!S.dragging)S.Fit();};
 Resize+=delegate{SizeChangedTray();};
 ResizeBegin+=delegate{if(Device&&S.native)S.BeginDrag();};
 ResizeEnd+=delegate{if(Device){if(S.dragging)S.EndDrag(true);else S.Fit();}RefreshState();};
 Activated+=delegate{ParkOthers();};
 Resize+=delegate{if(WindowState==FormWindowState.Minimized)FreeArt();};
 poll.Tick+=delegate{Tick();};
 Shown+=delegate{CheckUsb();tray.Visible=true;RefreshWidget();if(windowsLogin)Login();else if(auto)OpenThree(true);else Connect();poll.Start();if(mini)HideTray();if(autoCheck)CheckBuild(false);};
 FormClosing+=delegate(object o,FormClosingEventArgs e){
 if(!exiting&&trayClose&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;HideTray();return;}
 poll.Stop();var closingSet=ExitTargets();foreach(var s in slots)if(!s.Release()){e.Cancel=true;poll.Start();MessageBox.Show("Feche "+s.name+" antes de sair.");return;}
 FinishExit(closingSet);foreach(var slot in slots)slot.ClearBadge();menus.Dispose();FreeArt();tray.Dispose();menu.Dispose();
 };
 }
 [STAThread] static void Main(){
 SetProcessDPIAware();Application.EnableVisualStyles();
 if(!elevated&&Flag("Admin",false)){
 try{Process.Start(new ProcessStartInfo(Application.ExecutablePath,windowsLogin?"--conectar --windows":"--conectar"){UseShellExecute=true,Verb="runas"});return;}
 catch(System.ComponentModel.Win32Exception){if(MessageBox.Show("Abrir o WelHub sem privilégios de administrador?","WelHub",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;}
 }
 if(elevated&&Environment.GetCommandLineArgs().Length>1)System.Threading.Thread.Sleep(400);
 bool first;using(var m=new System.Threading.Mutex(true,"WelBmBHubV1",out first)){if(first)Application.Run(new Dock());else MessageBox.Show("O WelHub já está aberto. Verifique a bandeja do Windows.");}
 }
}
























































