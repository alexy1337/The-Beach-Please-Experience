import bpy
import bmesh
import os
from mathutils import Vector

# Output paths
SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
FBX_PATH = os.path.join(SCRIPT_DIR, "FoodStand_Base.fbx")
BLEND_PATH = os.path.join(SCRIPT_DIR, "FoodStand_Base.blend")


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def get_or_create_material(name, base_color, metallic=0.0, roughness=0.6, emission=None):
    mat = bpy.data.materials.get(name)
    if mat is None:
        mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = (*base_color, 1.0)
        bsdf.inputs["Metallic"].default_value = metallic
        bsdf.inputs["Roughness"].default_value = roughness
        if emission is not None and "Emission Color" in bsdf.inputs:
            bsdf.inputs["Emission Color"].default_value = (*emission, 1.0)
            bsdf.inputs["Emission Strength"].default_value = 1.0
    return mat


def create_box(name, size, location, material, collection):
    mesh = bpy.data.meshes.new(name)
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=size, verts=bm.verts)
    bm.to_mesh(mesh)
    bm.free()

    obj = bpy.data.objects.new(name, mesh)
    obj.location = location
    obj.data.materials.append(material)
    collection.objects.link(obj)
    return obj


def create_fascia_sign(name, width, height, depth, location, material, collection):
    """Creates a fascia sign box with clean [0,1]x[0,1] planar UVs on the front face (-Y)."""
    mesh = bpy.data.meshes.new(name)
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=(width, depth, height), verts=bm.verts)

    uv_layer = bm.loops.layers.uv.new("UVMap")
    half_w = width * 0.5
    half_h = height * 0.5
    for face in bm.faces:
        for loop in face.loops:
            co = loop.vert.co
            u = (co.x + half_w) / width
            v = (co.z + half_h) / height
            loop[uv_layer].uv = (u, v)

    bm.to_mesh(mesh)
    bm.free()

    obj = bpy.data.objects.new(name, mesh)
    obj.location = location
    obj.data.materials.append(material)
    collection.objects.link(obj)
    return obj


def build():
    clear_scene()
    col = bpy.context.scene.collection

    # Materials
    mat_body = get_or_create_material("StandBody", (0.14, 0.16, 0.20), metallic=0.35, roughness=0.55)
    mat_counter = get_or_create_material("StandCounter", (0.72, 0.74, 0.76), metallic=0.75, roughness=0.30)
    mat_awning = get_or_create_material("StandAwning", (0.90, 0.22, 0.35), metallic=0.0, roughness=0.75)
    mat_logo = get_or_create_material("StandLogo", (1.0, 1.0, 1.0), metallic=0.0, roughness=0.4, emission=(0.15, 0.15, 0.15))
    mat_interior = get_or_create_material("StandInterior", (0.85, 0.85, 0.85), metallic=0.1, roughness=0.6)

    # Dimensions: 6.0m wide (X), 2.5m deep (Y), 3.0m high (Z)
    W, D, H = 6.0, 2.5, 3.0
    wall_t = 0.12

    # Floor & Roof
    create_box("Stand_Floor", (W, D, 0.10), (0, 0, 0.05), mat_body, col)
    create_box("Stand_Roof", (W, D, 0.15), (0, 0, H - 0.075), mat_body, col)

    # Back wall & Side walls
    create_box("Stand_Wall_Back", (W, wall_t, H - 0.25), (0, D * 0.5 - wall_t * 0.5, H * 0.5), mat_body, col)
    create_box("Stand_Wall_Left", (wall_t, D - wall_t, H - 0.25), (-W * 0.5 + wall_t * 0.5, -wall_t * 0.5, H * 0.5), mat_body, col)
    create_box("Stand_Wall_Right", (wall_t, D - wall_t, H - 0.25), (W * 0.5 - wall_t * 0.5, -wall_t * 0.5, H * 0.5), mat_body, col)

    # Front lower wall (below serving window, 0 to 1.05m)
    create_box("Stand_Front_Lower", (W - 2 * wall_t, wall_t, 1.05), (0, -D * 0.5 + wall_t * 0.5, 0.525), mat_body, col)
    # Front upper header (above serving window, 2.25m to 3.0m)
    create_box("Stand_Front_Header", (W - 2 * wall_t, wall_t, 0.65), (0, -D * 0.5 + wall_t * 0.5, 2.575), mat_body, col)

    # Serving counter (protruding frontledge at z = 1.05m)
    create_box("Stand_ServingCounter", (4.6, 0.55, 0.08), (0, -D * 0.5 - 0.20, 1.05), mat_counter, col)

    # Angled weather awning above serving window
    awning = create_box("Stand_Awning", (5.0, 0.90, 0.06), (0, -D * 0.5 - 0.42, 2.28), mat_awning, col)
    awning.rotation_euler = (0.28, 0.0, 0.0)

    # Dedicated Fascia Sign with planar [0,1]x[0,1] UVs for vendor logo
    create_fascia_sign("FasciaSign", 4.8, 0.72, 0.08, (0, -D * 0.5 - 0.06, 2.66), mat_logo, col)

    # Interior prep counter blockout
    create_box("Stand_InteriorPrep", (4.8, 0.65, 0.90), (0, D * 0.5 - 0.50, 0.50), mat_interior, col)

    # Save .blend and export .fbx
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    bpy.ops.export_scene.fbx(
        filepath=FBX_PATH,
        use_selection=False,
        apply_scale_options='FBX_SCALE_ALL',
        bake_space_transform=True,
    )
    print(f"Exported {FBX_PATH} successfully ({len(bpy.data.objects)} objects).")


if __name__ == "__main__":
    build()
