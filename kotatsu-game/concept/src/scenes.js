import * as THREE from 'three';

const W = 1280, H = 720;
const SCENE = Number(new URLSearchParams(location.search).get('s') || 1);

const renderer = new THREE.WebGLRenderer({ antialias: true, preserveDrawingBuffer: true });
renderer.setPixelRatio(window.devicePixelRatio);
renderer.setSize(W, H);
renderer.shadowMap.enabled = true;
renderer.shadowMap.type = THREE.PCFSoftShadowMap;
document.body.prepend(renderer.domElement);

const scene = new THREE.Scene();
const camera = new THREE.PerspectiveCamera(40, W / H, 0.1, 2000);

let seed = 7;
const rnd = (a = 0, b = 1) => { seed = (seed * 16807) % 2147483647; return a + (b - a) * ((seed - 1) / 2147483646); };
const pick = arr => arr[Math.floor(rnd() * arr.length)];

const matCache = {};
const M = c => matCache[c] ??= new THREE.MeshLambertMaterial({ color: c, flatShading: true });
function mesh(geo, c, x = 0, y = 0, z = 0, p = scene) {
  const m = new THREE.Mesh(geo, typeof c === 'string' || typeof c === 'number' ? M(c) : c);
  m.position.set(x, y, z); m.castShadow = true; m.receiveShadow = true; p.add(m); return m;
}
// box whose bottom sits at y
const box = (w, h, d, c, x, y, z, p) => mesh(new THREE.BoxGeometry(w, h, d), c, x, y + h / 2, z, p);
const ball = (r, c, x, y, z, p, det = 0) => mesh(new THREE.IcosahedronGeometry(r, det), c, x, y, z, p);
const cyl = (rt, rb, h, seg, c, x, y, z, p) => mesh(new THREE.CylinderGeometry(rt, rb, h, seg), c, x, y + h / 2, z, p);
const group = (x = 0, y = 0, z = 0, p = scene) => { const g = new THREE.Group(); g.position.set(x, y, z); p.add(g); return g; };

function lights({ sky = '#cfe6ff', ground = '#8a7a60', sun = [8, 14, 6], range = 14, intensity = 2.2, hemi = 1.3 } = {}) {
  scene.add(new THREE.HemisphereLight(sky, ground, hemi));
  const d = new THREE.DirectionalLight('#fff4e0', intensity);
  d.position.set(...sun); d.castShadow = true;
  d.shadow.mapSize.set(2048, 2048);
  Object.assign(d.shadow.camera, { left: -range, right: range, top: range, bottom: -range, near: 0.5, far: range * 6 });
  d.shadow.bias = -0.0005;
  scene.add(d);
}

// ---------- characters & props ----------
function kotatsu(s = 1, x = 0, z = 0, { spin = 0.3, tilt = 0.06, futon = '#d63a2f', stripe = '#a82a22' } = {}) {
  const g = group(x, 0, z); g.scale.setScalar(s);
  g.rotation.z = tilt; g.rotation.x = -tilt * 0.6;
  const k = group(0, 0, 0, g); k.rotation.y = spin;
  const sk = mesh(new THREE.CylinderGeometry(0.8, 1.18, 0.42, 4), futon, 0, 0.21, 0, k); sk.rotation.y = Math.PI / 4;
  const st = mesh(new THREE.CylinderGeometry(1.0, 1.0, 0.06, 4), stripe, 0, 0.2, 0, k); st.rotation.y = Math.PI / 4;
  const bd = mesh(new THREE.CylinderGeometry(0.82, 0.82, 0.05, 4), '#f3e3c3', 0, 0.42, 0, k); bd.rotation.y = Math.PI / 4;
  box(1.28, 0.07, 1.28, '#9a6433', 0, 0.44, 0, k);
  cyl(0.2, 0.15, 0.07, 8, '#b5874e', 0.1, 0.51, 0.05, k);
  ball(0.085, '#ff9a1f', 0.04, 0.63, 0.02, k, 1); ball(0.085, '#ff9a1f', 0.18, 0.63, 0.06, k, 1); ball(0.085, '#ff8a10', 0.1, 0.7, 0.12, k, 1);
  cyl(0.06, 0.05, 0.11, 7, '#3d6b55', -0.32, 0.51, -0.25, k); // 湯呑み
  return { g, k };
}

function spinFX(cx, cz, s, n = 6, { y0 = 0.08, y1 = 0.55, op = 0.75, color = '#ffffff' } = {}) {
  const mat = new THREE.MeshBasicMaterial({ color, transparent: true, opacity: op });
  for (let i = 0; i < n; i++) {
    const R = s * (1.05 + rnd(0, 0.45));
    const t = new THREE.Mesh(new THREE.TorusGeometry(R, 0.022 * s, 3, 32, rnd(1.6, 3.2)), mat);
    t.rotation.x = Math.PI / 2 + rnd(-0.08, 0.08); t.rotation.z = rnd(0, 6.28);
    t.position.set(cx, s * rnd(y0, y1), cz); scene.add(t);
  }
  for (let i = 0; i < n * 2; i++) {
    const a = rnd(0, 6.28), r = s * rnd(1.0, 1.5);
    ball(s * rnd(0.05, 0.13), pick(['#e8e1d2', '#d8cdb8', '#f4efe6']), cx + Math.cos(a) * r, s * rnd(0.03, 0.15), cz + Math.sin(a) * r);
  }
}

