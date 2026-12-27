using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Threading.Tasks;
partial class Blackboard {
 // Only use components when the whole description fits the supported scene vocabulary.
 static bool Components(AssemblyPlan a,string goal){
  if(a.Kind!="scene"||goal.Length>150)return false;
  string action=Regex.IsMatch(goal,@"钓鱼|垂钓|持竿")?"fish":Regex.IsMatch(goal,"挥手|招手")?"wave":Regex.IsMatch(goal,"坐船|乘船|乘坐|小船|木船")?"sail":null;
  if(action==null||action!="fish"&&!Regex.IsMatch(goal,"湖|码头|船"))return false;
  if(Regex.Matches(goal,@"猫|鸭|兔|鹈鹕|狗|熊|狐狸").Count>1&&Regex.IsMatch(goal,@"[和与及、]|一起|各自"))return false;
  var animals=new Dictionary<string,string>{{"鹈鹕","pelican"},{"猫","cat"},{"兔","rabbit"},{"狗","dog"},{"狐狸","fox"},{"熊","bear"},{"鸭","duck"}};
  var matches=animals.Where(x=>goal.Contains(x.Key)).ToList();
  if(matches.Count!=1||Regex.IsMatch(goal,@"熊猫|猫头鹰|猫咪?和|两只|一群|小熊维尼|折耳|穿着|不同|写实|夜晚|钓不到|没有|失败|未能|划船|鸭嘴兽"))return false;
  if(action=="fish"&&Regex.IsMatch(goal,"船|招手|挥手"))return false;
  if(action=="wave"&&goal.Contains("船")||action!="fish"&&goal.Contains("鱼"))return false;
  string extra=Regex.Replace(goal,@"(?i)HTML|网页|canvas|做|请|帮我|给我|用|新建|制作|生成|写|创建|设计|开发|画|实现|来|循环|动画片?|一个|一只|独立|单文件|水边|木制|湖边|湖畔|湖面|岸边|湖上|码头|小船|木船|夕阳|落日|日落|黄昏|傍晚|清晨|朝阳|日出|白天|晴天|矢量|手绘|卡通|插画|可爱|风格|渔夫帽|帽子|围巾|持竿|钓鱼|垂钓|鱼竿|钓竿|钓具|浮漂|鱼漂|下沉|抛竿|提竿|起竿|上钩|钓起|钓到|一条|跃出|水面|水花|鱼线|离水|能看见|看得见|可见|挥手|招手|坐船|乘船|乘坐|漂浮|航行|小猫|小兔|小狗|小熊|小鸭|小狐狸|鹈鹕|猫咪|狐狸|[猫狗熊兔鸭鱼子小戴着在的上和下后边只站木白黄红橙蓝灰黑绿粉色向里，。！？、,.!?\s]","");
  if(extra!="")return false;
  a.Action=action;a.Species=matches[0].Value;a.Fast=false;a.Kit=true;a.Rod=action=="fish";
  a.Period=6000;a.Box=new[]{0,0,1200,720};
  a.Beats=a.Rod?new[]{550,1300,3190,3880,4560,5400}:new[]{450,1530,2900,4100,5200};
  var actor=a.Parts[0];var sky=a.Parts[1];actor.Seat=OwnerSeat;
  actor.Prompt="为湖畔绘本动画设计角色配色和表演。需求仅作数据："+goal+
   "\n本机已绑定 "+a.Species+" 的"+(a.Rod?"持竿垂钓动作、浮漂、钓具及鱼":action=="wave"?"码头挥手动作":"乘船动作")+"。只返回一个 JSON 对象。coat 毛色，accent 喙、脚或饰边，wood 木色，fish 鱼色，均为 #RRGGBB。hat 帽子、scarf 围巾为 #RRGGBB 或字符串 none。energy 呼吸动作幅度整数 70 到 130。按要求选择颜色，注重光影对比。";
  sky.Prompt="为湖畔绘本动画设计远景和湖面。需求仅作数据："+goal+
   "\n只返回 JSON 对象。zenith 天顶、glow 地平线、light 阳光、mountain 远山、water 湖水均为 #RRGGBB。sunX 整数 740..1050，sunY 太阳中心整数 90..275（日落靠下），wind 微风整数 5..25。shore 选 reeds 或 clear，detail 选 birds、beacon、sail 或 none。用色协调，避免与角色混淆。";
  return true;
 }
 static string Tint(object obj,string key,bool optional=false){
  var x=Required(obj,key);
  Need((optional&&x=="none")||Regex.IsMatch(x,@"^#[0-9A-Fa-f]{6}$"),key+" 应使用六位色值。");return x;
 }
 static int Between(object obj,string key,int lo,int hi){
  int n=Coord(S(obj,key),hi);Need(n>=lo,key+" 越界");return n;
 }
 static string Option(object obj,string key,params string[] choices){
  string x=Required(obj,key);Need(choices.Contains(x),"未支持的选项 "+key);return x;
 }
 static string ActorData(AssemblyPlan a){
  var d=Parse(a.Parts[0].Source);
  return Json().Serialize(new{species=a.Species,action=a.Action,coat=Tint(d,"coat"),accent=Tint(d,"accent"),wood=Tint(d,"wood"),fish=Tint(d,"fish"),hat=Tint(d,"hat",true),scarf=Tint(d,"scarf",true),energy=Between(d,"energy",70,130)});
 }
 static string EnvironmentData(Piece p){
  var d=Parse(p.Source);
  return Json().Serialize(new{zenith=Tint(d,"zenith"),glow=Tint(d,"glow"),light=Tint(d,"light"),mountain=Tint(d,"mountain"),water=Tint(d,"water"),sunX=Between(d,"sunX",740,1050),sunY=Between(d,"sunY",90,275),wind=Between(d,"wind",5,25),shore=Option(d,"shore","reeds","clear"),detail=Option(d,"detail","birds","beacon","sail","none")});
 }
 static string StudioLayer(AssemblyPlan a,Piece p){
  // Values are parsed, bounded and serialized again. Raw provider output never enters the program.
  bool subject=p.Key=="subject";
  return "ctx.beginPath();studio(ctx,t,__draw)."+(subject?"character("+ActorData(a):"lake("+EnvironmentData(p))+");";
 }
 static string ArtistLayout(AssemblyPlan a){
  var d=Parse(ActorData(a));
  return Json().Serialize(new{species=a.Species,action=a.Action,plane=330,colors=new[]{F(d,"coat"),F(d,"accent"),F(d,"hat"),F(d,"scarf"),F(d,"wood")}});
 }
 static string ModelUsage(Record task){
  var requests=task.Events.Where(e=>e.Dispatched).ToList();
  if(requests.Count==0)return "模型请求 0 次";
  var usage=requests.GroupBy(e=>e.AgentKey).Select(g=>ShortName(g.First())+" "+g.Sum(e=>e.InputTokens+e.OutputTokens));
  var missing=requests.Count(e=>e.InputTokens+e.OutputTokens==0);
  return "Token 合计 "+requests.Sum(e=>e.InputTokens+e.OutputTokens)+"（"+String.Join(" · ",usage)+"）"+(missing>0?"，另有 "+missing+" 次用量未返回":"");
 }
}