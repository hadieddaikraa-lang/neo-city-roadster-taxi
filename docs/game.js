import * as THREE from 'three';

// ============================================================================
// NEO CITY 2099 — Tesla Roadster Taxi (3D WebGL Edition)
// 3 Full Playable Floors Everywhere + Exact Ramps + SpaceX Propulsion + Roll
// ============================================================================

const FLOOR1_Y = 18;
const FLOOR2_Y = 36;
const ROAD_W = 18;
const X_ROADS = [-560, -390, -220, -60, 100, 270, 440, 600];
const Z_ROADS = [-540, -370, -200, -40, 120, 290, 460, 620];
const DISTRICTS = [
  'Centre Néon', 'Corniche Océan', 'Parc Central', 'Spatioport',
  'Quartier Solaire', 'Tour Apex', 'District Cyber', 'Plaza Étoile',
  'Promenade Vektor', 'Dôme Nova', 'Cité Zénith'
];

// Persistent Storage Keys
const STORAGE_PR = 'neocity2099_pr_v1';
const STORAGE_SETTINGS = 'neocity2099_settings_v1';

const defaultPR = { bestScore: 0, bestCourses: 0, bestCombo: 1, maxSpeed: 0, totalKm: 0 };
const defaultSettings = { volume: 0.75, sensitivity: 1.0, quality: 'high', paint: '#f3f5f8' };

let prData = loadJSON(STORAGE_PR, defaultPR);
let settings = loadJSON(STORAGE_SETTINGS, defaultSettings);

function loadJSON(key, fallback) {
  try {
    const raw = localStorage.getItem(key);
    return raw ? { ...fallback, ...JSON.parse(raw) } : { ...fallback };
  } catch {
    return { ...fallback };
  }
}

function saveJSON(key, data) {
  try {
    localStorage.setItem(key, JSON.stringify(data));
  } catch { /* ignore */ }
}

// ============================================================================
// Procedural WebAudio SFX Engine
// ============================================================================
class SoundFX {
  constructor() {
    this.ctx = null;
    this.engineOsc = null;
    this.engineGain = null;
    this.thrusterGain = null;
  }

  unlock() {
    if (!this.ctx) {
      const AC = window.AudioContext || window.webkitAudioContext;
      if (!AC) return;
      this.ctx = new AC();
      this.setupLoops();
    }
    if (this.ctx && this.ctx.state === 'suspended') {
      this.ctx.resume();
    }
  }

  setupLoops() {
    if (!this.ctx) return;
    // Electric motor hum
    this.engineOsc = this.ctx.createOscillator();
    this.engineOsc.type = 'triangle';
    this.engineOsc.frequency.value = 70;
    this.engineGain = this.ctx.createGain();
    this.engineGain.gain.value = 0;
    this.engineOsc.connect(this.engineGain).connect(this.ctx.destination);
    this.engineOsc.start();

    // SpaceX thruster noise loop
    const bufLen = this.ctx.sampleRate;
    const buf = this.ctx.createBuffer(1, bufLen, this.ctx.sampleRate);
    const data = buf.getChannelData(0);
    for (let i = 0; i < bufLen; i++) data[i] = Math.random() * 2 - 1;
    const noise = this.ctx.createBufferSource();
    noise.buffer = buf;
    noise.loop = true;

    const filter = this.ctx.createBiquadFilter();
    filter.type = 'bandpass';
    filter.frequency.value = 380;
    filter.Q.value = 0.8;

    this.thrusterGain = this.ctx.createGain();
    this.thrusterGain.gain.value = 0;
    noise.connect(filter).connect(this.thrusterGain).connect(this.ctx.destination);
    noise.start();
  }

  updateContinuous(speedRatio, isThrusting, playing) {
    if (!this.ctx || !this.engineGain || !this.thrusterGain) return;
    const vol = settings.volume;
    const targetEng = playing ? vol * (0.02 + speedRatio * 0.06) : 0;
    const targetFreq = 65 + speedRatio * 185;
    this.engineOsc.frequency.setTargetAtTime(targetFreq, this.ctx.currentTime, 0.05);
    this.engineGain.gain.setTargetAtTime(targetEng, this.ctx.currentTime, 0.06);

    const targetThr = playing && isThrusting ? vol * 0.14 : 0;
    this.thrusterGain.gain.setTargetAtTime(targetThr, this.ctx.currentTime, 0.04);
  }

  playTone(freq, endFreq, duration, type = 'sine', volScale = 0.15) {
    if (!this.ctx || settings.volume <= 0.01) return;
    const t = this.ctx.currentTime;
    const osc = this.ctx.createOscillator();
    const g = this.ctx.createGain();
    osc.type = type;
    osc.frequency.setValueAtTime(freq, t);
    osc.frequency.exponentialRampToValueAtTime(Math.max(30, endFreq), t + duration);
    g.gain.setValueAtTime(settings.volume * volScale, t);
    g.gain.exponentialRampToValueAtTime(0.001, t + duration);
    osc.connect(g).connect(this.ctx.destination);
    osc.start(t);
    osc.stop(t + duration);
  }

  playPickup() { this.playTone(440, 880, 0.24, 'triangle', 0.18); }
  playDropoff() {
    this.playTone(523, 784, 0.18, 'triangle', 0.2);
    setTimeout(() => this.playTone(784, 1175, 0.28, 'sine', 0.2), 110);
  }
  playRoll() { this.playTone(260, 640, 0.30, 'sawtooth', 0.10); }
  playBoost() { this.playTone(320, 1280, 0.35, 'sawtooth', 0.14); }
  playHit() { this.playTone(150, 42, 0.22, 'square', 0.16); }
}

const sfx = new SoundFX();

// ============================================================================
// Three.js Scene, Lighting & Sunny Sky
// ============================================================================
const canvas = document.getElementById('game-canvas');
const renderer = new THREE.WebGLRenderer({ canvas, antialias: true, powerPreference: 'high-performance' });
renderer.setPixelRatio(Math.min(window.devicePixelRatio, 2));
renderer.setSize(window.innerWidth, window.innerHeight);
renderer.shadowMap.enabled = true;
renderer.shadowMap.type = THREE.PCFSoftShadowMap;
renderer.toneMapping = THREE.ACESFilmicToneMapping;
renderer.toneMappingExposure = 1.15;

const scene = new THREE.Scene();
scene.background = new THREE.Color(0x74c2f7);
scene.fog = new THREE.Fog(0x98d6fb, 340, 1550);

const camera = new THREE.PerspectiveCamera(62, window.innerWidth / window.innerHeight, 0.5, 2200);

const hemiLight = new THREE.HemisphereLight(0xbbe6ff, 0x3b4d63, 0.95);
scene.add(hemiLight);

const sunLight = new THREE.DirectionalLight(0xfff5de, 1.85);
sunLight.position.set(280, 420, -220);
sunLight.castShadow = true;
sunLight.shadow.mapSize.set(2048, 2048);
sunLight.shadow.camera.near = 20;
sunLight.shadow.camera.far = 1200;
const dShadow = 260;
sunLight.shadow.camera.left = -dShadow;
sunLight.shadow.camera.right = dShadow;
sunLight.shadow.camera.top = dShadow;
sunLight.shadow.camera.bottom = -dShadow;
scene.add(sunLight);
scene.add(sunLight.target);

// ============================================================================
// World Geometry Collections (Used for Both Rendering & Fast Physics)
// ============================================================================
const elevatedDecks = []; // { minX, maxX, minZ, maxZ, y }
const ramps = [];         // { minX, maxX, minZ, maxZ, startZ, endZ, startY, endY, isStunt }
const buildingBoxes = []; // { minX, maxX, minZ, maxZ, topY }
const boostRings = [];    // { x, y, z, mesh, cooldown }
const jumpHurdles = [];   // { x, y, z, radiusX, radiusZ, topY, cooldown }
const movingBeams = [];   // { x, y, z, rotY, width, phase, barMesh, cooldown }
const trafficCars = [];   // { x, y, z, dirX, dirZ, speed, start, len, mesh }
const stops = [];         // { id, name, district, tier, x, y, z }

// Shared Materials
const matAsphalt = new THREE.MeshStandardMaterial({ color: 0x222938, roughness: 0.85, metalness: 0.1 });
const matSidewalk = new THREE.MeshStandardMaterial({ color: 0xc9d4e3, roughness: 0.8 });
const matSlate = new THREE.MeshStandardMaterial({ color: 0x334157, roughness: 0.7, metalness: 0.25 });
const matStripe = new THREE.MeshStandardMaterial({ color: 0xf4f7fc, emissive: 0x222833, roughness: 0.5 });
const matCyanNeon = new THREE.MeshStandardMaterial({ color: 0x1ae0ff, emissive: 0x0ec8f5, emissiveIntensity: 0.9 });
const matGoldNeon = new THREE.MeshStandardMaterial({ color: 0xffcc22, emissive: 0xffa800, emissiveIntensity: 0.9 });
const matOrangeNeon = new THREE.MeshStandardMaterial({ color: 0xff6b1a, emissive: 0xff4500, emissiveIntensity: 1.0 });
const matWater = new THREE.MeshStandardMaterial({ color: 0x0ea5e9, roughness: 0.18, metalness: 0.35 });
const matSand = new THREE.MeshStandardMaterial({ color: 0xf2d99b, roughness: 0.95 });
const matGrass = new THREE.MeshStandardMaterial({ color: 0x3eb46e, roughness: 0.9 });

const boxGeo = new THREE.BoxGeometry(1, 1, 1);

function addBoxMesh(parent, mat, x, y, z, w, h, d, castShadow = false, receiveShadow = true) {
  const m = new THREE.Mesh(boxGeo, mat);
  m.position.set(x, y, z);
  m.scale.set(w, h, d);
  m.castShadow = castShadow;
  m.receiveShadow = receiveShadow;
  parent.add(m);
  return m;
}