function trail(points, r = 0.03, op = 0.6) {
  const curve = new THREE.CatmullRomCurve3(points.map(p => new THREE.Vector3(...p)));
  const m = new THREE.Mesh(new THREE.TubeGeometry(curve, 40, r, 4), new THREE.MeshBasicMaterial({ color: '#fff', transparent: true, opacity: op }));
  scene.add(m); return m;
}

function star(x, y, z, size = 0.6, color = '#ffe14f') {
  const sh = new THREE.Shape();
  for (let i = 0; i < 16; i++) {
    const r = i % 2 ? size * 0.45 : size, a = i / 16 * Math.PI * 2;
    i ? sh.lineTo(Math.cos(a) * r, Math.sin(a) * r) : sh.moveTo(Math.cos(a) * r, Math.sin(a) * r);
  }
  const m = new THREE.Mesh(new THREE.ShapeGeometry(sh), new THREE.MeshBasicMaterial({ color, side: THREE.DoubleSide }));
  m.position.set(x, y, z); m.userData.billboard = true; scene.add(m); return m;
}

function person({ shirt = '#4a7bd0', pants = '#33384a', skin = '#f2c9a0', hair = '#2b2018', pose = 'stand', x = 0, y = 0, z = 0, ry = 0, s = 1, p = scene, kind = 'normal', item = null } = {}) {
  const g = group(x, y, z, p); g.rotation.y = ry; g.scale.setScalar(s);
  const legs = [];
  for (const sx of [-0.09, 0.09]) {
    const lg = group(sx, 0.7, 0, g); legs.push(lg);
    box(0.15, 0.7, 0.17, pants, 0, -0.7, 0, lg);
    box(0.16, 0.08, 0.24, '#222', 0, -0.7, 0.03, lg);
  }
  if (kind === 'mom') {
    mesh(new THREE.CylinderGeometry(0.22, 0.33, 0.5, 6), pants, 0, 0.62, 0, g);
    box(0.44, 0.5, 0.26, shirt, 0, 0.7, 0, g);
    box(0.34, 0.62, 0.04, '#fafafa', 0, 0.45, 0.15, g); // エプロン
  } else {
    box(0.44, 0.56, 0.26, shirt, 0, 0.68, 0, g);
    if (kind === 'police') box(0.46, 0.06, 0.28, '#f2f2f2', 0, 0.7, 0, g);
  }
  box(0.34, 0.34, 0.32, skin, 0, 1.25, 0, g);
  box(0.05, 0.07, 0.02, '#111', -0.07, 1.42, 0.165, g); box(0.05, 0.07, 0.02, '#111', 0.07, 1.42, 0.165, g);
  if (pose === 'panic' || pose === 'fly') box(0.1, 0.09, 0.02, '#7a1f1f', 0, 1.3, 0.165, g);
  if (kind === 'police') {
    cyl(0.2, 0.19, 0.13, 8, '#1e2a55', 0, 1.58, 0, g);
    box(0.3, 0.03, 0.14, '#111', 0, 1.58, 0.2, g);
    box(0.06, 0.06, 0.02, '#e8c34a', 0, 1.63, 0.2, g);
  } else if (kind === 'mom') {
    for (let i = 0; i < 9; i++) ball(0.11, hair, rnd(-0.16, 0.16), 1.6 + rnd(-0.02, 0.08), rnd(-0.17, 0.1), g);
  } else {
    box(0.36, 0.1, 0.34, hair, 0, 1.58, -0.01, g); box(0.36, 0.26, 0.08, hair, 0, 1.34, -0.15, g);
  }
  const arms = [];
  for (const sx of [-1, 1]) {
    const ag = group(sx * 0.28, 1.22, 0, g); arms.push(ag);
    box(0.12, 0.5, 0.14, shirt, 0, -0.5, 0, ag);
    box(0.11, 0.1, 0.12, skin, 0, -0.6, 0, ag);
  }
  if (pose === 'panic' || pose === 'fly') { arms[0].rotation.z = -2.6; arms[1].rotation.z = 2.5; }
  if (pose === 'run' || pose === 'fly') {
    legs[0].rotation.x = 0.6; legs[1].rotation.x = -0.6;
    if (pose === 'run') { arms[0].rotation.x = -0.8; arms[1].rotation.x = 0.8; }
  }
  if (pose === 'raise') { arms[1].rotation.x = -2.8; arms[0].rotation.x = 0.5; }
  if (pose === 'sit') { legs[0].rotation.x = -1.5; legs[1].rotation.x = -1.5; g.position.y += 0; }
  if (item) {
    const it = group(0, -0.62, 0.05, arms[1]);
    if (item === 'pan') { box(0.04, 0.35, 0.04, '#222', 0, -0.3, 0, it); const pan = cyl(0.2, 0.17, 0.05, 10, '#2b2b2b', 0, -0.32, 0, it); pan.rotation.x = Math.PI / 2; pan.position.set(0, -0.48, 0); }
    if (item === 'ladle') { box(0.03, 0.4, 0.03, '#c9c9c9', 0, -0.4, 0, it); ball(0.09, '#c9c9c9', 0, -0.44, 0, it); }
    if (item === 'baton') box(0.05, 0.45, 0.05, '#111', 0, -0.45, 0.05, it);
  }
  return g;
}

