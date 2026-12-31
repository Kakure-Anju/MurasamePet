using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Text;
using System.Diagnostics;
using System.Windows.Forms;
using System.Security.Cryptography;
using System.Web.Script.Serialization;
using System.Threading.Tasks;

static class PetPackages {
 public const string VersionText="1.10.1", Repo="https://github.com/Kakure-Anju/MurasamePet";
 public static readonly string Home=AppDomain.CurrentDomain.BaseDirectory;
 static readonly string[] settings={"companion.ini","menu.ini","typography.ini","voice-lists.ini","voice-v05.ini","heard.tsv","music.ini","codex-nap.ini","codex-voices.ini","game-mode.json","time.json","time.json.bak","updates.ini"};
 public static string Folder(string root){return Path.Combine(root,"配置备份");}
 static string Sum(Stream s){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(s)).Replace("-","").ToLowerInvariant();}
 public static string Hash(string file){using(var s=File.OpenRead(file))return Sum(s);}
 static string Index(Dictionary<string,byte[]> map){
  var sb=new StringBuilder("MurasamePet/1\n");
  foreach(string k in settings)if(map.ContainsKey(k))using(var s=new MemoryStream(map[k]))sb.Append(k+" "+Sum(s)+"\n");
  return sb.ToString();
 }
 static void Check(bool ok,string text){if(!ok)throw new InvalidDataException(text);}
 static Dictionary<string,byte[]> ReadBackup(string path){
  var data=new Dictionary<string,byte[]>();string index=null;
  using(var z=ZipFile.OpenRead(path)){
   long total=0;
   foreach(var e in z.Entries){
    string k=e.FullName;
    Check((k=="manifest.txt"?index==null:settings.Contains(k)&&!data.ContainsKey(k))&&e.Length<16777216&&(total+=e.Length)<33554432,"备份包含异常文件或大小超限。");
    using(var s=e.Open()){
     byte[] b=new byte[(int)e.Length];int n=0;
     while(n<b.Length){int m=s.Read(b,n,b.Length-n);Check(m>0,"文件不完整。");n+=m;}
     Check(s.ReadByte()==-1,"备份文件大小不符。");
     if(k=="manifest.txt")index=Encoding.UTF8.GetString(b);else data.Add(k,b);
    }
   }
  }
  Check(data.Count>0&&index==Index(data),"备份校验失败，请选择完整的丛雨配置备份。");return data;
 }
 public static void Validate(string path){ReadBackup(path);}
 public static string Backup(string root,string type){
  string folder=Folder(root);Directory.CreateDirectory(folder);
  var all=new Dictionary<string,byte[]>();
  foreach(string k in settings){string f=Path.Combine(root,k);if(File.Exists(f))all.Add(k,File.ReadAllBytes(f));}
  if(all.Count==0)return null;
  string file=Path.Combine(folder,type+"-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".zip");
  string tmp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
  try{
   using(var z=ZipFile.Open(tmp,ZipArchiveMode.Create)){
    foreach(var pair in all)using(var s=z.CreateEntry(pair.Key).Open())s.Write(pair.Value,0,pair.Value.Length);
    byte[] b=Encoding.UTF8.GetBytes(Index(all));using(var s=z.CreateEntry("manifest.txt").Open())s.Write(b,0,b.Length);
   }
   Validate(tmp);File.Move(tmp,file);return file;
  }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 public static void Daily(string root){
  string dir=Folder(root);Directory.CreateDirectory(dir);
  if(Directory.GetFiles(dir,"每日-"+DateTime.Now.ToString("yyyyMMdd")+"-*.zip").Length!=0)return;
  if(Backup(root,"每日")==null)return;
  foreach(var f in Directory.GetFiles(dir,"每日-????????-??????-???.zip").OrderByDescending(x=>x).Skip(7))
   if(System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileName(f),@"^每日-\d{8}-\d{6}-\d{3}\.zip$"))File.Delete(f);
 }
 static void Restore(string root,string zip){
  var map=ReadBackup(zip);
  foreach(string k in settings){
   var f=Path.Combine(root,k);
   if(map.ContainsKey(k)){var t=f+".tmp-"+Guid.NewGuid().ToString("N");File.WriteAllBytes(t,map[k]);if(File.Exists(f))File.Replace(t,f,null);else File.Move(t,f);}
   else if(File.Exists(f))File.Delete(f);
  }
 }
 public class Asset {public string name,digest,browser_download_url;public long size;}
 public class Release {public string tag_name,body;public bool draft,prerelease;public Asset[] assets;}
 public static Asset Select(Release r){
  Version v;Check(r!=null&&!r.draft&&!r.prerelease&&r.tag_name!=null&&r.tag_name.StartsWith("v")&&Version.TryParse(r.tag_name.Substring(1),out v),"版本信息无效。");
  if(new Version(r.tag_name.Substring(1))<=new Version(VersionText))return null;
  string name="MurasamePet-"+r.tag_name+"-Windows.zip";
  var a=(r.assets??new Asset[0]).FirstOrDefault(x=>x.name==name);
  Check(a!=null&&a.size>0&&a.size<536870912&&a.browser_download_url==Repo+"/releases/download/"+r.tag_name+"/"+name&&System.Text.RegularExpressions.Regex.IsMatch(a.digest??"","^sha256:[0-9a-f]{64}$"),"新版尚未提供带校验值的 Windows 便携包。");return a;
 }
 static void Fetch(string url,Stream output,long limit,Action<int> progress){
  ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
  for(int i=0;i<6;i++){
   var uri=new Uri(url);Check(uri.Scheme=="https"&&new[]{"api.github.com","github.com","release-assets.githubusercontent.com","objects.githubusercontent.com"}.Contains(uri.Host),"下载地址不受支持。");
   var req=(HttpWebRequest)WebRequest.Create(uri);req.UserAgent="MurasamePet/"+VersionText;req.AllowAutoRedirect=false;req.Timeout=18000;req.ReadWriteTimeout=30000;
   using(var res=(HttpWebResponse)req.GetResponse()){
    if((int)res.StatusCode/100==3){url=new Uri(uri,res.Headers["Location"]).AbsoluteUri;continue;}
    Check(res.StatusCode==HttpStatusCode.OK,"下载失败。");
    using(var input=res.GetResponseStream()){
     var b=new byte[65536];int n,last=-1;
     while((n=input.Read(b,0,b.Length))>0){
      Check(output.Length+n<=limit,"下载大小异常。");output.Write(b,0,n);
      int percent=(int)(output.Length*100/limit);if(progress!=null&&last!=percent){last=percent;progress(percent);}
     }
    }return;
   }
  }throw new IOException("下载重定向次数过多。");
 }
 public static Release Latest(){
  using(var m=new MemoryStream()){
   Fetch("https://api.github.com/repos/Kakure-Anju/MurasamePet/releases/latest",m,2097152,null);
   return new JavaScriptSerializer().Deserialize<Release>(Encoding.UTF8.GetString(m.ToArray()));
  }
 }
 public static void Download(Asset asset,string file,Action<int> progress){
  using(var s=File.Open(file,FileMode.CreateNew,FileAccess.Write))Fetch(asset.browser_download_url,s,asset.size,progress);
  Check(new FileInfo(file).Length==asset.size&&"sha256:"+Hash(file)==asset.digest,"下载校验失败，已保留当前版本。");
 }
 static void Extract(string zip,string dest,string digest){
  Directory.CreateDirectory(dest);Directory.CreateDirectory(Path.Combine(dest,"voices"));
  using(var s=File.OpenRead(zip)){
   Check(Sum(s)==digest,"安装包校验失败。");s.Position=0;
   using(var z=new ZipArchive(s,ZipArchiveMode.Read)){
    long size=0;int voice=0;
    foreach(var item in z.Entries){
     string n=item.FullName.Replace('\\','/');
     if(n=="voice-v05.ini"||n=="voices/")continue;
     bool wav=n.StartsWith("voices/",StringComparison.Ordinal)&&n.EndsWith(".wav",StringComparison.OrdinalIgnoreCase)&&n.Substring(7).IndexOfAny(Path.GetInvalidFileNameChars())<0;
     Check((wav||n=="Murasame.exe"||n=="使用说明.txt")&&item.Length>0&&(size+=item.Length)<1073741824L,"安装包内容不完整或包含未知文件。");
     if(wav)voice++;
     using(var m=item.Open())using(var f=File.Open(Path.Combine(dest,n),FileMode.CreateNew,FileAccess.Write)){
      var b=new byte[65536];int read;while((read=m.Read(b,0,b.Length))>0){Check(f.Length+read<=item.Length,"解压大小异常。");f.Write(b,0,read);}Check(f.Length==item.Length,"解压不完整。");
     }
    }
    Check(voice>0&&File.Exists(Path.Combine(dest,"Murasame.exe"))&&File.Exists(Path.Combine(dest,"使用说明.txt")),"缺少程序、说明或语音。");
   }
  }
 }
 public static string Stage(){
  return Directory.CreateDirectory(Path.Combine(Home,".pet-"+Guid.NewGuid().ToString("N"))).FullName;
 }
 public static void Launch(string stage,string digest){
  var file=Path.Combine(stage,"installer.exe");File.Copy(Application.ExecutablePath,file);
  Process.Start(new ProcessStartInfo(file,"--install "+Process.GetCurrentProcess().Id+" "+digest){WorkingDirectory=stage,UseShellExecute=false});
 }
 static void Restart(string root,bool verify){
  string token="MurasameReady"+Guid.NewGuid().ToString("N");
  using(var ready=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.ManualReset,token))
  using(var p=Process.Start(new ProcessStartInfo(Path.Combine(root,"Murasame.exe"),verify?"--ready "+token:""){WorkingDirectory=root,UseShellExecute=false})){
   if(!verify)return;
   for(int j=0;j<150;j++){
    if(p.HasExited)break;
    if(ready.WaitOne(200)&&!p.WaitForExit(1200))return;
   }
   if(!p.HasExited){p.CloseMainWindow();if(!p.WaitForExit(3000)){p.Kill();p.WaitForExit(5000);}}
   throw new IOException("新版启动失败。");
  }
 }
 static void Swap(string root,string stage,string digest,Action verify){
  bool restore=digest=="restore";
  string pkg=Path.Combine(stage,"data.zip"),fresh=Path.Combine(stage,"new"),old=Path.Combine(stage,"previous");
  if(restore)Validate(pkg);else Extract(pkg,fresh,digest);
  Directory.CreateDirectory(old);
  string backup=Backup(root,restore?"恢复前":"更新前");
  var moved=new List<string>();
  try{
   if(restore)Restore(root,pkg);
   else{
    foreach(var name in new[]{"Murasame.exe","使用说明.txt","voices"}){
     string path=Path.Combine(root,name),saved=Path.Combine(old,name),src=Path.Combine(fresh,name);
     if(Directory.Exists(path))Directory.Move(path,saved);else if(File.Exists(path))File.Move(path,saved);
     moved.Add(name);
     if(name=="voices")Directory.Move(src,path);else File.Move(src,path);
    }
    string prev=Path.Combine(old,"voices");
    if(Directory.Exists(prev))foreach(string file in Directory.GetFiles(prev,"*.wav")){
     string to=Path.Combine(root,"voices",Path.GetFileName(file));if(!File.Exists(to))File.Copy(file,to);
    }
   }
   verify();
  }catch{
   moved.Reverse();
   foreach(string name in moved){
    string path=Path.Combine(root,name),saved=Path.Combine(old,name),dst=Path.Combine(stage,"failed-"+name);
    if(Directory.Exists(path))Directory.Move(path,dst);else if(File.Exists(path))File.Move(path,dst);
    if(Directory.Exists(saved))Directory.Move(saved,path);else if(File.Exists(saved))File.Move(saved,path);
   }
   if(backup!=null)Restore(root,backup);
   throw;
  }
 }
 public static void Worker(string[] args){
  var here=new DirectoryInfo(Home);
  if(args.Length!=3||!System.Text.RegularExpressions.Regex.IsMatch(here.Name,"^\\.pet-[0-9a-f]{32}$")||Path.GetFileName(Application.ExecutablePath)!="installer.exe")return;
  string root=here.Parent.FullName;
  try{
   try{using(var p=Process.GetProcessById(int.Parse(args[1])))if(!p.WaitForExit(45000)){MessageBox.Show("桌宠仍在运行，未进行替换。");return;}}catch(ArgumentException){}
   try{Swap(root,Home,args[2],delegate{Restart(root,true);});}
   catch(Exception ex){MessageBox.Show("操作未完成。将尝试启动原版本。\n"+ex.Message,"丛雨桌宠");Restart(root,false);return;}
   try{
    var old=Path.Combine(Home,"previous");
    if(Directory.Exists(old)&&args[2]!="restore")Directory.Move(old,Path.Combine(Folder(root),"旧版本-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")));
    File.Delete(Path.Combine(Home,"data.zip"));File.WriteAllText(Path.Combine(Home,"done"),"ok");
   }catch{}
  }catch(Exception ex){MessageBox.Show("请检查程序目录及配置备份。\n"+ex.Message,"丛雨桌宠");}
 }
 public static void Cleanup(){
  foreach(var s in Directory.GetDirectories(Home,".pet-*")){
   if(!System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileName(s),"^\\.pet-[0-9a-f]{32}$")||!File.Exists(Path.Combine(s,"done"))||(File.GetAttributes(s)&FileAttributes.ReparsePoint)!=0)continue;
   try{File.Delete(Path.Combine(s,"installer.exe"));File.Delete(Path.Combine(s,"done"));foreach(var k in new[]{"previous","new"})if(Directory.Exists(Path.Combine(s,k)))Directory.Delete(Path.Combine(s,k));Directory.Delete(s);}catch{}
  }
 }
 public static void Smoke(string root,string zip){
  Directory.CreateDirectory(root);string cfg=Path.Combine(root,"companion.ini");File.WriteAllText(cfg,"before");
  string bak=Backup(root,"手动");File.WriteAllText(cfg,"after");Restore(root,bak);Check(File.ReadAllText(cfg)=="before","restore");
  var stage=Path.Combine(root,"test");Directory.CreateDirectory(stage);File.Copy(zip,Path.Combine(stage,"data.zip"));
  string app=Path.Combine(root,"Murasame.exe");File.WriteAllText(app,"original");
  try{Swap(root,stage,Hash(zip),delegate{File.WriteAllText(cfg,"changed");throw new Exception("rollback");});throw new Exception("no rollback");}
  catch(Exception ex){Check(ex.Message=="rollback"&&File.ReadAllText(app)=="original"&&File.ReadAllText(cfg)=="before","rollback failed");}
  try{Validate(zip);throw new Exception("accepted program");}catch(InvalidDataException){}
  try{Extract(zip,Path.Combine(root,"bad"),"invalid");throw new Exception("accepted hash");}catch(InvalidDataException){}
  Check(Select(new Release{tag_name="v1.9.9"})==null,"downgrade");
 }
}
partial class Pet {
 bool autoUpdate=true,dailyCopy=true,maintenance,busyUpdate;
 string updateState="尚未检查",backupState="",updateDetails="";
 PetPackages.Asset nextAsset;
 string updatePrefs=Path.Combine(PetPackages.Home,"updates.ini");
 string lastQuery="";
 Form updateWindow;
 static string readyToken;
 void WritePrefs(){
  try{File.WriteAllLines(updatePrefs,new[]{autoUpdate.ToString(),dailyCopy.ToString(),lastQuery});}
  catch(Exception ex){backupState="设置写入失败："+ex.Message;}
 }
 void InitUpdates(){
  if(testing)return;
  try{
   if(File.Exists(updatePrefs)){
    var v=File.ReadAllLines(updatePrefs);if(v.Length>=3){autoUpdate=v[0]!="False";dailyCopy=v[1]!="False";lastQuery=v[2];}
   }
   PetPackages.Cleanup();
   if(dailyCopy)PetPackages.Daily(PetPackages.Home);
  }catch(Exception ex){backupState="自动备份失败："+ex.Message;}
  if(readyToken!=null){
   try{using(var signal=System.Threading.EventWaitHandle.OpenExisting(readyToken))signal.Set();}catch{}
  }
  if(autoUpdate&&lastQuery!=DateTime.Today.ToString("yyyyMMdd"))CheckRelease(true);
  else if(autoUpdate)updateState="今天已检查，可手动再次检查";
 }
 async void CheckRelease(bool automatic){
  if(busyUpdate||testing)return;
  busyUpdate=true;updateState="正在检查 GitHub 正式版…";nextAsset=null;
  try{
   var r=await Task.Run(()=>PetPackages.Latest());if(IsDisposed)return;
   nextAsset=PetPackages.Select(r);updateDetails=r.body??"暂无更新说明";
   updateState="GitHub "+r.tag_name+(nextAsset==null?"  ·  暂无更高版本":"  ·  可安装 "+Math.Ceiling(nextAsset.size/1048576.0)+" MB");
   lastQuery=DateTime.Today.ToString("yyyyMMdd");WritePrefs();
   if(nextAsset!=null&&automatic&&autoUpdate&&!gaming){
    string s="狗修金，发现新版 "+r.tag_name+" 啦！请在「更新与备份」查看。";
    if(Visible&&speech&&Now>until&&!sleeping){line=s;until=Now+7;}
    else if(tray!=null)tray.ShowBalloonTip(6000,"丛雨桌宠",s,ToolTipIcon.Info);
   }
  }catch(Exception ex){updateState="检查失败，可稍后重试";updateDetails=ex.Message;}
  finally{busyUpdate=false;}
 }
 async void PrepareUpdate(string restore){
  if(busyUpdate)return;
  bool load=restore!=null;
  if(!load&&nextAsset==null)return;
  if(MessageBox.Show(updateWindow,load?"恢复会替换当前配置和提醒，备份中没有的设置将重置。继续吗？":"从项目 GitHub 下载完整便携包，校验后安装并重启。继续吗？","操作前会自动备份",MessageBoxButtons.OKCancel,MessageBoxIcon.Question)!=DialogResult.OK)return;
  busyUpdate=true;string stage=null;
  try{
   stage=PetPackages.Stage();var zip=Path.Combine(stage,"data.zip");
   if(load){PetPackages.Validate(restore);File.Copy(restore,zip);PetPackages.Validate(zip);}
   else{
    var asset=nextAsset;updateState="正在连接 GitHub…";
    IProgress<int> progress=new Progress<int>(n=>updateState="正在下载  "+n+"%");
    await Task.Run(()=>PetPackages.Download(asset,zip,progress.Report));
   }
   if(IsDisposed||Disposing)return;
   PetPackages.Launch(stage,load?"restore":nextAsset.digest.Substring(7));maintenance=true;
   if(updateWindow!=null)updateWindow.Close();
   BeginInvoke((Action)delegate{Close();});
  }catch(Exception ex){
   updateState="操作未完成，当前版本未变";updateDetails=ex.Message;
   if(stage!=null)try{File.Delete(Path.Combine(stage,"data.zip"));Directory.Delete(stage);}catch{}
   MessageBox.Show(updateWindow,ex.Message,"丛雨桌宠");
  }finally{busyUpdate=false;}
 }
 void Updates(){
  if(updateWindow!=null){updateWindow.Activate();return;}
  using(var f=updateWindow=Sheet("更新与备份",655,497)){
   var state=Note("",23,12,608);state.ForeColor=Berry;
   var auto=new SwitchBox{Text="启动时检查更新（每天一次）",Left=24,Top=54,Width=338,Height=35,Checked=autoUpdate};
   auto.CheckedChanged+=delegate{autoUpdate=auto.Checked;WritePrefs();};
   var check=Tile("检查更新",369,52,122,delegate{CheckRelease(false);});
   var install=Tile("下载并安装",494,52,140,delegate{PrepareUpdate(null);});
   var notes=new TextBox{Left=25,Top=107,Width=605,Height=116,ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,BackColor=System.Drawing.Color.White};
   var daily=new SwitchBox{Text="每天首次启动时备份配置（保留最近 7 份）",Left=24,Top=248,Width=591,Height=35,Checked=dailyCopy};
   daily.CheckedChanged+=delegate{dailyCopy=daily.Checked;WritePrefs();};
   var detail=Note("",23,298,610);
   var backup=Tile("立即备份",24,346,187,delegate{
    try{Remember();var file=PetPackages.Backup(PetPackages.Home,"手动");backupState=file==null?"暂无可备份的配置":"已保存  "+Path.GetFileName(file);}
    catch(Exception ex){MessageBox.Show(f,ex.Message,"备份失败");}
   });
   string folder=PetPackages.Folder(PetPackages.Home);
   var open=Tile("打开备份目录",222,346,201,delegate{try{Directory.CreateDirectory(folder);Process.Start("explorer.exe","\""+folder+"\"");}catch(Exception ex){MessageBox.Show(f,ex.Message);}});
   var restore=Tile("从 ZIP 恢复",434,346,198,delegate{
    using(var dlg=new OpenFileDialog{Filter="丛雨配置备份|*.zip",InitialDirectory=folder,RestoreDirectory=true}){
     if(dlg.ShowDialog(f)==DialogResult.OK)PrepareUpdate(dlg.FileName);
    }
   });
   f.Controls.AddRange(new Control[]{state,auto,check,install,notes,daily,detail,backup,open,restore,Note("配置包含好感度、配音选择、播放记录和提醒备注，不含录音。",23,405,610),Note("备份存放在程序旁的「配置备份」目录。请勿公开分享。",23,446,610)});
   StyleWindow(f);
   Action draw=delegate{
    state.Text="丛雨  "+PetPackages.VersionText+"   /   "+updateState;
    string text=(updateDetails==""?"发现新版本时会在这里显示更新说明。安装前会自动备份并保留旧版。":updateDetails).Replace("\r\n","\n").Replace("\n","\r\n");
    if(notes.Text!=text)notes.Text=text;
    check.Enabled=restore.Enabled=backup.Enabled=!busyUpdate;
    install.Enabled=!busyUpdate&&nextAsset!=null;
    detail.Text=backupState==""?"手动备份、更新前和恢复前的备份长期保留。":backupState;
   };
   f.FormClosing+=delegate(object o,FormClosingEventArgs args){if(busyUpdate&&updateState.StartsWith("正在下载")&&!maintenance)args.Cancel=true;};
   using(var tm=new Timer{Interval=250}){
    tm.Tick+=delegate{draw();};draw();tm.Start();
    try{if(testing){f.Show();Shot(f,"updates");f.Close();}else f.ShowDialog();}finally{updateWindow=null;}
   }
  }
 }
}

