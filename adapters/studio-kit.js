// Shared vector components. The host supplies validated values, never executable model text.
function studio(ctx,t,tools){
 const {P,E,L,R,G,grad,ease,ripple,rod}=tools
 const C='#23334b',ivory='#fff6df',tau=Math.PI*2,s=Math.sin,c=Math.cos,h=t*tau/6
 const mix=(a,b,n)=>'#'+[1,3,5].map(k=>Math.round(parseInt(a.slice(k,k+2),16)*(1-n)+parseInt(b.slice(k,k+2),16)*n).toString(16).padStart(2,'0')).join('')
 const random=i=>{const a=s(i*41.477+8.29)*93453.187;return a-Math.floor(a)}
 function lake(p){
  const {zenith,glow,mountain,water,light,shore,sunX,sunY,wind,detail}=p
  const x=sunX,y=sunY+2*s(h),shade=mix(water,C,.3)
  R(0,0,1200,333,grad(0,330,zenith,mix(zenith,glow,.6),glow,light))
  const halo=ctx.createRadialGradient(x,y,28,x,y,364)
  halo.addColorStop(0,light+'f0');halo.addColorStop(.42,glow+'68');halo.addColorStop(1,glow+'00')
  R(0,0,1200,330,halo)
  for(let i=0;i<9;i++){
   const a=70+random(i+53)*1100+wind*s(h+i),b=36+random(i+27)*164,k=.36+random(i+88)*.66
   G(a,b,0,()=>{
    P('M-146 10Q-138 0-87 0Q-75-18-47-13Q-24-51 20-28Q36-27 47-10Q72-17 91 1Q135 2 143 12Z',light+'62')
    P('M-120 20Q-65 14 50 18L24 21Z',light+'85')
   },k)
  }
  E(x,y,87,87,light+'38');E(x,y,70,70,light+'50')
  E(x,y,58,58,grad(y-58,y+58,'#fffef1',light))
  for(let j=0;j<3;j++){
   let path='M-80 336'
   for(let i=-1;i<23;i++){
    const u=i*64,high=324-(38-j*11)*(1+random(i+21*j)*1.5)*(1-.7*Math.exp(-Math.pow((u-x)/170,2)))
    path+=' L'+u+' '+high+' l18 '+(random(i+j)*13-5)
   }
   P(path+'V335Z',mix(mountain,glow,.65-j*.24))
  }
  for(let i=0;i<120;i++){
   const u=1200*random(377+i),k=(.2+random(512+i)*.76)*Math.min(1,Math.abs(u-x)/320)
   G(u,330,0,()=>P('M-12 0L-6-13L-10-11L-4-23L-7-21L0-40L6-20L3-23L11-9L7-12L14 0Z',mountain),k)
  }
  if(detail==='beacon')G(1083,330,0,()=>{
   P('M-18 0L-10-85L10-85L18 0Z',ivory,C,2);R(-11,-64,22,14,'#ed6c46')
   R(-9,-96,18,12,light);P('M-16-95L0-108L16-95Z',C);L(-14,-85,14,-85,C,4)
   E(1,-34,3,5,C)
  })
  if(detail==='birds')for(let j=0;j<4;j++)G(577+41*j+25*s(h),112-19*j+7*c(h+2*j),0,()=>{
   const f=-6+6*s(h*4+j);P('M-13 '+f+' Q-6 -5 0 2Q5 -5 13 '+f,null,mountain,2.8)
  })
  R(0,330,1200,390,grad(330,720,mix(glow,light,.3),mix(glow,water,.46),water,shade))
  L(0,331,1200,331,light,2)
  for(let i=0;i<120;i++){
   const v=(i+.25)/120,py=336+353*v*v,px=x+(random(i+11)-.5)*(86+230*v)+s(h*3+i)*11
   E(px,py,random(i+13)*(30+v*34)+6,1+v*2,light+(i%3?'96':'dc'))
  }
  for(let i=0;i<164;i++){
   const u=8+random(i+20)*1184+wind*s(h+i),v=341+random(i+215)*362
   E(u,v,4+random(i+54)*36,.63+random(i)*1.5,i%3?light+'65':shade+'36')
  }
  if(detail==='sail')G(1052+18*s(h),375+2*s(h*2),.03*c(h*2),()=>{
   P('M-36 0H35L23 12H-25Z',mountain);P('M0-69L-29-5H0ZM6-55V-5H29Z',ivory)
   E(0,16,39,2,mountain+'77')
  })
  if(shore==='reeds')for(let i=0;i<24;i++){
   const u=1086+random(79+i)*126,v=620+random(i+38)*110
   G(u,v,.44*s(i)+.08*s(h+i),()=>{
    P('M0 6Q-19-36 0-97Q15-31 0 6',i%3?shade:mountain)
    if(i%6===0){L(1,0,2,-104,shade,3);E(2,-114,5,20,C)}
   },.4+random(i+19))
  }
 }
 function pier(wood){
  const dark=mix(wood,C,.55),warm=mix(wood,ivory,.55)
  for(const x of [70,443]){
   E(x,607,84,12,'#14264244')
   R(x-19,517,38,93,grad(520,609,dark,wood,dark))
   P('M'+(x-20)+' 521v85q20 9 40 0v-85',null,C,5)
   L(x-7,545,x-7,591,warm,3)
   for(let i=0;i<4;i++)L(x-23,567+i*5,x+23,564+i*5,i%2?warm:dark,5)
   ripple(x,610,(t/2+x*.1)%1,102)
   for(let i=0;i<4;i++)E(x+9*s(i+h),618+i*8,22-i*3,2,dark+'7a')
  }
  P('M-800 489L465 489L514 523V550H-800Z',dark,C,5)
  P('M-800 482H465L514 522H-800Z',grad(482,522,warm,wood),C,5)
  for(let i=-9;i<6;i++){
   const x=80*i;L(x,484,x+10+i*6,522,dark,3)
   E(x+22+i*6,514,4,2,C);E(x+34+i*6,497,19,1,warm)
   E(x+23,534,3,3,C);L(x+34,542,x+69,542,wood,2)
  }
  L(-800,525,509,525,warm,3)
 }
 function character(p){
  const {species:k,coat,accent,hat,scarf,wood,fish,action}=p
  const bird=k==='pelican'||k==='duck',rabbit=k==='rabbit',cat=k==='cat',fox=k==='fox',duck=k==='duck'
  const fishing=action==='fish',wave=action==='wave',boat=action==='sail'
  const up=fishing?ease(t%6,3.37,4.16)-ease(t%6,5.1,5.75):0
  const bob=Math.sin(h*2)*3* p.energy/100-6*up,turn=.042*c(h*2)-.14*up
  const shadow=mix(coat,'#716178',.32),rim=mix(coat,'#fff5c4',.6)
  const fur=grad(289,481,rim,coat,coat,shadow)
  const shadowInk=mix(C,coat,.23)
  if(!boat)pier(wood)
  const boatX=boat?300+145*s(h):0,boatY=boat?9*c(2*h):0
  G(boatX,boatY,0,()=>{
   if(boat){E(307,573,258,17,'#162c4d3d');ripple(320,574,(t/3)%1,225)}
   E(286,511,149,13,'#15294e46')
   // The back limb pivots independently. Paws land at the same world contacts as the prop.
   if(!bird&&k!=='bear')G(235,448,.13*s(h*2),()=>{
    if(rabbit)E(-23,-8,32,27,ivory,C,4)
    else{
     P('M10-16C-81 27-78-69-110-113C-142-151-175-121-162-82Q-143-28-123-4Q-58 72 16 26Z',coat,C,5)
     P('M-115-72Q-147-62-162-91Q-171-133-136-127Q-107-125-98-85Z',fox?ivory:shadow)
     P('M-145-116Q-132-122-120-104',null,rim,5)
    }
   })
   for(let j=0;j<2;j++){
    const x=250+j*88
    if(bird){
     L(x,420,x,497,C,23);L(x,420,x,497,accent,14)
     G(x,501,0,()=>P('M-11-13Q10-20 18-11L46 3Q55 10 41 12H-10Q-18 8-11-13Z',accent,C,4))
    }else{
     E(x,472,29,37,coat,C,5);E(x+7,497,36,18,coat,C,5)
     L(x+19,499,x+21,510,shadow,3);L(x+5,499,x+7,511,shadow,3)
    }
   }
   G(0,bob*.5,0,()=>{
    P(bird?'M158 369Q228 382 240 288Q241 247 325 262Q313 324 372 369C429 444 257 498 185 414Z':'M204 394C213 238 354 240 377 388Q398 474 306 477Q177 483 204 394Z',fur,C,5)
    if(!bird)E(304,401,60,66,mix(coat,ivory,.65))
    if(scarf!=='none'){
     P('M236 304Q155 '+(269+8*s(h))+' 113 301L138 315L114 337Q198 307 243 346Z',scarf,C,4)
     P('M215 290Q293 326 362 292L369 319Q308 355 214 320Z',scarf,C,5)
     P('M228 311Q292 337 349 316',null,'#fff3ca90',4)
    }
   })
   G(295,219+bob,turn,()=>{
    function eye(x,y){
     const blink=Math.min(1,Math.abs(s(h+.5))*9)
     G(x,y,0,()=>{
      ctx.scale(1,.1+.9*blink)
      E(0,0,14,19,C);E(2,7,9,7,'#587594');E(3,-7,5,5,'#ffffff');E(-5,4,2,2,'white')
     })
    }
    const face=grad(-88,90,rim,coat,coat,shadow)
    if(bird){
     E(-8,0,85,86,face,C,5)
     P('M-65-50Q-107-75-95-20Q-80-32-69-24',coat,C,4)
     E(20,2,27,33,ivory,C,3);eye(28,2)
     G(33,11,0,()=>{
      const n=duck?92:202
      P('M-8 4Q'+(n*.7)+' 9 '+n+' 30Q'+(n*.65)+' 122 21 74Q-14 52-8 4Z',grad(8,87,accent,'#f36a42'),C,5)
      P('M-8 4Q28-11 '+(n-8)+' 16Q'+(n+18)+' 28 '+(n-4)+' 38Q'+(n-6)+' 25 '+(n-15)+' 27L0 18Z',accent,C,5)
      E(12,8,7,3,C);P('M12 39Q33 65 66 67',null,'#fff2b0',4)
     })
    }else{
     for(const sign of [-1,1])G(72*sign,-53,sign*.23,()=>{
      if(cat||fox){P('M-38 9Q-21-94-3-90Q12-98 39 16Z',coat,C,5);P('M-20-15L-2-68L20-16Z','#f5998a')}
      else if(rabbit){E(0,-54,31,83,coat,C,5);E(0,-59,15,62,'#ffa68c')}
      else {E(0,0,38,k==='dog'?74:38,k==='dog'?shadow:coat,C,5);E(0,0,23,23,'#de9279')}
     })
     P('M-108 0Q-109-90-3-98Q99-100 110-9C138 69 80 96 6 95Q-127 95-108 0Z',face,C,5)
     E(-53,39,19,9,'#ff947569');E(90,34,15,9,'#ff94756f')
     if(!cat)E(29,46,56,29,mix(ivory,coat,.25))
     eye(-14,7);eye(69,4)
     P('M17 31Q30 23 42 30Q44 36 30 42Q18 38 17 31Z',cat||rabbit?'#ed8771':C,C,2.7)
     P('M7 48Q17 62 30 42Q42 60 53 46',null,C,4)
     if(cat||fox)for(const dx of [-1,1])for(let i=0;i<3;i++){
      const a=dx<0?-57:90
      L(a,38+i*10,a+dx*(dx<0?76:48),24+i*24,C,2.8)
     }
    }
    if(hat!=='none')G(-3,-72,-.05,()=>{
     const base=mix(hat,C,.24)
     P('M-85-7Q-77-64-46-67L46-68Q79-63 81-9L90 5H-94Z',grad(-62,6,mix(hat,ivory,.4),hat,base),C,5)
     P('M-80-23Q2-5 79-24L83-7Q1 14-86-9Z',accent,C,3)
     P('M-119 3Q-88-17 0-6Q83-18 115 3Q129 21 86 20Q0 13-97 23Q-135 21-119 3Z',hat,C,5)
     P('M-66-34Q-60-55-40-54',null,'#fff8d7b0',5)
     E(40,-43,5,5,base,C,2);E(56,-45,5,5,base,C,2)
    })
   })
   if(fishing){
    P('M345 349Q393 346 426 347L440 369Q392 400 339 392Z',shadow,C,4)
    rod(442,351,565,6,fish)
   }
   G(270,360+bob,0,()=>{
    const xx=fishing?172:wave?136+35*s(h*3):106,yy=(fishing?-9:wave?-75+16*c(h*3):56)-bob
    P('M-11-8Q13-27 54-5Q92 18 '+(xx-15)+' '+(yy-12)+'L'+xx+' '+(yy+12)+'Q82 89 9 48Q-26 29-11-8Z',grad(-20,48,coat,coat,shadow),C,5)
    if(bird)P('M2 12Q22 33 45 28M19 7Q34 24 58 19',null,shadowInk,3)
    E(xx,yy,25,22,coat,C,5)
    P('M'+(xx-3)+' '+(yy-20)+'q-5 6-1 12m13-11q-4 4-1 10',null,shadowInk,3)
   })
   if(boat){
    P('M28 440Q296 498 576 439Q539 555 451 563H166Q65 547 28 440Z',grad(446,565,wood,mix(wood,C,.65)),C,6)
    P('M32 451Q304 513 571 449',null,ivory,10)
    for(let j=0;j<6;j++)E(150+j*62,518,8,8,accent,C,2)
   }
  })
 }
 return {character,lake}
}