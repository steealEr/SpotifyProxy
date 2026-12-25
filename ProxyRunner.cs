using System;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Threading;
public sealed class ProxyRunner {
 public static string Core {get {string local=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"xray.exe");if(File.Exists(local))return local;return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),@"FlyFrogLLC\Happ\core\xray.exe");}} readonly int socksPort,httpPort; public ProxyRunner(int socksPort=18781,int httpPort=18782){this.socksPort=socksPort;this.httpPort=httpPort;}
 Process child;
 public bool Running {get {return child!=null&&!child.HasExited;}}
 static bool Port(int port,bool loopback){return IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().Any(e=>e.Port==port&&(!loopback||e.Address.Equals(IPAddress.Loopback)));}
 Process StartCore(string config,bool test){
  if(!File.Exists(Core))throw new InvalidOperationException("Xray из Happ не найден.");
  var p=new Process();p.StartInfo=new ProcessStartInfo(Core,"run "+(test?"-test ":"")+"-c stdin: -format json"){UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,WorkingDirectory=Path.GetDirectoryName(Core)};
  p.OutputDataReceived+=(s,e)=>{};p.ErrorDataReceived+=(s,e)=>{};
  try{p.Start();p.BeginOutputReadLine();p.BeginErrorReadLine();p.StandardInput.WriteLine(config);p.StandardInput.Close();return p;}
  catch{try{if(!p.HasExited)p.Kill();}catch{}p.Dispose();throw;}
 }
 public bool Validate(string config){
  using(var p=StartCore(config,true)){if(!p.WaitForExit(10000)){p.Kill();p.WaitForExit(2000);return false;}return p.ExitCode==0;}
 }
 public void Start(string config){
  if(Running)return;Stop();if(Port(socksPort,false)||Port(httpPort,false))throw new InvalidOperationException("Локальный порт прокси занят. Никакие другие процессы не остановлены.");
  child=StartCore(config,false);
  for(int i=0;i<60;i++){if(!Running)break;if(Port(socksPort,true)&&Port(httpPort,true))return;Thread.Sleep(100);}
  Stop();throw new InvalidOperationException("Xray не запустил локальные порты; проверь конфигурацию.");
 }
 public void Stop(){if(child==null)return;try{if(!child.HasExited){child.Kill();child.WaitForExit(2000);}}catch{}finally{child.Dispose();child=null;}}
}

