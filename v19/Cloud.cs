using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
static class CloudTransport{
 [DllImport("user32.dll")]static extern bool GetClientRect(IntPtr h,[Out]int[] r);
 [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll")]static extern bool IsIconic(IntPtr h);
 [DllImport("user32.dll")]static extern bool PrintWindow(IntPtr h,IntPtr dc,uint flags);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr h,StringBuilder name,int cap);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindowEx(IntPtr parent,IntPtr prev,string name,string text);
 [DllImport("user32.dll")]static extern bool PostMessage(IntPtr h,int id,IntPtr w,IntPtr l);
 [DllImport("user32.dll")]static extern IntPtr SetThreadDpiAwarenessContext(IntPtr ctx);
 [DllImport("user32.dll",SetLastError=true)]static extern bool RegisterHotKey(IntPtr h,int id,uint mod,uint vk);
 [DllImport("user32.dll")]static extern bool UnregisterHotKey(IntPtr h,int id);
 [DllImport("user32.dll")]static extern short GetAsyncKeyState(int key);
 [DllImport("user32.dll")]static extern uint SendInput(uint count,Input[] input,int bytes);
 [StructLayout(LayoutKind.Sequential)]struct Input{
  // x64 INPUT union starts at byte 8. KEYBDINPUT.dwFlags must be at byte 12.
  public uint type,offset;public ushort key,scan;public uint flags,time;public IntPtr extra,padding;
 }
 static bool Registered(int key){
  if(RegisterHotKey(IntPtr.Zero,32566,3,(uint)key)){UnregisterHotKey(IntPtr.Zero,32566);return false;}
  return Marshal.GetLastWin32Error()==1409;
 }
 public static bool KeyboardLayoutValid(){
  return IntPtr.Size==8&&Marshal.SizeOf(typeof(Input))==40&&Marshal.OffsetOf(typeof(Input),"flags").ToInt32()==12;
 }
 public static bool Shortcut(int code){
  if(!KeyboardLayoutValid()||Math.Abs(code)>1||!Registered(80)||!Registered(37)||!Registered(39))return false;
  int key=code==0?80:code<0?37:39;
  foreach(int vk in new[]{16,17,18,91,92,key})if(GetAsyncKeyState(vk)<0)return false;
  int[] keys={17,18,key,key,18,17};var input=new Input[6];
  for(int i=0;i<6;i++)input[i]=new Input{type=1,key=(ushort)keys[i],flags=(uint)((i>=3?2:0)+(keys[i]==37||keys[i]==39?1:0))};
  int bytes=Marshal.SizeOf(typeof(Input));
  uint sent=SendInput(6,input,bytes);
  if(sent>0&&sent<6){
   int count=Math.Min((int)sent,6-(int)sent);
   var up=new Input[count];Array.Copy(input,6-count,up,0,count);
   SendInput((uint)count,up,bytes);
  }
  return sent==6;
 }
 static int Diff(Color a,Color b){return Math.Abs(a.R-b.R)+Math.Abs(a.G-b.G)+Math.Abs(a.B-b.B);}
 // Find the exterior of the disc, never use a sample inside the play triangle.
 public static Point Locate(Bitmap b,int op){
  if(b.Width<400||b.Height<70||Math.Abs(op)>1)return Point.Empty;
  int mid=b.Width/2,score=0;Point found=Point.Empty;
  for(int y=b.Height-25;y>=Math.Max(50,b.Height-130);y--){
   int extent=Math.Min(68,(int)((b.Height-y)*.78));
   Color bg=b.GetPixel(mid-extent,y);
   if(Diff(bg,b.GetPixel(mid+extent,y))>45)continue;
   int l=mid-extent+1,r=mid+extent-1;
   while(l<mid-12&&Diff(bg,b.GetPixel(l,y))<83)l++;
   while(r>mid+12&&Diff(bg,b.GetPixel(r,y))<83)r--;
   int cx=(l+r+1)/2,rad=(r-l+1)/2;
   if(rad<14||rad>50||Math.Abs(cx-mid)>5||y+rad>=b.Height||Math.Abs(b.Height-y-2*rad)>.49*rad)continue;
   Color accent=b.GetPixel(l+rad/4,y);
   if(Diff(bg,accent)<98||Diff(accent,b.GetPixel(r-rad/4,y))>42)continue;
   // An unbroken ring of accent color surrounds both possible white glyphs.
   int matches=0;
   for(int k=0;k<16;k++){
    double angle=k*Math.PI/8;
    int px=cx+(int)Math.Round(.77*rad*Math.Cos(angle)),py=y+(int)Math.Round(.77*rad*Math.Sin(angle));
    if(Diff(b.GetPixel(px,py),accent)<57)matches++;
   }
   if(matches<14)continue;
   int dx=(int)Math.Round(2.58*rad);
   bool valid=true;
   for(int j=-1;j<=1;j++){
    int hits=0,px=cx+j*dx;
    for(int x=px-rad/2;x<=px+rad/2;x++)
     if(Diff(j==0?accent:bg,b.GetPixel(x,y))>135)hits++;
    if(hits<rad*.14)valid=false;
   }
   int rank=matches*10+rad-Math.Abs(b.Height-y-2*rad);
   if(valid&&rank>score){found=new Point(cx+op*dx,y);score=rank;}
  }
  return found;
 }
 public static bool Background(IntPtr h){return h!=IntPtr.Zero&&(IsIconic(h)||!IsWindowVisible(h));}
 public static bool Button(IntPtr h,int op,bool dryRun){
  var old=SetThreadDpiAwarenessContext(new IntPtr(-4));
  try{
   var name=new StringBuilder(100);GetClassName(h,name,100);
   if(name.ToString()!="OrpheusBrowserHost"||IsIconic(h))return false;
   IntPtr child=FindWindowEx(h,IntPtr.Zero,"CefBrowserWindow",null);
   if(child==IntPtr.Zero)return false;
   child=FindWindowEx(child,IntPtr.Zero,"Chrome_WidgetWin_0",null);
   if(child==IntPtr.Zero)return false;
   var r=new int[4];if(!GetClientRect(h,r)||r[2]<600||r[3]<360||(long)r[2]*r[3]>18000000)return false;
   Point p;
   using(var b=new Bitmap(r[2],r[3],PixelFormat.Format32bppRgb)){
    using(var g=Graphics.FromImage(b)){
     IntPtr dc=g.GetHdc();try{if(!PrintWindow(h,dc,3))return false;}finally{g.ReleaseHdc(dc);}
    }
    p=Locate(b,op);
   }
   if(p.IsEmpty)return false;
   var size=new int[4];if(!GetClientRect(child,size)||size[2]!=r[2]||size[3]!=r[3])return false;
   if(dryRun)return true;
   var pt=new IntPtr(p.X|(p.Y<<16));
   PostMessage(child,512,IntPtr.Zero,pt);
   return PostMessage(child,513,new IntPtr(1),pt)&&PostMessage(child,514,IntPtr.Zero,pt);
  }finally{SetThreadDpiAwarenessContext(old);}
 }
}










