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

// load: 1セットあたりの負荷（主働筋 = 1.0、補助筋 = 0.2〜0.9）
export const EXERCISES = [
  { id: 'pushup',   name: '腕立てふせ',     icon: '🙇', load: { chest: 1.0, triceps: 0.7, shoulders: 0.5, abs: 0.3 } },
  { id: 'crunch',   name: '腹筋（クランチ）', icon: '🔥', load: { abs: 1.0, obliques: 0.4 } },
  { id: 'squat',    name: 'スクワット',     icon: '🦵', load: { quads: 1.0, glutes: 0.9, hamstrings: 0.4, erector: 0.3, calves: 0.2 } },
  { id: 'plank',    name: 'プランク',       icon: '🧱', load: { abs: 0.8, obliques: 0.6, shoulders: 0.3, erector: 0.3 } },
  { id: 'pullup',   name: '懸垂',           icon: '🧗', load: { lats: 1.0, biceps: 0.8, traps: 0.5, forearms: 0.5, shoulders: 0.3 } },
  { id: 'lunge',    name: 'ランジ',         icon: '🚶', load: { quads: 0.9, glutes: 0.9, hamstrings: 0.5, calves: 0.3 } },
  { id: 'backext',  name: '背筋',           icon: '🦅', load: { erector: 1.0, glutes: 0.5, hamstrings: 0.4, traps: 0.2 } },
  { id: 'dips',     name: 'ディップス',     icon: '🪑', load: { triceps: 1.0, chest: 0.6, shoulders: 0.4 } },
  { id: 'curl',     name: 'アームカール',   icon: '💪', load: { biceps: 1.0, forearms: 0.5 } },
  { id: 'press',    name: 'ショルダープレス', icon: '🏋️', load: { shoulders: 1.0, triceps: 0.5, traps: 0.3 } },
  { id: 'sideplank', name: 'サイドプランク', icon: '📐', load: { obliques: 1.0, abs: 0.4, shoulders: 0.3 } },
  { id: 'calf',     name: 'カーフレイズ',   icon: '🦶', load: { calves: 1.0 } },
];

export const EXERCISE_BY_ID = Object.fromEntries(EXERCISES.map((e) => [e.id, e]));
