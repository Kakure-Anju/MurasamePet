using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Diagnostics;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Web.Script.Serialization;

partial class Pet {
 public class GamePrefs {
  public bool Enabled=true,Fullscreen=true,Mute=true,HidePet=true,Pause=true,Quiet=true,BlockCodex=true,ShowTimers=true;
  public int Delay=10;
  public string Games="",Except="ChatGPT,Codex,Code,devenv,Cursor,WindowsTerminal,Notepad,WeChat,Weixin,QQ,Discord,steam,steamwebhelper,chrome,msedge,firefox,brave,opera,opera_gx,iexplore,360se,360chrome,QQBrowser,msedgewebview2,vlc,mpv,potplayer,potplayermini,potplayermini64,wmplayer,mediaplayer,cloudmusic,bilibili,qqmusic,mstsc,POWERPNT";
 }
 static readonly string gameFile=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"game-mode.json");
 GamePrefs gp=new GamePrefs();
 bool gaming,hiddenForGame,gameOverride,miniHidden;
 double releaseAt=-1;
 string gameName="",whyGame="";
 bool GameSilent{get{return gaming&&gp.Mute;}}
 bool GamePaused{get{return gaming&&gp.Pause;}}
 bool NoGameAlerts{get{return gaming&&gp.BlockCodex;}}
 [DllImport("shell32.dll")]static extern int SHQueryUserNotificationState(out int state);
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out int id);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr h,System.Text.StringBuilder buf,int n);
 static readonly int selfId=Process.GetCurrentProcess().Id;
 static string ExeKey(string name){
  string s=(name??"").Trim().Trim('"');s=s.Substring(Math.Max(s.LastIndexOf('/'),s.LastIndexOf('\\'))+1);
  return s.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)?s.Substring(0,s.Length-4):s;
 }
 static string[] Names(string str){
  return (str??"").Split(',', '，',';','；','\n','\r').Select(ExeKey).Where(s=>s.Length>0).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
 }
 static bool Listed(string list,string name){return Names(list).Contains(name,StringComparer.OrdinalIgnoreCase);}
 static string MatchGame(GamePrefs g,string exe,bool full,bool dx){
  if(!g.Enabled||String.IsNullOrEmpty(exe)||Listed(g.Except,exe))return "";
  if(Listed(g.Games,exe))return "游戏名单";
  if(Listed("explorer,dwm,ShellExperienceHost,StartMenuExperienceHost,SearchHost,LockApp,TextInputHost,ApplicationFrameHost",exe))return "";
  return dx?"Direct3D 全屏":g.Fullscreen&&full?"前台全屏":"";
 }
 static bool Covers(Rectangle screen,int[] r){
  return Math.Abs(r[0]-screen.Left)<=3&&Math.Abs(r[1]-screen.Top)<=3&&Math.Abs(r[2]-screen.Right)<=3&&Math.Abs(r[3]-screen.Bottom)<=3;
 }
 string DetectGame(out string name){
  name="";if(!gp.Enabled)return "";
  try{
   var h=GetForegroundWindow();int pid;
   if(h==IntPtr.Zero||!IsWindowVisible(h)||IsIconic(h)||GetWindowThreadProcessId(h,out pid)==0||pid==selfId)return "";
   var cls=new System.Text.StringBuilder(96);GetClassName(h,cls,96);
   if(Listed("Progman,WorkerW,Shell_TrayWnd,Shell_SecondaryTrayWnd",cls.ToString()))return "";
   using(var p=Process.GetProcessById(pid))name=p.ProcessName;
   var r=new int[4];bool full=GetWindowRect(h,r)&&Covers(Screen.FromHandle(h).Bounds,r);
   int state=0;
   try{if(SHQueryUserNotificationState(out state)!=0)state=0;}catch(EntryPointNotFoundException){}
   if(steamActive!=null&&pid==steamPid&&!Listed(gp.Except,name)){name=steamActive.Name;return "Steam 前台";}return MatchGame(gp,name,full,state==3);
  }catch(Exception){return "";}
 }
 void InitGame(){
  try{if(File.Exists(gameFile))gp=new JavaScriptSerializer().Deserialize<GamePrefs>(File.ReadAllText(gameFile))??gp;}catch(Exception){}
  LoadSteam();gp.Delay=Math.Max(0,Math.Min(300,gp.Delay));PollGame();
 }
 void PollGame(){
  PollSteam();string name;var reason=DetectGame(out name);GameUpdate(name,reason,Now);
 }
 void GameUpdate(string name,string reason,double t){
  if(gp.Enabled&&reason!=""){
   gameName=name;whyGame=reason;releaseAt=-1;
   if(!gaming){gaming=true;gameOverride=false;ApplyGame();}
  }else if(gaming){
   if(releaseAt<0)releaseAt=t+gp.Delay;
   if(!gp.Enabled||t>=releaseAt){gaming=false;releaseAt=-1;gameOverride=false;ApplyGame();}
  }
 }
 void ApplyGame(){
  if(GameSilent){Silence();HideSubtitle();}
  if(NoGameAlerts){queuedAlert=-1;if(BubbleOpen)bubble.Hide();}
  if(GamePaused){duration=0;resume=Now+1;}
  if(gaming&&gp.HidePet&&!gameOverride){
   if(Visible){
    hiddenForGame=true;AbortWheel();HideSubtitle();if(BubbleOpen)bubble.Hide();
    if(card!=null)card.Hide();Hide();timer.Stop();
   }
   if(mini!=null&&mini.Visible){miniHidden=true;mini.Hide();}
  }else{
   if(hiddenForGame){hiddenForGame=false;Show();timer.Start();}
   if(miniHidden){miniHidden=false;if(mini!=null)mini.Show();}
  }
  if(!gaming){touched=Now;resume=Now+1;pending=-1;}
 }
 string GameState(){
  if(!gp.Enabled)return "自动识别已关闭";
  if(!gaming)return "待机中，未检测到游戏";
  if(releaseAt>=0)return gameName+" 已切出，"+Math.Max(0,(int)Math.Ceiling(releaseAt-Now))+" 秒后恢复";
  return "游戏中  ·  "+gameName+"  /  "+whyGame;
 }
 static string[] RunningApps(){
  var list=new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
  foreach(var p in Process.GetProcesses())using(p)try{if(p.Id!=selfId&&p.MainWindowHandle!=IntPtr.Zero)list.Add(p.ProcessName+".exe");}catch(Exception){}
  return list.ToArray();
 }
 void GameSettings(){
  using(var f=Sheet("游戏模式",736,528)){
   var status=Note(GameState(),25,10,690);status.ForeColor=Berry;f.Controls.Add(status);
   string[] labels={"自动识别游戏","识别普通全屏窗口","游戏时静音丛雨","隐藏角色与迷你钟","暂停自主活动","暂停随机闲聊","屏蔽 Codex 提醒","保留计时提醒（仅画面）"};
   bool[] values={gp.Enabled,gp.Fullscreen,gp.Mute,gp.HidePet,gp.Pause,gp.Quiet,gp.BlockCodex,gp.ShowTimers};
   var sw=new SwitchBox[8];
   for(int i=0;i<8;i++){sw[i]=new SwitchBox{Left=26+i%2*345,Top=47+i/2*37,Width=336,Height=34,Text=labels[i],Checked=values[i]};f.Controls.Add(sw[i]);}
   f.Controls.Add(Note("切出后延迟恢复（秒）",25,202,196));var delay=Number(f,225,205,0,300,gp.Delay);
   f.Controls.Add(Note("关闭计时提醒后，退出游戏时补发。",328,202,381));
   f.Controls.Add(Note("游戏名单  ·  窗口模式也生效",25,243,333));f.Controls.Add(Note("排除名单  ·  优先于游戏名单",371,243,334));
   var lists=new TextBox[2];
   for(int i=0;i<2;i++){
    lists[i]=new TextBox{Left=26+i*345,Top=279,Width=328,Height=80,Multiline=true,ScrollBars=ScrollBars.Vertical,Text=String.Join(Environment.NewLine,Names(i==0?gp.Games:gp.Except))};f.Controls.Add(lists[i]);
   }
   f.Controls.Add(Note("每行一个程序名，可带 .exe。选中下方运行中的程序后，点击右侧按钮添加。",25,364,690));
   var names=RunningApps();var picker=Drop(f,26,406,307,names,names.Length==0?-1:0);
   picker.DropDown+=delegate{var items=RunningApps();picker.Items.Clear();picker.Items.AddRange(items);if(items.Length>0)picker.SelectedIndex=0;};
   for(int i=0;i<2;i++){
    int n=i;f.Controls.Add(Tile(i==0?"加入游戏":"加入排除",352+i*177,400,166,delegate{
     var s=ExeKey(picker.Text);if(s=="")return;
     lists[1-n].Lines=Names(lists[1-n].Text).Where(x=>!x.Equals(s,StringComparison.OrdinalIgnoreCase)).ToArray();
     if(!Listed(lists[n].Text,s))lists[n].Text=(lists[n].Text.Trim()+Environment.NewLine+s).Trim();
    }));
   }
   f.Controls.Add(Tile("Steam 游戏陪伴",26,466,228,SteamStats));f.Controls.Add(Tile("取消",392,466,136,delegate{f.Close();}));
   f.Controls.Add(Tile("保存设置",540,466,170,delegate{
    var g=new GamePrefs{Enabled=sw[0].Checked,Fullscreen=sw[1].Checked,Mute=sw[2].Checked,HidePet=sw[3].Checked,Pause=sw[4].Checked,Quiet=sw[5].Checked,BlockCodex=sw[6].Checked,ShowTimers=sw[7].Checked,Delay=(int)delay.Value,Games=String.Join(",",Names(lists[0].Text)),Except=String.Join(",",Names(lists[1].Text))};
    try{File.WriteAllText(gameFile,new JavaScriptSerializer().Serialize(g));}catch(Exception ex){MessageBox.Show(f,ex.Message);return;}
    gp=g;releaseAt=-1;PollGame();if(gaming)ApplyGame();f.Close();
   }));
   StyleWindow(f);
   if(testing){f.Show();Shot(f,"game-mode");f.Close();return;}
   using(var clock=new Timer{Interval=500}){clock.Tick+=delegate{status.Text=GameState();};clock.Start();f.ShowDialog();}
  }
 }
 void TestGaming(){
  var g=new GamePrefs{Games="My Game.exe,foo",Except="foo,chrome"};
  if(MatchGame(gp,"ChatGPT",true,false)!=""||MatchGame(g,"foo",true,true)!=""||MatchGame(g,"chrome",true,false)!=""||MatchGame(g,"My Game",false,false)==""||MatchGame(g,"bar",true,false)==""||MatchGame(g,"bar",false,false)!=""||MatchGame(g,"bar",false,true)=="")throw new Exception("game filters");
  if(!Covers(new Rectangle(-1920,0,1920,1080),new[]{-1920,0,0,1080})||Covers(new Rectangle(0,0,1920,1080),new[]{-8,-8,1928,1048}))throw new Exception("game bounds");
  bool m=muted,h=paused;GameUpdate("demo","test",0);GameUpdate("","",1);GameUpdate("demo","test",9);GameUpdate("","",12);GameUpdate("","",21);
  if(!GameSilent||Visible||!GamePaused||!hiddenForGame)throw new Exception("game entry");
  GameUpdate("","",22);if(gaming||!Visible||muted!=m||paused!=h)throw new Exception("game restore");
  Hide();GameUpdate("demo","test",23);gp.Enabled=false;GameUpdate("","",24);if(Visible||gaming)throw new Exception("game hidden");gp.Enabled=true;Show();GameSettings();
 }
}

