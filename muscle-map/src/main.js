import * as THREE from 'three';
import { OrbitControls } from 'three/examples/jsm/controls/OrbitControls.js';
import { RoomEnvironment } from 'three/examples/jsm/environments/RoomEnvironment.js';
import { EffectComposer } from 'three/examples/jsm/postprocessing/EffectComposer.js';
import { RenderPass } from 'three/examples/jsm/postprocessing/RenderPass.js';
import { UnrealBloomPass } from 'three/examples/jsm/postprocessing/UnrealBloomPass.js';
import { OutputPass } from 'three/examples/jsm/postprocessing/OutputPass.js';
import { MUSCLES, REGIONS, REGION_COLORS, EXERCISES, EXERCISE_BY_ID, entryFactor } from './data.js';
import { loadState, saveState, computeLoads, isNeglected, weeklyStats, startOfDay, recoveryPct, daysTrainedThisWeek,
  dailyTotals, heatLevel, heatStats } from './state.js';
import { gameSnapshot, muscleXP, muscleLevel, nextTitle, BADGES } from './game.js';
import { createBody, ATTRIBUTION } from './body.js';

const $ = (s) => document.querySelector(s);
const HOUR = 3600 * 1000;

// ------------------------------------------------------------------ state
const state = loadState();
const now = () => Date.now() + state.offsetMs;
let viewAt = null; // 履歴表示中はその時刻、通常は null
const viewTime = () => viewAt ?? now();
let loads = computeLoads(state.log, viewTime());
let game = null; // ゲーム情報（computeGame で更新）
let viewLevels = null;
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

// 室内の映り込み（環境光）で、筋肉の表面にしっとりしたツヤを出す
scene.environment = new THREE.PMREMGenerator(renderer).fromScene(new RoomEnvironment(), 0.04).texture;
scene.environmentIntensity = 0.18;
scene.add(new THREE.HemisphereLight(0xb9c6ff, 0x1a1410, 0.5));
const key = new THREE.DirectionalLight(0xffffff, 1.35);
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
body.ready.then(() => { $('#loading').hidden = true; })
  .catch((e) => { $('#loading').textContent = `モデルを読み込めませんでした: ${e.message}`; });
// スマホでは短い表記に（全文は title とREADME に）
$('#credit').innerHTML = `<span class="full">${ATTRIBUTION}</span><span class="short">BodyParts3D © DBCLS (CC BY 4.0)</span>`;
$('#credit').title = ATTRIBUTION;

const composer = new EffectComposer(renderer);
composer.addPass(new RenderPass(scene, camera));
const bloom = new UnrealBloomPass(new THREE.Vector2(1, 1), 0.4, 0.35, 0.9);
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
  [0.0, new THREE.Color(0x857270)],
  [0.3, new THREE.Color(0xae6f6a)],
  [0.9, new THREE.Color(0xb8262a)],
  [1.8, new THREE.Color(0xd81c1c)],
  [3.0, new THREE.Color(0xf0281e)],
];
const EMISSIVE_RED = new THREE.Color(0xff1414);
const NEGLECT_BLUE = new THREE.Color(0x3566d6);
const GOLD = new THREE.Color(0xffc23c);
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
const display = Object.fromEntries(Object.keys(MUSCLES).map((id) => [id, { v: loads[id].value, pulse: 0, blue: 0, gold: 0, scale: 1 }]));

