import bpy
import math
import os
from pathlib import Path
from mathutils import Vector

BASE = Path("/home/vlad/Selly_hackathon/harta_nib/The-Beach-Please-Experience/Assets/Models/Supermarket")
FBX_DIR = BASE / "FBX"
PREVIEW_DIR = Path("/home/vlad/Selly_hackathon/harta_nib/Previews/supermarket")
for p in (BASE, FBX_DIR, PREVIEW_DIR):
    p.mkdir(parents=True, exist_ok=True)

# ----------------------------------------------------------------------------
# Scene setup
# ----------------------------------------------------------------------------
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.unit_settings.system = "METRIC"
scene.unit_settings.scale_length = 1.0
scene.render.engine = "BLENDER_WORKBENCH"
scene.render.resolution_x = 1400
scene.render.resolution_y = 1000
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = "PNG"
scene.render.film_transparent = False

try:
    scene.display.shading.light = "STUDIO"
    scene.display.shading.color_type = "MATERIAL"
    scene.display.shading.show_shadows = True
    scene.display.shading.show_cavity = True
    scene.display.shading.cavity_type = "BOTH"
except Exception:
    pass

world = bpy.data.worlds.new("World")
scene.world = world
world.use_nodes = True
bg = world.node_tree.nodes.get("Background")
if bg:
    bg.inputs[0].default_value = (0.035, 0.04, 0.05, 1.0)
    bg.inputs[1].default_value = 1.0


def new_collection(name):
    coll = bpy.data.collections.new(name)
    scene.collection.children.link(coll)
    return coll


kit_coll = new_collection("SM_Kit")
show_coll = new_collection("SM_Showcase")
prod_coll = new_collection("SM_Showcase_Products")
prop_coll = new_collection("SM_Showcase_Props")


def link_obj(obj, coll):
    for c in list(obj.users_collection):
        c.objects.unlink(obj)
    coll.objects.link(obj)
    return obj


def apply_transform(obj):
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    obj.select_set(False)
    return obj


def mat(name, base, metallic=0.0, roughness=0.5, emission=None, strength=0.0, alpha=1.0):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    m.diffuse_color = (*base, alpha)
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = (*base, 1.0)
        bsdf.inputs["Metallic"].default_value = metallic
        bsdf.inputs["Roughness"].default_value = roughness
        if emission is not None:
            bsdf.inputs["Emission Color"].default_value = (*emission, 1.0)
            bsdf.inputs["Emission Strength"].default_value = strength
    return m


M = {}
M["concrete"] = mat("SM_Concrete", (0.42, 0.42, 0.40), 0.0, 0.38)
M["concrete_dark"] = mat("SM_ConcreteDark", (0.24, 0.24, 0.23), 0.0, 0.55)
M["metal_white"] = mat("SM_MetalWhite", (0.72, 0.73, 0.75), 0.9, 0.34)
M["metal_black"] = mat("SM_MetalBlack", (0.018, 0.018, 0.020), 0.85, 0.42)
M["metal_silver"] = mat("SM_MetalSilver", (0.55, 0.57, 0.60), 0.95, 0.28)
M["wood"] = mat("SM_Wood", (0.42, 0.25, 0.13), 0.0, 0.48)
M["wood_light"] = mat("SM_WoodLight", (0.62, 0.42, 0.24), 0.0, 0.42)
M["glass"] = mat("SM_Glass", (0.62, 0.80, 0.84), 0.0, 0.06, alpha=0.22)
M["white"] = mat("SM_White", (0.82, 0.82, 0.79), 0.0, 0.55)
M["offwhite"] = mat("SM_OffWhite", (0.66, 0.66, 0.62), 0.0, 0.62)
M["yellow"] = mat("SM_Yellow", (0.95, 0.72, 0.035), 0.0, 0.45)
M["blue"] = mat("SM_Blue", (0.025, 0.18, 0.62), 0.0, 0.42)
M["red"] = mat("SM_Red", (0.62, 0.025, 0.035), 0.0, 0.45)
M["emissive_white"] = mat("SM_EmissiveWhite", (0.75, 0.78, 0.80), 0.0, 0.2, (1.0, 1.0, 1.0), 6.0)
M["emissive_yellow"] = mat("SM_EmissiveYellow", (0.8, 0.65, 0.2), 0.0, 0.2, (1.0, 0.78, 0.2), 5.0)
M["emissive_blue"] = mat("SM_EmissiveBlue", (0.05, 0.18, 0.6), 0.0, 0.2, (0.08, 0.35, 1.0), 4.0)

