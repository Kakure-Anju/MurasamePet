using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.IO;
partial class Pet {
 [DllImport("user32.dll")]static extern bool DestroyIcon(IntPtr handle);
 int ringRadius=175,buttonSize=54,speed=330,alpha=255;
 bool paused,muted;
 
 NotifyIcon tray;
 Icon portrait;
 Form panel;
 readonly string uiFile=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"menu.ini");
 void SaveUI(){
  if(testing)return;
  try{File.WriteAllLines(uiFile,new[]{ringRadius.ToString(),buttonSize.ToString(),speed.ToString(),alpha.ToString(),muted.ToString()});}
  catch(IOException){}catch(UnauthorizedAccessException){}
 }
 void ReadUI(){
  if(testing||!File.Exists(uiFile))return;
  try{
   var a=File.ReadAllLines(uiFile);if(a.Length!=5)return;
   int x;if(int.TryParse(a[0],out x))ringRadius=Math.Min(245,Math.Max(150,x));
   if(int.TryParse(a[1],out x))buttonSize=Math.Min(70,Math.Max(44,x));
   if(int.TryParse(a[2],out x))speed=Math.Min(600,Math.Max(150,x));
   if(int.TryParse(a[3],out x))alpha=Math.Min(255,Math.Max(90,x));
   muted=a[4]=="True";
  }catch(IOException){}catch(UnauthorizedAccessException){}
 }
 void StrokeFromMenu(){
  sleeping=false;bool peace=Now-lastProtest<10;Pat(Now);touched=affection=lastPat=Now;angry=-10;Say(peace?14:pats>1?15:1,Now);
 }
 void SwitchMute(){muted=!muted;if(muted)Silence();SaveUI();}
 void PausePet(){
  paused=!paused;
  if(paused){duration=0;Silence();}
  else{touched=Now;resume=Now+1;}
 }
 void AbortWheel(){if(MenuActive)wheel.Finish(false);}
 void Visibility(){
  if(hiddenForGame){gameOverride=true;ApplyGame();return;}
  AbortWheel();
  if(Visible){HideSubtitle();if(BubbleOpen)bubble.Hide();queuedAlert=-1;if(card!=null)card.Hide();Silence();Hide();timer.Stop();}
  else{touched=Now;resume=Now+1;Show();timer.Start();Tick();}
 }
 void CenterPet(){
  AbortWheel();Detach();duration=0;var a=Screen.FromPoint(Cursor.Position).WorkingArea;
  Location=new Point(a.Left+a.Width/2-160,a.Top+a.Height/2-FootY+(int)(159*ScalePet));
  if(!Visible)Visibility();Remember();
 }
 void InstallTray(){
  using(var src=Source(0))using(var b=new Bitmap(64,64)){
   using(var g=Graphics.FromImage(b)){
    g.InterpolationMode=InterpolationMode.HighQualityBicubic;
    g.FillEllipse(Brushes.LavenderBlush,0,0,64,64);g.DrawImage(src,new Rectangle(0,0,64,64),new Rectangle(279,69,466,466),GraphicsUnit.Pixel);
   }
   IntPtr h=b.GetHicon();portrait=(Icon)Icon.FromHandle(h).Clone();DestroyIcon(h);
  }
  if(testing)return;
  var m=new ContextMenuStrip();
  var display=m.Items.Add("隐藏",null,delegate{Visibility();});
  var halt=m.Items.Add("暂停",null,delegate{PausePet();});
  var sound=m.Items.Add("静音",null,delegate{SwitchMute();});
  m.Items.Add("更新与备份",null,delegate{Updates();});
  m.Items.Add("游戏模式设置",null,delegate{GameSettings();});m.Items.Add("Steam 游戏陪伴",null,delegate{SteamStats();});
  m.Items.Add("回到屏幕中央",null,delegate{CenterPet();});
  m.Items.Add("音乐卡片",null,delegate{if(!Visible)Visibility();ToggleMusic();});
  m.Items.Add("Codex 联动",null,delegate{if(!Visible)Visibility();ShowPanel(6);});
  m.Items.Add("控制面板",null,delegate{ShowPanel();});m.Items.Add(new ToolStripSeparator());
  m.Items.Add("退出丛雨桌宠",null,delegate{Close();});
  m.Opening+=delegate{display.Text=Visible?"隐藏丛雨":"显示丛雨";halt.Text=paused?"恢复自主活动":"暂停自主活动";sound.Text=muted?"取消静音":"一键静音";};
  tray=new NotifyIcon{Icon=portrait,ContextMenuStrip=m,Text="丛雨  ·  双击显示或隐藏",Visible=true};
  tray.MouseDoubleClick+=(s,e)=>{if(e.Button==MouseButtons.Left)Visibility();};
 }
 void Cleanup(){
  if(card!=null)card.Dispose();if(track.cover!=null)track.cover.Dispose();
  AbortWheel();
  if(panel!=null)panel.Close();
  if(tray!=null){tray.Visible=false;tray.ContextMenuStrip.Dispose();tray.Dispose();tray=null;}
  if(portrait!=null){portrait.Dispose();portrait=null;}
 }
 static Button Tile(string caption,int x,int y,int width,Action go){
  var b=new SoftButton{Text=caption,Location=new Point(x,y),Size=new Size(width,38),BackColor=Color.White,ForeColor=Plum,FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};
  b.FlatAppearance.BorderColor=Color.FromArgb(227,208,201);b.FlatAppearance.MouseOverBackColor=Color.MistyRose;
  b.Click+=delegate{go();};return b;
 }
 static Label Note(string title,int x,int y,int width){
  return new SoftLabel{BackColor=Color.Transparent,Text=title,Location=new Point(x,y),Size=new Size(width,31),ForeColor=Plum,TextAlign=ContentAlignment.MiddleLeft};
 }
 void Slider(Control page,int y,string name,int low,int high,int val,string units,Action<int> update){
  var desc=Note(name,3,y,112);var read=Note(val+units,379,y,85);
  var bar=new SoftSlider{Minimum=low,Maximum=high,Value=val,Location=new Point(112,y+2),Size=new Size(258,28),AccessibleName=name};read.ForeColor=Berry;
  bar.ValueChanged+=delegate{read.Text=bar.Value+units;update(bar.Value);};
  page.Controls.AddRange(new Control[]{desc,bar,read});
 }
 void Toggle(Control page,int x,int y,string title,bool value,Action toggle){
  var b=new SwitchBox{Location=new Point(x,y),Text=title,Checked=value,Width=221,Height=34,ForeColor=Plum};
  b.Click+=delegate{toggle();};page.Controls.Add(b);
 }
 Action<int> selectPage;
 void ShowPanel(){ShowPanel(0);}
 void ShowPanel(int initial){
  AbortWheel();
  if(panel!=null){panel.WindowState=FormWindowState.Normal;panel.Activate();if(initial!=0)selectPage(initial);return;}
  var f=panel=new GameSheet{Text="丛雨  ·  控制面板",Icon=portrait,TopMost=true,ShowInTaskbar=true,StartPosition=FormStartPosition.CenterScreen,ClientSize=new Size(900,514),FormBorderStyle=FormBorderStyle.FixedSingle,MaximizeBox=false,Font=FaceFont(15)};
  var area=new PaperPanel{Location=new Point(16,78),Size=new Size(868,374)};
  var hint=Note("",26,466,682);hint.ForeColor=Ivory;hint.BackColor=Color.Transparent;
  var close=Tile("返回桌面",727,464,150,delegate{f.Close();});
  f.Controls.AddRange(new Control[]{area,hint,close});
  string[] pages={"角色主页","动作互动","外观行为","语音管理","环形菜单","系统设置","Codex"};
  string[] en={"PROFILE","ACTIONS","DISPLAY","VOICE","MENU","SYSTEM","CODEX"};
  string[] help={"点击右侧按钮和丛雨互动，或在「外观行为」中更换服装。","选择跟随后，请在 3 秒内点击一个上方留有空间的窗口。","字体、字号和圆环缩放可以独立设置。","主动试听可以临时绕过静音，播放音量由上方滑块控制。","右键短按打开，长按滑向图标后松开选择。Esc 收起。","隐藏后双击托盘里的丛雨头像可以重新显示。","Shift + 中键点击丛雨，查看剩余额度和重置时间。"};
  var tabs=new GameTab[7];int currentPage=0;bool styled=false;Action<int> render=null;
  render=delegate(int n){
   currentPage=n;area.SuspendLayout();while(area.Controls.Count>0)area.Controls[0].Dispose();
   for(int i=0;i<7;i++){tabs[i].Selected=i==n;tabs[i].Invalidate();}hint.Text=help[n];
   if(n==0){
    var pic=new PictureBox{Left=14,Top=24,Width=425,Height=239,SizeMode=PictureBoxSizeMode.StretchImage,Image=Scene.Value};
    pic.Resize+=delegate{using(var path=Curve(0,0,pic.Width,pic.Height,12))pic.Region=new Region(path);};area.Controls.Add(pic);
    var outfitImage=new PictureBox{Left=22,Top=266,Width=75,Height=100,SizeMode=PictureBoxSizeMode.Zoom,BackColor=Color.Transparent,Image=OutfitPortrait()};outfitImage.Disposed+=delegate{outfitImage.Image.Dispose();};area.Controls.Add(outfitImage);
    area.Controls.Add(Note("当前服装   ·   "+Clothes[outfit],105,294,188));area.Controls.Add(Tile("换装",310,291,110,delegate{Dress((outfit+1)%4);}));
    Section(area,1,0,"丛雨    /    Murasame");
    area.Controls.Add(Note(sleeping?"安静小憩":paused?"暂停活动":free?"自由活动":"固定陪伴",472,56,317));
    Section(area,1,1,"好感度     "+bond+" / 100");
    int points=bond;var meter=new Panel{BackColor=Color.Transparent,Left=477,Top=150,Width=342,Height=9};
    meter.Paint+=(s,e)=>{var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;RoundFill(g,Blush,0,0,meter.Width,meter.Height,6);RoundFill(g,Rose,0,0,meter.Width*points/100f,meter.Height,6);};
    area.Controls.Add(meter);Section(area,1,2,"日常互动");
    area.Controls.Add(Tile("摸摸头",455,236,122,delegate{StrokeFromMenu();render(0);}));
    area.Controls.Add(Tile("喂布丁",587,236,122,delegate{Feed(0);render(0);}));
    area.Controls.Add(Tile(sleeping?"叫醒她":"打个盹",719,236,122,delegate{Command(sleeping?"回到待机":"打个盹");render(0);}));
    area.Controls.Add(Note(Usage(pools),457,307,385));
   }else if(n==1){
    var acts=((ToolStripMenuItem)ContextMenuStrip.Items["acts"]).DropDownItems;
    for(int i=0;i<2;i++)Section(area,i,0,i==0?"动作":"表情与姿势");
    for(int i=0;i<=acts.Count;i++){
     var cmd=i==acts.Count?null:acts[i];int j=i%6;
     area.Controls.Add(Tile(cmd==null?"坐下晃腿":cmd.Text,24+i/6*430+j%2*202,62+j/2*57,189,delegate{if(cmd==null)Command("坐下晃腿");else cmd.PerformClick();}));
    }
    Section(area,0,3,"停靠");Section(area,1,3,"跟随");
    area.Controls.Add(Tile("停在任务栏上方",24,319,390,delegate{Command("停在任务栏上方");}));
    area.Controls.Add(Tile("跟随前台窗口",454,319,390,delegate{f.Close();Command("跟随窗口上沿");}));
   }else if(n==2){
    Setting(area,0,0,"角色大小",60,100,zoom,"%",delegate(int v){zoom=v;Remember();});
    Setting(area,0,1,"不透明度",36,100,(int)Math.Round(alpha/2.55),"%",delegate(int v){alpha=(int)Math.Round(v*2.55);SaveUI();});
    Section(area,0,2,"当前服装");area.Controls.Add(Tile("换装   ·   "+Clothes[outfit]+"   ›",26,227,387,delegate{Dress((outfit+1)%4);}));
    Section(area,0,3,"文字显示");area.Controls.Add(Tile("字体与字号",26,316,387,delegate{Typography(2);}));
    Pair(area,1,0,"自由活动",free,delegate{Command("自由活动");});
    Pair(area,1,1,"视线跟随",follow,delegate{Command("视线跟随");});
    Pair(area,1,2,"自动坐下与打盹",automatic,delegate{Command("自动坐下与打盹");});
    Setting(area,1,3,"小睡时长",15,180,napSeconds," 秒",delegate(int v){napSeconds=v;SaveCompanion();});
   }else if(n==3){
    Setting(area,0,0,"音量",0,100,volume,"%",delegate(int v){volume=v;if(v==0)Silence();SaveSettings();});
    Pair(area,0,1,"静音",muted,SwitchMute);
    Pair(area,0,2,"中文字幕",speech,delegate{Command("对话气泡");});
    Pair(area,0,3,"主动闲聊",autoTalk,delegate{Command("主动问候与闲聊");});
    Section(area,1,0,"动作配音");area.Controls.Add(Tile("42 个场景的配音与随机试听",455,52,386,delegate{f.Close();Choose();}));
    Section(area,1,1,"启动与退出语音");area.Controls.Add(Tile("选择与试听",455,141,386,LifeVoices));
    Section(area,1,2,"时间提醒语音");area.Controls.Add(Tile("选择与试听",455,230,386,ReminderVoices));
    area.Controls.Add(Note(Usage(pools),455,315,389));
   }else if(n==4){
    var info=Note("",451,140,398);
    Action show=delegate{info.Text="目标半径 "+RingBase(ringRadius,uiPx,followSize)+" px，随屏幕空间调整";};show();
    Setting(area,0,0,followSize?"基准半径":"圆环半径",150,245,ringRadius," px",delegate(int v){ringRadius=v;show();SaveUI();});
    Setting(area,0,1,"基准直径",44,70,buttonSize," px",delegate(int v){buttonSize=v;SaveUI();});
    Setting(area,0,2,"展开用时",150,600,speed," ms",delegate(int v){speed=v;SaveUI();});
    area.Controls.Add(Tile("恢复菜单默认值",26,313,386,delegate{ringRadius=175;buttonSize=54;speed=330;SaveUI();render(4);}));
    Section(area,1,0,"字号同步");area.Controls.Add(Tile(followSize?"随字号缩放   ·   开":"随字号缩放   ·   关",455,53,386,delegate{Typography(4);}));
    Section(area,1,1,"显示范围");area.Controls.Add(info);
    Section(area,1,2,"一级菜单排列");area.Controls.Add(Tile("调整两页功能位置",455,230,386,ArrangeWheel));
   }else if(n==5){
    Pair(area,0,0,"省电模式（15 帧）",timer.Interval==65,delegate{Command("省电模式（15 帧）");});
    Pair(area,0,1,"暂停自主活动",paused,PausePet);
    Section(area,0,2,"陪伴方式");area.Controls.Add(Tile("返回固定陪伴",24,230,389,delegate{Command("固定陪伴");render(5);}));
    Section(area,1,0,"桌宠显示");area.Controls.Add(Tile(Visible?"隐藏丛雨":"显示丛雨",454,52,389,delegate{Visibility();render(5);}));
    Section(area,1,1,"桌面位置");area.Controls.Add(Tile("回到屏幕中央",454,141,389,delegate{CenterPet();render(5);}));
    Section(area,1,2,"游戏模式");area.Controls.Add(Tile(gp.Enabled?"游戏设置 · 开":"游戏设置 · 关",454,230,174,delegate{GameSettings();render(5);}));area.Controls.Add(Tile("Steam 游戏陪伴",640,230,203,SteamStats));
    area.Controls.Add(Tile("更新与备份",24,312,389,Updates));
    area.Controls.Add(Tile("退出丛雨桌宠",454,312,389,delegate{Close();}));
   }else CodexPage(area);
   if(styled)ScaleItems(area);area.ResumeLayout(true);area.Invalidate();
  };
  for(int i=0;i<7;i++){
   int n=i;var b=tabs[i]=new GameTab{Id=i,Text=pages[i],English=en[i],Left=182+100*i,Top=9,Width=99,Height=56};
   b.Click+=delegate{render(n);};f.Controls.Add(b);
  }
  refreshOutfit=delegate{if(currentPage<=2)render(currentPage);};selectPage=render;render(initial);StyleWindow(f);styled=true;f.FormClosed+=delegate{selectPage=null;refreshOutfit=null;panel=null;};f.Show();
  if(testing){Typography(2);for(int i=0;i<7;i++){render(i);Shot(f,"page"+i);}render(0);Shot(f,"panel14");}
 }
}





