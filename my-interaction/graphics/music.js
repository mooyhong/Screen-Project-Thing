(() => {
  const demo = document.body.classList.contains('demo')
  const track = new Audio('sleigh_ride_to_the_lake.mp3')
  track.loop = true
  track.preload = 'auto'
  let busy = false, closed = false, release
  let volume = .5, muted = false
  function sync() {
    if (!demo) {
      try {
        volume = Number(localStorage.getItem('volume') ?? .5)
        muted = localStorage.getItem('mute') === 'true'
      } catch {}
    }
    track.volume = Math.min(1, Math.max(0, volume * .55))
    track.muted = muted
  }
  function stop() {
    track.pause()
    release?.()
    release = undefined
  }
  async function play() {
    sync()
    if (closed || busy || muted || !track.paused) return
    busy = true
    try {
      if (!demo && navigator.locks) {
        // Only one of the admin, preview and physical floor may own audio.
        await navigator.locks.request('aurora-village-music', {ifAvailable:true}, async lock => {
          if (!lock) return
          const done = new Promise(resolve => { release = resolve })
          await track.play()
          await done
        })
      } else {
        await track.play()
      }
    } catch (err) {
      if (err.name !== 'NotAllowedError') console.warn('Music unavailable',err)
    } finally { busy = false }
  }
  function toggle(){muted=!muted;document.body.dataset.silent=String(muted);document.querySelector('#sound').textContent=muted?'Unmute':'Mute';sync();play()}
  if(demo)document.querySelector('#sound').onclick=toggle
  addEventListener('pagehide',stop)
  addEventListener('aurora-stop',()=>{closed=true;stop()})
  addEventListener('pageshow',play)
  addEventListener('pointerdown',play)
  addEventListener('keydown',e=>{
    if (e.code==='KeyM' && demo && !e.repeat) toggle()
    play()
  })
  addEventListener('storage',sync)
  addEventListener('aurora-volume',()=>{sync(); if(!muted)play()})
  track.addEventListener('error',stop)
  play()
})()
