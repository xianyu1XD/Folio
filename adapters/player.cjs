// Reusable player, isolated from the model providers. Model code runs only in sandboxed Chrome frames.
const fs=require('node:fs'), path=require('node:path')
const attr=s=>s.replaceAll('&','&amp;').replaceAll('"','&quot;').replaceAll('<','&lt;').replaceAll('>','&gt;')
const policy="default-src 'none'; style-src 'unsafe-inline'; script-src 'unsafe-inline'; img-src data:; base-uri 'none'; form-action 'none'; object-src 'none'"
const meta='<meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><meta http-equiv="Content-Security-Policy" content="'+policy+'">'
function isolated(inner,title){
 return '<!DOCTYPE html><html lang="zh-CN"><head>'+meta.replace("default-src 'none';","default-src 'none'; frame-src 'self' about:;")+'<title>'+attr(title)+'</title><style>body,iframe{margin:0;border:0;width:100%;height:100%;display:block}html{height:100%}</style></head><body><iframe title="'+attr(title)+'" sandbox="allow-scripts" srcdoc="'+attr('<!DOCTYPE html>'+meta+inner)+'"></iframe></body></html>'
}
function play(art,ride){
 const backdrop=document.createElement('canvas'),edge=document.createElement('canvas')
 edge.width=4;edge.height=1
 const c=document.querySelector('canvas'),ctx=c.getContext('2d'),toggle=document.querySelector('#play'),rate=document.querySelector('#rate')
 let t=0,going=true,i=1,last=performance.now(),pace=[.5,1,1.5,2],w,h
 const bike=(t)=>{
  const a=t*Math.PI*1.6,s=a*165,p=(sign)=>[574+sign*43*Math.cos(a),525+sign*43*Math.sin(a)]
  return {a,s,left:p(-1),right:p(1),bob:2.8*Math.cos(2*a)}
 }
 function scenery(g,t,b,p){
  const grad=g.createLinearGradient(0,0,0,455)
  grad.addColorStop(0,p.sky);grad.addColorStop(1,'#fff6d8');g.fillStyle=grad;g.fillRect(0,0,1200,720)
  const oval=(x,y,w,h,color)=>{g.fillStyle=color;g.beginPath();g.ellipse(x,y,w,h,0,0,Math.PI*2);g.fill()}
  oval(950,130,83,83,'#ffffff50');oval(950,130,64,64,p.sun)
  function repeat(period,speed,paint){
   for(let x=-(b.s*speed%period);x<1200;x+=period)paint(x)
  }
  repeat(680,.018,x=>{
   for(const [dx,y,r] of [[120,101,35],[435,220,24],[583,68,13]]){
    oval(x+dx,y,r*2.42,r*.48,p.cloud);oval(x+dx-20,y-r*.48,r,r*.77,p.cloud);oval(x+dx+17,y-r*.34,r*.88,r*.55,p.cloud)
   }
  })
  g.fillStyle=p.hill
  repeat(550,.041,x=>{
   g.beginPath();g.moveTo(x,437);g.quadraticCurveTo(x+94,314,x+173,365);g.bezierCurveTo(x+288,431,x+319,257,x+473,385);g.lineTo(x+552,437);g.fill()
  })
  g.fillStyle=p.water;g.fillRect(0,424,1200,200)
  repeat(1440,.078,x=>{g.save();g.translate(x+85,206);paths(g,p.art);g.restore()})
  g.lineCap='round'
  for(let i=0;i<9;i++){
   const y=441+i*19
   repeat(220+(i%4)*65,.06+.023*i,x=>{
    g.beginPath();g.moveTo(x,y);g.lineTo(x+33+i*5+9*Math.sin(t*2+i),y)
    g.strokeStyle=i%2?'#ffffff88':'#fffcd9ac';g.lineWidth=2+i*.42;g.stroke()
   })
  }
  if(p.theme==='sea')repeat(1150,.1,x=>{
   g.save();g.translate(x+992,473+3*Math.sin(t*2));g.rotate(.05*Math.sin(t*2))
   paths(g,[['#254957','M-55 0 L49 0 L33 15 L-39 15Z',0],['#fff9e5','M-4 -89 L-4 -6 L-45 -6Z',0],['#ee694a','M2 -73 Q33 -34 40 -6 L2 -6Z',0]])
   g.restore()
  })
  g.fillStyle='#fff3cf';g.fillRect(0,590,1200,36)
  g.fillStyle=p.road;g.fillRect(0,609,1200,111)
  repeat(160,1,x=>{g.fillStyle='#fff7c1';g.fillRect(x,690,95,6);g.fillStyle='#57645066';g.fillRect(x+12,598,95,3);g.fillRect(x+114,658,13,3)})
  repeat(326,1.22,x=>{
   for(let j=0;j<9;j++){const h=18+19*Math.sin(j*1.17)**2
    g.save();g.translate(x+j*10,727);g.rotate(Math.sin(j)*.74);oval(0,-h/2,8,h/2,j%2?'#26736c':'#408472');g.restore()}
   oval(x+32,695,6,6,p.sun);oval(x+66,704,4,4,'#fff1c8')
  })
 }
 function paths(g,items){
  g.lineJoin='round';g.lineCap='round';g.strokeStyle='#173146'
  for(const [color,path,w] of items){
   const shape=new Path2D(path)
   g.fillStyle=color;g.fill(shape);if(w>0){g.lineWidth=w;g.stroke(shape)}
  }
 }
 function rider(g,t,b,p,far){
  const [x,y]=far?b.left:b.right
  const H=[far?536:517,341+b.bob],vx=x-H[0],vy=y-H[1]-12,L=Math.hypot(vx,vy)
  const d=Math.sqrt(Math.max(0,120*120-L*L/4))
  const K=[H[0]+vx/2+d*vy/L,H[1]+vy/2-d*vx/L]
  function leg(){
   g.lineJoin=g.lineCap="round"
   for(const [w,col] of [[25,"#173146"],[15,far?'#ce6440':p.foot]]){
    g.lineWidth=w;g.strokeStyle=col;g.beginPath();g.moveTo(...H);g.lineTo(...K);g.lineTo(x-5,y-12);g.stroke()
   }
   g.save();g.translate(x,y);g.rotate(.08*Math.sin(b.a))
   paths(g,[[far?'#cf6644':p.foot,'M-21 -15 Q-16 -24 -2 -18 Q17 -16 30 -7 Q34 1 23 2 L-18 1 Q-27 -2 -21 -15Z',4]])
   g.restore()
  }
  if(far){leg();return}
  g.save();g.translate(0,b.bob)
  const wave=12*Math.sin(6*t)
  paths(g,[[p.scarf,'M600 213 Q504 185 436 '+(211+wave)+' T300 174 L316 205 L290 216 Q371 244 432 '+(236+wave)+' T598 242Z',5]])
  paths(g,p.body)
  g.save();g.translate(612,191);g.rotate(.024*Math.sin(4*t));g.translate(-612,-191)
  paths(g,p.head)
  const [ex,ey]=p.eye
  g.save();g.translate(ex,ey);g.scale(1,(t%3.4)<.12?.12:1)
  for(const [a,x,y,col] of [[14,0,0,'#173146'],[11,0,0,'#fffdf1'],[8,3,0,'#172838'],[2.9,5,-3,'white']]){
   g.beginPath();g.arc(x,y,a,0,2*Math.PI);g.fillStyle=col;g.fill()
  }
  g.restore();g.restore()
  paths(g,[[p.scarf,'M556 211 Q592 228 642 218 L642 241 Q606 259 553 232Z',5],[p.scarf,'M561 215 Q537 204 532 226 Q535 246 561 234Z',4]])
  g.restore();leg()
 }
 function vehicle(g,b){
  g.lineCap='round';g.lineJoin='round'
  const line=(pts,s,col)=>{g.beginPath();pts.forEach(([x,y],i)=>i?g.lineTo(x,y):g.moveTo(x,y));g.lineWidth=s;g.strokeStyle=col;g.stroke()}
  const ring=(x,y,r,col,s)=>{g.beginPath();g.arc(x,y,r,0,Math.PI*2);if(s){g.lineWidth=s;g.strokeStyle=col;g.stroke()}else{g.fillStyle=col;g.fill()}}
  const navy='#173146',cream='#fff0ca',red='#f15337'
  g.fillStyle='#17314630';g.beginPath();g.ellipse(600,647,301,14,0,0,Math.PI*2);g.fill()
  for(const x of [440,760]){
   g.save();g.translate(x,540);g.rotate(b.s/107)
   for(let k=0;k<16;k++){g.rotate(Math.PI/8);line([[0,0],[101,0]],2.25,'#315064a0')}
   ring(0,0,100,navy,15);ring(0,0,100,cream,6);ring(0,0,94,navy,2)
   ring(0,0,11,navy);ring(0,0,5,cream);g.restore()
  }
  const frame=[[440,540],[530,406],[691,406],[574,525],[440,540],[530,406],[574,525],[518,370]]
  const fork=[[760,540],[672,355],[714,332],[740,333]]
  for(const p of [frame,fork]){line(p,16,navy);line(p,8,red)}
  line([[706,333],[744,333]],15,navy);line([[492,366],[529,366],[558,369]],20,navy)
  line([[501,362],[532,362]],4,'#a16545')
  line([[440,531],[574,503]],4,navy);line([[440,549],[574,547]],4,navy)
  ring(574,525,26,navy);ring(574,525,19,cream);ring(574,525,13,red)
  line([b.left,b.right],9,navy);ring(574,525,5,cream)
  for(const [x,y] of [b.left,b.right])line([[x-18,y+5],[x+18,y+5]],9,navy)
 }
 function draw(){
  ctx.reset()
  const scale=ride?Math.min(c.width/810,c.height/720):Math.min(c.width/1200,c.height/720)
  const wide=c.width/scale,high=c.height/scale
  ctx.setTransform(scale,0,0,scale,c.width/2-600*scale,c.height/2-360*scale)
  const b=bike(t)
  function layer(key,f){
   ctx.save();ctx.beginPath()
   try{f(ctx,t,{...b,left:[...b.left],right:[...b.right]})}catch(e){document.body.dataset.error=key+': '+String(e).slice(0,160);throw e}
   finally{ctx.restore()}
  }
  if(ride){
   layer('sky',g=>{
    const p=art.sky, top=360-high/2,side=600-wide/2
    g.fillStyle=p.sky;g.fillRect(side,top,wide,high)
    g.fillStyle=p.road;g.fillRect(side,689,wide,high)
    if(high>820){
     g.fillStyle=p.cloud
     for(let j=0;j<7;j++){
      const x=side+((wide+380)*8+310*j-b.s*.018)%(wide+380)-190
      const y=top+0.16*(high-720)+j*(high-720)*.032
      g.beginPath();g.ellipse(x,y,94,19,0,0,2*Math.PI);g.ellipse(x-29,y-14,41,30,0,0,2*Math.PI);g.fill()
     }
    }
    g.save();g.translate(600,0);g.scale(Math.max(1,wide/1200),1);g.translate(-600,0)
    scenery(g,t,b,p);g.restore()
    if(high>755){
     g.fillStyle='#29745f';g.fillRect(side,721,wide,high)
     for(let j=0;j<4;j++){
      const color=['#43816a','#296856','#1d554a','#163f3b'][j],dy=(high-720)/2
      g.fillStyle=color
      for(let k=-1;k<wide/160+3;k++){
       const x=side+k*160-(b.s*(1.02+j*.07)%160),y=739+j*dy*.23
       g.beginPath();g.ellipse(x,y+dy*.2,111,dy*.2+14,.04,0,2*Math.PI);g.fill()
       if(j<2){g.fillStyle=j?'#f8ab5f':'#fff3c8';g.beginPath();g.arc(x+29,y+19,6,0,2*Math.PI);g.fill();g.fillStyle=color}
      }
     }
    }
   })
   layer('subject',g=>rider(g,t,b,art.subject,true))
   layer('bike',g=>vehicle(g,b))
   layer('subject',g=>rider(g,t,b,art.subject,false))
  }else{
   layer('sky',()=>{
    // Extend only the distant edges. Keep the shared action plane at the same Y as the subject.
    const w=wide,h=high
    const g=backdrop.getContext('2d')
    g.reset()
    g.beginPath();g.save();g.setTransform(backdrop.width/1200,0,0,backdrop.height/720,0,0)
    try{art.sky(g,t,{...b,left:[...b.left],right:[...b.right]})}finally{g.restore()}
    const image=(sy,sh,y,hh)=>ctx.drawImage(backdrop,0,sy,backdrop.width,sh,600-w/2,y,w,hh)
    if(w>1201){
     // Only extend the margins, preserving horizontal registration of the action area.
     const a=Math.max(1,Math.round(backdrop.width/12)),side=(w-1200)/2
     const strip=(x,n,u,v)=>ctx.drawImage(backdrop,x,0,n,backdrop.height,u,0,v,720)
     strip(0,a,-side,side+101);strip(backdrop.width-a,a,1099,side+101)
     strip(a,backdrop.width-2*a,100,1000)
    }else if(h<=721)image(0,backdrop.height,360-h/2,h)
    else{
     // Keep the scene at its design aspect. Extend only the edge colours, not objects or clouds.
     const e=edge.getContext('2d'),side=(h-720)/2
     if(edge.width!==backdrop.width)edge.width=backdrop.width
     for(const i of [0,1]){
      e.drawImage(backdrop,0,i*(backdrop.height-1),backdrop.width,1,0,0,edge.width,1)
      ctx.drawImage(edge,0,0,edge.width,1,0,i?719:-side,1200,side+1)
      const y=i?720:0,fade=ctx.createLinearGradient(0,y,0,y+(i?side:-side))
      fade.addColorStop(0,'#18304900');fade.addColorStop(1,i?'#14294385':'#499ace30')
      ctx.fillStyle=fade;ctx.fillRect(0,i?720:-side,1200,side)
     }
     image(0,backdrop.height,0,720)
    }
   })
   layer('subject',art.subject)
  }
  if(art.detail)layer('detail',art.detail)
  c.dataset.time=t.toFixed(5);c.dataset.rate=pace[i];c.dataset.live=going
 }
 function size(){
  const d=Math.min(2,window.devicePixelRatio||1)
  w=innerWidth;h=innerHeight
  if(!w||!h)return
  c.width=Math.round(w*d);c.height=Math.round(h*d)
  if(!ride){
   const ss=Math.min(c.width/1200,c.height/720)
   backdrop.width=Math.max(1,Math.round(1200*ss));backdrop.height=Math.max(1,Math.round(720*ss))
  }
  c.style.width=c.width/d+'px';c.style.height=c.height/d+'px';draw()
 }
 function tick(now){
  if(w!==innerWidth||h!==innerHeight||!c.width||!c.height)size()
  if(going&&w&&h){t+=Math.min(.08,Math.max(0,(now-last)/1000))*pace[i];draw()}
  last=now;requestAnimationFrame(tick)
 }
 toggle.onclick=()=>{going=!going;last=performance.now();toggle.textContent=going?'Ⅱ':'▶';toggle.setAttribute('aria-label',going?'暂停':'继续');draw()}
 rate.onclick=()=>{i=(i+1)%pace.length;rate.textContent=pace[i]+'×';draw()}
 onkeydown=e=>{if(e.code==='Space'&&e.target.tagName!=='BUTTON'){e.preventDefault();toggle.click()}}
 onresize=size;size();requestAnimationFrame(tick)
}
function bindForm(solve){
 const form=document.querySelector('form'),out=document.querySelector('output')
 const submit=e=>{
  e.preventDefault()
  if(!form.reportValidity())return
  try{
   const input=Object.fromEntries(Array.from(form.querySelectorAll('input'),el=>[el.name,el.valueAsNumber]))
   const result=solve(input)
   if(!Number.isFinite(result))throw Error()
   out.value=String(+result.toPrecision(12))
  }catch{out.value='请核对输入'}
 }
 form.querySelector('button[type="submit"]').onclick=submit
 form.onkeydown=e=>{if(e.key==='Enter')submit(e)}
 form.onsubmit=submit
}
function compileLayer(key,s,kit,rod,seconds){
 // Some providers emit the complete callable rather than its body. Only unwrap (ctx,t) and (ctx,t,b); retain the outer frame and injected helpers.
 const wrap=/^\s*(?:\/\/PLAN [^\n]*\n\s*)?(?:function\s*(?:[a-zA-Z_$][\w$]*)?\s*\(\s*ctx\s*,\s*t\s*(?:,\s*b\s*)?\)|\(\s*ctx\s*,\s*t\s*(?:,\s*b\s*)?\)\s*=>)\s*\{([\s\S]*)\}\s*;?\s*$/.exec(s)
 if(wrap)s=wrap[1]
 const init=kit?'const T='+seconds+',q=t%T,phase=q/T;const __draw=motionKit(ctx,t,'+!!rod+'),{P,E,L,G,R,grad,ease,ripple,rod}=__draw;':''
 const src='function(ctx,t,b){'+init+'\n'+(rod?'try':'')+'{\n'+s+'\n}'+(rod?'finally{__draw.check()}':'')+'\n}'
 try{new (require('node:vm').Script)('"use strict";('+src+')',{filename:'folio-layer.js'})}
 catch(e){
  const at=/folio-layer\.js:(\d+)/.exec(e.stack||'')
  const n=at?Math.max(1,Math.min(s.split('\n').length,+at[1]-2)):0
  throw Error(key+': '+(n?'第 '+n+' 行，':'')+'函数语法错误 · '+String(e.message).slice(0,115))
 }
 return src
}
function checkRideDetail(art){
 const c=document.createElement('canvas');c.width=240;c.height=144
 const g=c.getContext('2d',{willReadFrequently:true})
 for(let i=0;i<13;i++){
  const t=i*.493
  g.reset();g.scale(.2,.2)
  art.detail(g,t,{a:t*5,s:t*825,left:[535,525],right:[618,525],bob:0})
  const p=g.getImageData(0,0,240,133).data
  for(let k=3;k<p.length;k+=4)if(p[k]>64)throw Error('骑行前景越过底部安全区 y=670')
 }
}
function checkLayers(art,plan,rod){
 const c=document.createElement('canvas');c.width=240;c.height=144
 const g=c.getContext('2d',{willReadFrequently:true})
 let peak=0,moved=0,first=null,x0=240,y0=144,x1=0,y1=0
 const times=new Set([...Array.from({length:13},(_,i)=>i*plan.period/13),...plan.beats])
 for(const ms of times){
  const t=ms/1000
  c.width=240
  g.setTransform(1,0,0,1,0,0);g.clearRect(0,0,c.width,c.height)
  if(c.width!==240||c.height!==144)throw Error('subject: 禁止修改画布大小')
  g.save();g.scale(.2,.2)
  try{art.subject(g,t,{a:t*5,s:t*825,left:[535,525],right:[618,525],bob:0})}catch(e){throw Error('subject: '+String(e).slice(0,130))}finally{g.restore()}
  const p=g.getImageData(0,0,240,144).data
  let n=0,d=0
  for(let j=3;j<p.length;j+=4){
   if(p[j]>32){
    n++;const k=j>>2,x=k%240,y=Math.floor(k/240)
    x0=Math.min(x,x0);x1=Math.max(x+1,x1);y0=Math.min(y,y0);y1=Math.max(y+1,y1)
   }
   if(first&&Math.abs(first[j]-p[j])+Math.abs(first[j-1]-p[j-1])+Math.abs(first[j-2]-p[j-2])+Math.abs(first[j-3]-p[j-3])>55)d++
  }
  if(rod){
   // Measure the actor separately from the pier and the moving tackle.
   let area=0
   for(let y=10;y<87;y++)for(let x=10;x<80;x++)if(p[(y*240+x)*4+3]>96)area++
   if(area<1050)throw Error('subject: 主角在握把左侧的可见面积太小，请放大角色并缩短伸出的前肢')
  }
  if(n<30)throw Error('subject: '+ms+'ms 主体消失或过小')
  if(art.detail){
   c.width=240;g.scale(.2,.2)
   try{art.detail(g,t,{a:t*5,s:t*825,left:[535,525],right:[618,525],bob:0})}catch(e){throw Error('detail: '+String(e).slice(0,120))}
   const d=g.getImageData(0,0,240,144).data
   let overlap=0
   for(let j=3;j<d.length;j+=4)if(p[j]>96&&d[j]>128)overlap++
   if(overlap>Math.max(5,n*.012))throw Error('detail: '+ms+'ms 前景遮挡主体 '+Math.round(100*overlap/n)+'%，移出动作区')
  }
  if(!first)first=p
  peak=Math.max(peak,n);moved=Math.max(moved,d)
 }
 document.body.dataset.bounds=[x0*5,y0*5,x1*5,y1*5].join(',')
 if(peak<40)throw Error('subject: 多个时间点没有可见主体')
 if(peak>34000)throw Error('subject: 主体层完全遮住环境，请保持透明背景')
 if(moved<15)throw Error('subject: 仅背景在动，主体图层在 13 个采样点未见动作')
}
function assemble(q,probe=false){
 const {parts:p,kind}=q
 for(const [key,s] of Object.entries(p)){
  if(!s||s.length>60000||/\bFunction\s*[(.=\[]/.test(s)||/<\/?script|<iframe|<object|<embed|<meta|<base\b|<link\b|@import|javascript:|\bon\w+\s*=|\b(?:fetch|import|eval|WebSocket|XMLHttpRequest|Worker|location|localStorage|indexedDB|postMessage|open|setInterval|setTimeout|requestAnimationFrame)\s*[(.=\[]/i.test(s))throw Error(key+': 模块含外部操作或独立脚本')
 }
 if(kind==='calc'){
  if(!/<form\b/i.test(p.subject)||!/<output\b/i.test(p.subject))throw Error('subject: 缺少表单或结果')
  const logic='function solve(input){\n'+p.logic+'\n}'
  try{new (require('node:vm').Script)(logic)}catch{throw Error('logic: 函数体语法错误')}
  const js=logic+';('+bindForm.toString()+')(solve)'
  return isolated(p.subject+'<script>'+js+'</script>',q.title)
 }
 if(kind==='page'){
  if(!/^<svg\b/i.test(p.sky)||!/<\/svg>$/i.test(p.sky)||!/\bviewBox\s*=/.test(p.sky))throw Error('sky: 需要带 viewBox 的 SVG')
  if(p.subject.split('<!--ART-->').length!==2||!/<main\b/i.test(p.subject))throw Error('subject: 缺少 main 或唯一插图标记')
  return isolated(p.subject.replace('<!--ART-->',()=>'<div id="folio-art">'+p.sky+'</div>')+'<style>#folio-art svg{display:block;width:100%;height:auto;max-height:75vh}</style>',q.title)
 }
 let code='"use strict";const art={};\n'
 if(q.kit)code+=q.kit+'\n'
 for(const [key,s] of Object.entries(p)){
  if(!['sky','subject','detail'].includes(key))throw Error('key')
  if(kind==='ride'&&key!=='detail'){
   let v
   try{v=JSON.parse(s)}catch{throw Error(key+': 请提交有效 JSON')}
   const need=b=>{if(!b)throw Error(key+': 插画参数格式不符，请按要求提供色值、坐标和 SVG 路径数组')}
   const color=c=>typeof c==='string'&&/^#[0-9a-f]{6}$/i.test(c)
   const paths=a=>Array.isArray(a)&&a.length>=1&&a.length<48&&a.every(r=>Array.isArray(r)&&color(r[0])&&typeof r[1]==='string'&&/^M[MLQCAHVTSZ0-9 .,+\-]+$/i.test(r[1])&&Number.isFinite(r[2])&&r[2]>=0&&r[2]<=15)
   if(key==='subject')need(v&&paths(v.head)&&paths(v.body)&&Array.isArray(v.eye)&&v.eye.length===2&&v.eye.every(Number.isFinite)&&color(v.foot)&&color(v.scarf))
   else need(v&&paths(v.art)&&['sky','cloud','hill','water','road','sun'].every(k=>color(v[k])))
   code+='art.'+key+'='+JSON.stringify(v).replaceAll('<','\\u003c')+';\n'
   continue
  }
  if(!/\b(?:ctx|g|c)\s*[\.\[]/.test(s)&&!(q.kit&&/\b(?:P|E|L|R|G|rod)\s*\(/.test(s)))throw Error(key+': 未在约定画布绘制')
  code+='art.'+key+'='+compileLayer(key,s,q.kit,q.rod&&key==='subject',timing(q).period/1000)+';\n'
 }
 if(probe&&kind==='ride'&&p.detail)code+="try{("+checkRideDetail.toString()+")(art)}catch(e){document.body.dataset.audit='detail: '+String(e.message)};\n"
 if(probe&&kind==='scene')code+="try{("+checkLayers.toString()+")(art,"+JSON.stringify(timing(q))+","+!!q.rod+")}catch(e){document.body.dataset.audit=String(e.message)};\n"
 if(q.measure)return isolated('<body><script>'+code+'</script>',q.title)
 const player=probe?play.toString().replace('onresize=size;', 'window.sampleAt=ms=>{going=false;t=ms/1000;draw()};onresize=size;'):play.toString()
 code+='('+player+')(art,'+(kind==='ride')+')'
 return isolated('<style>*{box-sizing:border-box}body{margin:0;display:grid;place-items:center;height:100dvh;background:#132b38;overflow:hidden}canvas{display:block}nav{position:fixed;right:14px;bottom:14px;display:flex;gap:6px;padding:5px;background:#0e253ac9;border-radius:32px}button{font:bold 15px system-ui;color:#173146;background:#fff5da;border:none;height:40px;min-width:44px;border-radius:30px;cursor:pointer}button:hover{background:#ffc55c}</style><canvas></canvas><nav><button id="play" aria-label="暂停">Ⅱ</button><button id="rate" aria-label="播放速度">1×</button></nav><script>'+code+'</script>',q.title)
}

function timing(q){
 const {period=6000,beats=[0,2100,4100]}=q
 if(!Number.isInteger(period)||period<1000||period>60000||!Array.isArray(beats)||beats.length>6||!beats.every(x=>Number.isInteger(x)&&x>=0&&x<period))throw Error('subject: 关键帧时间无效')
 return {period,beats}
}
async function sheet(browser,frames,animation){
 const page=await browser.newPage({offline:true})
 const pin=String(require('node:crypto').randomInt(100000,1000000))
 const image=await page.evaluate(async({frames,animation,pin})=>{
  const c=document.createElement('canvas'),g=c.getContext('2d')
  c.width=animation?1305:1670;c.height=animation?750:940
  g.fillStyle='#101928';g.fillRect(0,0,c.width,c.height)
  if(animation)g.scale(.75,.75)
  g.fillStyle='white';g.font='bold 38px monospace';g.fillText('ID '+pin,18,44)
  for(const [i,f] of frames.entries()){
   const img=new Image();img.src=f.src;await img.decode()
   let x=0,y=60,w=1280,h=720
   if(animation){
    if(i<9){w=480;h=270;x=i%3*482;y+=Math.floor(i/3)*310}
    else if(i===9){x=1448;w=290;h=628}
    else{x=1448;y=740;w=290;h=149}
   }else if(i===1){x=1280;w=390;h=844}
   g.font='bold 22px monospace';g.fillText(f.label,x+6,y+23)
   g.drawImage(img,x,y+28,w,h)
  }
  return c.toDataURL('image/jpeg',.91)
 },{frames,animation,pin})
 return {image,pin,labels:frames.map(f=>f.label).join(' ')}
}
async function inspect(q,html){
 const {chromium}=require(process.env.FOLIO_PLAYWRIGHT)
 const browser=await chromium.launch({executablePath:q.chrome,chromiumSandbox:true,headless:true,args:['--disable-background-networking','--disable-extensions','--disable-sync','--disable-webrtc','--host-resolver-rules=MAP * ~NOTFOUND']})
 try{
  const frames=[],animation=['scene','ride'].includes(q.kind)
  const sizes=q.measure?[[1200,720]]:animation?[[1280,720],[390,844],[1560,800]]:[[1280,720],[390,844]]
  const passes=await Promise.allSettled(sizes.map(async([width,height])=>{
   const page=await browser.newPage({viewport:{width,height},offline:true,acceptDownloads:false})
   page.setDefaultTimeout(4500)
   const errors=[]
   page.on('pageerror',e=>errors.push(e.message))
   page.on('console',m=>{if(m.type()==='error')errors.push(m.text())})
   await page.route('**/*',r=>r.abort())
   await page.route('https://folio.invalid/',r=>r.fulfill({status:200,contentType:'text/html; charset=utf-8',body:html}))
   await page.goto('https://folio.invalid/',{waitUntil:'load'})
   const frame=page.frames()[1]
   if(!frame)throw Error('未加载隔离预览')
   const check=(test,msg)=>{if(!test)throw Error(msg)}
   let stats=''
   await frame.waitForFunction(()=>document.readyState==='complete'&&innerWidth>0&&innerHeight>0)
   await frame.waitForFunction(([w,h])=>innerWidth===w&&innerHeight===h,[width,height])
   await frame.evaluate(()=>new Promise(r=>requestAnimationFrame(()=>requestAnimationFrame(()=>r(true)))))
   if(q.measure){
    const {bounds,audit}=await frame.evaluate(()=>({...document.body.dataset}))
    if(audit)throw Error(audit)
    check(bounds,'subject: 无法测量动作范围')
    return bounds
   }
   if(q.kind==='calc'){
    const spec=JSON.parse(q.parts.spec)
    const feedback=await frame.evaluate(({fields,tests})=>{
     const form=document.querySelector('form'),out=document.querySelector('output')
     const fieldsList=Array.from(form.querySelectorAll('input'))
     const btn=form.querySelector('button[type="submit"]')
     if(!btn?.offsetWidth||fieldsList.length!==fields.length||fields.some(f=>!fieldsList.some(x=>x.name===f.id&&x.type==='number'&&x.offsetWidth>0)))return 'subject: 输入控件或按钮不符合约定'
     for(const test of tests){
      fields.forEach((f,i)=>fieldsList.find(x=>x.name===f.id).value=test.values[i])
      out.value='';btn.click()
      if(!form.checkValidity())return 'subject: 合法样例被输入框拦截'
      if(!out.value||!Number.isFinite(+out.value)||Math.abs(+out.value-test.expected)>1e-7*Math.max(1,Math.abs(test.expected)))return 'logic: 样例 '+JSON.stringify(test.values)+' 的结果不符，请按需求检查计算方法'
      if(!out.offsetWidth||document.documentElement.scrollWidth>innerWidth+2)return 'subject: 结果不可见或溢出'
     }
     return ''
    },spec)
    check(!feedback,feedback)
    stats=spec.tests.length+' 组填表、提交和结果核对通过'
   }else if(q.kind==='page'){
    const a=await frame.evaluate(()=>{
     const box=document.querySelector('#folio-art svg')?.getBoundingClientRect()
     return [document.documentElement.scrollWidth<=innerWidth+2,box?.width>48&&box?.height>48,document.querySelector('main')?.innerText.trim().length>8]
    })
    check(a[0],'subject: 页面横向溢出，请检查窄屏适配')
    check(a[1],'sky: 插图尺寸无效');check(a[2],'subject: 内容为空')
    stats='布局、正文与插图通过'
   }else{
    await frame.waitForFunction(()=>document.querySelector('canvas')?.dataset.time!=null||document.body?.dataset.error)
    const err=await frame.evaluate(()=>document.body?.dataset.audit||document.body?.dataset.error||'')
    if(err)throw Error(err)
    if(q.kind==='scene'&&q.box){
     const bounds=await frame.evaluate(()=>document.body.dataset.bounds||'')
     const xy=bounds.split(',').map(Number)
     check(xy.length===4&&xy.every((v,i)=>Number.isFinite(v)&&(i<2?v>=q.box[i]-10:v<=q.box[i]+10)), 'subject: 实测运动边界 ['+bounds+'] 超出保护区，请收拢动作')
     q.bounds=bounds
    }
    check(!errors.length,errors[0])
    stats=await frame.evaluate(async()=>{
     const c=document.querySelector('canvas'),ctx=c.getContext('2d'),b=c.getBoundingClientRect()
     if(!c.width||Math.abs(b.width-innerWidth)>2||Math.abs(b.height-innerHeight)>2||b.left< -2||b.right>innerWidth+2||b.height<120||b.bottom>innerHeight+2)throw Error('画布尺寸错误 '+[innerWidth,innerHeight,b.x,b.y,b.width,b.height].join('/'))
     const wait=ms=>new Promise(r=>setTimeout(r,ms))
     const snap=()=>ctx.getImageData(0,0,c.width,c.height).data
     const time=()=>Number(c.dataset.time)
     const first=snap(),start=time(),samples=[]
     const frames=await new Promise(resolve=>{
      const st=performance.now();let n=0
      function step(now){n++;if(samples.length<3&&now-st>[107,227,366][samples.length])samples.push(snap());if(now-st>450)resolve(n*1000/(now-st));else requestAnimationFrame(step)}
      requestAnimationFrame(step)
     })
     samples.push(snap());let moved=0,used=0,colors=new Set()
     for(let n=0;n<first.length;n+=16){
      if(first[n+3])used++
      colors.add((first[n]<<16)|(first[n+1]<<8)|first[n+2])
      for(const second of samples){if(Math.abs(first[n]-second[n])>10||Math.abs(first[n+1]-second[n+1])>10||Math.abs(first[n+2]-second[n+2])>10){moved++;break}}
     }
     if(colors.size<12||used<first.length*.061)throw Error('sky: 背景未铺满或画面空白')
     if(moved<first.length*.00004||time()<=start)throw Error('subject: 未发现可见运动')
     const toggle=document.querySelector('#play'),rate=document.querySelector('#rate')
     toggle.click();const at=time(),stopped=snap();await wait(120)
     const snapOnce=snap();if(time()!==at||!stopped.every((v,j)=>v===snapOnce[j]))throw Error('暂停不稳定')
     const speeds=new Set()
     for(let i=0;i<4;i++){rate.click();speeds.add(+c.dataset.rate)}
     toggle.click();await wait(160)
     if(time()<=at||speeds.size!==4||![.5,1,1.5,2].every(s=>speeds.has(s)))throw Error('播放或变速错误')
     return '运动、暂停、继续、四档变速通过 · 采样 '+Math.round(frames)+' fps'
    })
   }
   check(!errors.length,errors[0])
   if(q.capture&&animation){
    const {period,beats}=timing(q),times=new Set(beats)
    // Add samples in the largest gaps including the wraparound.
    times.add(0)
    while(times.size<9){
     const xs=[...times,period].sort((a,b)=>a-b)
     let gap=0,mid
     for(let i=1;i<xs.length;i++)if(xs[i]-xs[i-1]>gap){gap=xs[i]-xs[i-1];mid=Math.floor((xs[i]+xs[i-1])/2)}
     times.add(mid)
    }
    const ordered=[...times].sort((a,b)=>a-b)
    for(const [i,ms] of (width===1280?ordered:[beats.at(-1)||ordered[5]]).entries()){
     const j=width===390?9:width===1560?10:i
     const src=await frame.evaluate(({ms,w})=>{
      window.sampleAt(ms)
      const c=document.querySelector('canvas'),out=document.createElement('canvas')
      if(c.dataset.live!=='false'||Math.abs(Number(c.dataset.time)*1000-ms)>.1)throw Error('采样时间未同步')
      out.width=w;out.height=Math.round(w*c.height/c.width)
      out.getContext('2d').drawImage(c,0,0,w,out.height)
      return out.toDataURL()
     },{ms,w:width===1280?480:290})
     // Read all viewports synchronously from the just-rendered frame.
     // A compositor screenshot can still contain the previous animation tick.
     frames[j]={label:(j+1)+' / '+ms+'ms',src}
    }
   }else if(q.capture&&q.kind==='page'){
    frames[width===1280?0:1]={label:width===1280?'1 / Desktop':'2 / Mobile',src:'data:image/png;base64,'+(await page.screenshot()).toString('base64')}
   }
   check(!errors.length,errors[0])
   if(q.shots)await page.screenshot({path:path.join(q.shots,width+'.png')})
   return width+'×'+height+' '+stats
  }))
 for(const result of passes)if(result.status==='rejected')throw result.reason
 if(q.capture&&!q.measure&&frames.length)q.proof=await sheet(browser,frames,animation)
 return passes.map(x=>x.value)
 }finally{await browser.close()}
}
async function main(q){
 if(q.measure)return {bounds:(await inspect(q,assemble(q,true)))[0]}
 const html=assemble(q)
 q.capture=q.kind!=='calc'
 const checks=await inspect(q,q.capture?assemble(q,true):html)
 return {html,bounds:q.bounds,checks:checks.join('\n'),...q.proof}
}
if(require.main===module||process.argv[1]!=='--module-test'){
 const timeout=setTimeout(()=>process.exit(3),35000)
 main(JSON.parse(fs.readFileSync(0,'utf8'))).then(r=>process.stdout.write(JSON.stringify(r))).catch(e=>{
  const msg=String(e.message).replace(/^frame\.evaluate: Error: /,'').replace(/[\r\n].*/s,'').slice(0,200)
  process.stdout.write(JSON.stringify({error:msg}))
 }).finally(()=>clearTimeout(timeout))
}else module.exports={assemble,inspect,main}