function addExactRamp(parent, cx, botZ, topZ, botY, topY, width, railMat, isStunt = false) {
  const dz = topZ - botZ;
  const dy = topY - botY;
  const len = Math.hypot(dz, dy);
  const pitch = Math.atan2(dy, Math.abs(dz));
  const dirSign = dz >= 0 ? 1 : -1;

  const group = new THREE.Group();
  group.position.set(cx, (botY + topY) * 0.5 - 0.32, (botZ + topZ) * 0.5);
  group.rotation.x = -dirSign * pitch;

  addBoxMesh(group, matAsphalt, 0, 0, 0, width, 0.72, len + 0.8, true, true);
  addBoxMesh(group, railMat, -width * 0.5 + 0.35, 0.52, 0, 0.45, 0.45, len, false, false);
  addBoxMesh(group, railMat, width * 0.5 - 0.35, 0.52, 0, 0.45, 0.45, len, false, false);
  if (isStunt) {
    for (let k = -2; k <= 2; k++) {
      addBoxMesh(group, matGoldNeon, 0, 0.40, k * (len * 0.17), width * 0.46, 0.1, 1.3, false, false);
    }
  } else {
    addBoxMesh(group, matStripe, 0, 0.39, 0, 0.42, 0.08, len * 0.88, false, false);
  }
  parent.add(group);

  ramps.push({
    minX: cx - width * 0.5 - 0.8,
    maxX: cx + width * 0.5 + 0.8,
    minZ: Math.min(botZ, topZ) - 1.5,
    maxZ: Math.max(botZ, topZ) + 1.5,
    startZ: botZ,
    endZ: topZ,
    startY: botY,
    endY: topY,
    isStunt
  });
}

function isNearPark(x, z) {
  return x > -340 && x < -120 && z > -320 && z < -120;
}

function isNearSpaceport(x, z) {
  return x > 360 && x < 630 && z > -560 && z < -180;
}

