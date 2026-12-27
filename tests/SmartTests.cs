using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Controls;
partial class Blackboard {
 async Task TestSmart(List<string> log=null){
  bool unit=log==null;
  if(unit)log=new List<string>();
  testAnalytics=false;journal=new Journal();files.Clear();editor.Clear();criteria.Clear();records.Clear();profiles=Defaults();assigned.Clear();localChecks.Clear();
  stopped=busy=reading=false;changed=delegate{};
  scope=new Workspace{Id="dedicated",Name="tests",Folder=root};workspaceId=scope.Id;
  Modes(Standard);Q<CheckBox>("adaptive").IsChecked=true;Q<CheckBox>("fastText").IsChecked=true;Q<Slider>("cap").Value=3;
  mock=a=>{throw new Exception("unexpected Orca request");};
  Func<string,Record> draft=g=>{editor.Text=g;var r=Draft();r.Repair=false;r.Confirm=false;return r;};
  Action<Action> blocked=act=>{bool bad=false;try{act();}catch{bad=true;}Need(bad,"expected validation failure");};
  foreach(string invalid in new[]{"{\"a\":1,\"a\":2}","{\"k\":\"v\",\"\\u006b\":\"w\"}","[01]","[] false","[null,]","{a:1}","\"a\nb\"","[","-Infinity","[1,2,,3]"}){
   blocked(()=>new JsonLayout(invalid,true).Render());
  }
  var source="{\"a\":[null,true,false,3.00,1.2e-10,123456789012345678901234567890,\"a\\\"b\"]}";
  run=draft("格式化 JSON\n"+source);await Execute();
  Need(run.State=="已完成"&&new JsonLayout(Result(run),false).Render()==source,"JSON "+run.Error);
  log.Add("本机 JSON · 原数字无损、重名和转义重名拒绝、残缺语法拦截");
  run=draft("按行去重，保留原顺序\nA\na\nA\nB");await Execute();Need(Result(run)=="A\na\nB"&&run.Events.All(x=>!x.Dispatched),"lines");
  run=draft("计算：(120.5-12.5)*2.5/4");await Execute();Need(Result(run)=="67.5","decimal "+run.Error);
  Need(new RationalParser().Read("1/3*3")=="1"&&new RationalParser().Read("10/30")=="1/3"&&new RationalParser().Read("-3.5/4")=="-0.875","exact");
  run=draft("计算：100/0");await Execute();Need(run.State=="已暂停"&&run.Events.Count==0,"zero");
  Need(FastJob(draft("请解释计算：10+5"))==null,"intent");
  log.Add("本机算式与逐行处理 · 零调用、保序、除零和语义隔离");
  var rr=ReadChecks("@JSON 对象\n@行数 1\n@包含 有货\n@不含 缺货",null);
  foreach(var r in rr){string msg;Need(CheckPlain(r,"{\"a\":\"有货\"}",out msg),"contract "+msg);}
  string probe=Path.Combine(root,"probe-"+Guid.NewGuid().ToString("N")+".txt");
  try{
   File.WriteAllText(probe,"initial");var rule=ReadChecks("@产物 "+Path.GetFileName(probe),root)[0];
   string msg;Need(!CheckRule(rule,"",root,root,out msg),"unchanged");
   File.WriteAllText(probe,"new");Need(CheckRule(rule,"",root,root,out msg),"changed");
  }finally{if(File.Exists(probe))File.Delete(probe);}
  log.Add("统一验收 · 必含、排除、行数、JSON、未更新的旧产物");
  int calls=0;
  Func<string,object> reply=v=>Json().DeserializeObject(Json().Serialize(new{sent=true,text=v,model="stub",actual="stub",effort="high",input=200,output=100,cached=50}));
  fakeText=a=>{calls++;return reply("42\nFOLIO_STATUS: READY");};
  string goal="纯文本：六乘七，只输出数字";
  run=draft(goal);await Execute();Need(Result(run)=="42"&&calls==1,"memo source "+run.Error);
  var original=run;
  SaveItem(original);journal=Json().Deserialize<Journal>(Unprotect(Protect(Json().Serialize(journal))));
  run=draft(goal);await Execute();Need(Result(run)=="42"&&calls==1&&run.FromMemory,"reuse");
  var other=draft(goal);other.WorkspaceKey="another";Need(MemoryFor(other)==null,"space");
  other=draft(goal);other.Team[0].Effort="other";Need(MemoryFor(other)==null,"effort");
  other=draft(goal);other.Criteria="@行数 1";Need(MemoryFor(other)==null,"criteria");
  other=draft(goal);other.Files=new[]{"local"};Need(MemoryFor(other)==null,"file");
  SaveItem(original);Need(journal.Items.Count==0,"unpin");
  log.Add("用户确认后记忆 · 加密重载、跨工作区与模型隔离、附件与要求隔离、取消记忆");
  string line="批量生成：包含姓名和编号，写到场确认\n姓名,编号\n";
  fakeText=a=>{calls++;return reply("{姓名} 已到场，编号 {编号}");};
  run=draft(line+"甲,01");await Execute();Need(Result(run).Contains("甲")&&calls==2,"template "+run.Error);SaveItem(run);
  run=draft(line+"乙,02");await Execute();Need(run.FromMemory&&Result(run).Contains("乙")&&!Result(run).Contains("甲")&&calls==2,"bad row");
  log.Add("行模板复用 · 表头和任务完全匹配，替换全部原数据行并重验");
  journal.Items.Clear();localChecks.Clear();
  fakeText=a=>{Need(a.Length==1&&a[0]==goal,"unexpected wrapper");return reply("42");};
  run=draft(goal);await Execute();Need(Result(run)=="42","original");
  fakeText=a=>reply("我无法回答。");run=draft(goal);await Execute();Need(run.State=="已暂停","refusal");
  log.Add("短文本 · 原始任务直达，拒答不作成功交付");
  fakeText=a=>reply("{\"key\":1,\"key\":2}\nFOLIO_STATUS: READY");
  run=draft("纯文本：只输出 JSON 对象");await Execute();Need(run.State=="已暂停"&&Result(run)=="","auto json "+run.Error);
  localChecks.Clear();fakeText=a=>reply("[]");
  run=draft("纯文本：只输出 JSON 对象");await Execute();Need(run.State=="已暂停","wrong root");
  localChecks.Clear();log.Add("自动验收 · 模型输出含重复键时拒绝交付");
  var unsafeTask=draft("纯文本：评估生产环境回滚风险");
  Need(Decide(unsafeTask).Review,"risk");
  unsafeTask.Limit=1;run=unsafeTask;await Execute();Need(run.Events.Count==0&&run.State=="已暂停","risk cap");
  log.Add("高影响任务 · 预留独立复核，预算不足不发送");
  testAnalytics=true;
  for(int i=0;i<3;i++){
   run=draft(goal);run.State=i==0?"已完成":"已暂停";run.Checks="验证";run.Started=Clock();run.Finished=Clock()+3000000;
   run.Events.Add(new Entry{AgentKey="codex",Dispatched=true,Name="测试",UsedModel="stub",InputTokens=200,OutputTokens=100,Cached=50});
   Observe(run);
  }
  Need(Decide(draft(goal)).Review,"rise");other=draft(goal);other.WorkspaceKey="other";Need(!Decide(other).Review,"workspace");
  var events=run.Events;Need(Estimate(events)==null,"no price");
  journal.Rates.Add("codex / stub",new Rate{In=2,Cache=1,Out=8});
  Need(Estimate(events)==.00115m,"cache fee");
  events[0].Cached=-1;Need(Estimate(events)==null,"unknown cache");
  events[0].InputTokens=0;Need(Estimate(events)==null,"unknown usage");
  log.Add("自适应复核与成本 · 历史失败升级、同配置隔离、缓存计价、未知费用不按零计算");
  foreach(var x in journal.Stats){x.First=true;x.Assisted=false;x.Seconds=2;}
  for(int i=0;i<2;i++){
   var x=Json().Deserialize<Sample>(Json().Serialize(journal.Stats[0]));x.Assisted=true;x.Seconds=5;journal.Stats.Add(x);
  }
  Need(!Decide(draft(goal)).Assist,"latency");
  log.Add("动态调度 · 同类首轮通过的样本才参与耗时比较");
  journal=new Journal();testAnalytics=false;fakeText=null;mock=null;editor.Clear();localChecks.Clear();criteria.Clear();Display();
  if(unit)File.WriteAllLines(Path.Combine(root,"smart-report.txt"),log,Encoding.UTF8);
 }
}
