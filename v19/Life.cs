using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;
partial class Pet {
 static bool testing;
 readonly string stateFile=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"companion.ini");
 double actStart=-10,actEnd=-10;int action;
 double tension;Point Pin(){return new Point((int)Math.Round(160+13*ScalePet),(int)Math.Round(FootY+(70-FootY)*ScalePet));}
 int bond=30,pats,protests,swings,sign,scene;
 double dizzy=-10,lastTurn=-10,lastGain=-10,joy=-10,lastProtest=-20;
 bool sit,automatic=true;
 int zoom=100;
 double ScalePet {get{return zoom*.01;}}
 int FootY {get{return 376;}}
 Point Logical(Point v){
   return new Point((int)(160+(v.X-160)/ScalePet),(int)(FootY+(v.Y-FootY)/ScalePet));
 }
 void Remember(){
  if(testing||peeking)return;
  try{File.WriteAllLines(stateFile,new[]{bond.ToString(),zoom.ToString(),outfit.ToString(),free.ToString(),follow.ToString(),automatic.ToString(),Left.ToString(),Top.ToString(),timer.Interval.ToString()});}
  catch(IOException){}catch(UnauthorizedAccessException){}
 }
 void Recall(){
  if(testing||!File.Exists(stateFile))return;
  try{
   var a=File.ReadAllLines(stateFile);if(a.Length!=9)return;
   int[] z=Array.ConvertAll(new[]{a[0],a[1],a[6],a[7],a[8]},int.Parse);
   bond=Math.Max(0,Math.Min(100,z[0]));zoom=Math.Max(60,Math.Min(100,z[1]));
   outfit=ReadOutfit(a[2]);free=a[3]=="True";follow=a[4]=="True";automatic=a[5]=="True";
   Point pt=new Point(z[2],z[3]);Location=Fit(pt,Screen.FromPoint(new Point(pt.X+160,pt.Y+215)).WorkingArea);
   timer.Interval=z[4]==65?65:32;
  }catch(IOException){}catch(UnauthorizedAccessException){}catch(FormatException){}catch(OverflowException){}
 }
 void Pat(double t){
  pats=t-affection<5?pats+1:1;protests=0;lastProtest=-20;dizzy=-10;joy=-10;
  if(t-lastGain>6){bond=Math.Min(100,bond+1);lastGain=t;Remember();}
 }
 void Protest(double t){
  protests=t-lastProtest<13?protests+1:1;lastProtest=t;pats=0;joy=-10;
  if(protests==1){bond=Math.Max(0,bond-1);Remember();}
 }
 void Shake(double dx,double t){
  if(!drag||Math.Abs(dx)<12)return;
  if(t-lastTurn>.53)swings=sign=0;
  if(Math.Sign(dx)!=sign){sign=Math.Sign(dx);swings++;lastTurn=t;}
  if(swings>=4){dizzy=t;swings=0;}
 }
 int Expression(double t,int blink){
  if(peeking)return blink;if(drag||carry>.35)return 19;if(t-dizzy<3)return 8;

  if(sleeping)return 15;
  if(t-lastProtest<5&&protests>=3)return t-lastProtest<1.4?11:22;
  if(t-lastProtest<4&&protests>=2)return 9;
  if(t-angry<2)return 7;
  if(t-affection<2)return pats>=2?10:6;
  if(t<actEnd)return action;if(hover&&duration==0&&!sit&&scene!=14)return 4;
  if(t-joy<1.6)return 12;
  if(duration>0&&start!=settle&&Math.Abs(bank)>.24)return bank>0?16:18;
  if(Listening)return sit?14:blink;
  if(automatic&&!testing&&t<3&&DateTime.Now.Hour<5&&touched==0)return 13;
  if(outfit>0&&automatic&&!sit&&!pressed&&duration==0&&t-touched>13&&t-touched<(outfit==2?20:16))return 21;if(automatic&&!sit&&t-touched>76&&t-touched<=80&&duration==0&&!pressed)return 20;
  if(automatic&&!sit&&t-touched>80&&duration==0&&!pressed)return 13;
  if(!pressed&&duration==0&&(sit||(automatic&&!free&&t-touched>28&&t-touched<69)))return 14;
  return blink;
 }
 static void Face(Graphics g,int k){
  using(var ink=new Pen(Color.FromArgb(79,31,58),6))
  using(var rose=new Pen(Color.FromArgb(229,103,119),3))
  using(var skin=new SolidBrush(Color.FromArgb(255,235,222))){
   ink.StartCap=ink.EndCap=LineCap.Round;
   if(k==8||k==11||k==12)g.FillEllipse(skin,513,381,37,18);
   if(k==9||k==13){Eye(g,false,k==9?.48f:.72f);Eye(g,true,k==9?.48f:.72f);}
   if(k==10||k==12){Eye(g,false,1);Eye(g,true,1);}
   for(int i=0;i<2;i++){
    int x=i==0?465:575,y=i==0?350:328;
    if(k==8){
     g.FillEllipse(skin,x-25,y-23,51,47);
     var pts=new PointF[66];
     for(int n=0;n<66;n++){double u=n*.22;pts[n]=new PointF(x+(float)(u*1.42*Math.Cos(u)),y+(float)(u*1.42*Math.Sin(u)));}
     g.DrawLines(ink,pts);
    }
    if(k==10||k==12){
     using(var flush=new SolidBrush(Color.FromArgb(k==10?132:70,255,106,120)))g.FillEllipse(flush,x-21,y+21,42,17);
     for(int n=-1;n<=1;n++)g.DrawLine(rose,x+n*9+3,y+23,x+n*9-2,y+32);
    }
    if(k==11){
     int a=x+(i==0?-14:15);
     g.FillEllipse(Brushes.White,a-10,y+10,20,10);g.FillEllipse(Brushes.LightSkyBlue,a-5,y+18,10,15);
    }
   }
   if(k==11||k==8)g.DrawBezier(ink,521,395,526,384,536,385,543,391);
   if(k==12){g.FillEllipse(Brushes.IndianRed,518,381,27,18);g.FillEllipse(Brushes.LightPink,521,389,21,10);}
  }
 }
 void LoadPoses(){
  using(var stream=typeof(Pet).Assembly.GetManifestResourceStream("poses"))
  using(var sheet=new Bitmap(stream)){
   using(var extraStream=typeof(Pet).Assembly.GetManifestResourceStream("extras"))
   using(var extra=new Bitmap(extraStream))for(int k=14;k<=22;k++){
    int n=k>=19?k-19:k==18?2:k-14;
    using(var b=new Bitmap(W,H,PixelFormat.Format32bppPArgb)){
     using(var g=Graphics.FromImage(b)){
      g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.Half;
      int size=k>=19?(k==21?282:310):n==1?300:n==2?308:316;
      int y=k>=19?(k==21?80:62):n==1?115:n==2?56:64;
      if(k==18){g.TranslateTransform(W,0);g.ScaleTransform(-1,1);}
      if(k==19){using(var input=typeof(Pet).Assembly.GetManifestResourceStream("lift"))using(var lift=new Bitmap(input))g.DrawImage(lift,43,42,224,336);}else g.DrawImage(k>=19?extra:sheet,new Rectangle((W-size)/2,y,size,size),new Rectangle((n%2)*627,(n/2)*627,627,627),GraphicsUnit.Pixel);
     }
     var d=b.LockBits(new Rectangle(0,0,W,H),ImageLockMode.ReadOnly,b.PixelFormat);
     if(k==17)BuildWave(sheet);
     int[] a=frames[k]=new int[W*H];Marshal.Copy(d.Scan0,a,0,a.Length);b.UnlockBits(d);
     for(int i=0;i<a.Length;i++)if((uint)a[i]>>24<28)a[i]=0;
    }
   }
  }
 }
 Offset Special(double u,double v,double t){
  double x=u-160,y=v,dx=0,dy=0;
  if(scene==20){
   dy=-9*Smooth((340-v)/215)*(.6+.4*Math.Sin(t*3));
   dx=Math.Sin(t*2)*Smooth((280-v)/160)*5;
  }else if(scene==21){
   double step=Smooth((t-actStart)/.5);
   dx=11-22*step;dy=-14*Math.Sin(step*Math.PI)+Math.Sin(t*4)*3;
  }else if(scene==22){
   dx=3*Math.Sin(t*2);dy=3*Math.Sin(t*3);
  }else if(scene==14){
   return Seated(u,v,t);
  }else if(scene==15){
   dy=-3*Math.Sin(t*1.65)*Smooth((365-y)/100);
   dx=1.3*Math.Sin(t*1.65)*x/110;
  }else if(scene==17){
   dx=1.7*Math.Sin(t*1.4);
   dy=4*Math.Sin(t*1.85);
  }else{
   double behind=Clamp(.5-x*(scene==16?1:-1)/240);
   dy=4*Math.Sin(t*3)+behind*9*Math.Sin(t*4-4*behind);
   dx=behind*4*Math.Sin(t*3.4);
  }
  return new Offset{x=dx,y=dy};
 }
 [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr hwnd,[Out]int[] rect);
 [DllImport("user32.dll")]static extern bool IsIconic(IntPtr hwnd);
 [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr hwnd);
 IntPtr perch;
 double findAt;
 void Detach(){if(peeking)EndPeek(true);perch=IntPtr.Zero;findAt=0;sit=false;}
 void Perching(double t){
  if(findAt>0&&t>=findAt){findAt=0;perch=GetForegroundWindow();if(perch==Handle)perch=IntPtr.Zero;}
  if(perch==IntPtr.Zero)return;
  var r=new int[4];var area=Screen.FromHandle(perch).WorkingArea;
  int seat=FootY-(int)(122*ScalePet);
  if(IsIconic(perch)||!IsWindowVisible(perch)||!GetWindowRect(perch,r)||r[1]-seat<area.Top-P){
   Detach();line="窗顶空间不足，已回到桌面。";until=t+2;return;
  }
  sit=true;duration=0;
  var pos=Fit(new Point(r[0]+(r[2]-r[0])*3/4-160,r[1]-seat),area);
  if(Location!=pos)Location=pos;
 }
 void ControlsMenu(ContextMenuStrip menu,ToolStripMenuItem move){
  var info=new ToolStripMenuItem(){Enabled=false};menu.Items.Add(info);
  menu.Opening+=delegate{info.Text="好感度  "+bond+" / 100     "+(sleeping?"熟睡":Now-dizzy<3?"晕乎乎":Now-lastProtest<5?"闹别扭":Now-affection<3?"开心":bond>=55?"亲近":"自在");};
  menu.Items.Add("坐下晃腿",null,delegate{move.Checked=false;Detach();Wake(Now);sit=true;OptionalReaction(12,Now);});
  menu.Items.Add("回到待机",null,delegate{Detach();Wake(Now);});
  menu.Items.Add("停在任务栏上方",null,delegate{move.Checked=false;Detach();Wake(Now);var a=Screen.FromControl(this).WorkingArea;Location=Fit(new Point(Left,a.Bottom-382),a);sit=true;OptionalReaction(12,Now);Remember();});
  menu.Items.Add("跟随窗口上沿（3 秒后选取前台窗口）",null,delegate{move.Checked=false;Detach();Wake(Now);findAt=Now+3;});
    var acts=new ToolStripMenuItem("动作"){Name="acts"};menu.Items.Add(acts);
  string[] labels={"挥手","伸懒腰","拔刀","背身闹别扭","蚊香眼","得意","委屈","半睁眼","害羞","惊讶"};
  int[] indices={17,20,21,22,8,12,11,9,10,5};
  for(int i=0;i<labels.Length;i++){
   int chosen=indices[i];
   acts.DropDownItems.Add(labels[i],null,delegate{
    Detach();Wake(Now);lastProtest=dizzy=affection=joy=angry=-10;
    if(outfit==0||(chosen!=20&&chosen!=21))VoicePose(chosen);action=chosen;actStart=Now;actEnd=Now+(outfit>0&&chosen==21?(outfit==2?9:3.6):chosen==21?1.6:3);resume=actEnd+2;duration=0;
   });
  }
  acts.DropDownItems.Add("屏幕边缘探头",null,delegate{
   StartPeek(Screen.FromControl(this),0,Location,Now);
  });
  var settings=new ToolStripMenuItem("外观与行为");menu.Items.Add(settings);
  var size=new ToolStripMenuItem("角色大小");settings.DropDownItems.Add(size);
  foreach(int value in new[]{60,75,85,100}){
   int z=value;var opt=new ToolStripMenuItem(z+"%"){Checked=z==zoom};
   opt.Click+=delegate{zoom=z;foreach(ToolStripMenuItem el in size.DropDownItems)el.Checked=el==opt;Remember();};
   size.DropDownItems.Add(opt);
  }

  var auto=new ToolStripMenuItem("自动坐下与打盹"){Checked=automatic,CheckOnClick=true};
  auto.Click+=delegate{automatic=auto.Checked;Wake(Now);Remember();};settings.DropDownItems.Add(auto);
  var low=new ToolStripMenuItem("省电模式（15 帧）"){Checked=timer.Interval==65,CheckOnClick=true};
  low.Click+=delegate{timer.Interval=low.Checked?65:32;Remember();};settings.DropDownItems.Add(low);
 }
}

