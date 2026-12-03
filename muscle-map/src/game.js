// ゲーム要素：筋肉レベル・プレイヤーレベル・連続日数・ミッション・実績
import { MUSCLES, REGIONS, EXERCISES, EXERCISE_BY_ID, entryFactor } from './data.js';
import { startOfDay } from './state.js';

const DAY = 864e5;

// 経験値 → レベル。Lv n に必要な累計XP = k × (n-1)^2
function levelFrom(xp, k) {
  const lv = Math.floor(Math.sqrt(xp / k)) + 1;
  const base = k * (lv - 1) ** 2;
  const next = k * lv ** 2;
  return { lv, xp, base, next, progress: (xp - base) / (next - base) };
}
export const muscleLevel = (xp) => levelFrom(xp, 2);
export const playerLevel = (xp) => levelFrom(xp, 6);

const TITLES = [
  [1, '筋トレビギナー'],
  [3, 'ルーキー'],
  [5, '見習いトレーニー'],
  [8, '一人前トレーニー'],
  [12, '筋肉の伝道師'],
  [16, '鋼の肉体'],
  [20, '筋肉レジェンド'],
];
export function titleFor(lv) {
  let t = TITLES[0][1];
  for (const [min, name] of TITLES) if (lv >= min) t = name;
  return t;
}
export function nextTitle(lv) {
  return TITLES.find(([min]) => min > lv) || null;
}

// 筋肉ごとの累計経験値（回復で減らない）
export function muscleXP(log, now) {
  const xp = Object.fromEntries(Object.keys(MUSCLES).map((id) => [id, 0]));
  for (const e of log) {
    const ex = EXERCISE_BY_ID[e.exerciseId];
    if (!ex || e.time > now) continue;
    const f = entryFactor(e);
    for (const [m, w] of Object.entries(ex.load)) xp[m] += w * f;
  }
  return xp;
}

// 今日（または昨日）から何日連続で記録しているか
export function streakDays(log, now) {
  const days = new Set(log.filter((e) => e.time <= now).map((e) => startOfDay(e.time)));
  let d = startOfDay(now);
  if (!days.has(d)) d = startOfDay(d - DAY / 2);
  let n = 0;
  while (days.has(d)) {
    n++;
    d = startOfDay(d - DAY / 2);
  }
  return { days: n, today: days.has(startOfDay(now)) };
}

// ---------------------------------------------------------------- 今日のミッション
const mainRegion = (ex) => MUSCLES[Object.entries(ex.load).sort((a, b) => b[1] - a[1])[0][0]].region;

export function dailyMissions(log, now, week) {
  const start = startOfDay(now);
  const today = log.filter((e) => e.time >= start && e.time <= now);
  const sets = today.reduce((a, e) => a + (e.sets ?? 1), 0);
  const kinds = new Set(today.map((e) => e.exerciseId)).size;

  // 今週いちばん少ない部位を「今日の重点部位」にする
  const order = Object.keys(REGIONS);
  const dayIdx = Math.floor(start / DAY);
  const focus = order
    .map((r, i) => [r, week.regionVolume[r] || 0, (i + dayIdx) % order.length])
    .sort((a, b) => a[1] - b[1] || a[2] - b[2])[0][0];
  const focusSets = today.filter((e) => mainRegion(EXERCISE_BY_ID[e.exerciseId]) === focus)
    .reduce((a, e) => a + (e.sets ?? 1), 0);
  const focusEx = EXERCISES.filter((ex) => mainRegion(ex) === focus).map((ex) => ex.name).slice(0, 2).join('・');

  return [
    { id: 'sets', label: '今日 6セットやる', cur: sets, goal: 6 },
    { id: 'focus', label: `重点部位「${REGIONS[focus]}」を3セット`, hint: focusEx, cur: focusSets, goal: 3 },
    { id: 'kinds', label: '3種類の種目をやる', cur: kinds, goal: 3 },
  ];
}

// ---------------------------------------------------------------- 実績
export const BADGES = [
  { id: 'first', icon: '👟', name: 'はじめの一歩', desc: '初めて記録する', check: (c) => c.totalSets >= 1 },
  { id: 'stack3', icon: '🔥', name: '重ねがけ', desc: '1つの筋肉に3種目の負荷を同時にかける',
    check: (c) => Object.values(c.loads).some((l) => Object.keys(l.byExercise).length >= 3) },
  { id: 'max', icon: '💥', name: '超・効いてる', desc: '1つの筋肉の負荷を3以上にする', check: (c) => Object.values(c.loads).some((l) => l.value >= 3) },
  { id: 'allred', icon: '🟥', name: '全身真っ赤', desc: '全部の筋肉を同時に光らせる', check: (c) => Object.values(c.loads).every((l) => l.value >= 0.3) },
  { id: 'streak3', icon: '📅', name: '三日坊主卒業', desc: '3日連続で記録する', check: (c) => c.streak >= 3 },
  { id: 'streak7', icon: '🗓️', name: '1週間皆勤', desc: '7日連続で記録する', check: (c) => c.streak >= 7 },
  { id: 'allex', icon: '🎯', name: '全種目制覇', desc: '12種目すべてを記録する', check: (c) => c.kinds >= EXERCISES.length },
  { id: 'balance', icon: '⚖️', name: 'バランス王', desc: '1週間で6部位すべてをボリューム3以上にする',
    check: (c) => Object.keys(REGIONS).every((r) => (c.week.regionVolume[r] || 0) >= 3) },
  { id: 'mission', icon: '✅', name: 'ミッションコンプ', desc: '今日のミッションを全部達成する', check: (c) => c.missionsDone },
  { id: 'sets100', icon: '💯', name: '100セット', desc: '累計100セットやる', check: (c) => c.totalSets >= 100 },
  { id: 'lv5', icon: '⭐', name: '鍛え上げた筋肉', desc: 'どれか1つの筋肉をLv.5にする', check: (c) => Object.values(c.levels).some((l) => l.lv >= 5) },
  { id: 'all3', icon: '🏆', name: '全身Lv.3', desc: '全部の筋肉をLv.3以上にする', check: (c) => Object.values(c.levels).every((l) => l.lv >= 3) },
];

// 画面に必要なゲーム情報をまとめて計算
export function gameSnapshot(log, now, loads, week) {
  const xp = muscleXP(log, now);
  const levels = Object.fromEntries(Object.entries(xp).map(([id, v]) => [id, muscleLevel(v)]));
  const totalXP = Object.values(xp).reduce((a, b) => a + b, 0);
  const past = log.filter((e) => e.time <= now);
  const totalSets = past.reduce((a, e) => a + (e.sets ?? 1), 0);
  const streak = streakDays(log, now);
  const missions = dailyMissions(log, now, week);
  const missionsDone = missions.every((m) => m.cur >= m.goal);
  const player = playerLevel(totalXP);
  const ctx = {
    loads, levels, week, totalSets, streak: streak.days, missionsDone,
    kinds: new Set(past.map((e) => e.exerciseId)).size,
  };
  const earned = BADGES.filter((b) => b.check(ctx)).map((b) => b.id);
  return { xp, levels, player, title: titleFor(player.lv), streak, missions, missionsDone, earned, totalSets };
}
