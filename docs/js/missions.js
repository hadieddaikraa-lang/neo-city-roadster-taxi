export function pickUnusedStopIndex(stops, pickupSlots) {
  const used = new Set(pickupSlots.map((s) => s.stopIndex));
  let idx = Math.floor(Math.random() * stops.length);
  let tries = 0;
  while (used.has(idx) && tries++ < 40) {
    idx = Math.floor(Math.random() * stops.length);
  }
  return idx;
}

export function syncPickupSlots(stops, pickupSlots) {
  for (const slot of pickupSlots) {
    if (slot.stopIndex < 0) slot.stopIndex = pickUnusedStopIndex(stops, pickupSlots);
    const s = stops[slot.stopIndex];
    slot.group.position.set(s.x, s.y, s.z);
  }
}

function updateBoostRings(dt, car, boostRings, state, sfx, showToast) {
  for (const r of boostRings) {
    r.mesh.rotation.z += dt * 1.4;
    if (r.cooldown > 0) r.cooldown -= dt;
    if (r.cooldown > 0 || Math.hypot(car.x - r.x, car.y + 0.8 - r.y, car.z - r.z) >= 7.2) continue;

    r.cooldown = 3.0;
    car.vx += Math.sin(car.yaw) * 30;
    car.vz += Math.cos(car.yaw) * 30;
    car.thrustEnergy = Math.min(100, car.thrustEnergy + 45);
    car.turboEnergy = Math.min(100, car.turboEnergy + 60);
    const pts = 200 * state.combo;
    state.score += pts;
    sfx.playBoost();
    showToast(`ANNEAU BOOST! +${pts}`);
  }
}

function updatePropulsionHazards(dt, timeSec, car, worldData, sfx, showToast) {
  for (const h of worldData.jumpHurdles) {
    if (h.cooldown > 0) h.cooldown -= dt;
    if (car.rollTimer > 0 || h.cooldown > 0) continue;
    if (Math.abs(car.x - h.x) >= h.radiusX + 1.1 || Math.abs(car.z - h.z) >= h.radiusZ + 1.1) continue;
    if (car.y < h.y - 0.5 || car.y >= h.topY) continue;

    h.cooldown = 1.6;
    car.vx *= 0.45;
    car.vz *= 0.45;
    car.vy = 5;
    sfx.playHit();
    showToast('SAUTEZ AVEC ESPACE!');
  }

  for (const b of worldData.movingBeams) {
    if (b.cooldown > 0) b.cooldown -= dt;
    const beamY = 2.6 + Math.sin(timeSec * 2.2 + b.phase) * 1.8;
    b.barMesh.position.y = beamY;
    if (car.rollTimer > 0 || b.cooldown > 0) continue;
    if (Math.abs(car.x - b.x) >= 7.5 || Math.abs(car.z - b.z) >= 1.5) continue;
    if (Math.abs((car.y + 0.6) - (b.y + beamY)) >= 1.2) continue;

    b.cooldown = 1.6;
    car.vx *= 0.5;
    car.vz *= 0.5;
    sfx.playHit();
    showToast('ESQUIVEZ AVEC A / E!');
  }
}

function updateTrafficCars(dt, car, trafficCars, sfx) {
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
}

function updateTaxiMissions(dt, car, worldData, beacons, rig, state, sfx, showToast) {
  if (state.comboTimer > 0) {
    state.comboTimer -= dt;
    if (state.comboTimer <= 0) state.combo = 1;
  }

  if (!state.carriedDropoffStop) {
    rig.skyArrowGroup.visible = false;
    beacons.dropoffBeacon.visible = false;
    for (const slot of beacons.pickupSlots) {
      const s = worldData.stops[slot.stopIndex];
      if (!s) continue;
      slot.group.visible = true;
      slot.group.rotation.y += dt * 1.2;
      if (Math.hypot(car.x - s.x, car.z - s.z) >= 9.5 || Math.abs(car.y - s.y) >= 5.5) continue;

      let dest = worldData.stops[Math.floor(Math.random() * worldData.stops.length)];
      while (dest.id === s.id) dest = worldData.stops[Math.floor(Math.random() * worldData.stops.length)];
      state.carriedDropoffStop = dest;
      slot.stopIndex = pickUnusedStopIndex(worldData.stops, beacons.pickupSlots);
      syncPickupSlots(worldData.stops, beacons.pickupSlots);
      sfx.playPickup();
      showToast(`CLIENT À BORD -> ÉTAGE ${dest.tier}!`);
      break;
    }
    return;
  }

  for (const slot of beacons.pickupSlots) slot.group.visible = false;
  const dest = state.carriedDropoffStop;
  beacons.dropoffBeacon.visible = true;
  beacons.dropoffBeacon.position.set(dest.x, dest.y + 17, dest.z);
  beacons.dropoffBeacon.rotation.y += dt * 1.8;

  rig.skyArrowGroup.visible = true;
  const dx = dest.x - car.x;
  const dz = dest.z - car.z;
  rig.skyArrowGroup.rotation.y = Math.atan2(dx, dz) - car.yaw;

  if (Math.hypot(dx, dz) < 10.5 && Math.abs(car.y - dest.y) < 5.5) {
    const reward = (450 + dest.tier * 250) * state.combo;
    state.score += reward;
    state.courses += 1;
    state.combo = Math.min(5, state.combo + 1);
    state.comboTimer = 28;
    if (state.gameMode === 'career') state.timeLeft = Math.min(240, state.timeLeft + 18);
    state.carriedDropoffStop = null;
    sfx.playDropoff();
    showToast(`COURSE TERMINÉE! +${reward} (COMBO x${state.combo})`);
  }
}

export function updateWorldAndMissions(dt, timeSec, car, worldData, beacons, rig, state, sfx, showToast) {
  updateBoostRings(dt, car, worldData.boostRings, state, sfx, showToast);
  updatePropulsionHazards(dt, timeSec, car, worldData, sfx, showToast);
  updateTrafficCars(dt, car, worldData.trafficCars, sfx);
  updateTaxiMissions(dt, car, worldData, beacons, rig, state, sfx, showToast);
}
