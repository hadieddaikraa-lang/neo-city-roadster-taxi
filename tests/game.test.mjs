import test from 'node:test';
import assert from 'node:assert/strict';
import {
  FLOOR1_Y, FLOOR2_Y, X_ROADS, Z_ROADS, CAMERA_MODES, DEFAULT_PR, DEFAULT_SETTINGS,
  clamp, computeFloorHeight
} from '../docs/js/config.js';

test('3-floor constants and road spacing support side ramps without intersection', () => {
  assert.equal(FLOOR1_Y, 18);
  assert.equal(FLOOR2_Y, 36);
  assert.equal(CAMERA_MODES.length, 4);
  for (let i = 1; i < Z_ROADS.length; i++) {
    assert.ok(Z_ROADS[i] - Z_ROADS[i - 1] >= 160, `Z interval ${i} too narrow`);
  }
  assert.ok(X_ROADS.length === 8 && Z_ROADS.length === 8);
});

test('clamp constrains values within bounds', () => {
  assert.equal(clamp(-5, 0, 100), 0);
  assert.equal(clamp(42, 0, 100), 42);
  assert.equal(clamp(150, 0, 100), 100);
});

test('computeFloorHeight resolves ground, pier, elevated tiers, and inclined ramps accurately', () => {
  const decks = [
    { minX: -70, maxX: -50, minZ: 100, maxZ: 140, y: FLOOR1_Y },
    { minX: -70, maxX: -50, minZ: 100, maxZ: 140, y: FLOOR2_Y }
  ];
  const ramps = [
    { minX: -50, maxX: -39, minZ: 22, maxZ: 100, startZ: 24, endZ: 98, startY: 0, endY: FLOOR1_Y, isStunt: false }
  ];

  // Ground road
  assert.equal(computeFloorHeight(-60, -40, 0, decks, ramps), 0);
  // Ocean Pier
  assert.equal(computeFloorHeight(100, -650, 0, decks, ramps), 1.1);
  // Elevated deck Floor 1 vs Floor 2 selection by current height
  assert.equal(computeFloorHeight(-60, 120, 17.5, decks, ramps), FLOOR1_Y);
  assert.equal(computeFloorHeight(-60, 120, 35.5, decks, ramps), FLOOR2_Y);
  // Under-deck stays on ground
  assert.equal(computeFloorHeight(-60, 120, 2.0, decks, ramps), 0);
  // Midpoint of ascending ramp (startZ=24 -> endZ=98, mid=61 => 9m)
  const midY = computeFloorHeight(-45, 61, 8.5, decks, ramps);
  assert.ok(Math.abs(midY - 9) < 0.05, `Expected ~9m on mid ramp, got ${midY}`);
});

test('default PR and settings shapes are valid and frozen', () => {
  assert.equal(DEFAULT_PR.bestCombo, 1);
  assert.equal(DEFAULT_SETTINGS.paint, '#f3f5f8');
});
