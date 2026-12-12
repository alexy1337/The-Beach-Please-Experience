# Nibiru Lidl — supermarket blockout (Unity 6.7 / Blender 5.3)

A game-ready **blockout** of the Lidl at Nibiru (Costinești, in front of/next to
the shipwreck on the promontory). The layout follows the first-hand account and
reference photos: normal supermarket aisles, a wide product range, trolleys at
the entrance, and self-service checkout. Exact store dimensions are not
published, so the dimensions below are comparison/rough estimates based on the
photos and typical retail fixtures, not an architectural survey.

## Scale basis

| Item | Value |
|---|---|
| Sales floor | 40 × 28 m (1,120 m²) |
| Ceiling | 4.5 m |
| Entrance opening | 12 m wide |
| Canopy | 12 m wide × 5 m deep × 3.5 m high |
| Gondola | 3.6 m long × 1.2 m deep × 2.0 m high |
| Endcap | 1.2 × 1.2 × 2.0 m |
| Checkout lane | 3.0 m long × 0.8 m deep; counter ~1.1 m high |
| Upright fridge | 2.2 m wide × 0.9 m deep × 2.1 m high |
| Chest freezer | 2.2 m wide × 1.0 m deep × 1.1 m high |
| Wall/floor/ceiling panels | 4 × 4 m modules, 0.2 m/0.15 m/0.19 m thick |

The store is intentionally large enough for a VR blockout: 1,120 m² is a
realistic supermarket sales floor, not a convenience-store footprint. The model
is low-poly and untextured; it is for layout, scale, and lighting, not final
surface detail.

## Scale evidence

Lidl publishes/uses roughly these ranges:

- Belgium: standard format 1,330 m²; 40–50 stores under 900 m².
- Luxembourg: average 1,366 m² in 2026, targeting 1,466 m².
- Italy: standard ~1,400 m² sales area plus 100 parking spaces; urban stores
  can drop to ~800 m² by giving up parking.
- France: average 800–1,000 m²; the largest French store is 1,600 m².

This blockout is 1,120 m² of sales floor (40 × 28 m), which sits inside the
800–1,400 m² band and just under the 1,330 m² Belgium standard. It is big
enough for a full supermarket layout: 33 gondolas, 6 checkout lanes, 6 upright
fridges, and freezers all fit without collapsing the aisles.

Fixture comparisons used for the blockout: main aisles 1.8–2.4 m, secondary
aisles 1.5–1.8 m, perimeter aisles 2.4–3.0 m; gondola height 1.5–2.1 m, with
3.6–4.8 m runs common. The gondola here is 2.0 m high and 3.6 m long. The
gondola rows are 6 m centre-to-centre with 1.2 m depth, leaving about 4.8 m of
clear width per aisle — above the 1.8–2.4 m main-aisle target. The blockout does
not model every corridor width individually, but the grid is not tighter than a
standard supermarket.