function updateMaterials(dt) {
  const t = viewTime();
  const k = 1 - Math.exp(-dt * 4);
  for (const [id, mat] of Object.entries(body.muscleMaterials)) {
    const d = display[id];
    d.v += (loads[id].value - d.v) * k;
    d.pulse = Math.max(0, d.pulse - dt * 0.9);
    d.gold = Math.max(0, d.gold - dt * 0.6);
    const wantBlue = state.showNeglect && isNeglected(loads[id], t) ? 1 : 0;
    d.blue += (wantBlue - d.blue) * k;

    const v = d.v;
    colorFor(v, mat.color);
    let e = Math.max(0, (v - 0.8) * 0.3);
    e = Math.min(e, 0.7) + d.pulse * 0.9;
    mat.emissive.copy(EMISSIVE_RED);
    mat.emissiveIntensity = e;
    if (d.blue > 0.01) {
      mat.color.lerp(NEGLECT_BLUE, d.blue * 0.85);
      tmp.copy(NEGLECT_BLUE);
      mat.emissive.lerp(tmp, d.blue);
      mat.emissiveIntensity = Math.max(mat.emissiveIntensity, d.blue * 0.35);
    }
    if (d.gold > 0.01) {
      mat.emissive.lerp(GOLD, d.gold);
      mat.emissiveIntensity = Math.max(mat.emissiveIntensity, d.gold * 0.6);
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
  if (h < 24) return `${Math.round(h)}時間前`;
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
    b.addEventListener('click', () => openSheet(ex.id));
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

// ------------------------------------------------------------------ 回数入力シート
const sheet = { exId: null };
const repsInput = $('#reps');
const setsInput = $('#sets');
const repStep = (ex) => (ex.unit === '秒' ? 5 : 1);
const clampInt = (v, lo, hi) => Math.min(hi, Math.max(lo, Math.round(Number(v) || lo)));

// 種目の前回の記録と自己ベスト（1セットの最多回数）
function exerciseHistory(exId, t = now()) {
  const past = state.log.filter((e) => e.exerciseId === exId && e.time <= t && e.reps != null);
  const last = past.reduce((a, e) => (!a || e.time > a.time ? e : a), null);
  const best = past.reduce((m, e) => Math.max(m, e.reps), 0);
  return { last, best };
}

function openSheet(exId) {
  const ex = EXERCISE_BY_ID[exId];
  const hist = exerciseHistory(exId);
  $('#sheet-history').innerHTML = hist.last
    ? `前回 ${hist.last.reps}${ex.unit}×${hist.last.sets ?? 1}セット（${fmtAgo(now() - hist.last.time)}）・自己ベスト <b>${hist.best}${ex.unit}</b>`
    : 'はじめての記録です';
  const last = state.lastInput[exId] || { reps: ex.std, sets: 1 };
  sheet.exId = exId;
  $('#sheet-title').textContent = `${ex.icon} ${ex.name}`;
  $('#reps-unit').textContent = ex.unit;
  $('#sheet-tip').textContent = ex.tip || '';
  repsInput.value = last.reps;
  setsInput.value = last.sets;
  const step = repStep(ex);
  const unit = ex.unit === '回' && ex.std >= 10 ? 5 : step; // プリセットはきりのいい数に
  const presets = [...new Set([0.5, 1, 1.5, 2].map((k) => Math.max(step, Math.round((ex.std * k) / unit) * unit)))];
  $('#presets').innerHTML = presets.map((p) => `<button data-reps="${p}">${p}${ex.unit}</button>`).join('');
  updateSheetPreview();
  $('#sheet').hidden = false;
  $('#sheet-ok').focus();
}
function closeSheet() { $('#sheet').hidden = true; sheet.exId = null; }

function updateSheetPreview() {
  const ex = EXERCISE_BY_ID[sheet.exId];
  if (!ex) return;
  const reps = clampInt(repsInput.value, 1, 999);
  const sets = clampInt(setsInput.value, 1, 20);
  const f = entryFactor({ exerciseId: ex.id, reps, sets });
  document.querySelectorAll('#presets button').forEach((b) => b.classList.toggle('on', Number(b.dataset.reps) === reps));
  // 数字は出さず、効き具合をバーの長さと色の濃さだけで見せる（標準3セット分で満タン）
  const rows = Object.entries(ex.load).sort((a, b) => b[1] - a[1]).map(([m, w]) => {
    const v = Math.min(1, (w * f) / 3);
    return `<div class="pv-row"><span>${MUSCLES[m].name}</span><i><b style="width:${Math.max(4, v * 100)}%;opacity:${0.45 + 0.55 * v}"></b></i></div>`;
  }).join('');
  let note = '';
  if (reps / ex.std >= 2) note = '<div class="pv-note">これ以上回数を増やしても負荷は頭打ちです</div>';
  $('#sheet-preview').innerHTML = rows + note;
}

document.querySelectorAll('[data-step]').forEach((b) => b.addEventListener('click', () => {
  const ex = EXERCISE_BY_ID[sheet.exId];
  const dir = Number(b.dataset.dir);
  if (b.dataset.step === 'reps') repsInput.value = clampInt(Number(repsInput.value) + dir * repStep(ex), 1, 999);
  else setsInput.value = clampInt(Number(setsInput.value) + dir, 1, 20);
  updateSheetPreview();
}));
$('#presets').addEventListener('click', (e) => {
  const b = e.target.closest('button');
  if (!b) return;
  repsInput.value = b.dataset.reps;
  updateSheetPreview();
});
repsInput.addEventListener('input', updateSheetPreview);
setsInput.addEventListener('input', updateSheetPreview);
$('#sheet-cancel').addEventListener('click', closeSheet);
$('#sheet').addEventListener('click', (e) => { if (e.target.id === 'sheet') closeSheet(); });
$('#sheet-ok').addEventListener('click', () => {
  const reps = clampInt(repsInput.value, 1, 999);
  const sets = clampInt(setsInput.value, 1, 20);
  const exId = sheet.exId;
  closeSheet();
  addEntry(exId, reps, sets);
});
document.addEventListener('keydown', (e) => {
  if ($('#sheet').hidden) return;
  if (e.key === 'Escape') closeSheet();
  if (e.key === 'Enter') $('#sheet-ok').click();
});

function addEntry(exId, reps, sets) {
  const ex = EXERCISE_BY_ID[exId];
  const btn = document.querySelector(`.ex[data-id="${exId}"]`);
  stopPlay();
  viewAt = null;
  const before = computeLoads(state.log, now());
  const gameBefore = game;
  const prevBest = exerciseHistory(exId).best;
  state.log.push({ exerciseId: exId, time: now(), reps, sets });
  state.lastInput[exId] = { reps, sets };
  refresh();
  if (prevBest > 0 && reps > prevBest) celebrate([{ big: '🏅', t1: '自己ベスト', t2: `${ex.name} ${reps}${ex.unit}` }]);
  celebrateChanges(gameBefore, game, storeBadges());
  commit();
  startRest();

  // 別の種目ですでに負荷がかかっていた筋肉 = 重ねがけ
  const stacked = Object.keys(ex.load).filter((m) =>
    Object.keys(before[m].byExercise).some((other) => other !== exId));
  const f = entryFactor({ exerciseId: exId, reps, sets });
  for (const m of Object.keys(ex.load)) display[m].pulse = Math.min(1.5, ex.load[m] * Math.sqrt(f));

  // 主に効く筋肉を最大3つ。語の途中で改行しないよう塊ごとに nowrap
  const names = Object.entries(ex.load).sort((a, b) => b[1] - a[1]).slice(0, 3)
    .map(([m]) => `<span class="nw">${MUSCLES[m].name}</span>`).join('・');
  let msg = `<span class="nw">${ex.name} ${reps}${ex.unit}×${sets}セット</span><br>→ ${names}`;
  if (stacked.length) msg += `<br><b>${stacked.map((m) => MUSCLES[m].name).join('・')}</b> が重ねがけでさらに赤く！`;
  toast(msg);

  if (btn) {
    btn.classList.remove('pop');
    void btn.offsetWidth;
    btn.classList.add('pop');
  }
  $('#hint').classList.add('hide');

  // 効いた筋肉が見える向きへ自動で回す
  let score = 0;
  for (const [m, w] of Object.entries(ex.load)) score += MUSCLES[m].side === 'front' ? w : MUSCLES[m].side === 'back' ? -w : 0;
  const isBack = Math.abs(controls.getAzimuthalAngle()) > Math.PI / 2;
  if (score < -0.5 && !isBack) turnTo('back');
  else if (score > 0.5 && isBack) turnTo('front');
}

// ------------------------------------------------------------------ 休憩タイマー
const REST_DEFAULT = 90;
const rest = { end: 0, timer: null };
function fmtRest(sec) { return `${Math.floor(sec / 60)}:${String(sec % 60).padStart(2, '0')}`; }
function startRest(sec = REST_DEFAULT) {
  rest.end = Date.now() + sec * 1000;
  $('#rest').hidden = false;
  $('#rest').classList.remove('done');
  clearInterval(rest.timer);
  rest.timer = setInterval(tickRest, 250);
  tickRest();
}
function tickRest() {
  const left = Math.max(0, Math.ceil((rest.end - Date.now()) / 1000));
  $('#rest-time').textContent = left ? fmtRest(left) : 'おわり';
  if (!left) {
    clearInterval(rest.timer);
    $('#rest').classList.add('done');
    try { navigator.vibrate?.(200); } catch (_) { /* 非対応 */ }
    rest.timer = setTimeout(() => { $('#rest').hidden = true; }, 6000);
  }
}
document.querySelectorAll('[data-rest]').forEach((b) => b.addEventListener('click', () => {
  const left = Math.max(0, Math.ceil((rest.end - Date.now()) / 1000));
  startRest(Math.max(5, left + Number(b.dataset.rest)));
}));
$('#rest-close').addEventListener('click', () => { clearInterval(rest.timer); clearTimeout(rest.timer); $('#rest').hidden = true; });

function commit() {
  saveState(state);
  refresh();
}
function refresh() {
  loads = computeLoads(state.log, viewTime());
  game = computeGame();
  viewLevels = computeViewLevels();
  renderPanel();
  renderInfo();
}

// ------------------------------------------------------------------ 週間の履歴
const WEEKDAYS = ['日', '月', '火', '水', '木', '金', '土'];
const REGION_ORDER = ['chest', 'shoulders', 'arms', 'core', 'back', 'legs'];
const fmtDay = (t) => { const d = new Date(t); return `${d.getMonth() + 1}/${d.getDate()}（${WEEKDAYS[d.getDay()]}）`; };

function setView(t) {
  viewAt = t;
  refresh();
}
function exitHistory() {
  stopPlay();
  viewAt = null;
  refresh();
}
$('#history-exit').addEventListener('click', exitHistory);

let playTimer = null;
function stopPlay() {
  clearInterval(playTimer);
  playTimer = null;
  $('#play').textContent = '▶ 1週間を再生';
}
$('#play').addEventListener('click', () => {
  if (playTimer) { exitHistory(); return; }
  const { days } = weeklyStats(state.log, now());
  let i = 0;
  const step = () => {
    if (i >= days.length - 1) { exitHistory(); return; }
    setView(days[i].end - 1);
    i++;
  };
  $('#play').textContent = '■ 停止';
  step();
  playTimer = setInterval(step, 1100);
});

function renderWeek(t) {
  const { days, regionVolume } = weeklyStats(state.log, t);
  const maxSets = Math.max(6, ...days.map((d) => d.sets));
  const today = startOfDay(t);
  $('#week').innerHTML = days.map((d, i) => {
    const segs = REGION_ORDER.filter((r) => d.byRegion[r])
      .map((r) => `<i style="height:${(d.byRegion[r] / maxSets) * 100}%;background:${REGION_COLORS[r]}"></i>`).join('');
    const isToday = d.start === today;
    const on = viewAt !== null && viewAt >= d.start && viewAt < d.end;
    const dt = new Date(d.start);
    return `<button class="day${isToday ? ' today' : ''}${on ? ' on' : ''}" data-i="${i}" title="${fmtDay(d.start)} ${d.sets}セット">
      <span class="n">${d.sets || ''}</span><span class="stack">${segs}</span>
      <span class="d">${dt.getMonth() + 1}/${dt.getDate()}</span><span class="w">${isToday ? '今日' : WEEKDAYS[dt.getDay()]}</span></button>`;
  }).join('');
  $('#week').querySelectorAll('.day').forEach((b) => b.addEventListener('click', () => {
    stopPlay();
    const d = days[Number(b.dataset.i)];
    if (d.start === today) exitHistory();
    else setView(d.end - 1);
  }));

  const maxVol = Math.max(0, ...Object.values(regionVolume));
  $('#balance').innerHTML = REGION_ORDER.map((r) => {
    const v = regionVolume[r] || 0;
    const w = maxVol ? (v / maxVol) * 100 : 0;
    return `<div class="bal"><span>${REGIONS[r]}</span><span class="track"><span class="fill" style="display:block;width:${w}%;background:${REGION_COLORS[r]}"></span></span><span class="v">${v.toFixed(1)}</span></div>`;
  }).join('');

  const note = $('#balance-note');
  if (!maxVol) {
    note.textContent = '今週はまだ記録がありません。';
  } else {
    const weak = REGION_ORDER.filter((r) => (regionVolume[r] || 0) < maxVol * 0.25);
    if (!weak.length) {
      note.innerHTML = '全身バランスよく鍛えられています！';
    } else {
      const exs = EXERCISES.filter((ex) => Object.entries(ex.load).some(([m, w]) => w >= 1 && weak.includes(MUSCLES[m].region)))
        .slice(0, 3).map((ex) => ex.name);
      note.innerHTML = `<b>${weak.map((r) => REGIONS[r]).join('・')}</b>が少なめです。${exs.join('、')} でバランスを整えましょう。`;
    }
  }

  // 週の目標（月曜はじまり）
  const done = daysTrainedThisWeek(state.log, t);
  const goal = state.goalDays;
  const g = $('#goal');
  g.classList.toggle('met', done >= goal);
  g.innerHTML = `今週の目標 ${Math.min(done, goal)}/${goal}日${done >= goal ? ' 達成' : ''}<span class="dots">${
    Array.from({ length: goal }, (_, i) => `<i class="${i < done ? 'on' : ''}"></i>`).join('')}</span>`;
  $('#goal-days').value = String(goal);

  const banner = $('#history-banner');
  banner.hidden = viewAt === null;
  if (viewAt !== null) $('#history-label').textContent = `📅 ${fmtDay(viewAt)} の終わりの状態`;
}

// ------------------------------------------------------------------ 積み上げ（GitHub 風カレンダー）
const HEAT_WEEKS = 53;
let heatSel = null;      // タップで選んだ日（0:00）。履歴表示中は viewAt の日を優先
let heatLastToday = -1;  // 今日のセット数（増えたらマスをぽんと弾ませる）
let heatPopUntil = 0;    // 再描画が続いてもアニメが途切れないように
let heatScrolled = false;

function addDays(t, n) { const d = new Date(t); d.setDate(d.getDate() + n); return d.getTime(); }

function renderHeat(t) {
  const totals = dailyTotals(state.log, t);
  const today = startOfDay(t);
  const monday = addDays(today, -((new Date(today).getDay() + 6) % 7));
  const start = addDays(monday, -7 * (HEAT_WEEKS - 1));
  const sel = viewAt !== null ? startOfDay(viewAt) : heatSel;

  const todaySets = totals.get(today)?.sets || 0;
  if (heatLastToday >= 0 && todaySets > heatLastToday) heatPopUntil = Date.now() + 700;
  const newPop = heatLastToday >= 0 && todaySets > heatLastToday;
  const pop = Date.now() < heatPopUntil;
  heatLastToday = todaySets;

  let html = '';
  ['月', '', '水', '', '金', '', ''].forEach((w, r) => { html += `<span class="hw" style="grid-row:${r + 2}">${w}</span>`; });
  let yearDays = 0;
  let lastMonth = -1;
  for (let w = 0; w < HEAT_WEEKS; w++) {
    const weekStart = addDays(start, 7 * w);
    const m = new Date(weekStart).getMonth();
    if (m !== lastMonth) {
      if (w < HEAT_WEEKS - 2) html += `<span class="hm" style="grid-column:${w + 2}">${m + 1}月</span>`;
      lastMonth = m;
    }
    for (let r = 0; r < 7; r++) {
      const d = addDays(weekStart, r);
      if (d > today) break;
      const v = totals.get(d);
      if (v) yearDays++;
      const cls = ['hc', `l${heatLevel(v?.sets || 0)}`];
      if (d === today) cls.push('today');
      if (d === sel) cls.push('sel');
      if (d === today && pop) cls.push('pop');
      html += `<i class="${cls.join(' ')}" data-t="${d}" style="grid-column:${w + 2};grid-row:${r + 2}" title="${fmtDay(d)} ${v ? v.sets + 'セット' : '記録なし'}"></i>`;
    }
  }
  $('#heat').innerHTML = html;
  $('#heat-total').textContent = `過去1年で ${yearDays}日`;

  // 選んだ日の内容
  const dayEl = $('#heat-day');
  if (sel !== null) {
    const v = totals.get(sel);
    dayEl.innerHTML = `<b>${fmtDay(sel)}</b> ` + (v
      ? Object.entries(v.kinds).map(([id, n]) => `${EXERCISE_BY_ID[id]?.name ?? id} ${n}セット`).join('・')
      : '休み');
  } else {
    dayEl.textContent = 'マスをタップするとその日の記録';
  }

  const st = heatStats(totals, t);
  $('#heat-stats').innerHTML = [
    ['累計', st.days, '日'], ['連続', st.current, '日'], ['最長', st.longest, '日'], ['総セット', st.sets, ''],
  ].map(([k, n, u]) => `<div><b>${n}</b><small>${u}</small><span>${k}</span></div>`).join('');

  const wrap = $('#heat-wrap');
  if (!heatScrolled || newPop) { wrap.scrollLeft = wrap.scrollWidth; heatScrolled = wrap.scrollWidth > 0; }
}
$('#heat').addEventListener('click', (ev) => {
  const c = ev.target.closest('.hc');
  if (!c) return;
  stopPlay();
  const d = Number(c.dataset.t);
  heatSel = d;
  if (d === startOfDay(now())) exitHistory();
  else setView(addDays(d, 1) - 1);
});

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
    if (e.time <= t && t - e.time < maxR * HOUR) active[e.exerciseId] = (active[e.exerciseId] || 0) + (e.sets ?? 1);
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
  const entries = state.log.filter((e) => e.time <= t).reverse();
  if (!entries.length) list.innerHTML = '<li class="empty">まだ記録がありません</li>';
  for (const e of entries.slice(0, 50)) {
    const ex = EXERCISE_BY_ID[e.exerciseId];
    const maxR = Math.max(...Object.keys(ex.load).map((m) => MUSCLES[m].recoveryHours));
    const li = document.createElement('li');
    if (t - e.time >= maxR * HOUR) li.className = 'faded';
    const detail = e.reps != null ? ` ${e.reps}${ex.unit}×${e.sets ?? 1}` : '';
    li.innerHTML = `<span>${ex.icon} ${ex.name}${detail}</span><span class="t">${fmtAgo(t - e.time)}</span>`;
    list.appendChild(li);
  }
  const totalSets = entries.reduce((a, e) => a + (e.sets ?? 1), 0);
  $('#logcount').textContent = totalSets ? `計${totalSets}セット` : '';

  renderHeat(t);
  renderWeek(t);
  renderSuggest(t);
  renderGame();
  $('#neglect').checked = state.showNeglect;
}

function renderSuggest(t) {
  const el = $('#suggest');
  if (!state.log.length) {
    el.innerHTML = 'まずは好きな種目から始めましょう。おすすめは<b>腕立てふせ</b>と<b>スクワット</b>です。';
    return;
  }
  const live = computeLoads(state.log, t); // 履歴表示中でも、おすすめは「今」の状態から出す
  const regions = {};
  for (const [id, m] of Object.entries(MUSCLES)) {
    const r = (regions[m.region] ||= { max: 0, last: null });
    r.max = Math.max(r.max, live[id].value);
    const lt = live[id].lastTrained;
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
  const t = viewTime();
  $('#info-name').textContent = m.name;
  const lv = viewLevels[selected];
  $('#info-level').innerHTML = `<span>Lv.${lv.lv}</span><span>次のLvまで ${(lv.next - lv.xp).toFixed(1)} XP</span>`;
  const rec = recoveryPct(l.value);
  $('#info-rec').textContent = `${rec}%`;
  $('#info-rec').style.color = rec >= 80 ? '#7fd1a8' : rec >= 40 ? '#ffd166' : '#ff6b74';
  $('#info-meter div').style.width = `${rec}%`;
  $('#info-meter div').style.background = $('#info-rec').style.color;
  let status;
  if (l.value < 0.02) {
    status = l.lastTrained === null ? 'まだ鍛えていません' : `しっかり回復（最後に鍛えたのは${fmtAgo(t - l.lastTrained)}）`;
  } else {
    status = rec >= 80 ? `ほぼ回復・完全回復まで ${fmtHoursLeft(l.hoursLeft)}` : `回復中・完全回復まで ${fmtHoursLeft(l.hoursLeft)}`;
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
  stopPlay();
  viewAt = null;
  state.offsetMs += Number(b.dataset.skip) * HOUR;
  commit();
}));
$('#now').addEventListener('click', () => {
  // 未来に付けた記録は「今」より先になるので消える前に確認
  const future = state.log.filter((e) => e.time > Date.now()).length;
  const run = () => {
    state.log = state.log.filter((e) => e.time <= Date.now());
    viewAt = null;
    state.offsetMs = 0;
    commit();
  };
  if (future) askConfirm(`デモ時間中に付けた記録が${future}件あります。今に戻すとそれらは削除されます。`, '今に戻す', run);
  else run();
});
$('#goal-days').addEventListener('change', (e) => { state.goalDays = Number(e.target.value); commit(); });
$('#neglect').addEventListener('change', (e) => { state.showNeglect = e.target.checked; commit(); });
$('#undo').addEventListener('click', () => {
  const t = now();
  for (let i = state.log.length - 1; i >= 0; i--) {
    if (state.log[i].time <= t) { state.log.splice(i, 1); break; }
  }
  commit();
});
$('#reset').addEventListener('click', () => {
  askConfirm('記録・レベル・実績をすべて削除します。よろしいですか？', '削除する', () => {
    state.log = [];
    state.badges = {};
    state.missionDays = {};
    viewAt = null;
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


// ------------------------------------------------------------------ ゲーム要素
function computeGame() {
  const t = now();
  const live = viewAt === null ? loads : computeLoads(state.log, t);
  return gameSnapshot(state.log, t, live, weeklyStats(state.log, t));
}
// 3Dで表示する筋肉レベル（履歴表示中はその時点のレベル）
function computeViewLevels() {
  if (viewAt === null) return game.levels;
  const xp = muscleXP(state.log, viewAt);
  return Object.fromEntries(Object.entries(xp).map(([id, v]) => [id, muscleLevel(v)]));
}
// 新しく取った実績を保存（取り消しても実績は消えない）
function storeBadges() {
  const fresh = [];
  for (const id of game.earned) {
    if (!state.badges[id]) { state.badges[id] = now(); fresh.push(id); }
  }
  return fresh;
}

// 記録の前後を比べて、お祝いを出す
function celebrateChanges(before, after, freshBadges) {
  const items = [];
  const ups = Object.keys(MUSCLES).filter((m) => after.levels[m].lv > before.levels[m].lv);
  for (const m of ups) display[m].gold = 1;
  if (ups.length) {
    items.push({
      big: '💪', t1: 'レベルアップ',
      t2: ups.map((m) => `${MUSCLES[m].name} Lv.${after.levels[m].lv}`).join('・'),
      t3: '積み重ねが形になってきました',
    });
  }
  if (after.player.lv > before.player.lv) {
    const changed = after.title !== before.title;
    items.push({
      big: '⭐', t1: changed ? '新しい称号' : 'レベルアップ', t2: `Lv.${after.player.lv} ${after.title}`,
      t3: changed ? `称号「${after.title}」を手に入れた！` : 'この調子で続けよう',
    });
  }
  const dayKey = String(startOfDay(now()));
  if (after.missionsDone && !state.missionDays[dayKey]) {
    state.missionDays[dayKey] = true;
    items.push({ big: '✅', t1: 'ミッション', t2: '今日のミッション達成' });
  }
  for (const id of freshBadges) {
    const b = BADGES.find((x) => x.id === id);
    items.push({ big: b.icon, t1: '実績', t2: b.name });
  }
  if (items.length) celebrate(items);
}

const celebrateQueue = [];
let celebrating = false;
function celebrate(items) {
  celebrateQueue.push(...items);
  if (!celebrating) nextCelebration();
}
function nextCelebration() {
  const el = $('#celebrate');
  const item = celebrateQueue.shift();
  if (!item) { celebrating = false; return; }
  celebrating = true;
  el.innerHTML = '';
  for (const [cls, text] of [['big', item.big], ['t2', item.t2], ['t1', item.t1]]) {
    const d = document.createElement('span');
    d.className = cls;
    d.textContent = text;
    el.appendChild(d);
  }
  el.classList.add('show');
  setTimeout(() => {
    el.classList.remove('show');
    setTimeout(nextCelebration, 300);
  }, 1800);
}

let badgeDetail = null;
function renderGame() {
  const g = game;
  // プレイヤー
  $('#p-lv').textContent = g.player.lv;
  $('#p-title').textContent = g.title;
  $('#p-xp').style.width = `${Math.round(g.player.progress * 100)}%`;
  const nt = nextTitle(g.player.lv);
  $('#p-next').innerHTML = `次のLvまで ${(g.player.next - g.player.xp).toFixed(1)} XP` + (nt ? `<span class="nt"> ・ Lv.${nt[0]}で新称号</span>` : '');
  const st = $('#p-streak');
  st.textContent = g.streak.days ? `🔥 ${g.streak.days}日連続` : '';
  st.classList.toggle('cold', !g.streak.days);
  if (g.streak.days && !g.streak.today) st.textContent += '（今日まだ）';

  // ミッション
  const done = g.missions.filter((m) => m.cur >= m.goal).length;
  const ms = $('#mission-state');
  ms.textContent = `${done}/${g.missions.length} 達成`;
  ms.classList.toggle('all', done === g.missions.length);
  $('#missions').innerHTML = g.missions.map((m) => {
    const ok = m.cur >= m.goal;
    return `<li class="${ok ? 'done' : ''}"><span class="chk">${ok ? '✓' : ''}</span><span class="lbl">${m.label}</span>
      <span class="cnt">${Math.min(m.cur, m.goal)}/${m.goal}</span><span class="bar"><i style="width:${Math.min(100, (m.cur / m.goal) * 100)}%"></i></span>
      ${m.hint && !ok ? `<span class="hint">例：${m.hint}</span>` : ''}</li>`;
  }).join('');

  // 実績
  const earnedCount = BADGES.filter((b) => state.badges[b.id]).length;
  $('#badge-count').textContent = `${earnedCount}/${BADGES.length}`;
  const recent = now() - 10 * 60 * 1000;
  $('#badges').innerHTML = BADGES.map((b) => {
    const at = state.badges[b.id];
    const cls = at ? (at > recent ? 'badge new' : 'badge') : 'badge locked';
    return `<button class="${cls}" data-id="${b.id}" title="${b.name}：${b.desc}">${b.icon}</button>`;
  }).join('') + '';
  let det = $('#badge-detail');
  if (!det) {
    det = document.createElement('p');
    det.id = 'badge-detail';
    $('#badges').after(det);
  }
  const showBadge = BADGES.find((b) => b.id === badgeDetail);
  if (showBadge) {
    const at = state.badges[showBadge.id];
    det.innerHTML = `${showBadge.icon} <b>${showBadge.name}</b>：${showBadge.desc}${at ? `（${fmtDate(at)} 達成）` : '（未達成）'}`;
  } else {
    det.textContent = 'バッジをタップすると条件が見られます';
  }

  // 筋肉レベル（レベルが高い順）
  $('#levels').innerHTML = Object.entries(g.levels).sort((a, b) => b[1].xp - a[1].xp).map(([id, l]) =>
    `<div class="lvrow"><span class="nm">${MUSCLES[id].name.replace(/（.*）/, '')}</span><span class="lv">Lv.${l.lv}</span>
     <span class="lb"><i style="width:${Math.round(l.progress * 100)}%"></i></span></div>`).join('');
}
$('#badges').addEventListener('click', (e) => {
  const b = e.target.closest('.badge');
  if (!b) return;
  badgeDetail = b.dataset.id;
  renderGame();
});

buildExerciseButtons();
game = computeGame();
viewLevels = computeViewLevels();
storeBadges(); // 既存の記録で取れている実績は静かに登録
saveState(state);
renderPanel();
if (state.log.length) $('#hint').classList.add('hide');

// 実時間でもゆっくり回復するので定期的に再計算
setInterval(refresh, 30000);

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
window.__muscleGlow = { state, get loads() { return loads; }, addEntry: (id, reps, sets = 1) => addEntry(id, reps ?? EXERCISE_BY_ID[id].std, sets), setView, exitHistory, select, turnTo };
