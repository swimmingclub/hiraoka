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
  { id: 'pushup',   name: '腕立てふせ',     icon: '🙇', unit: '回', std: 10, tip: '頭からかかとまで一直線。胸が床に近づくまで下ろす', load: { chest: 1.0, triceps: 0.7, shoulders: 0.5, abs: 0.3 } },
  { id: 'crunch',   name: '腹筋（クランチ）', icon: '🔥', unit: '回', std: 15, tip: '腰は床につけたまま、おへそをのぞき込むように背中を丸める', load: { abs: 1.0, obliques: 0.4 } },
  { id: 'squat',    name: 'スクワット',     icon: '🦵', unit: '回', std: 15, tip: 'お尻を後ろに引き、膝はつま先と同じ向き。太ももが床と平行まで', load: { quads: 1.0, glutes: 0.9, hamstrings: 0.4, erector: 0.3, calves: 0.2 } },
  { id: 'plank',    name: 'プランク',       icon: '🧱', unit: '秒', std: 30, tip: '肘は肩の真下。お尻が上がったり下がったりしないように', load: { abs: 0.8, obliques: 0.6, shoulders: 0.3, erector: 0.3 } },
  { id: 'pullup',   name: '懸垂',           icon: '🧗', unit: '回', std: 5, tip: '肩を下げて胸をバーに近づける。反動を使わない', load: { lats: 1.0, biceps: 0.8, traps: 0.5, forearms: 0.5, shoulders: 0.3 } },
  { id: 'lunge',    name: 'ランジ',         icon: '🚶', unit: '回', std: 10, tip: '前の膝が90度になるまで下ろし、上体はまっすぐ', load: { quads: 0.9, glutes: 0.9, hamstrings: 0.5, calves: 0.3 } },
  { id: 'backext',  name: '背筋',           icon: '🦅', unit: '回', std: 15, tip: '反りすぎず、頭から腰まで一直線になる高さまで上げる', load: { erector: 1.0, glutes: 0.5, hamstrings: 0.4, traps: 0.2 } },
  { id: 'dips',     name: 'ディップス',     icon: '🪑', unit: '回', std: 10, tip: '肘を後ろに曲げ、肩がすくまない深さまで下ろす', load: { triceps: 1.0, chest: 0.6, shoulders: 0.4 } },
  { id: 'curl',     name: 'アームカール',   icon: '💪', unit: '回', std: 12, tip: '肘を体の横に固定し、ゆっくり下ろす', load: { biceps: 1.0, forearms: 0.5 } },
  { id: 'press',    name: 'ショルダープレス', icon: '🏋️', unit: '回', std: 10, tip: '腰を反らさず、耳の横を通して真上に押し上げる', load: { shoulders: 1.0, triceps: 0.5, traps: 0.3 } },
  { id: 'sideplank', name: 'サイドプランク', icon: '📐', unit: '秒', std: 30, tip: '肘は肩の真下。頭から足まで横一直線をキープ', load: { obliques: 1.0, abs: 0.4, shoulders: 0.3 } },
  { id: 'calf',     name: 'カーフレイズ',   icon: '🦶', unit: '回', std: 20, tip: 'かかとを高く上げて一瞬止め、ゆっくり下ろす', load: { calves: 1.0 } },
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
