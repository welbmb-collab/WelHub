using System;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Reflection;
using System.IO;
using I=System.IntPtr;
partial class Dock{
 [DllImport(U)]static extern bool IsHungAppWindow(I h);
 [DllImport(U)]static extern bool IsWindowEnabled(I h);
 [DllImport(U)]static extern bool PostMessageW(I h,int msg,I wp,I lp);
 int PadIndex(){
 for(int i=3;i<slots.Length;i++){var s=slots[i];if(s.category!=0)continue;
 var key=(s.name+" "+Path.GetFileName(s.path)).ToLowerInvariant();
 if(s.symbol==5||key.Contains("gamesir")||key.Contains("gamepad")||key.Contains("controle")||key.Contains("controller"))return i;}
 return -1;
 }
 void Pop(int x,int y,Action<ToolStripItemCollection> build){
 var m=new ContextMenuStrip{Renderer=new TrayRenderer(this),Font=Font,ShowImageMargin=false};
 build(m.Items);m.Closed+=delegate{if(!IsDisposed)BeginInvoke(new Action(m.Dispose));};
 m.Show(ui,new Point(x,y));
 }
 void ThemeList(int right){
 Pop(right-158,78,delegate(ToolStripItemCollection items){
 for(int n=0;n<themes.Length;n++){int id=n;Item(items,(id==theme?"✓  ":"     ")+themes[id],()=>Theme(id));}
 });
 }
 bool OnDemand(Slot s){return Array.Exists(Read("OnDemand","").Split('\n'),v=>String.Equals(v,s.path,StringComparison.OrdinalIgnoreCase));}
 void Flip(Slot s){
 bool enable=!OnDemand(s);
 if(enable&&MessageBox.Show(this,"Ao trocar de página, o WelHub pedirá para fechar "+s.name+". Salve suas alterações antes de sair. O aplicativo poderá continuar na bandeja. Ativar?","Uso sob demanda",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
 var values=new List<string>();foreach(var a in slots)if(a==s?enable:OnDemand(a))values.Add(a.path);
 Write("OnDemand",String.Join("\n",values.ToArray()));ui.Invalidate();
 }
 void CloseApp(Slot s){
 if(!s.linked||!s.Alive()){s.Release();s.msg="Janela fechada.";RefreshState();return;}
 if(IsHungAppWindow(s.h)||!IsWindowEnabled(s.h)){s.msg="Janela ocupada";MessageBox.Show(this,"A janela está ocupada. Verifique se há um diálogo aberto.","WelHub");return;}
 if(!s.Release()){MessageBox.Show(this,"Não consegui desencaixar a janela.","WelHub");return;}
 s.closing=s.Alive()&&PostMessageW(s.h,16,I.Zero,I.Zero);
 s.until=DateTime.UtcNow.AddSeconds(2);
 s.msg=s.closing?"Fechando…":"Não foi possível solicitar o fechamento.";
 RefreshState();
 }
 void Reconnect(Slot s){
 if(s.linked&&s.Alive()&&IsHungAppWindow(s.h)){MessageBox.Show(this,"O aplicativo não está respondendo. Aguarde e tente novamente.","WelHub");return;}
 if(s.closing||s.starting)return;
 if(!s.Release())return;
 StartSlot(s,true);RefreshState();s.Fit();if(s.native)s.PositionNative(true);
 }
 void AppButtons(int right){
 var s=S;
 if(s.linked)Btn(s.original?"Ajustar":"Tamanho real",right-567,23,127,delegate{s.original=!s.original;s.Fit();ui.Invalidate();});
 Btn(s.linked?"Desencaixar":s.waiting?"Cancelar":s.closing?"Fechando…":"Abrir",right-433,23,116,delegate{if(s.linked||s.waiting)s.Release();else StartSlot(s,true);RefreshState();s.Fit();});
 if(s.linked)Btn("Fechar",right-310,23,85,()=>CloseApp(s));
 Btn(s.denied&&!elevated?"Admin":"Reconectar",right-218,23,114,delegate{if(s.denied&&!elevated)RestartAdmin();else Reconnect(s);});
 Btn("Mais  ▾",right-97,23,97,delegate{
 Pop(right-285,64,delegate(ToolStripItemCollection items){
 Item(items,"Abrir fora",delegate{if(!s.waiting&&!s.closing&&s.Release())StartSlot(s,false);RefreshState();});
 Item(items,(OnDemand(s)?"✓  ":"")+"Fechar ao sair da página",()=>Flip(s));
 Item(items,"Gerenciadores",()=>Go(7));
 if(current<3&&!elevated)Item(items,"Localizar executável",delegate{
 using(var d=new OpenFileDialog{Filter="Aplicativo|*.exe"})if(d.ShowDialog()==DialogResult.OK&&s.Release()){s.path=d.FileName;Write("Path"+current,s.path);StartSlot(s,true);RefreshState();}});
 });
 });
 }
}

