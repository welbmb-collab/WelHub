using System;
using System.Windows.Forms;
using System.Drawing;
using System.Diagnostics;
partial class Dock{
 Point exitPoint;
 void SettingsGrid(int x,int w,int H){
 int gap=16,c=(w-gap)/2,right=x+c+gap;
 int top=H<670?82:111, row=Math.Min(83,(H-top-158)/6), hh=row*3+53, lower=top+hh+gap;
 if(top>90)T("Escolha como o WelHub abre, exibe e encerra seus programas.",x+1,69,w-190,26,16,dim);
 Btn(installedBuild?"Reabrir depois":checkingBuild?"Verificando…":availableBuild!=null?"Beta "+availableBuild.version+" disponível":"Atualizações",x+w-334,29,163,()=>UpdatesMenu(x+w-334,69),availableBuild!=null);
 Btn("Sair do WelHub",x+w-161,29,161,ExitNow);
 Section(x,top,c,hh,"\uE7E8","Inicialização");
 Section(right,top,c,hh,"\uE8A7","Janela e bandeja");
 Section(x,lower,c,hh,"\uE790","Personalização");
 Section(right,lower,c,hh,"\uE713","Dispositivos e saída");
 int y=top+48,a=lower+48;
 Option(x,y,c,row,"Iniciar com o Windows","Selecionar dispositivos",()=>{bootPanel=true;ui.Invalidate();});
 Option(x,y+row,c,row,"Iniciar na bandeja","Abrir o WelHub em segundo plano",delegate{mini=!mini;Write("Mini",mini);},mini);
 Option(x,y+row*2,c,row,"Abrir gerenciadores","Ao iniciar o WelHub manualmente",delegate{auto=!auto;Write("Auto",auto);},auto);
 Option(right,y,c,row,"Minimizar para a bandeja","Ocultar ao clicar em minimizar",SetMin,trayMin);
 Option(right,y+row,c,row,"Recolher ao clicar no X","Manter o WelHub em execução",SetClose,trayClose);
 Option(right,y+2*row,c,row,"Ícones da bandeja","Abrir opções do Windows",delegate{Process.Start(new ProcessStartInfo("ms-settings:taskbar"){UseShellExecute=true});});
 Option(x,a,c,row,"Aparência",themes[theme],()=>Go(5));
 Option(x,a+row,c,row,"Widgets","Personalizar área de trabalho",WidgetOptions);
 Option(x,a+row*2,c,row,"Menu compacto","Mostrar só os ícones na lateral",delegate{compact=!compact;Write("Compact",compact);Arrange();},compact);
 Option(right,a,c,row,"Baterias","Fontes de leitura e diagnóstico",UsbDialog);
 Option(right,a+row,c,row,"Ao sair do WelHub",exitChoices[exitPolicy],ExitOptions);
 exitPoint=new Point(right+15,Math.Min(a+row*2,H-225));
 Option(right,a+row*2,c,row,"Solicitar administrador","Pedir permissão ao iniciar",delegate{admin=!admin;Write("Admin",admin);},admin);
 }
 void Section(int x,int y,int w,int h,string ico,string title){
 Box(new Rectangle(x,y,w,h),panel,Color.FromArgb(78,gold));
 T(ico,x+16,y+5,31,38,20,gold,false,true,"Segoe MDL2 Assets");
 T(title,x+52,y+5,w-64,38,19,gold,true);
 }
 void Option(int x,int y,int w,int h,string title,string note,Action act,bool? state=null){
 var r=new Rectangle(x+10,y,w-20,h-2);
 using(var pen=new Pen(Color.FromArgb(24,Color.White)))g.DrawLine(pen,x+19,y,x+w-19,y);
 if(hits.Count==hover)Box(r,Color.FromArgb(22,gold),Color.Transparent);
 int offset=(h-45)/2;
 T(title,x+18,y+offset,w-92,24,16,Color.White,true);
 T(note,x+18,y+offset+23,w-85,21,13,dim);
 if(state.HasValue){
 bool on=state.Value;int l=x+w-65,t=y+h/2-11;
 Box(new Rectangle(l,t,43,22),on?gold:bg,on?gold:dim);
 g.FillEllipse(on?Brushes.Black:Brushes.White,l+(on?24:3),t+3,16,16);
 }else T("›",x+w-52,y,36,h,25,gold,false,true);
 Hit(r,delegate{act();ui.Invalidate();});
 }
}



