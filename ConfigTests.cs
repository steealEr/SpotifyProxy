using System;
using System.Collections.Generic;
using System.Web.Script.Serialization;
class ConfigTests {
 static void Check(bool ok,string name){if(!ok)throw new Exception(name);}
 static int Main(){try{
 var source="{\"inbounds\":[{\"listen\":\"0.0.0.0\",\"port\":1234,\"protocol\":\"tun\"}],\"outbounds\":[{\"protocol\":\"vless\",\"tag\":\"remote\",\"settings\":{\"vnext\":[{\"address\":\"example.invalid\",\"port\":443,\"users\":[{\"id\":\"00000000-0000-4000-8000-000000000001\",\"encryption\":\"none\"}]}]}},{\"protocol\":\"freedom\"}]}";
 var d=new JavaScriptSerializer().DeserializeObject(ProxyConfig.Build(source)) as Dictionary<string,object>; var ins=(object[])d["inbounds"]; var outs=(object[])d["outbounds"];
 Check(ins.Length==2,"two inbounds"); foreach(Dictionary<string,object> i in ins) Check((string)i["listen"]=="127.0.0.1","loopback only"); Check(outs.Length==1,"no direct fallback");
 Check(((Dictionary<string,object>)outs[0])["protocol"].ToString()=="vless","remote kept");
 bool invalid=false;try{ProxyConfig.Build("{\"outbounds\":[{\"protocol\":\"freedom\"}]}");}catch(ArgumentException){invalid=true;}Check(invalid,"reject direct");
 var v=ProxyConfig.Build("vless://00000000-0000-4000-8000-000000000001@example.invalid:443?security=tls&type=ws&path=%2Fmusic&host=example.invalid&sni=example.invalid#test");Check(v.Contains("wsSettings"),"VLESS WS parsed");
 var x=ProxyConfig.Build("vless://00000000-0000-4000-8000-000000000001@example.invalid:443?security=tls&type=xhttp&path=%2Fmusic&extra=%7B%22xPaddingBytes%22%3A%22100-500%22%7D");Check(x.Contains("xPaddingBytes"),"XHTTP extra kept");Console.WriteLine("PASS: loopback, remote only, direct rejected, VLESS WS");return 0;
 }catch(Exception e){Console.WriteLine("FAIL: "+e.Message);return 1;}}
}

