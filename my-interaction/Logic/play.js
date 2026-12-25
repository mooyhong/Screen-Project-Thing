(() => {
 const role=document.body.className,demo=role==='demo',params=new URLSearchParams(location.search)
 const floor=document.querySelector('#floor'),wall=document.querySelector('#wall')
 const bus=demo?null:new BroadcastChannel('aurora-venue-2')
 const owner=floor&&!params.has('mirror')
 const game=new StarGame(),events=[],keys=new Set(),now=()=>performance.now()
 const send=data=>bus?.postMessage(data)
 const sync=()=>send({type:'state',slots:game.slots,score:game.score,paused:game.paused})
 let raw=0,connected=false,player=demo?{x:.5,y:.74}:null,frames=0,stamp=now(),last=stamp,identifier,ctx
 function chime(){
  if(!demo||!ctx||document.body.dataset.silent==='true')return
  const t=ctx.currentTime
  for(const [i,f] of [740,1108].entries()){
   const o=ctx.createOscillator(),a=ctx.createGain()
   o.frequency.value=f;a.gain.value=.035;a.gain.exponentialRampToValueAtTime(.0001,t+.35)
   o.connect(a).connect(ctx.destination);o.start(t+.06*i);o.stop(t+.4)
  }
 }
 function enable(){if(demo&&window.AudioContext){ctx??=new AudioContext();ctx.resume()}}
 function show(e){
   events.push({...e,at:now()/1000})
   if(events.length>96)events.shift()
   if(e.hit)chime()
 }
 function step(x,y){
   if(!owner){send({type:'step',x,y});return}
   const e=game.step(x,y,now())
   if(!e)return
   show(e);send({type:'effect',e})
   if(e.hit)sync()
 }
 function reset(){
   game.reset();events.length=0;player=demo?{x:.5,y:.74}:null;raw=0;keys.clear()
   if(owner)sync()
 }
 window.floorStep=(i,j)=>{
  if(Number.isInteger(i)&&Number.isInteger(j)&&i>=0&&i<92&&j>=0&&j<88){
   raw++;step((i+.5)/92,(j+.5)/88)
  }
 }
 window.testStar=()=>{
   const s=game.slots.find(s=>s.alive)
   if(s)window.floorStep(Math.floor(s.x*92),Math.floor(s.y*88))
 }
 if(bus){
  bus.onmessage=({data:d})=>{
   if(d.type==='pause'){game.paused=d.paused;if(owner)sync()}
   if(d.type==='reset')reset()
   if(d.type==='step'&&owner)step(d.x,d.y)
   if(d.type==='ready'&&owner)sync()
   if(d.type==='effect'&&!owner)show(d.e)
   if(d.type==='state'&&!owner)Object.assign(game,{score:d.score,slots:d.slots,paused:d.paused})
   if(d.type==='identify'){
    const id=document.querySelector('output')
    id.textContent=(params.get('display')||'Preview')+' · '+role;id.hidden=false
    clearTimeout(identifier);identifier=setTimeout(()=>id.hidden=true,8000)
   }
  }
  if(owner&&location.protocol==='http:'){
   const feed=new EventSource('/steps')
   feed.onopen=()=>connected=true
   feed.onerror=()=>connected=false
   feed.onmessage=e=>window.floorStep(...JSON.parse(e.data))
  }
  send({type:'ready'})
  setInterval(()=>{
   let t=now(),canvas=wall||floor
   send({type:'stats',role,w:canvas.width,h:canvas.height,preview:params.has('preview'),fps:Math.round(frames*1000/(t-stamp))})
   stamp=t;frames=0
   if(owner){sync();send({type:'input',presses:raw,connected})}
  },1000)
 }
 if(floor){
   const touch=e=>{
    const rect=floor.getBoundingClientRect()
    const x=(e.clientX-rect.left)/rect.width,y=(e.clientY-rect.top)/rect.height
    step(x,y)
    if(demo)player={x,y}
   }
   floor.onpointerdown=e=>{enable();floor.setPointerCapture(e.pointerId);touch(e)}
   floor.onpointermove=e=>{if(e.buttons&1)touch(e)}
 }
 const full=()=>document.fullscreenElement?document.exitFullscreen():document.documentElement.requestFullscreen()
 if(demo){
  document.querySelector('#reset').onclick=reset
  document.querySelector('#full').onclick=full
 }
 addEventListener('keydown',e=>{
  enable()
  if(e.code==='F3'){e.preventDefault();send({type:'setup'})}
  if(e.repeat)return
  if(e.code==='KeyF'&&!params.has('display'))full()
  if(demo&&e.code==='KeyR')reset()
  keys.add(e.code)
 })
 addEventListener('keyup',e=>keys.delete(e.code));addEventListener('blur',()=>keys.clear())
 function layout(){
  for(const canvas of [wall,floor].filter(Boolean)){
   const [w,h]=canvas===wall?[8192,2160]:[2944,1408]
   if(demo){
     const r=canvas.getBoundingClientRect(),d=Math.min(2,devicePixelRatio)
     canvas.width=Math.round(r.width*d);canvas.height=Math.round(r.height*d)
   }else{
     const k=Math.min(1,innerWidth*devicePixelRatio/w,innerHeight*devicePixelRatio/h)
     canvas.width=Math.round(k*w);canvas.height=Math.round(k*h)
     canvas.style.width=canvas.width/devicePixelRatio+'px';canvas.style.height=canvas.height/devicePixelRatio+'px'
   }
  }
 }
 layout();addEventListener('resize',layout)
 const pressed=(a,b)=>Number(keys.has(a)||keys.has(b))
 function render(t){
  const dt=Math.min(.06,(t-last)/1000);last=t;frames++
  if(demo&&!game.paused){
   let dx=pressed('KeyD','ArrowRight')-pressed('KeyA','ArrowLeft')
   let dy=pressed('KeyS','ArrowDown')-pressed('KeyW','ArrowUp')
   if(player)player.running=!!(dx||dy)
   if(dx||dy){
    player??={x:.5,y:.5}
    const speed=dt*4.6/Math.hypot(dx,dy)
    player.x=Math.max(.02,Math.min(.98,player.x+dx*speed/11.5))
    player.y=Math.max(.04,Math.min(.96,player.y+dy*speed/5.5))
    step(player.x,player.y)
   }
  }
  if(owner&&game.tick(t))sync()
  while(events.length&&events[0].at<t/1000-1.2)events.shift()
  for(const canvas of [floor,wall].filter(Boolean)){
   const c=canvas.getContext('2d'),k=canvas.height/800,w=canvas.width/k
   if(!k)continue
   c.setTransform(k,0,0,k,0,0)
   if(canvas===wall)sky(c,w,t/1000,game.score)
   else ice(c,w,t/1000,game,player)
   feedback(c,w,t/1000,events,canvas===wall)
  }
  requestAnimationFrame(render)
 }
 requestAnimationFrame(render)
})()
