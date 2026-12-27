using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Automation;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

partial class Blackboard {
 bool fixedTests=false;
 string profileStamp;
 static string TrustedPath(string variable,string fallback){
  string path=Environment.GetEnvironmentVariable(variable);
  if(String.IsNullOrWhiteSpace(path))return fallback;
  if(!Regex.IsMatch(path,@"^[a-zA-Z]:[\\/]"))return "";
  return Path.GetFullPath(path);
 }
 static bool LocalSpace(Workspace ws){return ws==null||ws.Id.StartsWith("local/",StringComparison.Ordinal);}
 static Workspace FolderSpace(string path){
  var dir=new DirectoryInfo(path);
  Need(dir.Exists&&!dir.FullName.StartsWith(@"\\")&&(dir.Attributes&FileAttributes.ReparsePoint)==0,"请选择本机文件夹。");
  return new Workspace{Folder=dir.FullName,Id="local/"+ModuleHash(dir.FullName.ToUpperInvariant()),Name=dir.Name};
 }
 Workspace DesktopSpace(){
  var file=Path.Combine(local,"location.bin");
  if(File.Exists(file))try{return FolderSpace(Unprotect(File.ReadAllBytes(file)));}catch{}
  var path=Path.Combine(local,"Workspace");
  Directory.CreateDirectory(path);
  var ws=FolderSpace(path);ws.Name="本机工作区";return ws;
 }
 void InitializeSpace(){
  var ws=DesktopSpace();scope=ws;scopes=new[]{ws};Connection();Display();
 }
 void PickLocal(){
  if(busy||loading)return;
  using(var dialog=new System.Windows.Forms.FolderBrowserDialog{Description="选择 Folio 工作区。构建与测试仅用于可信项目。",ShowNewFolderButton=true}){
   if(dialog.ShowDialog()!=System.Windows.Forms.DialogResult.OK)return;
   try{
    var ws=FolderSpace(dialog.SelectedPath);
    WriteAtomic(Path.Combine(local,"location.bin"),Protect(ws.Folder));
    File.WriteAllText(Path.Combine(local,"workspace.txt"),ws.Id);
    scopes=scopes.Where(x=>!LocalSpace(x)).Concat(new[]{ws}).ToArray();scope=ws;preferred=ws.Id;
    Notice(saveError);Connection();Display();
   }catch(Exception e){Notice("无法打开工作区。"+e.Message);}
  }
 }
 void Example(int id){
  if(busy||reading||editor.Text.Length>0||criteria.Text.Length>0||files.Count>0)return;
  editor.Text=new[]{
   "按门店分组，金额求和，按金额降序，输出 CSV\r\n门店,金额\r\n北岸,248.50\r\n长街,320.00\r\n北岸,95.00\r\n南山,196.30\r\n长街,-20.00",
   "格式化 JSON\r\n{\"project\":\"Folio\",\"versions\":[1,2,3],\"preferences\":{\"local\":true,\"language\":\"中文\"}}",
   "计算：(268.50 + 139.90) × 0.85 - 30"}[id];
  editor.Focus();editor.CaretIndex=editor.Text.Length;
 }
 static ExtraAgent ApiSlot(Profile p,int k){
  return new ExtraAgent{Key="ext-"+(k+1).ToString("x32"),Label="API "+(k+1),Http=true,Model=p.Model,BaseUrl=p.Endpoint,Token=p.Secret,Agent="",Effort=""};
 }
 ExtraAgent ConnectionFor(Binding binding){
  int k=Builtin(binding.Key);
  if(k<0)return extensions.FirstOrDefault(x=>x.Key==binding.Key&&x.Http);
  var p=profiles[k];
  if(String.IsNullOrWhiteSpace(p.Endpoint))return null;
  var c=ApiSlot(p,k);c.Model=binding.Model;c.Effort=binding.Effort??"";return c;
 }
 // A workspace never grants an HTTP model implicit access to its files.
 bool ConfirmSend(Record r,Job job){
  if(LocalCommand(r)||job!=null&&!job.Planned)return true;
  var api=r.Team.Where(b=>ConnectionFor(b)!=null).ToList();
  var plan=PlanFor(r);var paper=PaperFor(r);
  var lead=Who(r,Kind(r)==Quick?DirectSeat:OwnerSeat);
  var folder=LocalSpace(scope);
  if(r.Files.Length>0&&api.Count>0&&!(job!=null&&job.Planned)){
   Notice("API 不读取附件。请使用本机表格任务，或选择 Orca 工作区并使用代理。");return false;
  }
  if(folder&&ConnectionFor(lead)==null&&MemoryFor(r)==null){
   Notice("先在模型设置中接入 "+lead.Label+" 的兼容接口，或刷新并选择 Orca 工作区。");OpenSettings(Math.Max(0,Builtin(lead.Key)));return false;
  }
  if(folder&&r.Adaptive&&job==null&&plan==null&&paper==null&&MemoryFor(r)==null&&Decide(r).Review&&ConnectionFor(Who(r,Review))==null){Notice("此任务需要复核。请先接入复核模型。");return false;}
  if(folder&&!r.Adaptive&&r.Team.Any(b=>ConnectionFor(b)==null)){
   Notice("固定流程需要配置所有参与步骤的 API，或选择 Orca 工作区。");return false;
  }
  var needed=new HashSet<string>();
  if(plan!=null)foreach(var part in plan.Parts)needed.Add(part.Seat);
  if(paper!=null)needed.Add(OwnerSeat);
  if(paper!=null||plan!=null&&(plan.Kind!="calc"||Kind(r)==Complex))needed.Add(Review);
  if(needed.Any(s=>ConnectionFor(Who(r,s))==null)&&MemoryFor(r)==null){
   Notice("本机制作需要配置 "+String.Join("、",needed.Select(s=>Who(r,s)).Where(b=>ConnectionFor(b)==null).Select(b=>b.Label).Distinct())+" 的 API。也可在模型分工中关闭本机制作。");return false;
  }
  if(api.Count==0)return true;
  var endpoints=api.Select(b=>b.Label+"   /   "+new Uri(UrlFor(ConnectionFor(b))).Authority).Distinct().ToArray();
  var content=job!=null&&job.Planned?"发送模板要求和表头，数据行保留在本机。":"可能发送任务文字、步骤结果和验收摘要。若工作区代理读过文件，步骤结果可能包含文件内容。";
  if(paper!=null||plan!=null&&plan.Kind!="calc")content+="将发送生成的成品图进行复核。";
  return MessageBox.Show(w,content+"\n\n"+String.Join("\n",endpoints)+"\n\n仅在需要时调用。继续吗？","本次任务可能使用的接口",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes;
 }
 void StoreProfiles(Profile[] next){
  foreach(var p in next)CheckProfile(p);
  string file=PrefFile();
  Need(settingsError==""&&(File.Exists(file)?Digest(File.ReadAllBytes(file)):null)==profileStamp,"配置已变化，未覆盖原文件。请重新启动。");
  byte[] data=Protect(Json().Serialize(next));WriteAtomic(file,data);profileStamp=Digest(data);profiles=next;
 }
 static void NameField(FrameworkElement e,string name){AutomationProperties.SetName(e,name);}
 static FrameworkElement FormField(string label,Control field){
  NameField(field,label);
  field.Foreground=Brushes.White;field.Background=B("#141621");field.BorderBrush=B("#373B4F");
  field.Padding=new Thickness(9,7,9,7);field.FontSize=14;
  var input=field as TextBox;if(input!=null)input.CaretBrush=Brushes.White;
  var row=new DockPanel{Margin=new Thickness(0,4,0,4)};
  var l=Label(label,13,muted);l.Width=108;row.Children.Add(l);row.Children.Add(field);return row;
 }
 void OpenSettings(int start){
  if(busy||reading&&run==null)return;
  int index=start;
  var host=new StackPanel();var tabs=new StackPanel{Orientation=Orientation.Horizontal};host.Children.Add(tabs);
  var buttons=new List<Button>();
  var endpoint=new TextBox{MaxLength=500};var key=new PasswordBox{MaxLength=4096};var model=new TextBox{MaxLength=180};
  var levels=new[]{new TextBox(),new TextBox(),new TextBox()};
  var hint=Hint55("支持 OpenAI Chat Completions。填入服务地址、密钥和模型 ID 后，本槽位使用 API。地址和密钥均留空时使用 Orca。");
  host.Children.Add(hint);
  var status=Hint55("");var helper=Hint55("");
  host.Children.Add(FormField("接口地址",endpoint));host.Children.Add(FormField("API Key",key));host.Children.Add(FormField("模型 ID",model));
  host.Children.Add(helper);
  var title=Label("思考强度",15,ink,true);title.Margin=new Thickness(0,5,0,4);host.Children.Add(title);
  for(int i=0;i<3;i++)host.Children.Add(FormField(new[]{"简单","中等","复杂"}[i],levels[i]));
  host.Children.Add(Hint55("可选，例如 low、medium、high。仅在服务支持 reasoning_effort 时填写。密钥由 Windows 当前用户加密保存。"));
  var bar=new StackPanel{Orientation=Orientation.Horizontal};host.Children.Add(bar);
  var save=Action55("保存设置");save.Background=B("#6A59B3");bar.Children.Add(save);
  var forget=Action55("断开此 API");bar.Children.Add(forget);host.Children.Add(status);
  bool filling=false,dirty=false;
  foreach(var f in levels.Concat(new[]{endpoint,model}))f.TextChanged+=(s,e)=>{if(!filling)dirty=true;};
  key.PasswordChanged+=(s,e)=>{if(!filling)dirty=true;};
  Action<int> select=k=>{
   filling=true;index=k;var p=profiles[k];
   endpoint.Text=p.Endpoint;model.Text=p.Model;key.Clear();
   for(int i=0;i<3;i++){levels[i].Text=p.Levels[i];buttons[i].Background=B(i==k?"#504576":"#292B3B");}
   forget.IsEnabled=p.Endpoint!="";helper.Text=p.Secret==""?"本机 HTTP 可不填密钥，远程地址必须使用 HTTPS。":"密钥已保存。留空沿用，切换地址需要重新填写。";
   status.Text=settingsError;dirty=false;filling=false;
  };
  for(int j=0;j<3;j++){
   int n=j;var tabButton=Action55(names[j]);buttons.Add(tabButton);tabs.Children.Add(tabButton);
   tabButton.Click+=(s,e)=>{if(index==n)return;if(dirty){status.Text="请先保存当前修改，或关闭窗口放弃修改。";return;}select(n);};
  }
  Action<bool> apply=clear=>{
   try{
    var prev=profiles[index];string url=clear?"":endpoint.Text.Trim().TrimEnd('/');
    string secret=clear?"":key.Password;
    if(!clear&&secret==""&&prev.Secret!=""){Need(url==prev.Endpoint,"更换地址需要重新输入密钥，断开请用右侧按钮。");secret=prev.Secret;}
    var next=(Profile[])profiles.Clone();
    next[index]=new Profile{Model=clear?"":model.Text.Trim(),Endpoint=url,Secret=secret,Levels=clear?new[]{"","",""}:levels.Select(x=>x.Text.Trim()).ToArray()};
    StoreProfiles(next);select(index);status.Text="配置已保存在本机，未发送网络请求。";
   }catch(Exception ex){status.Text=ex.GetType()==typeof(Exception)?ex.Message:"保存失败，原配置已保留。";}
  };
  save.Click+=(s,e)=>apply(false);
  forget.Click+=(s,e)=>{if(MessageBox.Show(w,"清除此槽位的地址、密钥及模型选项？","断开 API",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes)apply(true);};
  select(start);
  ShowSheet("模型设置",new ScrollViewer{Content=host,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,MaxHeight=Math.Max(340,Math.Min(645,SystemParameters.WorkArea.Height-165))},Math.Min(w.ActualWidth-40,675));
  key.Clear();Connection();Options();Display();
 }
}
