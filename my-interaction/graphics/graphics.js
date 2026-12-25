// GRAPHICS: how it looks. Reads `state` from logic.js, never changes it.

const floor = document.getElementById("floor");
const wall = document.getElementById("wall");
const floorCtx = floor.getContext("2d");
const wallCtx = wall.getContext("2d");

// ---------- WALL: a snowy Christmas night ----------
// Each step sends a spark from the bottom of the wall, straight ahead of the foot,
// up to the big tree, where it turns on one light. When every light is on the star
// shines and a greeting appears, then the lights fade and a new round starts.

const W = wall.width;
const H = wall.height;
const TREE_X = W / 2;
const STAR_Y = 330;
const SPARK_SECONDS = 1.1;
const PARTY_SECONDS = 7; // how long the finished tree shines
const BULB_COLORS = ["255,80,80", "255,200,90", "90,220,130", "100,170,255", "255,130,210"];
const WARM = "255,190,90";
const ICE = "130,205,255";

// The tree is five layers of branches, listed from top to bottom.
const TREE_LAYERS = [
  { top: 380, bottom: 760, half: 300, bulbs: 3 },
  { top: 560, bottom: 1040, half: 450, bulbs: 4 },
  { top: 780, bottom: 1320, half: 600, bulbs: 5 },
  { top: 1020, bottom: 1600, half: 750, bulbs: 6 },
  { top: 1280, bottom: 1860, half: 900, bulbs: 7 },
];

// t goes 0..1 from the left tip to the right tip of a layer. The middle hangs lower.
function branchPoint(layer, t) {
  return {
    x: TREE_X + (t * 2 - 1) * layer.half,
    y: layer.bottom + Math.sin(t * Math.PI) * 70,
  };
}

const bulbs = [];
for (const layer of TREE_LAYERS) {
  for (let i = 0; i < layer.bulbs; i++) {
    const point = branchPoint(layer, (i + 0.5) / layer.bulbs);
    bulbs.push({
      x: point.x,
      y: point.y - 75,
      color: BULB_COLORS[bulbs.length % BULB_COLORS.length],
      on: false,
      light: 0, // 0 = dark, 1 = fully lit; moves smoothly
    });
  }
}
// Light the tree from the bottom up, so it fills towards the star.
bulbs.reverse();

const houses = [600, 1420, 2260, 5930, 6770, 7590].map((x) => ({ x, light: 0 }));

const flakes = Array.from({ length: 320 }, () => ({
  x: Math.random() * W,
  y: Math.random() * H,
  size: 5 + Math.random() * 13,
  sway: Math.random() * Math.PI * 2,
}));

let sparks = []; // { fromX, bulb, age }  bulb is null when the spark flies to the star
let seenSteps = 0;
let bulbsUsed = 0;
let partyTime = 0; // seconds left of the finished tree
let partyLight = 0; // 0..1, smooth
let wallTime = 0;

function groundY(x) {
  return 1850 + Math.sin(x / 900) * 45 + Math.sin(x / 370 + 2) * 18;
}

// Moves a value smoothly towards a target.
function ease(value, target, speed, dt) {
  return value + (target - value) * (1 - Math.exp(-speed * dt));
}

// A soft round light, painted once and reused, because gradients are slow at this size.
function makeGlow(color) {
  const glow = document.createElement("canvas");
  glow.width = glow.height = 256;
  const ctx = glow.getContext("2d");
  const gradient = ctx.createRadialGradient(128, 128, 0, 128, 128, 128);
  gradient.addColorStop(0, `rgba(${color},0.9)`);
  gradient.addColorStop(0.25, `rgba(${color},0.4)`);
  gradient.addColorStop(1, `rgba(${color},0)`);
  ctx.fillStyle = gradient;
  ctx.fillRect(0, 0, 256, 256);
  return glow;
}

const glows = {};
for (const color of [...BULB_COLORS, WARM, ICE]) glows[color] = makeGlow(color);

function drawGlow(ctx, color, x, y, radius, alpha) {
  ctx.globalAlpha = Math.min(1, Math.max(0, alpha));
  ctx.drawImage(glows[color], x - radius, y - radius, radius * 2, radius * 2);
  ctx.globalAlpha = 1;
}

function drawPine(ctx, x, y, height, color) {
  ctx.fillStyle = color;
  for (let i = 0; i < 3; i++) {
    const top = y - height + i * height * 0.24;
    const half = height * (0.16 + i * 0.07);
    ctx.beginPath();
    ctx.moveTo(x, top);
    ctx.lineTo(x + half, top + height * 0.48);
    ctx.lineTo(x - half, top + height * 0.48);
    ctx.fill();
  }
}

