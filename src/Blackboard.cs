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

partial class Blackboard {
 Window w; TextBox editor,criteria;
 Workspace scope; Workspace[] scopes=new Workspace[0];
 List<Record> records=new List<Record>();
 List<string> files=new List<string>();
 bool busy,loading,reading,testing;
 string mode=Standard;
 string preferred="",saveError="";
 static readonly string local=IOPath.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"FolioCommunity");
 static readonly string vault=IOPath.Combine(local,"history.bin");
 static object Resource(string name){using(var s=typeof(Blackboard).Assembly.GetManifestResourceStream(name))return XamlReader.Load(s);}
 static byte[] Protect(string raw){return ProtectedData.Protect(Encoding.UTF8.GetBytes(raw),null,DataProtectionScope.CurrentUser);}
 static string Unprotect(byte[] bytes){return Encoding.UTF8.GetString(ProtectedData.Unprotect(bytes,null,DataProtectionScope.CurrentUser));}
 void Restore(){
  Directory.CreateDirectory(local);
  try{if(File.Exists(vault)){var data=File.ReadAllBytes(vault);records=Json().Deserialize<List<Record>>(Unprotect(data));vaultStamp=Digest(data);}
   foreach(var r in records)RestoreReply(r);
   foreach(var r in records)if(r.State=="执行中"||r.State=="等待确认"){r.State="已中断";r.Error="上次退出时任务未完成，请核对执行记录和本机产物。";}
  }catch{saveError="无法打开旧历史，已暂停写入。";records=new List<Record>();}
  try{preferred=File.ReadAllText(IOPath.Combine(local,"workspace.txt"));}catch{}
 }
 string vaultStamp;
 void Save(){
  if(testing||saveError!="")return;
  try{
   if((File.Exists(vault)?Digest(File.ReadAllBytes(vault)):null)!=vaultStamp){
    saveError="其他窗口刚更新了历史。为避免覆盖，此窗口暂停保存，请导出当前记录。";return;
   }
   byte[] data=Protect(Json().Serialize(records));WriteAtomic(vault,data);vaultStamp=Digest(data);
  }catch{saveError="本次记录未保存，请导出。";}
 }
 string DraftGoal(){
  string goal=editor.Text.TrimStart();
  return AdaptiveOn&&mode==Standard&&goal.Contains("\n")?goal.TrimEnd('\n','\r'):goal.TrimEnd();
 }
 void Sync(){
  bool idle=!loading&&!busy;
  Q<TextBlock>("folder").Text=scope==null?"选择工作区":scope.Name;Q<Button>("workspace").ToolTip=scope==null?"选择工作区":scope.Folder;
  Q<TextBlock>("placeholder").Visibility=Show(editor.Text.Length==0);
  Q<TextBlock>("criteriaHint").Visibility=Show(criteria.Text.Length==0);
  Q<TextBlock>("criteriaTitle").Text=String.IsNullOrWhiteSpace(criteria.Text)?"验收要求":"已填要求";
  Q<TextBlock>("charCount").Text=(editor.Text.Length+criteria.Text.Length)+" 字"+(files.Count==0?"":"   ·   "+files.Count+" 个附件");
  Q<TextBlock>("charCount").Visibility=Show(editor.Text.Length+criteria.Text.Length+files.Count>0);
  bool apiOnly=IsExternalOnly();
  Q<StackPanel>("examples").Visibility=Show(!reading&&editor.Text.Length==0&&criteria.Text.Length==0&&files.Count==0&&mode==Standard&&AdaptiveOn&&!flowOpen);

  var job=AdaptiveOn&&!reading?FastJob(new Record{Mode=mode,Adaptive=true,Goal=DraftGoal(),Files=files.ToArray(),Criteria=criteria.Text}):null;
  var fast=(AdaptiveOn||mode==Quick)&&!reading&&FastText(new Record{Mode=mode,Goal=DraftGoal(),Criteria=criteria.Text,Files=files.ToArray(),Adaptive=true,NoDirect=Q<CheckBox>("fastText").IsChecked!=true,Team=SnapshotFor(mode,false)},job);
  BatchNotice(job,fast);
  if(!reading&&job==null&&AdaptiveOn&&!String.IsNullOrWhiteSpace(editor.Text)&&editor.Text.Length<=4800){
   var draft=Draft();var plan=PlanFor(draft);var paper=PaperFor(draft);
   if(paper!=null){
    var line=Q<TextBlock>("budget");if(line.Tag==null)line.Tag=line.Text;
    line.Text=paper.Label+(RequestCap<2?" · 至少需 2 次":" · 逐页复核 · 最多 "+RequestCap+" 次");line.ToolTip=paper.Info;
   }else if(plan!=null){
    var line=Q<TextBlock>("budget");if(line.Tag==null)line.Tag=line.Text;
    line.Text=(plan.Kind=="calc"?"接口 + 并行制作":plan.Fast?"DeepSeek 绘制 · Codex 看图":RequestCap<plan.Parts.Count+1?"成品图复核至少需 "+(plan.Parts.Count+1)+" 次":plan.Species!=null?"本机绘制 · Codex 看图":plan.Kit?"主绘交接 · Codex 看图":"分层制作 + Codex 看图")+" · 最多 "+RequestCap+" 次";
    line.ToolTip=plan.Description(draft);
   }
  }
  if(!reading&&AdaptiveOn&&job==null&&editor.Text.Length>0&&editor.Text.Length<=20000)DispatchPreview(Draft());
  bool command=!reading&&LocalCommand(new Record{Goal=DraftGoal()});
  if(command){
   var line=Q<TextBlock>("budget");if(line.Tag==null)line.Tag=line.Text;
   line.Text="仅本机 · 0 次模型调用";line.ToolTip="中等档按需调度，每行一条 @构建 或 @测试。点击本机检查查看示例。";
  }
  bool offline=job!=null&&!job.Planned||command&&scope!=null;
  bool blocked=job==null&&!command&&files.Count>0&&SnapshotFor(mode,Q<CheckBox>("expert").IsChecked==true).Any(x=>x.TextOnly||ConnectionFor(x)!=null);
  Q<Button>("start").IsEnabled=idle&&(settingsError==""||offline)&&!blocked&&(scope!=null||apiOnly||offline)&&!String.IsNullOrWhiteSpace(editor.Text);
  string help=job!=null?job.Describe():blocked?"仅文本模型无法访问附件。表格可用本机工具，其他文件请切至 Orca 代理。":settingsError!=""?settingsError:loading?"正在读取工作区":scope==null&&!apiOnly?"请选择 Orca 工作区":"Ctrl + Enter";
  Q<Button>("start").ToolTip=help;ToolTipService.SetShowOnDisabled(Q<Button>("start"),true);
  if(!reading){
   var note=Q<TextBlock>("footnote");
   if(blocked&&note.Text!=help)Notice(help);
   else if(!blocked&&(note.Text.StartsWith("仅文本模型无法访问附件")||note.Text.Contains("只接收文字。")||apiOnly&&note.Text.Contains("工作区")))Notice(saveError);
  }
  Q<Button>("manage").IsEnabled=!busy;Q<Button>("metrics").IsEnabled=!busy;
  Q<Button>("searchOpen").IsEnabled=!busy;
  Q<Button>("workspace").IsEnabled=Q<Button>("refresh").IsEnabled=idle&&!reading;
  Q<Button>("reset").IsEnabled=Q<Button>("settings").IsEnabled=!busy;
  Q<Button>("review").IsEnabled=editor.Text.Length+criteria.Text.Length+files.Count>0;
  w.AllowDrop=!busy&&!reading;
 }
 bool IsExternalOnly(){return mode==Quick&&extensions.Any(x=>x.Key==ActorKey(Quick,DirectSeat)&&x.Http);}
 void Notice(string s){if(settingsError!="")s=settingsError;else if(s=="")s=engineWarning+schemeWarning;var t=Q<TextBlock>("footnote");t.Text=s;t.ToolTip=s;t.Visibility=Show(s!="");}
 void Connection(){
  bool online=!LocalSpace(scope);
  Q<TextBlock>("connection").Text=loading?"正在连接":online?"已连接 Orca":profiles.Any(p=>p.Endpoint!="")?"API 已配置":"离线可用";
  Q<Ellipse>("statusDot").Fill=B(loading?"#DC9342":"#37C69E");
  Sync();
 }
 async Task Load(){
  if(busy||loading)return;
  loading=true;Connection();
  try{
   scopes=(await Task.Run(()=>GetWorkspaces())).Concat(new[]{DesktopSpace()}).ToArray();
   scope=scopes.FirstOrDefault(x=>x.Id==preferred)??scopes.Last();Notice(saveError);
  }catch{scopes=new[]{DesktopSpace()};scope=scopes[0];Notice("未连接 Orca。仍可处理本机任务，或在模型设置中接入 API。");}
  finally{loading=false;Connection();}
 }
 void Pick(){
  if(scopes.Length==0)return;
  var anchor=Q<Button>("workspace");
  var popup=new Popup{PlacementTarget=anchor,Placement=PlacementMode.Bottom,StaysOpen=false,AllowsTransparency=true,
   PopupAnimation=Animate?PopupAnimation.Fade:PopupAnimation.None};
  var panel=new StackPanel{Width=388};
  var heading=Label("选择工作区",14,ink,true);heading.Margin=new Thickness(9,5,5,10);panel.Children.Add(heading);
  var list=new StackPanel();
  var browse=PlainButton(Label("＋   打开本机文件夹",14,blue,true));browse.Padding=new Thickness(10);
  browse.Click+=(s,e)=>{popup.IsOpen=false;PickLocal();};list.Children.Add(browse);
  foreach(var ws in scopes){
   var q=ws;var line=new DockPanel();
   var glyph=Icon(q==scope?"\uE73E":"\uE8B7",15,q==scope?blue:muted);glyph.Margin=new Thickness(0,0,12,0);line.Children.Add(glyph);
   var sub=new StackPanel();sub.Children.Add(Label(q.Name,14,ink,true));
   var folder=Label(q.Folder,12,muted);folder.Margin=new Thickness(0,4,0,0);sub.Children.Add(folder);line.Children.Add(sub);
   var item=PlainButton(line);item.ToolTip=q.Folder;item.Padding=new Thickness(10,9,10,9);item.Background=B(q==scope?"#312E46":"Transparent");
   item.Click+=(s,e)=>{if(busy||loading)return;popup.IsOpen=false;scope=q;preferred=q.Id;
    if(!testing)try{File.WriteAllText(IOPath.Combine(local,"workspace.txt"),preferred);}catch{}
    Notice(saveError);Connection();};list.Children.Add(item);
  }
  panel.Children.Add(new ScrollViewer{Content=list,MaxHeight=320,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
  var card=Block(panel,"#1A1B27",grey,14,new Thickness(8));card.Margin=new Thickness(12,6,12,14);card.Effect=Shadow(18,4,.14);
  popup.Child=card;popup.IsOpen=true;
  card.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape){e.Handled=true;popup.IsOpen=false;anchor.Focus();}};
  if(list.Children.Count>0)((Button)list.Children[0]).Focus();
 }
 void Attach(IEnumerable<string> paths){
  if(busy||paths==null)return;
  if(reading){if(CanFollowAttach())AddReplyFiles(paths);return;}
  int added=0,invalid=0;
  foreach(string path in paths){
   try{
    string f=IOPath.GetFullPath(path);
    if(!File.Exists(f)&&!Directory.Exists(f)){invalid++;continue;}
    if(!files.Contains(f,StringComparer.OrdinalIgnoreCase)){files.Add(f);added++;}
   }catch{invalid++;}
  }
  Notice(invalid>0?"部分路径不可访问，请先将文件保存到本机。":added==0?"附件已在列表中。":scope==null?"请在左上角选择工作区。":"");
  DrawFiles();Sync();
 }
 void ReleaseClip(string path){
  if(testing||saveError!=""||files.Contains(path)||replyFiles.Values.Any(group=>group.Contains(path))||records.Any(x=>x.Files.Contains(path)))return;
  if(IOPath.GetDirectoryName(path)!=IOPath.Combine(local,"clips")||!Regex.IsMatch(IOPath.GetFileName(path),@"^截图-[0-9a-f]{32}\.png$"))return;
  try{File.Delete(path);}catch{}
 }
 void Paste(BitmapSource bitmap){
  string dir=IOPath.Combine(local,"clips");Directory.CreateDirectory(dir);
  string file=IOPath.Combine(dir,"截图-"+Guid.NewGuid().ToString("N")+".png");
  var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bitmap));
  using(var output=File.Create(file))enc.Save(output);Attach(new[]{file});
 }
 Record Draft(){
  return new Record{Workspace=IsExternalOnly()?"仅文本":scope==null?"":scope.Name,WorkspaceKey=scope==null?"":scope.Id,Team=SnapshotFor(mode,Q<CheckBox>("expert").IsChecked==true),Confirm=mode!=Quick&&Q<CheckBox>("confirmPlan").IsChecked==true,Goal=DraftGoal(),Criteria=criteria.Text.Trim(),Files=files.ToArray(),
    Mode=mode,NoModules=Q<CheckBox>("modules").IsChecked!=true,NoDirect=Q<CheckBox>("fastText").IsChecked!=true,Adaptive=AdaptiveOn,Limit=AdaptiveOn?RequestCap:0,Staged=mode==Standard,UseCodex=mode==Quick&&ActorKey(Quick,DirectSeat)=="codex",
    Expert=mode==Standard&&Q<CheckBox>("expert").IsChecked==true,Repair=mode!=Quick&&Q<CheckBox>("repair").IsChecked==true};
 }
 bool Discard(){
  return (editor.Text==""&&criteria.Text==""&&files.Count==0)||MessageBox.Show(w,"替换当前未发送的草稿？","新建任务",MessageBoxButton.YesNo)==MessageBoxResult.Yes;
 }
 void New(Record from){
  if(busy||!Discard())return;
  if(flowOpen)SetFlow(false);
  reading=false;editor.Text=from==null?"":from.Goal;criteria.Text=from==null?"":from.Criteria;
  var old=files;files=from==null?new List<string>():from.Files.ToList();
  foreach(var file in old)ReleaseClip(file);
  assigned.Clear();scratchSchemes.Clear();string notice=saveError;
  if(from!=null){
   string kind=Kind(from);
   if(kind!=Legacy&&from.Team!=null)foreach(var actor in from.Team){
    if(Builtin(actor.Key)>=0||extensions.Any(x=>x.Key==actor.Key))assigned[kind+"/"+actor.Seat]=actor.Key;
    else notice="原分工中的扩展已移除，请重新核对分工后再执行。";
   }
   if(!String.IsNullOrEmpty(from.WorkspaceKey)&&scope!=null&&from.WorkspaceKey!=scope.Id)notice="当前工作区与原任务不同，请核对左上角的工作区。";
   Modes(kind==Legacy?Standard:kind);
   if(kind==Quick)Q<CheckBox>("fastText").IsChecked=!from.NoDirect;
   if(kind==Standard||kind==Complex){Q<CheckBox>("adaptive").IsChecked=from.Adaptive||kind==Legacy;Q<CheckBox>("modules").IsChecked=!from.NoModules;Q<CheckBox>("fastText").IsChecked=!from.NoDirect;if(from.Adaptive)Q<Slider>("cap").Value=from.Limit;}
   if(kind!=Legacy){
    if(kind==Quick&&from.Team==null&&from.UseCodex)Assign(DirectSeat,ids[0]);
    Q<CheckBox>("confirmPlan").IsChecked=from.Confirm;Q<CheckBox>("expert").IsChecked=from.Expert;Q<CheckBox>("repair").IsChecked=from.Repair;Options();
   }
  }
  else ChooseMode(Standard,true);
  Q<Grid>("criteriaBox").Visibility=Show(criteria.Text!="");Notice(notice);DrawFiles();Display();editor.Focus();
 }
 async Task Begin(){
  if(reading||busy||!Q<Button>("start").IsEnabled)return;
  var pending=Draft();
  var job=FastJob(pending);
  if(job==null&&Regex.IsMatch(pending.Goal,@"^仅本机[：:]")){Notice("仅本机任务需要中等档开启按需调度。未发送。");return;}
  if(job!=null&&job.Kind=="格式待核对"){Notice("未发送。请核对表格和要求格式，点「模型分工 → 表格处理」查看示例。");return;}
  if(Body(pending).Length>(job==null?20000:TableInput)){Notice("目标过长，请将长材料保存为附件后再添加。");return;}
  foreach(var f in files)try{
   if(Directory.Exists(f))continue;
   using(File.Open(f,FileMode.Open,FileAccess.Read,FileShare.ReadWrite)){}
  }catch{Notice("无法读取附件，请重新添加 · "+f);return;}
  string invalid=Preflight(pending);
  if(invalid!=""){Notice(invalid);return;}
  if(!testing&&!ConfirmSend(pending,job))return;
  try{if(!PrepareChecks(pending))return;}catch(Exception err){Notice(err.Message);return;}
  await StartRecord(pending,false);
 }
 async Task StartRecord(Record pending,bool follow){
  if(!follow)pending.WorkFolder=scope==null?null:scope.Folder;
  run=pending;workspaceId=scope==null?"":scope.Id;
  Search(false);
  records.Insert(0,run);if(records.Count>20){var old=records[20];records.RemoveAt(20);DiscardReply(old.Id);Save();foreach(var file in old.Files)ReleaseClip(file);}
  busy=true;reading=true;stopped=false;
  if(!follow){editor.Clear();criteria.Clear();files.Clear();DrawFiles();Q<Grid>("criteriaBox").Visibility=Visibility.Collapsed;}
  changed=()=>{Save();Display();};
  try{await Execute();}finally{busy=false;Save();Display();}
 }
 void Drop(object sender,DragEventArgs e){
  try{
   if(!e.Data.GetDataPresent(DataFormats.FileDrop))return;
   e.Handled=true;
   bool ok=!busy&&(!reading||CanFollowAttach())&&(e.AllowedEffects&DragDropEffects.Copy)!=0;
   e.Effects=ok?DragDropEffects.Copy:DragDropEffects.None;
   bool dropped=e.RoutedEvent==DragDrop.PreviewDropEvent;
   Q<Border>("dropHint").Visibility=Show(!dropped&&ok);
   if(dropped&&ok)Attach(e.Data.GetData(DataFormats.FileDrop) as string[]);
  }catch{Q<Border>("dropHint").Visibility=Visibility.Collapsed;Notice("未能读取拖入内容，请先将附件保存到本机。");}
 }
 void Export(){
  var dlg=new Microsoft.Win32.SaveFileDialog{FileName="Folio-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".txt",Filter="文本文件|*.txt"};
  if(dlg.ShowDialog(w)==true)try{
   File.WriteAllText(dlg.FileName,Strategy(run)+" · "+run.State+"\n"+Body(run)+"\n\n"+TeamSummary(run)+"\n\n"+run.Trace+run.Checks+"\n"+String.Join("\n\n",run.Events.Select(x=>x.Name+"  ·  "+ShortName(x)+"\n"+x.Detail))+"\n"+run.Error,Encoding.UTF8);
  }catch(Exception ex){MessageBox.Show(w,ex.Message);}
 }
 void Click(string name,Action action){Q<Button>(name).Click+=(s,e)=>action();}
 Blackboard(bool test=false){
  testing=test;w=(Window)Resource("ui.xaml");
  WindowChrome.SetWindowChrome(w,new WindowChrome{CaptionHeight=0,ResizeBorderThickness=new Thickness(6),GlassFrameThickness=new Thickness(0),CornerRadius=new CornerRadius(0),UseAeroCaptionButtons=false});
  foreach(string name in new[]{"brand","bar"})Q<FrameworkElement>(name).MouseLeftButtonDown+=(s,e)=>{if(e.ClickCount==2)Maximize();else if(e.LeftButton==MouseButtonState.Pressed)w.DragMove();};
  Click("close",()=>w.Close());Click("minimize",()=>w.WindowState=WindowState.Minimized);Click("maximize",Maximize);
  w.StateChanged+=(s,e)=>{bool full=w.WindowState==WindowState.Maximized;Q<Button>("maximize").Content=full?"\uE923":"\uE922";Q<Grid>("frame").Margin=new Thickness(full?SystemParameters.WindowResizeBorderThickness.Left+4:0);};
  editor=Q<TextBox>("editor");criteria=Q<TextBox>("criteria");
  if(!testing){Restore();LoadProfiles();ReadExtensions();ReadSchemes();ReadJournal();}
  SetupVisual();SetupReader();InitFollow();w.Closed+=(s,e)=>CloseServer();
  Click("exampleTable",()=>Example(0));Click("exampleJson",()=>Example(1));Click("exampleCalc",()=>Example(2));
  Click("localTools",LocalTools);
  Click("settings",()=>OpenSettings(0));
  Click("metrics",()=>MetricsPanel());
  Click("remember",()=>{try{SaveItem(run);PinButton();}catch(Exception e){Inspect("记忆未更新",e.Message);}});
  Click("workspace",Pick);Click("refresh",async()=>await Load());Click("reset",()=>New(null));
  foreach(string option in new[]{Quick,Standard,Complex}){
   string id=option;Click(id,()=>{if(mode!=id)ChooseMode(id);});
  }
  foreach(string key in new[]{"expert","repair"}){
   var toggle=Q<CheckBox>(key);
   toggle.Checked+=(s,e)=>Options();toggle.Unchecked+=(s,e)=>Options();
  }
  Click("review",()=>{var pending=Draft();Inspect("发送预览",Body(pending)+"\n\n"+TeamSummary(pending));});
  Click("requirements",()=>ExpandCriteria(Q<Grid>("criteriaBox").Visibility!=Visibility.Visible));
  Click("attach",()=>{var dlg=new Microsoft.Win32.OpenFileDialog{Title="添加任务附件",Multiselect=true};if(dlg.ShowDialog(w)==true)Attach(dlg.FileNames);});
  Click("batchHelp",()=>Inspect("表格处理",TableGuide));
  Click("saveAnswer",async()=>{if(run.Artifact!=null)OpenWork();else if(RebuildPlan(run)!=null)await LocalRebuild();else StoreResult();});
  Click("start",async()=>await Begin());
  Click("stop",Halt);
  Click("back",()=>{reading=false;Display();editor.Focus();});

  Click("reuse",()=>{
   var from=run;New(from);
   if(!reading&&CanResume(from)&&!editor.Text.StartsWith("复用："))editor.Text="复用："+editor.Text;
  });
  Click("copy",()=>{try{Clipboard.SetText(Result(run));Q<TextBlock>("warning").Text=run.State==Replied?"已复制模型回复。":"已复制最终结果。";}catch{MessageBox.Show(w,"剪贴板被占用。");}});
  Click("export",Export);
  Click("remove",()=>{if(MessageBox.Show(w,"删除这条本机记录及仅供它使用的粘贴截图？Orca 会话和源文件将保留。","删除记录",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes){records.Remove(run);DiscardReply(run.Id);Save();foreach(var file in run.Files)ReleaseClip(file);reading=false;Display();}});
  editor.TextChanged+=(s,e)=>Sync();criteria.TextChanged+=(s,e)=>Sync();
  w.AddHandler(DragDrop.PreviewDragEnterEvent,new DragEventHandler(Drop),true);
  w.AddHandler(DragDrop.PreviewDragOverEvent,new DragEventHandler(Drop),true);
  w.AddHandler(DragDrop.PreviewDropEvent,new DragEventHandler(Drop),true);
  w.PreviewDragLeave+=(s,e)=>Q<Border>("dropHint").Visibility=Visibility.Collapsed;
  w.PreviewKeyDown+=async(s,e)=>{
   if(e.Key==Key.Escape&&flowOpen&&!reading){SetFlow(false);e.Handled=true;return;}
   if(e.Key==Key.Escape&&Q<Border>("searchBar").IsVisible){Search(false);e.Handled=true;return;}
   if(Keyboard.Modifiers!=ModifierKeys.Control||busy)return;
   if(e.Key==Key.F){e.Handled=true;Search(true);return;}
   if(e.Key==Key.N){e.Handled=true;New(null);return;}
   if(Q<TextBox>("search").IsKeyboardFocusWithin||reading&&(!CanFollowAttach()||e.Key!=Key.V))return;
   if(e.Key==Key.Enter){e.Handled=true;await Begin();}
   else if(e.Key==Key.V)try{
    if(Clipboard.ContainsFileDropList()){e.Handled=true;Attach(Clipboard.GetFileDropList().Cast<string>());}
    else if(Clipboard.ContainsImage()){e.Handled=true;Paste(Clipboard.GetImage());}
   }catch{if(reading)Q<TextBlock>("warning").Text="无法读取剪贴板。";else Notice("无法读取剪贴板。");}
  };
  w.Closing+=(s,e)=>{if(busy){e.Cancel=true;Q<TextBlock>("warning").Text="任务正在执行，请先停止后续调用。";return;}
   if(!testing&&(files.Count>0||editor.Text!=""||criteria.Text!=""||replyFiles.Values.Any(x=>x.Count>0)||replyDrafts.Values.Any(x=>!String.IsNullOrWhiteSpace(x)))&&MessageBox.Show(w,"草稿尚未发送，关闭将丢弃这份草稿。继续关闭？","Folio",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes){e.Cancel=true;return;}
   var old=files;files=new List<string>();old.AddRange(replyFiles.Values.SelectMany(x=>x));replyFiles.Clear();foreach(var f in old)ReleaseClip(f);
  };
  ChooseMode(Standard,true);Display();
 }
 void Maximize(){w.WindowState=w.WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;}
 [STAThread]static int Main(string[] args){
  bool test=false;
#if FOLIO_TESTS
  test=true;
#endif
  try{
   var app=new Application();var b=new Blackboard(test);
#if FOLIO_TESTS
   app.Dispatcher.InvokeAsync(new Action(async()=>{try{await b.Tests(args);app.Shutdown(0);}catch(Exception e){File.WriteAllText(IOPath.Combine(root,"err.txt"),e.ToString());app.Shutdown(1);}}));return app.Run();
#else
   b.w.Loaded+=async(s,e)=>{b.editor.Focus();b.InitializeSpace();if(b.preferred!=""&&!b.preferred.StartsWith("local/"))await b.Load();};return app.Run(b.w);
#endif
  }catch(Exception ex){if(test)File.WriteAllText(IOPath.Combine(root,"err.txt"),ex.ToString());else MessageBox.Show(ex.Message);return 1;}
 }
}
