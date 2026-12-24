// LOGIC: what happens. No drawing in this file.

const RIPPLE_SECONDS = 2;

// Shared with graphics.js, which only reads it.
const state = {
  steps: 0,
  ripples: [], // each one: { x, y, age }  x and y are 0..1 across the floor, age is in seconds
};

// Someone stepped on the floor.
function onStep(x, y) {
  state.steps++;
  state.ripples.push({ x, y, age: 0 });
}

// Called once per frame. dt = seconds since the last frame.
function updateLogic(dt) {
  for (const ripple of state.ripples) ripple.age += dt;
  state.ripples = state.ripples.filter((ripple) => ripple.age < RIPPLE_SECONDS);
}

// The mouse stands in for a foot.
document.getElementById("floor").addEventListener("pointerdown", (event) => {
  const box = event.currentTarget.getBoundingClientRect();
  onStep((event.clientX - box.left) / box.width, (event.clientY - box.top) / box.height);
});
