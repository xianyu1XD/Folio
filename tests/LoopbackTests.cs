using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

partial class Blackboard {
 // One connection per fixture. All request and response data are synthetic.
 async Task TestTransport(List<string> report){
  foreach(int status in new[]{200,307,401}){
   var server=new TcpListener(IPAddress.Loopback,0);
   server.Start(1);
   try{
    string target="http://127.0.0.1:"+((IPEndPoint)server.LocalEndpoint).Port;
    var agent=ApiSlot(new Profile{Model="demo",Endpoint=target,Secret="test-only-credential"},0);
    agent.Effort="low";
    var client=Task.Run(()=>ApiRequest(agent,new[]{"第一问","草稿","校对"},null));
    var pending=server.AcceptTcpClientAsync();
    if(await Task.WhenAny(pending,client,Task.Delay(8000))!=pending){
     if(client.IsFaulted)await client;
     throw new Exception("Local HTTP test timed out");
    }
    using(var socket=await pending)
    using(var stream=socket.GetStream()){
     stream.ReadTimeout=5000;
     var header=new StringBuilder();
     while(true){
      int c=stream.ReadByte();Need(c>=0&&header.Length<16000,"test headers");
      header.Append((char)c);
      if(c==10&&header.ToString().EndsWith("\r\n\r\n"))break;
     }
     var headers=header.ToString();
     Need(headers.StartsWith("POST /v1/chat/completions HTTP/1.")&&headers.Contains("Authorization: Bearer "+agent.Token),"request line");
     int n=0;
     foreach(var line in headers.Split('\n'))
      if(line.StartsWith("Content-Length:",StringComparison.OrdinalIgnoreCase))n=Int32.Parse(line.Substring(15));
     Need(n>0&&n<64000,"body size");
     Action<string> send=s=>{var bytes=Encoding.UTF8.GetBytes(s);stream.Write(bytes,0,bytes.Length);};
     if(headers.IndexOf("100-continue",StringComparison.OrdinalIgnoreCase)>=0)send("HTTP/1.1 100 Continue\r\n\r\n");
     var request=new byte[n];
     for(int offset=0;offset<n;){
      int taken=stream.Read(request,offset,n-offset);Need(taken>0,"body truncated");offset+=taken;
     }
     var body=Encoding.UTF8.GetString(request);
     var data=Json().DeserializeObject(body);
     var turns=Rows(data,"messages",4,4);
     Need(!body.Contains(agent.Token)&&F(data,"model")=="demo"&&F(data,"reasoning_effort")=="low","API selection");
     Need(F(turns[0],"role")=="system"&&F(turns[1],"content")=="第一问"&&F(turns[2],"role")=="assistant"&&F(turns[2],"content")=="草稿"&&F(turns[3],"role")=="user"&&F(turns[3],"content")=="校对","turns");
     var result=status==200?Json().Serialize(new{model="demo-v2",choices=new[]{new{finish_reason="stop",message=new{role="assistant",content="校对通过"}}},usage=new{prompt_tokens=19,completion_tokens=4,prompt_tokens_details=new{cached_tokens=8}}}):agent.Token;
     send("HTTP/1.1 "+status+" Test\r\n"+(status==307?"Location: "+target+"/blocked\r\n":"")+"Content-Type: application/json\r\nConnection: close\r\nContent-Length: "+Encoding.UTF8.GetByteCount(result)+"\r\n\r\n"+result);
    }
    server.Stop();
    if(status==200){
     var value=await client;
     Need(F(value,"text")=="校对通过"&&F(value,"actual")=="demo-v2"&&F(value,"input")=="19"&&F(value,"output")=="4"&&F(value,"cached")=="8","API metering");
    }else{
     string error="";
     try{await client;}catch(Exception ex){error=ex.Message;}
     Need(error.Contains(status.ToString())&&!error.Contains(agent.Token),"HTTP rejection "+status);
    }
    report.Add("回环 HTTP "+status+" · "+(status==200?"多轮交接、模型参数及用量":"拒绝异常响应，不转发敏感内容"));
   }finally{server.Stop();}
  }
 }
}
