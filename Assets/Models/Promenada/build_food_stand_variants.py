import bpy
import bmesh
import os
from mathutils import Vector

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))

def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)

def box(name, size, location, material, coll):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=location)
    obj = bpy.context.object
    obj.name = name
    obj.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    if material is not None:
        obj.data.materials.append(material)
    return obj

def create_material(name, base_color, metallic=0.0, roughness=0.6):
    mat = bpy.data.materials.get(name)
    if mat is None:
        mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = (*base_color, 1.0)
        bsdf.inputs["Metallic"].default_value = metallic
        bsdf.inputs["Roughness"].default_value = roughness
    return mat

def create_entrance_stand():
    """Wide entrance stand (7.2m wide - 20% wider than base)"""
    coll_name = "EntranceStands"
    if coll_name not in bpy.data.collections:
        coll = bpy.data.collections.new(coll_name)
        bpy.context.scene.collection.children.link(coll)
    else:
        coll = bpy.data.collections[coll_name]
    
    W, D, H = 7.2, 2.5, 3.0  # 20% wider than base (6m)
    wall_t = 0.12
    
    # Floor, roof, walls
    box("ES_Floor", (W, D, 0.10), (0, 0, 0.05), create_material("StandBody", (0.14, 0.16, 0.20)), coll)
    box("ES_Roof", (W, D, 0.15), (0, 0, H - 0.075), create_material("StandBody", (0.14, 0.16, 0.20)), coll)
    
    # Back wall
    box("ES_BackWall", (W, wall_t, H - 0.25), (0, D/2 - wall_t/2, H/2), create_material("StandBody", (0.14, 0.16, 0.20)), coll)
    
    # Left wall
    box("ES_LeftWall", (wall_t, D - wall_t, H - 0.25), (-W/2 + wall_t/2, -wall_t/2, H/2), create_material("StandBody", (0.14, 0.16, 0.20)), coll)
    
    # Right wall
    box("ES_RightWall", (wall_t, D - wall_t, H - 0.25), (W/2 - wall_t/2, -wall_t/2, H/2), create_material("StandBody", (0.14, 0.16, 0.20)), coll)
    
    # Front lower wall (below serving window)
    box("ES_FrontLower", (W - 2*wall_t, wall_t, 1.05), (0, -D/2 + wall_t/2, 0.525), create_material("StandBody", (0.14, 0.16, 0.20)), coll)
    
    # Serving counter
    box("ES_ServingCounter", (4.6, 0.55, 0.08), (0, -D/2 - 0.20, 1.05), create_material("StandCounter", (0.72, 0.74, 0.76)), coll)
    
    # Angled awning
    box("ES_Awning", (5.0, 0.90, 0.06), (0, -D/2 - 0.42, 2.28), create_material("StandAwning", (0.90, 0.22, 0.35)), coll)
    # Rotate awning
    for obj_name in ["ES_Awning"]:
        obj = bpy.data.objects.get(obj_name)
        if obj:
            obj.rotation_euler = (0.28, 0.0, 0.0)
    
    # Wider Fascia Sign for entrance (5.8m wide)
    mesh = bpy.data.meshes.new("ES_FasciaSign")
    bm = bmesh.new()
    # Create a simple quad for the sign
    w, h, d = 5.8, 0.08, 0.72
    bm.verts.new((-w/2, -d/2, h/2))
    bm.verts.new((w/2, -d/2, h/2))
    bm.verts.new((w/2, -d/2, -h/2))
    bm.verts.new((-w/2, -d/2, -h/2))
    # Add top face
    bm.verts.new((-w/2, -d/2, h/2))
    bm.verts.new((w/2, -d/2, h/2))
    bm.verts.new((w/2, d/2, h/2))
    bm.verts.new((-w/2, d/2, h/2))
    # Right side
    bm.verts.new((w/2, -d/2, -h/2))
    bm.verts.new((w/2, -d/2, h/2))
    bm.verts.new((w/2, d/2, h/2))
    bm.verts.new((w/2, d/2, -h/2))
    # Top
    bm.verts.new((-w/2, -d/2, h/2))
    bm.verts.new((w/2, -d/2, h/2))
    bm.verts.new((w/2, d/2, h/2))
    bm.verts.new((-w/2, d/2, h/2))
    bm.faces.new([bm.verts[0], bm.verts[1], bm.verts[2], bm.verts[3]])  # front
    
    bm.to_mesh(mesh)
    bm.free()
    
    obj = bpy.data.objects.new("ES_FasciaSign", mesh)
    obj.location = (0, -D/2 - 0.06, 2.66)
    obj.data.materials.append(create_material("StandLogo", (1.0, 1.0, 1.0), 0.0, 0.4))
    coll.objects.link(obj)
    
    return obj

