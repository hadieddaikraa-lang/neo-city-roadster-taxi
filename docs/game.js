import * as THREE from './js/three.js';
import {
  CAMERA_MODES, DEFAULT_PR, DEFAULT_SETTINGS, STORAGE_PR, STORAGE_SETTINGS, clamp, loadJSON, saveJSON
} from './js/config.js';
import { SoundFX } from './js/audio.js';
import { createWorldData, buildCityWorld } from './js/world.js';
import { createRoadsterRig, createMissionBeacons } from './js/roadster.js';
import { createCarState, resetCarState, createInputController, triggerBarrelRoll, updateCarPhysics } from './js/physics.js';
import { syncPickupSlots, updateWorldAndMissions } from './js/missions.js';
import { createHudController } from './js/hud.js';

let prData = loadJSON(STORAGE_PR, DEFAULT_PR);
const settings = loadJSON(STORAGE_SETTINGS, DEFAULT_SETTINGS);
const sfx = new SoundFX(() => settings.volume);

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

scene.add(new THREE.HemisphereLight(0xbbe6ff, 0x3b4d63, 0.95));
const sunLight = new THREE.DirectionalLight(0xfff5de, 1.85);
sunLight.position.set(280, 420, -220);
sunLight.castShadow = true;
sunLight.shadow.mapSize.set(2048, 2048);
sunLight.shadow.camera.near = 20;
sunLight.shadow.camera.far = 1200;
Object.assign(sunLight.shadow.camera, { left: -260, right: 260, top: 260, bottom: -260 });
scene.add(sunLight, sunLight.target);

const worldData = createWorldData();
buildCityWorld(scene, worldData);
const rig = createRoadsterRig(scene, settings.paint);
const beacons = createMissionBeacons(scene);
const car = createCarState();
const hud = createHudController();
resetCarState(car, rig);

const state = {
  gameState: 'menu',
  gameMode: 'career',
  score: 0,
  courses: 0,
  combo: 1,
  comboTimer: 0,
  timeLeft: 180,
  carriedDropoffStop: null,
  toastTimer: 0,
  pendingRollDir: 1
};

const camCtrl = { mode: 0, orbitYaw: 0.55, orbitPitch: 0.26, zoom: 11.5, idleTimer: 3 };
const showToast = (msg) => hud.showToast(msg, state);

const inputs = createInputController(canvas, {
  onUnlockAudio: () => sfx.unlock(),
  getGameState: () => state.gameState,
  onCycleCamera: () => {
    camCtrl.mode = (camCtrl.mode + 1) % CAMERA_MODES.length;
    hud.updateCameraLabel(camCtrl.mode);
  },
  onRoll: (dir) => {
    state.pendingRollDir = dir;
    triggerBarrelRoll(car, state, sfx, showToast);
  },
  onPause: () => pauseGame(),
  onResume: () => resumeGame(),
  onMouseOrbit: (dx, dy) => {
    camCtrl.orbitYaw -= dx * 0.0055;
    camCtrl.orbitPitch = clamp(camCtrl.orbitPitch + dy * 0.004, 0.08, 1.15);
    camCtrl.idleTimer = 0;
  },
  onStickOrbit: (sx, sy) => {
    camCtrl.orbitYaw -= sx * 2.2;
    camCtrl.orbitPitch = clamp(camCtrl.orbitPitch + sy * 1.4, 0.08, 1.15);
    camCtrl.idleTimer = 0;
  },
  onZoom: (delta) => { camCtrl.zoom = clamp(camCtrl.zoom + delta, 5.5, 24); }
}, () => settings);

function commitRecords() {
  prData.bestScore = Math.max(prData.bestScore, state.score);
  prData.bestCourses = Math.max(prData.bestCourses, state.courses);
  prData.bestCombo = Math.max(prData.bestCombo, state.combo);
  prData.totalKm = Number((prData.totalKm + car.distanceMeters / 1000).toFixed(2));
  car.distanceMeters = 0;
  saveJSON(STORAGE_PR, prData);
}

