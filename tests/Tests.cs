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
 void Render(string file,int width,int height){
  bool prior=compact;Fit(width,height);if(prior!=compact){Cards();if(reading)Display();else Options();}
  var view=(FrameworkElement)w.Content;
  view.Measure(new Size(width,height));view.Arrange(new Rect(0,0,width,height));view.UpdateLayout();
  var bmp=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
  bmp.Render(view);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));
  using(var stream=File.Create(IOPath.Combine(root,file+".png")))png.Save(stream);
 }
 static void ExpectRejection(Action f,string title){
  bool blocked=false;try{f();}catch{blocked=true;}Need(blocked,title);
 }
 async Task Tests(string[] args){
  testPrefs=root;File.WriteAllText(IOPath.Combine(root,"ui.xaml"),"offline fixture");
  fixedTests=true;Modes(Standard);
  var report=new List<string>();
  var formattedReply=(RichTextBox)Formatted("正文<strong>重点</strong> **加粗** `<strong>代码</strong>`\n```html\n<strong>示例</strong>\n```");
  var paragraphs=formattedReply.Document.Blocks.Cast<System.Windows.Documents.Paragraph>().ToArray();
  var spans=paragraphs[0].Inlines.Cast<System.Windows.Documents.Run>().ToArray();
  Need(spans[1].Text=="重点"&&spans[1].FontWeight==System.Windows.FontWeights.SemiBold&&spans[3].Text=="加粗"&&
   spans.Last().Text=="<strong>代码</strong>"&&((System.Windows.Documents.Run)paragraphs[1].Inlines.FirstInline).Text=="<strong>示例</strong>","inline emphasis");
  report.Add("回复排版 · HTML 和 Markdown 加粗，行内代码与代码块保留标签");
  scope=new Workspace{Id="ws",Name="My Workspace",Folder=root};scopes=new[]{scope};Connection();
  Render("Blackboard",1200,824);
  editor.Text="草稿保持";criteria.Text="验收";
  foreach(string id in new[]{Quick,Complex,Standard}){
   Q<Button>(id).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   Need(mode==id&&Draft().Mode==id&&editor.Text=="草稿保持"&&criteria.Text=="验收","mode toggle "+id);
   Need(Q<TextBlock>("budget").Text.Contains(id==Quick?"1":"5"),"budget");
   Need((Q<CheckBox>("expert").Visibility==Visibility.Visible)==(id==Standard),"unexpected expert");
   Need((Q<CheckBox>("repair").Visibility==Visibility.Visible)==(id!=Quick),"unexpected repair");
   editor.Clear();criteria.Clear();Render(id,1200,824);
   Render(id+"-small",934,660);editor.Text="草稿保持";criteria.Text="验收";
  }
  editor.Clear();criteria.Clear();
  Q<CheckBox>("expert").IsChecked=true;
  Render("Minimum",900,632);Render("Large",1600,1000);Render("FullScreen",2560,1392);
  Q<CheckBox>("expert").IsChecked=false;Render("Default",1240,862);
  var legacy=new Record{State="已完成",Goal="旧记录",Criteria="",Expert=true,Repair=true};
  legacy.Events.Add(new Entry{Model=0,Step=0,Detail="旧交付"});legacy.Events.Add(new Entry{Model=1,Step=1,Detail="旧验收"});
  Need(Kind(legacy)==Legacy&&Result(legacy)=="旧交付","legacy display");
  New(legacy);Need(mode==Standard&&!Draft().Expert&&!Draft().Repair,"legacy reuse");editor.Clear();
  Attach(new[]{IOPath.Combine(root,"ui.xaml"),root,IOPath.Combine(root,"ui.xaml")});
  Need(files.Count==2&&Q<WrapPanel>("attachments").Children.Count==2,"attachment dedup");
  files.Clear();DrawFiles();
  Need(Unprotect(Protect("中文\n\"test\""))=="中文\n\"test\"","DPAPI");
  var scenarios=new List<string>{"staged","badquote","missing","duplicate","badcheck","block","repair","exhaust","conflict","noconflict","mismatch","stop","quick","code","quickblock","malformed","plainreply","badmarker","A","B","veto","nochoice","noConditions","same","missingCase","repeatCase","fail","unknown","badId","noEvidence","fix","limit","badSession","blockedExec","blockedPlan","badJSON","emptyReason","emptyBasis","emptyRule","emptyTest","allOptions","issues"};
  foreach(var test in scenarios){
   bool direct=new[]{"quick","code","quickblock","malformed","plainreply","badmarker"}.Contains(test);
   bool deep=scenarios.IndexOf(test)<scenarios.IndexOf("quick")||test=="replay"||test=="allOptions";
   Modes(deep?Standard:direct?Quick:Complex);
   Q<CheckBox>("repair").IsChecked=new[]{"repair","exhaust","fix","limit","unknown","allOptions"}.Contains(test);
   Q<CheckBox>("expert").IsChecked=test=="conflict"||test=="noconflict"||test=="allOptions";
   if(direct)Assign(DirectSeat,test=="code"?ids[0]:ids[1]);
   string picked=test=="B"?"B":"A";
   if(test=="allOptions"||test=="fix")Need(Q<TextBlock>("budget").Text.Contains(test=="fix"?"7":"8"),"max budget");
   int n=0,au=0,launches=0;string req="",msg="",sid="",agent="",owner="",auditor="";
   var agents=new Dictionary<string,string>();
   mock=a=>{
    if(a[1]=="launch"){
     string id="s"+(++launches);agents.Add(id,a[3]);if(test=="badSession"&&launches==4)id=owner;
     return new {worktreeId="ws",outcome=new {kind="structured",sessionId=id}};
    }
    if(a[1]=="send"){
     n++;msg=a[5];sid=a[3].Split(':')[1];agent=agents[sid];req="req"+n;
     if(n==1)owner=sid;
     return new {status="accepted",receipt=new {orcaSessionId=sid,requestId=req}};
    }
    if(a[1]=="wait"){
     if(test=="stop")stopped=true;
     return new {status="done",turn="own",outcome="success",orcaSessionId=sid,requestId=test=="mismatch"?"bad":req};
    }
    if(a[1]!="read")throw new Exception("unexpected operation");
    string answer="已处理。\nFOLIO_STATUS: READY";
    if(deep){
     if(n==1)answer=Json().Serialize(new {deliverable="简报",risks=new[]{"漏项"},checks=new[]{"准确"},jobs=new[]{new {input="目标",work="整理",output="条目",limits="只读"}},hard="核对"});
     else if(agent=="dsh"){
      Need(msg.Contains("简报"),"missing plan");var item=new {job=1,output="条目",facts=new[]{new {source="TASK",quote=test=="badquote"?"假":"甲",fact="甲",location="正文"}},unknown=new string[0]};
      answer=Json().Serialize(new {results=test=="missing"?new object[0]:test=="duplicate"?new object[]{item,item}:new object[]{item},conflict=test=="conflict"||test=="allOptions"?"两处日期不一致，如何判定？":test=="noconflict"?"unknown":""});
     }else if(msg.Contains("\"audit\"")){
      au++;if(au==1)auditor=sid;Need(sid!=owner&&sid==auditor,"wrong auditor");
      answer=Json().Serialize(new {audit=new[]{new {check=test=="badcheck"?2:1,result=test=="block"||test=="exhaust"||(test=="repair"||test=="allOptions")&&au==1?"FAIL":"PASS",evidence="已核对"}},issues=new string[0]});
     }else if(agent=="codex")Need(sid==owner,"lost execution session");
    }else if(direct){
     Need(agent==(test=="code"?"codex":"dsh")&&(test=="plainreply"||test=="badmarker"||msg.Contains("验收要求")&&msg.Contains("ui.xaml")),"wrong quick route");
     answer=test=="plainreply"?"第一段正文。\n第二段正文。":test=="badmarker"?"说明\nFOLIO_STATUS: READY\n多余文字":test=="quickblock"?"缺少参考图\nFOLIO_STATUS: BLOCKED":test=="malformed"?"无状态":"单次交付\nFOLIO_STATUS: READY";
    }else if(n==1){
     Need(agent=="codex"&&msg.Contains("只读"),"planning");
     answer=Json().Serialize(new {checks=new[]{"保持数据"},A=new {method="增量",basis=test=="emptyBasis"?"暂无依据":"依据甲",risk="风险甲",cost="低"},B=new {method=test=="same"?"增量":"全量",basis="依据乙",risk="风险乙",cost="高"}});
     if(test=="blockedPlan")answer="{\"blocked\":\"缺少输入\"}";
     if(test=="badJSON")answer="无法比较";
    }else if(n==2){
     Need(agent=="dsh"&&msg.Contains("增量")&&msg.Contains("依据乙"),"missing competing designs");
     var ca=new {when="反例A",test=test=="emptyTest"?"待验证":"断开",expect="恢复"};var cb=new {when="反例B",test="重复",expect="去重"};
     answer=Json().Serialize(new {A=test=="repeatCase"?new[]{ca,ca}:new[]{ca},B=test=="missingCase"?new object[0]:new object[]{cb}});
    }else if(n==3){
     Need(agent=="claude"&&msg.Contains("反例A")&&msg.Contains("反例B")&&msg.Contains("依据乙"),"missing judge material");
     answer=Json().Serialize(new {choice=test=="veto"?"REJECT":test=="nochoice"?"AB":picked,reason=test=="emptyReason"?"无依据":"取舍依据",conditions=test=="noConditions"?new string[0]:new[]{test=="emptyRule"?"无":"校验回滚"}});
    }else if(n==4||n==6){
     Need(agent=="codex"&&sid==owner,"implementation session");
     if(n==4)Need(msg.Contains("校验回滚")&&msg.Contains("反例"+picked)&&!msg.Contains("反例"+(picked=="A"?"B":"A"))&&msg.Contains("取舍依据"),"bad selection");
     else Need(msg.Contains("复现问题"),"missing fix reason");
     answer=test=="blockedExec"?"无法实现\nFOLIO_STATUS: BLOCKED":(n==4?"交付":"修正版")+picked+"\nFOLIO_STATUS: READY";
    }else{
     if(n==5)auditor=sid;
     Need(agent=="codex"&&sid!=owner&&sid==auditor&&msg.Contains((n==5?"交付":"修正版")+picked),"audit session or input");
     if(n==5)Need(msg.Contains("校验回滚")&&msg.Contains("反例"+picked)&&msg.Contains("保持数据")&&msg.Contains("网页"),"lost audit constraints");
     bool fail=test=="fail"||test=="limit"||test=="fix"&&n==5;
     answer=Json().Serialize(new {audit=Enumerable.Range(1,3).Select(i=>new {check=test=="badId"&&i==3?1:i,result=i!=2?"PASS":fail?"FAIL":test=="unknown"?"UNKNOWN":"PASS",evidence=test=="noEvidence"?"未验证":fail?"复现问题":"已验证 "+i}).ToArray(),issues=test=="issues"?new[]{"需求遗漏"}:new string[0]});
    }
    return new {orcaSessionId=sid,agent=agent,state="done",entries=new[]{new {role="user",text=msg},new {role="assistant",text=answer}}};
   };
   var fake=mock;mock=a=>Json().DeserializeObject(Json().Serialize(fake(a)));
   editor.Text=deep?"甲":"网页";if(direct&&test!="plainreply"&&test!="badmarker"){criteria.Text="验收要求";Attach(new[]{IOPath.Combine(root,"ui.xaml")});}
   bool manual=test=="staged"||test=="B";Q<CheckBox>("confirmPlan").IsChecked=manual;
   var flow=Begin();
   if(manual){
    for(int j=0;j<150&&approval==null&&!flow.IsCompleted;j++)await Task.Delay(15);
    Need(approval!=null&&run.State=="等待确认"&&Q<Button>("approve").Visibility==Visibility.Visible&&n==(test=="B"?3:2),"not gated "+test+run.Error);
    Need(run.Gate.Contains(test=="B"?"反例B":"条目"),"missing gate input");
    if(test=="B")Render("Checkpoint",1240,862);
    Q<Button>("approve").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   }
   await flow;
   int expected=test=="allOptions"?8:deep?(test=="staged"||test=="noconflict"?5:test=="repair"?7:test=="exhaust"||test=="conflict"?6:test=="block"||test=="badcheck"?4:test=="stop"||test=="mismatch"?1:2):
    direct||test=="same"||test=="blockedPlan"||test=="badJSON"?1:test=="missingCase"||test=="repeatCase"||test=="emptyTest"?2:
    test=="veto"||test=="nochoice"||test=="noConditions"||test=="emptyReason"||test=="emptyRule"||test=="emptyBasis"?3:test=="blockedExec"||test=="badSession"?4:test=="fix"||test=="limit"?7:5;
   bool pass=new[]{"staged","repair","conflict","noconflict","quick","code","A","B","fix","replay","allOptions"}.Contains(test);
   if(test=="plainreply"){
    Need(n==1&&run.State==Replied&&Result(run)=="第一段正文。\n第二段正文。"&&run.Error=="","plain reply "+run.Error);
    Need(Q<Button>("copy").Visibility==Visibility.Visible&&Q<Button>("resultTab").Content.ToString()=="模型回复","reply UI");
    var old=Json().Deserialize<Record>(Json().Serialize(run));old.State="已暂停";old.Error=OldStatusError;
    old.Criteria="@包含 要求";RestoreReply(old);Need(Result(old)=="","criteria bypass");
    old.Criteria="";old.Files=new[]{"a.txt"};RestoreReply(old);Need(Result(old)=="","attachment bypass");
    old.Files=new string[0];old.Mode=Complex;RestoreReply(old);Need(Result(old)=="","handoff bypass");
    old.Mode=Quick;old.Error="transport";RestoreReply(old);Need(Result(old)=="","transport bypass");
    old.Error=OldStatusError;RestoreReply(old);RestoreReply(old);
    Need(old.State==Replied&&Result(old)==Result(run),"saved reply");
    Render("PlainReply",1150,810);
    report.Add("简单档缺标记 · 原文展示、单次调用、历史恢复与验收隔离");reading=false;Display();continue;
   }
   if(!pass)Need(Result(run)=="","failed task delivered "+test);
   if(pass&&!deep)Need(Result(run)==(direct?"单次交付":(test=="fix"?"修正版":"交付")+picked),"wrong result "+test+" "+run.Error);
   if(!deep&&!direct)Need(run.Events.Count(x=>x.Model==2)<=1,"Claude called twice");
   if(test=="B"){Render("Decision",1200,824);Need(Result(Json().Deserialize<Record>(Unprotect(Protect(Json().Serialize(run)))))=="交付B","restored result");}
   if(test=="code"){New(run);Need(mode==Quick&&Draft().UseCodex&&files.Count==1,"reuse code");editor.Clear();criteria.Clear();files.Clear();DrawFiles();}
   Need(n==expected&&(run.State=="已完成")==pass&&(test!="stop"||run.State=="已停止"),test+" calls="+n+" "+run.State+run.Error);
   report.Add(test+"  "+n+"  "+run.State);reading=false;Display();
  }
  fixedTests=false;await TestBatch(report);await TestDirectText(report);await TestSmart(report);
  await TestCommunity(report);
  await TestCollaboration(report);
  if(args.Contains("--benchmark"))await Benchmark(report);
  if(args.Contains("--browser"))await TestModules(report);
  if(args.Contains("--office")||args.Contains("--localtest"))await QualityTest(report);
  File.WriteAllLines(IOPath.Combine(root,"report.txt"),report,Encoding.UTF8);
 }
}
