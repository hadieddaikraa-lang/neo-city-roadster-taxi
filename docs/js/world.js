import * as THREE from './three.js';
import { FLOOR1_Y, FLOOR2_Y, ROAD_W, X_ROADS, Z_ROADS } from './config.js';
import { buildObstaclesAndTraffic, buildTaxiStops } from './worldEntities.js';

const BOX_GEO = new THREE.BoxGeometry(1, 1, 1);

function createMaterials() {
  return {
    asphalt: new THREE.MeshStandardMaterial({ color: 0x222938, roughness: 0.85, metalness: 0.1 }),
    sidewalk: new THREE.MeshStandardMaterial({ color: 0xc9d4e3, roughness: 0.8 }),
    slate: new THREE.MeshStandardMaterial({ color: 0x334157, roughness: 0.7, metalness: 0.25 }),
    stripe: new THREE.MeshStandardMaterial({ color: 0xf4f7fc, emissive: 0x222833, roughness: 0.5 }),
    cyan: new THREE.MeshStandardMaterial({ color: 0x1ae0ff, emissive: 0x0ec8f5, emissiveIntensity: 0.9 }),
    gold: new THREE.MeshStandardMaterial({ color: 0xffcc22, emissive: 0xffa800, emissiveIntensity: 0.9 }),
    orange: new THREE.MeshStandardMaterial({ color: 0xff6b1a, emissive: 0xff4500, emissiveIntensity: 1.0 }),
    water: new THREE.MeshStandardMaterial({ color: 0x0ea5e9, roughness: 0.18, metalness: 0.35 }),
    sand: new THREE.MeshStandardMaterial({ color: 0xf2d99b, roughness: 0.95 }),
    grass: new THREE.MeshStandardMaterial({ color: 0x3eb46e, roughness: 0.9 }),
    hurdle: new THREE.MeshStandardMaterial({
      color: 0xff3b52, emissive: 0xff1e38, emissiveIntensity: 0.85, transparent: true, opacity: 0.88
    })
  };
}

export function createWorldData() {
  return {
    elevatedDecks: [],
    ramps: [],
    buildingBoxes: [],
    boostRings: [],
    jumpHurdles: [],
    movingBeams: [],
    trafficCars: [],
    stops: []
  };
}

function addBoxMesh(parent, mat, x, y, z, w, h, d, castShadow = false) {
  const m = new THREE.Mesh(BOX_GEO, mat);
  m.position.set(x, y, z);
  m.scale.set(w, h, d);
  m.castShadow = castShadow;
  m.receiveShadow = true;
  parent.add(m);
  return m;
}

function isNearPark(x, z) {
  return x > -340 && x < -120 && z > -320 && z < -120;
}

function isNearSpaceport(x, z) {
  return x > 360 && x < 630 && z > -560 && z < -180;
}

