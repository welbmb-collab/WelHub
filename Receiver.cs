using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using Microsoft.Win32.SafeHandles;
internal class Receiver{
 [StructLayout(LayoutKind.Sequential)]struct Interface{public int size;public Guid guid;public int flags;public IntPtr reserved;}
 [DllImport("hid.dll")]static extern void HidD_GetHidGuid(out Guid id);
 [DllImport("setupapi.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern IntPtr SetupDiGetClassDevs(ref Guid g,IntPtr e,IntPtr w,int flags);
 [DllImport("setupapi.dll")]static extern bool SetupDiEnumDeviceInterfaces(IntPtr set,IntPtr dev,ref Guid guid,int index,ref Interface data);
 [DllImport("setupapi.dll",CharSet=CharSet.Unicode)]static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr set,ref Interface data,IntPtr buffer,int len,out int required,IntPtr dev);
 [DllImport("setupapi.dll")]static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern SafeFileHandle CreateFile(string name,uint access,int share,IntPtr security,int mode,uint flags,IntPtr template);
 [DllImport("hid.dll")]static extern bool HidD_GetPreparsedData(SafeFileHandle h,out IntPtr data);
 [DllImport("hid.dll")]static extern bool HidD_FreePreparsedData(IntPtr data);
 [DllImport("hid.dll")]static extern int HidP_GetCaps(IntPtr data,[Out]ushort[] caps);
 [DllImport("kernel32.dll")]static extern bool CancelIoEx(SafeFileHandle h,IntPtr request);
 public static bool MouseId(string p){return p.Contains("vid_24ae&pid_1416&")||p.Contains("vid_24ae&pid_4616&");}
 static bool StatusEndpoint(string p){
 using(var h=CreateFile(p,0,3,IntPtr.Zero,3,0,IntPtr.Zero)){
 if(h.IsInvalid)return p.Contains("&mi_01&col09#");
 var c=Caps(h);return c!=null&&c[1]==0xff00&&c[0]==2&&c[2]>=7&&c[2]<=256;
 }}
 public static List<string> Paths(bool pad=false){
 var found=new List<string>();Guid g;HidD_GetHidGuid(out g);
 var set=SetupDiGetClassDevs(ref g,IntPtr.Zero,IntPtr.Zero,18);
 if(set==new IntPtr(-1))return found;
 IntPtr b=Marshal.AllocHGlobal(4096);
 try{
 var d=new Interface{size=Marshal.SizeOf(typeof(Interface))};
 for(int i=0;SetupDiEnumDeviceInterfaces(set,IntPtr.Zero,ref g,i,ref d);i++){
 Marshal.WriteInt32(b,8);int n;
 if(!SetupDiGetDeviceInterfaceDetail(set,ref d,b,4096,out n,IntPtr.Zero))continue;
 string p=Marshal.PtrToStringUni(IntPtr.Add(b,4)).ToLowerInvariant();
 if(pad){if(p.Contains("vid_3537&pid_100f&")||p.Contains("vid_3537&pid_1098&"))found.Add(p);continue;} if(p.Contains("vid_3837&pid_6011&mi_03&col03#")||(MouseId(p)&&StatusEndpoint(p)))found.Add(p);
 }
 }finally{Marshal.FreeHGlobal(b);SetupDiDestroyDeviceInfoList(set);}
 return found;
 }
 public static ushort[] Caps(SafeFileHandle h){
 IntPtr raw;if(!HidD_GetPreparsedData(h,out raw))return null;
 try{var c=new ushort[32];return HidP_GetCaps(raw,c)==0x110000?c:null;}finally{HidD_FreePreparsedData(raw);}
 }
 public static SafeFileHandle Open(string p,bool write){return CreateFile(p,write?0xc0000000u:0x80000000u,3,IntPtr.Zero,3,0x40000000,IntPtr.Zero);}
 public static int Read(FileStream f,byte[] data,int ms){
 var a=f.BeginRead(data,0,data.Length,null,null);
 using(var wait=a.AsyncWaitHandle){
 if(!wait.WaitOne(ms))CancelIoEx(f.SafeFileHandle,IntPtr.Zero);
 try{return f.EndRead(a);}catch(OperationCanceledException){return 0;}catch(IOException){return 0;}
 }}
 public static int Vt7(byte[] b){
 if(b==null||b.Length!=19||b[0]!=7||b[8]>100||Array.FindIndex(b,1,18,x=>x!=0)<0)return -1;
 return b[8];
 }
 public static void Listen(string path,Func<bool> active,Action<int,int> publish){
 using(var h=Open(path,false)){
 if(h.IsInvalid)throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
 var c=Caps(h);if(c==null||c[0]!=2||c[1]!=0xff00||c[2]!=19)return;
 using(var f=new FileStream(h,FileAccess.Read,19,true)){
 var b=new byte[19];var t=System.Diagnostics.Stopwatch.StartNew();long last=-10000;int prev=-1,prevState=-1;
 while(active()){
 var start=t.ElapsedMilliseconds;
 int n=Read(f,b,3000);
 if(n==0){if(t.ElapsedMilliseconds-start<2800)return;continue;}
 if(n!=19)continue;
 int v=Vt7(b);if(v>=0&&(prev!=v||prevState!=b[7]||t.ElapsedMilliseconds-last>=10000)){
 publish(v,b[7]);prevState=b[7];prev=v;last=t.ElapsedMilliseconds;
 }
 }
 }
 }
 }
 public static bool HeadCharging(byte[] b){return Decode(b)>=0&&(b[9]&128)!=0;}
 public static int NovaLevel(byte[] b,int n){
 if(b==null||n>b.Length||n<19)return -1;
 int offset=b[0]==0?1:0;
 if(n<19+offset||b[offset]!=1)return -1;
 int level=b[18+offset];return level<=100||level==255?level:-1;
 }
 public static int Nova(){
 try{
 var targets=new List<string>();
 foreach(string p in Paths(true)){
 using(var h=CreateFile(p,0,3,IntPtr.Zero,3,0,IntPtr.Zero)){
 if(h.IsInvalid)continue;var c=Caps(h);
 if(c!=null&&c[1]==0xff7a&&c[2]==65&&c[3]==65)targets.Add(p);
 }}
 if(targets.Count!=1)return -1;
 using(var h=Open(targets[0],true)){
 if(h.IsInvalid)return -1;
 using(var f=new FileStream(h,FileAccess.ReadWrite,65,true)){
 var request=new byte[65];request[1]=1;request[2]=1;
 var write=f.BeginWrite(request,0,65,null,null);
 using(var wait=write.AsyncWaitHandle){if(!wait.WaitOne(800))CancelIoEx(h,IntPtr.Zero);f.EndWrite(write);}
 var timer=System.Diagnostics.Stopwatch.StartNew();
 while(timer.ElapsedMilliseconds<900){
 var data=new byte[65];int n=Read(f,data,Math.Max(1,900-(int)timer.ElapsedMilliseconds));if(n<=0)break;
 int level=NovaLevel(data,n);if(level>=0)return level;
 }
 }}
 }catch(IOException){}catch(UnauthorizedAccessException){}catch(Exception){}
 return -1;
 }
 public static int Decode(byte[] b){
 if(b==null||b.Length<11||b[0]!=85||b[1]!=170||b[2]!=1||b[3]>1||b[4]<3||7+b[4]>=b.Length||b[5]!=0||!((b[6]==1&&b[7]==11)||(b[6]==4&&b[7]==34)))return -1;
 byte check=0;if(b[3]==1)for(int i=3;i<7+b[4];i++)check^=b[i];
 if(check!=b[7+b[4]])return -1;if(b[8]==0)return -2;int n=b[9]&127;return n<=100?n:-1;
 }
 public static int Match(byte[] data,int value){
 if(data==null||value<0||value>100)return -1;
 int found=-1;for(int i=1;i<data.Length;i++)if(data[i]==value){if(found!=-1)return -1;found=i;}
 return found;
 }
 public static int Query(string p,out byte[] packet,out string status){
 packet=null;status="Sem resposta";if(!Paths().Contains(p))return -1;bool headset=p.Contains("vid_3837");
 using(var h=Open(p,headset)){
 if(h.IsInvalid){int err=Marshal.GetLastWin32Error();status="Acesso USB negado ou indisponível ("+err+")";return -1;}
 var c=Caps(h);
 if(c==null||(headset?(c[1]!=0xff07||c[0]!=0x222||c[3]!=64||c[2]!=64):(c[1]!=0xff00||c[0]!=2||c[2]<7||c[2]>256))){status="Interface não compatível";return -1;}
 using(var f=new FileStream(h,headset?FileAccess.ReadWrite:FileAccess.Read,c[2],true)){
 if(headset){
 var q=new byte[64];q[0]=85;q[1]=170;q[2]=1;q[4]=1;q[6]=1;q[7]=11;
 var op=f.BeginWrite(q,0,q.Length,null,null);using(var done=op.AsyncWaitHandle){if(!done.WaitOne(900))CancelIoEx(h,IntPtr.Zero);f.EndWrite(op);}
 }
 var timer=System.Diagnostics.Stopwatch.StartNew();int limit=headset?1600:7600;
 while(timer.ElapsedMilliseconds<limit){
 var data=new byte[c[2]];int count=Read(f,data,Math.Max(1,limit-(int)timer.ElapsedMilliseconds));if(count<=0)break;if(!headset)status="Formato USB "+data[0].ToString("X2")+" • "+count+" bytes";
 if(headset){int value=Decode(data);if(value==-2){status="Em repouso";return -2;}if(value>=0){packet=data;status="Leitura USB";return value;}}
 else if(data[0]==7||data[0]==8||data[0]==187){
 Array.Resize(ref data,count);packet=data;status="Relatório USB "+data[0].ToString("X2")+" • "+count+" bytes";return -1;}
 }
 }
 }return -1;
 }
}