partial class Pet {
 void VerifyLife(){ CheckWave();
  sleeping=false;carry=0;drag=true;
  for(int j=0;j<4;j++)Shake(j%2==0?50:-50,30+j*.11);
  if(Expression(30.4,0)!=19)throw new Exception("grip");drag=false;if(Expression(30.4,0)!=8)throw new Exception("shake");CheckLift();
  drag=false;Protest(35);Protest(36);if(Expression(36,0)!=9)throw new Exception("sulk");
  Protest(37);if(Expression(37,0)!=11)throw new Exception("tears");
  Pat(38);affection=38;Pat(40);affection=40;
  if(Expression(40,0)!=10)throw new Exception("pat");
  int[] poses={0,8,9,10,11,12,13,7,14,15,16,17,19,20,21,22};
  using(var b=new Bitmap(W*4,H*4))
  using(var g=Graphics.FromImage(b)){
   g.Clear(Color.FromArgb(249,240,240));
   for(int i=0;i<poses.Length;i++){
    Render(42,poses[i]);
    using(var f=new Bitmap(W,H,W*4,PixelFormat.Format32bppPArgb,bits))g.DrawImageUnscaled(f,(i%4)*W,(i/4)*H);
   }
   b.Save("poses-preview.png",ImageFormat.Png);
  }
  zoom=60;Render(44,18);zoom=100;
  CheckPeek();
  if(Location!=home||peeking)throw new Exception("peek");
  var initial=Location;
  using(var host=new Form()){
   host.ShowInTaskbar=false;host.StartPosition=FormStartPosition.Manual;
   var a=Screen.PrimaryScreen.WorkingArea;host.Location=new Point(a.Left+40,a.Top+350);
   host.Size=new Size(480,180);host.Show();perch=host.Handle;Perching(52);
   if(!sit||Top!=host.Top-254)throw new Exception("perch");
   host.Hide();Perching(53);if(sit)throw new Exception("detach");
  }
  Location=initial;
 }
}


