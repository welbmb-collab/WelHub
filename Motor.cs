using System;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;
partial class Dock {
 const string APOKey=@"SOFTWARE\EqualizerAPO";
 static string MotorDir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"WelHub APO");
 static string MotorConfig=Path.Combine(MotorDir,"config");
 static string[] FilesAPO={"EqualizerAPO.dll","Endpoint.exe","msvcp140.dll","msvcp140_1.dll","msvcp140_2.dll","vcruntime140.dll","vcruntime140_1.dll","fftw3f.dll","sndfile.dll","License.txt"};
 static string MotorFile(string name){return Path.Combine(MotorDir,name);}
 static bool OwnMotor(){return Object.Equals(Registry.GetValue(@"HKEY_LOCAL_MACHINE\"+APOKey,"WelHubEngine",null),MotorDir)&&Object.Equals(Registry.GetValue(@"HKEY_LOCAL_MACHINE\"+APOKey,"InstallPath",null),MotorDir);}
 static string ConfigFile(){
 if(OwnMotor())return Path.Combine(MotorConfig,"config.txt");
 return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"EqualizerAPO","config","config.txt");
 }
 static void VerifyMotor(){
 foreach(string folder in new[]{MotorDir,MotorConfig})if((File.GetAttributes(folder)&FileAttributes.ReparsePoint)!=0)throw new IOException("Pasta do motor inválida.");
 foreach(string file in FilesAPO)using(var src=typeof(Dock).Assembly.GetManifestResourceStream(file))using(var sha=System.Security.Cryptography.SHA256.Create())using(var local=File.OpenRead(MotorFile(file))){
 if(Convert.ToBase64String(sha.ComputeHash(src))!=Convert.ToBase64String(sha.ComputeHash(local)))throw new IOException("Componente diferente do pacote. Verifique "+file);
 }}
 static int MotorRun(string exe,string args){
 using(var p=System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(exe,args){UseShellExecute=false,WorkingDirectory=MotorDir,CreateNoWindow=true})){
 if(exe.EndsWith("regsvr32.exe"))p.WaitForExit();else if(!p.WaitForExit(15000))throw new IOException("A operação demorou. Confira o estado antes de repetir.");return p.ExitCode;}}
 static int RouteMotor(string op,string id){return MotorRun(MotorFile("Endpoint.exe"),op+" "+Guid.Parse(id).ToString("B"));}
 static void RegisterMotor(bool install){
 if(MotorRun(Path.Combine(Environment.SystemDirectory,"regsvr32.exe"),(install?"":"/u ")+"\""+MotorFile("EqualizerAPO.dll")+"\"")!=0)throw new IOException("O Windows não concluiu o registro do APO.");}
 static void DeployMotor(){
 if(Directory.Exists(MotorDir)||Registry.LocalMachine.OpenSubKey(APOKey)!=null||Directory.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"EqualizerAPO")))throw new IOException("Já existe uma instalação do APO. Confira a instalação existente antes de continuar.");
 Directory.CreateDirectory(MotorDir);
 bool registered=false,created=false;
 try{
 Directory.CreateDirectory(MotorConfig);
 foreach(string file in FilesAPO)using(var src=typeof(Dock).Assembly.GetManifestResourceStream(file))using(var dst=new FileStream(MotorFile(file),FileMode.CreateNew,FileAccess.Write))src.CopyTo(dst);
 VerifyMotor();File.WriteAllText(Path.Combine(MotorConfig,"config.txt"),"");
 using(var k=Registry.LocalMachine.CreateSubKey(APOKey)){created=true;k.SetValue("InstallPath",MotorDir);k.SetValue("ConfigPath",MotorConfig);k.SetValue("WelHubEngine",MotorDir);}
 RegisterMotor(true);registered=true;
 }catch{
 if(!registered){
 if(created)Registry.LocalMachine.DeleteSubKey(APOKey,false);
 foreach(string f in FilesAPO)File.Delete(MotorFile(f));File.Delete(Path.Combine(MotorConfig,"config.txt"));
 if(Directory.Exists(MotorConfig))Directory.Delete(MotorConfig);Directory.Delete(MotorDir);}
 throw;}
 }
 static readonly bool bundled=Array.IndexOf(typeof(Dock).Assembly.GetManifestResourceNames(),"Endpoint.exe")>=0;
 bool PrepareMotor(){
 if(!bundled&&!eqAvailable){MessageBox.Show(this,"Esta compilação requer Equalizer APO instalado separadamente.");return false;}
 if(!Outputs().ContainsKey(eqTarget)){MessageBox.Show(this,"Selecione uma saída conectada.");return false;}
 if((!bundled||!OwnMotor())&&eqAvailable)return true;
 if(!elevated){MessageBox.Show(this,"Abra o WelHub como administrador para configurar o motor.");return false;}
 bool fresh=!OwnMotor();
 if(!fresh){VerifyMotor();int status=RouteMotor("status",eqTarget);if(status==0)return true;if(status!=10)throw new IOException("Não foi possível consultar a saída.");}
 if(MessageBox.Show(this,(fresh?"Instalar o Equalizer APO 1.4.2 incluído no WelHub e registrar o componente no Windows?":"Ativar o componente instalado?")+"\n\nSaída: "+eqName+"\n\nEsta versão de teste modifica os efeitos da saída e pode exigir reinicialização. O Windows pode bloquear o componente sem assinatura. As proteções do Windows serão mantidas. Desligar retira o filtro. Desvincular restaura a associação anterior da saída.","Ativar processamento de áudio",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return false;
 if(fresh)DeployMotor();
 apoFile=ConfigFile();InspectEq();
 if(RouteMotor("attach",eqTarget)!=0)throw new IOException("Não foi possível ativar o APO. Confira a conexão e se os aprimoramentos de áudio já estão habilitados.");
 Write("EQApproved",eqTarget);MessageBox.Show(this,"Saída vinculada. Reinicie o Windows antes de avaliar o efeito. Se não funcionar, desligue e desvincule a saída.","WelHub");return true;
 }
 void DetachMotor(){
 try{
 if(eqLive){MessageBox.Show(this,"Desligue o filtro primeiro.");return;}
 if(!OwnMotor()||!elevated||!Outputs().ContainsKey(eqTarget))throw new IOException("Selecione uma saída ativa e abra como administrador.");
 VerifyMotor();if(RouteMotor("status",eqTarget)!=0)throw new IOException("Nenhum vínculo confirmado nesta saída.");
 if(MessageBox.Show(this,"Restaurar os efeitos anteriores de "+eqName+"? O motor ficará instalado.","WelHub",MessageBoxButtons.YesNo)==DialogResult.Yes){
 if(RouteMotor("detach",eqTarget)!=0)throw new IOException("Falha ao desvincular.");MessageBox.Show(this,"Saída desvinculada. Reinicie o Windows.");}
 }catch(Exception ex){MessageBox.Show(this,ex.Message);}
 }
}


