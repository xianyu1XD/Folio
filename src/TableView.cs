using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Linq;
using System.Globalization;

partial class Blackboard {
 FrameworkElement TableView(string final){
  if((run.Extension!="csv"&&run.Extension!="tsv")||run.Batch=="")return null;
  Sheet table;
  try{table=DecodeTable(final,run.Extension=="csv"?',':'\t');}catch{return null;}
  if(table.Headers.Length>8||table.Headers.Length<2||table.Rows.Count==0)return null;
  var panel=new StackPanel();
  var grid=new Grid();
  int count=Math.Min(table.Rows.Count,80);
  bool amounts=run.Batch=="汇总"&&table.Headers.Length==2;
  for(int k=0;k<table.Headers.Length;k++)grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star),MinWidth=120});
  decimal largest=0;
  if(amounts)largest=table.Rows.Select(x=>Math.Abs(TableNumber(x[1]))).Max();
  for(int i=0;i<=count;i++){
   grid.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
   var row=i==0?table.Headers:table.Rows[i-1];
   for(int j=0;j<row.Length;j++){
    var item=new Grid{Margin=new Thickness(12,8,12,8),MinHeight=26};
    string value=row[j];
    if(i>0&&amounts&&j==1&&largest>0){
     decimal n=TableNumber(value);var graph=new Grid();
     double portion=(double)(Math.Abs(n)/largest);
     graph.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(portion,GridUnitType.Star)});
     graph.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1-portion,GridUnitType.Star)});
     graph.Children.Add(new Border{Background=B(n>=0?"#23433F":"#512F38"),CornerRadius=new CornerRadius(4)});
     item.Children.Add(graph);
    }
    var label=Label(Cut(value,160),14,i==0?"#AFB3C8":ink,i==0);
    label.ToolTip=Cut(value,1000);label.Margin=new Thickness(5,0,5,0);
    if(amounts&&j==1){label.HorizontalAlignment=HorizontalAlignment.Right;label.FontFamily=new FontFamily("Consolas, Microsoft YaHei UI");}
    item.Children.Add(label);
    var cell=new Border{Child=item,Background=B(i==0?"#252837":"#171923"),BorderThickness=new Thickness(0,0,0,1),BorderBrush=B("#2B2F3D")};
    Grid.SetRow(cell,i);Grid.SetColumn(cell,j);grid.Children.Add(cell);
   }
  }
  var top=new DockPanel{Margin=new Thickness(0,3,0,10)};
  var raw=Action55("查看原文");raw.Click+=(s,e)=>Inspect("原始数据",final);DockPanel.SetDock(raw,Dock.Right);top.Children.Add(raw);
  top.Children.Add(Label(run.Extension.ToUpperInvariant()+"     /     "+table.Rows.Count+" 行    "+table.Headers.Length+" 列",13,muted));panel.Children.Add(top);
  panel.Children.Add(new ScrollViewer{Content=grid,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,VerticalScrollBarVisibility=ScrollBarVisibility.Disabled});
  if(count<table.Rows.Count)panel.Children.Add(Hint55("预览前 "+count+" 行。复制和保存包含全部 "+table.Rows.Count+" 行。"));
  return panel;
 }
 void LocalTools(){
  var host=new StackPanel();
  host.Children.Add(Hint55("在中等档开启按需调度。首行填写操作，换行粘贴数据。识别成功后，输入框下方会显示 0 次模型调用。"));
  var samples=new[]{
   new[]{"表格","按门店分组，金额求和，按金额降序，输出 CSV","CSV 转 JSON","按订单号去重，保留第一条"},
   new[]{"文本与计算","按行去重，保留原顺序","格式化 JSON","计算：(268.50 + 139.90) × 0.85 - 30"},
   new[]{"可信项目","@构建 src/App.csproj","@测试 tests/app.test.js"}
  };
  foreach(var group in samples){
   var section=new StackPanel();section.Children.Add(Label(group[0],15,ink,true));
   foreach(string text in group.Skip(1)){
    var line=Selectable(text,14);line.Margin=new Thickness(0,5,0,0);section.Children.Add(line);
   }
   var shell=Block(section,"#151721",grey,10,new Thickness(15));shell.Margin=new Thickness(0,0,0,10);host.Children.Add(shell);
  }
  host.Children.Add(Hint55("构建和测试会运行项目代码，执行前会显示确认。验收要求中的检查摘要可能提供给模型。"));
  ShowSheet("本机工具",new ScrollViewer{Content=host,MaxHeight=Math.Min(580,w.ActualHeight-155),HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,VerticalScrollBarVisibility=ScrollBarVisibility.Auto},Math.Min(w.ActualWidth-50,680));
 }
}