function legsSticking(parent, x, z, ry, s = 1, sock = '#ffffff', pants = '#33384a') {
  const g = group(x, 0.12 * s, z, parent); g.rotation.y = ry; g.scale.setScalar(s);
  for (const sx of [-0.1, 0.1]) {
    const l = box(0.15, 0.15, 0.6, pants, sx, 0, 0.3, g); l.rotation.x = rnd(-0.3, 0.1);
    box(0.16, 0.16, 0.18, sock, sx, 0, 0.66, g);
  }
  return g;
}

function cat(x, z, ry = 0, s = 1, c = '#e0913a', p = scene) {
  const g = group(x, 0, z, p); g.rotation.y = ry; g.scale.setScalar(s);
  box(0.5, 0.25, 0.22, c, 0, 0.15, 0, g); box(0.24, 0.22, 0.22, c, 0.32, 0.3, 0, g);
  box(0.06, 0.08, 0.05, c, 0.27, 0.52, -0.07, g); box(0.06, 0.08, 0.05, c, 0.27, 0.52, 0.07, g);
  for (const [lx, lz] of [[-0.2, -0.08], [-0.2, 0.08], [0.18, -0.08], [0.18, 0.08]]) box(0.06, 0.15, 0.06, c, lx, 0, lz, g);
  const t = box(0.05, 0.05, 0.38, c, -0.28, 0.35, 0, g); t.rotation.x = 0.0; t.rotation.y = Math.PI / 2; t.rotation.z = 0.8;
  return g;
}

function zabuton(x, y, z, c = '#7b3a8c', rot = [0, 0, 0]) { const m = box(0.7, 0.1, 0.7, c, x, y, z); m.rotation.set(...rot); return m; }

function tv(x, y, z, ry = 0, p = scene) {
  const g = group(x, y, z, p); g.rotation.y = ry;
  box(0.2, 0.05, 0.2, '#222', 0, 0, 0, g); box(0.06, 0.15, 0.06, '#222', 0, 0.05, 0, g);
  box(1.3, 0.78, 0.08, '#1b1b1b', 0, 0.18, 0, g);
  box(1.2, 0.68, 0.01, '#3f6fa3', 0, 0.23, 0.045, g);
  return g;
}

function house(x, z, { w = 6, d = 5, h = 3, wall = '#efe4cf', roof = '#4d5a75', ry = 0 } = {}) {
  const g = group(x, 0, z); g.rotation.y = ry;
  box(w, h, d, wall, 0, 0, 0, g);
  const r = mesh(new THREE.ConeGeometry(Math.max(w, d) * 0.78, h * 0.6, 4), roof, 0, h + h * 0.3, 0, g);
  r.rotation.y = Math.PI / 4; r.scale.set(w / Math.max(w, d), 1, d / Math.max(w, d));
  for (const sx of [-w / 4, w / 4]) { box(1, 1, 0.05, '#9cc7e6', sx, h * 0.45, d / 2, g); box(1.1, 0.08, 0.1, '#fff', sx, h * 0.45 - 0.05, d / 2, g); }
  box(0.9, 1.8, 0.05, '#7a4e2b', 0, 0, d / 2, g);
  return g;
}

function tree(x, z, s = 1) {
  const g = group(x, 0, z); g.scale.setScalar(s);
  cyl(0.12, 0.16, 1, 5, '#7a5230', 0, 0, 0, g);
  mesh(new THREE.ConeGeometry(0.8, 1.6, 6), '#3f8f45', 0, 1.6, 0, g);
  mesh(new THREE.ConeGeometry(0.6, 1.2, 6), '#4ea353', 0, 2.3, 0, g);
  return g;
}

function car(x, z, ry = 0, { body = '#e5e5e5', s = 1, police = false } = {}) {
  const g = group(x, 0, z); g.rotation.y = ry; g.scale.setScalar(s);
  box(1.8, 0.55, 3.6, body, 0, 0.3, 0, g);
  if (police) { box(1.82, 0.3, 3.62, '#111', 0, 0.3, 0, g); box(1.84, 0.08, 1.2, '#fff', 0, 0.62, 0.3, g); }
  box(1.5, 0.5, 1.8, police ? '#f4f4f4' : body, 0, 0.85, -0.2, g);
  box(1.52, 0.36, 1.6, '#2c3e50', 0, 0.92, -0.2, g);
  if (police) {
    box(1.2, 0.14, 0.3, '#333', 0, 1.35, -0.2, g);
    const red = new THREE.MeshBasicMaterial({ color: '#ff2a2a' });
    mesh(new THREE.BoxGeometry(0.5, 0.18, 0.28), red, -0.32, 1.58, -0.2, g);
    mesh(new THREE.BoxGeometry(0.5, 0.18, 0.28), red, 0.32, 1.58, -0.2, g);
    const glow = new THREE.PointLight('#ff3030', 6, 6); glow.position.set(0, 1.9, -0.2); g.add(glow);
  }
  for (const [wx, wz] of [[-0.9, 1.1], [0.9, 1.1], [-0.9, -1.1], [0.9, -1.1]]) {
    const w = mesh(new THREE.CylinderGeometry(0.33, 0.33, 0.25, 8), '#222', wx, 0.33, wz, g); w.rotation.z = Math.PI / 2;
  }
  return g;
}

