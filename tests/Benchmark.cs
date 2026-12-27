using System;
using System.Linq;
using System.Diagnostics;
using System.IO;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Globalization;
using System.Text;

partial class Blackboard {
 async Task Benchmark(List<string> report){
  const string data="门店,金额,订单号\n北,4.50,001\n西,3.50,002\n北,2.00,003\n南,-4,001";
  string[][] cases={
   new[]{"group","按门店分组，金额求和，按金额降序，输出 CSV\n"+data,"门店,金额\n北,6.50\n西,3.50\n南,-4.00"},
   new[]{"dedupe","按订单号去重，保留最后一条，输出 CSV\n"+data,"门店,金额,订单号\n西,3.50,002\n北,2.00,003\n南,-4,001"},
   new[]{"template","按模板生成：{订单号} 已处理。\n"+data,"001 已处理。\n002 已处理。\n003 已处理。\n001 已处理。"},
   new[]{"lines","按行去重，保留原顺序\nA\na\nA\nB","A\na\nB"},
   new[]{"json","格式化 JSON\n{\"a\":[1.200,true,null]}","{\"a\":[1.200,true,null]}"},
   new[]{"arithmetic","计算：(268.50 + 139.90) × 0.85 - 30","317.14"}
  };
  var results=new List<string>{"case,repeat,ms,requests"};
  Modes(Standard);changed=delegate{};
  foreach(var c in cases){
   for(int i=0;i<6;i++){
    editor.Text=c[1];run=Draft();run.Confirm=false;
    Need(FastJob(run)!=null,"benchmark route");
    var clock=Stopwatch.StartNew();
    await Execute();clock.Stop();
    var value=Result(run).Replace("\r\n","\n");
    if(c[0]=="json")value=new JsonLayout(value,false).Render();
    Need(run.State=="已完成"&&value==c[2]&&!run.Events.Any(x=>x.Dispatched),"benchmark "+c[0]+" "+value);
    if(i>0)results.Add(c[0]+","+i+","+clock.Elapsed.TotalMilliseconds.ToString("F4",CultureInfo.InvariantCulture)+",0");
   }
  }
  File.WriteAllLines(Path.Combine(root,"benchmark.csv"),results,Encoding.UTF8);
  editor.Clear();records.Clear();Display();
  report.Add("本机基准 · 六类固定输入各预热一次、测量五次，逐次核对结果与零模型请求");
 }
}