# Product variants: body / label
PRODUCT_MATS = [
    ("SM_ProductBlue", mat("SM_ProductBlue", (0.045, 0.22, 0.62), 0.0, 0.42), mat("SM_ProductBlueLabel", M["white"].diffuse_color[:3], 0.0, 0.6)),
    ("SM_ProductRed", mat("SM_ProductRed", (0.62, 0.035, 0.045), 0.0, 0.42), mat("SM_ProductRedLabel", M["white"].diffuse_color[:3], 0.0, 0.6)),
    ("SM_ProductYellow", mat("SM_ProductYellow", (0.92, 0.65, 0.035), 0.0, 0.42), mat("SM_ProductYellowLabel", M["white"].diffuse_color[:3], 0.0, 0.6)),
    ("SM_ProductGreen", mat("SM_ProductGreen", (0.045, 0.42, 0.22), 0.0, 0.42), mat("SM_ProductGreenLabel", M["white"].diffuse_color[:3], 0.0, 0.6)),
    ("SM_ProductPink", mat("SM_ProductPink", (0.62, 0.075, 0.32), 0.0, 0.42), mat("SM_ProductPinkLabel", M["white"].diffuse_color[:3], 0.0, 0.6)),
    ("SM_ProductGrey", mat("SM_ProductGrey", (0.34, 0.35, 0.36), 0.0, 0.5), mat("SM_ProductGreyLabel", M["white"].diffuse_color[:3], 0.0, 0.6)),
]


def box(name, size, loc, material, coll, rot=(0.0, 0.0, 0.0)):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc, rotation=rot)
    obj = bpy.context.object
    obj.name = name
    obj.scale = size
    apply_transform(obj)
    if material is not None:
        obj.data.materials.append(material)
    return link_obj(obj, coll)


def cylinder(name, radius, depth, loc, material, coll, vertices=16, rot=(0.0, 0.0, 0.0)):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth, location=loc, rotation=rot)
    obj = bpy.context.object
    obj.name = name
    apply_transform(obj)
    if material is not None:
        obj.data.materials.append(material)
    return link_obj(obj, coll)


def text_obj(name, body, size, loc, material, coll, rot=(0.0, 0.0, 0.0), extrude=0.015):
    bpy.ops.object.text_add(location=loc, rotation=rot)
    obj = bpy.context.object
    obj.name = name
    obj.data.body = body
    obj.data.size = size
    obj.data.extrude = extrude
    obj.data.align_x = "CENTER"
    obj.data.align_y = "CENTER"
    obj.data.resolution_u = 2
    bpy.ops.object.convert(target="MESH")
    obj = bpy.context.object
    obj.name = name
    if material is not None:
        obj.data.materials.append(material)
    return link_obj(obj, coll)


def join_meshes(name, objs, coll):
    sel = [o for o in objs if o.type == "MESH"]
    if not sel:
        return None
    bpy.ops.object.select_all(action="DESELECT")
    for o in sel:
        o.select_set(True)
    bpy.context.view_layer.objects.active = sel[0]
    bpy.ops.object.join()
    joined = bpy.context.object
    joined.name = name
    return link_obj(joined, coll)


def make_gondola(coll):
    L, D, H = 3.6, 1.2, 2.0
    objs = []
    # side panels
    objs.append(box("g_side_l", (0.05, D, H), (-L / 2 + 0.025, 0, H / 2), M["metal_white"], coll))
    objs.append(box("g_side_r", (0.05, D, H), (L / 2 - 0.025, 0, H / 2), M["metal_white"], coll))
    # kickboard and top
    objs.append(box("g_kick", (L - 0.1, D, 0.12), (0, 0, 0.06), M["wood_light"], coll))
    objs.append(box("g_top", (L - 0.1, D, 0.05), (0, 0, H - 0.025), M["metal_white"], coll))
    # shelves: two boards per level, front/back rows
    levels = [0.40, 0.80, 1.20, 1.60]
    for i, z in enumerate(levels):
        for side, y in (("a", -D / 4), ("b", D / 4)):
            objs.append(box(f"g_shelf_{i}_{side}", (L - 0.12, 0.045, 0.045), (0, y, z), M["metal_white"], coll))
            # front lip
            objs.append(box(f"g_lip_{i}_{side}", (L - 0.12, 0.02, 0.035), (0, y + (0.045 if side == "a" else -0.045) / 2, z + 0.035), M["metal_black"], coll))
            # supports at each end
            for x in (-L / 2 + 0.18, L / 2 - 0.18):
                objs.append(box(f"g_support_{i}_{side}_{x:.2f}", (0.05, 0.05, 0.28), (x, y, z - 0.14), M["metal_silver"], coll))
    # end cross braces
    for y in (-D / 2 + 0.08, D / 2 - 0.08):
        objs.append(box(f"g_brace_{y:.2f}", (0.05, 0.05, H - 0.2), (0, y, (H - 0.2) / 2 + 0.1), M["metal_silver"], coll))
    return objs


def make_endcap(coll):
    L, D, H = 1.2, 1.2, 2.0
    objs = []
    objs.append(box("e_side_l", (0.05, D, H), (-L / 2 + 0.025, 0, H / 2), M["metal_white"], coll))
    objs.append(box("e_side_r", (0.05, D, H), (L / 2 - 0.025, 0, H / 2), M["metal_white"], coll))
    objs.append(box("e_back", (L - 0.1, 0.05, H), (0, -D / 2 + 0.025, H / 2), M["metal_white"], coll))
    objs.append(box("e_kick", (L - 0.1, D, 0.12), (0, 0, 0.06), M["wood_light"], coll))
    objs.append(box("e_top", (L - 0.1, D, 0.05), (0, 0, H - 0.025), M["metal_white"], coll))
    levels = [0.40, 0.80, 1.20, 1.60]
    for i, z in enumerate(levels):
        for side, y in (("a", -D / 4), ("b", D / 4)):
            objs.append(box(f"e_shelf_{i}_{side}", (L - 0.12, 0.045, 0.045), (0, y, z), M["metal_white"], coll))
    # header sign board
    objs.append(box("e_header", (L - 0.2, 0.03, 0.22), (0, D / 2 + 0.02, H - 0.35), M["blue"], coll))
    return objs


