using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using Windows.Media.Ocr;
using Windows.Graphics.Imaging;
using System.Runtime.InteropServices.WindowsRuntime;
partial class Dock{
 [DllImport("user32.dll")]static extern bool PrintWindow(IntPtr hwnd,IntPtr dc,uint flags);
 static int OpticalText(Bitmap b){
 var engine=OcrEngine.TryCreateFromUserProfileLanguages();if(engine==null)return -1;
 var raw=new byte[b.Width*b.Height*4];
 var bits=b.LockBits(new Rectangle(0,0,b.Width,b.Height),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
 try{Marshal.Copy(bits.Scan0,raw,0,raw.Length);}finally{b.UnlockBits(bits);}
 using(var bitmap=SoftwareBitmap.CreateCopyFromBuffer(raw.AsBuffer(),BitmapPixelFormat.Bgra8,b.Width,b.Height,BitmapAlphaMode.Ignore)){
 var text=engine.RecognizeAsync(bitmap).AsTask().GetAwaiter().GetResult().Text;
 return MouseText(text);
 }}
 static int MouseText(string text){
 if(text==null)return -1;
 text=System.Text.RegularExpressions.Regex.Replace(text,@"(?i)\bV\s*T\s*7\s*M\s*A\s*X\b","VT7MAX");string key=NormalizeDevice(text);
 if(!key.Contains("vt7max")&&(!key.Contains("openahub")||!key.Contains("factoryconfig")))return -1;
 return ParseCharge(text,new[]{"VT7MAX","Open A HUB"});
 }
 static int ReadMouseWindow(IntPtr win,R box){
 try{
 if(box.W>580||box.H>630||box.H<95||!IsWindowVisible(win)||IsHungAppWindow(win))return -1;
 using(var image=new Bitmap(box.W,box.H,PixelFormat.Format32bppArgb)){
 using(var canvas=Graphics.FromImage(image)){
 var dc=canvas.GetHdc();try{if(!PrintWindow(win,dc,2))return -1;}finally{canvas.ReleaseHdc(dc);}}
 using(var large=new Bitmap(image,box.W*3,box.H*3))return OpticalText(large);
 }}catch(Exception){return -1;}
 }
 bool visualMouse=Flag("ReadVisibleMouse",false),mouseBusy;
 DateTime nextMouse;
 string mouseResult="Abra a página inicial do A HUB para ler a carga.";
 void ScanVisibleMouse(){
 var s=slots[1];
 if(!visualMouse||mouseBusy||page!=2||!s.linked||s.dragging||s.hidden||!s.Alive()||!Visible||WindowState==System.Windows.Forms.FormWindowState.Minimized||DateTime.UtcNow<nextMouse)return;
 R box;if(!GetWindowRect(s.h,out box)||box.W<640||box.H<370||box.W>4500||box.H>3000)return;
 nextMouse=DateTime.UtcNow.AddSeconds(5);
 int width=Math.Min(630,box.W/2),height=Math.Min(310,box.H/3);
 var rect=new Rectangle(box.x+(box.W-width)/2,box.b-height,width,height);
 if(!s.host.RectangleToScreen(s.host.ClientRectangle).Contains(rect)){mouseResult="Maximize o WelHub para mostrar a parte inferior do A HUB.";return;}
 for(int i=0;i<5;i++)for(int j=0;j<4;j++)if(Slot.GetAncestor(Slot.WindowFromPoint(new Point(rect.X+4+i*(rect.Width-8)/4,rect.Y+4+j*(rect.Height-8)/3)),2)!=s.h)return;
 var image=new Bitmap(width,height,PixelFormat.Format32bppArgb);
 try{using(var g=Graphics.FromImage(image))g.CopyFromScreen(rect.Location,Point.Empty,rect.Size);}
 catch{image.Dispose();return;}
 var at=DateTime.UtcNow;int ticket=s.generation;mouseBusy=true;
 System.Threading.ThreadPool.QueueUserWorkItem(delegate{
 int n=-1;
 try{using(image)using(var large=new Bitmap(image,width*3,height*3))n=OpticalText(large);}catch(Exception){}
 try{BeginInvoke(new Action(delegate{
 mouseBusy=false;if(IsDisposed||!visualMouse||ticket!=s.generation)return;
 mouseResult=n>=0?"VT7 MAX   •   "+n+"%":"VT7 MAX não identificado. Deixe o nome e a carga visíveis no A HUB.";
 if(n>=0){MouseReference(n,at);ui.Invalidate();}
 }));}catch(InvalidOperationException){}
 });
 }
}

