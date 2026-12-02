import bpy
import bmesh
import math
import os
from mathutils import Vector, Matrix

OUT_MODELS_DIR = r"C:\Users\abdel\OneDrive\Documents\ayat\TaxiRunnerBLEHH\Assets\Models"
OUT_PREVIEW_DIR = r"C:\Users\abdel\.gemini\antigravity\brain\dd105067-2c24-471b-9f7a-225210990824\scratch\blender_previews"

def reset_scene():
    os.makedirs(OUT_MODELS_DIR, exist_ok=True)
    os.makedirs(OUT_PREVIEW_DIR, exist_ok=True)
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.object.delete(use_global=False)
    for datablock in (bpy.data.meshes, bpy.data.materials, bpy.data.cameras, bpy.data.lights):
        for item in list(datablock):
            datablock.remove(item)

def make_mat(name, rgba, metallic=0.1, roughness=0.45, emission=None, emission_strength=0.0):
    if name in bpy.data.materials:
        mat = bpy.data.materials[name]
    else:
        mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = rgba
        bsdf.inputs["Metallic"].default_value = metallic
        bsdf.inputs["Roughness"].default_value = roughness
        if emission is not None and "Emission Color" in bsdf.inputs:
            bsdf.inputs["Emission Color"].default_value = emission
            bsdf.inputs["Emission Strength"].default_value = emission_strength
    mat.diffuse_color = rgba
    return mat

def init_materials():
    return {
        "TaxiYellow":      make_mat("Mat_TaxiYellow",      (1.00, 0.76, 0.04, 1.0), metallic=0.22, roughness=0.25),
        "TaxiBlack":       make_mat("Mat_TaxiBlack",       (0.08, 0.09, 0.11, 1.0), metallic=0.30, roughness=0.35),
        "TaxiWhite":       make_mat("Mat_TaxiWhite",       (0.95, 0.96, 0.98, 1.0), metallic=0.10, roughness=0.35),
        "GlassDark":       make_mat("Mat_GlassDark",       (0.05, 0.12, 0.22, 1.0), metallic=0.75, roughness=0.10),
        "NeonCyan":        make_mat("Mat_NeonCyan",        (0.05, 0.92, 1.00, 1.0), metallic=0.00, roughness=0.20, emission=(0.05, 0.92, 1.00, 1.0), emission_strength=3.5),
        "NeonYellow":      make_mat("Mat_NeonYellow",      (1.00, 0.88, 0.15, 1.0), metallic=0.00, roughness=0.20, emission=(1.00, 0.88, 0.15, 1.0), emission_strength=3.0),
        "NeonMagenta":     make_mat("Mat_NeonMagenta",     (1.00, 0.12, 0.65, 1.0), metallic=0.00, roughness=0.20, emission=(1.00, 0.12, 0.65, 1.0), emission_strength=3.2),
        "NeonOrange":      make_mat("Mat_NeonOrange",      (1.00, 0.42, 0.05, 1.0), metallic=0.00, roughness=0.20, emission=(1.00, 0.42, 0.05, 1.0), emission_strength=3.5),
        "NeonRed":         make_mat("Mat_NeonRed",         (1.00, 0.10, 0.12, 1.0), metallic=0.00, roughness=0.20, emission=(1.00, 0.10, 0.12, 1.0), emission_strength=3.5),
        "CityWhite":       make_mat("Mat_CityWhite",       (0.88, 0.91, 0.95, 1.0), metallic=0.05, roughness=0.65),
        "CitySlate":       make_mat("Mat_CitySlate",       (0.18, 0.21, 0.27, 1.0), metallic=0.25, roughness=0.55),
        "CityAccentTeal":  make_mat("Mat_CityAccentTeal",  (0.08, 0.62, 0.68, 1.0), metallic=0.15, roughness=0.45),
        "CityAccentCoral": make_mat("Mat_CityAccentCoral", (0.95, 0.40, 0.28, 1.0), metallic=0.10, roughness=0.50),
        "WindowGlow":      make_mat("Mat_WindowGlow",      (0.45, 0.88, 1.00, 1.0), metallic=0.10, roughness=0.25, emission=(0.45, 0.88, 1.00, 1.0), emission_strength=1.8),
        "RoadDark":        make_mat("Mat_RoadDark",        (0.10, 0.11, 0.15, 1.0), metallic=0.10, roughness=0.75),
        "RimSilver":       make_mat("Mat_RimSilver",       (0.80, 0.84, 0.88, 1.0), metallic=0.85, roughness=0.18),
        "TireDark":        make_mat("Mat_TireDark",        (0.06, 0.06, 0.07, 1.0), metallic=0.05, roughness=0.82),
        "PlumeWhite":      make_mat("Mat_PlumeWhite",      (0.92, 0.98, 1.00, 1.0), metallic=0.00, roughness=0.20, emission=(0.82, 0.96, 1.00, 1.0), emission_strength=4.5),
        "RoadStripeWhite": make_mat("Mat_RoadStripeWhite", (0.94, 0.95, 0.97, 1.0), metallic=0.00, roughness=0.65),
        "SidewalkLight":   make_mat("Mat_SidewalkLight",   (0.72, 0.75, 0.80, 1.0), metallic=0.02, roughness=0.78),
        "GrassGreen":      make_mat("Mat_GrassGreen",      (0.18, 0.66, 0.30, 1.0), metallic=0.00, roughness=0.80),
        "WaterCyan":       make_mat("Mat_WaterCyan",       (0.06, 0.64, 0.82, 1.0), metallic=0.15, roughness=0.15),
        "SandWarm":        make_mat("Mat_SandWarm",        (0.92, 0.82, 0.56, 1.0), metallic=0.00, roughness=0.85),
        "FoliageGreen":    make_mat("Mat_FoliageGreen",    (0.14, 0.58, 0.26, 1.0), metallic=0.00, roughness=0.72),
        "TrunkBrown":      make_mat("Mat_TrunkBrown",      (0.42, 0.28, 0.16, 1.0), metallic=0.00, roughness=0.82),
        "ChromeSilver":    make_mat("Mat_ChromeSilver",    (0.86, 0.90, 0.94, 1.0), metallic=0.90, roughness=0.14),
    }