def make_fridge(coll):
    W, H, D = 2.2, 2.1, 0.9
    objs = []
    # frame
    objs.append(box("f_side_l", (0.05, D, H), (-W / 2 + 0.025, 0, H / 2), M["metal_white"], coll))
    objs.append(box("f_side_r", (0.05, D, H), (W / 2 - 0.025, 0, H / 2), M["metal_white"], coll))
    objs.append(box("f_back", (W, 0.05, H), (0, -D / 2 + 0.025, H / 2), M["metal_white"], coll))
    objs.append(box("f_top", (W + 0.12, D + 0.12, 0.08), (0, 0, H + 0.02), M["wood_light"], coll))
    objs.append(box("f_kick", (W - 0.1, 0.12, 0.12), (0, 0, 0.06), M["wood"], coll))
    # door frames and glass
    door_w = W / 2 - 0.08
    for side, x in (("l", -W / 4), ("r", W / 4)):
        objs.append(box(f"f_doorframe_{side}", (door_w, 0.04, H - 0.2), (x, D / 2 - 0.03, (H - 0.2) / 2 + 0.1), M["metal_black"], coll))
        objs.append(box(f"f_glass_{side}", (door_w - 0.06, 0.012, H - 0.28), (x, D / 2 - 0.015, (H - 0.2) / 2 + 0.1), M["glass"], coll))
        # handle
        objs.append(box(f"f_handle_{side}", (0.04, 0.05, 0.55), (x + (door_w / 2 - 0.12 if side == "l" else -(door_w / 2 - 0.12)), D / 2 + 0.06, H / 2), M["metal_silver"], coll))
    # interior shelves
    for i, z in enumerate((0.50, 1.00, 1.50)):
        objs.append(box(f"f_shelf_{i}", (W - 0.25, D - 0.2, 0.035), (0, 0, z), M["metal_silver"], coll))
    # interior back liner
    objs.append(box("f_liner", (W - 0.2, 0.02, H - 0.4), (0, -D / 2 + 0.08, H / 2), M["white"], coll))
    return objs


def make_chest_freezer(coll):
    W, H, D = 2.2, 1.1, 1.0
    objs = []
    objs.append(box("c_side_l", (0.05, D, H), (-W / 2 + 0.025, 0, H / 2), M["metal_white"], coll))
    objs.append(box("c_side_r", (0.05, D, H), (W / 2 - 0.025, 0, H / 2), M["metal_white"], coll))
    objs.append(box("c_back", (W, 0.05, H), (0, -D / 2 + 0.025, H / 2), M["metal_white"], coll))
    objs.append(box("c_base", (W - 0.1, D - 0.1, 0.12), (0, 0, 0.06), M["metal_black"], coll))
    objs.append(box("c_lid_frame", (W - 0.08, 0.06, 0.18), (0, D / 2 - 0.03, H - 0.09), M["metal_black"], coll))
    objs.append(box("c_lid_glass", (W - 0.16, 0.02, H - 0.28), (0, D / 2 - 0.01, H - 0.18), M["glass"], coll))
    objs.append(box("c_top", (W + 0.12, D + 0.12, 0.08), (0, 0, H + 0.02), M["wood_light"], coll))
    # front graphics panel
    objs.append(box("c_graphics", (W - 0.25, 0.025, 0.45), (0, D / 2 + 0.015, 0.72), M["blue"], coll))
    # simple ice-cream/beach graphic shapes
    objs.append(box("c_g1", (0.28, 0.01, 0.22), (-0.42, D / 2 + 0.03, 0.72), M["yellow"], coll))
    objs.append(box("c_g2", (0.22, 0.01, 0.22), (0.0, D / 2 + 0.03, 0.72), M["red"], coll))
    objs.append(box("c_g3", (0.28, 0.01, 0.22), (0.42, D / 2 + 0.03, 0.72), M["white"], coll))
    # handle
    objs.append(box("c_handle", (0.5, 0.06, 0.08), (0, D / 2 + 0.08, 0.42), M["metal_silver"], coll))
    return objs


