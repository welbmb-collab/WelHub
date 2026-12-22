using System;
using System.Drawing;
using System.Windows.Forms;

partial class Dock{
 bool trayMin=Flag("TrayMin",true);
 FormWindowState previous=FormWindowState.Maximized;
 ContextMenuStrip menu=new ContextMenuStrip();
 ToolStripMenuItem windowItem,minItem,xItem,openItem;
 ToolStripMenuItem[] devices=new ToolStripMenuItem[3],styles=new ToolStripMenuItem[3];
 class TrayRenderer:ToolStripProfessionalRenderer{
  Dock owner;
  public TrayRenderer(Dock d){owner=d;RoundedEdges=false;}
  protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e){
   using(var b=new SolidBrush(owner.panel))e.Graphics.FillRectangle(b,e.AffectedBounds);
  }
  protected override void OnRenderImageMargin(ToolStripRenderEventArgs e){}
  protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e){
   if(e.Item.Selected&&e.Item.Enabled)using(var b=new SolidBrush(Color.FromArgb(58,owner.gold)))e.Graphics.FillRectangle(b,2,1,e.Item.Width-4,e.Item.Height-2);
  }
  protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e){
   e.TextColor=!e.Item.Enabled?Color.Gray:e.Item.Selected?owner.gold:Color.White;base.OnRenderItemText(e);
  }
  protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e){
   using(var p=new Pen(Color.FromArgb(95,owner.gold)))e.Graphics.DrawLine(p,8,3,e.Item.Width-8,3);
  }
  protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e){
   using(var p=new Pen(Color.FromArgb(135,owner.gold)))e.Graphics.DrawRectangle(p,0,0,e.ToolStrip.Width-1,e.ToolStrip.Height-1);
  }
  protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e){e.ArrowColor=owner.gold;base.OnRenderArrow(e);}
 }
 void HideTray(){
  if(exiting||IsDisposed)return;
  if(WindowState!=FormWindowState.Minimized)previous=WindowState;
  tray.Visible=true;
  ParkOthers(true);Hide();FreeArt();
  poll.Interval=Array.Exists(slots,s=>s.waiting)?300:5000;
 }
 void Restore(){
  if(IsDisposed||exiting)return;
  var target=previous;
  restoring=true;
  try{Show();if(WindowState==FormWindowState.Minimized||IsIconic(Handle))WindowState=target;}finally{restoring=false;}
  Activate();Arrange();RefreshState();
  if(Device&&S.native)S.PositionNative(true);
 }
 bool restoring;
 void SizeChangedTray(){
  if(restoring)return;
  if(WindowState==FormWindowState.Minimized){
   ParkOthers(true);
   if(trayMin&&tray.Visible&&Visible)HideTray();
  }else{
   previous=WindowState;
   ParkOthers();if(Device)S.Fit();
  }
 }
 ToolStripMenuItem Item(ToolStripItemCollection items,string label,Action click){
  var it=new ToolStripMenuItem(label){Padding=new Padding(3,5,7,5)};
  if(click!=null)it.Click+=delegate{
   try{click();}catch(Exception err){MessageBox.Show(err.Message,"WelHub");}
  };
  items.Add(it);return it;
 }
 void SetMin(){Write("TrayMin",!trayMin);trayMin=!trayMin;ui.Invalidate();}
 void SetClose(){Write("Tray",!trayClose);trayClose=!trayClose;ui.Invalidate();}
 bool lowAlerts=Flag("LowAlerts",true),fullAlerts=Flag("FullAlerts",true);
 ToolStripMenuItem lowToggle,fullToggle;
 BatteryCycle[] cycles={new BatteryCycle(),new BatteryCycle(),new BatteryCycle()};
 ToolStripMenuItem padItem;
 void RefreshTrayLevels(){
 int pad=PadIndex();
 for(int j=0;j<3;j++){
 int i=j==2?pad:j;
 var entry=j==2?padItem:devices[j];
 if(entry==null||i<0||i>=slots.Length)continue;
 var now=DateTime.UtcNow;
 var slot=slots[i];int n;DateTime when;
 bool valid=charge.TryGetValue(slot,out n)&&updated.TryGetValue(slot,out when)&&(now-when).TotalMinutes<5;
 bool stale=valid&&(now-updated[slot]).TotalSeconds>30;
 bool plug=j==0?monitorUSB&&headCharging&&(now-directAt[0]).TotalSeconds<=30:
 j==1?monitorUSB&&watching&&vtStatus==2&&(now-directAt[1]).TotalSeconds<=30:
 readPad&&latestPad!=null&&latestPad.Charging&&(now-latestPad.At).TotalSeconds<=30;
 string label=(plug?"⚡ ":"")+(valid?(stale?"~":"")+CardLevel(slot,n)+"%":Connection(slot));
 if(entry.ShortcutKeyDisplayString!=label)entry.ShortcutKeyDisplayString=label;
 }
 }
 void BatteryTray(){
 if(menu.Visible)RefreshTrayLevels();
 if(exiting||IsDisposed||!tray.Visible)return;
 var now=DateTime.UtcNow;
 string tip="WelHub",message="";
 int[] ids={0,1,PadIndex()};
 string[] names={"Fone","Mouse","Controle"};
 for(int j=0;j<3;j++){
 int i=ids[j];if(i<0||i>=slots.Length||!slots[i].listed)continue;
 var slot=slots[i];int level=-1;DateTime time=DateTime.MinValue;
 if(!charge.TryGetValue(slot,out level)||!updated.TryGetValue(slot,out time)||(now-time).TotalMinutes>=5)level=-1;
 bool fresh=(now-time).TotalSeconds<=30;
 bool plug=j==0?monitorUSB&&headCharging&&(now-directAt[0]).TotalSeconds<=30:
 j==1?monitorUSB&&watching&&vtStatus==2&&(now-directAt[1]).TotalSeconds<=30:
 readPad&&latestPad!=null&&latestPad.Charging&&(now-latestPad.At).TotalSeconds<=30;
 int shown=level<0?-1:CardLevel(slot,level);
 tip+="\n"+names[j]+" "+(plug?"⚡":"")+(level<0?Connection(slot):(fresh?"":"~")+shown+"%");
 if(!fresh||level<0)continue;
 string alert=cycles[j].Step(level,plug,lowAlerts,fullAlerts);
 if(alert!="")message+=(message==""?"":"\n")+names[j]+" · "+alert+" ("+level+"%)";
 }
 if(tray.Text!=tip)tray.Text=tip;
 if(message!="")tray.ShowBalloonTip(5000,"WelHub · Baterias",message,ToolTipIcon.Info);
 }
 void UpdateMenu(){
 lowToggle.Text=(lowAlerts?"✓  ":"    ")+"Bateria baixa e crítica";
 fullToggle.Text=(fullAlerts?"✓  ":"    ")+"Carga completa";
  windowItem.Text=Visible&&WindowState!=FormWindowState.Minimized?"Ocultar na bandeja":"Restaurar WelHub";
  minItem.Text=(trayMin?"✓  ":"     ")+"Minimizar para a bandeja";
  xItem.Text=(trayClose?"✓  ":"     ")+"Enviar à bandeja ao fechar";
  devices[2].ShortcutKeyDisplayString=Connection(slots[2]);int pad=PadIndex();
  padItem.Visible=pad>=3&&pad<slots.Length&&slots[pad].listed;
  if(pad>=3&&pad<slots.Length)padItem.Text="Controle   ·   "+slots[pad].name.Replace("&","&&");
  RefreshTrayLevels();
  BtTray();ExtraItems();openItem.Text=TotalLabel();openItem.Enabled=!Array.Exists(slots,s=>s.waiting);
  for(int i=0;i<3;i++){
   var s=slots[i];
   devices[i].Visible=s.listed;devices[i].Text=nav[i+1]+"   ·   "+models[i]+(s.linked?"   ✓":s.waiting?"   …":s.denied?"   !":"");
   styles[i].Text=(theme==i?"✓  ":"     ")+themes[i];
  }
 }
 void SetupTray(){
  menu.Renderer=new TrayRenderer(this);menu.ShowImageMargin=false;menu.Font=new Font("Segoe UI",10);
  var items=menu.Items;
  windowItem=Item(items,"Restaurar WelHub",delegate{if(Visible&&WindowState!=FormWindowState.Minimized)HideTray();else Restore();});
  Item(items,"Início",delegate{Go(0);Restore();});
  items.Add(new ToolStripSeparator());
  for(int i=0;i<3;i++){int j=i;devices[i]=Item(items,models[i],delegate{Go(j+1);Restore();EnterDevice(j);});}
  padItem=Item(items,"Controle",delegate{int i=PadIndex();if(i>=3&&i<slots.Length){Restore();Visit(i);}});
  items.Add(new ToolStripSeparator());
  extraMenu=Item(items,"Gerenciadores",null);extraMenu.DropDown.Renderer=menu.Renderer;
  openItem=Item(items,"Abrir os 3 minimizados",OpenThree);
  Item(items,"Integrar janelas abertas",Connect);
  var themeMenu=Item(items,"Tema",null);themeMenu.DropDown.Renderer=menu.Renderer;
  ((ToolStripDropDownMenu)themeMenu.DropDown).ShowImageMargin=false;
  for(int i=0;i<3;i++){int j=i;styles[i]=Item(themeMenu.DropDownItems,themes[i],delegate{Theme(j);});}
  items.Add(new ToolStripSeparator());
  Item(items,"Widgets…",delegate{Restore();WidgetOptions();}); btMenu=Item(items,"Baterias Bluetooth",null);btMenu.DropDown.Renderer=menu.Renderer;((ToolStripDropDownMenu)btMenu.DropDown).ShowImageMargin=false; var alerts=Item(items,"Alertas de bateria",null);
  alerts.DropDown.Renderer=menu.Renderer;
  ((ToolStripDropDownMenu)alerts.DropDown).ShowImageMargin=false;
  lowToggle=Item(alerts.DropDownItems,"Bateria baixa e crítica",delegate{Write("LowAlerts",!lowAlerts);lowAlerts=!lowAlerts;});
  fullToggle=Item(alerts.DropDownItems,"Carga completa",delegate{Write("FullAlerts",!fullAlerts);fullAlerts=!fullAlerts;});
  minItem=Item(items,"Minimizar para a bandeja",SetMin);
  xItem=Item(items,"Enviar à bandeja ao fechar",SetClose);
  Item(items,"Configurações",delegate{Go(6);Restore();});
  items.Add(new ToolStripSeparator());
  Item(items,"Sair do WelHub",ExitNow);
  menu.Opening+=delegate{UpdateMenu();};
  tray.ContextMenuStrip=menu;tray.Text="WelHub";
  tray.MouseClick+=delegate(object o,MouseEventArgs e){if(e.Button==MouseButtons.Left)Restore();};
  tray.MouseDoubleClick+=delegate(object o,MouseEventArgs e){if(e.Button==MouseButtons.Left)Restore();};
 }
}











