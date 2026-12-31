using System;
using System.Linq;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Drawing.Imaging;using Windows.Foundation;using Point=System.Drawing.Point;
using Windows.Media.Control;
using Windows.Storage.Streams;
using Session=Windows.Media.Control.GlobalSystemMediaTransportControlsSession;
using Sessions=Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager;
partial class Pet{
 class Track {
  public string id="",title="",artist="",note="";
  public bool playing,previous,next,toggle,seek,legacy,background;
  public double pos,length;
  public DateTime silentPauseUntil;
  public int level=-1;
  public Bitmap cover;
  public string Key{get{return id+"|"+title+"|"+artist;}}
 }
 class Request {public int op;public double value;public string target;}
 Track track=new Track();
 string preferred="cloudmusic",mediaMode="prefer";
 bool cloudKeys;
 bool forceKeys=false,browsers=false,musicOn=true,notifyTrack=true,musicBusy,knownTrack;
 string[] choices=new string[0];
 double checkAt,pausedAt=-20,retryArt;
 double musicWeight;
 bool inRhythm;
 readonly Queue<Request> requests=new Queue<Request>();
 readonly string musicFile=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"music.ini");
 MusicCard card;
 bool Listening{get{return musicOn&&track.playing&&!paused&&!GamePaused;}}
 static bool WebPlayer(string id){
  string key=PlayerAudio.ProcessKey(id);return new[]{"chrome","firefox","brave","msedge","opera","vivaldi","browser"}.Any(x=>key.Contains(x));
 }
 static string PlayerLabel(string id){
  if(id=="")return "未连接播放器";
  switch(PlayerAudio.ProcessKey(id)){
   case "cloudmusic":return "网易云音乐";case "qqmusic":return "QQ 音乐";case "spotify":return "Spotify";case "kugou":return "酷狗音乐";
   case "chrome":return "Chrome";case "msedge":return "Edge";case "firefox":return "Firefox";
   default:return Path.GetFileNameWithoutExtension(id);
  }
 }
 void ReadMusic(){
  if(testing)return;
  try{var a=File.ReadAllLines(musicFile);if(a.Length>=5){
   cloudKeys=a.Length>6&&a[6]=="1";mediaMode=a[0];preferred=a[1];browsers=a[2]=="1";musicOn=a[3]=="1";notifyTrack=a[4]=="1";forceKeys=a.Length>5&&a[5]=="1"&&mediaMode=="auto";
  }}catch(IOException){}catch(UnauthorizedAccessException){}
 }
 void MusicOptions(){
  if(!testing)try{File.WriteAllLines(musicFile,new[]{mediaMode,preferred,browsers?"1":"0",musicOn?"1":"0",notifyTrack?"1":"0",forceKeys?"1":"0",cloudKeys?"1":"0"});}catch(IOException){}catch(UnauthorizedAccessException){}
  requests.Clear();checkAt=0;knownTrack=false;
 }
 static T GetResult<T>(IAsyncOperation<T> op){
  var watch=System.Diagnostics.Stopwatch.StartNew();
  while(op.Status==AsyncStatus.Started){
   if(watch.ElapsedMilliseconds>2000){op.Cancel();throw new TimeoutException();}
   System.Threading.Thread.Sleep(12);
  }
  return op.GetResults();
 }
 static Bitmap Cover(IRandomAccessStreamReference art){
  if(art==null)return null;
  try{
   using(var stream=GetResult(art.OpenReadAsync())){
    if(stream.Size==0||stream.Size>5000000)return null;
    using(var reader=new DataReader(stream)){
     uint size=GetResult(reader.LoadAsync((uint)stream.Size));byte[] b=new byte[size];reader.ReadBytes(b);
     using(var ms=new MemoryStream(b))using(var image=new Bitmap(ms))return new Bitmap(image,148,148);
    }
   }
  }catch(Exception){return null;}
 }
 Sessions manager;
 static string SelectPlayer(string mode,string fav,string current,string[] available,bool allowWeb){
  var apps=available.Where(x=>allowWeb||!WebPlayer(x)).ToArray();
  if(mode!="auto"){
   var match=apps.FirstOrDefault(x=>x==fav)??apps.FirstOrDefault(x=>PlayerAudio.ProcessKey(x)==PlayerAudio.ProcessKey(fav));
   if(match!=null)return match;
   if(mode=="lock")return "";
  }
  return apps.Contains(current)?current:apps.FirstOrDefault()??"";
 }
 void MediaCommand(int op,double value=0){
  if(op==5){ShowMusic(false);return;}
  if(op==6){ShowMusic(false);card.Options();return;}
  if(op==7){musicOn=!musicOn;MusicOptions();return;}
  if((track.id==""&&!forceKeys)||(op==3&&track.level<0)){ShowMusic(false);return;}
  requests.Enqueue(new Request{op=op,value=value,target=track.id});checkAt=0;PollMusic();
 }
 void PollMusic(){
  if(testing||musicBusy||Now<checkAt||!Visible||IsDisposed)return;
  musicBusy=true;
  bool shortcuts=cloudKeys;string mode=mediaMode,fav=preferred;bool web=browsers,keys=forceKeys&&mode=="auto";
  var cmd=requests.Count>0?requests.Dequeue():null;
  DateTime silentPause=track.silentPauseUntil;
  string last=track.Key;bool wantArt=track.cover==null&&Now>=retryArt;
  System.Threading.ThreadPool.QueueUserWorkItem(delegate{
   var result=new Track();string[] ids={};
   try{
    var list=new List<Session>();Session current=null;
    try{
     if(manager==null)manager=GetResult(Sessions.RequestAsync());
     list.AddRange(manager.GetSessions());current=manager.GetCurrentSession();
    }catch(Exception){manager=null;}
    string caption;IntPtr cloud=PlayerAudio.Window("cloudmusic",out caption);
    var names=list.Select(x=>x.SourceAppUserModelId).Distinct().ToList();
    if(cloud!=IntPtr.Zero&&!names.Any(x=>PlayerAudio.ProcessKey(x)=="cloudmusic"))names.Add("cloudmusic");
    ids=names.ToArray();
    string id=result.id=SelectPlayer(mode,fav,current==null?"":current.SourceAppUserModelId,ids,web);
    var session=current!=null&&current.SourceAppUserModelId==id?current:list.FirstOrDefault(x=>x.SourceAppUserModelId==id);
    if(cmd!=null&&cmd.target!=id){result.note="播放器已变化，请重试";cmd=null;}
    if(keys&&cmd!=null&&Math.Abs(cmd.op)<=1){
     PlayerAudio.Key(IntPtr.Zero,cmd.op);result.note="已发送系统媒体按键";cmd=null;
    }
    if(id!=""){
     var audio=PlayerAudio.Read(id,cmd!=null&&cmd.op==3?(int)cmd.value:-1);result.level=audio.value;
     if(session!=null){
      var playback=session.GetPlaybackInfo();var ctrl=playback.Controls;
      result.playing=playback.PlaybackStatus==GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
      result.previous=ctrl.IsPreviousEnabled;result.next=ctrl.IsNextEnabled;
      result.toggle=ctrl.IsPlayPauseToggleEnabled||(result.playing?ctrl.IsPauseEnabled:ctrl.IsPlayEnabled);
      var tl=session.GetTimelineProperties();double startSec=tl.StartTime.TotalSeconds;
      result.length=Math.Max(0,(tl.EndTime-tl.StartTime).TotalSeconds);
      result.seek=result.length>0&&ctrl.IsPlaybackPositionEnabled;
      result.pos=(tl.Position-tl.StartTime).TotalSeconds;
      if(result.playing&&tl.LastUpdatedTime.Year>2000)result.pos+=Math.Max(0,(DateTimeOffset.UtcNow-tl.LastUpdatedTime).TotalSeconds)*(playback.PlaybackRate??1);
      if(cmd!=null&&cmd.op!=3){
       bool ok=false;
       switch(cmd.op){
        case 0:if(result.toggle)ok=GetResult(ctrl.IsPlayPauseToggleEnabled?session.TryTogglePlayPauseAsync():result.playing?session.TryPauseAsync():session.TryPlayAsync());break;
        case 1:if(result.next)ok=GetResult(session.TrySkipNextAsync());break;
        case -1:if(result.previous)ok=GetResult(session.TrySkipPreviousAsync());break;
        case 2:if(result.seek)ok=GetResult(session.TryChangePlaybackPositionAsync(TimeSpan.FromSeconds(startSec+result.length*Clamp(cmd.value)).Ticks));break;
       }
       if(!ok)result.note="播放器不支持此操作";
      }
      try{
       var meta=GetResult(session.TryGetMediaPropertiesAsync());
       result.title=meta.Title??"";result.artist=meta.Artist??"";
       if(last!=result.Key||wantArt)result.cover=Cover(meta.Thumbnail);
      }catch(Exception){}
     }else if(id=="cloudmusic"){
      result.background=CloudTransport.Background(cloud);result.legacy=true;result.toggle=result.previous=result.next=true;
      if(audio.active&&audio.peak<=0.00001f&&DateTime.UtcNow<silentPause)result.silentPauseUntil=silentPause;
      result.playing=audio.active&&result.silentPauseUntil==default(DateTime);
      caption=caption.Replace(" - 网易云音乐","").Trim();
      if(caption!="网易云音乐"&&caption!="CloudMusic"){
       int cut=caption.LastIndexOf(" - ",StringComparison.Ordinal);
       result.title=cut<0?caption:caption.Substring(0,cut);result.artist=cut<0?"":caption.Substring(cut+3);
      }
      if(cmd!=null&&Math.Abs(cmd.op)<=1){
       bool useKeys=shortcuts||result.background;
       bool sent=useKeys?CloudTransport.Shortcut(cmd.op):CloudTransport.Button(cloud,cmd.op,false);
       if(!sent)result.note=useKeys?"请开启网易云默认全局快捷键":"播放栏不可用，点此改用快捷键";
       else{
        bool confirmed=false;
        // The audio session may stay active for several seconds after pausing.
        bool pausing=result.playing;
        int quiet=0,attempts=14;
        for(int i=0;i<attempts;i++){
         System.Threading.Thread.Sleep(170);
         string after;IntPtr window=PlayerAudio.Window("cloudmusic",out after);
         if(window!=cloud)break;
         if(cmd.op==0){
          var observed=PlayerAudio.Read(id,-1);
          quiet=observed.peak<=0.00001f?quiet+1:0;
          if(pausing&&observed.active&&quiet>=6){
           result.silentPauseUntil=DateTime.UtcNow.AddSeconds(45);result.playing=false;confirmed=true;break;
          }
          if(observed.value>=0&&(pausing?!observed.active:observed.active&&(!audio.active||quiet==0))){
           result.silentPauseUntil=default(DateTime);result.playing=observed.active;confirmed=true;break;
          }
         }else if(after.Replace(" - 网易云音乐","").Trim()!=caption&&after.Length>0){
          confirmed=true;break;
         }
        }
        if(!confirmed)result.note=useKeys?"未确认变化，请检查快捷键":"未确认变化，点此改用快捷键";
       }
      }
     }
    }else if(cmd!=null)result.note="请先在播放器中打开歌曲";
   }catch(Exception){result.note="连接暂不可用，正在重试";manager=null;}
   try{BeginInvoke((Action)delegate{
    musicBusy=false;
    if(shortcuts!=cloudKeys||mode!=mediaMode||fav!=preferred||web!=browsers||keys!=forceKeys||IsDisposed){if(result.cover!=null)result.cover.Dispose();return;}
    choices=ids;ApplyTrack(result);
    checkAt=requests.Count>0?0:Now+(cmd!=null?.2:card!=null&&card.Visible?.57:1.15);
   });}catch(InvalidOperationException){if(result.cover!=null)result.cover.Dispose();}
  });
 }
 void ApplyTrack(Track next){
  bool changed=next.Key!=track.Key;
  if(track.playing&&!next.playing){touched=Now;resume=Math.Max(resume,Now+2);}
  if(changed||Now>=retryArt)retryArt=Now+16;
  if(!changed&&next.cover==null)next.cover=track.cover;
  else if(track.cover!=null)track.cover.Dispose();
  if(track.playing&&!next.playing)pausedAt=Now;
  track=next;
  if(knownTrack&&notifyTrack&&changed&&track.playing&&track.title!=""&&Visible&&!MenuActive&&!drag)ShowMusic(true);
  knownTrack=true;
  if(track.note!=""&&card==null&&Visible&&!MenuActive&&!drag)ShowMusic(true);
  if(card!=null){if(track.note!=""){if(!card.Visible&&Visible&&!MenuActive&&!drag)ShowMusic(true);card.Status(track.note);}card.Invalidate();}
 }
 void ShowMusic(bool brief){if(brief&&gaming)return;
  if(BubbleOpen){if(brief)return;bubble.Hide();}
  if(card==null||card.IsDisposed)card=new MusicCard(this);
  card.Open(brief);checkAt=0;
 }
 void ToggleMusic(){
  if(card!=null&&card.Visible)card.Hide();else ShowMusic(false);
 }
 int ListenPose(int pose,double t){
  bool allowed=!MenuActive&&!drag&&!pressed&&!peeking&&!sleeping&&duration==0&&t>=actEnd&&t-affection>2&&t-angry>2&&t-joy>1.6&&t-lastProtest>5&&!hover;
  inRhythm=Listening&&allowed&&(pose<=4||pose==13||pose==14);
  musicWeight+=((inRhythm?1:0)-musicWeight)*.15;
  if(!inRhythm)return pose;
  if(sit||outfit==2)return 14;
  if(outfit==1)return 20;
  if(outfit==0){
   double f=Clamp((Math.Sin(t*1.12)+.07)*5);
   return Math.Max(pose<=4?pose:0,(int)Math.Round(4*f));
  }
  return pose>4?0:pose;
 }
 void Notes(double t){
  if(!inRhythm||musicWeight<.15)return;
  using(var b=new Bitmap(W,H,W*4,PixelFormat.Format32bppPArgb,bits))
  using(var g=Graphics.FromImage(b)){
   g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
   for(int i=0;i<2;i++){
    double phase=(t+i*1.12)%4/2;if(phase>1)continue;
    float x=(float)(160+(82+i*15+6*Math.Sin(phase*6))*ScalePet),y=(float)(FootY-(225+76*phase)*ScalePet);
    using(var brush=new SolidBrush(Color.FromArgb((int)(225*musicWeight*Math.Sin(phase*Math.PI)),i==0?Rose:Plum)))
    using(var pen=new Pen(brush,2)){
     g.FillEllipse(brush,x-7,y-2,8,6);g.DrawLine(pen,x,y,x,y-14);g.DrawBezier(pen,x,y-14,x+3,y-10,x+8,y-11,x+6,y-6);
    }
   }
  }
 }
}

