using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
partial class Pet {
 // The cloth tips on the three panels align to the original grip at (173,70).
 static int[] LiftArt(int n){
  if(n==2){
   using(var stream=typeof(Pet).Assembly.GetManifestResourceStream("schoolLift"))
   using(var img=new Bitmap(stream))
    return FitFrame(img,new Rectangle(0,0,img.Width,img.Height),new Rectangle(37,68,221,294),false);
  }
  using(var stream=typeof(Pet).Assembly.GetManifestResourceStream("lift17"))
  using(var img=new Bitmap(stream)){
   int tip=n==1?508:1862;
   return FitFrame(img,new Rectangle(tip-340,0,544,724),new Rectangle(35,66,221,294),false);
  }
 }
 double struggle,headRoll,fold,runLean,runDip;
 Offset Hanging(double u,double v,double t){
  double rx=u-173,ry=v-70;
  double x=rx*cs+ry*sn,y=ry*cs-rx*sn;
  double loose=Smooth((y-58)/180),lag=Math.Max(-1,Math.Min(1,angularSpeed*.64));
  double hair=Smooth((-x-44)/39)*Smooth((y-82)/95);
  double sleeve=Bell((x+(outfit==0?41:42))/31,(y-174)/52)*Smooth(y/109);
  double legs=Smooth((y-186)/70)*Smooth((55-Math.Abs(x-(outfit==0?32:0)))/25);
  double side=Math.Tanh((x-(outfit==0?35:0))/6);
  double dx=hair*(lag*9+3*Math.Sin(t*2.52-y*.019)-struggle*2)
          +sleeve*(lag*5+1.4*Math.Sin(t*2.7)+4*struggle)
          +legs*(lag*4+1.5*Math.Sin(t*2.4)-struggle*4);
  double dy=loose*(1.6*Math.Sin(t*2.15)+tension)+legs*side*struggle*(outfit==1?2.6:6);
  return new Offset{x=rx-x+dx,y=ry-y+dy};
 }
 // Only posture changes pass through the seat. Gestures, dragging and menu previews interrupt immediately.
 int posture,goal,originPose;
 double sincePose=-10;
 static int Posture(int pose){return pose==14?1:pose==15?2:0;}
 int AnimatePose(int requested,double t){
  if(LandingNow){posture=goal=originPose=0;sincePose=-10;return LandingFrame(t,requested<=4?requested:0);}int nextPose=Posture(requested);
  fold=0;headRoll=0;runDip=runLean=0;
  double held=Math.Max(0,t-grabTime),pulse=(held+3.1)%4.8;
  struggle=drag?Smooth(held/.4)*Smooth(pulse/.23)*Smooth((1.18-pulse)/.42)*Math.Sin(pulse*14):0;
  if((requested>=5&&requested!=13&&requested!=14&&requested!=15)||drag||peeking){
   posture=goal=originPose=0;sincePose=-10;
  }
  if(nextPose!=goal){originPose=posture;goal=nextPose;sincePose=t;}
  double elapsed=Math.Max(0,t-sincePose);
  int hops=Math.Abs(goal-originPose);
  if(hops>0&&elapsed<hops*.47){
   int step=(int)(elapsed/.47),dir=Math.Sign(goal-originPose);
   double p=elapsed/.47-step;
   posture=originPose+dir*(step+(p>=.46?1:0));
   fold=Smooth(p/.46)*Smooth((1-p)/.54);
   headRoll=dir*.069*fold;
   if(posture==0&&goal>0)requested=p<.22?13:4;
  }else posture=goal;
  if(posture!=0)return posture==1?14:15;
  if(outfit>=2&&duration>0&&start!=settle&&free&&!drag&&!pressed&&requested!=19){
   double f=Clamp((t-start)/duration),dir=Math.Sign(to.X-from.X);
   double prep=Smooth(f/.065)*Smooth((.16-f)/.095);
   double brake=Smooth((f-.81)/.11)*Smooth((1-f)/.08);
   runLean=dir*(.07*prep-.068*brake);
   runDip=9*prep+6*brake;
   if(f>.07&&f<.93)return dir>0?16:18;
   if(requested==16||requested==18)return 0;
  }
  return requested;
 }
 Offset Natural(double a,double b,double t){
  if(LandingNow)return LandMotion(a,b,t);if(scene==19)return Hanging(a,b,t);
  double x=a-160;
  double y=b-runDip*Smooth((366-b)/150)-fold*(scene==15?6:18)*Smooth((362-b)/152);
  double u=a+(y-360)*runLean;
  Offset o=outfit>0?CostumeMotion(u,y,t):scene>=14?Special(u,y,t):BaseMotion(u,y,t);
  o.x+=a-u;o.y+=b-y;
  if(scene<=4||scene==14||scene==20){
   double pulse=Math.Sin(t*3.65),w=musicWeight;
   double upper=Smooth((266-b)/104);
   if(outfit==0)o.y+=w*upper*3*Math.Sin(t*3.8);
   if(outfit==1)o.x+=w*upper*4*Math.Sin(t*2.55);
   if(outfit==2&&scene==14)o.y-=w*Smooth((b-258)/84)*Bell(x/36,0)*(2+Math.Tanh(x/8)*pulse*2);
   if(outfit==3)o.x+=w*7*Smooth((365-b)/175)*Math.Sin(t*3.1);
   if(scene<=4||scene==14){
    double roll=(w*.051*pulse+(musicOn&&t>=pausedAt?.088*Smooth((t-pausedAt)/.3)*Smooth((1.4-t+pausedAt)/.65):0))*Smooth((175-b)/41);
    o.x-=(b-147)*roll;o.y+=x*roll;
   }
  }
  if(scene<=13||scene==14){
   double nod=headRoll;
   if(scene==14){
    double cycle=(t+outfit*1.72)%10.7;
    nod+=.087*Smooth((cycle-4)/.88)*Smooth((7.5-cycle)/1.2);
   }
   double neck=Smooth((176-b)/41);
   o.x-=(b-147)*nod*neck;o.y+=x*nod*neck;
   double outer=Smooth((Math.Abs(x)-48)/30);
   double ends=outer*Smooth((b-164)/55)*Smooth((328-b)/60);
   double ribbon=outer*Smooth((157-b)/46)*Smooth((b-58)/30);
   if(outfit==3)ribbon+=Smooth((94-b)/20)*Smooth((Math.Abs(x)-16)/20);
   double cuff=Smooth((b-150)/38)*Smooth((243-b)/54)*Bell((Math.Abs(x)-35)/17,0);
   o.x+=ends*(1.6*Math.Sin(t*1.74-b*.021)+3*fold)+ribbon*1.23*Math.Sin(t*2.72-b*.024);
   o.y+=cuff*1.26*Math.Sin(t*1.92-.62)+ribbon*.83*Math.Cos(t*2.36);
  }
  return o;
 }
 // Isolate both sleeves in source resolution; the far arm passes behind the torso.
 sealed class Arms : IDisposable {
  Bitmap front=new Bitmap(627,627),back=new Bitmap(627,627);
  bool blue;
  public Arms(Bitmap art,bool school){
   blue=school;
   int[] near=school?new[]{183,257,237,261,257,255,263,243,295,232,319,219,333,195,375,196,389,190,385,212,354,240,332,256,296,281,274,288,254,293,215,311,182,296}
    :new[]{140,237,179,242,180,224,224,214,273,203,298,190,317,187,339,178,345,206,319,228,305,251,268,278,229,295,186,312,181,278,140,282};
   int[] far=school?new[]{453,199,479,218,509,222,524,219,542,193,581,197,580,240,534,258,509,270,479,270,442,259,450,247}
    :new[]{428,210,456,230,480,235,502,235,545,220,555,250,523,270,499,277,475,311,446,346,415,334,393,310,401,256,418,241};
   using(var old=(Bitmap)art.Clone())using(var a=RegionPath(near))using(var b=RegionPath(far)){
    a.CloseFigure();b.CloseFigure();
    for(int j=174;j<350;j++)for(int i=138;i<580;i++){
     if(b.IsVisible(i,j)){
      back.SetPixel(i,j,art.GetPixel(i,j));art.SetPixel(i,j,Color.Transparent);
     }else if(a.IsVisible(i,j)){
      Color cloth=old.GetPixel(i,j);
      if(blue||cloth.R>cloth.G+13)front.SetPixel(i,j,cloth);
      if(blue){
       if(i<339)art.SetPixel(i,j,j<214&&i>272?old.GetPixel(i-28,j-15):Color.Transparent);
      }else if(i<324){
       // Extend the flowing locks under the sleeve, retaining their curved outline.
       int sx=92+(i-140)*3/5;
       int sy=Math.Min(232,167+(j-174)/2);
       Color c=old.GetPixel(sx,sy);
       int edge=(int)(295-(i-180)*.39+8*Math.Sin(i*.055));
       if(j>edge&&i>186)c=Color.Transparent;
       if(j>=edge-2&&j<=edge&&i>186)c=Color.FromArgb(255,136,146,109);
       if(i<186&&j>279)c=old.GetPixel(i,j);
       art.SetPixel(i,j,c);
      }
     }
    }
   }
  }
  public void Paint(Graphics g,bool near,int frame){
   var save=g.Save();
   double reach=(1-Math.Cos((frame-4)*Math.PI/12))*.5;
   float px=near?(blue?364:325):(blue?444:413),py=near?203:230;
   g.TranslateTransform(px-100,py-200);
   g.RotateTransform((float)(reach*(near?-83:68)));
   g.TranslateTransform(-px,-py);
   g.DrawImage(near?front:back,0,0,627,627);g.Restore(save);
  }
  public void Dispose(){front.Dispose();back.Dispose();}
 }
}


