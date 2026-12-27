using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Windows.Controls;
using System.Diagnostics;
using System.Collections.Generic;
using System.Windows.Media.Animation;
partial class Blackboard {
 static readonly string[] skyName={"Luna","Sol","Astra"}, accent={"#89E8FF","#FFBD83","#C7A1FF"},
  tint={"#193847","#493027","#372951"},edge={"#406F80","#82563D","#73539D"};
 int SkyId(string id){return id==Quick?0:id==Standard?1:2;}
 Firmament sky;
 void MountSky(){
  sky=new Firmament();Q<Grid>("art").Children.Add(sky);
  sky.IsVisibleChanged+=(s,e)=>PlaySky();
  w.StateChanged+=(s,e)=>PlaySky();
  w.Closed+=(s,e)=>sky.Play(false);
  Q<ScrollViewer>("page").ScrollChanged+=(s,e)=>PlaySky();
 }
 void PlaySky(){
  sky.Play(Animate&&sky.IsVisible&&w.WindowState!=WindowState.Minimized&&Q<ScrollViewer>("page").VerticalOffset<Q<Grid>("hero").ActualHeight);
 }
 int themed=-1;
 void Theme(){
  int k=SkyId(mode);
  if(themed!=k){
   themed=k;sky.Switch(k,Animate);
   var button=Q<Button>("start");
   var prev=button.Background as LinearGradientBrush;
   var next=new LinearGradientBrush((Color)ColorConverter.ConvertFromString(new[]{"#CCF8FF","#FFE1B4","#E6D1FF"}[k]),(Color)ColorConverter.ConvertFromString(accent[k]),30);
   if(Animate&&prev!=null)for(int j=0;j<2;j++){
    var stop=next.GradientStops[j];
    stop.BeginAnimation(GradientStop.ColorProperty,new ColorAnimation(prev.GradientStops[j].Color,stop.Color,TimeSpan.FromSeconds(.56)));
   }
   button.Background=next;
   Q<Border>("glow").BorderBrush=B(accent[k]);Q<Border>("glow").Background=B("#18"+accent[k].Substring(1));
  }
 }
 // One lightweight clock drives all visible layers. A new selection starts at the
 // current blend, including when the user changes direction during a transition.
 sealed class Firmament:FrameworkElement{
  readonly DispatcherTimer timer=new DispatcherTimer(DispatcherPriority.Background);
  readonly Stopwatch watch=new Stopwatch();
  readonly double[] weight={0,1,0},initial=new double[3];
  readonly BitmapSource[] bg=new BitmapSource[3],orb=new BitmapSource[3],land=new BitmapSource[2];
  readonly BitmapSource rings,mist;
  readonly RadialGradientBrush[] halo=new RadialGradientBrush[3];
  readonly RadialGradientBrush sparkle=Glow(Colors.White);
  readonly Brush[] sea=new Brush[65];
  readonly Brush bird=new SolidColorBrush(Color.FromRgb(65,30,48));
  readonly LinearGradientBrush aurora=new LinearGradientBrush();
  readonly Pen streak;
  public int selected=1,ticks;
  public bool Running{get{return timer.IsEnabled;}}
  public double Strength{get{return weight[selected];}}
  double start=-1,time;
  BitmapSource interrupted;
  public Firmament(){
   IsHitTestVisible=false;ClipToBounds=true;
   for(int i=0;i<sea.Length;i++){
    sea[i]=new SolidColorBrush(Color.FromArgb((byte)(i*3),255,248,190));sea[i].Freeze();
   }
   for(int i=0;i<3;i++){
    bg[i]=ArtImage(skyName[i]+"Sky.png");orb[i]=ArtImage(skyName[i]+"Orb.png");
    if(i<2)land[i]=ArtImage(skyName[i]+"Land.png");
    halo[i]=Glow(new[]{Color.FromRgb(164,255,253),Color.FromRgb(255,242,137),Color.FromRgb(217,147,255)}[i]);
   }
   rings=ArtImage("AstraRings.png");mist=ArtImage("Mist.png");
   aurora.StartPoint=new Point(0,0);aurora.EndPoint=new Point(0,1);
   aurora.GradientStops.Add(new GradientStop(Color.FromArgb(0,102,98,248),0));
   aurora.GradientStops.Add(new GradientStop(Color.FromArgb(45,87,177,255),.51));
   aurora.GradientStops.Add(new GradientStop(Color.FromArgb(155,85,255,214),.93));
   aurora.GradientStops.Add(new GradientStop(Color.FromArgb(0,78,255,202),1));aurora.Freeze();
   streak=new Pen(new LinearGradientBrush(Colors.White,Color.FromArgb(0,219,236,255),new Point(0,1),new Point(1,0)),1.15);streak.Freeze();
   timer.Interval=TimeSpan.FromMilliseconds(14);
   timer.Tick+=(s,e)=>{
    if(watch.Elapsed.TotalSeconds-time<(start>=0?.014:.028))return;
    Update();ticks++;InvalidateVisual();
   };
  }
  static RadialGradientBrush Glow(Color c){
   var b=new RadialGradientBrush();
   b.GradientStops.Add(new GradientStop(c,0));c.A=119;b.GradientStops.Add(new GradientStop(c,.32));c.A=0;b.GradientStops.Add(new GradientStop(c,1));b.Freeze();return b;
  }
  public void Play(bool on){
   if(on){if(!timer.IsEnabled){watch.Start();timer.Start();}}
   else{watch.Stop();timer.Stop();Finish();InvalidateVisual();}
  }
  void Finish(){start=-1;interrupted=null;for(int i=0;i<3;i++)weight[i]=i==selected?1:0;}
  void Update(){
   time=watch.Elapsed.TotalSeconds;
   if(start<0)return;
   double p=(time-start)/.86;
   if(p>=1){Finish();return;}
   p=p*p*(3-2*p);
   for(int i=0;i<3;i++)weight[i]=initial[i]*(1-p)+(i==selected?p:0);
  }
  public void Switch(int k,bool animate){
   Update();
   if(start>=0&&animate&&Running&&ActualWidth>0&&ActualHeight>0){
    var image=new RenderTargetBitmap((int)Math.Ceiling(ActualWidth),(int)Math.Ceiling(ActualHeight),96,96,PixelFormats.Pbgra32);
    image.Render(this);image.Freeze();interrupted=image;
   }
   selected=k;
   if(animate&&Running){Array.Copy(weight,initial,3);start=time;}
   else Finish();
   InvalidateVisual();
  }
  static double S(double a){return Math.Sin(a);}
  static double C(double a){return Math.Cos(a);}
  static double Fr(double x){return x-Math.Floor(x);}
  static double Rand(int i){return Fr(S(i*491.77+72)*8453.15);}
  static void Disc(DrawingContext d,Brush b,double x,double y,double r){d.DrawEllipse(b,null,new Point(x,y),r,r);}
  static void Light(DrawingContext d,Brush b,double x,double y,double r,double opacity){
   d.PushOpacity(Math.Max(0,Math.Min(1,opacity)));Disc(d,b,x,y,r);d.Pop();
  }
  void Star(DrawingContext d,double x,double y,double s){
   Disc(d,sparkle,x,y,s*5);Disc(d,Brushes.White,x,y,s*.61);
   d.DrawEllipse(Brushes.White,null,new Point(x,y),s*.18,s*2.9);
   d.DrawEllipse(Brushes.White,null,new Point(x,y),s*2.2,s*.16);
  }
  void Night(DrawingContext d,double w,double h,double t,int k){
   if(k==0){
    for(int j=0;j<2;j++){
     var ribbon=new StreamGeometry();
     using(var ctx=ribbon.Open()){
      ctx.BeginFigure(new Point(-5,-.17*h),true,true);
      for(int i=0;i<=100;i++){
       double q=i*.01;
       double level=.29+.12*S(8*q+t*.74+j*2.3)+.057*S(17*q-t*.52)+.022*C(24*q+t);
       ctx.LineTo(new Point(q*(w+10)-5,h*level),true,true);
      }
      ctx.LineTo(new Point(w+5,-.17*h),true,true);
     }
     ribbon.Freeze();d.PushOpacity(.56+.24*S(t*1.15+j));d.DrawGeometry(aurora,null,ribbon);d.Pop();
    }
   }
   for(int i=0;i<(k==0?36:84);i++){
    double l=.5+.5*S(t*(1.2+Rand(i)*2)+i*2);
    double x=Fr(Rand(i)+t*.0025)*w,y=Rand(i+120)*h*(k==0?.56:.84);
    Star(d,x,y,(.32+Rand(i+56)*1.45)*(.32+.82*l));
   }
   for(int j=0;j<(k==0?2:4);j++){
    double phase=Fr((t+1.4*j+.31)/(3.74+.45*j));
    if(phase>.32)continue;
    double p=phase/.32,x=w*(.47+.47*Rand(j+2)-.34*p),y=h*(.02+.18*Rand(j+4)+p*.425);
    d.PushOpacity(S(p*Math.PI));d.DrawLine(streak,new Point(x,y),new Point(x+.14*w,y-.175*h));
    Star(d,x,y,1.36);d.Pop();
   }
  }
  void Ocean(DrawingContext d,double w,double h,double t,double cx){
   for(int i=0;i<132;i++){
    double q=Fr(Rand(i)*2+t*.096),x=cx+(Rand(i+183)-.5)*h*(.37+q*.52)+h*.017*S(t*2+i);
    double y=h*(.57+q*.28),l=1+S(i*32+t*(2+Rand(i)));
    var paint=sea[(int)(32*l*(1-q))];
    d.DrawEllipse(paint,null,new Point(x,y),(.007+.066*Rand(i+75))*h*(.3+l*.4),.5+h*.0029*q);
   }
   for(int i=0;i<6;i++){
    double q=Fr(.28+t*.039),x=w*(q-.093+.035*i),y=h*(.3+.037*Math.Abs(i-3)+.024*S(t*1.7+i)+.055*C(q*6));
    double a=h*(.014+.01*Rand(i)),flap=S(t*5.4+i*2.24)*a*.62;
    var wings=new StreamGeometry();
    using(var ctx=wings.Open()){
     ctx.BeginFigure(new Point(x-a,y-flap),true,true);
     ctx.QuadraticBezierTo(new Point(x-a*.42,y-a*.3),new Point(x,y),true,true);
     ctx.QuadraticBezierTo(new Point(x+a*.27,y-a*.36),new Point(x+a,y-flap*.78),true,true);
     ctx.QuadraticBezierTo(new Point(x+a*.41,y-a*.1),new Point(x,y+a*.34),true,true);
     ctx.QuadraticBezierTo(new Point(x-a*.45,y-a*.09),new Point(x-a,y-flap),true,true);
    }
    wings.Freeze();d.PushOpacity(Math.Min(1,Math.Min(q,1-q)*6));d.DrawGeometry(bird,null,wings);d.Pop();
   }
  }
  void Planet(DrawingContext d,double x,double y,double r,double t){
   d.PushTransform(new RotateTransform(-18+4*S(t*.53),x,y));
   var box=new Rect(x-r*2.41,y-r*.482,r*4.82,r*.964);
   for(int half=0;half<2;half++){
    if(half==1)d.DrawImage(orb[2],new Rect(x-r,y-r,2*r,2*r));
    d.PushClip(new RectangleGeometry(new Rect(box.X,half==0?box.Y:y,box.Width,box.Height*.5)));
    d.DrawImage(rings,box);d.Pop();
    for(int j=0;j<3;j++){
     double a=t*(.74+.24*j)+j*2.1;
     if((S(a)<0)!=(half==0))continue;
     double q=r*(2.54-.49*j),cx=x+q*C(a),cy=y+.2*q*S(a);
     Disc(d,halo[2],cx,cy,r*.24);Disc(d,Brushes.LavenderBlush,cx,cy,r*(.06-.015*j));
    }
   }
   d.Pop();
  }
  void DrawWorld(DrawingContext d,double w,double h,int k,double t){
   double z=1-weight[k],px=z*(k==selected?.038:-.038);
   d.DrawImage(bg[k],new Rect(w*(-.075+px+.019*S(t*.22)),0,w*1.15,h));
   double x=w*(.69+px)+h*.021*S(t*.63);
   double y=h*((k==0?.325:k==1?.413:.417)+.027*S(t*.85+k)+.18*z*z);
   double r=h*(k==0?.183:k==1?.194:.223)*(1+.018*S(t*1.4));
   if(k!=1)Night(d,w,h,t,k);
   Light(d,halo[k],x,y,r*(2.6+.2*S(t*1.8)),.81+.16*S(t*1.8));
   if(k==2)Planet(d,x,y,r,t);
   else{
    if(k==1)d.PushClip(new RectangleGeometry(new Rect(0,0,w,h*.568)));
    d.DrawImage(orb[k],new Rect(x-r,y-r,r*2,r*2));
    if(k==1){
     d.Pop();
     for(int j=0;j<3;j++){
      double q=Fr(t*.025+j*.333);
      d.DrawImage(mist,new Rect((q*1.94-.85)*w,(.215+.081*j)*h,.85*w,h*.217));
     }
     Ocean(d,w,h,t,x);
    }
    d.DrawImage(land[k],new Rect(w*(-.036-px*.6+.007*C(t*.27)),0,w*1.072,h));
   }
  }
  protected override void OnRender(DrawingContext d){
   double w=ActualWidth,h=ActualHeight;
   if(w<1||h<1)return;
   if(start<0){DrawWorld(d,w,h,selected,time);return;}
   // Reuse the outgoing composition even if another selection interrupts a wipe.
   int last=0;
   for(int i=1;i<3;i++)if(initial[i]>initial[last])last=i;
   if(interrupted!=null)d.DrawImage(interrupted,new Rect(0,0,w,h));
   else DrawWorld(d,w,h,last,time);
   double u=Math.Min(1,(time-start)/.86);
   double p=u*u*(3-2*u);
   bool fromRight=last<selected;
   double edgeX=(fromRight?1-p:p)*1.62-.31;
   var mask=new LinearGradientBrush(fromRight?Colors.Transparent:Colors.White,fromRight?Colors.White:Colors.Transparent,new Point(w*(edgeX-.19),h*.5-w*.045),new Point(w*(edgeX+.19),h*.5+w*.045));
   mask.MappingMode=BrushMappingMode.Absolute;
   mask.Freeze();
   d.PushOpacityMask(mask);DrawWorld(d,w,h,selected,time);d.Pop();
   var flash=new LinearGradientBrush();
   flash.MappingMode=BrushMappingMode.Absolute;
   flash.StartPoint=mask.StartPoint;flash.EndPoint=mask.EndPoint;
   flash.GradientStops.Add(new GradientStop(Colors.Transparent,0));
   flash.GradientStops.Add(new GradientStop(Color.FromArgb(42,255,241,231),.5));
   flash.GradientStops.Add(new GradientStop(Colors.Transparent,1));
   flash.Freeze();d.DrawRectangle(flash,null,new Rect(0,0,w,h));
  }
 }
}
