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
 // A seat identifies a responsibility, not a vendor. The same owner session spans implementation and delivery.
 const string OwnerSeat="owner",Research="research",Judge="judge",Review="review",DirectSeat="direct";
 sealed class Phase {
  public readonly string Name,Seat,Hint;
  public Phase(string name,string seat,string hint){Name=name;Seat=seat;Hint=hint;}
 }
 sealed class Recipe {
  public string Id,Title,Level,Example,Intro;
  public Phase[] Phases;
  public int Delivery;
  public int Max(bool expert,bool repair){return Phases.Length+(Id==Standard&&expert?1:0)+(Id!=Quick&&repair?2:0);}
  public string[] Roles(bool expert){
   return Phases.Select(x=>x.Seat).Concat(Id==Standard&&expert?new[]{Judge}:new string[0]).Distinct().ToArray();
  }
 }
 static readonly Recipe[] recipes={
  new Recipe{Id=Quick,Level="简单",Title="快速直达",Example="翻译、问答、局部修改",Intro="选一个模型，一次完成。适合范围清晰的小任务。",Delivery=0,Phases=new[]{
   new Phase("直接交付",DirectSeat,"由一个模型完成全部工作。没有额外审查、裁决或自动返工。")}},
  new Recipe{Id=Standard,Level="中等",Title="分阶段验收",Example="材料整理、报告、功能开发",Intro="把需求拆成可验证的步骤，逐项审查后再交付。",Delivery=4,Phases=new[]{
   new Phase("定义拆分",OwnerSeat,"明确交付物与验收清单，划分整理任务。此会话继续负责攻关和定稿。"),
   new Phase("材料整理",Research,"按编号批量整理材料，区分事实、引文和未知项，标出需要判断的矛盾。"),
   new Phase("难点攻关",OwnerSeat,"回到规划会话，结合已核对的材料给出候选稿和验证证据。"),
   new Phase("独立审查",Review,"新会话对照原始目标和验收清单核查证据。缺项、未知或失败会阻止交付。"),
   new Phase("定稿交付",OwnerSeat,"原执行会话按通过的候选稿交付，不再更改文件。")}},
  new Recipe{Id=Complex,Level="复杂",Title="方案攻坚",Example="方案取舍、迁移、疑难排错",Intro="比较两条路径的成本与风险，裁决后再实施和验证。",Delivery=3,Phases=new[]{
   new Phase("提出双案",OwnerSeat,"只读调研，提出两条实质不同的路径和共同验收标准。后续由此会话实施。"),
   new Phase("寻找反例",Research,"针对每个方案找出可复现的失败场景和具体的检查方法。"),
   new Phase("方案裁决",Judge,"综合依据、成本和反例选定一个方案。证据不足时可以否决两案。"),
   new Phase("执行方案",OwnerSeat,"原会话只实施选定的方案，逐条提交验证证据。"),
   new Phase("独立验证",Review,"由新会话核查实际产物、选定方案的反例和附加约束，通过后直接交付。")}}
 };
 static Recipe FlowFor(string m){return recipes.First(x=>x.Id==m);}
 static string SeatName(string seat){
  return seat==DirectSeat?"直接交付":seat==OwnerSeat?"规划与执行":seat==Research?"材料与反例":seat==Judge?"裁决":"独立审查";
 }
 public sealed class Binding {
  public string Seat,Key,Label,Model,Effort,ProviderId;
  public bool TextOnly;
 }
 sealed class ExtraAgent {
  public string Key,Label,Agent,Model,Effort,BaseUrl,Token;
  public bool Http;
 }
 List<ExtraAgent> extensions=new List<ExtraAgent>();
 Dictionary<string,string> assigned=new Dictionary<string,string>();
 string engineWarning="";
 static int Builtin(string id){return Array.IndexOf(ids,id);}
 static string DefaultKey(string seat){
  return seat==DirectSeat||seat==Research?ids[1]:seat==Judge?ids[2]:ids[0];
 }
 static string ShortName(Entry e){return String.IsNullOrEmpty(e.AgentName)?(e.Model>=0&&e.Model<names.Length?names[e.Model]:"扩展模型"):e.AgentName;}
 string ActorKey(string kind,string seat){
  string key;return assigned.TryGetValue(kind+"/"+seat,out key)?key:DefaultKey(seat);
 }
 Binding Resolve(string kind,string seat,string key){
  int j=Builtin(key);
  if(j>=0)return new Binding{Key=key,Label=names[j],Seat=seat,ProviderId=ModuleHash(profiles[j].Endpoint),Model=profiles[j].Model,Effort=profiles[j].Effort(kind)};
  var x=extensions.FirstOrDefault(c=>c.Key==key);
  Need(x!=null,"未找到「"+SeatName(seat)+"」的模型，请重新指定。");
  return new Binding{Key=key,Label=x.Label,Seat=seat,ProviderId=ModuleHash((x.Http?x.BaseUrl:x.Agent)??""),Model=x.Model,Effort=x.Effort,TextOnly=x.Http};
 }
 Binding[] SnapshotFor(string kind,bool expert){
  return FlowFor(kind).Roles(expert).Select(seat=>Resolve(kind,seat,ActorKey(kind,seat))).ToArray();
 }
 static Binding Who(Record r,string seat){
  if(r.Team!=null)return r.Team.First(x=>x.Seat==seat);
  string key=seat==DirectSeat&&r.UseCodex?ids[0]:DefaultKey(seat);
  return new Binding{Key=key,Seat=seat,Label=names[Builtin(key)],Model="",Effort=""};
 }
 static bool TextEligible(string seat){return seat==DirectSeat||seat==Research||seat==Judge;}
 static string Preflight(Record r){
  if(LocalCommand(r)){try{CheckInput(r);return "";}catch(Exception ex){return ex.Message;}}
  if(FastJob(r)!=null)return "";
  if(r.Team==null)return "";
  foreach(var actor in r.Team.Where(x=>x.TextOnly)){
   if(!TextEligible(actor.Seat))return "此阶段需要具备工作区访问能力的 Orca 模型。";
   if(r.Files.Length>0)return actor.Label+" 只接收文字。请切换为 Orca 模型后再使用附件。";
  }
  return "";
 }
 static string TeamSummary(Record r){
  if(LocalCommand(r))return "本机运行项目构建或 Node 测试，零模型调用。";
  var paper=PaperFor(r);if(paper!=null)return paper.Info;
  var plan=PlanFor(r);if(plan!=null)return plan.Description(r);
  var batch=FastJob(r);if(batch!=null)return batch.Describe()+(batch.Planned?" 主模型："+Who(r,OwnerSeat).Label:"");
  if(r.Team==null)return ModeName(Kind(r));
  return Strategy(r)+(FastText(r,null)?" · 文字直连":"")+(r.Adaptive?" · 上限 "+r.Limit+" 次":"")+"\n"+String.Join("\n",r.Team.Select(b=>(r.Adaptive?SeatTitle(b.Seat):SeatName(b.Seat))+"  ·  "+b.Label+
   (String.IsNullOrEmpty(b.Model)?"":"   /   "+ShortId(b.Model))+(String.IsNullOrEmpty(b.Effort)?"":"   /   "+LevelName(b.Effort))+
   (b.TextOnly?"   /   仅文本":"")));
 }
 static string[] AgentArgs(string id,string ws,string model,string level){
  var args=new List<string>{"agent","launch","--agent",id,"--worktree","id:"+ws,"--surface","chat"};
  if(!String.IsNullOrEmpty(model)){args.Add("--model");args.Add(model);}
  if(!String.IsNullOrEmpty(level)){Need(!String.IsNullOrEmpty(model),"指定思考强度需要先选定模型。");args.Add("--effort");args.Add(level);}
  return args.ToArray();
 }
 // Providers implement one session contract. No credentials belong in a Binding, Record or Entry.
 interface IAgentChannel {
  string Open();
  string Send(string session,string prompt);
 }
 class OrcaChannel:IAgentChannel {
  public Blackboard App;public Binding Actor;public string Agent;
  public string Open(){return App.Launch(Agent,Actor,App.workspaceId);}
  public string Send(string session,string prompt){return App.Turn(Agent,session,prompt);}
 }
 IAgentChannel Channel(Binding actor){
  int index=Builtin(actor.Key);
  var extra=index<0?extensions.First(x=>x.Key==actor.Key):null;
  Need(extra==null||!extra.Http,"文本渠道配置错误。");
  Need(testing||!LocalSpace(scope),"当前模型需要 Orca 工作区。请连接兼容 API 或切换工作区。");
  return new OrcaChannel{App=this,Actor=actor,Agent=extra==null?actor.Key:extra.Agent};
 }
 static long Clock(){return DateTime.UtcNow.Ticks;}
 static long Duration(long from,long end){
  return from<=0?0:Math.Max(0,((end>0?end:Clock())-from)/TimeSpan.TicksPerSecond);
 }
 static string Elapsed(long s){
  return s<60?s+" 秒":s<3600?s/60+" 分 "+(s%60).ToString("00")+" 秒":s/3600+" 时 "+(s/60%60)+" 分";
 }
 static string StepSeat(string kind,int index){return FlowFor(kind).Phases[index].Seat;}
 async Task<Entry> Ask(int step,string title,string prompt,string reuse=null,bool dispute=false,string role=null){
  CheckStop();
  string kind=Kind(run);
  string seat=role??(dispute?Judge:StepSeat(kind,step));
  var actor=Who(run,seat);
  if(step>0)Need(run.Events.Count>0&&run.Events.Last().Raw!=null,"上一步没有完整交付，已拦截后续调用。");
  Need(!dispute||kind==Standard&&run.Expert&&!run.Events.Any(x=>x.Seat==Judge),"裁决超出本次任务范围。");
  Need(run.Events.Count<(run.Adaptive?run.Limit:FlowFor(kind).Max(run.Expert,run.Repair)),"已到本次调用上限。");
  Need(prompt.Length<=30000,"交接材料超出单轮容量。已保留前序产物，未截断发送。");
  if(reuse!=null)Need(run.Events.Any(x=>x.Session==reuse&&x.AgentKey==actor.Key&&x.Seat==seat&&x.Raw!=null),"上下文不属于该阶段，已阻止交接。");
  int k=Builtin(actor.Key);
  run.Step=step;run.Active=k;
  var entry=new Entry{Step=step,Model=k,Name=title,Seat=seat,AgentName=actor.Label,AgentKey=actor.Key,
   Session=reuse,RequestedModel=actor.Model,RequestedEffort=actor.Effort,Started=Clock(),Phase=reuse==null?"建立会话":"准备交接"};
  run.Events.Add(entry);changed();
  try{
   var timer=System.Diagnostics.Stopwatch.StartNew();
   if(ConnectionFor(actor)!=null||testing&&actor.Key=="codex"&&TextAllowed&&FastText(run,FastJob(run))){
    await DirectTurn(entry,actor,prompt);
    if(kind==Quick)Note(run,"API 请求至完整回复 "+timer.ElapsedMilliseconds+" ms（含网络与生成）");
    return entry;
   }
   var ch=Channel(actor);
   if(reuse==null){
    entry.Session=await Task.Run(()=>ch.Open());
    Need(!run.Events.Any(x=>x!=entry&&x.Session==entry.Session),"Orca 返回了重复会话，已停止交接。");
   }
   long opened=timer.ElapsedMilliseconds;
   CheckStop();entry.Phase="等待回复";entry.Dispatched=true;changed();
   entry.Raw=await Task.Run(()=>ch.Send(entry.Session,prompt));
   if(kind==Quick&&ch is OrcaChannel)Note(run,"Orca 建立会话 "+opened+" ms · 发送至读取完整回复 "+(timer.ElapsedMilliseconds-opened)+" ms");
   CheckStop();entry.Detail=Plain(entry.Raw);entry.Phase="回复完成";
   return entry;
  }finally{
   entry.Finished=Clock();if(entry.Raw==null)entry.Phase=stopped?"已停止":"请求未完成";
  }
 }
 TaskCompletionSource<bool> approval;
 async Task Checkpoint(string content){
  if(!run.Confirm)return;
  CheckStop();
  run.Gate=content;run.State="等待确认";run.Active=-1;
  approval=new TaskCompletionSource<bool>();changed();
  try{if(!await approval.Task)throw new OperationCanceledException();CheckStop();run.State="执行中";}
  finally{approval=null;run.Gate="";}
 }
 void Halt(){
  stopped=true;var gate=approval;
  if(gate!=null)gate.TrySetResult(false);
  else {lock(httpRequests)foreach(var req in httpRequests)try{req.Abort();}catch{}Display();}
 }
}
