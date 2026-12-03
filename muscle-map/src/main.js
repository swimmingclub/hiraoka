import * as THREE from 'three';
import { OrbitControls } from 'three/examples/jsm/controls/OrbitControls.js';
import { EffectComposer } from 'three/examples/jsm/postprocessing/EffectComposer.js';
import { RenderPass } from 'three/examples/jsm/postprocessing/RenderPass.js';
import { UnrealBloomPass } from 'three/examples/jsm/postprocessing/UnrealBloomPass.js';
import { OutputPass } from 'three/examples/jsm/postprocessing/OutputPass.js';
import { MUSCLES, REGIONS, EXERCISES, EXERCISE_BY_ID } from './data.js';
import { loadState, saveState, computeLoads, isNeglected } from './state.js';
import { createBody } from './body.js';

const $ = (s) => document.querySelector(s);
const HOUR = 3600 * 1000;

// ------------------------------------------------------------------ state
const state = loadState();
const now = () => Date.now() + state.offsetMs;
let loads = computeLoads(state.log, now());
let selected = null;
let hovered = null;

// ------------------------------------------------------------------ three.js
const canvas = $('#c');
const renderer = new THREE.WebGLRenderer({ canvas, antialias: true, alpha: true });
renderer.setPixelRatio(Math.min(window.devicePixelRatio, 2));
renderer.toneMapping = THREE.ACESFilmicToneMapping;
renderer.toneMappingExposure = 1.05;

const scene = new THREE.Scene();
const camera = new THREE.PerspectiveCamera(32, 1, 0.1, 50);
const TARGET = new THREE.Vector3(0, 0.92, 0);
camera.position.set(0, 1.05, 3.6);

const controls = new OrbitControls(camera, canvas);
controls.target.copy(TARGET);
controls.enablePan = false;
controls.enableDamping = true;
controls.dampingFactor = 0.08;
controls.minDistance = 1.6;
controls.maxDistance = 6;
controls.minPolarAngle = Math.PI * 0.25;
controls.maxPolarAngle = Math.PI * 0.62;
controls.rotateSpeed = 0.8;

scene.add(new THREE.HemisphereLight(0xb9c6ff, 0x1a1410, 0.9));
const key = new THREE.DirectionalLight(0xffffff, 1.6);
key.position.set(1.5, 3, 2.5);
scene.add(key);
const back = new THREE.DirectionalLight(0xffffff, 1.0);
back.position.set(-1.5, 2.5, -2.5);
scene.add(back);
const rim = new THREE.DirectionalLight(0x7aa2ff, 1.2);
rim.position.set(-2.5, 1.5, 0.5);
scene.add(rim);

// 足元の影
{
  const c = document.createElement('canvas');
  c.width = c.height = 128;
  const g = c.getContext('2d');
  const grad = g.createRadialGradient(64, 64, 4, 64, 64, 64);
  grad.addColorStop(0, 'rgba(0,0,0,0.55)');
  grad.addColorStop(1, 'rgba(0,0,0,0)');
  g.fillStyle = grad;
  g.fillRect(0, 0, 128, 128);
  const shadow = new THREE.Mesh(
    new THREE.PlaneGeometry(1.1, 1.1),
    new THREE.MeshBasicMaterial({ map: new THREE.CanvasTexture(c), transparent: true, depthWrite: false }),
  );
  shadow.rotation.x = -Math.PI / 2;
  shadow.position.y = 0.001;
  scene.add(shadow);
  const ring = new THREE.Mesh(
    new THREE.RingGeometry(0.42, 0.435, 96),
    new THREE.MeshBasicMaterial({ color: 0x3a4357, transparent: true, opacity: 0.6 }),
  );
  ring.rotation.x = -Math.PI / 2;
  ring.position.y = 0.002;
  scene.add(ring);
}

const body = createBody();
scene.add(body.root);
const pickables = Object.values(body.muscleMeshes).flat();

const composer = new EffectComposer(renderer);
composer.addPass(new RenderPass(scene, camera));
const bloom = new UnrealBloomPass(new THREE.Vector2(1, 1), 0.75, 0.45, 0.45);
composer.addPass(bloom);
composer.addPass(new OutputPass());

