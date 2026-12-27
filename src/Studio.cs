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
 const string blue="#BAA9FF",ink="#F0F0FA",muted="#A0A3BA",grey="#30323F",green="#6FD8B7",flame="#9E87FD",paper="#101117";
 bool reduceMotion,compact;
 bool Animate {get{return !testing&&!reduceMotion&&SystemParameters.ClientAreaAnimation&&!SystemParameters.HighContrast&&w.IsVisible;}}
 static DoubleAnimation Glide(double from,double to,int ms,int delay){
  return new DoubleAnimation(from,to,new Duration(TimeSpan.FromMilliseconds(ms))){
   BeginTime=TimeSpan.FromMilliseconds(delay),EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut},FillBehavior=FillBehavior.Stop};
 }
 void Enter(FrameworkElement view,double x=0,double y=7,int delay=0,int speed=205){
  if(!Animate||view.Visibility!=Visibility.Visible)return;
  var move=new TranslateTransform();view.RenderTransform=move;
  var opacity=Glide(.25,1,speed,delay);
  if(delay>0){
   opacity.BeginTime=TimeSpan.Zero;opacity.Duration=TimeSpan.FromMilliseconds(speed+delay);
   opacity.From=0;
  }
  view.BeginAnimation(UIElement.OpacityProperty,opacity);
  if(x!=0)move.BeginAnimation(TranslateTransform.XProperty,Glide(x,0,speed+delay,0));
  if(y!=0)move.BeginAnimation(TranslateTransform.YProperty,Glide(y,0,speed+delay,0));
 }
 void Travel(int before,int after){
  if(!Animate)return;
  var glow=Q<Border>("glow");Grid.SetColumn(glow,after*2);
  var move=new TranslateTransform();glow.RenderTransform=move;
  double step=(Q<Grid>("modeGrid").ActualWidth+2)/3.0;
  move.BeginAnimation(TranslateTransform.XProperty,Glide((before-after)*step,0,245,0));
  glow.BeginAnimation(UIElement.OpacityProperty,Glide(.85,0,310,0));
 }
 void MotionButton(){
  var b=Q<Button>("motion");b.ToolTip=reduceMotion?"开启界面动效":"减少界面动效";
  var t=Q<TextBlock>("motionIcon");t.Foreground=B(reduceMotion?muted:blue);t.Text=reduceMotion?"\uE769":"\uE945";
  System.Windows.Automation.AutomationProperties.SetName(b,(string)b.ToolTip);
 }
 void ToggleMotion(){
  reduceMotion=!reduceMotion;MotionButton();PlaySky();
  if(!testing)try{File.WriteAllText(IOPath.Combine(local,"motion.txt"),reduceMotion?"reduce":"full");}catch{Notice("本次偏好未能保存。");}
 }
 double designHeight,centerWidth;

 static BitmapSource ArtImage(string name){
  using(var stream=typeof(Blackboard).Assembly.GetManifestResourceStream(name)){
   var image=new BitmapImage();image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;image.StreamSource=stream;image.EndInit();image.Freeze();
   return image;
  }
 }
 void Reframe(bool animated){
  if(designHeight<=0||sky==null)return;
  bool open=Q<Grid>("criteriaBox").Visibility==Visibility.Visible,attached=files.Count>0;
  double h=designHeight;
  var banner=Q<Grid>("hero");
  double full=Math.Min(h*.345,Math.Min(480,centerWidth*.44));
  double target=Math.Max(105,full-(open?62:0)-(attached?27:0));
  double before=banner.Height;
  if(Math.Abs(before-target)>.5){banner.Height=target;if(Animate&&animated)banner.BeginAnimation(FrameworkElement.HeightProperty,Glide(before,target,220,0));}
  double lines=Math.Min(280,Math.Max(98,h*.171));
  editor.MaxHeight=Math.Max(lines,compact?190:340);
  editor.MinHeight=Math.Max(56,lines-(open?46:0)-(attached?18:0));
 }
 bool flowOpen;
 void SetFlow(bool open){
  flowOpen=open;
  var panel=Q<Border>("flowPanel");panel.Visibility=Show(open);
  Q<TextBlock>("flowArrow").Text=open?"\uE76B":"\uE76C";
  Fit(w.ActualWidth>0?w.ActualWidth:w.Width,w.ActualHeight>0?w.ActualHeight:w.Height);
  if(open)Enter(panel,18,0,0,225);else editor.Focus();Sync();
 }
 void Fit(double width,double height){
  compact=width<1120||height<765;
  int left=width<1020?187:width<1150?195:width<1400?218:235;
  int right=!flowOpen?0:width<985?247:width<1120?267:width<1220?293:width<1500?313:346;
  double center=width-left-right;
  var frame=Q<Grid>("frame");frame.ColumnDefinitions[0].Width=new GridLength(left);
  Q<Grid>("pageHost").ColumnDefinitions[1].Width=new GridLength(right);
  Q<Grid>("rail").Margin=new Thickness(compact?10:15,0,compact?10:15,compact?11:15);
  Q<Grid>("rail").RowDefinitions[0].Height=new GridLength(compact?66:78);
  designHeight=height;centerWidth=center;
  int margin=compact?19:width<1250?34:46;
  Q<StackPanel>("writing").Margin=new Thickness(margin,compact?4:10,margin,20);
  Q<Border>("seg").Width=center<550?190:compact?216:250;
  Q<Grid>("reader").ColumnDefinitions[1].Width=new GridLength(compact?195:266);
  Q<Grid>("readMain").Margin=new Thickness(compact?15:29,compact?15:25,compact?15:29,compact?15:22);
  int gutter=compact?15:23;
  Q<StackPanel>("choose").Margin=new Thickness(gutter,compact?14:25,gutter,compact?10:22);
  Q<TextBlock>("tipLine").Visibility=Show(height>=756);
  foreach(string name in new[]{"expert","repair","confirmPlan"})Q<CheckBox>(name).Margin=new Thickness(0,compact?5:8,0,compact?5:8);
  Q<StackPanel>("route").Margin=new Thickness(-6,compact?1:8,-6,compact?8:15);
  Q<Border>("compose").Padding=compact?new Thickness(13,14,13,12):new Thickness(18,20,18,16);
  Reframe(false);
  Q<Button>("start").Padding=compact?new Thickness(13,10,13,10):new Thickness(18,11,18,11);
 }
 void ExpandCriteria(bool open){
  var box=Q<Grid>("criteriaBox");
  if(open){
   box.Visibility=Visibility.Visible;criteria.Focus();Enter(box,0,-6);criteria.BringIntoView();
  }else {box.Visibility=Visibility.Collapsed;editor.Focus();}
  Reframe(true);
 }
 void SetupVisual(){
  Click("checkHelp",()=>Inspect("本机检查",CheckHelp));
  Q<CheckBox>("adaptive").Checked+=(s,e)=>{if(!changing){Cards();Options();}};Q<CheckBox>("adaptive").Unchecked+=(s,e)=>{if(!changing){Cards();Options();}};
  Q<CheckBox>("modules").Checked+=(s,e)=>Options();Q<CheckBox>("modules").Unchecked+=(s,e)=>Options();
  Q<CheckBox>("fastText").Checked+=(s,e)=>Options();Q<CheckBox>("fastText").Unchecked+=(s,e)=>Options();
  Q<Slider>("cap").ValueChanged+=(s,e)=>Options();
  MountSky();Click("showFlow",()=>SetFlow(!flowOpen));Click("hideFlow",()=>SetFlow(false));
  if(!testing)try{reduceMotion=File.ReadAllText(IOPath.Combine(local,"motion.txt"))=="reduce";}catch{}
  MotionButton();Click("motion",ToggleMotion);Click("manage",()=>Manage(w));
  Click("searchOpen",()=>Search(true));Click("searchClose",()=>Search(false));
  Click("resetTeam",ClearScheme);Click("storeTeam",SaveScheme);
  Q<TextBox>("search").TextChanged+=(s,e)=>History();
  editor.GotKeyboardFocus+=(s,e)=>Q<Border>("compose").BorderBrush=B("#525569");
  editor.LostKeyboardFocus+=(s,e)=>Q<Border>("compose").BorderBrush=B("#353745");
  Click("foldCriteria",()=>ExpandCriteria(false));
  Q<CheckBox>("confirmPlan").Click+=(s,e)=>Options();
  foreach(string id in new[]{"expert","repair","confirmPlan"}){
   var toggle=Q<CheckBox>(id);
   toggle.Click+=(s,e)=>{
    if(!Animate||toggle.Template==null)return;
    var knob=toggle.Template.FindName("dot",toggle) as Ellipse;if(knob==null)return;
    var move=new TranslateTransform();knob.RenderTransform=move;
    move.BeginAnimation(TranslateTransform.XProperty,Glide(toggle.IsChecked==true?-13:13,0,155,0));
   };
  }
  Fit(w.Width,w.Height);
  w.Loaded+=(s,e)=>{Enter(Q<Grid>("home"),0,10,0,310);PlaySky();};
  w.SizeChanged+=(s,e)=>{
   bool before=compact;Fit(w.ActualWidth,w.ActualHeight);
   if(before!=compact){Cards();if(reading)Display();else Options();}
  };
 }
 void Search(bool open){
  var box=Q<Border>("searchBar");var field=Q<TextBox>("search");box.Visibility=Show(open);
  if(open){Enter(box);field.Focus();field.SelectAll();}else {field.Clear();if(!reading)editor.Focus();}
 }
 void Cards(){
  Theme();
  foreach(var recipe in recipes){
   bool active=recipe.Id==mode;var btn=Q<Button>(recipe.Id);
   btn.Background=B(active?tint[SkyId(mode)]:"Transparent");btn.BorderThickness=new Thickness(1);
   btn.BorderBrush=B(active?edge[SkyId(mode)]:"Transparent");btn.Padding=new Thickness(0,compact?5:7,0,compact?5:7);
   btn.Content=Label(recipe.Level,14,active?accent[SkyId(mode)]:muted,active);
   btn.ToolTip=recipe.Example;
   System.Windows.Automation.AutomationProperties.SetName(btn,recipe.Level+" · "+(active&&AdaptiveOn?"按需协作":recipe.Title)+(active?"，已选中":""));
  }
  Q<TextBlock>("flowName").Text=FlowFor(mode).Title;
 }
 static Border AgentBadge(string key,int size){
  string c=key=="codex"?"#73D8BE":key=="dsh"?"#91B7FF":key=="claude"?"#F8AE88":"#BDA1F5";
  string bg=key=="codex"?"#1C3435":key=="dsh"?"#202D50":key=="claude"?"#402C2A":"#342D49";
  var canvas=new Canvas{Width=24,Height=24};
  Action<string,string> shape=(d,color)=>canvas.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse(d),Fill=B(color)});
  if(key=="codex"){
   shape("M9 3 L2 11 Q1 12 2 13 L9 21 L11 19 L5 12 L11 5Z M15 3 L22 11 Q23 12 22 13 L15 21 L13 19 L19 12 L13 5Z",c);
   shape("M14 7 L10 17 H8 L12 7 Z",c);
  }else if(key=="dsh"){
   shape("M1 9 C6 10 7 16 11 13 Q16 9 19 11 Q18 7 22 5 Q23 10 20 13 C16 23 5 22 1 9Z",c);
   shape("M2 6 Q7 5 11 10 L9 12 Q6 8 2 6 Z M19 12 Q20 8 24 9 Q24 13 19 12Z",c);
   shape("M6 13 Q9 16 13 14 Q8 18 6 13Z",bg);
  }else if(key=="claude"){
   for(int i=0;i<12;i++)canvas.Children.Add(new System.Windows.Shapes.Path{
    Data=Geometry.Parse("M10.7 13 L11.2 1 Q12 0 13.35 1.1 L13.15 13 Z"),Fill=B(c),RenderTransform=new RotateTransform(i*30+7,12,12)});
  }else shape("M12 1 L15 9 L23 12 L15 15 L12 23 L9 15 L1 12 L9 9 Z",c);
  var vb=new Viewbox{Child=canvas,Width=size*.64,Height=size*.64,VerticalAlignment=VerticalAlignment.Center};
  return Badge(vb,bg,size,size>27?9:7);
 }
 void Assign(string seat,string key){
  if(busy||reading)return;
  string id=mode+"/"+seat;
  if(key==DefaultKey(seat))assigned.Remove(id);else assigned[id]=key;
  Options();Enter(Q<StackPanel>("route"),0,4);
 }
 void ChooseActor(Button anchor,Phase phase){
  if(reading||busy)return;
  var popup=new Popup{PlacementTarget=anchor,Placement=PlacementMode.Bottom,StaysOpen=false,AllowsTransparency=true,
   PopupAnimation=Animate?PopupAnimation.Fade:PopupAnimation.None};
  var stack=new StackPanel{Width=287};
  var header=Label(SeatName(phase.Seat),15,ink,true);header.Margin=new Thickness(8,4,8,6);stack.Children.Add(header);
  var expl=Label(phase.Hint,13,muted);expl.TextWrapping=TextWrapping.Wrap;expl.Margin=new Thickness(8,0,8,9);stack.Children.Add(expl);
  var list=new StackPanel();var current=ActorKey(mode,phase.Seat);
  foreach(var id in ids.Concat(extensions.Select(a=>a.Key))){
   string key=id;var a=Resolve(mode,phase.Seat,key);var line=new DockPanel();
   var badge=AgentBadge(key,26);badge.Margin=new Thickness(0,0,9,0);line.Children.Add(badge);
   if(key==current){var check=Icon("\uE73E",13,blue);DockPanel.SetDock(check,Dock.Right);line.Children.Add(check);}
   var sub=new StackPanel();sub.Children.Add(Label(a.Label,14,ink,true));
   string note=a.TextOnly?"仅文字 · "+a.Model:(!String.IsNullOrEmpty(a.Model)?ShortId(a.Model):"跟随 Orca");
   if(a.Effort!="")note+=" · "+LevelName(a.Effort);
   sub.Children.Add(Label(note,12,muted));line.Children.Add(sub);
   var item=PlainButton(line);item.Padding=new Thickness(9,6,9,6);item.Background=B(key==current?"#343049":"Transparent");
   item.IsEnabled=!a.TextOnly||TextEligible(phase.Seat)&&files.Count==0;
   System.Windows.Automation.AutomationProperties.SetAutomationId(item,"choose-"+key);
   item.ToolTip=item.IsEnabled?note:"仅文本模型不能访问附件或承担需要工作区的步骤";
   item.Click+=(s,e)=>{popup.IsOpen=false;Assign(phase.Seat,key);};
   list.Children.Add(item);
  }
  stack.Children.Add(new ScrollViewer{Content=list,MaxHeight=244,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
  var add=PlainButton(Label("＋  接入更多模型",13,blue,true));add.Padding=new Thickness(8,9,8,5);
  add.Click+=(s,e)=>{popup.IsOpen=false;Manage(w);};stack.Children.Add(add);
  var shell=Block(stack,"#1D1E2B","#434556",14,new Thickness(9));shell.Effect=Shadow(19,4,.14);shell.Margin=new Thickness(12,6,12,14);
  popup.Child=shell;popup.IsOpen=true;
  shell.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape){e.Handled=true;popup.IsOpen=false;anchor.Focus();}};
  if(list.Children.Count>0)((Button)list.Children[0]).Focus();
 }
 Button PlainButton(UIElement child){return new Button{Content=child,Style=(Style)w.FindResource(typeof(Button)),Padding=new Thickness(0),HorizontalContentAlignment=HorizontalAlignment.Stretch};}
 static System.Windows.Media.Effects.DropShadowEffect Shadow(double blur,double y,double opacity){
  return new System.Windows.Media.Effects.DropShadowEffect{BlurRadius=blur,ShadowDepth=y,Direction=270,Opacity=opacity,Color=Color.FromRgb(1,2,10)};
 }
 void Route(StackPanel host,string kind,Record r,bool animate=false){
  host.Children.Clear();
  if(kind==Legacy){host.Children.Add(Label("旧版任务 · 详情见执行记录",13,muted));return;}
  if(r==null?AdaptiveOn:r.Adaptive){AdaptiveRoute(host,kind,r,animate);return;}
  var recipe=FlowFor(kind);var phases=recipe.Phases.ToList();
  if(kind==Quick&&r==null){QuickChoice(host,phases[0],animate);return;}
  if(kind==Standard&&(r==null?Q<CheckBox>("expert").IsChecked==true:r.Events.Any(e=>e.Seat==Judge||e.Name=="争议判断")))
   phases.Insert(2,new Phase("按需裁决",Judge,"仅在材料有明确争议时判断这项分歧。"));
  int n=0;
  foreach(var p in phases){
   var phase=p;var seat=phase.Seat;var actor=r==null?Resolve(kind,seat,ActorKey(kind,seat)):Who(r,seat);
   int idx=Array.IndexOf(recipe.Phases,p);
   var entry=r==null?null:r.Events.LastOrDefault(e=>idx<0?e.Seat==Judge:e.Step==idx&&(kind!=Standard||e.Seat!=Judge&&e.Name!="争议判断"));
   bool current=r!=null&&entry!=null&&entry==r.Events.LastOrDefault()&&r.State!="已完成"&&r.State!=Replied&&r.State!="等待确认";
   bool done=entry!=null&&entry.Raw!=null&&!current;
   bool pending=r!=null&&entry==null&&r.State!="执行中"&&r.State!="等待确认";
   var wrap=new Grid{Height=compact?(phases.Count>5?37:42):55};
   var row=new DockPanel{Margin=new Thickness(6,0,6,0)};
   var rail=new Grid{Width=28,Margin=new Thickness(0,0,compact?10:13,0)};
   var connector=new Border{Width=1,Background=B(done?"#427B72":"#363848"),Margin=new Thickness(0,n==0?wrap.Height/2:0,0,n==phases.Count-1?wrap.Height/2:0)};
   rail.Children.Add(connector);
   var badge=Badge(done?Icon("\uE73E",12,green):Label((n+1).ToString("00"),12,current?ink:accent[SkyId(kind)],true),done?"#213F3B":current?"#745CCD":tint[SkyId(kind)],27,14);
   badge.VerticalAlignment=VerticalAlignment.Center;rail.Children.Add(badge);row.Children.Add(rail);
   var end=Icon(r==null?"\uE70D":"\uE76C",10,muted);end.Margin=new Thickness(7,0,0,0);DockPanel.SetDock(end,Dock.Right);row.Children.Add(end);
   if(r!=null){
    var texts=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
    texts.Children.Add(Label(phase.Name,13,pending?muted:ink,true));
    texts.Children.Add(Label(pending?"未调用":actor.Label,12,muted));row.Children.Add(texts);
   }else{
    var text=Label(phase.Name,compact?13:14,ink,true);row.Children.Add(text);
    var person=new DockPanel{HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Center};
    var icon=AgentBadge(actor.Key,compact?19:22);icon.Margin=new Thickness(0,0,compact?4:6,0);person.Children.Add(icon);
    var name=Label(actor.Label,compact?12:13,"#B7BACD");name.MaxWidth=compact?61:78;person.Children.Add(name);row.Children.Add(person);
   }
   wrap.Children.Add(row);
   var step=PlainButton(wrap);step.Background=B(current?"#27243C":"Transparent");
   step.ToolTip=phase.Hint+"\n"+actor.Label+(String.IsNullOrEmpty(actor.Model)?"":" · "+ShortId(actor.Model))+(String.IsNullOrEmpty(actor.Effort)?"":" · "+LevelName(actor.Effort));
   System.Windows.Automation.AutomationProperties.SetName(step,phase.Name+" · "+actor.Label);
   System.Windows.Automation.AutomationProperties.SetAutomationId(step,(r==null?"assign-":"inspect-")+seat+"-"+idx);
   step.Click+=(s,e)=>{
    if(r==null)ChooseActor(step,phase);
    else if(entry!=null&&entry.Raw!=null)Inspect(entry.Name+" · "+ShortName(entry),entry.Detail??entry.Raw);
    else Inspect(phase.Name,phase.Hint);
   };
   host.Children.Add(step);if(animate)Enter(step,9,0,n*31,190);n++;
  }
 }
 void QuickChoice(StackPanel host,Phase phase,bool animate){
  string selected=ActorKey(Quick,DirectSeat);
  int j=0;
  foreach(string id in new[]{"dsh","codex","claude","more"}){
   string key=id;bool other=key=="more",active=other?Builtin(selected)<0:selected==key;
   string name=other?(active?Resolve(Quick,DirectSeat,selected).Label:"更多模型"):names[Builtin(key)];
   var row=new DockPanel{Height=compact?45:54,Margin=new Thickness(11,0,11,0)};
   var avatar=AgentBadge(key,28);avatar.Margin=new Thickness(0,0,12,0);row.Children.Add(avatar);
   if(active||other){var icon=Icon(active?"\uE73E":"\uE710",13,accent[0]);DockPanel.SetDock(icon,Dock.Right);row.Children.Add(icon);}
   row.Children.Add(Label(name,14,active?accent[0]:ink,true));
   var btn=PlainButton(row);btn.Background=B(active?tint[0]:"Transparent");btn.Margin=new Thickness(0,0,0,4);
   System.Windows.Automation.AutomationProperties.SetName(btn,name+(active?"，已选中":""));
   System.Windows.Automation.AutomationProperties.SetAutomationId(btn,"direct-"+key);
   btn.Click+=(s,e)=>{if(other){if(extensions.Count==0)Manage(w);else ChooseActor(btn,phase);}else Assign(DirectSeat,key);};
   host.Children.Add(btn);if(animate)Enter(btn,10,0,j++*25);
  }
 }
 void Lanes(){
  var box=Q<StackPanel>("lanes");box.Children.Clear();
  string kind=reading?Kind(run):mode;
  var actors=reading?(run.Team??new Binding[0]):SnapshotFor(mode,Q<CheckBox>("expert").IsChecked==true);
  var keys=actors.Select(x=>x.Key).Distinct().ToList();
  Q<Border>("laneHead").Visibility=box.Visibility=Show(reading);
  if(!reading){
   var cast=Q<StackPanel>("cast");cast.Children.Clear();
   foreach(var key in keys.Take(4)){
    var icon=AgentBadge(key,22);icon.Margin=new Thickness(3,0,0,0);cast.Children.Add(icon);
   }
   var label=String.Join("、",actors.Select(a=>a.Label).Distinct());
   Q<Button>("showFlow").ToolTip=label+" · 查看步骤、更换模型和调整开关";
   System.Windows.Automation.AutomationProperties.SetName(Q<Button>("showFlow"),"模型分工 · "+label);
   return;
  }
  if(!String.IsNullOrEmpty(run.Batch)&&!run.Events.Any(e=>e.Dispatched)){
   Q<Border>("laneHead").Visibility=box.Visibility=Visibility.Collapsed;
   return;
  }
  if(keys.Count==0)keys.AddRange(ids);
  if(keys.Count<=3)foreach(string id in ids)if(!keys.Contains(id)&&keys.Count<3)keys.Add(id);
  keys=keys.OrderBy(x=>Builtin(x)<0?3:Builtin(x)).ToList();
  foreach(string id in keys){
   string key=id;int i=Builtin(key);var mine=actors.Where(a=>a.Key==key).ToArray();
   string name=mine.Length>0?mine[0].Label:names[i];
   var row=new DockPanel();var badge=AgentBadge(key,compact?26:29);badge.Margin=new Thickness(0,0,9,0);row.Children.Add(badge);
   string status=mine.Length==0?"未参与":mine.Length>1?"多阶段":mine[0].Seat==Research?(kind==Complex?"找反例":"整理"):mine[0].Seat==Judge?(kind==Standard?"按需裁决":"裁决"):mine[0].Seat==OwnerSeat?"执行":mine[0].Seat==Review?"审查":"交付";
   if(mine.Length>1&&mine.Any(x=>x.Seat==OwnerSeat)&&mine.Any(x=>x.Seat==Review))status=compact?"执行审查":"执行 / 审查";
   bool active=false;
   if(reading){
    var last=run.Events.LastOrDefault();
    active=busy&&run.State=="执行中"&&last!=null&&last.AgentKey==key;
    int count=run.Events.Count(e=>(e.AgentKey!=null?e.AgentKey==key:e.Model==i)&&e.Raw!=null);
    status=active?"执行中":count>0?count+" 次回复":busy?"待命":"未调用";
   }
   var role=Label(status,12,active?green:muted);DockPanel.SetDock(role,Dock.Right);role.Margin=new Thickness(4,0,0,0);row.Children.Add(role);
   row.Children.Add(Label(name,compact?13:14,mine.Length==0&&!reading?muted:ink,true));
   var open=PlainButton(row);open.Padding=new Thickness(8,compact?4:5,8,compact?4:5);
   open.ToolTip=name+(mine.Length>0?" · "+String.Join("、",mine.Select(x=>SeatName(x.Seat)))+
     (String.IsNullOrEmpty(mine[0].Model)?"":"\n"+ShortId(mine[0].Model))+" · "+LevelName(mine[0].Effort??""):"");
   open.Click+=(s,e)=>{if(busy)return;if(i>=0)OpenSettings(i);else Manage(w);};
   open.Focusable=open.IsHitTestVisible=!busy;box.Children.Add(open);
  }
 }
 string priorRoute="";
 bool changing;
 void Modes(string kind,Scheme options=null){
  bool next=mode!=kind;int before=Array.FindIndex(recipes,r=>r.Id==mode);
  mode=kind;changing=true;
  Q<CheckBox>("modules").IsChecked=options==null||!options.NoModules;
  Q<CheckBox>("fastText").IsChecked=options==null||!options.NoDirect;
  Q<CheckBox>("adaptive").IsChecked=options==null?!fixedTests:!options.Fixed;
  var cap=Q<Slider>("cap");cap.Minimum=kind==Complex?2:1;
  cap.Value=options!=null&&options.Cap>0?options.Cap:kind==Complex?4:3;
  Q<CheckBox>("expert").IsChecked=kind==Standard&&options!=null&&options.Expert;
  Q<CheckBox>("repair").IsChecked=kind!=Quick&&options!=null&&options.Repair;
  Q<CheckBox>("confirmPlan").IsChecked=kind!=Quick&&options!=null&&options.Confirm;
  changing=false;
  Cards();Options();
  if(next){
   int after=Array.FindIndex(recipes,r=>r.Id==mode);Travel(before,after);
   Enter(Q<TextBlock>("intro"),0,4);Enter(Q<Button>(mode),0,3);
  }
 }
 void Options(){
  if(changing)return;
  var recipe=FlowFor(mode);
  bool expert=mode==Standard&&Q<CheckBox>("expert").IsChecked==true;
  bool repair=mode!=Quick&&Q<CheckBox>("repair").IsChecked==true;
  Q<CheckBox>("expert").Visibility=Show(mode==Standard);
  Q<CheckBox>("repair").Visibility=Show(mode!=Quick);
  Q<CheckBox>("confirmPlan").Visibility=Show(mode!=Quick);
  Q<TextBlock>("quickNote").Visibility=Show(mode==Quick);
  if(mode==Quick){
   var a=Resolve(mode,DirectSeat,ActorKey(mode,DirectSeat));
   Q<TextBlock>("quickNote").Text=Cut(a.Label,16)+"  /  "+(String.IsNullOrEmpty(a.Model)?"跟随 Orca":Cut(ShortId(a.Model),24))+"  /  思考"+LevelName(a.Effort);
  }
  Q<TextBlock>("judgeNote").Visibility=Show(mode==Complex);
  var judge=Resolve(mode,Judge,ActorKey(mode,Judge));string chosen=Cut(judge.Label,compact?8:12);
  Q<TextBlock>("judgeNote").Text="含 "+chosen+" 裁决";
  Q<CheckBox>("expert").Content="争议时请 "+chosen+" 裁决";
  Q<TextBlock>("intro").Text=mode==Quick?"一个模型，一次交付。":mode==Standard?"逐项审查，通过后定稿。":"先比较方案，再实施和验证。";
  int low=recipe.Phases.Length,high=recipe.Max(expert,repair);
  Q<TextBlock>("budget").Text="预计 "+low+(high==low?"":" – "+high)+" 次模型调用";
  var basic=recipe.Phases.Select(x=>ActorKey(mode,x.Seat)).ToArray();
  var extra=new List<string>();
  if(expert)extra.Add(ActorKey(mode,Judge));
  if(repair){extra.Add(ActorKey(mode,OwnerSeat));extra.Add(ActorKey(mode,Review));}
  var lines=basic.Concat(extra).Distinct().Select(key=>{
   int regular=basic.Count(x=>x==key),max=regular+extra.Count(x=>x==key);
   return Resolve(mode,"",key).Label+"   "+regular+(regular==max?"":" – "+max)+" 次";
  });
  Q<TextBlock>("budget").ToolTip=String.Join("\n",lines)+"\n按正常交付估算，提前暂停会减少调用。";
  AdaptiveOptions();
  bool custom=mode==Quick&&Q<CheckBox>("fastText").IsChecked!=true||mode!=Quick&&(!AdaptiveOn||Q<CheckBox>("modules").IsChecked!=true||Q<CheckBox>("fastText").IsChecked!=true||RequestCap!=(mode==Complex?4:3))||recipe.Roles(expert).Any(seat=>ActorKey(mode,seat)!=DefaultKey(seat));
  Scheme saved;savedSchemes.TryGetValue(mode,out saved);
  bool same=SamePlan(saved,CurrentScheme());
  Q<Button>("resetTeam").Visibility=Show(custom||saved!=null||expert||repair||Q<CheckBox>("confirmPlan").IsChecked==true);
  Q<Button>("storeTeam").Visibility=Show(!same&&(custom||expert||repair||Q<CheckBox>("confirmPlan").IsChecked==true||saved!=null));
  Q<TextBlock>("tipLine").Text=same?"已记住当前分工和开关":mode==Quick?"切换执行模型不会额外调用":"点击步骤，更换该环节的模型";
  string signature=mode+expert+String.Join(",",recipe.Roles(expert).Select(x=>ActorKey(mode,x)));
  Route(Q<StackPanel>("route"),mode,null,signature!=priorRoute);priorRoute=signature;
  Lanes();Sync();
 }
}