Sources: Brussels Times on Lidl's 1,330 m² Belgian standard
(https://www.brusselstimes.com/95933/lidl-pursues-expansion-in-belgium);
Chronicle.lu on the 1,366 m² Luxembourg average
(https://www.chronicle.lu/category/shopping-1/64035-marking-25-years-lidl-luxembourg-targets-19-stores-by-2030);
Il Sole 24 Ore on Lidl Italia's ~1,400 m² standard / 800 m² urban format
(https://en.ilsole24ore.com/art/city-urban-regeneration-also-passes-gdo-lidl-quota-800-stores-AIkWfIXB);
ESM Magazine on the 800–1,000 m² average and 1,600 m² largest French store
(https://www.esmmagazine.com/retail/lidl-opens-double-size-supermarket-in-france-8513);
GROVE Retail Design and Aaditya Interior for aisle/gondola comparisons.

## Scene contents

- 33 gondolas (perimeter, north wall, and central rows), each stocked with
  product boxes; 6 endcaps. The fill pass copied the existing 64-product
  pattern onto the nine gondolas that were empty.
- 6 checkout lanes. Each lane has a staffed till, conveyor strip, three
  freestanding self-service units in front, queue tape, and two queue posts.
  The real store has ~20 self-service cases; this blockout uses 18 self-service
  units plus 6 staffed lanes.
- 6 upright fridges along the north wall; 3 back chest freezers plus 3 central
  chest freezers (some rotated).
- 4 pallets and 3 crates in the west stocking area; 4 carts and 4 baskets near
  the entrance.
- Entrance canopy, 12 m glass door wall, door frames, air curtain, cart corrals,
  alternating caution stripes, fascia sign, ceiling sign, ceiling beams/ducts/
  light strips, and a 40 × 28 m floor/ceiling panel grid.
- **Second customer entrance** on the front wall bay x 14–18: 3.3 m glazed
  opening, flat canopy on two posts, exterior and interior mats, sill. The real
  store has two accesses (street side by day, festival side by night); this is
  the second one, 14 m east of the main door.
- **Back of house** behind the north wall, x 12–20, y 14.12–20.12 (48 m²):
  sealed annex with a 1.6 m staff door from the north-east sales-floor
  corridor, office with desk/cabinet, WC with pan and basin, two stockroom
  racks, three pallets with cartons, and ceiling light strips. Matches the real
  store's reception, goods storage, offices and toilets, which the blockout
  previously omitted. Verified enclosed by raycast (0 escapes from 30 rays).
- Generic service/seasonal fill: a bakery island at the center back, a produce
  crate island northwest, a deli glass case center-aisle, and a seasonal/beach
  island near the checkout with a shelf, umbrella, swim rings, beach ball,
  and side sign.
- Ceiling fill: recessed light fixtures, housings, sprinkler heads, and exhaust
  fans. Floor fill: 4 m tile seams and checkout queue tape.
- Product boxes are variants A–C; D–F were not present in the source backup.

The fill pass merged the 400 fill objects and 2,112 product objects by material
into 17 fill groups and 12 product groups. The committed master is **459 objects**
(450 meshes + 7 cameras + 2 lights); the full FBX exports **450 meshes**. Unity prefab/scene:
**450 renderers**, **936 materials**, bounds center `(0, 2.42, 3.00)`,
extents `(35.00, 2.83, 25.00)` (includes the 70 × 50 m plaza; the sales floor
itself is 40 × 28 m).

## Files

- `Supermarket.blend` — Blender master with the full layout, materials, and
  showcase. This is the source of truth.
- `Supermarket.blend1` — Blender backup of the previous master; the finalize
  script uses it only when the master is missing.
- `Supermarket.fbx` — full showcase export for Unity (450 meshes).
- `FBX/*.fbx` — per-kit exports for modular use: floor/wall/ceiling panels,
  beams, ducts, light strips, gondola, endcap, fridge, chest freezer, checkout
  lane, doors, canopy, pallet, cart, basket, crate, two signs, and product
  boxes A–C.
- `fill_supermarket_missing.py` — one-time generic fill: checkout tills/self
  service/queue, entrance details, seasonal/beach island, bakery, produce, deli,
  ceiling/floor fill, and products on the nine empty gondolas. It merges fills
  and products by material. Run it on the pre-fill master; it is not idempotent.
- `finalize_supermarket.py` — opens the master (or the backup), ensures six
  checkout lanes, renders the preview set (11 views plus a top plan), exports
  the full and per-kit FBX, and saves the master.
- `Previews/supermarket/supermarket_{superhero,interior,aisle,checkout,checkout_overview,checkout_close,seasonal_fill,bakery_fill,produce_fill,deli_fill,interior_wide,top}.png`
  — Workbench previews.

## Unity

- `Assets/Prefabs/Environment/Supermarket.prefab` — full-model prefab.
- `Assets/Scenes/Supermarket.unity` — preview scene: prefab instance,
  `Main Camera` at `(0, 3.0, -13.2)` looking toward `(0, 4.0, 1.4)`, an
  `Overview Camera` at `(0, 20, -55)`, a `Front Camera` at `(0, 3.5, -65)`
  looking toward `(0, 2.0, -14)` (FOV 50), a directional light at `50,-30`, an
  `Interior Light` point at `(0, 3, -6)` (intensity 25), a `Foreground
  Light` point at `(0, 2.5, -12.5)` (intensity 20), `Aisle Light Left` /
  `Aisle Light Right` points at `(-12, 3, -2)` / `(12, 3, -2)` (intensity 18,
  range 22), and a `Side Camera` at `(-6, 2.2, -11)` looking toward
  `(0, 1.5, 4)` (FOV 55). `Capture` writes `/tmp/supermarket_unity.png`
  (interior), `/tmp/supermarket_unity_exterior.png` (overview),
  `/tmp/supermarket_unity_front.png` (front-left three-quarter), and
  `/tmp/supermarket_unity_side.png` (lower side/central floor view).
- `Assets/Editor/SupermarketPrefabBuilder.cs` — editor menu
  `Beach Please/Supermarket/Build prefab & scene`, `Inspect`, and `Verify`.
  The builder imports the FBX, creates the prefab, marks all renderers static
  for static batching, and saves the scene.

Verified: `SupermarketVerify: scene=Assets/Scenes/Supermarket.unity,
root=True, instance=True, renderers=450, camera=True, light=True,
interiorLight=True, foregroundLight=True, frontCamera=True`.
Build log: `renderers=450, materials=936, bounds=Center (0, 2.42, 3.00),
Extents (35, 2.83, 25)`.

The full prefab is a **blockout**; 450 renderers / 936 materials is a practical
blockout count, but it is still not a final VR optimization target. Use the
per-kit FBX files and a modular scene for final optimization, add LODs, and keep
static batching enabled. The current scene is good for walking/blockout checks
and lighting.

## Rebuild / re-export

```bash
cd /home/vlad/Selly_hackathon/harta_nib/The-Beach-Please-Experience/Assets/Models/Supermarket
/usr/bin/blender -b -P finalize_supermarket.py
```

The script prefers `Supermarket.blend`; it adds the two extra checkout lanes
only if the opened file has exactly four. Then re-run the Unity builder:

```bash
/home/vlad/Unity/Hub/Editor/6000.7.0f1-x86_64/Editor/Unity -batchmode -quit \
  -projectPath /home/vlad/Selly_hackathon/harta_nib/The-Beach-Please-Experience \
  -executeMethod SupermarketPrefabBuilder.Build
```

To re-run the generic fill, restore the pre-fill master first, then:

```bash
/usr/bin/blender -b -P fill_supermarket_missing.py
/usr/bin/blender -b -P finalize_supermarket.py
```

The committed `Supermarket.blend` is already filled. Do not run
`fill_supermarket_missing.py` on it again; it would duplicate the fill and
product copies.

For geometry edits, open `Supermarket.blend` in Blender 5.3 and edit the
showcase; `finalize_supermarket.py` will re-export the FBX and previews.