function drawHouse(ctx, x) {
  const y = groundY(x) + 30;
  ctx.fillStyle = "#2b2440";
  ctx.fillRect(x - 190, y - 250, 380, 250);
  ctx.fillRect(x + 80, y - 460, 60, 160); // chimney
  ctx.fillStyle = "#b9cbe8"; // snow on the roof
  ctx.beginPath();
  ctx.moveTo(x - 250, y - 235);
  ctx.lineTo(x, y - 440);
  ctx.lineTo(x + 250, y - 235);
  ctx.fill();
  ctx.fillRect(x + 70, y - 480, 80, 28);
  ctx.fillStyle = "#1a1529";
  ctx.fillRect(x - 35, y - 130, 70, 130); // door
}

function drawTreeLayer(ctx, layer) {
  const gradient = ctx.createLinearGradient(0, layer.top, 0, layer.bottom + 70);
  gradient.addColorStop(0, "#1f6b46");
  gradient.addColorStop(1, "#0c3a2b");
  const tips = layer.bulbs * 2;

  // Pointed branches along the bottom edge.
  ctx.fillStyle = gradient;
  ctx.beginPath();
  ctx.moveTo(TREE_X, layer.top);
  ctx.quadraticCurveTo(TREE_X + layer.half * 0.35, layer.bottom - 160, TREE_X + layer.half, layer.bottom);
  for (let i = tips - 1; i >= 0; i--) {
    const notch = branchPoint(layer, (i + 0.5) / tips);
    const tip = branchPoint(layer, i / tips);
    ctx.lineTo(notch.x, notch.y - 45);
    ctx.lineTo(tip.x, tip.y);
  }
  ctx.quadraticCurveTo(TREE_X - layer.half * 0.35, layer.bottom - 160, TREE_X, layer.top);
  ctx.fill();

  // Snow resting on the branches.
  ctx.strokeStyle = "rgba(200,220,245,0.75)";
  ctx.lineWidth = 16;
  ctx.lineCap = "round";
  ctx.lineJoin = "round";
  ctx.beginPath();
  for (let i = 0; i <= tips; i++) {
    const tip = branchPoint(layer, i / tips);
    if (i === 0) ctx.moveTo(tip.x, tip.y);
    else ctx.lineTo(tip.x, tip.y);
    if (i < tips) {
      const notch = branchPoint(layer, (i + 0.5) / tips);
      ctx.lineTo(notch.x, notch.y - 45);
    }
  }
  ctx.stroke();
}

// Everything that never moves is painted once here, then copied every frame.
function makeScenery() {
  const scenery = document.createElement("canvas");
  scenery.width = W;
  scenery.height = H;
  const ctx = scenery.getContext("2d");

  const sky = ctx.createLinearGradient(0, 0, 0, H);
  sky.addColorStop(0, "#050b22");
  sky.addColorStop(0.6, "#14264f");
  sky.addColorStop(1, "#33436f");
  ctx.fillStyle = sky;
  ctx.fillRect(0, 0, W, H);

  for (let i = 0; i < 260; i++) {
    ctx.fillStyle = `rgba(210,225,255,${0.2 + Math.random() * 0.5})`;
    ctx.beginPath();
    ctx.arc(Math.random() * W, Math.random() * 1150, 3 + Math.random() * 6, 0, Math.PI * 2);
    ctx.fill();
  }

  const moonlight = ctx.createRadialGradient(1300, 480, 150, 1300, 480, 650);
  moonlight.addColorStop(0, "rgba(190,205,240,0.35)");
  moonlight.addColorStop(1, "rgba(190,205,240,0)");
  ctx.fillStyle = moonlight;
  ctx.fillRect(650, 0, 1300, 1130);
  ctx.fillStyle = "#cdd6ec";
  ctx.beginPath();
  ctx.arc(1300, 480, 170, 0, Math.PI * 2);
  ctx.fill();

  // Far hills with a forest, then the near snow.
  ctx.fillStyle = "#3d5183";
  ctx.beginPath();
  ctx.moveTo(0, H);
  for (let x = 0; x <= W; x += 32) ctx.lineTo(x, 1560 + Math.sin(x / 620) * 110 + Math.sin(x / 270) * 30);
  ctx.lineTo(W, H);
  ctx.fill();
  for (let x = 60; x < W; x += 150) {
    drawPine(ctx, x + Math.random() * 80, groundY(x) + 20, 300 + Math.random() * 240, "#1b2f55");
  }

  const snow = ctx.createLinearGradient(0, 1780, 0, H);
  snow.addColorStop(0, "#a9bede");
  snow.addColorStop(1, "#5f77a8");
  ctx.fillStyle = snow;
  ctx.beginPath();
  ctx.moveTo(0, H);
  for (let x = 0; x <= W; x += 32) ctx.lineTo(x, groundY(x));
  ctx.lineTo(W, H);
  ctx.fill();

  for (const house of houses) drawHouse(ctx, house.x);

  ctx.fillStyle = "#4a2f26"; // trunk
  ctx.fillRect(TREE_X - 80, 1850, 160, 190);
  for (const layer of [...TREE_LAYERS].reverse()) drawTreeLayer(ctx, layer);
  return scenery;
}

