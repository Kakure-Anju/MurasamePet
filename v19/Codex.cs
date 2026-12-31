using System;
using System.Drawing;
using System.IO;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using System.Globalization;

internal sealed class CodexEvents {
 public sealed class Window {
  public double used_percent {get;set;}
  public int window_minutes {get;set;}
  public long resets_at {get;set;}
  public DateTime Reset {get{return new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc).AddSeconds(resets_at);}}
  public int Left {get{return (int)Math.Round(100-used_percent);}}
  public string Title {get{return window_minutes==10080?"每周":window_minutes%60==0?window_minutes/60+" 小时":window_minutes+" 分钟";}}
  public bool Valid(){return window_minutes>0&&used_percent>=0&&used_percent<=100&&resets_at>0&&resets_at<32503680000L;}
 }
 public sealed class Limits {public Window primary {get;set;} public Window secondary {get;set;}}
 public sealed class Row { public Payload payload {get;set;} }
 public sealed class Payload { public Limits rate_limits {get;set;} }
 sealed class Cursor {public long pos; public DateTime start,last; public bool skipping;}
 readonly Dictionary<string,Cursor> files=new Dictionary<string,Cursor>();
 readonly JavaScriptSerializer json=new JavaScriptSerializer();
 readonly byte[] block=new byte[65536],line=new byte[16384];
 static readonly Regex prefix=new Regex("^\\{\"timestamp\":\"([^\"]+)\",(?:\"ordinal\":[0-9]+,)?\"type\":\"event_msg\",\"payload\":\\{\"type\":\"(task_started|turn_started|task_complete|turn_complete|turn_aborted|token_count)\"",RegexOptions.CultureInvariant);
 public Limits quota;
 public DateTime stamp,started;
 public int active,finished,aborted;
 public bool readable;
 int round;
 readonly DateTime since=DateTime.UtcNow;
 public volatile bool cancelled;
 public void Scan(string root){
  if(round++%5==0&&Directory.Exists(root)){
   foreach(string path in Directory.EnumerateFiles(root,"rollout-*.jsonl",SearchOption.AllDirectories))
    if(!files.ContainsKey(path))files.Add(path,new Cursor());
  }
  started=DateTime.MaxValue;active=finished=aborted=0;readable=false;
  foreach(var pair in files){
   if(cancelled)return;
   Cursor c=pair.Value;
   try{
    var info=new FileInfo(pair.Key);
    if(!info.Exists)continue;
    if(info.Length!=c.pos)Read(pair.Key,c);
    readable=true;
    if(c.start!=default(DateTime)&&c.last>DateTime.UtcNow.AddMinutes(-30)){
     active++;if(c.start<started)started=c.start;
    }
   }catch(IOException){}catch(UnauthorizedAccessException){}
  }
 }
 // Only keep the event prefix; extend the buffer for quota events alone.
 void Read(string path,Cursor c){
  using(var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
   long end=f.Length;
   bool initial=c.pos==0||c.pos>end;
   if(initial){c.pos=Math.Max(0,end-8388608);c.skipping=c.pos>0;c.start=c.last=default(DateTime);}
   f.Position=c.pos;int n=0;
   while(!cancelled&&f.Position<end){
    int size=f.Read(block,0,(int)Math.Min(block.Length,end-f.Position));if(size==0)break;
    for(int i=0;i<size;){
     int j=Array.IndexOf(block,(byte)10,i,size-i);int length=(j<0?size:j)-i;
     if(!c.skipping){
      int copy=Math.Min(length,Math.Max(0,192-n));
      Buffer.BlockCopy(block,i,line,n,copy);n+=copy;
      if(length>copy){
       var match=prefix.Match(Encoding.ASCII.GetString(line,0,192));
       if(match.Success&&match.Groups[2].Value=="token_count"){
        int more=Math.Min(length-copy,line.Length-n);
        Buffer.BlockCopy(block,i+copy,line,n,more);n+=more;
       }
      }
      if(j>=0)Event(c,n,initial);
     }
     if(j<0)break;
     n=0;i=j+1;c.skipping=false;c.pos=f.Position-size+i;
    }
   }
  }
 }
 void Event(Cursor c,int n,bool initial){
  Match m=prefix.Match(Encoding.ASCII.GetString(line,0,Math.Min(n,192)));DateTime when;
  if(!m.Success||!DateTime.TryParse(m.Groups[1].Value,CultureInfo.InvariantCulture,DateTimeStyles.AdjustToUniversal|DateTimeStyles.AssumeUniversal,out when))return;
  c.last=when;
  string type=m.Groups[2].Value;
  if(type=="token_count"){
   if(when<=stamp||n==line.Length)return;
   try{
    var q=json.Deserialize<Row>(Encoding.UTF8.GetString(line,0,n)).payload.rate_limits;
    if(q!=null&&q.primary!=null&&q.primary.Valid()){
     if(q.secondary!=null&&!q.secondary.Valid())q.secondary=null;
     quota=q;stamp=when;
    }
   }catch(Exception){}
  }else if(type.EndsWith("_started"))c.start=when;
  else{
   if((!initial||when>=since)&&c.start!=default(DateTime)){if(type=="turn_aborted")aborted++;else finished++;}
   c.start=default(DateTime);
  }
 }
}

