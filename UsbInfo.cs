using System;
using System.Runtime.InteropServices;
using System.Collections.Generic;
public class UsbInfo{
 [StructLayout(LayoutKind.Sequential)]struct Node{public int size;public Guid guid;public uint id;public IntPtr reserved;}
 [StructLayout(LayoutKind.Sequential)]struct Key{public Guid g;public int id;}
 [DllImport("setupapi.dll",CharSet=CharSet.Unicode)]static extern IntPtr SetupDiGetClassDevs(IntPtr guid,string enumerator,IntPtr owner,uint flags);
 [DllImport("setupapi.dll")]static extern bool SetupDiEnumDeviceInfo(IntPtr set,uint index,ref Node info);
 [DllImport("setupapi.dll")]static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);
 [DllImport("setupapi.dll",CharSet=CharSet.Unicode)]static extern bool SetupDiGetDevicePropertyW(IntPtr h,ref Node d,ref Key k,out int type,[Out]byte[] b,int len,out int need,int flags);
 [DllImport("setupapi.dll",CharSet=CharSet.Unicode)]static extern bool SetupDiGetDeviceInstanceId(IntPtr h,ref Node d,System.Text.StringBuilder s,int n,out int needed);
 static void Roles(Dictionary<string,string> items){
 var h=SetupDiGetClassDevs(IntPtr.Zero,"HID",IntPtr.Zero,6);if(h==new IntPtr(-1))return;
 try{
 var d=new Node{size=Marshal.SizeOf(typeof(Node))};
 var key=new Key{g=new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"),id=3};
 for(uint i=0;SetupDiEnumDeviceInfo(h,i,ref d);i++){
 var buf=new System.Text.StringBuilder(512);int n,t;if(!SetupDiGetDeviceInstanceId(h,ref d,buf,512,out n))continue;
 string id=System.Text.RegularExpressions.Regex.Match(buf.ToString().ToUpperInvariant(),@"^HID\\(VID_[A-F0-9]{4}&PID_[A-F0-9]{4})").Groups[1].Value;
 if(!items.ContainsKey(id))continue;
 var bytes=new byte[4096];if(!SetupDiGetDevicePropertyW(h,ref d,ref key,out t,bytes,bytes.Length,out n,0))continue;
 string codes=System.Text.Encoding.Unicode.GetString(bytes,0,n).ToUpperInvariant();
 string tag=codes.Contains("UP:0001_U:0005")||codes.Contains("UP:0001_U:0004")?"[Gamepad]":codes.Contains("UP:0001_U:0002")?"[Mouse]":codes.Contains("UP:0001_U:0006")?"[Keyboard]":"";
 if(tag!=""&&!items[id].Contains(tag))items[id]=(items[id]+" "+tag).Trim();
 }}finally{SetupDiDestroyDeviceInfoList(h);}
 }
 public static Dictionary<string,string> List(){
 var result=new Dictionary<string,string>();var h=SetupDiGetClassDevs(IntPtr.Zero,"USB",IntPtr.Zero,6);if(h==new IntPtr(-1))throw new InvalidOperationException();
 try{var d=new Node{size=Marshal.SizeOf(typeof(Node))};var key=new Key{g=new Guid("540b947e-8b40-45bc-a8a2-6a0b894cbda2"),id=4};
 for(uint i=0;SetupDiEnumDeviceInfo(h,i,ref d);i++){
 var buf=new System.Text.StringBuilder(512);int n,t;if(!SetupDiGetDeviceInstanceId(h,ref d,buf,512,out n))continue;
 var id=buf.ToString().Split('\\')[1].ToUpperInvariant();if(!id.StartsWith("VID_")||id.Contains("&MI_"))continue;
 var bytes=new byte[1024];result[id]=SetupDiGetDevicePropertyW(h,ref d,ref key,out t,bytes,1024,out n,0)&&t==18?System.Text.Encoding.Unicode.GetString(bytes,0,n).TrimEnd('\0'):"";
 }}finally{SetupDiDestroyDeviceInfoList(h);}Roles(result);return result;
 }
}