// ============================================================================
// Build Full NEO CITY 2099 (3 Floors Everywhere!)
// ============================================================================
function buildCityWorld() {
  const world = new THREE.Group();
  scene.add(world);

  // 1. Base Ground Landmass
  addBoxMesh(world, matAsphalt, 20, -1, 40, 1520, 2, 1520, false, true);

  // 2. South Ocean, Beach, Palms & Pier
  addBoxMesh(world, matWater, 20, -0.35, -830, 2200, 0.6, 480, false, true);
  addBoxMesh(world, matSand, 20, 0.04, -585, 1540, 0.25, 48, false, true);
  // Pier into the ocean
  addBoxMesh(world, matSidewalk, 100, 0.55, -670, 22, 1.1, 180, true, true);
  addBoxMesh(world, matAsphalt, 100, 1.13, -670, 15, 0.08, 176, false, true);
  addBoxMesh(world, matCyanNeon, 110.5, 1.35, -670, 0.5, 0.5, 180);
  addBoxMesh(world, matCyanNeon, 89.5, 1.35, -670, 0.5, 0.5, 180);

  // 3. Central Park & Lake
  addBoxMesh(world, matGrass, -230, 0.06, -220, 200, 0.22, 180, false, true);
  addBoxMesh(world, matWater, -230, 0.20, -220, 105, 0.12, 74, false, true);
  // Park Bridge
  addBoxMesh(world, matSidewalk, -220, 0.48, -220, 14, 0.6, 86, true, true);

  // 4. Spaceport District & Starship Rocket
  addBoxMesh(world, matSlate, 490, 0.06, -370, 240, 0.22, 340, false, true);
  addBoxMesh(world, matAsphalt, 470, 0.16, -370, 36, 0.16, 310, false, true);
  for (let z = -500; z <= -240; z += 24) {
    addBoxMesh(world, matStripe, 470, 0.25, z, 1.1, 0.05, 11);
  }
  // 48m Starship Monument
  const starship = new THREE.Group();
  starship.position.set(555, 0, -390);
  const hull = new THREE.Mesh(new THREE.CylinderGeometry(3.8, 5.0, 40, 12), new THREE.MeshStandardMaterial({ color: 0xe6edf7, metalness: 0.75, roughness: 0.25 }));
  hull.position.y = 20;
  hull.castShadow = true;
  starship.add(hull);
  const nose = new THREE.Mesh(new THREE.ConeGeometry(3.8, 12, 12), new THREE.MeshStandardMaterial({ color: 0xd0dae8, metalness: 0.7, roughness: 0.3 }));
  nose.position.y = 46;
  starship.add(nose);
  world.add(starship);
  buildingBoxes.push({ minX: 547, maxX: 563, minZ: -398, maxZ: -382, topY: 52 });

  // 5. Street Markings (Ground Étage 0)
  for (const x of X_ROADS) {
    for (let z = -520; z <= 610; z += 26) {
      if (isNearPark(x, z)) continue;
      addBoxMesh(world, matStripe, x, 0.04, z, 0.36, 0.04, 10);
    }
  }
  for (const z of Z_ROADS) {
    for (let x = -540; x <= 590; x += 26) {
      if (isNearPark(x, z)) continue;
      addBoxMesh(world, matStripe, x, 0.04, z, 10, 0.04, 0.36);
    }
  }

  // 6. ÉTAGE 1 (Y = 18m) & ÉTAGE 2 (Y = 36m) EVERYWHERE ON ALL 8 N-S & ALL 8 E-W CORRIDORS!
  const xMin = X_ROADS[0], xMax = X_ROADS[X_ROADS.length - 1];
  const zMin = Z_ROADS[0], zMax = Z_ROADS[Z_ROADS.length - 1];
  const xSpan = xMax - xMin + ROAD_W;
  const zSpan = zMax - zMin + ROAD_W;
  const xMid = (xMin + xMax) * 0.5;
  const zMid = (zMin + zMax) * 0.5;

  const tiers = [
    { y: FLOOR1_Y, railMat: matCyanNeon, pillarToGround: true },
    { y: FLOOR2_Y, railMat: matGoldNeon, pillarToGround: false }
  ];

  for (const tier of tiers) {
    // N-S corridors
    for (const x of X_ROADS) {
      addBoxMesh(world, matAsphalt, x, tier.y - 0.38, zMid, ROAD_W, 0.76, zSpan, true, true);
      addBoxMesh(world, matSlate, x, tier.y - 0.88, zMid, ROAD_W - 1.5, 0.35, zSpan, false, false);
      elevatedDecks.push({ minX: x - ROAD_W * 0.5, maxX: x + ROAD_W * 0.5, minZ: zMin - 10, maxZ: zMax + 10, y: tier.y });

      // Segmented rails & stripes strictly between Z_ROADS so intersections stay 100% open
      for (let j = 0; j < Z_ROADS.length - 1; j++) {
        const za = Z_ROADS[j] + 11;
        const zb = Z_ROADS[j + 1] - 11;
        const segLen = zb - za;
        const zc = (za + zb) * 0.5;
        addBoxMesh(world, tier.railMat, x - ROAD_W * 0.5 + 0.35, tier.y + 0.24, zc, 0.38, 0.42, segLen);
        addBoxMesh(world, tier.railMat, x + ROAD_W * 0.5 - 0.35, tier.y + 0.24, zc, 0.38, 0.42, segLen);
        addBoxMesh(world, matStripe, x, tier.y + 0.03, zc, 0.36, 0.05, segLen * 0.55);

        if (tier.pillarToGround && j % 2 === 0 && !isNearPark(x, zc)) {
          addBoxMesh(world, matSlate, x - ROAD_W * 0.42, FLOOR1_Y * 0.5, zc, 1.3, FLOOR1_Y, 1.3, true, true);
          addBoxMesh(world, matSlate, x + ROAD_W * 0.42, FLOOR1_Y * 0.5, zc, 1.3, FLOOR1_Y, 1.3, true, true);
        } else if (!tier.pillarToGround && j % 2 === 1 && !isNearPark(x, zc)) {
          addBoxMesh(world, matSlate, x - ROAD_W * 0.42, FLOOR1_Y + FLOOR1_Y * 0.5, zc, 1.1, FLOOR1_Y, 1.1, false, true);
          addBoxMesh(world, matSlate, x + ROAD_W * 0.42, FLOOR1_Y + FLOOR1_Y * 0.5, zc, 1.1, FLOOR1_Y, 1.1, false, true);
        }
      }
    }

    // E-W corridors
    for (const z of Z_ROADS) {
      addBoxMesh(world, matAsphalt, xMid, tier.y - 0.38, z, xSpan, 0.76, ROAD_W, true, true);
      addBoxMesh(world, matSlate, xMid, tier.y - 0.88, z, xSpan, 0.35, ROAD_W - 1.5, false, false);
      elevatedDecks.push({ minX: xMin - 10, maxX: xMax + 10, minZ: z - ROAD_W * 0.5, maxZ: z + ROAD_W * 0.5, y: tier.y });

      for (let i = 0; i < X_ROADS.length - 1; i++) {
        const xa = X_ROADS[i] + 11;
        const xb = X_ROADS[i + 1] - 11;
        const segLen = xb - xa;
        const xc = (xa + xb) * 0.5;
        addBoxMesh(world, tier.railMat, xc, tier.y + 0.24, z - ROAD_W * 0.5 + 0.35, segLen, 0.42, 0.38);
        addBoxMesh(world, tier.railMat, xc, tier.y + 0.24, z + ROAD_W * 0.5 - 0.35, segLen, 0.42, 0.38);
        addBoxMesh(world, matStripe, xc, tier.y + 0.03, z, segLen * 0.55, 0.05, 0.36);
      }
    }
  }

  // 7. 12 Sky-Plazas + 24 Exact Side-Lane Access Ramps (0<->1 and 1<->2 everywhere!)
  const plazaNodes = [
    [-560, -370], [-560, 290], [-390, 120], [-220, -40],
    [-220, 460], [-60, -370], [-60, 120], [-60, 620],
    [100, -200], [100, 290], [270, 120], [440, 460],
    [600, -40], [600, 460]
  ];

  plazaNodes.forEach(([px, pz], idx) => {
    for (const tier of tiers) {
      addBoxMesh(world, matSlate, px, tier.y - 0.85, pz, 48, 1.5, 48, true, true);
      addBoxMesh(world, matAsphalt, px, tier.y + 0.02, pz, 44, 0.14, 44, false, true);
      addBoxMesh(world, tier.railMat, px, tier.y - 0.18, pz, 49, 0.32, 49, false, false);
      elevatedDecks.push({ minX: px - 25, maxX: px + 25, minZ: pz - 25, maxZ: pz + 25, y: tier.y });
    }

    if (idx < 12) {
      // Étage 0 -> 1 side-lane ramp (East side +15m)
      addExactRamp(world, px + 15, pz - 96, pz - 22, 0, FLOOR1_Y, 11, matCyanNeon, false);
      // Apron joining Étage 1 deck to Étage 1->2 ramp foot
      addBoxMesh(world, matAsphalt, px - 9, FLOOR1_Y - 0.38, pz - 98, 18, 0.76, 16, true, true);
      elevatedDecks.push({ minX: px - 22, maxX: px, minZ: pz - 108, maxZ: pz - 88, y: FLOOR1_Y });
      // Étage 1 -> 2 side-lane ramp (West side -15m)
      addExactRamp(world, px - 15, pz - 96, pz - 22, FLOOR1_Y, FLOOR2_Y, 11, matGoldNeon, false);
    }
  });

  // 8. 12 Orange Stunt Jump Ramps + Spinning Boost Rings across all 3 tiers!
  const stuntList = [
    [100, 0, -560, -538], [-60, 0, 30, 52], [-60, 0, 210, 232],
    [-390, 0, -110, -88], [270, 0, 30, 52], [440, 0, 200, 222],
    [100, 1, -720, -700], [-60, FLOOR1_Y, 180, 202], [270, FLOOR1_Y, -120, -98],
    [-390, FLOOR1_Y, 340, 362], [-60, FLOOR2_Y, 180, 202], [440, FLOOR2_Y, 200, 222]
  ];
  const torusGeo = new THREE.TorusGeometry(6.5, 0.55, 8, 24);
  for (const [sx, sy, bz, tz] of stuntList) {
    addExactRamp(world, sx, bz, tz, sy, sy + 5.2, 12, matOrangeNeon, true);
    const ring = new THREE.Mesh(torusGeo, sy >= FLOOR2_Y ? matGoldNeon : matCyanNeon);
    ring.position.set(sx, sy + 9.2, tz + 14);
    world.add(ring);
    boostRings.push({ x: sx, y: sy + 9.2, z: tz + 14, mesh: ring, cooldown: 0 });
  }

  // Extra aerial boost rings
  const skyRings = [
    [-220, FLOOR1_Y + 6, 120], [100, FLOOR2_Y + 6, -40], [600, FLOOR1_Y + 6, 290], [-560, FLOOR2_Y + 6, 120]
  ];
  for (const [rx, ry, rz] of skyRings) {
    const ring = new THREE.Mesh(torusGeo, matCyanNeon);
    ring.position.set(rx, ry, rz);
    world.add(ring);
    boostRings.push({ x: rx, y: ry, z: rz, mesh: ring, cooldown: 0 });
  }

  // 9. Stylized Low-Poly Buildings (InstancedMesh for ultra-fast 60 FPS!)
  const bodyColors = [0xe8eff8, 0xd8e4f2, 0xc3d5ea, 0xf2f6fc];
  const bMat = new THREE.MeshStandardMaterial({ color: 0xffffff, roughness: 0.65, metalness: 0.15 });
  const winMat = new THREE.MeshStandardMaterial({ color: 0x3ae2ff, emissive: 0x1ac8ff, emissiveIntensity: 0.65 });
  const bTransforms = [];
  const winTransforms = [];
  let seed = 2099;
  const rand = () => {
    seed = (seed * 16807) % 2147483647;
    return (seed - 1) / 2147483646;
  };

  for (let ix = 0; ix < X_ROADS.length - 1; ix++) {
    for (let iz = 0; iz < Z_ROADS.length - 1; iz++) {
      const cx = (X_ROADS[ix] + X_ROADS[ix + 1]) * 0.5;
      const cz = (Z_ROADS[iz] + Z_ROADS[iz + 1]) * 0.5;
      if (isNearPark(cx, cz) || isNearSpaceport(cx, cz)) continue;

      // Skip if too close to any Sky-Plaza or ramp lane
      const nearRamp = plazaNodes.some(([px, pz]) => Math.abs(cx - px) < 42 && cz > pz - 115 && cz < pz + 42);
      if (nearRamp) continue;

      // Sidewalk block pad
      const bw = X_ROADS[ix + 1] - X_ROADS[ix] - ROAD_W - 4;
      const bd = Z_ROADS[iz + 1] - Z_ROADS[iz] - ROAD_W - 4;
      addBoxMesh(world, matSidewalk, cx, 0.14, cz, bw, 0.28, bd, false, true);

      // 1-2 towers per block
      const h1 = 22 + rand() * 58;
      const w1 = 22 + rand() * 14;
      const d1 = 22 + rand() * 14;
      const bx = cx + (rand() - 0.5) * 34;
      const bz = cz + (rand() - 0.5) * 34;
      const m4 = new THREE.Matrix4().compose(new THREE.Vector3(bx, h1 * 0.5, bz), new THREE.Quaternion(), new THREE.Vector3(w1, h1, d1));
      const color = new THREE.Color(bodyColors[Math.floor(rand() * bodyColors.length)]);
      bTransforms.push({ m4, color });

      const wm4 = new THREE.Matrix4().compose(new THREE.Vector3(bx, h1 * 0.72, bz), new THREE.Quaternion(), new THREE.Vector3(w1 + 0.5, 2.2, d1 + 0.5));
      winTransforms.push(wm4);

      buildingBoxes.push({
        minX: bx - w1 * 0.5,
        maxX: bx + w1 * 0.5,
        minZ: bz - d1 * 0.5,
        maxZ: bz + d1 * 0.5,
        topY: h1
      });
    }
  }

  const bInst = new THREE.InstancedMesh(boxGeo, bMat, bTransforms.length);
  bInst.castShadow = true;
  bInst.receiveShadow = true;
  bTransforms.forEach((item, i) => {
    bInst.setMatrixAt(i, item.m4);
    bInst.setColorAt(i, item.color);
  });
  bInst.instanceMatrix.needsUpdate = true;
  if (bInst.instanceColor) bInst.instanceColor.needsUpdate = true;
  world.add(bInst);

  const wInst = new THREE.InstancedMesh(boxGeo, winMat, winTransforms.length);
  winTransforms.forEach((m4, i) => wInst.setMatrixAt(i, m4));
  wInst.instanceMatrix.needsUpdate = true;
  world.add(wInst);

  // Palm trees along the beach & park
  const trunkMat = new THREE.MeshStandardMaterial({ color: 0x7a5230, roughness: 0.9 });
  const leafMat = new THREE.MeshStandardMaterial({ color: 0x2ec463, roughness: 0.8 });
  for (let x = -520; x <= 560; x += 65) {
    if (Math.abs(x - 100) < 25) continue;
    const palm = new THREE.Group();
    palm.position.set(x, 0.1, -578);
    addBoxMesh(palm, trunkMat, 0, 3.8, 0, 0.65, 7.6, 0.65, true);
    addBoxMesh(palm, leafMat, 0, 7.6, 0, 5.2, 0.7, 1.4);
    addBoxMesh(palm, leafMat, 0, 7.6, 0, 1.4, 0.7, 5.2);
    world.add(palm);
  }

  // 10. Propulsion Obstacles (Jump Hurdles + Overhead Moving Laser Beams across all 3 tiers!)
  const hurdleMat = new THREE.MeshStandardMaterial({ color: 0xff3b52, emissive: 0xff1e38, emissiveIntensity: 0.85, transparent: true, opacity: 0.88 });
  for (let i = 0; i < 36; i++) {
    const tier = i % 3;
    const y = tier === 0 ? 0 : (tier === 1 ? FLOOR1_Y : FLOOR2_Y);
    const ns = i % 2 === 0;
    const coord = ns ? X_ROADS[i % X_ROADS.length] : Z_ROADS[i % Z_ROADS.length];
    let along = -440 + ((i * 157) % 960);
    if (Math.abs(along) < 70 && Math.abs(coord) < 70) along += 120;
    const x = ns ? coord : along;
    const z = ns ? along : coord;
    if (isNearPark(x, z)) continue;

    const g = new THREE.Group();
    g.position.set(x, y, z);
    if (!ns) g.rotation.y = Math.PI * 0.5;
    addBoxMesh(g, hurdleMat, 0, 1.15, 0, 13.5, 2.2, 0.9);
    addBoxMesh(g, matSlate, -6.9, 1.5, 0, 0.8, 3.0, 1.2);
    addBoxMesh(g, matSlate, 6.9, 1.5, 0, 0.8, 3.0, 1.2);
    world.add(g);

    jumpHurdles.push({
      x, y, z,
      radiusX: ns ? 6.8 : 0.9,
      radiusZ: ns ? 0.9 : 6.8,
      topY: y + 2.35,
      cooldown: 0
    });
  }

  // 12 Moving Overhead Laser Beams
  const beamSpots = [
    [-60, 0, 190], [100, 0, -280], [-390, 0, 200], [440, 0, -90],
    [-60, FLOOR1_Y, 200], [270, FLOOR1_Y, 370], [-390, FLOOR1_Y, -110], [600, FLOOR1_Y, 190],
    [-60, FLOOR2_Y, 200], [100, FLOOR2_Y, 370], [-220, FLOOR2_Y, -110], [440, FLOOR2_Y, 370]
  ];
  beamSpots.forEach(([bx, by, bz], i) => {
    const g = new THREE.Group();
    g.position.set(bx, by, bz);
    addBoxMesh(g, matSlate, -7.8, 4.2, 0, 0.9, 8.4, 0.9);
    addBoxMesh(g, matSlate, 7.8, 4.2, 0, 0.9, 8.4, 0.9);
    const bar = addBoxMesh(g, hurdleMat, 0, 3.5, 0, 15.2, 0.65, 0.65);
    world.add(g);
    movingBeams.push({ x: bx, y: by, z: bz, width: 15, phase: i * 0.9, barMesh: bar, cooldown: 0 });
  });

  // 11. AI Traffic Cars across Étage 0, Étage 1 & Étage 2
  const trafficMatList = [
    new THREE.MeshStandardMaterial({ color: 0x3b82f6, roughness: 0.4 }),
    new THREE.MeshStandardMaterial({ color: 0xf59e0b, roughness: 0.4 }),
    new THREE.MeshStandardMaterial({ color: 0x10b981, roughness: 0.4 }),
    new THREE.MeshStandardMaterial({ color: 0xec4899, roughness: 0.4 })
  ];
  const laneConfigs = [
    { x: -220 + 4.5, y: 0, start: -480, dirZ: 1, dirX: 0, len: 1020 },
    { x: 100 - 4.5, y: 0, start: 540, dirZ: -1, dirX: 0, len: 1020 },
    { z: 120 + 4.5, y: 0, start: -480, dirZ: 0, dirX: 1, len: 1020 },
    { x: -60 + 4.5, y: FLOOR1_Y, start: -480, dirZ: 1, dirX: 0, len: 1020 },
    { x: 270 - 4.5, y: FLOOR1_Y, start: 540, dirZ: -1, dirX: 0, len: 1020 },
    { x: 100 + 4.5, y: FLOOR2_Y, start: -480, dirZ: 1, dirX: 0, len: 1020 },
    { z: 290 - 4.5, y: FLOOR2_Y, start: 540, dirZ: 0, dirX: -1, len: 1020 }
  ];
  laneConfigs.forEach((lane, lIdx) => {
    for (let c = 0; c < 4; c++) {
      const m = new THREE.Group();
      addBoxMesh(m, trafficMatList[(lIdx + c) % trafficMatList.length], 0, 0.75, 0, 2.0, 1.0, 4.3, true);
      addBoxMesh(m, matSlate, 0, 1.35, -0.1, 1.65, 0.55, 2.1);
      if (lane.dirX !== 0) m.rotation.y = lane.dirX > 0 ? Math.PI * 0.5 : -Math.PI * 0.5;
      else if (lane.dirZ < 0) m.rotation.y = Math.PI;
      world.add(m);
      const offset = (c / 4) * lane.len;
      const sx = lane.dirX !== 0 ? lane.start + lane.dirX * offset : lane.x;
      const sz = lane.dirZ !== 0 ? lane.start + lane.dirZ * offset : lane.z;
      m.position.set(sx, lane.y, sz);
      trafficCars.push({ ...lane, x: sx, z: sz, progress: offset, speed: 24 + (lIdx % 3) * 6, mesh: m });
    }
  });

  // 12. 36 Taxi Stops across Étage 0, Étage 1 & Étage 2!
  const addStop = (name, district, tier, x, z) => {
    const y = tier === 0 ? 0 : (tier === 1 ? FLOOR1_Y : FLOOR2_Y);
    stops.push({ id: stops.length, name, district, tier, x, y, z });
  };

  // Étage 0
  addStop('Boulevard Central (Rue)', 'Centre Néon', 0, -60, -40);
  addStop('Jetée de l\'Océan (Plage)', 'Corniche Océan', 0, 100, -720);
  addStop('Corniche des Palmiers (Rue)', 'Corniche Océan', 0, -220, -540);
  addStop('Parc Central Lac (Rue)', 'Parc Central', 0, -220, -140);
  addStop('Spatioport Starship (Piste)', 'Spatioport', 0, 470, -370);
  addStop('Quartier Ouest (Rue)', 'District Cyber', 0, -560, 120);
  addStop('Plaza Étoile Sud (Rue)', 'Plaza Étoile', 0, 270, -200);
  addStop('Tour Apex Nord (Rue)', 'Tour Apex', 0, -60, 620);
  addStop('Dôme Nova Est (Rue)', 'Dôme Nova', 0, 600, 290);
  addStop('Promenade Vektor (Rue)', 'Promenade Vektor', 0, -390, 460);
  addStop('Cité Zénith Nord-Est (Rue)', 'Cité Zénith', 0, 440, 620);
  addStop('Station Solaire (Rue)', 'Quartier Solaire', 0, 100, 120);

  // Étage 1 (18m)
  addStop('Sky-Plaza Centrale (2ème Étage)', 'Centre Néon', 1, -60, 120);
  addStop('Sky-Plaza Ouest (2ème Étage)', 'District Cyber', 1, -390, 120);
  addStop('Sky-Plaza Étoile (2ème Étage)', 'Plaza Étoile', 1, 270, 120);
  addStop('Terrasse Océan (2ème Étage)', 'Corniche Océan', 1, -560, -370);
  addStop('Viaduc Vektor Nord (2ème Étage)', 'Promenade Vektor', 1, -220, 460);
  addStop('Belvédère Spatioport (2ème Étage)', 'Spatioport', 1, 600, -40);
  addStop('Apex Nord (2ème Étage)', 'Tour Apex', 1, -60, 620);
  addStop('Passerelle Solaire (2ème Étage)', 'Quartier Solaire', 1, 100, 290);
  addStop('Cité Zénith (2ème Étage)', 'Cité Zénith', 1, 440, 460);
  addStop('Dôme Nova Est (2ème Étage)', 'Dôme Nova', 1, 600, 460);
  addStop('Parc Survol (2ème Étage)', 'Parc Central', 1, -220, -40);
  addStop('Boulevard Sud (2ème Étage)', 'Centre Néon', 1, -60, -370);

  // Étage 2 (36m)
  addStop('Sommet Tour Centrale (3ème Étage)', 'Centre Néon', 2, -60, 120);
  addStop('Sky-Deck Ouest (3ème Étage)', 'District Cyber', 2, -390, 120);
  addStop('Sky-Deck Étoile (3ème Étage)', 'Plaza Étoile', 2, 270, 120);
  addStop('Sky-Deck Océan (3ème Étage)', 'Corniche Océan', 2, -560, -370);
  addStop('Observatoire Vektor (3ème Étage)', 'Promenade Vektor', 2, -220, 460);
  addStop('Tour Spatioport (3ème Étage)', 'Spatioport', 2, 600, -40);
  addStop('Panoramique Apex (3ème Étage)', 'Tour Apex', 2, -60, 620);
  addStop('Station Solaire (3ème Étage)', 'Quartier Solaire', 2, 100, 290);
  addStop('Horizons Zénith (3ème Étage)', 'Cité Zénith', 2, 440, 460);
  addStop('Sommet Nova Est (3ème Étage)', 'Dôme Nova', 2, 600, 460);
  addStop('Survol Lac (3ème Étage)', 'Parc Central', 2, -220, -40);
  addStop('Portail Sud 36m (3ème Étage)', 'Centre Néon', 2, 100, -200);
}

