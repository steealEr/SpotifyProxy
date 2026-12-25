using System;
using System.IO;
using System.Net;
using System.Text;
using System.Linq;
using System.Security.Cryptography;
class ImportProfile {
 static int Main(){
  try{
   string url=Console.ReadLine();Uri u;
   if(!Uri.TryCreate(url,UriKind.Absolute,out u)||u.Scheme!="https") {Console.WriteLine("ERROR: expected HTTPS subscription");return 2;}
   ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;var req=(HttpWebRequest)WebRequest.Create(u);req.Timeout=15000;req.ReadWriteTimeout=15000;req.UserAgent="SpotifyProxy/1.0";req.AllowAutoRedirect=false;
   string body;
   using(var resp=(HttpWebResponse)req.GetResponse()){if((int)resp.StatusCode!=200){Console.WriteLine("ERROR: HTTP "+(int)resp.StatusCode);return 3;}using(var sr=new StreamReader(resp.GetResponseStream(),Encoding.UTF8)){var b=new char[1000001];int n=sr.ReadBlock(b,0,b.Length);if(n==b.Length){Console.WriteLine("ERROR: response too large");return 4;}body=new string(b,0,n).Trim();}}
   if(!body.Contains("://")&&!body.StartsWith("{")&&!body.StartsWith("[")){try{string b64=body.Replace("-","+").Replace("_","/").Replace("\r","").Replace("\n","");while(b64.Length%4!=0)b64+="=";body=Encoding.UTF8.GetString(Convert.FromBase64String(b64));}catch{}}
   var candidates=body.StartsWith("{")?new[]{body}:body.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries).Where(s=>s.Trim().StartsWith("vless://",StringComparison.OrdinalIgnoreCase)).ToArray();
   Console.WriteLine("Supported candidate count: "+candidates.Length);
   var runner=new ProxyRunner();var errors=new System.Collections.Generic.Dictionary<string,int>();
   foreach(string candidate in candidates){string cfg;try{cfg=ProxyConfig.Build(candidate);if(!runner.Validate(cfg)){if(!errors.ContainsKey("Xray validation rejected"))errors["Xray validation rejected"]=0;errors["Xray validation rejected"]++;continue;}}catch(ArgumentException e){string key=e.Message;if(!errors.ContainsKey(key))errors[key]=0;errors[key]++;continue;}catch{if(!errors.ContainsKey("Other parser error"))errors["Other parser error"]=0;errors["Other parser error"]++;continue;}
    string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"profile.dpapi");
    if(File.Exists(path)){Console.WriteLine("ERROR: existing profile not overwritten");return 5;}
    File.WriteAllBytes(path,ProtectedData.Protect(Encoding.UTF8.GetBytes(cfg),null,DataProtectionScope.CurrentUser));Console.WriteLine("PASS: profile imported, Xray accepted config, encrypted locally");return 0;
   }
   foreach(var pair in errors)Console.WriteLine(pair.Value+": "+pair.Key);Console.WriteLine("ERROR: no supported exportable configuration");return 6;
  }catch(WebException e){Console.WriteLine("ERROR: request status "+e.Status);return 7;}catch{Console.WriteLine("ERROR: import failed; no credentials printed");return 8;}
 }
}


