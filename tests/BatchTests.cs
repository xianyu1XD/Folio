using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
partial class Blackboard{
 async Task TestBatch(List<string> report){
  mock=a=>{throw new Exception("不应访问模型");};
  changed=delegate{};assigned.Clear();scratchSchemes.Clear();savedSchemes.Clear();files.Clear();editor.Clear();criteria.Clear();
  stopped=busy=reading=false;records.Clear();profiles=Defaults();extensions.Clear();
  scope=new Workspace{Id="ws",Name="My Workspace",Folder=root};workspaceId="ws";Modes(Standard);Display();
  Func<string,Job> job=goal=>FastJob(new Record{Adaptive=true,Mode=Standard,Goal=goal});
  string data="门店,金额,订单号,备注\n东,4.50,001,\"打折,九折\"\n西,6.50,002,\"已签收\"\n东,2.00,003,\"他说\"\"好\"\"\"\n南,-4,001,最后一单";
  var csv=DecodeTable(data,',');
  Need(csv.Rows.Count==4&&csv.Rows[2][3]=="他说\"好\""&&csv.Rows[0][3]=="打折,九折","CSV 引号");
  Need(SerializeSheet(csv,"csv").Contains("打折,九折")&&SerializeSheet(csv,"json").Contains("001")&&SerializeSheet(csv,"tsv").Contains("\t"),"表格编码");
  ExpectRejection(()=>DecodeTable("a,b\n1,2,3",','),"列数");
  ExpectRejection(()=>DecodeTable("a,b\n1,\"2",','),"引号");
  ExpectRejection(()=>DecodeTable("a,a\n1,2",','),"重名");
  ExpectRejection(()=>DecodeTable("a,b\n1,\"2\"C",','),"闭引号位置");
  Need(DecodeTable("a,b\n1,\"2\n3\"",',').Rows[0][1]=="2\n3","多行引号");
  report.Add("表格 · 字段复读，空值、引号、重复表头、列数校验通过");
  editor.Text="TSV 转 JSON\n门店\t备注\n西\t";
  Need(ReadTable(FastJob(Draft())).Rows[0][1]=="","末列空值");
  editor.Clear();
  var sum=job("按门店分组，金额求和，按金额降序，输出 CSV\n"+data);
  Need(SerializeSheet(Transform(sum,csv),"csv")=="门店,金额\n东,6.50\n西,6.50\n南,-4.00","同额稳定排序");
  var d=Transform(job("按订单号去重，保留最后一条，输出 CSV\n"+data),csv);
  Need(d.Rows.Count==3&&d.Rows.Last()[0]=="南"&&d.Rows[0][0]=="西","去重顺序");
  Need(job("CSV 转 Markdown 表格\n"+data).Format=="md"&&job("把下面的 CSV 转成 JSON 数组，所有值保留为字符串\n"+data).Format=="json","转换规则");
  Need(job("请去重并分析风险\n"+data)==null&&job("另存为 CSV 转 JSON\n"+data)==null,"不接管其他任务");
  Need(job("仅本机：批量生成：订单号\n"+data).Kind=="格式待核对","禁止发送");
  ExpectRejection(()=>TableNumber("1e12"),"格式有歧义");
  ExpectRejection(()=>FillTemplate(csv,"{未知}",new string[0],CheckStop),"未知字段");
  Need(FillTemplate(csv,"{#} {订单号}",new string[0],CheckStop).StartsWith("1 001"),"行号");
  report.Add("本机汇总、去重、排序、模板及不相关任务分流通过");
  var ws=scope;scope=null;editor.Text="按门店分组，金额求和，按金额降序，输出 CSV\n\n"+data;Sync();
  Need(Q<Button>("start").IsEnabled&&Q<TextBlock>("budget").Text.Contains("0 次"),"离线处理");
  await Begin();
  Need(run.State=="已完成"&&Result(run).Contains("东,6.50")&&run.Events.All(e=>!e.Dispatched),"离线汇总 "+run.Error);
  Need(Result(Json().Deserialize<Record>(Json().Serialize(run)))==Result(run),"重开本机记录");
  Render("LocalResult",1200,824);
  reading=false;scope=ws;Display();editor.Text="CSV 转 JSON\n门店,金额\n东,10,20";await Begin();
  Need(run.State=="已暂停"&&run.Events.Count==0,"无效表格未拦下");
  reading=false;Display();editor.Text="按模板生成：{订单号} 已处理。\n"+data;await Begin();
  Need(Result(run).Contains("001 已处理。")&&!run.Events.Any(e=>e.Dispatched),"模板提交");
  report.Add("无 Orca 工作区时本机执行 · 0 次模型请求，错误数据拒绝交付");
  var file=Path.Combine(root,"fixture-table.csv");File.WriteAllText(file,data,Encoding.UTF8);
  string message="";int counter=0;
  Func<string[],object> handle=a=>{
   if(a[1]=="launch")return new {worktreeId="ws",outcome=new {kind="structured",sessionId="sheet-session"}};
   if(a[1]=="send"){
    counter++;message=a[5];
    Need(!message.Contains("最后一单")&&!message.Contains("001")&&!message.Contains(file),"不应发出数据行");
    return new {status="accepted",receipt=new {orcaSessionId="sheet-session",requestId="sheet-ticket"}};
   }
   if(a[1]=="wait")return new {status="done",turn="own",outcome="success",orcaSessionId="sheet-session",requestId="sheet-ticket"};
   return new {orcaSessionId="sheet-session",agent="codex",state="done",entries=new[]{new {role="user",text=message},new {role="assistant",text=counter==1?"{订单号}：{备注}":"{门店} 的单号为 {订单号}。"}}};
  };
  mock=a=>Json().DeserializeObject(Json().Serialize(handle(a)));
  reading=false;Display();Modes(Standard);Attach(new[]{file});editor.Text="批量生成：请为每行写一条消息，包含门店和订单号。";Q<CheckBox>("repair").IsChecked=true;
  await Begin();
  Need(counter==2&&run.State=="已完成"&&Result(run).Contains("南 的单号为 001。")&&run.Events.Count(x=>x.Dispatched)==2,"模板修正 "+run.Error);
  report.Add("设计模板 · 未发送数据行和附件位置，字段不一致时按上限修正并交付");
  mock=null;reading=false;records.Clear();Modes(Standard);Display();editor.Text="CSV 转 JSON\n"+data;
  Render("LocalDraft",1200,824);SetFlow(true);Render("LocalOptions",930,655);SetFlow(false);editor.Clear();criteria.Clear();
 }

