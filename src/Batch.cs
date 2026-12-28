using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
partial class Blackboard {
 static Job FastJob(Record r){
  if(!r.Adaptive||Kind(r)!=Standard||String.IsNullOrWhiteSpace(r.Goal))return null;
  var job=ExactJob(r)??TableIntent(r);
  if(job==null&&Regex.IsMatch(r.Goal,@"^(?:批量生成|按模板生成|按模板输出|仅本机)[：:]"))
   return new Job{Kind="格式待核对",Format="txt"};
  return job;
 }
 void BatchNotice(Job job,bool fast){
  if(reading)return;
  var line=Q<TextBlock>("budget");
  if(job==null&&!fast){
   if(line.Tag!=null){line.Text=(string)line.Tag;line.Tag=null;line.ToolTip="最多发起 "+RequestCap+" 次模型请求";}
   return;
  }
  if(line.Tag==null)line.Tag=line.Text;
  if(job==null){line.Text="文字直连 · 最多 "+(mode==Quick?1:RequestCap)+" 次";line.ToolTip="启用精简提示。接入兼容 API 后可直接发送文字。";return;}
  line.Text=job.Kind=="格式待核对"?"未识别表格 · 不发送":job.Summary;
  line.ToolTip=job.Describe();
 }
 static string BudgetNote(Record r){
  string type=r.Batch??"";
  return type.Length==0?"":type+" · "+r.Events.Count(x=>x.Dispatched)+" 次模型调用";
 }
 void StoreResult(){
  string result=Result(run);if(result=="")return;
  var kind=new[]{"txt","md","json","tsv","csv"}.Contains(run.Extension)?run.Extension:"txt";
  var dlg=new Microsoft.Win32.SaveFileDialog{Title="保存交付结果",DefaultExt="."+kind,FileName="Folio-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+"."+kind,Filter=kind.ToUpperInvariant()+" 文件|*."+kind+"|纯文本|*.txt"};
  if(dlg.ShowDialog(w)!=true)return;
  try{
   if(run.Files.Any(x=>String.Equals(Path.GetFullPath(x),Path.GetFullPath(dlg.FileName),StringComparison.OrdinalIgnoreCase)))throw new Exception("请另存为新文件，保留原始材料。");
   bool table=kind=="tsv"||kind=="csv";
   if(table&&Regex.IsMatch(result,@"(?m)(^|[,\t])""?[\s]*[=+@-]")&&MessageBox.Show(w,"有单元格可能被电子表格程序解释为公式。仅在信任数据来源时保存。","保存原始数据",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
   File.WriteAllText(dlg.FileName,result,new UTF8Encoding(table));
   run.SavedPath=dlg.FileName;Save();FollowView();
  }catch(Exception e){MessageBox.Show(w,e.Message,"未保存");}
 }
 static string PromptTemplate(Job job,Sheet t){
  return "完成一个批量文案任务。你只负责设计可复用的一行纯文字模板，不需要也不能访问文件、工具、网络。列值由本机逐行填入。"+
   "必须用 {列名} 表示动态值，{#} 表示从 1 开始的行号。列名区分大小写。每个明确要求的字段都要出现。不能编造例值。"+
   "答复只写这一行模板，不加引号、说明、代码块或结束标记。如果需要逐行判断、翻译、计算、使用外部信息或无法仅靠替换完成，只写 BLOCKED。"+
   "\n可用列名（数据）："+Json().Serialize(t.Headers)+"\n要求："+job.Literal;
 }
 static string CheckTemplate(string raw,Sheet source,string[] fields){
  string s=raw.Trim();
  Need(!s.Contains("BLOCKED")&&!s.Contains("FOLIO_STATUS")&&!s.Contains(new string((char)96,3))&&!s.Any(Char.IsControl),"未取得有效单行模板。涉及逐行判断时，请去掉批量生成前缀并作为普通任务处理。");
  Need(!s.Contains("://")&&!s.Contains("www.")&&!Regex.IsMatch(s,@"(?i)<\/?[a-z]|[a-z0-9._%+-]+@[a-z0-9.-]+\.[a-z]{2,}"),"模板含外链、标记或地址，请改用明确的本机模板。");
  var unique=Regex.Matches(s,@"\{([^{}\r\n]+)\}").Cast<Match>().Select(m=>m.Groups[1].Value).Where(n=>n!="#").Distinct().ToArray();
  Need(unique.Length>0&&unique.All(n=>fields.Contains(n))&&fields.All(n=>unique.Contains(n)),"模板字段与要求不一致，未展开数据。");
  return s;
 }
 async Task RunBatch(Job j){
  Need(j.Kind!="格式待核对","未发送任务。请在第一行写模板或批量生成要求，另起一行粘贴 CSV 或附加一个 CSV / TSV 文件。请先清空其他验收要求。");
  run.Batch=j.Kind;run.Extension=j.Format;run.Active=-1;
  Note(run,j.Describe());changed();CheckStop();
  await Checkpoint(j.Describe()+"\n"+j.Rule);
  var t=await Task.Run(()=>ReadTable(j));
  CheckStop();
  string result="",template=j.Literal;int outputCount=t.Rows.Count;
  string[] fields=new string[0];
  if(j.Planned){
   Need(t.Headers.All(key=>Regex.IsMatch(key,@"\A[\p{L}\p{N}_ .\-]{1,64}\z")),"模板生成只支持中文、字母、数字和常用分隔符表头。");
   fields=t.Headers.Where(n=>j.Literal.Contains(n)).ToArray();
   Need(fields.Length>0,"请把要插入的列名写在批量生成要求中。");
   Need(!Regex.IsMatch(j.Literal,@"(?:翻译|摘要|分类|排序|按条件|筛选|分别判断|计算|随机|不重复的文案|不同的文案|求和|合计|去重|改写|逐条分析|不要使用|不包含|不要包含|不得包含)"),"这项要求涉及逐条处理或排除规则。请改用普通任务。");
   run.TemplateKey=KeyFor(run,Json().Serialize(new{rule=j.Rule,headers=t.Headers}));
   var item=MemoryFor(run,run.TemplateKey);
   if(item!=null&&ModuleHash(item.Data)==item.Hash){
    template=CheckTemplate(item.Data,t,fields);run.FromMemory=true;Note(run,"沿用你确认的模板，仅复用模板，不复用数据行。");
   }else{
   var prompt=PromptTemplate(j,t);
   var main=await Ask(0,"设计行模板",prompt,null,false,OwnerSeat);
   for(int attempt=0;attempt<2;attempt++){
    string problem;
    try{template=CheckTemplate(main.Raw,t,fields);break;}
    catch(Exception ex){
     if(attempt>0||!run.Repair||run.Limit<=1||main.Raw.Trim()=="BLOCKED")throw;
     problem=ex.Message;
    }
    main=await Ask(0,"修正模板","上次模板校验失败。"+problem+" 只可使用以下字段且每个必须出现："+Json().Serialize(fields)+"。其他要求不变。只写模板一行。",main.Session,false,OwnerSeat);
   }
   main.Detail=template;main.Brief="只使用列名 · 未发送数据行";
   }
   run.TemplateText=template;
  }
  CheckStop();
  long tick=Clock();
  if(template!=null){
   result=await Task.Run(()=>FillTemplate(t,template,fields,CheckStop));
  }else{
   var table=await Task.Run(()=>Transform(j,t));CheckStop();outputCount=table.Rows.Count;
   result=await Task.Run(()=>SerializeSheet(table,j.Format));
  }
  CheckStop();Need(!String.IsNullOrWhiteSpace(result),"结果为空，未交付。");
  var entry=new Entry{Model=-1,Seat="local",AgentName="本机",AgentKey=LocalKey,Step=0,Name=template!=null?"逐行生成":j.Kind,Phase="已完成",Detail=result,Started=tick,Finished=Clock(),
   Brief=t.Rows.Count+" 行 → "+outputCount+" 行",Raw="输入 "+t.Rows.Count+" 行，输出 "+outputCount+" 行。"};
  run.Checks="本机核对 · "+entry.Brief+" · "+(template!=null?"模板字段与行数":j.Kind=="汇总"?"汇总和总额一致":j.Kind=="去重"?"去重键数与行数一致":j.Format=="md"?"表格行数":"序列化后逐字段比对")+"。";
  run.AnswerIndex=run.Events.Count;run.Events.Add(entry);
  Note(run,"本机处理完成 · "+run.Events.Count(e=>e.Dispatched)+" 次模型请求。");
 }
}
