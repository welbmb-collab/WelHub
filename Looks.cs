using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
partial class Dock{
 int homeStart;
 static readonly string[] symbols={"\uE71D","\uE8D6","\uE7F6","\uE962","\uE765","\uE7FC","\uE720","\uE714","\uE767","\uE7F4","\uE8B2","\uE713"};
 static readonly string[] names={"Automático (.exe)","Música","Headset","Mouse","Teclado","Controle","Microfone","Câmera","Alto-falante","Monitor","Vídeo","Ferramentas"};
 static readonly string[] covers={"Ondas","Órbitas","Equalizador","Minimalista"};
 static int Choice(string v,int max){int n;return int.TryParse(v,out n)&&n>=0&&n<max?n:0;}
 void ReadLooks(){
 foreach(string row in Read("DeviceArtV2",Read("ManagerArt","")).Split('\n')){
 var a=row.Split('|');if(a.Length<3)continue;
 for(int j=3;j<slots.Length;j++)if(String.Equals(slots[j].path,a[0],StringComparison.OrdinalIgnoreCase)){
 if(a.Length>=4)slots[j].category=Choice(a[3],3);slots[j].symbol=Choice(a[1],names.Length);slots[j].cover=Choice(a[2],covers.Length);}
 }}
 void SaveLooks(){
 var lines=new System.Collections.Generic.List<string>();
 for(int i=3;i<slots.Length;i++){var s=slots[i];lines.Add(s.path+"|"+s.symbol+"|"+s.cover+"|"+s.category);}
 Write("DeviceArtV2",String.Join("\n",lines.ToArray()));
 }
 static Bitmap AppIcon(string path){
 try{if(Valid(path)&&File.Exists(path))using(var ico=System.Drawing.Icon.ExtractAssociatedIcon(path)){if(ico!=null)return ico.ToBitmap();}}catch(Exception){}
 return null;
 }
 void Mark(Graphics canvas,Slot s,int x,int y,int d){
 if(s.symbol==0&&!s.checkedIcon){s.checkedIcon=true;s.badge=AppIcon(s.path);}
 var rect=new Rectangle(x,y,d,d);
 if(s.symbol==0&&s.badge!=null){canvas.DrawImage(s.badge,rect);return;}
 int id=s.symbol==0&&s.name.IndexOf("spotify",StringComparison.OrdinalIgnoreCase)>=0?1:s.symbol;
 using(var f=new Font("Segoe MDL2 Assets",d*.88f,GraphicsUnit.Pixel))
 TextRenderer.DrawText(canvas,symbols[id],f,rect,gold,TextFormatFlags.NoPadding|TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine);
 }
 void Cover(Graphics canvas,Rectangle r,Slot s){
 var state=canvas.Save();
 using(var shape=Shape(r)){
 canvas.SetClip(shape,CombineMode.Intersect);
 using(var b=new LinearGradientBrush(r,Color.FromArgb(65,gold),Color.FromArgb(3,gold),20f))canvas.FillRectangle(b,r);
 canvas.TranslateTransform(r.X,r.Y);int h=r.Height,w=r.Width;
 using(var pen=new Pen(Color.FromArgb(65,gold),1)){
 for(int i=0;i<12;i++){
 if(s.cover==0)canvas.DrawBezier(pen,0,h-2*i,w/3,h+i*4,w*2/3,-h/2+i*4,w,i*3);
 if(s.cover==1)canvas.DrawEllipse(pen,w-98-i*7,-22-i*4,90+i*9,90+i*9);
 if(s.cover==2){int a=5+(int)(Math.Abs(Math.Sin(i*4.2))*h*.29);pen.Width=3;canvas.DrawLine(pen,w-7-i*6,h/2-a,w-7-i*6,h/2+a);}
 }
 }}
 canvas.Restore(state);
 }
 void Shortcuts(int x,int y,int w,int h){
 int cap=Math.Max(1,(w-110)/245),count=slots.Length-3-(PadIndex()>=3?1:0);
 bool more=count>cap;int cw=Math.Min(400,(w-(more?108:0))/Math.Min(count,cap));
 homeStart=Math.Max(0,Math.Min(homeStart,count-cap));
 for(int k=0;k<Math.Min(cap,count);k++){
 int j=3+homeStart+k;if(PadIndex()>=3&&j>=PadIndex())j++;int l=x+cw*k;var s=slots[j];var r=new Rectangle(l,y,cw-10,h);
 Box(r,Color.FromArgb(193,panel),Color.FromArgb(hits.Count==hover?255:105,gold));Cover(g,r,s);Mark(g,s,l+15,y+h/2-16,32);
 T(s.name,l+57,y+h/2-27,cw-(s.linked?201:160),29,18,Color.White,true);
 if(s.category==0||MouseExtra(j)||btTimes.ContainsKey(s))Battery(s,l+60,y+h/2+1);else T(s.category==2?"Jogo":s.linked?"Integrado":s.waiting?"Abrindo…":"Disponível",l+57,y+h/2+1,cw-(s.linked?201:160),24,14,s.linked?C("87EBA7"):dim);
 SmallActions(j,r);
 }
 if(more){Btn("‹",x+w-100,y+h/2-19,45,delegate{homeStart=homeStart==0?count-cap:Math.Max(0,homeStart-cap);ui.Invalidate();});
 Btn("›",x+w-48,y+h/2-19,45,delegate{homeStart=homeStart+cap>=count?0:homeStart+cap;ui.Invalidate();});}
 }
}










