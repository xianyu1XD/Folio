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
using System.Windows.Documents;
partial class Blackboard {
 static void InlinesFor(Paragraph p,string s){
  int pos=0;
  foreach(Match part in Regex.Matches(s,@"\*\*(?<bold>[^*\n]{1,500})\*\*|`(?<code>[^`\n]+)`|(?i:<(?<tag>strong|b)>(?<bold>[^<\n]+)</\k<tag>>)")){
   if(pos<part.Index)p.Inlines.Add(new Run(s.Substring(pos,part.Index-pos)));
   bool code=part.Groups["code"].Success;
   var t=new Run(part.Groups[code?"code":"bold"].Value);
   if(code){t.FontFamily=new FontFamily("Cascadia Mono, Consolas, Microsoft YaHei UI");t.Background=B("#25253B");t.Foreground=B("#BDACFF");}
   else t.FontWeight=FontWeights.SemiBold;
   p.Inlines.Add(t);pos=part.Index+part.Length;
  }
  if(pos<s.Length)p.Inlines.Add(new Run(s.Substring(pos)));
 }
 static FrameworkElement Formatted(string raw){
  if(raw.Length>60000||raw.Count(x=>x=='\n')>900)return Selectable(raw,16);
  var doc=new FlowDocument{FontFamily=new FontFamily("Segoe UI, Microsoft YaHei UI"),FontSize=16,Foreground=B(ink),PagePadding=new Thickness(0),LineHeight=27};
  bool code=false,space=false;var lines=raw.Replace("\r","").Split('\n');
  for(int i=0;i<lines.Length;i++){
   string line=lines[i];string trim=line.TrimStart();
   if(trim.StartsWith("```")){code=!code;continue;}
   if(!code&&String.IsNullOrWhiteSpace(line)){space=true;continue;}
   var p=new Paragraph{Margin=new Thickness(0,space?10:0,0,3)};space=false;
   if(code){
    p.Inlines.Add(new Run(line));p.FontFamily=new FontFamily("Cascadia Mono, Consolas, Microsoft YaHei UI");p.FontSize=14;p.LineHeight=23;
    p.Background=B("#10121A");p.Margin=new Thickness(0);p.Padding=new Thickness(10,0,10,0);
   }else if(Regex.IsMatch(trim,@"^#{1,6}\s")){
    int level=trim.TakeWhile(c=>c=='#').Count();p.FontSize=level<2?22:level==2?19:17;p.FontWeight=FontWeights.SemiBold;
    p.Margin=new Thickness(0,i==0?0:12,0,5);InlinesFor(p,trim.Substring(level).Trim());
   }else if(trim.StartsWith("- ")||trim.StartsWith("* ")){
    p.Margin=new Thickness(16,0,0,4);p.TextIndent=-16;p.Inlines.Add(new Run("•  "){Foreground=B(flame)});InlinesFor(p,trim.Substring(2));
   }else if(trim.StartsWith("> ")){
    p.BorderBrush=B("#9481F4");p.BorderThickness=new Thickness(3,0,0,0);p.Padding=new Thickness(11,0,0,0);p.Foreground=B(muted);InlinesFor(p,trim.Substring(2));
   }else if(trim.StartsWith("|")&&trim.EndsWith("|")&&i+1<lines.Length&&Regex.IsMatch(lines[i+1],@"^\s*\|[\s:|\-]+\|\s*$")){
    int cols=trim.Split('|').Length-2;
    if(cols>0&&cols<=7){
     var table=new Table{CellSpacing=1,Margin=new Thickness(0,7,0,12),FontSize=14,LineHeight=22};
     for(int col=0;col<cols;col++)table.Columns.Add(new TableColumn());
     var group=new TableRowGroup();table.RowGroups.Add(group);
     int start=i;
     for(;i<lines.Length;i++){
      var parts=lines[i].Trim().Split('|');if(parts.Length!=cols+2||parts[0]!=""||parts.Last()!="")break;
      if(i==start+1)continue;
      var row=new TableRow();group.Rows.Add(row);
      for(int col=0;col<cols;col++){
       var cell=new Paragraph();InlinesFor(cell,parts[col+1].Trim());row.Cells.Add(new TableCell(cell){Padding=new Thickness(7,5,7,5),Background=B(i==start?"#2B2C3D":"#1D1F2D"),FontWeight=i==start?FontWeights.SemiBold:FontWeights.Normal});
      }
     }
     i--;doc.Blocks.Add(table);continue;
    }
    InlinesFor(p,line);
   }else InlinesFor(p,line);
   doc.Blocks.Add(p);
  }
  return new RichTextBox(doc){IsReadOnly=true,IsDocumentEnabled=false,Background=Brushes.Transparent,BorderThickness=new Thickness(0),Padding=new Thickness(0),VerticalScrollBarVisibility=ScrollBarVisibility.Disabled,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
 }
}