function resize() {
  const w = canvas.clientWidth;
  const h = canvas.clientHeight;
  if (!w || !h) return;
  renderer.setSize(w, h, false);
  composer.setSize(w, h);
  camera.aspect = w / h;
  // 縦長画面でも全身が入るように距離を調整
  const vfov = THREE.MathUtils.degToRad(camera.fov);
  const hfov = 2 * Math.atan(Math.tan(vfov / 2) * camera.aspect);
  const dist = Math.max(1.0 / Math.tan(vfov / 2), 0.62 / Math.tan(hfov / 2)) * 1.08;
  const dir = camera.position.clone().sub(controls.target).setLength(dist);
  camera.position.copy(controls.target).add(dir);
  camera.updateProjectionMatrix();
}
new ResizeObserver(resize).observe(canvas);

// ------------------------------------------------------------------ 色
const COLOR_STOPS = [
  [0.0, new THREE.Color(0x58627a)],
  [0.3, new THREE.Color(0xb8606e)],
  [0.9, new THREE.Color(0xd8232e)],
  [1.8, new THREE.Color(0xff2b2b)],
  [3.0, new THREE.Color(0xff5a46)],
];
const EMISSIVE_RED = new THREE.Color(0xff1414);
const NEGLECT_BLUE = new THREE.Color(0x3566d6);
const tmp = new THREE.Color();

function colorFor(v, out) {
  if (v <= 0) return out.copy(COLOR_STOPS[0][1]);
  for (let i = 1; i < COLOR_STOPS.length; i++) {
    const [b, cb] = COLOR_STOPS[i];
    const [a, ca] = COLOR_STOPS[i - 1];
    if (v <= b) return out.copy(ca).lerp(cb, (v - a) / (b - a));
  }
  return out.copy(COLOR_STOPS[COLOR_STOPS.length - 1][1]);
}

// 表示値は目標値へなめらかに近づける。pulse は記録直後のフラッシュ。
const display = Object.fromEntries(Object.keys(MUSCLES).map((id) => [id, { v: loads[id].value, pulse: 0, blue: 0 }]));

function updateMaterials(dt) {
  const t = now();
  const k = 1 - Math.exp(-dt * 4);
  for (const [id, mat] of Object.entries(body.muscleMaterials)) {
    const d = display[id];
    d.v += (loads[id].value - d.v) * k;
    d.pulse = Math.max(0, d.pulse - dt * 0.9);
    const wantBlue = state.showNeglect && isNeglected(loads[id], t) ? 1 : 0;
    d.blue += (wantBlue - d.blue) * k;

    const v = d.v;
    colorFor(v, mat.color);
    let e = Math.max(0, (v - 0.4) * 0.6);
    e = Math.min(e, 1.5) + d.pulse * 1.6;
    mat.emissive.copy(EMISSIVE_RED);
    mat.emissiveIntensity = e;
    if (d.blue > 0.01) {
      mat.color.lerp(NEGLECT_BLUE, d.blue * 0.85);
      tmp.copy(NEGLECT_BLUE);
      mat.emissive.lerp(tmp, d.blue);
      mat.emissiveIntensity = Math.max(mat.emissiveIntensity, d.blue * 0.35);
    }
    if (id === hovered || id === selected) {
      mat.color.offsetHSL(0, 0, id === selected ? 0.12 : 0.07);
    }
  }
}

// ------------------------------------------------------------------ カメラの向き
let turn = null;
function turnTo(view) {
  const from = controls.getAzimuthalAngle();
  let to = view === 'back' ? Math.PI : 0;
  let delta = ((to - from + Math.PI * 3) % (Math.PI * 2)) - Math.PI;
  if (Math.abs(delta) < 0.05) return;
  turn = { from, delta, t: 0 };
  setViewChip(view);
}
function setViewChip(view) {
  document.querySelectorAll('#viewbtns .chip').forEach((b) => b.classList.toggle('active', b.dataset.view === view));
}
function stepTurn(dt) {
  if (!turn) return;
  turn.t = Math.min(1, turn.t + dt / 0.8);
  const e = turn.t < 0.5 ? 2 * turn.t * turn.t : 1 - Math.pow(-2 * turn.t + 2, 2) / 2;
  const az = turn.from + turn.delta * e;
  const off = camera.position.clone().sub(controls.target);
  const sph = new THREE.Spherical().setFromVector3(off);
  sph.theta = az;
  camera.position.copy(controls.target).add(new THREE.Vector3().setFromSpherical(sph));
  if (turn.t >= 1) turn = null;
}
controls.addEventListener('start', () => { turn = null; });
controls.addEventListener('change', () => {
  const az = controls.getAzimuthalAngle();
  setViewChip(Math.abs(az) > Math.PI / 2 ? 'back' : 'front');
});
document.querySelectorAll('#viewbtns .chip').forEach((b) => b.addEventListener('click', () => turnTo(b.dataset.view)));

