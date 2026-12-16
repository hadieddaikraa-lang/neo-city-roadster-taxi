import sys, os, math
sys.path.insert(0, os.path.dirname(__file__))
import bpy, bmesh
from mathutils import Vector, Matrix
from common_mats import reset_scene, init_materials, create_mesh_obj, add_box, add_cyl, export_fbx, render_preview

reset_scene()
mats = init_materials()

car_mats = [
    mats["TaxiWhite"],    # 0 - Pearl White primary body
    mats["TaxiBlack"],    # 1 - Obsidian black skirts / diffuser / trim
    mats["TaxiYellow"],   # 2 - Subtle taxi accent badges & sign
    mats["GlassDark"],    # 3 - Dark smoked panoramic canopy & side glass
    mats["NeonCyan"],     # 4 - LED front lightbar & boost plasma
    mats["NeonRed"],      # 5 - Full-width dual-strip rear LED taillight
    mats["NeonYellow"],   # 6 - Taxi roof holo fin
    mats["NeonOrange"],   # 7 - Boost inner core
    mats["RimSilver"],    # 8 - Metallic 5-spoke / turbine wheel rims
    mats["TireDark"],     # 9 - Low-profile dark rubber tires
    mats["PlumeWhite"],   # 10 - Vertical SpaceX hover thruster plumes
]


def add_chassis_loft(bm):
    """Build the sculpted pearl-white 2026 Tesla Roadster aerodynamic body shell."""
    slices = [
        (-2.30, 0.80, 0.88, 0.94, 0.78, 0.62, 0.68, 0.89, 0.94),
        (-2.02, 0.86, 0.94, 0.99, 0.82, 0.36, 0.52, 0.91, 0.98),
        (-1.42, 0.90, 0.98, 1.02, 0.84, 0.17, 0.33, 0.93, 1.02),
        (-0.80, 0.88, 0.95, 0.98, 0.78, 0.17, 0.30, 0.86, 1.08),
        (-0.10, 0.86, 0.92, 0.95, 0.72, 0.17, 0.28, 0.81, 1.04),
        ( 0.62, 0.87, 0.94, 0.96, 0.74, 0.17, 0.28, 0.77, 0.89),
        ( 1.38, 0.88, 0.96, 0.98, 0.78, 0.17, 0.28, 0.72, 0.76),
        ( 1.96, 0.78, 0.84, 0.86, 0.68, 0.17, 0.26, 0.53, 0.57),
        ( 2.28, 0.58, 0.64, 0.66, 0.52, 0.17, 0.23, 0.38, 0.41),
    ]
    rings = []
    for (y, xb, xs, xbelt, xdeck, zb, zs, zbelt, zdeck) in slices:
        pts = [
            ( xb, y, zb), ( xs, y, zs), ( xbelt, y, zbelt), ( xdeck, y, zdeck),
            (-xdeck, y, zdeck), (-xbelt, y, zbelt), (-xs, y, zs), (-xb, y, zb),
        ]
        rings.append([bm.verts.new(p) for p in pts])

    for r0, r1 in zip(rings, rings[1:]):
        for j in range(8):
            jn = (j + 1) % 8
            f = bm.faces.new((r0[j], r0[jn], r1[jn], r1[j]))
            f.material_index = 1 if j in (0, 6, 7) else 0

    bm.faces.new(list(reversed(rings[0]))).material_index = 1
    bm.faces.new(rings[-1]).material_index = 1


