import * as THREE from './three.js';
import { FLOOR1_Y, FLOOR2_Y, X_ROADS, Z_ROADS } from './config.js';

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

export function buildObstaclesAndTraffic(world, mats, worldData, isNearPark) {
  buildJumpHurdles(world, mats, worldData, isNearPark);
  buildMovingBeams(world, mats, worldData);
  buildTrafficCars(world, mats, worldData);
}

function buildJumpHurdles(world, mats, worldData, isNearPark) {
  for (let i = 0; i < 36; i++) {
    const tier = i % 3;
    const y = tier === 0 ? 0 : (tier === 1 ? FLOOR1_Y : FLOOR2_Y);
    const ns = i % 2 === 0;
    const coord = ns ? X_ROADS[i % X_ROADS.length] : Z_ROADS[i % Z_ROADS.length];
    let along = -440 + ((i * 157) % 960);
    if (Math.abs(along) < 70 && Math.abs(coord) < 70) along += 120;
    const x = ns ? coord : along, z = ns ? along : coord;
    if (isNearPark(x, z)) continue;

    const g = new THREE.Group();
    g.position.set(x, y, z);
    if (!ns) g.rotation.y = Math.PI * 0.5;
    addPart(g, mats.hurdle, 0, 1.15, 0, 13.5, 2.2, 0.9);
    addPart(g, mats.slate, -6.9, 1.5, 0, 0.8, 3.0, 1.2);
    addPart(g, mats.slate, 6.9, 1.5, 0, 0.8, 3.0, 1.2);
    world.add(g);
    worldData.jumpHurdles.push({ x, y, z, radiusX: ns ? 6.8 : 0.9, radiusZ: ns ? 0.9 : 6.8, topY: y + 2.35, cooldown: 0 });
  }
}

function buildMovingBeams(world, mats, worldData) {
  const beamSpots = [
    [-60, 0, 190], [100, 0, -280], [-390, 0, 200], [440, 0, -90],
    [-60, FLOOR1_Y, 200], [270, FLOOR1_Y, 370], [-390, FLOOR1_Y, -110], [600, FLOOR1_Y, 190],
    [-60, FLOOR2_Y, 200], [100, FLOOR2_Y, 370], [-220, FLOOR2_Y, -110], [440, FLOOR2_Y, 370]
  ];
  beamSpots.forEach(([bx, by, bz], i) => {
    const g = new THREE.Group();
    g.position.set(bx, by, bz);
    addPart(g, mats.slate, -7.8, 4.2, 0, 0.9, 8.4, 0.9);
    addPart(g, mats.slate, 7.8, 4.2, 0, 0.9, 8.4, 0.9);
    const bar = addPart(g, mats.hurdle, 0, 3.5, 0, 15.2, 0.65, 0.65);
    world.add(g);
    worldData.movingBeams.push({ x: bx, y: by, z: bz, width: 15, phase: i * 0.9, barMesh: bar, cooldown: 0 });
  });
}

function buildTrafficCars(world, mats, worldData) {
  const tMats = [0x3b82f6, 0xf59e0b, 0x10b981, 0xec4899].map((c) => new THREE.MeshStandardMaterial({ color: c, roughness: 0.4 }));
  const lanes = [
    { x: -215.5, y: 0, start: -480, dirZ: 1, dirX: 0, len: 1020 },
    { x: 95.5, y: 0, start: 540, dirZ: -1, dirX: 0, len: 1020 },
    { z: 124.5, y: 0, start: -480, dirZ: 0, dirX: 1, len: 1020 },
    { x: -55.5, y: FLOOR1_Y, start: -480, dirZ: 1, dirX: 0, len: 1020 },
    { x: 265.5, y: FLOOR1_Y, start: 540, dirZ: -1, dirX: 0, len: 1020 },
    { x: 104.5, y: FLOOR2_Y, start: -480, dirZ: 1, dirX: 0, len: 1020 },
    { z: 285.5, y: FLOOR2_Y, start: 540, dirZ: 0, dirX: -1, len: 1020 }
  ];
  lanes.forEach((lane, lIdx) => {
    for (let c = 0; c < 4; c++) {
      const m = new THREE.Group();
      addPart(m, tMats[(lIdx + c) % tMats.length], 0, 0.75, 0, 2.0, 1.0, 4.3, true);
      addPart(m, mats.slate, 0, 1.35, -0.1, 1.65, 0.55, 2.1);
      m.rotation.y = lane.dirX ? (lane.dirX > 0 ? Math.PI * 0.5 : -Math.PI * 0.5) : (lane.dirZ < 0 ? Math.PI : 0);
      world.add(m);
      const off = (c / 4) * lane.len;
      const sx = lane.dirX ? lane.start + lane.dirX * off : lane.x;
      const sz = lane.dirZ ? lane.start + lane.dirZ * off : lane.z;
      m.position.set(sx, lane.y, sz);
      worldData.trafficCars.push({ ...lane, x: sx, z: sz, progress: off, speed: 24 + (lIdx % 3) * 6, mesh: m });
    }
  });
}