// ------------------------------------------------------------------ 筋肉のタップ
const raycaster = new THREE.Raycaster();
const ndc = new THREE.Vector2();
function pick(ev) {
  const r = canvas.getBoundingClientRect();
  ndc.set(((ev.clientX - r.left) / r.width) * 2 - 1, -((ev.clientY - r.top) / r.height) * 2 + 1);
  raycaster.setFromCamera(ndc, camera);
  const hit = raycaster.intersectObjects([body.root], true)[0];
  return hit && hit.object.userData.muscleId ? hit.object.userData.muscleId : null;
}
let downPos = null;
canvas.addEventListener('pointerdown', (e) => { downPos = [e.clientX, e.clientY]; });
canvas.addEventListener('pointerup', (e) => {
  if (!downPos) return;
  const moved = Math.hypot(e.clientX - downPos[0], e.clientY - downPos[1]);
  downPos = null;
  if (moved > 6) return;
  select(pick(e));
});
canvas.addEventListener('pointermove', (e) => {
  if (e.pointerType !== 'mouse') return;
  hovered = pick(e);
  canvas.style.cursor = hovered ? 'pointer' : '';
});
canvas.addEventListener('pointerleave', () => { hovered = null; });

function select(id) {
  selected = id;
  renderInfo();
}
$('#info .close').addEventListener('click', () => select(null));

// ------------------------------------------------------------------ UI
function fmtDate(t) {
  const d = new Date(t);
  const p = (n) => String(n).padStart(2, '0');
  return `${d.getMonth() + 1}/${d.getDate()} ${p(d.getHours())}:${p(d.getMinutes())}`;
}
function fmtAgo(ms) {
  const h = ms / HOUR;
  if (h < 1 / 60) return 'たった今';
  if (h < 1) return `${Math.round(h * 60)}分前`;
  if (h < 48) return `${Math.round(h)}時間前`;
  return `${Math.round(h / 24)}日前`;
}
function fmtHoursLeft(h) {
  if (h < 1) return '1時間以内';
  if (h < 48) return `約${Math.ceil(h)}時間`;
  return `約${(h / 24).toFixed(1)}日`;
}

function buildExerciseButtons() {
  const wrap = $('#exercises');
  for (const ex of EXERCISES) {
    const b = document.createElement('button');
    b.className = 'ex';
    b.dataset.id = ex.id;
    const targets = Object.keys(ex.load).map((m) => MUSCLES[m].name).join('・');
    b.title = `効く筋肉：${targets}`;
    b.innerHTML = `<span class="icon">${ex.icon}</span><span class="name">${ex.name}</span><span class="count"></span>`;
    b.addEventListener('click', () => addSet(ex.id, b));
    wrap.appendChild(b);
  }
}

let toastTimer = null;
function toast(html) {
  const el = $('#toast');
  el.innerHTML = html;
  el.classList.add('show');
  clearTimeout(toastTimer);
  toastTimer = setTimeout(() => el.classList.remove('show'), 2600);
}

function addSet(exId, btn) {
  const ex = EXERCISE_BY_ID[exId];
  const before = loads;
  state.log.push({ exerciseId: exId, time: now() });
  commit();

  // 別の種目ですでに負荷がかかっていた筋肉 = 重ねがけ
  const stacked = Object.keys(ex.load).filter((m) =>
    Object.keys(before[m].byExercise).some((other) => other !== exId));
  for (const m of Object.keys(ex.load)) display[m].pulse = ex.load[m];

  const names = Object.entries(ex.load).sort((a, b) => b[1] - a[1]).map(([m]) => MUSCLES[m].name).join('・');
  let msg = `${ex.name} +1セット → ${names}`;
  if (stacked.length) msg += `<br><b>${stacked.map((m) => MUSCLES[m].name).join('・')}</b> が重ねがけでさらに赤く！`;
  toast(msg);

  btn.classList.remove('pop');
  void btn.offsetWidth;
  btn.classList.add('pop');
  $('#hint').classList.add('hide');

  // 効いた筋肉が見える向きへ自動で回す
  let score = 0;
  for (const [m, w] of Object.entries(ex.load)) score += MUSCLES[m].side === 'front' ? w : MUSCLES[m].side === 'back' ? -w : 0;
  const isBack = Math.abs(controls.getAzimuthalAngle()) > Math.PI / 2;
  if (score < -0.5 && !isBack) turnTo('back');
  else if (score > 0.5 && isBack) turnTo('front');
}

