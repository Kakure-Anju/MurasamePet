using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using System.Drawing;
using Microsoft.Win32;

partial class Pet {
 // Only request the executable path. No VM access, input, hooks or Steam account data.
 [DllImport("kernel32.dll",EntryPoint="OpenProcess")]
 static extern IntPtr SteamQueryHandle(int access,bool inherit,int pid);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,EntryPoint="QueryFullProcessImageNameW",ExactSpelling=true)]
 static extern bool SteamImage(IntPtr handle,int flags,StringBuilder path,ref int length);
 [DllImport("kernel32.dll",EntryPoint="CloseHandle")]
 static extern bool SteamClose(IntPtr handle);
 static string SteamPathOf(int pid){
  var h=SteamQueryHandle(0x1000,false,pid);
  if(h==IntPtr.Zero)return "";
  try{int n=32768;var b=new StringBuilder(n);return SteamImage(h,0,b,ref n)?b.ToString():"";}
  finally{SteamClose(h);}
 }
 public class SteamApp {public string Id,Name,Folder;}
 static string VdfText(string text,string key){
  var m=Regex.Match(text,"\""+key+"\"\\s+\"((?:[^\"\\\\]|\\\\.)*)\"",RegexOptions.IgnoreCase);
  return m.Groups[1].Value.Replace("\\\\","\\").Replace("\\\"","\"");
 }
 static List<SteamApp> SteamCatalog(string root){
  var apps=new List<SteamApp>();
  var paths=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  if(String.IsNullOrEmpty(root))return apps;
  paths.Add(root.Replace('/','\\'));
  try{
   var file=Path.Combine(root,"steamapps","libraryfolders.vdf");
   foreach(string line in File.ReadLines(file)){
    string path=VdfText(line,"path");
    if(Regex.IsMatch(path,@"^[a-zA-Z]:\\"))paths.Add(path);
   }
  }catch(IOException){}catch(UnauthorizedAccessException){}
  foreach(var lib in paths)try{
   string dir=Path.Combine(lib,"steamapps");
   foreach(var file in Directory.GetFiles(dir,"appmanifest_*.acf"))try{
    if(new FileInfo(file).Length>4194304)continue;
    string raw=File.ReadAllText(file),id=VdfText(raw,"appid"),name=VdfText(raw,"name"),folder=VdfText(raw,"installdir");
    if(!Regex.IsMatch(id,@"^\d{1,10}$")||String.IsNullOrWhiteSpace(name)||String.IsNullOrWhiteSpace(folder)||
       folder.IndexOfAny(Path.GetInvalidFileNameChars())>=0||folder=="."||folder==".."||
       id=="431960"||id=="228980"||id=="250820")continue;
    apps.Add(new SteamApp{Id=id,Name=name,Folder=Path.Combine(dir,"common",folder)+"\\"});
   }catch(IOException){}catch(UnauthorizedAccessException){}
  }catch(IOException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}
  return apps;
 }
 static List<SteamApp> LocalSteam(){
  string[] keys={@"HKEY_CURRENT_USER\Software\Valve\Steam",@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam",@"HKEY_LOCAL_MACHINE\SOFTWARE\Valve\Steam"};
  for(int i=0;i<keys.Length;i++)try{
   string root=Registry.GetValue(keys[i],i==0?"SteamPath":"InstallPath",null) as string;
   if(!String.IsNullOrEmpty(root)&&Regex.IsMatch(root,@"^[a-zA-Z]:[\\/]")&&Directory.Exists(Path.Combine(root,"steamapps")))return SteamCatalog(root);
  }catch(Exception){continue;}
  return new List<SteamApp>();
 }
 static SteamApp SteamMatch(List<SteamApp> apps,string path){
  return apps.Find(a=>path.StartsWith(a.Folder,StringComparison.OrdinalIgnoreCase));
 }
 public class SteamRow {public string Name="",Day="";public double Total,Today;public long Last;}
 public class SteamLog {
  public bool Enabled;
  public Dictionary<string,SteamRow> Games=new Dictionary<string,SteamRow>();
  public void Credit(SteamApp app,DateTime end,double seconds){
   SteamRow row;
   if(!Games.TryGetValue(app.Id,out row))Games[app.Id]=row=new SteamRow();
   string day=end.ToString("yyyyMMdd");
   if(row.Day!=day){row.Day=day;row.Today=0;}
   row.Name=app.Name;row.Last=end.Ticks;row.Total+=seconds;
   row.Today+=Math.Min(seconds,end.TimeOfDay.TotalSeconds);
  }
 }
 static readonly string steamFile=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"steam-companion.json");
 SteamLog steam=new SteamLog();
 List<SteamApp> steamApps=new List<SteamApp>();
 Task<List<SteamApp>> steamScan;
 SteamApp steamActive,steamCached;
 string steamExe="";
 int steamPid;
 double steamNext,steamTick,steamSave;
 bool steamDirty,steamError,steamDamaged;
 void LoadSteam(){
  if(!File.Exists(steamFile))return;
  try{
   var data=new JavaScriptSerializer().Deserialize<SteamLog>(File.ReadAllText(steamFile));
   if(data==null||data.Games==null||data.Games.Values.Any(x=>x==null||x.Last<0||x.Last>DateTime.MaxValue.Ticks))throw new InvalidDataException();
   steam=data;
  }catch{steamDamaged=true;}
 }
 void SaveSteam(){
  if(!steamDirty||steamDamaged||testing)return;
  try{
   string tmp=steamFile+".tmp";
   File.WriteAllText(tmp,new JavaScriptSerializer().Serialize(steam));
   if(File.Exists(steamFile))File.Replace(tmp,steamFile,null);else File.Move(tmp,steamFile);
   steamDirty=steamError=false;
  }catch{steamError=true;}
  steamSave=Now+30;
 }
 SteamApp ForegroundSteam(){
  if(steamApps.Count==0)return null;
  var h=GetForegroundWindow();int pid;
  if(h==IntPtr.Zero||!IsWindowVisible(h)||IsIconic(h)||GetWindowThreadProcessId(h,out pid)==0||pid==selfId){steamPid=0;return null;}
  if(pid!=steamPid){
   var path=SteamPathOf(pid);steamExe=ExeKey(path);steamCached=SteamMatch(steamApps,path);steamPid=pid;
  }
  return steamCached;
 }
 void SteamSample(SteamApp app,double t,DateTime end){
  double dt=t-steamTick;
  if(app!=null&&steamActive!=null&&app.Id==steamActive.Id&&dt>0&&dt<=3){
   steam.Credit(app,end,dt);steamDirty=true;
  }
  bool changed=app!=steamActive;
  steamActive=app;steamTick=t;
  if(changed||t>=steamSave)SaveSteam();
 }
 void PollSteam(){
  if(!steam.Enabled||testing)return;
  double t=Now;
  if(t>=steamNext)steamPid=0;
  if(steamScan!=null&&steamScan.IsCompleted){
   steamApps=steamScan.Result;steamScan=null;steamPid=0;
  }
  if(steamScan==null&&t>=steamNext){
   steamScan=Task.Run(()=>LocalSteam());steamNext=t+300;
  }
  SteamApp app=null;
  try{
   app=ForegroundSteam();
   if(app!=null&&Listed(gp.Except,steamExe))app=null;
  }catch{app=null;}
  SteamSample(app,t,DateTime.Now);
 }
 static string SteamDuration(double s){
  return ((long)s/3600).ToString("00")+":"+((long)s/60%60).ToString("00")+":"+((long)s%60).ToString("00");
 }
 void SteamStats(){
  using(var f=Sheet("Steam 游戏陪伴",724,474))
  using(var tick=new Timer{Interval=1000}){
   f.Icon=portrait;
   var toggle=new SwitchBox{Text="Steam 状态感知与统计",Left=20,Top=16,Width=273,Height=38,Checked=steam.Enabled,Enabled=!steamDamaged};
   var status=Note("",307,19,402);status.ForeColor=Berry;
   var totals=Note("",22,66,680);totals.ForeColor=Berry;
   var view=new ListView{View=View.Details,Left=22,Top=108,Width=680,Height=216,FullRowSelect=true,BorderStyle=BorderStyle.None,HeaderStyle=ColumnHeaderStyle.Nonclickable,ForeColor=Plum,BackColor=Color.White,HideSelection=false};
   var empty=Note("暂无记录。开启后，在前台游玩 Steam 游戏即可开始统计。",85,188,565);
   empty.BackColor=Color.White;
   var hint=Note("仅统计前台时长，切出即暂停。窗口化游戏也会触发已开启的游戏模式。",22,331,684);
   var privacy=Note("记录仅保存在本机。可在「游戏模式」的排除名单中忽略指定程序。",22,366,684);
   var refresh=Tile("刷新游戏库",22,418,160,delegate{steamNext=0;steamPid=0;PollSteam();});
   var clear=Tile("清空记录",398,418,145,delegate{
    if(MessageBox.Show(f,"删除本机全部 Steam 陪伴记录？此操作无法撤销。","丛雨",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
    steam.Games.Clear();steamTick=Now;steamDamaged=false;toggle.Enabled=true;steamDirty=true;SaveSteam();
   });
   f.Controls.AddRange(new Control[]{toggle,status,totals,view,empty,hint,privacy,refresh,clear,Tile("返回",558,418,144,delegate{f.Close();})});
   empty.BringToFront();StyleWindow(f);
   int w=view.ClientSize.Width-SystemInformation.VerticalScrollBarWidth-4;
   view.Columns.Add("游戏",w*39/100);view.Columns.Add("今日",w*18/100);view.Columns.Add("累计",w*19/100);view.Columns.Add("最近游玩",w*24/100);
   string last="";
   Action render=delegate{
    refresh.Enabled=steam.Enabled&&steamScan==null;clear.Enabled=steam.Games.Count>0||steamDamaged;
    status.Text=steamDamaged?"记录损坏，请先另存文件再清空":steamError?"保存失败，请检查目录权限":!steam.Enabled?"已关闭   ·   保留本机记录":steamActive!=null?"正在陪伴   ·   "+steamActive.Name:steamScan!=null?"正在读取本地游戏库…":steamApps.Count==0?"未找到 Steam 游戏，请检查游戏库":"等待游戏进入前台   ·   "+steamApps.Count+" 个应用";
    string day=DateTime.Now.ToString("yyyyMMdd");
    var rows=steam.Games.Values;
    string summary="今日  "+SteamDuration(rows.Sum(x=>x.Day==day?x.Today:0))+"      累计  "+SteamDuration(rows.Sum(x=>x.Total))+"      陪伴游戏  "+rows.Count+" 款";
    if(last==summary)return;
    totals.Text=last=summary;empty.Visible=rows.Count==0;
    view.BeginUpdate();view.Items.Clear();
    foreach(var r in rows.OrderByDescending(x=>x.Last)){
     view.Items.Add(new ListViewItem(new[]{r.Name,SteamDuration(r.Day==day?r.Today:0),SteamDuration(r.Total),new DateTime(r.Last).ToString("MM-dd HH:mm")}));
    }
    view.EndUpdate();
   };
   toggle.CheckedChanged+=delegate{
    steam.Enabled=toggle.Checked;steamNext=0;steamPid=0;steamActive=null;steamApps.Clear();
    steamDirty=true;SaveSteam();PollSteam();render();
   };
   render();tick.Tick+=delegate{render();};tick.Start();
   if(testing){f.Show();Shot(f,"steam-stats");f.Close();}else f.ShowDialog();
  }
 }
 void TestSteam(){
  var a=new SteamApp{Id="1",Name="示例游戏",Folder=@"G:\SteamLibrary\steamapps\common\Example\"};
  var apps=new List<SteamApp>{a};
  if(SteamMatch(apps,a.Folder+"bin\\game.exe")!=a||SteamMatch(apps,a.Folder.TrimEnd('\\')+"2\\game.exe")!=null)throw new Exception("Steam folder boundary");
  var end=DateTime.Today.AddSeconds(1);
  SteamSample(a,1,end.AddSeconds(-2));SteamSample(a,3,end);SteamSample(null,4,end);SteamSample(a,6,end);SteamSample(a,60,end);
  if(steam.Games["1"].Today!=1||steam.Games["1"].Total!=2)throw new Exception("Steam time");
  steam.Enabled=true;SteamStats();steam=new SteamLog();steamActive=null;steamDirty=false;
 }
}


