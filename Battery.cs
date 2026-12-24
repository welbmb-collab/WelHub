using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using A=System.Windows.Automation;
partial class Dock{
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindow(string cls,string title);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindowEx(IntPtr root,IntPtr after,string cls,string title);
 readonly Dictionary<Slot,int> charge=new Dictionary<Slot,int>();
 DateTime nextRead;bool reading;
 static string NormalizeDevice(string name){return Regex.Replace(name.ToLowerInvariant(),@"[^\p{L}0-9]","");}
 static int ParseCharge(string text,string[] aliases){
 if(String.IsNullOrWhiteSpace(text)||text.Length>400)return -1;
 string id=NormalizeDevice(text);
 bool matched=false;
 foreach(string alias in aliases){
 string key=NormalizeDevice(alias);
 if(key.Length<4)continue;
 if(key=="ahub"||key=="mhub"){
 if(Regex.IsMatch(text,@"(?i)(?<![\p{L}0-9])"+key[0]+@"[\s_-]*hub(?![\p{L}])"))matched=true;
 }else if(id.Contains(key))matched=true;
 }
 if(!matched||Regex.IsMatch(text,@"(?i)disconnected|desconectado|offline|volume|download|update|atualiza"))return -1;
 var nums=Regex.Matches(text,@"(?<![\d.,-])(\d{1,3})\s*%");
 if(nums.Count!=1)return -1;
 int pct=int.Parse(nums[0].Groups[1].Value);return pct<=100?pct:-1;
 }
 static List<string> TrayLabels(){
 var result=new List<string>();
 foreach(string cls in new[]{"Shell_TrayWnd","NotifyIconOverflowWindow","TopLevelWindowForOverflowXamlIsland"}){
 try{
 IntPtr hwnd=FindWindow(cls,null);if(hwnd==IntPtr.Zero)continue;
 bool narrow=cls!="Shell_TrayWnd";
 if(!narrow){var child=FindWindowEx(hwnd,IntPtr.Zero,"TrayNotifyWnd",null);if(child!=IntPtr.Zero){narrow=true;hwnd=child;}}
 var root=A.AutomationElement.FromHandle(hwnd);
 var nodes=root.FindAll(A.TreeScope.Descendants,A.Condition.TrueCondition);
 foreach(A.AutomationElement node in nodes)try{
 var item=node.Current;
 if(!narrow&&!item.ClassName.StartsWith("SystemTray.",StringComparison.OrdinalIgnoreCase))continue;
 string name=item.Name??"",tip=item.HelpText??"";
 if(name.Contains("%"))result.Add(name);
 else if(tip.Contains("%"))result.Add(name+" "+tip);
 }catch(A.ElementNotAvailableException){}
 }catch(Exception){}
 }
 return result;
 }
 readonly Dictionary<Slot,DateTime> updated=new Dictionary<Slot,DateTime>();
 readonly Timer menus=new Timer{Interval=850};
 bool checkingMenus;
 void SaveLevel(Slot s,int level,DateTime at,bool usb=false){
 if(btEnabled&&btTimes.ContainsKey(s))return;if(PreferNova(s)&&latestPad.At!=at)return;int idx=Array.IndexOf(slots,s);if(idx>=0&&idx<2&&direct[idx]>=0&&(DateTime.UtcNow-directAt[idx]).TotalSeconds<45&&!usb)return;DateTime previous;
 if(level<0||level>100||(updated.TryGetValue(s,out previous)&&previous>at))return;
 updated[s]=at;charge[s]=level;
 }
 void ExpireLevels(){
 foreach(var s in new List<Slot>(updated.Keys))if((DateTime.UtcNow-updated[s]).TotalMinutes>=5||Array.IndexOf(slots,s)<0){updated.Remove(s);charge.Remove(s);ui.Invalidate();}
 }
 static int MenuLevel(int index,IEnumerable<string> parts){
 var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 var words=new List<string>();
 foreach(var part in parts){if(String.IsNullOrWhiteSpace(part))continue;string word=part.Trim();if(seen.Add(word))words.Add(word);}
 string text=String.Join(" ",words.ToArray());
 string key=NormalizeDevice(text);
 string mine=index==0?"v9pro2":"vt7max";
 string other=index==0?"vt7max":"v9pro2";
 if(!key.Contains(mine)||key.Contains(other)||key.Contains(index==0?"openahub":"openmhub"))return -1;
 return ParseCharge(text,new[]{mine});
 }
 [DllImport("user32.dll")]static extern bool EnumChildWindows(IntPtr parent,EnumProc cb,IntPtr param);
 static int PopupLevel(IntPtr w,int index){
 var lines=new List<string>();
 EnumChildWindows(w,delegate(IntPtr child,IntPtr ignored){
 var buf=new System.Text.StringBuilder(256);
 if(GetWindowText(child,buf,256)>0)lines.Add(buf.ToString());return lines.Count<70;},IntPtr.Zero);
 int level=MenuLevel(index,lines);
 return level>=0?level:AccessibleLevel(w,index);
 }
 static int AccessibleLevel(IntPtr w,int index){
 var labels=new List<string>();
 try{
 var root=A.AutomationElement.FromHandle(w);
 var nodes=root.FindAll(A.TreeScope.Descendants,A.Condition.TrueCondition);
 foreach(A.AutomationElement node in nodes){
 if(labels.Count>70)return -1;
 string name=node.Current.Name;
 if(!String.IsNullOrWhiteSpace(name))labels.Add(name);
 }
 int level=MenuLevel(index,labels);if(level>=0)return level;
 return MenuLevel(index,new[]{root.Current.Name});
 }catch(Exception){return -1;}
 }
 static int OwnerIndex(IntPtr w,string[] paths){
 int pid;GetWindowThreadProcessId(w,out pid);
 var h=OpenProcess(4096,false,pid);if(h==IntPtr.Zero)return -1;
 try{var path=new System.Text.StringBuilder(2048);int n=path.Capacity;
 if(QueryFullProcessImageName(h,0,path,ref n))return Array.FindIndex(paths,p=>String.Equals(p,path.ToString(),StringComparison.OrdinalIgnoreCase));
 return -1;}finally{CloseHandle(h);}
 }
 static bool IsRapooApp(string p){
 string file=System.IO.Path.GetFileName(p);
 return String.Equals(file,"A HUB.exe",StringComparison.OrdinalIgnoreCase)||String.Equals(file,"AHUB.exe",StringComparison.OrdinalIgnoreCase);
 }
 bool MouseExtra(int i){return i>=3&&slots[i].category==0&&IsRapooApp(slots[i].path);}
 void WatchMenus(){
 menus.Tick+=delegate{
 if(!Visible||WindowState==FormWindowState.Minimized)return;
 ExpireLevels();if(!monitorMenus||checkingMenus)return;
 var apps=new List<string>{slots[0].path,slots[1].path};for(int id=3;id<slots.Length;id++)if(MouseExtra(id))apps.Add(slots[id].path);string[] paths=apps.ToArray();
 checkingMenus=true;
 System.Threading.ThreadPool.QueueUserWorkItem(delegate{
 var at=DateTime.UtcNow;int[] result={-1,-1};
 try{
 EnumWindows(delegate(IntPtr w,IntPtr unused){
 R box;
 if(!IsWindowVisible(w)||IsIconic(w)||!GetWindowRect(w,out box)||box.W<100||box.H<45||box.W>740||box.H>650)return true;
 int idx=OwnerIndex(w,paths);
 if(idx<0)return true;
 int v=PopupLevel(w,Math.Min(1,idx));if(v<0&&idx>=1)v=ReadMouseWindow(w,box);
 if(v>=0&&IsWindow(w)&&OwnerIndex(w,paths)==idx)result[Math.Min(1,idx)]=v;
 return true;
 },IntPtr.Zero);
 }catch(Exception){}
 try{BeginInvoke(new Action(delegate{
 checkingMenus=false;if(IsDisposed)return;
 for(int i=0;i<2;i++)if(result[i]>=0&&paths[i]==slots[i].path){if(i==1)MouseReference(result[i],at);else SaveLevel(slots[i],result[i],at);ui.Invalidate();}
 }));}catch(InvalidOperationException){}
 });
 };menus.Start();
 }
 void ReadCharge(){
 if(reading||DateTime.UtcNow<nextRead||!Visible||WindowState==FormWindowState.Minimized)return;
 nextRead=DateTime.UtcNow.AddSeconds(15);reading=true;
 var keys=new Dictionary<Slot,string[]>();
 for(int i=0;i<slots.Length;i++){
 var s=slots[i];if(!s.listed||s.category!=0||i==PadIndex())continue;
 keys[s]=i==0?new[]{"MCHOSE","M HUB","V9 Pro 2"}:i==1?new[]{"A HUB","Rapoo","VT7 MAX"}:i==2?new[]{"Attack Shark","R82HE"}:i==PadIndex()?new[]{s.name,"GameSir","Nova 2 Lite"}:new[]{s.name};
 }
 System.Threading.ThreadPool.QueueUserWorkItem(delegate{
 var at=DateTime.UtcNow;var values=new Dictionary<Slot,int>();
 try{
 var labels=TrayLabels();
 foreach(var entry in keys){
 int found=-1;
 foreach(string label in labels){
 int v=ParseCharge(label,entry.Value);if(v<0)continue;
 if(found>=0&&found!=v){found=-1;break;} found=v;}
 if(found>=0)values[entry.Key]=found;
 }
 }catch(Exception){}
 try{BeginInvoke(new Action(delegate{
 reading=false;if(IsDisposed)return;
 foreach(var entry in values)if(Array.IndexOf(slots,entry.Key)>=0){if(entry.Key==slots[1])MouseReference(entry.Value,at);else SaveLevel(entry.Key,entry.Value,at);}
 ui.Invalidate();
 }));}catch(InvalidOperationException){}
 });
 }
 void Battery(Slot s,int x,int y){int pct;DateTime seen;bool ok=ActiveLevel(s,out pct,out seen);
 string state=Connection(s);
 if(!ok&&state=="USB"&&!PadCharging(s)){using(var p=new Pen(gold,1.6f))using(var b=new SolidBrush(gold)){
 g.DrawLine(p,x+10,y+4,x+10,y+19);
 g.FillPolygon(b,new Point[]{new Point(x+10,y+1),new Point(x+7,y+6),new Point(x+13,y+6)});
 g.DrawLines(p,new Point[]{new Point(x+4,y+9),new Point(x+4,y+12),new Point(x+10,y+16),new Point(x+16,y+10),new Point(x+16,y+8)});
 g.FillEllipse(b,x+2,y+7,4,4);g.FillRectangle(b,x+14,y+5,4,4);g.FillEllipse(b,x+7,y+16,6,6);}T("USB",x+26,y,49,23,14,gold,true);return;}
 bool padBolt=PadCharging(s);
 if(ok)pct=CardLevel(s,pct); if(!ok&&!padBolt){
 if(state=="RX"||state=="ON"){T(state=="RX"?"Receptor":"Conectado",x-11,y,87,23,13,gold,true,true);return;}
 if(state=="OFF"){
 using(var pen=new Pen(C("FF646A"),2.3f)){g.DrawArc(pen,x+37,y+4,16,16,-55,290);g.DrawLine(pen,x+45,y+2,x+45,y+11);}
 }else T("—",x,y,78,23,14,dim,true,true);return;
 } DateTime at;bool old=ok&&updated.TryGetValue(s,out at)&&(DateTime.UtcNow-at).TotalSeconds>30;var ink=padBolt&&!ok?gold:ok?(pct<=15?C("FF827C"):pct<=30?C("FFD175"):gold):dim;
 using(var p=new Pen(ink,1.3f))using(var b=new SolidBrush(ink)){
 g.DrawRectangle(p,x,y+6,20,11);g.FillRectangle(b,x+22,y+9,2,5);
 if(ok&&pct>30&&(state=="RX"||state=="USB"||state=="BT"))T(state,x-37,y,34,23,11,dim,true,true);if(ok&&pct<=30){
 int a=x-25;
 if(pct<=15)g.FillEllipse(b,a,y+4,15,15);
 else g.FillPolygon(b,new Point[]{new Point(a+7,y+3),new Point(a+16,y+18),new Point(a-2,y+18)});
 g.FillRectangle(Brushes.Black,a+6,y+8,2,5);
 g.FillRectangle(Brushes.Black,a+6,y+14,2,2);
 }
 bool bolt=padBolt||(s==slots[0]&&headCharging&&monitorUSB&&!old&&(DateTime.UtcNow-directAt[0]).TotalSeconds<30)||s==slots[1]&&monitorUSB&&watching&&vtStatus==2&&!old&&direct[1]==pct&&(DateTime.UtcNow-directAt[1]).TotalSeconds<=30;
 if(bolt){
 g.FillRectangle(b,x+1,y+7,18,9);
 g.FillPolygon(Brushes.Black,new Point[]{new Point(x+11,y+7),new Point(x+15,y+7),new Point(x+11,y+11),new Point(x+14,y+11),new Point(x+6,y+16),new Point(x+9,y+12),new Point(x+6,y+12)});
 }
 else if(ok&&pct>0)g.FillRectangle(b,x+2,y+8,Math.Max(1,16*pct/100),7);
 }
 T(ok?(old?"~":"")+pct+"%":"—",x+27,y,52,23,14,ink,true);
 }
}






