partial class Pet {
 int napSeconds=45;
 bool codexOn=false,notices=true;
 readonly string companionPath=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"codex-nap.ini");
 CodexEvents monitor;
 double pollAt;
 Label taskLabel,sourceLabel;
 Label[] windows=new Label[2];
 Panel[] bars=new Panel[2];
 void ReadCompanion(){
  if(testing)return;
  try{
   string[] a=File.ReadAllLines(companionPath);int secs;
   if(a.Length!=3)return;
   codexOn=a[0]=="True";notices=a[1]=="True";
   if(int.TryParse(a[2],out secs))napSeconds=Math.Max(15,Math.Min(180,secs));
  }catch(IOException){}catch(UnauthorizedAccessException){}
 }
 void SaveCompanion(){
  if(testing)return;
  try{File.WriteAllLines(companionPath,new[]{codexOn.ToString(),notices.ToString(),napSeconds.ToString()});}
  catch(IOException){}catch(UnauthorizedAccessException){}
 }
 void CodexPage(Control area){
  Pair(area,1,0,"启用 Codex 联动",codexOn,delegate{
   if(BubbleOpen)bubble.Hide();codexOn=!codexOn;if(monitor!=null)monitor.cancelled=true;monitor=null;shown=null;taskStatus="正在检查本机记录…";sourceStatus="";pollAt=0;SaveCompanion();selectPage(6);
   if(!codexOn&&tray!=null)tray.Text="丛雨  ·  双击显示或隐藏";
  });
  Pair(area,1,1,"结束与额度提醒",notices,delegate{notices=!notices;SaveCompanion();});
  Section(area,0,0,"任务状态");Section(area,0,1,"剩余额度");area.Controls.Add(taskLabel=Note("",27,54,391));taskLabel.Font=new Font("Microsoft YaHei UI",17,FontStyle.Bold,GraphicsUnit.Pixel);
  for(int i=0;i<2;i++){
   area.Controls.Add(windows[i]=Note("",25,144+i*72,401));
   var track=new Panel{Location=new Point(27,181+i*72),Size=new Size(380,8),BackColor=Color.FromArgb(237,225,222)};
   track.Controls.Add(bars[i]=new Panel{Height=8,Width=0});area.Controls.Add(track);
  }
  area.Controls.Add(sourceLabel=Note("",24,300,400));
  Pair(area,1,2,"提醒时播放语音",alertSound,delegate{alertSound=!alertSound;SaveAlerts();});
  area.Controls.Add(Tile("选择与试听提醒语音",456,314,388,AlertOptions));

  UpdateCodex();
 }
 static string Remaining(TimeSpan t){
  return t.TotalDays>=1?t.Days+"天"+t.Hours+"时":t.TotalHours>=1?t.Hours+"时"+t.Minutes+"分":t.Minutes+"分"+t.Seconds+"秒";
 }
 string taskStatus="正在检查本机记录…",sourceStatus="";
 CodexEvents.Limits shown;
 void UpdateCodex(){
  if(taskLabel==null||taskLabel.IsDisposed)return;
  taskLabel.Text=codexOn?taskStatus:"联动已关闭";
  sourceLabel.Text=codexOn?sourceStatus:"开启后显示剩余额度、重置倒计时和任务状态。";
  for(int i=0;i<2;i++){
   var w=!codexOn||shown==null?null:i==0?shown.primary:shown.secondary;
   bars[i].Width=0;
   if(w==null){windows[i].Text=(i==0?"短期额度":"长期额度")+"      —";continue;}
   TimeSpan remain=w.Reset-DateTime.UtcNow;
   if(remain.TotalSeconds<=0){windows[i].Text=w.Title+"      已到重置时间，等待新数据";continue;}
   windows[i].Text=w.Title+"   剩余 "+w.Left+"%      "+Remaining(remain)+" 后重置     "+w.Reset.ToLocalTime().ToString("MM/dd HH:mm");
   bars[i].Width=bars[i].Parent.Width*w.Left/100;bars[i].BackColor=w.Left<20?Color.IndianRed:Color.FromArgb(91,153,134);
  }
 }
 bool busyScan;
 void PollCodex(double t){
  if(testing||!codexOn||busyScan||t<pollAt)return;
  pollAt=t+1.5;busyScan=true;
  var reader=monitor??(monitor=new CodexEvents());
  System.Threading.ThreadPool.QueueUserWorkItem(delegate{
   bool failed=false;
   try{
    string home=Environment.GetEnvironmentVariable("CODEX_HOME");
    if(String.IsNullOrEmpty(home))home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),".codex");
    reader.Scan(Path.Combine(home,"sessions"));
   }catch(Exception){failed=true;}
   try{BeginInvoke((Action)delegate{
    busyScan=false;
    if(monitor!=reader||!codexOn)return;
    DateTime now=DateTime.UtcNow;
    taskStatus=failed||!reader.readable?"未找到可读的 Codex 记录":reader.active==0?"未检测到进行中的任务":"进行中  ·  "+reader.active+" 个任务    已用 "+Remaining(now-reader.started);
    sourceStatus=reader.quota==null?"等待 Codex 写入额度记录":"本地记录  "+reader.stamp.ToLocalTime().ToString("MM/dd HH:mm:ss")+"   ·   随 Codex 使用更新";
    int kind=reader.finished>0?0:1;
    string msg=reader.finished>0?"本轮任务已结束":reader.aborted>0?"本轮任务已中止":"";
    if(reader.quota!=null&&shown!=null){
     for(int i=0;i<2;i++){
      var prev=i==0?shown.primary:shown.secondary;var nextWindow=i==0?reader.quota.primary:reader.quota.secondary;
      if(prev==null||nextWindow==null||nextWindow.Reset<=now)continue;
      if(prev.Reset<=now&&nextWindow.resets_at!=prev.resets_at){if(msg==""){msg=nextWindow.Title+"额度已刷新啦！";kind=3;}}
      else if(prev.Left>=20&&nextWindow.Left<20){msg=nextWindow.Title+"额度只剩 "+nextWindow.Left+"% 啦！";kind=2;}
     }
    }
    shown=reader.quota;quotaStamp=reader.stamp;UpdateCodex();
    if(tray!=null){
     string tip="丛雨 · Codex  "+taskStatus;
     if(shown!=null)foreach(var w in new[]{shown.primary,shown.secondary})if(w!=null&&w.Reset>now)tip+="\n"+w.Title+"剩余 "+w.Left+"%";
     if(tip.Length<=63&&tray.Text!=tip)tray.Text=tip;
     NotifyCodex(msg,kind);
    }
   });}catch(InvalidOperationException){}
  });
 }
 void TestCompanion(){
  if(companionPath==stateFile)throw new Exception("settings overlap");
  foreach(bool moving in new[]{false,true}){
   sleeping=true;free=moving;napTime=100;FinishNap(144);if(!sleeping)throw new Exception("early wake");
   FinishNap(145);if(sleeping||touched!=145)throw new Exception("wake");
  }
  long epoch=(long)(DateTime.UtcNow-new DateTime(1970,1,1)).TotalSeconds;
  codexOn=true;taskStatus="进行中  ·  1 个任务    已用 6分21秒";sourceStatus="演示数据   ·   随 Codex 使用更新";
  shown=new CodexEvents.Limits{
   primary=new CodexEvents.Window{used_percent=24,window_minutes=300,resets_at=epoch+15600},
   secondary=new CodexEvents.Window{used_percent=33,window_minutes=10080,resets_at=epoch+542000}};
  ShowPanel(6);TestBubble();panel.Close();codexOn=false;shown=null;
 }
}







