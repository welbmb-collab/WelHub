using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.Serialization.Json;
using Microsoft.Win32;
partial class Dock{
 static class PreferencesFile{
 static readonly string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"WelHub");
 static readonly string path=Path.Combine(folder,"preferences.json");
 static Dictionary<string,string> data;
 static bool failed;
 static DataContractJsonSerializer Codec(){return new DataContractJsonSerializer(typeof(Dictionary<string,string>),new DataContractJsonSerializerSettings{UseSimpleDictionaryFormat=true});}
 static void Load(){
 if(data!=null)return;
 data=new Dictionary<string,string>();
 if(!File.Exists(path))return;
 try{using(var stream=File.OpenRead(path)){if(stream.Length>4194304)throw new InvalidDataException();data=(Dictionary<string,string>)Codec().ReadObject(stream)??data;}}
 catch{failed=true;}
 }
 internal static string Get(string k,string fallback){
 Load();string v;if(data.TryGetValue(k,out v))return v??fallback;
 if(k.StartsWith("BtSlot_")||k=="BtPower"||k=="Admin"||k=="Auto"||k=="LoginApps"||k=="MonitorUSB"||k=="ReadPad"||k=="MonitorMenus")return fallback;
 try{return Convert.ToString(Registry.GetValue(key,k,fallback)??fallback);}catch{return fallback;}
 }
 internal static void Set(string k,object v){
 Load();if(failed)throw new InvalidDataException("Revise o arquivo de preferências do WelHub antes de salvar.");
 var copy=new Dictionary<string,string>(data);copy[k]=v.ToString();
 Directory.CreateDirectory(folder);string temp=Path.Combine(folder,Guid.NewGuid().ToString("N")+".tmp");
 try{
 using(var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))Codec().WriteObject(stream,copy);
 if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);
 data=copy;
 }finally{if(File.Exists(temp))File.Delete(temp);}
 }
 }
 static string named="";static string Read(string k,string d){if(k=="EQNamed")return named;
 if(k=="Managers")return "Spotify|C:\\Spotify.exe\nbfv|C:\\bfv.exe\nGameSir|C:\\GameSir.exe\nDiscord|C:\\Discord.exe";
 if(k=="ManagerArt")return "C:\\Spotify.exe|1|0|1\nC:\\bfv.exe|0|0|2\nC:\\GameSir.exe|5|0|0\nC:\\Discord.exe|0|0|1";
 return d;}
 static void Write(string k,object v){if(k=="EQNamed")named=v.ToString();}
 bool monitorUSB=Flag("MonitorUSB",false),readPad=Flag("ReadPad",false),monitorMenus=Flag("MonitorMenus",false);
 bool padBusy;DateTime padNext;PadReading latestPad;
 string PadSummary(){
 if(PadIndex()>=3&&btTimes.ContainsKey(slots[PadIndex()])&&charge.ContainsKey(slots[PadIndex()]))return "Controle · Windows Bluetooth · "+charge[slots[PadIndex()]]+"%";if(!readPad)return "GameSir • leitura desativada";
 if(PadIndex()<3)return "Cadastre o controle em Dispositivos e escolha o ícone Controle.";if(latestPad==null)return "Sem leitura. Verifique o cabo ou receptor do Nova 2 Lite.";
 return "Controle · "+latestPad.Source+"  "+(latestPad.Level<0?"":latestPad.Level+"%   ")+latestPad.At.ToLocalTime().ToString("dd/MM HH:mm:ss")+"   "+(!latestPad.Fresh?"histórico":latestPad.Charging?"carregando":"última leitura");
 }
 void UpdatePad(){
 if(exiting||IsDisposed||!readPad||padBusy||DateTime.UtcNow<padNext)return;
 int idx=PadIndex();if(idx<3)return;var slot=slots[idx];
 bool gs=(slot.name+" "+Path.GetFileName(slot.path)).IndexOf("gamesir",StringComparison.OrdinalIgnoreCase)>=0;
 bool idle=observation.noPads;padBusy=true;padNext=DateTime.UtcNow.AddSeconds(6);
 System.Threading.ThreadPool.QueueUserWorkItem(delegate{
 bool online=false;PadReading r=null;
 try{
 var win=GameSirBattery.WindowsLevel(gs,out online);
 if(gs){
 int v=Receiver.Nova();
 if(v<0&&online){System.Threading.Thread.Sleep(160);v=Receiver.Nova();}
 var app=(v>=0&&v<100||v==255||v<0&&!online&&idle)?null:GameSirBattery.Read(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"gamesir_connect"));
 if(app!=null&&(DateTime.UtcNow-app.At).TotalSeconds>30)app=null;
 r=GameSirBattery.ChooseNova(v,app,win);
 }else r=win;
 }catch(Exception){}
 try{BeginInvoke(new Action(delegate{padBusy=false;if(exiting||IsDisposed||!readPad||PadIndex()!=idx||idx>=slots.Length||slots[idx]!=slot)return;
 if(!online&&observation.noPads&&r!=null&&r.Source!="USB")r=null;latestPad=r;
 if(btTimes.ContainsKey(slot)&&!PreferNova(slot))return;
 if(PreferNova(slot))btTimes.Remove(slot);
 if(r!=null&&r.Fresh&&r.Level>=0){
 if(gs&&r.Source=="USB"){updated.Remove(slot);charge.Remove(slot);}
 SaveLevel(slot,r.Level,r.At);
 }else{DateTime prev;int old;if((r!=null&&r.Charging)||!updated.TryGetValue(slot,out prev)||(DateTime.UtcNow-prev).TotalSeconds>30||(gs&&charge.TryGetValue(slot,out old)&&old==100)){charge.Remove(slot);updated.Remove(slot);}}
 ui.Invalidate(); }));}catch(InvalidOperationException){}
 });
 }
}














