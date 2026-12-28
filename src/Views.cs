using System;
using System.IO; using IOPath=System.IO.Path;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Diagnostics;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging; using System.Windows.Shapes;
using System.Windows.Markup;
using System.Security.Cryptography;
using System.Windows.Shell;
using System.Windows.Media.Animation;
using System.Windows.Threading;
partial class Blackboard {
 static TextBlock Label(string s,double n=14,string c=ink,bool bold=false){
  return new TextBlock{Text=s,Foreground=B(c),FontSize=n,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,
   TextTrimming=TextTrimming.CharacterEllipsis,VerticalAlignment=VerticalAlignment.Center};
 }
 static TextBlock Icon(string symbol,double size,string color){
  var t=Label(symbol,size,color);t.FontFamily=new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");return t;
 }
 static Border Block(UIElement child,string bg,string border,int radius,Thickness padding){
  return new Border{Child=child,Background=B(bg),BorderBrush=B(border),BorderThickness=new Thickness(border=="Transparent"?0:1),Padding=padding,CornerRadius=new CornerRadius(radius)};
 }
 static Border Badge(UIElement child,string bg,int size,int radius){
  var v=Block(child,bg,"Transparent",radius,new Thickness(0));v.Width=v.Height=size;
  ((FrameworkElement)child).HorizontalAlignment=HorizontalAlignment.Center;return v;
 }
 static Visibility Show(bool visible){return visible?Visibility.Visible:Visibility.Collapsed;}
 static string FileName(string f){
  try{string s=IOPath.GetFileName(f.TrimEnd('\\'));return String.IsNullOrEmpty(s)?f:s;}catch{return f;}
 }
 static BitmapSource Thumb(string file,int width){
  if(!Regex.IsMatch(file,@"\.(?:png|jpe?g|gif|bmp|tiff?)$",RegexOptions.IgnoreCase))return null;
  try{
   if(file.StartsWith(@"\\")||new FileInfo(file).Length>16777216)return null;
   using(var stream=File.Open(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite)){
    var img=new BitmapImage();img.BeginInit();img.DecodePixelWidth=width;img.CacheOption=BitmapCacheOption.OnLoad;
    img.StreamSource=stream;img.EndInit();img.Freeze();return img;
   }
  }catch{return null;}
 }
 void DrawChips(WrapPanel host,List<string> paths,int count,bool reply){
  foreach(var path in paths){
   string f=path;var line=new StackPanel{Orientation=Orientation.Horizontal};
   var thumb=Thumb(f,74);
   if(thumb!=null){
    var preview=PlainButton(new Image{Source=thumb,Width=34,Height=30,Stretch=Stretch.UniformToFill,Clip=new RectangleGeometry(new Rect(0,0,34,30),5,5)});
    preview.ToolTip="预览图片";preview.Click+=(s,e)=>PreviewImage(f);line.Children.Add(preview);
   }else line.Children.Add(Icon(Directory.Exists(f)?"\uE8B7":"\uE8A5",16,blue));
   var name=Label(FileName(f),13,ink);name.Margin=new Thickness(8,0,5,0);name.MaxWidth=compact?156:211;line.Children.Add(name);
   var remove=PlainButton(Icon("\uE711",10,muted));remove.Padding=new Thickness(6,8,6,8);remove.ToolTip="移除附件";
   remove.Click+=(s,e)=>{paths.Remove(f);ReleaseClip(f);if(reply)DrawReplyFiles();else{Notice(saveError);DrawFiles();Sync();}};line.Children.Add(remove);
   var chip=Block(line,"#222531",grey,9,new Thickness(thumb==null?10:4,4,4,4));chip.ToolTip=f;chip.Margin=new Thickness(1,2,7,4);host.Children.Add(chip);
   if(host.Children.Count>count)Enter(chip,0,5);
  }
 }
 void DrawFiles(){
  Reframe(true);
  var host=Q<WrapPanel>("attachments");int count=host.Children.Count;host.Children.Clear();
  DrawChips(host,files,count,false);
  if(files.Count>0&&extensions.Count>0){
   string invalid=Preflight(Draft());if(invalid!="")Notice(invalid);
  }
 }
 void PreviewImage(string file){
  var thumb=Thumb(file,1250);if(thumb==null){Notice("无法预览图片，请确认文件仍可访问。");return;}
  ShowSheet(FileName(file),new Image{Source=thumb,MaxHeight=w.ActualHeight*.64,Stretch=Stretch.Uniform},Math.Min(860,w.ActualWidth-60));
 }
 void ShowSheet(string title,FrameworkElement content,double width){
  var popup=new Window{Owner=w,Title=title,Width=width,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner,
   Background=Brushes.Transparent,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,AllowsTransparency=true,
   FontFamily=w.FontFamily,ShowInTaskbar=false};
  var panel=new StackPanel();var heading=new DockPanel{Margin=new Thickness(0,0,0,13)};
  var close=PlainButton(Icon("\uE8BB",13,muted));close.IsCancel=true;close.Padding=new Thickness(9);close.ToolTip="关闭  Esc";
  DockPanel.SetDock(close,Dock.Right);heading.Children.Add(close);heading.Children.Add(Label(title,18,ink,true));panel.Children.Add(heading);
  heading.MouseLeftButtonDown+=(s,e)=>{if(e.LeftButton==MouseButtonState.Pressed)popup.DragMove();};
  panel.Children.Add(content);
  var shell=Block(panel,"#1B1D29",grey,17,new Thickness(22,16,22,22));shell.Effect=Shadow(25,5,.2);
  shell.Margin=new Thickness(25);popup.Content=shell;popup.Loaded+=(s,e)=>Enter(shell,0,10);
  popup.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape){e.Handled=true;popup.Close();}};popup.ShowDialog();
 }
 static TextBox Selectable(string value,int size=14){
  var t=new TextBox{IsReadOnly=true,Text=value??"",TextWrapping=TextWrapping.Wrap,FontSize=size,Background=Brushes.Transparent,
   Foreground=B("#DBDFEC"),BorderThickness=new Thickness(0),VerticalScrollBarVisibility=ScrollBarVisibility.Disabled};
  TextBlock.SetLineHeight(t,size+10);return t;
 }
 void Inspect(string title,string body){
  var pane=Selectable(body,15);pane.MaxHeight=w.ActualHeight*.58;pane.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;
  ShowSheet(title,Block(pane,"#14151D","Transparent",10,new Thickness(12)),body.Length<90&&body.IndexOf('\n')<0?510:Math.Min(775,w.ActualWidth-50));
 }
 void History(){
  var host=Q<StackPanel>("history");host.Children.Clear();
  string query=Q<TextBox>("search").Text.Trim();
  var visible=records.Where(r=>query==""||(r.Goal+" "+r.Workspace+" "+Strategy(r)).IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0).ToList();
  Q<TextBlock>("historyCount").Text=visible.Count==0?"":visible.Count.ToString();
  if(visible.Count==0){
   var empty=Label(query==""?"完成的任务将显示在这里":"没有匹配的任务",13,"#868BA2");empty.Margin=new Thickness(10,6,0,0);host.Children.Add(empty);
  }
  foreach(var rec in visible){
   var r=rec;var row=new DockPanel();
   var dot=new Ellipse{Fill=B(r.State=="已完成"?"#6ECBAB":r.State=="执行中"?"#C1ABFF":"#E9A277"),Width=6,Height=6,Margin=new Thickness(0,0,9,1)};
   row.Children.Add(dot);
   var col=new StackPanel();col.Children.Add(Label(Cut(r.Goal.Split('\n')[0].Trim(),30),13,ink,reading&&r==run));
   var sub=Label(r.Time+"   ·   "+r.State,12,"#979CB0");sub.Margin=new Thickness(0,4,0,0);col.Children.Add(sub);row.Children.Add(col);
   var btn=PlainButton(row);btn.Padding=new Thickness(10,10,8,10);btn.Background=B(reading&&r==run?"#1B1D29":"Transparent");
   System.Windows.Automation.AutomationProperties.SetAutomationId(btn,"task-"+r.Id);
   btn.ToolTip=Cut(r.Goal,140);btn.IsEnabled=!busy||r==run;
   btn.Click+=(s,e)=>{if(!busy){run=r;reading=true;Display();}};host.Children.Add(btn);
  }
 }
 string lastPage="",lastState="",lastActivity="";
 int tab;
 readonly HashSet<int> expanded=new HashSet<int>();
 DispatcherTimer tick;
 void SetupReader(){
  Click("original",()=>SelectTab(2));Click("processTab",()=>SelectTab(1));Click("resultTab",()=>SelectTab(0));
  Click("approve",()=>{var gate=approval;if(gate!=null){Q<Button>("approve").IsEnabled=false;gate.TrySetResult(true);}});
  tick=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
  tick.Tick+=(s,e)=>{if(busy&&reading)Stamp();else tick.Stop();};w.Closed+=(s,e)=>tick.Stop();
 }
 void Stamp(){
  string t=run.Started==0?"":((run.Finished>0&&run.Finished-run.Started<TimeSpan.TicksPerSecond)?Math.Max(1,(run.Finished-run.Started)/10000)+" 毫秒":Elapsed(Duration(run.Started,run.Finished)))+"   ·   ";
  Q<TextBlock>("elapsed").Text=t+run.Events.Count+" 个步骤";
 }
 void SelectTab(int index){
  if(tab==index)return;tab=index;PaintReader(true);Q<ScrollViewer>("eventsScroll").ScrollToTop();
 }
 void Display(){
  string page=reading?run.Id:"draft";bool entering=lastPage!=page;lastPage=page;
  Q<Grid>("pageHost").Visibility=Show(!reading);Q<Grid>("reader").Visibility=Show(reading);
  Sync();History();Lanes();
  if(!reading){
   Reframe(false);
   if(entering)Enter(Q<Grid>("home"),-9,0);return;
  }
  string kind=Kind(run),final=Result(run);
  bool change=entering||run.State!=lastState;lastState=run.State;
  if(change){tab=final==""?1:0;expanded.Clear();}
  if(entering)Enter(Q<Grid>("reader"),12,0);
  Q<TextBlock>("taskTitle").Text=Cut(run.Goal.Split('\n')[0].Trim(),140);
  Q<TextBlock>("meta").Text=run.Workspace+"    /    "+Strategy(run)+"    /    "+run.Time+"    /    "+run.State;
  bool gate=run.State=="等待确认"&&busy;
  if(busy&&!testing&&!tick.IsEnabled)tick.Start();Stamp();
  Route(Q<StackPanel>("progress"),kind,run,entering);
  string activity=run.Id+"-"+run.Events.Count+"-"+run.State;
  PaintReader(change||lastActivity!=activity&&tab==1);lastActivity=activity;
  var warning=Q<TextBlock>("warning");
  warning.Text=saveError+(run.State==Replied?"已收到模型回复，未验收。请自行核对内容和执行结果。":run.Error!=""?"后续调用已停止。可展开执行记录核对已有成果。":gate?"已停在实施前。确认后才会发送下一步。":busy?(stopped?"正在停止，等待当前请求返回…":"切换标签可查看前序成果。Orca 中如有授权提示，请先处理。"):
   run.ParentId!=null?"文件位置已确认。请打开成品核对内容。":run.Artifact!=null?BudgetNote(run)+(run.VisionProof!=null?" · 成品图复核通过":" · 双屏验收通过"):run.Batch=="本机构建与测试"?BudgetNote(run):!String.IsNullOrEmpty(run.Batch)?BudgetNote(run)+"。"+run.Checks:run.Adaptive?(run.Checks==""?"未指定本机检查。":"本机检查已通过。")+(run.Events.Any(x=>x.Seat==Review)?"已独立复核。":"未独立复核。"):kind==Standard?"验收清单已通过。关键数字与实际文件建议抽查。":kind==Complex?"已按选定方案完成独立验证。":kind==Quick?"单轮交付，未经独立审查。":"已完成本次协作。");
  warning.Foreground=B(run.Error!=""||saveError!=""?"#FC9A94":muted);warning.ToolTip=run.Error!=""?run.Error:warning.Text;
  PinButton();
  Q<Button>("approve").Visibility=Show(gate);Q<Button>("approve").IsEnabled=gate&&!stopped;
  Q<Button>("stop").Visibility=Show(busy);Q<Button>("stop").IsEnabled=!stopped;Q<Button>("stop").Content=gate?"取消执行":"停止后续调用";
  Q<Button>("reuse").Content=CanResume(run)?"继续组装":"作为新草稿";
  Q<Button>("reuse").ToolTip=CanResume(run)?"创建续做草稿，核对后再运行。复用匹配的模块，重新验收。":null;
  bool recoverable=!busy&&RebuildPlan(run)!=null;
  Q<Button>("saveAnswer").Content=recoverable?"本机重组":run.Artifact==null?"保存结果":"打开作品";
  Q<Button>("saveAnswer").ToolTip=recoverable?"从已有回复重新组装并验收，不会调用任何模型。":null;
  Q<Button>("saveAnswer").Visibility=Show(final!=""||recoverable);Q<Button>("copy").Visibility=Show(final!="");Q<Button>("remove").Visibility=Show(!busy);Q<Button>("reuse").Visibility=Show(!busy);Q<Button>("back").Visibility=Show(!busy);
  FollowView();
  if(change||busy&&tab==1&&expanded.Count==0)Q<ScrollViewer>("eventsScroll").ScrollToTop();
 }
 void PaintReader(bool animate){
  var host=Q<StackPanel>("events");host.Children.Clear();var final=Result(run);
  string[] titles={"resultTab","processTab","original"};
  for(int i=0;i<titles.Length;i++){
   var b=Q<Button>(titles[i]);b.Background=B(i==tab?"#383352":"Transparent");b.Foreground=B(i==tab?"#E5DDFF":muted);
   if(i==0){b.Visibility=Show(final!="");b.Content=run.State==Replied?"模型回复":"交付结果";}
  }
  Q<Button>("processTab").Content="执行记录  "+run.Events.Count;
  if(tab==1&&(run.Trace!=""||run.Checks!="")){
   var trace=Selectable((run.Trace+run.Checks).Trim(),13);trace.Margin=new Thickness(6,5,6,14);host.Children.Add(trace);
  }
  if(tab==0){
   var doc=new StackPanel();var h=new DockPanel();
   bool reply=run.State==Replied;var check=reply?Badge(Icon("\uE8BD",13,blue),"#302B46",25,13):Badge(Icon("\uE73E",13,green),"#1F3F3A",25,13);check.Margin=new Thickness(0,0,10,0);h.Children.Add(check);
   h.Children.Add(Label(reply?"模型回复 · 未验收":"交付结果",17,ink,true));var x=Delivery(run);
   var who=Label(x==null?"":ShortName(x),13,muted);who.HorizontalAlignment=HorizontalAlignment.Right;h.Children.Add(who);doc.Children.Add(h);
   FrameworkElement answer=TableView(final)??(String.IsNullOrEmpty(run.Batch)?Formatted(final):Selectable(Cut(final,14000)+(final.Length>14000?"\n仅预览前 14000 字，复制或保存可取得全文。":""),14));answer.Margin=new Thickness(0,13,0,0);doc.Children.Add(answer);
   host.Children.Add(Block(doc,"#1B1D29",grey,15,new Thickness(23,20,23,23)));
  }else if(tab==2){
   var content=new StackPanel();content.Children.Add(Label("原始任务",17,ink,true));
   var original=Selectable(Body(run),15);original.Margin=new Thickness(0,10,0,19);content.Children.Add(original);
   content.Children.Add(Label("执行分工",16,ink,true));var info=Selectable(TeamSummary(run));info.Margin=new Thickness(0,7,0,0);content.Children.Add(info);
   host.Children.Add(Block(content,"#1B1D29",grey,15,new Thickness(21)));
  }else{
   if(run.Gate!=""&&run.State=="等待确认"){
    var check=new StackPanel();check.Children.Add(Label("请确认实施范围",16,blue,true));
    var text=Selectable(run.Gate,15);text.Margin=new Thickness(0,8,0,0);check.Children.Add(text);
    var panel=Block(check,"#27243B","#514577",14,new Thickness(18));panel.Margin=new Thickness(0,0,0,12);host.Children.Add(panel);
   }
   if(run.Error!=""){
    var error=Selectable(run.Error);error.Foreground=B("#FFACA0");
    var banner=Block(error,"#34232A","#573039",12,new Thickness(15,9,15,9));banner.Margin=new Thickness(0,0,0,11);host.Children.Add(banner);
   }
   for(int i=run.Events.Count-1;i>=0;i--)host.Children.Add(EventRow(i));
  }
  if(animate)Enter(host,0,6);
 }
 Border EventRow(int index){
  var entry=run.Events[index];bool current=index==run.Events.Count-1,ready=entry.Raw!=null;
  bool open=expanded.Contains(index);if(current&&run.Error!=""&&ready)open=!open;
  var group=new StackPanel();
  var head=new DockPanel();var num=Badge(Label((index+1).ToString("00"),12,ready?green:blue,true),ready?"#203633":"#302B46",28,9);num.Margin=new Thickness(0,0,11,0);head.Children.Add(num);
  var title=Label(entry.Name,15,ink,true);title.Margin=new Thickness(0,0,12,0);head.Children.Add(title);
  string info=!ready?(busy?entry.Phase:run.State):entry.Started>0?Elapsed(Duration(entry.Started,entry.Finished)):"已回复";
  var more=Icon(open?"\uE70E":"\uE70D",12,muted);more.Margin=new Thickness(12,0,0,0);DockPanel.SetDock(more,Dock.Right);if(ready)head.Children.Add(more);
  var time=Label(info,13,muted);DockPanel.SetDock(time,Dock.Right);head.Children.Add(time);
  if(!String.IsNullOrEmpty(entry.Brief)&&!compact){
   var meta=Label(entry.Brief,13,muted);meta.Margin=new Thickness(0,0,20,0);DockPanel.SetDock(meta,Dock.Right);head.Children.Add(meta);
  }
  head.Children.Add(Label(ShortName(entry)+(String.IsNullOrEmpty(entry.RequestedEffort)?"":"  ·  "+LevelName(entry.RequestedEffort)),13,blue,true));
  var btn=PlainButton(head);btn.Padding=new Thickness(6,6,8,6);btn.ToolTip=(String.IsNullOrEmpty(entry.RequestedModel)?"":ShortId(entry.RequestedModel)+"\n")+entry.Session;
  btn.Click+=(s,e)=>{if(!ready)return;if(!expanded.Add(index))expanded.Remove(index);PaintReader(false);};
  group.Children.Add(btn);
  if(compact&&!String.IsNullOrEmpty(entry.Brief)){var summary=Label(entry.Brief,12,muted);summary.Margin=new Thickness(46,0,0,4);group.Children.Add(summary);}
  if(ready&&open){
   var body=Selectable(Cut(String.IsNullOrEmpty(entry.Detail)?entry.Raw:entry.Detail,20000));
   body.Margin=new Thickness(8,7,8,3);group.Children.Add(body);
   var inspect=PlainButton(Label("查看原始回复",13,blue));inspect.HorizontalAlignment=HorizontalAlignment.Left;inspect.Padding=new Thickness(8,6,8,6);
   inspect.Click+=(s,e)=>Inspect(entry.Name+" · "+ShortName(entry),entry.Raw);group.Children.Add(inspect);Enter(body,0,-4);
  }else if(!ready&&busy){
   var stripe=new Border{Height=3,CornerRadius=new CornerRadius(2),Background=B("#363147"),Margin=new Thickness(8,9,8,4),ClipToBounds=true};
   var bar=new Border{Height=3,CornerRadius=new CornerRadius(2),Width=140,HorizontalAlignment=HorizontalAlignment.Left,Background=B(flame)};
   stripe.Child=bar;group.Children.Add(stripe);
   if(Animate){
    var move=new TranslateTransform();bar.RenderTransform=move;
    var a=Glide(-142,Math.Min(w.ActualWidth-300,956),1650,0);a.RepeatBehavior=RepeatBehavior.Forever;a.EasingFunction=new SineEase{EasingMode=EasingMode.EaseInOut};
    move.BeginAnimation(TranslateTransform.XProperty,a);
   }
  }
  var card=Block(group,"#1B1D29",current&&busy?"#7961AB":grey,13,new Thickness(10,9,10,9));card.Margin=new Thickness(0,0,0,9);
  return card;
 }
 static Entry Delivery(Record r){
  if(r.State==Replied)return PlainReply(r)?r.Events[0]:null;
  if(r.State!="已完成")return null;
  string kind=Kind(r);
  if(r.Adaptive)return r.AnswerIndex>=0&&r.AnswerIndex<r.Events.Count?r.Events[r.AnswerIndex]:null;
  if(kind==Legacy)return r.Events.LastOrDefault(x=>x.Model==0);
  int step=FlowFor(kind).Delivery;
  return r.Events.LastOrDefault(x=>x.Step==step&&x.Seat!=Judge&&x.Name!="争议判断");
 }
 static string Result(Record r){var e=Delivery(r);return e==null?"":e.Detail??"";}
}
