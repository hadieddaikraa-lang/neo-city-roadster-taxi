import sys, os
sys.path.insert(0, os.path.dirname(__file__))
import bpy, bmesh
from common_mats import reset_scene, init_materials, create_mesh_obj, add_box, export_fbx

reset_scene()
mats = init_materials()

barrier_mats = [
    mats["CitySlate"],   # 0 - Heavy dark base & posts
    mats["NeonOrange"],  # 1 - Cyber orange warning stripes
    mats["TaxiBlack"],   # 2 - Black stripes
    mats["NeonRed"],     # 3 - Warning beacons on top
]

bm = bmesh.new()
# Heavy base feet
add_box(bm, (-2.1, 0.0, 0.16), (0.75, 1.15, 0.32), mat_idx=0)
add_box(bm, ( 2.1, 0.0, 0.16), (0.75, 1.15, 0.32), mat_idx=0)
# Vertical support posts
add_box(bm, (-2.1, 0.0, 0.72), (0.28, 0.28, 0.90), mat_idx=0)
add_box(bm, ( 2.1, 0.0, 0.72), (0.28, 0.28, 0.90), mat_idx=0)
# Upper & lower striped barricade beams (5.5m wide x 1.5m tall)
for z_bar in (0.62, 1.12):
    for k in range(7):
        x = -2.31 + k * 0.77
        m_idx = 1 if (k % 2 == 0) else 2
        add_box(bm, (x, 0.0, z_bar), (0.75, 0.24, 0.34), mat_idx=m_idx)
# Top warning beacons
add_box(bm, (-2.1, 0.0, 1.38), (0.26, 0.26, 0.22), mat_idx=3)
add_box(bm, ( 2.1, 0.0, 1.38), (0.26, 0.26, 0.22), mat_idx=3)

barrier = create_mesh_obj("RoadBarrier", bm, barrier_mats)
export_fbx("RoadBarrier.fbx", [barrier])
