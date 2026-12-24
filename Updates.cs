using System;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

partial class Dock {
 const int CurrentBeta=18;
 const string ReleasesUrl="https://github.com/welbmb-collab/WelHub/releases";
 [DataContract] sealed class ReleaseInfo {
 [DataMember] public string tag_name{get;set;}
 [DataMember] public bool draft{get;set;}
 [DataMember] public ReleaseFile[] assets{get;set;}
 }
 [DataContract] sealed class ReleaseFile {
 [DataMember] public string name{get;set;} [DataMember] public string digest{get;set;} [DataMember] public string browser_download_url{get;set;}
 internal int version;
 }
 static ReleaseFile Newer(byte[] data){
 ReleaseInfo[] rows;
 using(var input=new MemoryStream(data))
 rows=(ReleaseInfo[])new DataContractJsonSerializer(typeof(ReleaseInfo[])).ReadObject(input);
 ReleaseFile best=null;
 foreach(var row in rows){
 if(row==null||row.draft||row.assets==null)continue;
 var m=Regex.Match(row.tag_name??"",@"^v2\.0-beta([1-9][0-9]{0,5})\z");
 if(!m.Success)continue;
 int n=int.Parse(m.Groups[1].Value);
 if(n<=CurrentBeta||best!=null&&best.version>=n)continue;
 string name="WelHub-2.0-beta"+n+".zip";
 foreach(var asset in row.assets){
 if(asset==null||asset.name!=name||asset.browser_download_url!=ReleasesUrl+"/download/"+row.tag_name+"/"+name)continue;
 asset.version=n;best=asset;
 }}
 return best;
 }
 static byte[] Limited(Stream stream,int limit){
 using(var result=new MemoryStream()){
 byte[] buf=new byte[32768];int n;
 while((n=stream.Read(buf,0,buf.Length))!=0){
 if(result.Length+n>limit)throw new InvalidDataException();
 result.Write(buf,0,n);}
 return result.ToArray();}
 }
 static byte[] FetchRelease(string url,int max){
 for(int attempt=0;attempt<4;attempt++){
 var uri=new Uri(url);
 if(uri.Scheme!="https"||!uri.IsDefaultPort||uri.UserInfo!=""||
 (uri.Host!="api.github.com"&&uri.Host!="github.com"&&uri.Host!="release-assets.githubusercontent.com"&&uri.Host!="objects.githubusercontent.com"))throw new InvalidDataException();
 var req=(HttpWebRequest)WebRequest.Create(uri);
 req.AllowAutoRedirect=false;req.Timeout=15000;req.ReadWriteTimeout=15000;req.UserAgent="WelHub/2.0";
 using(var res=(HttpWebResponse)req.GetResponse()){
 if((int)res.StatusCode>=300&&(int)res.StatusCode<400){url=new Uri(uri,res.Headers["Location"]).AbsoluteUri;continue;}
 if(res.StatusCode!=HttpStatusCode.OK)throw new InvalidDataException();
 using(var body=res.GetResponseStream())return Limited(body,max);
 }}
 throw new IOException();
 }
 static string PackageHash(byte[] bytes){
 using(var sha=SHA256.Create())return "sha256:"+BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();
 }
 static byte[] ReadBuild(byte[] bytes,string digest){
 if(PackageHash(bytes)!=digest)throw new InvalidDataException("SHA-256");
 using(var archive=new ZipArchive(new MemoryStream(bytes),ZipArchiveMode.Read)){
 byte[] exe=null;
 foreach(var file in archive.Entries){
 if(file.FullName!="WelHub.exe")continue;
 if(exe!=null)throw new InvalidDataException();
 using(var s=file.Open())exe=Limited(s,48*1024*1024);
 }
 if(exe==null||exe.Length<64||exe[0]!=77||exe[1]!=90)throw new InvalidDataException();
 return exe;}
 }
 static string InstallBuild(byte[] exe,string target){
 string tmp=target+"."+Guid.NewGuid().ToString("N")+".tmp",backup=tmp+".bak";
 using(var output=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None))output.Write(exe,0,exe.Length);
 try{File.Replace(tmp,target,backup);return backup;}
 finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 bool checkingBuild,installedBuild;
 bool autoCheck=Flag("UpdateCheck",true);
 ReleaseFile availableBuild;
 void UpdatesMenu(int x,int y){
 Pop(x,y,delegate(ToolStripItemCollection items){
 Item(items,"Verificar agora",()=>CheckBuild(true));
 Item(items,(autoCheck?"✓  ":"")+"Verificar ao iniciar",delegate{Write("UpdateCheck",!autoCheck);autoCheck=!autoCheck;});
 Item(items,"Versões no GitHub",delegate{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(ReleasesUrl){UseShellExecute=true});});
 });
 }
 async void CheckBuild(bool manual){
 if(checkingBuild||installedBuild||exiting||IsDisposed)return;
 checkingBuild=true;ui.Invalidate();
 try{
 var asset=await Task.Run(()=>Newer(FetchRelease("https://api.github.com/repos/welbmb-collab/WelHub/releases?per_page=30",4194304)));
 if(exiting||IsDisposed)return;
 availableBuild=asset;
 if(asset==null){if(manual)MessageBox.Show(this,"Nenhuma beta 2.0 mais recente encontrada.","WelHub");return;}
 if(!manual){
 if(tray.Visible)tray.ShowBalloonTip(5000,"WelHub","Beta "+asset.version+" disponível em Configurações > Atualizações.",ToolTipIcon.Info);
 return;}
 if(!Regex.IsMatch(asset.digest??"",@"^sha256:[0-9a-f]{64}\z"))throw new InvalidDataException();
 if(MessageBox.Show(this,"Baixar e aplicar a beta "+asset.version+" do GitHub? A alteração vale na próxima abertura. A versão atual ficará em uma cópia .bak.","WelHub",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
 var exe=await Task.Run(()=>ReadBuild(FetchRelease(asset.browser_download_url,33554432),asset.digest));
 if(exiting||IsDisposed)return;
 string backup=InstallBuild(exe,Application.ExecutablePath);
 installedBuild=true;
 MessageBox.Show(this,"Atualização aplicada. Saia do WelHub e abra novamente. Backup em "+backup,"WelHub");
 }catch(Exception ex){
 if(manual&&!IsDisposed&&!exiting)MessageBox.Show(this,ex is InvalidDataException?"Falha de integridade. Instalação cancelada.":"Não foi possível consultar ou aplicar a atualização. Confira a conexão e o acesso à pasta.","WelHub");
 }finally{checkingBuild=false;if(!IsDisposed)ui.Invalidate();}
 }
}

