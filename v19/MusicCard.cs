using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Linq;
partial class Pet{
 class MusicCard:Form{
  readonly Pet pet;
  readonly Timer clock=new Timer{Interval=50};
  readonly Font small=FaceFont(uiPx),bold=FaceFont(CardPx(18),true);
  bool pinned,moved,dragging,menu;
  double expires,messageEnd;
  string message="";
  Point anchor;
  int sliding=-1;string slideId;
  readonly ContextMenuStrip sources=new ContextMenuStrip();
  protected override bool ShowWithoutActivation{get{return true;}}
  static GraphicsPath Round(int x,int y,int w,int h,int d){
   var path=new GraphicsPath();
   path.AddArc(x,y,d,d,180,90);path.AddArc(x+w-d,y,d,d,270,90);
   path.AddArc(x+w-d,y+h-d,d,d,0,90);path.AddArc(x,y+h-d,d,d,90,90);path.CloseFigure();return path;
  }
  public MusicCard(Pet p){
   pet=p;sources.Font=small;FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;
   ShowInTaskbar=false;TopMost=true;DoubleBuffered=true;ClientSize=new Size(CardPx(348),CardPx(240));
   using(var path=Round(0,0,Width,Height,CardPx(32)))Region=new Region(path);
   clock.Tick+=delegate{
    if(!Visible)return;
    if(menu||dragging||Bounds.Contains(Cursor.Position))expires=pet.Now+4;
    if(!pinned&&pet.Now>expires){Opacity=Math.Max(.01,Opacity-.17);if(Opacity<.02)Hide();}
    else if(Opacity<1)Opacity=1;
    if(message!=""&&pet.Now>messageEnd){message="";Invalidate();}
   };
   VisibleChanged+=delegate{clock.Enabled=Visible;};
   sources.Closed+=delegate{menu=false;expires=pet.Now+4;};
  }
  public void Open(bool brief){
   if(!moved||!Screen.AllScreens.Any(s=>s.WorkingArea.Contains(Bounds))){
    var r=Screen.FromControl(pet).WorkingArea;int x=pet.Left+160+(int)(113*pet.ScalePet);
    if(x+Width>r.Right)x=pet.Left+160-(int)(113*pet.ScalePet)-Width;
    Location=new Point(Math.Max(r.Left,Math.Min(x,r.Right-Width)),Math.Max(r.Top,Math.Min(pet.Top+pet.FootY-Height-22,r.Bottom-Height)));
   }
   expires=pet.Now+(brief?4:10);Opacity=1;if(!Visible)Show(pet);Invalidate();
  }
  public void Status(string text){message=text;messageEnd=pet.Now+(text.Contains("点此")?6:2.2);Invalidate();}
  void Option(string text,bool selected,Action a){
   var item=new ToolStripMenuItem(text){Checked=selected};item.Click+=delegate{a();pet.MusicOptions();Invalidate();};sources.Items.Add(item);
  }
  public void Options(){
   while(sources.Items.Count>0)sources.Items[0].Dispose();
   Option("自动跟随系统",pet.mediaMode=="auto"&&!pet.forceKeys,delegate{pet.mediaMode="auto";pet.forceKeys=false;});
   Option("优先网易云音乐",pet.mediaMode=="prefer",delegate{pet.mediaMode="prefer";pet.forceKeys=false;pet.cloudKeys=false;pet.preferred="cloudmusic";});
   foreach(string id in pet.choices.Concat(new[]{"cloudmusic",pet.preferred}).GroupBy(PlayerAudio.ProcessKey).Select(g=>g.First())){
    string target=id;
    Option("锁定 · "+PlayerLabel(target),pet.mediaMode=="lock"&&PlayerAudio.ProcessKey(pet.preferred)==PlayerAudio.ProcessKey(target),delegate{pet.mediaMode="lock";pet.forceKeys=false;pet.preferred=target;if(WebPlayer(target))pet.browsers=true;});
   }
   Option("网易云始终用快捷键（最小化时自动）",pet.cloudKeys&&!pet.forceKeys,delegate{pet.cloudKeys=!pet.cloudKeys;pet.mediaMode="prefer";pet.preferred="cloudmusic";pet.forceKeys=false;});
   Option("系统媒体键（可能控制其他应用）",pet.forceKeys,delegate{pet.mediaMode="auto";pet.forceKeys=true;pet.browsers=true;});
   sources.Items.Add(new ToolStripSeparator());
   Option("允许浏览器媒体",pet.browsers,delegate{pet.browsers=!pet.browsers;});
   Option("听歌动作与音符",pet.musicOn,delegate{pet.musicOn=!pet.musicOn;});
   Option("切歌弹出卡片",pet.notifyTrack,delegate{pet.notifyTrack=!pet.notifyTrack;});
   menu=true;sources.Show(this,new Point(12,35));
  }
  static string Stamp(double seconds){int total=(int)Math.Max(0,seconds);return total/60+":"+(total%60).ToString("00");}
  void LabelAt(Graphics g,string s,int x,int y,int width,Color color,bool big=false){
   WriteCard(g,s,big?bold:small,x,y,width,big?29:20,color);
  }
  static void Rail(Graphics g,int x,int y,int width,double f,bool enabled){
   using(var line=new Pen(Color.FromArgb(232,215,215),4))using(var fill=new Pen(Rose,4))using(var b=new SolidBrush(Plum)){
    line.StartCap=line.EndCap=fill.StartCap=fill.EndCap=LineCap.Round;
    g.DrawLine(line,x,y,x+width,y);
    if(enabled){int d=(int)(Clamp(f)*width);if(d>0)g.DrawLine(fill,x,y,x+d,y);g.FillEllipse(b,x+d-4,y-4,8,8);}
   }
  }
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.ScaleTransform(CardZoom,CardZoom);var a=pet.track;
   g.SmoothingMode=SmoothingMode.AntiAlias;
   using(var bg=new LinearGradientBrush(ClientRectangle,Color.FromArgb(255,250,244),Color.FromArgb(255,234,237),62))g.FillRectangle(bg,ClientRectangle);
   using(var border=new Pen(Gold,1.5f))using(var outline=Round(2,2,343,235,30))g.DrawPath(border,outline);
   Blossom(g,22,21,1.32f);
   LabelAt(g,PlayerLabel(a.id)+"  ▾",37,11,156,Plum);
   LabelAt(g,pet.forceKeys?"媒体按键":a.legacy?(pet.cloudKeys?"全局快捷键":a.background?"后台快捷键":"播放栏"):a.id==""?"":a.playing?"播放中":"已暂停",192,11,66,Rose);
   LabelAt(g,pinned?"取消固定":"固定",258,11,51,Plum);LabelAt(g,"×",317,5,23,Plum,true);
   using(var clip=Round(18,45,74,74,16)){
    var s=g.Save();g.SetClip(clip);
    if(a.cover!=null)g.DrawImage(a.cover,18,45,74,74);else{
     using(var b=new SolidBrush(Plum))g.FillRectangle(b,18,45,74,74);
     using(var line=new Pen(Gold,1))for(int r=24;r<36;r+=5)g.DrawEllipse(line,55-r,82-r,2*r,2*r);
     Blossom(g,55,82,2.5f);
    }
    g.Restore(s);
   }
   LabelAt(g,a.title!=""?a.title:a.id==""?"等待播放器":"暂无曲目信息",107,43,220,Plum,true);
   LabelAt(g,message!=""?message:a.artist!=""?a.artist:a.id==""?"点击左上角选择播放器":a.legacy?"网易云 · "+(a.playing?"有声音":"暂无声音"):"系统媒体会话",108,74,220,Rose);
   LabelAt(g,a.length>0?Stamp(Math.Min(a.length,a.pos))+"  /  "+Stamp(a.length):"— : —",108,98,118,Plum);
   LabelAt(g,pet.musicOn?"听歌动作  开":"听歌动作  关",246,98,84,Plum);
   Rail(g,21,135,306,a.length>0?a.pos/a.length:0,a.length>0);
   bool keys=pet.forceKeys;
   using(var b=new SolidBrush(a.toggle||keys?Plum:Color.RosyBrown))g.FillEllipse(b,152,148,44,44);
   if(a.playing){g.FillRectangle(Brushes.White,167,162,4,16);g.FillRectangle(Brushes.White,177,162,4,16);}
   else g.FillPolygon(Brushes.White,new[]{new Point(169,161),new Point(169,179),new Point(183,170)});
   foreach(int d in new[]{-1,1}){
    int x=174+70*d;
    using(var b=new SolidBrush((d<0?a.previous:a.next)||keys?Plum:Color.RosyBrown)){
     g.FillPolygon(b,new[]{new Point(x-7*d,163),new Point(x-7*d,177),new Point(x+4*d,170)});g.FillRectangle(b,x+6*d-1,163,3,14);
    }
   }
   LabelAt(g,"应用音量",18,203,60,Plum);
   Rail(g,85,213,197,(sliding>=0?sliding:a.level)/100.0,a.level>=0);
   LabelAt(g,a.level<0?"—":(sliding>=0?sliding:a.level)+"%",294,203,48,Plum);
  }
  void Slide(int x){sliding=(int)Math.Round(Clamp((x-85)/197.0)*100);Invalidate();}
  protected override void OnMouseDown(MouseEventArgs e){
   if(e.Button==MouseButtons.Right){Options();return;}
   if(e.Button!=MouseButtons.Left)return;
   int x=(int)(e.X/CardZoom),y=(int)(e.Y/CardZoom);expires=pet.Now+5;
   if(y>=70&&y<=97&&x>=105&&message.Contains("点此")&&pet.track.id=="cloudmusic"){
    pet.cloudKeys=true;pet.forceKeys=false;pet.mediaMode="prefer";pet.preferred="cloudmusic";
    pet.MusicOptions();Status("已切换，请再点一次播放或切歌");return;
   }
   if(y<39&&x>309){Hide();return;}
   if(y<39&&x>253){pinned=!pinned;Invalidate();return;}
   if(y<39&&x<190){Options();return;}
   if(y>95&&y<122&&x>=240){pet.MediaCommand(7);Invalidate();return;}
   if(y>=125&&y<146){if(pet.track.seek)pet.MediaCommand(2,(x-21)/306.0);else Status("当前播放器不支持跳转");return;}
   if(y>=147&&y<=194&&x>77&&x<272){pet.MediaCommand(x<139?-1:x>209?1:0);return;}
   if(y>=198&&x>=78&&x<=289){if(pet.track.level>=0){slideId=pet.track.id;Slide(x);Capture=true;}else Status("暂无可用的应用音量");return;}
   anchor=e.Location;dragging=true;Capture=true;
  }
  protected override void OnMouseMove(MouseEventArgs e){
   if(sliding>=0){Slide((int)(e.X/CardZoom));return;}
   if(!dragging)return;
   var r=Screen.FromPoint(Cursor.Position).WorkingArea;moved=true;
   Location=new Point(Math.Max(r.Left,Math.Min(Cursor.Position.X-anchor.X,r.Right-Width)),Math.Max(r.Top,Math.Min(Cursor.Position.Y-anchor.Y,r.Bottom-Height)));
  }
  protected override void OnMouseUp(MouseEventArgs e){
   if(sliding>=0&&slideId==pet.track.id)pet.MediaCommand(3,sliding);sliding=-1;dragging=false;Capture=false;
  }
  protected override void Dispose(bool disposing){
   if(disposing){clock.Dispose();sources.Dispose();small.Dispose();bold.Dispose();}base.Dispose(disposing);
  }
 }
}










