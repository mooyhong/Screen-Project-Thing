// GRAPHICS: how it looks. Reads `state` from logic.js, never changes it.

const floor = document.getElementById("floor");
const wall = document.getElementById("wall");
const floorCtx = floor.getContext("2d");
const wallCtx = wall.getContext("2d");

// Every step sends a growing ring over the floor.
function drawFloor() {
  floorCtx.fillStyle = "#04101f";
  floorCtx.fillRect(0, 0, floor.width, floor.height);
  floorCtx.lineWidth = 24;
  for (const ripple of state.ripples) {
    const life = ripple.age / RIPPLE_SECONDS; // 0 = new, 1 = gone
    floorCtx.strokeStyle = `rgba(0, 220, 255, ${1 - life})`;
    floorCtx.beginPath();
    floorCtx.arc(ripple.x * floor.width, ripple.y * floor.height, 40 + life * 600, 0, Math.PI * 2);
    floorCtx.stroke();
  }
}

// Every step lights a column on the wall above it.
function drawWall() {
  wallCtx.fillStyle = "#04101f";
  wallCtx.fillRect(0, 0, wall.width, wall.height);
  for (const ripple of state.ripples) {
    const life = ripple.age / RIPPLE_SECONDS;
    wallCtx.fillStyle = `rgba(0, 220, 255, ${1 - life})`;
    wallCtx.fillRect(ripple.x * wall.width - 150, 0, 300, wall.height);
  }
  wallCtx.fillStyle = "#fff";
  wallCtx.font = "bold 400px system-ui, sans-serif";
  wallCtx.textAlign = "center";
  wallCtx.textBaseline = "middle";
  wallCtx.fillText(`Steps: ${state.steps}`, wall.width / 2, wall.height / 2);
}

let lastTime = performance.now();

function frame(now) {
  const dt = Math.max(0, (now - lastTime) / 1000);
  lastTime = now;
  updateLogic(dt);
  drawFloor();
  drawWall();
  requestAnimationFrame(frame);
}

requestAnimationFrame(frame);
