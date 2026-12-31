using System;
using System.Collections.Generic;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
partial class Pet {
 void Choose(){
  if(chooser!=null){chooser.Activate();return;}
  if(!Directory.Exists(Library)){MessageBox.Show("未找到 voices 语音目录。");return;}
  pending=-1;Silence();
  var f=chooser=new Form{Text="丛雨   /   动作配音",ClientSize=new Size(760,570),MinimumSize=new Size(690,510),StartPosition=FormStartPosition.CenterScreen,TopMost=true,Font=new Font("Microsoft YaHei UI",10),BackColor=Color.FromArgb(248,246,249)};
  var accent=Color.FromArgb(97,55,91);
  var actions=new ComboBox{Left=18,Top=17,Width=156,DropDownStyle=ComboBoxStyle.DropDownList};
  actions.Items.AddRange(events);
  actions.MaxDropDownItems=16;actions.IntegralHeight=false;actions.DropDownHeight=340;var count=new Label{Left=190,Top=20,Width=280,Height=26,ForeColor=accent};
  var reset=new Button{Left=502,Top=14,Width=126,Height=33,Text="恢复本项推荐"};
  var clear=new Button{Left=636,Top=14,Width=105,Height=33,Text="清空本项"};
  var search=new TextBox{Left=18,Top=59,Width=380};
  var tip=new Label{Left=408,Top=62,Width=182,Text="搜台词或编号"};
  var only=new CheckBox{Left=608,Top=60,Width=130,Text="只看已选"};
  var grid=new ListView{ShowItemToolTips=true,Left=18,Top=98,Width=723,Height=305,View=View.Details,CheckBoxes=true,FullRowSelect=true,MultiSelect=false,HideSelection=false,HeaderStyle=ColumnHeaderStyle.Nonclickable,Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right|AnchorStyles.Bottom};
  grid.Columns.Add("勾选   /   编号",176);grid.Columns.Add("中文台词",431);grid.Columns.Add("播放",76);
  var bottom=AnchorStyles.Left|AnchorStyles.Bottom;
  var status=new Label{Left=20,Top=412,Width=720,Height=43,Text="勾选多条后随机轮播。切换动作会保留勾选，点「保存全部」一起保存。",Anchor=bottom,ForeColor=accent};
  var play=new Button{Left=18,Top=459,Width=100,Height=34,Text="试听选中行",Anchor=bottom};
  var shuffle=new Button{Left=126,Top=459,Width=100,Height=34,Text="随机试听",Anchor=bottom};
  var stop=new Button{Left=234,Top=459,Width=75,Height=34,Text="停止",Anchor=bottom};
  var volumeText=new Label{Left=348,Top=465,Width=100,Text="音量 "+volume+"%",Anchor=bottom};
  var bar=new TrackBar{Left=446,Top=457,Width=292,Maximum=100,Value=volume,TickFrequency=10,Anchor=bottom};
  var save=new Button{Left=610,Top=514,Width=131,Height=38,Text="保存全部",BackColor=accent,ForeColor=Color.White,FlatStyle=FlatStyle.Flat,Anchor=AnchorStyles.Right|AnchorStyles.Bottom};
  var close=new Button{Left=508,Top=514,Width=90,Height=38,Text="关闭",Anchor=AnchorStyles.Right|AnchorStyles.Bottom};
  var hint=new Label{Left=18,Top=522,Width=475,Height=35,Text="不勾选可关闭该动作的语音。",Anchor=bottom};
  var ids=new List<string>();foreach(string file in Directory.GetFiles(Library,"*.wav"))ids.Add(Path.GetFileNameWithoutExtension(file));
  ids.Sort(delegate(string a,string b){int p=(a.StartsWith("M")?0:1)-(b.StartsWith("M")?0:1);return p!=0?p:String.CompareOrdinal(a,b);});
  var draft=new List<string>[events.Length];for(int i=0;i<draft.Length;i++)draft[i]=new List<string>(pools[i]);
  bool writing=false,dirty=false;
  var sample=new Cycle();var prng=new Random();
  int originalVolume=volume;
  Action update=delegate{
   int n=actions.SelectedIndex;int size=draft[n].Count;
   count.Text="已选 "+size+" 条   ·   "+(size==0?"不播放":size==1?"固定播放":"随机轮播");
   shuffle.Enabled=size>0;
   hint.Text=dirty?"尚未保存，切换动作不会丢失勾选。":Usage(draft);
  };
  Action reload=delegate{
   writing=true;grid.BeginUpdate();grid.Items.Clear();
   var pick=draft[actions.SelectedIndex];string q=search.Text.Trim();
   foreach(string id in ids){
    bool selected=pick.Contains(id);if(only.Checked&&!selected)continue;
    string text=Chinese(id);if((id+" "+text).IndexOf(q,StringComparison.OrdinalIgnoreCase)<0)continue;
    var row=new ListViewItem(id){ToolTipText=text+"    "+id,Tag=id,Checked=selected,BackColor=selected?Color.FromArgb(240,232,242):Color.White};
    row.SubItems.Add(text);int plays;history.TryGetValue(id,out plays);row.SubItems.Add(plays==0?"未播":plays+" 次");grid.Items.Add(row);
   }
   grid.EndUpdate();writing=false;update();
  };
  grid.ItemChecked+=(s,e)=>{
   if(writing||!f.Visible||actions.SelectedIndex<0)return;
   var pick=draft[actions.SelectedIndex];string id=(string)e.Item.Tag;
   if(e.Item.Checked==pick.Contains(id))return;if(e.Item.Checked)pick.Add(id);else pick.Remove(id);
   e.Item.BackColor=e.Item.Checked?Color.FromArgb(240,232,242):Color.White;
   dirty=true;sample.Reset();update();
   if(only.Checked&&!e.Item.Checked&&f.IsHandleCreated)f.BeginInvoke(reload);
  };
  actions.SelectedIndexChanged+=delegate{sample.Reset();search.Clear();only.Checked=false;reload();};
  search.TextChanged+=delegate{reload();};only.CheckedChanged+=delegate{reload();};
  clear.Click+=delegate{draft[actions.SelectedIndex].Clear();dirty=true;sample.Reset();only.Checked=false;reload();};
  reset.Click+=delegate{int n=actions.SelectedIndex;draft[n]=ParsePool(suggested[n]);dirty=true;sample.Reset();search.Clear();only.Checked=true;reload();};
  Action<string> audition=delegate(string id){
   Play(id,true,Now);status.Text=id+"    "+Chinese(id);
   if(volume==0)status.Text="当前静音    "+status.Text;
  };
  play.Click+=delegate{if(grid.SelectedItems.Count!=0)audition((string)grid.SelectedItems[0].Tag);else status.Text="请先单击一行台词。";};
  grid.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;play.PerformClick();}};
  shuffle.Click+=delegate{var id=sample.Pick(draft[actions.SelectedIndex],prng,"");if(id!="")audition(id);};
  stop.Click+=delegate{Silence();status.Text="试听已停止。";};
  bar.ValueChanged+=delegate{volume=bar.Value;volumeText.Text="音量 "+volume+"%";if(volume==0)Silence();dirty=true;update();};
  Func<bool> commit=delegate{
   for(int i=0;i<draft.Length;i++){
    if(string.Join("|",pools[i])!=string.Join("|",draft[i]))cycles[i].Reset();
    pools[i]=new List<string>(draft[i]);
   }
   if(!SaveSettings())return false;
   originalVolume=volume;dirty=false;update();hint.Text="已保存  "+Usage(pools);return true;
  };
  save.Click+=delegate{commit();};close.Click+=delegate{f.Close();};
  f.FormClosing+=(s,e)=>{
   if(!dirty)return;
   var answer=MessageBox.Show(f,"保存刚刚更改的语音和音量吗？","动作配音",MessageBoxButtons.YesNoCancel);
   if(answer==DialogResult.Cancel)e.Cancel=true;
   else if(answer==DialogResult.Yes)e.Cancel=!commit();
   else volume=originalVolume;
  };
  f.FormClosed+=delegate{Silence();chooser=null;touched=Now;};
  f.Controls.AddRange(new Control[]{actions,count,reset,clear,search,tip,only,grid,status,play,shuffle,stop,volumeText,bar,save,close,hint});
  StyleWindow(f);grid.CreateControl();
  f.Show();actions.SelectedIndex=0;
  if(testing){
   if(dirty||grid.Items.Count!=captions.Count)throw new Exception("open "+dirty+" rows "+grid.Items.Count);
   only.Checked=true;
   if(grid.Items.Count!=pools[0].Count)throw new Exception("filter");
   only.Checked=false;search.Text="M057";
   if(grid.Items.Count!=1)throw new Exception("search");
   grid.Items[0].Checked=true;
   actions.SelectedIndex=1;clear.PerformClick();actions.SelectedIndex=0;
   if(!draft[0].Contains("M057_摸头")||draft[1].Count!=0)throw new Exception("switch");
   reset.PerformClick();actions.SelectedIndex=1;reset.PerformClick();
   if(!commit())throw new Exception("commit");if(pools[0].Count!=10||pools[1].Count!=7)throw new Exception("recommend");
   using(var bmp=new Bitmap(f.Width,f.Height)){f.DrawToBitmap(bmp,new Rectangle(0,0,f.Width,f.Height));bmp.Save("voice-ui.png",System.Drawing.Imaging.ImageFormat.Png);}
  }
 }
}







