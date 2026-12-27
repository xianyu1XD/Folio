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
 static readonly string cli=TrustedPath("FOLIO_ORCA",IOPath.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Programs\orca\resources\bin\orca.exe"));
 static readonly string[] ids={"codex","dsh","claude"};
 static readonly string[] names={"Codex","DeepSeek","Claude"};
 static readonly string root=AppDomain.CurrentDomain.BaseDirectory;
 static Func<string[],object> mock=null;
 class Workspace {public string Id,Name,Folder;}
 T Q<T>(string key){return (T)w.FindName(key);}
 static Brush B(string s){return (Brush)new BrushConverter().ConvertFromString(s);}
 static string F(object o,string k){var d=o as IDictionary<string,object>;return d!=null&&d.ContainsKey(k)?Convert.ToString(d[k]):"";}
 static object S(object o,string k){var d=o as IDictionary<string,object>;return d!=null&&d.ContainsKey(k)?d[k]:null;}
 static void Need(bool b,string m){if(!b)throw new Exception(m);}
 static string Quote(string s){s=s??"";return "\""+Regex.Replace(s,"(\\\\*)\"",m=>new string('\\',2*m.Groups[1].Length+1)+"\"")+new string('\\',s.Length-s.TrimEnd('\\').Length)+"\"";}
 static string Marker(string s,string key){var m=Regex.Match(s??"",@"(?mi)^\s*"+Regex.Escape(key)+@"\s*:\s*([A-Z_]+)\s*$");return m.Success?m.Groups[1].Value:"";}
 static string Plain(string s){return String.Join("\n",(s??"").Replace("\r\n","\n").Split('\n').Where(x=>!Regex.IsMatch(x,@"(?mi)^\s*FOLIO_[A-Z_]+\s*:")).ToArray()).Trim();}

 static JavaScriptSerializer Json(){return new JavaScriptSerializer{MaxJsonLength=16777216,RecursionLimit=60};}
 static string Cut(string text,int n){return text.Length<=n?text:text.Substring(0,n)+"…";}
 static object Call(params string[] args){
  if(mock!=null)return mock(args);
  string op=args[0]+" "+args[1];
  // Supply all three handles even in a GUI process. Never invoke a shell with model text.
  string line=String.Join(" ",args.Select(Quote))+" --environment local --json";
  Need(line.Length+cli.Length<32760&&line.IndexOf('\0')<0,op+" 参数过长或含空字符。请把长材料放进附件。");
  var si=new ProcessStartInfo(cli,line){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=root,
    RedirectStandardInput=true,RedirectStandardError=true,RedirectStandardOutput=true,
    StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8};
  using(var p=Process.Start(si)){
   p.StandardInput.Close();
   var stdout=p.StandardOutput.ReadToEndAsync();var stderr=p.StandardError.ReadToEndAsync();
   if(!p.WaitForExit(45000)){try{p.Kill();}catch{}throw new Exception(op+" 超时，未重发。");}
   Need(Task.WaitAll(new Task[]{stdout,stderr},5000),op+" 输出流未关闭。");
   string raw=stdout.Result.Trim();
   Need(raw.Length>0,op+" 没有返回数据。"+Cut(stderr.Result.Trim(),240));
   object envelope;
   try{envelope=Json().DeserializeObject(raw);}catch{throw new Exception(op+" 返回内容无法解析。");}
   var result=S(envelope,"result");
   Need(Object.Equals(S(envelope,"ok"),true)&&result!=null,op+" 失败 · "+Cut(F(S(envelope,"error"),"message"),360));
   Need(p.ExitCode==0||(op=="agent wait"&&p.ExitCode==2&&F(result,"status")=="timed_out"),op+" 退出码 "+p.ExitCode);
   return result;
  }
 }
 static Workspace[] GetWorkspaces(){
  var rows=S(Call("worktree","list"),"worktrees") as object[];
  Need(rows!=null,"未返回工作区列表");
  return rows.Where(x=>F(x,"hostId")=="local"&&F(x,"isArchived")!="True"&&Directory.Exists(F(x,"path"))&&F(x,"id")!="")
   .Select(x=>new Workspace{Id=F(x,"id"),Name=F(x,"displayName"),Folder=F(x,"path")}).ToArray();
 }
 static string Normalize(string s){return s.Replace("\r\n","\n").Trim();}
 void CheckStop(){if(stopped)throw new OperationCanceledException();}
 string Launch(string agent,Binding actor,string ws){
  CheckStop();
  object data=Call(AgentArgs(agent,ws,actor.Model,actor.Effort));
  object outcome=S(data,"outcome");
  Need(F(data,"worktreeId")==ws&&F(outcome,"kind")=="structured"&&F(outcome,"sessionId")!="",
       actor.Label+" 未建立对应的聊天会话。"+F(S(data,"receipt"),"detail"));
  return F(outcome,"sessionId");
 }
 string Turn(string agent,string sid,string prompt){
  CheckStop();
  string ticket="orca_session_id:"+sid;
  object sent=Call("agent","send","--id",ticket,"--text",prompt);
  object receipt=S(sent,"receipt");string req=F(receipt,"requestId");
  Need(F(sent,"status")=="accepted"&&F(receipt,"orcaSessionId")==sid&&req!="","发送回执无法确认，请在 Orca 查看该会话。");
  var clock=Stopwatch.StartNew();
  while(true){
   CheckStop();Need(clock.Elapsed.TotalMinutes<30,"等待已达 30 分钟。Orca 中的会话可能仍在工作。");
   var wait=Call("agent","wait",req,"--timeout","6");string status=F(wait,"status");
   Need(F(wait,"requestId")==req&&F(wait,"orcaSessionId")==sid,"等待回执与当前会话不符。");
   if(status=="timed_out"||status=="working")continue;
   Need(status=="done"&&F(wait,"turn")=="own"&&F(wait,"outcome")=="success",
    "本轮未成功单独完成 · "+status+" "+F(wait,"turn")+" "+F(wait,"outcome")+"。请检查 Orca。");
   break;
  }
  CheckStop();
  // A completed receipt can arrive just before its transcript. Read again only;
  // never issue another launch or send to compensate for a delayed history write.
  for(int attempt=0;attempt<3;attempt++){
   if(attempt>0)System.Threading.Thread.Sleep(220*attempt);
   CheckStop();
   var read=Call("agent","read",ticket,"--limit","100");
   Need(F(read,"orcaSessionId")==sid&&F(read,"agent")==agent,"回复来源不属于当前模型和会话，已停止。");
   string state=F(read,"state");
   var entries=S(read,"entries") as object[];
   if(state=="working"||state=="running"||entries==null||entries.Length==0)continue;
   Need(state=="done","Orca 未确认本次执行成功。");
   int idx=Array.FindLastIndex(entries,x=>F(x,"role")=="user");
   if(idx<0)continue;
   Need(F(entries[idx],"shortened")!="True"&&Normalize(F(entries[idx],"text"))==Normalize(prompt),"历史记录已截短或本轮指令不匹配，暂停交接。");
   var last=entries.Skip(idx+1).LastOrDefault(x=>F(x,"role")=="assistant");
   if(last==null||Normalize(F(last,"text"))=="")continue;
   Need(F(last,"shortened")!="True","回复已被截短，未交给下一步。");
   return Normalize(F(last,"text"));
  }
  throw new Exception("Orca 已返回执行回执，但仍缺少本轮完整回复。已停止交接，没有重发任务。");
 }
}
