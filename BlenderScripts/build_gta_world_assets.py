import sys, os, math
sys.path.insert(0, os.path.dirname(__file__))
import bpy, bmesh
from mathutils import Vector
from common_mats import reset_scene, init_materials, create_mesh_obj, add_box, add_cyl, export_fbx, render_preview

reset_scene()
mats = init_materials()

world_mats = [
    mats["CitySlate"],       # 0
    mats["CityWhite"],       # 1
    mats["RoadDark"],        # 2
    mats["NeonCyan"],        # 3
    mats["NeonYellow"],      # 4
    mats["NeonOrange"],      # 5
    mats["NeonMagenta"],     # 6
    mats["RoadStripeWhite"], # 7
    mats["FoliageGreen"],    # 8
    mats["TrunkBrown"],      # 9
    mats["ChromeSilver"],    # 10
    mats["TaxiBlack"],       # 11
]

def build_and_export(name, fname, fn):
    bm = bmesh.new()
    fn(bm)
    obj = create_mesh_obj(name, bm, world_mats)
    export_fbx(fname, [obj])
    return obj

# 1. PalmTreeLowPoly.fbx (~9.5m tall, base at Z=0)
def make_palm_tree(bm):
    # Slightly curved segmented brown trunk
    segs = 6
    for i in range(segs):
        z0 = i * 1.45
        x0 = math.sin(i * 0.25) * 0.45
        r_bot = 0.36 - i * 0.03
        r_top = 0.33 - i * 0.03
        add_cyl(bm, (x0, 0.0, z0 + 0.75), r_bot, r_top, 1.52, segs=7, mat_idx=9, rot_euler=(0, -0.07, 0))
    top_x = math.sin(segs * 0.25) * 0.45
    top_z = segs * 1.45
    # 6 stylized arched low-poly palm fronds
    for k in range(6):
        ang = k * (math.pi / 3.0)
        dx = math.cos(ang)
        dy = math.sin(ang)
        add_box(bm, (top_x + dx * 1.5, dy * 1.5, top_z + 0.25), (0.95, 2.8, 0.14), mat_idx=8,
                rot_euler=(0.18, 0, ang - math.pi / 2), taper_top=(0.6, 0.7))
        add_box(bm, (top_x + dx * 2.9, dy * 2.9, top_z - 0.35), (0.65, 1.8, 0.10), mat_idx=8,
                rot_euler=(0.52, 0, ang - math.pi / 2), taper_top=(0.4, 0.5))

# 2. ParkTreeLowPoly.fbx (~8.5m tall, stylized cartoon tiered canopy)
def make_park_tree(bm):
    add_cyl(bm, (0, 0, 1.5), 0.42, 0.30, 3.0, segs=7, mat_idx=9)
    add_cyl(bm, (0, 0, 3.6), 2.4, 1.8, 2.0, segs=7, mat_idx=8)
    add_cyl(bm, (0, 0, 5.4), 1.9, 1.2, 1.9, segs=7, mat_idx=8)
    add_cyl(bm, (0, 0, 7.0), 1.2, 0.3, 1.6, segs=7, mat_idx=8)

# 3. StuntRamp.fbx (14m wide x 20m long x 5.5m high, launching toward +Y)
def make_stunt_ramp(bm):
    # Wedged launch ramp (from Z=0 at Y=-10 to Z=5.5 at Y=+10)
    pts = [
        (-7.0, -10.0, 0.0), (7.0, -10.0, 0.0),
        ( 7.0,  10.0, 0.0), (-7.0, 10.0, 0.0),
        ( 7.0,  10.0, 5.5), (-7.0, 10.0, 5.5),
    ]
    v = [bm.verts.new(p) for p in pts]
    # Bottom, front vertical, sloped top deck, left/right side walls
    f_bot  = bm.faces.new((v[0], v[3], v[2], v[1])); f_bot.material_index = 0
    f_front= bm.faces.new((v[3], v[5], v[4], v[2])); f_front.material_index = 0
    f_deck = bm.faces.new((v[0], v[1], v[4], v[5])); f_deck.material_index = 2
    f_l    = bm.faces.new((v[0], v[5], v[3]));       f_l.material_index = 0
    f_r    = bm.faces.new((v[1], v[2], v[4]));       f_r.material_index = 0
    # Neon orange side guardrails & glowing launch chevrons along the slope
    slope_ang = math.atan2(5.5, 20.0)
    for sx in (-6.7, 6.7):
        add_box(bm, (sx, 0.0, 2.95), (0.55, 20.4, 0.45), mat_idx=5, rot_euler=(slope_ang, 0, 0))
    for k in range(-2, 3):
        yy = k * 3.6
        zz = ((yy + 10.0) / 20.0) * 5.5 + 0.08
        add_box(bm, (0.0, yy, zz), (5.0, 1.0, 0.12), mat_idx=4, rot_euler=(slope_ang, 0, 0))