def create_drink_stand():
    """Narrow drink stand (4.0m wide - 33% narrower)"""
    coll_name = "DrinkStands"
    if coll_name not in bpy.data.collections:
        coll = bpy.data.collections.new(coll_name)
        bpy.context.scene.collection.children.link(coll)
    else:
        coll = bpy.data.collections[coll_name]
    
    W, D, H = 4.0, 2.5, 3.0  # narrower
    wall_t = 0.12
    
    box("DS_Floor", (W, D, 0.10), (0, 0, 0.05), create_material("StandBody", (0.14, 0.16, 0.20)), coll)
    box("DS_Roof", (W, D, 0.15), (0, 0, H - 0.075), create_material("StandBody", (0.14, 0.16, 0.20)), coll)
    
    # Walls
    box("DS_BackWall", (W, wall_t, H - 0.25), (0, D/2 - wall_t/2, H/2), create_material("StandBody", (0.14, 0.16, 0.20)), coll)
    box("DS_LeftWall", (wall_t, D - wall_t, H - 0.25), (-W/2 + wall_t/2, -wall_t/2, H/2), create_material("StandBody", (0.14, 0.16, 0.20)), coll)
    box("DS_RightWall", (wall_t, D - wall_t, H - 0.25), (W/2 - wall_t/2, -wall_t/2, H/2), create_material("StandBody", (0.14, 0.16, 0.20)), coll)
    
    # Front serving area
    box("DS_FrontLower", (W - 2*wall_t, wall_t, 1.05), (0, -D/2 + wall_t/2, 0.525), create_material("StandBody", (0.14, 0.16, 0.20)), coll)
    
    # Serving counter
    counter_width = W - 0.5
    box("DS_ServingCounter", (counter_width, 0.55, 0.08), (0, -D/2 - 0.20, 1.05), create_material("StandCounter", (0.72, 0.74, 0.76)), coll)
    
    # Refrigeration unit visual (cylinder)
    bpy.ops.mesh.primitive_cylinder_add(vertices=16, radius=0.3, depth=0.5, location=(0, -D/2 + 0.5, 0.25))
    fridge = bpy.context.object
    fridge.name = "DS_Refrigeration_Unit"
    fridge.data.materials.append(create_material("MetalSilver", (0.55, 0.57, 0.60)))
    
    # Regular fascia sign
    mesh = bpy.data.meshes.new("DS_FasciaSign")
    bm = bmesh.new()
    w, h, d = 4.6, 0.08, 0.72
    bm.verts.new((-w/2, -d/2, h/2))
    bm.verts.new((w/2, -d/2, h/2))
    bm.verts.new((w/2, -d/2, -h/2))
    bm.verts.new((-w/2, -d/2, -h/2))
    bm.verts.new((-w/2, d/2, h/2))
    bm.verts.new((w/2, d/2, h/2))
    bm.verts.new((w/2, d/2, -h/2))
    bm.verts.new((-w/2, d/2, -h/2))
    for f in bm.faces:
        f.smooth = True
    bm.to_mesh(mesh)
    bm.free()
    
    obj = bpy.data.objects.new("DS_FasciaSign", mesh)
    obj.location = (0, -D/2 - 0.06, 2.66)
    obj.data.materials.append(create_material("StandLogo", (1.0, 1.0, 1.0), 0.0, 0.4))
    coll.objects.link(obj)
    
    return obj

def build_variants():
    clear_scene()
    
    # Build entrance stand
    create_entrance_stand()
    
    # Select only entrance objects
    bpy.ops.object.select_all(action='DESELECT')
    entrance_obj = bpy.data.objects.get("ES_FasciaSign")
    if entrance_obj:
        entrance_obj.select_set(True)
        for o in bpy.data.objects:
            if o.name.startswith("ES_"):
                o.select_set(True)
    
    # Export entrance stand
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(SCRIPT_DIR, "FoodStand_Entrance.fbx"),
        use_selection=True,
        apply_scale_options='FBX_SCALE_ALL',
        object_types={'MESH'},
        use_mesh_modifiers=True,
        axis_forward="-Z",
        axis_up="Y"
    )
    print("Exported FoodStand_Entrance.fbx")
    
    # Clear and build drink stand
    bpy.ops.object.select_all(action='DESELECT')
    clear_scene()
    
    create_drink_stand()
    
    # Select only drink objects
    for o in bpy.data.objects:
        if o.name.startswith("DS_"):
            o.select_set(True)
    
    # Export drink stand
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(SCRIPT_DIR, "FoodStand_Drink.fbx"),
        use_selection=True,
        apply_scale_options='FBX_SCALE_ALL',
        object_types={'MESH'},
        use_mesh_modifiers=True,
        axis_forward="-Z",
        axis_up="Y"
    )
    print("Exported FoodStand_Drink.fbx")

if __name__ == "__main__":
    build_variants()
    print("Build complete!")