def ensure_mat_slot(obj, mat):
    for i, m in enumerate(obj.data.materials):
        if m == mat:
            return i
    obj.data.materials.append(mat)
    return len(obj.data.materials) - 1

def create_mesh_obj(name, bm, mats_list, collection=None, location=(0, 0, 0), parent=None):
    mesh = bpy.data.meshes.new(name + "_Mesh")
    for f in bm.faces:
        f.smooth = False
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(mesh)
    bm.free()

    obj = bpy.data.objects.new(name, mesh)
    for m in mats_list:
        obj.data.materials.append(m)

    if collection is None:
        bpy.context.scene.collection.objects.link(obj)
    else:
        collection.objects.link(obj)

    obj.location = Vector(location)
    if parent is not None:
        obj.parent = parent
    return obj

def add_box(bm, center, size, mat_idx=0, rot_euler=None, taper_top=(1.0, 1.0), bevel_width=0.0):
    res = bmesh.ops.create_cube(bm, size=1.0)
    verts = res["verts"]
    sx, sy, sz = size
    tx, ty = taper_top
    for v in verts:
        is_top = v.co.z > 0.0
        v.co.x *= sx * (tx if is_top else 1.0)
        v.co.y *= sy * (ty if is_top else 1.0)
        v.co.z *= sz
    if rot_euler is not None:
        rot_m = Matrix.Rotation(rot_euler[2], 4, 'Z') @ Matrix.Rotation(rot_euler[1], 4, 'Y') @ Matrix.Rotation(rot_euler[0], 4, 'X')
        bmesh.ops.rotate(bm, verts=verts, matrix=rot_m.to_3x3())
    bmesh.ops.translate(bm, verts=verts, vec=Vector(center))
    faces = set()
    for v in verts:
        for f in v.link_faces:
            faces.add(f)
    for f in faces:
        f.material_index = mat_idx
    if bevel_width > 0.0:
        edges = set()
        for f in faces:
            for e in f.edges:
                edges.add(e)
        bmesh.ops.bevel(bm, geom=list(edges), offset=bevel_width, segments=1, affect='EDGES', clamp_overlap=True)
    return verts

def add_cyl(bm, center, r1, r2, height, segs=12, mat_idx=0, rot_euler=None):
    res = bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=segs, radius1=r1, radius2=r2, depth=height)
    verts = res["verts"]
    if rot_euler is not None:
        rot_m = Matrix.Rotation(rot_euler[2], 4, 'Z') @ Matrix.Rotation(rot_euler[1], 4, 'Y') @ Matrix.Rotation(rot_euler[0], 4, 'X')
        bmesh.ops.rotate(bm, verts=verts, matrix=rot_m.to_3x3())
    bmesh.ops.translate(bm, verts=verts, vec=Vector(center))
    for v in verts:
        for f in v.link_faces:
            f.material_index = mat_idx
    return verts

def export_fbx(filename, objects):
    bpy.ops.object.select_all(action='DESELECT')
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    filepath = os.path.join(OUT_MODELS_DIR, filename)
    bpy.ops.export_scene.fbx(
        filepath=filepath,
        use_selection=True,
        object_types={'MESH', 'EMPTY'},
        apply_unit_scale=True,
        apply_scale_options='FBX_SCALE_ALL',
        axis_forward='Z',
        axis_up='Y',
        bake_space_transform=True,
        mesh_smooth_type='FACE',
        add_leaf_bones=False,
        path_mode='AUTO'
    )
    print(f"Exported {filepath} ({os.path.getsize(filepath)} bytes)")

def render_preview(name, target_objs, cam_pos=(6.0, 7.0, 3.8), look_at=(0.0, 0.0, 0.8)):
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_WORKBENCH'
    scene.display.shading.light = 'STUDIO'
    scene.display.shading.color_type = 'MATERIAL'
    scene.render.resolution_x = 900
    scene.render.resolution_y = 650

    cam_data = bpy.data.cameras.new("PreviewCam")
    cam_obj = bpy.data.objects.new("PreviewCam", cam_data)
    scene.collection.objects.link(cam_obj)
    cam_obj.location = Vector(cam_pos)
    direction = Vector(look_at) - cam_obj.location
    cam_obj.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()
    scene.camera = cam_obj

    out_path = os.path.join(OUT_PREVIEW_DIR, name)
    scene.render.filepath = out_path
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam_obj, do_unlink=True)
    bpy.data.cameras.remove(cam_data)
    print(f"Rendered preview {out_path}")