function commit() {
  saveState(state);
  loads = computeLoads(state.log, now());
  renderPanel();
  renderInfo();
}

function renderPanel() {
  const t = now();
  // 時計
  const clock = $('#clock');
  if (state.offsetMs > 0) {
    const h = Math.round(state.offsetMs / HOUR);
    clock.textContent = `デモ時間 ${fmtDate(t)}（+${h >= 24 && h % 24 === 0 ? h / 24 + '日' : h + '時間'}）`;
    clock.classList.add('future');
  } else {
    clock.textContent = `いま ${fmtDate(t)}`;
    clock.classList.remove('future');
  }

  // 種目ごとの「まだ効いている」セット数
  const active = {};
  for (const e of state.log) {
    const ex = EXERCISE_BY_ID[e.exerciseId];
    const maxR = Math.max(...Object.keys(ex.load).map((m) => MUSCLES[m].recoveryHours));
    if (e.time <= t && t - e.time < maxR * HOUR) active[e.exerciseId] = (active[e.exerciseId] || 0) + 1;
  }
  document.querySelectorAll('.ex').forEach((b) => {
    const c = b.querySelector('.count');
    const n = active[b.dataset.id] || 0;
    c.textContent = n;
    c.classList.toggle('on', n > 0);
  });

  // 記録リスト
  const list = $('#log');
  list.innerHTML = '';
  const entries = state.log.map((e, i) => ({ ...e, i })).filter((e) => e.time <= t).reverse();
  if (!entries.length) list.innerHTML = '<li class="empty">まだ記録がありません</li>';
  for (const e of entries.slice(0, 50)) {
    const ex = EXERCISE_BY_ID[e.exerciseId];
    const maxR = Math.max(...Object.keys(ex.load).map((m) => MUSCLES[m].recoveryHours));
    const li = document.createElement('li');
    if (t - e.time >= maxR * HOUR) li.className = 'faded';
    li.innerHTML = `<span>${ex.icon} ${ex.name}</span><span class="t">${fmtAgo(t - e.time)}</span>`;
    list.appendChild(li);
  }
  $('#logcount').textContent = entries.length ? `${entries.length}セット` : '';

  renderSuggest(t);
  $('#neglect').checked = state.showNeglect;
}

function renderSuggest(t) {
  const el = $('#suggest');
  if (!state.log.length) {
    el.innerHTML = 'まずは好きな種目から始めましょう。おすすめは<b>腕立てふせ</b>と<b>スクワット</b>です。';
    return;
  }
  const regions = {};
  for (const [id, m] of Object.entries(MUSCLES)) {
    const r = (regions[m.region] ||= { max: 0, last: null });
    r.max = Math.max(r.max, loads[id].value);
    const lt = loads[id].lastTrained;
    if (lt !== null && (r.last === null || lt > r.last)) r.last = lt;
  }
  const fresh = Object.entries(regions)
    .filter(([, r]) => r.max < 0.15)
    .sort((a, b) => (a[1].last ?? 0) - (b[1].last ?? 0))
    .slice(0, 2)
    .map(([k]) => k);
  if (!fresh.length) {
    el.innerHTML = '全身しっかり効いています！今日は<b>休養日</b>にして回復を待つのもアリです。';
    return;
  }
  const exs = EXERCISES.filter((ex) => Object.entries(ex.load).some(([m, w]) => w >= 1 && fresh.includes(MUSCLES[m].region)))
    .slice(0, 3).map((ex) => ex.name);
  const never = fresh.filter((k) => regions[k].last === null);
  const label = fresh.map((k) => REGIONS[k]).join('・');
  el.innerHTML = never.length === fresh.length
    ? `<b>${label}</b>はまだ鍛えていません。${exs.join('、')} などがおすすめです。`
    : `<b>${label}</b>が回復しています。${exs.join('、')} などがおすすめです。`;
}