// ============================================================================
// 2026 White Tesla Roadster (RDSTR) 3D Model
// ============================================================================
const paintMaterial = new THREE.MeshStandardMaterial({ color: new THREE.Color(settings.paint), roughness: 0.22, metalness: 0.38 });
const carRoot = new THREE.Group();
const carVisual = new THREE.Group();
carRoot.add(carVisual);
scene.add(carRoot);

const wheels = [];
const hoverJets = [];
const boostGlows = [];

function buildTeslaRoadster() {
  const darkTrim = new THREE.MeshStandardMaterial({ color: 0x161b24, roughness: 0.55, metalness: 0.4 });
  const glassMat = new THREE.MeshStandardMaterial({ color: 0x111a26, roughness: 0.08, metalness: 0.9 });
  const redLed = new THREE.MeshStandardMaterial({ color: 0xff2233, emissive: 0xff1122, emissiveIntensity: 1.5 });
  const taxiYellow = new THREE.MeshStandardMaterial({ color: 0xffcc22, emissive: 0xffa800, emissiveIntensity: 0.7 });
  const tireMat = new THREE.MeshStandardMaterial({ color: 0x181c22, roughness: 0.85 });
  const rimMat = new THREE.MeshStandardMaterial({ color: 0xdce4f0, roughness: 0.25, metalness: 0.85 });
  const jetMat = new THREE.MeshStandardMaterial({ color: 0x4ef0ff, emissive: 0x20d6ff, emissiveIntensity: 2.0, transparent: true, opacity: 0.88 });

  // Main aerodynamic wedge body
  addBoxMesh(carVisual, darkTrim, 0, 0.36, 0, 2.02, 0.22, 4.46, true);
  addBoxMesh(carVisual, paintMaterial, 0, 0.64, 0.08, 1.98, 0.46, 4.35, true);
  // Sloped nose hood
  const hood = addBoxMesh(carVisual, paintMaterial, 0, 0.60, 1.52, 1.88, 0.28, 1.45, true);
  hood.rotation.x = 0.14;
  // Smoked fastback canopy
  const canopy = addBoxMesh(carVisual, glassMat, 0, 0.99, -0.18, 1.46, 0.44, 2.15, true);
  canopy.rotation.x = -0.06;
  // Rear deck spoiler lip & continuous Tesla red LED tail bar
  addBoxMesh(carVisual, paintMaterial, 0, 0.86, -1.78, 1.94, 0.24, 0.76, true);
  addBoxMesh(carVisual, redLed, 0, 0.86, -2.18, 1.82, 0.09, 0.06);
  // Subtle taxi side stripes & compact roof TAXI sign
  addBoxMesh(carVisual, taxiYellow, 1.00, 0.62, 0, 0.04, 0.10, 1.9);
  addBoxMesh(carVisual, taxiYellow, -1.00, 0.62, 0, 0.04, 0.10, 1.9);
  addBoxMesh(carVisual, taxiYellow, 0, 1.26, -0.15, 0.56, 0.14, 0.24);

  // 4 Flush Circular Rear Ports (NO big protruding rear cones!)
  const portGeo = new THREE.CylinderGeometry(0.11, 0.11, 0.05, 14);
  for (let i = 0; i < 4; i++) {
    const px = -0.42 + i * 0.28;
    const port = new THREE.Mesh(portGeo, darkTrim);
    port.rotation.x = Math.PI * 0.5;
    port.position.set(px, 0.52, -2.18);
    carVisual.add(port);

    const glow = new THREE.Mesh(new THREE.CylinderGeometry(0.08, 0.08, 0.06, 12), jetMat);
    glow.rotation.x = Math.PI * 0.5;
    glow.position.set(px, 0.52, -2.19);
    carVisual.add(glow);
    boostGlows.push(glow);
  }

  // Front LED headlights
  addBoxMesh(carVisual, new THREE.MeshStandardMaterial({ color: 0xffffff, emissive: 0xdff8ff, emissiveIntensity: 1.4 }), 0, 0.56, 2.24, 1.72, 0.07, 0.06);

  // 4 Upright Rotating 5-Spoke Wheels
  const wheelGeo = new THREE.CylinderGeometry(0.41, 0.41, 0.30, 18);
  const rimGeo = new THREE.CylinderGeometry(0.26, 0.26, 0.32, 10);
  const wheelCoords = [
    [-0.95, 0.41, 1.38], [0.95, 0.41, 1.38],
    [-0.95, 0.41, -1.38], [0.95, 0.41, -1.38]
  ];
  for (const [wx, wy, wz] of wheelCoords) {
    const wPivot = new THREE.Group();
    wPivot.position.set(wx, wy, wz);
    const tire = new THREE.Mesh(wheelGeo, tireMat);
    tire.rotation.z = Math.PI * 0.5;
    tire.castShadow = true;
    const rim = new THREE.Mesh(rimGeo, rimMat);
    rim.rotation.z = Math.PI * 0.5;
    wPivot.add(tire, rim);
    carVisual.add(wPivot);
    wheels.push(wPivot);
  }

  // 4 Vertical Underbody SpaceX Thruster Plumes (Visible ONLY when thrusting!)
  const plumeGeo = new THREE.ConeGeometry(0.24, 1.8, 10);
  const jetCoords = [
    [-0.72, -0.55, 1.05], [0.72, -0.55, 1.05],
    [-0.72, -0.55, -1.05], [0.72, -0.55, -1.05]
  ];
  for (const [jx, jy, jz] of jetCoords) {
    const plume = new THREE.Mesh(plumeGeo, jetMat);
    plume.rotation.x = Math.PI;
    plume.position.set(jx, jy, jz);
    plume.visible = false;
    carVisual.add(plume);
    hoverJets.push(plume);
  }
}