function pole(x, z, h = 7) { cyl(0.12, 0.15, h, 6, '#9a958a', x, 0, z); box(1.4, 0.1, 0.1, '#6d6a63', x, h - 0.6, z); }

function cloud(x, y, z, s = 1) {
  const g = group(x, y, z); g.scale.setScalar(s);
  for (let i = 0; i < 5; i++) { const b = ball(rnd(0.8, 1.4), '#ffffff', rnd(-1.6, 1.6), rnd(-0.2, 0.4), rnd(-0.6, 0.6), g); b.castShadow = false; }
}

// ---------- HUD ----------
const hudEl = document.getElementById('hud');
const TICKS = [[300, 'ふすま'], [800, '壁'], [1500, '塀'], [3000, '警察・おかん'], [8000, 'ビル']];
const frac = v => Math.min(1, Math.sqrt(v / 10000));
function hud({ rpm, level, eaten, last, cap, sub, warn }) {
  const ticks = TICKS.map(([v, n]) => `<b style="left:${frac(v) * 100}%"></b>`).join('');
  const labels = TICKS.map(([v, n]) => `<span class="${rpm >= v ? 'on' : ''}" style="left:${frac(v) * 100}%">${n}</span>`).join('');
  hudEl.insertAdjacentHTML('beforeend', `
    <div class="rpm"><div class="t">コタツ回転数</div>
      <div class="v">${rpm.toLocaleString()}<small>RPM</small></div>
      <div class="bar"><i style="width:${frac(rpm) * 100}%"></i>${ticks}</div>
      <div class="ticks">${labels}</div>
      <span class="lvl">${level}</span></div>
    <div class="eat"><div class="t">呑みこんだ数</div><div class="v">${eaten.toLocaleString()}</div><div class="last">${last}</div></div>
    <div class="cap">${cap}<small>${sub}</small></div>
    ${warn ? `<div class="warn">${warn}</div>` : ''}`);
}
const pops = [];
const pop = (text, cls, x, y, z) => pops.push({ text, cls, v: new THREE.Vector3(x, y, z) });

// ---------- shared room ----------
function room({ mess = false } = {}) {
  scene.background = new THREE.Color('#2a2438');
  box(11, 0.4, 11, '#5a4630', 0, -0.4, 0);
  for (let i = 0; i < 6; i++) for (let j = 0; j < 6; j++) {
    const horiz = (i + j) % 2 === 0;
    const w = horiz ? 1.76 : 0.86, d = horiz ? 0.86 : 1.76;
    for (let k = 0; k < 2; k++) {
      const ox = horiz ? 0 : (k ? 0.45 : -0.45), oz = horiz ? (k ? 0.45 : -0.45) : 0;
      box(w, 0.04, d, (i * 7 + j * 3 + k) % 3 ? '#cfc57c' : '#c4bb70', -4.5 + i * 1.8 + 0.4 + ox, 0, -4.5 + j * 1.8 + 0.4 + oz);
    }
  }
  // back wall + left wall
  box(11, 3.4, 0.25, '#efe4cf', 0, 0, -5.5); box(11, 0.15, 0.3, '#6b4a2b', 0, 0, -5.45);
  box(0.25, 3.4, 11, '#e9dcc4', -5.5, 0, 0); box(0.3, 0.15, 11, '#6b4a2b', -5.45, 0, 0);
  for (const px of [-5.4, -1.8, 1.8, 5.4]) box(0.22, 3.4, 0.3, '#8a5f36', px, 0, -5.4);
  // shoji window on left wall
  box(0.1, 1.6, 3.6, '#fbf8ef', -5.33, 1.1, 0.5);
  for (let i = 0; i <= 6; i++) box(0.12, 1.6, 0.05, '#a07446', -5.3, 1.1, 0.5 - 1.8 + i * 0.6);
  for (let i = 0; i <= 4; i++) box(0.12, 0.05, 3.6, '#a07446', -5.3, 1.1 + i * 0.4, 0.5);
  // clock & calendar
  const ck = mesh(new THREE.CylinderGeometry(0.35, 0.35, 0.08, 12), '#f8f4e8', 3.5, 2.6, -5.35); ck.rotation.x = Math.PI / 2;
  box(0.6, 0.8, 0.03, '#ffffff', -3.4, 1.4, -5.36); box(0.6, 0.18, 0.04, '#d33', -3.4, 2.0, -5.35);
  // tansu
  box(1.6, 1.6, 0.6, '#8b5a2b', 3.8, 0, -5.0);
  for (let i = 0; i < 4; i++) box(1.5, 0.02, 0.62, '#5c3a19', 3.8, 0.35 + i * 0.36, -5.0);
  // plant
  cyl(0.25, 0.2, 0.45, 7, '#b65a3a', 4.7, 0, -3.6); mesh(new THREE.ConeGeometry(0.45, 1.2, 6), '#3f8f45', 4.7, 1.0, -3.6);
  // shelf + books
  box(1.4, 1.1, 0.4, '#a87a4a', -4.9, 0, -3.2).rotation.y = Math.PI / 2;
  if (!mess) for (let i = 0; i < 6; i++) box(0.3, 0.35, 0.18, pick(['#c0392b', '#2980b9', '#27ae60', '#f1c40f', '#8e44ad']), -4.9, 1.1, -3.7 + i * 0.2);
  // tv stand
  box(2.2, 0.5, 0.6, '#6b4a2b', 0, 0, -5.0);
}

