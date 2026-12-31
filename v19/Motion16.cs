using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
partial class Pet {
 readonly int[][] fans=new int[19][];
 void FanFrames(Bitmap src){
  // Draw only the fan head over a stationary layer. The handle stays in her hand.
  using(var plate=src.Clone(new Rectangle(632,5,617,617),PixelFormat.Format32bppArgb))
  using(var fan=new Bitmap(160,170))
  using(var mask=new GraphicsPath()){
   mask.AddEllipse(38,25,92,85);
   for(int y=22;y<111;y++)for(int x=36;x<132;x++){
    if(!mask.IsVisible(x,y))continue;
    fan.SetPixel(x,y,src.GetPixel(927+x,90+y));
    plate.SetPixel(295+x,85+y,src.GetPixel(309+x,94+y));
   }
   using(var b=new Bitmap(617,617))
   for(int i=0;i<fans.Length;i++){
    using(var g=Graphics.FromImage(b)){
     g.Clear(Color.Transparent);g.DrawImageUnscaled(plate,0,0);
     g.InterpolationMode=InterpolationMode.HighQualityBicubic;
     g.TranslateTransform(359,199);g.RotateTransform((i-9)*.85f);
     g.DrawImage(fan,-64,-114,160,170);
    }
    var frame=FitFrame(b,new Rectangle(0,0,617,617),new Rectangle(2,58,316,316),false);
    var patch=fans[i]=new int[78*60];
    for(int y=0;y<60;y++)Array.Copy(frame,(108+y)*W+160,patch,y*78,78);
   }
  }
 }
 void SampleMovement(){
  using(var b=new Bitmap(720,300))
  using(var g=Graphics.FromImage(b)){
   for(int j=0;j<24;j++){
    g.Clear(Color.FromArgb(239,232,235));
    for(int n=1;n<=3;n++){
     outfit=n;changeAt=-99;
     double t=n==1?j/24.0*Math.PI/3:j/(24*1.45);
     Render(t,n==1?20:16);
     using(var f=new Bitmap(W,H,W*4,PixelFormat.Format32bppPArgb,bits))
      g.DrawImage(f,new Rectangle((n-1)*240,0,240,300),0,23,320,400,GraphicsUnit.Pixel);
    }
    b.Save("demo"+j+".png",ImageFormat.Png);
   }
  }
 }
 int[][] SummerArt(){
  int[][] a=new int[23][];
  using(var s=typeof(Pet).Assembly.GetManifestResourceStream("festival16"))
  using(var b=new Bitmap(s)){
   for(int k=0;k<14;k++)using(var face=DrawFace(k,1,b))
    a[k]=FitFrame(face,new Rectangle(5,5,617,617),new Rectangle(2,58,316,316),false);
   FanFrames(b);a[20]=FitFrame(b,new Rectangle(632,5,617,617),new Rectangle(2,58,316,316),false);
   a[21]=FitFrame(b,new Rectangle(5,632,617,617),new Rectangle(2,58,316,316),false);
   a[22]=FitFrame(b,new Rectangle(632,632,617,617),new Rectangle(2,58,316,316),false);
   a[7]=a[22];
  }
  using(var s=typeof(Pet).Assembly.GetManifestResourceStream("summer16"))
  using(var b=new Bitmap(s)){
   a[14]=FitFrame(b,new Rectangle(3,3,621,621),new Rectangle(10,66,300,300),false);
   a[15]=FitFrame(b,new Rectangle(630,3,621,621),new Rectangle(24,113,272,272),false);
   a[19]=LiftArt(1);
   for(int d=0;d<2;d++)a[16+2*d]=FitFrame(b,new Rectangle(630,630,621,621),new Rectangle(10,62,300,300),d==1);
  }
  a[17]=frames[17];return a;
 }
 Offset Seated(double u,double v,double t){
  // Perspective foreshortening below the knee, with still intervals.
  double split=166;
  double x=u-split,side=x<0?-1:1;
  double phase=(t+.48*outfit)%10.7;
  double active=Smooth(phase/.85)*Smooth((5.6-phase)/1.45);
  double swing=active*Math.Sin(phase*3.45+(side>0?2.72:0));
  double knee=outfit==1?314:outfit==0?254:258;
  double leg=Smooth((v-knee)/(outfit==1?38:75))*Smooth(((outfit==0?43:39)-Math.Abs(x))/9);
  double dy=-leg*(outfit==1?1.8:4.7)*(.45*swing+.55*swing*swing);
  double dx=leg*side*(outfit==1?.6:1.25)*swing;
  double lift=Smooth((phase-6.4)/.46)*Smooth((7.85-phase)/.68);
  double together=Smooth((phase-8.2)/.6)*Smooth((10.6-phase)/.79);
  double tuck=leg*Smooth(Math.Abs(x)/12);
  dx-=tuck*side*together*(outfit==0?3.2:outfit==1?1.2:.82);
  if(side<0)dy-=tuck*lift*(outfit==1?2:6);
  return new Offset{x=dx,y=dy+1.8*Smooth((224-v)/79)*Math.Sin(t*1.85)};
 }
 const int StrideFrames=24;
 readonly int[][][] jog=new int[4][][];
 readonly int[] reversed=new int[W*H];
 double stride;
 static double RunProgress(double f){
  double a=Clamp((f-.07)/.86);
  const double ramp=.16;
  if(a<ramp)return a*a/(2*ramp*(1-ramp));
  if(a>1-ramp)return 1-(1-a)*(1-a)/(2*ramp*(1-ramp));
  return (a-ramp*.5)/(1-ramp);
 }
 void SetStride(double t){
  double w=duration>0?RunProgress((t-start)/duration):0;
  stride=duration>0?Math.Abs(to.X-from.X)*w/(221*ScalePet):t*1.45;
  stride-=Math.Floor(stride);
 }
 int[] RunFrame(bool left){
  var a=jog[outfit][(int)Math.Round(stride*StrideFrames)%StrideFrames];
  if(!left)return a;
  for(int y=0;y<H;y++)for(int x=0;x<W;x++)reversed[y*W+x]=a[y*W+W-1-x];
  return reversed;
 }
 Offset Travel(double u,double v,double t){
  double dir=scene==16?1:-1,x=dir*(u-160),trail=Smooth((35-x)/134);
  if(outfit==1)return new Offset{x=dir*trail*3*Math.Sin(t*3-v*.015),y=4*Math.Sin(t*3)+trail*5*Math.Sin(t*3+x*.024)};
  double phase=stride*2*Math.PI;
  double hair=trail*Smooth((258-v)/50);
  double hem=Smooth((v-192)/22)*Smooth((250-v)/24)*Smooth((68-Math.Abs(x))/29);
  double bow=Bell((x+(outfit==2?62:15))/24,(v-(outfit==2?185:78))/21);
  return new Offset{x=dir*(hair*(2*Math.Sin(phase-v*.02)-wind*dir*3)+bow*2*Math.Sin(phase-.7)),
    y=hair*4*Math.Sin(phase+x*.023)+hem*2.1*Math.Sin(phase*2-x*.028-.9)+bow*1.7*Math.Cos(phase-.8)};
 }
 static GraphicsPath RegionPath(int[] coords){
  var p=new GraphicsPath();var points=new Point[coords.Length/2];
  for(int i=0;i<points.Length;i++)points[i]=new Point(coords[2*i],coords[2*i+1]);
  p.AddLines(points);return p;
 }
 // Coordinates relative to the running cell's (100,200), in the original art.
 void BuildRun(Bitmap img,int n){
  bool school=n==2;
  int hx=school?266:226,hy=school?137:145,kx=school?310:273,ky=school?239:246;
  double baseAngle=Math.Atan2(kx-hx,ky-hy),len=Math.Sqrt((kx-hx)*(kx-hx)+(ky-hy)*(ky-hy));
  int[] hem=school?new[]{-100,146,63,146,102,148,132,155,214,158,230,149,241,154,248,148,256,149,265,144,275,150,284,149,296,156,307,155,318,164,321,176,383,190,527,190}
    :new[]{-100,147,100,148,145,161,175,168,186,163,203,165,210,158,228,160,241,168,269,166,277,186,320,186,360,160,527,160};
  int[] thigh=school?new[]{236,155,275,155,301,160,328,221,331,242,321,259,300,261,290,239,278,220,239,172}
    :new[]{193,168,226,169,273,171,277,188,292,230,298,246,282,263,261,256,250,230,221,206,193,173};
  int[] shin=school?new[]{289,235,302,222,327,224,384,313,450,362,445,416,355,420,284,299}
    :new[]{248,233,267,222,289,232,320,274,418,347,398,417,320,415,246,305};
  using(var crop=img.Clone(new Rectangle(627,627,627,627),PixelFormat.Format32bppArgb))
  using(var arms=new Arms(crop,school))
  using(var body=RegionPath(hem))
  using(var upper=RegionPath(thigh))
  using(var lower=RegionPath(shin))
  using(var canvas=new Bitmap(W,H,PixelFormat.Format32bppPArgb)){
   body.AddLine(527,hem[hem.Length-1],527,-200);body.AddLine(527,-200,-100,-200);body.CloseFigure();
   jog[n]=new int[StrideFrames][];
   double[] top={22,12,1,-12,-18,-8,16,40,49,45,36,28};
   double[] bottom={13,2,-7,-16,-38,-63,-75,-65,-40,-16,5,16};
   for(int j=0;j<StrideFrames;j++){
    using(var g=Graphics.FromImage(canvas)){
     g.Clear(Color.Transparent);g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.Half;
     g.TranslateTransform(49,(school?165:171)+(float)(4*Math.Cos(4*Math.PI*(j-2)/StrideFrames)));
     g.ScaleTransform(.482f,.482f);
     using(var fill=new SolidBrush(Color.FromArgb(250,211,190)))g.FillEllipse(fill,hx-29,hy-12,60,48);
     for(int leg=0;leg<2;leg++){
      int step=(j+leg*12)%24,q=step/2,r=(q+1)%12;
      double mix=step%2*.5;
      double angle=(top[q]*(1-mix)+top[r]*mix)*Math.PI/180;
      double calf=bottom[q]*(1-mix)+bottom[r]*mix;
      var state=g.Save();
      g.TranslateTransform(hx+leg*6-3,hy);
      g.TranslateTransform((float)(len*Math.Sin(angle)),(float)(len*Math.Cos(angle)));
      g.RotateTransform((float)((school?25:29)-calf));g.TranslateTransform(-kx,-ky);
      g.SetClip(lower);g.DrawImage(crop,-100,-200,627,627);g.Restore(state);
      state=g.Save();g.TranslateTransform(hx+leg*6-3,hy);
      g.RotateTransform((float)((baseAngle-angle)*180/Math.PI));g.TranslateTransform(-hx,-hy);
      using(var baseColor=new SolidBrush(Color.FromArgb(251,215,196)))g.FillEllipse(baseColor,hx-29,hy-14,61,68);
      g.SetClip(upper);g.DrawImage(crop,-100,-200,627,627);g.Restore(state);
     }
     arms.Paint(g,false,j);
     g.SetClip(body);g.DrawImage(crop,-100,-200,627,627);g.ResetClip();arms.Paint(g,true,j);
    }
    var data=canvas.LockBits(new Rectangle(0,0,W,H),ImageLockMode.ReadOnly,canvas.PixelFormat);
    var a=jog[n][j]=new int[W*H];Marshal.Copy(data.Scan0,a,0,a.Length);canvas.UnlockBits(data);
    for(int i=0;i<a.Length;i++)if((uint)a[i]>>24<35)a[i]=0;
   }
  }
 }
 void CheckMovement(){
  duration=0;changeAt=-99;
  for(int n=0;n<4;n++){
   Dress(n);
   for(int i=0;i<107;i++){
    double t=i*.1;
    Offset knee=Seated(150,253,t),foot=Seated(145,348,t);
    if(Math.Abs(knee.x)+Math.Abs(knee.y)>.01||Math.Abs(foot.x)>3.3||Math.Abs(foot.y)>6.1)throw new Exception("seat");
   }
   if(n>=2)for(int j=0;j<StrideFrames;j++){
    stride=j/(double)StrideFrames;var a=RunFrame(false);var m=RunFrame(true);
    for(int i=0;i<W*H;i++)if(a[i]!=m[i/W*W+W-1-i%W])throw new Exception("mirror");
   }
  }
  using(var b=new Bitmap(6*245,2*310))
  using(var g=Graphics.FromImage(b)){
   g.Clear(Color.FromArgb(235,238,248));
   for(int n=2;n<=3;n++){
    Dress(n);changeAt=-99;
    for(int j=0;j<StrideFrames;j++){
     Render(j/(StrideFrames*1.45),16);
     if(j%2==0&&j<12)using(var f=new Bitmap(W,H,W*4,PixelFormat.Format32bppPArgb,bits))
      g.DrawImage(f,new Rectangle(j/2*245,(n-2)*310,245,310),0,36,320,405,GraphicsUnit.Pixel);
    }
   }
   b.Save("steps.png",ImageFormat.Png);SampleMovement();CheckNatural();
  }
 }
}