const scenery = makeScenery();

// Turns new steps into sparks, and moves everything forward in time.
function updateWall(dt) {
  wallTime += dt;

  const newSteps = state.steps - seenSteps;
  seenSteps = state.steps;
  for (const ripple of newSteps > 0 ? state.ripples.slice(-newSteps) : []) {
    const bulb = partyTime > 0 ? null : bulbs[bulbsUsed] || null;
    if (bulb) bulbsUsed++;
    sparks.push({ fromX: ripple.x * W, bulb, age: 0 });
  }

  for (const spark of sparks) {
    spark.age += dt;
    if (spark.age >= SPARK_SECONDS && spark.bulb) spark.bulb.on = true;
  }
  sparks = sparks.filter((spark) => spark.age < SPARK_SECONDS);

  if (partyTime > 0) {
    partyTime -= dt;
    if (partyTime <= 0) {
      for (const bulb of bulbs) bulb.on = false;
      bulbsUsed = 0;
    }
  } else if (bulbs.every((bulb) => bulb.on)) {
    partyTime = PARTY_SECONDS;
  }

  partyLight = ease(partyLight, partyTime > 0 ? 1 : 0, 1.5, dt);
  for (const bulb of bulbs) bulb.light = ease(bulb.light, bulb.on ? 1 : 0, bulb.on ? 6 : 1.5, dt);

  // A house wakes up when someone steps in front of it.
  for (const house of houses) {
    const near = state.ripples.some((ripple) => Math.abs(ripple.x * W - house.x) < 480);
    const awake = near || partyTime > 0;
    house.light = ease(house.light, awake ? 1 : 0, awake ? 5 : 0.6, dt);
  }

  for (const flake of flakes) {
    flake.y += (50 + flake.size * 9) * (1 + partyLight * 0.6) * dt;
    if (flake.y > H + 20) {
      flake.y = -20;
      flake.x = Math.random() * W;
    }
  }
}

function drawHouseLights(house) {
  const y = groundY(house.x) + 30;
  for (const side of [-1, 1]) {
    const x = house.x + side * 115;
    wallCtx.fillStyle = `rgba(${WARM},${0.25 + house.light * 0.7})`;
    wallCtx.fillRect(x - 38, y - 190, 76, 84);
    drawGlow(wallCtx, WARM, x, y - 148, 210, house.light * 0.6);
    wallCtx.fillStyle = "#2b2440"; // window frame
    wallCtx.fillRect(x - 4, y - 190, 8, 84);
    wallCtx.fillRect(x - 38, y - 152, 76, 8);
  }
}

function drawStar() {
  const breathing = 0.5 + 0.5 * Math.sin(wallTime * 1.6);
  const filled = bulbs.filter((bulb) => bulb.on).length / bulbs.length;
  const light = Math.max(partyLight, 0.15 + filled * 0.35 + breathing * 0.1);
  drawGlow(wallCtx, WARM, TREE_X, STAR_Y, 300 + partyLight * 500, light);

  wallCtx.fillStyle = `rgb(${150 + light * 100},${115 + light * 90},${60 + light * 40})`;
  wallCtx.beginPath();
  for (let i = 0; i < 10; i++) {
    const radius = i % 2 === 0 ? 150 : 64;
    const angle = -Math.PI / 2 + (i * Math.PI) / 5;
    wallCtx.lineTo(TREE_X + Math.cos(angle) * radius, STAR_Y + Math.sin(angle) * radius);
  }
  wallCtx.fill();
}

