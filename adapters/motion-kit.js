// This library is embedded only in the offline scene's sandboxed canvas.
function motionKit(g,t,required){
 let count=0
 const ink='#173146',pi=Math.PI
 g.lineJoin=g.lineCap='round'
 function paint(p,f,s,w){
  if(f&&f!=='null'){g.fillStyle=f;g.fill(p)}
  if(s&&s!=='null'&&w!==0){g.lineWidth=w||3;g.strokeStyle=s;g.stroke(p)}
 }
 const P=(d,f,s,w)=>paint(new Path2D(d),f,s,w)
 function E(x,y,a,b,f,s,w,r=0){const p=new Path2D();p.ellipse(x,y,a,b,r,0,2*pi);paint(p,f,s,w)}
 function L(x,y,u,v,s=ink,w=3){const p=new Path2D();p.moveTo(x,y);p.lineTo(u,v);paint(p,null,s,w)}
 function G(x,y,r,fn,k=1){g.save();try{g.translate(x,y);g.rotate(r);g.scale(k,k);fn()}finally{g.restore()}}
 function R(x,y,w,h,f){g.fillStyle=f;g.fillRect(x,y,w,h)}
 function grad(y,z,...colors){
  const a=g.createLinearGradient(0,y,0,z)
  colors.forEach((c,i)=>a.addColorStop(i/(colors.length-1),c));return a
 }
 function ease(u,a,b){const v=Math.max(0,Math.min(1,(u-a)/(b-a)));return v*v*(3-2*v)}
 function ripple(x,y,u,r=65){
  if(u<0||u>1)return
  g.save();g.globalAlpha*=1-u;E(x,y,6+r*u,2+r*u*.17,null,'#fff9d5',3);g.restore()
 }
 // A reusable rod rig. All contacts derive from the same hand pivot and line end.
 function rod(x=442,y=351,water=565,cycle=6,fish='#ef7748'){
  if(required&&(x!==442||y!==351||water!==565||cycle!==6))throw Error('保持握把和水面约定')
  count++
  const u=(t%cycle)*6/cycle
  const cast=ease(u,.12,1.14),strike=ease(u,2.95,3.33)-ease(u,3.33,3.82)
  const pull=ease(u,3.36,4.26)-ease(u,5.07,5.75)
  const reset=ease(u,5.08,5.94)
  const swing=cast-reset
  const a=-.83+.54*swing-.42*pull+.054*strike+.02*Math.sin(u*pi)
  const length=395,dx=Math.cos(a),dy=Math.sin(a),X=x+dx*length,Y=y+dy*length
  const hookX=725+195*swing-83*pull+pull*16*Math.sin(7*u)
  const hookY=y+57+(water-y-31)*swing+26*strike-222*pull+4*Math.sin(3*pi*u)-82*Math.sin(cast*pi)
  const tension=1-pull
  const midX=(X+hookX)/2+15*tension,midY=(Y+hookY)/2+20*tension
  P('M'+X+' '+Y+' Q'+midX+' '+midY+' '+hookX+' '+hookY,null,'#103148',3.6)
  P('M'+X+' '+Y+' Q'+midX+' '+midY+' '+hookX+' '+hookY,null,'#fff7dc',1.45)
  const shaft='M'+x+' '+y+' Q'+(x+dx*208)+' '+(y+dy*208-22-27*pull)+' '+X+' '+Y
  P(shaft,null,ink,9);P(shaft,null,'#dfa455',4)
  L(x-62*dx,y-62*dy,x+35*dx,y+35*dy,ink,18)
  L(x-60*dx,y-60*dy,x+28*dx,y+28*dy,'#aa5038',10)
  E(x+35*dx,y+35*dy+13,14,14,'#e3a64a',ink,4);E(x+35*dx,y+35*dy+13,6,6,ink)
  const s=.90,fx=(1-s)**2*X+2*(1-s)*s*midX+s*s*hookX,fy=(1-s)**2*Y+2*(1-s)*s*midY+s*s*hookY
  G(fx,fy,Math.atan2(midX-hookX,hookY-midY),()=>{
   L(0,-25,0,13,ink,3);E(0,0,10,17,'#fffbe1',ink,3);E(0,-7,9,9,'#ff4630',ink,2)
  })
  if(u>3.35&&u<5.64){
   g.save();g.globalAlpha*=ease(u,3.35,3.64)*(1-ease(u,5.29,5.64))
   G(hookX,hookY,.25*Math.sin(u*17),()=>{
    P('M0 72 Q28 98 36 114 L2 102 -29 116 Q-29 99 0 72',fish,ink,4)
    P('M0 0 Q46 21 23 65 Q10 85 0 86 Q-36 70 -29 30 Q-20 6 0 0',fish,ink,4)
    P('M0 5 Q-33 46 -1 80 Q-20 67 -26 44 Q-29 19 0 5','#ffe1b6')
    E(9,21,9,9,'#fffcdf',ink,2);E(11,19,4,4,ink)
    P('M7 47 Q23 45 25 65 Q11 65 7 47','#fff2ca',ink,2)
   })
   g.restore()
  }
  for(const at of [1.14,2.95,3.58]){
   const k=(u-at)/.89
   ripple(920,water,k,88);ripple(920,water,k-.14,65)
   if(k>0&&k<1)for(let i=-3;i<=3;i++)E(920+i*28*k,water-4*k*(1-k)*(90-6*i*i),3,6,'#fff9df')
  }
  return {x,y,a,hookX,hookY}
 }
 return {P,E,L,G,R,grad,ease,ripple,rod,check(){if(required&&count!==1)throw Error('应在每帧绘制一次钓具')}}
}