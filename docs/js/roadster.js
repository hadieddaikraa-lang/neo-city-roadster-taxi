import * as THREE from './three.js';

const BOX_GEO = new THREE.BoxGeometry(1, 1, 1);

function addPart(parent, mat, x, y, z, w, h, d, castShadow = false) {
  const m = new THREE.Mesh(BOX_GEO, mat);
  m.position.set(x, y, z);
  m.scale.set(w, h, d);
  m.castShadow = castShadow;
  m.receiveShadow = true;
  parent.add(m);
  return m;
}

function addCarWheelsAndJets(carVisual, tireMat, rimMat, jetMat) {
  const wheels = [];
  const wheelGeo = new THREE.CylinderGeometry(0.41, 0.41, 0.30, 18);
  const rimGeo = new THREE.CylinderGeometry(0.26, 0.26, 0.32, 10);
  const wheelCoords = [
    [-0.95, 0.41, 1.38], [0.95, 0.41, 1.38],
    [-0.95, 0.41, -1.38], [0.95, 0.41, -1.38]
  ];
  for (const [wx, wy, wz] of wheelCoords) {
    const pivot = new THREE.Group();
    pivot.position.set(wx, wy, wz);
    const tire = new THREE.Mesh(wheelGeo, tireMat);
    tire.rotation.z = Math.PI * 0.5;
    tire.castShadow = true;
    const rim = new THREE.Mesh(rimGeo, rimMat);
    rim.rotation.z = Math.PI * 0.5;
    pivot.add(tire, rim);
    carVisual.add(pivot);
    wheels.push(pivot);
  }

  const hoverJets = [];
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

  return { wheels, hoverJets };
}

export function createRoadsterRig(scene, initialPaint) {
  const paintMaterial = new THREE.MeshStandardMaterial({
    color: new THREE.Color(initialPaint), roughness: 0.22, metalness: 0.38
  });
  const carRoot = new THREE.Group();
  const carVisual = new THREE.Group();
  carRoot.add(carVisual);
  scene.add(carRoot);

  const darkTrim = new THREE.MeshStandardMaterial({ color: 0x161b24, roughness: 0.55, metalness: 0.4 });
  const glassMat = new THREE.MeshStandardMaterial({ color: 0x111a26, roughness: 0.08, metalness: 0.9 });
  const redLed = new THREE.MeshStandardMaterial({ color: 0xff2233, emissive: 0xff1122, emissiveIntensity: 1.5 });
  const taxiYellow = new THREE.MeshStandardMaterial({ color: 0xffcc22, emissive: 0xffa800, emissiveIntensity: 0.7 });
  const tireMat = new THREE.MeshStandardMaterial({ color: 0x181c22, roughness: 0.85 });
  const rimMat = new THREE.MeshStandardMaterial({ color: 0xdce4f0, roughness: 0.25, metalness: 0.85 });
  const jetMat = new THREE.MeshStandardMaterial({
    color: 0x4ef0ff, emissive: 0x20d6ff, emissiveIntensity: 2.0, transparent: true, opacity: 0.88
  });

  addPart(carVisual, darkTrim, 0, 0.36, 0, 2.02, 0.22, 4.46, true);
  addPart(carVisual, paintMaterial, 0, 0.64, 0.08, 1.98, 0.46, 4.35, true);
  addPart(carVisual, paintMaterial, 0, 0.60, 1.52, 1.88, 0.28, 1.45, true).rotation.x = 0.14;
  addPart(carVisual, glassMat, 0, 0.99, -0.18, 1.46, 0.44, 2.15, true).rotation.x = -0.06;
  addPart(carVisual, paintMaterial, 0, 0.86, -1.78, 1.94, 0.24, 0.76, true);
  addPart(carVisual, redLed, 0, 0.86, -2.18, 1.82, 0.09, 0.06);
  addPart(carVisual, taxiYellow, 1.0, 0.62, 0, 0.04, 0.1, 1.9);
  addPart(carVisual, taxiYellow, -1.0, 0.62, 0, 0.04, 0.1, 1.9);
  addPart(carVisual, taxiYellow, 0, 1.26, -0.15, 0.56, 0.14, 0.24);
  addPart(carVisual, new THREE.MeshStandardMaterial({ color: 0xffffff, emissive: 0xdff8ff, emissiveIntensity: 1.4 }), 0, 0.56, 2.24, 1.72, 0.07, 0.06);

  const boostGlows = [];
  const portGeo = new THREE.CylinderGeometry(0.11, 0.11, 0.05, 14);
  const glowGeo = new THREE.CylinderGeometry(0.08, 0.08, 0.06, 12);
  for (let i = 0; i < 4; i++) {
    const px = -0.42 + i * 0.28;
    const port = new THREE.Mesh(portGeo, darkTrim);
    port.rotation.x = Math.PI * 0.5;
    port.position.set(px, 0.52, -2.18);
    const glow = new THREE.Mesh(glowGeo, jetMat);
    glow.rotation.x = Math.PI * 0.5;
    glow.position.set(px, 0.52, -2.19);
    carVisual.add(port, glow);
    boostGlows.push(glow);
  }

  const { wheels, hoverJets } = addCarWheelsAndJets(carVisual, tireMat, rimMat, jetMat);

  const skyArrowGroup = new THREE.Group();
  const arrowMat = new THREE.MeshStandardMaterial({ color: 0xffd54f, emissive: 0xffaa00, emissiveIntensity: 1.1 });
  addPart(skyArrowGroup, arrowMat, 0, 0, -0.5, 0.42, 0.26, 1.5);
  const arrowHead = new THREE.Mesh(new THREE.ConeGeometry(0.65, 1.2, 4), arrowMat);
  arrowHead.rotation.x = Math.PI * 0.5;
  arrowHead.position.set(0, 0, 0.75);
  skyArrowGroup.add(arrowHead);
  skyArrowGroup.visible = false;
  skyArrowGroup.position.set(0, 3.2, 0);
  carRoot.add(skyArrowGroup);

  return { carRoot, carVisual, paintMaterial, wheels, hoverJets, boostGlows, skyArrowGroup };
}

