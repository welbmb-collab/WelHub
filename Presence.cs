using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
partial class Dock {
 // One immutable observation per USB scan. No hardware queries while painting.
 sealed class Presence {
 internal Dictionary<string,string> devices;
 internal Dictionary<string,string> names=new Dictionary<string,string>();
 internal Dictionary<string,string> pads=new Dictionary<string,string>();
 internal bool noPads;
 internal DateTime sampled;
 internal static Presence Scan(){
 var p=new Presence{devices=UsbInfo.List()};
 foreach(var d in p.devices)p.names[d.Key]=NormalizeDevice(d.Value.Split('[')[0]);
 try{
 bool empty=true;
 foreach(var c in Windows.Gaming.Input.RawGameController.RawGameControllers){
 string key=String.Format("VID_{0:X4}&PID_{1:X4}",c.HardwareVendorId,c.HardwareProductId);
 if(Windows.Gaming.Input.Gamepad.FromGameController(c)==null && c.HardwareVendorId!=0x3537)continue;
 empty=false;
 p.pads[key]=p.pads.ContainsKey(key)?"-":c.IsWireless?"RX":"USB";
 }
 PadState inputState;
 for(uint i=0;i<4&&empty;i++)empty=ReadX(i,out inputState)==1167;
 p.noPads=empty;
 }catch(Exception){p.noPads=false;}
 p.sampled=DateTime.UtcNow;return p;
 }}
 Presence observation=new Presence();
 bool offlineHead;
 static bool ReceiverOnly(string id,string description){
 string t=description.ToLowerInvariant();
 return id=="VID_3837&PID_6011"||id=="VID_24AE&PID_1416"||id=="VID_3537&PID_1098"||id=="VID_3537&PID_100F"
 ||t.Contains("receiver")||t.Contains("dongle")||t.Contains("receptor")||t.Contains("2.4g")||t.Contains("wireless");
 }
 bool PadCharging(Slot s){
 return readPad&&PadIndex()>=3&&slots[PadIndex()]==s&&latestPad!=null&&latestPad.Charging&&latestPad.Fresh
 &&(DateTime.UtcNow-latestPad.At).TotalSeconds<=30&&(!observation.noPads||latestPad.Source=="USB");
 }
 bool ActiveLevel(Slot s,out int n,out DateTime at){
 at=DateTime.MinValue;
 if(!charge.TryGetValue(s,out n)||n<0||n>100||!updated.TryGetValue(s,out at))return false;
 double age=(DateTime.UtcNow-at).TotalSeconds;
 if(age < -10 || age>60)return false;
 if(btTimes.ContainsKey(s))return true;
 if(s==slots[0]&&offlineHead&&monitorUSB)return false;
 if(Array.IndexOf(slots,s)==PadIndex()&&readPad){
 if(age>30)return false;
 if(observation.noPads&&(latestPad==null||latestPad.Source!="USB"||latestPad.At!=at))return false;
 }
 return true;
 }
 string Connection(Slot s){
 int n;DateTime at;bool live=ActiveLevel(s,out n,out at);
 if(live&&btTimes.ContainsKey(s))return "BT";
 int i=Array.IndexOf(slots,s);
 bool controller=i>=3&&(s.symbol==5||i==PadIndex());
 if(i==0&&monitorUSB&&offlineHead)return "OFF";
 if(!usbReady||(DateTime.UtcNow-observation.sampled).TotalSeconds>20)return live?"ON":"-";
 string id=UsbMatch(s),mode;
 if(id==""){
 if(live)return "ON";
 return i==2||Read(UsbLink(s),"")!=""||controller&&observation.noPads?"OFF":"-";
 }
 bool rx=ReceiverOnly(id,inventory[id]);
 if(controller){
 if(observation.pads.TryGetValue(id,out mode)){
 if(mode=="-")return "-";
 if(mode=="USB"&&!rx)return "USB";
 return live?"RX":"ON";
 }
 if(live||PadCharging(s))return rx?"RX":"ON";
 if(observation.noPads)return "OFF";
 return "-";
 }
 if(rx)return live?"RX":"-";
 if(i!=2&&id!="VID_24AE&PID_4616"&&inventory[id].Split('[')[0].Trim()==""&&Read(UsbLink(s),"")=="")return live?"ON":"-";
 return "USB";
 }
}



