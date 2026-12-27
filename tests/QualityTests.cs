using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Controls;
partial class Blackboard {
 async Task TestLocalBuild(string lab,Action<string> add,Action<Action> reject){
  string project=Path.Combine(lab,"Demo.csproj"),src=Path.Combine(lab,"Demo.cs"),output=Path.Combine(lab,@"bin\Demo.exe"),test=Path.Combine(lab,"unit.test.js");
  File.WriteAllText(project,@"<Project ToolsVersion=""4.0"" DefaultTargets=""Build"" xmlns=""http://schemas.microsoft.com/developer/msbuild/2003""><Target Name=""Build"" Inputs=""Demo.cs;Demo.csproj"" Outputs=""bin\Demo.exe""><MakeDir Directories=""bin""/><Csc Sources=""Demo.cs"" OutputAssembly=""bin\Demo.exe"" TargetType=""exe"" Platform=""x64"" /></Target></Project>");
  File.WriteAllText(src,"public class Demo {public static void Main(){System.Console.Write(12);}}");
  File.WriteAllText(test,@"const run=require('node:child_process').execFileSync;
require('node:test')('result',()=>require('node:assert').strictEqual(run('bin/Demo.exe').toString(),'12'))");
  editor.Text="@构建 Demo.csproj\n@测试 unit.test.js";
  Need(Q<System.Windows.Controls.TextBlock>("budget").Text.Contains("0 次"),"command preview");
  Func<Task> execute=async()=>{
   run=Draft();run.Confirm=false;
   localChecks=ReadChecks(CheckInput(run),lab);await Execute();
   Need(!run.Events.Any(x=>x.Dispatched),"local request");
  };
  await execute();
  Need(run.State=="已完成"&&File.Exists(output)&&run.Checks.Contains("通过 1 项"),"build "+run.Error+run.Checks);
  var time=File.GetLastWriteTimeUtc(output);var hash=Pin(output);
  add("首次构建及测试 · "+run.Checks.Trim().Replace("\n"," "));
  await execute();Need(run.State=="已完成"&&File.GetLastWriteTimeUtc(output)==time,"incremental");
  add("增量构建，二进制未重写，仍执行测试 · "+run.Checks.Trim().Replace("\n"," "));
  File.WriteAllText(src,"public class Demo {public static void Main(){System.Console.Write(3*4);}}");
  await execute();Need(run.State=="已完成"&&Pin(output)!=hash,"stale assembly");
  add("源代码变化后生成新程序集 · "+run.Checks.Trim().Replace("\n"," "));
  File.WriteAllText(src,"public class Demo {public const int A=;}");
  await execute();Need(run.State=="已暂停"&&run.Checks.Contains("CS")&&run.Checks.Contains("未运行后续"),"compile failure "+run.Checks);
  add("编译失败，拒用上次产物，不运行后续检查");
  editor.Text="@测试 unit.test.js";
  foreach(string code in new[]{"","require('node:test')('fails',()=>{throw Error('failed')})","require('node:test').skip('skipped',()=>{})"}){
   File.WriteAllText(test,code);
   await execute();Need(run.State=="已暂停","invalid test passed "+code+run.Checks);
  }
  reject(()=>ReadChecks("@构建 ../Demo.csproj",lab));
  reject(()=>ReadChecks("@构建 Demo.csproj /t:Build",lab));
  reject(()=>CheckInput(new Record{Mode=Standard,Adaptive=true,Goal="@构建 Demo.csproj\n其他要求"}));
  add("失败、空测试、跳过测试、越界路径与额外参数均拦截");
  localChecks.Clear();editor.Clear();
 }
 async Task QualityTest(List<string> log=null){
  var lab=Path.Combine(root,"quality54-"+Guid.NewGuid().ToString("N").Substring(0,8));
  Directory.CreateDirectory(lab);
  var results=log??new List<string>();
  stopped=busy=reading=false;files.Clear();assigned.Clear();records.Clear();scratchSchemes.Clear();savedSchemes.Clear();editor.Clear();criteria.Clear();
  profiles=Defaults();extensions.Clear();mock=a=>{throw new Exception("unexpected Orca request");};
  scope=new Workspace{Id="test",Name="test",Folder=lab};workspaceId="test";localChecks.Clear();
  Modes(Standard);Q<CheckBox>("modules").IsChecked=true;Q<CheckBox>("fastText").IsChecked=true;Q<CheckBox>("adaptive").IsChecked=true;Q<Slider>("cap").Value=3;
  Q<CheckBox>("confirmPlan").IsChecked=false;Display();
  string source=@"{""title"":""图书漂流日"",""lead"":""带一本读过的好书，换一个没听过的故事。"",""sections"":[{""heading"":""先让读者了解这本书"",""body"":""请在扉页夹一张推荐卡，写下最打动你的一个片段。保留故事的悬念，让下一个人自己发现结局。"",""action"":""出门前，翻一遍书页，取出私人票据和书签。""},{""heading"":""用一段朗读开启交换"",""body"":""两人一组，轮流读出自己选的段落。听完后，向对方提一个关于书中人物的问题，再决定是否交换。"",""action"":""如果想继续交流，可以约好下次读书会再见。""}]}";
  Action<string> add=s=>{results.Add(s);File.AppendAllText(Path.Combine(lab,"quality.txt"),s+Environment.NewLine);};
  if(Environment.GetCommandLineArgs().Contains("--localtest")){
   await TestLocalBuild(lab,add,act=>{bool blocked=false;try{act();}catch{blocked=true;}Need(blocked,"bypass");});return;
  }
  foreach(string bad in new[]{"修改已有 PPT","生成10页PPT","制作3页PPT包含图表","生成一份Word文档并保存到桌面","做个PPT模板","写一个word转PDF的程序","帮我做PPT大纲"}){
   editor.Text=bad;Need(PaperFor(Draft())==null,bad);
  }
  editor.Text="制作3页PPT介绍图书漂流日";var draft=Draft();
  Need(PaperFor(draft)!=null&&Q<TextBlock>("budget").Text.Contains("逐页"),"paper route "+TeamSummary(draft));
  draft.Files=new[]{"demo.docx"};Need(PaperFor(draft)==null,"attachment");
  draft=Draft();draft.NoModules=true;Need(PaperFor(draft)==null,"switch");
  draft=Draft();draft.Limit=1;run=draft;await Execute();Need(run.State=="已暂停"&&run.Events.Count==0,"budget");
  add("Office · 模板、附件、复杂要求、开关与预算");
  Action<Action> reject=act=>{bool failed=false;try{act();}catch{failed=true;}Need(failed,"invalid document accepted");};
  reject(()=>ValidatePaper(new Paper{Slides=true,Count=4},Parse(source)));
  reject(()=>ValidatePaper(new Paper{Slides=true},Parse(source.Replace("图书漂流日","待补"))));
  reject(()=>ValidatePaper(new Paper{Slides=true},Parse(source.Replace("图书漂流日",new string('字',45)))));
  reject(()=>PaperVerdict("{\"id\":\"123456\",\"result\":\"PASS\",\"pages\":[]}",2,"123456"));
  reject(()=>PaperVerdict("{\"id\":\"123456\",\"result\":\"UNKNOWN\"}",1,"123456"));
  add("Office · 缺页、占位、超长、复核无证据与不确定均拦截");
  int pages=1;bool pass=true;
  string proofPin="";
  fakeVision=(prompt,image,pin)=>{Need(image.StartsWith("data:image/jpeg;base64,")&&image.Length>5000&&!prompt.Contains(pin),"无图片或图号泄露");proofPin=pin;return prompt;};
  fakeText=turns=>{
   var verdict=Json().Serialize(new{id=proofPin,result=pass?"PASS":"FAIL",issue=pass?"":"图文不符，不能交付",content="图书交换步骤与任务一致",pages=Enumerable.Range(1,pages).Select(i=>new{page=i,result="PASS",evidence="第"+i+"页标题清晰、正文没有截断"}).ToArray()});
   return Json().DeserializeObject(Json().Serialize(new{sent=true,text=turns[0].StartsWith("独立审查")?verdict:source,model="test",actual="stub",effort="high",input=0,output=0}));
  };
  foreach(var target in new[]{"写一页Word文档介绍图书漂流日","制作3页PPT介绍图书漂流日","制作Word文档介绍图书漂流日"}){
   pages=target.Contains("PPT")?3:1;pass=!target.StartsWith("制作Word");
   editor.Text=target;run=Draft();run.Repair=false;
   var timer=Stopwatch.StartNew();await Execute();
   Need(run.Events.Count(x=>x.Dispatched)==2&&run.State==(pass?"已完成":"已暂停"),target+run.State+run.Error);
   if(pass)Need(File.Exists(run.Artifact)&&Digest(File.ReadAllBytes(run.Artifact))==run.ArtifactHash&&Result(run).Contains(run.Artifact)&&run.VisionProof!=null,"artifact");
   else Need(run.Artifact==null&&Directory.GetFiles(lab,"Folio-*").Length==2,"rejected artifact");
   add(target+" · 模拟模型，真实排版、渲染与验收 "+timer.Elapsed.TotalSeconds.ToString("0.00")+" 秒 · "+run.State);
  }
  fakeText=null;fakeVision=null;mock=null;editor.Clear();await TestLocalBuild(lab,add,reject);
 }
}