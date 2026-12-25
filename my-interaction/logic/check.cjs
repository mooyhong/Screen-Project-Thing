const vm=require('node:vm'),fs=require('node:fs'),assert=require('node:assert/strict')
const src=n=>fs.readFileSync(n,'utf8')
const fit=vm.runInNewContext(src('fit.js')+';fitOutput')
for(const [role,w,h] of [['floor',2944,1408],['wall',8192,2160]]){
 for(const k of [1,2,.5]){
   assert.deepEqual([...fit(role,w*k,h*k)], [w*Math.min(k,1),h*Math.min(k,1)])
 }
 assert.deepEqual([...fit(role,w/2,h/2,2)],[w,h])
 const [x,y]=fit(role,1920,1080)
 assert(x<=1920&&y<=1080&&Math.abs(y-x*h/w)<1)
}
let now=0
const views=[],packets=[]
class Bus{
 constructor(){views.push(this)}
 postMessage(data){
   if(data.time!==undefined)packets.push(data)
   for(const v of views)if(this!==v)v.onmessage?.({data})
 }
}
function setup(role,w,h){
 const arcs=[]
 const gradient=()=>({addColorStop(){}})
 const ctx=new Proxy({arc:(...a)=>arcs.push(a),createRadialGradient:gradient,createLinearGradient:gradient},{get:(o,k)=>o[k]??(()=>{})})
 const canvas={parentElement:{id:role,style:{}},getContext:()=>ctx}
 const env={BroadcastChannel:Bus,innerWidth:w,innerHeight:h,devicePixelRatio:1,URLSearchParams,
   location:{protocol:'file:',search:''},document:{body:{className:role},querySelectorAll:()=>[canvas],querySelector:()=>canvas},
   addEventListener(){},requestAnimationFrame:f=>env.frame=f,setInterval(){},performance:{now:()=>now,timeOrigin:0}}
 env.window=env
 for(const f of ['fit.js','effects.js',...(role==='floor'?['input.js']:[])])vm.runInNewContext(src(f),env)
 assert.equal(canvas.width,w);assert.equal(canvas.height,h)
 env.draw=t=>{now=t;arcs.length=0;env.frame();return arcs}
 return env
}
const wall=setup('wall',8192,2160),floor=setup('floor',2944,1408),admin=new Bus()
for(now=0;now<510;now+=170){floor.floorStep(46,76);floor.floorStep(47,76);floor.floorStep(10,15)}
assert.equal(packets.length,2)
assert(packets[0].arrival>packets[1].arrival)
assert(floor.draw(525).some(a=>a[0]===packets[0].x*2944))
assert(wall.draw(packets[0].arrival+1).some(a=>a[0]===packets[0].x*8192&&a[1]>2140))
assert(wall.draw(1650).length>220)
admin.postMessage({type:'pause',paused:true});floor.floorStep(8,4);assert.equal(packets.length,2)
admin.postMessage({type:'reset'});assert.equal(wall.draw(1800).length,190)
admin.postMessage({type:'pause',paused:false});floor.floorStep(8,4);assert.equal(packets.length,3)
assert.equal(wall.draw(5000).length,190)
console.log('Passed scaling, two-screen handoff, input grouping, fireworks, pause, reset and cleanup.')
