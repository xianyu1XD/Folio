using System;
using System.Linq;
using System.Text;
using System.IO;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Globalization;
using System.Windows.Media;

partial class Blackboard {
 string StatsView(){
  var list=journal.Stats;
  if(list.Count==0)return "新任务结束后会在这里显示耗时、验收与用量。";
  var text=new StringBuilder();
  int measured=list.Count(x=>x.Measured),unknown=list.Sum(x=>x.Unknown);
  text.AppendLine("共 "+list.Count+" 次执行    ·    一次通过 "+list.Count(x=>x.First)+" / "+measured+"    ·    无验收依据 "+(list.Count-measured));
  text.AppendLine("已知用量 "+list.Sum(x=>x.Input+x.Output)+" tokens    ·    用量不全 "+unknown+" 次请求");
  int noFee=list.Count(x=>!x.Cost.HasValue);
  text.AppendLine("执行时估算费用 "+list.Sum(x=>x.Cost??0).ToString("0.######")+"    ·    缺少用量或费率 "+noFee+" 项");
  foreach(var g in list.GroupBy(x=>x.Group).OrderByDescending(g=>g.Count())){
   var time=g.Select(x=>x.Seconds).OrderBy(x=>x).ToList();
   double median=(time[(time.Count-1)/2]+time[time.Count/2])/2;
   text.Append("\n"+g.Key+"    ·    "+g.Count()+" 次    ·    中位 "+median.ToString("0.00")+" 秒    ·    返工 "+g.Count(x=>x.Repair)+" 次");
  }
  return text.ToString().Trim();
 }
 static TextBlock Hint55(string value){
  var l=Label(value,13,"#B7BED1");l.TextWrapping=TextWrapping.Wrap;l.LineHeight=21;l.Margin=new Thickness(0,7,0,10);return l;
 }
 static Button Action55(string text){
  return new Button{Content=text,Foreground=B("#ECEFFB"),Background=B("#33374A"),BorderThickness=new Thickness(0),Padding=new Thickness(12,7,12,7),Margin=new Thickness(0,3,10,5),HorizontalAlignment=HorizontalAlignment.Left};
 }
 static decimal RateValue(string s){
  decimal d;Need(Decimal.TryParse(s.Trim(),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out d)&&d>=0&&d<=1000000,"费率应为 0 到 1000000 之间的数值。");return d;
 }
 void MetricsPanel(){
  var host=new StackPanel();
  var stats=Selectable(StatsView(),14);
  host.Children.Add(Block(stats,"#141620","Transparent",12,new Thickness(15)));
  host.Children.Add(Hint55("统计最近 240 次执行，排除主动停止和已保存内容的复用。一次通过以本机检查或复核为准，暂停计入失败。普通回复缺乏证据时单列。"));
  host.Children.Add(Label("已保存的成果    "+journal.Items.Count,15,ink,true));
  host.Children.Add(Hint55("仅在相同工作区和分工下使用。正文与作品须匹配原始任务，行模板只匹配表头和要求。独立加密保存在本机，可单独移除。"));
  foreach(var item in journal.Items.ToList()){
   var box=new DockPanel();var drop=Action55("移除");
   DockPanel.SetDock(drop,Dock.Right);box.Children.Add(drop);
   box.Children.Add(Label(item.Kind+"    "+item.When+"    "+Cut(item.Data.Replace("\r"," ").Replace("\n"," "),24),13,muted));host.Children.Add(box);
   drop.Click+=(s,e)=>{if(busy)return;journal.Items.Remove(item);if(CommitJournal()){host.Children.Remove(box);Sync();}else{journal.Items.Add(item);drop.Content="保存失败";}};
  }
  host.Children.Add(Label("模型费率",15,ink,true));
  host.Children.Add(Hint55("按每百万 Token 填写同一币种的输入、缓存读取、输出费率。按实际返回的模型名匹配。仅估算有完整用量的后续请求。费率全部留空可删除。"));
  var models=records.SelectMany(x=>x.Events).Where(e=>e.DirectHttp&&e.Dispatched&&e.AgentKey!="claude"&&(!String.IsNullOrEmpty(e.UsedModel)||!String.IsNullOrEmpty(e.RequestedModel))).Select(PriceKey).Concat(journal.Rates.Keys).Distinct().Take(24).ToList();
  var fields=new Dictionary<string,TextBox[]>();
  foreach(string model in models){
   var row=new DockPanel{Margin=new Thickness(0,3,0,3)};
   var cells=new StackPanel{Orientation=Orientation.Horizontal};DockPanel.SetDock(cells,Dock.Right);row.Children.Add(cells);
   row.Children.Add(Label(model,13,ink));host.Children.Add(row);
   Rate price;journal.Rates.TryGetValue(model,out price);
   var rates=price==null?null:new[]{price.In,price.Cache,price.Out};
   fields[model]=new TextBox[3];
   for(int i=0;i<3;i++){
    var field=new TextBox{Width=80,MaxLength=14,Background=B("#11141E"),Foreground=Brushes.White,CaretBrush=Brushes.White,BorderBrush=B("#3C4052"),Padding=new Thickness(5),Margin=new Thickness(3,0,0,0),Text=rates==null?"":rates[i].ToString(CultureInfo.InvariantCulture),ToolTip=new[]{"输入","缓存读取","输出"}[i]};
    fields[model][i]=field;cells.Children.Add(field);
   }
  }
  var message=Hint55(writeIssue);
  if(models.Count>0){
   var save=Action55("保存费率");host.Children.Add(save);
   save.Click+=(s,e)=>{
    var previous=journal.Rates;
    try{
     var next=new Dictionary<string,Rate>(previous);
     foreach(var pair in fields){
      var x=pair.Value;
      if(x.All(f=>String.IsNullOrWhiteSpace(f.Text)))next.Remove(pair.Key);
      else next[pair.Key]=new Rate{In=RateValue(x[0].Text),Cache=RateValue(x[1].Text),Out=RateValue(x[2].Text)};
     }
     journal.Rates=next;Need(CommitJournal(),writeIssue);message.Text="费率已保存。";
    }catch(Exception ex){journal.Rates=previous;message.Text=ex.Message;}
   };
  }else host.Children.Add(Hint55("有直连模型返回用量后可填费率。"));
  var clear=Action55("清除统计");host.Children.Add(clear);
  clear.Click+=(s,e)=>{
   if(busy||MessageBox.Show(w,"仅清除运行统计与调度样本，保留任务和已保存成果。","清除统计",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
   var old=journal.Stats;journal.Stats=new List<Sample>();if(!CommitJournal()){journal.Stats=old;message.Text=writeIssue;}stats.Text=StatsView();
  };
  host.Children.Add(message);
  ShowSheet("运行分析",new ScrollViewer{Content=host,MaxHeight=Math.Max(280,Math.Min(650,w.ActualHeight-185)),VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled},Math.Min(745,w.ActualWidth-40));
 }
 void PinButton(){
  var button=Q<Button>("remember");
  string kind=busy?"":PinKind(run);button.Visibility=Show(kind!="");
  if(kind=="")return;
  var item=MemoryFor(run,run.TemplateKey);
  button.Content=item==null?"记住"+kind:"取消记忆";
  button.ToolTip=kind=="行模板"?"确认并保存这一行模板。同表头和要求的下一批数据直接在本机展开，不保存数据行。":"确认此交付可复用。下次相同要求、工作区和分工直接使用，不发模型请求。可在运行分析中移除。";
 }
 void DispatchPreview(Record draft){
  if(!draft.Adaptive||String.IsNullOrWhiteSpace(draft.Goal)||LocalCommand(draft))return;
  var line=Q<TextBlock>("budget");
  var saved=MemoryFor(draft);
  if(saved!=null){
   if(line.Tag==null)line.Tag=line.Text;
   line.Text="已记住"+saved.Kind+" · 先核对再复用";line.ToolTip="已保存 "+saved.When+"。原文件发生变化时恢复制作。";return;
  }
  if(PaperFor(draft)!=null||PlanFor(draft)!=null||FastJob(draft)!=null)return;
  var policy=Decide(draft);
  if(policy.Review||!policy.Assist){
   if(line.Tag==null)line.Tag=line.Text;
   line.Text=(policy.Review?"独立复核":"主模型优先")+" · "+(draft.Limit<2&&policy.Review?"至少需 2 次":"最多 "+draft.Limit+" 次");line.ToolTip=policy.Why;
  }
 }
}
