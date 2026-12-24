// Space Dodger: versiunea pentru browser a jocului din csharp/.
// Regulile, vitezele și desenul urmează Program.cs. Scorurile se păstrează în localStorage, nu în SQL Server.
'use strict';

const W = 600, H = 700, STEP = 1000 / 60, KEY = 'space-dodger-scoruri';
const canvas = document.getElementById('c'), g = canvas.getContext('2d');
const form = document.getElementById('start'), input = document.getElementById('nume');
const rnd = (a, b) => a + Math.random() * (b - a);

const bg = Array.from({ length: 80 }, () => ({ x: rnd(0, W), y: rnd(0, H), s: rnd(0.5, 2.5) }));
let objs, playerX, score, lives, invul, over;
let playing = false, best = 0, name = 'Jucător', top10 = [], overAt = 0;
const keys = { left: false, right: false }, touches = new Map();

function readScores() {
  try {
    const v = JSON.parse(localStorage.getItem(KEY));
    return Array.isArray(v) ? v.filter(e => e && typeof e.name === 'string' && Number.isFinite(e.score)) : [];
  } catch { return []; }
}
function saveScore() {
  const all = [...readScores(), { name, score }].sort((a, b) => b.score - a.score);
  // Păstrăm primele 100 de rezultate.
  try { localStorage.setItem(KEY, JSON.stringify(all.slice(0, 100))); } catch { /* fără stocare, jocul merge în continuare */ }
  top10 = all.slice(0, 10);
}
const same = (a, b) => a.toLowerCase() === b.toLowerCase();

function reset() {
  objs = []; score = 0; lives = 3; invul = 0; over = false; playerX = W / 2;
}

function update() {
  for (const b of bg) {
    b.y += b.s;
    if (b.y > H) { b.y = 0; b.x = rnd(0, W); }
  }
  if (!playing || over) return;

  const sides = [...touches.values()];
  if (keys.left || sides.includes('left')) playerX -= 7;
  if (keys.right || sides.includes('right')) playerX += 7;
  playerX = Math.min(Math.max(playerX, 25), W - 25);
  if (invul > 0) invul--;

  // dificultate
  const level = 1 + score / 100;
  if (Math.random() < Math.min(0.03 + level * 0.006, 0.12)) {
    const star = Math.random() < 0.22;
    objs.push({
      x: rnd(30, W - 30), y: -30, star, size: star ? 26 : rnd(24, 56),
      speed: (star ? 3.5 : 3) + level * 0.5 + rnd(0, 2), rot: 0, rotSpeed: rnd(-3, 3)
    });
  }

  for (let i = objs.length - 1; i >= 0; i--) {
    const o = objs[i];
    o.y += o.speed; o.rot += o.rotSpeed;
    const r = o.size / 2.2;
    const hit = o.x - r < playerX + 20 && o.x + r > playerX - 20 && o.y - r < H - 30 && o.y + r > H - 70;
    if (hit && o.star) { score += 10; objs.splice(i, 1); continue; }
    if (hit && invul === 0) {
      lives--; invul = 90; objs.splice(i, 1);
      if (lives <= 0) {
        over = true; overAt = performance.now(); best = Math.max(best, score); saveScore();
        return;
      }
      continue;
    }
    if (o.y > H + 40) {
      if (!o.star) score++; // punct pentru fiecare asteroid evitat
      objs.splice(i, 1);
    }
  }
}

function poly(points, fill, stroke, width) {
  g.beginPath();
  points.forEach(([x, y], i) => i ? g.lineTo(x, y) : g.moveTo(x, y));
  g.closePath(); g.fillStyle = fill; g.fill();
  if (stroke) { g.strokeStyle = stroke; g.lineWidth = width; g.stroke(); }
}
function disc(x, y, r, fill) { g.beginPath(); g.arc(x, y, r, 0, Math.PI * 2); g.fillStyle = fill; g.fill(); }
function text(s, x, y, size, fill, align = 'left') {
  g.font = `bold ${size}px "Segoe UI", system-ui, sans-serif`;
  g.textAlign = align; g.textBaseline = 'middle'; g.fillStyle = fill; g.fillText(s, x, y);
}
const starPoints = (outer, inner) => Array.from({ length: 10 }, (_, i) => {
  const a = -Math.PI / 2 + i * Math.PI / 5, r = i % 2 ? inner : outer;
  return [Math.cos(a) * r, Math.sin(a) * r];
});

