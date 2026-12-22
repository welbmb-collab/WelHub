using System;
using System.Windows.Forms;
using System.Globalization;
using System.Drawing;
using System.IO;
partial class Dock{
 bool eqTab;
 int gameFrom,gameTo=1;
 double dpiFrom=800,dpiTo=800,original=1;
 int tool;
 double angle=90,wide=16,high=9,measured=40;
 bool vertical;
 const int BF6=4;
 static readonly string[] gameNames={"CS2","Valorant","Apex Legends","Overwatch 2","Battlefield 6","Call of Duty: Warzone","CS 1.6","CS:GO","CS: Source","Destiny 2","Fortnite (%)","Half-Life 2","Insurgency: Sandstorm","Left 4 Dead 2","Marvel Rivals","Quake Champions","Team Fortress 2","Battalion 1944","Battlefield V · medir","Delta Force · medir","Outro · medir"};
 static readonly double[] yaw={.022,.07,.022,.0066,.0017362,.0066,.022,.022,.022,.0066,.005555,.022,.14,.022,.0175,.022,.022,.0175};
 static double Offset(int i){return i==BF6?.002315:0;}
 static double Distance(double value,double dpi,int i){return 914.4/(dpi*(value*yaw[i]+Offset(i)));}
 static double Needed(double cm,double dpi,int i){return (914.4/(dpi*cm)-Offset(i))/yaw[i];}
 static double Fov(double deg,double ratio){return 360/Math.PI*Math.Atan(Math.Tan(deg*Math.PI/360)*ratio);}
 static bool Allowed(double v,int i){return (v>0||i==BF6&&v==0)&&((i!=BF6&&i!=10)||v<=100);}
 void EditMetric(int index){
 string[] titles={"Ângulo em graus","Proporção · largura","Proporção · altura","Distância medida em cm para uma volta completa"};
 double[] vals={angle,wide,high,measured};
 string input=Ask(titles[index],vals[index].ToString(CultureInfo.CurrentCulture));if(String.IsNullOrWhiteSpace(input))return;
 double v;if(!double.TryParse(input.Replace(',','.'),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out v)||v<=0||v>100000||index==0&&v>=180){MessageBox.Show(this,"Informe um valor positivo. O ângulo deve ser menor que 180°.");return;}
 if(index==0)angle=v;else if(index==1)wide=v;else if(index==2)high=v;else measured=v;ui.Invalidate();
 } static readonly int[] hz={31,63,125,250,500,1000,2000,4000,8000,16000};
 int[] gains=new int[10];
 static double ConvertSense(double v,double d1,double d2,int a,int b){return Needed(Distance(v,d1,a),d2,b);}
 void GameChoice(int x,int y,bool from){
 Pop(x,y,delegate(ToolStripItemCollection items){for(int i=0;i<gameNames.Length;i++){int k=i;Item(items,gameNames[i],delegate{if(from)gameFrom=k;else gameTo=k;ui.Invalidate();});}});
 }
 void EnterValue(int mode){
 string result=Ask(mode==2?"Sensibilidade":"DPI",(mode==2?original:mode==0?dpiFrom:dpiTo).ToString());
 if(String.IsNullOrWhiteSpace(result))return;
 double n;if(!double.TryParse(result.Trim().Replace(',','.'),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out n)||(n<0.000001&&!(mode==2&&gameFrom==BF6&&n==0))||n>1000000||(mode!=2&&(n<1||n!=Math.Truncate(n)))){MessageBox.Show(this,"Digite um valor positivo. Use números inteiros para DPI.");return;}
 if(mode==2)original=n;else if(mode==0)dpiFrom=n;else dpiTo=n;ui.Invalidate();
 }
 string ProfileText(){
 int peak=0;string[] rows=new string[10];
 for(int i=0;i<10;i++){peak=Math.Max(peak,gains[i]);rows[i]=hz[i]+" "+gains[i];}
 return "Preamp: "+(-peak)+" dB\r\nGraphicEQ: "+String.Join("; ",rows)+"\r\n";
 }
 void ExportEQ(){
 using(var dlg=new SaveFileDialog{FileName="WelHub-headset.txt",Filter="Perfil Equalizer APO|*.txt",OverwritePrompt=true}){
 if(dlg.ShowDialog(this)==DialogResult.OK)File.WriteAllText(dlg.FileName,ProfileText(),System.Text.Encoding.ASCII);}
 }
 void ToolsPage(int x,int w,int h){
 T("Ferramentas",x,16,w-170,48,32,Color.White,true);
 if(tool!=0||eqTab)Btn("Todas",x+w-130,22,130,delegate{tool=0;eqTab=false;ui.Invalidate();});
 if(!eqTab&&tool==0){
 string[] names={"Sensibilidade","DPI e eDPI","Campo de visão","Equalizador"};
 string[] label={"MOUSE","MOUSE","VÍDEO","ÁUDIO"};
 string[] detail={"Converta jogos e compare cm por volta.","Troque o DPI mantendo a sua mira.","Converta o FOV horizontal e vertical.","Ajuste as bandas e salve perfis."};
 string[] icons={"\uE962","\uE9D9","\uE7F4","\uE9E9"};
 int cw=(w-16)/2,ch=Math.Min(262,(h-138)/2);
 for(int j=0;j<4;j++){int k=j,l=x+j%2*(cw+16),y=90+j/2*(ch+16);
 var r=new Rectangle(l,y,cw,ch);Box(r,panel,Color.FromArgb(95,gold));
 T(icons[k],l+20,y+15,38,35,23,gold,false,false,"Segoe MDL2 Assets");T(label[k],l+63,y+15,cw-90,35,13,gold,true);
 T(names[k],l+20,y+55,cw-35,36,22,Color.White,true);T(detail[k],l+20,y+95,cw-35,30,14,dim);
 Action open=delegate{eqTab=k==3;tool=eqTab?0:k+1;ui.Invalidate();};
 Btn("Abrir",l+20,y+ch-59,cw-40,open,k==0);Hit(r,open);}
 return;}
 Box(new Rectangle(x,90,w,h-118),panel,Color.FromArgb(85,gold));
 int a=x+26,c=w-52,half=(c-24)/2,b=a+half+24;
 if(eqTab){DrawEQ(a,c,h);return;}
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
 T("Conversor de sensibilidade",a,108,c,42,24,Color.White,true);
 bool manual=gameFrom>=yaw.Length,target=gameTo>=yaw.Length;
 T(manual?"Meça em centímetros quanto o mouse percorre para uma volta no jogo de origem.":"Giro de 360° sem zoom, com entrada linear e parâmetros padrão.",a,153,c,30,14,dim);
 for(int i=0;i<2;i++){
 bool from=i==0;int l=from?a:b;
 T(from?"Origem":"Destino",l,192,half,32,17,gold,true);
 Btn(gameNames[from?gameFrom:gameTo]+"    ▾",l,230,half,()=>GameChoice(l,270,from));
 if(from&&manual)Btn("Distância   ·   "+measured+" cm",l,281,half,()=>EditMetric(3));
 else if(!from&&target)T("Ajuste no jogo até atingir a distância abaixo.",l,281,half,39,14,dim);
 else Btn("DPI   ·   "+(from?dpiFrom:dpiTo),l,281,half,()=>EnterValue(from?0:1));
 }
 if(!manual)Btn("Sensibilidade   ·   "+original,a,332,half,()=>EnterValue(2));
 if(!manual&&!Allowed(original,gameFrom)){T("Sensibilidade fora da escala do jogo.",a,400,c,35,16,gold,true,true);return;}
 double cm=manual?measured:Distance(original,dpiFrom,gameFrom);
 double result=target?0:Needed(cm,dpiTo,gameTo);
 if(!target)T(Allowed(result,gameTo)?"Sensibilidade   ·   "+result.ToString("0.######"):"Fora da escala. Ajuste o DPI.",b,332,half,39,17,gold,true,true);
 T(cm.ToString("0.00")+" cm / 360°",a,383,c,45,26,Color.White,true,true);
 T(gameFrom==BF6||gameTo==BF6?"Battlefield 6 usa uma estimativa da comunidade para a infantaria.":"Confirme o resultado no jogo. Aceleração e zoom alteram a distância.",a,429,c,28,14,dim,false,true);
 if(!target&&!manual&&Allowed(result,gameTo))Btn("Inverter jogos e DPI",a+(c-212)/2,470,212,delegate{int t=gameFrom;gameFrom=gameTo;gameTo=t;double d=dpiFrom;dpiFrom=dpiTo;dpiTo=d;original=result;ui.Invalidate();});
 }}
