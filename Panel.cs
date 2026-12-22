using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
partial class Dock{
 Button launch=new Button();
 void SetupEmpty(){
 empty.Dock=DockStyle.Fill;area.Controls.Add(empty);
 launch.FlatStyle=FlatStyle.Flat;launch.FlatAppearance.BorderSize=0;launch.Font=new Font("Segoe UI",11,FontStyle.Bold);
 empty.Controls.Add(launch);
 launch.Click+=delegate{if(Device&&!S.linked&&!S.reopen&&!S.waiting)Visit(current);};
 empty.Resize+=delegate{LayoutEmpty();};empty.Paint+=PaintEmpty;
 }
 int ArtSize(){return Math.Max(1,Math.Min(430,Math.Min(empty.Width-48,empty.Height-185)));}
 void LayoutEmpty(){
 int size=ArtSize(),bottom=(empty.Height+size+159)/2;
 launch.SetBounds((empty.Width-210)/2,bottom-47,210,44);
 using(var outline=Shape(new Rectangle(0,0,210,44)))launch.Region=new Region(outline);launch.BackColor=gold;launch.ForeColor=bg;
 launch.Enabled=!S.reopen&&!S.waiting;
 launch.Text=S.reopen?"Reabrindo…":S.closing?"Reabrir":S.waiting?"Abrindo…":S.category==2?"Abrir jogo":"Abrir "+S.name;
 if(launch.Text.Length>22)launch.Text="Abrir aplicativo";
 empty.Invalidate();
 }
 void PaintEmpty(object sender,PaintEventArgs ev){
 if(!Device||S.linked)return;
 var old=g;g=ev.Graphics;
 try{
 int w=empty.Width,h=empty.Height,size=ArtSize(),top=(h-size-159)/2;
 g.SmoothingMode=SmoothingMode.AntiAlias;g.InterpolationMode=InterpolationMode.HighQualityBicubic;
 int index=current<3?current:current==PadIndex()?3:S.category==0&&S.symbol>=2&&S.symbol<=5?S.symbol-2:-1;
 var r=new Rectangle((w-size)/2,top,size,size);
 using(var shape=Shape(r)){var st=g.Save();g.SetClip(shape,CombineMode.Intersect);
 if(index>=0)Product(index,theme,r);else{Cover(g,r,S);int d=Math.Min(92,size/2);Mark(g,S,(w-d)/2,top+(size-d)/2,d);}
 g.Restore(st);}
 T(current<3?models[current]:S.name,12,top+size+8,w-24,39,25,Color.White,true,true);
 string msg=S.category==2?"O jogo será aberto em uma janela própria.":S.msg;
 if(!S.waiting&&!S.closing&&(msg=="Pronto para abrir"||msg.StartsWith("Use Integrar")||msg.StartsWith("Janela fechada")))msg="Use o botão abaixo para abrir o aplicativo.";
 T(msg,14,top+size+49,w-28,43,15,dim,false,true);
 }finally{g=old;}
 }
 void CloseGroup(Slot[] group){
 foreach(var s in group)if(s.linked&&s.category!=2)CloseApp(s);
 RefreshState();
 }
 void CloseAll(){
 var group=Array.FindAll(slots,s=>s.linked&&s.category!=2);
 if(group.Length==0){MessageBox.Show(this,"Nenhuma janela integrada para fechar.","WelHub");return;}
 if(MessageBox.Show(this,"Solicitar o fechamento destas janelas?\n\n"+String.Join("\n",Array.ConvertAll(group,s=>s.name))+"\n\nSalve as alterações antes de continuar. Janelas externas ficarão abertas.","Fechar todos",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes)CloseGroup(group);
 }
 void CardActions(int j,int l,int y,int width){
 var s=slots[j];
 if(s.linked){
 Btn(width<190?"Ver":"Configurar",l,y,width-84,()=>EnterDevice(j),true);
 Btn("Fechar",l+width-77,y,77,()=>CloseApp(s));
 }else Btn(s.waiting?"Abrindo…":s.reopen?"Reabrindo…":s.closing?"Reabrir":"Abrir",l,y,width,delegate{if(!s.waiting&&!s.reopen)Visit(j);},true);
 }
 void SmallActions(int j,Rectangle r){
 var s=slots[j];int y=r.Top+(r.Height-38)/2;
 int end=r.Right-9;
 if(s.linked){
 Btn("Ver",end-123,y,47,()=>EnterDevice(j));
 Btn("Fechar",end-70,y,70,()=>CloseApp(s));
 }else Btn(s.waiting?"Abrindo":s.reopen?"Aguarde":s.closing?"Reabrir":"Abrir",end-82,y,82,delegate{if(!s.waiting&&!s.reopen)Visit(j);});
 }
 void PanelHeader(int x,int w){
 var r=new Rectangle(x,13,w,96);
 using(var path=Shape(r))using(var brush=new LinearGradientBrush(r,Color.FromArgb(185,ControlPaint.Light(panel,.035f)),Color.FromArgb(150,panel),0f))
 using(var border=new Pen(Color.FromArgb(62,gold))){
 g.FillPath(brush,path);g.DrawPath(border,path);}
 using(var p=new Pen(gold,4)){p.StartCap=p.EndCap=LineCap.Round;g.DrawLine(p,x+19,39,x+19,83);}
 T("Meu painel",x+32,20,w-644,46,w<910?21:32,Color.White,true);
 T(CountLabel()+" integrados",x+34,64,w-644,29,15,dim);
 int right=x+w-16;
 Btn("Adicionar dispositivo",right-592,42,180,Detect,true);Btn("Abrir todos",right-404,42,110,OpenThree);
 Btn("Fechar todos",right-286,42,120,CloseAll);
 Btn(themes[theme]+"  ▾",right-158,42,158,()=>ThemeList(right));
 }
}