def add_canopy_loft(bm):
    """Add dark smoked panoramic fastback glass canopy and wheel arch housings."""
    canopy_slices = [
        (-1.86, 0.52, 0.34, 0.94, 0.99),
        (-1.20, 0.70, 0.46, 0.97, 1.12),
        (-0.35, 0.74, 0.49, 0.98, 1.24),
        ( 0.18, 0.72, 0.48, 0.94, 1.22),
        ( 0.74, 0.68, 0.46, 0.82, 0.97),
        ( 1.16, 0.56, 0.42, 0.72, 0.78),
    ]
    c_rings = [
        [bm.verts.new(p) for p in ((wb, y, zb), (wt, y, zt), (-wt, y, zt), (-wb, y, zb))]
        for (y, wb, wt, zb, zt) in canopy_slices
    ]
    for r0, r1 in zip(c_rings, c_rings[1:]):
        for j in range(4):
            jn = (j + 1) % 4
            bm.faces.new((r0[j], r0[jn], r1[jn], r1[j])).material_index = 3

    bm.faces.new(list(reversed(c_rings[0]))).material_index = 3
    bm.faces.new(c_rings[-1]).material_index = 3

    for (wx, wy, wz, wr) in ((-0.84, 1.38, 0.34, 0.35), (0.84, 1.38, 0.34, 0.35), (-0.86, -1.38, 0.37, 0.38), (0.86, -1.38, 0.37, 0.38)):
        add_cyl(bm, (wx, wy, wz), wr, wr, 0.22, segs=12, mat_idx=1, rot_euler=(0, math.pi / 2, 0))


def add_front_and_rear_details(bm):
    """Add flush front splitter, LED headlights, taillight bar, 4 thruster ports, and taxi stripes."""
    add_box(bm, (0.0, 2.24, 0.23), (1.22, 0.14, 0.12), mat_idx=1)
    add_box(bm, (0.0, 2.25, 0.16), (1.36, 0.20, 0.04), mat_idx=1)
    for sx in (-1.0, 1.0):
        add_box(bm, (sx * 0.48, 2.22, 0.42), (0.32, 0.08, 0.05), mat_idx=4, rot_euler=(0.24, 0, sx * -0.15))
        add_box(bm, (sx * 0.955, 0.88, 0.64), (0.03, 0.18, 0.045), mat_idx=1)
        add_box(bm, (sx * 0.965, 0.88, 0.64), (0.02, 0.09, 0.025), mat_idx=5)

    add_box(bm, (0.0, -2.29, 0.83), (1.72, 0.10, 0.13), mat_idx=1)
    add_box(bm, (0.0, -2.33, 0.86), (1.66, 0.04, 0.032), mat_idx=5)
    add_box(bm, (0.0, -2.33, 0.80), (1.66, 0.04, 0.032), mat_idx=5)
    add_box(bm, (0.0, -2.14, 0.62), (0.36, 0.06, 0.17), mat_idx=0, rot_euler=(0.22, 0, 0))
    add_box(bm, (0.0, -2.06, 0.36), (1.70, 0.42, 0.34), mat_idx=1)
    for fx in (-0.64, -0.32, 0.0, 0.32, 0.64):
        add_box(bm, (fx, -2.18, 0.25), (0.04, 0.34, 0.22), mat_idx=1)
    for nx in (-0.45, -0.15, 0.15, 0.45):
        add_cyl(bm, (nx, -2.24, 0.43), 0.085, 0.075, 0.14, segs=12, mat_idx=8, rot_euler=(math.pi / 2, 0, 0))
        add_cyl(bm, (nx, -2.27, 0.43), 0.055, 0.055, 0.06, segs=10, mat_idx=1, rot_euler=(math.pi / 2, 0, 0))
    for sx in (-1.0, 1.0):
        for k in range(5):
            add_box(bm, (sx * 0.945, -0.35 + k * 0.18, 0.38), (0.025, 0.16, 0.08), mat_idx=2 if k % 2 == 0 else 1)


def add_sculpted_body():
    bm = bmesh.new()
    add_chassis_loft(bm)
    add_canopy_loft(bm)
    add_front_and_rear_details(bm)
    return create_mesh_obj("TeslaRoadsterTaxi", bm, car_mats)