function addExactRamp(parent, mats, worldData, cfg) {
  const { cx, botZ, topZ, botY, topY, width, railMat, isStunt } = cfg;
  const dz = topZ - botZ;
  const dy = topY - botY;
  const len = Math.hypot(dz, dy);
  const pitch = Math.atan2(dy, Math.abs(dz));
  const dirSign = dz >= 0 ? 1 : -1;

  const group = new THREE.Group();
  group.position.set(cx, (botY + topY) * 0.5 - 0.32, (botZ + topZ) * 0.5);
  group.rotation.x = -dirSign * pitch;

  addBoxMesh(group, mats.asphalt, 0, 0, 0, width, 0.72, len + 0.8, true);
  addBoxMesh(group, railMat, -width * 0.5 + 0.35, 0.52, 0, 0.45, 0.45, len);
  addBoxMesh(group, railMat, width * 0.5 - 0.35, 0.52, 0, 0.45, 0.45, len);
  if (isStunt) {
    for (let k = -2; k <= 2; k++) {
      addBoxMesh(group, mats.gold, 0, 0.40, k * (len * 0.17), width * 0.46, 0.1, 1.3);
    }
  } else {
    addBoxMesh(group, mats.stripe, 0, 0.39, 0, 0.42, 0.08, len * 0.88);
  }
  parent.add(group);

  worldData.ramps.push({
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

function buildCoastAndPark(world, mats, worldData) {
  addBoxMesh(world, mats.asphalt, 20, -1, 40, 1520, 2, 1520);
  addBoxMesh(world, mats.water, 20, -0.35, -830, 2200, 0.6, 480);
  addBoxMesh(world, mats.sand, 20, 0.04, -585, 1540, 0.25, 48);
  addBoxMesh(world, mats.sidewalk, 100, 0.55, -670, 22, 1.1, 180, true);
  addBoxMesh(world, mats.asphalt, 100, 1.13, -670, 15, 0.08, 176);
  addBoxMesh(world, mats.cyan, 110.5, 1.35, -670, 0.5, 0.5, 180);
  addBoxMesh(world, mats.cyan, 89.5, 1.35, -670, 0.5, 0.5, 180);

  addBoxMesh(world, mats.grass, -230, 0.06, -220, 200, 0.22, 180);
  addBoxMesh(world, mats.water, -230, 0.20, -220, 105, 0.12, 74);
  addBoxMesh(world, mats.sidewalk, -220, 0.48, -220, 14, 0.6, 86, true);

  addBoxMesh(world, mats.slate, 490, 0.06, -370, 240, 0.22, 340);
  addBoxMesh(world, mats.asphalt, 470, 0.16, -370, 36, 0.16, 310);
  for (let z = -500; z <= -240; z += 24) addBoxMesh(world, mats.stripe, 470, 0.25, z, 1.1, 0.05, 11);

  const starship = new THREE.Group();
  starship.position.set(555, 0, -390);
  const hull = new THREE.Mesh(new THREE.CylinderGeometry(3.8, 5.0, 40, 12), new THREE.MeshStandardMaterial({ color: 0xe6edf7, metalness: 0.75, roughness: 0.25 }));
  hull.position.y = 20;
  hull.castShadow = true;
  const nose = new THREE.Mesh(new THREE.ConeGeometry(3.8, 12, 12), new THREE.MeshStandardMaterial({ color: 0xd0dae8, metalness: 0.7, roughness: 0.3 }));
  nose.position.y = 46;
  starship.add(hull, nose);
  world.add(starship);
  worldData.buildingBoxes.push({ minX: 547, maxX: 563, minZ: -398, maxZ: -382, topY: 52 });
}

function buildGroundMarkings(world, mats) {
  for (const x of X_ROADS) {
    for (let z = -520; z <= 610; z += 26) {
      if (!isNearPark(x, z)) addBoxMesh(world, mats.stripe, x, 0.04, z, 0.36, 0.04, 10);
    }
  }
  for (const z of Z_ROADS) {
    for (let x = -540; x <= 590; x += 26) {
      if (!isNearPark(x, z)) addBoxMesh(world, mats.stripe, x, 0.04, z, 10, 0.04, 0.36);
    }
  }
}

function buildCorridorNS(world, mats, tier, x, zBounds, worldData) {
  const { zMin, zMax, zMid, zSpan } = zBounds;
  addBoxMesh(world, mats.asphalt, x, tier.y - 0.38, zMid, ROAD_W, 0.76, zSpan, true);
  addBoxMesh(world, mats.slate, x, tier.y - 0.88, zMid, ROAD_W - 1.5, 0.35, zSpan);
  worldData.elevatedDecks.push({ minX: x - ROAD_W * 0.5, maxX: x + ROAD_W * 0.5, minZ: zMin - 10, maxZ: zMax + 10, y: tier.y });

  for (let j = 0; j < Z_ROADS.length - 1; j++) {
    const za = Z_ROADS[j] + 11;
    const zb = Z_ROADS[j + 1] - 11;
    const segLen = zb - za;
    const zc = (za + zb) * 0.5;
    addBoxMesh(world, tier.railMat, x - ROAD_W * 0.5 + 0.35, tier.y + 0.24, zc, 0.38, 0.42, segLen);
    addBoxMesh(world, tier.railMat, x + ROAD_W * 0.5 - 0.35, tier.y + 0.24, zc, 0.38, 0.42, segLen);
    addBoxMesh(world, mats.stripe, x, tier.y + 0.03, zc, 0.36, 0.05, segLen * 0.55);

    if (isNearPark(x, zc)) continue;
    const showPillar = tier.pillarToGround ? j % 2 === 0 : j % 2 === 1;
    if (!showPillar) continue;
    const pY = tier.pillarToGround ? FLOOR1_Y * 0.5 : FLOOR1_Y * 1.5;
    const w = tier.pillarToGround ? 1.3 : 1.1;
    addBoxMesh(world, mats.slate, x - ROAD_W * 0.42, pY, zc, w, FLOOR1_Y, w, tier.pillarToGround);
    addBoxMesh(world, mats.slate, x + ROAD_W * 0.42, pY, zc, w, FLOOR1_Y, w, tier.pillarToGround);
  }
}

function buildCorridorEW(world, mats, tier, z, xBounds, worldData) {
  const { xMin, xMax, xMid, xSpan } = xBounds;
  addBoxMesh(world, mats.asphalt, xMid, tier.y - 0.38, z, xSpan, 0.76, ROAD_W, true);
  addBoxMesh(world, mats.slate, xMid, tier.y - 0.88, z, xSpan, 0.35, ROAD_W - 1.5);
  worldData.elevatedDecks.push({ minX: xMin - 10, maxX: xMax + 10, minZ: z - ROAD_W * 0.5, maxZ: z + ROAD_W * 0.5, y: tier.y });

  for (let i = 0; i < X_ROADS.length - 1; i++) {
    const xa = X_ROADS[i] + 11;
    const xb = X_ROADS[i + 1] - 11;
    const segLen = xb - xa;
    const xc = (xa + xb) * 0.5;
    addBoxMesh(world, tier.railMat, xc, tier.y + 0.24, z - ROAD_W * 0.5 + 0.35, segLen, 0.42, 0.38);
    addBoxMesh(world, tier.railMat, xc, tier.y + 0.24, z + ROAD_W * 0.5 - 0.35, segLen, 0.42, 0.38);
    addBoxMesh(world, mats.stripe, xc, tier.y + 0.03, z, segLen * 0.55, 0.05, 0.36);
  }
}

function buildPlazasAndRamps(world, mats, tiers, worldData) {
  const plazaNodes = [
    [-560, -370], [-560, 290], [-390, 120], [-220, -40],
    [-220, 460], [-60, -370], [-60, 120], [-60, 620],
    [100, -200], [100, 290], [270, 120], [440, 460],
    [600, -40], [600, 460]
  ];

  plazaNodes.forEach(([px, pz], idx) => {
    for (const tier of tiers) {
      addBoxMesh(world, mats.slate, px, tier.y - 0.85, pz, 48, 1.5, 48, true);
      addBoxMesh(world, mats.asphalt, px, tier.y + 0.02, pz, 44, 0.14, 44);
      addBoxMesh(world, tier.railMat, px, tier.y - 0.18, pz, 49, 0.32, 49);
      worldData.elevatedDecks.push({ minX: px - 25, maxX: px + 25, minZ: pz - 25, maxZ: pz + 25, y: tier.y });
    }
    if (idx >= 12) return;
    addExactRamp(world, mats, worldData, { cx: px + 15, botZ: pz - 96, topZ: pz - 22, botY: 0, topY: FLOOR1_Y, width: 11, railMat: mats.cyan, isStunt: false });
    addBoxMesh(world, mats.asphalt, px - 9, FLOOR1_Y - 0.38, pz - 98, 18, 0.76, 16, true);
    worldData.elevatedDecks.push({ minX: px - 22, maxX: px, minZ: pz - 108, maxZ: pz - 88, y: FLOOR1_Y });
    addExactRamp(world, mats, worldData, { cx: px - 15, botZ: pz - 96, topZ: pz - 22, botY: FLOOR1_Y, topY: FLOOR2_Y, width: 11, railMat: mats.gold, isStunt: false });
  });

  return plazaNodes;
}

function buildStuntsAndRings(world, mats, worldData) {
  const stuntList = [
    [100, 0, -560, -538], [-60, 0, 30, 52], [-60, 0, 210, 232], [-390, 0, -110, -88],
    [270, 0, 30, 52], [440, 0, 200, 222], [100, 1, -720, -700], [-60, FLOOR1_Y, 180, 202],
    [270, FLOOR1_Y, -120, -98], [-390, FLOOR1_Y, 340, 362], [-60, FLOOR2_Y, 180, 202], [440, FLOOR2_Y, 200, 222]
  ];
  const torusGeo = new THREE.TorusGeometry(6.5, 0.55, 8, 24);
  for (const [sx, sy, bz, tz] of stuntList) {
    addExactRamp(world, mats, worldData, { cx: sx, botZ: bz, topZ: tz, botY: sy, topY: sy + 5.2, width: 12, railMat: mats.orange, isStunt: true });
    const ring = new THREE.Mesh(torusGeo, sy >= FLOOR2_Y ? mats.gold : mats.cyan);
    ring.position.set(sx, sy + 9.2, tz + 14);
    world.add(ring);
    worldData.boostRings.push({ x: sx, y: sy + 9.2, z: tz + 14, mesh: ring, cooldown: 0 });
  }
  const skyRings = [[-220, FLOOR1_Y + 6, 120], [100, FLOOR2_Y + 6, -40], [600, FLOOR1_Y + 6, 290], [-560, FLOOR2_Y + 6, 120]];
  for (const [rx, ry, rz] of skyRings) {
    const ring = new THREE.Mesh(torusGeo, mats.cyan);
    ring.position.set(rx, ry, rz);
    world.add(ring);
    worldData.boostRings.push({ x: rx, y: ry, z: rz, mesh: ring, cooldown: 0 });
  }
}

function buildSkyscrapersAndPalms(world, mats, plazaNodes, worldData) {
  const palette = [0xe8eff8, 0xd8e4f2, 0xc3d5ea, 0xf2f6fc];
  const bMat = new THREE.MeshStandardMaterial({ color: 0xffffff, roughness: 0.65, metalness: 0.15 });
  const winMat = new THREE.MeshStandardMaterial({ color: 0x3ae2ff, emissive: 0x1ac8ff, emissiveIntensity: 0.65 });
  const bodies = [], wins = [];
  let seed = 2099;
  const rand = () => ((seed = (seed * 16807) % 2147483647) - 1) / 2147483646;

  for (let ix = 0; ix < X_ROADS.length - 1; ix++) {
    for (let iz = 0; iz < Z_ROADS.length - 1; iz++) {
      const cx = (X_ROADS[ix] + X_ROADS[ix + 1]) * 0.5;
      const cz = (Z_ROADS[iz] + Z_ROADS[iz + 1]) * 0.5;
      if (isNearPark(cx, cz) || isNearSpaceport(cx, cz)) continue;
      if (plazaNodes.some(([px, pz]) => Math.abs(cx - px) < 42 && cz > pz - 115 && cz < pz + 42)) continue;

      addBoxMesh(world, mats.sidewalk, cx, 0.14, cz, X_ROADS[ix + 1] - X_ROADS[ix] - ROAD_W - 4, 0.28, Z_ROADS[iz + 1] - Z_ROADS[iz] - ROAD_W - 4);
      const h = 22 + rand() * 58, w = 22 + rand() * 14, d = 22 + rand() * 14;
      const bx = cx + (rand() - 0.5) * 34, bz = cz + (rand() - 0.5) * 34;
      const q = new THREE.Quaternion();
      bodies.push({ m4: new THREE.Matrix4().compose(new THREE.Vector3(bx, h * 0.5, bz), q, new THREE.Vector3(w, h, d)), color: new THREE.Color(palette[Math.floor(rand() * 4)]) });
      wins.push(new THREE.Matrix4().compose(new THREE.Vector3(bx, h * 0.72, bz), q, new THREE.Vector3(w + 0.5, 2.2, d + 0.5)));
      worldData.buildingBoxes.push({ minX: bx - w * 0.5, maxX: bx + w * 0.5, minZ: bz - d * 0.5, maxZ: bz + d * 0.5, topY: h });
    }
  }

  const bInst = new THREE.InstancedMesh(BOX_GEO, bMat, bodies.length);
  bInst.castShadow = true;
  bInst.receiveShadow = true;
  bodies.forEach((b, i) => { bInst.setMatrixAt(i, b.m4); bInst.setColorAt(i, b.color); });
  bInst.instanceMatrix.needsUpdate = true;
  if (bInst.instanceColor) bInst.instanceColor.needsUpdate = true;
  const wInst = new THREE.InstancedMesh(BOX_GEO, winMat, wins.length);
  wins.forEach((m, i) => wInst.setMatrixAt(i, m));
  wInst.instanceMatrix.needsUpdate = true;
  world.add(bInst, wInst);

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
}

export function buildCityWorld(scene, worldData) {
  const world = new THREE.Group();
  scene.add(world);
  const mats = createMaterials();

  buildCoastAndPark(world, mats, worldData);
  buildGroundMarkings(world, mats);

  const xMin = X_ROADS[0], xMax = X_ROADS[X_ROADS.length - 1];
  const zMin = Z_ROADS[0], zMax = Z_ROADS[Z_ROADS.length - 1];
  const xBounds = { xMin, xMax, xMid: (xMin + xMax) * 0.5, xSpan: xMax - xMin + ROAD_W };
  const zBounds = { zMin, zMax, zMid: (zMin + zMax) * 0.5, zSpan: zMax - zMin + ROAD_W };
  const tiers = [
    { y: FLOOR1_Y, railMat: mats.cyan, pillarToGround: true },
    { y: FLOOR2_Y, railMat: mats.gold, pillarToGround: false }
  ];

  for (const tier of tiers) {
    for (const x of X_ROADS) buildCorridorNS(world, mats, tier, x, zBounds, worldData);
    for (const z of Z_ROADS) buildCorridorEW(world, mats, tier, z, xBounds, worldData);
  }

  const plazaNodes = buildPlazasAndRamps(world, mats, tiers, worldData);
  buildStuntsAndRings(world, mats, worldData);
  buildSkyscrapersAndPalms(world, mats, plazaNodes, worldData);
  buildObstaclesAndTraffic(world, mats, worldData, isNearPark);
  buildTaxiStops(worldData);
}
