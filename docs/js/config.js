export const FLOOR1_Y = 18;
export const FLOOR2_Y = 36;
export const ROAD_W = 18;
export const X_ROADS = [-560, -390, -220, -60, 100, 270, 440, 600];
export const Z_ROADS = [-540, -370, -200, -40, 120, 290, 460, 620];
export const CAMERA_MODES = ['DYNAMIQUE', 'PROCHE', 'CAPOT', 'AÉRIENNE'];

export const STORAGE_PR = 'neocity2099_pr_v1';
export const STORAGE_SETTINGS = 'neocity2099_settings_v1';

export const DEFAULT_PR = Object.freeze({
  bestScore: 0,
  bestCourses: 0,
  bestCombo: 1,
  maxSpeed: 0,
  totalKm: 0
});

export const DEFAULT_SETTINGS = Object.freeze({
  volume: 0.75,
  sensitivity: 1.0,
  quality: 'high',
  paint: '#f3f5f8'
});

export function clamp(val, min, max) {
  return Math.max(min, Math.min(max, val));
}

export function loadJSON(key, fallback) {
  try {
    if (typeof localStorage === 'undefined') return { ...fallback };
    const raw = localStorage.getItem(key);
    return raw ? { ...fallback, ...JSON.parse(raw) } : { ...fallback };
  } catch {
    return { ...fallback };
  }
}

export function saveJSON(key, data) {
  try {
    if (typeof localStorage !== 'undefined') {
      localStorage.setItem(key, JSON.stringify(data));
    }
  } catch {
    // Ignore private mode storage errors
  }
}

/**
 * Computes the drivable surface Y elevation at world (x, z) for the car at height curY.
 * Handles Ocean Pier, inclined 3-tier access & stunt ramps, and Étage 1/2 decks.
 */
export function computeFloorHeight(x, z, curY, elevatedDecks, ramps) {
  let bestY = 0;

  if (x > 89 && x < 111 && z > -760 && z < -580 && curY >= -1) {
    bestY = 1.1;
  }

  for (const r of ramps) {
    if (x < r.minX || x > r.maxX || z < r.minZ || z > r.maxZ) continue;
    const t = clamp((z - r.startZ) / (r.endZ - r.startZ), 0, 1);
    const ry = r.startY + (r.endY - r.startY) * t;
    if (curY >= ry - 2.6) {
      bestY = Math.max(bestY, ry);
    }
  }

  for (const d of elevatedDecks) {
    if (x < d.minX || x > d.maxX || z < d.minZ || z > d.maxZ) continue;
    if (curY >= d.y - 2.2) {
      bestY = Math.max(bestY, d.y);
    }
  }

  return bestY;
}
