using System;
using System.IO; using IOPath=System.IO.Path;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Diagnostics;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging; using System.Windows.Shapes;
using System.Windows.Markup;
using System.Security.Cryptography;
using System.Windows.Shell;
partial class Blackboard {
 class Profile {
  public string Model="",Endpoint="",Secret="";
  public string[] Levels={"","",""};
  public string Effort(string m){return Levels[m==Quick?0:m==Standard?1:2];}
 }
 static Profile[] Defaults(){return new[]{new Profile(),new Profile(),new Profile()};}
 Profile[] profiles=Defaults();
 string PrefDir(){return testing?testPrefs:local;}
 string testPrefs=null;
 string PrefFile(){return IOPath.Combine(PrefDir(),"models.bin");}
 static string ShortId(string s){
  if(String.IsNullOrEmpty(s))return "";
  if(s.StartsWith("["))try{
   var pair=Json().Deserialize<string[]>(s);if(pair!=null&&pair.Length==2&&pair.All(x=>!String.IsNullOrEmpty(x)))return pair[0]+"/"+pair[1];
  }catch{}
  return s;
 }
 static string LevelName(string v){
  switch(v){
   case "":return "自动";case "off":return "关闭";case "minimal":return "极低";case "low":return "低";case "medium":return "中";
   case "high":return "高";case "xhigh":return "很高";case "max":return "最高";case "ultra":return "超强";case "persistent":return "持续";
   default:return v;
  }
 }
 static void CheckProfile(Profile p){
  Need(p!=null&&p.Model!=null&&p.Levels!=null&&p.Levels.Length==3,"模型配置损坏。");
  Need(p.Model==""||Regex.IsMatch(ShortId(p.Model),@"^[a-zA-Z0-9][a-zA-Z0-9_./:@+-]{0,179}$"),"请填写有效的模型 ID。");
  Need(p.Endpoint!=null&&p.Secret!=null,"连接配置损坏。");
  if(p.Endpoint!="")ValidateConnection(ApiSlot(p,0));
  else Need(p.Secret=="","接口地址缺失。");
  Need(p.Levels.All(x=>x!=null&&(x==""||p.Model!=""&&Regex.IsMatch(x,@"^[a-z0-9_-]{1,24}$"))),"请先选定模型，再设置思考强度。");
 }
 void LoadProfiles(){
  if(!File.Exists(PrefFile()))return;
  try{
   var bytes=File.ReadAllBytes(PrefFile());var saved=Json().Deserialize<Profile[]>(Unprotect(bytes));
   Need(saved.Length==3,"数量不符");foreach(var p in saved)CheckProfile(p);profiles=saved;profileStamp=Digest(bytes);
  }catch{settingsError="模型设置无法读取。退出后，请将数据目录的 models.bin 移出，再重新配置。";}
 }
 string settingsError="";
 static void WriteAtomic(string file,byte[] data){
  string temp=file+".folio-"+Guid.NewGuid().ToString("N");
  try{
   File.WriteAllBytes(temp,data);
   if(File.Exists(file))File.Replace(temp,file,null);else File.Move(temp,file);
  }finally{if(File.Exists(temp))File.Delete(temp);}
 }
 static string Digest(byte[] data){using(var hash=SHA256.Create())return Convert.ToBase64String(hash.ComputeHash(data));}
 static bool SafeUrl(string s){
  Uri url;return !String.IsNullOrWhiteSpace(s)&&!s.Any(Char.IsWhiteSpace)&&!s.Contains("\\")&&Uri.TryCreate(s,UriKind.Absolute,out url)&&
   (url.Scheme=="https"||url.Scheme=="http"&&url.IsLoopback)&&url.Host!=""&&url.UserInfo==""&&url.Query==""&&url.Fragment=="";
 }

}
