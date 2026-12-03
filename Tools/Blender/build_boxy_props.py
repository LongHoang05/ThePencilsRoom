import os
import math
import bpy
import bmesh
from mathutils import Vector

MODELS_DIR = r"e:\01_Downloads\Downloads\Thử làm game bằng AI\TangleUntangler\Assets\Art\Models"
TEX_DIR = r"e:\01_Downloads\Downloads\Thử làm game bằng AI\TangleUntangler\Assets\Art\Textures"


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def make_pbr_mat(name, base_tex=None, nrm_tex=None, color=(0.5, 0.5, 0.5, 1.0), metallic=0.0, roughness=0.75, emission=None):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = nt.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = color
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Roughness"].default_value = roughness

    if emission is not None and "Emission Color" in bsdf.inputs:
        bsdf.inputs["Emission Color"].default_value = emission
        bsdf.inputs["Emission Strength"].default_value = 2.5

    if base_tex:
        p = os.path.join(TEX_DIR, base_tex)
        if os.path.exists(p):
            tex = nt.nodes.new("ShaderNodeTexImage")
            tex.image = bpy.data.images.load(p, check_existing=True)
            nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])

    if nrm_tex:
        p = os.path.join(TEX_DIR, nrm_tex)
        if os.path.exists(p):
            tex = nt.nodes.new("ShaderNodeTexImage")
            tex.image = bpy.data.images.load(p, check_existing=True)
            tex.image.colorspace_settings.name = 'Non-Color'
            nrm = nt.nodes.new("ShaderNodeNormalMap")
            nrm.inputs["Strength"].default_value = 0.85
            nt.links.new(tex.outputs["Color"], nrm.inputs["Color"])
            nt.links.new(nrm.outputs["Normal"], bsdf.inputs["Normal"])
    return mat


def add_beveled_box(name, size, loc, mat, bevel=0.012, segs=2, rot=(0, 0, 0)):
    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=size, verts=bm.verts)
    if bevel > 0.0:
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=bevel, segments=segs, affect='EDGES', clamp_overlap=True)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.location = loc
    obj.rotation_euler = rot
    obj.data.materials.append(mat)
    # Clean box UV projection
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.cube_project(cube_size=1.0)
    bpy.ops.object.mode_set(mode='OBJECT')
    obj.select_set(False)
    for p in obj.data.polygons:
        p.use_smooth = True
    return obj


def add_cylinder(name, radius, depth, loc, mat, segs=16, rot=(0, 0, 0)):
    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=segs, radius1=radius, radius2=radius, depth=depth)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.location = loc
    obj.rotation_euler = rot
    obj.data.materials.append(mat)
    for p in obj.data.polygons:
        p.use_smooth = True
    return obj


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