function startGame(mode) {
  sfx.unlock();
  Object.assign(state, { gameMode: mode, score: 0, courses: 0, combo: 1, comboTimer: 0, timeLeft: 180, carriedDropoffStop: null, gameState: 'playing' });
  resetCarState(car, rig);
  syncPickupSlots(worldData.stops, beacons.pickupSlots);
  camCtrl.orbitYaw = Math.PI;
  camCtrl.idleTimer = 3;
  hud.els.menuOverlay.classList.remove('visible');
  hud.els.menuOverlay.classList.add('hidden');
  hud.els.pauseOverlay.classList.add('hidden');
  hud.els.hud.classList.remove('hidden');
}

function pauseGame() {
  if (state.gameState !== 'playing') return;
  state.gameState = 'paused';
  sfx.updateContinuous(0, false, false);
  hud.els.pauseTitle.textContent = 'PAUSE';
  hud.els.pauseSummary.textContent = `Score actuel : ${state.score} · Courses : ${state.courses}`;
  hud.els.btnResume.classList.remove('hidden');
  hud.els.pauseOverlay.classList.remove('hidden');
}

function resumeGame() {
  if (state.gameState !== 'paused') return;
  state.gameState = 'playing';
  hud.els.pauseOverlay.classList.add('hidden');
}

function endCareerRun() {
  state.gameState = 'ended';
  sfx.updateContinuous(0, false, false);
  commitRecords();
  hud.els.pauseTitle.textContent = 'FIN DU SERVICE!';
  hud.setEndRunSummary(state.score, state.courses);
  hud.els.btnResume.classList.add('hidden');
  hud.els.pauseOverlay.classList.remove('hidden');
}

function backToShowroom() {
  commitRecords();
  state.gameState = 'menu';
  state.carriedDropoffStop = null;
  sfx.updateContinuous(0, false, false);
  resetCarState(car, rig);
  camCtrl.orbitYaw = 0.55;
  camCtrl.orbitPitch = 0.26;
  hud.els.hud.classList.add('hidden');
  hud.els.pauseOverlay.classList.add('hidden');
  hud.els.menuOverlay.classList.remove('hidden');
  hud.els.menuOverlay.classList.add('visible');
}

function setupUIHandlers() {
  const modalRecords = document.getElementById('modal-records');
  const modalControls = document.getElementById('modal-controls');
  const modalSettings = document.getElementById('modal-settings');
  const modalsById = { 'modal-records': modalRecords, 'modal-controls': modalControls, 'modal-settings': modalSettings };

  const swatches = Array.from(document.querySelectorAll('.swatch'));
  swatches.forEach((btn) => {
    btn.classList.toggle('active', btn.dataset.color.toLowerCase() === settings.paint.toLowerCase());
    btn.addEventListener('click', () => {
      sfx.unlock();
      swatches.forEach((s) => s.classList.remove('active'));
      btn.classList.add('active');
      settings.paint = btn.dataset.color;
      rig.paintMaterial.color.set(settings.paint);
      saveJSON(STORAGE_SETTINGS, settings);
      sfx.playPickup();
    });
  });

  document.getElementById('btn-play-career').addEventListener('click', () => startGame('career'));
  document.getElementById('btn-play-free').addEventListener('click', () => startGame('free'));
  document.getElementById('btn-records').addEventListener('click', () => { commitRecords(); hud.refreshPRModal(prData); modalRecords.classList.remove('hidden'); });
  document.getElementById('btn-controls').addEventListener('click', () => modalControls.classList.remove('hidden'));
  document.getElementById('btn-settings').addEventListener('click', () => modalSettings.classList.remove('hidden'));

  document.querySelectorAll('[data-close]').forEach((btn) => {
    const targetModal = modalsById[btn.dataset.close];
    if (targetModal) btn.addEventListener('click', () => targetModal.classList.add('hidden'));
  });

  document.getElementById('btn-pause').addEventListener('click', pauseGame);
  hud.els.btnResume.addEventListener('click', resumeGame);
  document.getElementById('btn-restart').addEventListener('click', () => startGame(state.gameMode));
  document.getElementById('btn-to-menu').addEventListener('click', backToShowroom);

  setupSettingsUI(modalRecords);
}

