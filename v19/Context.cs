using System;
using System.IO;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Text;
partial class Pet {
 readonly Dictionary<string,int> history=new Dictionary<string,int>();
 readonly string recordFile=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"heard.tsv");
 bool autoTalk=true,greeted;
 double idleAt=53,quietUntil;


 void LoadHistory(){
  if(testing||!File.Exists(recordFile))return;
  try{
   foreach(var s in File.ReadAllLines(recordFile)){
    var pair=s.Split('\t');int n;
    if(pair.Length==2&&captions.ContainsKey(pair[0])&&int.TryParse(pair[1],out n)&&n>0)history[pair[0]]=n;
   }
  }catch(IOException){}catch(UnauthorizedAccessException){}
 }
 void Heard(string id){
  quietUntil=Now+18;if(testing)return;
  int n;history.TryGetValue(id,out n);history[id]=Math.Min(n,999999)+1;
  var data=new List<string>();foreach(var pair in history)data.Add(pair.Key+"\t"+pair.Value);
  try{File.WriteAllLines(recordFile,data,Encoding.UTF8);}catch(IOException){}catch(UnauthorizedAccessException){}
 }
 string Usage(List<string>[] choices){
  var used=new HashSet<string>();foreach(var list in choices)foreach(var id in list)if(captions.ContainsKey(id))used.Add(id);
  return "分配 "+used.Count+"/"+captions.Count+"   ·   已播 "+history.Count+" 条";
 }
 void Ambient(double t){
  if(Focusing||(gaming&&gp.Quiet))return;
  if(Listening)return;
  if(testing||!autoTalk||chooser!=null||sleeping||pressed||ContextMenuStrip.Visible||pending>=0||t<audioEnd||t<until||t<quietUntil||duration>0||t<actEnd)return;
  if(!greeted){
   greeted=true;
   if(t>6||touched>0)return;
   int h=DateTime.Now.Hour;
   OptionalReaction(h>=5&&h<11?9:10,t);return;
  }
  if(t<idleAt||t-touched<45)return;
  idleAt=t+150+rng.Next(91);
  OptionalReaction(11,t);
 }
 void ChatMenu(ContextMenuStrip menu){
  var chat=new ToolStripMenuItem("和丛雨聊聊"){Name="chat"};menu.Items.Add(chat);
  string[] prompts={"你是谁？","你是幽灵吗？","想吃点什么？","陪陪我吧","夸夸我","一起出发吧","晚安","开个玩笑","在想什么？","聊聊运动","唱首童谣","聊聊丛雨丸","刚刚对不起","下次见","提醒我工作"};
  for(int i=0;i<prompts.Length;i++){
   int n=27+i;
   chat.DropDownItems.Add(prompts[i],null,delegate{
    sleeping=false;touched=Now;resume=Now+4;angry=lastProtest=dizzy=-20;
    if(pools[n].Count==0){Silence();line="这个话题还没有配音。";until=Now+2;return;}
    Say(n,Now);resume=Math.Max(resume,audioEnd);
   });
  }
  var auto=new ToolStripMenuItem("主动问候与闲聊"){Checked=autoTalk,CheckOnClick=true};
  auto.Click+=delegate{autoTalk=auto.Checked;SaveSettings();};
  menu.Items.Add(auto);
  var status=new ToolStripMenuItem(){Enabled=false};
  chat.DropDownItems.Insert(0,status);
  chat.DropDownOpening+=delegate{status.Text=Usage(pools);};
 }
 void VoicePose(int pose){
  int n;
  switch(pose){
   case 21:n=8;break;case 17:n=18;break;case 20:n=13;break;case 22:n=24;break;
   case 8:n=17;break;case 12:n=19;break;case 11:n=20;break;case 9:n=21;break;
   case 10:n=22;break;case 5:n=23;break;default:return;
  }
  Say(n,Now);
 }
 void VerifyCoverage(){
  var unique=new HashSet<string>();
  for(int n=0;n<events.Length;n++){
   var ids=ParsePool(suggested[n]);foreach(var id in ids)unique.Add(id);
   var test=new Cycle();var counts=new Dictionary<string,int>();
   for(int j=0;j<ids.Count;j++)counts[ids[j]]=j+1;
   if(test.Pick(ids,rng,"",counts)!=ids[0])throw new Exception("priority");
  }
  if(unique.Count!=114||events.Length!=42)throw new Exception("coverage");
 }
}