partial class Pet {
 double peekAt,peekCos=1,peekSin,peekReturn=-1,peekShy,peekLast;
 Point home,peekOrigin,peekBack;
 Rectangle peekArea;
 int peekSide;
 bool peeking;
 static bool OpenEdge(Rectangle bounds,int side,int y,Rectangle[] monitors){
  // Transparent margins can straddle screens, but the visible sprite must not.
  var strip=new Rectangle(side<0?bounds.Left-W/2:bounds.Right,y,W/2,H);
  foreach(var other in monitors)if(other!=bounds&&other.IntersectsWith(strip))return false;
  return true;
 }
 static int DragEdge(Point p,Rectangle area){
  return p.X<=area.Left+16?-1:p.X>=area.Right-17?1:0;
 }
 bool StartPeek(Screen screen,int side,Point back,double t){
  Rectangle area=screen.WorkingArea;
  Screen[] all=Screen.AllScreens;
  Rectangle[] monitors=Array.ConvertAll(all,s=>s.Bounds);
  bool manual=side==0;
  if(manual)side=back.X+W/2<area.Left+area.Width/2?-1:1;
  if(!OpenEdge(screen.Bounds,side,back.Y,monitors)){
   if(!manual||!OpenEdge(screen.Bounds,-side,back.Y,monitors)){
    if(manual){line="这里连着另一块屏幕，换个外侧边缘吧。";until=t+2;}
    return false;
   }
   side=-side;
  }
  Detach();Wake(t);duration=0;actEnd=-10;bank=wind=angle=angularSpeed=0;
  home=back;peekOrigin=Location;peekSide=side;peekArea=area;
  peekAt=peekLast=t;peekReturn=-1;peekShy=0;peekSin=0;peekCos=1;
  peeking=true;OptionalReaction(7,t);return true;
 }
 void EndPeek(bool restore){
  peeking=false;peekCos=1;peekSin=0;
  if(restore)Location=home;
 }
 void ReturnPeek(double t){
  if(peekReturn>=0)return;
  peekReturn=t;peekBack=Location;returnAngle=Math.Atan2(peekSin,peekCos);
 }
 double returnAngle;
 void Peek(double t){
  if(!peeking||pressed)return;
  double age=t-peekAt;
  if(age>=4.9)ReturnPeek(t);
  if(peekReturn>=0){
   double q=Smooth((t-peekReturn)/.65);
   if(q>=1){EndPeek(true);touched=t;resume=t+4;Remember();return;}
   peekCos=Math.Cos(returnAngle*(1-q));peekSin=Math.Sin(returnAngle*(1-q));
   Location=new Point(peekBack.X+(int)Math.Round((home.X-peekBack.X)*q),peekBack.Y+(int)Math.Round((home.Y-peekBack.Y)*q));
   return;
  }
  int edge=peekSide<0?peekArea.Left:peekArea.Right;
  double enter=Smooth(age/.82),look=Smooth((age-.83)/.44);
  var mouse=Cursor.Position;
  bool near=!testing&&age>1.6&&Math.Abs(mouse.X-edge)<90*ScalePet&&Math.Abs(mouse.Y-home.Y-FootY+(FootY-115)*ScalePet)<88*ScalePet;
  peekShy+=((near?1:0)-peekShy)*(1-Math.Exp(-Math.Max(0,t-peekLast)*8));peekLast=t;
  double bob=Math.Sin((age-1.25)*3.2);
  double lean=look*(.407+.032*bob-.074*peekShy);
  peekCos=Math.Cos(lean);peekSin=-peekSide*Math.Sin(lean);
  double outside=48+look*(8+4*peekShy);
  int target=edge-W/2+(int)Math.Round(peekSide*outside*ScalePet);
  Location=new Point(peekOrigin.X+(int)Math.Round((target-peekOrigin.X)*enter),
   peekOrigin.Y+(int)Math.Round((home.Y-peekOrigin.Y)*enter+look*ScalePet*(3*bob+5*peekShy)));
 }
 void CheckPeek(){
  var left=new Rectangle(-1920,0,1920,1080);var right=new Rectangle(0,0,1920,1080);
  var pair=new[]{left,right};
  if(OpenEdge(left,1,100,pair)||OpenEdge(right,-1,100,pair)||!OpenEdge(left,-1,100,pair)||!OpenEdge(right,1,100,pair)
   ||DragEdge(new Point(-1920,500),left)!=-1||DragEdge(new Point(1919,500),right)!=1||DragEdge(new Point(100,400),right)!=0)throw new Exception("peek boundary");
  Point saved=Location;int old=outfit;
  using(var img=new Bitmap(8*112,320))
  using(var g=Graphics.FromImage(img)){
   g.Clear(Color.LavenderBlush);
   for(int n=0;n<4;n++){
    Dress(n);changeAt=-10;cs=1;sn=0;carry=0;center=174;
    for(int side=-1;side<=1;side+=2){
     peekAt=peekLast=45;peeking=true;peekReturn=-1;peekShy=0;peekSide=side;peekArea=Screen.PrimaryScreen.WorkingArea;
     peekOrigin=home=saved;Peek(46.3);Render(46.3,0);
     int edge=side<0?peekArea.Left:peekArea.Right;
     int x=(n*2+(side+1)/2)*112;
     g.FillRectangle(side<0?Brushes.LavenderBlush:Brushes.AliceBlue,x,0,112,320);g.SetClip(new Rectangle(x,0,112,320));
     using(var f=new Bitmap(W,H,W*4,PixelFormat.Format32bppPArgb,bits))g.DrawImageUnscaled(f,x+(side<0?0:112)+Left-edge,-54);
     g.ResetClip();if(side<0)ReturnPeek(46.4);Peek(50);Peek(51);
     if(Location!=saved||peeking||peekSin!=0)throw new Exception("peek return");
    }
   }
   img.Save("peek.png",ImageFormat.Png);
  }
  Dress(old);
 }

