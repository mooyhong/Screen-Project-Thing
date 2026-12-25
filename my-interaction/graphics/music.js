// Background music for demo.html.
// Browsers block sound until the first click or key press, so it starts with the first step.
// Press M to turn it off or on.
(() => {
  const music = new Audio('music/sleigh_ride_to_the_lake.mp3')
  music.loop = true
  music.volume = 0.4 // 0 = silent, 1 = full

  function start(){
    if(music.paused)music.play().catch(error => console.warn('Music did not start:', error))
  }
  addEventListener('pointerdown', start)
  addEventListener('keydown', e => {
    if(e.repeat)return
    if(e.code === 'KeyM')music.muted = !music.muted
    else if(/^[1-9]$/.test(e.key))start()
  })
})()
