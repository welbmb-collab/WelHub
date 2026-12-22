using System;
using System.IO;
using System.Text;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

internal sealed class PadReading {
 internal int Level;
 internal DateTime At;
 internal bool Charging;
 internal string Source;
 internal bool Fresh{get{return At<=DateTime.UtcNow.AddSeconds(10)&&At>DateTime.UtcNow.AddMinutes(-5);}}
}
internal static class GameSirBattery{
 internal static PadReading ChooseNova(int usb,PadReading app,PadReading windows){
 bool recent=app!=null&&app.Fresh&&app.Level>=0&&app.Level<=100;
 if(usb==255)return new PadReading{Level=-1,Charging=true,Source="USB",At=DateTime.UtcNow};
 if(usb>=0&&usb<=100){
 if(usb==100&&recent&&app.Level<100&&(DateTime.UtcNow-app.At).TotalSeconds<95)return app;
 return new PadReading{Level=usb,Charging=false,Source="USB",At=DateTime.UtcNow};
 }
 if(recent)return app;
 if(windows!=null&&windows.Fresh&&windows.Level>=0&&windows.Level<100)return windows;
 return null;
 }
 internal static PadReading WindowsLevel(bool gameSir,out bool active){
 active=false;
 try{
 Windows.Gaming.Input.RawGameController match=null;
 foreach(var pad in Windows.Gaming.Input.RawGameController.RawGameControllers){
 if(gameSir&&pad.HardwareVendorId!=0x3537&&pad.DisplayName.IndexOf("gamesir",StringComparison.OrdinalIgnoreCase)<0)continue;
 if(!gameSir&&Windows.Gaming.Input.Gamepad.FromGameController(pad)==null)continue;
 active=true;if(match!=null)return null;match=pad;
 }
 if(match==null)return null;
 var report=match.TryGetBatteryReport();
 if(report==null||!report.RemainingCapacityInMilliwattHours.HasValue||!report.FullChargeCapacityInMilliwattHours.HasValue)return null;
 int left=report.RemainingCapacityInMilliwattHours.Value,full=report.FullChargeCapacityInMilliwattHours.Value;
 if(full<=0||left<0||left>full||report.Status==Windows.System.Power.BatteryStatus.NotPresent)return null;
 return new PadReading{Level=(int)Math.Round(100.0*left/full),Source="Windows",Charging=report.Status==Windows.System.Power.BatteryStatus.Charging,At=DateTime.UtcNow};
 }catch(Exception){return null;}
 }
 [DataContract]class Store{[DataMember]public State state{get;set;}}
 [DataContract]class State{[DataMember]public Model AppModel{get;set;}}
 [DataContract]class Model{[DataMember]public Device[] Devices{get;set;}}
 [DataContract]class Device{[DataMember]public string model{get;set;}[DataMember]public string deviceName{get;set;}[DataMember]public Info state{get;set;}}
 [DataContract]class Info{[DataMember]public int? batteryLevel{get;set;}[DataMember]public bool chargeState{get;set;}[DataMember]public string mac{get;set;}}
 static string Identity(string value){return Regex.Replace(value??"","[^a-fA-F0-9]","").ToUpperInvariant();}
 static FileStream Open(string path){return new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete);}
 internal static PadReading Read(string dir){
 try{
 string json=Path.Combine(dir,"vuex.json"),log=Path.Combine(dir,"logs","main.log");
 var stamp=File.GetLastWriteTimeUtc(json);
 Store store;using(var file=Open(json)){
 if(file.Length>4194304)return null;
 store=(Store)new DataContractJsonSerializer(typeof(Store)).ReadObject(file);}
 if(store==null||store.state==null||store.state.AppModel==null||store.state.AppModel.Devices==null)return null;
 var matches=Array.FindAll(store.state.AppModel.Devices,d=>d!=null&&d.model=="T4N2"&&d.state!=null);
 if(matches.Length!=1)return null;
 var info=matches[0].state;
 var id=Identity(info.mac);
 PadReading best=null;
 if(info.batteryLevel>=0&&info.batteryLevel<=100&&stamp<=DateTime.UtcNow.AddSeconds(10))
 best=new PadReading{At=stamp,Level=info.batteryLevel.Value,Charging=info.chargeState,Source="GameSir Connect (salvo)"};
 if(id.Length!=12||id=="000000000000"||!File.Exists(log))return best;
 try{
 string tail;
 using(var fs=Open(log)){fs.Position=Math.Max(0,fs.Length-65536);using(var reader=new StreamReader(fs,Encoding.UTF8))tail=reader.ReadToEnd();}
 foreach(Match m in Regex.Matches(tail,@"\[(?<dt>[\d :. \-]{19,24})\]\s*\[debug\]\s*\[T4N2\]SAPJoyUniDevice_GetDeviceInfo:\s*0\s*\{(?<body>[^{}]{1,1400})\}")){
 string body=m.Groups["body"].Value;
 if(Identity(Regex.Match(body,@"\bmac:\s*['""]?([0-9a-fA-F:-]+)").Groups[1].Value)!=id)continue;
 DateTime dt;int n;
 if(!DateTime.TryParseExact(m.Groups["dt"].Value,"yyyy-MM-dd HH:mm:ss.fff",CultureInfo.InvariantCulture,DateTimeStyles.AssumeLocal|DateTimeStyles.AdjustToUniversal,out dt)||dt>DateTime.UtcNow.AddSeconds(10))continue;
 if(!int.TryParse(Regex.Match(body,@"\bbattery:\s*(\d{1,3})\s*(?:,|$)").Groups[1].Value,out n)||n>100)continue;
 if(best==null||dt>best.At)best=new PadReading{At=dt,Level=n,Charging=Regex.IsMatch(body,@"\bchargeState:\s*true\b"),Source="GameSir Connect"};
 }
 }catch(IOException){}catch(UnauthorizedAccessException){}
 return best;
 }catch(Exception){return null;}
 }
}



