(() => {
 const tau=2*Math.PI
 const palette=['#ffc356','#66fcff','#ff7996','#ad94ff','#69ffc0','#ff93f3']
 const clock=()=>performance.timeOrigin+performance.now()
 const layers=[...document.querySelectorAll('canvas')].map(el=>({
   el,ctx:el.getContext('2d'),floor:el.parentElement.id==='floor'
 }))
 const particles=Array.from({length:190},()=>[Math.random(),Math.random(),Math.random()])
 const launches=[]
 let lastBig=-Infinity,lastStep=clock(),idleX=.5
 const demo=document.body.className==='demo'
 const query=new URLSearchParams(location.search)
 const preview=query.has('preview')
 const role=document.body.className
 const bus=window.showBus=demo?null:new BroadcastChannel('aurora-venue-2')
 let badgeTimer,frames=0,previous=performance.now()
 function layout(){
   const width=demo?Math.min(innerWidth,innerHeight/(2160/8192+1408/2944)):innerWidth
   for(const l of layers){
     const [w,h]=fitOutput(l.floor?'floor':'wall',width,innerHeight,devicePixelRatio)
     l.w=l.el.width=w;l.h=l.el.height=h
     const style=l.el.parentElement.style
     style.width=w/devicePixelRatio+'px';style.height=h/devicePixelRatio+'px'
   }
 }
 layout()
 addEventListener('resize',layout)
 addEventListener('keydown',e=>{
   if(e.code==='F3'){e.preventDefault();bus?.postMessage({type:'setup'})}
   if(e.code==='KeyF'&&!e.repeat&&!query.has('display')){
     if(document.fullscreenElement)document.exitFullscreen()
     else document.documentElement.requestFullscreen()
   }
 })
 function receive(p){
   if(!p||!['x','y','time','arrival','seed'].every(k=>Number.isFinite(p[k])))return
   if(p.x<0||p.x>1||p.y<0||p.y>1)return
   const color=palette[p.seed%palette.length]
   const height=.15+.19*((p.seed*37)%11)/11
   const rise=650+(p.seed%4)*60
   const stars=Array.from({length:84},(_,i)=>{
     const angle=tau*i/84, radius=(i%3===0?.53:1)*(.8+Math.random()*.23)
     return [Math.cos(angle)*radius,Math.sin(angle)*radius,.65+Math.random()*.6]
   })
   launches.push({...p,color,height,rise,stars,burst:p.arrival+rise})
   if(launches.length>96)launches.shift()
   lastStep=clock()
 }
 window.drawStep=receive
 if(bus){
   bus.onmessage=({data:p})=>{
     if(p.type==='pause')window.showPaused=p.paused
     if(p.type==='reset'){launches.length=0;lastBig=-Infinity;lastStep=clock();window.clearContacts?.()}
     if(p.type==='identify'){
       const badge=document.getElementById('number')||document.createElement('div')
       badge.id='number'
       badge.textContent=(query.get('display')||'Preview')+' · LED '+role
       document.body.append(badge)
       clearTimeout(badgeTimer);badgeTimer=setTimeout(()=>badge.remove(),8000)
     }
     if(!p.type)receive(p)
   }
   bus.postMessage({type:'ready'})
   setInterval(()=>{
     const t=performance.now(),fps=Math.round(frames*1000/(t-previous))
     bus.postMessage({type:'stats',role,preview,w:layers[0].w,h:layers[0].h,fps})
     frames=0;previous=t
   },1000)
 }
 function dot(c,x,y,r,color){
   c.fillStyle=color;c.beginPath();c.arc(x,y,r,0,tau);c.fill()
 }
 function halo(c,x,y,r,color){
   const g=c.createRadialGradient(x,y,0,x,y,r)
   g.addColorStop(0,color);g.addColorStop(1,color+'00')
   c.fillStyle=g;c.fillRect(x-r,y-r,r*2,r*2)
 }
 function flake(c,x,y,r){
   c.beginPath()
   for(let i=0;i<6;i++){
     const a=i*tau/6,dx=r*Math.cos(a),dy=r*Math.sin(a)
     c.moveTo(x,y);c.lineTo(x+dx,y+dy)
     for(const k of [-1,1]){
       c.moveTo(x+.56*dx,y+.56*dy)
       c.lineTo(x+.8*dx+k*.22*dy,y+.8*dy-k*.22*dx)
     }
   }
   c.stroke()
 }
 function ripple(c,x,y,h,t,color){
   if(t<0||t>=1)return
   c.globalAlpha=(1-t)*.65
   halo(c,x,y,h*.23,color)
   c.strokeStyle=color;c.lineWidth=h*.007*(1-t)+1
   c.beginPath();c.arc(x,y,h*(.03+.22*t),0,tau);c.stroke()
   flake(c,x,y,h*(.055+.065*t))
 }
 function comet(c,x,y,h,color,length){
   const grad=c.createLinearGradient(x,y,x,y+length)
   grad.addColorStop(0,color);grad.addColorStop(1,color+'00')
   c.fillStyle=grad;c.globalAlpha=.95
   c.beginPath();c.moveTo(x-h*.009,y);c.lineTo(x+h*.009,y);c.lineTo(x,y+length);c.fill()
   halo(c,x,y,h*.055,color);dot(c,x,y,h*.009,'#fff8d8')
   for(let i=1;i<17;i++){
     c.globalAlpha=1-i/17
     dot(c,x+Math.sin(i*32+y*.07)*h*.012,y+length*i/17,h*.003,color)
   }
 }
 function explode(c,p,x,y,h,t){
   if(p.big===undefined){
     p.big=p.burst-lastBig>160
     if(p.big)lastBig=p.burst
   }
   const size=h*(p.big?.19:.095)
   c.globalAlpha=Math.max(0,.52-2*t)
   halo(c,x,y,size,p.color)
   c.lineCap='round'
   for(let i=0;i<(p.big?84:36);i++){
     const [vx,vy,life]=p.stars[i]
     if(t>=life)continue
     const r=size*(1-Math.exp(-4*t)),r0=size*(1-Math.exp(-4*Math.max(0,t-.08)))
     const px=x+vx*r,py=y+vy*r+.16*h*t*t
     c.globalAlpha=Math.min(1,(life-t)*1.8)
     c.lineWidth=Math.max(1,h*.003);c.strokeStyle=i%4?p.color:'#ffdf91'
     c.beginPath();c.moveTo(x+vx*r0,y+vy*r0+.16*h*Math.max(0,t-.08)**2);c.lineTo(px,py);c.stroke()
     dot(c,px,py,h*.0035,i%3?p.color:'#fff4c9')
   }
 }
 function render(){
   frames++
   const now=clock()
   for(let i=launches.length-1;i>=0;i--)if(now>launches[i].burst+1300)launches.splice(i,1)
   for(const {ctx:c,w,h,floor} of layers){
     c.clearRect(0,0,w,h)
     c.globalCompositeOperation='lighter'
     particles.forEach(([x,y,z],i)=>{
       c.globalAlpha=.14+.18*z+.08*Math.sin(now*.0015+i)
       if(floor&&i%6===0){
         c.strokeStyle='#9beaff';c.lineWidth=Math.max(1,h*.002)
         flake(c,x*w,y*h,(.018+.034*z)*h)
       }else dot(c,x*w,(floor?y:(y+now*(.000017+z*.000043))%1)*h,(.001+.002*z)*h,'#c0efff')
     })
     if(floor&&now-lastStep>7000){
       if(now-lastStep>8500){lastStep=now-1500;idleX=.14+Math.random()*.72}
       else ripple(c,idleX*w,h*.49,h,(now-lastStep-7000)/1500,'#74ebff')
     }
     for(const p of launches){
       const x=p.x*w,age=Math.max(0,now-p.time)
       if(floor){
         ripple(c,x,p.y*h,h,age/940,p.color)
         if(now<p.arrival){
           const y=(p.arrival-now)*6/5500*h
           comet(c,x,y,h,p.color,Math.min(.29*h,Math.max(1,p.y*h-y)))
         }
       }else if(now>=p.arrival){
         if(now<p.burst){
           const u=(now-p.arrival)/p.rise
           comet(c,x,h*(1-(1-p.height)*(1.6*u-.6*u*u)),h,p.color,h*.23)
         }else explode(c,p,x,p.height*h,h,(now-p.burst)/1000)
       }
     }
     c.globalAlpha=1
   }
   requestAnimationFrame(render)
 }
 requestAnimationFrame(render)
})()
