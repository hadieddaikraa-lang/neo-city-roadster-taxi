import sys, os, math
sys.path.insert(0, os.path.dirname(__file__))
import bpy, bmesh
from mathutils import Vector, Matrix
from common_mats import reset_scene, init_materials, create_mesh_obj, add_box, add_cyl, export_fbx, render_preview

reset_scene()
mats = init_materials()

all_mats = [
    mats["TaxiYellow"],       # 0
    mats["TaxiBlack"],        # 1
    mats["TaxiWhite"],        # 2
    mats["GlassDark"],        # 3
    mats["NeonCyan"],         # 4
    mats["NeonYellow"],       # 5
    mats["NeonMagenta"],      # 6
    mats["NeonOrange"],       # 7
    mats["NeonRed"],          # 8
    mats["CityWhite"],        # 9
    mats["CitySlate"],        # 10
    mats["CityAccentTeal"],   # 11
    mats["CityAccentCoral"],  # 12
    mats["WindowGlow"],       # 13
    mats["RoadDark"],         # 14
]

def build_and_export(name, filename, builder_fn):
    bm = bmesh.new()
    builder_fn(bm)
    obj = create_mesh_obj(name, bm, all_mats)
    export_fbx(filename, [obj])
    return obj

# 1. PassengerLowPoly.fbx (~1.75m tall, base at Z=0)
def make_passenger(bm):
    # Boots & legs
    add_box(bm, (-0.13, 0.0, 0.38), (0.16, 0.18, 0.76), mat_idx=10)
    add_box(bm, ( 0.13, 0.0, 0.38), (0.16, 0.18, 0.76), mat_idx=10)
    # Bright stylized futuristic jacket torso
    add_box(bm, (0.0, 0.0, 1.02), (0.46, 0.28, 0.56), mat_idx=12, taper_top=(1.12, 1.05))
    # Neon cyan backpack
    add_box(bm, (0.0, -0.20, 1.04), (0.34, 0.14, 0.40), mat_idx=4)
    # Left arm down
    add_box(bm, (-0.31, 0.0, 0.98), (0.13, 0.14, 0.46), mat_idx=12, rot_euler=(0, 0.12, 0))
    # Right arm raised waving!
    add_box(bm, ( 0.34, 0.04, 1.38), (0.13, 0.14, 0.54), mat_idx=0, rot_euler=(0.15, -0.45, 0))
    # Stylized head + glowing cyber visor
    add_box(bm, (0.0, 0.0, 1.50), (0.30, 0.30, 0.32), mat_idx=2, taper_top=(0.94, 0.94))
    add_box(bm, (0.0, 0.15, 1.53), (0.26, 0.06, 0.10), mat_idx=4)

# 2. LandingPad.fbx (~10m diameter, 0.5m thick)
def make_landing_pad(bm):
    add_cyl(bm, (0, 0, 0.20), 5.0, 4.6, 0.40, segs=8, mat_idx=10)
    add_cyl(bm, (0, 0, 0.42), 4.1, 4.1, 0.06, segs=8, mat_idx=14)
    # Glowing cyan inner edge bars
    for i in range(8):
        ang = i * (math.pi / 4.0) + math.pi / 8.0
        r = 4.35
        add_box(bm, (math.cos(ang)*r, math.sin(ang)*r, 0.45), (3.1, 0.22, 0.06), mat_idx=4, rot_euler=(0, 0, ang + math.pi/2))
    # Taxi 'T' / 'H' pad inlay
    add_box(bm, (0, 0.0, 0.46), (2.4, 0.55, 0.04), mat_idx=5)
    add_box(bm, (0, -0.9, 0.46), (0.6, 1.8, 0.04), mat_idx=5)
    # 4 corner beacon posts
    for sx in (-1, 1):
        for sy in (-1, 1):
            add_box(bm, (sx * 3.5, sy * 3.5, 0.75), (0.26, 0.26, 0.70), mat_idx=10)
            add_box(bm, (sx * 3.5, sy * 3.5, 1.18), (0.22, 0.22, 0.20), mat_idx=4)

