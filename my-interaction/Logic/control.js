(async()=>{
 const el=id=>document.getElementById(id)
 const bus=new BroadcastChannel('aurora-venue-2')
 const state=await (await fetch('/state')).json()
 const {screens,roles,settings}=state
 const number=roles.admin||1
 let count=0,paused=false,volume=Number(localStorage.getItem('volume')??.5)
 let muted=localStorage.getItem('mute')==='true',audio,lastTone=0,lastFeed=0
 const info={}
 const send=(type,extra={})=>bus.postMessage({type,...extra})
 const unlock=()=>{audio??=new AudioContext();audio.resume()}
 addEventListener('pointerdown',unlock)
 function tone(shot){
   if(!audio||muted||performance.now()-lastTone<160)return
   lastTone=performance.now()
   const t=audio.currentTime+Math.max(0,(shot.arrival-performance.timeOrigin-performance.now())/1000)
   const osc=audio.createOscillator(),gain=audio.createGain()
   osc.frequency.value=[523,659,784,880,1046][shot.seed%5]
   gain.gain.setValueAtTime(volume*.12,t);gain.gain.exponentialRampToValueAtTime(.0001,t+.65)
   osc.connect(gain).connect(audio.destination);osc.start(t);osc.stop(t+.7)
 }
 const setVolume=()=>{
   localStorage.setItem('volume',volume);localStorage.setItem('mute',muted)
   window.dispatchEvent(new Event('aurora-volume'))
   el('mute').textContent=muted?'Unmute':'Mute'
   el('volume').value=volume*100
   el('level').textContent=muted?'Off':Math.round(volume*100)+'%'
 }
 el('mute').onclick=()=>{muted=!muted;setVolume()}
 el('volume').oninput=e=>{volume=e.target.value/100;muted=false;setVolume()}
 setVolume()
 el('mode').textContent=screens.length?'Display '+number+'  /  Operator':'Single-screen preview'
 const form=el('settings')
 for(const key of ['floor','wall','admin']){
   el(key+'Num').value=settings[key]
   if(key==='admin')continue
   el(key+'Size').value=settings[key+'Size'].join('x')
 }
 el('auto').checked=settings.auto;el('top').checked=settings.top
 el('monitors').textContent=screens.map(([x,y,w,h],i)=>'Display '+(i+1)+'  ·  '+w+' × '+h+'  ·  '+(Object.keys(roles).find(k=>roles[k]===i+1)||'unused')).join('\n')||'Preview mode. Run Start.bat on Windows to assign displays.'
 el('open').onclick=()=>form.showModal()
 el('close').onclick=()=>form.close()
 el('save').onclick=async()=>{
   if(!window.pywebview?.api){el('result').textContent='Display settings are available in the Windows launcher.';return}
   const data={auto:el('auto').checked,top:el('top').checked}
   for(const k of ['floor','wall','admin']){
     data[k]=Number(el(k+'Num').value)
     if(k!=='admin')data[k+'Size']=el(k+'Size').value.split(/x|×/).map(Number)
   }
   try{el('result').textContent=await window.pywebview.api.save_settings(data)}
   catch{el('result').textContent='Check display numbers and sizes, e.g. 8192x2160.'}
 }
 function update(){
   for(const k of ['floor','wall']){
     const item=info[k],screen=roles[k]
     const current=item&&Date.now()-item.when<3000
     const size=k==='wall'?'8192 × 2160':'2944 × 1408'
     el(k+'Status').textContent=(screen?'Display '+screen:'Preview')+'  ·  '+(current?item.w+' × '+item.h+'  ·  '+item.fps+' fps':'Waiting')+(current&&screen&&item.w+' × '+item.h!==size?'  ·  Scaled':'')
   }
   if(Date.now()-lastFeed>2500)el('connection').textContent='Waiting for floor'
 }
 bus.onmessage=({data:d})=>{
   if(d.type==='stats'){
     if(Boolean(roles[d.role])===!d.preview)info[d.role]={...d,when:Date.now()}
   }else if(d.type==='input'){
     lastFeed=Date.now();el('raw').textContent=d.presses
     el('connection').textContent=d.connected?'Relay open':'Reconnecting'
   }else if(d.type==='ready')send('pause',{paused})
   else if(d.type==='setup'&&!form.open)form.showModal()
   else if(d.type==='state'){el('count').textContent=d.score}
   else if(d.type==='effect'&&d.e.hit)tone({arrival:performance.timeOrigin+performance.now(),seed:d.e.score})
 }
 setInterval(update,1000);update()
 el('floorPreview').src='floor.html?preview=1'+(roles.floor?'&mirror=1':'')
 el('wallPreview').src='wall.html?preview=1'
 const test=()=>el('floorPreview').contentWindow.testStar()
 el('test').onclick=test
 el('pause').onclick=()=>{
   paused=!paused;send('pause',{paused});el('pause').textContent=paused?'Resume inputs':'Pause inputs'
 }
 let timer
 el('identify').onclick=()=>{
   send('identify');el('badge').textContent=number+' · Admin';el('badge').hidden=false
   clearTimeout(timer);timer=setTimeout(()=>el('badge').hidden=true,8000)
 }
 function confirmButton(id,action){
   const button=el(id),text=button.textContent
   let pending
   button.onclick=()=>{
     if(pending){clearTimeout(pending);pending=null;button.textContent=text;action();return}
     button.textContent='Confirm '+text.toLowerCase()
     pending=setTimeout(()=>{pending=null;button.textContent=text},3000)
   }
 }
 confirmButton('reset',()=>{paused=false;el('pause').textContent='Pause inputs';count=0;el('count').textContent=0;send('reset')})
 confirmButton('quit',()=>{
   if(window.pywebview?.api)window.pywebview.api.quit_show()
   else{window.dispatchEvent(new Event('aurora-stop'));el('floorPreview').remove();el('wallPreview').remove();document.body.textContent='Preview ended. Close this tab and stop Preview.bat with Ctrl+C.'}
 })
 addEventListener('keydown',e=>{
   if(e.key==='F3'){e.preventDefault();form.open?form.close():form.showModal()}
   if(form.open)return
   if(e.code==='KeyM')el('mute').click()
   if(e.code==='Space'&&e.target===document.body){e.preventDefault();test()}
 })
})()
