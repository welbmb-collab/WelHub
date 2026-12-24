using System;
using System.Windows.Forms;
using System.Globalization;
using System.Drawing;
using System.IO;
partial class Dock{
 int gameFrom=0,gameTo=5;
 double dpiFrom=800,dpiTo=800,original=1;
 int tool;
 double angle=90,wide=16,high=9,measured=40;
 bool vertical;
 const int BF6=4;
 static readonly string[] gameNames={"CS2","Valorant","Apex Legends","Overwatch 2","Battlefield 6","Call of Duty: Warzone","CS 1.6","CS:GO","CS: Source","Destiny 2","Fortnite (%)","Half-Life 2","Insurgency: Sandstorm","Left 4 Dead 2","Marvel Rivals","Quake Champions","Team Fortress 2","Battalion 1944"};
 static readonly double[] yaw={.022,.07,.022,.0066,.0017362,.0066,.022,.022,.022,.0066,.005555,.022,.14,.022,.0175,.022,.022,.0175};
 static double Offset(int i){return i==BF6?.002315:0;}
 static double Distance(double value,double dpi,int i){return 914.4/(dpi*(value*yaw[i]+Offset(i)));}
 static double Needed(double cm,double dpi,int i){return (914.4/(dpi*cm)-Offset(i))/yaw[i];}
 static double Fov(double deg,double ratio){return 360/Math.PI*Math.Atan(Math.Tan(deg*Math.PI/360)*ratio);}
 static bool Allowed(double v,int i){return (v>0||i==BF6&&v==0)&&((i!=BF6&&i!=10)||v<=100);}
 void EditMetric(int index){
 string[] titles={"Ângulo em graus","Proporção · largura","Proporção · altura","Distância medida em cm para uma volta completa","FOV do jogo principal"};
 double[] vals={angle,wide,high,measured,inputFov};
 string input=Ask(titles[index],vals[index].ToString(CultureInfo.CurrentCulture));if(String.IsNullOrWhiteSpace(input))return;
 double v;if(!double.TryParse(input.Replace(',','.'),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out v)||v<=0||v>100000||(index==0||index==4)&&v>=180){MessageBox.Show(this,"Informe um valor positivo. O ângulo deve ser menor que 180°.");return;}
 if(index==0)angle=v;else if(index==1)wide=v;else if(index==2)high=v;else if(index==4)inputFov=v;else measured=v;ui.Invalidate();
 }
 double inputFov=90;
 static int[] SortedGames(){
 int[] ids=new int[gameNames.Length];for(int i=0;i<ids.Length;i++)ids[i]=i;
 Array.Sort(ids,(a,b)=>StringComparer.OrdinalIgnoreCase.Compare(gameNames[a],gameNames[b]));return ids;
 }
 static double Locked(int i){
 switch(i){case 0:case 6:case 7:case 8:return 90;case 1:return 103;case 10:return 80;case 14:return 90;default:return 0;}
 }
 static double DefaultAngle(int i){return Locked(i)>0?Locked(i):i==3?103:90;}
 static bool Base43(int i){return i==0||i==2||i==6||i==7||i==8||i==11||i==13||i==16;}
 static string FovAxis(int i){return Base43(i)?"H 4:3":"H 16:9";}
 static double LimitAngle(int i,double n){
 if(Locked(i)>0)return Locked(i);
 switch(i){
 case 2:return Math.Max(70,Math.Min(110,n));
 case 3:return Math.Max(80,Math.Min(103,n));
 case 4:case 5:return Math.Max(60,Math.Min(120,n));
 case 9:return Math.Max(55,Math.Min(105,n));
 case 16:return Math.Max(75,Math.Min(90,n));
 default:return n;
 }}
 static double MatchAngle(double n,int src,int dst){
 if(src==dst)return n;
 if(src==2)n*=.7/.71;
 if(Base43(src)!=Base43(dst))n=Fov(n,Base43(src)?4.0/3:3.0/4);
 return dst==2?n*.71/.7:n;
 }
 static double ConvertSense(double v,double d1,double d2,int a,int b){return Needed(Distance(v,d1,a),d2,b);}
 void GameChoice(int x,int y,bool from){
 Pop(x,y,delegate(ToolStripItemCollection items){foreach(int i in SortedGames()){int k=i;Item(items,gameNames[i],delegate{if(from){gameFrom=k;inputFov=DefaultAngle(k);}else gameTo=k;ui.Invalidate();});}});
 }
 void EnterValue(int mode){
 string result=Ask(mode==2?"Sensibilidade":"DPI",(mode==2?original:mode==0?dpiFrom:dpiTo).ToString());
 if(String.IsNullOrWhiteSpace(result))return;
 double n;if(!double.TryParse(result.Trim().Replace(',','.'),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out n)||(n<0.000001&&!(mode==2&&tool==1&&gameFrom==BF6&&n==0))||n>1000000||(mode!=2&&(n<1||n!=Math.Truncate(n)))){MessageBox.Show(this,"Digite um valor positivo. Use números inteiros para DPI.");return;}
 if(mode==2)original=n;else if(mode==0)dpiFrom=n;else dpiTo=n;ui.Invalidate();
 }
 void ToolsPage(int x,int w,int h){
 T("Ferramentas",x,16,w-170,48,32,Color.White,true);
 if(tool!=0)Btn("Todas",x+w-130,22,130,delegate{tool=0;ui.Invalidate();});
 if(tool==0){
 string[] names={"Sensibilidade","DPI e eDPI","Campo de visão","Giro manual"};
 string[] label={"MOUSE","MOUSE","VÍDEO","MOUSE"};
 string[] detail={"Converta sensibilidade e FOV entre jogos.","Troque o DPI mantendo a sua mira.","Converta o FOV horizontal e vertical.","Calibre pela distância de uma volta completa."};
 string[] icons={"\uE962","\uE9D9","\uE7F4","\uE7AD"};
 int cw=(w-16)/2,ch=Math.Min(262,(h-138)/2);
 for(int j=0;j<4;j++){int k=j,l=x+j%2*(cw+16),y=90+j/2*(ch+16);
 var r=new Rectangle(l,y,cw,ch);Box(r,panel,Color.FromArgb(95,gold));
 T(icons[k],l+20,y+15,38,35,23,gold,false,false,"Segoe MDL2 Assets");T(label[k],l+63,y+15,cw-90,35,13,gold,true);
 T(names[k],l+20,y+55,cw-35,36,22,Color.White,true);T(detail[k],l+20,y+95,cw-35,30,14,dim);
 Action open=delegate{tool=k+1;ui.Invalidate();};
 Btn("Abrir",l+20,y+ch-59,cw-40,open,k==0);Hit(r,open);}
 return;}
 Box(new Rectangle(x,90,w,h-118),panel,Color.FromArgb(85,gold));
 int a=x+26,c=w-52,half=(c-24)/2,b=a+half+24;
 if(tool==3){
 T("Campo de visão",a,108,c,42,24,Color.White,true);
 T("Escolha o eixo do ângulo informado e a proporção da imagem.",a,155,c,28,15,dim);
 Btn(vertical?"Vertical  ▾":"Horizontal  ▾",a,207,half,delegate{vertical=!vertical;ui.Invalidate();});
 Btn(angle+"°",b,207,half,()=>EditMetric(0));
 Btn("Largura   ·   "+wide,a,262,half,()=>EditMetric(1));Btn("Altura   ·   "+high,b,262,half,()=>EditMetric(2));
 T(vertical?"FOV horizontal":"FOV vertical",a,345,c,30,17,dim,true,true);
 T(Fov(angle,vertical?wide/high:high/wide).ToString("0.00")+"°",a,383,c,53,34,gold,true,true);
 T("Use a proporção da área renderizada pelo jogo.",a,455,c,32,14,dim,false,true);return;}
 if(tool==2){
 T("DPI e eDPI",a,108,c,42,24,Color.White,true);
 T("Compare configurações no mesmo jogo com escala linear.",a,155,c,28,15,dim);
 Btn("DPI atual   ·   "+dpiFrom,a,210,half,()=>EnterValue(0));Btn("Novo DPI   ·   "+dpiTo,b,210,half,()=>EnterValue(1));
 Btn("Sensibilidade   ·   "+original,a,270,half,()=>EnterValue(2));
 T("Nova sensibilidade   ·   "+(original*dpiFrom/dpiTo).ToString("0.######"),b,270,half,40,18,gold,true,true);
 T((original*dpiFrom).ToString("0.####")+" eDPI",a,355,c,48,30,Color.White,true,true);
 T("Para Battlefield 6, use o conversor de sensibilidade.",a,430,c,32,15,dim,false,true);return;}
 if(tool==4){
 T("Giro manual",a,108,c,42,24,Color.White,true);
 T("Para Battlefield V, Delta Force e jogos sem conversão automática.",a,163,c,30,15,dim);
 T("Meça quantos centímetros o mouse percorre em um giro de 360°.",a,208,c,32,15,dim);
 Btn("Distância medida   ·   "+measured+" cm",a,260,half,()=>EditMetric(3));
 T("Meta para meia volta",a,335,c,30,16,dim,true,true);
 T((measured/2).ToString("0.###")+" cm",a,370,c,50,30,gold,true,true);
 T("Ajuste a sensibilidade no destino até atingir essa distância em 180°.",a,435,c,34,15,dim,false,true);return;}
 T("Sensibilidade e campo de visão",a,108,c,42,24,Color.White,true);
 T("Mesmo DPI e distância por giro de 360° em mira livre, sem zoom.",a,151,c,30,14,dim);
 T("1   Jogo principal",a,196,half,30,17,gold,true);
 T("2   Converter para",b,196,half,30,17,gold,true);
 Btn(gameNames[gameFrom]+"     ▼",a,235,half,()=>GameChoice(a,275,true));
 Btn(gameNames[gameTo]+"     ▼",b,235,half,()=>GameChoice(b,275,false));
 Btn("Sensibilidade     "+original,a,300,half,()=>EnterValue(2));
 string source="FOV   "+inputFov.ToString("0.##")+"°   ·   "+FovAxis(gameFrom);
 if(Locked(gameFrom)>0)T(source+"   ·   fixo",a,364,half,40,15,dim,true,true);
 else Btn(source,a,364,half,()=>EditMetric(4));
 double sens=ConvertSense(original,1,1,gameFrom,gameTo);
 bool valid=Allowed(original,gameFrom);
 double ideal=MatchAngle(inputFov,gameFrom,gameTo),actual=LimitAngle(gameTo,ideal);
 bool ok=Math.Abs(LimitAngle(gameFrom,inputFov)-inputFov)<.00001;
 Box(new Rectangle(b,290,half,128),Color.FromArgb(16,gold),Color.FromArgb(85,gold));
 T("Sensibilidade",b+15,300,half-30,25,14,dim);
 T(!valid?"Confira a entrada":Allowed(sens,gameTo)?sens.ToString("0.######"):"Fora da escala",b+15,325,half-30,38,24,gold,true);
 string note=Locked(gameTo)>0?"fixo":Math.Abs(actual-ideal)>.001?"limite":"aprox.";
 T(ok?"FOV   "+actual.ToString("0.##")+"°   ·   "+FovAxis(gameTo)+"   ·   "+note:"Confira o FOV de origem",b+15,368,half-30,40,16,Color.White,true);
 T(!ok?"FOV de origem fora do intervalo do jogo.":Math.Abs(actual-ideal)>.01?"O destino não permite o FOV equivalente de "+ideal.ToString("0.##")+"°.":"H indica o FOV horizontal na proporção indicada.",a,437,c,30,14,dim,false,true);
 T(gameFrom==BF6||gameTo==BF6?"Battlefield 6 usa uma estimativa para infantaria.":"Valores de referência para PC. Confira os limites no menu do jogo.",a,470,c,28,14,dim,false,true);
 }}