function draw() {
  g.fillStyle = '#080819'; g.fillRect(0, 0, W, H);
  for (const b of bg) disc(b.x, b.y, (b.s + 1) / 2, `rgba(255,255,255,${Math.min((60 + b.s * 60) / 255, 1)})`);

  for (const o of objs) {
    g.save(); g.translate(o.x, o.y); g.rotate(o.rot * Math.PI / 180);
    if (o.star) poly(starPoints(o.size / 2, o.size / 4.5), 'gold', 'orange', 2);
    else {
      const r = o.size / 2;
      disc(0, 0, r, '#786e64'); g.strokeStyle = '#463c37'; g.lineWidth = 3; g.stroke();
      disc(-r * 0.25, -r * 0.15, r * 0.25, '#5a5048'); disc(r * 0.3, r * 0.3, r * 0.2, '#5a5048');
    }
    g.restore();
  }

  // nava pâlpâie cât este invulnerabilă
  if (!over && (invul === 0 || Math.floor(invul / 6) % 2 === 0)) {
    const x = playerX, y = H - 70;
    poly([[x - 7, y + 38], [x + 7, y + 38], [x, y + 52 + rnd(0, 8)]], 'orangered');
    poly([[x - 24, y + 40], [x, y + 10], [x + 24, y + 40]], '#2878c8');
    poly([[x, y - 4], [x - 12, y + 40], [x + 12, y + 40]], '#50c8ff');
  }
  if (!playing) return;

  text(`Scor: ${score}`, 14, 24, 21, '#fff');
  text(`Record: ${best}`, 14, 54, 21, 'gold');
  text(name, 14, 84, 21, 'lightskyblue');
  for (let i = 0; i < lives; i++) disc(W - 29 - i * 30, 25, 11, 'crimson');

  if (over) {
    g.fillStyle = 'rgba(0,0,0,.65)'; g.fillRect(0, 0, W, H);
    text('GAME OVER', W / 2, 200, 54, '#fff', 'center');
    text(`Scor: ${score}`, W / 2, 262, 24, 'gold', 'center');
    text('Apasă ENTER sau atinge ecranul', W / 2, 306, 20, '#fff', 'center');
    text('pentru a juca din nou', W / 2, 332, 20, '#fff', 'center');
    text('TOP 10', W / 2, 390, 18, 'gold', 'center');
    top10.forEach((e, i) => text(`${i + 1}. ${e.name} - ${e.score}`, W / 2, 418 + i * 24, 17, same(e.name, name) ? 'lightskyblue' : '#fff', 'center'));
  }
}

let last = performance.now(), acc = 0;
function frame(now) {
  acc += Math.min(now - last, 100); last = now;
  while (acc >= STEP) { update(); acc -= STEP; }
  draw(); requestAnimationFrame(frame);
}

// O pauză scurtă, ca să nu repornești jocul din greșeală.
function restart() { if (playing && over && performance.now() - overAt > 600) reset(); }

const side = { ArrowLeft: 'left', KeyA: 'left', ArrowRight: 'right', KeyD: 'right' };
addEventListener('keydown', e => {
  if (!playing) return;
  if (side[e.code]) { keys[side[e.code]] = true; e.preventDefault(); }
  if (e.key === 'Enter' && !e.repeat) restart();
});
addEventListener('keyup', e => { if (side[e.code]) keys[side[e.code]] = false; });
addEventListener('blur', () => { keys.left = keys.right = false; touches.clear(); });

const sideOf = e => e.clientX < innerWidth / 2 ? 'left' : 'right';
addEventListener('pointerdown', e => {
  if (!playing) return;
  if (over) restart(); else touches.set(e.pointerId, sideOf(e));
});
addEventListener('pointermove', e => { if (touches.has(e.pointerId)) touches.set(e.pointerId, sideOf(e)); });
for (const t of ['pointerup', 'pointercancel']) addEventListener(t, e => touches.delete(e.pointerId));

form.addEventListener('submit', e => {
  e.preventDefault();
  name = input.value.trim() || 'Jucător';
  const all = readScores();
  best = Math.max(0, ...all.filter(s => same(s.name, name)).map(s => s.score));
  form.hidden = true; input.blur(); reset(); playing = true;
});

// Claritate pe ecrane cu densitate mare
const dpr = Math.min(devicePixelRatio || 1, 2);
canvas.width = W * dpr; canvas.height = H * dpr; g.scale(dpr, dpr);

reset();
requestAnimationFrame(frame);
