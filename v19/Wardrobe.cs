using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;
partial class Pet {
 Action refreshOutfit;
 int outfit;
 static readonly string[] Clothes={"刀服","浴衣","制服","私服"};
 string Signature {get{return outfit==1?"摇团扇":outfit==2?"理领结":outfit==3?"提袖礼":"伸懒腰";}}
 string Secondary {get{return outfit==1?"赏灯":outfit==2?"读书":outfit==3?"展袖舞":"拔刀";}}
 static int ReadOutfit(string s){return s=="True"||s=="1"?1:s=="2"?2:s=="3"?3:0;}
 readonly int[][][] looks=new int[4][][];
 void Dress(int n){
  if(n==4)n=(outfit+1+rng.Next(3))%4;
  Detach();Wake(Now);duration=0;resume=Now+1;
  actEnd=angry=joy=dizzy=affection=lastProtest=-20;
  posture=goal=originPose=0;sincePose=-10;outfit=n;UpdateOutfit();changeAt=Now;Remember();if(refreshOutfit!=null)refreshOutfit();
 }
 void UpdateOutfit(){
  if(outfit>0&&looks[outfit]==null)looks[outfit]=outfit==1?SummerArt():LoadLook(outfit);
  var items=((ToolStripMenuItem)ContextMenuStrip.Items["acts"]).DropDownItems;
  items[1].Text=Signature;items[2].Text=Secondary;items[3].Text=outfit>0?"闹别扭":"背身闹别扭";
 }
 Bitmap OutfitPortrait(){
  var b=new Bitmap(W,H,PixelFormat.Format32bppPArgb);
  var data=b.LockBits(new Rectangle(0,0,W,H),ImageLockMode.WriteOnly,b.PixelFormat);
  Marshal.Copy(outfit>0?looks[outfit][0]:frames[0],0,data.Scan0,W*H);b.UnlockBits(data);return b;
 }
 static int[] FitFrame(Bitmap img,Rectangle src,Rectangle dst,bool flip){
  using(var b=new Bitmap(W,H,PixelFormat.Format32bppPArgb)){
   using(var g=Graphics.FromImage(b)){
    g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.Half;
    if(flip){g.TranslateTransform(W,0);g.ScaleTransform(-1,1);}
    g.DrawImage(img,dst,src,GraphicsUnit.Pixel);
   }
   var data=b.LockBits(new Rectangle(0,0,W,H),ImageLockMode.ReadOnly,b.PixelFormat);
   int[] a=new int[W*H];Marshal.Copy(data.Scan0,a,0,a.Length);b.UnlockBits(data);
   for(int i=0;i<a.Length;i++)if((uint)a[i]>>24<34)a[i]=0;
   return a;
  }
 }
 // Hand cutouts in the top-left cell. The fixed layer retains the bow and hair.
 readonly int[][][] greetings=new int[4][][];
 void PrepareGreeting(Bitmap sheet,int n){
  var steps=greetings[n]=new int[17][];
  int[] line=n==2?new[]{184,145,194,116,204,112,219,114,226,112,235,133,248,129,254,134,246,157,242,162,243,166,235,172,222,175,215,167,187,155}
                 :new[]{187,146,194,122,209,110,222,111,225,115,231,114,235,128,237,138,243,134,250,136,249,143,239,160,235,166,231,170,217,169,209,160,189,147};
  Point[] poly=new Point[line.Length/2];
  for(int j=0;j<poly.Length;j++)poly[j]=new Point(line[2*j]-150,line[2*j+1]-90);
  using(var path=new GraphicsPath())
  using(var plate=sheet.Clone(new Rectangle(150,90,130,110),PixelFormat.Format32bppArgb))
  using(var hand=new Bitmap(130,110)){
   path.AddPolygon(poly);
   for(int y=0;y<90;y++)for(int x=20;x<110;x++){
    if(!path.IsVisible(x,y))continue;
    hand.SetPixel(x,y,plate.GetPixel(x,y));
    plate.SetPixel(x,y,Color.Transparent);
   }
   int px=n==2?81:75,py=n==2?80:78;
   for(int j=0;j<17;j++){
    using(var b=new Bitmap(65,55,PixelFormat.Format32bppPArgb)){
     using(var g=Graphics.FromImage(b)){
      g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.Half;
      g.TranslateTransform(2-78,58-104);g.ScaleTransform(316f/627,316f/627);g.TranslateTransform(150,90);
      g.DrawImage(plate,0,0,130,110);
      g.TranslateTransform(px,py);g.RotateTransform(-j*.88f);
      g.DrawImage(hand,-px,-py,130,110);
     }
     var d=b.LockBits(new Rectangle(0,0,65,55),ImageLockMode.ReadOnly,b.PixelFormat);
     var a=steps[j]=new int[65*55];Marshal.Copy(d.Scan0,a,0,a.Length);b.UnlockBits(d);
     for(int i=0;i<a.Length;i++)if((uint)a[i]>>24<34)a[i]=0;
    }
   }
  }
 }
 int[][] LoadLook(int n){
  var a=new int[24][];
  using(var stream=typeof(Pet).Assembly.GetManifestResourceStream(n==2?"q1716":"q1717"))using(var baseImage=new Bitmap(stream))for(int k=0;k<14;k++)
   using(var img=DrawFace(k,n,baseImage))a[k]=FitFrame(img,new Rectangle(0,0,1024,1536),new Rectangle(52,n==2?51:54,216,324),false);
  int[] slots={17,19,14,16,20,23,21,15};
  for(int j=0;j<2;j++)
   using(var input=typeof(Pet).Assembly.GetManifestResourceStream((j==0?"p":"e")+(1714+n)))
   using(var img=new Bitmap(input)){
    int size=img.Width/2;if(j==0){PrepareGreeting(img,n);BuildRun(img,n);}
    for(int q=0;q<4;q++){
     int k=slots[4*j+q],width=k==16?302:k==14?300:316;
     var src=new Rectangle(q%2*size,q/2*size,size,size);
     var dst=new Rectangle((W-width)/2,k==14?64:k==16?61:58,width,width);
     a[k]=FitFrame(img,src,dst,false);
     if(k==16)a[18]=FitFrame(img,src,dst,true);
    }
   }
  a[19]=LiftArt(n);a[22]=a[7];return a;
 }
 int[] CostumePixels(int pose,double t){
  double elapsed=t<actEnd?t-actStart:t-touched-76;
  if(outfit==1){
   if(pose==20){
    var patch=fans[(int)Math.Round(9+9*Math.Sin(t*6))];
    for(int j=0;j<60;j++)Array.Copy(patch,j*78,looks[1][20],(108+j)*W+160,78);
   }
   return looks[1][pose];
  }
  if(pose==16||pose==18)return RunFrame(pose==18);if(pose==20&&elapsed>.62&&elapsed<2.45)pose=23;
    if(pose==17){
   var a=greetings[outfit][(int)Math.Round(8-8*Math.Cos(t*6))];
   for(int j=0;j<55;j++)Array.Copy(a,j*65,looks[outfit][17],(104+j)*W+78,65);
  }
  return looks[outfit][pose];
 }
 Offset CostumeMotion(double u,double v,double t){
  double x=u-160,y=v-370,dx=0,dy=0;
  double far=Smooth((Math.Abs(x)-46)/44)*Smooth((v-143)/85)*Smooth((339-v)/50);
  double breathe=Math.Sin(t*1.9);

  if(scene==16||scene==18){
   return Travel(u,v,t);
  }else if(scene==15){
   dy=2.5*Smooth(-y/102)*Math.Sin(t*1.45);
  }else if(scene==14){
   return Seated(u,v,t);
  }else{
   double elapsed=t<actEnd?t-actStart:t-touched-76;
   double lean=scene==17?.009*Math.Sin(t*3):scene==22?.055*Math.Sin(t*4):.007*Math.Sin(t*1.4);
   if(scene==21&&outfit==3){lean=.085*Math.Sin(t*4);dy+=10*Math.Abs(Math.Sin(t*4));}
   if(outfit==1&&scene==21){
    double pendulum=.063*Math.Sin(t*3.7)*Smooth((u-222)/7)*Smooth((v-94)/22)*Smooth((203-v)/8);
    dx+=(v-95)*pendulum;dy-=(u-251)*pendulum;
   }if(outfit==1&&scene==20)lean=.008*Math.Sin(t*2.8);if(scene==20&&outfit!=1){
    double nod=Smooth((elapsed-.28)/.5)*Smooth((2.76-elapsed)/.5);
    dy+=(outfit==3?-11:4)*nod*Smooth((281-v)/118);
    if(outfit==2)dx+=Math.Sign(x)*Bell(x/23,(v-163)/16)*2*Math.Sin(elapsed*9);
   }
   if(scene==21&&outfit==2)lean=.012*Math.Sin(t*1.9);
   if(scene==7)lean=.036*Math.Sin(t*12);
   dx+=y*lean;dy-=x*lean;
   dx+=far*2.6*Math.Sin(t*2-v*.017);
   dy+=Smooth(-y/154)*2.8*breathe;
   if(scene<14){
    double eyes=Bell((Math.Abs(x)-12)/6,(v-(outfit==2?109:116)+x*.18)/6);
    dx+=gx*eyes;dy+=gy*eyes*.8;
   }
  }
  return new Offset{x=dx,y=dy};
 }
 void VerifyWardrobe(){
  if(ReadOutfit("True")!=1||ReadOutfit("False")!=0)throw new Exception("legacy");
  zoom=100;changeAt=-10;cs=1;sn=0;
  using(var sheet=new Bitmap(7*268,3*348))
  using(var g=Graphics.FromImage(sheet)){
   g.Clear(Color.FromArgb(246,238,234));
   for(int n=1;n<=3;n++){
    Dress(n);if(ReadOutfit(outfit.ToString())!=n)throw new Exception("save costume");
    Command(Signature);if(action!=20)throw new Exception("signature");
    Command(Secondary);if(action!=21)throw new Exception("secondary");
    actStart=10;actEnd=14;
        using(var samples=new Bitmap(8*150,2*190))
    using(var paint=Graphics.FromImage(samples)){
     paint.Clear(Color.LavenderBlush);
     for(int k=0;k<23;k++){
      Render(11,k);
      if(k<14||k==17||k==16){
       int col=k>=16?k-2:k;
       using(var f=new Bitmap(W,H,W*4,PixelFormat.Format32bppPArgb,bits))
        paint.DrawImage(f,new Rectangle(col%8*150,col/8*190,150,190),k==17?72:123,58,75,95,GraphicsUnit.Pixel);
      }
     }
     samples.Save("faces"+n+".png",ImageFormat.Png);
    }
    int[] list={0,n==1?17:20,20,21,19,14,15};
    for(int j=0;j<list.Length;j++){
     Render(j==1?10.25:11,list[j]);
     using(var f=new Bitmap(W,H,W*4,PixelFormat.Format32bppPArgb,bits))
      g.DrawImage(f,new Rectangle(j*268,(n-1)*348,268,348),10,26,300,390,GraphicsUnit.Pixel);
    }
   }
   sheet.Save("wardrobe.png",ImageFormat.Png);
  }
  for(int i=0;i<10;i++){int prev=outfit;Dress(4);if(prev==outfit)throw new Exception("random");}
  CheckMovement();Dress(0);
 }
}







