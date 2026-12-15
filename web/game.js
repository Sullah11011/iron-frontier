// Iron Frontier - HTML5 port of the Unity game (MilestoneBuilder level 1, PlayerController/PlayerCombat, EnemyAI, Grenade, Explosion, pickups, HUD).
(() => {
const cv = document.getElementById('game'), ctx = cv.getContext('2d');
const VW = 1280, VH = 720, ORTHO = 6, PPU = VH / (ORTHO * 2), HALF = VW / PPU / 2, G = 9.81;
ctx.imageSmoothingEnabled = false;

// ------------------------------------------------------------------ assets
const IMG = {}; let loaded = 0; const names = Object.keys(ART);
names.forEach(n => { const i = new Image(); i.onload = () => loaded++; i.src = ART[n]; IMG[n] = i; });
const tintCache = new Map();
function tinted(name, rgb) {
  const key = name + rgb.join(','); if (tintCache.has(key)) return tintCache.get(key);
  const src = IMG[name]; if (!src.complete || !src.width) return src;
  const c = document.createElement('canvas'); c.width = src.width; c.height = src.height; const x = c.getContext('2d');
  x.drawImage(src, 0, 0); x.globalCompositeOperation = 'multiply'; x.fillStyle = `rgb(${rgb.map(v => v * 255 | 0)})`; x.fillRect(0, 0, c.width, c.height);
  x.globalCompositeOperation = 'destination-in'; x.drawImage(src, 0, 0); tintCache.set(key, c); return c;
}

// ------------------------------------------------------------------ input
const keys = new Set(), pressed = new Set(); let mouseX = VW / 2, mouseY = VH / 2, mouseHeld = false, mouseDown = false;
cv.addEventListener('keydown', e => { const k = e.key.toLowerCase(); if (!keys.has(k)) pressed.add(k); keys.add(k); });
cv.addEventListener('keyup', e => keys.delete(e.key.toLowerCase()));
cv.addEventListener('pointermove', e => { const r = cv.getBoundingClientRect(); mouseX = (e.clientX - r.left) / r.width * VW; mouseY = (e.clientY - r.top) / r.height * VH; });
cv.addEventListener('pointerdown', e => { if (e.button === 0) { mouseHeld = true; mouseDown = true; } cv.focus(); });
window.addEventListener('pointerup', () => mouseHeld = false);
cv.addEventListener('contextmenu', e => e.preventDefault());
const held = (...k) => k.some(x => keys.has(x)), down = (...k) => k.some(x => pressed.has(x));

// ------------------------------------------------------------------ audio (short synthesized SFX, like the generated .wav set)
let ac = null;
function au() { try { ac = ac || new (window.AudioContext || window.webkitAudioContext)(); } catch (e) {} return ac; }
function noise(d, vol, f = 1200, delay = 0) { const a = au(); if (!a) return; const n = a.sampleRate * d, b = a.createBuffer(1, n, a.sampleRate), ch = b.getChannelData(0); for (let i = 0; i < n; i++) ch[i] = (Math.random() * 2 - 1) * (1 - i / n) ** 2; const s = a.createBufferSource(), fl = a.createBiquadFilter(), g = a.createGain(); s.buffer = b; fl.type = 'lowpass'; fl.frequency.value = f; g.gain.value = vol; s.connect(fl).connect(g).connect(a.destination); s.start(a.currentTime + delay); }
function tone(f, d, type = 'square', vol = .08, slide = 0, delay = 0) { const a = au(); if (!a) return; const o = a.createOscillator(), g = a.createGain(), t = a.currentTime + delay; o.type = type; o.frequency.setValueAtTime(f, t); if (slide) o.frequency.exponentialRampToValueAtTime(slide, t + d); g.gain.setValueAtTime(vol, t); g.gain.exponentialRampToValueAtTime(.001, t + d); o.connect(g).connect(a.destination); o.start(t); o.stop(t + d + .02); }
const Sfx = { shoot: () => noise(.07, .18, 3000), shotgun: () => noise(.18, .3, 1600), shoot_enemy: () => noise(.06, .08, 1800), explosion: () => { noise(.6, .45, 500); tone(80, .5, 'sine', .25, 30); }, jump: () => tone(260, .12, 'square', .05, 520), pickup: () => { tone(660, .07, 'square', .07); tone(990, .1, 'square', .07, 0, .07); }, hurt: () => tone(180, .15, 'sawtooth', .1, 90), reload: () => { tone(900, .03, 'square', .05); tone(500, .04, 'square', .05, 0, .12); }, click: () => tone(1200, .03, 'square', .05), throw: () => tone(400, .12, 'triangle', .06, 200), death: () => tone(300, .4, 'sawtooth', .08, 60) };

// ------------------------------------------------------------------ data from MilestoneBuilder.cs
const WEAPONS = [
  { name: 'ASSAULT RIFLE', damage: 12, fireRate: 9, reloadTime: 1.3, magSize: 30, maxReserve: 180, bulletSpeed: 24, range: 20, spread: 1.5, automatic: true, sound: 'shoot', shake: .03, sprite: 'Weapons/rifle', pellets: 1 },
  { name: 'SMG', damage: 7, fireRate: 16, reloadTime: 1.1, magSize: 40, maxReserve: 240, bulletSpeed: 22, range: 14, spread: 4, automatic: true, sound: 'shoot', shake: .02, sprite: 'Weapons/smg', pellets: 1 },
  { name: 'SHOTGUN', damage: 9, fireRate: 1.7, reloadTime: 1.8, magSize: 6, maxReserve: 36, bulletSpeed: 20, range: 9, spread: 9, automatic: false, sound: 'shotgun', shake: .14, sprite: 'Weapons/shotgun', pellets: 7 },
];
const AI_BASE = { patrolRadius: 4, patrolSpeed: 1.5, chaseSpeed: 2.8, detectRange: 11, attackRange: 8, loseRange: 16, fireInterval: 1.2, bulletDamage: 8, bulletSpeed: 12, burstCount: 1, burstDelay: .12, accuracy: 4, grenadeInterval: 0, holdPosition: false };
const TYPES = {
  soldier: { art: 'soldier', gun: 'Weapons/enemy_rifle', hp: 30, score: 100, scale: 1, tint: null, ai: {} },
  heavy: { art: 'heavy', gun: 'Weapons/enemy_rifle', hp: 120, score: 400, scale: 1.15, tint: null, ai: { chaseSpeed: 1.8, burstCount: 3, burstDelay: .15, bulletDamage: 7, fireInterval: 1.8 } },
  sniper: { art: 'sniper', gun: 'Weapons/sniper_rifle', hp: 25, score: 250, scale: 1, tint: null, ai: { holdPosition: true, detectRange: 20, attackRange: 18, loseRange: 26, fireInterval: 2.6, bulletDamage: 25, bulletSpeed: 30, accuracy: 1, patrolRadius: 0 } },
  gunner: { art: 'soldier', gun: 'Weapons/smg', hp: 50, score: 250, scale: 1, tint: [1, .78, .7], ai: { burstCount: 6, burstDelay: .08, fireInterval: 2, bulletDamage: 5, chaseSpeed: 1.5, accuracy: 7 } },
  grenadier: { art: 'soldier', gun: 'Weapons/enemy_rifle', hp: 40, score: 250, scale: 1, tint: [.75, 1, .75], ai: { grenadeInterval: 4, fireInterval: 2 } },
  boss: { art: 'heavy', gun: 'Weapons/enemy_rifle', hp: 500, score: 2000, scale: 1.6, tint: null, ai: { chaseSpeed: 1.8, burstCount: 5, burstDelay: .15, bulletDamage: 9, fireInterval: 1.5, grenadeInterval: 5, detectRange: 16, attackRange: 12, patrolRadius: 3 } },
};

// ------------------------------------------------------------------ world state
let solids, actors, bullets, grenades, booms, pickups, checkpoints, deco, snow, spawner, player, boss, cam, shake;
let score, lives, checkpointPos, state, endTimer, best = 0, respawnTimer;
try { best = +localStorage.getItem('IronFrontier_HighScore') || 0; } catch (e) {}

function solid(x, y, w, h, opts = {}) { const s = Object.assign({ x, y, w, h, ground: true }, opts); solids.push(s); return s; }   // x,y = centre
function destructible(kind, x) {
  const D = { crate: { img: 'Environments/crate', w: 1, h: 1, hp: 20, score: 50, r: 0, dmg: 0, drop: 'ammo' }, barrel: { img: 'Environments/barrel', w: .7, h: 1, hp: 15, score: 50, r: 3.4, dmg: 60, drop: null }, truck: { img: 'Vehicles/truck', w: 4.5, h: 1.6, hp: 220, score: 300, r: 3.5, dmg: 50, drop: 'health' } }[kind];
  return solid(x, D.h / 2, D.w, D.h, { kind, hp: D.hp, score: D.score, r: D.r, dmg: D.dmg, drop: D.drop, img: D.img, team: 'neutral', flash: 0 });
}
function enemy(type, x, y) {
  const T = TYPES[type], ai = Object.assign({}, AI_BASE, T.ai);
  const a = { type, T, ai, x, y, w: .8 * T.scale, h: 1.8 * T.scale, vx: 0, vy: 0, hp: T.hp, maxHp: T.hp, team: 'enemy', state: 'patrol', startX: x, dir: 1, nextShot: now + .5 + Math.random(), nextGrenade: now + 3, burst: 0, burstT: 0, aim: { x: -1, y: 0 }, flip: true, anim: 'idle', animT: 0, flash: 0, dead: false, deadT: 0 };
  actors.push(a); return a;
}
function pickup(kind, x, y) { pickups.push({ kind, x, y, sy: y }); }

function buildLevel() {
  solids = []; actors = []; bullets = []; grenades = []; booms = []; pickups = []; snow = []; shake = { t: 0, m: 0 };
  // ground with 2 pits, walls
  [[-10, 60], [64, 130], [134, 222]].forEach(([a, b]) => solid((a + b) / 2, -2, b - a, 4, { segment: true }));
  solid(-8, 8, 2, 40, { wall: true }); solid(224, 8, 2, 40, { wall: true });
  [[68, 76, 2.5], [160, 168, 2.5], [92, 97, 3.2]].forEach(([a, b, t]) => solid((a + b) / 2, t - .375, b - a, .75, { platform: true }));
  deco = { buildings: [8, 26, 46, 70, 92, 112, 140, 166, 190, 212].map((x, i) => ({ x, s: i % 2 === 0 ? 1 : .85 })), trees: [4, 15, 33, 57, 75, 100, 125, 145, 170, 200] };
  // Zone 1
  enemy('soldier', 20, .1); enemy('soldier', 26, .1); destructible('crate', 30); destructible('crate', 31); const c3 = destructible('crate', 30.5); c3.y = 1.5; enemy('soldier', 36, .1); destructible('barrel', 38); pickup('grenade', 28, .8);
  checkpoints = [45, 124, 192].map(x => ({ x, used: false }));
  // Zone 2: truck ambush
  destructible('truck', 53); enemy('soldier', 51.5, 1.7); enemy('soldier', 53, 1.7); enemy('gunner', 58, .1); pickup('ammo', 46, .8);
  destructible('crate', 66); destructible('crate', 67); enemy('sniper', 72, 2.6); pickup('health', 75, 3.3);
  // Zone 3: courtyard + ambush spawner
  enemy('soldier', 82, .1); enemy('soldier', 88, .1); destructible('crate', 93); pickup('ammo', 94.5, 3.9);
  spawner = { x: 103, y: .2, count: 3, interval: 2.5, trigger: 10, spawned: 0, t: 0, active: false };
  enemy('grenadier', 108, .1); destructible('barrel', 112); destructible('barrel', 113); enemy('heavy', 116, .1);
  pickup('health', 126, .8);
  // Zone 4: final push + commander
  enemy('soldier', 140, .1); enemy('soldier', 146, .1); destructible('truck', 153); enemy('soldier', 151.5, 1.7); enemy('soldier', 153, 1.7); enemy('gunner', 158, .1);
  enemy('sniper', 164, 2.6); pickup('ammo', 170, .8); pickup('grenade', 172, .8); enemy('grenadier', 176, .1); destructible('barrel', 180); enemy('heavy', 183, .1); enemy('heavy', 187, .1);
  pickup('health', 194, .8);
  boss = enemy('boss', 206, .1);
}

function spawnPlayer(pos) {
  player = { x: pos.x, y: pos.y, w: .8, h: 1.8, vx: 0, vy: 0, hp: 100, maxHp: 100, team: 'player', grounded: false, coyote: 0, crouch: false, aim: { x: 1, y: 0 }, flip: false, anim: 'idle', animT: 0, invul: 1.5, dead: false, deadT: 0,
    weapon: 0, mag: WEAPONS.map(w => w.magSize), reserve: WEAPONS.map(w => w.maxReserve / 2), reloading: 0, nextFire: 0, grenades: 5, flashT: 0 };
}
let now = 0;
function newGame() { now = 0; score = 0; lives = 3; checkpointPos = { x: 2, y: .3 }; buildLevel(); spawnPlayer(checkpointPos); cam = { x: HALF, y: 3.5 }; state = 'play'; endTimer = 0; respawnTimer = -1; }
state = 'title';

// ------------------------------------------------------------------ physics
const box = b => ({ l: b.x - b.w / 2, r: b.x + b.w / 2, b: b.y, t: b.y + b.h });                      // actors: pivot at feet
const sbox = s => ({ l: s.x - s.w / 2, r: s.x + s.w / 2, b: s.y - s.h / 2, t: s.y + s.h / 2 });      // solids: centre pivot
const over = (a, b) => a.l < b.r && a.r > b.l && a.b < b.t && a.t > b.b;
function moveActor(a, dt) {
  a.x += a.vx * dt; let A = box(a);
  for (const s of solids) { if (s.dead) continue; const S = sbox(s); if (!over(A, S)) continue; if (a.vx > 0 || (a.vx === 0 && a.x < s.x)) a.x = S.l - a.w / 2 - .001; else a.x = S.r + a.w / 2 + .001; A = box(a); a.hitWall = true; }
  a.y += a.vy * dt; A = box(a); a.grounded = false;
  for (const s of solids) { if (s.dead) continue; const S = sbox(s); if (!over(A, S)) continue; if (a.vy <= 0) { a.y = S.t; a.vy = 0; a.grounded = true; } else { a.y = S.b - a.h - .001; a.vy = 0; } A = box(a); }
}

// ------------------------------------------------------------------ combat
function damage(t, amount) {
  if (t.dead || amount <= 0) return;
  if (t.team === 'player' && t.invul > 0) return;
  t.hp -= amount; t.flash = .06;
  if (t.team === 'player') { Sfx.hurt(); t.invul = .8; }
  if (t.hp <= 0) {
    t.hp = 0; t.dead = true;
    if (t.team !== 'player') score += t.score || t.T.score;
    if (t.team === 'neutral') { // DeathEffects
      if (t.r > 0) explode(t.x, t.y, t.r, t.dmg, 'neutral'); else explode(t.x, t.y, 1.2, 0, 'neutral');
      if (t.drop) pickup(t.drop, t.x, t.y + .5);
    } else { Sfx.death(); t.deadT = 0; if (t.team === 'player') playerDied(); }
  }
}
function fireBullet(team, x, y, dx, dy, speed, dmg, range) { bullets.push({ team, x, y, dx, dy, speed, dmg, range, trav: 0 }); }
function explode(x, y, r, dmg, owner) {
  booms.push({ x, y, s: Math.max(.6, r / 2), t: 0 }); Sfx.explosion(); addShake(r * .12, .3);
  if (dmg <= 0) return;
  const targets = actors.concat(solids.filter(s => s.team === 'neutral' && !s.dead), player && !player.dead ? [player] : []);
  for (const t of targets) {
    if (t.dead) continue; if (owner === 'player' && t === player) continue;
    const B = t.team === 'neutral' ? sbox(t) : box(t);
    const cx = Math.max(B.l, Math.min(x, B.r)), cy = Math.max(B.b, Math.min(y, B.t)), d = Math.hypot(cx - x, cy - y);
    if (d <= r) damage(t, dmg * (1 - Math.min(1, d / r) * .5));
  }
}
function throwGrenade(team, x, y, vx, vy) { grenades.push({ team, x, y, vx, vy, t: 0, rot: 0 }); }
function addShake(m, t) { shake.m = Math.max(shake.t > 0 ? shake.m : 0, m); shake.t = Math.max(shake.t, t); }

// ------------------------------------------------------------------ player
function gunPivot(a) { const sc = a.T ? a.T.scale : 1; return { x: a.x, y: a.y + (a.crouch ? .7 : 1.2) * sc }; }
function updatePlayer(dt) {
  const p = player; if (!p) return;
  if (p.invul > 0) p.invul -= dt; if (p.flash > 0) p.flash -= dt; if (p.flashT > 0) p.flashT -= dt;
  if (p.dead) { p.deadT += dt; p.vx = 0; p.vy -= G * 3 * dt; moveActor(p, dt); return; }
  const mx = (held('d', 'arrowright') ? 1 : 0) - (held('a', 'arrowleft') ? 1 : 0);
  p.crouch = p.grounded && held('s', 'arrowdown');
  const speed = p.crouch ? 0 : held('shift') ? 8 : 5;
  p.vx = mx * speed;
  p.coyote = p.grounded ? .1 : p.coyote - dt;
  if (down(' ', 'w', 'arrowup') && p.coyote > 0 && !p.crouch) { p.vy = 14; p.coyote = 0; Sfx.jump(); }
  p.h = p.crouch ? 1.1 : 1.8;
  p.vy -= G * 3 * dt; moveActor(p, dt);
  if (p.y < -11) { damage(p, 9999); }
  // aim at mouse
  const gp = gunPivot(p), wx = cam.x + (mouseX - VW / 2) / PPU, wy = cam.y - (mouseY - VH / 2) / PPU;
  let ax = wx - gp.x, ay = wy - gp.y; const l = Math.hypot(ax, ay); if (l < .1) { ax = p.flip ? -1 : 1; ay = 0; } else { ax /= l; ay /= l; }
  p.aim = { x: ax, y: ay }; p.flip = ax < 0;
  p.anim = !p.grounded ? 'jump' : p.crouch ? 'crouch' : Math.abs(mx) > .1 ? 'run' : 'idle';
  // combat
  if (down('e')) equip(p.weapon + 1); if (down('q')) equip(p.weapon - 1);
  if (down('r')) reload(); if (down('g')) playerGrenade();
  const w = WEAPONS[p.weapon];
  if (p.reloading > 0) { p.reloading -= dt; if (p.reloading <= 0) { const take = Math.min(w.magSize - p.mag[p.weapon], p.reserve[p.weapon]); p.mag[p.weapon] += take; p.reserve[p.weapon] -= take; } }
  const fire = w.automatic ? mouseHeld : mouseDown;
  if (fire && now >= p.nextFire && p.reloading <= 0) {
    if (p.mag[p.weapon] <= 0) reload();
    else {
      p.mag[p.weapon]--; Sfx[w.sound]();
      const m = { x: gp.x + ax * 1.25, y: gp.y + ay * 1.25 };
      for (let i = 0; i < w.pellets; i++) { const ang = Math.atan2(ay, ax) + (Math.random() * 2 - 1) * w.spread * Math.PI / 180; fireBullet('player', m.x, m.y, Math.cos(ang), Math.sin(ang), w.bulletSpeed, w.damage, w.range); }
      p.flashT = .04; addShake(w.shake, .08); p.nextFire = now + 1 / w.fireRate;
    }
  }
  // checkpoints, pickups, goal
  for (const c of checkpoints) if (!c.used && Math.abs(p.x - c.x) < .75 + .4) { c.used = true; checkpointPos = { x: c.x, y: .3 }; Sfx.pickup(); }
  for (const k of pickups) if (!k.got && Math.abs(k.x - p.x) < .6 + .4 && k.y > p.y - .6 && k.y < p.y + p.h + .6) {
    k.got = true; Sfx.pickup(); score += 50;
    if (k.kind === 'health') p.hp = Math.min(p.maxHp, p.hp + 40);
    else if (k.kind === 'ammo') p.reserve[p.weapon] = Math.min(WEAPONS[p.weapon].maxReserve, p.reserve[p.weapon] + 60);
    else p.grenades = Math.min(9, p.grenades + 3);
  }
  pickups = pickups.filter(k => !k.got);
  if (Math.abs(p.x - 218) < 1 + .4 && boss.dead && state === 'play') { state = 'won'; saveBest(); }
}
function equip(i) { const p = player; p.weapon = (i + WEAPONS.length) % WEAPONS.length; p.reloading = 0; Sfx.click(); }
function reload() { const p = player, w = WEAPONS[p.weapon]; if (p.reloading > 0 || p.mag[p.weapon] >= w.magSize || p.reserve[p.weapon] <= 0) return; p.reloading = w.reloadTime; Sfx.reload(); }
function playerGrenade() { const p = player; if (p.grenades <= 0) return; p.grenades--; Sfx.throw(); const gp = gunPivot(p); throwGrenade('player', gp.x + p.aim.x * 1.25, gp.y + p.aim.y * 1.25, p.aim.x * 11, p.aim.y * 11 + 4); }
function playerDied() {
  lives--;
  if (lives <= 0) { state = 'over'; saveBest(); return; }
  respawnTimer = 1.6;
}
function saveBest() { if (score > best) { best = score; try { localStorage.setItem('IronFrontier_HighScore', best); } catch (e) {} } }

// ------------------------------------------------------------------ enemies (EnemyAI.cs)
function updateEnemy(e, dt) {
  if (e.flash > 0) e.flash -= dt;
  if (e.dead) { e.deadT += dt; return; }
  const p = player, ai = e.ai, gp = gunPivot(e);
  const pdead = !p || p.dead;
  const tox = p ? p.x - gp.x : 0, toy = p ? p.y + 1 - gp.y : 0, dist = p ? Math.abs(p.x - e.x) : 999;
  if (pdead) e.state = 'patrol';
  else if (dist < ai.attackRange && Math.abs(toy) < 5) e.state = 'attack';
  else if (dist < ai.detectRange) e.state = ai.holdPosition ? 'attack' : 'chase';
  else if (dist > ai.loseRange) e.state = 'patrol';
  let vx = 0;
  if (e.state === 'patrol') { if (e.x > e.startX + ai.patrolRadius) e.dir = -1; else if (e.x < e.startX - ai.patrolRadius) e.dir = 1; vx = ai.patrolRadius > 0 ? e.dir * ai.patrolSpeed : 0; e.flip = e.dir < 0; e.aim = { x: e.dir, y: 0 }; }
  else if (e.state === 'chase') { e.dir = Math.sign(p.x - e.x) || 1; vx = e.dir * ai.chaseSpeed; e.flip = e.dir < 0; e.aim = { x: e.dir, y: 0 }; }
  else {
    const l = Math.hypot(tox, toy) || 1; e.aim = { x: tox / l, y: toy / l }; e.flip = tox < 0;
    if (e.burst === 0 && now >= e.nextShot) { e.burst = ai.burstCount; e.burstT = 0; }
    if (ai.grenadeInterval > 0 && now >= e.nextGrenade) { e.nextGrenade = now + ai.grenadeInterval; const dx = p.x - e.x; throwGrenade('enemy', gp.x + e.aim.x * 1.25 * e.T.scale, gp.y + e.aim.y * 1.25 * e.T.scale, Math.max(-9, Math.min(9, dx * .9)), 7); }
  }
  if (e.burst > 0) {
    e.burstT -= dt;
    if (e.state !== 'attack') e.burst = 0;
    else if (e.burstT <= 0) {
      const m = { x: gp.x + e.aim.x * 1.25 * e.T.scale, y: gp.y + e.aim.y * 1.25 * e.T.scale };
      let dx = p.x - m.x, dy = p.y + 1 - m.y; const a = Math.atan2(dy, dx) + (Math.random() * 2 - 1) * ai.accuracy * Math.PI / 180;
      fireBullet('enemy', m.x, m.y, Math.cos(a), Math.sin(a), ai.bulletSpeed, ai.bulletDamage, ai.attackRange + 8); Sfx.shoot_enemy();
      e.burst--; e.burstT = ai.burstDelay;
      if (e.burst === 0) e.nextShot = now + ai.fireInterval * (.8 + Math.random() * .4);
    }
  }
  e.vx = vx; e.vy -= G * 3 * dt; moveActor(e, dt);
  if (e.y < -11) { e.dead = true; e.deadT = 99; }
  e.anim = Math.abs(vx) > .1 ? 'run' : 'idle';
}

// ------------------------------------------------------------------ main update
function update(dt) {
  if (state === 'title') { if (mouseDown || down('enter', ' ')) newGame(); return; }
  if (state === 'over' || state === 'won') { endTimer += dt; if (endTimer > 1 && (mouseDown || down('enter', 'r'))) newGame(); return; }
  if (down('escape', 'p')) state = state === 'paused' ? 'play' : 'paused';
  if (state === 'paused') { if (down('r')) newGame(); return; }
  now += dt;
  updatePlayer(dt);
  if (respawnTimer > 0) { respawnTimer -= dt; if (respawnTimer <= 0) spawnPlayer(checkpointPos); }
  for (const e of actors) updateEnemy(e, dt);
  actors = actors.filter(e => !(e.dead && e.deadT > 3));
  // ambush spawner
  if (player && !spawner.active && Math.abs(player.x - spawner.x) < spawner.trigger) spawner.active = true;
  if (spawner.active && spawner.spawned < spawner.count) { spawner.t -= dt; if (spawner.t <= 0) { spawner.t = spawner.interval; spawner.spawned++; enemy('soldier', spawner.x, spawner.y); } }
  // bullets
  for (const b of bullets) {
    const step = b.speed * dt; b.x += b.dx * step; b.y += b.dy * step; b.trav += step;
    if (b.trav > b.range) { b.dead = true; continue; }
    const pt = { l: b.x - .22, r: b.x + .22, b: b.y - .1, t: b.y + .1 };
    for (const s of solids) { if (s.dead) continue; if (over(pt, sbox(s))) { if (s.team === 'neutral' && s.team !== b.team) damage(s, b.dmg); b.dead = true; break; } }
    if (b.dead) continue;
    const targets = b.team === 'player' ? actors : (player && !player.dead ? [player] : []);
    for (const t of targets) { if (t.dead) continue; if (over(pt, box(t))) { damage(t, b.dmg); b.dead = true; break; } }
  }
  bullets = bullets.filter(b => !b.dead);
  // grenades (fuse 1.6 s, radius 2.6, damage 70)
  for (const g of grenades) {
    g.t += dt; g.vy -= G * 3 * dt; g.rot += Math.PI * 2 * dt;
    g.x += g.vx * dt; for (const s of solids) { if (!s.dead && over({ l: g.x - .2, r: g.x + .2, b: g.y - .2, t: g.y + .2 }, sbox(s))) { g.x -= g.vx * dt; g.vx *= -.35; break; } }
    g.y += g.vy * dt; for (const s of solids) { if (!s.dead && over({ l: g.x - .2, r: g.x + .2, b: g.y - .2, t: g.y + .2 }, sbox(s))) { g.y -= g.vy * dt; g.vy *= -.35; g.vx *= .7; break; } }
    if (g.t >= 1.6) { g.dead = true; explode(g.x, g.y, 2.6, 70, g.team); }
  }
  grenades = grenades.filter(g => !g.dead);
  solids = solids.filter(s => !s.dead);
  for (const b of booms) b.t += dt; booms = booms.filter(b => b.t < 5 / 14);
  for (const s of solids) if (s.flash > 0) s.flash -= dt;
  // camera (CameraController.cs)
  const tgt = player || { x: checkpointPos.x, y: 0 };
  const want = Math.max(0, Math.min(208, tgt.x + (mouseX > VW / 2 ? 2 : -2)));
  cam.x += (want - cam.x) * (1 - Math.exp(-6 * dt)); cam.y += (Math.max(3.5, tgt.y + 1.5) - cam.y) * (1 - Math.exp(-6 * dt));
  if (shake.t > 0) shake.t -= dt;
  // snow
  if (snow.length < 300) for (let i = 0; i < 2; i++) snow.push({ x: cam.x + (Math.random() * 2 - 1) * 14, y: cam.y + 7, vx: (Math.random() - .5) * .5, vy: -.5 - Math.random() * .5 });
  for (const f of snow) { f.vy -= G * .15 * dt * .3; f.x += f.vx * dt; f.y += f.vy * dt; } snow = snow.filter(f => f.y > cam.y - 7);
  for (const k of pickups) k.y = k.sy + Math.sin(now * 3) * .1;
}

// ------------------------------------------------------------------ render
let shx = 0, shy = 0;
const X = x => (x - cam.x) * PPU + VW / 2 + shx, Y = y => VH / 2 - (y - cam.y) * PPU + shy;
function draw(name, x, y, opts = {}) {   // x,y world; pivot default centre
  const img = opts.tint ? tinted(name, opts.tint) : IMG[name]; if (!img || !img.width) return;
  const s = opts.scale || 1, w = img.width / 16 * s, h = img.height / 16 * s, px = opts.px ?? .5, py = opts.py ?? .5;
  ctx.save(); ctx.translate(X(x), Y(y)); if (opts.rot) ctx.rotate(-opts.rot); if (opts.flipX) ctx.scale(-1, 1); if (opts.flipY) ctx.scale(1, -1); if (opts.alpha != null) ctx.globalAlpha = opts.alpha;
  ctx.drawImage(img, -px * w * PPU, -(1 - py) * h * PPU, w * PPU, h * PPU); ctx.restore();
}
function tile(name, x0, x1, yTop, rows) { const img = IMG[name]; for (let r = 0; r < rows; r++) for (let x = Math.max(x0, Math.floor(cam.x - HALF - 1)); x < Math.min(x1, cam.x + HALF + 1); x++) ctx.drawImage(img, X(x), Y(yTop - r), PPU + 1, PPU + 1); }
function frameOf(a, art) {
  const A = { idle: [2, 2], run: [4, 10], jump: [1, 1], crouch: [1, 1], death: [3, 7] };
  if (a.dead) return `${art}_death_${Math.min(2, Math.floor(a.deadT * 7))}`;
  const [n, fps] = A[a.anim]; return `${art}_${a.anim}_${Math.floor(now * fps) % n}`;
}
function drawSoldier(a, folder, art, gun) {
  const sc = a.T ? a.T.scale : 1, tint = a.flash > 0 ? [1, .3, .3] : (a.T && a.T.tint);
  if (a.team === 'player' && a.invul > 0 && !a.dead && Math.floor(now / .08) % 2) return;
  draw(`${folder}/${frameOf(a, art)}`, a.x, a.y, { px: .5, py: 0, scale: sc, flipX: a.flip, tint });
  if (a.dead) return;
  const gp = gunPivot(a), ang = Math.atan2(a.aim.y, a.aim.x);
  draw(gun, gp.x + a.aim.x * .1 * sc, gp.y + a.aim.y * .1 * sc, { px: 0, py: .5, scale: sc, rot: ang, flipY: a.aim.x < 0 });
  if (a.flashT > 0) draw('Effects/muzzle_flash', gp.x + a.aim.x * 1.55, gp.y + a.aim.y * 1.55, { rot: ang });
}
function text(t, x, y, size, align = 'left', color = '#fff') { ctx.font = `bold ${size}px system-ui,sans-serif`; ctx.textAlign = align; ctx.lineWidth = 4; ctx.strokeStyle = 'rgba(0,0,0,.8)'; ctx.strokeText(t, x, y); ctx.fillStyle = color; ctx.fillText(t, x, y); }
function render() {
  if (loaded < names.length) { ctx.fillStyle = '#111'; ctx.fillRect(0, 0, VW, VH); text('Loading...', VW / 2, VH / 2, 28, 'center'); return; }
  ctx.imageSmoothingEnabled = false;
  if (state === 'title') return drawTitle();
  shx = shake.t > 0 ? (Math.random() * 2 - 1) * shake.m * PPU : 0; shy = shake.t > 0 ? (Math.random() * 2 - 1) * shake.m * PPU : 0;
  ctx.drawImage(IMG['Environments/sky'], 0, 0, VW, VH);
  // parallax far ruins (factor 0.7, 8-unit tiles)
  const fx = cam.x - ((cam.x * .3) % 8); ctx.globalAlpha = .9;
  for (let i = -3; i < 6; i++) draw('Environments/far_ruins', fx + i * 8 - 4 * 8 / 8 + 0, 3.3);
  ctx.globalAlpha = 1;
  for (const b of deco.buildings) draw('Environments/building', b.x, -.2, { px: .5, py: 0, scale: b.s, tint: [.85, .88, .95] });
  for (const t of deco.trees) draw('Environments/tree', t, -.1, { px: .5, py: 0, scale: 1.6 });
  // ground and platforms
  for (const s of solids) {
    if (s.segment) { const a = s.x - s.w / 2, b = s.x + s.w / 2; tile('Environments/ground_top', a, b, 0, 1); tile('Environments/ground_fill', a, b, -1, 3); }
    else if (s.platform) { const a = s.x - s.w / 2; for (let x = a; x < a + s.w; x++) ctx.drawImage(IMG['Environments/platform'], X(x), Y(s.y + .375 + .125), PPU + 1, PPU + 1); }
    else if (s.img) draw(s.img, s.x, s.y - s.h / 2, { px: .5, py: 0, tint: s.flash > 0 ? [1, .5, .5] : null });
  }
  for (const c of checkpoints) draw('Environments/checkpoint', c.x, 0, { px: .5, py: 0, tint: c.used ? [.5, 1, .5] : null });
  draw('UI/go_arrow', 218, 1.5, { scale: 1.5, alpha: boss && boss.dead ? 1 : .35 });
  for (const k of pickups) draw('Environments/pickup_' + k.kind, k.x, k.y);
  for (const e of actors) drawSoldier(e, 'Enemies', e.T.art, e.T.gun);
  if (player) drawSoldier(player, 'Characters', 'player', WEAPONS[player.weapon].sprite);
  for (const b of bullets) draw(b.team === 'player' ? 'Weapons/bullet_player' : 'Weapons/bullet_enemy', b.x, b.y, { rot: Math.atan2(b.dy, b.dx) });
  for (const g of grenades) draw('Weapons/grenade', g.x, g.y, { rot: g.rot });
  for (const b of booms) draw('Effects/explosion_' + Math.min(4, Math.floor(b.t * 14)), b.x, b.y, { scale: b.s });
  ctx.fillStyle = '#fff'; for (const f of snow) ctx.fillRect(X(f.x), Y(f.y), 3, 3);
  drawHud();
}
function drawHud() {
  const p = player;
  ctx.fillStyle = 'rgba(0,0,0,.45)'; ctx.fillRect(14, 14, 380, 92);
  ctx.drawImage(IMG['UI/portrait'], 22, 22, 76, 76);
  const hp = p ? p.hp / p.maxHp : 0; ctx.fillStyle = '#300'; ctx.fillRect(110, 28, 270, 18); ctx.fillStyle = hp > .3 ? '#3ad16b' : '#e8402a'; ctx.fillRect(110, 28, 270 * hp, 18);
  ctx.textBaseline = 'alphabetic'; text('LIVES x' + Math.max(0, lives), 110, 72, 18); text('SCORE ' + score, 110, 96, 18);
  if (p) {
    const w = WEAPONS[p.weapon];
    ctx.fillStyle = 'rgba(0,0,0,.45)'; ctx.fillRect(VW - 330, 14, 316, 92);
    text(w.name, VW - 24, 42, 20, 'right'); text(p.reloading > 0 ? 'RELOADING...' : `${p.mag[p.weapon]} / ${p.reserve[p.weapon]}`, VW - 24, 70, 20, 'right', p.mag[p.weapon] === 0 ? '#ff7a6b' : '#fff'); text('GRENADES x' + p.grenades, VW - 24, 96, 18, 'right');
  }
  if (boss && !boss.dead && player && Math.abs(player.x - boss.x) < 20) { ctx.fillStyle = 'rgba(0,0,0,.5)'; ctx.fillRect(VW / 2 - 260, VH - 56, 520, 34); ctx.fillStyle = '#e8402a'; ctx.fillRect(VW / 2 - 254, VH - 50, 508 * boss.hp / boss.maxHp, 22); text('COMMANDER', VW / 2, VH - 64, 18, 'center'); }
  if (state === 'paused') overlay('PAUSED', 'Esc to resume  ·  R to restart');
  if (state === 'over') overlay('GAME OVER', `Score ${score}  ·  Best ${best}  ·  Click or Enter to retry`);
  if (state === 'won') overlay('MISSION COMPLETE', `Score ${score}  ·  Best ${best}  ·  Click or Enter to play again`);
}
function overlay(a, b) { ctx.fillStyle = 'rgba(0,0,0,.55)'; ctx.fillRect(0, 0, VW, VH); ctx.textBaseline = 'middle'; text(a, VW / 2, VH / 2 - 30, 60, 'center'); text(b, VW / 2, VH / 2 + 34, 22, 'center'); ctx.textBaseline = 'alphabetic'; }
function drawTitle() {
  ctx.fillStyle = 'rgb(25,31,51)'; ctx.fillRect(0, 0, VW, VH);
  ctx.drawImage(IMG['Environments/far_ruins'], 0, VH - 360, VW, 360);
  ctx.drawImage(IMG['UI/portrait'], VW / 2 - 64, 110, 128, 128);
  ctx.textBaseline = 'middle'; text('IRON FRONTIER', VW / 2, 300, 72, 'center'); text('Level 1: Snow Base', VW / 2, 360, 26, 'center', '#c9d6ea');
  text(Math.floor(performance.now() / 500) % 2 ? 'Click or press Enter to start' : '', VW / 2, 450, 26, 'center');
  text('A/D move · Space jump · S crouch · Mouse aim & shoot · G grenade · R reload · Q/E weapon · Esc pause', VW / 2, 640, 18, 'center', '#c9d6ea');
  if (best) text('Best score: ' + best, VW / 2, 520, 20, 'center', '#ffd166'); ctx.textBaseline = 'alphabetic';
}

let last = performance.now();
function loop(t) { const dt = Math.min(1 / 30, (t - last) / 1000); last = t; update(dt / 2); pressed.clear(); mouseDown = false; update(dt / 2); render(); requestAnimationFrame(loop); }
requestAnimationFrame(loop);
})();