# 3. TrafficCar.fbx (~4.2m long)
def make_traffic_car(bm):
    add_box(bm, (0, 0.0, 0.55), (1.76, 4.10, 0.56), mat_idx=11, taper_top=(0.86, 0.90))
    add_box(bm, (0, -0.20, 0.96), (1.36, 2.00, 0.42), mat_idx=3, taper_top=(0.76, 0.76))
    add_box(bm, (0, 2.04, 0.56), (1.42, 0.08, 0.12), mat_idx=4)
    add_box(bm, (0, -2.04, 0.58), (1.42, 0.08, 0.12), mat_idx=8)
    for sx in (-0.84, 0.84):
        for sy in (-1.25, 1.25):
            add_cyl(bm, (sx, sy, 0.24), 0.30, 0.34, 0.14, segs=8, mat_idx=4)

# 4. PatrolDrone.fbx (~2.4m wide)
def make_patrol_drone(bm):
    add_cyl(bm, (0, 0, 0.65), 0.55, 0.42, 0.45, segs=8, mat_idx=10)
    add_box(bm, (0, 0.48, 0.65), (0.36, 0.18, 0.18), mat_idx=8)  # Red scanner eye
    for sx in (-1, 1):
        for sy in (-1, 1):
            add_box(bm, (sx*0.60, sy*0.60, 0.68), (0.85, 0.14, 0.10), mat_idx=10, rot_euler=(0, 0, math.atan2(sy, sx)))
            add_cyl(bm, (sx*0.98, sy*0.98, 0.72), 0.44, 0.44, 0.08, segs=10, mat_idx=1)
            add_cyl(bm, (sx*0.98, sy*0.98, 0.66), 0.34, 0.34, 0.05, segs=10, mat_idx=4)

# 5. BoostRing.fbx (~12m outer diameter, ~9m clear opening, centered at Z=6m so base is Z=0)
def make_boost_ring(bm):
    cz = 6.0
    segs = 8
    r_mid = 5.3
    seg_len = 4.4
    for i in range(segs):
        ang = i * (2 * math.pi / segs)
        x = math.cos(ang) * r_mid
        z = cz + math.sin(ang) * r_mid
        # Outer frame
        add_box(bm, (x, 0.0, z), (0.95, 1.35, seg_len), mat_idx=10, rot_euler=(0, -ang, 0))
        # Glowing inner plasma chevron strip
        ix = math.cos(ang) * (r_mid - 0.55)
        iz = cz + math.sin(ang) * (r_mid - 0.55)
        m_idx = 4 if (i % 2 == 0) else 7
        add_box(bm, (ix, 0.0, iz), (0.28, 0.90, seg_len * 0.85), mat_idx=m_idx, rot_euler=(0, -ang, 0))

# 6. SkyBridgeArch.fbx (30m span along Y, 16m wide, deck top at Z=0.8m)
def make_sky_bridge(bm):
    add_box(bm, (0, 0, 0.35), (16.0, 30.0, 0.80), mat_idx=10)
    add_box(bm, (0, 0, 0.77), (14.4, 30.0, 0.08), mat_idx=14)
    # Glowing side rails & neon edge lines
    for sx in (-7.6, 7.6):
        add_box(bm, (sx, 0, 1.30), (0.50, 30.0, 0.90), mat_idx=10)
        add_box(bm, (sx * 0.98, 0, 1.78), (0.22, 30.0, 0.16), mat_idx=4)
    # Underside support ribs
    for y in (-10.0, 0.0, 10.0):
        add_box(bm, (0, y, -0.45), (14.8, 1.6, 0.9), mat_idx=10, taper_top=(1.08, 1.0))

# 7. HoloGateObstacle.fbx (22m wide, 14m tall)
def make_holo_gate(bm):
    for sx in (-10.0, 10.0):
        add_box(bm, (sx, 0, 7.0), (1.8, 2.2, 14.0), mat_idx=10, taper_top=(0.82, 0.85))
        add_box(bm, (sx * 0.91, 0, 7.0), (0.25, 0.8, 12.6), mat_idx=6)
    add_box(bm, (0, 0, 13.6), (22.0, 2.4, 1.8), mat_idx=10)
    add_box(bm, (0, 0, 12.6), (18.6, 0.6, 0.4), mat_idx=4)
    add_box(bm, (0, 0, 14.7), (16.0, 0.4, 0.6), mat_idx=5)