// 3D Sky Guidance Arrow above the Tesla Roadster
const skyArrowGroup = new THREE.Group();
const arrowMat = new THREE.MeshStandardMaterial({ color: 0xffd54f, emissive: 0xffaa00, emissiveIntensity: 1.1 });
const arrowShaft = addBoxMesh(skyArrowGroup, arrowMat, 0, 0, -0.5, 0.42, 0.26, 1.5);
const arrowHead = new THREE.Mesh(new THREE.ConeGeometry(0.65, 1.2, 4), arrowMat);
arrowHead.rotation.x = Math.PI * 0.5;
arrowHead.position.set(0, 0, 0.75);
skyArrowGroup.add(arrowHead);
skyArrowGroup.visible = false;
carRoot.add(skyArrowGroup);
skyArrowGroup.position.set(0, 3.2, 0);

// ============================================================================
// Mission Beacons (4 Waiting Passengers + Active Dropoff Zone)
// ============================================================================
const beaconGroup = new THREE.Group();
scene.add(beaconGroup);

const pillarGeo = new THREE.CylinderGeometry(3.2, 3.2, 26, 16, 1, true);
const pickupMat = new THREE.MeshBasicMaterial({ color: 0xffd230, transparent: true, opacity: 0.35, side: THREE.DoubleSide });
const dropoffMat = new THREE.MeshBasicMaterial({ color: 0x38ff8c, transparent: true, opacity: 0.42, side: THREE.DoubleSide });

const pickupSlots = [];
for (let i = 0; i < 4; i++) {
  const g = new THREE.Group();
  const pillar = new THREE.Mesh(pillarGeo, pickupMat);
  pillar.position.y = 13;
  const paxBody = new THREE.Mesh(new THREE.BoxGeometry(0.8, 1.8, 0.6), new THREE.MeshStandardMaterial({ color: 0xffe066, emissive: 0x443300 }));
  paxBody.position.y = 1.0;
  const paxHead = new THREE.Mesh(new THREE.BoxGeometry(0.55, 0.55, 0.55), new THREE.MeshStandardMaterial({ color: 0xf7d2b5 }));
  paxHead.position.y = 2.2;
  g.add(pillar, paxBody, paxHead);
  beaconGroup.add(g);
  pickupSlots.push({ group: g, stopIndex: -1 });
}

const dropoffBeacon = new THREE.Mesh(new THREE.CylinderGeometry(4.2, 4.2, 34, 18, 1, true), dropoffMat);
dropoffBeacon.visible = false;
beaconGroup.add(dropoffBeacon);

// ============================================================================
// Game State, Physics & Controls
// ============================================================================
let gameState = 'menu'; // 'menu' | 'playing' | 'paused' | 'ended'
let gameMode = 'career'; // 'career' | 'free'
let score = 0;
let courses = 0;
let combo = 1;
let comboTimer = 0;
let timeLeft = 180;
let carriedDropoffStop = null;
let toastTimer = 0;

// Car physics state
const car = {
  x: -60, y: 0.05, z: -20,
  vx: 0, vy: 0, vz: 0,
  yaw: 0,
  grounded: true,
  thrustEnergy: 100,
  turboEnergy: 100,
  rollTimer: 0,
  rollDir: 0,
  rollCooldown: 0,
  distanceMeters: 0,
  wheelSpin: 0
};

// Camera state
const CAMERA_MODES = ['DYNAMIQUE', 'PROCHE', 'CAPOT', 'AÉRIENNE'];
let camMode = 0;
let camOrbitYaw = 0.55;
let camOrbitPitch = 0.26;
let camZoom = 11.5;
let isDragging = false;
let lastMouseX = 0;
let lastMouseY = 0;
let mouseIdleTimer = 3;

const keys = new Set();

function setupInputs() {
  window.addEventListener('keydown', (e) => {
    sfx.unlock();
    keys.add(e.code);

    if (gameState === 'playing') {
      if (e.code === 'KeyV') {
        camMode = (camMode + 1) % CAMERA_MODES.length;
        document.getElementById('cam-badge').textContent = `V: ${CAMERA_MODES[camMode]} · Souris 360°`;
      } else if (e.code === 'KeyQ' && car.rollCooldown <= 0) {
        triggerBarrelRoll(-1);
      } else if (e.code === 'KeyE' && car.rollCooldown <= 0) {
        triggerBarrelRoll(1);
      } else if (e.code === 'Escape') {
        pauseGame();
      }
    } else if (gameState === 'paused' && e.code === 'Escape') {
      resumeGame();
    }
  });

  window.addEventListener('keyup', (e) => keys.delete(e.code));

  canvas.addEventListener('mousedown', (e) => {
    sfx.unlock();
    isDragging = true;
    lastMouseX = e.clientX;
    lastMouseY = e.clientY;
  });
  window.addEventListener('mouseup', () => { isDragging = false; });
  window.addEventListener('mousemove', (e) => {
    if (!isDragging && document.pointerLockElement !== canvas) return;
    const dx = document.pointerLockElement === canvas ? e.movementX : (e.clientX - lastMouseX);
    const dy = document.pointerLockElement === canvas ? e.movementY : (e.clientY - lastMouseY);
    lastMouseX = e.clientX;
    lastMouseY = e.clientY;
    camOrbitYaw -= dx * 0.0055 * settings.sensitivity;
    camOrbitPitch = THREE.MathUtils.clamp(camOrbitPitch + dy * 0.004 * settings.sensitivity, 0.08, 1.15);
    mouseIdleTimer = 0;
  });

  canvas.addEventListener('wheel', (e) => {
    camZoom = THREE.MathUtils.clamp(camZoom + e.deltaY * 0.01, 5.5, 24);
  }, { passive: true });
}

let prevGpY = false;
let prevGpLB = false;
let prevGpRB = false;
let prevGpStart = false;

function readInputs(dt) {
  let throttle = 0;
  let steer = 0;
  let thrust = keys.has('Space');
  let turbo = keys.has('ShiftLeft') || keys.has('ShiftRight');

  if (keys.has('KeyW') || keys.has('KeyZ') || keys.has('ArrowUp')) throttle += 1;
  if (keys.has('KeyS') || keys.has('ArrowDown')) throttle -= 1;
  if (keys.has('KeyA') || keys.has('ArrowLeft')) steer += 1;
  if (keys.has('KeyD') || keys.has('ArrowRight')) steer -= 1;

  // Gamepad polling
  const gps = navigator.getGamepads ? navigator.getGamepads() : [];
  const gp = gps && gps[0];
  if (gp) {
    const axX = Math.abs(gp.axes[0]) > 0.15 ? gp.axes[0] : 0;
    steer -= axX;
    const rt = gp.buttons[7] ? gp.buttons[7].value : 0;
    const lt = gp.buttons[6] ? gp.buttons[6].value : 0;
    if (rt > 0.1 || lt > 0.1) throttle += (rt - lt);

    if (gp.buttons[0] && gp.buttons[0].pressed) thrust = true; // A
    if (gp.buttons[2] && gp.buttons[2].pressed) turbo = true;  // X

    const btnY = !!(gp.buttons[3] && gp.buttons[3].pressed);
    if (btnY && !prevGpY && gameState === 'playing') {
      camMode = (camMode + 1) % CAMERA_MODES.length;
      document.getElementById('cam-badge').textContent = `V: ${CAMERA_MODES[camMode]} · Souris 360°`;
    }
    prevGpY = btnY;

    const lb = !!(gp.buttons[4] && gp.buttons[4].pressed);
    const rb = !!(gp.buttons[5] && gp.buttons[5].pressed);
    if (lb && !prevGpLB && gameState === 'playing') triggerBarrelRoll(-1);
    if (rb && !prevGpRB && gameState === 'playing') triggerBarrelRoll(1);
    prevGpLB = lb;
    prevGpRB = rb;

    const startBtn = !!(gp.buttons[9] && gp.buttons[9].pressed);
    if (startBtn && !prevGpStart) {
      if (gameState === 'playing') pauseGame();
      else if (gameState === 'paused') resumeGame();
    }
    prevGpStart = startBtn;

    // Right Stick 360° camera orbit
    const rx = Math.abs(gp.axes[2] || 0) > 0.16 ? gp.axes[2] : 0;
    const ry = Math.abs(gp.axes[3] || 0) > 0.16 ? gp.axes[3] : 0;
    if (rx !== 0 || ry !== 0) {
      camOrbitYaw -= rx * 2.2 * settings.sensitivity * dt;
      camOrbitPitch = THREE.MathUtils.clamp(camOrbitPitch + ry * 1.4 * settings.sensitivity * dt, 0.08, 1.15);
      mouseIdleTimer = 0;
    }
  }

  return {
    throttle: THREE.MathUtils.clamp(throttle, -1, 1),
    steer: THREE.MathUtils.clamp(steer, -1, 1),
    thrust,
    turbo
  };
}