// ---------- scenes ----------
function scene1() {
  room();
  lights({ sun: [6, 12, 8], range: 9 });
  const lamp = new THREE.PointLight('#ffd28a', 18, 14); lamp.position.set(0, 4, 0); scene.add(lamp);
  tv(0, 0.5, -5.0);
  kotatsu(1.25, 0, 0, { spin: 0.55 });
  spinFX(0, 0, 1.25, 7);
  zabuton(-1.9, 0.3, 0.6, '#7b3a8c', [0.4, 0.5, 0.2]);
  zabuton(1.6, 0.9, 1.4, '#2f6f8c', [-0.6, 0.2, 0.8]);
  zabuton(0.6, 0.02, -2.2, '#7b3a8c');
  ball(0.09, '#ff9a1f', 1.4, 0.7, -0.8, scene, 1); ball(0.09, '#ff9a1f', -1.2, 1.1, -1.4, scene, 1);
  trail([[-1.8, 0.2, -0.3], [-1.9, 0.3, 0.3], [-1.6, 0.35, 0.9]]);
  trail([[1.0, 0.5, 1.6], [1.5, 0.8, 1.6], [1.9, 1.0, 1.0]]);
  // father on the floor, fell back
  const dad = person({ shirt: '#8c8c8c', pants: '#3a3f52', hair: '#3a3a3a', pose: 'panic', x: -3, z: 1.8, ry: 1.0 });
  dad.rotation.x = -0.35;
  box(0.6, 0.02, 0.45, '#ededed', -2.6, 0.05, 2.5).rotation.y = 0.6; // 新聞
  person({ shirt: '#f2a541', pants: '#2c6fbb', hair: '#3b2414', pose: 'panic', x: 2.4, z: -2.6, ry: -0.6, s: 0.72 });
  person({ shirt: '#a77bca', pants: '#5b4a6b', hair: '#d9d9d9', pose: 'stand', x: 3.4, z: 2.2, ry: -1.1, s: 0.9 });
  cat(-1.6, -2.8, 0.7, 1.2);
  pop('ゴゴゴゴゴ…', 'pop big', -1.2, 0.6, 2.6);
  pop('なにごと！？', 'pop mid', -3.2, 2.3, 1.8);
  pop('こたつが…回ってる', 'pop mid', 3.4, 2.3, 2.2);
  pop('ニャッ', 'pop plus', -1.6, 1.3, -2.8);
  camera.position.set(6.8, 7.4, 8.4); camera.lookAt(0, 0.2, 0.2);
  hud({ rpm: 120, level: 'Lv.1 ぬくぬく', eaten: 0, last: '— まだ何も —', cap: '① 開幕：いきなり回ってる', sub: 'スタート画面なし。一軒家の居間、こたつが急に回り出した瞬間から操作開始' });
}

function scene2() {
  room({ mess: true });
  lights({ sun: [6, 12, 8], range: 9 });
  const lamp = new THREE.PointLight('#ffd28a', 18, 14); lamp.position.set(0, 4, 0); scene.add(lamp);
  const K = kotatsu(1.55, 0.4, 0.4, { spin: 1.1, tilt: 0.1 });
  legsSticking(K.k, 0.0, 0.62, 0.05, 1.0, '#ffffff', '#3a3f52');      // お父さん
  legsSticking(K.k, -0.62, -0.1, -Math.PI / 2 + 0.15, 0.8, '#ff6f91', '#2c6fbb'); // 子ども
  spinFX(0.4, 0.4, 1.55, 9);
  // things being sucked in on a spiral
  const tvg = tv(-2.2, 1.6, -1.8, 0.9); tvg.rotation.z = 0.7; tvg.rotation.x = 0.4;
  trail([[-1.2, 0.6, -4.6], [-2.2, 1.6, -3.0], [-1.8, 1.3, -1.4], [-0.8, 0.8, -0.4]], 0.05);
  const gma = person({ shirt: '#a77bca', pants: '#5b4a6b', hair: '#d9d9d9', pose: 'fly', x: 2.9, y: 0.9, z: -1.2, ry: -1.6, s: 0.9 });
  gma.rotation.z = 1.2;
  trail([[4.6, 0.4, -3.0], [3.9, 1.3, -2.0], [2.9, 1.3, -1.2], [1.8, 0.7, -0.4]], 0.05);
  zabuton(-1.6, 1.2, 1.6, '#7b3a8c', [1.0, 0.4, 0.6]);
  zabuton(2.4, 0.6, -1.4, '#2f6f8c', [0.3, 1.2, 1.2]);
  for (let i = 0; i < 6; i++) box(0.3, 0.35, 0.18, pick(['#c0392b', '#2980b9', '#27ae60', '#f1c40f']), -3.6 + i * 0.35, 0.8 + rnd(0, 1.2), -2.8 + rnd(-0.4, 0.6)).rotation.set(rnd(0, 3), rnd(0, 3), rnd(0, 3));
  for (let i = 0; i < 7; i++) { const a = rnd(0, 6.28); ball(0.09, '#ff9a1f', 0.4 + Math.cos(a) * rnd(1.6, 2.6), rnd(0.3, 1.4), 0.4 + Math.sin(a) * rnd(1.6, 2.6), scene, 1); }
  cat(3.2, -2.8, 2.6, 1.2).rotation.z = 0.5;
  // broken fusuma on right side
  for (let i = 0; i < 5; i++) { const f = box(0.9, 1.6, 0.05, '#f1ead6', 4.2 + rnd(-0.5, 0.5), rnd(0, 0.8), -1 + i * 0.6); f.rotation.set(rnd(-1, 1), rnd(0, 3), rnd(-1.4, 1.4)); }
  pop('+1 おとうさん', 'pop plus', 0.6, 1.3, 2.4);
  pop('+1 テレビ', 'pop plus', -2.4, 2.9, -2.0);
  pop('おばあちゃーん！', 'pop mid', 3.2, 2.6, -1.4);
  pop('ズボボボボ', 'pop big', -2.0, 1.4, 2.4);
  pop('ふすま 破壊！', 'pop red', 4.4, 1.6, 1.6);
  camera.position.set(6.8, 7.4, 8.4); camera.lookAt(0.2, 0.3, 0.2);
  hud({ rpm: 860, level: 'Lv.3 ぐるぐる', eaten: 23, last: '+1 おとうさん', cap: '② 家族も家具も巻きこむ', sub: '人やモノがこたつの中へ。呑むほど回転数が上がり、ふすま→壁と壊せる物が増える' });
}

