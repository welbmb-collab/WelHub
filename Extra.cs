using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Reflection;
using System.Drawing.Drawing2D;
partial class Dock{
 int firstExtra;
 ToolStripMenuItem extraMenu;
 static int Target(int i){return i<3?i+1:i+5;}
 string TotalLabel(){return "Abrir dispositivos";}
 string CountLabel(){return Array.FindAll(slots,s=>s.listed&&s.category!=2&&s.linked).Length+" de "+Array.FindAll(slots,s=>s.listed&&s.category!=2).Length;}
 static bool Valid(string p){
 return !String.IsNullOrWhiteSpace(p)&&p.Length>3&&p[1]==':'&&p[2]=='\\'&&p.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)&&!String.Equals(p,Application.ExecutablePath,StringComparison.OrdinalIgnoreCase);
 }
 void CheckEntry(string n,string p,int index){
 if(n.Length<1||n.Length>36||n.IndexOfAny(new[]{'|','\n','\r'})>=0)throw new ArgumentException("Digite um nome com até 36 caracteres.");
 if(!Valid(p))throw new ArgumentException("Escolha um executável local diferente do WelHub.");
 for(int i=0;i<slots.Length;i++)if(i!=index&&(String.Equals(p,slots[i].path,StringComparison.OrdinalIgnoreCase)||String.Equals(n,slots[i].name,StringComparison.OrdinalIgnoreCase)))throw new ArgumentException("Esse nome ou programa já está cadastrado.");
 }
 void AddSlot(string n,string p){
 var s=new Slot(n,p);s.category=Guess(n+" "+Path.GetFileName(p));s.path=p;Array.Resize(ref slots,slots.Length+1);slots[slots.Length-1]=s;
 }
 void LoadExtras(){
 foreach(string row in Read("DevicesV2",Read("Managers","")).Split('\n')){
 var a=row.Split('|');if(a.Length!=2)continue;
 try{CheckEntry(a[0],a[1],-1);AddSlot(a[0],a[1]);}catch(ArgumentException){}
 }
 }
 void Change(int index,string name,string file,bool remove,int symbol=0,int cover=0,int category=-1){
 if(!remove){file=Path.GetFullPath(file);CheckEntry(name,file,index);if(!File.Exists(file))throw new ArgumentException("Não encontrei esse executável.");}
 if(index>=3){
 var old=slots[index];if(old.starting||old.waiting)throw new InvalidOperationException("Aguarde a abertura ou cancele a integração.");
 if((remove||category==2||!String.Equals(old.path,file,StringComparison.OrdinalIgnoreCase))&&!old.Release())throw new InvalidOperationException("Desencaixe o programa antes de continuar.");
 }
 if(index>=3&&(remove||!String.Equals(slots[index].path,file,StringComparison.OrdinalIgnoreCase))&&Chosen(slots[index]))SelectBoot(slots[index]);var rows=new List<string>();
 for(int i=3;i<slots.Length;i++){
 if(i==index){if(!remove)rows.Add(name+"|"+file);}
 else rows.Add(slots[i].name+"|"+slots[i].path);
 }
 if(index<0)rows.Add(name+"|"+file);
 Write("DevicesV2",String.Join("\n",rows.ToArray()));
 if(index<0){AddSlot(name,file);var s=slots[slots.Length-1];s.Setup();area.Controls.Add(s.frame);s.host.BackColor=bg;firstExtra=slots.Length-4;}
 else if(remove){var old=slots[index];old.ClearBadge();old.frame.Dispose();var list=new List<Slot>(slots);list.RemoveAt(index);slots=list.ToArray();firstExtra=Math.Max(0,firstExtra-1);}
 else{slots[index].name=name;slots[index].path=file;if(!slots[index].linked)slots[index].msg="Pronto para abrir";}
  if(!remove){int ix=index<0?slots.Length-1:index;var item=slots[ix];item.ClearBadge();item.symbol=symbol;item.cover=cover;if(category>=0)item.category=category;homeStart=ix-3;offsets[item.category]=0;}
 SaveLooks();RefreshWidget();
 current=1;last="";RefreshState();ui.Invalidate();
 }
 void Edit(int index,string initial="",string source="",int group=-1){
 bool add=index<0;
 using(var dlg=new Form{Text=add?"Adicionar dispositivo":"Editar gerenciador",StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(590,432),FormBorderStyle=FormBorderStyle.FixedDialog,BackColor=panel,ForeColor=Color.White,Font=Font,MaximizeBox=false,MinimizeBox=false}){
 var n=new TextBox{Text=add?initial:slots[index].name,MaxLength=36,Bounds=new Rectangle(22,44,545,28)};
 var p=new TextBox{Text=add?source:slots[index].path,ReadOnly=true,Bounds=new Rectangle(22,111,425,28)};
 var pick=new Button{Text="Procurar…",FlatStyle=FlatStyle.Flat,Bounds=new Rectangle(460,105,107,36)};
 var save=new Button{Text="Salvar",BackColor=gold,ForeColor=bg,FlatStyle=FlatStyle.Flat,Bounds=new Rectangle(447,378,120,40)};
 var cancel=new Button{Text="Cancelar",FlatStyle=FlatStyle.Flat,Bounds=new Rectangle(314,378,120,40),DialogResult=DialogResult.Cancel};
 dlg.Controls.AddRange(new Control[]{new Label{Text="Nome do gerenciador",Bounds=new Rectangle(20,16,400,23)},n,new Label{Text="Aplicativo do fabricante (.exe)",Bounds=new Rectangle(20,82,400,23)},p,pick,new Label{Text="Escolha o aplicativo instalado, não o instalador. O cadastro não inicia o programa automaticamente.",Bounds=new Rectangle(20,155,545,50)},save,cancel});
 var iconPick=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Bounds=new Rectangle(22,235,260,32)};
 var coverPick=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Bounds=new Rectangle(300,235,266,32)};
 iconPick.Items.AddRange(names);coverPick.Items.AddRange(covers);
 iconPick.SelectedIndex=add?0:slots[index].symbol;coverPick.SelectedIndex=add?0:slots[index].cover;
 var preview=new Panel{Bounds=new Rectangle(22,280,544,84)};
 var sample=new Slot("Aplicativo","");
 preview.Paint+=delegate(object sender,PaintEventArgs ev){
 var gg=ev.Graphics;gg.SmoothingMode=SmoothingMode.AntiAlias;
 sample.symbol=iconPick.SelectedIndex;sample.cover=coverPick.SelectedIndex;sample.name=n.Text.Trim()==""?"Aplicativo":n.Text.Trim();
 Cover(gg,preview.ClientRectangle,sample);Mark(gg,sample,20,26,32);
 TextRenderer.DrawText(gg,sample.name,Font,new Rectangle(68,0,400,84),Color.White,TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine);
 };
 iconPick.SelectedIndexChanged+=delegate{preview.Invalidate();};coverPick.SelectedIndexChanged+=delegate{preview.Invalidate();};
 n.TextChanged+=delegate{preview.Invalidate();};p.TextChanged+=delegate{sample.ClearBadge();sample.path=p.Text;preview.Invalidate();};sample.path=p.Text;
 dlg.FormClosed+=delegate{sample.ClearBadge();};
 dlg.Controls.AddRange(new Control[]{new Label{Text="Ícone",Bounds=new Rectangle(20,208,235,23)},new Label{Text="Imagem do atalho",Bounds=new Rectangle(298,208,245,23)},iconPick,coverPick,preview});
 pick.Click+=delegate{using(var d=new OpenFileDialog{Filter="Aplicativo Windows|*.exe",RestoreDirectory=true})if(d.ShowDialog(dlg)==DialogResult.OK){p.Text=d.FileName;if(n.Text.Trim()=="")n.Text=Path.GetFileNameWithoutExtension(d.FileName);}};
 save.Click+=delegate{try{if(p.Text=="")throw new ArgumentException("Escolha um programa.");Change(index,n.Text.Trim(),p.Text,false,iconPick.SelectedIndex,coverPick.SelectedIndex,0);dlg.DialogResult=DialogResult.OK;}catch(Exception ex){MessageBox.Show(dlg,ex.Message,"WelHub");}};
 dlg.AcceptButton=save;dlg.CancelButton=cancel;dlg.ShowDialog(this);
 }}
 void Managers(int x,int w,int H){
 int right=x+w;
 Btn("Detectar",right-351,30,130,Detect);Btn("+ Cadastro manual",right-210,30,210,()=>Edit(-1),true);
 T("Gerencie os programas associados aos seus periféricos.",x,85,w,34,16,dim);
 int count=slots.Length-3,cap=Math.Max(1,(H-208)/88);
 firstExtra=Math.Max(0,Math.Min(firstExtra,count-cap));
 if(count==0){
 Box(new Rectangle(x,151,w,240),panel,Color.FromArgb(95,gold));
 T("Adicione seu primeiro periférico",x,180,w,50,25,Color.White,true,true);
 T("Use Detectar para procurar programas e periféricos ou selecione um arquivo .exe.",x,232,w,32,16,dim,false,true);
 Btn("Escolher gerenciador",x+w/2-100,292,200,()=>Edit(-1),true);return;
 }
 for(int k=0;k<Math.Min(cap,count);k++){
 int j=3+firstExtra+k,y=133+k*88;var s=slots[j];
 Box(new Rectangle(x,y,w,78),panel,Color.FromArgb(80,gold));
 Mark(g,s,x+15,y+23,32);T(s.name+(s.linked?"   •   Integrado":s.waiting?"   •   Abrindo…":""),x+57,y+6,w-400,32,18,s.linked?gold:Color.White,true);
 T(groups[s.category]+"   ·   "+s.path,x+57,y+39,w-400,30,13,dim);
 Btn(s.linked?"Acessar":"Abrir",right-321,y+20,96,()=>Visit(j),true);
 Btn("Editar",right-216,y+20,86,()=>Edit(j));
 Btn("Remover",right-121,y+20,107,delegate{if(MessageBox.Show(this,"Remover "+s.name+" do WelHub? O aplicativo continuará instalado.","Remover cadastro",MessageBoxButtons.YesNo)==DialogResult.Yes)Change(j,"","",true);});
 }
 T((firstExtra+1)+" – "+Math.Min(count,firstExtra+cap)+" de "+count,x,H-57,160,38,15,dim);
 if(firstExtra>0)Btn("Anterior",right-230,H-57,106,delegate{firstExtra-=cap;ui.Invalidate();});
 if(firstExtra+cap<count)Btn("Próxima",right-112,H-57,110,delegate{firstExtra+=cap;ui.Invalidate();});
 }
 void ExtraItems(){
 while(extraMenu.DropDownItems.Count>0)extraMenu.DropDownItems[0].Dispose();
 Item(extraMenu.DropDownItems,"Gerenciar cadastros",delegate{Go(7);Restore();});
 for(int k=3;k<slots.Length;k++){int j=k;Item(extraMenu.DropDownItems,slots[j].name.Replace("&","&&"),delegate{Restore();Visit(j);});}
 }
 Bitmap products;
 void FreeArt(){if(products!=null){products.Dispose();products=null;}}
 void Product(int column,int row,Rectangle dest){
 if(!g.IsVisible(dest))return;
 DevicePicture(g,column,row,dest);
 }
 void Preview(int row,int x,int y,int width,int height){
 int sz=Math.Min(width,height)/2;
 x+=(width-2*sz)/2;y+=(height-2*sz)/2;
 for(int k=0;k<4;k++)Product(k,row,new Rectangle(x+k%2*sz,y+k/2*sz,sz,sz));
 }
}



