using System;
using System.IO;
using System.Diagnostics;
using System.Text;
using System.Linq;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Windows.Controls;
using System.Windows;
using System.Threading.Tasks;
partial class Blackboard {
 static bool TextIntent(string s){
  if(String.IsNullOrWhiteSpace(s))return false;
  if(s.Length>20000)return false;
  string first=s.Split('\n')[0].Trim();
  if(Regex.IsMatch(s,@"(?i)https?://|工作区|附件|截图|本地项目|现有文件|代码库|仓库|联网查|浏览器|运行测试|执行命令|修改文件|保存到|写入文件|[a-z]:[\\/]|(?:^|\s)\.{1,2}[/\\]|(?:读取|打开|分析|编辑|查看|检查|修改|扫描|访问|修复|更新|重构|根据|参考|基于)[^，。；：\r\n]{0,32}(?:文件|目录|项目|磁盘|源码|代码库|网页|网站|路径)|\b(?:workspace|repo|repository|attached|filesystem|local file)\b|[\w-]+\.(?:tsx?|jsx?|css|html?|csv|xlsx?|docx?|pptx?|pdf|md|json|py|cs|txt)\b"))return false;
  if(Regex.IsMatch(s,@"^\s*(纯文字|纯文本|只用文字)[：:]"))return true;
  return Regex.IsMatch(first,@"(?i)^(?:请|帮我|请帮我)?(?:闭卷|纯文字题|纯文本题|只(?:写|输出|返回|给出)\s*(?:CSS\b|HTML\b|JSON\b|SQL\b|代码|文本|文字|一个数字|答案|结果)|(?:翻译|润色|改写|总结|概括|提炼|校对|缩写|扩写)(?:下列|下面|以下|这段|[：:])|把(?:下列|这段|以下|下面).{0,18}翻译|(?:用|根据|仅使用|只用)(?:题目|题内|给定|下面|以下)(?:信息|文字|文本|内容|材料)|(?:计算|求解|解答)(?:下面|以下|[：:])|(?:translate|summarize|proofread|rewrite)\s+(?:this|the following)\b)")||
   Regex.IsMatch(first,@"只(?:允许)?使用题内|仅根据给出的文字");
 }
 static bool ShortQuestion(string goal){
  string q=(goal??"").Trim();
  if(q.Length<3||q.Length>180||Regex.IsMatch(q,@"(?i)[\r\n/\\@]|文件|目录|项目|工程|工作区|仓库|代码|命令|终端|环境|本机|本地|安装|运行|执行|编译|测试|报错|日志|配置|修改|创建|生成|制作|保存|导出|查询|搜索|联网|网页|网站|下载|上传|打开|读取|查看|检查|修复|刚才|上次|以上|这个|这些|当前|现在|今天|最新|实时|近期|最近|价格|天气|新闻|版本|JSON|FOLIO|附件|截图|\w+\.[a-z]"))return false;
  return Regex.IsMatch(q,@"(?i)^(?:请帮我|请|帮我)?\s*(?:(?:简单|简要|通俗地?)?(?:描述|介绍|解释|说明|讲解|概述|简述|说说)(?:一下|下)?|什么是|何为|为什么|what is\s+|explain\s+).+|^.+(?:是什么|是什么意思|有什么区别)[？?。]?$");
 }
 static bool FastText(Record r,Job job){
  bool quick=Kind(r)==Quick;
  if(!quick&&(!r.Adaptive||Kind(r)!=Standard)||r.NoDirect||r.Team==null||!r.Team.Any(x=>x.Seat==(quick?DirectSeat:OwnerSeat)&&(x.Key=="codex"||quick&&x.Key=="dsh")))return false;
  if(job!=null)return job.Planned;
  if(r.Files.Length!=0)return false;
  if((r.Criteria??"").Split('\n').Any(x=>x.Trim()!=""&&!Regex.IsMatch(x.Trim(),@"^@(计算|JSON|包含|不含|行数)\s")))return false;
  if(Regex.IsMatch(r.Goal??"",@"(?i)演示文稿|幻灯片|(?<![a-z])(pptx?|powerpoint|word|docx)(?![a-z])"))return false;
  return TextIntent(r.Goal)||quick&&String.IsNullOrWhiteSpace(r.Criteria)&&ShortQuestion(r.Goal);
 }
 readonly Dictionary<string,List<string>> conversations=new Dictionary<string,List<string>>();
 Func<string[],object> fakeText;
 string simulatedHeader=null;
 bool TextAllowed {get{return !testing||fakeText!=null;}}
 object RoutePost(string[] turns,Binding actor,string image=null,TaskCompletionSource<string> header=null){
  CheckStop();
  if(image!=null)Need(actor.Key=="codex"&&actor.Seat==Review&&turns.Length==1&&image.StartsWith("data:image/jpeg;base64,")&&image.Length<1200000,"成品图像或复核角色无效。");
  if(fakeText!=null){
   if(testing&&header!=null&&simulatedHeader!=null)header.TrySetResult(simulatedHeader);
   return fakeText(turns);
  }
  Need(!testing&&mock==null,"测试期间禁用外部请求。");
  var c=ConnectionFor(actor);Need(c!=null,"请先在模型设置中配置 "+actor.Label+" 的兼容 API。");
  return ApiRequest(c,turns,image);
 }
 async Task DirectTurn(Entry entry,Binding actor,string prompt,string image=null,TaskCompletionSource<string> header=null){
  List<string> turns;
  if(entry.Session==null){
   entry.Session="text-"+Guid.NewGuid().ToString("N");
   conversations.Add(entry.Session,turns=new List<string>());
  }else Need(conversations.TryGetValue(entry.Session,out turns),"未找到本轮上文，已阻止错误交接。");
  turns.Add(prompt);
  entry.Phase=image==null?"文字直连":"正在核对成品图";entry.Dispatched=true;entry.DirectHttp=true;changed();
  var response=await Task.Run(()=>RoutePost(turns.ToArray(),actor,image,header));
  CheckStop();
  entry.Dispatched=Object.Equals(S(response,"sent"),true);
  Need(entry.Dispatched,"未发送。请检查对应模型的 HTTPS 接口、密钥或思考强度。");
  int code;
  if(Int32.TryParse(F(response,"http"),out code))throw new Exception(image!=null?"成品图复核 HTTP "+code+"，请检查 Codex 接口的图片支持。已暂停，未重发。":"文字直连 HTTP "+code+"，没有自动重发。请检查原有接口或关闭直连。");
  var output=F(response,"text");
  Need(!Object.Equals(S(response,"failed"),true)&&!String.IsNullOrWhiteSpace(output),"未收到可验证的完整文字回复。没有重复调用。"+actor.Label+" "+F(response,"reason"));
  entry.RequestedModel=F(response,"model");entry.RequestedEffort=F(response,"effort");
  entry.UsedModel=F(response,"actual");
  Int32.TryParse(F(response,"input"),out entry.InputTokens);
  Int32.TryParse(F(response,"output"),out entry.OutputTokens);
  int cached;if(Int32.TryParse(F(response,"cached"),out cached)&&cached>=0&&cached<=entry.InputTokens)entry.Cached=cached;
  decimal fee;if(Decimal.TryParse(F(response,"fee"),out fee)&&fee>0)entry.Fee=fee;
  turns.Add(output);
  entry.Raw=output;entry.Detail=Plain(output);entry.Phase="回复完成";
 }
 static string Meter(Record r){
  if(!r.Events.Any(e=>e.DirectHttp))return "";
  int n=r.Events.Sum(e=>e.InputTokens),m=r.Events.Sum(e=>e.OutputTokens);
  return "直连"+(n+m>0?" · 输入 "+n+" / 输出 "+m+" tokens":" · 用量未知");
 }
}