def make_checkout(coll):
    L, H, D = 3.0, 1.1, 0.8
    objs = []
    # counter body and top
    objs.append(box("ck_body", (L, 0.72, D), (0, 0, 0.36), M["wood"], coll))
    objs.append(box("ck_top", (L + 0.08, D + 0.12, 0.06), (0, 0, H), M["wood_light"], coll))
    # customer side front panel (local -Y), service side local +Y
    objs.append(box("ck_customer", (L - 0.1, 0.04, 0.85), (0, -D / 2 + 0.02, 0.55), M["metal_white"], coll))
    objs.append(box("ck_service", (L - 0.1, 0.04, 0.85), (0, D / 2 - 0.02, 0.55), M["metal_white"], coll))
    # conveyor
    objs.append(box("ck_belt", (L - 0.5, 0.04, 0.42), (0, 0.02, H - 0.14), M["metal_black"], coll))
    # scanner and screen
    objs.append(box("ck_scanner", (0.38, 0.28, 0.22), (L / 2 - 0.35, D / 2 + 0.02, H - 0.38), M["metal_black"], coll))
    objs.append(box("ck_screen", (0.3, 0.01, 0.18), (L / 2 - 0.35, D / 2 + 0.17, H - 0.24), M["emissive_white"], coll))
    # bag shelf
    objs.append(box("ck_bags", (0.7, 0.04, 0.4), (L / 2 - 0.55, -D / 2 + 0.15, H + 0.18), M["metal_white"], coll))
    # side panel and end
    objs.append(box("ck_end", (0.05, D, H), (-L / 2 + 0.025, 0, H / 2), M["metal_white"], coll))
    return objs


def make_doors(coll):
    W, H, D = 12.0, 3.0, 0.2
    objs = []
    # glass wall with black mullions; two door leaves with a center seam
    n = 16
    for i in range(n):
        x = -W / 2 + (i + 0.5) * W / n
        objs.append(box(f"d_glass_{i}", (W / n - 0.035, D, H - 0.2), (x, 0, (H - 0.2) / 2 + 0.1), M["glass"], coll))
    for i in range(n + 1):
        x = -W / 2 + i * W / n
        objs.append(box(f"d_mullion_{i}", (0.045, D + 0.02, H), (x, 0, H / 2), M["metal_black"], coll))
    # head and threshold
    objs.append(box("d_head", (W, D + 0.04, 0.08), (0, 0, H - 0.04), M["metal_black"], coll))
    objs.append(box("d_threshold", (W, D + 0.2, 0.08), (0, 0, 0.04), M["metal_silver"], coll))
    # center seam and handles
    objs.append(box("d_seam", (0.06, D + 0.04, H), (0, 0, H / 2), M["metal_black"], coll))
    for x in (-W / 4, W / 4):
        objs.append(box(f"d_handle_{x:.2f}", (0.05, 0.12, 0.8), (x, D / 2 + 0.06, H / 2), M["metal_silver"], coll))
    return objs


def make_gabled_roof(coll, wall_h=4.5, ridge_h=6.7):
    """Builds the real-life Nibiru Lidl angular/gabled pitched roof and front/back gables."""
    import bmesh

    half_w = 20.0
    half_d = 14.0
    overhang = 0.45
    rise = ridge_h - wall_h
    pitch_angle = math.atan2(rise, half_w)
    slope_len = math.hypot(half_w + overhang, rise)

    # West and East sloped roof panels
    for side, sign in (("West", -1.0), ("East", 1.0)):
        cx = sign * (half_w * 0.5)
        cz = wall_h + rise * 0.5 + 0.08
        panel = box(
            f"Roof_Pitch_{side}",
            (slope_len, half_d * 2.0 + overhang * 2.0, 0.16),
            (cx, 0.0, cz),
            M["metal_black"],
            coll,
        )
        panel.rotation_euler = (0.0, sign * pitch_angle, 0.0)

    # Ridge cap
    box("Roof_RidgeCap", (0.45, half_d * 2.0 + overhang * 2.0, 0.18), (0.0, 0.0, ridge_h + 0.09), M["yellow"], coll)

    # Front and Back triangular gable walls
    for label, y_pos in (("Front", -half_d), ("Back", half_d)):
        mesh = bpy.data.meshes.new(f"Gable_{label}")
        bm = bmesh.new()
        t = 0.18
        v0 = bm.verts.new((-half_w, y_pos - t * 0.5, wall_h))
        v1 = bm.verts.new((half_w, y_pos - t * 0.5, wall_h))
        v2 = bm.verts.new((0.0, y_pos - t * 0.5, ridge_h))
        v3 = bm.verts.new((-half_w, y_pos + t * 0.5, wall_h))
        v4 = bm.verts.new((half_w, y_pos + t * 0.5, wall_h))
        v5 = bm.verts.new((0.0, y_pos + t * 0.5, ridge_h))
        bm.faces.new((v0, v1, v2))
        bm.faces.new((v5, v4, v3))
        bm.faces.new((v0, v2, v5, v3))
        bm.faces.new((v2, v1, v4, v5))
        bm.faces.new((v1, v0, v3, v4))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bm.to_mesh(mesh)
        bm.free()
        obj = bpy.data.objects.new(f"Gable_{label}", mesh)
        obj.data.materials.append(M["blue"])
        coll.objects.link(obj)


