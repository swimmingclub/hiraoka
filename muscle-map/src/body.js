// 解剖モデル（BodyParts3D 由来）を読み込む。GLB は build 時に base64 で埋め込まれる。
// tools/build-model.mjs が、アプリの筋肉IDごとに1メッシュ＋その他の筋肉(context)＋骨(bone) を作っている。
import * as THREE from 'three';
import { GLTFLoader } from 'three/examples/jsm/loaders/GLTFLoader.js';
import { MeshoptDecoder } from 'three/examples/jsm/libs/meshopt_decoder.module.js';
import { MUSCLES } from './data.js';

/* global __BODY_GLB__ */
export const ATTRIBUTION = '解剖モデル: BodyParts3D © DBCLS (CC BY 4.0)、open-anatomy-3d・@dagno/anatomy-model による加工版を改変';

function decodeBase64(b64) {
  const bin = atob(b64);
  const out = new Uint8Array(bin.length);
  for (let i = 0; i < bin.length; i++) out[i] = bin.charCodeAt(i);
  return out.buffer;
}

// body.root / muscleMeshes / muscleMaterials は読み込み後に中身が入る
export function createBody() {
  const root = new THREE.Group();
  const muscleMeshes = {};
  const muscleMaterials = {};
  for (const id of Object.keys(MUSCLES)) {
    muscleMaterials[id] = new THREE.MeshPhysicalMaterial({
      color: 0x857270, roughness: 0.5, metalness: 0,
      clearcoat: 0.3, clearcoatRoughness: 0.55, // 筋膜のうっすらしたツヤ
      sheen: 0.25, sheenColor: 0xffc8c0, sheenRoughness: 0.6,
    });
    muscleMeshes[id] = [];
  }
  const contextMat = new THREE.MeshPhysicalMaterial({ color: 0x5f504d, roughness: 0.55, clearcoat: 0.2, clearcoatRoughness: 0.6, sheen: 0.3, sheenColor: 0xd8a8a0 });
  const boneMat = new THREE.MeshStandardMaterial({ color: 0xbdb2a0, roughness: 0.65 });

  const ready = (async () => {
    await MeshoptDecoder.ready;
    const loader = new GLTFLoader().setMeshoptDecoder(MeshoptDecoder);
    const gltf = await loader.parseAsync(decodeBase64(__BODY_GLB__), '');
    gltf.scene.traverse((o) => {
      if (!o.isMesh) return;
      const id = o.name;
      if (muscleMaterials[id]) {
        o.material = muscleMaterials[id];
        o.userData.muscleId = id;
        muscleMeshes[id].push(o);
      } else {
        o.material = id === 'bone' ? boneMat : contextMat;
      }
    });
    root.add(gltf.scene);
  })();

  return { root, muscleMeshes, muscleMaterials, ready };
}
