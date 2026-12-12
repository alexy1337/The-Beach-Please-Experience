import bpy
import os
from collections import defaultdict
from mathutils import Vector

BASE = "/home/vlad/Selly_hackathon/harta_nib/The-Beach-Please-Experience/Assets/Models/Supermarket"
BLEND = os.path.join(BASE, "Supermarket.blend")

bpy.ops.wm.open_mainfile(filepath=BLEND)
SHOWCASE = bpy.data.collections.get("SM_Showcase")
PRODUCTS = bpy.data.collections.get("SM_Showcase_Products")
PROPS = bpy.data.collections.get("SM_Showcase_Props")
for name, c in (("SM_Showcase", SHOWCASE), ("SM_Showcase_Products", PRODUCTS), ("SM_Showcase_Props", PROPS)):
    if c is None:
        raise RuntimeError("Missing collection: " + name)


def mat(name):
    m = bpy.data.materials.get(name)
    if m is None:
        raise RuntimeError("Missing material: " + name)
    return m


def _finalize(obj, name, target, material):
    obj.name = name
    for c in list(obj.users_collection):
        c.objects.unlink(obj)
    target.objects.link(obj)
    if material is not None:
        obj.data.materials.clear()
        obj.data.materials.append(material)
    return obj


def box(name, size, loc, material, target=PROPS, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc, rotation=rot)
    o = bpy.context.object
    o.dimensions = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    return _finalize(o, name, target, material)


