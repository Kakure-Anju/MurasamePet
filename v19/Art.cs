using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.IO;
partial class Pet{
 static Color Plum=Color.FromArgb(82,42,70),Rose=Color.FromArgb(196,83,116),Gold=Color.FromArgb(219,166,92),Ivory=Color.FromArgb(255,248,235);
 static void Blossom(Graphics g,float x,float y,float size){
  var state=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(size,size);
  using(var b=new SolidBrush(Color.FromArgb(255,184,197)))
  using(var edge=new Pen(Color.FromArgb(175,104,112),.55f)){
   for(int i=0;i<5;i++){g.FillEllipse(b,-2,-6,4,6);g.DrawEllipse(edge,-2,-6,4,6);g.RotateTransform(72);}
  }
  g.FillEllipse(Brushes.Goldenrod,-1.6f,-1.6f,3.2f,3.2f);g.Restore(state);
 }
 static void Glyph(Graphics g,int id){
  var state=g.Save();
  using(var ink=new SolidBrush(Plum))using(var pink=new SolidBrush(Rose))using(var light=new SolidBrush(Ivory))
  using(var stroke=new Pen(Plum,1.8f))using(var fine=new Pen(Ivory,1.4f)){
   stroke.LineJoin=LineJoin.Round;stroke.StartCap=stroke.EndCap=LineCap.Round;
   switch(id){
    case 0:
     using(var h=new GraphicsPath()){
      h.AddBezier(1,-10,-6,-19,-14,-7,1,1);h.AddBezier(1,1,16,-7,8,-19,1,-10);g.FillPath(pink,h);
     }
     g.FillPolygon(ink,new[]{new Point(-15,7),new Point(-8,2),new Point(3,2),new Point(3,5),new Point(-2,6),new Point(4,7),new Point(13,1),new Point(15,3),new Point(6,12),new Point(-6,14)});g.DrawLine(fine,-12,4,-5,14);break;
    case 1:
     g.FillEllipse(ink,-14,-12,23,19);g.FillPolygon(ink,new[]{new Point(-9,1),new Point(-12,11),new Point(0,4)});
     for(int i=-1;i<=1;i++)g.FillEllipse(light,-4+i*5,-4,3,3);
     g.DrawArc(stroke,-4,-5,18,16,-65,213);g.DrawLines(stroke,new[]{new Point(7,11),new Point(13,14),new Point(12,8)});break;
    case 2:
     g.RotateTransform(40);g.FillRectangle(ink,-2,-19,4,12);g.FillEllipse(pink,-6,-8,12,3);
     g.FillPolygon(ink,new[]{new Point(-2,-4),new Point(3,-4),new Point(3,13),new Point(0,19),new Point(-1,11)});for(int q=0;q<3;q++)g.DrawLine(fine,-1,-17+q*3,1,-16+q*3);Blossom(g,9,4,.63f);break;
    case 3:
     g.RotateTransform(38);g.FillEllipse(ink,-7,-18,14,29);g.DrawLine(fine,0,-10,0,12);g.DrawLine(stroke,0,7,0,17);
     g.DrawLine(fine,0,0,7,-6);g.DrawLine(fine,0,5,-8,-2);Blossom(g,9,11,.55f);break;
    case 4:
     for(int i=0;i<8;i++){g.FillRectangle(ink,-3,-15,6,7);g.RotateTransform(45);}
     g.FillEllipse(ink,-11,-11,22,22);g.FillEllipse(light,-6,-6,12,12);g.DrawEllipse(stroke,-4,-4,8,8);break;
    case 5:
     g.FillPolygon(ink,new[]{new Point(-7,-10),new Point(12,-15),new Point(12,-9),new Point(-7,-4)});
     g.DrawLine(stroke,-7,-9,-7,9);g.DrawLine(stroke,11,-12,11,5);
     g.FillEllipse(pink,-16,5,11,8);g.FillEllipse(pink,2,1,11,8);break;
    case 6:
     g.FillPolygon(ink,new[]{new Point(-6,-14),new Point(6,-14),new Point(16,-6),new Point(12,6),new Point(7,4),new Point(9,14),new Point(-9,14),new Point(-7,4),new Point(-12,6),new Point(-16,-6)});
     g.DrawLine(fine,-6,-14,1,-6);g.DrawLine(fine,6,-14,-4,-2);g.FillRectangle(pink,-8,-3,16,5);Blossom(g,3,8,.61f);break;
    case 7:
     g.DrawEllipse(stroke,-15,3,30,10);
     var cake=new[]{new Point(-7,-9),new Point(7,-9),new Point(11,7),new Point(-11,7)};
     g.FillPolygon(Brushes.SandyBrown,cake);g.DrawPolygon(stroke,cake);g.FillEllipse(ink,-8,-12,16,7);g.FillEllipse(pink,0,-16,6,6);g.DrawLine(fine,-5,-3,-6,3);break;
   }
  }g.Restore(state);
 }
 static void Medallion(Graphics g,float x,float y,float size,int id,string label,float hot,bool selected){
  var state=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(size/56,size/56);
  using(var shade=new SolidBrush(Color.FromArgb(60,43,15,47)))g.FillEllipse(shade,-28,-25,57,57);
  if(hot>0)using(var glow=new Pen(Color.FromArgb((int)(80*hot),255,193,135),6))g.DrawEllipse(glow,-29,-29,58,58);
  var c=selected?Color.FromArgb(200,232,189):Color.FromArgb(255,231-(int)(55*hot),201-(int)(13*hot));
  using(var b=new LinearGradientBrush(new Point(0,-28),new Point(0,28),hot>.15?Color.MistyRose:Color.FloralWhite,c))
  using(var edge=new Pen(Gold,1.6f))using(var thin=new Pen(Color.White,1.4f)){
   g.FillEllipse(b,-28,-28,56,56);g.DrawEllipse(edge,-28,-28,56,56);g.DrawEllipse(thin,-26.5f,-26.5f,53,53);edge.Width=.8f;g.DrawEllipse(edge,-24.8f,-24.8f,49.6f,49.6f);
  }
  if(id>=0)Glyph(g,id);
  else{
   using(var font=FaceFont(label.Length<=2?15:13,true))
   using(var brush=new SolidBrush(Plum))using(var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center}){
    if(label.Length>3)label=label.Insert(2,"\n");
    g.DrawString(label,font,brush,new RectangleF(-24,-23,48,46),fmt);
   }
  }
  g.Restore(state);
 }
 static void Hint(Graphics g,string text,float x,float y,int side){
  using(var f=FaceFont(uiPx,true))
  using(var fill=new SolidBrush(Plum))using(var edge=new Pen(Gold,1))using(var p=new GraphicsPath()){
   float w=Math.Min(side-8,g.MeasureString(text,f).Width+20),h=f.GetHeight(g)+8;
   x=Math.Max(4,Math.Min(side-w-5,x-w/2));y=Math.Max(4,Math.Min(side-h-4,y-h/2));
   p.AddArc(x,y,h,h,90,180);p.AddArc(x+w-h,y,h,h,270,180);p.CloseFigure();
   g.FillPath(fill,p);g.DrawPath(edge,p);using(var fmt=new StringFormat{FormatFlags=StringFormatFlags.NoWrap,Trimming=StringTrimming.EllipsisCharacter})g.DrawString(text,f,Brushes.White,new RectangleF(x+8,y+4,w-16,h),fmt);
  }
 }
}




