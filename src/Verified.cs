using System;
using System.Linq;
using System.IO;
using System.Text;
using System.Numerics;
using System.Globalization;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

partial class Blackboard {
 // Preserve numeric lexemes, order, escapes and string contents. Reject ambiguous duplicate properties.
 sealed class JsonLayout {
  readonly string input;readonly bool pretty;int pos,depth;
  readonly StringBuilder output=new StringBuilder();
  public JsonLayout(string source,bool format){input=source;pretty=format;}
  char Peek(){
   while(pos<input.Length&&" \t\r\n".IndexOf(input[pos])>=0)pos++;
   return pos<input.Length?input[pos]:'\0';
  }
  void Require(bool ok){Need(ok,"无效 JSON 或重名字段，位置 "+(pos+1));}
  void Line(){if(pretty)output.Append('\n').Append(' ',depth*2);}
  static readonly Regex token=new Regex("\\G(?:\"(?:[^\"\\\\\\x00-\\x1f]|\\\\(?:[\"\\\\/bfnrt]|u[0-9a-fA-F]{4}))*\"|-?(?:0|[1-9][0-9]*)(?:\\.[0-9]+)?(?:[eE][+-]?[0-9]+)?|true|false|null)",RegexOptions.CultureInvariant,TimeSpan.FromSeconds(2));
  string Atom(){
   var m=token.Match(input,pos);Require(m.Success&&m.Index==pos);
   pos+=m.Length;output.Append(m.Value);return m.Value;
  }
  void Value(){
   char c=Peek();Require(output.Length<TableOutput&&depth<50);
   if(c!='['&&c!='{'){Atom();return;}
   bool obj=c=='{';char end=obj?'}':']';
   output.Append(c);pos++;depth++;
   var keys=obj?new HashSet<string>(StringComparer.Ordinal):null;
   if(Peek()!=end){
    while(true){
     Line();
     if(obj){
      Require(Peek()=='"');var k=Json().Deserialize<string>(Atom());Require(keys.Add(k)&&Peek()==':');
      output.Append(pretty?": ":":");pos++;
     }
     Value();if(Peek()!=',')break;
     pos++;output.Append(',');
    }
    depth--;Line();
   }else depth--;
   Require(Peek()==end);pos++;output.Append(end);
  }
  public string Render(){Value();Peek();Require(pos==input.Length&&output.Length<=TableOutput);return output.ToString();}
 }
 sealed class RationalParser {
  string text;int i;
  struct Number {
   public BigInteger A,B;
   public Number(BigInteger a,BigInteger b){
    Need(b!=0,"分母不能为零。");
    var g=BigInteger.GreatestCommonDivisor(a,b)*b.Sign;
    A=a/g;B=b/g;
   }
   public string Exact(){
    var den=B;int places=0;
    while(den>1&&den%2==0){places++;den/=2;}
    int five=0;while(den>1&&den%5==0){five++;den/=5;}
    if(den!=1)return A+"/"+B;
    places=Math.Max(places,five);
    string s=(BigInteger.Abs(A)*BigInteger.Pow(10,places)/B).ToString(CultureInfo.InvariantCulture).PadLeft(places+1,'0');
    return (A.Sign<0?"-":"")+(places==0?s:s.Insert(s.Length-places,"."));
   }
  }
  bool Eat(char c){
   while(i<text.Length&&Char.IsWhiteSpace(text[i]))i++;
   if(i==text.Length||text[i]!=c)return false;
   i++;return true;
  }
  Number Factor(){
   if(Eat('-')){var q=Factor();return new Number(-q.A,q.B);}
   if(Eat('+'))return Factor();
   if(Eat('(')){var q=Sum();Need(Eat(')'),"缺少右括号。");return q;}
   var m=Regex.Match(text.Substring(i),@"^(?:[0-9]+(?:\.[0-9]*)?|\.[0-9]+)");
   Need(m.Success,"算式格式有误。");i+=m.Length;
   int p=m.Value.IndexOf('.');
   return new Number(BigInteger.Parse(m.Value.Replace(".",""),CultureInfo.InvariantCulture),BigInteger.Pow(10,p<0?0:m.Length-p-1));
  }
  Number Term(){
   var a=Factor();
   while(true){
    if(Eat('*')){var b=Factor();a=new Number(a.A*b.A,a.B*b.B);}
    else if(Eat('/')){var b=Factor();a=new Number(a.A*b.B,a.B*b.A);}
    else return a;
   }
  }
  Number Sum(){
   var a=Term();
   while(true){
    if(Eat('+')){var b=Term();a=new Number(a.A*b.B+b.A*a.B,a.B*b.B);}
    else if(Eat('-')){var b=Term();a=new Number(a.A*b.B-b.A*a.B,a.B*b.B);}
    else return a;
   }
  }
  public string Read(string s){
   text=s;var value=Sum();Need(i==s.Length,"算式包含无效内容。");return value.Exact();
  }
 }
 static bool IsTerminating(string expression){
  try{return !new RationalParser().Read(expression.Replace('×','*').Replace('÷','/')).Contains("/");}catch{return true;}
 }
 static Job ExactJob(Record r){
  if(r.Files.Length!=0||!String.IsNullOrWhiteSpace(r.Criteria)||Kind(r)!=Standard||!r.Adaptive)return null;
  var g=r.Goal.Replace("\r\n","\n").TrimStart().TrimEnd('\n','\r');
  var number=Regex.Match(g,@"^(?:请)?(?:只输出结果[，,：:]?)?(?:计算|求值)[：: ]*\s*([0-9\+\-*/×÷(). \t]{1,192})\s*(?:[，,]?\s*只输出(?:结果|数字|答案))?[。]?\z");
  if(number.Success&&(!g.Contains("只输出数字")||!number.Groups[1].Value.Contains("÷")&&!number.Groups[1].Value.Contains("/")||IsTerminating(number.Groups[1].Value)))return new Job{Kind="算式",Literal=number.Groups[1].Value.Replace('×','*').Replace('÷','/'),Format="txt",Rule=g};
  int n=g.IndexOf('\n');if(n<1||n>120)return null;
  string line=g.Substring(0,n).Trim().TrimEnd(':','：','。');
  var j=new Job{Rule=line,Inline=g.Substring(n+1),Format="txt"};
  var match=Regex.Match(line,@"(?i)^(?:请)?(美化|格式化|压缩)(?:下面的?|以下|下列)?\s*JSON(?:[，,]\s*(?:用)?(?:2|两)个?空格缩进)?(?:[，,]\s*只输出JSON)?$");
  if(match.Success){
   bool compact=match.Groups[1].Value=="压缩";
   if(compact&&line.Contains("缩进"))return null;
   j.Kind=compact?"压缩 JSON":"格式化 JSON";j.Format="json";return j;
  }
  if(Regex.IsMatch(line,@"^(?:请)?(?:将|对)?(?:以下|下列|下面的?)?(?:列表|文本)?按行去重[，,]?(?:保留首次出现的?顺序|保留原顺序|保持原顺序|保留第一条)?(?:[，,]只输出结果)?$")){
   j.Kind="按行去重";return j;
  }
  return null;
 }
 static bool LocalData(Job j){return j!=null&&(j.Kind=="算式"||j.Kind=="按行去重"||j.Kind=="压缩 JSON"||j.Kind=="格式化 JSON");}
 async Task ExactRun(Job j){
  run.Batch=j.Kind;run.Extension=j.Format;
  await Checkpoint(j.Describe()+"\n"+Body(run));CheckStop();
  string proof="";
  var answer=await Task.Run(()=>{
   if(j.Kind=="算式"){
    var result=new RationalParser().Read(j.Literal);
    proof="按运算顺序精确计算，循环小数保留分数";return result;
   }
   if(j.Kind=="按行去重"){
    var lines=j.Inline.Split('\n');
    var unique=new HashSet<string>(StringComparer.Ordinal);
    var kept=lines.Where(l=>unique.Add(l)).ToArray();
    var first=lines.Select((x,i)=>new{v=x,i}).GroupBy(a=>a.v,StringComparer.Ordinal).OrderBy(a=>a.First().i).Select(a=>a.Key);
    Need(kept.SequenceEqual(first),"顺序或内容不一致。");
    proof="逐行核对首次出现顺序 · "+lines.Length+" 行 → "+kept.Length+" 行";return String.Join("\n",kept);
   }
   var text=new JsonLayout(j.Inline,j.Kind=="格式化 JSON").Render();
   Need(new JsonLayout(j.Inline,false).Render()==new JsonLayout(text,false).Render(),"JSON 内容变化。");
   proof="语法、字段顺序、数值和转义复读一致";return text;
  });
  CheckStop();Need(!String.IsNullOrWhiteSpace(answer)&&answer.Length<=TableOutput,"结果为空或过长。");
  run.Checks="本机通过 · "+proof;LocalDelivery(j.Kind,answer);
 }
 static bool PlainRule(string type){return type=="@包含"||type=="@不含"||type=="@行数"||type=="@JSON";}
 static bool CheckPlain(Rule r,string answer,out string report){
  if(r.Type=="@行数"){
   int n=answer.Replace("\r\n","\n").TrimEnd('\n').Split('\n').Length;
   report="行数 "+n+" / "+r.Width;return n==r.Width;
  }
  if(r.Type=="@JSON"){
   try{
    string s=new JsonLayout(answer,false).Render();
    bool ok=r.Label=="任意"||s.StartsWith(r.Label=="对象"?"{":"[");
    report="严格 JSON · "+r.Label;return ok;
   }catch(Exception e){report=Cut(e.Message,160);return false;}
  }
  report=r.Type+" "+Cut(r.Label,80);return answer.Contains(r.Label)==(r.Type=="@包含");
 }
 static bool WantsJson(Record r){
  return r.Files.Length==0&&Regex.IsMatch((r.Goal??"").Split('\n')[0],@"(?i)(?:只|仅)(?:输出|返回|给出)\s*(?:合法的?|严格的?|纯)?\s*JSON(?!\s*(?:L|Schema|示例|代码块|格式说明))")&&FastText(r,null);
 }
 static void CheckDeliverable(Record r){
  var e=r.Adaptive?r.Events.ElementAtOrDefault(r.AnswerIndex):r.Events.LastOrDefault(x=>x.Step==FlowFor(Kind(r)).Delivery&&x.Seat!=Judge);
  Need(e!=null&&!String.IsNullOrWhiteSpace(e.Detail),"缺少有效交付。");
  if(r.Artifact!=null)Need(File.Exists(r.Artifact)&&Digest(File.ReadAllBytes(r.Artifact))==r.ArtifactHash,"交付文件不一致。");
  if(r.Adaptive)Need(r.Events.Count(x=>x.Dispatched)<=r.Limit,"请求超出预算。");
 }
}
