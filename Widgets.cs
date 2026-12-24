using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Collections.Generic;
partial class Dock{
 Bitmap goldArt;
 void DevicePicture(Graphics canvas,int column,int row,Rectangle dest){
 if(row==0){
 if(goldArt==null)using(var stream=typeof(Dock).Assembly.GetManifestResourceStream("Gold.png"))
 using(var im=Image.FromStream(stream))goldArt=new Bitmap(im);
 canvas.DrawImage(goldArt,dest,new Rectangle(new[]{292,636,976,1322}[column],column==3?136:146,column==3?321:304,column==3?321:304),GraphicsUnit.Pixel);return;
 }
 if(products==null)using(var stream=typeof(Dock).Assembly.GetManifestResourceStream("devices.png"))
 using(var im=Image.FromStream(stream))products=new Bitmap(im);
 canvas.DrawImage(products,dest,new Rectangle(column*362+2,new[]{2,363,724}[row],358,357),GraphicsUnit.Pixel);
 }
 static int WNum(string name,int val,int min,int max){int n;return int.TryParse(Read("Widget"+name,""),out n)?Math.Max(min,Math.Min(max,n)):val;}
 int wm=WNum("Mode",0,0,2),wa=WNum("Alpha",93,40,100),ws=WNum("Size",100,70,150),mask=WNum("Mask",7,0,7);
 bool showW=Flag("WidgetOn",false),pinW=Flag("WidgetTop",false),lockW=Flag("WidgetLock",false);
 string[] modes={"Vertical","Minimalista","Premium"};
 class FloatBar:Form{
 public FloatBar(){DoubleBuffered=true;FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;}
 protected override bool ShowWithoutActivation{get{return true;}}
 }
 FloatBar bar;