def make_canopy(coll):
    W, D, H = 12.0, 5.0, 3.5
    objs = []
    objs.append(box("c_roof", (W, D, 0.16), (0, 0, H - 0.08), M["white"], coll))
    # truss beams along depth
    for x in (-W / 2 + 0.3, W / 2 - 0.3):
        objs.append(box(f"c_beam_{x:.2f}", (0.18, D, 0.35), (x, 0, H - 0.425), M["metal_silver"], coll))
    # posts
    for x in (-W / 2 + 0.3, W / 2 - 0.3):
        for y in (-D / 2 + 0.3, D / 2 - 0.3):
            objs.append(box(f"c_post_{x:.2f}_{y:.2f}", (0.16, 0.16, H), (x, y, H / 2), M["metal_silver"], coll))
    # fascia
    objs.append(box("c_fascia", (W, 0.12, 0.55), (0, -D / 2 - 0.02, H - 0.55), M["offwhite"], coll))
    return objs


def make_wall(coll):
    W, H, T = 4.0, 4.5, 0.2
    objs = []
    objs.append(box("w_main", (W, T, H), (0, 0, H / 2), M["white"], coll))
    objs.append(box("w_base", (W, T + 0.04, 0.12), (0, 0, 0.06), M["offwhite"], coll))
    objs.append(box("w_top", (W, T + 0.04, 0.08), (0, 0, H - 0.04), M["offwhite"], coll))
    return objs


def make_ceiling(coll):
    W, D, T = 4.0, 4.0, 0.15
    objs = []
    objs.append(box("ceil_main", (W, D, T), (0, 0, T / 2), M["white"], coll))
    objs.append(box("ceil_edge", (W, 0.06, T + 0.04), (0, -D / 2, T / 2), M["offwhite"], coll))
    return objs


def make_floor(coll):
    W, D, T = 4.0, 4.0, 0.2
    objs = []
    objs.append(box("floor_main", (W, D, T), (0, 0, T / 2), M["concrete"], coll))
    objs.append(box("floor_edge", (W, 0.05, T + 0.02), (0, -D / 2, T / 2), M["concrete_dark"], coll))
    return objs


def make_beam(coll):
    objs = [box("beam_main", (4.0, 0.30, 0.24), (0, 0, 0), M["metal_silver"], coll)]
    return objs


def make_duct(coll):
    objs = [box("duct_main", (4.0, 0.60, 0.60), (0, 0, 0), M["metal_silver"], coll)]
    return objs


def make_light(coll):
    objs = []
    objs.append(box("light_housing", (4.0, 0.14, 0.12), (0, 0, 0), M["metal_black"], coll))
    objs.append(box("light_glass", (3.85, 0.06, 0.04), (0, 0, 0.001), M["emissive_white"], coll))
    return objs


def make_pallet(coll):
    L, Wd, H = 1.2, 0.8, 0.14
    objs = []
    objs.append(box("p_base", (L, Wd, 0.035), (0, 0, 0.017), M["wood"], coll))
    for i in range(5):
        y = -Wd / 2 + 0.12 + i * (Wd - 0.24) / 4
        objs.append(box(f"p_wood_{i}", (L - 0.06, 0.055, 0.045), (0, y, 0.075), M["wood_light"], coll))
    return objs


def make_cart(coll):
    objs = []
    # basket
    objs.append(box("cart_basket", (0.62, 0.95, 0.75), (0, 0, 0.72), M["metal_white"], coll))
    objs.append(box("cart_basket_bottom", (0.60, 0.93, 0.04), (0, 0, 0.38), M["metal_black"], coll))
    # handle
    objs.append(box("cart_handle", (0.06, 0.06, 1.15), (0.38, -0.18, 0.95), M["metal_silver"], coll))
    # frame
    for y in (-0.35, 0.35):
        objs.append(box(f"cart_frame_{y:.2f}", (0.06, 0.06, 1.4), (0.18, y, 0.7), M["metal_silver"], coll))
    # wheels
    for x, y in ((-0.22, -0.4), (-0.22, 0.4), (0.38, -0.4), (0.38, 0.4)):
        objs.append(cylinder(f"cart_wheel_{x:.2f}_{y:.2f}", 0.09, 0.06, (x, y, 0.09), M["metal_black"], coll, vertices=12, rot=(math.pi / 2, 0, 0)))
    return objs


def make_basket(coll):
    objs = []
    objs.append(box("basket_body", (0.36, 0.26, 0.22), (0, 0, 0.12), M["metal_white"], coll))
    objs.append(box("basket_rim", (0.38, 0.28, 0.035), (0, 0, 0.24), M["metal_black"], coll))
    objs.append(box("basket_bottom", (0.34, 0.24, 0.02), (0, 0, 0.02), M["metal_black"], coll))
    return objs


def make_crate(coll):
    objs = []
    objs.append(box("crate_body", (0.5, 0.4, 0.38), (0, 0, 0.19), M["wood"], coll))
    for i in range(3):
        objs.append(box(f"crate_rail_{i}", (0.52, 0.025, 0.035), (0, -0.2 + i * 0.2, 0.34), M["wood_light"], coll))
    return objs


def make_product_box(coll, variant):
    _, body, label = PRODUCT_MATS[variant % len(PRODUCT_MATS)]
    objs = []
    objs.append(box("pb_body", (0.36, 0.22, 0.52), (0, 0, 0.26), body, coll))
    objs.append(box("pb_label", (0.30, 0.012, 0.34), (0, 0.112, 0.28), label, coll))
    objs.append(box("pb_band", (0.37, 0.014, 0.08), (0, 0.114, 0.12), body, coll))
    return objs


