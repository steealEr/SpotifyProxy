using System;
using System.Net;
using System.Net.NetworkInformation;
using System.Linq;
using System.Threading;
class RunnerTests {
 static void C(bool b,string m){if(!b)throw new Exception(m);}
 static bool Listening(int port){return IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().Any(e=>e.Port==port&&e.Address.Equals(IPAddress.Loopback));}
 static int Main(){var r=new ProxyRunner(18791,18792);try{
 string config="{\"log\":{\"loglevel\":\"none\"},\"inbounds\":[{\"listen\":\"127.0.0.1\",\"port\":18791,\"protocol\":\"socks\",\"settings\":{\"auth\":\"noauth\",\"udp\":false}},{\"listen\":\"127.0.0.1\",\"port\":18792,\"protocol\":\"http\"}],\"outbounds\":[{\"protocol\":\"blackhole\"}]}";
 C(r.Validate(config),"valid synthetic config");C(!r.Validate("not json"),"bad config rejected");r.Start(config);
 C(Listening(18791)&&Listening(18792),"listeners active");r.Stop();Thread.Sleep(250);
 C(!Listening(18791)&&!Listening(18792),"listeners stopped");Console.WriteLine("PASS: actual Xray config test, local listeners, shutdown.");return 0;
 }catch(Exception e){Console.WriteLine("FAIL: "+e.Message);return 1;}finally{r.Stop();}}
}

