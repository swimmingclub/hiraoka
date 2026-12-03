// 解剖モデル（BodyParts3D 由来, CC BY 4.0）から、アプリ用の軽い GLB を作る。
//   node tools/build-model.mjs  →  assets/body.glb
// 筋肉はアプリの筋肉ID（src/data.js の MUSCLES）ごとに1メッシュにまとめる。
// それ以外の筋肉は "context"、骨は "bone" として1メッシュずつ。
import { readFileSync, mkdirSync } from 'node:fs';
import { gunzipSync } from 'node:zlib';
import { Document, NodeIO } from '@gltf-transform/core';
import { ALL_EXTENSIONS, EXTMeshoptCompression } from '@gltf-transform/extensions';
import { quantize, reorder } from '@gltf-transform/functions';
import { MeshoptDecoder, MeshoptEncoder, MeshoptSimplifier } from 'meshoptimizer';

await Promise.all([MeshoptDecoder.ready, MeshoptEncoder.ready, MeshoptSimplifier.ready]);

// ---- アプリの筋肉ID ← BodyParts3D の名前
const RULES = [
  ['chest', /pectoralis major/],
  ['shoulders', /deltoid/],
  ['biceps', /biceps brachii|brachialis$|^(right|left) brachialis/],
  ['triceps', /triceps brachii|anconeus/],
  ['forearms', /brachioradialis|carpi|digitorum superficialis|digitorum profundus|extensor digitorum|palmaris longus|pronator teres|supinator|pollicis longus/],
  ['obliques', /external oblique|internal oblique/],
  ['traps', /trapezius/],
  ['erector', /iliocostalis|longissimus|spinalis/],
  ['glutes', /gluteus maximus|gluteus medius/],
  ['quads', /rectus femoris|vastus/],
  ['hamstrings', /biceps femoris|semitendinosus|semimembranosus/],
  ['calves', /gastrocnemius|soleus/],
];
const classify = (name) => {
  const n = name.toLowerCase();
  for (const [id, re] of RULES) if (re.test(n)) return id;
  return null;
};

const groups = new Map(); // id -> { pos: number[], nrm: number[], idx: number[] }
function group(id) {
  if (!groups.has(id)) groups.set(id, { pos: [], nrm: [], idx: [] });
  return groups.get(id);
}
function append(id, pos, nrm, idx) {
  const g = group(id);
  const base = g.pos.length / 3;
  for (let i = 0; i < pos.length; i++) g.pos.push(pos[i]);
  for (let i = 0; i < nrm.length; i++) g.nrm.push(nrm[i]);
  for (let i = 0; i < idx.length; i++) g.idx.push(idx[i] + base);
}

// 外腹斜筋は腱膜ごとお腹の正面を覆うので、正面中央は削って腹直筋を見せる
const TRIM = { obliques: (x, y, z) => !(Math.abs(x) < 0.085 && z > 0.03) };

// ---- 1) @dagno/anatomy-model（筋肉が個別に分かれている）
const DG = 'node_modules/@dagno/anatomy-model/model/';
const atlas = JSON.parse(readFileSync(DG + 'atlas.json', 'utf8'));
const chunks = atlas.chunks.map((c) => gunzipSync(readFileSync(DG + c.gzip)));
const MUSCLE_WORDS = /tibialis|fibularis|peroneus|extensor|flexor|hallucis|muscle|abductor|adductor|lumbrical|interosse/i;
const SKIP_BONE = /tooth|teeth|incisor|canine|premolar|molar|hyoid|ossicle|malleus|incus|stapes|cartilage/i;
for (const p of atlas.parts) {
  let id = null;
  // 一部の筋肉（前脛骨筋など）が skeletal に分類されているので名前でも判定する
  const looksMuscle = MUSCLE_WORDS.test(p.name);
  if (p.system === 'muscular' || (p.system === 'skeletal' && looksMuscle)) id = classify(p.name) || 'context';
  else if (p.system === 'skeletal' && !SKIP_BONE.test(p.name)) id = 'bone';
  if (!id) continue;
  const buf = chunks[p.chunk];
  const pos = new Float32Array(buf.buffer, buf.byteOffset + p.positions, p.vertexCount * 3);
  const n16 = new Int16Array(buf.buffer.slice(buf.byteOffset + p.normals, buf.byteOffset + p.normals + p.vertexCount * 6));
  const nrm = Array.from(n16, (v) => Math.max(v / 32767, -1));
  let idx = new Uint32Array(buf.buffer.slice(buf.byteOffset + p.indices, buf.byteOffset + p.indices + p.indexCount * 4));
  if (TRIM[id]) idx = pickTriangles({ pos, idx }, TRIM[id]).idx;
  append(id, pos, nrm, idx);
}