def add_product_box(base, rot, variant, coll=prod_coll, name="product"):
    """Low-poly product with its origin on the base, label on local +Y."""
    from mathutils import Euler

    _, body, label = PRODUCT_MATS[variant % len(PRODUCT_MATS)]
    h, w, d = 0.52, 0.36, 0.22
    center = Vector(base) + Vector((0.0, 0.0, h / 2))
    rot_mat = Euler(rot).to_matrix()
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=center, rotation=rot)
    p = bpy.context.object
    p.name = name
    p.scale = (w, d, h)
    apply_transform(p)
    p.data.materials.append(body)
    link_obj(p, coll)
    off = rot_mat @ Vector((0.0, d / 2 + 0.006, 0.02))
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=center + off, rotation=rot)
    lab = bpy.context.object
    lab.name = name + "_label"
    lab.scale = (0.30, 0.012, 0.34)
    apply_transform(lab)
    lab.data.materials.append(label)
    link_obj(lab, coll)
    return p


def make_sign_lidl(coll):
    # white/blue fascia sign with a bold LIDL wordmark
    objs = []
    objs.append(box("sign_panel", (6.0, 0.04, 1.4), (0, 0, 0), M["blue"], coll))
    objs.append(box("sign_stripe", (6.0, 0.05, 0.18), (0, 0.026, -0.42), M["yellow"], coll))
    objs.append(text_obj("sign_text", "LIDL", 1.65, (0, 0.04, 0), M["yellow"], coll, extrude=0.018))
    return objs


def make_sign_this_lidl_life(coll):
    objs = []
    objs.append(box("sign2_panel", (8.0, 0.04, 1.0), (0, 0, 0), M["white"], coll))
    objs.append(box("sign2_stripe", (8.0, 0.05, 0.16), (0, 0.026, -0.34), M["red"], coll))
    objs.append(text_obj("sign2_text", "THIS LIDL LIFE", 0.82, (0, 0.04, 0), M["blue"], coll, extrude=0.015))
    return objs


KIT_SPECS = {
    "SM_FloorPanel_4x4": make_floor,
    "SM_WallPanel_4m": make_wall,
    "SM_CeilingPanel_4x4": make_ceiling,
    "SM_Beam_4m": make_beam,
    "SM_Duct_4m": make_duct,
    "SM_LightStrip_4m": make_light,
    "SM_Gondola_3m": make_gondola,
    "SM_GondolaEndcap_1m": make_endcap,
    "SM_FridgeUpright_2m": make_fridge,
    "SM_ChestFreezer_2m": make_chest_freezer,
    "SM_CheckoutLane_2m5": make_checkout,
    "SM_EntranceDoors_8m": make_doors,
    "SM_Canopy_8m": make_canopy,
    "SM_Pallet_120x80": make_pallet,
    "SM_Cart": make_cart,
    "SM_Basket": make_basket,
    "SM_Crate": make_crate,
    "SM_Sign_LIDL": make_sign_lidl,
    "SM_Sign_ThisLidlLife": make_sign_this_lidl_life,
}


def build_kit():
    kit = {}
    for name, builder in KIT_SPECS.items():
        objs = builder(kit_coll)
        joined = join_meshes(name, objs, kit_coll)
        if joined is not None:
            bpy.context.scene.cursor.location = (0.0, 0.0, 0.0)
            bpy.ops.object.select_all(action="DESELECT")
            joined.select_set(True)
            bpy.context.view_layer.objects.active = joined
            bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
            kit[name] = joined
    # product boxes are separate variants
    for i in range(len(PRODUCT_MATS)):
        objs = make_product_box(kit_coll, i)
        joined = join_meshes(f"SM_ProductBox_{'ABCDEF'[i]}", objs, kit_coll)
        if joined is not None:
            bpy.context.scene.cursor.location = (0.0, 0.0, 0.0)
            bpy.ops.object.select_all(action="DESELECT")
            joined.select_set(True)
            bpy.context.view_layer.objects.active = joined
            bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
            kit[f"SM_ProductBox_{'ABCDEF'[i]}"] = joined
    return kit


def duplicate(name, location, rot_z=0.0, rot_x=0.0, coll=show_coll):
    src = kit[name]
    obj = src.copy()
    obj.data = src.data
    obj.name = name
    coll.objects.link(obj)
    obj.location = location
    obj.rotation_euler = (rot_x, 0.0, rot_z)
    return obj


def place_products_for_gondola(g, variant_offset=0):
    # local shelf rows/positions, transformed into world space
    levels = [0.40, 0.80, 1.20, 1.60]
    xs = [-1.40, -0.47, 0.47, 1.40]
    for si, z in enumerate(levels):
        for yi, y in enumerate((-0.30, 0.30)):
            for xi, x in enumerate(xs):
                variant = (variant_offset + si * 2 + yi * 3 + xi) % len(PRODUCT_MATS)
                base = g.matrix_world @ Vector((x, y, z + 0.02))
                add_product_box(
                    base,
                    g.rotation_euler,
                    variant,
                    name=f"product_{g.name}_{si}_{yi}_{xi}",
                )


