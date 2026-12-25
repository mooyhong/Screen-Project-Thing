(() => {
  const layer = document.querySelector('#wave')
  const ids = [1,2,3,4,5,6,7,8,9,10,40,43,46,50]
  const frames = ids.map(id => {
    const image = new Image()
    image.src = 'wave/' + String(id).padStart(2,'0') + '.png'
    return image
  })
  // One 96-frame Blender cycle, using reversed samples for the return swing.
  function pose(f){
    if(f<36)return 9-Math.abs(f%18-9)
    if(f<50)return [0,10,11,12,13][Math.round((f-36)*4/14)]
    if(f<84)return 13
    return [13,12,11,10,0][Math.round((f-84)/3)]
  }
  let shown=-1
  function animate(t){
    const i=pose(Math.floor(t*24/1000)%96)
    if(shown!==i && frames[i].naturalWidth){
      layer.replaceChildren(frames[i])
      shown=i
    }
    requestAnimationFrame(animate)
  }
  requestAnimationFrame(animate)
})()
