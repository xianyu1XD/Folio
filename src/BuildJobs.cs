using System;
using System.Text;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Collections.Generic;
partial class Blackboard {
 static bool LocalCommand(Record r){return Regex.IsMatch(r.Goal??"",@"^\s*@(构建|测试)(?:\s|$)");}
 static string CheckInput(Record r){
  if(!LocalCommand(r))return r.Criteria;
  Need(r.Adaptive&&Kind(r)==Standard&&r.Files.Length==0,"仅本机指令需中等档按需调度，且不带附件。未发送。");
  var text=r.Goal+"\n"+r.Criteria;
  Need(text.Split('\n').All(l=>l.Trim()==""||Regex.IsMatch(l.Trim(),@"^@(构建|测试)[ \t]")),"本机指令每行只写 @构建 或 @测试 和相对路径。未发送。");
  return text;
 }
 async Task OnlyChecks(){
  Need(localChecks.Count>0&&localChecks.All(x=>x.Type=="@构建"||x.Type=="@测试"),"未配置可执行检查");
  run.Batch="本机构建与测试";
  await Checkpoint(run.Batch+" · 不调用模型\n"+Body(run));
  string failure=await LocalGate(new Entry{Detail=""});
  Need(failure=="","本机验收未通过 · "+Cut(failure,380));
  LocalDelivery("本机验收","本机完成 · 0 次模型调用\n\n"+run.Checks+(localChecks.Any(x=>x.Type=="@测试")?"":"\n本次仅构建，未指定测试。"));
 }
 static string BuildTool(bool sdk){
  if(sdk){
   string path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"dotnet");
   Need(File.Exists(Path.Combine(path,"dotnet.exe"))&&Directory.Exists(Path.Combine(path,"sdk"))&&Directory.GetDirectories(Path.Combine(path,"sdk")).Length>0,"该项目需要 .NET SDK，本机没有检测到 SDK。没有执行。");
   return Path.Combine(path,"dotnet.exe");
  }
  var exe=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),@"Microsoft.NET\Framework64\v4.0.30319\MSBuild.exe");
  Need(File.Exists(exe),"没有检测到 .NET Framework MSBuild。");return exe;
 }
 bool BuildProject(Rule r,string folder,string file,out string report){
  Need(Pin(file)==r.Hash,"项目文件发生变化，请重新确认构建。");
  bool sdk=file.EndsWith(".sln",StringComparison.OrdinalIgnoreCase)||Regex.IsMatch(File.ReadAllText(file),@"(?i)<(?:Project|Import)\b[^>]*\bSdk\s*=|<Sdk\b");
  var args=new List<string>();
  if(sdk)args.Add("build");
  args.Add(file);
  if(sdk)args.Add("--no-restore");
  args.AddRange(new[]{"/nologo","/verbosity:minimal","/maxcpucount:4","/nodeReuse:false","/property:GenerateFullPaths=false"});
  string text;
  int code=LaunchCheck(BuildTool(sdk),folder,args.ToArray(),out text,300);
  var lines=text.Replace(folder,".").Split('\n').Select(x=>x.Trim()).Where(x=>x.Length>0).ToArray();
  var errors=lines.Where(x=>Regex.IsMatch(x,@"(?i)error|错误|失败|warning|警告|(?:CS|MSB|NETSDK)\d{4}"));
  string excerpt=String.Join("\n",errors.DefaultIfEmpty(lines.LastOrDefault()??"").Take(6).Select(x=>Cut(x,220)));
  report=r.Path+" · "+(sdk?"dotnet build":"MSBuild")+" · 退出码 "+code+"\n"+excerpt;
  return code==0&&!Regex.IsMatch(text,@"(?i)\bMSB(?:3644|3270|3245)\b");
 }
}
