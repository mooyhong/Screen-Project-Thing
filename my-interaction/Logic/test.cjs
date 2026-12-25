const G=require('./game.js'),assert=require('assert')
const g=new G
let t=0
for(let n=1;n<=500;n++){
 let star=g.slots[n%8],{x,y}=star
 const col=Math.floor(x*92),row=Math.floor(y*88)
 for(let i=0;i<4;i++)for(let dx=0;dx<=1;dx++)g.step((col+dx+.5)/92,(row+.5)/88,t+i*170)
 assert.equal(g.score,n)
 assert(!star.alive);g.tick(t+730);assert(!star.alive);g.tick(t+800);assert(star.alive)
 assert(g.distance(star,{x,y})>1.5);t+=1100
}
g.paused=true;g.step(.1,.1,t);assert.equal(g.score,500)
g.reset();assert.equal(g.score,0)
for(const star of g.slots)g.step(star.x,star.y,t)
assert.equal(g.score,8);g.tick(t+900);assert(g.slots.every(s=>s.alive))
console.log('Passed 500 repeated cell groups, respawns, reset, simultaneous pickups')