def build_wheel(name, pos, radius=0.355, width=0.26):
    bm = bmesh.new()
    add_cyl(bm, (0, 0, 0), radius, radius, width, segs=16, mat_idx=9, rot_euler=(0, math.pi / 2, 0))
    add_cyl(bm, (0, 0, 0), radius * 0.72, radius * 0.72, width + 0.02, segs=12, mat_idx=1, rot_euler=(0, math.pi / 2, 0))
    sign = 1.0 if pos[0] > 0 else -1.0
    for s in range(5):
        ang = s * (2.0 * math.pi / 5.0)
        add_box(bm, (sign * (width * 0.48), math.cos(ang) * radius * 0.36, math.sin(ang) * radius * 0.36),
                (0.04, 0.08, radius * 0.66), mat_idx=8, rot_euler=(ang + math.pi / 2, 0, 0))
    add_cyl(bm, (sign * (width * 0.50), 0, 0), 0.08, 0.08, 0.04, segs=10, mat_idx=8, rot_euler=(0, math.pi / 2, 0))
    return create_mesh_obj(name, bm, car_mats, location=pos)


def build_hover_jet(name, pos, parent):
    bm = bmesh.new()
    add_cyl(bm, (0, 0, -0.36), 0.13, 0.07, 0.72, segs=10, mat_idx=10)
    add_cyl(bm, (0, 0, -0.22), 0.06, 0.04, 0.44, segs=10, mat_idx=4)
    return create_mesh_obj(name, bm, car_mats, location=pos, parent=parent)


def build_rear_boost_flame(name, pos, parent):
    bm = bmesh.new()
    add_cyl(bm, (0, -0.01, 0), 0.052, 0.052, 0.03, segs=10, mat_idx=4, rot_euler=(math.pi / 2, 0, 0))
    return create_mesh_obj(name, bm, car_mats, location=pos, parent=parent)


hero = add_sculpted_body()

bm_sign = bmesh.new()
add_box(bm_sign, (0.0, 0.0, 0.02), (0.48, 0.17, 0.04), mat_idx=1)
add_box(bm_sign, (0.0, 0.0, 0.09), (0.42, 0.12, 0.10), mat_idx=6, taper_top=(0.82, 0.72))
add_box(bm_sign, (0.0, 0.0, 0.155), (0.34, 0.06, 0.03), mat_idx=4)
taxi_sign = create_mesh_obj("TaxiSign", bm_sign, car_mats, location=(0.0, -0.05, 1.22), parent=hero)

wheels = [
    build_wheel("Wheel_FL", (-0.88,  1.38, 0.355), radius=0.355, width=0.25),
    build_wheel("Wheel_FR", ( 0.88,  1.38, 0.355), radius=0.355, width=0.25),
    build_wheel("Wheel_RL", (-0.90, -1.38, 0.375), radius=0.375, width=0.29),
    build_wheel("Wheel_RR", ( 0.90, -1.38, 0.375), radius=0.375, width=0.29),
]
for w in wheels:
    w.parent = hero

hover_jets = [
    build_hover_jet("HoverJet_FL", (-0.54,  1.05, 0.17), hero),
    build_hover_jet("HoverJet_FR", ( 0.54,  1.05, 0.17), hero),
    build_hover_jet("HoverJet_RL", (-0.56, -1.10, 0.17), hero),
    build_hover_jet("HoverJet_RR", ( 0.56, -1.10, 0.17), hero),
]

rear_flames = [
    build_rear_boost_flame(f"BoostFlame_{i}", (nx, -2.28, 0.43), hero)
    for i, nx in enumerate((-0.45, -0.15, 0.15, 0.45))
]

all_objs = [hero, taxi_sign] + wheels + hover_jets + rear_flames
export_fbx("TeslaRoadsterTaxi.fbx", all_objs)

render_preview("roadster_rear34_v3.png", all_objs, cam_pos=(-4.2, -5.0, 1.85), look_at=(0.0, -0.1, 0.58))
