import os
import math
import bpy
import bmesh

OUT_BLEND = r"e:\01_Downloads\Downloads\Thử làm game bằng AI\TangleUntangler\Tools\Blender\Station1_HeroKit_Template.blend"
TEX_DIR = r"e:\01_Downloads\Downloads\Thử làm game bằng AI\TangleUntangler\Assets\Art\Textures"


def make_mat(name, tex_name=None, color=(0.5, 0.5, 0.5, 1.0), metallic=0.0, roughness=0.7):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = color
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Roughness"].default_value = roughness
    if tex_name:
        p = os.path.join(TEX_DIR, tex_name)
        if os.path.exists(p):
            img_node = mat.node_tree.nodes.new("ShaderNodeTexImage")
            img_node.image = bpy.data.images.load(p, check_existing=True)
            mat.node_tree.links.new(img_node.outputs["Color"], bsdf.inputs["Base Color"])
    return mat


def make_col(name):
    col = bpy.data.collections.new(name)
    bpy.context.scene.collection.children.link(col)
    return col


def add_box(col, name, size, loc, mat, bevel=0.006, wire=False):
    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=size, verts=bm.verts)
    if bevel > 0:
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=bevel, segments=2, affect='EDGES', clamp_overlap=True)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    col.objects.link(obj)
    obj.location = loc
    if mat:
        obj.data.materials.append(mat)
    if wire:
        obj.display_type = 'WIRE'
    return obj


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)

    m_bench = make_mat("REF_BenchWood", "T_BenchWood_Base.png", (0.52, 0.38, 0.25, 1), 0.0, 0.78)
    m_cedar = make_mat("REF_CedarBillet", "T_CedarWood_Base.png", (0.85, 0.62, 0.40, 1), 0.0, 0.68)
    m_iron = make_mat("HERO_CastIronRust", "T_RustyIron_Base.png", (0.28, 0.22, 0.20, 1), 0.72, 0.58)
    m_steel = make_mat("HERO_BladeSteel", "T_BrushedSteel_Base.png", (0.72, 0.74, 0.76, 1), 0.90, 0.30)
    m_glove = make_mat("HERO_LeatherGlove", "T_Glove_Base.png", (0.36, 0.24, 0.16, 1), 0.0, 0.75)

    # 00: Reference Bench Surface (Z=0) + Exact Cedar Billet (Unity SlotAnchor = (0.045, 0.175, 0) -> Blender (0.045, 0, 0.175))
    c_ref = make_col("00_REF_SCALE_DO_NOT_EXPORT")
    add_box(c_ref, "REF_WorkbenchTop_Z0", (1.60, 0.95, 0.06), (0, 0, -0.03), m_bench, 0.008)
    add_box(c_ref, "REF_CedarBillet_1to1", (0.30, 0.024, 0.032), (0.045, 0.0, 0.175), m_cedar, 0.002)

    # Warm Amber Desk Lamp + Preview Camera matching Focus Mode
    light_data = bpy.data.lights.new("REF_WarmDeskLamp", type='SPOT')
    light_data.energy = 60.0
    light_data.color = (1.0, 0.72, 0.35)
    light_obj = bpy.data.objects.new("REF_WarmDeskLamp", light_data)
    c_ref.objects.link(light_obj)
    light_obj.location = (0.42, -0.14, 0.62)
    light_obj.rotation_euler = (math.radians(28), math.radians(34), 0)

    cam_data = bpy.data.cameras.new("REF_FocusModeCam")
    cam_data.lens = 42.0
    cam_obj = bpy.data.objects.new("REF_FocusModeCam", cam_data)
    c_ref.objects.link(cam_obj)
    cam_obj.location = (0.04, -0.34, 0.20)
    cam_obj.rotation_euler = (math.radians(84), 0, 0)
    bpy.context.scene.camera = cam_obj

    # 01: SM_Station_Vise (Pivot at 0,0,0 -> export Selected to SM_Station_Vise.glb)
    c_vise = make_col("01_SM_Station_Vise")
    add_box(c_vise, "Vise_BasePlate_Blockout", (0.38, 0.22, 0.04), (0.0, 0.0, 0.02), m_iron, 0.008)
    add_box(c_vise, "Vise_BodyColumn_Blockout", (0.28, 0.16, 0.12), (0.0, 0.02, 0.10), m_iron, 0.010)
    add_box(c_vise, "Vise_FixedBackJaw_Blockout", (0.32, 0.045, 0.09), (0.045, 0.040, 0.175), m_iron, 0.008)

    # 02: SM_Vise_FrontJaw (Pivot at (-0.148, 0, 0.200) matching ViseFrontJawPivot in Unity!)
    c_jaw = make_col("02_SM_Vise_FrontJaw")
    jaw_pivot = bpy.data.objects.new("PIVOT_ViseFrontJaw", None)
    c_jaw.objects.link(jaw_pivot)
    jaw_pivot.location = (-0.148, 0.0, 0.200)
    jaw = add_box(c_jaw, "Vise_FrontJaw_Blockout", (0.30, 0.045, 0.085), (0.193, -0.040, -0.025), m_iron, 0.008)
    jaw.parent = jaw_pivot

    # 03: SM_Tool_GrooveKnife (Pivot at tip (0.045, -0.019, 0.168) matching ViseChiselTipPivot!)
    c_knife = make_col("03_SM_Tool_GrooveKnife")
    knife_pivot = bpy.data.objects.new("PIVOT_GrooveKnifeTip", None)
    c_knife.objects.link(knife_pivot)
    knife_pivot.location = (0.045, -0.019, 0.168)
    blade = add_box(c_knife, "Knife_VBlade_Blockout", (0.014, 0.004, 0.075), (0.0, -0.025, 0.032), m_steel, 0.001)
    blade.rotation_euler = (math.radians(-35), 0, 0)
    blade.parent = knife_pivot
    handle = add_box(c_knife, "Knife_WoodHandle_Blockout", (0.028, 0.028, 0.125), (0.0, -0.080, 0.105), m_bench, 0.008)
    handle.rotation_euler = (math.radians(-35), 0, 0)
    handle.parent = knife_pivot

    # 04: SM_Tool_KnifeGloveHand (Guide volume wrapped around knife handle)
    c_hand = make_col("04_SM_Tool_KnifeGloveHand")
    hand = add_box(c_hand, "GloveHand_Blockout_ReplaceMe", (0.095, 0.11, 0.14), (0.065, -0.10, 0.11), m_glove, 0.018, wire=True)
    hand.parent = knife_pivot

    bpy.ops.wm.save_as_mainfile(filepath=OUT_BLEND)
    print(f"[TEMPLATE] Saved 1:1 Station 1 Hero Kit template -> {OUT_BLEND}")


if __name__ == "__main__":
    main()
