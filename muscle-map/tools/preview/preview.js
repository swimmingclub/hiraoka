// 変換したモデルの見た目確認用（筋肉IDごとに色分けして表示）
import * as THREE from 'three';
import { GLTFLoader } from 'three/examples/jsm/loaders/GLTFLoader.js';
import { MeshoptDecoder } from 'three/examples/jsm/libs/meshopt_decoder.module.js';

const r = new THREE.WebGLRenderer({ antialias: true });
r.setSize(900, 900);
document.body.appendChild(r.domElement);
const scene = new THREE.Scene();
scene.background = new THREE.Color(0x111418);
scene.add(new THREE.HemisphereLight(0xffffff, 0x333333, 1.2));
const d = new THREE.DirectionalLight(0xffffff, 2);
d.position.set(1, 2, 3);
scene.add(d);
const d2 = new THREE.DirectionalLight(0xffffff, 1.2);
d2.position.set(-1, 1, -3);
scene.add(d2);
const cam = new THREE.PerspectiveCamera(30, 1, 0.1, 20);
const COLORS = {
  bone: 0xd8d0c0, context: 0x7a3b36, chest: 0xff0000, shoulders: 0xff8800, biceps: 0xffff00, triceps: 0x00ffff,
  forearms: 0x88ff00, abs: 0x00ff00, obliques: 0x008800, traps: 0x0088ff, lats: 0xff00ff, erector: 0x8800ff,
  glutes: 0xff0088, quads: 0x0000ff, hamstrings: 0x00ff88, calves: 0xffffff,
};
new GLTFLoader().setMeshoptDecoder(MeshoptDecoder).load('/assets/body.glb', (g) => {
  g.scene.traverse((o) => {
    if (o.isMesh) o.material = new THREE.MeshStandardMaterial({ color: COLORS[o.name] ?? 0x888888, roughness: 0.6 });
  });
  scene.add(g.scene);
  window.show = (az, zoom = 1, y = 0.9) => {
    cam.position.set((Math.sin(az) * 4.2) / zoom, y, (Math.cos(az) * 4.2) / zoom);
    cam.lookAt(0, y, 0);
    r.render(scene, cam);
  };
  window.ready = true;
}, undefined, (e) => { window.loadError = String(e); });