# 8. Building_NeoTower.fbx (~24x24x80m)
def make_neo_tower(bm):
    add_box(bm, (0, 0, 7.0),  (24, 24, 14), mat_idx=10)
    add_box(bm, (0, 0, 29.0), (20, 20, 30), mat_idx=9, taper_top=(0.88, 0.88))
    add_box(bm, (0, 0, 56.0), (15, 15, 24), mat_idx=11, taper_top=(0.82, 0.82))
    # Window glow bands
    for z in (20, 28, 36, 48, 56, 64):
        w = 19.6 if z < 44 else 14.6
        add_box(bm, (0, 0, z), (w, w, 2.2), mat_idx=13)
    # 4 vertical neon cyan corner ribs
    for sx in (-1, 1):
        for sy in (-1, 1):
            add_box(bm, (sx*9.2, sy*9.2, 29), (0.7, 0.7, 30), mat_idx=4)
    # Spire
    add_cyl(bm, (0, 0, 74.0), 1.4, 0.25, 12.0, segs=6, mat_idx=4)

# 9. Building_TerraceBlock.fbx (~28x22x36m Kouba terraced complex)
def make_terrace_block(bm):
    add_box(bm, (0, 0, 6.0),  (28, 22, 12), mat_idx=9)
    add_box(bm, (-2, 0, 17.0), (22, 19, 10), mat_idx=12, taper_top=(0.95, 0.95))
    add_box(bm, ( 2, 0, 26.5), (16, 16, 9), mat_idx=9)
    # Teal solar canopy & neon trim
    add_box(bm, ( 2, 0, 32.0), (18, 17, 0.7), mat_idx=11, rot_euler=(0.08, 0, 0))
    add_box(bm, (0, 0, 12.1), (28.4, 22.4, 0.4), mat_idx=4)
    add_box(bm, (-2, 0, 22.1), (22.4, 19.4, 0.4), mat_idx=5)
    # Glowing windows
    for z in (6.5, 17.0, 26.5):
        add_box(bm, (0 if z < 10 else (-2 if z < 20 else 2), 0, z),
                (28.3 if z < 10 else (22.3 if z < 20 else 16.3),
                 22.3 if z < 10 else (19.3 if z < 20 else 16.3), 2.2), mat_idx=13)

# 10. Building_CyberDome.fbx (~36x36x32m civic landmark)
def make_cyber_dome(bm):
    add_cyl(bm, (0, 0, 4.0),  18.0, 17.5, 8.0, segs=12, mat_idx=10)
    add_cyl(bm, (0, 0, 12.0), 15.5, 14.5, 8.0, segs=12, mat_idx=9)
    add_cyl(bm, (0, 0, 16.2), 15.8, 15.8, 0.7, segs=12, mat_idx=4)
    # Stepped low-poly futuristic dome
    add_cyl(bm, (0, 0, 20.0), 13.5, 9.5, 6.0, segs=12, mat_idx=11)
    add_cyl(bm, (0, 0, 25.5), 9.5,  3.5, 5.0, segs=12, mat_idx=13)
    add_cyl(bm, (0, 0, 30.0), 2.0,  0.4, 4.0, segs=8,  mat_idx=4)

# 11. Building_TwinSpire.fbx (~34x18x95m with open fly-through archway under Z=45m!)
def make_twin_spire(bm):
    # Left & right towers separated by 12m open fly-through gap
    for sx in (-10.5, 10.5):
        add_box(bm, (sx, 0, 44.0), (12, 16, 88), mat_idx=10, taper_top=(0.80, 0.85))
        add_box(bm, (sx, 0, 26.0), (12.3, 16.3, 2.2), mat_idx=13)
        add_box(bm, (sx, 0, 62.0), (11.2, 15.2, 2.2), mat_idx=13)
        add_box(bm, (sx, 0, 88.4), (9.8, 13.8, 0.6), mat_idx=4)
        add_cyl(bm, (sx, 0, 92.0), 0.7, 0.2, 7.0, segs=6, mat_idx=4)
    # Mid-air connecting skybridge at Z=48m (leaves huge Z=0..44m fly-through tunnel!)
    add_box(bm, (0, 0, 48.0), (14, 11, 5.5), mat_idx=9)
    add_box(bm, (0, 0, 48.0), (14.2, 11.4, 1.5), mat_idx=4)