 void Flash(double t){
  double f=(t-actStart)/.53;
  if(outfit>0||scene!=21||f<0||f>=1)return;
  using(var b=new Bitmap(W,H,W*4,PixelFormat.Format32bppPArgb,bits))
  using(var g=Graphics.FromImage(b)){
   g.SmoothingMode=SmoothingMode.AntiAlias;
   g.TranslateTransform(160,FootY);g.ScaleTransform((float)ScalePet,(float)ScalePet);g.TranslateTransform(-160,-FootY);
   g.TranslateTransform(160,171);g.RotateTransform((float)(f*46-23));g.TranslateTransform(-160,-171);
   for(int j=0;j<3;j++){
    using(var pen=new Pen(Color.FromArgb((int)(Math.Sin(Math.PI*f)*(65+j*85)),255,243,201),12-j*5))
     g.DrawBezier(pen,8,228,62,106,185,94,272,126);
   }
  }
 }
}

partial class Pet {
 void CheckLift(){
  using(var sheet=new Bitmap(960,432))
  using(var g=Graphics.FromImage(sheet)){
   g.Clear(Color.FromArgb(248,240,245));
   for(int i=0;i<3;i++){
    double rad=(i-1)*.16;cs=Math.Cos(rad);sn=Math.Sin(rad);
    foreach(int z in new[]{60,75,85,100}){
     zoom=z;Render(31,19);
     Point pin=Pin();Offset o=Motion(pin.X,pin.Y,31);
     if(Math.Abs(pin.X-o.x-173)>1||Math.Abs(pin.Y-o.y-70)>1)throw new Exception("pivot");
    }
    using(var f=new Bitmap(W,H,W*4,PixelFormat.Format32bppPArgb,bits)){
     for(int j=0;j<H;j++)if(f.GetPixel(0,j).A>50||f.GetPixel(W-1,j).A>50)throw new Exception("clip");
     g.DrawImageUnscaled(f,W*i,0);
    }
    g.FillEllipse(Brushes.IndianRed,W*i+169,66,8,8);
   }
   sheet.Save("lift-preview.png",ImageFormat.Png);
  }
  cs=1;sn=0;
 }
}




