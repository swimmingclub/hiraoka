// 図形を組み合わせたデフォルメ人体モデル。筋肉ごとに別メッシュになっている。
import * as THREE from 'three';
import { MUSCLES } from './data.js';

const SPHERE = new THREE.SphereGeometry(1, 40, 28);

export function createBody() {
  const root = new THREE.Group();
  const muscleMeshes = {}; // id -> Mesh[]
  const muscleMaterials = {}; // id -> Material

  const bodyMat = new THREE.MeshStandardMaterial({ color: 0x272c37, roughness: 0.75, metalness: 0.05 });
  for (const id of Object.keys(MUSCLES)) {
    muscleMaterials[id] = new THREE.MeshStandardMaterial({
      color: 0x58627a, roughness: 0.5, metalness: 0.05, emissive: 0x000000,
    });
    muscleMeshes[id] = [];
  }

  // 楕円体
  function ell(parent, mat, [rx, ry, rz], [x, y, z], [ax = 0, ay = 0, az = 0] = []) {
    const m = new THREE.Mesh(SPHERE, mat);
    m.scale.set(rx, ry, rz);
    m.position.set(x, y, z);
    m.rotation.set(ax, ay, az);
    parent.add(m);
    return m;
  }
  function capsule(parent, mat, r, len, [x, y, z]) {
    const m = new THREE.Mesh(new THREE.CapsuleGeometry(r, len, 8, 24), mat);
    m.position.set(x, y, z);
    parent.add(m);
    return m;
  }
  function muscle(id, parent, size, pos, rot) {
    const m = ell(parent, muscleMaterials[id], size, pos, rot);
    m.userData.muscleId = id;
    muscleMeshes[id].push(m);
    return m;
  }

  // ---- 体幹（左右対称の芯） ----
  ell(root, bodyMat, [0.092, 0.115, 0.1], [0, 1.68, 0.005]);            // 頭
  capsule(root, bodyMat, 0.048, 0.08, [0, 1.535, -0.005]);               // 首
  ell(root, bodyMat, [0.165, 0.25, 0.1], [0, 1.27, 0]);                  // 胸郭
  ell(root, bodyMat, [0.135, 0.15, 0.09], [0, 1.04, 0]);                 // 腰
  ell(root, bodyMat, [0.16, 0.1, 0.1], [0, 0.93, 0]);                    // 骨盤

  // 腹直筋（シックスパック）
  for (const [y, h] of [[1.235, 0.03], [1.165, 0.03], [1.095, 0.03], [1.025, 0.036]]) {
    for (const s of [-1, 1]) muscle('abs', root, [0.029, h, 0.018], [s * 0.032, y, 0.088 - (1.235 - y) * 0.06]);
  }
  // 僧帽筋（首〜背中上部）
  muscle('traps', root, [0.12, 0.085, 0.035], [0, 1.43, -0.075], [0.25, 0, 0]);
  for (const s of [-1, 1]) muscle('traps', root, [0.07, 0.03, 0.05], [s * 0.075, 1.5, -0.025], [0, 0, s * -0.45]);

  // ---- 左右 ----
  for (const s of [-1, 1]) {
    // 大胸筋
    muscle('chest', root, [0.088, 0.062, 0.035], [s * 0.074, 1.375, 0.078], [0, s * 0.3, s * -0.15]);
    // 腹斜筋
    muscle('obliques', root, [0.04, 0.095, 0.06], [s * 0.118, 1.1, 0.025], [0, 0, s * 0.18]);
    // 広背筋
    muscle('lats', root, [0.075, 0.14, 0.035], [s * 0.1, 1.25, -0.072], [0, s * -0.35, s * 0.28]);
    // 脊柱起立筋
    muscle('erector', root, [0.028, 0.13, 0.024], [s * 0.032, 1.09, -0.085]);
    // 大臀筋
    muscle('glutes', root, [0.085, 0.085, 0.06], [s * 0.075, 0.9, -0.07]);
    // 三角筋
    muscle('shoulders', root, [0.06, 0.068, 0.064], [s * 0.212, 1.425, 0]);

    // 腕（肩を支点に少し外に開く）
    const arm = new THREE.Group();
    arm.position.set(s * 0.215, 1.42, 0);
    arm.rotation.z = s * 0.2;
    root.add(arm);
    capsule(arm, bodyMat, 0.04, 0.22, [0, -0.16, 0]);                   // 上腕の芯
    muscle('biceps', arm, [0.036, 0.095, 0.034], [0, -0.17, 0.022]);
    muscle('triceps', arm, [0.04, 0.11, 0.034], [0, -0.155, -0.022]);
    const fore = new THREE.Group();
    fore.position.set(0, -0.3, 0);
    fore.rotation.z = s * -0.08;
    arm.add(fore);
    capsule(fore, bodyMat, 0.032, 0.2, [0, -0.13, 0]);                  // 前腕の芯
    muscle('forearms', fore, [0.04, 0.095, 0.036], [0, -0.09, 0.006]);
    ell(fore, bodyMat, [0.03, 0.06, 0.042], [0, -0.3, 0.01]);           // 手

    // 脚
    const leg = new THREE.Group();
    leg.position.set(s * 0.088, 0.88, 0);
    leg.rotation.z = s * 0.025;
    root.add(leg);
    capsule(leg, bodyMat, 0.07, 0.3, [0, -0.2, 0]);                     // 太ももの芯
    muscle('quads', leg, [0.064, 0.17, 0.052], [0, -0.2, 0.03]);
    muscle('hamstrings', leg, [0.058, 0.16, 0.046], [0, -0.21, -0.032]);
    const shin = new THREE.Group();
    shin.position.set(0, -0.41, 0);
    shin.rotation.z = s * -0.03;
    leg.add(shin);
    ell(shin, bodyMat, [0.05, 0.045, 0.05], [0, 0, 0.012]);             // 膝
    capsule(shin, bodyMat, 0.044, 0.3, [0, -0.2, 0]);                   // すねの芯
    muscle('calves', shin, [0.048, 0.1, 0.045], [0, -0.13, -0.028]);
    ell(shin, bodyMat, [0.045, 0.03, 0.1], [0, -0.395, 0.04]);          // 足
  }

  root.traverse((o) => { if (o.isMesh) { o.castShadow = true; } });
  return { root, muscleMeshes, muscleMaterials, bodyMat };
}
