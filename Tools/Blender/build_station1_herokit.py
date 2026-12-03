import os
import math
import bpy
import bmesh
import numpy as np
from mathutils import Vector, Matrix, Euler

MODELS_DIR = r"e:\01_Downloads\Downloads\Thử làm game bằng AI\TangleUntangler\Assets\Art\Models"
TEX_DIR = r"e:\01_Downloads\Downloads\Thử làm game bằng AI\TangleUntangler\Assets\Art\Textures"
PREVIEW_IMG = r"C:\Users\clgam\.gemini\antigravity\brain\f344384b-1b2e-4c8c-87e4-c351f24ca79c\station1_herokit_preview.png"


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def save_tex(filename, rgb_arr):
    h, w, _ = rgb_arr.shape
    rgba = np.concatenate([np.clip(rgb_arr, 0.0, 1.0), np.ones((h, w, 1), dtype=np.float32)], axis=2)
    path = os.path.join(TEX_DIR, filename)
    img = bpy.data.images.new(filename, width=w, height=h, alpha=True)
    img.pixels[:] = rgba.ravel()
    img.filepath_raw = path
    img.file_format = 'PNG'
    img.save()
    bpy.data.images.remove(img)
    return path


def generate_station1_clean_textures():
    """Generates clean glTF-native stylized painterly textures matching the turnaround sheet exact palette."""
    w, h = 512, 512
    yy, xx = np.meshgrid(np.linspace(0, 1, h, dtype=np.float32), np.linspace(0, 1, w, dtype=np.float32), indexing='ij')

    # 1. Clean Slate Blue-Grey Cast Iron (#58656E) with organic multi-octave painterly rust & brush grain
    rng = np.random.default_rng(42)
    n1 = np.sin(xx * 25.0 + np.sin(yy * 17.0) * 2.1) * np.cos(yy * 21.0 - np.cos(xx * 13.0) * 1.9)
    n2 = np.sin(xx * 67.0 - yy * 53.0) * np.cos(xx * 41.0 + yy * 79.0)
    n3 = rng.normal(0.0, 0.25, (h, w)).astype(np.float32)
    brush = 0.5 + 0.30 * n1 + 0.14 * n2 + 0.06 * n3
    iron = np.zeros((h, w, 3), dtype=np.float32)
    iron[:, :, 0] = 0.29 + 0.08 * brush
    iron[:, :, 1] = 0.35 + 0.08 * brush
    iron[:, :, 2] = 0.39 + 0.08 * brush
    rust_field = 0.55 * n1 + 0.35 * n2 + 0.18 * n3
    rust_mask = np.clip((rust_field - 0.38) * 2.1, 0.0, 0.52)[:, :, None]
    rust_col = np.array([0.44, 0.23, 0.13], dtype=np.float32)[None, None, :]
    iron = iron * (1.0 - rust_mask) + rust_col * rust_mask
    save_tex("T_Station1_CastIron.png", iron)

    # 2. Warm Walnut Wood Grain (#7E4F2C) flowing LENGTHWISE along the turned handle
    grain = 0.5 + 0.5 * np.sin(xx * 64.0 + np.sin(yy * 10.0) * 2.2)
    grain2 = 0.5 + 0.5 * np.sin(xx * 165.0 + yy * 14.0)
    wood = np.zeros((h, w, 3), dtype=np.float32)
    wood[:, :, 0] = 0.36 + 0.13 * grain + 0.04 * grain2
    wood[:, :, 1] = 0.21 + 0.08 * grain + 0.03 * grain2
    wood[:, :, 2] = 0.11 + 0.04 * grain + 0.02 * grain2
    save_tex("T_Station1_Walnut.png", wood)

    # 3. Warm Saddle-Brown Leather (#6A472E) with subtle crease grain for Gloved Hand
    crease = 0.5 + 0.5 * np.sin(xx * 42.0 + np.cos(yy * 28.0) * 1.8) * np.cos(yy * 36.0)
    leather = np.zeros((h, w, 3), dtype=np.float32)
    leather[:, :, 0] = 0.36 + 0.09 * crease
    leather[:, :, 1] = 0.23 + 0.06 * crease
    leather[:, :, 2] = 0.14 + 0.04 * crease
    save_tex("T_Station1_Leather.png", leather)


