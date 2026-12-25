const {createCanvas,Image}=require('@napi-rs/canvas'),fs=require('fs'),vm=require('vm')
const env={Image,document:{createElement:()=>createCanvas(1,1)}};vm.createContext(env)
for(const f of ['Logic/game.js','graphics/art.js','graphics/scene.js'])vm.runInContext(fs.readFileSync(f,'utf8'),env)
setTimeout(()=>{
 for(const [w,h,f] of [[1600,625,'sky'],[900,430,'ice'],[1600,422,'wide']]){
 const cn=createCanvas(w,h);env.c=cn.getContext('2d');env.c.scale(h/800,h/800);vm.runInContext(f==='ice'?'ice(c,1674,2,new StarGame(),null)':'sky(c,'+w*800/h+',2,0)',env)
 fs.writeFileSync('/tmp/'+f+'.png',cn.toBuffer('image/png'))
 }
},450)
