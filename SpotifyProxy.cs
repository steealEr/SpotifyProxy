using System;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

static class Program {
 [STAThread] static void Main(string[] args){
  bool first;using(var m=new Mutex(true,@"Local\SpotifyProxy.Tray",out first)){
   if(!first){if(!args.Contains("--watch"))MessageBox.Show("SpotifyProxy уже работает. Открой его значок рядом с часами.","SpotifyProxy");return;}
   Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
   Application.Run(new TrayApp(args.Contains("--watch")));
  }
 }
}
sealed class TrayApp:ApplicationContext {
 const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
 readonly string configPath=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"profile.dpapi");
 readonly ProxyRunner proxy=new ProxyRunner();
 readonly NotifyIcon icon=new NotifyIcon();
 readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer();
 readonly ToolStripMenuItem status=new ToolStripMenuItem("Не настроен"){Enabled=false};
 readonly ToolStripMenuItem startup=new ToolStripMenuItem("Автозапуск с Windows");
 string config;DateTime nextTry=DateTime.MinValue,grace=DateTime.MinValue;bool paused;
 void Tip(string text){icon.Text=("SpotifyProxy: "+text).Length<=63?"SpotifyProxy: "+text:"SpotifyProxy";status.Text=text;}
 void Info(string text){MessageBox.Show(text,"SpotifyProxy",MessageBoxButtons.OK,MessageBoxIcon.Information);}
 void Error(string text){MessageBox.Show(text,"SpotifyProxy",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
 public TrayApp(bool silent){
  icon.Icon=SystemIcons.Information;icon.Visible=true;var menu=new ContextMenuStrip();
  menu.Items.Add(status);menu.Items.Add(new ToolStripSeparator());
  menu.Items.Add("Импорт из буфера обмена",null,(s,e)=>Import());
  menu.Items.Add("Открыть Spotify",null,(s,e)=>OpenSpotify());
  menu.Items.Add("Настройки Spotify",null,(s,e)=>ShowInstructions());
  var pause=new ToolStripMenuItem("Остановить прокси"){CheckOnClick=true};pause.CheckedChanged+=(s,e)=>{paused=pause.Checked;if(paused)proxy.Stop();nextTry=DateTime.MinValue;Tick();};menu.Items.Add(pause);
  startup.CheckOnClick=false;startup.Click+=(s,e)=>{try{SetStartup(!startup.Checked);}catch{Error("Не удалось изменить ваш автозапуск.");}};menu.Items.Add(startup);
  menu.Items.Add("Выход",null,(s,e)=>ExitThread());icon.ContextMenuStrip=menu;icon.DoubleClick+=(s,e)=>{if(config==null)Import();else ShowInstructions();};
  try{if(File.Exists(configPath))config=Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(configPath),null,DataProtectionScope.CurrentUser));}catch{config=null;}
  using(var k=Registry.CurrentUser.OpenSubKey(RunKey)){startup.Checked=k!=null&&k.GetValue("SpotifyProxy.Tray")!=null;}
  timer.Interval=1000;timer.Tick+=(s,e)=>Tick();timer.Start();Tick();
  if(!silent&&config==null){Info("Скопируй из Happ JSON одного личного сервера или ссылку VLESS. Затем нажми правой кнопкой на значок SpotifyProxy рядом с часами → Импорт из буфера обмена. Ключ останется на ПК.");}
 }
 void SetStartup(bool enable){
  using(var k=Registry.CurrentUser.CreateSubKey(RunKey)){
   if(enable)k.SetValue("SpotifyProxy.Tray","\""+Application.ExecutablePath+"\" --watch");
   else k.DeleteValue("SpotifyProxy.Tray",false);
  }startup.Checked=enable;
 }
 void Import(){
  try{
   if(!Clipboard.ContainsText())throw new ArgumentException("Скопируй JSON одного сервера или ссылку VLESS из Happ.");
   string built=ProxyConfig.Build(Clipboard.GetText());
   if(!proxy.Validate(built))throw new ArgumentException("Xray отклонил конфигурацию. Выбери другой сервер или экспортируй полный JSON.");
   var data=ProtectedData.Protect(Encoding.UTF8.GetBytes(built),null,DataProtectionScope.CurrentUser);
   File.WriteAllBytes(configPath,data);proxy.Stop();config=built;paused=false;nextTry=DateTime.MinValue;
   try{SetStartup(true);}catch{Info("Профиль сохранён. Автозапуск не удалось включить; можно запустить ярлык вручную.");}
   Tick();ShowInstructions();
  }catch(ArgumentException e){Error(e.Message);}catch{Error("Импорт не удался. Проверь буфер обмена и Xray. Данные не отправлялись.");}
 }
 void ShowInstructions(){Info("В Spotify → Settings → Proxy Settings:\nТип: SOCKS5\nHost: 127.0.0.1\nPort: 18781\nЛогин и пароль пустые.\n\nЕсли не играет, попробуй HTTP и порт 18782. Закрой Spotify полностью и открой снова.\n\nПрокси включается при работе Spotify и выключается после выхода из него. Системный прокси, маршруты и DNS не меняются.");}
 bool SpotifyRunning(){int session=Process.GetCurrentProcess().SessionId;foreach(var p in Process.GetProcessesByName("Spotify")){using(p){try{if(p.SessionId==session)return true;}catch{}}}return false;}
 void OpenSpotify(){
  if(config==null){Import();if(config==null)return;}
  paused=false;nextTry=DateTime.MinValue;grace=DateTime.UtcNow.AddSeconds(15);
  try{proxy.Start(config);Process.Start(new ProcessStartInfo("spotify:"){UseShellExecute=true});Tip("Прокси запущен");}
  catch(InvalidOperationException e){Error(e.Message);}catch{Error("Не удалось открыть Spotify. Запусти его обычным ярлыком.");}
 }
 void Tick(){
  if(config==null){Tip("Не настроен");return;}
  if(paused){proxy.Stop();Tip("Пауза");return;}
  bool active=SpotifyRunning()||DateTime.UtcNow<grace;
  if(!active){proxy.Stop();Tip("Ожидание Spotify");return;}
  if(proxy.Running){Tip("Прокси запущен");return;}
  if(DateTime.UtcNow<nextTry)return;
  try{proxy.Start(config);Tip("Прокси запущен");}catch{nextTry=DateTime.UtcNow.AddSeconds(30);Tip("Ошибка Xray, повтор через 30 сек.");}
 }
 protected override void ExitThreadCore(){timer.Stop();proxy.Stop();icon.Visible=false;icon.Dispose();base.ExitThreadCore();}
}