# 4. StarshipMonument.fbx (~55m tall SpaceX Starship + Super Heavy on launch pad!)
def make_starship(bm):
    # Launch mount base & glowing flame trench ring
    add_cyl(bm, (0, 0, 1.5), 9.0, 7.8, 3.0, segs=12, mat_idx=0)
    add_cyl(bm, (0, 0, 3.2), 6.2, 6.2, 0.5, segs=12, mat_idx=3)
    # Super Heavy Booster (stainless chrome, height 27m)
    add_cyl(bm, (0, 0, 17.0), 3.6, 3.6, 28.0, segs=14, mat_idx=10)
    # Hot-stage black interstage ring
    add_cyl(bm, (0, 0, 31.6), 3.65, 3.65, 1.4, segs=14, mat_idx=11)
    # Starship upper stage (14m + 8m nosecone)
    add_cyl(bm, (0, 0, 39.2), 3.6, 3.55, 14.0, segs=14, mat_idx=10)
    add_cyl(bm, (0, 0, 50.2), 3.55, 0.25, 8.2, segs=14, mat_idx=10)
    # Iconic black forward & aft aero flaps
    for sx in (-1, 1):
        add_box(bm, (sx * 4.3, 0, 35.0), (2.2, 0.45, 6.2), mat_idx=11, rot_euler=(0, sx * -0.18, 0))
        add_box(bm, (sx * 3.1, 0, 48.0), (1.4, 0.35, 3.4), mat_idx=11, rot_euler=(0, sx * -0.45, 0))
    # Glowing cyan Spaceport beacon tip
    add_cyl(bm, (0, 0, 54.6), 0.35, 0.15, 1.0, segs=8, mat_idx=3)

# 5. CyberArchBridge.fbx (46m long along Y, 18m wide, deck top at Z=1.2m)
def make_arch_bridge(bm):
    add_box(bm, (0, 0, 0.55), (18.0, 46.0, 1.1), mat_idx=0)
    add_box(bm, (0, 0, 1.15), (15.6, 46.0, 0.14), mat_idx=2)
    # Dashed white centerlines
    for y in (-16, -8, 0, 8, 16):
        add_box(bm, (0, y, 1.24), (0.4, 4.2, 0.06), mat_idx=7)
    # Futuristic twin arches on sides
    for sx in (-8.3, 8.3):
        add_box(bm, (sx, -11.5, 4.5), (0.9, 24.0, 0.9), mat_idx=1, rot_euler=(0.30, 0, 0))
        add_box(bm, (sx,  11.5, 4.5), (0.9, 24.0, 0.9), mat_idx=1, rot_euler=(-0.30, 0, 0))
        add_box(bm, (sx,  0.0,  7.9), (0.95, 6.0, 0.95), mat_idx=3)
        for y in (-15, -7.5, 0, 7.5, 15):
            h = 7.8 - abs(y) * 0.28
            add_box(bm, (sx, y, h * 0.5 + 0.8), (0.28, 0.28, h), mat_idx=3)

# 6. BillboardSign.fbx (~16m tall x 14m wide roadside neon gantry billboard)
def make_billboard(bm):
    add_cyl(bm, (0, 0, 5.5), 0.65, 0.55, 11.0, segs=8, mat_idx=0)
    add_box(bm, (0, 0, 12.6), (14.4, 0.9, 5.6), mat_idx=0)
    add_box(bm, (0,  0.52, 12.6), (13.4, 0.15, 4.6), mat_idx=3)
    add_box(bm, (0, -0.52, 12.6), (13.4, 0.15, 4.6), mat_idx=6)
    add_box(bm, (0, 0, 15.6), (14.8, 1.0, 0.45), mat_idx=4)

items = [
    ("PalmTreeLowPoly",  "PalmTreeLowPoly.fbx",  make_palm_tree,  (-35, 0, 0)),
    ("ParkTreeLowPoly",  "ParkTreeLowPoly.fbx",  make_park_tree,  (-20, 0, 0)),
    ("StuntRamp",        "StuntRamp.fbx",        make_stunt_ramp, (  0, 0, 0)),
    ("CyberArchBridge",  "CyberArchBridge.fbx",  make_arch_bridge,( 25, 0, 0)),
    ("BillboardSign",    "BillboardSign.fbx",    make_billboard,  ( 48, 0, 0)),
    ("StarshipMonument", "StarshipMonument.fbx", make_starship,   ( 74, 0, 0)),
]

objs = []
for name, fname, fn, loc in items:
    o = build_and_export(name, fname, fn)
    o.location = Vector(loc)
    objs.append(o)

render_preview("gta_world_assets.png", objs, cam_pos=(20.0, -92.0, 36.0), look_at=(22.0, 0.0, 16.0))
