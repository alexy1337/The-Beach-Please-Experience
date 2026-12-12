import bpy
import os
from mathutils import Vector

BASE = "/home/vlad/Selly_hackathon/harta_nib/The-Beach-Please-Experience/Assets/Models/Supermarket"
BLEND = os.path.join(BASE, "Supermarket.blend")
BLEND1 = os.path.join(BASE, "Supermarket.blend1")
FBX_DIR = os.path.join(BASE, "FBX")
PREVIEWS = "/home/vlad/Selly_hackathon/harta_nib/Previews/supermarket"
os.makedirs(FBX_DIR, exist_ok=True)
os.makedirs(PREVIEWS, exist_ok=True)

# Prefer the master; fall back to the backup when the master is missing.
source = BLEND if os.path.exists(BLEND) else BLEND1
bpy.ops.wm.open_mainfile(filepath=source)
scene = bpy.context.scene
print("SOURCE", source)

# Ensure six checkout lanes. The backup has four at X = -15, -5, 5, 15;
# the master already has six, in which case nothing is added.
checkouts = [o for o in bpy.data.objects if o.name.startswith("SM_CheckoutLane_2m5")]
print("CHECKOUT_BEFORE", len(checkouts))
if len(checkouts) == 4:
    src = checkouts[0]
    coll = src.users_collection[0]
    for x in (-9.0, 9.0):
        new = src.copy()
        new.data = src.data
        coll.objects.link(new)
        new.name = f"SM_CheckoutLane_2m5_{x:+.0f}"
        new.location = (x, -10.0, 0.0)
    print("CHECKOUT_AFTER", len([o for o in bpy.data.objects if o.name.startswith("SM_CheckoutLane_2m5")]))

# Camera helpers
def look_at(obj, target):
    d = Vector(target) - obj.location
    obj.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()

cam_data = bpy.data.cameras.new("PreviewCamera")
cam = bpy.data.objects.new("PreviewCamera", cam_data)
scene.collection.objects.link(cam)
scene.camera = cam
cam_data.lens = 35

views = [
    ("superhero", (35, -50, 24), (0, 0, 1.5), 35),
    ("interior", (0, -12.8, 1.7), (0, 0, 1.2), 35),
    ("aisle", (-17.5, -11.0, 1.7), (0, 0, 1.2), 35),
    ("checkout", (-15.0, -13.5, 1.7), (-15.0, -10.0, 1.0), 35),
    ("checkout_overview", (-18.5, -12.0, 3.2), (-5.0, -10.0, 1.0), 24),
    ("checkout_close", (-17.5, -11.4, 2.4), (-15.0, -10.0, 1.2), 35),
    ("seasonal_fill", (18.5, -12.0, 2.8), (14.0, -12.4, 1.2), 35),
    ("bakery_fill", (4.0, 1.0, 2.4), (0.0, 9.0, 1.0), 35),
    ("produce_fill", (-14.0, 2.0, 2.2), (-12.0, 12.6, 1.0), 35),
    ("deli_fill", (3.0, 0.5, 2.4), (0.0, 5.0, 1.0), 35),
    ("interior_wide", (0.0, -13.2, 3.0), (0.0, 4.0, 1.4), 24),
]
scene.render.engine = "BLENDER_WORKBENCH"
scene.display.shading.light = "STUDIO"
scene.display.shading.color_type = "MATERIAL"
scene.render.resolution_x = 1400
scene.render.resolution_y = 1000

for name, loc, target, lens in views:
    cam.location = loc
    cam_data.lens = lens
    look_at(cam, target)
    scene.render.filepath = os.path.join(PREVIEWS, f"supermarket_{name}.png")
    bpy.ops.render.render(write_still=True)
    print("RENDERED", name)

# Top plan: hide ceiling panels so the floor layout reads.
ceiling_objs = [o for o in bpy.data.objects if o.name.startswith("SM_CeilingPanel_4x4")]
for o in ceiling_objs:
    o.hide_render = True
cam_data.type = "ORTHO"
cam_data.ortho_scale = 55.0
cam.location = (0, 0, 40)
cam.rotation_euler = (0, 0, 0)
scene.render.filepath = os.path.join(PREVIEWS, "supermarket_top.png")
bpy.ops.render.render(write_still=True)
print("RENDERED top")
for o in ceiling_objs:
    o.hide_render = False

# Full showcase FBX for Unity.
bpy.ops.object.select_all(action="DESELECT")
meshes = [o for o in bpy.data.objects if o.type == "MESH"]
for obj in meshes:
    obj.select_set(True)
if meshes:
    bpy.context.view_layer.objects.active = meshes[0]
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(BASE, "Supermarket.fbx"),
        use_selection=True,
        object_types={"MESH"},
        apply_scale_options="FBX_SCALE_ALL",
        global_scale=1.0,
        use_mesh_modifiers=True,
        bake_space_transform=False,
        axis_forward="-Z",
        axis_up="Y",
    )
    print("EXPORTED_FULL", len(meshes))

# Per-kit FBX: use the mesh data of the first placed duplicate, at origin.
kit_bases = [
    "SM_FloorPanel_4x4", "SM_WallPanel_4m", "SM_CeilingPanel_4x4",
    "SM_Beam_4m", "SM_Duct_4m", "SM_LightStrip_4m",
    "SM_Gondola_3m", "SM_GondolaEndcap_1m",
    "SM_FridgeUpright_2m", "SM_ChestFreezer_2m",
    "SM_CheckoutLane_2m5", "SM_EntranceDoors_8m", "SM_Canopy_8m",
    "SM_Pallet_120x80", "SM_Cart", "SM_Basket", "SM_Crate",
    "SM_Sign_LIDL", "SM_Sign_ThisLidlLife",
] + [f"SM_ProductBox_{c}" for c in "ABCDEF"]

for base in kit_bases:
    src = next((o for o in bpy.data.objects if o.name.startswith(base) and o.type == "MESH"), None)
    if src is None:
        print("MISSING_KIT", base)
        continue
    tmp = bpy.data.objects.new(base, src.data)
    scene.collection.objects.link(tmp)
    tmp.location = (0, 0, 0)
    tmp.rotation_euler = (0, 0, 0)
    bpy.ops.object.select_all(action="DESELECT")
    tmp.select_set(True)
    bpy.context.view_layer.objects.active = tmp
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(FBX_DIR, base + ".fbx"),
        use_selection=True,
        object_types={"MESH"},
        apply_scale_options="FBX_SCALE_ALL",
        global_scale=1.0,
        use_mesh_modifiers=True,
        bake_space_transform=False,
        axis_forward="-Z",
        axis_up="Y",
    )
    print("EXPORTED_KIT", base)
    bpy.data.objects.remove(tmp, do_unlink=True)

# Save the final master.
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(BASE, "Supermarket.blend"))
print("SAVED_BLEND", os.path.join(BASE, "Supermarket.blend"))