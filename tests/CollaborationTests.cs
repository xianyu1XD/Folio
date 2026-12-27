using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Controls;

partial class Blackboard {
 // Exercise the production scheduler with deterministic replies at the transport boundary.
 // The sample times in the rendered view measure the harness, never a live model.
 async Task TestCollaboration(List<string> report){
  const string goal="离线编辑的笔记，重新联网后如何避免覆盖他人的修改？\n只用题内材料。甲离线修改第 12 版时，乙已在线保存第 13 版。两份内容都要保留。比较自动合并与冲突副本，给出推荐方案和验收条件。";
  const string question="甲从第 12 版离线编辑，乙已保存第 13 版。请找出自动合并会丢字的反例。";
  const string evidence="两人在同一行分别改了金额。以最后一次写入为准会丢掉乙的数字。";
  const string conflict="两人修改同一行，自动合并可能丢掉乙的数字。优先无感同步，还是保留冲突副本？要求两份内容都在。";
  const string decision="优先保留冲突副本。旧版本写入必须由服务端原子拒绝。";
  const string result="保留冲突副本\n\n甲提交时携带基准版本 12。服务端只在当前版本也为 12 时原子更新。现在服务端已是第 13 版，写入被拒绝。\n\n保留乙的第 13 版，将甲的内容另存为冲突副本。让用户对照两份内容后再决定如何合并。\n\n验收条件\n分别读取两个版本，核对同一行中甲、乙填写的两个金额都能找回。";
  const string proof="基准版本与服务端版本不一致，原子条件写入不会覆盖第 13 版。甲的文本保存在副本中。";
  Func<string,string,string> status=(text,token)=>text+"\nFOLIO_STATUS: "+token;
  stopped=reading=busy=false;files.Clear();records.Clear();criteria.Clear();editor.Clear();
  profiles=Defaults();assigned.Clear();journal=new Journal();localChecks.Clear();
  scope=FolderSpace(root);scope.Name="协作示例 · 模拟回复";scopes=new[]{scope};
  for(int i=0;i<3;i++)profiles[i]=new Profile{Endpoint="http://127.0.0.1:1/v1",Model=ids[i]+"-fixture"};
  Modes(Complex);Q<CheckBox>("adaptive").IsChecked=true;Connection();
  try{
   foreach(string route in new[]{"direct","research","judge","both","over","unknown"}){
    reading=false;records.Clear();Display();editor.Text=goal;
    bool both=route=="both",research=both||route=="research",judge=both||route=="judge";
    Q<Slider>("cap").Value=both?6:4;
    var expected=new List<string>{"codex"};
    var answers=new Queue<string>();
    if(research||route=="over"){
     answers.Enqueue(status(question,"RESEARCH"));answers.Enqueue(status(evidence,"READY"));
     expected.AddRange(new[]{"dsh","codex"});
    }
    if(judge||route=="over"){
     answers.Enqueue(status(conflict,"JUDGE"));
     if(route!="over"){
      answers.Enqueue(status(decision,"READY"));expected.AddRange(new[]{"claude","codex"});
     }
    }
    if(route!="over"){
     answers.Enqueue(status(result,"READY"));answers.Enqueue(status(proof,route=="unknown"?"UNKNOWN":"PASS"));
     expected.Add("codex");
    }
    var turns=new List<string[]>();
    fakeText=a=>{
     turns.Add((string[])a.Clone());
     return new Dictionary<string,object>{{"sent",true},{"text",answers.Dequeue()},{"actual","fixture"}};
    };
    await Begin();
    var events=run.Events;
    Need(events.Count==expected.Count&&answers.Count==0&&turns.Count==expected.Count&&events.Select(e=>e.AgentKey).SequenceEqual(expected),"dispatch "+route+" "+run.Error);
    Need(events.All(e=>e.Dispatched)&&events.Count<=run.Limit&&turns[0][0].Contains(goal),"input "+route);
    if(route=="over"||route=="unknown"){
     Need(run.State=="已暂停"&&Result(run)==""&&run.Error.Contains(route=="over"?"剩余预算":"复核缺少证据"),"unsafe delivery "+route);
     report.Add("协作拦截 · "+(route=="over"?"剩余预算不足，拒绝二次转交":"复核给出 UNKNOWN，暂停交付"));continue;
    }
    Need(run.State=="已完成"&&Result(run)==result,"delivery "+route+" "+run.Error);
    int owner=0;
    if(research){
     Need(turns[1].Length==1&&turns[1][0].Contains(question)&&!turns[1][0].Contains(goal),"research payload");
     Need(turns[2].Last().Contains(evidence),"missing counterexample");owner=2;
    }
    if(judge){
     Need(turns[owner+1].Length==1&&turns[owner+1][0].Contains(conflict)&&!turns[owner+1][0].Contains(goal),"judge payload");
     owner+=2;Need(turns[owner].Last().Contains(decision),"missing decision");
    }
    Need(events[owner].Session==events[0].Session&&turns[owner].Length==owner+1,"lost owner context");
    Need(events.Last().Session!=events[0].Session&&events.Last().Seat==Review&&turns.Last().Length==1&&turns.Last()[0].Contains(result)&&turns.Last()[0].Contains(goal),"review isolation");
    report.Add("按需协作 · "+String.Join(" → ",events.Select(x=>x.AgentName))+" · "+events.Count+" 次模拟请求");
    if(both){SelectTab(1);expanded.Add(1);expanded.Add(3);PaintReader(false);Render("Collaboration",1312,902);}
   }
  }finally{
   fakeText=null;profiles=Defaults();reading=false;editor.Clear();records.Clear();Modes(Standard);Display();
  }
 }
}
