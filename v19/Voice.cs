using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Media;
using System.IO;
using System.Text;

partial class Pet {
 static readonly string Library=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"voices");
 string[][] words={
  new[]{"嗯？狗修金唤吾辈何事？","吾辈在听呢。"},
  new[]{"唔姆……再摸一会儿。","嘿嘿，手好暖和呀。"},
  new[]{"不许再戳啦！","哼，吾辈要生气了！"},
  new[]{"呜哇！慢一点呀！","狗修金，抓稳了哦！"},
  new[]{"就眯一小会儿……","呼……好困……"},
  new[]{"吾辈才没睡着呢！","唔……狗修金回来啦。"}
 };
 bool speech=true,sleeping,waking;
 double pending=-1,napTime,touched,lastTap=-10,angry=-10,until,lastPat=-10;
 int taps,volume=28;
 string line="";
 SoundPlayer player=new SoundPlayer();
 MemoryStream memory;
 Form chooser;
 static byte[] Sample(string id,int gain,out double seconds){
  byte[] b=File.ReadAllBytes(Path.Combine(Library,id+".wav"));
  if(b.Length<44||BitConverter.ToInt16(b,20)!=1||BitConverter.ToInt16(b,34)!=16||Encoding.ASCII.GetString(b,36,4)!="data")throw new InvalidDataException();
  int end=44+BitConverter.ToInt32(b,40);
  if(end>b.Length||end<=44)throw new InvalidDataException();
  seconds=(end-44)/(double)BitConverter.ToInt32(b,28);
  for(int i=44;i+1<end;i+=2){
   int s=BitConverter.ToInt16(b,i)*gain/100;b[i]=(byte)s;b[i+1]=(byte)(s>>8);
  }
  return b;
 }
 readonly System.Collections.Generic.Dictionary<string,string> captions=LoadCaptions();
 static System.Collections.Generic.Dictionary<string,string> LoadCaptions(){
  var map=new System.Collections.Generic.Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
  using(var reader=new StreamReader(typeof(Pet).Assembly.GetManifestResourceStream("subtitles"),Encoding.UTF8)){
   string row;
   while((row=reader.ReadLine())!=null){
    var fields=row.Split('\t');
    map.Add(fields[0],fields[1]);
   }
  }
  return map;
 }
 string Chinese(string id){
  string result;
  if(id=="")return "仅文字";
  return captions.TryGetValue(id,out result)?result:"【暂无译文】";
 }
 void Silence(){
  if(memory!=null){player.Stop();player.Stream=null;memory.Dispose();memory=null;}
  audioEnd=until=-1;
 }
 void Play(string id,bool audition,double t){
  Silence();
  if(id=="")return;
  line=Chinese(id);
  try{
   double len;var data=Sample(id,volume,out len);
   if(volume>0&&!GameSilent&&(!muted||audition)){
    memory=new MemoryStream(data);player.Stream=memory;player.Load();player.Play();if(!audition)Heard(id);
   }
   audioEnd=t+len;until=t+Math.Max(1.8,len+.42);
  }catch(Exception ex){
   until=t+2.8;
   if(audition)MessageBox.Show("这条录音无法播放。"+ex.Message);
  }
 }
 void Say(int n,double t){
  pending=-1;
  if(n==4)napTime=t;
  if(chooser!=null)return;
  if(n==0){pending=t+.45;return;}
  Respond(n,t);
 }
 void Respond(int n,double t){
  if(chooser!=null)return;
  string id=ChooseClip(n);if(id!=""){Play(id,false,t);return;}
  Silence();
  if(n>=words.Length)return;line=words[n][rng.Next(2)];until=t+2.8;
 }

 void Tap(double t){
  touched=t;
  if(waking){waking=false;return;}
  taps=t-lastTap<.65?taps+1:1;lastTap=t;
  if(taps>=3){Protest(t);angry=t;affection=-10;taps=0;Say(protests>1?16:2,t);}
  else if(taps==1&&t-angry>2){if(bond>=40)joy=t;Say(0,t);}else if(taps==2)pending=-1;
 }
 void FinishNap(double t){
  if(sleeping&&t-napTime>=napSeconds){sleeping=false;touched=t;resume=t+2;}
 }
 void Rest(double t){
  if(pending>=0&&t>=pending){pending=-1;Respond(bond>=40&&rng.Next(3)==0?26:0,t);}if(!Listening&&automatic&&!sleeping&&t>=audioEnd&&t-touched>90&&!pressed&&duration==0&&chooser==null&&!ContextMenuStrip.Visible){
   sleeping=true;Say(4,t);
  }
 }
 void Wake(double t){
  touched=t;
  if(sleeping){sleeping=false;resume=t+4;Say(DateTime.Now.Hour>=5&&DateTime.Now.Hour<11?9:5,t);}
 }
 string cachedLine,cachedFamily;int cachedPx,bubbleWidth;string[] wrapped;
 void WrapSpeech(Graphics g,Font font){
  if(cachedLine==line&&cachedPx==talkPx&&cachedFamily==family)return;
  var rows=new System.Collections.Generic.List<string>();string row="";float wide=0;
  foreach(char c in line){
   string part=row+c;
   if(row.Length>0&&g.MeasureString(part,font).Width>W-36){
    if("，。！？、…～」）".IndexOf(c)>=0&&row.Length>1){part=row.Substring(row.Length-1)+c;row=row.Substring(0,row.Length-1);}
    else part=c.ToString();
    rows.Add(row);
   }
   row=part;
  }
  rows.Add(row);foreach(var text in rows)wide=Math.Max(wide,g.MeasureString(text,font).Width);
  bubbleWidth=Math.Min(W-8,(int)Math.Ceiling(wide)+26);wrapped=rows.ToArray();cachedLine=line;cachedFamily=family;cachedPx=talkPx;
 }
 void Overlay(double t){
  if(!speech||t>=until)HideSubtitle();
  if(!sleeping&&t-angry>2&&(!speech||t>=until))return;
  using(var b=new Bitmap(W,H,W*4,PixelFormat.Format32bppPArgb,bits))
  using(var g=Graphics.FromImage(b))
  using(var font=FaceFont(talkPx,true))
  using(var ink=new SolidBrush(Color.FromArgb(71,45,74))){
   g.SmoothingMode=SmoothingMode.AntiAlias;
   g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
   if(sleeping)g.DrawString("z Z Z",font,ink,213,FootY-235*(float)ScalePet+(float)Math.Sin(t*2)*4);
   if(!sleeping&&t-angry<2){
    using(var pen=new Pen(Color.FromArgb(213,56,73),3)){
     for(int i=0;i<4;i++){g.DrawArc(pen,193+(i%2)*15,66+(i/2)*15,13,13,90*(i%2)+(i/2)*(270-180*(i%2)),90);}
    }
   }
   if(!speech||t>=until)return;
   WrapSpeech(g,font);
   int w=bubbleWidth,x=(W-w)/2,step=(int)Math.Ceiling(talkPx*1.29),h=step*wrapped.Length+14;
   if(h>FootY-ScalePet*314-5&&Visible&&!testing){
    if(subtitle==null||subtitle.IsDisposed)subtitle=new SpeechBox();
    subtitle.Display(this,wrapped,w,step);return;
   }
   HideSubtitle();
   int y=Top+4<Screen.FromControl(this).WorkingArea.Top||carry>.25?H-h-4:3;
   using(var path=new GraphicsPath())
   using(var paper=new SolidBrush(Color.FromArgb(255,250,246)))
   using(var edge=new Pen(Color.FromArgb(188,124,150),1.6f)){
    path.AddArc(x,y,24,24,180,90);path.AddArc(x+w-24,y,24,24,270,90);path.AddArc(x+w-24,y+h-24,24,24,0,90);path.AddArc(x,y+h-24,24,24,90,90);path.CloseFigure();
    g.FillPath(paper,path);g.DrawPath(edge,path);
    using(var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap})
     for(int i=0;i<wrapped.Length;i++)g.DrawString(wrapped[i],font,ink,new PointF(W/2,y+7+step*(i+.5f)),fmt);
   }
  }
 }
}