function triggerBarrelRoll(dir) {
  if (car.rollCooldown > 0) return;
  car.rollDir = dir;
  car.rollTimer = 0.42;
  car.rollCooldown = 0.85;
  const sideX = Math.cos(car.yaw) * -dir;
  const sideZ = -Math.sin(car.yaw) * -dir;
  car.vx += sideX * 22;
  car.vz += sideZ * 22;
  car.vy = Math.max(car.vy, 7.5);
  sfx.playRoll();
  if (gameState === 'playing') {
    score += 150 * combo;
    showToast(`BARREL ROLL! +${150 * combo}`);
  }
}

function showToast(text) {
  const el = document.getElementById('event-toast');
  el.textContent = text;
  el.classList.remove('hidden');
  toastTimer = 2.0;
}

// ============================================================================
// Exact 3-Floor Surface & Ramp Solver
// ============================================================================
function getFloorHeightAt(x, z, curY) {
  let bestY = 0;

  // Pier
  if (x > 89 && x < 111 && z > -760 && z < -580 && curY >= -1) {
    bestY = 1.1;
  }

  // Inclined Access Ramps & Stunt Ramps
  for (const r of ramps) {
    if (x >= r.minX && x <= r.maxX && z >= r.minZ && z <= r.maxZ) {
      const t = THREE.MathUtils.clamp((z - r.startZ) / (r.endZ - r.startZ), 0, 1);
      const ry = r.startY + (r.endY - r.startY) * t;
      if (curY >= ry - 2.6) {
        bestY = Math.max(bestY, ry);
      }
    }
  }

  // Elevated Decks & Sky-Plazas
  for (const d of elevatedDecks) {
    if (x >= d.minX && x <= d.maxX && z >= d.minZ && z <= d.maxZ) {
      if (curY >= d.y - 2.2) {
        bestY = Math.max(bestY, d.y);
      }
    }
  }

  return bestY;
}

function updateCarPhysics(dt) {
  const inp = readInputs(dt);

  const forwardX = Math.sin(car.yaw);
  const forwardZ = Math.cos(car.yaw);
  const rightX = Math.cos(car.yaw);
  const rightZ = -Math.sin(car.yaw);

  // Horizontal speed projection
  let fwdSpeed = car.vx * forwardX + car.vz * forwardZ;
  let latSpeed = car.vx * rightX + car.vz * rightZ;

  // Steering (responsive at low speed + reversed feel when backing up)
  const speedFactor = Math.min(1, Math.hypot(car.vx, car.vz) / 8 + 0.35);
  const turnSign = fwdSpeed >= -1 ? 1 : -1;
  car.yaw += inp.steer * 2.15 * speedFactor * turnSign * dt;

  // Acceleration + Turbo
  let maxSpd = 66;
  let accel = 46;
  const usingTurbo = inp.turbo && car.turboEnergy > 2 && inp.throttle > 0;
  if (usingTurbo) {
    maxSpd = 98;
    accel = 82;
    car.turboEnergy = Math.max(0, car.turboEnergy - 32 * dt);
  } else {
    car.turboEnergy = Math.min(100, car.turboEnergy + 18 * dt);
  }

  if (inp.throttle > 0) {
    fwdSpeed += inp.throttle * accel * dt;
  } else if (inp.throttle < 0) {
    fwdSpeed += inp.throttle * (fwdSpeed > 2 ? 75 : 34) * dt;
  } else {
    fwdSpeed *= Math.pow(0.28, dt);
  }
  fwdSpeed = THREE.MathUtils.clamp(fwdSpeed, -28, maxSpd);

  // Strong arcade tire grip on ground, gentler drift in air
  const latGrip = car.grounded ? 0.008 : 0.45;
  latSpeed *= Math.pow(latGrip, dt);

  car.vx = forwardX * fwdSpeed + rightX * latSpeed;
  car.vz = forwardZ * fwdSpeed + rightZ * latSpeed;

  // Always-on gravity + SpaceX vertical propulsion burst
  const isThrusting = inp.thrust && car.thrustEnergy > 1;
  if (isThrusting) {
    car.vy += 64 * dt;
    car.vy = Math.min(car.vy, 25);
    car.thrustEnergy = Math.max(0, car.thrustEnergy - 34 * dt);
  } else if (car.grounded) {
    car.thrustEnergy = Math.min(100, car.thrustEnergy + 44 * dt);
  }
  car.vy -= 34 * dt;

  // Integrate position
  const nextX = THREE.MathUtils.clamp(car.x + car.vx * dt, -680, 700);
  const nextZ = THREE.MathUtils.clamp(car.z + car.vz * dt, -760, 720);
  const nextY = car.y + car.vy * dt;

  // Building AABB slide collision
  let colX = nextX;
  let colZ = nextZ;
  for (const b of buildingBoxes) {
    if (nextY < b.topY - 0.5 && colX > b.minX - 1.5 && colX < b.maxX + 1.5 && colZ > b.minZ - 1.5 && colZ < b.maxZ + 1.5) {
      const dxMin = Math.abs(colX - (b.minX - 1.5));
      const dxMax = Math.abs((b.maxX + 1.5) - colX);
      const dzMin = Math.abs(colZ - (b.minZ - 1.5));
      const dzMax = Math.abs((b.maxZ + 1.5) - colZ);
      const m = Math.min(dxMin, dxMax, dzMin, dzMax);
      if (m === dxMin) { colX = b.minX - 1.55; car.vx *= -0.35; }
      else if (m === dxMax) { colX = b.maxX + 1.55; car.vx *= -0.35; }
      else if (m === dzMin) { colZ = b.minZ - 1.55; car.vz *= -0.35; }
      else { colZ = b.maxZ + 1.55; car.vz *= -0.35; }
    }
  }

  car.x = colX;
  car.z = colZ;
  car.y = nextY;

  // Floor / Deck / Ramp grounding
  const floorY = getFloorHeightAt(car.x, car.z, car.y);
  if (car.y <= floorY + 0.04 && car.vy <= 8) {
    if (!car.grounded && car.vy < -16) sfx.playHit();
    car.y = floorY;
    car.vy = 0;
    car.grounded = true;
  } else {
    car.grounded = false;
  }

  // Distance & Max Speed PR tracking
  const horizSpeed = Math.hypot(car.vx, car.vz);
  car.distanceMeters += horizSpeed * dt;
  const kmh = Math.round(horizSpeed * 3.6);
  if (kmh > prData.maxSpeed) {
    prData.maxSpeed = kmh;
  }

  // Barrel Roll animation
  if (car.rollCooldown > 0) car.rollCooldown -= dt;
  let rollAngle = 0;
  if (car.rollTimer > 0) {
    car.rollTimer -= dt;
    const p = 1 - Math.max(0, car.rollTimer) / 0.42;
    rollAngle = p * Math.PI * 2 * car.rollDir;
  }

  // Visual updates on Roadster
  carRoot.position.set(car.x, car.y, car.z);
  carRoot.rotation.y = car.yaw;
  const pitchVisual = THREE.MathUtils.clamp(-car.vy * 0.015, -0.22, 0.22);
  const bankVisual = inp.steer * 0.08;
  carVisual.rotation.set(pitchVisual, 0, rollAngle + bankVisual);

  // Spin wheels & steer front wheels
  car.wheelSpin += fwdSpeed * dt * 2.2;
  wheels.forEach((w, idx) => {
    w.rotation.x = car.wheelSpin;
    if (idx < 2) w.rotation.y = inp.steer * 0.35;
  });

  // SpaceX underbody thruster plumes ONLY while thrusting!
  const pulse = 0.85 + Math.sin(performance.now() * 0.04) * 0.25;
  hoverJets.forEach((j) => {
    j.visible = isThrusting;
    if (isThrusting) j.scale.set(1, pulse, 1);
  });
  boostGlows.forEach((g) => {
    g.scale.setScalar(usingTurbo ? 1.55 : (inp.throttle > 0.1 ? 1.05 : 0.4));
  });

  sfx.updateContinuous(Math.min(1, horizSpeed / 95), isThrusting, true);
  return { kmh, isThrusting, usingTurbo };
}

