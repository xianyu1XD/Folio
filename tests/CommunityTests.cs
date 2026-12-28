using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Controls;
partial class Blackboard {
 async Task TestCommunity(List<string> report){
  stopped=reading=busy=false;records.Clear();mock=null;fakeText=null;files.Clear();editor.Clear();criteria.Clear();profiles=Defaults();extensions.Clear();localChecks.Clear();
  scope=FolderSpace(root);scope.Name="本机工作区";scopes=new[]{scope};
  Modes(Standard);Connection();Display();
  Need(Q<StackPanel>("examples").Visibility==System.Windows.Visibility.Visible,"examples");
  Render("Home",1240,850);Render("Compact",910,650);
  foreach(int id in new[]{0,1,2}){
   Example(id);Need(FastJob(Draft())!=null&&Q<Button>("start").IsEnabled,"sample route");
   var current=editor.Text;Example((id+1)%3);Need(editor.Text==current,"draft replaced");
   await Begin();Need(run.State=="已完成"&&run.Events.All(x=>!x.Dispatched),"sample "+id+" "+run.Error);
   if(id==0){Need(Result(run).Contains("北岸,343.50"),"orders");Render("Orders",1240,850);}
   if(id==2)Need(Result(run)=="317.14","discount");
   reading=false;Display();
  }
  report.Add("离线入门 · 三个示例均在本机交付，保留已有草稿");
  var p=new Profile{Endpoint="http://127.0.0.1:38466/v1",Model="example"};
  CheckProfile(p);profiles[0]=p;StoreProfiles(profiles);profiles=Defaults();LoadProfiles();
  var binding=Resolve(Standard,OwnerSeat,"codex");
  var identity=binding.ProviderId;
  var team=Draft();
  var piece=new Piece{Seat=OwnerSeat,Prompt="same task"};
  var cached=PieceHash(team,piece);
  profiles[0].Endpoint="http://127.0.0.1:38466/other";
  Need(identity!=Resolve(Standard,OwnerSeat,"codex").ProviderId,"provider identity");
  Need(PieceHash(Draft(),piece)!=cached,"module provider isolation");
  profiles[0].Endpoint=p.Endpoint;
  Need(UrlFor(ConnectionFor(binding))=="http://127.0.0.1:38466/v1/chat/completions","profile roundtrip");
  ExpectRejection(()=>CheckProfile(new Profile{Endpoint="http://example.org",Model="demo"}),"no remote http");
  ExpectRejection(()=>CheckProfile(new Profile{Endpoint="https://example.org",Model="demo"}),"missing remote credential");
  ExpectRejection(()=>ContentFrom("{\"choices\":[{\"finish_reason\":\"length\"}]}"),"truncated");
  ExpectRejection(()=>ContentFrom("{\"choices\":[{\"finish_reason\":\"stop\",\"message\":{\"role\":\"assistant\",\"tool_calls\":[{}],\"content\":\"text\"}}]}"),"tool call");
  report.Add("本机模型设置 · 加密读写、远程协议、截断与工具调用拦截");
  profiles=Defaults();editor.Clear();records.Clear();Display();
  foreach(int index in new[]{0,1}){
   profiles[index]=p;
   var person=Resolve(Quick,DirectSeat,ids[index]);
   foreach(bool disabled in new[]{false,true}){
    int calls=0;string sent=null;
    fakeText=turns=>{calls++;sent=turns.Single();return Json().DeserializeObject(Json().Serialize(new{sent=true,text="示例回复"}));};
    run=new Record{Mode=Quick,Goal="简单描述一下光电效应",Team=new[]{person},NoDirect=disabled};
    await Execute();
    Need(run.State==Replied&&calls==1&&run.Events.Single().DirectHttp&&run.Trace.Contains("API 请求")&&(sent==run.Goal)==!disabled,"quick API "+run.Error);
    run.Files=new[]{"a.txt"};Need(!FastText(run,null),"attachment");
   }
   profiles=Defaults();fakeText=null;
   report.Add("单次问答 · "+ids[index]+" 原文、开关、附件与计时通过");
  }
  Need(ShortQuestion("什么是光电效应")&&!ShortQuestion("为什么项目编译报错")&&!ShortQuestion("介绍一下最新版本"),"question scope");
  await TestTransport(report);
 }
}