function street({ houses = true } = {}) {
  scene.background = new THREE.Color('#9fd3f5');
  scene.fog = new THREE.Fog('#9fd3f5', 40, 90);
  box(120, 0.2, 120, '#7fbf5a', 0, -0.2, 0);
  box(120, 0.02, 8, '#5a5a5e', 0, 0, 8);
  for (let i = -12; i < 12; i++) box(2, 0.03, 0.2, '#f2f2f2', i * 5, 0, 8);
  box(120, 0.12, 1.6, '#c9c5bb', 0, 0, 3.4); box(120, 0.12, 1.6, '#c9c5bb', 0, 0, 12.8);
  if (houses) {
    house(-16, -4, { wall: '#f2d9c4', roof: '#8c3b2f' }); house(16, -4, { wall: '#dfe8d0', roof: '#3d5a40' });
    house(-10, 20, { wall: '#e8e0f0', roof: '#4d5a75', ry: Math.PI }); house(4, 20, { wall: '#f5ecc8', roof: '#8c3b2f', ry: Math.PI });
    house(18, 20, { wall: '#d8e4ee', roof: '#5a4630', ry: Math.PI });
    pole(-6, 2.6); pole(10, 2.6); pole(-20, 2.6);
    tree(-12, 1.2, 1.2); tree(12, 0.8, 1.4); tree(22, 1, 1.1);
  }
}

function scene3() {
  street();
  lights({ sun: [10, 18, 12], range: 22 });
  // main house (wall facing +z gets a hole)
  const hx = 0, hz = -4, w = 9, h = 3.6, d = 7;
  box(w, h, 0.3, '#efe4cf', hx, 0, hz - d / 2);
  box(0.3, h, d, '#efe4cf', hx - w / 2, 0, hz); box(0.3, h, d, '#efe4cf', hx + w / 2, 0, hz);
  const r = mesh(new THREE.ConeGeometry(w * 0.78, 2.4, 4), '#4d5a75', hx, h + 1.2, hz); r.rotation.y = Math.PI / 4; r.scale.set(1, 1, d / w);
  const holeX = 0.5, holeW = 3.6, holeH = 2.6;
  const bw = 0.9, bh = 0.6;
  for (let i = 0; i < w / bw; i++) for (let j = 0; j < h / bh; j++) {
    const cx = hx - w / 2 + bw / 2 + i * bw, cy = j * bh;
    const inHole = Math.abs(cx - holeX) < holeW / 2 + rnd(-0.4, 0.3) && cy < holeH + rnd(-0.3, 0.4);
    if (!inHole) box(bw, bh, 0.3, '#efe4cf', cx, cy, hz + d / 2);
  }
  box(1.2, 1, 0.05, '#9cc7e6', -3.2, 1.4, hz + d / 2 + 0.16);
  // flying wall chunks
  for (let i = 0; i < 18; i++) {
    const sd = rnd() < 0.5 ? -1 : 1;
    const c = box(rnd(0.3, 0.9), rnd(0.2, 0.6), 0.3, pick(['#efe4cf', '#e3d6bd', '#c9b994']), holeX + sd * rnd(1.8, 4), rnd(0.5, 4), hz + d / 2 + rnd(0.3, 4));
    c.rotation.set(rnd(0, 3), rnd(0, 3), rnd(0, 3));
  }
  // kotatsu bursting out
  const K = kotatsu(2.0, holeX, 4.6, { spin: 0.4, tilt: 0.12 });
  legsSticking(K.k, 0.5, 0.62, 0.2, 0.9);
  spinFX(holeX, 4.6, 2.0, 10);
  // block fence breaking
  for (let i = -9; i <= 9; i++) for (let j = 0; j < 3; j++) {
    const x = i * 0.8;
    if (Math.abs(x - holeX) < 2.2 && rnd() < 0.85) {
      const b = box(0.78, 0.38, 0.3, '#b9b5aa', x + Math.sign(x - holeX) * rnd(1.2, 3), j * 0.4 + rnd(0.3, 2.5), 2.4 + rnd(0.5, 3.5)); b.rotation.set(rnd(0, 3), rnd(0, 3), rnd(0, 3));
    } else box(0.78, 0.38, 0.3, '#b9b5aa', x, j * 0.4, 2.4);
  }
  for (let i = 0; i < 14; i++) ball(rnd(0.3, 0.7), pick(['#e8e1d2', '#d8cdb8']), holeX + rnd(-3, 3), rnd(0.1, 0.6), hz + d / 2 + rnd(0, 1.5));
  star(holeX - 2.2, 3.2, 1.2, 0.7); star(holeX + 2.6, 2.0, 2.6, 0.5, '#ffffff');
  car(12, 9, Math.PI / 2 - 0.4, { body: '#d94c4c' });
  person({ shirt: '#3c9d6d', pants: '#333', pose: 'panic', x: -5.5, z: 6.2, ry: 0.6 });
  person({ shirt: '#f0f0f0', pants: '#5a5a7a', hair: '#7a4a2a', pose: 'run', x: 6.5, z: 4.6, ry: 1.6, s: 0.95 });
  pop('ドゴォォン！！', 'pop big', holeX, 6.0, hz + 3);
  pop('外壁 破壊！', 'pop red', holeX - 4.2, 4.0, 1);
  pop('+1 ブロック塀', 'pop plus', holeX + 3.4, 2.8, 5.4);
  pop('ひぇっ', 'pop mid', -5.5, 2.4, 6.2);
  camera.position.set(11, 11, 19); camera.lookAt(0.5, 1.0, 1);
  hud({ rpm: 1720, level: 'Lv.5 ぶん回し', eaten: 61, last: '+1 ブロック塀', cap: '③ 壁をぶち破って外へ', sub: '回転数が「壁」「塀」のラインを超えると、家の外壁やフェンスを破壊できる' });
}