def cyl(name, radius, depth, loc, material, target=PROPS, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cylinder_add(radius=radius, depth=depth, location=loc, rotation=rot)
    o = bpy.context.object
    return _finalize(o, name, target, material)


def sphere(name, radius, loc, material, target=PROPS):
    bpy.ops.mesh.primitive_uv_sphere_add(radius=radius, location=loc, segments=12, ring_count=8)
    o = bpy.context.object
    return _finalize(o, name, target, material)


def cone(name, r1, r2, depth, loc, material, target=PROPS, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cone_add(radius1=r1, radius2=r2, depth=depth, location=loc, rotation=rot)
    o = bpy.context.object
    return _finalize(o, name, target, material)


def ring(name, major, minor, loc, material, target=PROPS, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_torus_add(major_radius=major, minor_radius=minor, location=loc, rotation=rot)
    o = bpy.context.object
    return _finalize(o, name, target, material)


def join_by_material(collection, prefix, out_prefix):
    objs = [o for o in collection.objects if o.name.startswith(prefix) and o.type == "MESH"]
    groups = defaultdict(list)
    for o in objs:
        m = o.data.materials[0].name if o.data.materials else "NONE"
        groups[m].append(o)
    for m, group in groups.items():
        if len(group) < 2:
            continue
        bpy.ops.object.select_all(action="DESELECT")
        for o in group:
            o.select_set(True)
        bpy.context.view_layer.objects.active = group[0]
        bpy.ops.object.join()
        j = bpy.context.view_layer.objects.active
        j.name = f"{out_prefix}_{m}"
    print(f"JOINED {prefix}: {len(objs)} objects -> {len(groups)} material groups")


# ---------------------------------------------------------------- checkout
lane_xs = [-15.0, -9.0, -5.0, 5.0, 9.0, 15.0]
for c in lane_xs:
    # Three freestanding self-service units in front of each staffed lane.
    for i, dx in enumerate((-1.2, 0.0, 1.2)):
        x = c + dx
        box(f"FILL_SelfBase_{c:+.0f}_{i}", (1.05, 0.9, 0.08), (x, -11.35, 0.04), mat("SM_MetalBlack"))
        box(f"FILL_SelfUnit_{c:+.0f}_{i}", (1.0, 0.8, 1.35), (x, -11.35, 0.715), mat("SM_MetalWhite"))
        box(f"FILL_SelfScreen_{c:+.0f}_{i}", (1.1, 0.12, 0.18), (x, -11.35, 1.40), mat("SM_OffWhite"))
        box(f"FILL_SelfGlow_{c:+.0f}_{i}", (0.82, 0.02, 0.10), (x, -11.29, 1.41), mat("SM_EmissiveWhite"))
        box(f"FILL_SelfTop_{c:+.0f}_{i}", (1.05, 0.85, 0.08), (x, -11.35, 1.40), mat("SM_MetalSilver"))
    # Staffed till on the lane counter.
    box(f"FILL_TillBase_{c:+.0f}", (0.75, 0.65, 0.08), (c - 1.7, -10.0, 1.52), mat("SM_MetalBlack"))
    box(f"FILL_Till_{c:+.0f}", (0.7, 0.6, 0.9), (c - 1.7, -10.0, 1.97), mat("SM_MetalSilver"))
    box(f"FILL_TillScreen_{c:+.0f}", (0.5, 0.35, 0.12), (c - 1.7, -10.0, 2.45), mat("SM_OffWhite"))
    box(f"FILL_TillGlow_{c:+.0f}", (0.35, 0.20, 0.04), (c - 1.7, -10.0, 2.47), mat("SM_EmissiveWhite"))
    # Conveyor strip and queue tape.
    box(f"FILL_Conveyor_{c:+.0f}", (2.7, 0.55, 0.08), (c, -10.45, 1.53), mat("SM_MetalBlack"))
    box(f"FILL_QueueTapeA_{c:+.0f}", (3.9, 0.18, 0.012), (c, -11.95, 0.012), mat("SM_Yellow"))
    box(f"FILL_QueueTapeB_{c:+.0f}", (3.9, 0.18, 0.012), (c, -12.30, 0.012), mat("SM_Yellow"))
    for px in (c - 2.0, c + 2.0):
        cyl(f"FILL_QueuePost_{c:+.0f}_{px:+.0f}", 0.045, 1.05, (px, -12.55, 0.525), mat("SM_MetalBlack"))

# Queue sign and checkout hanging sign.
box("FILL_CheckoutSign", (6.0, 0.18, 0.9), (0.0, -11.1, 3.75), mat("SM_OffWhite"))
box("FILL_CheckoutSignGlow", (5.2, 0.02, 0.55), (0.0, -11.0, 3.76), mat("SM_EmissiveWhite"))

# ---------------------------------------------------------------- entrance
box("FILL_DoorFrameL", (0.25, 0.45, 3.35), (-6.12, -14.0, 1.675), mat("SM_MetalBlack"))
box("FILL_DoorFrameR", (0.25, 0.45, 3.35), (6.12, -14.0, 1.675), mat("SM_MetalBlack"))
box("FILL_DoorHeader", (12.5, 0.45, 0.35), (0.0, -14.0, 3.35), mat("SM_MetalBlack"))
box("FILL_AirCurtain", (11.8, 0.18, 0.9), (0.0, -13.95, 2.70), mat("SM_Glass"))

# Cart corral racks, one each side of the entrance path.
for side in (-1.0, 1.0):
    x0 = side * 8.2
    x1 = side * 15.2
    mid = (x0 + x1) * 0.5
    length = abs(x1 - x0)
    for x in [x0 + i * 1.8 for i in range(int(length / 1.8) + 1)]:
        cyl(f"FILL_CorralPost_{side:+.0f}_{x:+.1f}", 0.05, 1.1, (x, -13.95, 0.55), mat("SM_MetalBlack"))
    box(f"FILL_CorralRailA_{side:+.0f}", (length, 0.12, 0.12), (mid, -13.95, 1.02), mat("SM_MetalBlack"))
    box(f"FILL_CorralRailB_{side:+.0f}", (length, 0.12, 0.12), (mid, -13.95, 1.45), mat("SM_MetalBlack"))
    box(f"FILL_CorralShelf_{side:+.0f}", (length, 0.55, 0.10), (mid, -13.95, 0.55), mat("SM_MetalSilver"))

# Alternating caution stripes at the doors.
for i, x in enumerate((-4.5, -3.0, -1.5, 0.0, 1.5, 3.0, 4.5)):
    m = mat("SM_Yellow") if i % 2 == 0 else mat("SM_MetalBlack")
    box(f"FILL_Caution_{i}", (1.25, 0.28, 0.012), (x, -14.55, 0.012), m)

# Interior entrance sign, using the existing LIDL sign mesh.
sign_src = bpy.data.objects.get("SM_Sign_LIDL.001")
if sign_src is not None:
    s = sign_src.copy()
    s.data = sign_src.data
    PROPS.objects.link(s)
    s.name = "FILL_EntranceSign"
    s.location = (0.0, -13.9, 2.7)
    s.scale = (0.85, 0.85, 0.85)

# ---------------------------------------------------------------- seasonal / beach island
cx, cy = 14.0, -12.4
box("FILL_SeasonalBase", (2.8, 1.1, 0.12), (cx, cy, 0.06), mat("SM_MetalBlack"))
box("FILL_SeasonalBack", (2.8, 0.10, 1.95), (cx, cy + 0.50, 1.02), mat("SM_OffWhite"))
box("FILL_SeasonalSideL", (0.10, 1.10, 1.95), (cx - 1.35, cy, 1.02), mat("SM_MetalBlack"))
box("FILL_SeasonalSideR", (0.10, 1.10, 1.95), (cx + 1.35, cy, 1.02), mat("SM_MetalBlack"))
for i, z in enumerate((0.38, 0.78, 1.18, 1.58)):
    box(f"FILL_SeasonalShelf_{i}", (2.8, 1.0, 0.08), (cx, cy, z), mat("SM_WoodLight"))
    for j, dx in enumerate((-1.05, 0.0, 1.05)):
        body = ["SM_ProductBlue", "SM_ProductGreen", "SM_ProductYellow", "SM_ProductPink"][i % 4]
        box(f"FILL_SeasonalProd_{i}_{j}", (0.55, 0.38, 0.38), (cx + dx, cy - 0.10, z + 0.24), mat(body))
        box(f"FILL_SeasonalTag_{i}_{j}", (0.28, 0.02, 0.16), (cx + dx, cy - 0.52, z + 0.24), mat("SM_Yellow"))
# Side sign facing the checkout/east approach.
box("FILL_SeasonalSign", (0.14, 2.0, 0.90), (cx + 1.42, cy, 2.15), mat("SM_OffWhite"))
box("FILL_SeasonalSignGlow", (0.18, 2.10, 0.18), (cx + 1.50, cy, 2.15), mat("SM_Yellow"))
# Umbrella, swim rings, and beach ball make the island read as seasonal/beach.
cyl("FILL_UmbrellaPole", 0.04, 2.6, (11.5, -13.3, 1.3), mat("SM_MetalBlack"))
cone("FILL_UmbrellaCanopy", 1.35, 0.0, 0.8, (11.5, -13.3, 2.75), mat("SM_Blue"))
ring("FILL_SwimRing_Blue", 0.55, 0.08, (12.0, -12.9, 0.12), mat("SM_Blue"))
ring("FILL_SwimRing_Red", 0.45, 0.07, (12.6, -13.15, 0.10), mat("SM_Red"))
ring("FILL_SwimRing_Yellow", 0.50, 0.07, (15.8, -12.9, 0.11), mat("SM_Yellow"))
sphere("FILL_BeachBall", 0.35, (15.9, -13.2, 0.35), mat("SM_Yellow"))

# ---------------------------------------------------------------- bakery island (center back)
bx, by = 0.0, 9.0
box("FILL_BakeryBase", (3.2, 1.2, 0.16), (bx, by, 0.08), mat("SM_Wood"))
box("FILL_BakeryBack", (3.2, 0.10, 1.75), (bx, by + 0.55, 1.03), mat("SM_Glass"))
box("FILL_BakerySideL", (0.10, 1.20, 1.75), (bx - 1.55, by, 1.03), mat("SM_Glass"))
box("FILL_BakerySideR", (0.10, 1.20, 1.75), (bx + 1.55, by, 1.03), mat("SM_Glass"))
for i, z in enumerate((0.55, 1.05, 1.45)):
    box(f"FILL_BakeryShelf_{i}", (3.1, 1.05, 0.08), (bx, by, z), mat("SM_MetalBlack"))
    for j, dx in enumerate((-1.15, 0.0, 1.15)):
        body = ["SM_ProductYellow", "SM_ProductRed", "SM_ProductBlue", "SM_ProductGreen"][i % 4]
        box(f"FILL_BakeryProd_{i}_{j}", (0.62, 0.42, 0.34), (bx + dx, by - 0.10, z + 0.24), mat(body))
        box(f"FILL_BakeryTag_{i}_{j}", (0.30, 0.02, 0.16), (bx + dx, by - 0.55, z + 0.24), mat("SM_Yellow"))
box("FILL_BakerySign", (2.6, 0.14, 0.75), (bx, by - 0.68, 2.05), mat("SM_OffWhite"))

# ---------------------------------------------------------------- produce island (northwest, between wall gondolas)
px, py = -12.0, 12.6
box("FILL_ProduceBase", (2.0, 1.0, 0.16), (px, py, 0.08), mat("SM_Wood"))
box("FILL_ProduceTop", (2.2, 1.2, 0.10), (px, py, 1.18), mat("SM_WoodLight"))
for i in range(5):
    cx0 = px - 0.75 + (i % 3) * 0.75
    cy0 = py - 0.25 + (i // 3) * 0.55
    box(f"FILL_ProduceCrate_{i}", (0.62, 0.55, 0.42), (cx0, cy0, 0.42), mat("SM_WoodLight"))
    sphere(f"FILL_ProduceApple_{i}", 0.16, (cx0, cy0, 0.78), mat("SM_ProductRed"))
    sphere(f"FILL_ProduceOrange_{i}", 0.15, (cx0 + 0.18, cy0, 0.76), mat("SM_ProductYellow"))
box("FILL_ProduceSign", (1.7, 0.12, 0.55), (px, py - 0.58, 1.42), mat("SM_OffWhite"))

# ---------------------------------------------------------------- deli counter (center aisle, south of bakery)
dx, dy = 0.0, 5.0
box("FILL_DeliBase", (2.2, 1.1, 0.16), (dx, dy, 0.08), mat("SM_Wood"))
box("FILL_DeliTop", (2.4, 1.3, 0.10), (dx, dy, 1.28), mat("SM_WoodLight"))
box("FILL_DeliBack", (2.2, 0.10, 1.55), (dx, dy + 0.55, 0.95), mat("SM_Glass"))
box("FILL_DeliSideL", (0.10, 1.10, 1.55), (dx - 1.05, dy, 0.95), mat("SM_Glass"))
box("FILL_DeliSideR", (0.10, 1.10, 1.55), (dx + 1.05, dy, 0.95), mat("SM_Glass"))
for i, z in enumerate((0.55, 1.00)):
    box(f"FILL_DeliShelf_{i}", (2.1, 1.0, 0.08), (dx, dy, z), mat("SM_MetalBlack"))
    for j, sx in enumerate((-0.85, 0.0, 0.85)):
        box(f"FILL_DeliProd_{i}_{j}", (0.55, 0.40, 0.32), (dx + sx, dy - 0.10, z + 0.22), mat("SM_ProductRed" if i == 0 else "SM_ProductBlue"))
box("FILL_DeliSign", (2.0, 0.12, 0.60), (dx, dy - 0.62, 1.75), mat("SM_OffWhite"))

# ---------------------------------------------------------------- north end endcaps
for side, x in (("L", -17.5), ("R", 17.5)):
    box(f"FILL_NorthEndcap_{side}", (1.25, 1.25, 2.0), (x, 12.3, 1.0), mat("SM_MetalWhite"))
    for i, z in enumerate((0.45, 1.05, 1.55)):
        box(f"FILL_NorthEndcapShelf_{side}_{i}", (1.15, 1.15, 0.08), (x, 12.3, z), mat("SM_MetalBlack"))
        for j, sx in enumerate((-0.45, 0.0, 0.45)):
            box(f"FILL_NorthEndcapProd_{side}_{i}_{j}", (0.42, 0.34, 0.30), (x + sx, 12.3 - 0.10, z + 0.22), mat("SM_ProductGreen" if i % 2 else "SM_ProductYellow"))

# ---------------------------------------------------------------- ceiling fixtures
for i, x in enumerate((-16.0, -8.0, 0.0, 8.0, 16.0)):
    for j, y in enumerate((-12.0, -8.0, -4.0, 0.0, 4.0, 8.0, 12.0)):
        box(f"FILL_CeilingLight_{i}_{j}", (1.25, 0.22, 0.10), (x, y, 4.44), mat("SM_EmissiveWhite"))
        box(f"FILL_CeilingHousing_{i}_{j}", (1.45, 0.42, 0.12), (x, y, 4.49), mat("SM_MetalBlack"))
# Sprinkler heads and exhaust fans.
for i, x in enumerate((-12.0, -4.0, 4.0, 12.0)):
    for j, y in enumerate((-8.0, 0.0, 8.0)):
        cyl(f"FILL_Sprinkler_{i}_{j}", 0.075, 0.12, (x, y, 4.42), mat("SM_MetalSilver"))
for i, (x, y) in enumerate(((-12.0, -6.0), (0.0, -6.0), (12.0, -6.0), (-12.0, 6.0), (0.0, 6.0), (12.0, 6.0))):
    cyl(f"FILL_ExhaustFan_{i}", 0.42, 0.28, (x, y, 4.28), mat("SM_MetalSilver"), rot=(0, 0, 0))

# ---------------------------------------------------------------- floor seams
for i, x in enumerate(range(-16, 20, 4)):
    box(f"FILL_FloorSeamX_{i}", (0.06, 28.0, 0.012), (x, 0.0, 0.006), mat("SM_ConcreteDark"))
for i, y in enumerate(range(-12, 16, 4)):
    box(f"FILL_FloorSeamY_{i}", (40.0, 0.06, 0.012), (0.0, y, 0.006), mat("SM_ConcreteDark"))

# ---------------------------------------------------------------- products on empty gondolas 25-33
src_center = Vector((-6.0, 4.0, 0.0))  # gondola 24
src_products = [o for o in PRODUCTS.objects if o.name.startswith("product_SM_Gondola_3m.024_")]
print("SRC_PRODUCTS", len(src_products))
empty = [
    (25, -6.0, 9.0, 0.0),
    (26, 6.0, -6.0, 0.0),
    (27, 6.0, -1.0, 0.0),
    (28, 6.0, 4.0, 0.0),
    (29, 6.0, 9.0, 0.0),
    (30, 12.0, -6.0, 0.0),
    (31, 12.0, -1.0, 0.0),
    (32, 12.0, 4.0, 0.0),
    (33, 12.0, 9.0, 0.0),
]
for idx, x, y, z in empty:
    new_center = Vector((x, y, z))
    for o in src_products:
        if o.parent is not None:
            raise RuntimeError("Product is parented: " + o.name)
        n = o.copy()
        n.data = o.data
        PRODUCTS.objects.link(n)
        n.name = o.name.replace(".024_", f".{idx:03d}_")
        n.location = new_center + (o.location - src_center)
        n.rotation_euler = o.rotation_euler
        n.rotation_mode = o.rotation_mode
print("COPIED_PRODUCTS", len(src_products) * len(empty))

# ---------------------------------------------------------------- merge fills by material
join_by_material(PROPS, "FILL_", "FILL")
join_by_material(PRODUCTS, "product_", "PRODUCT")

# ---------------------------------------------------------------- save
bpy.ops.wm.save_as_mainfile(filepath=BLEND)
print("SAVED_FILL", BLEND)
print("OBJECTS_AFTER", len(bpy.data.objects))
print("MESHES_AFTER", len(bpy.data.meshes))