 async Task TestDirectText(List<string> report){
  changed=delegate{};assigned.Clear();files.Clear();reading=stopped=busy=false;
  mock=a=>{throw new Exception("意外的 Orca 调用");};
  editor.Text="纯文本：六乘七";Sync();
  Need(Q<TextBlock>("budget").Text.Contains("文字直连"),"直连提示");
  var sample=Draft();Need(FastText(sample,null),"文字路由");
  Q<CheckBox>("fastText").IsChecked=false;Sync();
  Need(!FastText(Draft(),null)&&!Q<TextBlock>("budget").Text.Contains("直连"),"直连关闭");
  Q<CheckBox>("fastText").IsChecked=true;
  sample.Files=new[]{"source.txt"};Need(!FastText(sample,null),"附件");
  foreach(var s in new[]{"只输出 JSON，读取项目目录","纯文本：查看附件","请重构仓库，不使用网络","只写 CSS\n修改 index.html","只输出结果，运行测试","只输出答案，根据本地文件"}){
   Need(!TextIntent(s),"误分类 "+s);
  }
  Need(TextIntent("纯文本：摘要，更新：例会改期，项目例会取消。")&&TextIntent("只写 CSS 纯文本，不要外链或文件操作。"),"材料内的项目名");
  report.Add("直连 · 开关、附件、项目与多行操作分流通过");
  foreach(var scenario in new[]{"ok","repair","review","http","invalid","cancel","config"}){
   stopped=false;int n=0;
   var history=new List<string[]>();
   fakeText=a=>{
    n++;history.Add(a);
    object data;
    if(scenario=="http")data=new{sent=true,http=429};
    else if(scenario=="config")data=new{sent=false,failed=true};
    else if(scenario=="invalid")data=new{sent=true,failed=true};
    else{
     if(scenario=="cancel")stopped=true;
     string reply=scenario=="review"?(n==1?"42\nFOLIO_STATUS: REVIEW":"计算 6 × 7 = 42，与结果一致\nFOLIO_STATUS: PASS"):(scenario=="repair"&&n==1?"41":"42")+"\nFOLIO_STATUS: READY";
     data=new{sent=true,text=reply,model="demo",actual="demo",effort="high",input=100,output=20};
    }
    return Json().DeserializeObject(Json().Serialize(data));
   };
   localChecks=ReadChecks("@计算 6*7",root);
   run=new Record{Adaptive=true,Limit=3,Mode=Standard,Goal="纯文本：六乘七",Criteria="@计算 6*7",Repair=true,Team=SnapshotFor(Standard,false)};
   await Execute();
   bool ok=scenario=="ok"||scenario=="review"||scenario=="repair";
   Need(n==(scenario=="review"||scenario=="repair"?2:1)&&conversations.Count==0&&run.Events.All(x=>x.DirectHttp),"调用隔离 "+scenario);
   Need(run.State==(ok?"已完成":scenario=="cancel"?"已停止":"已暂停")&&Result(run)==(ok?"42":""),scenario+" "+run.Error);
   if(scenario=="repair")Need(history[1].Length==3&&history[1][1].StartsWith("41"),"修正上下文");
   if(scenario=="review")Need(history[1].Length==1&&run.Events[1].Session!=run.Events[0].Session,"独立复核");
   if(scenario=="config")Need(!run.Events[0].Dispatched,"配置错误计数");
   if(ok)Need(Meter(Json().Deserialize<Record>(Json().Serialize(run))).Contains((100*n).ToString()),"用量");
   report.Add("文字直连 "+scenario+" · "+n+" 次模拟 · "+run.State);
  }
  fakeText=null;stopped=false;mock=null;localChecks.Clear();editor.Clear();records.Clear();
 }
}
