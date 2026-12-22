using System;
using System.Drawing;
using System.Collections.Generic;
using System.Windows.Forms;
using System.IO;
using System.Diagnostics;
using Microsoft.Win32;
partial class Dock{
 static readonly string[] groups={"Dispositivos","Aplicativos","Jogos"};
 static int Guess(string label){
 string v=label.ToLowerInvariant();
 foreach(string token in new[]{"steam.exe","steam ","eadesktop","ea app","epicgameslauncher","epic games","battle.net","ubisoft connect","gog galaxy","riot client"})if(v.Contains(token))return 2;
 foreach(string token in new[]{"mouse","headset","teclado","keyboard","gamepad","lghub","g hub","razer","synapse","icue","wacom","steelseries","armoury","mchose","attack shark","gamesir","hyperx","rapoo","a hub","m hub","redragon","logioptions","periférico"})if(v.Contains(token))return 0;
 return 1;
 }
 void Visit(int i){
 if(slots[i].category==2){if(!File.Exists(slots[i].path)){MessageBox.Show(this,"Arquivo ausente. Atualize o caminho em Gerenciadores.","WelHub");return;}StartSlot(slots[i],false);RefreshState();return;}
 EnterDevice(i);
 }
 int[] offsets=new int[3];bool bootPanel;int bootOffset;
 static bool windowsLogin=Array.IndexOf(Environment.GetCommandLineArgs(),"--windows")>=0;
 void Sidebar(int H){
 var rows=Listed();int cap=Math.Max(1,(H-211)/34-7);
 bool more=rows.Count>cap;
 if(more)cap=Math.Max(1,cap-1);
 if(!more||offsets[0]>=rows.Count)offsets[0]=0;
 int count=Math.Min(cap,rows.Count);
 int gap=Math.Min(56,(H-211)/(7+count+(more?1:0)));
 int y=82;NavLine(y,gap,0,nav[0],glyph[0],-1,()=>Go(0));y+=gap+5;
 T(rail>100?"DISPOSITIVOS":"DISP.",rail>100?18:0,y,rail,24,rail>100?13:11,dim,true,rail<=100);
 Divider(y+28);y+=35;
 for(int k=0;k<count&&k+offsets[0]<rows.Count;k++){
 int id=rows[k+offsets[0]];
 NavLine(y,gap,Target(id),id<3?nav[id+1]:slots[id].name,id<3?glyph[id+1]:"",id,()=>Go(Target(id)));y+=gap;
 }
 if(more){NavLine(y,gap,-11,"Mais dispositivos","\uE712",-1,delegate{offsets[0]=offsets[0]+cap>=rows.Count?0:offsets[0]+cap;ui.Invalidate();});y+=gap;}
 Divider(y+5);y+=15;
 NavLine(y,gap,7,"Gerenciadores","\uE90F",-1,()=>Go(7));
 NavLine(y+gap,gap,-12,"Baterias","\uE83F",-1,()=>Go(-12));NavLine(y+2*gap,gap,-13,"Diagnóstico","\uE9D9",-1,()=>Go(-13));NavLine(y+3*gap,gap,-10,"Widgets","\uECA5",-1,WidgetOptions);
 NavLine(y+gap*4,gap,-14,"Ferramentas","\uE9E9",-1,()=>Go(-14));NavLine(y+gap*5,gap,6,nav[6],glyph[6],-1,()=>Go(6));
 } void NavLine(int y,int gap,int dest,string title,string icon,int id,Action action){
 bool on=page==dest||(dest==6&&(page==4||page==5));var r=new Rectangle(9,y,rail-18,gap-4);
 if(on||hits.Count==hover)Box(r,Color.FromArgb(on?65:26,gold),on?gold:panel);
 bool off=id>=0&&slots[id].category!=2&&!slots[id].linked&&!slots[id].waiting;Color ink=off?(on?ControlPaint.Light(gold,.25f):C("797D85")):on?gold:Color.White;if(id>=3&&id==PadIndex())T("\uE7FC",15,y,40,gap-4,20,ink,false,true,"Segoe MDL2 Assets");else if(id>=3)Mark(g,slots[id],25,y+(gap-4)/2-10,21);
 else T(icon,15,y,40,gap-4,20,ink,false,true,"Segoe MDL2 Assets");
 if(off&&id>=3&&id!=PadIndex()){var baseInk=on||hits.Count==hover?Color.FromArgb(panel.R+(gold.R-panel.R)*(on?65:26)/255,panel.G+(gold.G-panel.G)*(on?65:26)/255,panel.B+(gold.B-panel.B)*(on?65:26)/255):panel;using(var shade=new SolidBrush(Color.FromArgb(156,baseInk)))g.FillRectangle(shade,21,y+(gap-4)/2-13,28,26);}if(rail>100)T(title,56,y,148,gap-4,16,Color.White,on,false,"Segoe UI Semibold");
 Hit(r,action);
 }
 List<int> Listed(){
 var list=new List<int>();for(int i=0;i<slots.Length;i++)if(slots[i].listed)list.Add(i);return list;
 }
 static string BootCommand(){return "\""+Application.ExecutablePath+"\" --windows";}
 void Register(bool enabled){
 using(var k=Registry.CurrentUser.CreateSubKey(run)){
 if(enabled)k.SetValue("WelHub",BootCommand());else k.DeleteValue("WelHub",false);
 }}
 bool Chosen(Slot s){return Array.Exists(Read("LoginApps","").Split('\n'),p=>String.Equals(p,s.path,StringComparison.OrdinalIgnoreCase));}
 void SelectBoot(Slot s){
 var files=new List<string>();bool enable=!Chosen(s);
 foreach(var item in slots)if(item.listed&&(item==s?enable:Chosen(item)))files.Add(item.path);
 if(enable&&!ReadyBoot()){
 if(MessageBox.Show(this,"Ativar a inicialização desta versão do WelHub ao entrar no Windows para abrir os itens selecionados?","Inicialização",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
 Register(true);}
 Write("LoginApps",String.Join("\n",files.ToArray()));
 }
 bool ReadyBoot(){try{using(var k=Registry.CurrentUser.OpenSubKey(run))return k!=null&&String.Equals(k.GetValue("WelHub") as string,BootCommand(),StringComparison.OrdinalIgnoreCase);}catch{return false;}}
 void Login(){
 foreach(var s in slots)if(s.listed&&Chosen(s))StartSlot(s,s.category!=2,true);
 RefreshState();
 }
 void Preferences(int x,int w,int H){
 int r=x+w;
 if(bootPanel){
 Btn("Voltar",r-110,28,110,()=>Go(6));
 bool ready=ReadyBoot();
 Toggle(ready?"WelHub ao entrar no Windows":Startup()?"Atualizar inicialização para esta versão":"Iniciar WelHub com o Windows",x,84,w,ready,delegate{if(MessageBox.Show(this,ready?"Remover a entrada do WelHub da inicialização do Windows?":"Criar ou atualizar a entrada do WelHub na inicialização do Windows para este usuário?","Inicialização",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes)Register(!ready);});
 T("Escolha o que o WelHub abrirá ao entrar no Windows. ",x,140,w,40,15,dim);
 var list=Listed();int cap=Math.Max(1,(H-246)/60);
 bootOffset=Math.Min(Math.Max(0,list.Count-cap),Math.Max(0,bootOffset));
 for(int i=0;i<cap&&i+bootOffset<list.Count;i++){
 var s=slots[list[i+bootOffset]];Toggle(s.name+"   ·   "+groups[s.category],x,185+i*60,w,Chosen(s),()=>SelectBoot(s));}
 if(list.Count==0)Btn("Adicionar dispositivo",x,198,215,()=>Go(7),true);
 if(bootOffset>0)Btn("Anterior",x,H-54,118,delegate{bootOffset-=cap;ui.Invalidate();});
 if(bootOffset+cap<list.Count)Btn("Próxima",r-118,H-54,118,delegate{bootOffset+=cap;ui.Invalidate();});
 return;
 }
 SettingsGrid(x,w,H);
 }
}

partial class Dock{

 void CommunityHome(int x,int w,int H){
 Btn("Detectar",x,132,145,Detect,true);Btn("+ Cadastro manual",x+157,132,198,()=>Edit(-1));Btn("Gerenciadores",x+w-169,132,169,()=>Go(7));
 if(slots.Length==3){
 Box(new Rectangle(x,197,w,206),panel,Color.FromArgb(95,gold));
 T("Monte seu painel",x,232,w,52,28,Color.White,true,true);
 T("Detecte um periférico ou cadastre o programa que você usa.",x,294,w,35,17,dim,false,true);return;}
 int columns=Math.Max(1,w/328),lines=Math.Max(1,(H-274)/108),cap=columns*lines;
 int cw=w/columns,count=slots.Length-3;homeStart=Math.Min(Math.Max(0,count-cap),Math.Max(0,homeStart));
 for(int k=0;k<Math.Min(cap,count-homeStart);k++){
 int j=3+k+homeStart,l=x+(k%columns)*cw,y=200+k/columns*108;var s=slots[j];
 var r=new Rectangle(l,y,cw-12,94);Box(r,Color.FromArgb(193,panel),Color.FromArgb(hits.Count==hover?245:105,gold));Cover(g,r,s);Mark(g,s,l+16,y+31,32);
 T(s.name,l+60,y+14,cw-(s.linked?211:170),33,19,Color.White,true);if(s.category==0||MouseExtra(j)||btTimes.ContainsKey(s))Battery(s,l+60,y+48);else T(groups[s.category]+(s.category==2?"   ·   Abrir fora":s.linked?"   ·   Integrado":"   ·   Abrir"),l+60,y+48,cw-(s.linked?211:170),28,15,dim);
 SmallActions(j,r);
 }
 if(homeStart>0)Btn("Anterior",x,H-64,130,delegate{homeStart-=cap;ui.Invalidate();});
 if(homeStart+cap<count)Btn("Próxima",x+w-130,H-64,130,delegate{homeStart+=cap;ui.Invalidate();});
 }
}











partial class Dock{
 static readonly string[] exitChoices={"Manter abertos","Fechar dispositivos"};
 int exitPolicy=Choice(Read("ExitPolicy","0"),4)&1;
 void ExitOptions(){
 Pop(exitPoint.X,exitPoint.Y,delegate(ToolStripItemCollection items){
 Item(items,"Somente janelas integradas",null).Enabled=false;
 for(int i=0;i<exitChoices.Length;i++){int mode=i;Item(items,(mode==exitPolicy?"✓  ":"     ")+exitChoices[i],delegate{Write("ExitPolicy",mode);exitPolicy=mode;ui.Invalidate();});}
 
 });
 }
 void ParkOthers(bool all=false){
 foreach(var s in slots)if(s.native&&(all||!Device||s!=S)){s.EndDrag(false);s.Park();}
 }
 static bool SelectedExit(int mode,int category){return category==0?(mode&1)!=0:category==1&&(mode&2)!=0;}
 Slot[] ExitTargets(){
 return Array.FindAll(slots,s=>s.linked&&SelectedExit(exitPolicy,s.category)&&s.Alive());
 }
 void FinishExit(Slot[] group){
 foreach(var s in group)if(s.category!=2&&s.Alive()&&IsWindowEnabled(s.h)&&!IsHungAppWindow(s.h))PostMessageW(s.h,16,IntPtr.Zero,IntPtr.Zero);
 }
}












