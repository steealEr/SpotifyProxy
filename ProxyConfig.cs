using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Web;
using System.Web.Script.Serialization;
public static class ProxyConfig {
 public const int SocksPort=18781, HttpPort=18782;
 static Dictionary<string,object> D(params object[] pairs){var d=new Dictionary<string,object>();for(int i=0;i<pairs.Length;i+=2)d.Add((string)pairs[i],pairs[i+1]);return d;}
 static string S(Dictionary<string,object> d,string key){object v;return d.TryGetValue(key,out v)&&v!=null?v.ToString():"";}
 static string Q(NameValueCollection q,string key,string def){return String.IsNullOrEmpty(q[key])?def:q[key];}
 static void Put(Dictionary<string,object> d,string key,string val){if(!String.IsNullOrEmpty(val))d[key]=val;}
 static Dictionary<string,object> Vless(string text){
  Uri u;if(!Uri.TryCreate(text,UriKind.Absolute,out u)||u.Scheme!="vless"||u.Port<1||String.IsNullOrEmpty(u.Host))throw new ArgumentException("Неверная ссылка VLESS. Скопируй сервер заново.");
  string id=Uri.UnescapeDataString(u.UserInfo);Guid g;if(!Guid.TryParse(id,out g))throw new ArgumentException("VLESS: нужен корректный UUID.");
  var q=HttpUtility.ParseQueryString(u.Query); string type=Q(q,"type","tcp"), sec=Q(q,"security","none");
  if(type=="tcp")type="raw";if(type=="websocket")type="ws";
  if(sec!="tls"&&sec!="reality"&&sec!="none")throw new ArgumentException("Неподдерживаемая защита VLESS; импортируй JSON Xray.");
  if(sec=="none")throw new ArgumentException("Незащищённая VLESS-ссылка. Выбери личный сервер с TLS/REALITY или импортируй его JSON.");
  var stream=D("network",type,"security",sec);
  if(sec=="tls"){var tls=D("allowInsecure",false);Put(tls,"serverName",q["sni"]);Put(tls,"fingerprint",q["fp"]);if(!String.IsNullOrEmpty(q["alpn"]))tls["alpn"]=q["alpn"].Split(',');stream["tlsSettings"]=tls;}
  if(sec=="reality"){if(String.IsNullOrEmpty(q["pbk"])||String.IsNullOrEmpty(q["sni"]))throw new ArgumentException("VLESS REALITY: не хватает параметров сервера.");var reality=D("serverName",q["sni"],"password",q["pbk"],"fingerprint",Q(q,"fp","chrome"),"shortId",Q(q,"sid",""));Put(reality,"spiderX",q["spx"]);stream["realitySettings"]=reality;}
  if(type=="ws"){var t=D("path",Q(q,"path","/"));Put(t,"host",q["host"]);stream["wsSettings"]=t;}
  else if(type=="grpc"){stream["grpcSettings"]=D("serviceName",Q(q,"serviceName",""),"multiMode",q["mode"]=="multi");}
  else if(type=="xhttp"||type=="splithttp"){stream["network"]="xhttp";var t=D("path",Q(q,"path","/"),"mode",Q(q,"mode","auto"));Put(t,"host",q["host"]);if(!String.IsNullOrEmpty(q["extra"])){object extra;try{extra=new JavaScriptSerializer().DeserializeObject(q["extra"]);}catch{throw new ArgumentException("Invalid XHTTP extra JSON.");}if(!(extra is Dictionary<string,object>))throw new ArgumentException("Invalid XHTTP extra object.");t["extra"]=extra;}stream["xhttpSettings"]=t;}
  else if(type=="httpupgrade"){var t=D("path",Q(q,"path","/"));Put(t,"host",q["host"]);stream["httpupgradeSettings"]=t;}
  else if(type!="raw"||(!String.IsNullOrEmpty(q["headerType"])&&q["headerType"]!="none"))throw new ArgumentException("Этот транспорт импортируется через JSON Xray.");
  var user=D("id",id,"encryption",Q(q,"encryption","none"));Put(user,"flow",q["flow"]);
  return D("tag","proxy","protocol","vless","settings",D("vnext",new object[]{D("address",u.DnsSafeHost,"port",u.Port,"users",new object[]{user})}),"streamSettings",stream);
 }
 static Dictionary<string,object> JsonOutbound(string input,JavaScriptSerializer j){
  object parsed;try{parsed=j.DeserializeObject(input);}catch{throw new ArgumentException("Нужен JSON конфигурации Xray или ссылка VLESS.");}
  var root=parsed as Dictionary<string,object>;if(root==null)throw new ArgumentException("Нужен один JSON-объект Xray.");
  object value;object[] outs=root.TryGetValue("outbounds",out value)?value as object[]:new object[]{root};
  if(outs==null)throw new ArgumentException("В JSON нет исходящих подключений Xray.");
  var candidates=new List<Dictionary<string,object>>();var allowed=new HashSet<string>{"vless","vmess","trojan","shadowsocks","socks","http"};
  foreach(var item in outs){var d=item as Dictionary<string,object>;if(d!=null&&allowed.Contains(S(d,"protocol")))candidates.Add(d);}
  if(candidates.Count!=1)throw new ArgumentException("Нужен JSON с одним личным сервером; цепочки и балансировщики не поддерживаются.");
  var o=candidates[0];if(o.ContainsKey("proxySettings"))throw new ArgumentException("Цепочки прокси не поддерживаются.");
  object st;var stream=o.TryGetValue("streamSettings",out st)?st as Dictionary<string,object>:null;if(stream!=null&&stream.ContainsKey("sockopt"))throw new ArgumentException("JSON содержит специальные параметры сокетов; импортируй обычную ссылку VLESS.");
  o.Remove("sendThrough");o["tag"]="proxy";return o;
 }
 public static string Build(string text){
  text=(text??"").Trim();if(text.Length==0||text.Length>1000000)throw new ArgumentException("Буфер пуст или слишком большой.");
  var j=new JavaScriptSerializer();j.MaxJsonLength=2000000; var outbound=text.StartsWith("vless://",StringComparison.OrdinalIgnoreCase)?Vless(text):JsonOutbound(text,j);
  return j.Serialize(D("log",D("loglevel","none"),"inbounds",new object[]{D("listen","127.0.0.1","port",SocksPort,"protocol","socks","settings",D("auth","noauth","udp",false)),D("listen","127.0.0.1","port",HttpPort,"protocol","http","settings",D())},"outbounds",new object[]{outbound}));
 }
}

