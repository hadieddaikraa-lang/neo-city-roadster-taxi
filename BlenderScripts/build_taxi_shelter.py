import sys, os
sys.path.insert(0, os.path.dirname(__file__))
import bpy, bmesh
from common_mats import reset_scene, init_materials, create_mesh_obj, add_box, export_fbx

reset_scene()
mats = init_materials()

shelter_mats = [
    mats["CitySlate"],    # 0 - Frame & base
    mats["SidewalkLight"],# 1 - Platform slab
    mats["GlassDark"],    # 2 - Back/roof glass panels
    mats["NeonCyan"],     # 3 - Illuminated canopy strip
    mats["NeonYellow"],   # 4 - Glowing TAXI totem sign
    mats["TaxiBlack"],    # 5 - Bench & sign trim
]

bm = bmesh.new()
# Raised platform base
add_box(bm, (0.0, 0.0, 0.12), (7.6, 2.8, 0.24), mat_idx=1)
# Back dark glass wall & vertical structural columns
add_box(bm, (-3.1, -0.95, 1.70), (0.28, 0.28, 3.00), mat_idx=0)
add_box(bm, ( 0.0, -0.95, 1.70), (0.28, 0.28, 3.00), mat_idx=0)
add_box(bm, ( 2.5, -0.95, 1.70), (0.28, 0.28, 3.00), mat_idx=0)
add_box(bm, (-0.3, -0.95, 1.70), (5.60, 0.10, 2.50), mat_idx=2)
# Cantilevered sleek futuristic canopy roof
add_box(bm, (-0.2, 0.0, 3.22), (6.40, 2.60, 0.22), mat_idx=0, rot_euler=(-0.05, 0, 0))
add_box(bm, (-0.2, 1.24, 3.28), (6.20, 0.14, 0.14), mat_idx=3)
# Passenger bench
add_box(bm, (-0.3, -0.45, 0.62), (4.20, 0.65, 0.14), mat_idx=5)
add_box(bm, (-1.9, -0.45, 0.36), (0.24, 0.50, 0.44), mat_idx=0)
add_box(bm, ( 1.3, -0.45, 0.36), (0.24, 0.50, 0.44), mat_idx=0)
# Glowing Yellow TAXI Totem Pillar on right side
add_box(bm, ( 3.25, 0.25, 1.80), (0.75, 0.45, 3.30), mat_idx=5)
add_box(bm, ( 3.25, 0.25, 2.40), (0.58, 0.50, 1.60), mat_idx=4)
add_box(bm, ( 3.25, 0.25, 3.38), (0.66, 0.48, 0.18), mat_idx=3)

shelter = create_mesh_obj("TaxiStopShelter", bm, shelter_mats)
export_fbx("TaxiStopShelter.fbx", [shelter])
