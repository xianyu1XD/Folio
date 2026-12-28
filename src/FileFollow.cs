using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
using System.Windows;
partial class Blackboard {
 static Binding NativeOwner(){return new Binding{Key="codex",Seat=OwnerSeat,Label="Codex"};}
 static bool NativeSpace(Record r){return (r.WorkspaceKey??"").StartsWith("local/",StringComparison.Ordinal);}
 static bool HasOffice(Record r){return r.Work=="docx"||r.Work=="pptx";}
 static string CodexPath(){
  var configured=TrustedPath("FOLIO_CODEX","");
  if(!String.IsNullOrEmpty(configured)){
   Need(File.Exists(configured)&&Path.GetExtension(configured).Equals(".exe",StringComparison.OrdinalIgnoreCase),"请检查 FOLIO_CODEX 可执行文件。");
   return configured;
  }
  try{
   using(var packages=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\Repository\Packages")){
    if(packages!=null){
     var entries=packages.GetSubKeyNames().Where(x=>Regex.IsMatch(x,@"^OpenAI\.Codex_\d+\.\d+\.\d+\.\d+_(x64|arm64)__2p2nqsd0c76g0$")).ToArray();
     if(entries.Length==1){
      string candidate=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"WindowsApps",entries[0],@"app\resources\codex.exe");
      if(File.Exists(candidate))return candidate;
     }
    }
   }
  }catch(System.Security.SecurityException){}catch(UnauthorizedAccessException){}catch(IOException){}

  throw new Exception("未找到 Codex。请安装桌面版，或设置 FOLIO_CODEX 为可信 codex.exe 的完整路径并重启。");
 }
 bool ConfirmFollow(Record r){
  if(testing)return true;
  string message;
  if(r.ChatOnly&&!r.FileChat){
   var api=ConnectionFor(r.Team.Single());
   Need(api!=null,"请配置文字接口。");
   message="本轮问题和最近的对话内容将发送至 "+new Uri(UrlFor(api)).Authority+"。";
  }else{
   CodexPath();
   message="使用本机 Codex 的账户和模型配置，相关对话及文件内容可能发送至其服务商。\n"+
    (r.FileChat?"仅允许只读分析。":"允许 Codex 在独立目录中执行命令、创建文件。仅使用可信项目。")+
    "\n目录："+(r.FileChat?scope.Folder:r.OutputDir);
   if(r.Files.Length>0)message+="\n附件及参考文件：\n"+String.Join("\n",r.Files);
  }
  return MessageBox.Show(w,message+"\n确认继续？","继续对话",MessageBoxButton.OKCancel,MessageBoxImage.Question,MessageBoxResult.Cancel)==MessageBoxResult.OK;
 }
#if FOLIO_TESTS
 Func<Entry,string,string> agentFixture;
#endif
 string WorkAgent(Entry e,Binding actor,string prompt){
#if FOLIO_TESTS
  if(agentFixture!=null)return agentFixture(e,prompt);
#endif
  Need(!testing&&mock==null,"测试期间禁止启动外部模型。");
  return ServerTurn(e,actor,prompt);
 }
 async Task FileFollow(){
  var parent=Previous(run);Need(parent!=null,"找不到上一轮记录。");
  var folder=run.OutputDir;
  Need(folder!=null&&!Directory.Exists(folder)&&Path.GetDirectoryName(folder).TrimEnd('\\').Equals(Path.GetFullPath(scope.Folder).TrimEnd('\\'),StringComparison.OrdinalIgnoreCase),"请检查输出位置。");
  Directory.CreateDirectory(folder);
  Note(run,"本机 Codex · 输出目录 "+folder);
  var source=FileSource(parent);
  var session=source==null?null:OwnerSession(source,run);
  var prompt=run.NewOutput?CreatePrompt(run,parent):RevisionInput(run,parent,session);
  var actor=Who(run,OwnerSeat);
  var e=new Entry{Seat=OwnerSeat,Name=run.NewOutput?"新建文件":"修订副本",AgentKey="codex",AgentName="Codex",Model=0,Started=Clock(),Session=session,Phase="使用项目工具",Dispatched=true};
  run.Events.Add(e);changed();
  try{
   e.Raw=await Task.Run(()=>WorkAgent(e,actor,prompt));CheckStop();
   e.Detail=Plain(e.Raw);e.Phase="回复完成";
   if(!String.IsNullOrEmpty(e.Timing))Note(run,e.Timing);
   Need(!String.IsNullOrWhiteSpace(e.Detail)&&!Regex.IsMatch(e.Raw,@"(?i)FOLIO_STATUS:\s*(BLOCKED|FAIL)"),"没有收到交付说明。");
   Need((File.GetAttributes(folder)&FileAttributes.ReparsePoint)==0,"输出目录不能是链接。");
   var filesFound=Directory.EnumerateFiles(folder).Select(x=>new FileInfo(x))
    .Where(f=>!f.Name.StartsWith(".")&&!f.Name.StartsWith("~")&&f.Length>0&&(f.Attributes&(FileAttributes.ReparsePoint|FileAttributes.Hidden))==0)
    .OrderByDescending(f=>e.Detail.IndexOf(f.Name,StringComparison.OrdinalIgnoreCase)>=0).ToArray();
   var file=filesFound.FirstOrDefault(f=>run.Work=="new"||run.Work=="project"||f.Extension.Equals("."+run.Work,StringComparison.OrdinalIgnoreCase));
   Need(file!=null,"未在输出目录发现符合格式的非空文件，已暂停。");
   string issue=await LocalGate(e);Need(issue=="","未通过本机验收。"+Cut(issue,300));
   run.SavedPath=file.FullName;
   if(Regex.IsMatch(file.Extension,@"(?i)^\.(docx|pptx|html)$")&&file.Length<=90000000){
    run.Artifact=file.FullName;run.ArtifactHash=Digest(File.ReadAllBytes(file.FullName));
   }
   run.AnswerIndex=0;run.Checks+="已确认文件存在 · "+String.Join("、",filesFound.Select(f=>f.Name))+"\n";
  }finally{e.Finished=Clock();}
 }
}