function scene4() {
  street();
  lights({ sun: [10, 18, 12], range: 24 });
  const kx = 0, kz = 8;
  const K = kotatsu(2.6, kx, kz, { spin: 0.9, tilt: 0.08 });
  legsSticking(K.k, 0.1, 0.62, 0.0, 0.8, '#ffffff', '#1e2a55'); // 警官が呑まれ中
  spinFX(kx, kz, 2.6, 12, { color: '#fff7c2' });
  // police side (right)
  car(9, 5.5, -0.5, { police: true }); car(10.5, 10.5, -1.2, { police: true });
  person({ kind: 'police', shirt: '#2a3d7a', pants: '#1e2a55', pose: 'raise', item: 'baton', x: 6.2, z: 7.2, ry: -1.6 });
  person({ kind: 'police', shirt: '#2a3d7a', pants: '#1e2a55', pose: 'run', x: 7.2, z: 10.2, ry: -1.9 });
  const fp = person({ kind: 'police', shirt: '#2a3d7a', pants: '#1e2a55', pose: 'fly', x: 4.6, y: 3.8, z: 4.2, ry: -0.8 });
  fp.rotation.z = -2.2; fp.rotation.x = 0.6;
  star(3.6, 2.4, 5.4, 0.8);
  trail([[2.6, 0.8, 6.8], [3.4, 2.6, 5.6], [4.6, 4.0, 4.4]], 0.05);
  // moms side (left)
  const moms = [['#e57aa6', '#6b4a6b', '#4a2c2a', 'pan'], ['#79b8d9', '#3b5b7a', '#6b3a2a', 'ladle'], ['#f2c14e', '#7a5a3a', '#2b2018', 'pan'], ['#9bd17a', '#4a6b3a', '#5a3a5a', 'ladle']];
  moms.forEach(([sh, sk, hr, it], i) => person({ kind: 'mom', shirt: sh, pants: sk, hair: hr, pose: 'raise', item: it, x: -6.5 - i * 1.4, z: 6 + i * 1.3 + rnd(-0.4, 0.4), ry: 1.5 }));
  const fm = person({ kind: 'mom', shirt: '#c58ad9', pants: '#5a3a6b', hair: '#3a2a2a', pose: 'fly', item: 'ladle', x: -4.2, y: 4.0, z: 11.6, ry: 2.0 });
  fm.rotation.z = 2.0; fm.rotation.x = -0.4;
  star(-3.0, 2.6, 10.6, 0.8); star(-1.8, 1.2, 5.0, 0.4, '#ffffff');
  trail([[-1.8, 0.8, 9.6], [-2.8, 2.6, 10.6], [-4.2, 4.0, 11.6]], 0.05);
  // barricade
  for (let i = 0; i < 4; i++) { box(1.6, 0.8, 0.15, '#f2c14e', 13, 0, 4 + i * 2); for (let j = 0; j < 3; j++) box(0.3, 0.8, 0.17, '#222', 12.6 + j * 0.5, 0, 4 + i * 2).rotation.y = 0.0; }
  pop('はじいた！！', 'pop big', 2.6, 6.2, 4.2);
  pop('止まりなさーい！', 'pop mid', 7.2, 3.0, 9.2);
  pop('コラーッ！ご飯よ！', 'pop mid', -9, 3.2, 7.6);
  pop('+1 おまわりさん', 'pop plus', 0.4, 2.4, 10.2);
  camera.position.set(2, 13, 24); camera.lookAt(0, 0.8, 7);
  hud({ rpm: 3480, level: 'Lv.7 大回転', eaten: 214, last: '+1 おまわりさん', cap: '④ 警察と全国のお母さんを弾いて呑む', sub: '回転数が足りないと止められる。十分なら体当たりで弾き飛ばし、そのまま呑みこめる', warn: '⚠ 全国のお母さん 接近中' });
}

