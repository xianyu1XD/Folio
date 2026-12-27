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
 sealed class ExtensionEditor {
  readonly Blackboard app;
  public Window Dialog;
  StackPanel cards,form;
  ComboBox transport,agent;
  TextBox title,model,endpoint,effort;
  PasswordBox key;
  FrameworkElement keyField,agentField,urlField;
  TextBlock hint,feedback,keyPrompt;
  Button remove,save;
  ExtraAgent editing;
  bool binding,dirty,closed;
  static FrameworkElement Field(string name,FrameworkElement input){
   if(input is TextBox){
    ((TextBox)input).BorderThickness=new Thickness(0);
    var field=(TextBox)input;field.Background=Brushes.Transparent;
    var layout=new Grid();var prompt=Label(name=="显示名称"?"例如 资料助手":name=="接口地址"?"https://example.com/v1":name=="模型 ID"?"服务商提供的模型名称":"可选，留空使用服务默认值",13,"#8F94AC");
    prompt.Margin=new Thickness(10,0,5,0);prompt.IsHitTestVisible=false;layout.Children.Add(prompt);layout.Children.Add(field);
    var frame=Block(layout,"#1A1C29","#393B4A",7,new Thickness(0));
    field.TextChanged+=(s,e)=>prompt.Visibility=Show(field.Text=="");
    field.GotKeyboardFocus+=(s,e)=>frame.BorderBrush=B("#AD99F4");field.LostKeyboardFocus+=(s,e)=>frame.BorderBrush=B("#393B4A");
    input=frame;
   }
   var row=new DockPanel{Margin=new Thickness(0,6,0,6)};
   var caption=Label(name,13,muted);caption.Width=90;row.Children.Add(caption);row.Children.Add(input);return row;
  }
  TextBox Input(string description){
   var t=new TextBox{Background=B("#1A1C29"),BorderBrush=B("#383A4C"),BorderThickness=new Thickness(1),Padding=new Thickness(8,5,8,5),
    FontSize=14,VerticalContentAlignment=VerticalAlignment.Center,MinHeight=33,ToolTip=description,MaxLength=500};
   t.TextChanged+=(s,e)=>Edited();return t;
  }
  Button ActionButton(string text,Action click,bool main=false){
   var b=new Button{Content=text,Background=B(main?"#7761D6":"Transparent"),Foreground=B(main?"White":ink),Padding=new Thickness(12,8,12,8)};
   b.Click+=(s,e)=>click();return b;
  }
  void Edited(){if(!binding){dirty=true;feedback.Text="";}}
  bool Discard(){return !dirty||MessageBox.Show(Dialog,"放弃本页尚未保存的更改？","模型接入",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes;}
  public ExtensionEditor(Blackboard owner,Window parent){
   app=owner;Dialog=(Window)Resource("prefs.xaml");if(parent!=null)Dialog.Owner=parent;
   Dialog.Title="Folio · 模型接入";Dialog.Width=805;Dialog.Height=Math.Min(642,SystemParameters.WorkArea.Height-20);
   var page=new DockPanel();
   var header=new DockPanel{Background=Brushes.Transparent,Margin=new Thickness(0,0,0,16)};
   header.MouseLeftButtonDown+=(s,e)=>{if(e.LeftButton==MouseButtonState.Pressed)Dialog.DragMove();};
   header.Children.Add(Label("模型接入",23,ink,true));
   var close=ActionButton("关闭",Dialog.Close);close.HorizontalAlignment=HorizontalAlignment.Right;header.Children.Add(close);
   DockPanel.SetDock(header,Dock.Top);page.Children.Add(header);
   var rail=new DockPanel{Width=194,Margin=new Thickness(0,0,16,0)};
   var add=ActionButton("＋ 添加模型",()=>{if(Discard())Edit(null);});add.Background=B("#292B3C");
   add.Margin=new Thickness(0,0,0,13);DockPanel.SetDock(add,Dock.Top);rail.Children.Add(add);
   cards=new StackPanel();rail.Children.Add(new ScrollViewer{Content=cards,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});page.Children.Add(rail);
   form=new StackPanel();
   transport=new ComboBox();agent=new ComboBox();
   foreach(var box in new[]{transport,agent})box.Style=(Style)Dialog.FindResource("level");
   transport.Items.Add("Orca 代理  ·  聊天会话");transport.Items.Add("兼容 API  ·  仅文本");
   title=Input("例如 备用审查员");title.MaxLength=24;
   endpoint=Input("例如 https://example.com/v1，或完整的 /chat/completions 地址");
   model=Input("接口使用的模型 ID。Orca 模式可留空");effort=Input("可选，例如 low、high。由模型服务提供支持");
   key=new PasswordBox{BorderThickness=new Thickness(0),Background=Brushes.Transparent,VerticalContentAlignment=VerticalAlignment.Center,MaxLength=4096};
   var area=new Grid();keyPrompt=Label("输入 API Key",13,"#8C90A5");keyPrompt.IsHitTestVisible=false;area.Children.Add(keyPrompt);area.Children.Add(key);
   keyField=Field("API Key",Block(area,"#1A1C29","#383A4C",6,new Thickness(8,6,8,6)));
   agentField=Field("已安装代理",agent);urlField=Field("接口地址",endpoint);
   var section=Label("连接方式",17,ink,true);section.Margin=new Thickness(0,0,0,9);form.Children.Add(section);
   form.Children.Add(Field("接入类型",transport));form.Children.Add(Field("显示名称",title));
   form.Children.Add(agentField);form.Children.Add(urlField);form.Children.Add(keyField);
   form.Children.Add(Field("模型 ID",model));form.Children.Add(Field("思考强度",effort));
   var note=Label("强度可选，例如 low、high。请使用模型支持的值。",12,muted);
   note.Margin=new Thickness(90,0,0,3);form.Children.Add(note);
   hint=Label("",13,muted);hint.TextWrapping=TextWrapping.Wrap;hint.LineHeight=20;
   var guide=Block(hint,"#141520","Transparent",9,new Thickness(12,10,12,10));guide.Margin=new Thickness(0,9,0,6);form.Children.Add(guide);
   feedback=Label("",13,blue);feedback.TextWrapping=TextWrapping.Wrap;feedback.Margin=new Thickness(0,5,0,10);form.Children.Add(feedback);
   var actions=new DockPanel{LastChildFill=false};
   remove=ActionButton("移除连接",Remove);remove.Foreground=B("#F9A097");actions.Children.Add(remove);
   save=ActionButton("保存连接",Save,true);DockPanel.SetDock(save,Dock.Right);actions.Children.Add(save);form.Children.Add(actions);
   var frame=new DockPanel();
   form.Children.Remove(actions);DockPanel.SetDock(actions,Dock.Bottom);actions.Margin=new Thickness(0,12,0,0);frame.Children.Add(actions);
   frame.Children.Add(new ScrollViewer{Content=form,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
   page.Children.Add(Block(frame,"#1A1C29",grey,15,new Thickness(20)));
   Dialog.Content=Block(page,"#1D1F2D","#373947",0,new Thickness(21));
   transport.SelectionChanged+=(s,e)=>{Refresh();Edited();};agent.SelectionChanged+=(s,e)=>Edited();
   key.PasswordChanged+=(s,e)=>{keyPrompt.Visibility=Show(key.Password.Length==0);Edited();};
   Dialog.Closing+=(s,e)=>{if(!app.testing&&!Discard())e.Cancel=true;};Dialog.Closed+=(s,e)=>{closed=true;key.Clear();};
   Dialog.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape&&!transport.IsDropDownOpen&&!agent.IsDropDownOpen){e.Handled=true;Dialog.Close();}};
   Dialog.Loaded+=async(s,e)=>{app.Enter(page);await Discover();};
   var inputs=new FrameworkElement[]{transport,title,endpoint,key,agent,model,effort,save,remove,add,close};
   var ids=new[]{"type","name","endpoint","secret","agent","model","level","save","remove","add","close"};
   for(int n=0;n<inputs.Length;n++)System.Windows.Automation.AutomationProperties.SetAutomationId(inputs[n],"extra-"+ids[n]);
   Edit(null);
  }
  async Task Discover(){
   try{
    var items=await Task.Run(()=>Rows(Call("agent","installed"),"agents",0,200));
    if(closed)return;
    foreach(var x in items){
     string id=F(x,"id");if(!Regex.IsMatch(id,@"^[a-zA-Z0-9_.-]+$"))continue;
     var item=new ComboBoxItem{Content=F(x,"name")+"   ·   "+id,Tag=id};agent.Items.Add(item);
     if(editing!=null&&editing.Agent==id){binding=true;agent.SelectedItem=item;binding=false;}
    }
    if(items.Length==0&&transport.SelectedIndex==0)feedback.Text="未检测到可用的本机代理。";
   }catch{if(!closed&&transport.SelectedIndex==0)feedback.Text="Orca 不可用。仍可添加兼容文本接口。";}
  }
  void Refresh(){
   bool http=transport.SelectedIndex==1;
   agentField.Visibility=Show(!http);urlField.Visibility=keyField.Visibility=Show(http);
   hint.Text=http?"兼容 OpenAI Chat Completions。示例 https://example.com/v1。密钥由 Windows 加密保存在本机。仅可用于无附件的直达、整理、反例或裁决。":"代理须支持 Orca 聊天模式，沿用其本机认证。模型 ID 和强度可以留空。保存后在任务页面点选步骤分配模型，不会自动发起调用。";
   if(!binding)app.Enter(form,0,4);
  }
  void Edit(ExtraAgent c){
   binding=true;editing=c;cards.Children.Clear();
   if(app.extensions.Count==0){var empty=Label("尚未添加扩展",13,muted);empty.Margin=new Thickness(8,5,0,0);cards.Children.Add(empty);}
   foreach(var item in app.extensions){
    var saved=item;var line=new StackPanel();line.Children.Add(Label(item.Label,14,ink,true));var sub=Label(item.Http?"文本 API":item.Agent,12,muted);sub.Margin=new Thickness(0,4,0,0);line.Children.Add(sub);
    var b=ActionButton("",()=>{if(Discard())Edit(saved);});b.Content=line;b.HorizontalContentAlignment=HorizontalAlignment.Stretch;
    b.Background=B(c==item?"#362F51":"Transparent");cards.Children.Add(b);
   }
   title.Text=c==null?"":c.Label;endpoint.Text=c==null?"":c.BaseUrl;model.Text=c==null?"":c.Model;effort.Text=c==null?"":c.Effort;key.Clear();
   keyPrompt.Text=c!=null&&!String.IsNullOrEmpty(c.Token)?"留空保留密钥":"输入密钥，本机服务可留空";
   agent.SelectedItem=c==null?null:agent.Items.Cast<ComboBoxItem>().FirstOrDefault(x=>(string)x.Tag==c.Agent);
   transport.SelectedIndex=c==null||c.Http?1:0;transport.IsEnabled=c==null;
   remove.Visibility=Show(c!=null);feedback.Text=app.engineWarning;save.IsEnabled=remove.IsEnabled=app.engineWarning=="";
   Refresh();binding=false;dirty=false;app.Enter(form);
  }
  void Remove(){
   if(editing==null||MessageBox.Show(Dialog,"移除本机保存的「"+editing.Label+"」及其任务分配？已保存的历史记录会保留。","模型接入",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
   try{app.ChangeConnection(editing,null);Edit(null);}catch{feedback.Text="移除失败，请确认配置文件未被其他窗口更改。";}
  }
  void Save(){
   try{
    bool http=transport.SelectedIndex==1;var selected=agent.SelectedItem as ComboBoxItem;
    string token=key.Password;
    if(http&&editing!=null&&token=="")token=editing.Token;
    var next=new ExtraAgent{Key=editing==null?"ext-"+Guid.NewGuid().ToString("N"):editing.Key,
     Label=title.Text.Trim(),Http=http,Agent=!http&&selected!=null?(string)selected.Tag:"",
     Model=model.Text.Trim(),Effort=effort.Text.Trim(),BaseUrl=http?endpoint.Text.Trim():"",Token=http?token:""};
    app.ChangeConnection(editing,next);Edit(next);
    feedback.Foreground=B(green);feedback.Text="已保存。回到任务页，点击流程步骤即可分配。";feedback.BringIntoView();
   }catch(Exception ex){feedback.Foreground=B(blue);feedback.Text=ex.GetType()==typeof(Exception)?ex.Message:"无法保存，已保留原配置。";feedback.BringIntoView();}
  }
 }
 void Manage(Window parent){
  if(busy)return;
  var editor=new ExtensionEditor(this,parent);editor.Dialog.ShowDialog();Options();Display();
 }
}