// ============================================================================
// Dynamic World Elements (Boost Rings, Hurdles, Beams, Traffic & Missions)
// ============================================================================
function updateWorldAndMissions(dt, timeSec) {
  // Spin & collide Boost Rings
  for (const r of boostRings) {
    r.mesh.rotation.z += dt * 1.4;
    if (r.cooldown > 0) r.cooldown -= dt;
    const dist = Math.hypot(car.x - r.x, car.y + 0.8 - r.y, car.z - r.z);
    if (dist < 7.2 && r.cooldown <= 0) {
      r.cooldown = 3.0;
      car.vx += Math.sin(car.yaw) * 30;
      car.vz += Math.cos(car.yaw) * 30;
      car.thrustEnergy = Math.min(100, car.thrustEnergy + 45);
      car.turboEnergy = Math.min(100, car.turboEnergy + 60);
      score += 200 * combo;
      sfx.playBoost();
      showToast(`ANNEAU BOOST! +${200 * combo}`);
    }
  }

  // Jump Hurdles (dodge by jumping over with Space or Barrel Roll)
  for (const h of jumpHurdles) {
    if (h.cooldown > 0) h.cooldown -= dt;
    if (car.rollTimer <= 0 && h.cooldown <= 0 &&
        Math.abs(car.x - h.x) < h.radiusX + 1.1 &&
        Math.abs(car.z - h.z) < h.radiusZ + 1.1 &&
        car.y >= h.y - 0.5 && car.y < h.topY) {
      h.cooldown = 1.6;
      car.vx *= 0.45;
      car.vz *= 0.45;
      car.vy = 5;
      sfx.playHit();
      showToast('SAUTEZ AVEC ESPACE!');
    }
  }

  // Oscillating Overhead Laser Beams
  for (const b of movingBeams) {
    if (b.cooldown > 0) b.cooldown -= dt;
    const beamY = 2.6 + Math.sin(timeSec * 2.2 + b.phase) * 1.8;
    b.barMesh.position.y = beamY;
    const worldBeamY = b.y + beamY;
    if (car.rollTimer <= 0 && b.cooldown <= 0 &&
        Math.abs(car.x - b.x) < 7.5 && Math.abs(car.z - b.z) < 1.5 &&
        Math.abs((car.y + 0.6) - worldBeamY) < 1.2) {
      b.cooldown = 1.6;
      car.vx *= 0.5;
      car.vz *= 0.5;
      sfx.playHit();
      showToast('ESQUIVEZ AVEC A / E!');
    }
  }

  // AI Traffic
  for (const t of trafficCars) {
    t.progress = (t.progress + t.speed * dt) % t.len;
    t.x = t.dirX !== 0 ? t.start + t.dirX * t.progress : t.x;
    t.z = t.dirZ !== 0 ? t.start + t.dirZ * t.progress : t.z;
    t.mesh.position.set(t.x, t.y, t.z);
    if (Math.hypot(car.x - t.x, car.y - t.y, car.z - t.z) < 3.0) {
      car.vx *= -0.4;
      car.vz *= -0.4;
      car.vy = 6;
      sfx.playHit();
    }
  }

  // Crazy-Taxi Missions across all 3 Floors
  if (comboTimer > 0) {
    comboTimer -= dt;
    if (comboTimer <= 0) combo = 1;
  }

  if (!carriedDropoffStop) {
    skyArrowGroup.visible = false;
    dropoffBeacon.visible = false;
    for (const slot of pickupSlots) {
      const s = stops[slot.stopIndex];
      if (!s) continue;
      slot.group.visible = true;
      slot.group.rotation.y += dt * 1.2;
      if (Math.hypot(car.x - s.x, car.z - s.z) < 9.5 && Math.abs(car.y - s.y) < 5.5) {
        // Picked up passenger! Choose destination (often on another floor!)
        let dest = stops[Math.floor(Math.random() * stops.length)];
        while (dest.id === s.id) dest = stops[Math.floor(Math.random() * stops.length)];
        carriedDropoffStop = dest;
        slot.stopIndex = pickUnusedStopIndex();
        syncPickupSlots();
        sfx.playPickup();
        showToast(`CLIENT À BORD -> ÉTAGE ${dest.tier}!`);
        break;
      }
    }
  } else {
    for (const slot of pickupSlots) slot.group.visible = false;
    dropoffBeacon.visible = true;
    dropoffBeacon.position.set(carriedDropoffStop.x, carriedDropoffStop.y + 17, carriedDropoffStop.z);
    dropoffBeacon.rotation.y += dt * 1.8;

    // Orient floating 3D sky arrow toward destination
    skyArrowGroup.visible = true;
    const dx = carriedDropoffStop.x - car.x;
    const dz = carriedDropoffStop.z - car.z;
    const worldAngle = Math.atan2(dx, dz);
    skyArrowGroup.rotation.y = worldAngle - car.yaw;

    const dist = Math.hypot(dx, dz);
    if (dist < 10.5 && Math.abs(car.y - carriedDropoffStop.y) < 5.5) {
      const reward = (450 + carriedDropoffStop.tier * 250) * combo;
      score += reward;
      courses += 1;
      combo = Math.min(5, combo + 1);
      comboTimer = 28;
      if (gameMode === 'career') timeLeft = Math.min(240, timeLeft + 18);
      carriedDropoffStop = null;
      sfx.playDropoff();
      showToast(`COURSE TERMINÉE! +${reward} (COMBO x${combo})`);
    }
  }
}

function pickUnusedStopIndex() {
  const used = new Set(pickupSlots.map(s => s.stopIndex));
  let idx = Math.floor(Math.random() * stops.length);
  let tries = 0;
  while (used.has(idx) && tries++ < 40) idx = Math.floor(Math.random() * stops.length);
  return idx;
}

function syncPickupSlots() {
  for (const slot of pickupSlots) {
    if (slot.stopIndex < 0) slot.stopIndex = pickUnusedStopIndex();
    const s = stops[slot.stopIndex];
    slot.group.position.set(s.x, s.y, s.z);
  }
}

// ============================================================================
// Camera Controller (Showroom 360° + 4 Gameplay Views + Mouse Orbit)
// ============================================================================
function updateCamera(dt) {
  if (gameState === 'menu') {
    if (!isDragging) camOrbitYaw += dt * 0.28;
    const dist = 7.4;
    const targetX = car.x - 1.6;
    const targetY = car.y + 0.95;
    const targetZ = car.z;
    camera.position.set(
      targetX + Math.sin(camOrbitYaw) * dist,
      targetY + Math.sin(camOrbitPitch) * 3.8 + 0.8,
      targetZ + Math.cos(camOrbitYaw) * dist
    );
    camera.lookAt(targetX, targetY, targetZ);
    return;
  }

  mouseIdleTimer += dt;
  if (mouseIdleTimer > 2.2 && !isDragging && camMode === 0) {
    // Gently recenter behind car if mouse hasn't dragged recently
    const targetAngle = car.yaw + Math.PI;
    const diff = Math.atan2(Math.sin(targetAngle - camOrbitYaw), Math.cos(targetAngle - camOrbitYaw));
    camOrbitYaw += diff * Math.min(1, dt * 2.2);
  }

  if (camMode === 2) {
    // Hood / Cockpit view
    const fx = Math.sin(car.yaw);
    const fz = Math.cos(car.yaw);
    camera.position.set(car.x + fx * 0.8, car.y + 1.55, car.z + fz * 0.8);
    camera.lookAt(car.x + fx * 30, car.y + 1.15, car.z + fz * 30);
    return;
  }

  const dist = camMode === 1 ? 8.2 : (camMode === 3 ? 21 : camZoom);
  const height = camMode === 3 ? 13 : (2.2 + Math.sin(camOrbitPitch) * dist * 0.65);
  const angle = camMode === 1 ? car.yaw + Math.PI : camOrbitYaw;

  const desiredX = car.x + Math.sin(angle) * dist;
  const desiredY = Math.max(car.y + 1.2, car.y + height);
  const desiredZ = car.z + Math.cos(angle) * dist;

  camera.position.lerp(new THREE.Vector3(desiredX, desiredY, desiredZ), Math.min(1, dt * 11));
  camera.lookAt(car.x, car.y + 1.1, car.z);

  // Move sun shadow frustum with player so shadows stay ultra crisp everywhere
  sunLight.position.set(car.x + 180, car.y + 280, car.z - 140);
  sunLight.target.position.set(car.x, car.y, car.z);
}

// ============================================================================
// HUD & 2D Mini-Map Radar Rendering
// ============================================================================
const radarCanvas = document.getElementById('radar-canvas');
const rCtx = radarCanvas.getContext('2d');

function updateHUD(kmh) {
  document.getElementById('hud-score').textContent = score.toLocaleString('fr-FR');
  document.getElementById('hud-courses').textContent = courses;
  document.getElementById('hud-combo').textContent = `x${combo}`;

  if (gameMode === 'career') {
    const m = Math.floor(Math.max(0, timeLeft) / 60);
    const s = Math.floor(Math.max(0, timeLeft) % 60);
    document.getElementById('hud-timer').textContent = `${String(m).padStart(2, '0')}:${String(s).padStart(2, '0')}`;
  } else {
    document.getElementById('hud-timer').textContent = 'LIBRE';
  }

  document.getElementById('hud-speed').textContent = kmh;
  document.getElementById('bar-thrust').style.width = `${car.thrustEnergy}%`;
  document.getElementById('bar-turbo').style.width = `${car.turboEnergy}%`;

  const floorBadge = document.getElementById('floor-badge');
  if (car.y >= FLOOR2_Y - 4) {
    floorBadge.textContent = 'ÉTAGE 2 — 36M';
    floorBadge.className = 'floor-badge tier-2';
  } else if (car.y >= FLOOR1_Y - 4) {
    floorBadge.textContent = 'ÉTAGE 1 — 18M';
    floorBadge.className = 'floor-badge tier-1';
  } else {
    floorBadge.textContent = 'ÉTAGE 0 — RUE';
    floorBadge.className = 'floor-badge tier-0';
  }

  const mState = document.getElementById('mission-state');
  const mTarget = document.getElementById('mission-target');
  const mMeta = document.getElementById('mission-meta');
  if (carriedDropoffStop) {
    const dist = Math.round(Math.hypot(carriedDropoffStop.x - car.x, carriedDropoffStop.z - car.z));
    mState.textContent = `DÉPOSEZ LE CLIENT · ÉTAGE ${carriedDropoffStop.tier}`;
    mState.className = 'mission-state dropoff';
    mTarget.textContent = carriedDropoffStop.name;
    mMeta.textContent = `Distance : ${dist} m · Quartier ${carriedDropoffStop.district}`;
  } else {
    mState.textContent = 'CHERCHEZ UN PASSAGER (COLONNE JAUNE)';
    mState.className = 'mission-state';
    mTarget.textContent = '4 clients attendent dans NEO CITY 2099';
    mMeta.textContent = 'Montez sur les rampes ou utilisez Espace';
  }

  // Draw 2D Radar
  const w = radarCanvas.width;
  const half = w * 0.5;
  const scale = 0.22;
  rCtx.clearRect(0, 0, w, w);
  rCtx.save();
  rCtx.beginPath();
  rCtx.arc(half, half, half - 2, 0, Math.PI * 2);
  rCtx.clip();

  // Roads relative to player
  rCtx.strokeStyle = 'rgba(130, 210, 255, 0.22)';
  rCtx.lineWidth = 2;
  for (const x of X_ROADS) {
    const rx = half + (x - car.x) * scale;
    rCtx.beginPath(); rCtx.moveTo(rx, 0); rCtx.lineTo(rx, w); rCtx.stroke();
  }
  for (const z of Z_ROADS) {
    const rz = half - (z - car.z) * scale;
    rCtx.beginPath(); rCtx.moveTo(0, rz); rCtx.lineTo(w, rz); rCtx.stroke();
  }

  // Targets
  if (carriedDropoffStop) {
    const tx = half + (carriedDropoffStop.x - car.x) * scale;
    const tz = half - (carriedDropoffStop.z - car.z) * scale;
    rCtx.fillStyle = '#38ff8c';
    rCtx.beginPath(); rCtx.arc(THREE.MathUtils.clamp(tx, 8, w - 8), THREE.MathUtils.clamp(tz, 8, w - 8), 5.5, 0, Math.PI * 2); rCtx.fill();
  } else {
    rCtx.fillStyle = '#ffd230';
    for (const slot of pickupSlots) {
      const s = stops[slot.stopIndex];
      if (!s) continue;
      const px = half + (s.x - car.x) * scale;
      const pz = half - (s.z - car.z) * scale;
      rCtx.beginPath(); rCtx.arc(THREE.MathUtils.clamp(px, 8, w - 8), THREE.MathUtils.clamp(pz, 8, w - 8), 4.5, 0, Math.PI * 2); rCtx.fill();
    }
  }

  // Player triangle at center
  rCtx.translate(half, half);
  rCtx.rotate(car.yaw);
  rCtx.fillStyle = '#ffffff';
  rCtx.beginPath();
  rCtx.moveTo(0, -7);
  rCtx.lineTo(5, 6);
  rCtx.lineTo(-5, 6);
  rCtx.closePath();
  rCtx.fill();
  rCtx.restore();
}

