const fs=require('fs'),{createCanvas}=require('@napi-rs/canvas')
let seed=543,rand=()=>((seed=seed*16807%2147483647)/2147483647)
let data=new Map(),library={},models={}
const snow='effbff',ice='b2dcff',red='de193a',wine='89142d',wood='78454a',bark='532e3c',gold='ffbd39',pine='0f5956',green='14866c',mint='48e8c6',pink='f45491',purple='9168e6',ink='251938'
function put(x,y,z,col){data.set([x,y,z].join(','),[x,y,z,col])}
function box(x,y,z,a,b,c,m){for(let i=0;i<a;i++)for(let j=0;j<b;j++)for(let k=0;k<c;k++)put(x+i,y+j,z+k,m)}
function oval(x,y,z,a,b,c,m){
 for(let i=-a;i<=a;i++)for(let j=-b;j<=b;j++)for(let k=-c;k<=c;k++)
 if((i/(a+.5))**2+(j/(b+.5))**2+(k/(c+.5))**2<=1)put(x+i,y+j,z+k,m)
}
function bake(name,scale=6,angle=.29,tilt=.22,rot=0){
 const {sin,cos}=Math,cs=cos(angle),sn=sin(angle),ct=cos(tilt),st=sin(tilt)
 const project=(x,y,z)=>{
  const u=x*cos(rot)+z*sin(rot),v=z*cos(rot)-x*sin(rot)
  return [(u*cs+y*sn)*scale,((u*sn-y*cs)*st-v*ct)*scale,(u*sn-y*cs)*ct+v*st]
 }
 let cells=[...data.values()]
 models[name]=cells
 const dirs=[[1,0,0],[-1,0,0],[0,-1,0],[0,1,0],[0,0,1],[0,0,-1]]
 let faces=[],l=1e5,r=-1e5,t=l,b=r
 for(const [x,y,z,m] of cells){
  let variance=.96+rand()*.08
  for(let n=0;n<6;n++){
   const [i,j,k]=dirs[n],d=project(i,j,k)
   if(d[2]<=.0001||data.has([x+i,y+j,z+k].join(',')))continue
   const pts=[[-.5,-.5],[.5,-.5],[.5,.5],[-.5,.5]].map(([u,v])=>project(x+(i?i*.5:u),y+(j?j*.5:i?u:v),z+(k?k*.5:v)))
   const shade=(.77+.29*(k*cos(rot)-i*sin(rot))-.22*(i*cos(rot)+k*sin(rot))-.12*j)*variance
   let hex=parseInt(m,16),color='rgb('+[16,8,0].map((bit,h)=>Math.min(255,Math.round(((hex>>bit)&255)*shade+(h===2?16:3)))).join(',')+')'
   for(const [u,v] of pts){l=Math.min(l,u);r=Math.max(r,u);b=Math.max(b,v);t=Math.min(t,v)}
   faces.push([pts,color,project(x+i/2,y+j/2,z+k/2)[2]])
  }
 }
 const img=createCanvas(Math.ceil(r-l)+4,Math.ceil(b-t)+4),c=img.getContext('2d')
 c.translate(2-l,2-t);c.lineWidth=.85;c.lineJoin='round'
 for(const [pts,col] of faces.sort((a,b)=>a[2]-b[2])){
  c.beginPath();for(const [x,y] of pts)c.lineTo(x,y);c.closePath();c.fillStyle=c.strokeStyle=col;c.fill();c.stroke()
 }
 library[name]={url:img.toDataURL('image/png'),w:img.width,h:img.height,x:2-l,y:2-t,scale}
 data.clear()
}
function tree(x,y,z,r){
 box(x-2,y-2,z,5,5,9,wood)
 for(let k=0;k<5;k++){
  let size=r-k*2,base=z+6+k*6
  for(let i=-size;i<=size;i++)for(let j=-size;j<=size;j++){
   let d=Math.hypot(i,j)*(1+.09*Math.sin(Math.atan2(j,i)*8))
   if(d>size+.25)continue
   let h=Math.floor((size-d)*.92)+2
   for(let v=0;v<h;v++)put(x+i,y+j,base+v,v===h-1&&(d>size-2.2||k===4)?snow:v<2?pine:green)
   if(d>size-1&&rand()<.088)oval(x+i,y+j,base+1,1,1,1,[red,gold,pink,mint][Math.floor(rand()*4)])
  }
 }
}
function gift(x,y,z,s,m){
 box(x,y,z,s,s,s,m);box(x-1,y-1,z+s-1,s+2,s+2,2,m)
 let a=Math.floor(s/2)
 box(x+a,y-1,z,1,s+2,s+1,gold);box(x-1,y+a,z,s+2,1,s+1,gold)
 for(let i of [-1,1])oval(x+a+i,y+a,z+s+1,1,0,1,gold)
}
function cottage(x,y,z,m){
 box(x-5,y-4,z,11,9,8,m)
 for(let i=-6;i<=6;i++){
  let h=6-Math.abs(i)
  box(x+i,y-4,z+8,1,9,h,wood);box(x+i,y-5,z+8+h,1,11,2,snow)
 }
 for(let i of [-3,3])box(x+i-1,y-5,z+3,3,1,3,gold)
 box(x-1,y-5,z,3,1,5,bark);put(x,y-6,z+3,gold)
 box(x+3,y,z+11,2,2,5,wine)
}
function island(village){
 for(let x=-25;x<=25;x++)for(let y=-18;y<=18;y++){
   let d=Math.hypot(x/25,y/18)+.028*Math.sin(x*.8+y*.3)+.025*Math.sin(y*.72)
   if(d>1)continue
   let h=Math.floor(5+16*(1-d)+1.6*Math.cos(x*.7)+rand()*2)
   let crust=2+Math.round(Math.sin(x*.8+y*.4)+rand()*.8)
   for(let i=0;i<h;i++)put(x,y,-i,i===0?snow:i<crust?ice:i<crust+3?'aa6e5a':i<crust+6?'775061':i<13?'483c60':'322843')
 }
 tree(-2,4,1,13)
 if(!village){
  for(let [x,y,h,m] of [[-18,-4,10,red],[15,0,9,pink],[18,-5,7,purple],[-10,-9,7,gold]]){
    box(x-1,y-1,1,3,3,h,'ffe8cd')
    oval(x,y,h,4,4,2,m);oval(x,y,h+2,2,2,1,m)
    for(let i=-3;i<=3;i+=3)put(x+i,y-3,h+1,snow)
  }
  gift(-14,-11,1,5,green);gift(3,-12,1,5,red);gift(10,-9,1,4,mint);gift(-5,-14,1,3,pink)
 }else{cottage(-14,-4,1,wood);cottage(11,-5,1,wine);cottage(0,-11,1,'b45c3b')}
 bake(village?'town':'tree',12)
}
island(false);island(true)
function save(){
 fs.writeFileSync('graphics/art.js','const atlas='+JSON.stringify(library))
 fs.writeFileSync('source/voxels.json',JSON.stringify(models))
}
// 4. Santa and waving mitten
function hat(z){
 oval(0,0,z,9,8,2,snow)
 for(let i=0;i<9;i++){
  const r=8-Math.floor(i*.7)
  oval(-Math.floor(i*i/10),0,z+1+i,r,r-1,1,red)
 }
 oval(-10,0,z+7,3,3,3,snow)
}
function santa(){
 for(let x of [-4,4]){
  box(x-2,-3,-19,5,6,10,red)
  box(x-3,-4,-20,7,8,3,snow)
  box(x-3,-5,-24,7,9,4,ink)
  box(x-3,-6,-24,7,9,2,'432737')
 }
 oval(0,0,-5,9,6,12,red)
 box(-1,-6,-13,3,1,16,snow)
 oval(0,0,-14,10,7,2,snow)
 oval(0,0,-9,10,7,2,ink);box(-2,-8,-11,5,2,5,gold);box(-1,-9,-10,3,1,3,ink)
 oval(0,0,9,8,7,8,'ffc390')
 oval(0,-5,4,8,4,5,snow);oval(0,-5,1,5,4,5,snow)
 for(const x of [-1,1]){
  oval(7*x,-2,9,2,4,5,snow)
  box(3*x,-7,9,2,1,3,ink);put(3*x,-8,11,snow)
  box(x*3-1,-7,13,4,1,1,snow)
  oval(x*5,-6,8,1,1,1,'ff957d')
 }
 oval(0,-9,5,2,1,1,wine)
 for(const x of [-1,1])oval(3*x,-9,7,3,1,1,'fff9e3')
 oval(0,-9,9,1,1,1,'fc9266')
 hat(15);bake('santa',11,-.13,.085)
 for(let j=0;j<2;j++){
  oval(0,0,3,3,3,5,red);oval(0,0,7,3,3,1,fur());oval(0,0,10,2,2,2,wine);oval(2,0,10,1,2,1,red)
  bake('arm'+j,11,.16,.08)
 }
}
function fur(){return 'fff4e9'}
santa()
// 5. Teddy
const honey='ba6738',cream='ffcc87'
oval(0,0,-4,7,5,8,honey);oval(0,-4,-5,5,2,5,cream)
oval(0,0,7,9,7,8,honey)
for(let i of [-1,1]){
 oval(i*8,0,13,3,3,3,honey);oval(i*8,-2,13,2,1,2,cream)
 box(4*i-1,-7,7,2,1,2,ink)
}
oval(0,-7,5,4,2,3,cream);oval(0,-10,6,1,0,1,ink);put(0,-10,4,ink)
oval(0,0,0,8,6,2,red);box(3,-6,-6,3,2,7,red)
box(3,-6,-5,3,2,1,snow)
bake('bear',8,-.14,.115)
oval(0,0,4,3,3,5,honey);oval(0,-2,7,2,1,2,cream);bake('paw',8,.1,.1)
// 6. Little ghosts
for(let k=0;k<2;k++){
 oval(0,0,2,7,6,8,fur());box(-6,-4,-6,13,9,8,fur())
 for(let x=-5;x<7;x+=5)oval(x,0,-6,2,4,2,fur())
 for(let i of [-1,1]){
  box(3*i,-6,2,1,2,3,ink);oval(i*7,0,-3,1,2,3,fur())
  if(k){box(i*4,0,8,2,2,6,wood);box(i*6,0,11,2,2,5,wood)}
 }
 oval(0,0,-1,7,6,1,k?red:green);box(3,-6,-6,2,1,6,k?red:green)
 if(!k)hat(8)
 bake('ghost'+k,9,.15,.1)
}
// 7. Spinning stocking, present and cane
function spin(name,draw){
 for(let j=0;j<20;j++){draw();bake(name+j,6,.16+j*Math.PI/10,.23)}
}
spin('gift',()=>gift(-4,-4,-5,9,green))
spin('parcel',()=>gift(-4,-4,-5,9,red))
spin('sock',()=>{box(-3,-2,-6,7,5,13,red);box(-4,-3,5,9,7,3,snow);box(-6,-2,-7,9,5,5,red);oval(-6,0,-5,2,2,2,snow)})
spin('cane',()=>{for(let i=0;i<22;i++)box(-4,-1,i-11,3,3,1,i%6<3?snow:red)
 for(let j=0;j<15;j++)oval(1-Math.round(4*C1(j)),0,10+Math.round(4*Math.sin(Math.PI*j/14)),1,1,1,j%6<3?red:snow)})