function renderInfo() {
  const el = $('#info');
  if (!selected) { el.hidden = true; return; }
  el.hidden = false;
  const m = MUSCLES[selected];
  const l = loads[selected];
  const t = now();
  $('#info-name').textContent = m.name;
  $('#info-meter div').style.width = `${Math.min(100, (l.value / 2) * 100)}%`;
  let status;
  if (l.value < 0.02) {
    status = l.lastTrained === null ? 'まだ鍛えていません' : `回復済み（最後に鍛えたのは${fmtAgo(t - l.lastTrained)}）`;
  } else {
    status = `負荷 ${l.value.toFixed(2)} ・ 回復まで ${fmtHoursLeft(l.hoursLeft)}`;
  }
  $('#info-status').textContent = status;
  const ul = $('#info-list');
  ul.innerHTML = '';
  const rows = Object.entries(l.byExercise).sort((a, b) => b[1].value - a[1].value);
  for (const [exId, b] of rows) {
    const li = document.createElement('li');
    li.innerHTML = `<span>${EXERCISE_BY_ID[exId].name} ×${b.sets}セット</span><span>+${b.value.toFixed(2)}</span>`;
    ul.appendChild(li);
  }
  if (!rows.length) {
    const ex = EXERCISES.filter((e) => (e.load[selected] || 0) >= 0.7).map((e) => e.name);
    ul.innerHTML = `<li><span>効く種目：${ex.join('、') || '—'}</span><span></span></li>`;
  }
}

// 時間操作
document.querySelectorAll('[data-skip]').forEach((b) => b.addEventListener('click', () => {
  state.offsetMs += Number(b.dataset.skip) * HOUR;
  commit();
}));
$('#now').addEventListener('click', () => {
  // 未来に付けた記録は「今」より先になるので消える前に確認
  const future = state.log.filter((e) => e.time > Date.now()).length;
  const run = () => {
    state.log = state.log.filter((e) => e.time <= Date.now());
    state.offsetMs = 0;
    commit();
  };
  if (future) askConfirm(`デモ時間中に付けた記録が${future}件あります。今に戻すとそれらは削除されます。`, '今に戻す', run);
  else run();
});
$('#neglect').addEventListener('change', (e) => { state.showNeglect = e.target.checked; commit(); });
$('#undo').addEventListener('click', () => {
  const t = now();
  for (let i = state.log.length - 1; i >= 0; i--) {
    if (state.log[i].time <= t) { state.log.splice(i, 1); break; }
  }
  commit();
});
$('#reset').addEventListener('click', () => {
  askConfirm('記録をすべて削除します。よろしいですか？', '削除する', () => {
    state.log = [];
    state.offsetMs = 0;
    commit();
  });
});

// ページ内の確認ダイアログ（埋め込み環境では confirm() が使えないため）
function askConfirm(message, okLabel, onOk) {
  const dlg = $('#confirm');
  $('#confirm-msg').textContent = message;
  const ok = $('#confirm-ok');
  ok.textContent = okLabel;
  dlg.hidden = false;
  const close = () => { dlg.hidden = true; ok.onclick = null; };
  ok.onclick = () => { close(); onOk(); };
  $('#confirm-cancel').onclick = close;
}

buildExerciseButtons();
renderPanel();
if (state.log.length) $('#hint').classList.add('hide');

// 実時間でもゆっくり回復するので定期的に再計算
setInterval(() => { loads = computeLoads(state.log, now()); renderPanel(); renderInfo(); }, 30000);

// ------------------------------------------------------------------ loop
const clock = new THREE.Clock();
function loop() {
  const dt = Math.min(clock.getDelta(), 0.1);
  stepTurn(dt);
  controls.update();
  updateMaterials(dt);
  composer.render();
  requestAnimationFrame(loop);
}
resize();
loop();

// デバッグ／テスト用
window.__muscleGlow = { state, get loads() { return loads; }, addSet: (id) => addSet(id, document.querySelector(`.ex[data-id="${id}"]`)), select, turnTo };
