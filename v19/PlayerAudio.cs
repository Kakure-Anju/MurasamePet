using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Collections.Generic;
static class PlayerAudio {
 [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Devices {void List();void GetDefault(int flow,int role,out Device dev);}
 [ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Device {void Activate(ref Guid iid,int ctx,IntPtr options,[MarshalAs(UnmanagedType.Interface)]out Manager manager);}
 [ComImport,Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Manager {void Control();void Simple();void All(out Sessions sessions);}
 [ComImport,Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Sessions {void Count(out int n);void Item(int i,[MarshalAs(UnmanagedType.IUnknown)]out object obj);}
 [ComImport,Guid("bfb7ff88-7239-4fc9-8fa2-07c950be9c6d"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Info {void State(out int state);void A();void B();void C();void D();void E();void F();void G();void H();void I();void J();void Pid(out uint id);}
 [ComImport,Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Volume {void Write(float value,ref Guid ctx);void Read(out float value);}
 [ComImport,Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Meter {void Peak(out float peak);}
 public static string ProcessKey(string id){
  string s=id.ToLowerInvariant();
  foreach(string name in new[]{"cloudmusic","qqmusic","spotify","kugou","foobar2000","msedge","chrome","firefox","brave","vlc","musicbee","aimp","wmplayer","potplayer","applemusic"})
   if(s.Contains(name))return name;
  if(s.Contains("zunemusic"))return "microsoft.media.player";
  return System.IO.Path.GetFileNameWithoutExtension(s);
 }
 public class Level {public int value=-1;public bool active;public float peak;}
 static void Release(object o){if(o!=null)Marshal.ReleaseComObject(o);}
 public static Level Read(string app,int set){
  var result=new Level();if(string.IsNullOrEmpty(app))return result;
  string key=ProcessKey(app);
  Devices ds=null;Device dev=null;Manager mgr=null;Sessions list=null;
  try{
   ds=(Devices)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")));
   ds.GetDefault(0,1,out dev);var guid=typeof(Manager).GUID;dev.Activate(ref guid,23,IntPtr.Zero,out mgr);mgr.All(out list);
   int count;list.Count(out count);
   for(int i=0;i<count;i++){
    object o=null;
    try{
     list.Item(i,out o);var info=(Info)o;uint pid;info.Pid(out pid);if(pid==0)continue;
     using(var p=Process.GetProcessById((int)pid)){
      string name=p.ProcessName.ToLowerInvariant();
      if(name!=key||name=="murasame")continue;
     }
     int state;info.State(out state);if(state==2)continue;
     var vol=(Volume)o;float v;vol.Read(out v);
     if(set>=0){Guid empty=Guid.Empty;vol.Write(Math.Max(0,Math.Min(100,set))*.01f,ref empty);vol.Read(out v);}
     if(result.value<0||state==1)result.value=(int)Math.Round(v*100);
     if(state==1){result.active=true;float peak;((Meter)o).Peak(out peak);result.peak=Math.Max(peak,result.peak);}
    }catch(Exception){}finally{Release(o);}
   }
  }catch(Exception){}finally{Release(list);Release(mgr);Release(dev);Release(ds);}
  return result;
 }
 delegate bool Each(IntPtr h,IntPtr data);
 [DllImport("user32.dll")] static extern bool EnumWindows(Each callback,IntPtr data);
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h,StringBuilder b,int size);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr h,StringBuilder b,int size);
 [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h,int msg,IntPtr w,IntPtr l);
 [DllImport("user32.dll")] static extern void keybd_event(byte key,byte scan,uint flags,UIntPtr extra);
 public static bool Key(IntPtr h,int code){
  if(h!=IntPtr.Zero)return PostMessage(h,0x319,h,new IntPtr((code==0?14:code<0?12:11)<<16));
  byte k=(byte)(code==0?179:code<0?177:176);keybd_event(k,0,0,UIntPtr.Zero);keybd_event(k,0,2,UIntPtr.Zero);return true;
 }
 public static IntPtr Window(string app,out string caption,bool probe=false){
  var pids=new HashSet<int>();foreach(var p in Process.GetProcessesByName(app))using(p)pids.Add(p.Id);
  IntPtr target=IntPtr.Zero;string title="";int best=0;
  if(pids.Count!=0)EnumWindows(delegate(IntPtr h,IntPtr unused){
   int id;GetWindowThreadProcessId(h,out id);if(!pids.Contains(id))return true;
   var c=new StringBuilder(128);var t=new StringBuilder(512);GetClassName(h,c,c.Capacity);GetWindowText(h,t,t.Capacity);
   if(probe&&t.Length>0)Console.WriteLine(c+" visible="+IsWindowVisible(h)+" len="+t.Length);
   int score=c.ToString()=="OrpheusBrowserHost"?100:0;
   if(t.Length>0&&IsWindowVisible(h))score+=10;
   if(t.ToString().Contains("网易云音乐"))score+=6;
   if(score>best){target=h;title=t.ToString();best=score;}return true;
  },IntPtr.Zero);
  caption=title;return target;
 }
}

