// 記録と負荷計算（UI や 3D に依存しない部分）
import { MUSCLES, EXERCISE_BY_ID, entryFactor } from './data.js';

const STORAGE_KEY = 'muscle-glow-v1';
const HOUR = 3600 * 1000;
export const NEGLECT_DAYS = 5;

export function loadState() {
  try {
    const s = JSON.parse(localStorage.getItem(STORAGE_KEY));
    if (s && Array.isArray(s.log)) {
      return { log: s.log, offsetMs: s.offsetMs || 0, showNeglect: !!s.showNeglect, lastInput: s.lastInput || {},
        badges: s.badges || {}, missionDays: s.missionDays || {}, goalDays: s.goalDays || 3 };
    }
  } catch (_) { /* ignore */ }
  return { log: [], offsetMs: 0, showNeglect: false, lastInput: {}, badges: {}, missionDays: {}, goalDays: 3 };
}

export function saveState(state) {
  try { localStorage.setItem(STORAGE_KEY, JSON.stringify(state)); } catch (_) { /* ignore */ }
}

// 回復は線形：時間が経つほど負荷が減り、recoveryHours でゼロになる
function remainingFactor(muscleId, ageMs) {
  const r = MUSCLES[muscleId].recoveryHours * HOUR;
  if (ageMs < 0) return 0;
  return Math.max(0, 1 - ageMs / r);
}

// 各筋肉の現在の負荷・内訳・回復までの残り時間・最後に鍛えた時刻を計算
export function computeLoads(log, now) {
  const result = {};
  for (const id of Object.keys(MUSCLES)) {
    result[id] = { value: 0, raw: 0, byExercise: {}, hoursLeft: 0, lastTrained: null };
  }
  for (const entry of log) {
    const ex = EXERCISE_BY_ID[entry.exerciseId];
    if (!ex || entry.time > now) continue;
    const age = now - entry.time;
    const factor = entryFactor(entry);
    for (const [mid, w] of Object.entries(ex.load)) {
      const m = result[mid];
      if (m.lastTrained === null || entry.time > m.lastTrained) m.lastTrained = entry.time;
      const f = remainingFactor(mid, age);
      if (f <= 0) continue;
      const v = w * factor * f;
      m.value += v;
      m.raw += w * factor;
      const b = (m.byExercise[ex.id] ||= { sets: 0, value: 0 });
      b.sets += entry.sets ?? 1;
      b.value += v;
      m.hoursLeft = Math.max(m.hoursLeft, MUSCLES[mid].recoveryHours - age / HOUR);
    }
  }
  return result;
}

export function isNeglected(load, now) {
  return load.value < 0.05 && (load.lastTrained === null || now - load.lastTrained > NEGLECT_DAYS * 24 * HOUR);
}

// ローカル日付の 0:00
export function startOfDay(t) {
  const d = new Date(t);
  d.setHours(0, 0, 0, 0);
  return d.getTime();
}

// 直近7日間（今日を含む）の日別セット数と部位別ボリューム
export function weeklyStats(log, now) {
  const today = startOfDay(now);
  const days = [];
  for (let i = 6; i >= 0; i--) {
    const d = new Date(today);
    d.setDate(d.getDate() - i);
    const start = d.getTime();
    const e = new Date(start);
    e.setDate(e.getDate() + 1);
    days.push({ start, end: e.getTime(), sets: 0, byRegion: {} });
  }
  const regionVolume = {};
  for (const entry of log) {
    if (entry.time > now) continue;
    const day = days.find((d) => entry.time >= d.start && entry.time < d.end);
    if (!day) continue;
    const ex = EXERCISE_BY_ID[entry.exerciseId];
    if (!ex) continue;
    const sets = entry.sets ?? 1;
    const factor = entryFactor(entry);
    day.sets += sets;
    // その日のセット数を、主に効く部位（負荷が最大の筋肉の部位）に割り当てる
    const [mainMuscle] = Object.entries(ex.load).sort((a, b) => b[1] - a[1])[0];
    const mainRegion = MUSCLES[mainMuscle].region;
    day.byRegion[mainRegion] = (day.byRegion[mainRegion] || 0) + sets;
    for (const [mid, w] of Object.entries(ex.load)) {
      const r = MUSCLES[mid].region;
      regionVolume[r] = (regionVolume[r] || 0) + w * factor;
    }
  }
  return { days, regionVolume };
}

// 回復度（%）。負荷 0 で 100%、負荷 1 で約67%、負荷 3（標準3セット直後）で約30%
export const recoveryPct = (value) => Math.round(100 * Math.exp(-Math.max(0, value) / 2.5));

// 今週（月曜はじまり）にトレーニングした日数
export function daysTrainedThisWeek(log, now) {
  const d = new Date(startOfDay(now));
  d.setDate(d.getDate() - ((d.getDay() + 6) % 7));
  const monday = d.getTime();
  return new Set(log.filter((e) => e.time >= monday && e.time <= now).map((e) => startOfDay(e.time))).size;
}

// ---- GitHub 風の積み上げカレンダー用
// 日ごとのセット数（0:00 のタイムスタンプ → { sets, kinds: {種目ID: セット数} }）
export function dailyTotals(log, now) {
  const map = new Map();
  for (const e of log) {
    if (e.time > now) continue;
    const d = startOfDay(e.time);
    const v = map.get(d) || { sets: 0, kinds: {} };
    const s = e.sets ?? 1;
    v.sets += s;
    v.kinds[e.exerciseId] = (v.kinds[e.exerciseId] || 0) + s;
    map.set(d, v);
  }
  return map;
}

// セット数 → 色の濃さ 0〜4
export const heatLevel = (sets) => (sets <= 0 ? 0 : sets <= 3 ? 1 : sets <= 6 ? 2 : sets <= 11 ? 3 : 4);

// 前日（ローカル日付）の 0:00。夏時間でもずれないよう Date で計算
export function prevDay(t) {
  const d = new Date(t);
  d.setDate(d.getDate() - 1);
  return d.getTime();
}

// 累計日数・いまの連続・最長連続・累計セット
export function heatStats(totals, now) {
  const days = [...totals.keys()].sort((a, b) => a - b);
  let longest = 0, run = 0, prev = null;
  for (const d of days) {
    run = prev !== null && prevDay(d) === prev ? run + 1 : 1;
    longest = Math.max(longest, run);
    prev = d;
  }
  let cur = 0;
  let d = startOfDay(now);
  if (!totals.has(d)) d = prevDay(d); // 今日まだでも昨日まで続いていれば連続中
  while (totals.has(d)) { cur++; d = prevDay(d); }
  let sets = 0;
  for (const v of totals.values()) sets += v.sets;
  return { days: days.length, current: cur, longest, sets };
}