function drawBulb(bulb, index) {
  const twinkle = 0.85 + 0.15 * Math.sin(wallTime * 2 + index * 1.7);
  drawGlow(wallCtx, bulb.color, bulb.x, bulb.y, 190, bulb.light * twinkle);
  wallCtx.fillStyle = "#26324a"; // an unlit bulb is still visible
  wallCtx.beginPath();
  wallCtx.arc(bulb.x, bulb.y, 34, 0, Math.PI * 2);
  wallCtx.fill();
  wallCtx.fillStyle = `rgba(${bulb.color},${0.25 + bulb.light * 0.75})`;
  wallCtx.fill();
}

// Sparks rise straight ahead of the foot first, then curve over to their light.
function drawSpark(spark) {
  const target = spark.bulb || { x: TREE_X, y: STAR_Y };
  const color = spark.bulb ? spark.bulb.color : WARM;
  for (let tail = 9; tail >= 0; tail--) {
    const t = Math.max(0, spark.age / SPARK_SECONDS - tail * 0.022);
    const a = (1 - t) * (1 - t);
    const b = 2 * t * (1 - t);
    const c = t * t;
    const x = a * spark.fromX + b * spark.fromX + c * target.x;
    const y = a * H + b * Math.min(900, target.y) + c * target.y;
    drawGlow(wallCtx, color, x, y, 130 - tail * 9, 1 - tail * 0.09);
  }
}

function drawGreeting() {
  if (partyLight < 0.01) return;
  wallCtx.globalAlpha = partyLight;
  wallCtx.fillStyle = "#ffdf9e";
  wallCtx.font = "italic bold 460px Georgia, serif";
  wallCtx.textAlign = "center";
  wallCtx.textBaseline = "middle";
  wallCtx.fillText("Merry", W * 0.23, 1050);
  wallCtx.fillText("Christmas", W * 0.78, 1050);
  wallCtx.globalAlpha = 1;
}

function drawWall(dt) {
  updateWall(dt);
  wallCtx.drawImage(scenery, 0, 0);
  for (const house of houses) drawHouseLights(house);

  // A warm pool of light on the snow, straight ahead of each foot.
  for (const ripple of state.ripples) {
    drawGlow(wallCtx, WARM, ripple.x * W, H - 60, 420, (1 - ripple.age / RIPPLE_SECONDS) * 0.8);
  }

  drawStar();
  bulbs.forEach(drawBulb);
  drawGreeting();
  sparks.forEach(drawSpark);

  wallCtx.fillStyle = "rgba(225,235,250,0.75)";
  wallCtx.beginPath();
  for (const flake of flakes) {
    const x = flake.x + Math.sin(wallTime * 0.7 + flake.sway) * 40;
    wallCtx.moveTo(x + flake.size, flake.y);
    wallCtx.arc(x, flake.y, flake.size, 0, Math.PI * 2);
  }
  wallCtx.fill();
}

// ---------- FLOOR: snow at night ----------
// The snow itself never moves, because a moving floor makes people dizzy.
// Each step opens a glowing snowflake under the foot. With nobody there,
// a few faint snowflakes breathe slowly to invite people in.

const FLAKE_SIZE = 230; // about 0.9 m from the middle to a tip on the real floor

const invitations = [
  { x: 0.14, y: 0.3 },
  { x: 0.33, y: 0.72 },
  { x: 0.5, y: 0.35 },
  { x: 0.67, y: 0.72 },
  { x: 0.86, y: 0.3 },
];

const sparkles = Array.from({ length: 90 }, () => ({
  x: Math.random() * floor.width,
  y: Math.random() * floor.height,
  size: 5 + Math.random() * 7,
  phase: Math.random() * Math.PI * 2,
}));

// The snowflake is painted once and reused for every step.
function makeSnowflake() {
  const flake = document.createElement("canvas");
  flake.width = flake.height = 512;
  const ctx = flake.getContext("2d");
  ctx.translate(256, 256);
  ctx.strokeStyle = "#d5ecff";
  ctx.lineWidth = 16;
  ctx.lineCap = "round";
  for (let arm = 0; arm < 6; arm++) {
    ctx.beginPath();
    ctx.moveTo(0, 0);
    ctx.lineTo(0, -240);
    for (const [start, length] of [[80, 50], [135, 65], [190, 40]]) {
      ctx.moveTo(-length * 0.85, -start - length * 0.6);
      ctx.lineTo(0, -start);
      ctx.lineTo(length * 0.85, -start - length * 0.6);
    }
    ctx.stroke();
    ctx.rotate(Math.PI / 3);
  }
  return flake;
}

