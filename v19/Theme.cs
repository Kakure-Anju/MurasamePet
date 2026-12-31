using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
partial class Pet {
 static readonly Color Berry=Color.FromArgb(166,59,94), Blush=Color.FromArgb(253,229,233), Mint=Color.FromArgb(52,124,108), Paper=Color.FromArgb(255,249,246), Dust=Color.FromArgb(120,91,106);
 static GraphicsPath Curve(float x,float y,float w,float h,float rad){
  float d=Math.Min(Math.Min(w,h),rad*2);
  var p=new GraphicsPath();p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);
  p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();return p;
 }
 static void RoundFill(Graphics g,Color color,float x,float y,float w,float h,float r){
  if(w<1||h<1)return;
  using(var p=Curve(x,y,w,h,r))using(var brush=new SolidBrush(color))g.FillPath(brush,p);
 }
 static void Ink(Graphics g,string text,Font font,Color color,RectangleF bounds,bool center=false){
  g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
  using(var brush=new SolidBrush(color))using(var fmt=new StringFormat{Alignment=center?StringAlignment.Center:StringAlignment.Near,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap,Trimming=StringTrimming.EllipsisCharacter})
   g.DrawString(text,font,brush,bounds,fmt);
 }
 static void IconLine(Graphics g,int index,float x,float y,float scale,Color c){
  var s=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(scale,scale);
  using(var pen=new Pen(c,1.65f)){
   pen.StartCap=pen.EndCap=LineCap.Round;pen.LineJoin=LineJoin.Round;
   switch(index){
    case 0:g.DrawLines(pen,new[]{new Point(-8,0),new Point(0,-7),new Point(8,0)});g.DrawLines(pen,new[]{new Point(-6,-1),new Point(-6,7),new Point(6,7),new Point(6,-1)});g.DrawLine(pen,0,7,0,3);break;
    case 1:g.DrawBezier(pen,0,7,-17,-3,-4,-12,0,-4);g.DrawBezier(pen,0,7,17,-3,4,-12,0,-4);break;
    case 2:g.DrawEllipse(pen,-8,-8,16,16);g.DrawArc(pen,-4,-4,8,8,20,155);g.DrawLine(pen,-3,-2,-3,-1);g.DrawLine(pen,3,-2,3,-1);break;
    case 3:for(int i=-2;i<=2;i++){int h=i==0?8:Math.Abs(i)==1?5:2;g.DrawLine(pen,i*4,-h,i*4,h);}break;
    case 4:g.DrawEllipse(pen,-6,-6,12,12);for(int i=0;i<4;i++){g.DrawEllipse(pen,-1.5f,-8,3,3);g.RotateTransform(90);}break;
    case 5:for(int i=-1;i<=1;i++){int j=i==0?3:-3;g.DrawLine(pen,-8,5*i,j-2,5*i);g.DrawLine(pen,j+2,5*i,8,5*i);g.DrawEllipse(pen,j-2,5*i-2,4,4);}break;
    case 6:g.DrawLines(pen,new[]{new Point(-4,-4),new Point(-8,0),new Point(-4,4)});g.DrawLines(pen,new[]{new Point(4,-4),new Point(8,0),new Point(4,4)});g.DrawLine(pen,2,-7,-2,7);break;
    case 7:g.DrawEllipse(pen,-7,-6,14,14);g.DrawLine(pen,-2,-9,2,-9);g.DrawLine(pen,0,-3,0,1);g.DrawLine(pen,0,1,3,3);break;
    case 8:g.DrawArc(pen,-6,-6,12,14,180,180);g.DrawLine(pen,-6,1,-7,5);g.DrawLine(pen,6,1,7,5);g.DrawLine(pen,-7,5,7,5);g.DrawLine(pen,-1,8,1,8);g.DrawLine(pen,0,-8,0,-6);break;
    case 9:g.DrawEllipse(pen,-7,-5,14,13);g.DrawLine(pen,0,-5,2,-9);g.DrawLine(pen,-4,-7,0,-5);g.DrawLine(pen,0,-5,5,-7);break;
   }
  }g.Restore(s);
 }
 class SoftButton:Button{
  public int Symbol=-1;
  public bool Primary,Chip;
  bool over,down;
  public SoftButton(){DoubleBuffered=true;}
  protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);over=true;Invalidate();}
  protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);over=false;Invalidate();}
  protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);down=e.Button==MouseButtons.Left;Invalidate();}
  protected override void OnMouseUp(MouseEventArgs e){down=false;Invalidate();base.OnMouseUp(e);}
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
   bool nav=Symbol>=0,selected=BackColor==Color.MistyRose,accent=Primary||BackColor==Plum&&!nav,hot=over&&Enabled;
   bool danger=Text=="取消任务"||Text.StartsWith("退出丛雨");
   float k=Height/38f;
   Color bg=Parent==null?Paper:Parent.BackColor;
   if(Parent is GameSheet||Parent is PaperPanel||bg.A==0){
    var state=g.Save();g.TranslateTransform(-Left,-Top);InvokePaintBackground(Parent,new PaintEventArgs(g,Bounds));g.Restore(state);
   }else g.Clear(bg);
   Color fill=nav?(selected?Blush:hot?Color.FromArgb(118,68,100):bg):accent?(hot?Rose:Berry):!Enabled?Color.FromArgb(245,237,236):selected?Blush:hot?Color.FromArgb(255,231,235):Chip?Color.FromArgb(249,234,233):Color.White;
   Color ink=!Enabled?Color.FromArgb(160,140,146):nav?(selected?Plum:Ivory):accent?Color.White:danger||selected||hot?Berry:Plum;
   float off=down&&hot?2*k:0;
   if(!nav||selected||hot){
    if(!nav&&!Chip&&Enabled&&!down)RoundFill(g,Color.FromArgb(25,111,53,80),1,3*k,Width-2,Height-4*k,15*k);
    using(var path=Curve(1,1+off,Width-3,Height-4*k,Chip||nav?Height/2:18*k))
    using(var b=new SolidBrush(fill))using(var pen=new Pen(selected?Color.FromArgb(224,158,152):accent?fill:danger?Color.FromArgb(233,175,185):Color.FromArgb(235,210,210),1)){
     g.FillPath(b,path);if(!nav&&Enabled)g.DrawPath(pen,path);
    }
   }
   if(nav)IconLine(g,Symbol,22*k,Height/2+off,k,selected?Berry:Color.FromArgb(250,197,201));
   float left=nav?38*k:1;
   if(Chip&&Text.Length>6){using(var compact=FaceFont(11*k))Ink(g,Text,compact,ink,new RectangleF(0,off-k,Width,Height),true);}
   else Ink(g,Text,Font,ink,new RectangleF(left,off-k,Width-left-2,Height),!nav);
   if(Focused&&ShowFocusCues)using(var path=Curve(4,4,Width-9,Height-10,13*k))using(var pen=new Pen(Gold,2))g.DrawPath(pen,path);
  }
 }
 class SwitchBox:CheckBox{
  public SwitchBox(){
   SetStyle(ControlStyles.UserPaint|ControlStyles.Opaque|ControlStyles.AllPaintingInWmPaint|ControlStyles.ResizeRedraw,true);
   DoubleBuffered=true;Cursor=Cursors.Hand;
  }
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;
   // CheckBox can reuse a button's buffer. Repaint the entire area before the switch.
   g.Clear(Paper);
   if(Parent!=null){
    var state=g.Save();
    try{
     g.TranslateTransform(-Left,-Top);
     using(var bg=new PaintEventArgs(g,Bounds))InvokePaintBackground(Parent,bg);
    }finally{g.Restore(state);}
   }
   g.SmoothingMode=SmoothingMode.AntiAlias;
   float k=Font.Size/15f,h=18*k,w=33*k,y=(Height-h)/2;
   RoundFill(g,Checked?Mint:Color.FromArgb(199,179,187),1,y,w,h,h/2);
   g.FillEllipse(Brushes.White,1+(Checked?w-h:0)+2*k,y+2*k,h-4*k,h-4*k);
   Ink(g,Text,Font,Plum,new RectangleF(w+8*k,0,Width-w-8*k,Height));
   if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,ClientRectangle);
  }
 }
 class SoftSlider:Control{
  public int Minimum,Maximum,Value;
  public event EventHandler ValueChanged;
  public SoftSlider(){SetStyle(ControlStyles.SupportsTransparentBackColor,true);BackColor=Color.Transparent;DoubleBuffered=true;TabStop=true;Cursor=Cursors.Hand;AccessibleRole=AccessibleRole.Slider;}
  void Set(int v){v=Math.Max(Minimum,Math.Min(Maximum,v));if(v==Value)return;Value=v;Invalidate();if(ValueChanged!=null)ValueChanged(this,EventArgs.Empty);}
  void Slide(int x){Set(Minimum+(int)Math.Round((Maximum-Minimum)*Clamp((x-Height*.4)/(Width-Height*.8))));}
  protected override void OnMouseDown(MouseEventArgs e){if(e.Button==MouseButtons.Left){Focus();Capture=true;Slide(e.X);}}
  protected override void OnMouseMove(MouseEventArgs e){if(Capture&&e.Button==MouseButtons.Left)Slide(e.X);}
  protected override void OnMouseUp(MouseEventArgs e){Capture=false;}
  protected override void OnMouseWheel(MouseEventArgs e){Set(Value+Math.Sign(e.Delta));}
  protected override bool IsInputKey(Keys key){return (key>=Keys.Left&&key<=Keys.Down)||base.IsInputKey(key);}
  protected override void OnKeyDown(KeyEventArgs e){
   switch(e.KeyCode){case Keys.Left:case Keys.Down:Set(Value-1);break;case Keys.Right:case Keys.Up:Set(Value+1);break;case Keys.Home:Set(Minimum);break;case Keys.End:Set(Maximum);break;case Keys.PageUp:Set(Value+5);break;case Keys.PageDown:Set(Value-5);break;}
  }
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
   float y=Height*.5f,x=Height*.4f,len=Width-2*x,dx=len*(Value-Minimum)/(Maximum-Minimum),r=Height*.28f;
   RoundFill(g,Color.FromArgb(235,218,221),x,y-3,len,6,3);RoundFill(g,Coral,x,y-3,dx,6,3);
   using(var b=new SolidBrush(Focused?Berry:Coffee))g.FillEllipse(b,x+dx-r,y-r,2*r,2*r);
   Blossom(g,x+dx,y,r/9);
  }
 }

 class TaskList:ListBox{
  readonly ToolTip tip=new ToolTip();string lastTip="";
  protected override void Dispose(bool disposing){if(disposing)tip.Dispose();base.Dispose(disposing);}
  protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);int n=IndexFromPoint(e.Location);var j=n<0?null:(TimedItem)Items[n];string value=j==null?"":j.Label()+(j.Hold?"  已暂停":"  "+Local(j.Due).ToString("MM/dd HH:mm:ss"));if(value!=lastTip){lastTip=value;tip.SetToolTip(this,value);}}
  public TaskList(){
   DrawMode=DrawMode.OwnerDrawFixed;IntegralHeight=false;BorderStyle=BorderStyle.None;BackColor=Paper;
   AccessibleName="计时任务";
  }
  protected override void OnFontChanged(EventArgs e){base.OnFontChanged(e);ItemHeight=(int)Math.Round(Font.Size*2.16);}
  protected override void OnDrawItem(DrawItemEventArgs e){
   if(e.Index<0||e.Index>=Items.Count)return;
   var item=(TimedItem)Items[e.Index];var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
   bool sel=(e.State&DrawItemState.Selected)!=0;var r=e.Bounds;long now=Sec();
   using(var b=new SolidBrush(Paper))g.FillRectangle(b,r);
   RoundFill(g,sel?Blush:Color.White,0,r.Top+1,r.Width-2,r.Height-2,r.Height*.36f);
   string status=item.Hold?"已暂停":item.Ready(now)?"待确认":item.Delayed?"稍后提醒":item.Mask!=0?"重复提醒":new[]{"倒计时","单次提醒","番茄钟"}[item.Kind];
   Color tint=item.Ready(now)?Berry:item.Hold?Dust:Mint;
   using(var dot=new SolidBrush(tint))g.FillEllipse(dot,r.Width*.021f,r.Top+r.Height*.39f,r.Height*.22f,r.Height*.22f);
   float[] start={.05f,.35f,.53f,.73f,.996f};
   string[] texts={item.Title,item.Kind==2&&!item.Hold&&!item.Ready(now)?(item.Break?"休息":"专注")+item.Round+"/"+item.Goal:status,HMS(item.Rem(now)),item.Hold?"—":Local(item.Due).ToString(Local(item.Due).Date==DateTime.Today?"HH:mm:ss":"MM/dd HH:mm")};
   for(int i=0;i<4;i++)Ink(g,texts[i],Font,i==1?tint:i==3?Dust:Plum,new RectangleF(start[i]*r.Width,r.Top,(start[i+1]-start[i])*r.Width,r.Height));
  }
 }
 class EmptyTasks:SoftLabel{
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
   RoundFill(g,Color.FromArgb(249,237,236),0,0,Width,Height,16);
   Blossom(g,Width*.5f,Height*.3f,Height/65f);
   Ink(g,"还没有计时任务，选个时长开始吧",Font,Dust,new RectangleF(0,Height*.43f,Width,Height*.45f),true);
  }
 }
 static void FieldBorder(Control child){
  var parent=child.Parent;float scale=child.Font.Size/15f;
  PaintEventHandler paint=delegate(object sender,PaintEventArgs e){
   if(child.IsDisposed||!child.Visible)return;
   var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
   var r=Rectangle.Inflate(child.Bounds,(int)(6*scale),(int)(4*scale));
   using(var path=Curve(r.X,r.Y,r.Width,r.Height,9*scale))using(var pen=new Pen(child.ContainsFocus?Rose:Color.FromArgb(229,208,212),1)){
    g.FillPath(Brushes.White,path);g.DrawPath(pen,path);
   }
  };
  parent.Paint+=paint;
  child.Enter+=delegate{parent.Invalidate();};child.Leave+=delegate{parent.Invalidate();};
  child.Disposed+=delegate{parent.Paint-=paint;};
 }

 static readonly Color Coral=Color.FromArgb(197,69,67),Coffee=Color.FromArgb(82,49,36),Sand=Color.FromArgb(248,238,218);
 static Bitmap Decor(string id){
  using(var stream=typeof(Pet).Assembly.GetManifestResourceStream(id))using(var img=new Bitmap(stream))return new Bitmap(img);
 }
 static readonly Lazy<Bitmap> Shrine=new Lazy<Bitmap>(()=>Decor("shrine0"));
 static readonly Lazy<Bitmap> Flower=new Lazy<Bitmap>(()=>Decor("flower"));
 static readonly Lazy<Bitmap> Scene=new Lazy<Bitmap>(delegate{
  var b=new Bitmap(1104,621);
  using(var g=Graphics.FromImage(b)){g.Clear(Sand);g.InterpolationMode=InterpolationMode.HighQualityBicubic;
   g.DrawImage(Shrine.Value,0,0,b.Width,b.Height);
   for(int i=1;i<=5;i++)using(var layer=Decor("shrine"+i))g.DrawImage(layer,0,0,b.Width,b.Height);
  }return b;
 });
 class GameSheet:Form{
  public string Banner="系统设定",English="SYSTEM   CONFIG";
  public int Ribbon=176;
  public GameSheet(){DoubleBuffered=true;BackColor=Sand;}
  protected override void OnPaintBackground(PaintEventArgs e){
   var g=e.Graphics;var save=g.Save();g.Clear(Sand);g.TranslateTransform(AutoScrollPosition.X,AutoScrollPosition.Y);
   float k=Font.Size/15f;g.ScaleTransform(k,k);float w=DisplayRectangle.Width/k,h=DisplayRectangle.Height/k;
   g.SmoothingMode=SmoothingMode.AntiAlias;
   g.DrawImage(Shrine.Value,0,0,w,h);
   using(var wash=new SolidBrush(Sand))g.FillRectangle(wash,0,0,w,70);
   using(var b=new SolidBrush(Color.FromArgb(218,39,33,49)))g.FillRectangle(b,0,h-54,w,56);
   for(int i=0;i<3;i++)g.DrawImage(Flower.Value,w-289+i*30,h-48+(i%2)*16,18+i*3,20+i*3);
   var corners=new[]{new Point(0,11),new Point(Ribbon-21,11),new Point(Ribbon+2,36),new Point(Ribbon-21,61),new Point(0,61)};
   using(var b=new LinearGradientBrush(new Point(0,0),new Point(Ribbon,0),Coral,Color.FromArgb(237,120,103)))g.FillPolygon(b,corners);
   using(var b=new SolidBrush(Color.FromArgb(23,255,255,255)))for(int y=0;y<4;y++)for(int x=y%2;x<Ribbon/13-2;x+=2)g.FillRectangle(b,13*x,11+y*12,13,12);
   IconLine(g,Ribbon<165?7:5,24,36,1.24f,Ivory);
   using(var a=FaceFont(20,true))using(var b=FaceFont(8,true)){
    Ink(g,Banner,a,Color.White,new RectangleF(42,13,Ribbon-56,30),true);
    Ink(g,English,b,Ivory,new RectangleF(42,41,Ribbon-56,15),true);
   }
   g.Restore(save);
  }
 }
 class GameTab:Button{
  public int Id;public string English;public bool Selected;
  bool over;
  public GameTab(){
   FlatStyle=FlatStyle.Flat;Cursor=Cursors.Hand;BackColor=Sand;FlatAppearance.BorderSize=0;
   SetStyle(ControlStyles.UserPaint|ControlStyles.Opaque|ControlStyles.AllPaintingInWmPaint|ControlStyles.ResizeRedraw,true);
   DoubleBuffered=true;
  }
  protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);over=true;Invalidate();}
  protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);over=false;Invalidate();}
  protected override void OnPaint(PaintEventArgs e){
   // Every tab owns its full buffer, including the space below the indicator.
   var g=e.Graphics;g.Clear(Sand);float k=Height/56f;g.SmoothingMode=SmoothingMode.AntiAlias;
   if(Selected||over)RoundFill(g,Selected?Color.FromArgb(255,228,211):Color.FloralWhite,k,4*k,Width-2*k,41*k,9*k);
   var color=Selected||over?Coral:Coffee;
   float cx=17*k,cy=26*k;
   var poly=new PointF[6];for(int i=0;i<6;i++)poly[i]=new PointF(cx+(float)Math.Sin(i*Math.PI/3)*14*k,cy+(float)Math.Cos(i*Math.PI/3)*14*k);
   using(var edge=new Pen(color,2*k))using(var brush=new SolidBrush(Selected?Color.FromArgb(255,207,188):Color.FloralWhite)){g.FillPolygon(brush,poly);g.DrawPolygon(edge,poly);}
   IconLine(g,Id,cx,cy,.92f*k,color);
   using(var a=FaceFont(14*k,true))using(var b=FaceFont(8*k,true)){
    Ink(g,Text,a,color,new RectangleF(33*k,7*k,Width-33*k,25*k));
    Ink(g,English,b,Color.FromArgb(147,107,81),new RectangleF(34*k,28*k,Width-34*k,15*k));
   }
   if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,new Rectangle(2,2,Width-4,Height-6),Coffee,Sand);
   if(Selected){
    RoundFill(g,Coral,4*k,47*k,Width-9*k,3*k,2*k);
    using(var br=new SolidBrush(Coral))g.FillPolygon(br,new[]{new PointF(Width/2-5*k,49*k),new PointF(Width/2+5*k,49*k),new PointF(Width/2,54*k)});
   }
  }
 }
 class PaperPanel:Panel{
  public PaperPanel(){BackColor=Paper;DoubleBuffered=true;}
  protected override void OnPaintBackground(PaintEventArgs e){
   var g=e.Graphics;g.Clear(Paper);g.DrawImage(Shrine.Value,-Left,-Top,Parent.ClientSize.Width,Parent.ClientSize.Height);
   using(var b=new SolidBrush(Color.FromArgb(235,Paper)))g.FillRectangle(b,ClientRectangle);
  }
  protected override void OnPaint(PaintEventArgs e){
   base.OnPaint(e);e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
   using(var path=Curve(1,1,Width-3,Height-3,10))using(var pen=new Pen(Color.FromArgb(229,206,186)))e.Graphics.DrawPath(pen,path);
  }
  protected override void OnSizeChanged(EventArgs e){base.OnSizeChanged(e);if(Width>20&&Height>20)using(var p=Curve(0,0,Width,Height,10))Region=new Region(p);}
 }
 class SectionTitle:Label{
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;float k=Height/30f;
   using(var b=new SolidBrush(Color.FromArgb(248,236,227)))for(int y=0;y<3;y++)for(int x=y%2;x<Width/(10*k);x+=2)g.FillRectangle(b,x*10*k,y*10*k,10*k,10*k);
   var state=g.Save();g.TranslateTransform(13*k,15*k);
   using(var b=new SolidBrush(Coral))for(int i=0;i<5;i++){g.FillEllipse(b,-2.3f*k,-8*k,4.6f*k,7*k);g.RotateTransform(72);}
   g.Restore(state);
   using(var font=FaceFont(16*k,true))Ink(g,Text,font,Color.FromArgb(128,55,41),new RectangleF(26*k,0,Width-28*k,Height));
  }
 }
 static void Section(Control area,int col,int row,string caption){
  area.Controls.Add(new SectionTitle{Left=21+col*430,Top=16+row*89,Width=397,Height=30,Text=caption});
 }
 static void Pair(Control area,int col,int row,string label,bool value,Action change){
  Section(area,col,row,label);
  var buttons=new SoftButton[2];
  Action mark=delegate{buttons[0].BackColor=value?Color.MistyRose:Color.White;buttons[1].BackColor=value?Color.White:Color.MistyRose;};
  for(int j=0;j<2;j++){
   bool on=j==0;
   var b=buttons[j]=(SoftButton)Tile(on?"开启":"关闭",114+col*430+j*151,51+row*89,140,delegate{
    if(value==on)return;value=on;mark();change();
   });b.Height=32;area.Controls.Add(b);
  }mark();
 }
 static void Setting(Control area,int col,int row,string caption,int low,int high,int value,string unit,Action<int> update){
  Section(area,col,row,caption);
  int x=26+col*430,y=52+row*89;
  var view=Note(value+unit,x+293,y,103);view.ForeColor=Coffee;
  var bar=new SoftSlider{Left=x,Top=y,Width=280,Height=30,Minimum=low,Maximum=high,Value=value,AccessibleName=caption};
  bar.ValueChanged+=delegate{view.Text=bar.Value+unit;update(bar.Value);};
  area.Controls.AddRange(new Control[]{bar,view});
 }

}
