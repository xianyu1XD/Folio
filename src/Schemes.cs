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
using System.Windows.Media.Animation;
using System.Windows.Threading;
partial class Blackboard {
 sealed class Scheme {
  public bool Expert,Repair,Confirm,Fixed,NoDirect,NoModules;public int Cap;
  public Dictionary<string,string> Keys=new Dictionary<string,string>();
 }
 Dictionary<string,Scheme> savedSchemes=new Dictionary<string,Scheme>();
 Dictionary<string,Scheme> scratchSchemes=new Dictionary<string,Scheme>();
 string schemeStamp,schemeWarning="";
 string SchemePath(){return IOPath.Combine(PrefDir(),"assignments.bin");}
 Scheme CurrentScheme(){
  var value=new Scheme{NoModules=mode!=Quick&&Q<CheckBox>("modules").IsChecked!=true,NoDirect=mode!=Complex&&Q<CheckBox>("fastText").IsChecked!=true,Fixed=mode!=Quick&&!AdaptiveOn,Cap=mode==Quick?0:RequestCap,Expert=mode==Standard&&Q<CheckBox>("expert").IsChecked==true,
   Repair=mode!=Quick&&Q<CheckBox>("repair").IsChecked==true,Confirm=mode!=Quick&&Q<CheckBox>("confirmPlan").IsChecked==true};
  foreach(var role in FlowFor(mode).Roles(value.Expert))value.Keys.Add(role,ActorKey(mode,role));
  return value;
 }
 static bool SamePlan(Scheme one,Scheme two){
  if(one==null)return false;
  return one.NoModules==two.NoModules&&one.NoDirect==two.NoDirect&&one.Fixed==two.Fixed&&one.Cap==two.Cap&&one.Expert==two.Expert&&one.Repair==two.Repair&&one.Confirm==two.Confirm&&one.Keys.Count==two.Keys.Count&&
   one.Keys.All(x=>two.Keys.ContainsKey(x.Key)&&two.Keys[x.Key]==x.Value);
 }
 void ReadSchemes(){
  var file=SchemePath();if(!File.Exists(file))return;
  try{
   var bytes=File.ReadAllBytes(file);
   var list=Json().Deserialize<Dictionary<string,Scheme>>(Unprotect(bytes));
   foreach(var item in list){
    var r=FlowFor(item.Key);Need(item.Value!=null&&item.Value.Keys!=null,"无效分工");
    foreach(var pair in item.Value.Keys)Need(r.Roles(true).Contains(pair.Key)&&pair.Value!=null,"无效职责");
   }
   savedSchemes=list;schemeStamp=Digest(bytes);
  }catch{schemeWarning="无法读取已保存的分工，暂时使用默认分工。";}
 }
 bool WriteSchemes(Dictionary<string,Scheme> data){
  try{
   var path=SchemePath();
   if(schemeWarning!=""||(File.Exists(path)?Digest(File.ReadAllBytes(path)):null)!=schemeStamp){
    Notice("分工配置已更新或无法读取，本次未覆盖。");return false;
   }
   var bytes=Protect(Json().Serialize(data));WriteAtomic(path,bytes);schemeStamp=Digest(bytes);
   savedSchemes=data;return true;
  }catch{Notice("本次分工未能保存。");return false;}
 }
 void SaveScheme(){
  var plan=CurrentScheme();var updated=new Dictionary<string,Scheme>(savedSchemes);updated[mode]=plan;
  if(WriteSchemes(updated)){scratchSchemes[mode]=plan;Options();Notice("已记住「"+ModeName(mode)+"」的模型分工和开关。");}
 }
 void ClearScheme(){
  if(savedSchemes.ContainsKey(mode)){
   var updated=new Dictionary<string,Scheme>(savedSchemes);updated.Remove(mode);if(!WriteSchemes(updated))return;
  }
  scratchSchemes.Remove(mode);ApplyScheme(mode,null);Notice(saveError);
 }
 void ApplyScheme(string kind,Scheme scheme){
  bool missing=false;
  foreach(string seat in FlowFor(kind).Roles(true))assigned.Remove(kind+"/"+seat);
  if(scheme!=null)foreach(var pair in scheme.Keys){
   if(Builtin(pair.Value)>=0||extensions.Any(x=>x.Key==pair.Value))assigned[kind+"/"+pair.Key]=pair.Value;
   else missing=true;
  }
  Modes(kind,scheme);
  if(missing)Notice("部分扩展连接已移除，已恢复对应步骤的默认模型。请核对分工。");
 }
 void ChooseMode(string kind,bool clean=false){
  if(clean){assigned.Clear();scratchSchemes.Clear();}
  else scratchSchemes[mode]=CurrentScheme();
  Scheme scheme=null;
  if(!scratchSchemes.TryGetValue(kind,out scheme))savedSchemes.TryGetValue(kind,out scheme);
  Notice(saveError);ApplyScheme(kind,scheme);
 }
 void DropAssignments(string key){
  foreach(var id in assigned.Where(x=>x.Value==key).Select(x=>x.Key).ToArray())assigned.Remove(id);
  foreach(var item in scratchSchemes.Values)foreach(var seat in item.Keys.Where(x=>x.Value==key).Select(x=>x.Key).ToArray())item.Keys.Remove(seat);
  var remaining=savedSchemes.Where(pair=>!pair.Value.Keys.ContainsValue(key)).ToDictionary(pair=>pair.Key,pair=>pair.Value);
  if(remaining.Count!=savedSchemes.Count)WriteSchemes(remaining);
 }
}
