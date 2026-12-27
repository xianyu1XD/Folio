using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

partial class Blackboard {
 const string LocalKey="folio.local";
 const int TableInput=600000,TableOutput=500000,MaxTableRows=10000;
 const string TableGuide="中等档可直接写「计算：(125-8)*4」。也可在首行写「格式化 JSON」「压缩 JSON」或「按行去重，保留原顺序」，下一行开始放原文。\n\n中等档开启按需调度时可用。把要求放在第一行，空一行粘贴 CSV 或 TSV，或拖入一份 UTF-8 表格。也支持用三反引号围住数据。普通任务仍按原方式执行。\n\n只在本机处理，不发给模型\n\n将 CSV 转成 JSON 数组，所有值保留为字符串\nCSV 转 Markdown 表格\n按门店分组，金额求和，按金额降序，输出 CSV\n按订单号去重，保留最后一条，输出 CSV\n按模板生成：{姓名}，订单 {订单号} 已确认。\n\n模板可用 {列名} 和 {#}（行号）。模板里的文字原样保留。分组保留列名，默认按首次出现顺序，金额用十进制计算。去重按保留行的原顺序。CSV 和 TSV 首行是列名。\n\n让模型设计格式，再由本机逐行填入\n\n批量生成：按原顺序给每位客户写一句发货提醒。包含姓名、订单号、物流公司，每行一条。\n\n此写法只适用于同一套文字格式。把所有要使用的列名在要求中写明。主模型收到要求和列名，不接收表格行。需逐条推理、翻译、分类或分析时请直接描述任务，不加「批量生成：」。批量处理不运行外部代码。需要其他验收要求时请使用普通任务。\n\n只有输入框下方明确出现「本机」才会使用这条路径。点击预览可核对。可从交付页保存完整结果。";
 sealed class Job {
  public string Kind,Rule,Group,Field,Literal,Format,Inline,Attachment;
  public bool Last,Descending,Ascending;
  public bool Planned {get{return Kind=="文案模板";}}
  public string Summary {get{return Planned?"模型设计模板 · 本机填表":"本机"+Kind+" · 0 次模型调用";}}
  public string Describe(){
   if(LocalData(this))return Summary+"。只在本机解析和验收，不向服务商发送。";
   if(Planned)return Summary+"。只发送要求和列名，数据行留在本机。";
   if(Kind=="汇总")return Summary+"。按 "+Group+" 分组，合计 "+Field+(Descending?"，降序":Ascending?"，升序":"，保留首次出现顺序")+"。";
   if(Kind=="去重")return Summary+"。按 "+Field+" 保留"+(Last?"最后":"最先")+"出现的行。";
   return Summary+"。按输入顺序处理。";
  }
 }
 static Job TableIntent(Record r){
  if(!r.Adaptive||Kind(r)!=Standard||!String.IsNullOrWhiteSpace(r.Criteria)||r.Files.Length>1||String.IsNullOrWhiteSpace(r.Goal))return null;
  var j=new Job{Format="txt"};
  string goal=r.Goal.Replace("\r\n","\n").TrimStart().TrimEnd('\r','\n');int nl=goal.IndexOf('\n');
  if(r.Files.Length==0){
   if(nl<0||nl>1500)return null;
   j.Inline=goal.Substring(nl+1).Trim('\r','\n');
   goal=goal.Substring(0,nl).Trim();
   if(j.Inline.StartsWith(new string((char)96,3))){
    int edge=j.Inline.IndexOf('\n');if(edge<0||!Regex.IsMatch(j.Inline.Substring(0,edge),@"^(?:\x60){3}(?:csv|tsv)?$",RegexOptions.IgnoreCase)||!j.Inline.EndsWith("\n"+new string((char)96,3)))return null;
    if(j.Inline.Length<=edge+5)return null;
    j.Inline=j.Inline.Substring(edge+1,j.Inline.Length-edge-5);
   }
   if(!j.Inline.Contains('\n')||(!j.Inline.Contains(',')&&!j.Inline.Contains('\t')))return null;
  }else{
   if(nl>=0||!Regex.IsMatch(r.Files[0],@"(?i)\.(csv|tsv)\z"))return null;
   j.Attachment=r.Files[0];
  }
  goal=Regex.Replace(goal,@"^仅本机[：:]\s*","");
  if(goal.Length>1500)return null;
  j.Rule=goal;
  var template=Regex.Match(goal,@"^(按模板生成|按模板输出|批量生成)[：:]\s*(.+)$");
  if(template.Success){
   if(r.Goal.StartsWith("仅本机")&&template.Groups[1].Value=="批量生成")return null;
   j.Literal=template.Groups[2].Value;
   j.Kind=template.Groups[1].Value=="批量生成"?"文案模板":"套用模板";
   return j;
  }
  var rule=Regex.Replace(goal,@"[ \t]+","").TrimEnd('。','：',':').Replace('，',',');
  var convert=Regex.Match(rule,@"^(?:请)?(?:把|将)?(?:以下|下列|下面的?|这个|附件中的?|附件)?(?:CSV|TSV|表格)(?:数据|文件)?(?:转换为|转换成|转为|转成|转|导出为)(JSON(?:数组)?|Markdown(?:表格)?|CSV|TSV)(?:,?(?:所有|全部)?(?:字段|值|列)(?:都)?(?:按字符串处理|保留为字符串|作为字符串|为字符串))?(?:,?只输出(?:结果|JSON|表格))?$",RegexOptions.IgnoreCase);
  if(convert.Success){
   string fmt=convert.Groups[1].Value.ToLowerInvariant();
   j.Format=fmt.StartsWith("json")?"json":fmt.StartsWith("markdown")?"md":fmt;
   j.Kind="转换";return j;
  }
  const string col=@"([\p{L}\p{N}_.\-]{1,48})";
  var sum=Regex.Match(rule,@"^(?:请)?(?:对)?(?:CSV|TSV|表格)?按"+col+@"分组,?(?:对)?"+col+@"(?:求和|合计)(?:,按(?:合计|总额|"+col+@")(升序|降序)(?:排列)?)?(?:,输出(CSV|TSV|Markdown(?:表格)?))?$",RegexOptions.IgnoreCase);
  if(sum.Success){
   j.Group=sum.Groups[1].Value;j.Field=sum.Groups[2].Value;
   if(sum.Groups[3].Success&&sum.Groups[3].Value!=j.Field)return null;
   j.Descending=sum.Groups[4].Value=="降序";j.Ascending=sum.Groups[4].Value=="升序";
   j.Format=sum.Groups[5].Value.ToLowerInvariant().StartsWith("markdown")?"md":sum.Groups[5].Value.ToLowerInvariant()=="tsv"?"tsv":"csv";
   j.Kind="汇总";return j;
  }
  var distinct=Regex.Match(rule,@"^(?:请)?(?:CSV|TSV|表格)?按"+col+@"去重,?保留(第一|首|最后一)(?:条|行)(?:记录)?(?:,输出(CSV|TSV))?$",RegexOptions.IgnoreCase);
  if(!distinct.Success)return null;
  j.Field=distinct.Groups[1].Value;j.Last=distinct.Groups[2].Value=="最后一";
  j.Kind="去重";j.Format=distinct.Groups[3].Value.ToLowerInvariant()=="tsv"?"tsv":"csv";return j;
 }
 sealed class Sheet {
  public string[] Headers;
  public List<string[]> Rows;
  public int Col(string name){
   int n=Array.IndexOf(Headers,name);Need(n>=0,"没有找到列「"+Cut(name,60)+"」。请核对表头。");return n;
  }
 }
 static Sheet DecodeTable(string text,char sep){
  Need(text.Length<=TableInput&&text.IndexOf('\0')<0,"表格内容过大或含无效字符。");
  text=text.TrimStart('\uFEFF').Replace("\r\n","\n").Replace('\r','\n');
  var rows=new List<string[]>();var cells=new List<string>();var word=new StringBuilder();bool quote=false,closed=false;
  for(int i=0;i<=text.Length;i++){
   char ch=i==text.Length?'\n':text[i];
   if(quote){
    if(ch=='"'){
     if(i+1<text.Length&&text[i+1]=='"'){i++;word.Append('"');}
     else {quote=false;closed=true;}
    }else word.Append(ch);
   }else if(ch=='\n'||ch==sep){
    if(ch=='\n'&&!closed&&cells.Count==0&&word.Length==0)continue;
    cells.Add(word.ToString());word.Clear();closed=false;
    Need(cells.Count<=128,"表格最多 128 列。");
    if(ch=='\n'){
     Need(rows.Count==0||cells.Count==rows[0].Length,"表格第 "+(rows.Count+1)+" 行列数与表头不同。");
     rows.Add(cells.ToArray());cells.Clear();Need(rows.Count<=MaxTableRows+1,"表格最多 10000 条记录。");
    }
   }else if(ch=='"'){Need(!closed&&word.Length==0,"CSV 引号位置有误。");quote=true;}
   else {Need(!closed,"CSV 闭引号后出现多余文字。");word.Append(ch);}
  }
  Need(!quote&&rows.Count>=2,"需要表头和至少一条记录，请检查分隔符和引号。");
  var names=rows[0];rows.RemoveAt(0);
  Need(names.All(n=>n.Trim()!=""&&n.Length<=100&&!n.Any(Char.IsControl))&&names.Distinct(StringComparer.Ordinal).Count()==names.Length,"请使用非空且不重复的列名。");
  return new Sheet{Headers=names,Rows=rows};
 }
 static Sheet ReadTable(Job job){
  string raw=job.Inline;char sep=',';
  if(job.Attachment!=null){
   Need(new FileInfo(job.Attachment).Length<=TableInput*4,"附件超出本机表格容量。");
   raw=new UTF8Encoding(false,true).GetString(File.ReadAllBytes(job.Attachment));
   if(job.Attachment.EndsWith(".tsv",StringComparison.OrdinalIgnoreCase))sep='\t';
  }else if(raw.Split('\n')[0].Contains('\t'))sep='\t';
  return DecodeTable(raw,sep);
 }
 static string RowText(string[] cells,char sep){
  return String.Join(sep.ToString(),cells.Select(s=>s.IndexOfAny(new[]{sep,'\n','\r','"'})<0?s:"\""+s.Replace("\"","\"\"")+"\""));
 }
 static string MarkdownRow(string[] cells){
  return "| "+String.Join(" | ",cells.Select(x=>x.Replace("\\","\\\\").Replace("|","\\|").Replace("\n","<br>")))+" |";
 }
 static string SerializeSheet(Sheet table,string format){
  var rows=table.Rows;var cols=table.Headers;
  string text;
  if(format=="json"){
   var ser=Json();
   Need(cols.All(k=>k!="__type"),"列名 __type 是保留字段。");
   Need((long)cols.Sum(x=>x.Length+4)*rows.Count<=TableOutput,"生成的 JSON 过长。");
   var data=rows.Select(row=>cols.Select((key,i)=>new {key,i}).ToDictionary(x=>x.key,x=>row[x.i])).ToArray();
   text=ser.Serialize(data);
   var back=ser.DeserializeObject(text) as object[];
   Need(back!=null&&back.Length==rows.Count,"JSON 行数不一致。");
   for(int i=0;i<rows.Count;i++)for(int k=0;k<cols.Length;k++)Need(S(back[i],cols[k]) as string==rows[i][k],"JSON 字段复读不一致。");
  }else if(format=="md"){
   text=MarkdownRow(cols)+"\n"+MarkdownRow(cols.Select(x=>"---").ToArray())+"\n"+String.Join("\n",rows.Select(MarkdownRow));
   Need(text.Count(c=>c=='\n')==rows.Count+1,"Markdown 行数不一致。");
  }else{
   char sep=format=="tsv"?'\t':',';
   text=RowText(cols,sep)+"\n"+String.Join("\n",rows.Select(x=>RowText(x,sep)));
   var back=DecodeTable(text,sep);
   Need(back.Headers.SequenceEqual(cols)&&back.Rows.Count==rows.Count&&rows.Select((x,i)=>back.Rows[i].SequenceEqual(x)).All(x=>x),"分隔文本复读不一致。");
  }
  Need(text.Length<=TableOutput,"结果超过 50 万字符。请拆分表格。");return text;
 }
 static decimal TableNumber(string raw){
  decimal value;string s=raw.Trim();
  Need(s.Length<=25&&Regex.IsMatch(s,@"^[+-]?[0-9]+(?:\.[0-9]+)?$"),"金额必须为十进制数字，请检查空值或千位分隔符。");
  Need(decimal.TryParse(s,NumberStyles.AllowDecimalPoint|NumberStyles.AllowLeadingSign,CultureInfo.InvariantCulture,out value),"金额无效。");return value;
 }
 static Sheet Transform(Job j,Sheet t){
  if(j.Kind=="转换")return t;
  int k=t.Col(j.Field);
  if(j.Kind=="去重"){
   Need(t.Rows.All(r=>!String.IsNullOrWhiteSpace(r[k])),"去重键包含空值，请明确处理规则。");
   var groups=t.Rows.Select((row,i)=>i).GroupBy(i=>t.Rows[i][k]);
   var indices=groups.Select(g=>j.Last?g.Last():g.First()).OrderBy(i=>i);
   var unique=indices.Select(i=>t.Rows[i]).ToList();
   Need(unique.Count==t.Rows.Select(x=>x[k]).Distinct().Count(),"去重数量不符。");
   return new Sheet{Headers=t.Headers,Rows=unique};
  }
  int gidx=t.Col(j.Group);Need(k!=gidx,"分组列和汇总列不能相同。");
  var totals=new Dictionary<string,decimal>();var order=new List<string>();
  decimal all=0;int scale=0,digits=0;
  foreach(var row in t.Rows){
   var group=row[gidx];Need(!String.IsNullOrWhiteSpace(group),"分组键为空，请明确处理规则。");
   decimal n=TableNumber(row[k]);string part=row[k].Trim().TrimStart('+','-');int point=part.IndexOf('.');
   digits=Math.Max(digits,point<0?part.Length:point);scale=Math.Max(scale,point<0?0:part.Length-point-1);
   Need(digits+scale<=23,"数值跨度超出精确汇总范围。");
   if(!totals.ContainsKey(group)){order.Add(group);totals[group]=0;}
   totals[group]+=n;all+=n;
  }
  Need(totals.Values.Sum()==all,"分组汇总与总计不一致。");
  if(j.Descending)order=order.OrderByDescending(x=>totals[x]).ToList();
  if(j.Ascending)order=order.OrderBy(x=>totals[x]).ToList();
  return new Sheet{Headers=new[]{j.Group,j.Field},Rows=order.Select(x=>new[]{x,totals[x].ToString("F"+scale,CultureInfo.InvariantCulture)}).ToList()};
 }
 static string FillTemplate(Sheet table,string template,string[] needed,Action stop){
  Need(template.Length<=1600&&!template.Contains("\n")&&!template.Contains("\r"),"每条模板需写在一行，最多 1600 字。");
  var fields=Regex.Matches(template,@"\{([^{}\r\n]+)\}").Cast<Match>().ToArray();
  string gap=Regex.Replace(template,@"\{[^{}\r\n]+\}","");
  Need(fields.Length>0&&fields.Length<=80&&gap.IndexOfAny(new[]{'{','}'})<0,"模板中需要使用 {列名}，花括号应成对。");
  var indices=fields.Select(m=>m.Groups[1].Value=="#"?-1:table.Col(m.Groups[1].Value)).ToArray();
  Need(indices.Any(i=>i>=0)&&needed.All(n=>indices.Contains(table.Col(n))),"模板漏掉了指定字段。");
  var result=new StringBuilder();
  for(int i=0;i<table.Rows.Count;i++){
   if(i%100==0)stop();
   if(i>0)result.AppendLine();
   int last=0;var row=table.Rows[i];
   for(int x=0;x<fields.Length;x++){
    var token=fields[x];int k=indices[x];
    string value=k<0?(i+1).ToString():row[k];
    Need(!value.Contains("\n"),"数据内有换行，无法逐行生成。");
    result.Append(template,last,token.Index-last).Append(value);last=token.Index+token.Length;
    Need(result.Length<=TableOutput,"模板展开超过 50 万字符。");
   }
   result.Append(template.Substring(last));
  }
  Need(result.Length<=TableOutput&&result.ToString().Count(x=>x=='\n')==table.Rows.Count-1,"模板输出尺寸或行数有误。");
  return result.ToString();
 }
}
