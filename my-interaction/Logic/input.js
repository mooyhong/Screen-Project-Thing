(() => {
 const floor=document.querySelector('#floor')
 const contacts=[]
 let sequence=0,presses=0,connected=false
 const mirror=new URLSearchParams(location.search).has('mirror')
 function launch(x,y){
   if(window.showPaused)return
   const time=performance.timeOrigin+performance.now()
   const shot={x,y,time,arrival:time+1000*y*5.5/6,seed:++sequence}
   window.drawStep(shot)
   window.showBus?.postMessage(shot)
 }
 window.floorStep=(col,row)=>{
   if(!Number.isInteger(col)||!Number.isInteger(row)||col<0||col>=92||row<0||row>=88)return
   presses++
   const x=(col+.5)/92,y=(row+.5)/88, now=performance.now()
   for(let i=contacts.length-1;i>=0;i--)if(now-contacts[i].last>310)contacts.splice(i,1)
   const near=contacts.find(p=>Math.hypot((p.x-x)*11.5,(p.y-y)*5.5)<=.24)
   if(near){near.last=now;return}
   contacts.push({x,y,last:now})
   launch(x,y)
 }
 window.clearContacts=()=>{contacts.length=0;presses=0}
 floor.onpointerdown=e=>{
   const r=floor.getBoundingClientRect()
   launch((e.clientX-r.left)/r.width,(e.clientY-r.top)/r.height)
 }
 addEventListener('keydown',e=>{
   if(!e.repeat&&/^[1-9]$/.test(e.key))launch((Number(e.key)-.5)/9,.15+Math.random()*.8)
 })
 if(location.protocol==='http:'&&!mirror&&document.body.className!=='demo'){
   const feed=new EventSource('/steps')
   feed.onmessage=e=>window.floorStep(...JSON.parse(e.data))
   feed.onopen=()=>connected=true
   feed.onerror=()=>connected=false
   setInterval(()=>window.showBus?.postMessage({type:'input',presses,connected}),500)
 }
})()
