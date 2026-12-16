import { clamp, computeFloorHeight } from './config.js';

export function createCarState() {
  return {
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
}

export function resetCarState(car, rig) {
  Object.assign(car, {
    x: -60, y: 0.05, z: -20,
    vx: 0, vy: 0, vz: 0,
    yaw: 0,
    grounded: true,
    thrustEnergy: 100,
    turboEnergy: 100,
    rollTimer: 0,
    distanceMeters: 0
  });
  rig.carRoot.position.set(car.x, car.y, car.z);
  rig.carRoot.rotation.y = 0;
  rig.carVisual.rotation.set(0, 0, 0);
}

export function triggerBarrelRoll(car, state, sfx, showToast) {
  if (car.rollCooldown > 0) return;
  car.rollDir = state.pendingRollDir || 1;
  car.rollTimer = 0.42;
  car.rollCooldown = 0.85;
  car.vx += Math.cos(car.yaw) * -car.rollDir * 22;
  car.vz += -Math.sin(car.yaw) * -car.rollDir * 22;
  car.vy = Math.max(car.vy, 7.5);
  sfx.playRoll();
  if (state.gameState === 'playing') {
    const pts = 150 * state.combo;
    state.score += pts;
    showToast(`BARREL ROLL! +${pts}`);
  }
}

export function createInputController(canvas, callbacks, getSettings) {
  const keys = new Set();
  const camState = { isDragging: false, lastMouseX: 0, lastMouseY: 0 };
  const gpPrev = { y: false, lb: false, rb: false, start: false };

  window.addEventListener('keydown', (e) => {
    callbacks.onUnlockAudio();
    keys.add(e.code);
    if (callbacks.getGameState() === 'playing') {
      if (e.code === 'KeyV') callbacks.onCycleCamera();
      else if (e.code === 'KeyQ') callbacks.onRoll(-1);
      else if (e.code === 'KeyE') callbacks.onRoll(1);
      else if (e.code === 'Escape') callbacks.onPause();
    } else if (callbacks.getGameState() === 'paused' && e.code === 'Escape') {
      callbacks.onResume();
    }
  });
  window.addEventListener('keyup', (e) => keys.delete(e.code));

  canvas.addEventListener('mousedown', (e) => {
    callbacks.onUnlockAudio();
    camState.isDragging = true;
    camState.lastMouseX = e.clientX;
    camState.lastMouseY = e.clientY;
  });
  window.addEventListener('mouseup', () => { camState.isDragging = false; });
  window.addEventListener('mousemove', (e) => {
    if (!camState.isDragging && document.pointerLockElement !== canvas) return;
    const locked = document.pointerLockElement === canvas;
    const dx = locked ? e.movementX : (e.clientX - camState.lastMouseX);
    const dy = locked ? e.movementY : (e.clientY - camState.lastMouseY);
    camState.lastMouseX = e.clientX;
    camState.lastMouseY = e.clientY;
    callbacks.onMouseOrbit(dx * getSettings().sensitivity, dy * getSettings().sensitivity);
  });
  canvas.addEventListener('wheel', (e) => callbacks.onZoom(e.deltaY * 0.01), { passive: true });

  return {
    isDragging: () => camState.isDragging,
    read(dt) {
      let throttle = (keys.has('KeyW') || keys.has('KeyZ') || keys.has('ArrowUp') ? 1 : 0)
        - (keys.has('KeyS') || keys.has('ArrowDown') ? 1 : 0);
      let steer = (keys.has('KeyA') || keys.has('ArrowLeft') ? 1 : 0)
        - (keys.has('KeyD') || keys.has('ArrowRight') ? 1 : 0);
      let thrust = keys.has('Space');
      let turbo = keys.has('ShiftLeft') || keys.has('ShiftRight');

      const gps = navigator.getGamepads ? navigator.getGamepads() : [];
      const gp = gps && gps[0];
      if (!gp) return { throttle: clamp(throttle, -1, 1), steer: clamp(steer, -1, 1), thrust, turbo };

      steer -= Math.abs(gp.axes[0]) > 0.15 ? gp.axes[0] : 0;
      const rt = gp.buttons[7]?.value || 0;
      const lt = gp.buttons[6]?.value || 0;
      if (rt > 0.1 || lt > 0.1) throttle += rt - lt;
      if (gp.buttons[0]?.pressed) thrust = true;
      if (gp.buttons[2]?.pressed) turbo = true;

      handleGamepadEdges(gp, gpPrev, callbacks, getSettings, dt);
      return { throttle: clamp(throttle, -1, 1), steer: clamp(steer, -1, 1), thrust, turbo };
    }
  };
}

function handleGamepadEdges(gp, prev, callbacks, getSettings, dt) {
  const playing = callbacks.getGameState() === 'playing';
  const btnY = !!gp.buttons[3]?.pressed;
  if (btnY && !prev.y && playing) callbacks.onCycleCamera();
  prev.y = btnY;

  const lb = !!gp.buttons[4]?.pressed;
  const rb = !!gp.buttons[5]?.pressed;
  if (lb && !prev.lb && playing) callbacks.onRoll(-1);
  if (rb && !prev.rb && playing) callbacks.onRoll(1);
  prev.lb = lb;
  prev.rb = rb;

  const startBtn = !!gp.buttons[9]?.pressed;
  if (startBtn && !prev.start) {
    if (playing) callbacks.onPause();
    else if (callbacks.getGameState() === 'paused') callbacks.onResume();
  }
  prev.start = startBtn;

  const rx = Math.abs(gp.axes[2] || 0) > 0.16 ? gp.axes[2] : 0;
  const ry = Math.abs(gp.axes[3] || 0) > 0.16 ? gp.axes[3] : 0;
  if (rx !== 0 || ry !== 0) {
    callbacks.onStickOrbit(rx * getSettings().sensitivity * dt, ry * getSettings().sensitivity * dt);
  }
}

function resolveBuildingCollisions(colX, colZ, nextY, car, buildingBoxes) {
  for (const b of buildingBoxes) {
    if (nextY >= b.topY - 0.5) continue;
    if (colX <= b.minX - 1.5 || colX >= b.maxX + 1.5 || colZ <= b.minZ - 1.5 || colZ >= b.maxZ + 1.5) continue;
    const dLeft = Math.abs(colX - (b.minX - 1.5));
    const dRight = Math.abs((b.maxX + 1.5) - colX);
    const dBack = Math.abs(colZ - (b.minZ - 1.5));
    const dFront = Math.abs((b.maxZ + 1.5) - colZ);
    const m = Math.min(dLeft, dRight, dBack, dFront);
    if (m === dLeft) { colX = b.minX - 1.55; car.vx *= -0.35; }
    else if (m === dRight) { colX = b.maxX + 1.55; car.vx *= -0.35; }
    else if (m === dBack) { colZ = b.minZ - 1.55; car.vz *= -0.35; }
    else { colZ = b.maxZ + 1.55; car.vz *= -0.35; }
  }
  return { x: colX, z: colZ };
}

function syncCarVisuals(dt, car, inp, fwdSpeed, isThrusting, usingTurbo, rig) {
  if (car.rollCooldown > 0) car.rollCooldown -= dt;
  let rollAngle = 0;
  if (car.rollTimer > 0) {
    car.rollTimer -= dt;
    rollAngle = (1 - Math.max(0, car.rollTimer) / 0.42) * Math.PI * 2 * car.rollDir;
  }

  rig.carRoot.position.set(car.x, car.y, car.z);
  rig.carRoot.rotation.y = car.yaw;
  rig.carVisual.rotation.set(clamp(-car.vy * 0.015, -0.22, 0.22), 0, rollAngle + inp.steer * 0.08);

  car.wheelSpin += fwdSpeed * dt * 2.2;
  rig.wheels.forEach((w, idx) => {
    w.rotation.x = car.wheelSpin;
    if (idx < 2) w.rotation.y = inp.steer * 0.35;
  });

  const pulse = 0.85 + Math.sin(performance.now() * 0.04) * 0.25;
  rig.hoverJets.forEach((j) => {
    j.visible = isThrusting;
    if (isThrusting) j.scale.set(1, pulse, 1);
  });
  rig.boostGlows.forEach((g) => g.scale.setScalar(usingTurbo ? 1.55 : (inp.throttle > 0.1 ? 1.05 : 0.4)));
}

export function updateCarPhysics(dt, car, inp, worldData, rig, prData, sfx) {
  const fwdX = Math.sin(car.yaw), fwdZ = Math.cos(car.yaw);
  const rightX = Math.cos(car.yaw), rightZ = -Math.sin(car.yaw);

  let fwdSpeed = car.vx * fwdX + car.vz * fwdZ;
  let latSpeed = car.vx * rightX + car.vz * rightZ;
  const speedFactor = Math.min(1, Math.hypot(car.vx, car.vz) / 8 + 0.35);
  car.yaw += inp.steer * 2.15 * speedFactor * (fwdSpeed >= -1 ? 1 : -1) * dt;

  const usingTurbo = inp.turbo && car.turboEnergy > 2 && inp.throttle > 0;
  const maxSpd = usingTurbo ? 98 : 66;
  const accel = usingTurbo ? 82 : 46;
  car.turboEnergy = usingTurbo ? Math.max(0, car.turboEnergy - 32 * dt) : Math.min(100, car.turboEnergy + 18 * dt);

  if (inp.throttle > 0) fwdSpeed += inp.throttle * accel * dt;
  else if (inp.throttle < 0) fwdSpeed += inp.throttle * (fwdSpeed > 2 ? 75 : 34) * dt;
  else fwdSpeed *= Math.pow(0.28, dt);

  fwdSpeed = clamp(fwdSpeed, -28, maxSpd);
  latSpeed *= Math.pow(car.grounded ? 0.008 : 0.45, dt);
  car.vx = fwdX * fwdSpeed + rightX * latSpeed;
  car.vz = fwdZ * fwdSpeed + rightZ * latSpeed;

  const isThrusting = inp.thrust && car.thrustEnergy > 1;
  if (isThrusting) {
    car.vy = Math.min(car.vy + 64 * dt, 25);
    car.thrustEnergy = Math.max(0, car.thrustEnergy - 34 * dt);
  } else if (car.grounded) {
    car.thrustEnergy = Math.min(100, car.thrustEnergy + 44 * dt);
  }
  car.vy -= 34 * dt;

  const hitPos = resolveBuildingCollisions(
    clamp(car.x + car.vx * dt, -680, 700),
    clamp(car.z + car.vz * dt, -760, 720),
    car.y + car.vy * dt,
    car,
    worldData.buildingBoxes
  );
  car.x = hitPos.x;
  car.z = hitPos.z;
  car.y += car.vy * dt;

  const floorY = computeFloorHeight(car.x, car.z, car.y, worldData.elevatedDecks, worldData.ramps);
  if (car.y <= floorY + 0.04 && car.vy <= 8) {
    if (!car.grounded && car.vy < -16) sfx.playHit();
    car.y = floorY;
    car.vy = 0;
    car.grounded = true;
  } else {
    car.grounded = false;
  }

  const horizSpeed = Math.hypot(car.vx, car.vz);
  car.distanceMeters += horizSpeed * dt;
  const kmh = Math.round(horizSpeed * 3.6);
  if (kmh > prData.maxSpeed) prData.maxSpeed = kmh;

  syncCarVisuals(dt, car, inp, fwdSpeed, isThrusting, usingTurbo, rig);
  sfx.updateContinuous(Math.min(1, horizSpeed / 95), isThrusting, true);
  return kmh;
}
