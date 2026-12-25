const {createCanvas,Image}=require('@napi-rs/canvas')
const vm=require('node:vm'),assert=require('node:assert'),fs=require('node:fs')
// Enforce the browser drawImage source contract even on forgiving test backends.
const proto=Object.getPrototypeOf(createCanvas(1,1).getContext('2d'))
const drawImage=proto.drawImage
proto.drawImage=function(source,...args){
 assert(source instanceof Image || typeof source.getContext==='function','Expected image or canvas')
 return drawImage.call(this,source,...args)
}
let time=0,channels=[],lastState
class Bus{
 constructor(){channels.push(this)}
 postMessage(msg){
  if(msg.type==='state')lastState=msg
  for(const c of channels)if(c!==this)c.onmessage?.({data:structuredClone(msg)})
 }
}
function view(role,search=''){
 let nodes={},kb={},frame,env
 for(const id of ['#wall','#floor']){
  if(role!=='demo'&&id!=='#'+role)continue
  let cv=createCanvas(100,100)
  Object.assign(cv,{setPointerCapture(){},style:{},getBoundingClientRect:()=>({left:0,top:0,width:1024,height:id==='#wall'?400:490})})
  nodes[id]=cv
 }
 env={Image,BroadcastChannel:Bus,console,URLSearchParams,innerWidth:1024,innerHeight:550,devicePixelRatio:1,
 performance:{now:()=>time},location:{search,protocol:'file:'},document:{
 createElement:()=>createCanvas(1,1),body:{className:role,dataset:{}},
 querySelector:n=>nodes[n]||(['#floor','#wall'].includes(n)?null:(nodes[n]={}))},
 addEventListener:(k,f)=>kb[k]=f,requestAnimationFrame:f=>frame=f,setInterval(){}}
 env.window=env
 vm.createContext(env)
 for(const path of ['graphics/art.js','graphics/scene.js','Logic/game.js','Logic/play.js'])vm.runInContext(fs.readFileSync(path,'utf8'),env)
 return {nodes,kb,env,draw:t=>{time=t;frame(t)}}
}
const demo=view('demo'),owner=view('floor'),mirror=view('floor','?mirror=1'),wall=view('wall'),admin=new Bus()
setTimeout(()=>{
 const click={clientX:1024*.12,clientY:490*.27}
 demo.draw(10);demo.nodes['#floor'].onpointerdown(click)
 demo.draw(300)
 assert.equal(lastState.score,0)
 mirror.nodes['#floor'].onpointerdown(click)
 assert.equal(lastState.score,1)
 owner.nodes['#floor'].onpointerdown(click);assert.equal(lastState.score,1)
 owner.draw(1200);assert(lastState.slots.every(s=>s.alive))
 wall.draw(1200)
 admin.postMessage({type:'pause',paused:true})
 owner.env.testStar();assert.equal(lastState.score,1)
 admin.postMessage({type:'reset'});assert.equal(lastState.score,0)
 owner.env.testStar();assert.equal(lastState.score,1)
 demo.kb.keydown({code:'KeyD'});demo.draw(1290)
 for(const id of ['wall','floor'])fs.writeFileSync('/tmp/test'+id+'.png',demo.nodes['#'+id].toBuffer('image/png'))
 console.log('Passed demo, floor, wall, mirror, Test pickup, pause, reset, new spawns and +1 checks')
},900)
