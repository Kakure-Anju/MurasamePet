using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Diagnostics;

partial class Pet : Form {
 [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
 [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr h,IntPtr dst,ref Point pos,ref Size size,IntPtr src,ref Point origin,uint key,ref int blend,int flags);
 [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
 [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
 [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
 [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
 [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr dc,int[] info,int usage,out IntPtr data,IntPtr section,int offset);
 protected override CreateParams CreateParams {get{var p=base.CreateParams;p.ExStyle|=0x8080080;return p;}}
 protected override bool ShowWithoutActivation {get{return true;}}
 const int W=320,H=432;
 IntPtr dc,dib,old,bits;
 int[][] frames=new int[23][];
 Timer timer=new Timer{Interval=32};
 Stopwatch watch=new Stopwatch();
 Random rng=new Random();
 double changeAt=-10,next=2,gx,gy;
 bool drag,follow=true,hover;
 Point grab;
 static double Bell(double x,double y){return Math.Exp(-x*x-y*y);}
 static double Clamp(double x){return Math.Max(0,Math.Min(1,x));}
 static void Eye(Graphics g,bool right,float f){
   // Coordinates local to the face. The upper lash sweeps down over the iris.
   var state=g.Save();
   g.TranslateTransform(360,260);
   if(right){using(var mirror=new Matrix(-1,.14f,0,1,312,-38))g.MultiplyTransform(mirror);}
   var path=new GraphicsPath();
   path.AddBezier(63,68,78,56,115,51,131,79);
   float y=76+f*34;
   path.AddBezier(131,79,134,87,132,y,128,y);
   path.AddBezier(128,y,113,y+8*f,83,y+4*f,68,73+f*21);
   path.CloseFigure();
   using(var brush=new LinearGradientBrush(new Point(90,60),new Point(90,118),Color.FromArgb(251,209,193),Color.FromArgb(255,237,224)))g.FillPath(brush,path);
   if(f==1){
     using(var brush=new SolidBrush(Color.FromArgb(255,234,220)))g.FillEllipse(brush,84,94,48,20);
   }
   using(var pen=new Pen(Color.FromArgb(73,29,44),5)){
    g.DrawBezier(pen,66,72+f*22,82,y-14+f*31,112,y-10+f*18,129,y-1-f*6);
   }
   path.Dispose();g.Restore(state);
 }
 static Bitmap Source(int k){
   
   using(var stream=typeof(Pet).Assembly.GetManifestResourceStream("pet"))
   using(var img=new Bitmap(stream))return DrawFace(k,0,img);
 }
 static Bitmap DrawFace(int k,int suit,Bitmap img){
   var b=new Bitmap(1024,1536,PixelFormat.Format32bppPArgb);
   using(var g=Graphics.FromImage(b)){
     g.DrawImageUnscaled(img,0,0);if(suit==1){g.TranslateTransform(89,-49);g.ScaleTransform(.45f,.5f);}if(suit==2)g.TranslateTransform(0,-65);if(suit==3){g.TranslateTransform(47,-42);g.ScaleTransform(.91f,1f);}g.SmoothingMode=SmoothingMode.AntiAlias;
     if(k>=8)Face(g,k);else if(k==6||k==7){
      if(k==6){Eye(g,false,1);Eye(g,true,1);}
      using(var blush=new SolidBrush(Color.FromArgb(96,252,103,121))){
       g.FillEllipse(blush,447,374,38,13);g.FillEllipse(blush,565,355,35,12);
      }
      if(k==7){
       using(var skin=new SolidBrush(Color.FromArgb(255,236,225)))g.FillEllipse(skin,514,380,36,19);
       using(var lip=new Pen(Color.FromArgb(133,55,66),4))g.DrawBezier(lip,519,396,522,383,538,382,544,391);
      }
     }else if(k==5){using(var skin=new SolidBrush(Color.FromArgb(255,236,225)))g.FillEllipse(skin,515,380,34,18);using(var lip=new SolidBrush(Color.FromArgb(156,65,75)))g.FillEllipse(lip,522,377,19,23);using(var tongue=new SolidBrush(Color.FromArgb(255,155,149)))g.FillEllipse(tongue,525,390,13,8);}else if(k>0){Eye(g,false,k/4f);Eye(g,true,k/4f);}
   }return b;
 }
 void LoadArt(){
   for(int k=0;k<14;k++){
    using(var src=Source(k))
    using(var b=new Bitmap(W,H,PixelFormat.Format32bppPArgb)){
     using(var g=Graphics.FromImage(b)){
      g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.Half;
      g.DrawImage(src,P+16,P+9,224,336);
     }
     var data=b.LockBits(new Rectangle(0,0,W,H),ImageLockMode.ReadOnly,b.PixelFormat);
     int[] a=frames[k]=new int[W*H];Marshal.Copy(data.Scan0,a,0,a.Length);b.UnlockBits(data);
     for(int i=0;i<a.Length;i++)if((uint)a[i]>>24<10)a[i]=0;
    }
   }
 }
 struct Offset{public double x,y;}
 const int P=32,Stride=W/4+1;
 double bank,carry,wind,angle,angularSpeed,stamp,launch,land,kick,drop,cs=1,sn,center;
 double grabTime;
 Point previous;
 static double Smooth(double x){x=Clamp(x);return x*x*(3-2*x);}
 void Pose(double t,Point cursor){
   double dt=Math.Max(.001,Math.Min(.05,t-stamp));stamp=t;
   double f=duration>0?Clamp((t-start)/duration):0;
   double dir=Math.Sign(to.X-from.X);
   bool flying=free&&duration>0&&start!=settle;
   double drive=flying?dir*Smooth(f/.24)*Smooth((1-f)/.21):0;
   launch=flying?Math.Sin(Math.PI*Clamp(f/.15)):0;
   land=flying?Math.Sin(Math.PI*Clamp((f-.88)/.12)):0;
   bank+=(drive-bank)*(1-Math.Exp(-dt*13));
   wind+=(bank-wind)*(1-Math.Exp(-dt*6));
   Shake(cursor.X-previous.X,t);double vx=Math.Max(-1,Math.Min(1,(cursor.X-previous.X)/(dt*720)));
   double vy=Math.Max(-1,Math.Min(1,(cursor.Y-previous.Y)/(dt*850)));previous=cursor;tension+=((drag?-vy*6:0)-tension)*(1-Math.Exp(-dt*12));
   double target=drag?vx*.161:0;
   angularSpeed+=((target-angle)*79-angularSpeed*7.8)*dt;
   angle+=angularSpeed*dt;
   double age=t-grabTime;
   carry=drag?Smooth(age/.14):drop*(1-Smooth((t-settle)/.44));
   kick=Math.Sin(age*12)*carry;
   double tilt=.195*bank-.09*dir*(launch+land)+angle+.066*carry*Math.Sin(age*6);
   if(sleeping)tilt+=.09+.026*Math.Sin(t*2);if(t-angry<.6)tilt+=.05*Math.Sin((t-angry)*32);if(drag||carry>.35)tilt=Math.Max(-.175,Math.Min(.175,angle+.024*struggle+.017*Math.Sin(age*3.2)+.04*Math.Sin(age*9)*Math.Exp(-age*3)));cs=Math.Cos(tilt);sn=Math.Sin(tilt);
   center=174+(Math.Max(48,Math.Min(210,Logical(grab).Y-P))-174)*carry;
 }
 Offset BaseMotion(double u,double v,double t){
   // Inverse rotation around the upper body or the handhold.
   u-=P;v-=P;
   double bounce=6*(launch+land);
   double rise=carry*(29+3*Math.Sin((t-grabTime)*9));
   double px=u-128,py=v-center+rise-bounce;
   double a=128+px*cs+py*sn,b=center-px*sn+py*cs;
   double x=(a-16)*1024/224,y=(b-9)*1024/224,d=Math.Abs(x-512),side=x<512?-1:1;
   double hair=Clamp((d-220)/130)*Clamp((y-270)/320)*Clamp((1190-y)/220);
   double ribbon=Bell((d-328)/90,(y-490)/144);
   double sleeve=Bell((d-337)/107,(y-974)/160)+Bell((d-292)/92,(y-1260)/180);
   double body=Bell((x-510)/221,(y-483)/245);
   double eye=Bell((x-466)/25,(y-350)/23)+Bell((x-576)/23,(y-328)/23);
   double trail=wind*10+angularSpeed*2;
   double dx=1.6*Math.Sin(t*1.13)+hair*(3.4*Math.Sin(t*1.85-y*.005)+side*1.9*Math.Sin(t*2.4-y*.006)-trail)
     +ribbon*(3*Math.Sin(t*2.5-y*.006)-trail)+sleeve*(side*1.8*Math.Sin(t*1.85-y*.004)-trail*.55)+gx*eye*1.5;
   double dy=6*Math.Sin(t*1.85)*(1-carry)-body*1.45*Math.Sin(t*2.2)+hair*(2*Math.Sin(t*1.85-1.5)-7*Math.Abs(wind)+5*carry)
     +sleeve*(1.6*Math.Sin(t*1.85-1)-5*Math.Abs(wind)+4*carry)+eye*gy*1.05;
   // Stagger the two ankles below the hem, leaving the sword and belt rigid.
   double legs=Smooth((b-224)/66)*Smooth((58-Math.Abs(a-121))/26);
   double split=114-.34*(b-293);double foot=1-2*(1-Smooth((a-split+8)/16))*(1-Smooth((b-308)/14));
   dx+=legs*(foot*(4*carry+1.6*kick)-9*bank+3*kick);
   dy-=legs*(8*carry+foot*6*kick+Math.Abs(bank)*(7-5*foot));
   return new Offset{x=u-a+dx,y=v-b+dy};
 }

 Offset Motion(double u,double v,double t){
  double scale=LandingNow||scene==19?ScalePet:ScalePet*(1-.065*Math.Sin(Math.PI*Clamp((t-changeAt)/.22)));double a=160+(u-160)/scale,b=FootY+(v-FootY)/scale;
  if(peeking){
   double dx=a-160,dy=b-283;
   a=160+dx*peekCos+dy*peekSin;
   b=283-dx*peekSin+dy*peekCos;
  }
  Offset off=Natural(a,b,t);
  off.x+=u-a;off.y+=v-b;return off;
 }
 static uint Mix(uint a,uint b,uint f){
   const uint mask=0xff00ff;
   return ((((a&mask)*(256-f)+(b&mask)*f)>>8)&mask)|((((a>>8)&mask)*(256-f)+((b>>8)&mask)*f)&0xff00ff00);
 }
 Offset[] grid=new Offset[Stride*(H/4+1)];
 unsafe void Render(double t,int blink){scene=blink; if(scene==16||scene==18)SetStride(t); if(outfit<2&&blink==17)SetWave(Math.Sin(t*5));
   for(int j=0;j<=H;j+=4)for(int i=0;i<=W;i+=4)grid[j/4*Stride+i/4]=Motion(i,j,t);
   uint* dst=(uint*)bits;
   fixed(int* raw=outfit>0?CostumePixels(blink,t):frames[blink]){
    uint* a=(uint*)raw;
    for(int y=0;y<H;y++){
     double r=(y%4)*.25;
     for(int x=0;x<W;x+=4){
      int n=y/4*Stride+x/4;
      var p=grid[n];var q=grid[n+Stride];var m=grid[n+1];var l=grid[n+Stride+1];
      double u=p.x+r*(q.x-p.x),v=p.y+r*(q.y-p.y);
      double du=(m.x+r*(l.x-m.x)-u)*.25,dv=(m.y+r*(l.y-m.y)-v)*.25;
      for(int k=0;k<4;k++,u+=du,v+=dv){
       int sx=(int)((x+k-u)*256),sy=(int)((y-v)*256);
       if((uint)sx>=(W-1)*256||(uint)sy>=(H-1)*256){*dst++=0;continue;}
       int z=(sy>>8)*W+(sx>>8);uint f=(uint)(sx&255);
       *dst++=Mix(Mix(a[z],a[z+1],f),Mix(a[z+W],a[z+W+1],f),(uint)(sy&255));
      }
     }
    }
   }
 }
 // Movement uses screen coordinates. Dragging interrupts any current flight.
 bool free,pressed;
 Point lastMouse,from,to;
 double affection=-10,start,duration,resume,stroke,down,settle=-10;
 double Now {get{return watch.Elapsed.TotalSeconds;}}
 static Point Fit(Point p,Rectangle r){
  return new Point(Math.Max(r.Left-P,Math.Min(p.X,r.Right-W+P)),Math.Max(r.Top-P,Math.Min(p.Y,r.Bottom-H+P)));
 }
 void Fly(Point target,double time,double t){
  from=Location;to=target;duration=time;start=t;
 }
 void Advance(double t){
  if(LandingNow){MoveLanding(t);return;}if(peeking||t<actEnd||sit||sleeping||pressed||ContextMenuStrip.Visible)return;
  if(duration>0){
   double f=Clamp((t-start)/duration);
   double w=outfit>=2?RunProgress(f):Smooth((f-.09)/.82);double arc=outfit>=2?0:Math.Sin(w*Math.PI)*Math.Min(46,Math.Max(0,Math.Min(from.Y,to.Y)-Screen.FromPoint(new Point(from.X+W/2,from.Y+H/2)).WorkingArea.Top+P));
   Location=new Point(from.X+(int)Math.Round((to.X-from.X)*w),from.Y+(int)Math.Round((to.Y-from.Y)*w-arc));
   if(f>=1){duration=0;resume=t+4+rng.NextDouble()*7;}
  }else if(free&&t>=resume&&t-affection>1.4){
   var a=Screen.FromControl(this).WorkingArea;
   int direction=Left+W/2<a.Left+a.Width/2?1:-1;
   int x=Left+direction*rng.Next(180,481);
   var dest=Fit(new Point(x,outfit>=2?Top:a.Bottom-H+P-rng.Next(0,85)),a);
   Fly(dest,outfit>=2?Math.Max(1.6,Math.Abs(dest.X-Left)/190.0):Math.Max(2,Math.Abs(dest.X-Left)/85.0),t);
  }
 }
 bool Head(Point p){p=Logical(p);if(scene==15)return p.X>80&&p.X<180&&p.Y>135&&p.Y<230;p.Offset(-P,-P);return p.X>78&&p.X<180&&p.Y>=27&&p.Y<80;}
 void Stroke(Point pt,double t){
  if(t-down>.34)stroke=0;
  stroke+=Math.Min(15,Math.Abs(pt.X-lastMouse.X));
  down=t;
  if(stroke>=52&&t-affection>1.25){bool wasSleeping=sleeping,makeup=t-lastProtest<10;Wake(t);Pat(t);angry=-10;affection=t;stroke=0;if(!wasSleeping&&(makeup||t-lastPat>5)&&(makeup||t>=audioEnd)){Say(makeup?14:pats>1?15:1,t);lastPat=t;}}
 }
 void BeginDrag(Point pt,double t){if(!drag&&Math.Abs(pt.X-grab.X)+Math.Abs(pt.Y-grab.Y)>4){if(peeking)EndPeek(false);Detach();swings=sign=0;angry=-10;taps=0;Say(3,t);angle=angularSpeed=0;previous=samplePoint=Cursor.Position;releaseX=releaseY=0;sampledAt=t;drag=true;grabTime=t;affection=-10;}}
 void Release(){
  if(!pressed)return;
  if(peeking)ReturnPeek(Now);else if(!drag)Tap(Now);waking=false;touched=Now;pressed=false;hover=false;
  if(drag){
   var r=Screen.FromPoint(Cursor.Position).WorkingArea;
   var end=Fit(new Point(Left,Top+(int)(22*ScalePet)),r);
   // Preserve the drop point while the sprite settles.
   
   drop=Smooth((Now-grabTime)/.14);settle=Now;
   int side=DragEdge(Cursor.Position,r);
   if(side==0||!StartPeek(Screen.FromPoint(Cursor.Position),side,end,settle))LandAt(end,settle);
  }
  if(drag&&Now-dizzy<3)dizzy=Now;drag=false;resume=Now+4;
 }
 void Hearts(double age){
  if(age<0||age>1.45)return;
  using(var b=new Bitmap(W,H,W*4,PixelFormat.Format32bppPArgb,bits))
  using(var g=Graphics.FromImage(b))
  using(var shape=new GraphicsPath()){
   g.SmoothingMode=SmoothingMode.AntiAlias;
   shape.AddBezier(0,7,-17,-4,-5,-12,0,-5);
   shape.AddBezier(0,-5,5,-12,17,-4,0,7);
   for(int i=0;i<3;i++){
    double f=(age-i*.16)/1.1;if(f<=0||f>=1)continue;
    int alpha=(int)(255*Clamp((1-f)*3));
    float size=(float)((i==0?1:.7)*Clamp(f*6));
    g.ResetTransform();g.TranslateTransform(160,FootY);g.ScaleTransform((float)ScalePet,(float)ScalePet);g.TranslateTransform(P-160,P-FootY);g.TranslateTransform((float)((i==1?68:185+i*9)+5*Math.Sin(f*5+i)),(float)(68-51*f+i*5));
    g.RotateTransform(i==1?-16:15);g.ScaleTransform(size,size);
    using(var pen=new Pen(Color.FromArgb(alpha,255,248,245),2.5f))
    using(var fill=new SolidBrush(Color.FromArgb(alpha,242,87,130))){
     g.DrawPath(pen,shape);g.FillPath(fill,shape);
    }
   }
  }
 }

 void Tick(){
  PollMusic();
  double t=watch.Elapsed.TotalSeconds,b=t-next;
  FinishNap(t);PollCodex(t);PlayAlert();
  if(LandingNow)MoveLanding(t);else if(peeking)Peek(t);else if(!MenuActive&&!paused&&!GamePaused){Perching(t);Rest(t);Ambient(t);Advance(t);}else if((paused||GamePaused)&&pending>=0&&t>=pending){pending=-1;Respond(0,t);}if(b>.27)next=t+(rng.Next(9)==0?.14:2.4+rng.NextDouble()*3.9);
  int k=b<0||b>.27?0:(int)Math.Round(4*Clamp(Math.Min(b/.095,(.27-b)/.125)));
  var mouse=Cursor.Position;
  double x=follow?(mouse.X-Left-P-130)/145.0:0,y=follow?(mouse.Y-Top-FootY+(FootY-P-83)*ScalePet)/145.0:0;
  if(drag){
   TrackLift(mouse,t);Point pin=Pin();
   double gripEase=Smooth((t-grabTime)/.13);
   int hx=grab.X+(int)Math.Round((pin.X-grab.X)*gripEase);
   int hy=grab.Y+(int)Math.Round((pin.Y-grab.Y)*gripEase);
   Location=new Point(mouse.X-hx,mouse.Y-hy);
  }
  Pose(t,mouse);if(Math.Abs(bank)>.08){x=bank*3;y=-.45;}double len=Math.Sqrt(1+x*x+y*y);
  gx+=(x/len-gx)*.18;gy+=(y/len-gy)*.18;
  int pose=ListenPose(Expression(t,k),t);if(MenuActive)pose=wheel.Preview(pose);pose=AnimatePose(pose,t);if(!LandingNow&&scene!=pose&&scene!=14&&scene!=15&&pose!=14&&pose!=15&&(scene>=14||pose>=14)&&!(outfit>=2&&(scene==16||scene==18||pose==16||pose==18)))changeAt=t;Render(t,pose);Notes(t);Flash(t);Hearts(t-affection);if(!MenuActive)Overlay(t);else HideSubtitle();ClockPaint(t);
  Point pos=Location,zero=Point.Empty;Size sz=new Size(W,H);int blend=0x1000000|(alpha<<16);
  if(!UpdateLayeredWindow(Handle,IntPtr.Zero,ref pos,ref sz,dc,ref zero,0,ref blend,2))throw new Exception("UpdateLayeredWindow failed");
 }
 Pet(){
  Text="Murasame 1.10.1 · 桌面陪伴";FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;
  StartPosition=FormStartPosition.Manual;Size=new Size(W,H);
  var area=Screen.PrimaryScreen.WorkingArea;Location=new Point(area.Right-W+P-18,area.Bottom-H+P);
  LoadArt();LoadPoses();Recall();dc=CreateCompatibleDC(IntPtr.Zero);
  dib=CreateDIBSection(dc,new int[]{40,W,-H,0x200001,0,0,0,0,0,0,0},0,out bits,IntPtr.Zero,0);
  if(dib==IntPtr.Zero)throw new Exception("DIB allocation failed");
  old=SelectObject(dc,dib);
  ReadType();ReadUI();ReadSettings();LoadHistory();var menu=new ContextMenuStrip();
  var item=new ToolStripMenuItem("视线跟随"){Checked=follow,CheckOnClick=true};
  item.CheckedChanged+=delegate{follow=item.Checked;Remember();};menu.Items.Add(item);
  menu.Opening+=delegate{if(peeking)Detach();actEnd=-10;duration=0;resume=Now+1;};
  var move=new ToolStripMenuItem("自由活动"){Checked=free,CheckOnClick=true};
  var stay=new ToolStripMenuItem("固定陪伴"){Checked=!free};
  move.CheckedChanged+=delegate{Detach();free=move.Checked;Remember();stay.Checked=!free;duration=0;resume=Now+.5;if(!testing)OptionalReaction(25,Now);};
  stay.Click+=delegate{move.Checked=false;Detach();Wake(Now);};
  menu.Items.Insert(0,stay);menu.Items.Insert(1,move);menu.Items.Insert(2,new ToolStripSeparator());
  var talk=new ToolStripMenuItem("对话气泡"){Checked=speech,CheckOnClick=true};
  talk.CheckedChanged+=delegate{speech=talk.Checked;SaveSettings();};menu.Items.Add(talk);
  ChatMenu(menu);ControlsMenu(menu,move);menu.Items.Add("动作配音与随机试听…",null,delegate{Choose();});
  menu.Items.Add("打个盹",null,delegate{duration=0;sleeping=true;Say(4,Now);});
  menu.Items.Add("退出丛雨桌宠",null,delegate{Close();});ContextMenuStrip=menu;UpdateOutfit();
  ReadMusic();ReadCompanion();ReadAlerts();if(!testing)agenda=LoadAgenda(agendaPath);InstallTray();menu.Font=FaceFont(uiPx);if(tray!=null)tray.ContextMenuStrip.Font=FaceFont(uiPx);
  MouseDown+=(s,e)=>{
   if(e.Button==MouseButtons.Middle){AbortWheel();if((ModifierKeys&Keys.Alt)!=0)OpenTime(0);else if((ModifierKeys&Keys.Shift)!=0)ToggleQuota();else ToggleMusic();return;}
   if(e.Button==MouseButtons.Right){OpenWheel(Cursor.Position);return;}if(MenuActive){wheel.Fold(null);return;}
   if(e.Button!=MouseButtons.Left)return;
   actEnd=-10;waking=sleeping;Wake(Now);grab=e.Location;pressed=true;Capture=true;hover=Head(grab);duration=0;
   lastMouse=Cursor.Position;stroke=0;
  };
  MouseMove+=(s,e)=>{
   if(MenuActive)return;var pt=Cursor.Position;
   if(pressed){
    BeginDrag(e.Location,Now);
    if(drag)hover=false;
   }else if(!peeking&&Head(e.Location))Stroke(pt,Now);
   else stroke=0;
   lastMouse=pt;
  };
  MouseCaptureChanged+=delegate{if(!Capture)Release();};
  MouseUp+=(s,e)=>{if(e.Button==MouseButtons.Right&&MenuActive)wheel.RightUp(Cursor.Position);else Release();Capture=false;};
  FormClosing+=(sender,e)=>{SaveSteam();normalExit=e.CloseReason==CloseReason.UserClosing;if(host!=null){host.Dispose();host=null;}if(timeForm!=null)timeForm.Close();if(mini!=null)mini.Close();monitor=null;AbortWheel();Remember();};timer.Tick+=delegate{Tick();};
 }
 protected override void OnShown(EventArgs e){base.OnShown(e);watch.Start();StartClock();InitUpdates();if(Visible){Tick();timer.Start();}}
 protected override void Dispose(bool disposing){
  if(disposing){if(subtitle!=null)subtitle.Dispose();if(bubble!=null)bubble.Dispose();Cleanup();timer.Dispose();if(chooser!=null)chooser.Close();Silence();player.Dispose();if(dc!=IntPtr.Zero){SelectObject(dc,old);DeleteObject(dib);DeleteDC(dc);dc=IntPtr.Zero;}}
  base.Dispose(disposing);
 }
 [STAThread] static void Main(string[] args){
  SetProcessDPIAware();Application.EnableVisualStyles();
  if(args.Length==1&&args[0]=="test"){testing=true;
   foreach(var file in System.IO.Directory.GetFiles(Library,"*.wav")){double len;using(var stream=new System.IO.MemoryStream(Sample(System.IO.Path.GetFileNameWithoutExtension(file),28,out len)))using(var sound=new System.Media.SoundPlayer(stream)){sound.Load();}if(len<=0)throw new Exception("sample");}
   using(var p=new Pet()){
    var stop=new Timer{Interval=900};stop.Tick+=delegate{stop.Stop();p.Hide();Application.ExitThread();};stop.Start();Settings=System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,Guid.NewGuid().ToString()+".ini");p.volume=0;p.Show();p.TestGaming();p.TestSteam();p.CheckLanding();p.Updates();
    if(p.captions.Count==0||p.captions.Count!=System.IO.Directory.GetFiles(Library,"*.wav").Length)throw new Exception("Voice and subtitle counts differ");
    foreach(var pair in p.captions){
     double seconds;Sample(pair.Key,0,out seconds);
     p.Play(pair.Key,false,1);
     if(p.line!=pair.Value||p.until<1+seconds)throw new Exception("subtitle "+pair.Key);
     p.Overlay(1.1);
    }
    using(var speechCheck=new SpeechBox()){
     if(!p.captions.ContainsKey("M025_报幕"))throw new Exception("caption");
     p.Play("M025_报幕",false,1);p.Overlay(1.1);
     if(String.Concat(p.wrapped)!=p.line)throw new Exception("wrap");
     speechCheck.Display(p,p.wrapped,p.bubbleWidth,(int)Math.Ceiling(talkPx*1.29));Shot(speechCheck,"subtitle");
    }
    if(RingBase(188,18,true)!=226||RingBase(188,24,true)!=301||RingBase(188,24,false)!=188)throw new Exception("radius");
    p.Silence();p.Say(0,3);p.Rest(3.5);
    if(p.line!=p.Chinese(p.lastSpoken))throw new Exception("single");p.VerifyCoverage();p.VerifyLists();p.Choose();p.chooser.Close();p.SaveSettings();p.volume=99;p.ReadSettings();if(p.volume!=0)throw new Exception("save");System.IO.File.Delete(Settings);((ToolStripMenuItem)p.ContextMenuStrip.Items[1]).PerformClick();p.Advance(p.Now+1);p.Advance(p.Now+12);if(p.Location!=p.to||p.duration!=0)throw new Exception("flight");((ToolStripMenuItem)p.ContextMenuStrip.Items[0]).PerformClick();if(p.free)throw new Exception("mode");p.Fly(new Point(60,80),3,0);p.OnMouseDown(new MouseEventArgs(MouseButtons.Left,1,160,90,0));if(p.duration!=0)throw new Exception("interrupt");p.BeginDrag(new Point(180,90),p.Now-.3);p.Pose(p.Now,Cursor.Position);if(!p.drag||p.carry<.99)throw new Exception("lift");p.OnMouseUp(new MouseEventArgs(MouseButtons.Left,1,180,90,0));p.Pose(p.Now+.7,Cursor.Position);if(p.carry!=0)throw new Exception("settle");p.Advance(p.Now+2);if(p.drag||p.duration!=0)throw new Exception("release");for(int j=0;j<6;j++)p.Stroke(new Point(90,50),15);if(p.affection!=15)throw new Exception("stroke");p.affection=-10;Application.Run();p.timer.Stop();stop.Dispose();p.VerifyLife();p.VerifyMenu();p.VerifyWardrobe();p.TestMusic();p.TestCompanion();p.TestTime();
    using(var b=new Bitmap(W*3,H))using(var g=Graphics.FromImage(b)){
     for(int i=0;i<3;i++){
      p.lastProtest=-20;p.protests=0;p.speech=true;p.touched=15;p.angry=-10;p.sleeping=false;
      if(i==0){p.Say(1,20);p.Render(20,6);p.Hearts(.5);}
      if(i==1){p.Tap(19.2);p.Tap(19.5);p.Tap(19.9);if(p.angry<19)throw new Exception("anger");p.Render(20,7);}
      if(i==2){p.Rest(120);if(!p.sleeping)throw new Exception("nap");p.Say(5,120);p.sleeping=false;p.Render(120,0);}
      p.Overlay(i==2?120:20);
      using(var f=new Bitmap(W,H,W*4,PixelFormat.Format32bppPArgb,p.bits))g.DrawImageUnscaled(f,i*W,0);
     }b.Save("preview-life.png",ImageFormat.Png);
    }
   }return;
  }
  if(args.Length>0&&args[0]=="--install"){PetPackages.Worker(args);return;}
  if(args.Length==2&&args[0]=="--ready")readyToken=args[1];
  RunDesktop(args);
 }
}





























