partial class Pet {
 // Hand outline in the yukata artwork, relative to (790,700).
 const int WX=90,WY=115,WW=40,WH=37,Steps=12;
 readonly int[][] wave=new int[Steps*2+1][];
 void BuildWave(Bitmap sheet){
  int[] xy={66,96,63,93,52,86,47,84,34,81,32,79,33,76,36,76,49,78,48,75,
   34,65,33,62,35,60,38,61,52,69,54,68,41,54,40,51,42,49,45,50,60,63,
   61,62,54,48,54,45,56,44,59,46,70,64,75,69,78,65,80,58,83,56,85,58,
   83,68,83,76,81,87,82,97,68,100};
  var outline=new Point[xy.Length/2];
  for(int i=0;i<outline.Length;i++)outline[i]=new Point(xy[2*i],xy[2*i+1]);
  using(var path=new GraphicsPath())
  using(var plate=sheet.Clone(new Rectangle(790,700,120,120),PixelFormat.Format32bppArgb))
  using(var hand=new Bitmap(120,120)){
   path.AddPolygon(outline);
   // Restore the small areas behind the fingers once, leaving the visible hair fixed.
   for(int y=42;y<101;y++)for(int x=30;x<87;x++){
    if(!path.IsVisible(x,y))continue;
    hand.SetPixel(x,y,plate.GetPixel(x,y));
    if(y>=94)continue;
    int l=x,r=x;
    while(path.IsVisible(l,y))l--;
    while(path.IsVisible(r,y))r++;
    Color a=plate.GetPixel(l-1,y),b=plate.GetPixel(r+1,y);
    double f=(double)(x-l)/(r-l);
    plate.SetPixel(x,y,Color.FromArgb((int)(a.R+(b.R-a.R)*f),(int)(a.G+(b.G-a.G)*f),(int)(a.B+(b.B-a.B)*f)));
   }
   using(var cell=sheet.Clone(new Rectangle(627,627,627,627),PixelFormat.Format32bppArgb))
   using(var dst=new Bitmap(W,H,PixelFormat.Format32bppPArgb))
   for(int k=-Steps;k<=Steps;k++){
    using(var g=Graphics.FromImage(cell)){
     g.CompositingMode=CompositingMode.SourceCopy;
     g.DrawImageUnscaled(plate,163,73);
     g.CompositingMode=CompositingMode.SourceOver;
     g.InterpolationMode=InterpolationMode.HighQualityBicubic;
     g.TranslateTransform(163+74,73+94);g.RotateTransform(12f*k/Steps);
     g.DrawImage(hand,-74,-94,120,120);
    }
    using(var g=Graphics.FromImage(dst)){
     g.SetClip(new Rectangle(WX,WY,WW,WH));
     g.CompositingMode=CompositingMode.SourceCopy;
     g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.Half;
     g.DrawImage(cell,new Rectangle(2,64,316,316),0,0,627,627,GraphicsUnit.Pixel);
    }
    var data=dst.LockBits(new Rectangle(WX,WY,WW,WH),ImageLockMode.ReadOnly,dst.PixelFormat);
    var pixels=wave[k+Steps]=new int[WW*WH];
    for(int j=0;j<WH;j++)Marshal.Copy(IntPtr.Add(data.Scan0,j*data.Stride),pixels,j*WW,WW);
    dst.UnlockBits(data);
   }
  }
 }
 void SetWave(double phase){
  var p=wave[Steps+(int)Math.Round(Steps*phase)];
  for(int j=0;j<WH;j++)Array.Copy(p,j*WW,frames[17],(WY+j)*W+WX,WW);
 }
 void CheckWave(){
  var original=(int[])frames[17].Clone();
  using(var preview=new Bitmap(900,270))
  using(var g=Graphics.FromImage(preview))
  using(var b=new Bitmap(W,H,PixelFormat.Format32bppPArgb)){
   g.Clear(Color.LavenderBlush);
   for(int k=-Steps;k<=Steps;k++){
    SetWave((double)k/Steps);int changed=0;
    for(int i=0;i<original.Length;i++)if(original[i]!=frames[17][i]){
     if(i%W<90||i%W>=130||i/W<115||i/W>=152)throw new Exception("wave bounds");
     changed++;
    }
    if(Math.Abs(k)==Steps&&changed<100)throw new Exception("wave motion");
    if(k%Steps!=0)continue;
    var d=b.LockBits(new Rectangle(0,0,W,H),ImageLockMode.WriteOnly,b.PixelFormat);
    Marshal.Copy(frames[17],0,d.Scan0,original.Length);b.UnlockBits(d);
    g.DrawImage(b,new Rectangle((k/Steps+1)*300,0,300,270),80,68,150,135,GraphicsUnit.Pixel);
   }
   preview.Save("wave-preview.png",ImageFormat.Png);
  }
 }
}