// ---- 2) open-anatomy-3d から、dagno に無い腹直筋・広背筋を補う
const io = new NodeIO().registerExtensions(ALL_EXTENSIONS)
  .registerDependencies({ 'meshopt.decoder': MeshoptDecoder, 'meshopt.encoder': MeshoptEncoder });
const oa = await io.read('node_modules/open-anatomy-3d/models/anatomy-male.glb');
function oaMesh(name) {
  const node = oa.getRoot().listNodes().find((n) => n.getName() === name);
  const prim = node.getMesh().listPrimitives()[0];
  const m = node.getWorldMatrix();
  const P = prim.getAttribute('POSITION');
  const N = prim.getAttribute('NORMAL');
  const pos = [];
  const nrm = [];
  const v = [0, 0, 0];
  for (let i = 0; i < P.getCount(); i++) {
    P.getElement(i, v);
    pos.push(m[0] * v[0] + m[4] * v[1] + m[8] * v[2] + m[12], m[1] * v[0] + m[5] * v[1] + m[9] * v[2] + m[13], m[2] * v[0] + m[6] * v[1] + m[10] * v[2] + m[14]);
    N.getElement(i, v);
    const l = Math.hypot(v[0], v[1], v[2]) || 1;
    nrm.push(v[0] / l, v[1] / l, v[2] / l);
  }
  return { pos, nrm, idx: Array.from(prim.getIndices().getArray()) };
}
// 三角形ごとに振り分ける（pred(重心x, y, z) が true のものだけ取る）
function pickTriangles(mesh, pred) {
  const idx = [];
  for (let t = 0; t < mesh.idx.length; t += 3) {
    let cx = 0, cy = 0, cz = 0;
    for (let k = 0; k < 3; k++) {
      const i = mesh.idx[t + k] * 3;
      cx += mesh.pos[i] / 3; cy += mesh.pos[i + 1] / 3; cz += mesh.pos[i + 2] / 3;
    }
    if (pred(cx, cy, cz)) idx.push(mesh.idx[t], mesh.idx[t + 1], mesh.idx[t + 2]);
  }
  return { pos: mesh.pos, nrm: mesh.nrm, idx };
}
// 腹直筋 = 腹壁筋群の正面中央 / 広背筋 = 肩帯筋群のうち背中側の下半分
const SPLIT = {
  abs: (x, y, z) => Math.abs(x) < 0.08 && z > 0.02,
  lats: (x, y, z) => z < -0.03 && y < 1.33,
};
{
  const abd = oaMesh('abdominal_muscles');
  const r = pickTriangles(abd, SPLIT.abs);
  append('abs', r.pos, r.nrm, r.idx);
  for (const side of ['shoulder_muscles_l', 'shoulder_muscles_r']) {
    const b = oaMesh(side);
    const l = pickTriangles(b, SPLIT.lats);
    append('lats', l.pos, l.nrm, l.idx);
  }
}

// ---- 3) 軽量化して GLB に書き出す
const TARGET = { context: 0.35, bone: 0.25 }; // 残す三角形の割合（筋肉は 0.5）
const doc = new Document();
const buffer = doc.createBuffer();
const scene = doc.createScene('body');
let totalTris = 0;
for (const [id, g] of groups) {
  const pos = new Float32Array(g.pos);
  let idx = new Uint32Array(g.idx);
  const ratio = TARGET[id] ?? 0.5;
  const [simplified] = MeshoptSimplifier.simplify(idx, pos, 3, Math.floor((idx.length * ratio) / 3) * 3, 0.004, ['LockBorder']);
  idx = simplified;
  totalTris += idx.length / 3;
  const prim = doc.createPrimitive()
    .setAttribute('POSITION', doc.createAccessor().setType('VEC3').setArray(pos).setBuffer(buffer))
    .setAttribute('NORMAL', doc.createAccessor().setType('VEC3').setArray(new Float32Array(g.nrm)).setBuffer(buffer))
    .setIndices(doc.createAccessor().setType('SCALAR').setArray(idx).setBuffer(buffer));
  const mesh = doc.createMesh(id).addPrimitive(prim);
  scene.addChild(doc.createNode(id).setMesh(mesh));
  console.log(id.padEnd(11), String(idx.length / 3).padStart(7), 'tris');
}
console.log('total', totalTris);

const { weld, prune } = await import('@gltf-transform/functions');
await doc.transform(prune(), reorder({ encoder: MeshoptEncoder }), quantize({ quantizePosition: 14, quantizeNormal: 8 }));
doc.createExtension(EXTMeshoptCompression).setRequired(true).setEncoderOptions({ method: EXTMeshoptCompression.EncoderMethod.FILTER });
mkdirSync('assets', { recursive: true });
await io.write('assets/body.glb', doc);
console.log('assets/body.glb', (readFileSync('assets/body.glb').length / 1024 / 1024).toFixed(2), 'MB');
