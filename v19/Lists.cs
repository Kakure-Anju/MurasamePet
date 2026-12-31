using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows.Forms;
using System.Drawing;

partial class Pet {
 static string Settings=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"voice-lists.ini");
 static readonly string[] events={"轻点","摸头","连续点击","提起","打瞌睡","叫醒","落地","探头","拔刀","早晨问候","启动招呼","闲时搭话","坐下陪伴","伸懒腰","摸头和好","持续摸头","反复捉弄","摇晃后","挥手","得意","委屈","嫌弃","害羞","惊讶","闹别扭","切换模式","亲近回应","自我介绍","怕鬼","想吃什么","安慰","夸奖","一起出发","道晚安","开玩笑","说说心事","聊运动","唱首童谣","提到神刀","和她道歉","道别","工作提醒"};
 static readonly string[] suggested={
"M022_呼唤|M004_呼唤|M005_呼唤|M026_好奇|M048_好奇|M024_惊讶|M031_呼唤|M099_好奇|M144_好奇|you_were_poked",
"M057_摸头|M020_撒娇|M018_笑声|M019_笑声|M088_笑声|M146_撒娇|M058_害羞",
"M137_抗议|M009_抗议|M050_抗议|M052_抗议|M027_呼唤|whisper_received",
"M077_好奇|M028_惊讶|M078_惊讶|M110_好奇|M136_惊讶|M124_呼唤",
"M131_语气|M134_语气",
"M022_呼唤|M006_语气|M015_惊讶|M031_呼唤|M024_惊讶",
"M044_日常|M083_日常|M107_日常|M128_日常",
"M039_呼唤|M095_呼唤|M021_好奇|M100_好奇",
"M132_抗议|M128_日常|M147_自述",
"M056_问候|M029_问候|M030_问候|M119_问候|M142_问候",
"M145_问候|M074_安慰|M003_呼唤|M139_呼唤|M004_呼唤",
"M002_日常|M003_呼唤|M007_呼唤|M067_呼唤|M074_安慰|M101_关心|M102_关心|M111_美食|M112_关心|M117_日常|M139_呼唤|M149_关心|talkpower_requested",
"M074_安慰|M105_自述|M008_回应|M023_回应|M120_回应",
"M006_语气|M131_语气|M134_语气",
"M055_安慰|M047_回应|M070_安慰|M094_回应",
"M020_撒娇|M071_回应|M146_撒娇|M018_笑声|M019_笑声|M088_笑声",
"M066_吐槽|M080_抗议|M141_吐槽|M052_抗议|M121_惊讶",
"M010_语气|M078_惊讶|M136_惊讶|M006_语气",
"M004_呼唤|M007_呼唤|M005_呼唤|M039_呼唤",
"M072_回应|M105_自述|M147_自述|M054_惊讶",
"M010_语气|M131_语气|M058_害羞",
"M066_吐槽|M141_吐槽|M143_语气|M027_呼唤",
"M058_害羞|M087_语气|M088_笑声|M010_语气",
"M015_惊讶|M024_惊讶|M028_惊讶|M078_惊讶|M099_好奇|M121_惊讶|M136_惊讶|M148_惊讶",
"M050_抗议|M125_撒娇|M141_吐槽|M143_语气",
"M008_回应|M011_回应|M014_回应|M023_回应|M061_回应|M120_回应",
"M005_呼唤|M018_笑声|M019_笑声|M065_感谢|M088_笑声|M149_关心",
"M038_自述|M042_自述|M147_自述|M145_问候",
"M041_抗议|M043_抗议|M045_抗议|M046_抗议|M062_抗议",
"M001_美食|M013_美食|M111_美食",
"M070_安慰|M074_安慰|M101_关心|M112_关心|M122_安慰|M126_安慰",
"M091_夸奖|servergroup_assigned",
"M061_回应|M104_回应|M133_呼唤|M077_好奇",
"M073_关心|M151_问候|away_activated|disconnected",
"M054_惊讶|M114_笑声|M116_吐槽|M138_笑声",
"M087_语气|M105_自述|M117_日常|M139_呼唤|M149_关心|talkpower_granted",
"M075_好奇|M076_好奇",
"M069_童谣|M090_童谣",
"M042_自述|M123_剧情|M147_自述",
"M047_回应|M055_安慰|M094_回应",
"M151_问候|away_activated|disconnected",
"M102_关心|M126_安慰|M151_问候"};
 sealed class Cycle {
  readonly List<string> remaining=new List<string>();
  string previous="";
  public void Reset(){remaining.Clear();}
  public string Pick(List<string> pool,Random random,string last,Dictionary<string,int> history=null){
   if(pool.Count==0)return "";
   if(remaining.Count==0){
    remaining.AddRange(pool);
    for(int i=remaining.Count-1;i>0;i--){
     int j=random.Next(i+1);var a=remaining[i];remaining[i]=remaining[j];remaining[j]=a;
    }
   }
   int end=remaining.Count-1,chosen=end;
   long best=long.MaxValue;
   for(int i=end;i>=0;i--){
    string id=remaining[i];
    int heard=0;if(history!=null)history.TryGetValue(id,out heard);
    long score=(long)heard+(id==previous?5000000000L:0)+(id==last?2500000000L:0);
    if(score<best){best=score;chosen=i;}
   }
   previous=remaining[chosen];remaining.RemoveAt(chosen);return previous;
  }
 }
 List<string>[] pools=new List<string>[events.Length];
 Cycle[] cycles=new Cycle[events.Length];
 string lastSpoken="";
 double audioEnd=-1;
 List<string> ParsePool(string raw){
  var ids=new List<string>();
  foreach(string id in raw.Split('|')){
   if(id.Length>0&&id.IndexOfAny(Path.GetInvalidFileNameChars())<0&&!ids.Contains(id))ids.Add(id);
  }
  return ids;
 }
 void ReadSettings(){
  for(int i=0;i<pools.Length;i++){pools[i]=ParsePool(suggested[i]);cycles[i]=new Cycle();}
  try{
   bool legacy=!File.Exists(Settings);
   var file=legacy?Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"voice-v05.ini"):Settings;
   if(!File.Exists(file))return;
   var rows=File.ReadAllLines(file,Encoding.UTF8);
   if(rows.Length<2)return;
   int val;if(int.TryParse(rows[0],out val))volume=Math.Max(0,Math.Min(100,val));
   speech=rows[1]=="1";
   if(legacy){
    string[] original={"M022_呼唤","M057_摸头","M137_抗议","M077_好奇","","M056_问候"};
    for(int i=0;i<6&&i+2<rows.Length;i++)if(rows[i+2]!=original[i])pools[i]=ParsePool(rows[i+2]);
   }else for(int i=2;i<rows.Length;i++){
     int p=rows[i].IndexOf('=');if(p<1)continue;
     int n=Array.IndexOf(events,rows[i].Substring(0,p));
     if(n>=0)pools[n]=ParsePool(rows[i].Substring(p+1));else if(rows[i].StartsWith("autotalk="))autoTalk=rows[i].EndsWith("1");
   }
  }catch(IOException){}catch(UnauthorizedAccessException){}
 }
 bool SaveSettings(){
  try{
   var rows=new List<string>{volume.ToString(),speech?"1":"0"};
   for(int i=0;i<events.Length;i++)rows.Add(events[i]+"="+string.Join("|",pools[i]));
   rows.Add("autotalk="+(autoTalk?"1":"0"));string temp=Settings+".tmp";
   File.WriteAllLines(temp,rows,Encoding.UTF8);
   if(File.Exists(Settings))File.Replace(temp,Settings,null);else File.Move(temp,Settings);
   return true;
  }catch(Exception ex){MessageBox.Show("本次设置仅在当前会话生效。"+ex.Message);return false;}
 }
 string ChooseClip(int n){
  for(int i=0;i<pools[n].Count;i++){
   var id=cycles[n].Pick(pools[n],rng,lastSpoken,history);
   if(File.Exists(Path.Combine(Library,id+".wav"))){lastSpoken=id;return id;}
  }
  return "";
 }
 void OptionalReaction(int n,double t){
  if(t>=audioEnd&&chooser==null&&pending<0&&pools[n].Count>0)Say(n,t);
 }
 void VerifyLists(){
  var seeded=new Random(105);
  var original=pools;
  for(int n=0;n<events.Length;n++){
   var list=ParsePool(suggested[n]);
   foreach(var id in list)if(!captions.ContainsKey(id)||!File.Exists(Path.Combine(Library,id+".wav")))throw new Exception("Missing "+id);
   var bag=new Cycle();string last="";
   for(int round=0;round<60;round++){
    var seen=new HashSet<string>();
    for(int j=0;j<list.Count;j++){
     var pick=bag.Pick(list,seeded,last);
     if((list.Count>1&&pick==last)||!seen.Add(pick))throw new Exception("Repeat");
     last=pick;
    }
   }
  }
  pools=(List<string>[])original.Clone();
  for(int i=0;i<events.Length;i++){
   pools[i]=ParsePool(suggested[i]);cycles[i].Reset();
   var seen=new HashSet<string>();
   for(int j=0;j<pools[i].Count;j++){
    Respond(i,1);
    if(!seen.Add(lastSpoken)||!pools[i].Contains(lastSpoken)||line!=Chinese(lastSpoken))throw new Exception("scenario "+events[i]);
   }
  }
  autoTalk=false;
  pools[0]=ParsePool("M022_呼唤|M022_呼唤");pools[1]=new List<string>();
  pools[3]=ParsePool("M077_好奇|M028_惊讶");
  if(!SaveSettings())throw new Exception("save");
  ReadSettings();
  if(autoTalk||pools[0].Count!=1||pools[1].Count!=0||pools[3].Count!=2)throw new Exception("persistence");
  Respond(1,7);if(line!=words[1][0]&&line!=words[1][1])throw new Exception("empty");
  Respond(3,8);if(line!=Chinese(lastSpoken))throw new Exception("caption");
  autoTalk=true;pools=original;foreach(var c in cycles)c.Reset();
 }
}


