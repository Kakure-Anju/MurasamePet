using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Collections.Generic;
partial class Pet {
 [DllImport("user32.dll")]static extern short GetAsyncKeyState(int key);
 protected override void WndProc(ref Message m){
  if(m.Msg==0x7b)return;
  base.WndProc(ref m);
 }
 Wheel wheel;
 bool MenuActive{get{return wheel!=null&&!wheel.IsDisposed;}}
 void OpenWheel(Point mouse){
  if(MenuActive){wheel.Fold(null);return;}
  if(drag||pressed)return;
  if(peeking)Detach();duration=0;actEnd=-10;pending=-1;
  wheel=new Wheel(this,mouse);wheel.Show(this);wheel.Start();
 }
 void Command(string name){
  foreach(ToolStripItem a in ContextMenuStrip.Items){
   if(a.Text.StartsWith(name,StringComparison.Ordinal)){a.PerformClick();return;}
   var m=a as ToolStripMenuItem;if(m==null)continue;
   foreach(ToolStripItem b in m.DropDownItems)if(b.Text==name){b.PerformClick();return;}
  }
 }
 void Feed(int n){
  sleeping=false;Pat(Now);touched=Now;affection=Now;angry=-10;joy=Now;
  string[] food={"M111_美食","M001_美食","M013_美食"};
  Play(food[n],false,Now);resume=until;
 }
 class Wheel:Form{
  readonly Pet p;
  readonly Timer pulse=new Timer{Interval=16};
  readonly Point initial,origin,target;
  readonly int side,mid,radius,diam;
  readonly double span;
  int home,sector;
  int RootCount{get{return home==0?8:6;}}
  double StepAngle{get{return Math.PI*2/RootCount;}}
  int Slot(int i){return i>=RootCount?-1:p.agenda.Slots[8*home+i];}
  void Root(int pos){
   int j=Slot(pos);sector=pos;
   switch(j){
    case 4:Fold(p.ShowPanel);break;
    case 8:case 9:case 10:Fold(delegate{p.OpenTime(j-8);});break;
    case 11:Fold(p.ToggleMini);break;
    case 12:Fold(p.ToggleQuota);break;
    case 13:Fold(p.SwitchMute);break;
    default:LayoutItems(j,0);break;
   }
  }
  readonly List<string> titles=new List<string>();
  readonly List<Action> links=new List<Action>();
  readonly List<PointF> centers=new List<PointF>();
  readonly List<double> angles=new List<double>();
  readonly float[] warm=new float[9];
  bool Fan{get{return group>=0&&group!=1&&group!=2&&group!=5;}}
  int group=-1,page,hot=-1,prior=-2;
  double born,began,closed,changed;
  bool held=true,closing,left,opening=true;
  Action after;
  IntPtr canvas,surface,saved;
  Bitmap bmp;
  protected override bool ShowWithoutActivation{get{return true;}}
  protected override CreateParams CreateParams{get{var a=base.CreateParams;a.ExStyle|=0x8080080;return a;}}
  public Wheel(Pet owner,Point mouse){
   p=owner;initial=mouse;origin=p.Location;
   var area=Screen.FromPoint(mouse).WorkingArea;
   diam=Math.Min(98,Math.Max(50,Sc(p.buttonSize)));int gap=diam/2+56;
   radius=Math.Min(Math.Min(area.Width,area.Height)/2-gap,Math.Max(RingBase(p.ringRadius,uiPx,followSize),Math.Max((int)(160*p.ScalePet)+diam/2+12,(int)(2.34*diam))));
   mid=radius+gap;side=2*mid;span=p.speed/1000.0;
   int dy=p.FootY-(int)(159*p.ScalePet);
   int cx=Math.Max(area.Left+mid,Math.Min(area.Right-mid,p.Left+160));
   int cy=Math.Max(area.Top+mid,Math.Min(area.Bottom-mid,p.Top+dy));
   target=new Point(cx-160,cy-dy);
   FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;ShowInTaskbar=false;TopMost=true;
   Bounds=new Rectangle(cx-mid,cy-mid,side,side);
   IntPtr ptr;canvas=CreateCompatibleDC(IntPtr.Zero);surface=CreateDIBSection(canvas,new[]{40,side,-side,0x200001,0,0,0,0,0,0,0},0,out ptr,IntPtr.Zero,0);
   saved=SelectObject(canvas,surface);bmp=new Bitmap(side,side,side*4,PixelFormat.Format32bppPArgb,ptr);
   pulse.Tick+=delegate{Step();};
   MouseDown+=(s,e)=>{if(e.Button==MouseButtons.Right)Fold(null);else if(e.Button==MouseButtons.Left){left=true;Pick(Hit(Cursor.Position,false));}};
   born=p.Now;LayoutItems(-1,0);
  }
  public void Start(){pulse.Start();Step();}
  void Add(string title,Action action){titles.Add(title);links.Add(action);}
  void LayoutItems(int category,int index){
   group=category;page=index;hot=-1;prior=-2;began=p.Now;Array.Clear(warm,0,warm.Length);
   centers.Clear();angles.Clear();titles.Clear();links.Clear();
   if(group<0){
    for(int i=0;i<RootCount;i++){
     int j=i;
     Add(wheelNames[Slot(i)],delegate{Root(j);});
    }
    Add(home==0?"下页":"上页",delegate{home=1-home;LayoutItems(-1,0);});
   }else{
    if(group==0){
     Add("摸头",delegate{Fold(delegate{p.StrokeFromMenu();});});
     Add("夸夸我",delegate{Fold(delegate{p.Command("夸夸我");});});
     Add("捉弄",delegate{Fold(delegate{p.Protest(p.Now);p.angry=p.Now;p.Say(2,p.Now);});});
     Add("和好",delegate{Fold(delegate{p.lastProtest=p.angry=-20;p.joy=p.Now;p.Say(14,p.Now);});});
    }
    if(group==1||group==2){
     var sub=(ToolStripMenuItem)p.ContextMenuStrip.Items[group==1?"chat":"acts"];
     string[] brief=group==1?new[]{"你是谁","怕鬼吗","想吃啥","陪陪我","夸夸我","出发吧","晚安","玩笑","心事","运动","童谣","神刀","道歉","下次见","提醒"}:
      new[]{"挥手",p.Signature,p.Secondary,"闹别扭","蚊香眼","得意","委屈","半睁眼","害羞","惊讶","探头"};
     for(int i=page*6;i<Math.Min(brief.Length,page*6+6);i++){
      ToolStripItem command=sub.DropDownItems[i+(group==1?1:0)];
      Add(brief[i],delegate{Fold(delegate{command.PerformClick();});});
     }
     Add("下页",delegate{LayoutItems(group,(page+1)%((brief.Length+5)/6));});
    }
    if(group==3){
     string[] labels={"固定","自由","跟窗口","任务栏","坐下"};
     string[] full={"固定陪伴","自由活动","跟随窗口上沿","停在任务栏上方","坐下晃腿"};
     for(int i=0;i<labels.Length;i++){string cmd=full[i];Add(labels[i],delegate{Fold(delegate{p.Command(cmd);});});}
    }
    if(group==5){
     Add(p.track.playing?"暂停":"播放",delegate{Fold(delegate{p.MediaCommand(0);});});
     Add("下一首",delegate{Fold(delegate{p.MediaCommand(1);});});
     Add("音量＋",delegate{Fold(delegate{p.MediaCommand(3,Math.Min(100,p.track.level+5));});});
     Add("卡片",delegate{Fold(delegate{p.ShowMusic(false);});});
     Add("播放器",delegate{Fold(delegate{p.MediaCommand(6);});});
     Add("音量－",delegate{Fold(delegate{p.MediaCommand(3,Math.Max(0,p.track.level-5));});});
     Add("上一首",delegate{Fold(delegate{p.MediaCommand(-1);});});
    }
    if(group==6){
     Add("换装",delegate{LayoutItems(8,0);});
     Add("打盹",delegate{Fold(delegate{p.Command("打个盹");});});
     Add("唤醒",delegate{Fold(delegate{p.Command("回到待机");});});
     Add(p.Signature,delegate{Fold(delegate{p.Command(p.Signature);});});
    }
    if(group==8){for(int i=0;i<=Clothes.Length;i++){int n=i;Add(n==Clothes.Length?"随机":Clothes[n],delegate{Fold(delegate{p.Dress(n);});});}}
    if(group==7){for(int i=0;i<3;i++){int n=i;Add(new[]{"布丁","点心","便当"}[i],delegate{Fold(delegate{p.Feed(n);});});}}
    Add("返回",delegate{LayoutItems(group==8?6:-1,0);});
   }
   for(int i=0;i<titles.Count;i++){
    bool fan=Fan;
    double a=group<0?(i==RootCount?StepAngle/2:i*StepAngle):fan?sector*StepAngle+(i==titles.Count-1?Math.PI:(i-(titles.Count-2)*.5)*.61):i*2*Math.PI/titles.Count;
    int dist=radius+(group<0&&i==RootCount?40:0)+(fan&&i<titles.Count-1?30:0);angles.Add(a);centers.Add(new PointF(mid+(float)Math.Sin(a)*dist,mid-(float)Math.Cos(a)*dist));
   }
  }
  int Hit(Point screen,bool gesture){
   Point start=gesture?initial:new Point(Left+mid,Top+mid);
   double x=screen.X-start.X,y=screen.Y-start.Y,d=Math.Sqrt(x*x+y*y);
   if(gesture&&d<24)return -1;
   if(!gesture){
    for(int i=0;i<centers.Count;i++){
     double dx=x+mid-centers[i].X,dy=y+mid-centers[i].Y;
     if(dx*dx+dy*dy<diam*diam*.43)return i;
    }
    return -1;
   }
   int result=-1;double best=gesture?.93:.0;
   for(int i=0;i<angles.Count;i++){
    double score=(x*Math.Sin(angles[i])-y*Math.Cos(angles[i]))/Math.Max(1,d);
    if(score>best&&(gesture||2*radius*radius*(1-score)<diam*diam*.45)){result=i;best=score;}
   }return result;
  }
  public void RightUp(Point pt){
   if(!held||closing)return;held=false;
   if(p.Now-born>=.23){int n=Hit(pt,true);if(n>=0)Pick(n);}
  }
  void Pick(int n){if(closing)return;if(n<0)Fold(null);else links[n]();}
  public void Fold(Action done){
   if(closing)return;closing=true;closed=p.Now;after=done;hot=-1;
  }
  public void Finish(bool execute=true){
   pulse.Stop();p.Location=origin;p.wheel=null;p.resume=p.Now+1;p.touched=p.Now;
   Hide();Dispose();if(execute&&after!=null)after();
  }
  public int Preview(int current){
   if(group!=-1||hot<0||closing||p.Now-changed<.22||p.sleeping)return current;
   switch(Slot(hot)){case 0:return 6;case 2:return 12;case 5:return 4;case 6:return 10;case 7:return 12;default:return current;}
  }
  static Point Interpolate(Point a,Point b,double w){return new Point((int)Math.Round(a.X+(b.X-a.X)*w),(int)Math.Round(a.Y+(b.Y-a.Y)*w));}
  void Step(){
   double t=p.Now;
   if(closing&&t-closed>=span*.64){Finish();return;}
   double enter=Smooth((t-born)/(.64*span)),exit=closing?Smooth((t-closed)/(.64*span)):0;
   var pos=Interpolate(origin,target,enter*(1-exit));
   if(p.Location!=pos)p.Location=pos;
   var pt=Cursor.Position;
   if(!testing&&!closing){
    if(held&&(GetAsyncKeyState(2)&0x8000)==0)RightUp(pt);
    bool down=(GetAsyncKeyState(1)&0x8000)!=0;
    if((GetAsyncKeyState(27)&0x8000)!=0||(!held&&(GetAsyncKeyState(2)&0x8000)!=0)||(down&&!left&&Hit(pt,false)<0))Fold(null);
    left=down;
   }
   bool gesture=held&&t-born>.23;
   hot=closing?-1:Hit(pt,gesture);
   if(hot!=prior){prior=hot;changed=t;}
   double phase=Clamp((t-began)/span);
   if(phase>=1&&!opening&&!closing&&t-changed>.24)return;
   opening=phase<1;
   for(int i=0;i<titles.Count;i++)warm[i]+=(float)(((i==hot?1:0)-warm[i])*.34);
   PaintWheel(phase,exit);
   Point zero=Point.Empty,dst=Location;Size size=Size;
   int blend=0x1000000|((int)(255*Clamp(phase*3)*(1-exit))<<16);
   UpdateLayeredWindow(Handle,IntPtr.Zero,ref dst,ref size,canvas,ref zero,0,ref blend,2);
  }
  void PaintWheel(double phase,double exit){
   using(var g=Graphics.FromImage(bmp)){
    g.Clear(Color.Transparent);g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
    float radiusNow=(float)(radius*(.73+.27*Smooth(phase*2))*(1-exit*.45));
    float sweep=(float)(360*Smooth(phase*1.5)*(1-exit));
    using(var rim=new Pen(Gold,1.75f))using(var glow=new Pen(Color.FromArgb(220,255,243,201),1)){
     foreach(float r in new[]{radiusNow-3,radiusNow+3}){
      g.DrawArc(rim,mid-r,mid-r,r*2,r*2,-90,sweep);g.DrawArc(glow,mid-r+1,mid-r+1,r*2-2,r*2-2,-90,sweep);
     }
    }
    if(Fan){
     float radial=radiusNow+30;
     float angle=(float)(angles[0]*180/Math.PI)-90;
     using(var arc=new Pen(Color.FromArgb(242,200,137),2.4f))g.DrawArc(arc,mid-radial,mid-radial,radial*2,radial*2,angle,(float)(34.95*(titles.Count-2)*phase));
    }
    if(phase<1&&exit==0){
     using(var petal=new SolidBrush(Color.FromArgb((int)(200*Math.Sin(Math.PI*phase)),255,192,209)))
     for(int i=0;i<12;i++){
      var state=g.Save();g.TranslateTransform(mid,mid);g.RotateTransform((float)(30*i+phase*31));g.TranslateTransform(0,-radiusNow*(float)(.7+phase*.52));g.RotateTransform(i*76);g.FillEllipse(petal,-2,-5,4,10);g.Restore(state);
     }
    }
    float spacing=group<0?360f/RootCount:45f;
    for(int j=0;(j+.5f)*spacing<sweep;j++){
     var state=g.Save();g.TranslateTransform(mid,mid);g.RotateTransform(spacing*(j+.5f));g.TranslateTransform(0,-radiusNow);
     if(j%4==3){
      using(var ribbon=new Pen(Rose,2)){
       g.DrawBezier(ribbon,0,0,-22,-16,-19,7,0,0);g.DrawBezier(ribbon,0,0,19,-16,19,7,0,0);
       g.DrawLine(ribbon,0,0,-4,15);g.DrawLine(ribbon,0,0,5,12);
      }
     }else if(j%2==0)Blossom(g,0,0,1.28f);else{g.RotateTransform(45);g.FillRectangle(Brushes.PaleGoldenrod,-3,-3,6,6);}
     g.Restore(state);
    }
    for(int i=0;i<titles.Count;i++){
     double f=Clamp(phase*1.52-i*.062),a=angles[i]-.45*(1-f)-exit*.38;
     if(f<=0)continue;
     double rr=((radius+(group<0&&i==RootCount?40:0)+(Fan&&i<titles.Count-1?30:0))*(.37+.63*(1-Math.Pow(1-f,3))+.046*Math.Sin(f*Math.PI*2)*f)+warm[i]*5)*(1-.6*exit);
     float x=mid+(float)(Math.Sin(a)*rr),y=mid-(float)(Math.Cos(a)*rr);
     bool marked=(group==3&&i==(p.free?1:0))||(group==8&&i==p.outfit);
     Medallion(g,x,y,(float)(diam*(group==-1?(i==RootCount?.77:1):.93)*(.6+.4*f)*(1+.15*warm[i])*(1-exit*.6)),group<0&&Slot(i)<8?Slot(i):-1,titles[i],warm[i],marked);
    }
    if(hot>=0&&phase>.7&&group<0){
     var c=centers[hot];Hint(g,titles[hot],c.X+(Math.Abs(c.X-mid)<1?0:Math.Sign(c.X-mid)*57),c.Y+(Math.Abs(c.Y-mid)<1?-50:Math.Sign(c.Y-mid)*44),side);
    }
   }
  }
  public void Verify(bool screenshot){
   held=false;
   var work=Screen.FromPoint(initial).WorkingArea;
   if(!work.Contains(Bounds))throw new Exception("wheel edge");
   for(int i=0;i<8;i++){
    var c=centers[i];
    if(Hit(new Point(Left+(int)c.X,Top+(int)c.Y),false)!=i)throw new Exception("hit");
    if(Hit(new Point(initial.X+(int)(c.X-mid),initial.Y+(int)(c.Y-mid)),true)!=i)throw new Exception("gesture");
   }
   Pick(8);if(home!=1||titles[0]!="计时")throw new Exception("second page");
   if(screenshot){PaintWheel(1,0);bmp.Save("ring2.png",ImageFormat.Png);}
   if(titles.Count!=7||titles.Contains("换装")||titles.Contains("打盹"))throw new Exception("duplicate shortcut");
   for(int i=0;i<centers.Count;i++)if(Hit(new Point(Left+(int)centers[i].X,Top+(int)centers[i].Y),false)!=i)throw new Exception("page 2 hit");
   Pick(6);if(home!=0)throw new Exception("first page");
   for(int j=0;j<8;j++){
    sector=j;if(j==4)continue;
    LayoutItems(j,0);
    for(int k=0;k<centers.Count;k++){var pos=centers[k];if(Hit(new Point(Left+(int)pos.X,Top+(int)pos.Y),false)!=k)throw new Exception("sub item");}if(titles.Count<3||titles.Count>8)throw new Exception("count");
    if(j==6){links[0]();if(group!=8||titles.Count!=6)throw new Exception("wardrobe");links[5]();}
    if(j==1||j==2){
     links[links.Count-2]();if(page!=1)throw new Exception("next");
     if(j==1){links[links.Count-2]();if(page!=2)throw new Exception("last");}
    }
    links[links.Count-1]();if(group!=-1)throw new Exception("back");
   }
   if(screenshot){
    p.Render(12,0);
    using(var all=new Bitmap(side*2,side,PixelFormat.Format32bppPArgb))
    using(var g=Graphics.FromImage(all))
    using(var pet=new Bitmap(W,H,W*4,PixelFormat.Format32bppPArgb,p.bits))
    using(var bg=new LinearGradientBrush(new Point(0,0),new Point(0,side),Color.FromArgb(92,99,146),Color.FromArgb(206,161,175))){
     g.FillRectangle(bg,0,0,all.Width,all.Height);
     for(int j=0;j<2;j++){
      if(j==1)LayoutItems(5,0);
      hot=1;warm[1]=1;PaintWheel(1,0);
      g.DrawImageUnscaled(pet,side*j+mid-160,mid-p.FootY+(int)(159*p.ScalePet));
      g.DrawImageUnscaled(bmp,side*j,0);
     }
     all.Save("ring14.png",ImageFormat.Png);
    }
   }
   LayoutItems(-1,0);
   p.agenda.Swap(0,8);LayoutItems(-1,0);Pick(8);Pick(0);if(group!=0)throw new Exception("reorder");p.agenda.Swap(0,8);home=0;LayoutItems(-1,0);
   Pick(0);if(group!=0)throw new Exception("open interaction");
   Pick(0);Finish();
  }
  protected override void Dispose(bool disposing){
   if(disposing&&canvas!=IntPtr.Zero){pulse.Dispose();bmp.Dispose();SelectObject(canvas,saved);DeleteObject(surface);DeleteDC(canvas);canvas=IntPtr.Zero;}
   base.Dispose(disposing);
  }
 }
}
partial class Pet {
 void VerifyMenu(){
  var a=Screen.PrimaryScreen.WorkingArea;
  Show();timer.Stop();paused=false;duration=0;
  for(int j=0;j<4;j++){
   zoom=j==0?75:100;
   Point pt=new Point((j&1)==0?a.Left+80:a.Right-80,j<2?a.Top+70:a.Bottom-70);
   Location=new Point(pt.X-160,pt.Y-240);Point back=Location;
   OpenWheel(pt);wheel.Verify(j==0);
   if(Location!=back||MenuActive)throw new Exception("return");
   if(j==0){
    Dress(1);if(outfit!=1)throw new Exception("outfit");Dress(0);
    Command("挥手");if(action!=17)throw new Exception("wave");
    Command("坐下晃腿");if(!sit)throw new Exception("sit");Command("回到待机");if(sit)throw new Exception("stand");
    Feed(0);if(line!=Chinese("M111_美食"))throw new Exception("pudding");
    Command("视线跟随");if(follow)throw new Exception("tracking");Command("视线跟随");
    Command("夸夸我");if(!pools[31].Contains(lastSpoken))throw new Exception("praise");
   }
  }
  zoom=75;ShowPanel();panel.Close();Visibility();if(Visible)throw new Exception("hide");Visibility();if(!Visible)throw new Exception("show");timer.Stop();Hide();
 }
}











