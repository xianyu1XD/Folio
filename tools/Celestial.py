# Procedural textures for real-time scene layers. Run with Python + numpy + Pillow.
from PIL import Image,ImageDraw,ImageFilter
import numpy as np
def setup(w,h,seed):
 global W,H,x,y,rng
 W,H=w,h
 rng=np.random.default_rng(seed)
 x,y=np.meshgrid(np.linspace(0,1,w,dtype='f'),np.linspace(0,1,h,dtype='f'))
def sat(t): return np.clip(t,0,1)
def step(a,b,x):
 q=sat((x-a)/(b-a));return q*q*(3-2*q)
def mix(a,b,z):return a+(np.asarray(b,'f')-a)*sat(z)[...,None]
def noise(u,v,k=6,p=.56):
 return sum(np.asarray(Image.fromarray(rng.normal(0,1,(v<<i,u<<i)).astype('f')).resize((W,H),Image.Resampling.BICUBIC))*p**i for i in range(k))
def save(name,a,alpha=None):
 if alpha is not None:a=np.dstack((a,255*sat(alpha)))
 Image.fromarray(np.clip(a,0,255).astype('uint8')).save(name+'.png',compress_level=3)
def haze(x0,y0,w,h):return np.exp(-(((x-x0)/w)**2+((y-y0)/h)**2))
for i,name in enumerate(['Luna','Sol','Astra']):
 setup(1920,680,574+i)
 f=noise(6,3,7,.64)
 n=noise(12,29,6,.62)
 if not i:
  a=mix(np.array([4,11,33],'f'),[36,82,144],step(-.1,.63,y))
  a+=haze(.67,.48,.28,.37)[...,None]*[16,84,90]+haze(.26,.35,.21,.34)[...,None]*[23,14,55]
  a+=haze(.69,.54,.25,.12)[...,None]*[77,55,82]
  a+=(f*4+n*1.8)[...,None]*[.6,1,1.1]
 elif i==1:
  a=mix(np.array([27,26,62],'f'),[226,94,77],step(-.16,.54,y))
  a=mix(a,[255,174,99],step(.25,.61,y))
  a+=haze(.69,.46,.29,.39)[...,None]*[95,56,22]
  z=noise(6,36,6,.62)
  cloud=step(-.4,1,f*.62+z*.84)*step(.54,.26,y)
  a=mix(a,[255,149,98],cloud*.44)
  a+=step(.45,1.12,z+f*.6)[...,None]*[15,13,12]+(f*3+n*2)[...,None]
  sea=mix(np.array([253,159,96],'f'),[32,27,62],step(.53,.88,y))
  sea+=noise(11,167,4,.62)[...,None]*[12,10,9]
  sea+=haze(.69,.61,.09,.16)[...,None]*[67,61,43]
  a=mix(a,sea,step(.567,.57,y))
 else:
  a=mix(np.array([8,6,28],'f'),[42,22,78],step(0,.9,y))
  z=noise(9,6,7,.69)
  g=y-.77+1.04*x+.09*f+.04*z
  mist=np.exp(-g*g*9)*np.maximum(0,.87+z*.26+f*.19)
  a+=mist[...,None]*[74,44,109]+haze(.82,.44,.33,.49)[...,None]*[62,18,77]
  a+=(np.exp(-g*g*74)*np.maximum(0,.6+z*.29))[...,None]*[116,60,85]
  a+=haze(.36,.26,.25,.29)[...,None]*[8,17,48]+(n*1.6+z*4)[...,None]
 if i!=1:
  stars=Image.new('L',(W,H));d=ImageDraw.Draw(stars)
  for _ in range(2300*(1+i)):
   u,v=rng.integers(W),rng.integers(H)
   t=rng.random()**5;b=int(14+182*t);r=.25+1.04*t
   d.ellipse((u-r,v-r,u+r,v+r),fill=b)
  a+=(np.asarray(stars,dtype='f')+np.asarray(stars.filter(ImageFilter.GaussianBlur(2)),dtype='f')*2)[...,None]*[.9,.96,1.]
 a=mix(a,[11,13,30],.62*step(.54,.01,x))
 save(name+'Sky',a+rng.normal(0,1.6,(H,W,1)))
 if i<2:
  a=np.zeros_like(a);alpha=x*0
  for k in range(5):
   t=x[0];v=abs(t-.68)
   base=(.57+.08*k if not i else .57+.023*k)
   h=base-v*(.55 if not i else .30)
   h+=sum(np.interp(t,np.linspace(0,1,12*2**j),rng.uniform(-1,1,12*2**j))*.58**j for j in range(8))*(.077 if not i else .044)
   if i:h+=.19*step(.26,.04,v)
   h+=.07*step(.83,1,t)*(-1)
   dep=np.maximum(0,y-h)
   idx=np.clip(np.arange(W)[None,:]+dep*H*np.sign(.68-x)*(.6+f*.08),0,W-1).astype(int)
   s=sat(np.gradient(h)[idx]*H*np.sign(.68-x)+.14)*np.exp(-dep*17)
   color=([29,73,120] if not i else [201,96,85])
   col=np.array(color)*(.71**k)+s[...,None]*np.array([82,127,140] if not i else [57,32,17])*(.57**k)
   col+=haze(.68,.54,.24,.15)[...,None]*np.array([68,96,112] if not i else [63,42,28])*(.62**k)
   col+=(n*.8+f*1.5)[...,None]
   mask=step(-.001,.001,y-h)
   if i:mask*=step(.569+k*.016,.566+k*.016,y)
   a=mix(a,col,mask);alpha=np.maximum(alpha,mask)
  save(name+'Land',a,alpha)
 setup(640,640,87+i)
 u=x*2-1;v=y*2-1;r=np.hypot(u,v);z=np.sqrt(sat(1-r*r))
 if not i:
  g=noise(6,6,7,.67)
  a=mix(np.array([155,192,227],'f'),[247,255,244],sat(z*.67-.43*u-.46*v+.2))
  a-=step(.14,1.21,g)[...,None]*[41,31,17]
  a+=noise(58,58,4)[...,None]*4
  for j in range(53):
   cx,cy=rng.uniform(-.88,.88,2);rr=rng.uniform(.015,.102)
   dist=np.hypot(u-cx,v-cy)/rr
   a+=(np.exp(-((dist-1)/.17)**2)*10-step(.92,.5,dist)*12)[...,None]
  a=mix(a,[250,255,255],step(.944,1,r))
 elif i==1:
  a=mix(np.array([255,255,230],'f'),[255,202,118],step(-.74,1,v))
  a+=noise(18,18,5)[...,None]*1.2
 else:
  band=v*.951+u*.309+.09*z+noise(7,14)*.007
  bands=np.interp(band,np.linspace(-1.1,1.1,210),rng.normal(0,1,210))
  a=mix(np.array([107,81,191],'f'),[233,149,198],sat(.39+.31*np.sin(12*band)+.16*np.sin(26*band)+.1*bands))
  a+=bands[...,None]*6
  light=sat(-u*.76-v*.61+z*.29)
  a=mix(np.array([27,14,61],'f'),a,.09+.94*light)
  a+=((1-z)**2)[...,None]*[85,61,141]+(light**5)[...,None]*[68,68,30]
  a=mix(a,[255,203,244],step(.959,1,r)*(.28+light))
 save(name+'Orb',a,step(1,.995,r))
setup(1600,320,68)
r=np.hypot(x*2-1,y*2-1)
detail=np.interp(r,np.linspace(0,1,385),rng.random(385))
a=mix(np.array([139,109,255],'f'),[255,208,196],step(.44,.89,r))
a+=detail[...,None]*36
alpha=(.38+.50*detail)*step(.49,.67,r)*step(.942,.866,r)*(1-.94*step(.024,.003,abs(r-.84)))
alpha+=.84*np.exp(-((r-.969)/.004)**2)+.7*np.exp(-((r-.525)/.006)**2)
save('AstraRings',a,alpha)
setup(1024,270,5)
save('Mist',np.ones((H,W,3))*[255,223,169],haze(.5,.54,.24,.19)*step(-1,1,noise(8,11)+noise(4,4)*.8)*.68)