partial class Pet {
 void TestMusic(){
  if(!CloudTransport.KeyboardLayoutValid())throw new Exception("KEYBDINPUT layout");
  string[] apps={"chrome.exe","Spotify.exe","cloudmusic.exe"};
  if(SelectPlayer("prefer","cloudmusic","chrome.exe",apps,false)!=apps[2]||
     SelectPlayer("auto","","chrome.exe",apps,false)!=apps[1]||
     SelectPlayer("auto","","chrome.exe",apps,true)!=apps[0]||
     SelectPlayer("lock","qqmusic","chrome.exe",apps,true)!="")throw new Exception("player choice");
  track=new Track{id="cloudmusic",title="樱花落在窗边",artist="示例曲目",length=245,pos=93,level=47,playing=true,seek=true,toggle=true,previous=true,next=true};
  card=new MusicCard(this);
  using(var shot=new Bitmap(card.Width,card.Height)){
   card.DrawToBitmap(shot,card.ClientRectangle);shot.Save("music-card.png",ImageFormat.Png);
  }
  paused=hover=drag=sleeping=peeking=pressed=sit=false;duration=0;actEnd=affection=angry=joy=lastProtest=-50;
  using(var b=new Bitmap(1040,350))using(var g=Graphics.FromImage(b)){
   g.Clear(Color.FromArgb(245,237,238));
   for(int n=0;n<4;n++){
    outfit=n;musicWeight=1;changeAt=-10;
    int pose=ListenPose(0,30);
    if(!inRhythm||pose!=new[]{4,20,14,0}[n])throw new Exception("song pose "+pose);
    Render(30,pose);Notes(30);
    using(var f=new Bitmap(W,H,W*4,PixelFormat.Format32bppPArgb,bits))
     g.DrawImage(f,new Rectangle(n*260,0,260,350),0,0,W,H,GraphicsUnit.Pixel);
   }
   b.Save("listening.png",ImageFormat.Png);
  }
  if(ListenPose(19,30)!=19||inRhythm)throw new Exception("interrupt music");
  track.playing=false;if(ListenPose(0,30)!=0||inRhythm)throw new Exception("pause");
 }
}















