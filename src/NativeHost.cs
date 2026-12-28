using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Diagnostics;
using System.Collections.Generic;
using System.Threading.Tasks;
partial class Blackboard {
 Process server;
 string serverDir,serverExe;
 int sequence;
 Task<string> nextPacket;
 readonly HashSet<string> threads=new HashSet<string>();
 void CloseServer(){
  var p=server;server=null;nextPacket=null;threads.Clear();
  if(p==null)return;
  try{p.StandardInput.Close();if(!p.WaitForExit(900))p.Kill();}catch{try{p.Kill();}catch{}}
  p.Dispose();
 }
 void SendPacket(object obj){
  var data=Encoding.UTF8.GetBytes(Json().Serialize(obj)+"\n");
  var stream=server.StandardInput.BaseStream;stream.Write(data,0,data.Length);stream.Flush();
 }
 object Receive(Stopwatch timer,int seconds){
  while(true){
   CheckStop();
   Need(timer.Elapsed.TotalSeconds<seconds,"Codex 等待超时，已断开，未重发。");
   if(!nextPacket.Wait(120))continue;
   string line=nextPacket.Result;
   Need(line!=null&&line.Length<=16000000,"Codex 服务中断或响应超限，未重发。");
   nextPacket=server.StandardOutput.ReadLineAsync();
   object msg=Json().DeserializeObject(line);
   if(S(msg,"id")!=null&&F(msg,"method")!=""){
    SendPacket(new{id=S(msg,"id"),error=new{code=-32601,message="Interactive requests are unavailable in Folio."}});
    continue;
   }
   return msg;
  }
 }
 object Rpc(string method,object input){
  int id=++sequence;
  SendPacket(new{id,method,@params=input});
  var timer=Stopwatch.StartNew();
  while(true){
   var r=Receive(timer,60);
   if(F(r,"id")!=id.ToString())continue;
   Need(S(r,"error")==null&&S(r,"result")!=null,"Codex "+method+" 未成功，请检查版本、登录与项目权限。未重发。");
   return S(r,"result");
  }
 }
 bool ConnectServer(string dir){
  if(server!=null&&!server.HasExited&&String.Equals(serverDir,dir,StringComparison.OrdinalIgnoreCase))return false;
  CloseServer();
  if(String.IsNullOrEmpty(serverExe)||!File.Exists(serverExe))serverExe=CodexPath();
  var si=new ProcessStartInfo(serverExe,"app-server --listen stdio://"){
    WorkingDirectory=dir,CreateNoWindow=true,UseShellExecute=false,RedirectStandardInput=true,
    RedirectStandardError=true,RedirectStandardOutput=true,StandardOutputEncoding=Encoding.UTF8};
  server=Process.Start(si);serverDir=dir;server.BeginErrorReadLine();
  nextPacket=server.StandardOutput.ReadLineAsync();
  Rpc("initialize",new{clientInfo=new{name="folio_desktop",title="Folio",version="1.0.0"},capabilities=new{experimentalApi=false}});
  SendPacket(new{method="initialized",@params=new{}});
  return true;
 }
 static object[] AgentInput(Record r,Entry e,string prompt){
  var parts=new List<object>{new{type="text",text=prompt,text_elements=new object[0]}};
  if(r!=null&&r.AddedFiles!=null&&(e.Seat==OwnerSeat||r.FileChat&&e.Seat==DirectSeat)&&r.Events.FirstOrDefault(x=>x.Seat==e.Seat)==e)
   foreach(var file in r.AddedFiles.Where(InlinePicture))parts.Add(new{type="localImage",path=file});
  return parts.ToArray();
 }
 string ServerTurn(Entry e,Binding actor,string prompt){
  var clock=Stopwatch.StartNew();
  try{
   CheckStop();var dir=Path.GetFullPath(run!=null&&run.OutputDir!=null?run.OutputDir:scope.Folder);
   bool cold=ConnectServer(dir);long start=clock.ElapsedMilliseconds;
   bool resume=e.Session!=null;
   if(!resume||!threads.Contains(e.Session)){
    var cfg=new Dictionary<string,object>{{"cwd",dir},{"sandbox",e.Seat==Review||e.Seat==DirectSeat?"read-only":"workspace-write"},{"approvalPolicy","never"}};
    if(!String.IsNullOrEmpty(actor.Model))cfg["model"]=actor.Model;
    if(resume)cfg["threadId"]=e.Session;
    var reply=Rpc(resume?"thread/resume":"thread/start",cfg);
    string id=F(S(reply,"thread"),"id");
    Need(id!=""&&(resume?e.Session==id:!threads.Contains(id)),"Codex 会话不匹配。");
    e.Session=id;threads.Add(id);e.UsedModel=F(reply,"model");
   }
   var input=new Dictionary<string,object>{{"threadId",e.Session},{"input",AgentInput(run,e,prompt)}};
   if(!String.IsNullOrEmpty(actor.Effort))input["effort"]=actor.Effort;
   if(!String.IsNullOrEmpty(actor.Model))input["model"]=actor.Model;
   CheckStop();
   var turn=F(S(Rpc("turn/start",input),"turn"),"id");
   Need(turn!="","Codex 未返回本轮编号。");
   long prepared=clock.ElapsedMilliseconds,first=-1;
   string answer=null;
   var timer=Stopwatch.StartNew();
   while(true){
    var msg=Receive(timer,2700);var p=S(msg,"params");
    if(F(p,"threadId")!=e.Session)continue;
    var method=F(msg,"method");var item=S(p,"item");
    if(method=="turn/completed"){
     var result=S(p,"turn");if(F(result,"id")!=turn)continue;
     Need(F(result,"status")=="completed"&&!String.IsNullOrWhiteSpace(answer),"Codex 未返回完整交付，已暂停，未重发。");
     e.Timing="Codex "+(cold?"启动":"复用")+" "+start+" ms · "+(resume?"续接":"建会话")+" "+(prepared-start)+" ms · 执行 "+(clock.ElapsedMilliseconds-prepared)+" ms"+(first<0?"":"（首段文字 "+first+" ms）");
     return answer;
    }
    if(F(p,"turnId")!=turn)continue;
    if(method=="thread/tokenUsage/updated"){
     var usage=S(S(p,"tokenUsage"),"last");
     Int32.TryParse(F(usage,"inputTokens"),out e.InputTokens);
     Int32.TryParse(F(usage,"outputTokens"),out e.OutputTokens);
    }
    if(method=="item/agentMessage/delta"&&first<0)first=clock.ElapsedMilliseconds-prepared;
    if(method=="item/completed"&&F(item,"type")=="agentMessage"&&F(item,"phase")!="commentary")answer=F(item,"text");
   }
  }catch{CloseServer();throw;}
 }
 void ReleaseThreads(){
  if(server==null)return;
  try{
   foreach(string id in threads)SendPacket(new{id=++sequence,method="thread/unsubscribe",@params=new{threadId=id}});
   threads.Clear();
  }catch{CloseServer();}
 }
}