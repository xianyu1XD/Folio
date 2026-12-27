using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Globalization;
using System.Security;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
partial class Blackboard {
 const string CheckHelp="验收要求中每条检查单独一行。普通文字仍交给模型。最多 6 条。路径相对所选工作区。\n\n@JSON 对象\n也可填 数组 或 任意。严格解析，拒绝重复键。\n@行数 3\n@包含 截止时间\n@不含 待补充\n以上规则逐项核对交付正文。\n@产物 dist/app.js\n要求写入新文件或改变现有文件的内容，最多 16 MB。\n\n@计算 12.5 * 4 - 1\n要求交付只含一个数字。也可写 @计算 净额 = 12.5 * 4，交付中要有单独一行「净额 = 50」。支持十进制、括号和加减乘除。\n\n@构建 src/App.csproj\n用 MSBuild 增量构建 .NET Framework 项目。SDK 项目和 .sln 需要已安装 .NET SDK 并还原依赖。构建会运行项目代码。请将构建写在测试之前。\n\n@测试 tests/order.test.js\n用 Node 的测试运行器执行已有测试。测试会按本机账户权限执行，只选择可信项目。\n\n@网页 index.html | reference.png | 1280x720 | 2\n用本机浏览器打开本地 HTML，与同尺寸 PNG 对比。RGB 任一通道相差超过 16 算差异像素。末尾是允许的差异百分比。可另写一行检测手机尺寸。\n\n中等档按需调度时，把 @构建 或 @测试 直接写在任务框可只在本机执行，零模型调用。写在验收要求里则用于核对模型的工作，失败摘要可传给模型修正。\n\n构建、测试和网页在发送前确认。测试或参考图变化、工具缺失、验收失败时暂停。允许返工且预算充足时，主模型可根据差异修正一次。";
 sealed class Rule {
  public string Type,Path,Ref,Label,Hash;
  public decimal Value;
  public int Width,Height;
 }
 List<Rule> localChecks=new List<Rule>();
 sealed class Arithmetic{
  string expr;int pos;
  bool Take(char c){while(pos<expr.Length&&Char.IsWhiteSpace(expr[pos]))pos++;if(pos>=expr.Length||expr[pos]!=c)return false;pos++;return true;}
  decimal Sum(){decimal v=Product();while(true){if(Take('+'))v+=Product();else if(Take('-'))v-=Product();else return v;}}
  decimal Product(){decimal v=Atom();while(true){if(Take('*'))v*=Atom();else if(Take('/'))v/=Atom();else return v;}}
  decimal Atom(){
   if(Take('-'))return -Atom();if(Take('+'))return Atom();
   if(Take('(')){decimal v=Sum();Need(Take(')'),"计算式缺少右括号");return v;}
   int start=pos;
   while(pos<expr.Length&&("0123456789.".Contains(expr[pos])))pos++;
   return Decimal.Parse(expr.Substring(start,pos-start),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture);
  }
  public decimal Eval(string input){
   Need(input.Length<=192,"计算式过长");expr=input;pos=0;
   decimal value=Sum();Need(pos==expr.Length,"计算式包含无法识别的字符");return value;
  }
 }
 static string Within(string folder,string name){
  name=name.Trim().Replace('/','\\');
  Need(name!=""&&!Path.IsPathRooted(name)&&!name.Contains(":")&&!name.Split('\\').Any(n=>n==".."||n=="."||n==""||n.EndsWith(" ")||n.EndsWith(".")),"请使用工作区内的相对路径");
  string path=Path.GetFullPath(folder);
  foreach(var part in name.Split('\\')){
   path=Path.Combine(path,part);
   if(File.Exists(path)||Directory.Exists(path))Need((File.GetAttributes(path)&FileAttributes.ReparsePoint)==0,"检查路径包含链接");
  }
  return path;
 }
 static string Pin(string path){
  Need(File.Exists(path)&&new FileInfo(path).Length<=16000000,"检查依赖不存在或超过 16 MB · "+Path.GetFileName(path));
  return Digest(File.ReadAllBytes(path));
 }
 static List<Rule> ReadChecks(string criteria,string folder){
  var result=new List<Rule>();
  foreach(string line in (criteria??"").Split('\n').Select(x=>x.Trim()).Where(x=>x.StartsWith("@"))){
   var parts=line.Split(new[]{' ','\t'},2,StringSplitOptions.RemoveEmptyEntries);
   Need(parts.Length==2&&result.Count<6,"检查语法不正确或超过 6 项。点「本机检查」查看格式。");
   var a=parts[1].Trim();var r=new Rule{Type=parts[0]};
   if(PlainRule(r.Type)){
    r.Label=a;Need(a.Length>0&&a.Length<=500,"文本验收参数长度无效");
    if(r.Type=="@行数")Need(Int32.TryParse(a,out r.Width)&&r.Width>0&&r.Width<=50000,"无效行数");
    if(r.Type=="@JSON")Need(new[]{"对象","数组","任意"}.Contains(a),"请写 @JSON 对象、数组或任意");
   }else if(r.Type=="@计算"){
    var equation=a.Split('=');
    Need(equation.Length<=2,"计算式格式有误");
    r.Label=equation.Length==2?equation[0].Trim():"";
    Need(equation.Length==1||r.Label.Length>0,"请指定数字标签");
    r.Value=new Arithmetic().Eval(equation.Last());
   }else{
    Need(!String.IsNullOrEmpty(folder),"请先选择工作区");
    if(r.Type=="@产物"){
     r.Path=a;string file=Within(folder,a);r.Hash=File.Exists(file)?Pin(file):null;
    }else if(r.Type=="@构建"){
     Need(Regex.IsMatch(a,@"(?i)\.(csproj|vbproj|sln)$")&&!Regex.IsMatch(a,@"[;*?""<>|\r\n]"),"请填写 .csproj、.vbproj 或 .sln 的工作区相对路径");
     r.Path=a;r.Hash=Pin(Within(folder,a));
    }else if(r.Type=="@测试"){
     Need(Regex.IsMatch(a,@"\.(test|spec)\.[cm]?js$"),"仅支持已有的 .test.js、.spec.js 及对应 mjs、cjs 测试");
     r.Path=a;r.Hash=Pin(Within(folder,a));
    }else if(r.Type=="@网页"){
     var args=a.Split('|').Select(x=>x.Trim()).ToArray();
     Need(args.Length==4&&Regex.IsMatch(args[0],@"(?i)\.html?$")&&args[1].EndsWith(".png",StringComparison.OrdinalIgnoreCase),"网页检查格式错误");
     r.Path=args[0];Within(folder,r.Path);r.Ref=args[1];r.Hash=Pin(Within(folder,r.Ref));
     var size=args[2].Split('x');
     Need(size.Length==2&&Int32.TryParse(size[0],out r.Width)&&Int32.TryParse(size[1],out r.Height)&&r.Width>=320&&r.Height>=240&&r.Width<=3840&&r.Height<=2400,"视口尺寸无效");
     r.Value=Decimal.Parse(args[3].TrimEnd('%'),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture);
     Need(r.Value>=0&&r.Value<=25,"差异容许范围为 0 到 25%");
    }else throw new Exception("未知检查指令 "+r.Type+"，点「本机检查」查看格式。");
   }
   result.Add(r);
  }
  return result;
 }
 bool PrepareChecks(Record record){
  localChecks=ReadChecks(CheckInput(record),scope==null?null:scope.Folder);
  var executable=localChecks.Where(x=>x.Type!="@计算"&&!PlainRule(x.Type)).ToArray();
  if(executable.Length==0)return true;
  Need(!IsExternalOnly(),"本机测试需要已选工作区");
  return MessageBox.Show(w,"将在 "+scope.Folder+" 中运行以下检查。构建与测试代码拥有本机权限，网页会执行脚本。仅对可信项目继续。"+(LocalCommand(record)?"本次仅在本机执行，不调用模型。":"检查摘要可能发给模型。允许修正时可能重复运行一次。")+"\n\n"+String.Join("\n",executable.Select(x=>x.Type+" "+x.Path)),"运行本机验收",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes;
 }
 static string FindTool(bool node){
  var pf=Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
  var x86=Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
  var paths=node?new[]{TrustedPath("FOLIO_NODE",Path.Combine(pf,@"nodejs\node.exe"))}:
   new[]{TrustedPath("FOLIO_BROWSER",Path.Combine(pf,@"Google\Chrome\Application\chrome.exe")),Path.Combine(x86,@"Microsoft\Edge\Application\msedge.exe")};
  var path=paths.FirstOrDefault(File.Exists);
  if(node&&path==null)path=(Environment.GetEnvironmentVariable("PATH")??"").Split(';').Where(p=>p.StartsWith(pf+"\\",StringComparison.OrdinalIgnoreCase)).Select(p=>Path.Combine(p,"node.exe")).FirstOrDefault(File.Exists);
  Need(path!=null,node?"未找到 Node.js":"未找到 Chrome 或 Edge");return path;
 }
 int LaunchCheck(string tool,string folder,string[] args,out string text,int timeout=35){
  var si=new ProcessStartInfo(tool,String.Join(" ",args.Select(Quote))){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=folder,RedirectStandardOutput=true,RedirectStandardError=true,RedirectStandardInput=true};
  if(timeout>35){
   si.EnvironmentVariables["DOTNET_CLI_TELEMETRY_OPTOUT"]="1";
   si.EnvironmentVariables["DOTNET_NOLOGO"]="1";
   si.EnvironmentVariables["DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE"]="true";
  }
  using(var process=Process.Start(si)){
   process.StandardInput.Close();var o=process.StandardOutput.ReadToEndAsync();var e=process.StandardError.ReadToEndAsync();
   var timer=Stopwatch.StartNew();
   while(!process.WaitForExit(120)){
    if(stopped||timer.Elapsed.TotalSeconds>timeout){
     try{process.Kill();}catch{}CheckStop();throw new Exception("检查超过 "+timeout+" 秒，已停止等待。");
    }
   }
   Need(Task.WaitAll(new Task[]{o,e},3000),"检查输出超时");
   text=o.Result+(timeout>35?"\n"+e.Result:"");return process.ExitCode;
  }
 }
 static byte[] Pixels(string path,Rule r){
  using(var stream=File.OpenRead(path)){
   var frame=new PngBitmapDecoder(stream,BitmapCreateOptions.IgnoreColorProfile,BitmapCacheOption.OnDemand).Frames[0];
   Need(frame.PixelWidth==r.Width&&frame.PixelHeight==r.Height,"参考图或截图实际尺寸 "+frame.PixelWidth+"×"+frame.PixelHeight+" 与指定尺寸不符。");
   var image=new FormatConvertedBitmap(frame,PixelFormats.Pbgra32,null,0);var bytes=new byte[r.Width*r.Height*4];image.CopyPixels(bytes,r.Width*4,0);return bytes;
  }
 }
 static int Diff(string a,string b,Rule r,string file,out string area){
  int left=r.Width,right=-1,top=r.Height,bottom=-1;
  var x=Pixels(a,r);var y=Pixels(b,r);int n=0;
  for(int i=0;i<x.Length;i+=4){
   bool diff=false;
   for(int j=0;j<3;j++)if(Math.Abs((x[i+j]+255-x[i+3])-(y[i+j]+255-y[i+3]))>16)diff=true;
   if(diff){
    int col=(i/4)%r.Width,row=(i/4)/r.Width;
    left=Math.Min(left,col);right=Math.Max(right,col);top=Math.Min(top,row);bottom=Math.Max(bottom,row);n++;
   }
   y[i]=(byte)(diff?76:y[i]/4);y[i+1]=(byte)(diff?42:y[i+1]/4);y[i+2]=(byte)(diff?250:y[i+2]/4);y[i+3]=255;
  }
  area=n==0?"":" · 差异范围 x="+left+"–"+right+"，y="+top+"–"+bottom;
  var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(BitmapSource.Create(r.Width,r.Height,96,96,PixelFormats.Bgra32,null,y,r.Width*4)));
  using(var output=File.Create(file))png.Save(output);return n;
 }
 bool CheckRule(Rule r,string answer,string folder,string dir,out string report){
  if(PlainRule(r.Type))return CheckPlain(r,answer,out report);
  if(r.Type=="@计算"){
   string val=answer.Trim();
   if(r.Label!=""){
    var lines=Regex.Matches(val,@"(?m)^[ \t]*"+Regex.Escape(r.Label)+@"[ \t]*[=:：][ \t]*([^\r\n]+)");
    val=lines.Count==1?lines[0].Groups[1].Value.Trim():"";
   }
   decimal n;bool match=Decimal.TryParse(val,NumberStyles.AllowLeadingSign|NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out n)&&r.Value==n;
   report=(r.Label==""?"数值":r.Label)+" · 独立计算 "+r.Value+"，交付 "+Cut(val,72);return match;
  }
  var file=Within(folder,r.Path);Need(File.Exists(file),"文件缺失 · "+r.Path);
  string text;
  if(r.Type=="@产物"){
   bool wrote=new FileInfo(file).Length>0&&Pin(file)!=r.Hash;
   report=r.Path+(wrote?" · 文件已更新":" · 未产生新内容");return wrote;
  }
  if(r.Type=="@构建")return BuildProject(r,folder,file,out report);
  if(r.Type=="@测试"){
   Need(Pin(file)==r.Hash,"测试文件已变化，暂停执行。");
   int code=LaunchCheck(FindTool(true),folder,new[]{"--test","--test-reporter=tap",file},out text);
   var m=Regex.Match(text,@"(?m)^# pass (\d+)");
   var tests=Regex.Matches(text,@"(?m)^# Subtest: (.+)$").Cast<Match>().Select(x=>x.Groups[1].Value.Trim().Replace(@"\\",@"\").Replace('/','\\')).ToArray();
   bool empty=tests.Length==0||tests.All(t=>new[]{file,r.Path.Replace('/','\\'),Path.GetFileName(file)}.Contains(t,StringComparer.OrdinalIgnoreCase));
   bool ok=!empty&&code==0&&m.Success&&m.Groups[1].Value!="0"&&Regex.IsMatch(text,@"(?m)^# fail 0\s*$")&&!Regex.IsMatch(text,@"(?m)^# (skipped|todo|cancelled) [1-9]");
   var failures=Regex.Matches(text,@"(?m)^ *not ok [^\r\n]+").Cast<Match>().Select(x=>Cut(x.Value,120)).Take(5);
   report=r.Path+" · 退出码 "+code+(empty?"，未检测到实际测试用例":"，通过 "+(m.Success?m.Groups[1].Value:"未知")+" 项 "+String.Join(" ",failures));
   return ok;
  }
  var reference=Within(folder,r.Ref);Need(Pin(reference)==r.Hash,"参考图已改变，暂停比对。");
  Directory.CreateDirectory(dir);string shot=Path.Combine(dir,"actual.png"),diff=Path.Combine(dir,"diff.png");
  // Chromium can crop a minimum-width desktop layout when asked for a phone-size window.
  string page=file;
  if(r.Width<800){
   page=Path.Combine(dir,"viewport.html");
   File.WriteAllText(page,"<!doctype html><meta charset=utf-8><style>body{margin:0}iframe{border:0;display:block}</style><iframe width='"+r.Width+"' height='"+r.Height+"' src='"+SecurityElement.Escape(new Uri(file).AbsoluteUri)+"'></iframe>");
  }
  var profile=Path.Combine(Path.GetTempPath(),"FolioWeb-"+Guid.NewGuid().ToString("N"));
  int status;
  try{status=LaunchCheck(FindTool(false),folder,new[]{"--headless=new","--no-first-run","--no-default-browser-check","--disable-background-networking","--disable-extensions","--disable-sync","--force-device-scale-factor=1","--hide-scrollbars","--user-data-dir="+profile,"--window-size="+Math.Max(800,r.Width)+","+r.Height,"--virtual-time-budget=2200","--screenshot="+shot,new Uri(page).AbsoluteUri},out text);}
  finally{
   if(page!=file&&File.Exists(page))File.Delete(page);
   try{
    var info=new DirectoryInfo(profile);
    if(info.Exists&&info.Parent.FullName.TrimEnd('\\')==Path.GetFullPath(Path.GetTempPath()).TrimEnd('\\')&&(info.Attributes&FileAttributes.ReparsePoint)==0)info.Delete(true);
   }catch(IOException){}catch(UnauthorizedAccessException){}
  }
  Need(status==0&&File.Exists(shot),"本机浏览器没有生成截图");
  if(r.Width<800){
   BitmapSource frame;
   using(var input=File.OpenRead(shot))frame=new PngBitmapDecoder(input,BitmapCreateOptions.None,BitmapCacheOption.OnLoad).Frames[0];
   Need(frame.PixelWidth==800&&frame.PixelHeight==r.Height,"浏览器视口不符");
   var crop=new PngBitmapEncoder();crop.Frames.Add(BitmapFrame.Create(new CroppedBitmap(frame,new Int32Rect(0,0,r.Width,r.Height))));
   using(var output=File.Create(shot))crop.Save(output);
  }
  string area;decimal ratio=100m*Diff(reference,shot,r,diff,out area)/(r.Width*r.Height);
  report=r.Path+" · "+r.Width+"×"+r.Height+" · 差异 "+ratio.ToString("0.000")+"%，上限 "+r.Value+"%"+area+"\n截图 "+shot+"\n差异图 "+diff;
  return ratio<=r.Value;
 }
 sealed class GateResult{public string Message;public bool Passed;public Exception Failure;}
 Task<GateResult> OneGate(Rule rule,string answer,string folder,int index){
  string dir=Path.Combine(testing?root:local,"evidence",run.Id,run.Events.Count+"-"+index);
  return Task.Run(()=>{
   var outcome=new GateResult();var clock=Stopwatch.StartNew();
   try{CheckStop();outcome.Passed=CheckRule(rule,answer,folder,dir,out outcome.Message);}
   catch(Exception ex){outcome.Failure=ex;outcome.Message=ex.Message;}
   outcome.Message+=" · "+clock.Elapsed.TotalSeconds.ToString("0.00")+" 秒";return outcome;
  });
 }
 // Only independent viewport checks can overlap. A test script is always a barrier.
 static bool ParallelViews(Rule one,Rule two){
  return one.Type=="@网页"&&two.Type=="@网页"&&one.Path==two.Path&&
   (one.Width!=two.Width||one.Height!=two.Height)&&
   (one.Width*one.Height+two.Width*two.Height)<=4200000;
 }
 async Task<string> LocalGate(Entry candidate){
  if(WantsJson(run)&&!localChecks.Any(x=>x.Type=="@JSON")){
   string first=run.Goal.Split('\n')[0];
   string expected=Regex.IsMatch(first,@"(?i)JSON\s*对象")?"对象":Regex.IsMatch(first,@"(?i)JSON\s*数组")?"数组":"任意";
   localChecks.Add(new Rule{Type="@JSON",Label=expected});
  }
  if(localChecks.Count==0)return "";
  var failed=new List<string>();string folder=scope==null?null:scope.Folder;
  for(int i=0;i<localChecks.Count;){
   CheckStop();var a=localChecks[i];int first=++i;
   var jobs=new List<Task<GateResult>>{OneGate(a,candidate.Detail,folder,first)};
   if(i<localChecks.Count&&ParallelViews(a,localChecks[i])){
    jobs.Add(OneGate(localChecks[i],candidate.Detail,folder,i+1));i++;
   }
   var outcomes=await Task.WhenAll(jobs);CheckStop();
   foreach(var x in outcomes){
    run.Checks+=(x.Failure!=null?"未完成 · ":x.Passed?"通过 · ":"失败 · ")+x.Message+"\n";
    if(!x.Passed)failed.Add(x.Message);
   }
   changed();
   var error=outcomes.FirstOrDefault(x=>x.Failure!=null);
   if(error!=null)throw error.Failure;
   if(a.Type=="@构建"&&!outcomes[0].Passed&&i<localChecks.Count){run.Checks+="构建未通过，未运行后续检查。\n";break;}
  }
  return String.Join("\n",failed);
 }
}
