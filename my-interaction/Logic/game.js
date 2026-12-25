// Normalized positions, origin at the edge nearest the LED wall.
class StarGame {
 constructor(rng=Math.random){this.random=rng;this.reset()}
 reset(){
  this.score=0;this.paused=false;this.slots=[];this.contacts=[]
  for(const [x,y] of [[.12,.27],[.36,.16],[.65,.25],[.88,.16],[.23,.76],[.49,.55],[.77,.72],[.53,.87]])this.slots.push({x,y,alive:true})
 }
 distance(a,b){return Math.hypot((a.x-b.x)*11.5,(a.y-b.y)*5.5)}
 step(x,y,t){
  if(this.paused||!(x>=0&&y>=0&&x<=1&&y<=1))return
  const p={x,y,t}
  this.contacts=this.contacts.filter(c=>t-c.t<350)
  const near=this.contacts.find(c=>this.distance(c,p)<.21)
  if(near)near.t=t;else this.contacts.push(p)
  const hit=this.slots.find(s=>s.alive&&this.distance(s,p)<=.52)
  if(hit){
   hit.alive=false;hit.next=t+740
   this.score++
   return {x:hit.x,y:hit.y,hit:true,score:this.score}
  }
  if(!near)return {x,y,hit:false}
 }
 tick(t){
  if(this.paused)return false
  let changed=false
  this.contacts=this.contacts.filter(c=>t-c.t<350)
  for(const s of this.slots){
   if(s.alive||s.next>t)continue
   for(let i=0;i<100;i++){
    let p={x:.068+this.random()*.864,y:.125+this.random()*.75}
    if(this.distance(s,p)<1.55||this.contacts.some(c=>this.distance(c,p)<.9)||
      this.slots.some(q=>q.alive&&this.distance(q,p)<1.42))continue
    Object.assign(s,p,{alive:true});changed=true;break
   }
   if(!s.alive)s.next=t+100
  }
  return changed
 }
}
if(typeof module!=='undefined')module.exports=StarGame
