import { CAMERA_MODES, FLOOR1_Y, FLOOR2_Y, X_ROADS, Z_ROADS, clamp } from './config.js';

function cacheHudElements() {
  const radarCanvas = document.getElementById('radar-canvas');
  return {
    menuOverlay: document.getElementById('menu-overlay'),
    hud: document.getElementById('hud'),
    pauseOverlay: document.getElementById('pause-overlay'),
    pauseTitle: document.getElementById('pause-title'),
    pauseSummary: document.getElementById('pause-summary'),
    btnResume: document.getElementById('btn-resume'),
    hudScore: document.getElementById('hud-score'),
    hudCourses: document.getElementById('hud-courses'),
    hudCombo: document.getElementById('hud-combo'),
    hudTimer: document.getElementById('hud-timer'),
    hudSpeed: document.getElementById('hud-speed'),
    barThrust: document.getElementById('bar-thrust'),
    barTurbo: document.getElementById('bar-turbo'),
    floorBadge: document.getElementById('floor-badge'),
    camBadge: document.getElementById('cam-badge'),
    missionState: document.getElementById('mission-state'),
    missionTarget: document.getElementById('mission-target'),
    missionMeta: document.getElementById('mission-meta'),
    eventToast: document.getElementById('event-toast'),
    prScore: document.getElementById('pr-score'),
    prDeliveries: document.getElementById('pr-deliveries'),
    prCombo: document.getElementById('pr-combo'),
    prSpeed: document.getElementById('pr-speed'),
    prDistance: document.getElementById('pr-distance'),
    radarCanvas,
    rCtx: radarCanvas.getContext('2d')
  };
}

function updateFloorBadge(els, y) {
  if (y >= FLOOR2_Y - 4) {
    els.floorBadge.textContent = 'ÉTAGE 2 — 36M';
    els.floorBadge.className = 'floor-badge tier-2';
  } else if (y >= FLOOR1_Y - 4) {
    els.floorBadge.textContent = 'ÉTAGE 1 — 18M';
    els.floorBadge.className = 'floor-badge tier-1';
  } else {
    els.floorBadge.textContent = 'ÉTAGE 0 — RUE';
    els.floorBadge.className = 'floor-badge tier-0';
  }
}

function updateMissionBanner(els, car, dest) {
  if (dest) {
    const dist = Math.round(Math.hypot(dest.x - car.x, dest.z - car.z));
    els.missionState.textContent = `DÉPOSEZ LE CLIENT · ÉTAGE ${dest.tier}`;
    els.missionState.className = 'mission-state dropoff';
    els.missionTarget.textContent = dest.name;
    els.missionMeta.textContent = `Distance : ${dist} m · Quartier ${dest.district}`;
    return;
  }
  els.missionState.textContent = 'CHERCHEZ UN PASSAGER (COLONNE JAUNE)';
  els.missionState.className = 'mission-state';
  els.missionTarget.textContent = '4 clients attendent dans NEO CITY 2099';
  els.missionMeta.textContent = 'Montez sur les rampes ou utilisez Espace';
}

function drawRadarRoadsAndBlips(rCtx, w, half, scale, car, dest, stops, pickupSlots) {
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
  if (dest) {
    const tx = clamp(half + (dest.x - car.x) * scale, 8, w - 8);
    const tz = clamp(half - (dest.z - car.z) * scale, 8, w - 8);
    rCtx.fillStyle = '#38ff8c';
    rCtx.beginPath(); rCtx.arc(tx, tz, 5.5, 0, Math.PI * 2); rCtx.fill();
    return;
  }
  rCtx.fillStyle = '#ffd230';
  for (const slot of pickupSlots) {
    const s = stops[slot.stopIndex];
    if (!s) continue;
    const px = clamp(half + (s.x - car.x) * scale, 8, w - 8);
    const pz = clamp(half - (s.z - car.z) * scale, 8, w - 8);
    rCtx.beginPath(); rCtx.arc(px, pz, 4.5, 0, Math.PI * 2); rCtx.fill();
  }
}

function drawRadarMinimap(els, car, dest, stops, pickupSlots) {
  const rCtx = els.rCtx, w = els.radarCanvas.width, half = w * 0.5;
  rCtx.clearRect(0, 0, w, w);
  rCtx.save();
  rCtx.beginPath();
  rCtx.arc(half, half, half - 2, 0, Math.PI * 2);
  rCtx.clip();

  drawRadarRoadsAndBlips(rCtx, w, half, 0.22, car, dest, stops, pickupSlots);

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

function formatTimer(gameMode, timeLeft) {
  if (gameMode !== 'career') return 'LIBRE';
  const total = Math.max(0, timeLeft);
  const m = String(Math.floor(total / 60)).padStart(2, '0');
  const s = String(Math.floor(total % 60)).padStart(2, '0');
  return `${m}:${s}`;
}

export function createHudController() {
  const els = cacheHudElements();

  return {
    els,
    setEndRunSummary(score, courses) {
      const scoreStrong = document.createElement('strong');
      scoreStrong.textContent = String(score);
      const coursesStrong = document.createElement('strong');
      coursesStrong.textContent = String(courses);
      els.pauseSummary.replaceChildren(
        document.createTextNode('Score final : '), scoreStrong,
        document.createElement('br'),
        document.createTextNode('Courses complétées : '), coursesStrong
      );
    },
    showToast(text, state) {
      els.eventToast.textContent = text;
      els.eventToast.classList.remove('hidden');
      state.toastTimer = 2.0;
    },
    refreshPRModal(prData) {
      els.prScore.textContent = prData.bestScore.toLocaleString('fr-FR');
      els.prDeliveries.textContent = String(prData.bestCourses);
      els.prCombo.textContent = `x${prData.bestCombo}`;
      els.prSpeed.textContent = `${prData.maxSpeed} km/h`;
      els.prDistance.textContent = `${prData.totalKm.toFixed(2)} km`;
    },
    updateCameraLabel(camMode) {
      els.camBadge.textContent = `V: ${CAMERA_MODES[camMode]} · Souris 360°`;
    },
    updateHUD(kmh, car, state, worldData, beacons) {
      els.hudScore.textContent = state.score.toLocaleString('fr-FR');
      els.hudCourses.textContent = String(state.courses);
      els.hudCombo.textContent = `x${state.combo}`;
      els.hudTimer.textContent = formatTimer(state.gameMode, state.timeLeft);
      els.hudSpeed.textContent = String(kmh);
      els.barThrust.style.width = `${car.thrustEnergy}%`;
      els.barTurbo.style.width = `${car.turboEnergy}%`;
      updateFloorBadge(els, car.y);
      updateMissionBanner(els, car, state.carriedDropoffStop);
      drawRadarMinimap(els, car, state.carriedDropoffStop, worldData.stops, beacons.pickupSlots);
    }
  };
}
