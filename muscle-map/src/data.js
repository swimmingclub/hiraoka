// 筋肉と筋トレ種目のデータ。
// recoveryHours: 負荷がゼロに戻るまでの目安時間（大きい筋肉ほど長め）
// side: カメラを自動で向けるときに使う（front / back / both）
export const MUSCLES = {
  chest:      { name: '大胸筋',           region: 'chest',     side: 'front', recoveryHours: 60 },
  shoulders:  { name: '三角筋',           region: 'shoulders', side: 'both',  recoveryHours: 48 },
  biceps:     { name: '上腕二頭筋',       region: 'arms',      side: 'front', recoveryHours: 48 },
  triceps:    { name: '上腕三頭筋',       region: 'arms',      side: 'back',  recoveryHours: 48 },
  forearms:   { name: '前腕筋群',         region: 'arms',      side: 'both',  recoveryHours: 36 },
  abs:        { name: '腹直筋',           region: 'core',      side: 'front', recoveryHours: 36 },
  obliques:   { name: '腹斜筋',           region: 'core',      side: 'front', recoveryHours: 36 },
  traps:      { name: '僧帽筋',           region: 'back',      side: 'back',  recoveryHours: 48 },
  lats:       { name: '広背筋',           region: 'back',      side: 'back',  recoveryHours: 60 },
  erector:    { name: '脊柱起立筋',       region: 'back',      side: 'back',  recoveryHours: 60 },
  glutes:     { name: '大臀筋',           region: 'legs',      side: 'back',  recoveryHours: 72 },
  quads:      { name: '大腿四頭筋',       region: 'legs',      side: 'front', recoveryHours: 72 },
  hamstrings: { name: 'ハムストリングス', region: 'legs',      side: 'back',  recoveryHours: 72 },
  calves:     { name: '下腿三頭筋（ふくらはぎ）', region: 'legs', side: 'back', recoveryHours: 36 },
};

export const REGIONS = {
  chest: '胸',
  shoulders: '肩',
  arms: '腕',
  core: 'お腹',
  back: '背中',
  legs: '脚',
};

// load: 標準回数（std）を1セットやったときの負荷（主働筋 = 1.0、補助筋 = 0.2〜0.9）
// unit: 回 or 秒。std より多く/少なくやると負荷も増減する（0.3〜2倍）
export const EXERCISES = [
  { id: 'pushup',   name: '腕立てふせ',     icon: '🙇', unit: '回', std: 10, load: { chest: 1.0, triceps: 0.7, shoulders: 0.5, abs: 0.3 } },
  { id: 'crunch',   name: '腹筋（クランチ）', icon: '🔥', unit: '回', std: 15, load: { abs: 1.0, obliques: 0.4 } },
  { id: 'squat',    name: 'スクワット',     icon: '🦵', unit: '回', std: 15, load: { quads: 1.0, glutes: 0.9, hamstrings: 0.4, erector: 0.3, calves: 0.2 } },
  { id: 'plank',    name: 'プランク',       icon: '🧱', unit: '秒', std: 30, load: { abs: 0.8, obliques: 0.6, shoulders: 0.3, erector: 0.3 } },
  { id: 'pullup',   name: '懸垂',           icon: '🧗', unit: '回', std: 5, load: { lats: 1.0, biceps: 0.8, traps: 0.5, forearms: 0.5, shoulders: 0.3 } },
  { id: 'lunge',    name: 'ランジ',         icon: '🚶', unit: '回', std: 10, load: { quads: 0.9, glutes: 0.9, hamstrings: 0.5, calves: 0.3 } },
  { id: 'backext',  name: '背筋',           icon: '🦅', unit: '回', std: 15, load: { erector: 1.0, glutes: 0.5, hamstrings: 0.4, traps: 0.2 } },
  { id: 'dips',     name: 'ディップス',     icon: '🪑', unit: '回', std: 10, load: { triceps: 1.0, chest: 0.6, shoulders: 0.4 } },
  { id: 'curl',     name: 'アームカール',   icon: '💪', unit: '回', std: 12, load: { biceps: 1.0, forearms: 0.5 } },
  { id: 'press',    name: 'ショルダープレス', icon: '🏋️', unit: '回', std: 10, load: { shoulders: 1.0, triceps: 0.5, traps: 0.3 } },
  { id: 'sideplank', name: 'サイドプランク', icon: '📐', unit: '秒', std: 30, load: { obliques: 1.0, abs: 0.4, shoulders: 0.3 } },
  { id: 'calf',     name: 'カーフレイズ',   icon: '🦶', unit: '回', std: 20, load: { calves: 1.0 } },
];

export const EXERCISE_BY_ID = Object.fromEntries(EXERCISES.map((e) => [e.id, e]));

export const REGION_COLORS = {
  chest: '#ff5a5f',
  shoulders: '#ffa94d',
  arms: '#ffd43b',
  core: '#69db7c',
  back: '#4dabf7',
  legs: '#b197fc',
};

// 1回の記録（回数×セット）が標準1セットの何倍の負荷か
export function entryFactor(entry) {
  const ex = EXERCISE_BY_ID[entry.exerciseId];
  const sets = entry.sets ?? 1;
  if (!ex || entry.reps == null) return sets;
  return sets * Math.min(2, Math.max(0.3, entry.reps / ex.std));
}