def make_stylized_mat(name, base_col, tex_name=None, nrm_name=None, metallic=0.5, roughness=0.55):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = nt.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = base_col
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Roughness"].default_value = roughness

    # Direct TexImage -> Base Color (100% native glTF 2.0 export, no Mix node loss!)
    if tex_name:
        p = os.path.join(TEX_DIR, tex_name)
        if os.path.exists(p):
            tex = nt.nodes.new("ShaderNodeTexImage")
            tex.image = bpy.data.images.load(p, check_existing=False)
            nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])

    if nrm_name:
        p = os.path.join(TEX_DIR, nrm_name)
        if os.path.exists(p):
            tex = nt.nodes.new("ShaderNodeTexImage")
            tex.image = bpy.data.images.load(p, check_existing=True)
            tex.image.colorspace_settings.name = 'Non-Color'
            nrm = nt.nodes.new("ShaderNodeNormalMap")
            nrm.inputs["Strength"].default_value = 0.35
            nt.links.new(tex.outputs["Color"], nrm.inputs["Color"])
            nt.links.new(nrm.outputs["Normal"], bsdf.inputs["Normal"])
    return mat


def finalize_obj(obj, mat, smooth=True, cube_uv=True):
    if mat:
        obj.data.materials.append(mat)
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    if cube_uv:
        bpy.ops.object.mode_set(mode='EDIT')
        bpy.ops.mesh.select_all(action='SELECT')
        bpy.ops.uv.cube_project(cube_size=0.4)
        bpy.ops.object.mode_set(mode='OBJECT')
    for p in obj.data.polygons:
        p.use_smooth = smooth
    obj.select_set(False)
    return obj


def make_bevel_box(name, size, loc, mat, bevel=0.005, segs=2, rot=(0, 0, 0)):
    mesh = bpy.data.meshes.new(name)
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=size, verts=bm.verts)
    if bevel > 0:
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=bevel, segments=segs, affect='EDGES', clamp_overlap=True)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.location = loc
    obj.rotation_euler = rot
    return finalize_obj(obj, mat)


def make_cyl(name, r1, r2, depth, loc, mat, segs=20, rot=(0, 0, 0), bevel=0.002):
    mesh = bpy.data.meshes.new(name)
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=segs, radius1=r1, radius2=r2, depth=depth)
    if bevel > 0:
        cap_edges = [e for e in bm.edges if len(e.link_faces) == 2 and abs(e.link_faces[0].normal.z - e.link_faces[1].normal.z) > 0.5]
        if cap_edges:
            bmesh.ops.bevel(bm, geom=cap_edges, offset=bevel, segments=2, affect='EDGES', clamp_overlap=True)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.location = loc
    obj.rotation_euler = rot
    return finalize_obj(obj, mat)


def make_profile_extrude(name, pts_xz, width_y, loc, mat, bevel=0.005):
    """Extrudes a 2D (x, z) profile symmetrically along Y with beveled edges (perfect for curved vise neck!)."""
    mesh = bpy.data.meshes.new(name)
    bm = bmesh.new()
    verts = [bm.verts.new((x, -width_y * 0.5, z)) for (x, z) in pts_xz]
    bm.faces.new(verts)
    ret = bmesh.ops.extrude_face_region(bm, geom=bm.faces[:])
    ext_verts = [e for e in ret["geom"] if isinstance(e, bmesh.types.BMVert)]
    bmesh.ops.translate(bm, vec=(0, width_y, 0), verts=ext_verts)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    if bevel > 0:
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=bevel, segments=2, affect='EDGES', clamp_overlap=True)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.location = loc
    return finalize_obj(obj, mat)