// ============================================================================
// UI Flow & Showroom Integration
// ============================================================================
function resetCarAtCenter() {
  car.x = -60; car.y = 0.05; car.z = -20;
  car.vx = 0; car.vy = 0; car.vz = 0;
  car.yaw = 0;
  car.thrustEnergy = 100;
  car.turboEnergy = 100;
  car.rollTimer = 0;
  car.distanceMeters = 0;
  carRoot.position.set(car.x, car.y, car.z);
  carRoot.rotation.y = 0;
  carVisual.rotation.set(0, 0, 0);
}

function startGame(mode) {
  sfx.unlock();
  gameMode = mode;
  score = 0;
  courses = 0;
  combo = 1;
  comboTimer = 0;
  timeLeft = 180;
  carriedDropoffStop = null;
  resetCarAtCenter();
  syncPickupSlots();
  camOrbitYaw = Math.PI;
  mouseIdleTimer = 3;
  gameState = 'playing';

  document.getElementById('menu-overlay').classList.remove('visible');
  document.getElementById('menu-overlay').classList.add('hidden');
  document.getElementById('pause-overlay').classList.add('hidden');
  document.getElementById('hud').classList.remove('hidden');
}

function pauseGame() {
  if (gameState !== 'playing') return;
  gameState = 'paused';
  sfx.updateContinuous(0, false, false);
  document.getElementById('pause-title').textContent = 'PAUSE';
  document.getElementById('pause-summary').textContent = `Score actuel : ${score} · Courses : ${courses}`;
  document.getElementById('btn-resume').classList.remove('hidden');
  document.getElementById('pause-overlay').classList.remove('hidden');
}

function resumeGame() {
  if (gameState !== 'paused') return;
  gameState = 'playing';
  document.getElementById('pause-overlay').classList.add('hidden');
}

function endCareerRun() {
  gameState = 'ended';
  sfx.updateContinuous(0, false, false);
  commitRecords();
  document.getElementById('pause-title').textContent = 'FIN DU SERVICE!';
  document.getElementById('pause-summary').innerHTML = `Score final : <strong>${score}</strong><br/>Courses complétées : <strong>${courses}</strong>`;
  document.getElementById('btn-resume').classList.add('hidden');
  document.getElementById('pause-overlay').classList.remove('hidden');
}

function backToShowroom() {
  commitRecords();
  gameState = 'menu';
  sfx.updateContinuous(0, false, false);
  resetCarAtCenter();
  carriedDropoffStop = null;
  camOrbitYaw = 0.55;
  camOrbitPitch = 0.26;
  document.getElementById('hud').classList.add('hidden');
  document.getElementById('pause-overlay').classList.add('hidden');
  document.getElementById('menu-overlay').classList.remove('hidden');
  document.getElementById('menu-overlay').classList.add('visible');
}

function commitRecords() {
  prData.bestScore = Math.max(prData.bestScore, score);
  prData.bestCourses = Math.max(prData.bestCourses, courses);
  prData.bestCombo = Math.max(prData.bestCombo, combo);
  prData.totalKm = Number((prData.totalKm + car.distanceMeters / 1000).toFixed(2));
  car.distanceMeters = 0;
  saveJSON(STORAGE_PR, prData);
}

function refreshPRModal() {
  commitRecords();
  document.getElementById('pr-score').textContent = prData.bestScore.toLocaleString('fr-FR');
  document.getElementById('pr-deliveries').textContent = prData.bestCourses;
  document.getElementById('pr-combo').textContent = `x${prData.bestCombo}`;
  document.getElementById('pr-speed').textContent = `${prData.maxSpeed} km/h`;
  document.getElementById('pr-distance').textContent = `${prData.totalKm.toFixed(2)} km`;
}

function setupUIHandlers() {
  // Paint swatches
  const swatches = document.querySelectorAll('.swatch');
  swatches.forEach((btn) => {
    if (btn.dataset.color.toLowerCase() === settings.paint.toLowerCase()) {
      swatches.forEach(s => s.classList.remove('active'));
      btn.classList.add('active');
    }
    btn.addEventListener('click', () => {
      sfx.unlock();
      swatches.forEach(s => s.classList.remove('active'));
      btn.classList.add('active');
      settings.paint = btn.dataset.color;
      paintMaterial.color.set(settings.paint);
      saveJSON(STORAGE_SETTINGS, settings);
      sfx.playPickup();
    });
  });

  document.getElementById('btn-play-career').addEventListener('click', () => startGame('career'));
  document.getElementById('btn-play-free').addEventListener('click', () => startGame('free'));
  document.getElementById('btn-records').addEventListener('click', () => {
    refreshPRModal();
    document.getElementById('modal-records').classList.remove('hidden');
  });
  document.getElementById('btn-controls').addEventListener('click', () => {
    document.getElementById('modal-controls').classList.remove('hidden');
  });
  document.getElementById('btn-settings').addEventListener('click', () => {
    document.getElementById('modal-settings').classList.remove('hidden');
  });

  document.querySelectorAll('[data-close]').forEach((btn) => {
    btn.addEventListener('click', () => {
      document.getElementById(btn.dataset.close).classList.add('hidden');
    });
  });

  document.getElementById('btn-pause').addEventListener('click', pauseGame);
  document.getElementById('btn-resume').addEventListener('click', resumeGame);
  document.getElementById('btn-restart').addEventListener('click', () => startGame(gameMode));
  document.getElementById('btn-to-menu').addEventListener('click', backToShowroom);

  // Settings controls
  const optVol = document.getElementById('opt-volume');
  const optSens = document.getElementById('opt-sens');
  const optQual = document.getElementById('opt-quality');
  optVol.value = Math.round(settings.volume * 100);
  optSens.value = Math.round(settings.sensitivity * 100);
  optQual.value = settings.quality;
  document.getElementById('val-volume').textContent = `${optVol.value}%`;
  document.getElementById('val-sens').textContent = `${settings.sensitivity.toFixed(1)}x`;

  optVol.addEventListener('input', () => {
    settings.volume = optVol.value / 100;
    document.getElementById('val-volume').textContent = `${optVol.value}%`;
    saveJSON(STORAGE_SETTINGS, settings);
  });
  optSens.addEventListener('input', () => {
    settings.sensitivity = optSens.value / 100;
    document.getElementById('val-sens').textContent = `${settings.sensitivity.toFixed(1)}x`;
    saveJSON(STORAGE_SETTINGS, settings);
  });
  optQual.addEventListener('change', () => {
    settings.quality = optQual.value;
    renderer.shadowMap.enabled = settings.quality === 'ultra' || settings.quality === 'high';
    saveJSON(STORAGE_SETTINGS, settings);
  });
  document.getElementById('btn-reset-pr').addEventListener('click', () => {
    prData = { ...defaultPR };
    saveJSON(STORAGE_PR, prData);
    refreshPRModal();
  });

  window.addEventListener('resize', () => {
    camera.aspect = window.innerWidth / window.innerHeight;
    camera.updateProjectionMatrix();
    renderer.setSize(window.innerWidth, window.innerHeight);
  });
}

// ============================================================================
// Initialize & Main 60 FPS Loop
// ============================================================================
buildCityWorld();
buildTeslaRoadster();
resetCarAtCenter();
setupInputs();
setupUIHandlers();

let lastTime = performance.now();
function animate(now) {
  requestAnimationFrame(animate);
  const dt = Math.min(0.05, (now - lastTime) / 1000);
  lastTime = now;
  const timeSec = now / 1000;

  if (gameState === 'playing') {
    if (gameMode === 'career') {
      timeLeft -= dt;
      if (timeLeft <= 0) {
        timeLeft = 0;
        endCareerRun();
      }
    }
    if (toastTimer > 0) {
      toastTimer -= dt;
      if (toastTimer <= 0) document.getElementById('event-toast').classList.add('hidden');
    }
    const { kmh } = updateCarPhysics(dt);
    updateWorldAndMissions(dt, timeSec);
    updateHUD(kmh);
  }

  updateCamera(dt);
  renderer.render(scene, camera);
}

requestAnimationFrame(animate);
