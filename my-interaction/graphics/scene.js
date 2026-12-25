function makeCanvas(w,h){const a=document.createElement("canvas");a.width=w;a.height=h;return a}
const images={}
for(const [name,a] of Object.entries(atlas)){const img=new Image();img.src=a.url;images[name]=img}
const TAU=Math.PI*2,S=Math.sin,C=Math.cos
let seed=75
const rnd=()=>((seed=seed*16807%2147483647)/2147483647)
const dust=Array.from({length:470},()=>[rnd(),rnd(),rnd(),rnd()])
function dot(c,x,y,r,color){c.fillStyle=color;c.beginPath();c.arc(x,y,r,0,TAU);c.fill()}
function glow(c,x,y,r,color,power=1){
 c.save();c.globalAlpha*=power
 const g=c.createRadialGradient(x,y,0,x,y,r);g.addColorStop(0,color);g.addColorStop(1,color+'00')
 c.fillStyle=g;c.fillRect(x-r,y-r,r*2,r*2);c.restore()
}
function sprite(c,name,x,y,k,rot=0){
 const a=atlas[name],img=images[name];if(!img.naturalWidth)return
 c.save();c.translate(x,y);c.rotate(rot);c.scale(k/a.scale,k/a.scale);c.drawImage(img,-a.x,-a.y);c.restore()
}
function star(c,x,y,r,n=5,color='#ffdb54',spin=0){
 c.save();c.translate(x,y);c.rotate(spin)
 c.beginPath()
 for(let i=0;i<n*2;i++){
  const d=i%2?r*(n===4?.24:.55):r;c.lineTo(d*S(i*Math.PI/n),-d*C(i*Math.PI/n))
 }
 c.closePath()
 if(n===5){
  c.lineJoin='round';c.lineWidth=r*.135;c.strokeStyle='#e78a23';c.save();c.translate(0,r*.1);c.fillStyle='#d77a26';c.fill();c.stroke();c.restore()
  c.strokeStyle='#fff7bd';c.lineWidth=.065*r;c.stroke()
  let g=c.createLinearGradient(0,-r,0,r);g.addColorStop(0,'#ffffc4');g.addColorStop(.58,color);g.addColorStop(1,'#ff9e1a');c.fillStyle=g
 }else c.fillStyle=color
 c.fill();c.restore()
}
let curtain
function aurora(dest,width,t){
 if(!curtain)curtain=makeCanvas(370,620)
 const c=curtain.getContext('2d'),w=370
 c.clearRect(0,0,370,620)
 c.save();c.globalCompositeOperation='lighter'
 for(let j=0;j<2;j++){
 const col=j?'#1fdf99':'#a239ee'
 for(let i=0;i<370;i++){
  const v=i/370,x=v*w,a=TAU*v+t*.24+j*.7
  const y=226+105*S(a*1.25)+54*C(2*a+t*.23)+26*S(4*a-.35*t)+j*28
  const height=162+54*C(2*a)
  const g=c.createLinearGradient(0,y-height,0,y+67)
  g.addColorStop(0,col+'00');g.addColorStop(.58,col+'41');g.addColorStop(.72,col+'80');g.addColorStop(1,col+'00')
  c.globalAlpha=Math.min(1,.67+.32*S(3*a)+.06*C(i*.93+t));c.fillStyle=g
  c.fillRect(i,y-height,1,height+68)
 }}
 c.restore();dest.save();dest.globalCompositeOperation="lighter";dest.drawImage(curtain,0,0,width,620);dest.restore()
}
function island(c,x,y,k,t,phase,town){
 const lift=13*S(t*.57+phase)
 c.save();c.translate(x+k*1.8*S(t*.22),y+lift);c.scale(k,k)
 sprite(c,town?'town':'tree',0,0,1)
 const a=-3.05
 glow(c,a,-37,7,'#ffa433',.82);star(c,a,-37,2.9)
 lights(c,t+phase)
 c.restore()
}
function sky(c,w,t,score){
 const bg=c.createLinearGradient(0,0,0,800)
 bg.addColorStop(0,'#050e25');bg.addColorStop(.58,'#101337');bg.addColorStop(1,'#302055')
 c.fillStyle=bg;c.fillRect(0,0,w,800)
 glow(c,w*.37,700,470,'#753985',.41);glow(c,w*.79,320,410,'#21538f',.36)
 for(const [x,y,r,a] of dust){
  c.globalAlpha=.32+.52*a+.11*S(t*2+50*r)
  if(r>.945)star(c,x*w+6*S(t*.12),y*800,3+a*5,4,a>.45?'#ffe2ae':'#acdaff')
  else dot(c,x*w+6*S(t*.12),y*800,r*1.8,'#dceaff')
 }
 c.globalAlpha=1;aurora(c,w,t)
 gems(c,w,t)
 island(c,w*.082,294,2.15,t,2,true)
 island(c,w*.69,485,3.2,t,5,true)
 ribbon(c,w*.22,163,1.06,t);ribbon(c,w*.84,182,1.27,t);ribbon(c,w*.20,547,.97,t+3)
 island(c,w*.841,285,5.96,t,3.5,true)
 island(c,w*.203,589,Math.min(9.3,w*.0048),t,0,false)
 santa(c,w*.50,431,t)
 teddy(c,w*.385,372,4,t)
 teddy(c,w*.605,519,4.4,t+3)
 for(let i=0;i<2;i++){
   const x=w*(i?.665:.307)+36*S(t*.44+i)
   const y=(i?658:288)+24*C(t*.58+i)
   glow(c,x,y,95,'#ffa970',.25)
   sprite(c,'ghost'+i,x,y,4.3,.2*S(t+i))
 }
 trinket(c,'parcel',.087*w,470,5.9,t+.4,-.32)
 trinket(c,'gift',.79*w,683,6.4,t+1.3,.16)
 trinket(c,'sock',.75*w,413,4.7,t+2,.37)
 trinket(c,'cane',.911*w,538,4.4,t+3,.36)
 trinket(c,'cane',.32*w,569,3.8,t+1,-.26)
 sleigh(c,w,t)
 meteor(c,w,t)
 for(const [x,y,r,a] of dust.slice(0,175)){
  c.globalAlpha=.15+.61*a
  dot(c,x*w+12*S(t*.35+r*31),(y*815+t*(9+28*r))%815-8,1+r*r*3.3,'#e7f6ff')
 }
 c.globalAlpha=1
 c.save();c.translate(w/2,61)
 const value=String(score),width=162+Math.max(0,value.length-2)*28
 c.fillStyle='#080e2cce';c.strokeStyle='#ffffff49';c.lineWidth=2;c.beginPath();c.roundRect(-width/2,-38,width,76,38);c.fill();c.stroke()
 star(c,-width/2+42,-2,24)
 c.fillStyle='#fff4ce';c.font='bold 43px sans-serif';c.textAlign='center';c.textBaseline='middle';c.fillText(value,25,2);c.restore()
}
function ice(c,w,t,game,player){
 const g=c.createLinearGradient(0,0,w,800);g.addColorStop(0,'#152959');g.addColorStop(.45,'#102447');g.addColorStop(1,'#221744')
 c.fillStyle=g;c.fillRect(0,0,w,800)
 for(const [x,y,r,a] of dust){
  c.globalAlpha=.07+.25*a
  if(r>.945){
   c.save();c.translate(x*w,y*800);c.rotate(5*a);c.strokeStyle='#92d5ff';c.lineWidth=2.4
   for(let i=0;i<6;i++){c.rotate(TAU/6);c.beginPath();c.moveTo(0,0);c.lineTo(0,17);c.moveTo(-5,12);c.lineTo(0,8);c.lineTo(5,12);c.stroke()}
   c.restore()
  }else dot(c,x*w,y*800,1.2+2*r,'#ddecff')
 }
 c.globalAlpha=1
 for(const [i,p] of game.slots.entries()){
  if(!p.alive)continue
  const x=p.x*w,y=p.y*800,q=.5+.5*S(i+t*2)
  glow(c,x,y,112,'#ffbb3b',.21+.09*q)
  c.strokeStyle='#ffd96a61';c.lineWidth=2;c.beginPath();c.arc(x,y,73,0,TAU);c.stroke()
  star(c,x,y,53+3*q,5,'#ffce36',.075*S(i+2*t))
  for(const u of [0,2.4,4.3])star(c,x+57*C(i+u),y+57*S(i+u),3+6*q,4,'#fff4b9')
 }
 if(player){
  const x=player.x*w,y=player.y*800
  glow(c,x,y,78,'#4bf6ff',.69);const gait=player.running?S(t*20):0;for(const i of [-1,1])dot(c,x+11*i,y+20+6*gait*i,8,'#594072');sprite(c,'runner',x,y-9-Math.abs(gait)*4,3.5,.09*gait)
 }
}
function santa(c,x,y,t){
 c.save();c.translate(x,y+15*S(t*1.4));c.rotate(.105+.046*S(t))
 // waving arm turns about the shoulder
 sprite(c,'arm0',-55,-4,7.65,-1.03+.49*S(t*3.3))
 sprite(c,'santa',0,0,7.8)
 c.save();c.translate(132,-3);c.rotate(.22+.048*S(t))
 c.strokeStyle='#8156cb';c.lineWidth=11;c.beginPath();c.moveTo(0,132);c.lineTo(0,-81);c.stroke()
 for(const a of [129,92,13,-61,-79])dot(c,0,a,9,'#ffb841')
 glow(c,0,-102,97,'#ffae15',.69+.15*S(3*t))
 dot(c,0,-102,22,'#ffe878');dot(c,-6,-108,11,'#fffadc')
 c.strokeStyle='#ffdf6b';c.lineWidth=5;c.beginPath();c.ellipse(0,-102,38,13,-.63,0,TAU);c.stroke()
 star(c,0,-154,20,5,'#ffcf27',t*.33)
 c.restore();sprite(c,'arm1',58,0,7.45,1.92);c.restore()
}
function teddy(c,x,y,k,t){
 c.save();c.translate(x,y+10*C(1.2*t));c.rotate(.14*S(t));c.scale(k,k)
 for(const d of [-1,1]){
  sprite(c,'paw',d*6,-1,1,d*(1.16+.46*S(3*t+d)))
  sprite(c,'paw',d*4,9,1,d*2.85+.31*S(t*3))
 }
 sprite(c,'bear',0,0,1);c.restore()
}
function trinket(c,name,x,y,k,t,lean){
 sprite(c,name+(Math.floor(t*4)%20),x,y+13*C(t),k,lean+.15*S(t*1.3))
}
function lights(c,t){
 for(let j=0;j<4;j++){
  const r=6.3+j*2.1
  for(let i=0;i<=10;i++){
   const u=i/5-1
   const x=-3+u*r,y=-30+j*6+2.1*(1-u*u)+u*(j%2?1:-1)
   const color=['#ffdc65','#fb5772','#67ffff','#ff98f5','#ffe888'][(i+j*3+Math.floor(t*.67))%5]
   const a=.6+.35*S(3*t+i*2+j)
   glow(c,x,y,2.6,color,a);dot(c,x,y,.48,color);dot(c,x,y,.24,'#fffde6')
  }
 }
}
function ribbon(c,x,y,s,t){
 c.save();c.translate(x,y);c.scale(s,s)
 function point(u){return [180*Math.cos(5*u+1.6),u*228+8*S(u*7+t*.4)]}
 const grad=c.createLinearGradient(0,0,0,234)
 grad.addColorStop(0,'#ff557700');grad.addColorStop(.43,'#ff7c9a');grad.addColorStop(.7,'#6affdf');grad.addColorStop(1,'#77ffe000')
 c.beginPath()
 for(let i=0;i<=80;i++)c.lineTo(...point(i/80))
 c.strokeStyle=grad
 for(let [d,a] of [[30,.07],[19,.09],[10,.24],[3,.84]]){
  c.globalAlpha=a;c.lineWidth=d;c.stroke()
 }
 for(let i=0;i<23;i++){
  const u=(i/23+t*.094)%1,[px,py]=point(u)
  c.globalAlpha=S(Math.PI*u)
  glow(c,px,py,14,'#ffc449');star(c,px,py,3+i%5,4,'#fff6cd')
 }
 c.restore()
}
function sleigh(c,w,t){
 const u=(t/21+.22)%1,x=u*(w+260)-130,y=148+42*S(u*TAU*1.6)
 if(x>w*.4&&x<w*.6)c.globalAlpha=.84
 for(let i=0;i<55;i++){
  c.globalAlpha=(1-i/55)*.9
  const a=u-i*.0016
  star(c,x-58-(u-a)*(w+260),159+42*S(a*TAU*1.6)+S(i*34+t*2)*12,2+i%6,4,'#fff1b2')
 }
 c.globalAlpha=1;sprite(c,'sleigh',x,y,5.3,.13*C(u*TAU*1.6))
}
function gems(c,w,t){
 for(const [x,y,k] of [[.052,622,4.4],[.123,357,2.5],[.403,646,3.4],[.733,96,2.9],[.94,687,4.8]]){
  const yp=y+13*C(t*.65+x*70)
  glow(c,x*w,yp,k*17,'#b657ff',.38)
  trinket(c,'gem',x*w,yp,k,t*.68+x*34,0)
  star(c,x*w+k*2,yp+13*C(t*.68+x*34)-3*k,5+4*S(t*3+x*25),4,'white')
 }
 for(const [x,y,k] of [[.913,104,5.5],[.363,530,3.4],[.135,159,3.2],[.61,110,2.1],[.95,430,2.6]]){
  c.save();c.translate(w*x,y+11*S(x*67+t*.34));c.rotate(-.3)
  glow(c,0,0,15*k,'#8255de',.44)
  c.lineWidth=k;c.strokeStyle='#ffcc8e'
  for(let a=1;a>=0;a--){
   c.beginPath();c.ellipse(0,0,k*14,k*3,0,Math.PI*a,Math.PI*(a+1));c.stroke()
   if(a)sprite(c,'planet'+(Math.floor(t*1.7+x*97)%20),0,0,k)
  }
  star(c,k*5,-k*5,k*1.9,4,'#fffbe3');c.restore()
 }
}
function meteor(c,w,t){
 const u=(t+4)%11
 if(u>1.65)return
 const x=w*(.89-.42*u),y=20+160*u
 c.save();c.globalAlpha=S(u/1.65*Math.PI)
 const g=c.createLinearGradient(x,y,x+231,y-48)
 g.addColorStop(0,'#fffbe1');g.addColorStop(1,'#9ffcff00')
 c.fillStyle=g;c.beginPath();c.moveTo(x,y-3);c.lineTo(x+231,y-48);c.lineTo(x,y+3);c.fill();star(c,x,y,14,4,'#fffdd2');c.restore()
}
function feedback(c,w,t,events,wall){
 for(const e of events){
  const u=t-e.at
  if(u<0||u>1.1||(!e.hit&&wall))continue
  const x=e.x*w,y=wall?740-530*(1-(1-u)**3):e.y*800
  c.save();c.globalAlpha=Math.min(1,1.6*(1.1-u))
  if(!wall){
   c.strokeStyle=e.hit?'#ffeb96':'#77edff';c.lineWidth=6*(1-u/1.1)
   c.beginPath();c.arc(x,y,23+102*u,0,TAU);c.stroke()
  }
  if(e.hit){
   glow(c,x,y,126,'#ffac20',.46)
   if(wall||u<.32)star(c,x,y,wall?34:65+65*u)
   for(let j=0;j<24;j++){
    const a=j*2.4,r=(1-Math.exp(-4*u))*(55+j%7*19)
    star(c,x+r*C(a),y+r*S(a)+68*u*u,(1.1-u)*(5+j%8),4,['#fffbae','#84faff','#ff9ad3'][j%3])
   }
   c.textAlign='center';c.font='bold 66px sans-serif';c.lineWidth=9;c.strokeStyle='#592c69';c.fillStyle='#fff0a6'
   const labelY=wall?y-54:Math.max(62,y-50-u*145)
   c.strokeText('+1',x,labelY);c.fillText('+1',x,labelY)
  }
  c.restore()
 }
}