def build_kiln_and_door():
    # 1. Stylized Masonry Brick Kiln Body (matches reference image! Pivot at floor center Z=0)
    clear_scene()
    m_brick = make_pbr_mat("Mat_KilnBrick", "T_KilnBrick_Base.png", "T_KilnBrick_Normal.png", (0.65, 0.42, 0.32, 1), 0.0, 0.88)
    m_iron = make_pbr_mat("Mat_KilnIron", "T_RustyIron_Base.png", "T_RustyIron_Normal.png", (0.25, 0.24, 0.23, 1), 0.65, 0.62)
    m_dark = make_pbr_mat("Mat_KilnInterior", None, None, (0.06, 0.05, 0.05, 1), 0.0, 0.95)
    m_ember = make_pbr_mat("Mat_Embers", None, None, (0.95, 0.35, 0.08, 1), 0.0, 0.8, emission=(1.0, 0.34, 0.08, 1.0))

    # Main masonry tower (W=0.84m, D=0.68m, H=1.48m — Blender Z-up -> Unity Y-up!)
    add_beveled_box("Kiln_Plinth", (0.90, 0.74, 0.14), (0, 0, 0.07), m_iron, 0.015)
    add_beveled_box("Kiln_BrickBody", (0.82, 0.64, 1.28), (0, 0, 0.78), m_brick, 0.018)
    add_beveled_box("Kiln_TopCap", (0.88, 0.70, 0.10), (0, 0, 1.46), m_iron, 0.014)

    # Corner vertical iron straps + rivets (chunky stylized silhouette!)
    for sx in (-0.41, 0.41):
        for sy in (-0.32, 0.32):
            add_beveled_box(f"CornerStrap_{sx}_{sy}", (0.06, 0.06, 1.32), (sx, sy, 0.78), m_iron, 0.008)

    # Heavy cast-iron front door frame (facing -Y in Blender -> -Z in Unity)
    add_beveled_box("DoorFrame_Top", (0.50, 0.08, 0.06), (0.04, -0.33, 1.22), m_iron, 0.008)
    add_beveled_box("DoorFrame_Bot", (0.50, 0.08, 0.06), (0.04, -0.33, 0.76), m_iron, 0.008)
    add_beveled_box("DoorFrame_L", (0.06, 0.08, 0.46), (-0.18, -0.33, 0.99), m_iron, 0.008)
    add_beveled_box("DoorFrame_R", (0.06, 0.08, 0.46), (0.26, -0.33, 0.99), m_iron, 0.008)
    add_beveled_box("Kiln_ChamberDark", (0.38, 0.32, 0.38), (0.04, -0.14, 0.99), m_dark, 0.005)
    add_beveled_box("Kiln_EmberBed", (0.34, 0.24, 0.04), (0.04, -0.14, 0.82), m_ember, 0.005)

    # Lower firewood/ash alcove (matches reference!)
    add_beveled_box("LowerAlcove", (0.46, 0.18, 0.30), (0.0, -0.26, 0.30), m_dark, 0.008)
    add_beveled_box("LowerLintle", (0.54, 0.08, 0.06), (0.0, -0.33, 0.47), m_iron, 0.008)

    # Side dial bezel (left of door at x=-0.265, z=1.04)
    add_cylinder("TempDialBezel", 0.068, 0.04, (-0.265, -0.33, 1.04), m_iron, 18, (math.pi / 2, 0, 0))
    # Chimney collar on top
    add_cylinder("FlueCollar", 0.13, 0.18, (0, 0.04, 1.58), m_iron, 18)
    export_glb("SM_Station_LeadKiln.glb")

    # 2. Separate Riveted Cast-Iron Kiln Door (pivoted at right hinge 0,0,0 -> extends left to -0.38)
    clear_scene()
    m_iron = make_pbr_mat("Mat_KilnDoorIron", "T_RustyIron_Base.png", "T_RustyIron_Normal.png", (0.30, 0.28, 0.27, 1), 0.72, 0.56)
    m_handle = make_pbr_mat("Mat_KilnHandle", "T_BrushedSteel_Base.png", None, (0.45, 0.42, 0.38, 1), 0.80, 0.42)
    add_beveled_box("DoorPlate", (0.38, 0.045, 0.40), (-0.19, 0.0, 0.0), m_iron, 0.010)
    add_beveled_box("DoorInnerPanel", (0.28, 0.025, 0.28), (-0.19, -0.022, 0.0), m_iron, 0.008)
    add_beveled_box("DoorHandle", (0.04, 0.055, 0.14), (-0.33, -0.04, 0.0), m_handle, 0.006)
    for rx in (-0.04, -0.34):
        for rz in (-0.15, 0.15):
            add_cylinder(f"Rivet_{rx}_{rz}", 0.012, 0.02, (rx, -0.026, rz), m_handle, 8, (math.pi / 2, 0, 0))
    export_glb("SM_Kiln_Door.glb")


