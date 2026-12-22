internal sealed class BatteryCycle{
 int warned;
 bool full,seen;
 public string Step(int n,bool charging,bool lowEnabled,bool fullEnabled){
 if(n<0||n>100)return "";
 string result="";
 if(n>=35)warned=0;
 if(n<=95)full=false;
 if(n==100&&!full){
 if(seen&&fullEnabled)result="Carga completa";
 full=true;
 }
 if(!charging&&lowEnabled){
 int band=n<=15?2:n<=30?1:0;
 if(band>warned){warned=band;result=band==2?"Bateria crítica":"Bateria baixa";}
 }
 seen=true;return result;
 }
}
