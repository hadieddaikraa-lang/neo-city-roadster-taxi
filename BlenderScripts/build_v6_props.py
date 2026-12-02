import sys, os, math
sys.path.insert(0, os.path.dirname(__file__))
import bpy, bmesh
from mathutils import Vector
from common_mats import reset_scene, init_materials, create_mesh_obj, add_box, add_cyl, export_fbx, render_preview

reset_scene()
mats = init_materials()

prop_mats = [
    mats["CitySlate"],        # 0
    mats["CityWhite"],        # 1
    mats["NeonOrange"],       # 2
    mats["NeonYellow"],       # 3
    mats["NeonCyan"],         # 4
    mats["NeonRed"],          # 5
    mats["NeonMagenta"],      # 6
    mats["CityAccentCoral"],  # 7
    mats["TaxiBlack"],        # 8
    mats["TrunkBrown"],       # 9
]

def build_and_export(name, fname, fn):
    bm = bmesh.new()
    fn(bm)
    obj = create_mesh_obj(name, bm, prop_mats)
    export_fbx(fname, [obj])
    return obj

# 1. JumpWallObstacle.fbx (~14m wide x 3.2m tall x 1.2m deep)
def make_jump_wall(bm):
    # Heavy side pylons
    for sx in (-6.5, 6.5):
        add_box(bm, (sx, 0.0, 1.65), (1.1, 1.3, 3.3), mat_idx=0)
        add_box(bm, (sx, 0.0, 3.45), (0.85, 0.9, 0.35), mat_idx=3)
    # Base curb barrier
    add_box(bm, (0.0, 0.0, 0.45), (12.2, 0.95, 0.90), mat_idx=8)
    # 3 Glowing Orange/Yellow Energy Hurdle Rails across the lane
    for z_h, m_idx in ((1.35, 2), (2.05, 3), (2.75, 2)):
        add_box(bm, (0.0, 0.0, z_h), (12.0, 0.42, 0.38), mat_idx=m_idx)
    # Upward jump chevrons in center
    for sx in (-1.0, 1.0):
        add_box(bm, (sx * 0.48, 0.35, 2.05), (1.1, 0.2, 0.24), mat_idx=4, rot_euler=(0, sx * -0.55, 0))
        add_box(bm, (sx * 0.48, -0.35, 2.05), (1.1, 0.2, 0.24), mat_idx=4, rot_euler=(0, sx * -0.55, 0))

# 2. OverheadBeamObstacle.fbx (~16m wide x 9.5m tall gantry frame for animated vertical beam)
def make_overhead_beam_gantry(bm):
    for sx in (-7.6, 7.6):
        add_box(bm, (sx, 0.0, 4.75), (1.2, 1.4, 9.5), mat_idx=0)
        add_box(bm, (sx, 0.0, 4.75), (0.3, 1.5, 8.6), mat_idx=6)
        add_box(bm, (sx, 0.0, 9.75), (0.9, 0.9, 0.45), mat_idx=5)
    # Top gantry bridge beam
    add_box(bm, (0.0, 0.0, 9.2), (16.4, 1.3, 0.9), mat_idx=0)
    add_box(bm, (0.0, 0.0, 8.7), (14.4, 0.5, 0.28), mat_idx=4)

# 3. BeachCabana.fbx (~4.5m wide x 3.2m tall colorful umbrella + 2 lounge chairs)
def make_beach_cabana(bm):
    # Central wooden pole
    add_cyl(bm, (0.0, 0.0, 1.45), 0.09, 0.08, 2.9, segs=8, mat_idx=9)
    # 8 alternating coral & white umbrella panels
    for i in range(8):
        ang = i * (math.pi / 4.0)
        m_idx = 7 if (i % 2 == 0) else 1
        cx = math.cos(ang) * 1.15
        cy = math.sin(ang) * 1.15
        add_box(bm, (cx, cy, 2.72), (1.35, 2.2, 0.10), mat_idx=m_idx, rot_euler=(0.24, 0, ang - math.pi / 2), taper_top=(0.45, 0.85))
    # 2 stylized beach lounge chairs
    for sx in (-1.15, 1.15):
        add_box(bm, (sx, 0.1, 0.28), (0.85, 1.85, 0.16), mat_idx=1)
        add_box(bm, (sx, -0.62, 0.56), (0.85, 0.72, 0.14), mat_idx=4, rot_euler=(0.55, 0, 0))

objs = [
    build_and_export("JumpWallObstacle",     "JumpWallObstacle.fbx",     make_jump_wall),
    build_and_export("OverheadBeamObstacle", "OverheadBeamObstacle.fbx", make_overhead_beam_gantry),
    build_and_export("BeachCabana",          "BeachCabana.fbx",          make_beach_cabana),
]
objs[0].location = Vector((-16, 0, 0))
objs[1].location = Vector((  4, 0, 0))
objs[2].location = Vector(( 20, 0, 0))

render_preview("v6_props.png", objs, cam_pos=(4.0, -34.0, 12.0), look_at=(2.0, 0.0, 3.5))