function makeSnowyFloor() {
  const snow = document.createElement("canvas");
  snow.width = floor.width;
  snow.height = floor.height;
  const ctx = snow.getContext("2d");
  ctx.fillStyle = "#1d3260";
  ctx.fillRect(0, 0, snow.width, snow.height);

  // Soft light and dark patches look like uneven snow.
  for (let i = 0; i < 70; i++) {
    const x = Math.random() * snow.width;
    const y = Math.random() * snow.height;
    const radius = 180 + Math.random() * 320;
    const color = i % 2 === 0 ? "95,130,190" : "12,24,56";
    const patch = ctx.createRadialGradient(x, y, 0, x, y, radius);
    patch.addColorStop(0, `rgba(${color},0.3)`);
    patch.addColorStop(1, `rgba(${color},0)`);
    ctx.fillStyle = patch;
    ctx.fillRect(x - radius, y - radius, radius * 2, radius * 2);
  }
  return snow;
}

const snowflake = makeSnowflake();
const snowyFloor = makeSnowyFloor();

function drawSnowflake(x, y, size, turn, alpha) {
  floorCtx.save();
  floorCtx.globalAlpha = Math.min(1, Math.max(0, alpha));
  floorCtx.translate(x, y);
  floorCtx.rotate(turn);
  floorCtx.drawImage(snowflake, -size, -size, size * 2, size * 2);
  floorCtx.restore();
}

function drawFloor() {
  floorCtx.drawImage(snowyFloor, 0, 0);

  for (const sparkle of sparkles) {
    const light = 0.5 + 0.5 * Math.sin(wallTime * 1.2 + sparkle.phase);
    floorCtx.fillStyle = `rgba(200,225,255,${light * 0.6})`;
    floorCtx.beginPath();
    floorCtx.arc(sparkle.x, sparkle.y, sparkle.size, 0, Math.PI * 2);
    floorCtx.fill();
  }

  invitations.forEach((spot, index) => {
    const breathing = 0.5 + 0.5 * Math.sin(wallTime * 1.1 + index * 1.3);
    const x = spot.x * floor.width;
    const y = spot.y * floor.height;
    drawGlow(floorCtx, ICE, x, y, 260, 0.1 + breathing * 0.15);
    drawSnowflake(x, y, 150, 0, 0.12 + breathing * 0.2);
  });

  for (const ripple of state.ripples) {
    const life = ripple.age / RIPPLE_SECONDS; // 0 = new, 1 = gone
    const open = 1 - Math.pow(1 - Math.min(1, ripple.age / 0.3), 3); // opens in 0.3 s
    const fade = 1 - life * life; // stays bright, then melts away
    const x = ripple.x * floor.width;
    const y = ripple.y * floor.height;

    drawGlow(floorCtx, ICE, x, y, 420, fade * 0.8);
    drawGlow(floorCtx, WARM, x, y, 200, fade * 0.7);
    floorCtx.strokeStyle = `rgba(${ICE},${(1 - life) * 0.6})`;
    floorCtx.lineWidth = 16;
    floorCtx.beginPath();
    floorCtx.arc(x, y, 120 + life * 380, 0, Math.PI * 2);
    floorCtx.stroke();
    drawSnowflake(x, y, FLAKE_SIZE * (0.4 + open * 0.6), life * 0.4, fade);
  }
}

// ---------- MUSIC ----------
// Browsers block sound until the first click, so the music starts with the first step.
// Press M to turn it off or on.

const music = new Audio("graphics/music/sleigh_ride_to_the_lake.mp3"); // path starts from index.html
music.loop = true;
music.volume = 0.4; // 0 = silent, 1 = full

document.addEventListener("pointerdown", () => {
  if (music.paused) music.play().catch((error) => console.warn("Music did not start:", error));
});
document.addEventListener("keydown", (event) => {
  if (event.code === "KeyM" && !event.repeat) music.muted = !music.muted;
});

let lastTime = performance.now();

function frame(now) {
  const dt = Math.max(0, (now - lastTime) / 1000);
  lastTime = now;
  updateLogic(dt);
  drawFloor();
  drawWall(Math.min(dt, 0.1)); // a hidden tab pauses, so avoid one huge jump
  requestAnimationFrame(frame);
}

requestAnimationFrame(frame);