partial class Pet {
 void CheckNatural(){
  zoom=100;duration=0;drag=pressed=peeking=false;carry=0;tension=0;angularSpeed=0;
  using(var b=new Bitmap(4*215,290))
  using(var g=Graphics.FromImage(b)){
   for(int n=0;n<4;n++){
    Dress(n);changeAt=-100;grabTime=31;
    for(int k=0;k<3;k++){
     double tilt=(k-1)*.175;cs=Math.Cos(tilt);sn=Math.Sin(tilt);
     foreach(int z in new[]{60,81,100}){
      zoom=z;Render(33,19);Point pin=Pin();Offset off=Motion(pin.X,pin.Y,33);
      if(Math.Abs(pin.X-off.x-173)>1||Math.Abs(pin.Y-off.y-70)>1)throw new Exception("hold offset");
     }
     using(var f=new Bitmap(W,H,W*4,PixelFormat.Format32bppPArgb,bits))
      for(int y=0;y<H;y++)if(f.GetPixel(0,y).A>40||f.GetPixel(W-1,y).A>40)throw new Exception("lift bounds "+n);
    }
    cs=1;sn=0;
    if(AnimatePose(15,42)!=13||AnimatePose(15,42.42)!=14||AnimatePose(15,43)!=15||AnimatePose(0,44)!=15||AnimatePose(0,44.46)!=14||AnimatePose(0,45)!=0)throw new Exception("pose sequence");
   }
   Dress(2);changeAt=-99;zoom=100;
   using(var proof=new Bitmap(1280,360))
   using(var paint=Graphics.FromImage(proof)){
    paint.Clear(Color.FromArgb(246,241,238));
    for(int i=0;i<4;i++){
     double tilt=i==0?0:(i-2)*.16;cs=Math.Cos(tilt);sn=Math.Sin(tilt);
     Render(33,i==0?0:19);
     using(var f=new Bitmap(W,H,W*4,PixelFormat.Format32bppPArgb,bits)){
      if(i>0 && f.GetPixel(173,77).A<100)throw new Exception("uniform grip");
      paint.DrawImage(f,new Rectangle(320*i,0,320,360),0,36,320,360,GraphicsUnit.Pixel);
     }
    }
    proof.Save("uniform.png",ImageFormat.Png);
   }
   cs=1;sn=0;
   Dress(2);free=true;start=20;duration=2;settle=-10;from=new Point(20,40);to=new Point(370,40);
   if(AnimatePose(0,20.10)!=0||runDip<2||runLean<=0||AnimatePose(0,20.4)!=16||AnimatePose(16,21.92)!=0||runLean>=0)throw new Exception("acceleration");
   duration=0;free=false;runDip=runLean=0;
   Dress(0);changeAt=-99;
   for(int j=0;j<60;j++){
    double t=j*.075;
    g.Clear(Color.FromArgb(244,238,240));
    for(int col=0;col<4;col++){
     outfit=new[]{2,3,1,0}[col];cs=1;sn=0;drag=false;struggle=fold=headRoll=0;
     int pose=16;
     if(col==2){
      drag=true;grabTime=0;double tilt=.14*Math.Sin(t*Math.PI*2/4.5);cs=Math.Cos(tilt);sn=Math.Sin(tilt);
      pose=19;struggle=Smooth((t-1.7)/.25)*Smooth((2.9-t)/.4)*Math.Sin((t-1.7)*14);
     }
     if(col==3){
      drag=false;
      // Separate the transition state from the other columns.
      pose=AnimatePose(t<.3?0:t<1.65?14:t<3.25?15:0,t);
     }
     Render(col<2?j/(20*1.45):t,pose);
     using(var f=new Bitmap(W,H,W*4,PixelFormat.Format32bppPArgb,bits))
      g.DrawImage(f,new Rectangle(col*215,0,215,290),0,0,W,H,GraphicsUnit.Pixel);
    }
    b.Save("test"+j+".png",ImageFormat.Png);
   }
  }
 }
}








