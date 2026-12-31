using System;
using System.Windows.Forms;
using System.Drawing;
using System.Drawing.Imaging;

partial class Pet {
 enum Landing { Soft, Bend, Stumble, Plop }
 Landing landing;
 bool LandingNow {get{return duration>0&&start==settle&&!drag;}}
 double releaseX,releaseY,sampledAt,lastLift=-20,leanSide,contact;
 int lifts;
 Point samplePoint;
 bool reacted;
 void TrackLift(Point p,double t){
  double dt=t-sampledAt;
  if(dt<.004)return;
  double a=1-Math.Exp(-dt/.061);
  releaseX+=(Math.Max(-2800,Math.Min(2800,(p.X-samplePoint.X)/dt))-releaseX)*a;
  releaseY+=(Math.Max(-2800,Math.Min(2800,(p.Y-samplePoint.Y)/dt))-releaseY)*a;
  sampledAt=t;samplePoint=p;
 }
 static Landing ChooseLanding(double speed,bool shaken,int count,int roll){
  if((shaken&&roll<65)||(count>=3&&roll<35))return Landing.Plop;
  if(shaken||speed>=840)return Landing.Stumble;
  return speed<175?Landing.Soft:Landing.Bend;
 }
 void LandAt(Point end,double t){
  TrackLift(Cursor.Position,t);
  lifts=t-lastLift<4?lifts+1:1;lastLift=t;
  landing=ChooseLanding(Math.Sqrt(releaseX*releaseX+releaseY*releaseY),dizzy>=grabTime,lifts,rng.Next(100));
  if(landing==Landing.Plop)lifts=0;
   // Vertical releases should not push the torso sideways.
  leanSide=Math.Max(-1,Math.Min(1,releaseX/1150));
  contact=landing==Landing.Soft?.27:landing==Landing.Stumble?.2:.235;
  reacted=false;bank=wind=angle=angularSpeed=0;
  Fly(end,landing==Landing.Soft?.79:landing==Landing.Bend?1.02:landing==Landing.Stumble?1.34:2.28,t);
 }
 void MoveLanding(double t){
  double age=t-settle;
  double f=Clamp(age/contact);
  double w=f*f;
  Location=new Point(from.X+(int)Math.Round((to.X-from.X)*Smooth(f)),from.Y+(int)Math.Round((to.Y-from.Y)*w));
  if(age>=contact&&!reacted){
   reacted=true;Remember();
  }
  if(age>=duration){
   duration=0;resume=t+4+rng.NextDouble()*7;
   int chance=landing==Landing.Soft?15:landing==Landing.Bend?32:landing==Landing.Stumble?50:75;
   if(!testing&&age-duration<.35&&rng.Next(100)<chance)OptionalReaction(landing==Landing.Plop?16:landing==Landing.Stumble?17:6,t);
  }
 }
 // Measured joints of the four standing drawings. Each outfit has its own
 // compression, knee track, sleeve anchor and hair follow-through.
 class LandingRig {
  public readonly double Hip,Knee,Ankle,Depth,KneeOut,Cuff,CuffY,Trail;
  public LandingRig(double hip,double knee,double ankle,double depth,double bend,double cuff,double y,double trail){
   Hip=hip;Knee=knee;Ankle=ankle;Depth=depth;KneeOut=bend;Cuff=cuff;CuffY=y;Trail=trail;
  }
 }
 static readonly LandingRig[] rigs={
  new LandingRig(237,282,342,24,9,59,215,9),
  new LandingRig(237,288,339,13,2,29,230,6),
  new LandingRig(228,279,337,25,10,30,179,7),
  new LandingRig(237,281,340,20,7,29,201,10)
 };
 double impact,shift,stepUp,lagCloth,releaseTurn,seatOffset,headNod;
 static double Pulse(double t,double start,double peak,double end){
  return Smooth((t-start)/(peak-start))*Smooth((end-t)/(end-peak));
 }
 int LandingFrame(double t,int blink){
  double age=t-settle,s=age-contact;
  releaseTurn=Smooth(age/(contact*.62));
  if(releaseTurn<1&&drop>.3)return 19;
  bool stumble=landing==Landing.Stumble,plop=landing==Landing.Plop;
  double strength=landing==Landing.Soft?.36:plop?1.24:1;
  double bend=Pulse(s,-.035,.132,landing==Landing.Soft?.46:.58);
  impact=strength*(bend+.13*Pulse(s,.38,.49,.66));
  shift=stumble?leanSide*(.047*Pulse(s,-.13,.115,.48)-.009*Pulse(s,.4,.55,.77)):0;
  stepUp=stumble?leanSide*(15*Pulse(s,-.2,.015,.18)-12*Pulse(s,.14,.28,.43)):0;
  headNod=(stumble?.025*leanSide:-.031)*impact;
  lagCloth=strength*(-Pulse(s,-.18,-.035,.12)+.86*Pulse(s,.04,.205,.4)-.34*Pulse(s,.3,.44,.64));
  if(plop&&s>=.125&&s<1.56){
   impact=0;headNod=.093*Pulse(s,.28,.65,1.42);
   seatOffset=SeatHeight()-6*Pulse(s,.13,.27,.53)-9*Smooth((s-1.39)/.17);
   return 14;
  }
  if(plop&&s>=1.56)impact=1.15*(1-Smooth((s-1.56)/.39));
  if(s<-.05)return stumble?5:2;
  if(s<.185)return 4;
  if(landing==Landing.Soft&&s>.32)return blink;
  if(plop)return 9;
  if(stumble)return s<.42?5:s<.85?9:blink;
  return s<.34?2:blink;
 }
 readonly int[] seatHeights=new int[4];
 int SeatHeight(){
  if(seatHeights[outfit]==0){
   var sheet=outfit==0?frames:looks[outfit];
   seatHeights[outfit]=Sole(sheet[0])-Sole(sheet[14]);
  }
  return seatHeights[outfit];
 }
 static int Sole(int[] art){
  for(int y=H-1;y>220;y--)for(int x=129;x<=191;x++)if((uint)art[y*W+x]>>24>128)return y;
  return 365;
 }
 Offset LandMotion(double x,double y,double t){
  if(scene==19){
   double f=releaseTurn;
   var o=Hanging(x,y,t);
   // Rotate the hanging pose back toward vertical about its centre of mass.
   double a=.285*f, c=Math.Cos(a), s=Math.Sin(a);
   o.x+=(x-160)*(1-c)-(y-206)*s;
   o.y+=(y-206)*(1-c)+(x-160)*s;
   // The fabric pinched at the back relaxes before the feet touch.
   double sx=x-o.x,sy=y-o.y;
   double grip=Smooth((sx-146)/24)*Smooth((237-sx)/50)*Smooth((194-sy)/64);
   o.y+=f*grip*(184-sy)*.49;
   return o;
  }
  double dx=x-160;
  if(scene==14){
   double tuck=(outfit==1?28:outfit==0?33:40)*Smooth((t-settle-contact-.125)/.17)*(1-Smooth((t-settle-contact-1.35)/.21));
   double nod=headNod*Smooth((212+tuck-y)/62);
   double seatedAnkle=outfit==0?337:330;
   double foldLeg=Clamp((seatedAnkle-y+seatOffset)/(seatedAnkle-231-tuck));
   // The side ponytail and bow drop with the torso, outside the bent legs.
   double outside=Smooth((Math.Abs(dx)-40)/27);
   foldLeg+=(1-foldLeg)*outside*(outfit==2?.78:.46);
   double gather=Math.Tanh(dx/13)*Pulse(y,207+tuck,268+tuck*.5,seatedAnkle);
   return new Offset{x=-(y-140-tuck)*nod+gather*tuck*.08,y=seatOffset+tuck*foldLeg+dx*nod};
  }
  var r=rigs[outfit];
  // Solve the thigh and shin separately, with the shoe planted at the ankle.
  double bend=r.Depth*impact;
  double side=Math.Tanh(dx/10);
  double lift=outfit==0?Math.Max(0,-stepUp)*.55*Smooth((-dx-6)/10):
              Math.Max(0,stepUp*Math.Tanh(dx/4))*(outfit==1?.42:1);
  double ankle=r.Ankle-lift;
  double knee=r.Knee+bend*.52-lift*.52;
  double hip=r.Hip+bend;
  double v=y<hip?y-bend:y<knee?r.Hip+(y-hip)*(r.Knee-r.Hip)/(knee-hip):
           y<ankle?r.Knee+(y-knee)*(r.Ankle-r.Knee)/(ankle-knee):y+lift;
  double leg=Smooth((48-Math.Abs(dx))/19);
  double upper=Smooth((r.Ankle-y)/(r.Ankle-hip));
  double fabric=Smooth((Math.Abs(dx)-39)/26)*Smooth((y-158-bend)/53)*Smooth((374-y)/45);
  double kneeWeight=Pulse(y,hip-12,knee,ankle);
  double cuff=Bell((Math.Abs(dx)-r.Cuff)/19,(v-r.CuffY)/36);
  double roll=headNod*Smooth((186-v)/51);
  double ox=(338-y)*shift*Smooth((345-y)/86)-(v-139)*roll;
  // Crossed boots bend together. Never fold the inner silhouette across itself.
  double kneeDir=outfit==0?-1:outfit==1?.42:outfit==2?.56*side-.33:.33*side+.56;
  ox+=leg*.68*kneeDir*r.KneeOut*kneeWeight*impact;
  ox+=side*(fabric*r.Trail*.37*lagCloth+cuff*(outfit==2?6:3)*impact);
  double oy=(y-v)*leg+(1-leg)*bend*upper+dx*roll;
  oy+=lagCloth*(fabric*r.Trail+cuff*4);
  return new Offset{x=ox,y=oy};
 }
 void CheckLanding(){
  if(ChooseLanding(50,false,1,0)!=Landing.Soft||ChooseLanding(300,false,1,0)!=Landing.Bend||
     ChooseLanding(1020,false,1,0)!=Landing.Stumble||ChooseLanding(10,true,1,20)!=Landing.Plop||
     ChooseLanding(25,false,4,0)!=Landing.Plop)throw new Exception("landing selection");
  landing=Landing.Stumble;contact=.2;settle=50;
  foreach(int direction in new[]{-1,0,1}){
   leanSide=direction;
   for(int j=0;j<95;j++){
    double t=settle+contact+j*.01;
    scene=LandingFrame(t,0);
    double drift=LandMotion(160,106,t).x*direction;
    if(drift>13||drift< -3||(direction==0&&Math.Abs(shift)>.0001))throw new Exception("landing sway");
   }
  }
  int old=outfit;Point saved=Location;
  using(var b=new Bitmap(6*213,4*327))
  using(var g=Graphics.FromImage(b)){
   g.Clear(Color.LavenderBlush);
   for(int j=1;j<6;j+=2)g.FillRectangle(Brushes.AliceBlue,j*213,0,213,4*327);
   double[] times={-.105,.13,.13,.115,.58,2.02};
   Landing[] kinds={Landing.Bend,Landing.Soft,Landing.Bend,Landing.Stumble,Landing.Plop,Landing.Plop};
   for(int n=0;n<4;n++){
    Dress(n);changeAt=-20;cs=1;sn=0;drag=false;drop=1;carry=0;
    for(int i=0;i<times.Length;i++){
     settle=start=60;contact=.23;duration=2.28;landing=kinds[i];leanSide=1;
     double t=start+contact+times[i];
     int pose=LandingFrame(t,0);Render(t,pose);
     using(var f=new Bitmap(W,H,W*4,PixelFormat.Format32bppPArgb,bits)){
      g.SetClip(new Rectangle(i*213,n*327,213,327));
      g.DrawImageUnscaled(f,i*213-54,n*327-48-(i==0?18:0));g.ResetClip();
     }
    }
    foreach(int size in new[]{60,100}){
     zoom=size;
     for(int k=0;k<4;k++){
      landing=(Landing)k;settle=start=80;duration=2.28;contact=.235;from=saved;to=saved;
      for(int j=0;j<70;j++){
       double t=80+j/31.0;scene=LandingFrame(t,0);
       if(scene!=14&&scene!=19&&j>23&&Math.Abs(LandMotion(149,360,t).y)>.01)throw new Exception("shoe drift");
      }
      MoveLanding(82.5);if(duration!=0||Location!=saved)throw new Exception("landing exit");
     }
    }
   }
   b.Save("landing.png",ImageFormat.Png);
  }
  settle=start=90;duration=1;landing=Landing.Bend;contact=.235;drag=pressed=false;
  OnMouseDown(new System.Windows.Forms.MouseEventArgs(System.Windows.Forms.MouseButtons.Left,1,160,120,0));
  if(LandingNow||!pressed)throw new Exception("landing interrupt");
  pressed=false;Capture=false;settle=-10;drop=0;Dress(old);
 }
}

