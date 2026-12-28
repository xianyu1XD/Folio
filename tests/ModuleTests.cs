using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Controls;
partial class Blackboard {
 async Task TestModules(List<string> log){
  stopped=busy=reading=false;files.Clear();assigned.Clear();records.Clear();scratchSchemes.Clear();savedSchemes.Clear();editor.Clear();criteria.Clear();
  profiles=Defaults();extensions.Clear();mock=a=>{throw new Exception("unexpected Orca request");};
  var lab=Path.Combine(root,"module-test-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(lab);scope=new Workspace{Id="ws",Name="test",Folder=lab};workspaceId="ws";
  Modes(Quick);Assign(DirectSeat,"codex");editor.Text="纯文本：六乘七";Need(FastText(Draft(),null),"简单档纯文字");
  Q<CheckBox>("fastText").IsChecked=false;Need(!FastText(Draft(),null),"简单档直连开关");Q<CheckBox>("fastText").IsChecked=true;editor.Clear();
  log.Add("简单档 · Codex 文字自动直连与手动关闭通过");
  Modes(Standard);Display();
  string target="做一个鹈鹕骑自行车的html动画";
  editor.Text=target;Sync();Need(PlanFor(Draft()).Kind=="ride"&&Q<TextBlock>("budget").Text.Contains("看图"),"复核提示");
  Q<CheckBox>("modules").IsChecked=false;Need(PlanFor(Draft())==null&&CurrentScheme().NoModules,"关闭分流");
  Q<CheckBox>("modules").IsChecked=true;
  foreach(var s in new[]{"做一个html动画，参考附件","给我修改当前 html 动画","用react做html动画","做一个 html 游戏动画","做一个静态网页，包含支付","只输出 html 动画代码","做个网页滚动动画"}){
   editor.Text=s;Need(PlanFor(Draft())==null,s);
  }
  editor.Text=target;
  var draft=Draft();draft.Files=new[]{"demo.png"};Need(PlanFor(draft)==null,"附件");
  draft=Draft();draft.Limit=1;Need(PlanFor(draft)==null,"上限");
  draft=Draft();draft.Criteria="不要修改文件";Need(PlanFor(draft)==null,"验收");
  Modes(Complex);Need(PlanFor(Draft()).Parts.Count==3,"三模块");
  Modes(Standard);
  log.Add("并行 · 附件、编辑、上限、独立开关、复杂档分工检查通过");
  target="制作小船航行的html动画";editor.Text=target;
  string sky="const grad=ctx.createLinearGradient(0,0,0,720);grad.addColorStop(0,'#f9ca87');grad.addColorStop(1,'#269bbb');ctx.fillStyle=grad;ctx.fillRect(0,0,1200,720)";
  string header="//PLAN {\"period\":6000,\"beats\":[0,2100,4100],\"plane\":625,\"box\":[350,120,700,420],\"action\":\"船在画面中部左右移动\"}\n";
  string subject=header+"let b=20;ctx.fillStyle='navy';ctx.fillRect(450+b*Math.cos(t*8),170,160,160)";
  Func<string,object> reply=content=>Json().DeserializeObject(Json().Serialize(new{sent=true,text=content,model="test",actual="test",effort="high",input=24,output=80}));
  int calls=0,images=0;
  Func<string,string,string> pass=(pin,status)=>Json().Serialize(new{id=pin,status,part="none",frames=run.ModuleType=="page"?new[]{1,2}:new[]{1,5,9,10,11},evidence="桌面和手机均可见完整主体，边缘没有裁切，留白完整",fix=""});
  Func<string,string> fail=pin=>Json().Serialize(new{id=pin,status="FAIL",part="subject",frames=new[]{5,8},evidence="第5帧和第8帧的主体边缘都有明显穿透",fix="修正第八帧的动作"});
  fakeVision=(prompt,img,pin)=>{
   Need(!prompt.Contains(pin)&&img.StartsWith("data:image/jpeg;base64,/9j/")&&img.Length>5000,"图片或编号异常");
   images++;return pass(pin,"PASS");
  };
  Func<string[],object> ok=t=>{
   if(t[0].StartsWith("{"))return reply(t[0]);
   Interlocked.Increment(ref calls);
   if(t[0].Contains("铺满全屏")){
    Need(t[0].Contains("船在画面中部")&&!t[0].Contains("ctx.fillRect")&&run.Events[0].Finished>0,"未收到真实设计");
    return reply(sky);
   }
   return reply(t[0].Contains("修正第八帧")?subject.Replace("450+b","474+b"):subject);
  };
  localChecks.Clear();changed=delegate{};
  var fastPlan=PlanFor(Draft());Need(fastPlan.Fast&&fastPlan.Parts.All(p=>p.Seat==Research),"绘制角色");
  fakeText=t=>{
   if(t[0].StartsWith("{"))return reply(t[0]);
   Need(t[0].Contains(Divide)&&t[0].Contains("第一段（主体）")&&t[0].Contains("第二段（背景）"),"缺少联合设计");
   calls++;return reply(subject+"\n"+Divide+"\n"+sky+";E(250+q,128,60,28,'#fff')");
  };
  run=Draft();run.Limit=2;await Execute();
  Need(calls==1&&images==1&&run.State=="已完成"&&run.Events.Count(e=>e.Dispatched)==2&&run.Checks.Contains("实测主体")&&File.Exists(run.Artifact),"短流程 "+run.Error);
  var paired=Json().Deserialize<Record>(Json().Serialize(run));records.Add(paired);
  log.Add("中等动画 · 同次绘制两层，共享时钟，一次浏览器启动，含成品图复核共两次请求");
  editor.Text="复用："+target;
  fakeText=t=>{throw new Exception("Unexpected paired call");};
  run=Draft();await Execute();Need(run.State=="已完成"&&run.Events.All(e=>!e.Dispatched)&&images==1,"双层命中 "+run.Error);
  log.Add("中等动画 · 分离缓存及相同成品凭证命中，零模型调用");
  records.Clear();editor.Text=target;
  fakeVision=(p,img,pin)=>fail(pin);
  fakeText=t=>reply(t[0].StartsWith("{")?t[0]:subject+"\n"+Divide+"\n"+sky);
  run=Draft();run.Limit=3;run.Repair=true;await Execute();
  Need(run.State=="已暂停"&&run.Artifact==null&&run.RetryPart=="subject"&&run.Events.Count(e=>e.Dispatched)==2,"复核拒绝后预算检查 "+run.Error);
  records.Add(Json().Deserialize<Record>(Json().Serialize(run)));
  editor.Text="复用："+target;
  fakeText=t=>{
   if(t[0].StartsWith("{"))return reply(t[0]);
   Need(!t[0].Contains(Divide)&&t[0].Contains("修正第八帧"),"只修失败图层");return reply(subject.Replace("450+b","466+b"));
  };
  fakeVision=(p,img,pin)=>pass(pin,"PASS");
  run=Draft();await Execute();
  Need(run.State=="已完成"&&run.Events.Count(e=>e.Dispatched)==2&&run.Events.Any(e=>e.Name=="场景与视差"&&e.Phase=="已复用"),"局部续做 "+run.Error);
  log.Add("中等动画 · 拒绝后只修主体，保留原背景，成品变化强制重新复核");
  records.Clear();editor.Text=target;
  calls=images=0;
  fakeVision=(prompt,img,pin)=>{Need(img.Length>5000&&!prompt.Contains(pin),"图片无效");images++;return pass(pin,"PASS");};
  fakeText=ok;
  Assign(Research,"claude");Need(!PlanFor(Draft()).Fast,"自选协作方保留独立交接");
  run=Draft();await Execute();
  Need(calls==2&&images==1&&run.State=="已完成"&&File.Exists(run.Artifact)&&run.Events[0].Finished<=run.Events[1].Started&&run.Checks.Contains("四档")&&!Json().Serialize(run).Contains("data:image/jpeg"),"交接失败 "+run.Error);
  var prior=Json().Deserialize<Record>(Json().Serialize(run));records.Add(prior);
  log.Add("主设计先行 · 交接真实布局，三屏渲染，成品图模拟复核，历史不存图片");
  fakeText=t=>{throw new Exception("意外重复调用");};
  editor.Text="复用："+target;run=Draft();await Execute();
  Need(run.State=="已完成"&&run.Artifact!=prior.Artifact&&run.Events.All(e=>!e.Dispatched)&&File.Exists(prior.Artifact),"复用失败 "+run.Error);
  log.Add("复用 · 历史反序列化后 0 请求，重新验收，保留原件");
  var paused=Json().Deserialize<Record>(Json().Serialize(prior));paused.State="已暂停";paused.Artifact=null;paused.ArtifactHash=null;paused.AnswerIndex=-1;
  paused.Events.RemoveAt(paused.Events.Count-1);paused.Repair=true;
  run=paused;reading=true;records.Add(run);Display();
  Need(Q<Button>("saveAnswer").Content.ToString()=="本机重组","重组入口");
  await LocalRebuild();
  Need(run.State=="已完成"&&run.Events.All(x=>!x.Dispatched)&&File.Exists(run.Artifact)&&records.Contains(paused)&&paused.State=="已暂停","本机重组");
  paused.VisionProof=null;Need(RebuildPlan(paused)==null,"旧记录错误放行");paused.VisionProof=prior.VisionProof;
  paused.Events.RemoveAt(0);Need(RebuildPlan(paused)==null,"缺失模块不能重组");
  log.Add("重组 · 参数 b 与局部变量同名，复用暂停记录，零请求，原记录保留，缺少模块时拦截");
  reading=false;changed=delegate{};Display();
  records.Clear();calls=0;editor.Text=target;
  run=Draft();run.Limit=2;fakeText=ok;await Execute();
  Need(run.State=="已暂停"&&calls==0&&run.Error.Contains("上限不足"),"预算不足时不得出发");
  fakeText=a=>{
   if(a[0].StartsWith("{"))return reply(a[0]);
   Interlocked.Increment(ref calls);
   if(a[0].Contains("铺满全屏"))return reply(sky);
   return reply(a[0].Contains("检测错误")?subject:header+"ctx.wrongFunction()");
  };
  run=Draft();run.Repair=true;run.Limit=4;await Execute();
  Need(run.State=="已完成"&&calls==3&&run.Events.Count(e=>e.Name.StartsWith("修正"))==1,"只修正失败项 "+run.Error);
  log.Add("预检 · 拦截主体故障，修正后才交接，预算不足零发送");
  int reviews=0;
  fakeText=ok;fakeVision=(prompt,img,pin)=>++reviews==1?fail(pin):pass(pin,"PASS");
  run=Draft();run.Repair=true;run.Limit=5;await Execute();
  Need(run.State=="已完成"&&reviews==2&&run.Events.Count(e=>e.Dispatched)==5&&run.Events.Count(e=>e.Name=="场景与视差")==1,"定向返工 "+run.Error);
  log.Add("看图拒绝 · 仅重做主体，重新渲染和复核，5 次模拟请求");
  reviews=0;run=Draft();run.Repair=true;run.Limit=3;await Execute();
  Need(run.State=="已暂停"&&run.Artifact==null&&run.RetryPart=="subject"&&run.Events.Count(e=>e.Dispatched)==3,"预算不足禁止发布 "+run.Error);
  records.Add(Json().Deserialize<Record>(Json().Serialize(run)));editor.Text="复用："+target;
  run=Draft();await Execute();
  Need(run.State=="已完成"&&reviews==2&&run.Events.Count(e=>e.Dispatched)==2&&run.Events[0].Name=="修正主体与动作","局部续做 "+run.Error);
  records.Clear();editor.Text=target;
  log.Add("续做 · 三次上限不发布，重新打开后复用背景，只修主体和复核");
  foreach(var bad in new[]{pass("000000","PASS"),pass("111111","UNKNOWN"),"PASS","{}"}){
   bool refused=false;try{Verdict(bad,"111111",11,PlanFor(Draft()));}catch{refused=true;}
   Need(refused,"复核缺失或未知不应发布");
  }
  bool identical=false;try{RequireChange(subject,subject);}catch{identical=true;}Need(identical,"相同模块重复复核");
  log.Add("复核 · 错误图号、未知、无证据、重复提交、纯文本通过均拦截");
  calls=0;
  fakeText=a=>{Interlocked.Increment(ref calls);return a[0].Contains("铺满全屏")?Json().DeserializeObject("{\"sent\":true,\"http\":429}"):reply(subject);};
  run=Draft();run.Repair=true;await Execute();
  Need(run.State=="已暂停"&&calls==2&&run.Artifact==null&&run.Error.Contains("429"),"接口失败不重发");
  log.Add("分层 · 限流不重发，禁止半成品交付");
  editor.Text="做一个鹈鹕钓鱼的html动画";var fish=PlanFor(Draft());
  Need(fish.Parts.All(p=>p.Prompt.Contains("浮漂"))&&fish.Parts[0].Prompt.Contains("持竿垂钓"),"交互约定");
  fakeText=a=>reply(a[0].Contains("铺满全屏")?sky+";ctx.fillRect(Math.sin(t)*20,0,80,50)":header+"ctx.fillStyle='red';ctx.fillRect(400,160,110,170)");
  run=Draft();await Execute();Need(run.State=="已暂停"&&run.Error.Contains("主体图层"),"识别静态主体 "+run.Error);
  log.Add("动画 · 统一钓具与水面约定，主体独立预检，拦截静止主体");
  var triple=new AssemblyPlan{Kind="ride",Title="测试"};
  string rider=@"{""body"":[[""#ffffff"",""M420 240 L584 241 L584 360 L420 360 Z"",4]],""head"":[[""#ffffff"",""M570 100 L700 100 L700 250 L570 250 Z"",5]],""eye"":[620,150],""foot"":""#ff5522"",""scarf"":""#88bbcc""}";
  string coast=@"{""sky"":""#66bbdd"",""cloud"":""#bbbbbb"",""hill"":""#227766"",""water"":""#2288bb"",""road"":""#bc9876"",""sun"":""#ffa655"",""art"":[[""#ffffff"",""M20 40 L80 40 L80 120 Z"",1]],""theme"":""sea""}";
  triple.Parts.Add(new Piece{Key="subject",Source=rider});
  triple.Parts.Add(new Piece{Key="sky",Source=coast});
  triple.Parts.Add(new Piece{Key="detail",Source="ctx.fillRect(410,350,40,20)"});
  var blocked=await Task.Run(()=>CheckParts(triple));
  Need(F(blocked,"error").StartsWith("detail:"),"骑行前景归因 "+F(blocked,"error"));
  log.Add("骑行 · 校验第三层前景安全区，越界归因到前景");
  triple.Kind="scene";triple.Parts[0].Source=subject;triple.Parts[1].Source=sky;
  triple.Parts[2].Source="ctx.fillRect(300,100,500,350)";
  var occluded=await Task.Run(()=>CheckParts(triple));
  Need(F(occluded,"error").StartsWith("detail:")&&F(occluded,"error").Contains("遮挡"),"前景遮挡 "+F(occluded,"error"));
  log.Add("分层 · 按实际轮廓检测前景遮挡，拒绝合成");
  Assign(Research,"dsh");
  editor.Text="做一个小兔抱球的 HTML 动画";
  var handover=PlanFor(Draft());Need(!handover.Fast&&handover.Kit&&handover.Parts[0].Seat==OwnerSeat,"角色交接");
  string design=header.Trim().Replace("{","{\"palette\":[\"#2288bb\",\"#fff000\",\"#ffffff\"],");
  simulatedHeader=design;
  var ready=new ManualResetEventSlim(false);
  fakeText=request=>{
   if(request[0].StartsWith("{"))return reply(request[0]);
   if(request[0].Contains("铺满全屏")){
    Need(request[0].Contains("#2288bb")&&request[0].Contains("船在画面中部")&&!request[0].Contains("fillRect"),"流式设计");
    ready.Set();return reply("function(ctx,t,b){"+sky+";E(120+q,100,30,12,'white')}");
   }
   Need(ready.Wait(5000),"未并行交接");
   return reply(design+"\n"+subject.Substring(header.Length));
  };
  run=Draft();await Execute();
  Need(run.State=="已完成"&&run.Events[0].Finished>=run.Events[1].Started&&run.Events.Count(e=>e.Dispatched)==3,"实时设计交接 "+run.Error);
  log.Add("流式协作 · 主绘完成前启动环境绘制，共享时钟及完整函数包装通过，交付前三屏复核");
  ready.Reset();
  fakeText=request=>{
   if(request[0].Contains("铺满全屏")){ready.Set();return reply(sky);}
   Need(ready.Wait(5000),"未交接预告设计");
   return reply(design.Replace("625","620")+"\n"+subject.Substring(header.Length));
  };
  run=Draft();await Execute();
  Need(run.Artifact==null&&run.Error.Contains("不一致"),"实时设计冲突 "+run.Error);
  simulatedHeader=null;
  log.Add("流式协作 · 完整设计与预告不一致时拦截");
  fakeText=request=>reply(request[0].StartsWith("{")?request[0]:request[0].Contains("铺满全屏")?sky:subject);
  run=Draft();await Execute();
  Need(run.State=="已完成"&&run.Events[1].Started>=run.Events[0].Finished,"非流式回退 "+run.Error);
  log.Add("直连 · 无流式输出时以完整回复交接，不重复请求");
  editor.Text="做一个会说话的鹈鹕钓鱼的 HTML 动画";
  var fishing=PlanFor(Draft());Need(fishing.Rod&&!fishing.Fast,"钓具");
  fishing.Parts[0].Source="E(300,240,30,35,'red');rod(442,351,565,6)";
  fishing.Parts[1].Source=sky;
  fishing.Parts[0].Source="Function('return 1')();E(300,240,110,140,'red');rod(442,351,565,6)";
  var dynamicScript=await Task.Run(()=>CheckParts(fishing));
  Need(F(dynamicScript,"error").Contains("外部操作"),"不得接受动态构造函数");
  log.Add("隔离执行 · 支持绘制函数包装，拦截动态构造函数");
  fishing.Parts[0].Source="E(300,240,30,35,'red');rod(442,351,565,6)";
  var flipped=new Piece{Key="sky",Source="ctx.fillRect(0,0,1200,245);var water=grad(245,720,'red','blue');ctx.fillStyle=water;ctx.fillRect(245,0,1200,475)"};
  var lake=new AssemblyPlan{Kind="scene",Kit=true,Layout="{\"plane\":245}"};
  Need(ScreenLayer(lake,flipped).EndsWith("(0,245,1200,475)"),"水面横纵校正");
  flipped.Source=flipped.Source.Replace("245,720","264,720");
  Need(ScreenLayer(lake,flipped)==flipped.Source,"非匹配渐变不应改写");
  log.Add("画面布局 · 交接平面、纵向渐变和上下两层高度完全一致时才校正背景坐标");
  var tiny=await Task.Run(()=>CheckParts(fishing));
  Need(F(tiny,"error").Contains("可见面积太小"),"主角太小 "+F(tiny,"error"));
  fishing.Parts[0].Source="E(300,240,110,140,'red');rod(442,351,565,6)";
  fishing.Parts[0].Source="(ctx, t) => {"+fishing.Parts[0].Source+"};";
  fishing.Parts[1].Source="function(ctx,t){\n"+sky+"\n}";
  var working=await Task.Run(()=>CheckParts(fishing));
  Need(F(working,"error")==""&&F(working,"image").Length>5000,"钓具 "+F(working,"error"));
  log.Add("组装 · 双参数匿名环境函数与双参数箭头主体保留画笔、时间和绘制工具");
  log.Add("交互动画 · 三屏取帧与接触点控制，拦截面积过小的主角");
  foreach(var task in new[]{"做一个鹈鹕钓鱼的html动画","做一个白猫在夕阳下的湖边木码头持竿钓鱼的HTML动画。白猫戴黄色渔夫帽，浮漂下沉后提竿钓起鱼。","做一个小熊坐船的HTML动画","做一个小兔在湖边挥手的html动画"}){
   editor.Text=task;var composition=PlanFor(Draft());
   Need(composition!=null&&composition.Species!=null&&!composition.Fast&&composition.Parts[0].Seat==OwnerSeat,"组件识别 "+task);
  }
  foreach(var task in new[]{"做一个鹈鹕钓鱼的HTML动画，带着两只小鸟","做一个猫和兔子钓鱼的html动画","做一个狐狸在船上钓鱼的html动画","做一个猫咪钓鱼的html动画，时长12秒","做一个熊猫钓鱼的html动画"}){
   editor.Text=task;var custom=PlanFor(Draft());Need(custom==null||custom.Species==null,"特殊需求应自由绘制 "+task);
  }
  log.Add("组件选择 · 覆盖垂钓、乘船、挥手。多人、特殊道具、时长和未支持物种保留自由绘制");
  string goal53="做一个戴黄色渔夫帽的鹈鹕钓鱼的html动画";
  editor.Text=goal53;
  var hero53=Json().Serialize(new{coat="#fffaf2",hat="#ffcd38",scarf="#e65143",fish="#f27b46",wood="#c88148",accent="#ffad47",energy=100});
  var sky53=Json().Serialize(new{zenith="#6472ab",glow="#ffa06d",mountain="#706083",water="#5679a1",light="#fff5b7",sunX=869,sunY=240,wind=12,detail="birds",shore="reeds"});
  var plan53=PlanFor(Draft());
  plan53.Parts[0].Source=hero53.Replace("#fffaf2","red');alert(1)");
  bool injected=false;try{ActorData(plan53);}catch{injected=true;}Need(injected,"只可注入经过验证的参数");
  plan53.Parts[1].Source=sky53.Replace("869","0");
  bool outside=false;try{EnvironmentData(plan53.Parts[1]);}catch{outside=true;}Need(outside,"环境参数越界");
  log.Add("组件校验 · 拒绝非法色值和越界构图");
  records.Clear();
  int designs=0,worlds=0,reviews53=0;
  fakeVision=(request,img,pin)=>{reviews53++;Need(img.Length>6000&&!request.Contains(pin),"图像检查");return pass(pin,"PASS");};
  fakeText=v=>{
   if(v[0].StartsWith("{"))return reply(v[0]);
   if(v[0].Contains("zenith")){
    Need(v[0].Contains("#ffcd38")&&v[0].Contains("pelican")&&!v[0].Contains("function("),"交接仅限角色参数");
    worlds++;return reply(sky53);
   }
   designs++;return reply(hero53);
  };
  run=Draft();await Execute();
  Need(run.State=="已完成"&&designs==1&&worlds==1&&reviews53==1&&ModelUsage(run).Contains("312"),"角色与环境设计或用量核算 "+run.Error);
  records.Add(Json().Deserialize<Record>(Json().Serialize(run)));
  log.Add("首次生成 · 模型独立设计两层，本机生成与三屏采样，按模型统计模拟请求");
  editor.Text="复用："+goal53;run=Draft();await Execute();
  Need(run.State=="已完成"&&run.Events.All(e=>!e.Dispatched)&&reviews53==1&&ModelUsage(run).Contains("0 次"),"复用不应重复计费 "+run.Error);
  log.Add("复用 · 同配置同成品本机复验，零模型请求");
  editor.Text=goal53;records.Clear();
  fakeText=v=>reply(v[0].StartsWith("{")?v[0]:v[0].Contains("zenith")?(v[0].Contains("检测错误")?sky53:sky53.Replace("869","2")):hero53);
  run=Draft();run.Repair=true;run.Limit=4;await Execute();
  Need(run.State=="已完成"&&run.Events.Count(e=>e.Dispatched)==4&&run.Events.Count(e=>e.Name=="修正场景与视差")==1&&ModelUsage(run).Contains("416"),"局部返工核算 "+run.Error);
  log.Add("返工 · 环境越界只重做环境，校验后计入全部四次请求");
  records.Clear();
  editor.Text="做一个静态产品介绍网页";
  fakeText=a=>reply(a[0].StartsWith("{")?a[0]:a[0].Contains("独立精美")?"<svg viewBox='0 0 800 600'><rect width='800' height='600' fill='teal'/></svg>":"<style>main{max-width:670px}</style><main>这是一个完整的响应式测试页面<!--ART--></main>");
  run=Draft();await Execute();Need(run.State=="已完成"&&run.Checks.Contains("插图"),"页面 "+run.Error);
  log.Add("页面 · 正文与独立 SVG 插图组装，宽窄屏无溢出");
  editor.Text="做一个HTML矩形面积计算器";
  string contract=@"{""fields"":[{""id"":""w"",""label"":""宽""},{""id"":""h"",""label"":""高""}],""label"":""面积"",""tests"":[{""values"":[1,2],""expected"":2},{""values"":[3,4],""expected"":12},{""values"":[0.5,7],""expected"":3.5}]}";
  int specReady=0;
  fakeText=a=>{
   if(a[0].Contains("设计接口")){Interlocked.Increment(ref specReady);return reply(contract);}
   Need(specReady==1&&a[0].Contains("面积")&&!a[0].Contains("expected"),"先验收接口再执行，答案隔离");
   return reply(a[0].Contains("solve(input)")?"return input.w*input.h;":"<main><form><input name='w' type='number' step='any'><br><input name='h' type='number' step='any'><button type='submit'>提交</button><output></output></form></main>");
  };
  run=Draft();await Execute();
  Need(run.State=="已完成"&&run.Checks.Contains("3 组")&&run.Events.Count(e=>e.Dispatched)==3,"计算器 "+run.Error);
  log.Add("计算器 · 先约定接口，独立生成交互和逻辑，手机和桌面合计六次提交校验");
  fakeText=null;fakeVision=null;mock=null;records.Clear();editor.Clear();reading=false;Display();
  foreach(var f in Directory.GetFiles(lab,"Folio-*.html"))File.Delete(f);
  Directory.Delete(lab);
 }
}