def build_showcase():
    W, D, H = 40.0, 28.0, 4.5
    # plaza
    box("Plaza", (70.0, 50.0, 0.2), (0, -3, -0.3), M["concrete_dark"], show_coll)

    # floor and ceiling: 10 x 7 panels = 40 x 28 m
    for ix in range(10):
        for iy in range(7):
            x = -18 + ix * 4
            y = -12 + iy * 4
            duplicate("SM_FloorPanel_4x4", (x, y, -0.2), coll=show_coll)
            duplicate("SM_CeilingPanel_4x4", (x, y, H), coll=show_coll)

    # perimeter walls: north 10 panels; south 3+3 around the 12 m entrance
    for i in range(10):
        duplicate("SM_WallPanel_4m", (-18 + 4 + i * 4, 14, 0), coll=show_coll)
    for i in range(3):
        duplicate("SM_WallPanel_4m", (-18 + 4 + i * 4, -14, 0), coll=show_coll)
        duplicate("SM_WallPanel_4m", (8 + 4 + i * 4, -14, 0), coll=show_coll)
    for i in range(7):
        duplicate("SM_WallPanel_4m", (20, -12 + 4 + i * 4, 0), rot_z=math.pi / 2, coll=show_coll)
        duplicate("SM_WallPanel_4m", (-20, -12 + 4 + i * 4, 0), rot_z=math.pi / 2, coll=show_coll)

    # ceiling beams, ducts, lights along X
    for z in (-10, -5, 0, 5, 10):
        for i in range(10):
            x = -18 + i * 4
            duplicate("SM_Beam_4m", (x, z, H - 0.35), coll=show_coll)
            duplicate("SM_Duct_4m", (x, z + 0.75, H - 0.55), coll=show_coll)
            duplicate("SM_LightStrip_4m", (x, z, H - 0.18), coll=show_coll)

    # angular gabled roof (real-life Nibiru Lidl pitched silhouette)
    make_gabled_roof(show_coll, wall_h=H, ridge_h=6.7)

    # entrance canopy and doors
    duplicate("SM_Canopy_8m", (0, -14 - 2.5, 0), coll=show_coll)
    duplicate("SM_EntranceDoors_8m", (0, -14, 0), coll=show_coll)

    # fascia sign and ceiling sign
    duplicate("SM_Sign_LIDL", (0, -14 - 5.12, 2.7), rot_x=math.radians(90), coll=show_coll)
    duplicate("SM_Sign_ThisLidlLife", (0, -7.2, 4.05), coll=show_coll)

    # checkout lanes: six lanes
    for i, x in enumerate((-15.0, -9.0, -3.0, 3.0, 9.0, 15.0)):
        duplicate("SM_CheckoutLane_2m5", (x, -10.0, 0), coll=show_coll)

    # perimeter gondolas: west/east walls
    y_centers = (-11.0, -6.0, -1.0, 4.0, 9.0)
    for y in y_centers:
        duplicate("SM_Gondola_3m", (-19.4, y, 0), rot_z=math.pi / 2, coll=show_coll)
        duplicate("SM_Gondola_3m", (19.4, y, 0), rot_z=math.pi / 2, coll=show_coll)
    # north wall gondolas
    x_centers = (-15.0, -10.0, -5.0, 0.0, 5.0, 10.0, 15.0)
    for x in x_centers:
        duplicate("SM_Gondola_3m", (x, 12.3, 0), coll=show_coll)
    # central rows
    for x in (-12.0, -6.0, 6.0, 12.0):
        for y in (-6.0, -1.0, 4.0, 9.0):
            duplicate("SM_Gondola_3m", (x, y, 0), rot_z=math.pi / 2, coll=show_coll)

    # endcaps at selected intersections
    for x, y in ((-19.4, -12.8), (19.4, -12.8), (-19.4, 10.8), (19.4, 10.8), (-12.0, -8.0), (12.0, -8.0)):
        duplicate("SM_GondolaEndcap_1m", (x, y, 0), rot_z=math.pi / 2 if abs(x) > 9 else 0.0, coll=show_coll)

    # refrigeration: back wall upright fridges
    for x in (-15.0, -9.0, -3.0, 3.0, 9.0, 15.0):
        duplicate("SM_FridgeUpright_2m", (x, 13.55, 0), coll=show_coll)
    # chest freezers near the back and central island
    for x in (-6.0, 0.0, 6.0):
        duplicate("SM_ChestFreezer_2m", (x, 11.0, 0), coll=show_coll)
    duplicate("SM_ChestFreezer_2m", (0.0, 1.0, 0), coll=show_coll)
    duplicate("SM_ChestFreezer_2m", (-4.5, 1.0, 0), rot_z=math.pi / 2, coll=show_coll)
    duplicate("SM_ChestFreezer_2m", (4.5, 1.0, 0), rot_z=math.pi / 2, coll=show_coll)

    # stocking area: pallets and crates
    for i, (x, y) in enumerate(((-18.0, -11.0), (-18.0, -9.0), (-17.0, -12.0), (-16.0, -12.5))):
        duplicate("SM_Pallet_120x80", (x, y, 0), coll=show_coll)
    for i, (x, y) in enumerate(((-17.5, -10.0), (-18.5, -10.5), (-16.5, -11.5))):
        duplicate("SM_Crate", (x, y, 0), coll=show_coll)

    # carts and baskets near the entrance
    for i, x in enumerate((-12.0, -6.0, 6.0, 12.0)):
        duplicate("SM_Cart", (x, -13.2, 0), rot_z=math.pi, coll=show_coll)
    for i, x in enumerate((-9.0, -3.0, 3.0, 9.0)):
        duplicate("SM_Basket", (x, -13.0, 0), coll=show_coll)

    # product displays on gondolas
    bpy.context.view_layer.update()
    gondola_objs = [o for o in show_coll.objects if o.name.startswith("SM_Gondola_3m")]
    for i, g in enumerate(gondola_objs[:24]):
        place_products_for_gondola(g, variant_offset=i)

    # a few product stacks on pallets/crates
    for i, (x, y) in enumerate(((-18.0, -11.0), (-18.0, -9.0), (-17.0, -12.0))):
        for j in range(3):
            dup = duplicate(f"SM_ProductBox_{'ABCDEF'[j % 6]}", (x + 0.18 * (j % 2), y + 0.18 * (j % 3), 0.3 + 0.52 * j), coll=show_coll)
            # the product kit is centered at its base; this is a loose stack