function setupSettingsUI() {
  const optVol = document.getElementById('opt-volume');
  const optSens = document.getElementById('opt-sens');
  const optQual = document.getElementById('opt-quality');
  const valVol = document.getElementById('val-volume');
  const valSens = document.getElementById('val-sens');

  optVol.value = Math.round(settings.volume * 100);
  optSens.value = Math.round(settings.sensitivity * 100);
  optQual.value = settings.quality;
  valVol.textContent = `${optVol.value}%`;
  valSens.textContent = `${settings.sensitivity.toFixed(1)}x`;

  optVol.addEventListener('input', () => { settings.volume = optVol.value / 100; valVol.textContent = `${optVol.value}%`; saveJSON(STORAGE_SETTINGS, settings); });
  optSens.addEventListener('input', () => { settings.sensitivity = optSens.value / 100; valSens.textContent = `${settings.sensitivity.toFixed(1)}x`; saveJSON(STORAGE_SETTINGS, settings); });
  optQual.addEventListener('change', () => { settings.quality = optQual.value; renderer.shadowMap.enabled = true; saveJSON(STORAGE_SETTINGS, settings); });
  document.getElementById('btn-reset-pr').addEventListener('click', () => { prData = { ...DEFAULT_PR }; saveJSON(STORAGE_PR, prData); hud.refreshPRModal(prData); });

  window.addEventListener('resize', () => {
    camera.aspect = window.innerWidth / window.innerHeight;
    camera.updateProjectionMatrix();
    renderer.setSize(window.innerWidth, window.innerHeight);
  });
}

function updateCamera(dt) {
  if (state.gameState === 'menu') {
    if (!inputs.isDragging()) camCtrl.orbitYaw += dt * 0.28;
    const tx = car.x - 1.6, ty = car.y + 0.95, tz = car.z;
    camera.position.set(tx + Math.sin(camCtrl.orbitYaw) * 7.4, ty + Math.sin(camCtrl.orbitPitch) * 3.8 + 0.8, tz + Math.cos(camCtrl.orbitYaw) * 7.4);
    camera.lookAt(tx, ty, tz);
    return;
  }

  camCtrl.idleTimer += dt;
  if (camCtrl.idleTimer > 2.2 && !inputs.isDragging() && camCtrl.mode === 0) {
    const diff = Math.atan2(Math.sin(car.yaw + Math.PI - camCtrl.orbitYaw), Math.cos(car.yaw + Math.PI - camCtrl.orbitYaw));
    camCtrl.orbitYaw += diff * Math.min(1, dt * 2.2);
  }

  if (camCtrl.mode === 2) {
    const fx = Math.sin(car.yaw), fz = Math.cos(car.yaw);
    camera.position.set(car.x + fx * 0.8, car.y + 1.55, car.z + fz * 0.8);
    camera.lookAt(car.x + fx * 30, car.y + 1.15, car.z + fz * 30);
    return;
  }

  const dist = camCtrl.mode === 1 ? 8.2 : (camCtrl.mode === 3 ? 21 : camCtrl.zoom);
  const h = camCtrl.mode === 3 ? 13 : (2.2 + Math.sin(camCtrl.orbitPitch) * dist * 0.65);
  const angle = camCtrl.mode === 1 ? car.yaw + Math.PI : camCtrl.orbitYaw;
  camera.position.lerp(new THREE.Vector3(car.x + Math.sin(angle) * dist, Math.max(car.y + 1.2, car.y + h), car.z + Math.cos(angle) * dist), Math.min(1, dt * 11));
  camera.lookAt(car.x, car.y + 1.1, car.z);
  sunLight.position.set(car.x + 180, car.y + 280, car.z - 140);
  sunLight.target.position.set(car.x, car.y, car.z);
}

setupUIHandlers();
let lastTime = performance.now();
function animate(now) {
  requestAnimationFrame(animate);
  const dt = Math.min(0.05, (now - lastTime) / 1000);
  lastTime = now;

  if (state.gameState === 'playing') {
    if (state.gameMode === 'career' && (state.timeLeft -= dt) <= 0) {
      state.timeLeft = 0;
      endCareerRun();
    }
    if (state.toastTimer > 0 && (state.toastTimer -= dt) <= 0) hud.els.eventToast.classList.add('hidden');
    const kmh = updateCarPhysics(dt, car, inputs.read(dt), worldData, rig, prData, sfx);
    updateWorldAndMissions(dt, now / 1000, car, worldData, beacons, rig, state, sfx, showToast);
    hud.updateHUD(kmh, car, state, worldData, beacons);
  }

  updateCamera(dt);
  renderer.render(scene, camera);
}
requestAnimationFrame(animate);