# 12. Building_HoloBillboardTower.fbx (~20x20x52m)
def make_holo_tower(bm):
    add_box(bm, (0, 0, 22.0), (20, 20, 44), mat_idx=10)
    for z in (10, 20, 30, 38):
        add_box(bm, (0, 0, z), (20.4, 20.4, 2.4), mat_idx=13)
    # 2 Giant angled neon rooftop holographic billboards
    add_box(bm, (0,  9.2, 48.5), (16.0, 0.7, 7.5), mat_idx=6, rot_euler=(-0.12, 0, 0))
    add_box(bm, (0, -9.2, 48.5), (16.0, 0.7, 7.5), mat_idx=4, rot_euler=( 0.12, 0, 0))
    add_box(bm, (0, 0, 44.4), (20.6, 20.6, 0.6), mat_idx=5)

# 13. Building_MegaArcology.fbx (~44x44x110m landmark megastructure)
def make_mega_arcology(bm):
    add_box(bm, (0, 0, 14.0), (44, 44, 28), mat_idx=10, taper_top=(0.86, 0.86))
    add_box(bm, (0, 0, 44.0), (35, 35, 32), mat_idx=9,  taper_top=(0.82, 0.82))
    add_box(bm, (0, 0, 77.0), (26, 26, 34), mat_idx=11, taper_top=(0.84, 0.84))
    add_box(bm, (0, 0, 102.0), (21, 21, 16), mat_idx=10)
    # Glowing cyan/coral horizontal rings
    for z, w, m_idx in ((28, 38.2, 4), (60, 29.0, 6), (94, 22.2, 5), (110.2, 21.4, 4)):
        add_box(bm, (0, 0, z), (w, w, 0.9), mat_idx=m_idx)
    # Window bands
    for z, w in ((14, 42), (44, 33), (77, 24)):
        add_box(bm, (0, 0, z), (w, w, 3.0), mat_idx=13)

exports = [
    ("PassengerLowPoly",           "PassengerLowPoly.fbx",           make_passenger),
    ("LandingPad",                 "LandingPad.fbx",                 make_landing_pad),
    ("TrafficCar",                 "TrafficCar.fbx",                 make_traffic_car),
    ("PatrolDrone",                "PatrolDrone.fbx",                make_patrol_drone),
    ("BoostRing",                  "BoostRing.fbx",                  make_boost_ring),
    ("SkyBridgeArch",              "SkyBridgeArch.fbx",              make_sky_bridge),
    ("HoloGateObstacle",           "HoloGateObstacle.fbx",           make_holo_gate),
    ("Building_NeoTower",          "Building_NeoTower.fbx",          make_neo_tower),
    ("Building_TerraceBlock",      "Building_TerraceBlock.fbx",      make_terrace_block),
    ("Building_CyberDome",         "Building_CyberDome.fbx",         make_cyber_dome),
    ("Building_TwinSpire",         "Building_TwinSpire.fbx",         make_twin_spire),
    ("Building_HoloBillboardTower","Building_HoloBillboardTower.fbx",make_holo_tower),
    ("Building_MegaArcology",      "Building_MegaArcology.fbx",      make_mega_arcology),
]

created = []
for idx, (obj_name, fname, fn) in enumerate(exports):
    obj = build_and_export(obj_name, fname, fn)
    # Arrange neatly for showcase preview
    col = idx % 5
    row = idx // 5
    obj.location = Vector(((col - 2) * 52.0, row * 56.0, 0.0))
    created.append(obj)

render_preview("props_and_buildings_showcase.png", created, cam_pos=(0.0, -145.0, 125.0), look_at=(0.0, 45.0, 28.0))
