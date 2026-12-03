// 記録と負荷計算（UI や 3D に依存しない部分）
import { MUSCLES, EXERCISE_BY_ID } from './data.js';

const STORAGE_KEY = 'muscle-glow-v1';
const HOUR = 3600 * 1000;
export const NEGLECT_DAYS = 5;

export function loadState() {
  try {
    const s = JSON.parse(localStorage.getItem(STORAGE_KEY));
    if (s && Array.isArray(s.log)) return { log: s.log, offsetMs: s.offsetMs || 0, showNeglect: !!s.showNeglect };
  } catch (_) { /* ignore */ }
  return { log: [], offsetMs: 0, showNeglect: false };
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
    for (const [mid, w] of Object.entries(ex.load)) {
      const m = result[mid];
      if (m.lastTrained === null || entry.time > m.lastTrained) m.lastTrained = entry.time;
      const f = remainingFactor(mid, age);
      if (f <= 0) continue;
      const v = w * f;
      m.value += v;
      m.raw += w;
      const b = (m.byExercise[ex.id] ||= { sets: 0, value: 0 });
      b.sets += 1;
      b.value += v;
      m.hoursLeft = Math.max(m.hoursLeft, MUSCLES[mid].recoveryHours - age / HOUR);
    }
  }
  return result;
}

export function isNeglected(load, now) {
  return load.value < 0.05 && (load.lastTrained === null || now - load.lastTrained > NEGLECT_DAYS * 24 * HOUR);
}
