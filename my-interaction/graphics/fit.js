function fitOutput(role,w,h,dpr=1){
 const [width,height]=role==='floor'?[2944,1408]:[8192,2160]
 const k=Math.min(1,w*dpr/width,h*dpr/height)
 return [Math.round(width*k),Math.round(height*k)]
}