export function buildTaxiStops(worldData) {
  const specs = [
    ['Boulevard Central (Rue)', 'Centre Néon', 0, -60, -40], ['Jetée de l\'Océan (Plage)', 'Corniche Océan', 0, 100, -720],
    ['Corniche des Palmiers (Rue)', 'Corniche Océan', 0, -220, -540], ['Parc Central Lac (Rue)', 'Parc Central', 0, -220, -140],
    ['Spatioport Starship (Piste)', 'Spatioport', 0, 470, -370], ['Quartier Ouest (Rue)', 'District Cyber', 0, -560, 120],
    ['Plaza Étoile Sud (Rue)', 'Plaza Étoile', 0, 270, -200], ['Tour Apex Nord (Rue)', 'Tour Apex', 0, -60, 620],
    ['Dôme Nova Est (Rue)', 'Dôme Nova', 0, 600, 290], ['Promenade Vektor (Rue)', 'Promenade Vektor', 0, -390, 460],
    ['Cité Zénith Nord-Est (Rue)', 'Cité Zénith', 0, 440, 620], ['Station Solaire (Rue)', 'Quartier Solaire', 0, 100, 120],
    ['Sky-Plaza Centrale (2ème Étage)', 'Centre Néon', 1, -60, 120], ['Sky-Plaza Ouest (2ème Étage)', 'District Cyber', 1, -390, 120],
    ['Sky-Plaza Étoile (2ème Étage)', 'Plaza Étoile', 1, 270, 120], ['Terrasse Océan (2ème Étage)', 'Corniche Océan', 1, -560, -370],
    ['Viaduc Vektor Nord (2ème Étage)', 'Promenade Vektor', 1, -220, 460], ['Belvédère Spatioport (2ème Étage)', 'Spatioport', 1, 600, -40],
    ['Apex Nord (2ème Étage)', 'Tour Apex', 1, -60, 620], ['Passerelle Solaire (2ème Étage)', 'Quartier Solaire', 1, 100, 290],
    ['Cité Zénith (2ème Étage)', 'Cité Zénith', 1, 440, 460], ['Dôme Nova Est (2ème Étage)', 'Dôme Nova', 1, 600, 460],
    ['Parc Survol (2ème Étage)', 'Parc Central', 1, -220, -40], ['Boulevard Sud (2ème Étage)', 'Centre Néon', 1, -60, -370],
    ['Sommet Tour Centrale (3ème Étage)', 'Centre Néon', 2, -60, 120], ['Sky-Deck Ouest (3ème Étage)', 'District Cyber', 2, -390, 120],
    ['Sky-Deck Étoile (3ème Étage)', 'Plaza Étoile', 2, 270, 120], ['Sky-Deck Océan (3ème Étage)', 'Corniche Océan', 2, -560, -370],
    ['Observatoire Vektor (3ème Étage)', 'Promenade Vektor', 2, -220, 460], ['Tour Spatioport (3ème Étage)', 'Spatioport', 2, 600, -40],
    ['Panoramique Apex (3ème Étage)', 'Tour Apex', 2, -60, 620], ['Station Solaire (3ème Étage)', 'Quartier Solaire', 2, 100, 290],
    ['Horizons Zénith (3ème Étage)', 'Cité Zénith', 2, 440, 460], ['Sommet Nova Est (3ème Étage)', 'Dôme Nova', 2, 600, 460],
    ['Survol Lac (3ème Étage)', 'Parc Central', 2, -220, -40], ['Portail Sud 36m (3ème Étage)', 'Centre Néon', 2, 100, -200]
  ];
  for (const [name, district, tier, x, z] of specs) {
    const y = tier === 0 ? 0 : (tier === 1 ? FLOOR1_Y : FLOOR2_Y);
    worldData.stops.push({ id: worldData.stops.length, name, district, tier, x, y, z });
  }
}
