using System;
using System.Linq;
using System.Text;
using System.IO;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Globalization;

partial class Blackboard {
 sealed class Sample {
  public string Key,Group,Strategy,Space,Lead;
  public bool Complete,Measured,First,Assisted,Repair,Accepted;
  public double Seconds;
  public int Calls,Unknown;
  public long Input,Output;
  public decimal? Cost;
 }
 sealed class MemoryItem {
  public string Key,Space,Kind,When,Data,Hash,File,Proof,Source;
 }
 sealed class Rate { public decimal In,Out,Cache; }
 sealed class Journal {
  public List<Sample> Stats=new List<Sample>();
  public List<MemoryItem> Items=new List<MemoryItem>();
  public Dictionary<string,Rate> Rates=new Dictionary<string,Rate>();
 }
 bool testAnalytics=false;
 Journal journal=new Journal();
 string journalStamp,writeIssue="";
 string JournalFile(){return Path.Combine(PrefDir(),"performance-v1.bin");}
 void ReadJournal(){
  try{
   var file=JournalFile();if(!File.Exists(file))return;
   byte[] bytes=File.ReadAllBytes(file);var log=Json().Deserialize<Journal>(Unprotect(bytes));
   Need(log!=null&&log.Items!=null&&log.Stats!=null&&log.Rates!=null,"数据异常");
   journal=log;journalStamp=Digest(bytes);
  }catch{writeIssue="无法读取分析记录，已暂停更新，原文件未更改。";}
 }
 bool CommitJournal(){
  if(testing)return true;
  if(writeIssue!="")return false;
  try{
   var file=JournalFile();
   Need((File.Exists(file)?Digest(File.ReadAllBytes(file)):null)==journalStamp,"记录已变化");
   var bytes=Protect(Json().Serialize(journal));WriteAtomic(file,bytes);journalStamp=Digest(bytes);return true;
  }catch{writeIssue="运行分析未保存，请核对是否有其他窗口正在运行。";return false;}
 }
 static string SpaceOf(Record r){return ModuleHash("workspace:"+r.WorkspaceKey);}
 static string Family(Record r){
  if(LocalCommand(r))return "本机构建与测试";
  var job=FastJob(r);if(job!=null)return job.Kind;
  var doc=PaperFor(r);if(doc!=null)return doc.Label;
  if((r.Criteria??"").Contains("@构建")||(r.Criteria??"").Contains("@测试"))return "开发验收";
  if(Regex.IsMatch(r.Goal??"",@"(?i)动画|html|网页"))return "网页与动画";
  if(Regex.IsMatch(r.Goal??"",@"(?i)迁移|部署|仓库|项目|代码|重构|调试|编译|修复|python|sql|脚本"))return "开发";
  if(r.Files.Length>0)return "附件处理";
  return FastText(r,null)?"纯文字":"综合";
 }
 static string LeadKey(Record r){
  return ModuleHash(Kind(r)+"|"+Json().Serialize(r.Team)+"|"+r.NoDirect+"|"+r.NoModules);
 }
 static string KeyFor(Record r,string template=null){
  return ModuleHash(Json().Serialize(new{v=2,space=SpaceOf(r),team=LeadKey(r),goal=template??r.Goal,criteria=r.Criteria}));
 }
 static string PinKind(Record r){
  if(r==null||r.State!="已完成"||!r.Adaptive||String.IsNullOrEmpty(r.WorkspaceKey)||r.FromMemory||r.NoDirect)return "";
  if(r.TemplateKey!=null&&r.TemplateText!=null)return "行模板";
  if(r.Files.Length>0||!String.IsNullOrEmpty(r.Criteria)||Regex.IsMatch(r.Goal,@"(?i)今天|昨日|昨天|最新|现在|目前|本周|实时|随机|重新|不同|当前|另一|today|latest|random|now\b|上线|生产环境|数据库迁移|批量删除|权限变更|支付|回滚|法律意见|用药|财务预测|资金转账|独立复核|独立审查"))return "";
  if(r.Artifact!=null&&r.VisionProof!=null&&(PaperFor(r)!=null||PlanFor(r)!=null))return "作品";
  if(FastText(r,null)&&r.Batch==""&&r.Events.Any(x=>x.Dispatched)&&Result(r).Length<=40000)return "正文";
  return "";
 }
 MemoryItem MemoryFor(Record r,string templateKey=null){
  if(!r.Adaptive||r.NoDirect||String.IsNullOrEmpty(r.WorkspaceKey)||writeIssue!="")return null;
  if(journal.Items.Count==0)return null;
  if(templateKey==null&&(r.Files.Length!=0||!String.IsNullOrEmpty(r.Criteria)||(!FastText(r,null)&&PaperFor(r)==null&&PlanFor(r)==null)))return null;
  var key=templateKey??KeyFor(r);
  return journal.Items.FirstOrDefault(x=>x.Key==key&&x.Space==SpaceOf(r)&&((x.Kind=="行模板")== (templateKey!=null)));
 }
 void SaveItem(Record r){
  string kind=PinKind(r);Need(kind!="","此任务不能记忆。");
  string key=r.TemplateKey??KeyFor(r);var old=journal.Items;
  var next=old.Where(x=>x.Key!=key).ToList();
  if(next.Count==old.Count){
   Need(next.Count<64,"已存 64 项，请在运行分析中清理。");
   var m=new MemoryItem{Source=r.Id,Kind=kind,Space=SpaceOf(r),Key=key,When=DateTime.Now.ToString("yyyy-MM-dd HH:mm"),File=r.Artifact,Proof=r.VisionProof,Data=r.TemplateText??Result(r)};
   m.Hash=m.File==null?ModuleHash(m.Data):r.ArtifactHash;
   Need(m.Data.Length<=40000,"内容超过记忆上限。");
   next.Insert(0,m);
  }
  journal.Items=next;
  if(!CommitJournal()){journal.Items=old;throw new Exception(writeIssue);}
 }
 async Task<bool> Replay(){
  var item=MemoryFor(run);if(item==null)return false;
  if(item.File==null){
   if(!FastText(run,null)||String.IsNullOrWhiteSpace(item.Data)||ModuleHash(item.Data)!=item.Hash)return false;
   if(WantsJson(run))new JsonLayout(item.Data,false).Render();
  }else{
   bool valid=false;
   try{
    valid=scope!=null&&Directory.Exists(scope.Folder)&&
     String.Equals(Path.GetDirectoryName(item.File).TrimEnd('\\'),Path.GetFullPath(scope.Folder).TrimEnd('\\'),StringComparison.OrdinalIgnoreCase)&&
     (File.GetAttributes(scope.Folder)&FileAttributes.ReparsePoint)==0&&(File.GetAttributes(item.File)&FileAttributes.ReparsePoint)==0&&
     item.Proof!=null&&(PaperFor(run)!=null||PlanFor(run)!=null)&&Pin(item.File)==item.Hash;
   }catch{valid=false;}
   if(!valid){Note(run,"记忆中的成品已变化或移走，按原要求重新制作。");return false;}
  }
  await Checkpoint("将使用你保存的"+item.Kind+"，不发送模型请求。\n"+Body(run));CheckStop();
  run.Batch="已确认的"+item.Kind;run.FromMemory=true;
  run.Checks="已核对工作区、模型配置、要求与内容指纹 · 保存于 "+item.When;
  run.Artifact=item.File;run.ArtifactHash=item.File==null?null:item.Hash;run.VisionProof=item.Proof;
  LocalDelivery("复用已确认成果",item.File==null?item.Data:"已核对原作品，无需重新生成。\n"+item.File);
  return true;
 }
 static string PriceKey(Entry e){return e.AgentKey+" / "+(String.IsNullOrEmpty(e.UsedModel)?e.RequestedModel:e.UsedModel);}
 decimal? Estimate(IEnumerable<Entry> calls){
  decimal total=0;
  foreach(var e in calls.Where(x=>x.Dispatched)){
   Rate rate;
   if(e.InputTokens<=0||e.OutputTokens<=0||!journal.Rates.TryGetValue(PriceKey(e),out rate)||e.Cached<0&&rate.Cache!=rate.In||e.AgentKey=="claude")return null;
   int hit=Math.Max(0,e.Cached);
   total+=((e.InputTokens-hit)*rate.In+hit*rate.Cache+e.OutputTokens*rate.Out)/1000000M;
  }
  return total;
 }
 void Observe(Record r){
  if((testing&&!testAnalytics)||r.State=="已停止"||r.Finished<r.Started||r.FromMemory)return;
  var calls=r.Events.Where(e=>e.Dispatched).ToList();
  bool done=r.State=="已完成";
  bool retry=r.Events.Any(e=>Regex.IsMatch(e.Name??"","修正|返工|重做"))||r.Checks.Contains("未通过 · ")||r.Checks.Contains("失败 · ");
  bool evidence=done&&(!String.IsNullOrWhiteSpace(r.Checks)||r.Events.Any(e=>e.Seat==Review&&e.Raw!=null)||!r.Adaptive&&(Kind(r)==Standard||Kind(r)==Complex));
  var sample=new Sample{Key=r.Id,Space=SpaceOf(r),Group=Family(r),Strategy=Strategy(r),Lead=LeadKey(r),
   Complete=done,Measured=evidence||(!done&&r.State!=Replied),First=evidence&&!retry,Repair=retry,Assisted=calls.Any(e=>e.Seat==Research||e.Seat==Judge),
   Accepted=evidence,Seconds=(r.Finished-r.Started)/1e7,Calls=calls.Count,Cost=Estimate(calls),
   Input=calls.Sum(e=>(long)e.InputTokens),Output=calls.Sum(e=>(long)e.OutputTokens),Unknown=calls.Count(e=>e.InputTokens==0||e.OutputTokens==0)};
  journal.Stats.RemoveAll(x=>x.Key==sample.Key);
  journal.Stats.Insert(0,sample);
  if(journal.Stats.Count>240)journal.Stats.RemoveRange(240,journal.Stats.Count-240);
  CommitJournal();
 }
 sealed class DispatchPolicy {
  public bool Review,Compact,Reserve,Assist;
  public string Why;
 }
 DispatchPolicy Decide(Record r){
  var family=Family(r);string lead=LeadKey(r),space=SpaceOf(r);
  var past=journal.Stats.Where(x=>x.Space==space&&x.Group==family&&x.Lead==lead&&x.Calls>0&&x.Measured).Take(10).ToList();
  bool text=FastText(r,null);
  bool risk=Regex.IsMatch(Body(r),@"(?i)上线|生产环境|数据库迁移|批量删除|权限变更|支付|回滚|法律意见|用药|财务预测|资金转账|独立复核|独立审查");
  int bad=past.Count(x=>!x.First);
  bool unstable=past.Count>=3&&bad*3>=past.Count&&bad>=2;
  bool review=Kind(r)==Complex||risk||unstable;
  var solo=past.Where(x=>!x.Assisted&&x.First).ToList();
  var team=past.Where(x=>x.Assisted&&x.First).ToList();
  bool preferSolo=solo.Count>=2&&team.Count>=2&&!unstable&&
    (team.Average(x=>x.Seconds)>solo.Average(x=>x.Seconds)*1.35||team.Concat(solo).All(x=>x.Cost.HasValue)&&team.Average(x=>x.Cost.Value)>solo.Average(x=>x.Cost.Value)*1.35M);
  bool protect=r.Repair&&bad>0&&r.Limit<=(review?5:3);
  return new DispatchPolicy{Review=review,Compact=text&&!risk&&r.Goal.Length<=4000,Reserve=protect,Assist=!preferSolo&&!protect,
   Why=family+" · "+(risk?"高影响操作，保留复核":unstable?"最近 "+past.Count+" 次有 "+bad+" 次未一次通过，升级复核":review?"独立复核":text?"直接使用题内材料":"主模型执行")+
    (protect?" · 给修正留出预算":preferSolo?" · 同配置协助耗时或费用偏高，优先独立完成":"")};
 }
}