def make_lathe(name, profile_rz, loc, mat, segs=24, rot=(0, 0, 0)):
    """Revolves a (radius, z) profile around local Z axis (ideal for ergonomic turned knife handle & copper ferrule!)."""
    mesh = bpy.data.meshes.new(name)
    bm = bmesh.new()
    rings = []
    for (r, z) in profile_rz:
        ring = []
        for s in range(segs):
            a = 2.0 * math.pi * s / segs
            ring.append(bm.verts.new((r * math.cos(a), r * math.sin(a), z)))
        rings.append(ring)
    for i in range(len(rings) - 1):
        r0, r1 = rings[i], rings[i + 1]
        for s in range(segs):
            sn = (s + 1) % segs
            bm.faces.new((r0[s], r0[sn], r1[sn], r1[s]))
    # Cap ends
    bm.faces.new(list(reversed(rings[0])))
    bm.faces.new(rings[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.location = loc
    obj.rotation_euler = rot
    return finalize_obj(obj, mat)


def make_capsule_segment(name, p0, p1, r0, r1, mat, segs=14):
    """Creates a smooth rounded finger/thumb phalanx segment between p0 and p1."""
    v0, v1 = Vector(p0), Vector(p1)
    diff = v1 - v0
    length = diff.length
    if length < 1e-4:
        return None
    mid = (v0 + v1) * 0.5
    mesh = bpy.data.meshes.new(name)
    bm = bmesh.new()
    # Tapered cylinder + spherical end caps
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=segs, radius1=r0, radius2=r1, depth=length)
    bmesh.ops.create_uvsphere(bm, u_segments=segs, v_segments=8, radius=r0, matrix=Matrix.Translation((0, 0, -length * 0.5)))
    bmesh.ops.create_uvsphere(bm, u_segments=segs, v_segments=8, radius=r1, matrix=Matrix.Translation((0, 0, length * 0.5)))
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.location = mid
    obj.rotation_mode = 'QUATERNION'
    obj.rotation_quaternion = Vector((0, 0, 1)).rotation_difference(diff.normalized())
    return finalize_obj(obj, mat)


def export_glb(filename):
    path = os.path.join(MODELS_DIR, filename)
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.gltf(
        filepath=path,
        export_format='GLB',
        use_selection=True,
        export_apply=True,
        export_yup=True,
        export_texcoords=True,
        export_normals=True,
        export_materials='EXPORT',
    )
    print(f"[EXPORT] {filename}")


def build_vise_materials():
    # Clean stylized blue-grey cast iron matching the turnaround sheet (#58656E) with subtle rust accents
    m_cast = make_stylized_mat("Mat_ViseCastIron", (0.34, 0.40, 0.44, 1.0), "T_Station1_CastIron.png", "T_RustyIron_Normal.png", metallic=0.55, roughness=0.54)
    m_rust = make_stylized_mat("Mat_ViseRustAccent", (0.42, 0.24, 0.16, 1.0), "T_Station1_CastIron.png", "T_RustyIron_Normal.png", metallic=0.45, roughness=0.64)
    m_steel = make_stylized_mat("Mat_ViseSteel", (0.62, 0.67, 0.71, 1.0), None, "T_BrushedSteel_Normal.png", metallic=0.82, roughness=0.34)
    m_dark = make_stylized_mat("Mat_ViseJawFace", (0.28, 0.33, 0.36, 1.0), None, "T_BrushedSteel_Normal.png", metallic=0.72, roughness=0.42)
    return m_cast, m_rust, m_steel, m_dark


def build_station_vise():
    """
    SM_Station_Vise.glb — 24cm tall heavy cast-iron bench vise matching the reference sheet:
    - Swivel base plate with 4 bolted mounting ears + side T-bar swivel lock
    - Sloped rear body + flat anvil pad + curved fixed rear jaw + bolted steel jaw face
    - Long rear square sliding beam extending +X
    (Pivot at floor center 0,0,0; wood billet sits at Unity (0.045, 0.175, 0) -> Blender (0.045, 0, 0.175))
    """
    clear_scene()
    m_cast, m_rust, m_steel, m_dark = build_vise_materials()

    # 1. Swivel Base Plate + 4 Mounting Ears (Top view!)
    make_cyl("Vise_BaseDisc", 0.095, 0.092, 0.022, (0.045, 0.0, 0.011), m_cast, segs=24, bevel=0.004)
    make_cyl("Vise_SwivelCollar", 0.076, 0.072, 0.036, (0.045, 0.0, 0.038), m_cast, segs=24, bevel=0.004)
    for ex in (-0.072, 0.072):
        for ey in (-0.072, 0.072):
            make_cyl(f"BaseEar_{ex}_{ey}", 0.024, 0.022, 0.018, (0.045 + ex, ey, 0.009), m_rust, segs=12, bevel=0.003)
            make_cyl(f"BaseBolt_{ex}_{ey}", 0.009, 0.009, 0.024, (0.045 + ex, ey, 0.016), m_steel, segs=6, bevel=0.001)

    # Side swivel lock T-handle (seen on both Front & Side views)
    make_cyl("SwivelLockHub", 0.014, 0.014, 0.024, (0.045, -0.078, 0.040), m_steel, segs=12, rot=(math.pi / 2, 0, 0))
    make_cyl("SwivelLockBar", 0.006, 0.006, 0.072, (0.045, -0.088, 0.040), m_steel, segs=10, rot=(0, math.pi / 2, 0))

    # 2. Main Cast-Iron Fixed Rear Body + Curved Jaw Neck + Anvil Pad (exact profile from Front/Side views!)
    rear_profile = [
        (-0.028, 0.052),   # front underside
        ( 0.140, 0.052),   # rear underside
        ( 0.172, 0.115),   # rear slope up to anvil
        ( 0.172, 0.155),   # anvil back edge
        ( 0.105, 0.155),   # anvil front step
        ( 0.088, 0.195),   # rear jaw curved outer back
        ( 0.068, 0.228),   # rear jaw top curve
        ( 0.020, 0.238),   # rear jaw top flat
        ( 0.014, 0.238),   # jaw clamping top edge
        ( 0.014, 0.180),   # jaw clamping face down
        ( 0.036, 0.165),   # throat curve
        ( 0.036, 0.120),   # throat bottom
        (-0.028, 0.120),   # slide guide front
    ]
    make_profile_extrude("Vise_FixedRearBody", rear_profile, 0.118, (0.045, 0.0, 0.0), m_cast, bevel=0.006)

    # Flat Anvil Pad plate on top of rear body
    make_bevel_box("Vise_AnvilPad", (0.088, 0.082, 0.014), (0.165, 0.0, 0.158), m_steel, bevel=0.003)

    # Fixed Rear Steel Jaw Insert Plate (bolted to inner face)
    make_bevel_box("Vise_RearJawPlate", (0.016, 0.126, 0.058), (0.054, 0.0, 0.208), m_dark, bevel=0.003)

    # Rear Horizontal Sliding Rail Beam extending out the back (+X)
    make_bevel_box("Vise_SlideBeam", (0.240, 0.064, 0.052), (0.145, 0.0, 0.095), m_cast, bevel=0.005)
    make_bevel_box("Vise_SlideBeamCap", (0.016, 0.068, 0.056), (0.265, 0.0, 0.095), m_rust, bevel=0.004)

    export_glb("SM_Station_Vise.glb")


def build_front_jaw():
    """
    SM_Vise_FrontJaw.glb — Movable Front Jaw + Heavy Beveled Jaw Block + T-Handle Screw!
    Pivot at local (0,0,0) which Unity places at ViseFrontJawPivot (-0.148, 0.200, 0) -> Blender (-0.148, 0, 0.200).
    """
    clear_scene()
    m_cast, m_rust, m_steel, m_dark = build_vise_materials()

    # 1. Curved Front Jaw Body (matches left half of VISE Front/Side view!)
    front_profile = [
        (-0.032, -0.105),  # spindle collar bottom
        ( 0.138, -0.105),  # bottom slide foot
        ( 0.138, -0.055),  # throat inner bottom
        ( 0.112, -0.025),  # throat curve
        ( 0.135, -0.018),  # inner clamping base
        ( 0.135,  0.038),  # inner clamping top
        ( 0.105,  0.038),  # top flat
        ( 0.055,  0.028),  # curved outer jaw shoulder
        ( 0.008, -0.015),  # outer curve down
        (-0.032, -0.045),  # spindle collar top
    ]
    make_profile_extrude("FrontJaw_CurvedHousing", front_profile, 0.116, (0.0, 0.0, 0.0), m_cast, bevel=0.006)

    # 2. Iconic Heavy Beveled Rectangular Front Jaw Face Block (18x14x6 proportion with 45° chamfered corners & central hole!)
    make_bevel_box("FrontJaw_SteelPlate", (0.024, 0.128, 0.060), (0.142, 0.0, 0.008), m_dark, bevel=0.004)
    # Countersunk central bolt recess on the outer jaw face (matches FRONT JAW orthographic plate!)
    make_cyl("FrontJaw_CenterBoltRecess", 0.013, 0.013, 0.018, (0.146, 0.0, 0.008), m_steel, segs=14, rot=(0, math.pi / 2, 0), bevel=0.002)

    # 3. Lead Screw Spindle Hub + Vertical T-Bar Handle on left (-X)
    make_cyl("Spindle_Collar", 0.024, 0.024, 0.038, (-0.042, 0.0, -0.075), m_steel, segs=18, rot=(0, math.pi / 2, 0), bevel=0.003)
    make_cyl("Spindle_HandleHead", 0.018, 0.018, 0.028, (-0.068, 0.0, -0.075), m_rust, segs=16, rot=(0, math.pi / 2, 0), bevel=0.003)
    make_cyl("Spindle_TBar", 0.007, 0.007, 0.135, (-0.068, 0.0, -0.105), m_steel, segs=12, bevel=0.002)
    make_cyl("Spindle_TBarCapTop", 0.011, 0.011, 0.012, (-0.068, 0.0, -0.038), m_steel, segs=12, bevel=0.002)
    make_cyl("Spindle_TBarCapBot", 0.011, 0.011, 0.012, (-0.068, 0.0, -0.172), m_steel, segs=12, bevel=0.002)

    export_glb("SM_Vise_FrontJaw.glb")


def build_groove_knife():
    """
    SM_Tool_GrooveKnife.glb — Ergonomic walnut sloyd/groove knife matching GROOVE KNIFE sheet:
    - Pivot right at blade tip (0,0,0) so WorkStation.cs pivots & tilts cleanly on the cedar groove!
    - Swept-up flat-spine steel blade + tapered copper ferrule + swollen pear-shaped walnut wood handle.
    """
    clear_scene()
    m_wood = make_stylized_mat("Mat_KnifeWalnut", (0.48, 0.29, 0.16, 1.0), "T_Station1_Walnut.png", "T_BenchWood_Normal.png", metallic=0.0, roughness=0.52)
    m_copper = make_stylized_mat("Mat_KnifeCopper", (0.76, 0.42, 0.24, 1.0), None, None, metallic=0.86, roughness=0.30)
    m_blade = make_stylized_mat("Mat_KnifeBlade", (0.80, 0.83, 0.86, 1.0), None, None, metallic=0.92, roughness=0.20)

    # Blade extending from tip (0,0,0) back along +X to +0.078m (tilted slightly for carving ergonomic angle)
    blade_pts = [
        (0.000,  0.000),  # sharp swept tip
        (0.018,  0.004),  # straight spine
        (0.078,  0.006),  # spine at ferrule
        (0.078, -0.009),  # heel at ferrule
        (0.032, -0.009),  # flat belly
        (0.012, -0.006),  # swept curve to tip
    ]
    make_profile_extrude("Knife_Blade", blade_pts, 0.0032, (0.0, 0.0, 0.0), m_blade, bevel=0.0008)

    # Tapered Copper Ferrule along +X (0.076 -> 0.098)
    ferrule_prof = [
        (0.0085, 0.076),
        (0.0105, 0.086),
        (0.0122, 0.098),
    ]
    make_lathe("Knife_CopperFerrule", ferrule_prof, (0, 0, 0), m_copper, segs=22, rot=(0, math.pi / 2, 0))

    # Ergonomic Swollen Walnut Handle (0.096 -> 0.215) matching Front/Side/Top views!
    handle_prof = [
        (0.0118, 0.096),  # neck at ferrule
        (0.0148, 0.112),  # front swell
        (0.0142, 0.132),  # subtle finger waist
        (0.0168, 0.168),  # palm belly
        (0.0155, 0.196),  # rear taper
        (0.0115, 0.210),  # pommel bevel
        (0.0040, 0.216),  # rounded butt cap
    ]
    make_lathe("Knife_WalnutHandle", handle_prof, (0, 0, 0), m_wood, segs=24, rot=(0, math.pi / 2, 0))

    export_glb("SM_Tool_GrooveKnife.glb")


def build_gloved_hand(filename, for_knife_grip=True):
    """
    SM_Tool_KnifeGloveHand.glb & SM_WorkerGloveHand.glb — Chunky brown leather work glove matching GLOVED HAND sheet:
    - 4 articulated curled fingers wrapping handle + extended forward thumb + leather palm + flared stitched wrist cuff + skin stub!
    """
    clear_scene()
    m_leather = make_stylized_mat("Mat_GloveLeather", (0.42, 0.26, 0.15, 1.0), "T_Station1_Leather.png", "T_Glove_Normal.png", metallic=0.0, roughness=0.66)
    m_cuff = make_stylized_mat("Mat_GloveCuffDark", (0.34, 0.21, 0.12, 1.0), "T_Station1_Leather.png", None, metallic=0.0, roughness=0.70)
    m_skin = make_stylized_mat("Mat_WristSkin", (0.82, 0.60, 0.49, 1.0), None, None, metallic=0.0, roughness=0.58)

    # Offset so in Focus Mode the hand wraps snugly around the knife handle at X=0.11..0.20
    ox = 0.142 if for_knife_grip else 0.0
    oy = 0.004 if for_knife_grip else 0.0
    oz = -0.008 if for_knife_grip else 0.0

    # 1. Chunky Palm / Metacarpal Core + Knuckle Ridge
    make_bevel_box("Glove_Palm", (0.088, 0.044, 0.078), (ox + 0.020, oy + 0.022, oz + 0.004), m_leather, bevel=0.014, segs=3)
    make_bevel_box("Glove_KnucklePad", (0.086, 0.030, 0.026), (ox + 0.012, oy + 0.018, oz + 0.034), m_leather, bevel=0.009, segs=2)

    # 2. Four Curled Fingers (Index, Middle, Ring, Pinky) wrapping tightly around the handle
    finger_specs = [
        (-0.028, 0.0115, 1.00),  # Index (closest to copper ferrule)
        (-0.006, 0.0120, 1.04),  # Middle
        ( 0.016, 0.0112, 0.98),  # Ring
        ( 0.036, 0.0098, 0.86),  # Pinky
    ]
    for i, (fx, r, scale) in enumerate(finger_specs):
        x = ox + fx
        p_knuckle = (x, oy + 0.018, oz + 0.032 * scale)
        p_mid     = (x, oy - 0.020, oz + 0.026 * scale)
        p_tip     = (x, oy - 0.026, oz - 0.012 * scale)
        p_curl    = (x, oy - 0.002, oz - 0.022 * scale)
        make_capsule_segment(f"Finger{i}_Prox", p_knuckle, p_mid, r * 1.05, r * 0.96, m_leather)
        make_capsule_segment(f"Finger{i}_Mid",  p_mid, p_tip, r * 0.96, r * 0.88, m_leather)
        make_capsule_segment(f"Finger{i}_Dist", p_tip, p_curl, r * 0.88, r * 0.78, m_leather)

    # 3. Extended Forward Thumb pressing along the top/spine toward the blade (matches FRONT view!)
    t0 = (ox + 0.025, oy + 0.008, oz + 0.026)
    t1 = (ox - 0.018, oy - 0.010, oz + 0.036)
    t2 = (ox - 0.056, oy - 0.012, oz + 0.028)
    make_capsule_segment("Thumb_Base", t0, t1, 0.015, 0.013, m_leather)
    make_capsule_segment("Thumb_Tip",  t1, t2, 0.013, 0.0105, m_leather)

    # 4. Flared Stitched Leather Wrist Cuff + Forearm Skin Stub (right side of GLOVED HAND sheet!)
    make_cyl("Glove_WristCuff", 0.034, 0.042, 0.048, (ox + 0.082, oy + 0.020, oz + 0.002), m_cuff, segs=18, rot=(0, math.pi / 2, 0), bevel=0.004)
    make_cyl("Glove_CuffRim", 0.043, 0.043, 0.010, (ox + 0.104, oy + 0.020, oz + 0.002), m_leather, segs=18, rot=(0, math.pi / 2, 0), bevel=0.002)
    make_cyl("Wrist_SkinStub", 0.030, 0.031, 0.036, (ox + 0.122, oy + 0.020, oz + 0.002), m_skin, segs=16, rot=(0, math.pi / 2, 0), bevel=0.002)

    export_glb(filename)


def render_verification_sheet():
    """Renders a clean side-by-side preview of all 4 exported GLBs in EEVEE so we can visually inspect them!"""
    clear_scene()
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_EEVEE'
    scene.render.resolution_x = 1280
    scene.render.resolution_y = 640
    scene.render.filepath = PREVIEW_IMG

    # World moody neutral grey-blue background
    world = bpy.data.worlds.new("PreviewWorld")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    bg.inputs["Color"].default_value = (0.14, 0.16, 0.18, 1.0)
    bg.inputs["Strength"].default_value = 0.9

    def import_and_place(glb_name, loc, rot=(0, 0, 0), scale=1.0):
        bpy.ops.import_scene.gltf(filepath=os.path.join(MODELS_DIR, glb_name))
        roots = [o for o in bpy.context.selected_objects if o.parent is None]
        empty = bpy.data.objects.new("Holder_" + glb_name, None)
        bpy.context.collection.objects.link(empty)
        empty.location = loc
        empty.rotation_euler = rot
        empty.scale = (scale, scale, scale)
        for r in roots:
            r.parent = empty
        return empty

    # Left: Assembled Vise + Front Jaw cleanly framed (centered at X=-0.42 so T-bar is 100% visible!)
    import_and_place("SM_Station_Vise.glb", (-0.42, 0.0, 0.0), (0, 0, math.radians(-8)))
    import_and_place("SM_Vise_FrontJaw.glb", (-0.42 - 0.148 * math.cos(math.radians(-8)), -0.148 * math.sin(math.radians(-8)), 0.200), (0, 0, math.radians(-8)))
    # Center: Groove Knife
    import_and_place("SM_Tool_GrooveKnife.glb", (0.04, 0.0, 0.13), (0, math.radians(-10), 0), 1.25)
    # Right: Gloved Hand holding Groove Knife
    import_and_place("SM_Tool_GrooveKnife.glb", (0.36, 0.0, 0.13), (0, math.radians(-18), 0), 1.25)
    import_and_place("SM_Tool_KnifeGloveHand.glb", (0.36, 0.0, 0.13), (0, math.radians(-18), 0), 1.25)

    # Warm key + cool rim lights
    k_data = bpy.data.lights.new("KeyLight", type='AREA')
    k_data.energy = 160.0
    k_data.color = (1.0, 0.90, 0.78)
    k_data.size = 1.4
    k_obj = bpy.data.objects.new("KeyLight", k_data)
    bpy.context.collection.objects.link(k_obj)
    k_obj.location = (-0.3, -1.6, 1.2)
    k_obj.rotation_euler = (math.radians(55), 0, math.radians(-12))

    r_data = bpy.data.lights.new("RimLight", type='AREA')
    r_data.energy = 100.0
    r_data.color = (0.72, 0.88, 0.98)
    r_data.size = 1.6
    r_obj = bpy.data.objects.new("RimLight", r_data)
    bpy.context.collection.objects.link(r_obj)
    r_obj.location = (0.8, 1.3, 0.9)
    r_obj.rotation_euler = (math.radians(125), 0, math.radians(150))

    cam_data = bpy.data.cameras.new("PreviewCam")
    cam_data.lens = 45.0
    cam_obj = bpy.data.objects.new("PreviewCam", cam_data)
    bpy.context.collection.objects.link(cam_obj)
    cam_obj.location = (0.00, -1.75, 0.22)
    cam_obj.rotation_euler = (math.radians(86), 0, 0)
    scene.camera = cam_obj

    bpy.ops.render.render(write_still=True)
    print(f"[PREVIEW] Rendered -> {PREVIEW_IMG}")


def main():
    generate_station1_clean_textures()
    build_station_vise()
    build_front_jaw()
    build_groove_knife()
    build_gloved_hand("SM_Tool_KnifeGloveHand.glb", for_knife_grip=True)
    build_gloved_hand("SM_WorkerGloveHand.glb", for_knife_grip=False)
    render_verification_sheet()
    print("[STATION1_HERO] All 4 Station 1 Hero Kit GLBs exported and previewed!")


if __name__ == "__main__":
    main()