def build_breaker_box():
    """Chunky rusty wall breaker box matching reference image (mounted on West wall facing +X)."""
    clear_scene()
    m_rust = make_pbr_mat("Mat_BreakerRust", "T_RustyIron_Base.png", "T_RustyIron_Normal.png", (0.38, 0.28, 0.24, 1), 0.65, 0.64)
    m_steel = make_pbr_mat("Mat_BreakerSteel", "T_BrushedSteel_Base.png", "T_BrushedSteel_Normal.png", (0.50, 0.52, 0.54, 1), 0.80, 0.45)
    m_red = make_pbr_mat("Mat_BreakerGrip", None, None, (0.58, 0.14, 0.11, 1), 0.10, 0.50)

    add_beveled_box("BreakerBody", (0.22, 0.48, 0.64), (0.11, 0, 0.32), m_rust, 0.014)
    add_beveled_box("BreakerDoor", (0.05, 0.42, 0.56), (0.23, 0, 0.32), m_rust, 0.010)
    add_beveled_box("SwitchSlot", (0.04, 0.09, 0.26), (0.26, 0.04, 0.34), m_steel, 0.006)
    # Chunky lever arm angled upward
    add_beveled_box("LeverArm", (0.16, 0.038, 0.038), (0.33, 0.04, 0.40), m_steel, 0.006, rot=(0, -0.45, 0))
    add_cylinder("LeverHandle", 0.026, 0.11, (0.40, 0.04, 0.44), m_red, 12, (math.pi / 2, 0, 0))
    add_beveled_box("NamePlate", (0.02, 0.22, 0.08), (0.26, 0, 0.52), m_steel, 0.004)
    export_glb("SM_Wall_BreakerBox.glb")


def build_supply_crate(filename, wood_or_metal="wood", label_col=(0.82, 0.68, 0.25, 1.0), sealed_tape=False):
    clear_scene()
    if wood_or_metal == "wood":
        m_main = make_pbr_mat("Mat_CrateWood", "T_BenchWood_Base.png", "T_BenchWood_Normal.png", (0.65, 0.48, 0.34, 1), 0.0, 0.78)
    else:
        m_main = make_pbr_mat("Mat_CrateMetal", "T_RustyIron_Base.png", "T_RustyIron_Normal.png", (0.32, 0.34, 0.36, 1), 0.62, 0.62)
    m_trim = make_pbr_mat("Mat_CrateTrim", "T_RustyIron_Base.png", None, (0.22, 0.22, 0.23, 1), 0.70, 0.55)
    m_tag = make_pbr_mat("Mat_CrateTag", None, None, label_col, 0.05, 0.55)

    # Base cube + corner framing beams (pivot cleanly at floor center Z=0)
    add_beveled_box("CrateCore", (0.76, 0.76, 0.76), (0, 0, 0.40), m_main, 0.014)
    add_beveled_box("CrateSkidL", (0.10, 0.78, 0.05), (-0.30, 0, 0.025), m_trim, 0.006)
    add_beveled_box("CrateSkidR", (0.10, 0.78, 0.05), (0.30, 0, 0.025), m_trim, 0.006)
    for sx in (-0.37, 0.37):
        for sy in (-0.37, 0.37):
            add_beveled_box(f"Corner_{sx}_{sy}", (0.07, 0.07, 0.80), (sx, sy, 0.42), m_trim, 0.008)
    add_beveled_box("TopRim", (0.82, 0.82, 0.06), (0, 0, 0.80), m_trim, 0.010)
    add_beveled_box("FrontPlaque", (0.36, 0.03, 0.14), (0, -0.39, 0.52), m_tag, 0.004)

    if sealed_tape:
        m_black = make_pbr_mat("Mat_BlackTape", None, None, (0.07, 0.07, 0.08, 1), 0.0, 0.40)
        add_beveled_box("SealStrapA", (0.84, 0.09, 0.84), (0, 0, 0.42), m_black, 0.003)
        add_beveled_box("SealStrapB", (0.09, 0.84, 0.84), (0, 0, 0.42), m_black, 0.003)

    export_glb(filename)


def main():
    build_kiln_and_door()
    build_breaker_box()
    build_supply_crate("SM_Supply_WoodCrate.glb", "wood", (0.84, 0.62, 0.32, 1.0))
    build_supply_crate("SM_Supply_GraphiteCrate.glb", "metal", (0.28, 0.30, 0.34, 1.0))
    build_supply_crate("SM_Supply_FerruleBox.glb", "wood", (0.88, 0.72, 0.24, 1.0))
    build_supply_crate("SM_Box07_Sealed.glb", "metal", (0.76, 0.18, 0.16, 1.0), sealed_tape=True)
    print("[BOXY_PROPS] All stylized boxy props exported cleanly.")


if __name__ == "__main__":
    main()
