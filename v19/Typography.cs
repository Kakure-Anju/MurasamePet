using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
partial class Pet {
 class SoftLabel:Label{
  protected override void OnPaint(PaintEventArgs e){
   e.Graphics.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
   using(var b=new SolidBrush(ForeColor))using(var fmt=new StringFormat{LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter,FormatFlags=Height<Font.Height*2?StringFormatFlags.NoWrap:0})
    e.Graphics.DrawString(Text,Font,b,ClientRectangle,fmt);
  }
 }
 class SpeechBox:Form{
  public string[] lines;
  public int step;
  public SpeechBox(){
   StartPosition=FormStartPosition.Manual;FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;DoubleBuffered=true;Opacity=.99;
  }
  protected override CreateParams CreateParams{get{var cp=base.CreateParams;cp.ExStyle|=0x080000A0;return cp;}}
  protected override bool ShowWithoutActivation{get{return true;}}
  public void Display(Pet pet,string[] text,int w,int lineStep){
   if(lines!=text){
    lines=text;step=lineStep;ClientSize=new Size(w,step*text.Length+16);
    using(var path=Border(0))Region=new Region(path);
    Invalidate();
   }
   var r=Screen.FromControl(pet).WorkingArea;
   int x=pet.Left+(W-Width)/2,y=pet.Top+pet.FootY-(int)(320*pet.ScalePet)-Height-5;
   if(y<r.Top){
    x=pet.Left+160+(int)(110*pet.ScalePet);
    if(x+Width>r.Right)x=pet.Left+160-(int)(110*pet.ScalePet)-Width;
    y=pet.Top+pet.FootY-(int)(240*pet.ScalePet);
   }
   Location=new Point(Math.Max(r.Left,Math.Min(x,r.Right-Width)),Math.Max(r.Top,Math.Min(y,r.Bottom-Height)));
   if(!Visible)Show(pet);
  }
  System.Drawing.Drawing2D.GraphicsPath Border(int n){
   var path=new System.Drawing.Drawing2D.GraphicsPath();
   int w=Width-28-n,h=Height-28-n;
   path.AddArc(n,n,28,28,180,90);path.AddArc(w,n,28,28,270,90);path.AddArc(w,h,28,28,0,90);path.AddArc(n,h,28,28,90,90);path.CloseFigure();return path;
  }
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.Clear(Color.FromArgb(255,250,246));g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
   using(var path=Border(1))using(var pen=new Pen(Color.FromArgb(188,124,150),2))g.DrawPath(pen,path);
   g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
   using(var f=FaceFont(talkPx,true))using(var ink=new SolidBrush(Plum))using(var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})
    for(int i=0;i<lines.Length;i++)g.DrawString(lines[i],f,ink,new PointF(Width/2,8+step*(i+.5f)),fmt);
  }
 }
 SpeechBox subtitle;
 void HideSubtitle(){if(subtitle!=null&&subtitle.Visible)subtitle.Hide();}
 static string family="Microsoft YaHei UI";
 static int uiPx=18,talkPx=20;
 static bool followSize=true;
 static float UiZoom {get{return uiPx/15f;}}
 static float CardZoom {get{return uiPx/12.5f;}}
 static readonly string typeFile=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"typography.ini");
 static string[] faces;
 static void ReadType(){
  var installed=FontFamily.Families.Select(x=>x.Name).ToArray();
  faces=new[]{"Noto Sans SC","Microsoft YaHei UI","微软雅黑","等线","幼圆","Noto Serif SC","楷体","华文中宋","黑体","宋体","WPS灵秀黑"}.Where(installed.Contains).ToArray();
  if(faces.Length==0)faces=new[]{"Microsoft YaHei UI"};
  family=faces[0];
  if(testing){
   if(Environment.GetEnvironmentVariable("PET_TEST_LARGE")=="1"){uiPx=24;talkPx=30;}
   else if(Environment.GetEnvironmentVariable("PET_TEST_UI")=="17"){uiPx=17;talkPx=19;}
   return;
  }
  try{
   var v=File.ReadAllLines(typeFile);int a,b;
   if(v.Length==4&&int.TryParse(v[1],out a)&&int.TryParse(v[2],out b)){
    if(faces.Contains(v[0]))family=v[0];
    uiPx=Math.Min(24,Math.Max(14,a));talkPx=Math.Min(30,Math.Max(14,b));followSize=v[3]!="False";
   }
  }catch(IOException){}catch(UnauthorizedAccessException){}
 }
 static int Sc(float v){return (int)Math.Round(v*UiZoom);}
 static int CardPx(float v){return (int)Math.Round(v*CardZoom);}
 static Font FaceFont(float px,bool bold=false){return new Font(family,px,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);}
 static void ScaleItems(Control parent,float factor=0){
  if(factor==0)factor=UiZoom;
  Func<float,int> scale=v=>(int)Math.Round(v*factor);
  foreach(Control c in parent.Controls){
   var r=c.Bounds;
   c.SuspendLayout();
   if(c is Panel)ScaleItems(c,factor);
   if(c.Font.Bold)c.Font=FaceFont(scale(c.Font.Size),true);
   if(c is ListView)foreach(ColumnHeader col in ((ListView)c).Columns)col.Width=scale(col.Width);
   var box=c as ComboBox;if(box!=null&&box.DropDownWidth>box.Width)box.DropDownWidth=scale(box.DropDownWidth);
   if(c is CheckedListBox)((CheckedListBox)c).ColumnWidth=scale(((CheckedListBox)c).ColumnWidth);
   c.Bounds=new Rectangle(scale(r.Left),scale(r.Top),scale(r.Width),scale(r.Height));
   c.ResumeLayout();
  }
 }
 static void StyleWindow(Form f){
  f.AutoScaleMode=AutoScaleMode.None;f.SuspendLayout();
  Size initial=f.ClientSize;
  var work=Screen.FromPoint(Cursor.Position).WorkingArea;
  int w=Sc(initial.Width),h=Sc(initial.Height);
  bool scroll=w>work.Width-22||h>work.Height-55;
  f.MinimumSize=Size.Empty;
  f.ClientSize=new Size(Math.Min(work.Width-22,w+(scroll?18:0)),Math.Min(work.Height-55,h+(scroll?18:0)));
  ScaleItems(f);f.Font=FaceFont(uiPx);
  if(scroll){f.AutoScroll=true;f.AutoScrollMinSize=new Size(w,h);}
  if(f.FormBorderStyle==FormBorderStyle.Sizable)f.MinimumSize=f.Size;
  f.ResumeLayout(true);
 }
 static void WriteCard(Graphics g,string text,Font f,int x,int y,int w,int h,Color color,bool end=false){
  var state=g.Save();g.ResetTransform();
  g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
  using(var ink=new SolidBrush(color))using(var fmt=new StringFormat(StringFormat.GenericTypographic){Alignment=end?StringAlignment.Far:StringAlignment.Near,LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap|StringFormatFlags.NoClip})
   g.DrawString(text,f,ink,new RectangleF(CardPx(x),CardPx(y),CardPx(w),CardPx(h)),fmt);
  g.Restore(state);
 }
 static int RingBase(int radius,int px,bool sync){return sync?(int)Math.Round(radius*px/15.0):radius;}
 void Typography(int page){
  using(var f=Sheet("字体与字号",580,434)){
   f.Font=new Font("Microsoft YaHei UI",18,GraphicsUnit.Pixel);f.Icon=portrait;f.StartPosition=FormStartPosition.CenterParent;
   var choice=Drop(f,156,24,390,faces,Array.IndexOf(faces,family));
   var size=Number(f,156,78,14,24,uiPx);var talk=Number(f,156,128,14,30,talkPx);
   var sync=new SwitchBox{Text="圆环半径随界面字号缩放",ForeColor=Plum,Left=28,Top=180,Width=310,Height=38,Checked=followSize};
   var ring=Note("",338,182,231);
   var sample=new Panel{Left=29,Top=227,Width=522,Height=123,BackColor=Color.White};
   f.Controls.AddRange(new Control[]{Note("界面字体",28,23,126),Note("界面字号",28,76,126),Note("台词字号",28,127,126),
    Note("像素   ·   面板、卡片和圆环",245,76,320),Note("像素   ·   角色对话气泡",245,127,320),sync,ring,sample});
   Action update=delegate{
    ring.Text="基准 "+ringRadius+" → "+RingBase(ringRadius,(int)size.Value,sync.Checked)+" px";sample.Invalidate();
   };
   sample.Paint+=(sender,e)=>{
    var g=e.Graphics;g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
    using(var a=new Font(choice.Text,(float)size.Value,GraphicsUnit.Pixel))
    using(var b=new Font(choice.Text,(float)talk.Value,FontStyle.Bold,GraphicsUnit.Pixel))
    using(var ink=new SolidBrush(Plum))using(var accent=new SolidBrush(Rose)){
     g.DrawString("时间与提醒     专注中   18:42",a,ink,18,10);
     g.DrawLine(Pens.MistyRose,20,54,502,54);
     g.DrawString("狗修金，辛苦啦！",b,accent,17,63);
    }
   };
   choice.SelectedIndexChanged+=delegate{update();};size.ValueChanged+=delegate{update();};talk.ValueChanged+=delegate{update();};sync.CheckedChanged+=delegate{update();};update();
   f.Controls.Add(Tile("恢复默认",29,373,135,delegate{choice.SelectedIndex=0;size.Value=18;talk.Value=20;sync.Checked=true;}));
   f.Controls.Add(Tile("取消",275,373,114,delegate{f.Close();}));
   var save=Tile("应用",400,373,151,delegate{
    try{if(!testing)File.WriteAllLines(typeFile,new[]{choice.Text,size.Value.ToString(),talk.Value.ToString(),sync.Checked.ToString()});}
    catch(Exception){MessageBox.Show(f,"无法保存字体设置，请检查桌宠目录。");return;}
    family=choice.Text;uiPx=(int)size.Value;talkPx=(int)talk.Value;followSize=sync.Checked;f.DialogResult=DialogResult.OK;
   });save.BackColor=Plum;save.ForeColor=Ivory;f.Controls.Add(save);f.AcceptButton=save;
   if(testing){f.Show();Shot(f,"fonts");f.Close();return;}
   if(f.ShowDialog(panel)!=DialogResult.OK)return;
  }
  if(card!=null){card.Dispose();card=null;}if(bubble!=null){bubble.Dispose();bubble=null;}
  if(tray!=null)tray.ContextMenuStrip.Font=FaceFont(uiPx);
  ContextMenuStrip.Font=FaceFont(uiPx);
  if(mini!=null){mini.Close();ToggleMini();}
  panel.Close();ShowPanel(page);
 }
}