export function createMissionBeacons(scene) {
  const beaconGroup = new THREE.Group();
  scene.add(beaconGroup);

  const pillarGeo = new THREE.CylinderGeometry(3.2, 3.2, 26, 16, 1, true);
  const pickupMat = new THREE.MeshBasicMaterial({ color: 0xffd230, transparent: true, opacity: 0.35, side: THREE.DoubleSide });
  const dropoffMat = new THREE.MeshBasicMaterial({ color: 0x38ff8c, transparent: true, opacity: 0.42, side: THREE.DoubleSide });
  const bodyMat = new THREE.MeshStandardMaterial({ color: 0xffe066, emissive: 0x443300 });
  const headMat = new THREE.MeshStandardMaterial({ color: 0xf7d2b5 });

  const pickupSlots = [];
  for (let i = 0; i < 4; i++) {
    const g = new THREE.Group();
    const pillar = new THREE.Mesh(pillarGeo, pickupMat);
    pillar.position.y = 13;
    const paxBody = new THREE.Mesh(new THREE.BoxGeometry(0.8, 1.8, 0.6), bodyMat);
    paxBody.position.y = 1.0;
    const paxHead = new THREE.Mesh(new THREE.BoxGeometry(0.55, 0.55, 0.55), headMat);
    paxHead.position.y = 2.2;
    g.add(pillar, paxBody, paxHead);
    beaconGroup.add(g);
    pickupSlots.push({ group: g, stopIndex: -1 });
  }

  const dropoffBeacon = new THREE.Mesh(new THREE.CylinderGeometry(4.2, 4.2, 34, 18, 1, true), dropoffMat);
  dropoffBeacon.visible = false;
  beaconGroup.add(dropoffBeacon);

  return { pickupSlots, dropoffBeacon };
}