function scene5() {
  scene.background = new THREE.Color('#ffc98a');
  scene.fog = new THREE.Fog('#ffc98a', 120, 320);
  lights({ sky: '#ffe6c2', ground: '#7a6a50', sun: [60, 90, 40], range: 90, intensity: 2.4 });
  box(600, 0.2, 600, '#8b8b85', 0, -0.2, 0);
  const cols = ['#e8d9c0', '#c9d8e6', '#f0c9a8', '#d6e6c9', '#e6c9d6', '#bfc8d6', '#f2e2a0'];
  for (let i = -8; i <= 8; i++) for (let j = -8; j <= 8; j++) {
    const x = i * 14, z = j * 14;
    if (Math.hypot(x + 4, z - 6) < 44) continue;
    const hh = rnd(5, 20) * (rnd() < 0.12 ? 2 : 1);
    const bw = rnd(7, 10), bd = rnd(7, 10);
    box(bw, hh, bd, pick(cols), x, 0, z);
    for (let k = 1; k < hh / 3.2; k++) box(bw + 0.05, 0.5, bd + 0.05, '#6f8aa8', x, k * 3.2, z);
    if (rnd() < 0.3) box(bw * 0.4, 2, bd * 0.4, '#9a9a9a', x, hh, z);
  }
  // tower
  const tw = group(-40, 0, -90);
  for (let i = 0; i < 10; i++) box(10 - i * 0.9, 9, 10 - i * 0.9, i % 2 ? '#ffffff' : '#e8452c', 0, i * 9, 0, tw);
  cyl(0.6, 0.8, 20, 6, '#e8452c', 0, 90, 0, tw);
  // kotatsu & victims
  const kx = -4, kz = 6, S = 20;
  const K = kotatsu(S, kx, kz, { spin: 0.7, tilt: 0.06 });
  spinFX(kx, kz, S, 14, { op: 0.6 });
  const b1 = box(9, 26, 9, '#c9d8e6', 0, 0, 0); b1.position.set(kx + 20, 10, kz - 16); b1.rotation.set(-0.5, 0.4, 0.9);
  for (let k = 1; k < 8; k++) { const st = box(9.1, 0.5, 9.1, '#6f8aa8', 0, -13 + k * 3.2, 0, b1); }
  const b2 = box(8, 18, 8, '#f0c9a8', 0, 0, 0); b2.position.set(kx - 24, 14, kz + 10); b2.rotation.set(0.6, 0.3, -1.1);
  trail([[kx - 44, 6, kz + 18], [kx - 34, 16, kz + 14], [kx - 24, 14, kz + 10]], 0.4, 0.5);
  trail([[kx + 40, 4, kz - 34], [kx + 30, 12, kz - 24], [kx + 20, 10, kz - 16]], 0.4, 0.5);
  for (let i = 0; i < 14; i++) { const a = rnd(0, 6.28), r = rnd(24, 38); const c = car(kx + Math.cos(a) * r, kz + Math.sin(a) * r, rnd(0, 6), { body: pick(['#d94c4c', '#4c7bd9', '#f2f2f2', '#f2c14e']), s: 1.6 }); c.position.y = rnd(0, 12); c.rotation.set(rnd(0, 3), rnd(0, 3), rnd(0, 3)); }
  for (let i = 0; i < 30; i++) { const a = rnd(0, 6.28), r = rnd(22, 40); const p = person({ shirt: pick(['#4a7bd0', '#e57aa6', '#2a3d7a', '#f2c14e']), pose: 'fly', x: kx + Math.cos(a) * r, y: rnd(0, 16), z: kz + Math.sin(a) * r, s: 2.2 }); p.rotation.set(rnd(0, 3), rnd(0, 3), rnd(0, 3)); }
  for (const [x, y, z, s] of [[-60, 60, -60, 6], [40, 70, -120, 8], [90, 55, -30, 5]]) cloud(x, y, z, s);
  pop('ゴゴゴゴゴゴゴゴ', 'pop big', kx - 6, 2, kz + 34);
  pop('+1 雑居ビル', 'pop plus', kx + 24, 36, kz - 18);
  pop('+1 マンション', 'pop plus', kx - 26, 32, kz + 10);
  camera.position.set(60, 110, 120); camera.lookAt(-4, 4, 4);
  hud({ rpm: 9999, level: 'Lv.MAX 神回転', eaten: 12840, last: '+1 雑居ビル', cap: '⑤ 終盤：町ごと呑みこむ', sub: '回転数が「ビル」ラインを超えると建物も吸いこめる。目指すは日本全土？' });
}

[null, scene1, scene2, scene3, scene4, scene5][SCENE]();

scene.traverse(o => { if (o.userData.billboard) o.quaternion.copy(camera.quaternion); });
camera.updateMatrixWorld();
renderer.render(scene, camera);
for (const p of pops) {
  const v = p.v.clone().project(camera);
  hudEl.insertAdjacentHTML('beforeend', `<div class="${p.cls}" style="left:${(v.x + 1) / 2 * W}px;top:${(1 - v.y) / 2 * H}px">${p.text}</div>`);
}
window.done = true;
