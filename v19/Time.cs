using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using System.Media;

partial class Pet {
 public class TimedItem{
  public string Title="倒计时";
  public int Kind,Level=1,Mask,Minute,Work,Rest,Round=1,Goal=4;
  public long Due,Span,Left,Occurrence;
  public bool Break,Hold,Delayed;
  public long Rem(long now){return Hold?Left:Math.Max(0,Due-now);}
  public bool Ready(long now){return !Hold&&Due<=now;}
  public string Label(){return Kind==2?(Break?"休息":"专注")+" "+Round+"/"+Goal+" · "+Title:Title;}
  public void Start(long now,long seconds){Span=seconds;Due=now+seconds;Hold=false;Delayed=false;}
  public void Pause(long now){
   if(Hold){Due=now+Left;Hold=false;}else if(!Ready(now)){Left=Due-now;Hold=true;}
  }
  public void Add(int seconds){if(Hold)Left+=seconds;else Due+=seconds;Span+=seconds;}
  public long Next(long now){
   var local=Local(now);
   for(int i=0;i<9;i++){
    var d=local.Date.AddDays(i).AddMinutes(Minute);
    if((Mask&(1<<(int)d.DayOfWeek))==0)continue;
    while(TimeZoneInfo.Local.IsInvalidTime(d))d=d.AddMinutes(1);
    long next=Epoch(d);
    if(next>now)return next;
   }
   throw new InvalidOperationException("没有选中重复日");
  }
  public bool Advance(long now,Agenda a){
   if(Kind==1&&Mask!=0){Occurrence=Next(Math.Max(now,Occurrence));Start(now,Occurrence-now);return true;}
   if(Kind!=2)return false;
   if(!Break){
    string date=Local(now).ToString("yyyyMMdd");
    if(a.Day!=date){a.Day=date;a.Focus=0;}
    a.Focus+=Work;
    if(Round>=Goal)return false;
    Break=true;Start(now,Round%4==0?Math.Max(Rest,900):Rest);
   }else{Round++;Break=false;Start(now,Work);}
   return true;
  }
  public string Confirm(){return Kind!=2?"知道啦":Break?"开始专注":Round>=Goal?"完成专注":"开始休息";}
 }
 public class Agenda {
  public List<TimedItem> Items=new List<TimedItem>();
  public bool Ring=true,Hover=true,Voice=true;
  public string Day="",Hello="away_deactivated",Bye="away_activated";
  public int Focus;
  public int[] Presets={180,300,600,900,1800,3600};
  public string[] RemindClips={"M139_呼唤","M139_呼唤","M151_问候","M139_呼唤","M007_呼唤","M007_呼唤","M151_问候","M007_呼唤"};
  public int[] Slots=Enumerable.Range(0,14).ToArray();
  public string Clip(TimedItem job){
   if(job.Level==0)return "";
   int i=job.Kind==2&&job.Break?3:job.Kind;
   return RemindClips[i+(job.Level==2?4:0)]??"";
  }
  public TimedItem First(){return Items.OrderBy(x=>x.Hold).ThenBy(x=>x.Due).FirstOrDefault();}