def save_and_export():
    # Export one FBX per kit object.
    for obj in list(kit_coll.objects):
        if obj.type != "MESH":
            continue
        path = FBX_DIR / f"{obj.name}.fbx"
        bpy.ops.object.select_all(action="DESELECT")
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        bpy.ops.export_scene.fbx(
            filepath=str(path),
            use_selection=True,
            object_types={"MESH"},
            apply_scale_options="FBX_SCALE_ALL",
            global_scale=1.0,
            use_mesh_modifiers=True,
            bake_space_transform=False,
            axis_forward="-Z",
            axis_up="Y",
        )
        print("EXPORTED", path.name)

    # Export the full showcase as one FBX for Unity blockout/prefab import.
    bpy.ops.object.select_all(action="DESELECT")
    selected = [o for o in show_coll.objects if o.type == "MESH"]
    for obj in selected:
        obj.select_set(True)
    if selected:
        bpy.context.view_layer.objects.active = selected[0]
        bpy.ops.export_scene.fbx(
            filepath=str(BASE / "Supermarket.fbx"),
            use_selection=True,
            object_types={"MESH"},
            apply_scale_options="FBX_SCALE_ALL",
            global_scale=1.0,
            use_mesh_modifiers=True,
            bake_space_transform=False,
            axis_forward="-Z",
            axis_up="Y",
        )
        print("EXPORTED", BASE / "Supermarket.fbx", "objects", len(selected))

    # Remove kit masters from the scene; the FBX files are the source assets.
    for obj in list(kit_coll.objects):
        if obj.type == "MESH":
            bpy.data.objects.remove(obj, do_unlink=True)
    if kit_coll.name in bpy.data.collections:
        bpy.data.collections.remove(kit_coll)

    bpy.ops.wm.save_as_mainfile(filepath=str(BASE / "Supermarket.blend"))
    print("SAVED_BLEND", BASE / "Supermarket.blend")


def look_at(obj, target):
    d = Vector(target) - obj.location
    obj.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()


def render_views():
    # Camera helper
    cam_data = bpy.data.cameras.new("PreviewCamera")
    cam = bpy.data.objects.new("PreviewCamera", cam_data)
    scene.collection.objects.link(cam)
    scene.camera = cam

    views = [
        ("superhero", (35, -50, 24), (0, 0, 1.5), 1400, 1000),
        ("interior", (0, -12.8, 1.7), (0, 0.0, 1.2), 1400, 1000),
        ("aisle", (-17.5, -11.0, 1.7), (0, 0.0, 1.2), 1400, 1000),
        ("checkout", (0, -12.0, 1.7), (0, -10.0, 1.0), 1400, 1000),
    ]
    for name, loc, target, rx, ry in views:
        cam.location = loc
        look_at(cam, target)
        scene.render.resolution_x = rx
        scene.render.resolution_y = ry
        scene.render.filepath = str(PREVIEW_DIR / f"supermarket_{name}.png")
        bpy.ops.render.render(write_still=True)
        print("RENDERED", name)

    # top-down orthographic layout view (ceiling hidden so the plan reads)
    ceiling_objs = [o for o in show_coll.objects if o.name.startswith("SM_CeilingPanel_4x4")]
    for o in ceiling_objs:
        o.hide_render = True
    cam_data.type = "ORTHO"
    cam_data.ortho_scale = 55.0
    cam.location = (0.0, 0.0, 40.0)
    cam.rotation_euler = (0.0, 0.0, 0.0)
    scene.render.filepath = str(PREVIEW_DIR / "supermarket_top.png")
    bpy.ops.render.render(write_still=True)
    print("RENDERED top")
    for o in ceiling_objs:
        o.hide_render = False


def main():
    global kit
    kit = build_kit()
    print("KIT_PARTS", len(kit))
    build_showcase()
    save_and_export()
    render_views()


if __name__ == "__main__":
    main()