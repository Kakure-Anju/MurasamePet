using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.IO;
using System.Linq;
partial class Pet {
 QuotaBubble bubble;
 bool BubbleOpen {get{return bubble!=null&&!bubble.IsDisposed&&bubble.Visible;}}
 void ToggleQuota(){
  if(BubbleOpen){bubble.Hide();return;}
  OpenQuota("");
 }
 void OpenQuota(string headline){
  if(bubble==null||bubble.IsDisposed)bubble=new QuotaBubble(this);
  bubble.Open(headline);
 }
 class QuotaBubble : Form {
  readonly Pet pet;
  readonly Timer clock=new Timer{Interval=60};
  double expires,repaint;
  string headline;
  bool right;
  const int Wd=344,Ht=197;
  protected override bool ShowWithoutActivation{get{return true;}}
  protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x08000000;return p;}}
  public QuotaBubble(Pet p){
   pet=p;DoubleBuffered=true;TopMost=true;ShowInTaskbar=false;FormBorderStyle=FormBorderStyle.None;
   StartPosition=FormStartPosition.Manual;ClientSize=new Size(CardPx(Wd),CardPx(Ht));BackColor=Color.FromArgb(255,250,244);Cursor=Cursors.Hand;
   VisibleChanged+=delegate{clock.Enabled=Visible;};
   clock.Tick+=delegate{
    if(!pet.Visible){Hide();return;}
    if(Bounds.Contains(Cursor.Position))expires=pet.Now+3;
    if(pet.Now>expires){Opacity=Math.Max(.01,Opacity-.16);if(Opacity<.02)Hide();return;}
    if(Opacity<1)Opacity=1;
    Follow();if(pet.Now>=repaint){repaint=pet.Now+.75;Invalidate();}
   };
   MouseClick+=(s,e)=>{Hide();if(e.Button==MouseButtons.Right||(!pet.codexOn&&e.Y>CardPx(40)))pet.ShowPanel(6);};
  }
  GraphicsPath Shape(){
   var path=new GraphicsPath();
   path.AddArc(2,2,38,38,180,90);path.AddArc(286,2,38,38,270,90);
   path.AddBezier(324,73,324,83,332,91,342,97);
   path.AddBezier(342,97,335,100,329,101,324,101);
   path.AddArc(286,156,38,38,0,90);path.AddArc(2,156,38,38,90,90);path.CloseFigure();
   if(right)using(var m=new Matrix(-1,0,0,1,Wd,0))path.Transform(m);
   return path;
  }
  void Follow(){
   var r=Screen.FromControl(pet).WorkingArea;
   int cx=pet.Left+160,gap=(int)(103*pet.ScalePet);
   bool flip=cx-gap-Width<r.Left && r.Right-cx>cx-r.Left;
   if(Region==null||flip!=right){
    right=flip;using(var shape=Shape())using(var border=new Pen(Color.Black,3)){
     using(var scale=new Matrix()){scale.Scale(CardZoom,CardZoom);shape.Transform(scale);}var mask=new Region(shape);shape.Widen(border);mask.Union(shape);Region=mask;
    }
    Invalidate();
   }
   int x=right?cx+gap:cx-gap-Width,y=pet.Top+pet.FootY-(int)(212*pet.ScalePet)-CardPx(95);
   x=Math.Max(r.Left,Math.Min(x,r.Right-Width));y=Math.Max(r.Top,Math.Min(y,r.Bottom-Height));
   var player=pet.card;
   if(player!=null&&player.Visible&&player.Bounds.IntersectsWith(new Rectangle(x,y,Width,Height))){
    if(player.Top-Height-6>=r.Top)y=player.Top-Height-6;
    else if(player.Bottom+Height+6<=r.Bottom)y=player.Bottom+6;
   }
   Location=new Point(x,y);
  }
  public void Open(string title){
   headline=title;expires=pet.Now+8;Opacity=1;Follow();if(!Visible)Show(pet);Invalidate();
  }
  static void Write(Graphics g,string text,int x,int y,int w,int px,Color color,bool bold=false,bool end=false){
   using(var f=FaceFont(CardPx(px),bold))WriteCard(g,text,f,x,y,w,25,color,end);
  }
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.ScaleTransform(CardZoom,CardZoom);g.SmoothingMode=SmoothingMode.AntiAlias;int x=right?18:0;
   using(var shape=Shape())using(var paper=new LinearGradientBrush(ClientRectangle,Color.FromArgb(255,236,239),Color.FromArgb(255,252,244),90f))
   using(var edge=new Pen(Color.FromArgb(186,112,139),2)){
    g.FillPath(paper,shape);g.DrawPath(edge,shape);
   }
   Blossom(g,x+28,26,1.84f);
   Write(g,headline==""?"狗修金，额度在这里哦！":headline,x+48,13,239,16,Plum,true);
   Write(g,"×",x+290,12,20,19,Rose);
   Color soft=Color.FromArgb(133,91,108);
   var q=pet.codexOn?pet.shown:null;
   if(q==null){
    Write(g,pet.codexOn?pet.taskStatus:"Codex 联动还没开启哦。",x+24,70,282,15,Plum,true);
    Write(g,pet.codexOn?"等有新的额度记录，吾辈就能看到了。":"点这里，去设置里开启吧。",x+24,105,286,14,Rose);
   }else{
    for(int i=0;i<2;i++){
     var w=i==0?q.primary:q.secondary;int y=46+i*49;
     Write(g,w==null?"长期额度":w.Title,x+23,y,75,14,Plum,true);
     TimeSpan left=w==null?TimeSpan.Zero:w.Reset-DateTime.UtcNow;
     if(left.TotalSeconds<=0){Write(g,w==null?"暂无记录":"已到重置时间，等待更新",x+98,y,206,13,soft,false,true);continue;}
     Color tint=w.Left<20?Color.FromArgb(199,85,55):i==0?Color.FromArgb(53,130,109):Rose;
     Write(g,"剩余 "+w.Left+"%",x+99,y,86,15,tint,true);
     Write(g,Remaining(left)+"后重置",x+181,y,122,13,soft,false,true);
     using(var pen=new Pen(Color.FromArgb(237,218,217),6)){
      pen.StartCap=pen.EndCap=LineCap.Round;g.DrawLine(pen,x+26,y+32,x+300,y+32);
      pen.Color=tint;if(w.Left>0)g.DrawLine(pen,x+26,y+32,x+26+274*w.Left/100f,y+32);
     }
    }
    Write(g,pet.taskStatus,x+22,138,287,13,Plum);
   }
   DateTime recorded=pet.quotaStamp;
   string stamp=testing?"演示数据":q==null?"Codex":"记录于 "+recorded.ToLocalTime().ToString("MM/dd HH:mm");
   Write(g,stamp,x+22,161,176,12,soft);Write(g,"右键 · 设置",x+195,161,108,12,Rose,false,true);
  }
  protected override void Dispose(bool disposing){if(disposing)clock.Dispose();base.Dispose(disposing);}
 }
 DateTime quotaStamp;

 readonly string alertFile=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"codex-voices.ini");
 readonly string[] alerts={"M151_问候","M070_安慰","M124_呼唤","M139_呼唤"};
 bool alertSound=true;
 int queuedAlert=-1;
 double alertDeadline;
 void ReadAlerts(){
  if(testing)return;
  try{
   var a=File.ReadAllLines(alertFile);if(a.Length!=5)return;
   alertSound=a[0]=="True";
   for(int i=0;i<4;i++)if(a[i+1]==""||captions.ContainsKey(a[i+1]))alerts[i]=a[i+1];
  }catch(IOException){}catch(UnauthorizedAccessException){}
 }
 void SaveAlerts(){
  if(testing)return;
  try{File.WriteAllLines(alertFile,new[]{alertSound.ToString()}.Concat(alerts).ToArray());}
  catch(IOException){}catch(UnauthorizedAccessException){}
 }
 void AlertOptions(){
  using(var f=new Form{Text="丛雨  ·  Codex 提醒语音",Icon=portrait,TopMost=true,StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,ClientSize=new Size(494,291),BackColor=Color.FromArgb(255,250,244),Font=panel.Font}){
   var ids=new[]{""}.Concat(captions.Keys.OrderBy(k=>k)).ToArray();
   var titles=new[]{"任务结束","任务中止","额度不足","额度刷新"};
   for(int j=0;j<4;j++){
    int i=j,y=22+53*j;
    var box=new ComboBox{Left=106,Top=y+4,Width=270,DropDownWidth=440,DropDownStyle=ComboBoxStyle.DropDownList,MaxDropDownItems=12};
    box.Items.AddRange(ids.Select(k=>k==""?"仅气泡":Chinese(k)+"  ·  "+k).ToArray());
    box.SelectedIndex=Array.IndexOf(ids,alerts[i]);
    box.SelectedIndexChanged+=delegate{if(box.SelectedIndex>=0){alerts[i]=ids[box.SelectedIndex];SaveAlerts();}};
    f.Controls.AddRange(new Control[]{Note(titles[i],21,y,85),box,Tile("试听",391,y-2,80,delegate{if(alerts[i]!="")Play(alerts[i],true,Now);})});
   }
   f.Controls.Add(Note("选择后自动保存。主动试听使用当前音量，可临时绕过静音。",20,237,467));
   StyleWindow(f);if(testing){f.Show();Shot(f,"alert-options");f.Close();}else f.ShowDialog(panel);
  }
 }
 void NotifyCodex(string msg,int kind){
  if(NoGameAlerts||!codexOn||!notices||paused||!Visible||msg=="")return;
  OpenQuota(msg.Trim());
  queuedAlert=kind;alertDeadline=Now+6;PlayAlert();
 }
 void PlayAlert(){
  if(queuedAlert<0)return;
  double t=Now;
  if(NoGameAlerts||!alertSound||!codexOn||!notices||muted||volume<=0||paused||!Visible||chooser!=null||t> alertDeadline){queuedAlert=-1;return;}
  if(t<audioEnd||pending>=0||drag||MenuActive)return;
  string id=alerts[queuedAlert];queuedAlert=-1;
  if(id!="")Play(id,false,t);
 }
 static void Shot(Form f,string name){
  using(var b=new Bitmap(f.Width,f.Height)){
   f.DrawToBitmap(b,new Rectangle(Point.Empty,b.Size));b.Save(name+".png",System.Drawing.Imaging.ImageFormat.Png);
  }
 }
 void TestBubble(){
  foreach(var id in alerts)if(!captions.ContainsKey(id))throw new Exception("missing voice");
  bool wasMuted=muted;int prior=volume;volume=25;muted=true;
  for(int i=0;i<4;i++){
   queuedAlert=i;alertDeadline=Now+6;PlayAlert();if(queuedAlert!=-1)throw new Exception("mute");
   double seconds;Sample(alerts[i],volume,out seconds);if(seconds<=0)throw new Exception("alert sample");
  }
  muted=wasMuted;volume=prior;
  AlertOptions();
  var old=Location;var r=Screen.FromControl(this).WorkingArea;
  for(int i=0;i<2;i++){
   Location=new Point(i==0?r.Right-Width:r.Left,r.Bottom-Height);
   ToggleQuota();if(!BubbleOpen||!r.Contains(bubble.Bounds))throw new Exception("bubble position");
   Shot(bubble,"quota"+i);ToggleQuota();if(BubbleOpen)throw new Exception("toggle");
  }
  shown.primary.used_percent=92;OpenQuota("5 小时额度只剩 8% 啦！");Shot(bubble,"quota-low");
  bubble.Hide();Location=old;
 }
}