  public void Swap(int i,int j){int tmp=Slots[i];Slots[i]=Slots[j];Slots[j]=tmp;}
 }
 static long Epoch(DateTime d){return d.ToUniversalTime().Ticks/TimeSpan.TicksPerSecond;}
 static long Sec(){return DateTime.UtcNow.Ticks/TimeSpan.TicksPerSecond;}
 static DateTime Local(long t){return new DateTime(t*TimeSpan.TicksPerSecond,DateTimeKind.Utc).ToLocalTime();}
 static string HMS(long t){return string.Format("{0:00}:{1:00}:{2:00}",t/3600,t/60%60,t%60);}
 static readonly string agendaPath=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"time.json");
 static Agenda LoadAgenda(string path){
  foreach(var name in new[]{path,path+".bak"})try{
   if(!File.Exists(name))continue;
   var a=new JavaScriptSerializer().Deserialize<Agenda>(File.ReadAllText(name));
   if(a==null||a.Items==null||a.Items.Any(x=>x==null||x.Due<=0||x.Due>315537897599L||x.Kind<0||x.Kind>2||x.Level<0||x.Level>2||x.Mask<0||x.Mask>127||x.Minute<0||x.Minute>=1440))continue;
   if(a.Presets==null||a.Presets.Length!=6||a.Presets.Any(t=>t<1||t>=360000))a.Presets=new Agenda().Presets;
   if(a.RemindClips==null||a.RemindClips.Length!=8)a.RemindClips=new Agenda().RemindClips;
   if(a.Slots!=null&&a.Slots.Length==16)a.Slots=a.Slots.Where(id=>id!=14&&id!=15).ToArray();
   if(a.Slots==null||!a.Slots.OrderBy(x=>x).SequenceEqual(Enumerable.Range(0,14)))a.Slots=Enumerable.Range(0,14).ToArray();
   return a;
  }catch(Exception){}
  return new Agenda();
 }
 static void StoreAgenda(Agenda a,string path){
  var tmp=path+".new";
  File.WriteAllText(tmp,new JavaScriptSerializer().Serialize(a));
  if(File.Exists(path))File.Replace(tmp,path,path+".bak");else File.Move(tmp,path);
 }
 static bool Persist(Agenda a){
  if(testing)return true;
  try{StoreAgenda(a,agendaPath);return true;}catch(Exception){MessageBox.Show("无法保存时间设置，请检查桌宠目录是否可写。");return false;}
 }
 Agenda agenda=new Agenda();
 ClockHost host;
 void SaveAgenda(){Persist(agenda);}
 bool Focusing {get{return agenda.Items.Any(x=>x.Kind==2&&!x.Hold&&!x.Break&&!x.Ready(Sec()));}}
 static string InstanceKey(){
  uint h=0;foreach(char c in AppDomain.CurrentDomain.BaseDirectory.ToUpperInvariant())h=unchecked(h*31+c);
  return "Local\\MurasameClock_"+h;
 }
 bool normalExit;
 static void RunDesktop(string[] args){
  string key=InstanceKey();bool first;
  using(var guard=new System.Threading.Mutex(false,key,out first)){
   if(!first)return;
   using(var pet=new Pet()){
    int x,y;if(args.Length==2&&int.TryParse(args[0],out x)&&int.TryParse(args[1],out y))pet.Location=Fit(new Point(x,y),Screen.FromPoint(new Point(x+W/2,y+H/2)).WorkingArea);
    Application.Run(pet);
    if(!pet.normalExit||pet.maintenance)return;
    var a=pet.agenda;
    if(!pet.GameSilent&&!pet.muted&&pet.volume>0&&pet.captions.ContainsKey(a.Bye??"")){
     try{double seconds;using(var mem=new MemoryStream(Sample(a.Bye,pet.volume,out seconds)))using(var sound=new SoundPlayer(mem))sound.PlaySync();}catch(Exception){}
    }
   }
  }
 }
 void StartClock(){
  if(testing)return;
  greeted=true;
  host=new ClockHost(agenda,this);host.Start();InitGame();
  if(!agenda.Items.Any(x=>x.Ready(Sec()))&&!muted&&volume>0&&captions.ContainsKey(agenda.Hello??""))Play(agenda.Hello,false,Now);
 }
 class ClockHost:IDisposable {
  readonly Agenda a;readonly Pet p;
  readonly Timer beat=new Timer{Interval=400};
  Form notice;
  TimedItem current;
  Label badge;
  class Delivery {public long Next;public int Count;}
  readonly Dictionary<TimedItem,Delivery> sent=new Dictionary<TimedItem,Delivery>();
  public ClockHost(Agenda data,Pet owner){a=data;p=owner;beat.Tick+=delegate{p.PollGame();Check();};}
  public void Start(){beat.Start();}
  public void Dispose(){beat.Dispose();Clear();}
  void Clear(){if(notice!=null)notice.Dispose();notice=null;current=null;}
  void Done(bool snooze){
   var job=current;if(job==null)return;
   if(snooze){job.Start(Sec(),300);job.Delayed=true;}
   else if(!job.Advance(Sec(),a))a.Items.Remove(job);
   sent.Remove(job);Clear();Persist(a);p.RefreshTimers();
  }
  public void Check(){
   if(p.gaming&&!p.gp.ShowTimers){if(current!=null)Clear();return;}
   long now=Sec();
   foreach(var k in sent.Keys.Where(x=>!a.Items.Contains(x)||!x.Ready(now)).ToList())sent.Remove(k);
   var due=a.Items.Where(x=>x.Ready(now)).OrderByDescending(x=>x.Level).ThenBy(x=>x.Due).FirstOrDefault();
   if(current!=due)Clear();
   if(due==null)return;
   if(current==null){
    current=due;
    if(!sent.ContainsKey(due))sent.Add(due,new Delivery());
    if(p.Visible&&due.Level>0){p.sleeping=false;p.touched=p.Now;p.joy=p.Now;
     if(!p.paused&&!p.MenuActive&&!p.pressed&&p.duration==0&&!p.sit&&!p.Listening&&p.Now>=p.actEnd)p.affection=p.Now;
    }
    ShowNotice();
   }
   int pending=a.Items.Count(x=>x.Ready(now));badge.Text=pending>1?pending+" 项":new[]{"轻柔","普通","重要"}[current.Level];
   var delivery=sent[current];
   if(now<delivery.Next||delivery.Count>=(current.Level==2?3:1)||current.Level==0||!a.Voice)return;
   if((p.Now<p.audioEnd||p.chooser!=null||p.pending>=0||p.MenuActive))return;
   delivery.Count++;delivery.Next=now+30;
   string clip=a.Clip(current);
   if(!p.gaming&&p.captions.ContainsKey(clip)&&!p.muted&&p.volume>0)p.Play(clip,false,p.Now);
  }
  public void Verify(){Shot(notice,"reminder");Done(true);}
  public void ShowNotice(){
   var f=notice=new Notice{ClientSize=new Size(338,152),TopMost=true,FormBorderStyle=FormBorderStyle.None,ShowInTaskbar=false,StartPosition=FormStartPosition.Manual,BackColor=Color.FloralWhite,Font=new Font("Microsoft YaHei UI",14,GraphicsUnit.Pixel)};
   var r=p.Visible?Screen.FromControl(p).WorkingArea:Screen.PrimaryScreen.WorkingArea;
   int x=r.Right-Sc(f.Width)-20,y=r.Bottom-Sc(f.Height)-20;
   if(p.Visible){x=p.Left-Sc(f.Width)+46;if(x<r.Left)x=p.Right-46;y=p.Top+100;}
   f.Location=new Point(Math.Max(r.Left,Math.Min(x,r.Right-Sc(f.Width))),Math.Max(r.Top,Math.Min(y,r.Bottom-Sc(f.Height))));
   int n=a.Items.Count(i=>i.Ready(Sec()));
   string title=current.Kind==2?(current.Break?"休息结束啦，狗修金！":"辛苦啦，狗修金！"):"狗修金，时间到了哦！";
   f.Paint+=(s,e)=>{var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;Blossom(g,Sc(23),Sc(23),1.7f*UiZoom);using(var pen=new Pen(current!=null&&current.Level==2?Rose:Gold,3))g.DrawRectangle(pen,1,1,f.Width-3,f.Height-3);};
   var name=Note(current.Label(),18,40,306);name.Height=51;name.UseMnemonic=false;name.AutoEllipsis=true;name.Font=new Font("Microsoft YaHei UI",17,FontStyle.Bold,GraphicsUnit.Pixel);
   f.Controls.AddRange(new Control[]{Note(title,43,8,236),badge=Note(n>1?n+" 项":new[]{"轻柔","普通","重要"}[current.Level],278,8,55),name,
    Tile(current.Confirm(),17,96,150,delegate{Done(false);}),Tile("5 分钟后",176,96,144,delegate{Done(true);})});
   f.FormClosing+=(s,e)=>{if(e.CloseReason==CloseReason.UserClosing){e.Cancel=true;f.BeginInvoke((Action)delegate{Done(true);});}};
   StyleWindow(f);f.Show();
  }
  class Notice:Form{protected override bool ShowWithoutActivation{get{return true;}}}
 }


 Form timeForm,mini;
 Action refreshTime;
 Action<int> timeTab;
 void RefreshTimers(){if(refreshTime!=null)refreshTime();}
 static NumericUpDown Number(Control parent,int x,int y,int min,int max,int value){
  var box=new NumericUpDown{Minimum=min,Maximum=max,Value=value,Location=new Point(x,y),Width=68,TextAlign=HorizontalAlignment.Center};
  parent.Controls.Add(box);return box;
 }
 static ComboBox Drop(Control parent,int x,int y,int width,string[] choices,int index){
  var box=new ComboBox{Location=new Point(x,y),Width=width,DropDownStyle=ComboBoxStyle.DropDownList};
  box.Items.AddRange(choices);box.SelectedIndex=index;parent.Controls.Add(box);return box;
 }
 static Form Sheet(string title,int w,int h){
  return new Form{Text="丛雨  ·  "+title,StartPosition=FormStartPosition.CenterScreen,ClientSize=new Size(w,h),TopMost=true,BackColor=Color.FromArgb(255,249,244),Font=new Font("Microsoft YaHei UI",15,GraphicsUnit.Pixel),FormBorderStyle=FormBorderStyle.FixedSingle,MaximizeBox=false};
 }
 void OpenTime(int tab){
  if(timeForm!=null){timeForm.WindowState=FormWindowState.Normal;timeForm.Activate();timeTab(tab);return;}
  var f=timeForm=new GameSheet{Banner="时间提醒",English="TIME   CONFIG",Ribbon=160,Icon=portrait,Text="丛雨  ·  时间与提醒",StartPosition=FormStartPosition.CenterScreen,ClientSize=new Size(900,514),TopMost=true,Font=FaceFont(15),FormBorderStyle=FormBorderStyle.FixedSingle,MaximizeBox=false};
  var tabs=new GameTab[3];
  var body=new PaperPanel{Left=16,Top=78,Width=868,Height=374};f.Controls.Add(body);
  var area=new Panel{Location=new Point(19,51),Size=new Size(400,111),BackColor=Color.Transparent};
  var heading=new SectionTitle{Left=21,Top=16,Width=397,Height=30};body.Controls.Add(heading);
  var name=new TextBox{Location=new Point(35,216),Width=209,MaxLength=36,BorderStyle=BorderStyle.None,ForeColor=Coffee};
  body.Controls.AddRange(new Control[]{area,name,new SectionTitle{Left=21,Top=165,Width=397,Height=30,Text="备注与提醒强度"}});
  FieldBorder(name);
  var level=Drop(body,269,213,144,new[]{"轻柔 · 无声","普通 · 一次","重要 · 三次"},1);
  level.FlatStyle=FlatStyle.Flat;level.ForeColor=Coffee;
  var tasks=new TaskList{Location=new Point(452,78),Size=new Size(397,138),ForeColor=Plum};
  var empty=new EmptyTasks{Bounds=tasks.Bounds,Visible=false};
  var stats=new SectionTitle{Left=451,Top=16,Width=397,Height=30};
  var captions=new[]{"任务","状态","剩余时间","到期"};int[] xcols={470,589,660,742};
  for(int col=0;col<4;col++){var title=Note(captions[col],xcols[col],47,col==0?110:col==1?66:83);title.ForeColor=Dust;body.Controls.Add(title);}
  body.Controls.AddRange(new Control[]{stats,tasks,empty});
  var start=(SoftButton)Tile("开始计时",25,260,390,delegate{});start.Primary=true;
  body.Controls.Add(start);
  int mode=0;Func<TimedItem> create=null;
  float timeScale=UiZoom;bool styled=false;
  timeTab=delegate(int i){
   mode=i;while(area.Controls.Count>0)area.Controls[0].Dispose();
   for(int k=0;k<3;k++){tabs[k].Selected=k==i;tabs[k].Invalidate();}
   heading.Text=new[]{"倒计时时长","提醒时间与重复周期","专注与休息  ·  分钟"}[i];
   start.Text=new[]{"开始计时","添加提醒","开始专注"}[i];
   if(i==0){
    var h=Number(area,10,68,0,99,0);var m=Number(area,128,68,0,59,5);var s=Number(area,254,68,0,59,0);
    area.Controls.AddRange(new Control[]{Note("时",86,65,32),Note("分",204,65,32),Note("秒",330,65,45),Note("",368,65,10)});
    for(int j=0;j<6;j++){
     int k=j;
     Func<string> label=delegate{int val=agenda.Presets[k];return val%60==0?val/60+" 分":val<3600?HMS(val).Substring(3):HMS(val);};
     var preset=Tile(label(),2+66*k,4,62,delegate{int val=agenda.Presets[k];h.Value=val/3600;m.Value=val/60%60;s.Value=val%60;});
     preset.MouseUp+=(sender,e)=>{if(e.Button!=MouseButtons.Right)return;
      int val=(int)(h.Value*3600+m.Value*60+s.Value);if(val<1)return;
      if(MessageBox.Show(f,"将这个预设改为 "+HMS(val)+"？","丛雨",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
      agenda.Presets[k]=val;preset.Text=label();SaveAgenda();
     };((SoftButton)preset).Chip=true;area.Controls.Add(preset);
    }
    create=delegate{long seconds=(long)(h.Value*3600+m.Value*60+s.Value);if(seconds<1)throw new ArgumentException("请设置大于零的时长。");
     var job=new TimedItem();job.Start(Sec(),seconds);return job;};
   }else if(i==1){
    var date=new DateTimePicker{Format=DateTimePickerFormat.Custom,CustomFormat="yyyy-MM-dd  HH:mm",Value=DateTime.Now.AddMinutes(5),Location=new Point(2,10),Width=212};
    area.Controls.Add(date);
    var repeat=Drop(area,227,9,132,new[]{"仅一次","每天","周一至周五","指定星期"},0);
    var days=new CheckedListBox{CheckOnClick=true,MultiColumn=true,ColumnWidth=55,Location=new Point(3,62),Size=new Size(398,37),BorderStyle=BorderStyle.None,BackColor=f.BackColor,Visible=false};
    days.Items.AddRange(new[]{"周日","周一","周二","周三","周四","周五","周六"});area.Controls.Add(days);
    var tip=Note("指定日期和时间，或选择重复周期。",2,60,390);area.Controls.Add(tip);
    repeat.SelectedIndexChanged+=delegate{days.Visible=repeat.SelectedIndex==3;tip.Visible=!days.Visible;date.CustomFormat=repeat.SelectedIndex==0?"yyyy-MM-dd  HH:mm":"HH:mm";tip.Text=repeat.SelectedIndex==0?"请选择未来的时间。":"按本机时间重复提醒。";};
    create=delegate{
     int mask=new[]{0,127,62,0}[repeat.SelectedIndex];if(repeat.SelectedIndex==3){foreach(int d in days.CheckedIndices)mask|=1<<d;if(mask==0)throw new ArgumentException("请至少选择一天。");}
     long now=Sec();var job=new TimedItem{Kind=1,Minute=date.Value.Hour*60+date.Value.Minute,Mask=mask};
     job.Occurrence=mask==0?Epoch(date.Value.Date.AddMinutes(job.Minute)):job.Next(now);
     if(job.Occurrence<=now)throw new ArgumentException("请选择未来的日期和时间。");job.Start(now,job.Occurrence-now);return job;
    };
   }else{
    var w=Number(area,51,69,1,240,25);var b=Number(area,185,69,1,120,5);var rounds=Number(area,319,69,1,16,4);
    area.Controls.AddRange(new Control[]{Note("专注",2,66,40),Note("休息",139,66,40),Note("轮数",269,66,40)});
    int j=0;foreach(int minutes in new[]{25,50,15}){
     int t=minutes;area.Controls.Add(Tile(t+" + "+(t==50?10:5),2+133*j++,4,125,delegate{w.Value=t;b.Value=t==50?10:5;}));
    }

    create=delegate{
     if(agenda.Items.Any(x=>x.Kind==2))throw new ArgumentException("已有番茄钟，请先完成或取消。");
     var job=new TimedItem{Kind=2,Work=(int)w.Value*60,Rest=(int)b.Value*60,Goal=(int)rounds.Value};job.Start(Sec(),job.Work);return job;};
   }
   foreach(Control c in area.Controls)if(c is NumericUpDown){((NumericUpDown)c).BorderStyle=BorderStyle.None;c.ForeColor=Coffee;FieldBorder(c);}
   if(styled)ScaleItems(area,timeScale);
  };
  for(int i=0;i<3;i++){
   int j=i;var b=tabs[i]=new GameTab{Id=7+i,Text=new[]{"倒计时","定时提醒","番茄钟"}[i],English=new[]{"COUNTDOWN","REMINDER","FOCUS"}[i],Left=219+156*i,Top=9,Width=124,Height=56};
   b.Click+=delegate{timeTab(j);};f.Controls.Add(b);
  }
  f.Controls.Add(Tile("迷你卡片",730,17,144,delegate{ToggleMini();}));
  start.Click+=delegate{
   try{
    var job=create();job.Level=level.SelectedIndex;job.Title=name.Text.Trim();
    if(job.Title=="")job.Title=new[]{"倒计时","定时提醒","番茄钟"}[mode];
    agenda.Items.Add(job);SaveAgenda();name.Clear();RefreshTimers();tasks.SelectedIndex=tasks.Items.Count-1;
   }catch(ArgumentException err){MessageBox.Show(f,err.Message);}
  };
  Func<TimedItem> selected=delegate{return tasks.SelectedItem as TimedItem;};
  Button[] ops=new Button[4];
  for(int i=0;i<4;i++){
   int j=i;
   ops[i]=Tile(new[]{"暂停","＋1 分钟","＋5 分钟","取消任务"}[i],451+100*i,223,97,delegate{
    var job=selected();if(job==null)return;
    if(j==3){if(MessageBox.Show(f,"取消「"+job.Label()+"」？","丛雨",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;agenda.Items.Remove(job);}
    else if(j==0)job.Pause(Sec());else job.Add(j==1?60:300);
    SaveAgenda();RefreshTimers();
   });body.Controls.Add(ops[i]);
  }
  refreshTime=delegate{
   long now=Sec();var before=selected();
   stats.Text="任务 "+agenda.Items.Count+" 项     ·     今日专注 "+(agenda.Day==DateTime.Now.ToString("yyyyMMdd")?agenda.Focus/60:0)+" 分钟";
   if(tasks.Items.Count!=agenda.Items.Count||tasks.Items.Cast<TimedItem>().Where((row,k)=>row!=agenda.Items[k]).Any()){
    tasks.BeginUpdate();tasks.Items.Clear();foreach(var job in agenda.Items)tasks.Items.Add(job);
    if(tasks.Items.Count>0)tasks.SelectedIndex=Math.Max(0,agenda.Items.IndexOf(before));tasks.EndUpdate();
   }
   tasks.Visible=agenda.Items.Count>0;empty.Visible=!tasks.Visible;tasks.Invalidate();
   var pick=selected();for(int j=0;j<4;j++)ops[j].Enabled=pick!=null&&(j==3||(!pick.Ready(now)&&(j!=0||pick.Kind!=1)));
   ops[0].Text=pick!=null&&pick.Hold?"继续":"暂停";
  };
  tasks.SelectedIndexChanged+=delegate{if(!f.IsDisposed&&f.IsHandleCreated)f.BeginInvoke((Action)RefreshTimers);};
  Toggle(body,452,276,"脚下进度环",agenda.Ring,delegate{agenda.Ring=!agenda.Ring;SaveAgenda();});
  Toggle(body,675,276,"悬停显示时间",agenda.Hover,delegate{agenda.Hover=!agenda.Hover;SaveAgenda();});body.Controls[body.Controls.Count-1].Width=175;
  Toggle(body,452,321,"提醒语音",agenda.Voice,delegate{agenda.Voice=!agenda.Voice;SaveAgenda();});
  body.Controls.Add(Tile("选择与试听",674,317,168,ReminderVoices));
  var footer=Note("",26,466,689);footer.BackColor=Color.Transparent;footer.ForeColor=Ivory;f.Controls.Add(footer);
  var info=Note("退出后停止提醒，下次打开丛雨时补发。",25,319,393);info.ForeColor=Dust;body.Controls.Add(info);
  f.Controls.Add(Tile("返回桌面",727,464,150,delegate{f.Close();}));
  Action<int> buildTab=timeTab;
  timeTab=delegate(int index){buildTab(index);footer.Text=new[]{"右键预设可保存新时长。选中右侧任务可暂停或加时。","重复提醒在确认后安排下一次。重要提醒每 30 秒一次，最多三次。","确认后进入下一段，每四轮后的休息至少 15 分钟。"}[index];};
  var pulse=new Timer{Interval=500};pulse.Tick+=delegate{RefreshTimers();};pulse.Start();
  f.FormClosed+=delegate{pulse.Dispose();timeForm=null;refreshTime=null;timeTab=null;};
  timeTab(tab);StyleWindow(f);styled=true;f.Show();RefreshTimers();
  
 }


 void ToggleMini(){
  if(mini!=null){mini.Close();return;}
  var f=mini=Sheet("专注",292,119);f.FormBorderStyle=FormBorderStyle.None;f.ShowInTaskbar=false;f.StartPosition=FormStartPosition.Manual;
  var r=Screen.FromControl(this).WorkingArea;f.Location=new Point(r.Right-Sc(305),r.Top+18);
  var name=Note("",15,6,213);var stamp=Note("",15,38,262);stamp.Font=new Font("Segoe UI",23,FontStyle.Bold,GraphicsUnit.Pixel);
  var pause=Tile("暂停",13,73,125,delegate{var x=agenda.First();if(x==null||x.Kind==1||x.Ready(Sec()))return;x.Pause(Sec());SaveAgenda();RefreshTimers();});
  f.Controls.AddRange(new Control[]{name,stamp,pause,Tile("管理",148,73,129,delegate{OpenTime(0);}),Tile("×",245,5,33,delegate{f.Close();})});
  Point grabAt=Point.Empty;foreach(Control c in new Control[]{name,stamp,f}){
   c.MouseDown+=(s,e)=>{grabAt=Point.Subtract(Cursor.Position,new Size(f.Location));};
   c.MouseMove+=(s,e)=>{if(e.Button==MouseButtons.Left){var a=Screen.FromPoint(Cursor.Position).WorkingArea;f.Location=new Point(Math.Max(a.Left,Math.Min(a.Right-f.Width,Cursor.Position.X-grabAt.X)),Math.Max(a.Top,Math.Min(a.Bottom-f.Height,Cursor.Position.Y-grabAt.Y)));}};
  }
  f.MouseWheel+=(sender,e)=>{f.Opacity=Math.Min(1,Math.Max(.45,f.Opacity+Math.Sign(e.Delta)*.05));};
  var clock=new Timer{Interval=350};
  Action update=delegate{var job=agenda.First();name.Text=job==null?"暂时没有计时":job.Label();stamp.Text=job==null?"—":HMS(job.Rem(Sec()));pause.Enabled=job!=null&&job.Kind!=1&&!job.Ready(Sec());pause.Text=job!=null&&job.Hold?"继续":"暂停";};
  update();clock.Tick+=delegate{update();};clock.Start();f.FormClosed+=delegate{clock.Dispose();mini=null;};StyleWindow(f);f.Show();
 }
 double hoverSince=-1;
 void ClockPaint(double t){
  if(agenda.Items.Count==0||MenuActive||drag||pressed||(!agenda.Hover&&!agenda.Ring)){hoverSince=-1;return;}
  var job=agenda.First();long left=job.Rem(Sec());
  var pt=PointToClient(Cursor.Position);var logical=Logical(pt);
  if(!agenda.Hover||logical.X<45||logical.X>275||logical.Y<68||logical.Y>FootY)hoverSince=-1;
  else if(hoverSince<0)hoverSince=t;
  using(var img=new Bitmap(W,H,W*4,PixelFormat.Format32bppPArgb,bits))
  using(var g=Graphics.FromImage(img)){
   g.SmoothingMode=SmoothingMode.AntiAlias;
   if(agenda.Ring){
    float w=(float)(174*ScalePet),h=w*.16f;
    var rect=new RectangleF(160-w/2,FootY+3-h/2,w,h);
    float progress=(float)Clamp(1-left/(double)Math.Max(1,job.Span));
    using(var pen=new Pen(Color.FromArgb(210,255,231,199),4)){
     g.DrawEllipse(pen,rect);pen.Width=3;pen.Color=job.Hold?Gold:job.Break?Rose:Color.FromArgb(71,156,135);
     if(progress>0){
      double angle=progress*2*Math.PI;
      double sweep=Math.Atan2(w*Math.Sin(angle),h*Math.Cos(angle))*180/Math.PI;
      if(sweep<0)sweep+=360;
      g.DrawArc(pen,rect,-90,progress>=1?360:(float)sweep);
     }
    }
    double a=progress*2*Math.PI;
    Blossom(g,160+(float)Math.Sin(a)*w/2,FootY+3-(float)Math.Cos(a)*h/2,1.32f);
   }
   if(hoverSince>=0&&t-hoverSince>.7&&t>=until){
    string title=job.Label();if(title.Length>10)title=title.Substring(0,9)+"…";
    Hint(g,title+"  "+(job.Hold?"暂停 ":"")+HMS(left),160,Math.Max(22,FootY-(float)(332*ScalePet)),W);
   }
  }
 }
 void ReminderVoices(){
  using(var f=Sheet("时间提醒语音",756,312)){
   f.Icon=portrait;f.StartPosition=FormStartPosition.CenterParent;
   var ids=new[]{""}.Concat(captions.Keys.OrderBy(x=>x)).ToArray();
   var labels=ids.Select(id=>id==""?"仅气泡":Chinese(id)+(id.StartsWith("M")&&id.Length>=4?" · "+id.Substring(0,4):"")).ToArray();
   f.Controls.AddRange(new Control[]{Note("提醒时机",20,10,94),Note("普通  ·  播放一次",119,10,243),Note("重要  ·  最多三次",435,10,246)});
   for(int row=0;row<4;row++){
    int y=55+row*50;
    f.Controls.Add(Note(new[]{"倒计时","定时提醒","专注结束","休息结束"}[row],20,y-3,95));
    for(int col=0;col<2;col++){
     int n=row+4*col,x=119+316*col;
     var box=Drop(f,x,y,222,labels,Math.Max(0,Array.IndexOf(ids,agenda.RemindClips[n])));
     box.DropDownWidth=420;box.MaxDropDownItems=12;
     var listen=Tile("试听",x+229,y-6,69,delegate{if(box.SelectedIndex>0)Play(ids[box.SelectedIndex],true,Now);});
     listen.Enabled=box.SelectedIndex>0;f.Controls.Add(listen);
     box.SelectedIndexChanged+=delegate{
      if(box.SelectedIndex<0)return;
      agenda.RemindClips[n]=ids[box.SelectedIndex];listen.Enabled=box.SelectedIndex>0;SaveAgenda();
     };
    }
   }
   f.Controls.Add(Note("选择后自动保存。轻柔提醒始终无声。主动试听使用当前音量，可临时绕过静音。",20,260,718));
   StyleWindow(f);if(testing){f.Show();Shot(f,"timer-voices");f.Close();}else f.ShowDialog(timeForm??panel);
  }
 }
 void LifeVoices(){
  using(var f=Sheet("启动与退出语音",486,191)){
   f.StartPosition=FormStartPosition.CenterParent;
   f.Icon=portrait;var ids=new[]{""}.Concat(captions.Keys.OrderBy(x=>x)).ToArray();
   for(int i=0;i<2;i++){
    int n=i,y=22+i*56;
    var combo=Drop(f,97,y,272,ids.Select(id=>id==""?"不播放":Chinese(id)+"  ·  "+id).ToArray(),Math.Max(0,Array.IndexOf(ids,i==0?agenda.Hello:agenda.Bye)));
    combo.DropDownWidth=442;
    combo.SelectedIndexChanged+=delegate{if(n==0)agenda.Hello=ids[combo.SelectedIndex];else agenda.Bye=ids[combo.SelectedIndex];SaveAgenda();};
    f.Controls.AddRange(new Control[]{Note(n==0?"启动时":"退出时",21,y-2,76),Tile("试听",381,y-4,80,delegate{if(combo.SelectedIndex>0)Play(ids[combo.SelectedIndex],true,Now);})});
   }
   f.Controls.Add(Note("自动保存。启动和退出遵守静音设置，主动试听可绕过静音。",20,137,465));
   StyleWindow(f);if(testing){f.Show();Shot(f,"lifevoices");f.Close();}else f.ShowDialog(panel);
  }
 }
 static readonly string[] wheelNames={"互动","对话","动作","活动","设置","音乐","角色","喂食","计时","定时","番茄钟","迷你钟","额度","静音"};
 void ArrangeWheel(){
  using(var f=Sheet("一级菜单排列",610,435)){
   f.StartPosition=FormStartPosition.CenterParent;
   string[] dirs={"上","右上","右","右下","下","左下","左","左上","上","右上","右下","下","左下","左上"};
   f.Font=new Font("Microsoft YaHei UI",14,GraphicsUnit.Pixel);int chosen=-1;var all=new Button[14];
   f.Icon=portrait;var tip=Note("依次点两个位置即可互换，支持跨页。翻页键固定在右上方。",20,12,570);f.Controls.Add(tip);
   Action draw=delegate{for(int i=0;i<14;i++){all[i].Text=dirs[i]+" · "+wheelNames[agenda.Slots[i]];all[i].BackColor=i==chosen?Color.MistyRose:Color.White;}};
   for(int i=0;i<14;i++){
    int j=i;double angle=i<8?i*Math.PI/4:(i-8)*Math.PI/3;int center=156+298*(i/8);
    all[i]=Tile("",center-53+(int)Math.Round(93*Math.Sin(angle)),190+(int)Math.Round((i>=8?136:i%2==0?136:85)*Math.Cos(angle)*-1),106,delegate{
     if(chosen<0)chosen=j;else{agenda.Swap(chosen,j);chosen=-1;SaveAgenda();}draw();
    });f.Controls.Add(all[i]);
   }
   f.Controls.AddRange(new Control[]{Note("第一页",132,194,62),Note("第二页",430,194,62),
    Tile("恢复默认排列",21,377,173,delegate{chosen=-1;agenda.Slots=Enumerable.Range(0,14).ToArray();SaveAgenda();draw();}),Tile("完成",428,377,160,delegate{f.Close();})});
   draw();StyleWindow(f);if(testing){f.Show();Shot(f,"layout");f.Close();}else f.ShowDialog(panel);
  }
 }


 void TestTime(){
  var a=agenda;long now=Sec();var job=new TimedItem{Title="泡茶",Level=2};
  job.Start(now,300);job.Pause(now+10);job.Add(60);job.Pause(now+60);
  if(job.Rem(now+60)!=350||!job.Ready(now+410))throw new Exception("pause");
  a.Items.Add(job);
  var alarm=new TimedItem{Kind=1,Title="领取奖励",Mask=62,Minute=1200};alarm.Occurrence=alarm.Next(now);alarm.Start(now,alarm.Occurrence-now);a.Items.Add(alarm);
  if(alarm.Due<=now||Local(alarm.Due).DayOfWeek==DayOfWeek.Saturday||Local(alarm.Due).DayOfWeek==DayOfWeek.Sunday)throw new Exception("repeat");
  var focus=new TimedItem{Kind=2,Title="实验报告",Work=1500,Rest=300,Goal=5};focus.Start(now,1500);a.Items.Add(focus);
  a.Swap(3,13);
  string path=Path.Combine(Environment.CurrentDirectory,"clocktest-"+Guid.NewGuid().ToString("N")+".json");
  a.Slots=a.Slots.Concat(new[]{14,15}).ToArray();StoreAgenda(a,path);
  a.Slots=LoadAgenda(path).Slots;
  if(a.Slots.Length!=14||a.Slots[3]!=13)throw new Exception("migration");
  for(int i=0;i<8;i++){
   var item=new TimedItem{Kind=Math.Min(i%4,2),Break=i%4==3,Level=i/4+1};
   string orig=a.RemindClips[i];a.RemindClips[i]="M151_问候";
   if(a.Clip(item)!="M151_问候")throw new Exception("timer voice");
   item.Level=0;if(a.Clip(item)!="")throw new Exception("gentle");
   a.RemindClips[i]=orig;
  }
  StoreAgenda(a,path);var data=LoadAgenda(path);File.Delete(path);File.Delete(path+".bak");
  if(data.Items.Count!=3||data.Slots[3]!=13||data.Items[0].Due!=job.Due)throw new Exception("restore");
  a.Swap(3,13);
  OpenTime(0);for(int i=0;i<3;i++){timeTab(i);Shot(timeForm,"clock"+i);}
  Render(12,0);job.Span=700;ClockPaint(12);
  using(var frame=new Bitmap(W,H,W*4,PixelFormat.Format32bppPArgb,bits))frame.Save("time-ring.png",ImageFormat.Png);
  ToggleMini();Shot(mini,"mini");ToggleMini();
  ArrangeWheel();LifeVoices();ReminderVoices();
  if(!focus.Advance(now,a)||!focus.Break||a.Focus!=1500||!focus.Advance(now,a)||focus.Round!=2)throw new Exception("focus");
  focus.Round=4;focus.Advance(now,a);if(focus.Span!=900)throw new Exception("long break");
  if(!alarm.Advance(alarm.Due,a)||alarm.Due<=data.Items[1].Due)throw new Exception("repeat step");
  using(var h=new ClockHost(a,this)){job.Due=now-2;h.Check();h.Verify();}
  if(job.Rem(Sec())<295||!job.Delayed)throw new Exception("snooze");
  a.Items.Clear();timeTab(0);RefreshTimers();Shot(timeForm,"clock-empty");
  var surface=timeForm.Controls.OfType<PaperPanel>().Single();
  var startButton=surface.Controls.OfType<SoftButton>().Single(b=>b.Primary);
  startButton.PerformClick();
  if(a.Items.Count!=1||a.Items[0].Span!=300)throw new Exception("timer create");
  RefreshTimers();surface.Controls.OfType<Button>().Single(b=>b.Text=="暂停").PerformClick();
  if(!a.Items[0].Hold)throw new Exception("timer pause");
  a.Items.Clear();timeTab(1);startButton.PerformClick();
  if(a.Items.Count!=1||a.Items[0].Kind!=1)throw new Exception("alarm create");
  a.Items.Clear();timeTab(2);startButton.PerformClick();
  if(a.Items.Count!=1||a.Items[0].Kind!=2)throw new Exception("focus create");
  a.Items.Clear();timeForm.Close();
 }
}





