 Point origin,dragPt;bool movingW;
 int selectionPage,widgetStart;
 string WidgetKey(int i){return "WidgetShow_"+slots[i].path.ToLowerInvariant();}
 bool Included(int i){
 int bit=i==0?1:i==1?2:i==PadIndex()?4:0;
 return bit!=0?(mask&bit)!=0:Flag(WidgetKey(i),i!=2);
 }
 List<int> VisibleWidgets(){
 var all=Listed();var ids=all.FindAll(Included);
 if(ids.Count==0&&all.Count>0)ids.Add(all[0]);
 return ids;
 }
 int WidgetLimit(){
 var r=bar==null?Screen.FromControl(this).WorkingArea:Screen.FromControl(bar).WorkingArea;
 return Math.Max(1,wm==1?(r.Width*100/ws-14)/110:wm==2?(r.Height*100/ws-94)/75:(r.Height*100/ws-57)/51);
 }
 string ShortName(int id){
 string label=id<3?nav[id+1]:slots[id].name;
 return label.Length>11?label.Substring(0,10)+"…":label;
 }
 Size WidgetSize(){
 int count=Math.Max(1,Math.Min(VisibleWidgets().Count,WidgetLimit()));
 return wm==1?new Size(14+110*count,56):wm==2?new Size(320,94+75*count):new Size(268,57+51*count);
 }
 static GraphicsPath Curve(RectangleF r,int d){
 var path=new GraphicsPath();path.AddArc(r.Left,r.Top,d,d,180,90);path.AddArc(r.Right-d,r.Top,d,d,270,90);path.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);path.AddArc(r.Left,r.Bottom-d,d,d,90,90);path.CloseFigure();return path;
 }
 void DrawWidget(Graphics c,float factor){
 var save=c.Save();c.ScaleTransform(factor,factor);c.SmoothingMode=SmoothingMode.AntiAlias;c.InterpolationMode=InterpolationMode.HighQualityBicubic;
 Size size=WidgetSize();int w=size.Width,h=size.Height;
 using(var shape=Curve(new RectangleF(1,1,w-2,h-2),26))
 using(var brush=new LinearGradientBrush(new Rectangle(0,0,w,h),ControlPaint.Light(panel,.12f),bg,72f))
 using(var border=new Pen(Color.FromArgb(175,gold),1.4f)){c.FillPath(brush,shape);c.DrawPath(border,shape);}
 Action<string,int,int,int,Color,string> label=(text,x,y,pt,color,font)=>{
 using(var f=new Font(font,pt,font=="Segoe UI"?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
 using(var ink=new SolidBrush(color))c.DrawString(text,f,ink,x,y,StringFormat.GenericTypographic);
 };
 if(wm!=1){
 using(var brand=new SolidBrush(gold)){
 c.FillPolygon(brand,new Point[]{new Point(13,15),new Point(19,15),new Point(26,26),new Point(23,33)});
 c.FillPolygon(brand,new Point[]{new Point(47,15),new Point(41,15),new Point(34,26),new Point(37,33)});
 c.FillPolygon(brand,new Point[]{new Point(23,33),new Point(30,18),new Point(37,33),new Point(30,27)});
 }label("WelHub",52,12,19,Color.White,"Segoe UI");label("\uE713",w-37,15,18,gold,"Segoe MDL2 Assets");
 }
 int index=0;
 var items=VisibleWidgets();
 if(items.Count==0)label("Sem dispositivos",12,wm==1?19:55,12,dim,"Segoe UI");
 int limit=WidgetLimit();
 if(widgetStart>=items.Count||items.Count<=limit)widgetStart=0;
 for(int k=0;k<Math.Min(items.Count,limit);k++){
 int id=items[(widgetStart+k)%items.Count],j=id==PadIndex()?2:id<2?id:3;int n=-1;DateTime at=DateTime.MinValue,now=DateTime.UtcNow;
 if(id>=0&&id<slots.Length&&slots[id].listed){
 int value;if(ActiveLevel(slots[id],out value,out at))n=CardLevel(slots[id],value);}
 bool bolt=j==0?monitorUSB&&headCharging&&(now-directAt[0]).TotalSeconds<30:j==1?monitorUSB&&watching&&vtStatus==2&&(now-directAt[1]).TotalSeconds<30:j==2&&PadCharging(slots[id]);
 string percent=n<0?"—":((now-at).TotalSeconds>30?"~":"")+n+"%";
 if(n<0&&id>=0&&id<slots.Length)percent=Connection(slots[id]);bool off=percent=="OFF";Color color=off?C("FF646A"):n<0?dim:n<=15?C("FF827C"):n<=30?C("FFD175"):gold;
 string symbol=j==2?"\uE7FC":id<3?glyph[id+1]:symbols[Math.Max(0,Math.Min(slots[id].symbol,symbols.Length-1))];
 int x=wm==1?16+index*110:16,y=wm==1?17:49+index*(wm==2?75:51);
 if(wm==2){var rect=new Rectangle(x,y,61,61);var old=c.Save();using(var clip=Curve(rect,14)){c.SetClip(clip,CombineMode.Intersect);if(id<3||j==2)DevicePicture(c,j==2?3:id,theme,rect);else if(slots[id].symbol>=2&&slots[id].symbol<=5)DevicePicture(c,slots[id].symbol-2,theme,rect);else label(symbol,x+12,y+14,32,gold,"Segoe MDL2 Assets");}c.Restore(old);}
 else label(symbol,x,y+(wm==0?5:0),21,Color.White,"Segoe MDL2 Assets");
 int left=wm==2?90:50;
 if(wm!=1){
 label(wm==2&&id<3?models[id]:ShortName(id),left,y+(wm==2?8:0),15,Color.White,"Segoe UI");
 int line=y+(wm==2?38:26);
 using(var pen=new Pen(Color.FromArgb(60,Color.White),5){StartCap=LineCap.Round,EndCap=LineCap.Round}){c.DrawLine(pen,left,line,w-21,line);if(n>0){pen.Color=color;c.DrawLine(pen,left,line,left+(w-21-left)*n/100f,line);}}
 }else if(index>0)using(var pen=new Pen(Color.FromArgb(95,gold)))c.DrawLine(pen,x-10,13,x-10,43);
 int tx=wm==1?x+28:w-88,ty=y+(wm==2?8:1);
 label(off?"\uE7E8":percent,tx,ty,15,color,off?"Segoe MDL2 Assets":"Segoe UI");
 if(bolt)label("⚡",tx+52,ty,15,gold,"Segoe UI Symbol");
 index++;
 }
 if(wm==2)label("Abrir painel   ›",106,h-34,15,gold,"Segoe UI");
 c.Restore(save);
 }
 void RefreshWidget(){
 if(!showW){if(bar!=null)bar.Hide();return;}
 if(bar==null){
 bar=new FloatBar{BackColor=bg,Text="WelHub · Widget"};
 bar.MouseWheel+=(o,e)=>{var count=VisibleWidgets().Count;if(count>WidgetLimit()){widgetStart=(widgetStart+(e.Delta<0?1:count-1))%count;bar.Invalidate();ui.Invalidate();}};bar.Paint+=(o,e)=>DrawWidget(e.Graphics,ws/100f);
 bar.MouseDown+=(o,e)=>{if(e.Button==MouseButtons.Right||wm!=1&&e.Y<44*ws/100&&e.X>bar.Width-50*ws/100){WidgetOptions();return;}
 if(wm==2&&e.Y>bar.Height-44*ws/100){Restore();Go(0);return;}
 if(lockW)return;origin=bar.Location;dragPt=Cursor.Position;movingW=true;bar.Capture=true;};
 bar.MouseMove+=(o,e)=>{if(movingW&&bar.Capture)bar.Location=new Point(origin.X+Cursor.Position.X-dragPt.X,origin.Y+Cursor.Position.Y-dragPt.Y);};
 bar.MouseUp+=(o,e)=>{if(!movingW)return;movingW=false;bar.Capture=false;Write("WidgetX",bar.Left);Write("WidgetY",bar.Top);};
 bar.FormClosing+=(o,e)=>{if(!exiting&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;showW=false;Write("WidgetOn",false);bar.Hide();}};
 var work=Screen.FromControl(this).WorkingArea;
 bar.Location=new Point(WNum("X",work.Right-365,-50000,50000),WNum("Y",work.Top+40,-50000,50000));
 }
 var d=WidgetSize();bar.ClientSize=new Size(d.Width*ws/100,d.Height*ws/100);
 var area=Screen.FromRectangle(bar.Bounds).WorkingArea;
 bar.Location=new Point(Math.Max(area.Left,Math.Min(bar.Left,area.Right-bar.Width)),Math.Max(area.Top,Math.Min(bar.Top,area.Bottom-bar.Height)));
 var prior=bar.Region;using(var path=Curve(bar.ClientRectangle,26*ws/100))bar.Region=new Region(path);if(prior!=null)prior.Dispose();
 bar.TopMost=pinW;bar.Opacity=wa/100.0;if(!bar.Visible)bar.Show();bar.Invalidate();
 }
 void WidgetOptions(){if(!Visible||WindowState==FormWindowState.Minimized)Restore();Go(-10);Activate();}
 Rectangle[] sliderAreas=new Rectangle[2];int slide=-1;
 void SlideTo(int x){
 var r=sliderAreas[slide];double frac=Math.Max(0,Math.Min(1,(x-r.Left)/(double)r.Width));
 if(slide==0)wa=40+(int)Math.Round(60*frac);else ws=70+(int)Math.Round(80*frac);
 RefreshWidget();ui.Invalidate();
 }
 void WidgetEvents(){
 ui.MouseDown+=(o,e)=>{if(page!=-10||e.Button!=MouseButtons.Left)return;
 for(int i=0;i<2;i++)if(sliderAreas[i].Contains(e.Location)){slide=i;ui.Capture=true;SlideTo(e.X);return;}};
 ui.MouseMove+=(o,e)=>{if(slide>=0&&ui.Capture&&page==-10)SlideTo(e.X);};
 ui.MouseUp+=(o,e)=>{if(slide<0)return;SlideTo(e.X);slide=-1;ui.Capture=false;Write("WidgetAlpha",wa);Write("WidgetSize",ws);};
 }
 void WidgetChoice(string label,int x,int y,int w,bool value,Action flip){
 Btn((value?"✓  ":"")+label,x,y,w,delegate{flip();RefreshWidget();ui.Invalidate();},value);
 }
 void WidgetPage(int x,int w,int h){
 int top=h<650?78:106,bottom=h-28,height=bottom-top;
 T("Widgets",x,15,w-220,50,34,Color.White,true);
 Btn("Voltar ao início",x+w-164,22,164,()=>Go(0));
 int col=Math.Min(530,w/2+24),left=w-col-16;
 Box(new Rectangle(x,top,left,height),Color.FromArgb(205,panel),Color.FromArgb(85,gold));
 T("Prévia",x+18,top+10,left-36,37,19,Color.White,true);
 int mid=top+height/2;
 var d=WidgetSize();float scale=Math.Min(ws/100f,Math.Min((left-40f)/d.Width,(height-145f)/d.Height));
 var saved=g.Save();g.TranslateTransform(x+(left-d.Width*scale)/2,mid-d.Height*scale/2);DrawWidget(g,scale);g.Restore(saved);
 T("Arraste o widget na área de trabalho.",x+5,bottom-74,left-10,25,14,dim,false,true);
 T("Clique com o botão direito para personalizar.",x+5,bottom-49,left-10,25,13,dim,false,true);
 int a=x+left+16;Box(new Rectangle(a,top,col,height),panel,Color.FromArgb(90,gold));a+=16;int width=col-32;
 int step=Math.Min(65,(height-24)/9),y=top+10;
 T("Modelo",a,y,width,34,18,Color.White,true);
 int bw=(width-12)/3;
 for(int i=0;i<3;i++){int k=i;Btn(modes[i],a+i*(bw+6),y+step,bw,delegate{wm=k;Write("WidgetMode",wm);RefreshWidget();ui.Invalidate();},wm==i);}
 y+=2*step;
 WidgetChoice("Exibir widget",a,y,width,showW,delegate{showW=!showW;Write("WidgetOn",showW);});
 y+=step;
 WidgetChoice("Sempre no topo",a,y,width/2-4,pinW,delegate{pinW=!pinW;Write("WidgetTop",pinW);});
 WidgetChoice("Fixar posição",a+width/2+4,y,width/2-4,lockW,delegate{lockW=!lockW;Write("WidgetLock",lockW);});
 for(int i=0;i<2;i++){
 y+=step;int v=i==0?wa:ws;
 T((i==0?"Opacidade  ":"Tamanho  ")+v+"%",a,y,148,38,15,Color.White,true);
 var r=sliderAreas[i]=new Rectangle(a+156,y,width-168,38);
 int end=r.Left+(v-(i==0?40:70))*r.Width/(i==0?60:80);
 using(var p=new Pen(dim,3)){g.DrawLine(p,r.Left,y+19,r.Right,y+19);p.Color=gold;g.DrawLine(p,r.Left,y+19,end,y+19);}
 using(var b=new SolidBrush(gold))g.FillEllipse(b,end-7,y+12,14,14);
 }
 y+=step;T("Dispositivos",a,y,width,37,18,Color.White,true);
 var choices=Listed();
 if(selectionPage>=choices.Count)selectionPage=0;
 if(choices.Count>3)Btn("Mais   "+(selectionPage/3+1)+"/"+((choices.Count+2)/3),a+width-116,y,116,delegate{selectionPage=selectionPage+3>=choices.Count?0:selectionPage+3;ui.Invalidate();});
 for(int i=0;i<3&&selectionPage+i<choices.Count;i++){
 int id=choices[selectionPage+i];int bit=id==0?1:id==1?2:id==PadIndex()?4:0;
 WidgetChoice(ShortName(id),a+i*(bw+6),y+step,bw,VisibleWidgets().Contains(id),delegate{
 if(VisibleWidgets().Count==1&&VisibleWidgets().Contains(id))return;
 if(bit!=0){mask^=bit;Write("WidgetMask",mask);}else Write(WidgetKey(id),!Included(id));widgetStart=0;});
 } T(VisibleWidgets().Count>WidgetLimit()?"Role sobre o widget para ver os demais":"Alterações salvas automaticamente",a,y+2*step,width,36,14,dim,false,true);
 }
}
partial class Dock{void Waves(int x,int w,int h){
 for(int line=0;line<3;line++){
 float y=line==0?86:line==1?h*.27f:h-.21f*h;
 var color=theme==2&&line==1?C("C461FF"):gold;
 for(int k=0;k<25;k++)using(var p=new Pen(Color.FromArgb(12+k*2,color),1.2f))
 g.DrawBezier(p,x,y+2*k,x+w*.36f,y-155+k*6,x+w*.67f,y+105-k*3,x+w,y-99+k*2);
 }
 }
}