function C1(i){return Math.cos(Math.PI*i/14)}
// 10. Sleigh and runners
for(let i of [-5,5]){
 box(-13,i,-7,26,1,1,gold);box(13,i,-6,2,1,1,gold);box(15,i,-5,1,1,3,gold)
 for(let x of [-9,7])box(x,i,-6,1,1,4,gold)
 for(let x=-13;x<14;x++){
  let h=4+Math.floor(6*((x-2)/16)**4)
  box(x,i,-3,1,1,h,red);box(x,i,h-3,1,1,1,gold)
 }
}
box(-13,-5,-3,27,11,2,wine)
gift(-12,-3,0,7,green);gift(-3,-3,-1,6,pink);gift(3,-2,0,5,red)
bake('sleigh',9,.31,.26)
// 11. Gem and planet turntables
spin('gem',()=>{for(let z=-9;z<=9;z++){
 const r=Math.floor(6*(1-Math.abs(z)/10))
 for(let i=-r;i<=r;i++)for(let j=-r;j<=r;j++)if(Math.abs(i)+Math.abs(j)<=r)
 put(i,j,z,z<0?(i>0?'7e4be5':'a376ff'):(i>0?'ffc4ff':'cb8cff'))
}})
spin('planet',()=>{for(let z=-8;z<=8;z++){
 const r=Math.sqrt(72-z*z)
 for(let i=-8;i<=8;i++)for(let j=-8;j<=8;j++)if(i*i+j*j<r*r)
 put(i,j,z,['7462b9','9f87ed','ec96c4','f8c1bf','fcdae3'][Math.max(0,Math.floor((z+8+i*.15)/4))]||'ffdcef')
}})
// Laptop runner, viewed from the front
oval(0,0,-3,5,4,5,snow);oval(0,0,4,5,4,4,fur())
oval(0,0,0,5,5,1,green);box(2,-5,-4,2,1,4,mint)
for(let i of [-1,1]){box(2*i,-4,4,1,1,2,ink);oval(i*5,0,-2,1,2,1,red)}
box(0,-5,3,1,2,1,'ff8e32')
oval(0,0,8,5,4,1,red);oval(0,0,10,4,3,2,red);oval(0,0,13,1,1,1,fur())
bake('runner',8,.14,.14)
save()
