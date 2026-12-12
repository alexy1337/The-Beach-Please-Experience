using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

/// <summary>
/// Pregateste roata mare (instanta lui wheel.fbx) pentru VR:
/// collidere pe suport, platforma, gard (cu deschidere la cabina) si cos; in fiecare cabina
/// podea, pereti cu usi pe ambele capete, stalpul din mijloc si un
/// TeleportationAnchor in fiecare cabina, plus componenta FerrisWheel.
/// Se poate rula din nou: reface doar ce a pus el.
/// </summary>
public static class FerrisWheelSetup
{
    const float FloorThickness = 0.1f;
    const float RailHeight = 1.0f;
    const float RailThickness = 0.06f;

    [MenuItem("Beach Please/Setup Ferris Wheel")]
    static void Menu()
    {
        var root = Selection.activeGameObject != null ? Selection.activeGameObject.transform : null;
        while (root != null && root.Find("cabin") == null) root = root.parent;
        if (root == null) root = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).FirstOrDefault(t => t.Find("cabin") != null && t.Find("wheel") != null);
        if (root == null) { EditorUtility.DisplayDialog("Ferris Wheel", "Nu am gasit roata (un obiect cu copiii 'cabin' si 'wheel').", "OK"); return; }
        Debug.Log(Setup(root.gameObject));
    }

    internal static string Setup(GameObject rootGo)
    {
        var root = rootGo.transform;
        Undo.RegisterFullObjectHierarchyUndo(rootGo, "Setup Ferris Wheel");

        // 1. Colliderul pus de mana pe radacina era 1x1x1 in centru: il scoatem
        foreach (var bc in rootGo.GetComponents<BoxCollider>()) Undo.DestroyObjectImmediate(bc);

        // 2. Suportul, platforma cu scari si balustrada ei: collidere pe forma exacta.
        //    Asa treptele (15 cm) se pot urca mergand, iar intre picioarele suportului se poate trece.
        var mount = root.Find("mount");
        var old = mount.Find("_Colliders"); if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
        // balustrada platformei (block/fence) ramane fara collider: e continua in fata
        // cabinei (modelul n-are poarta), iar platforma are doar 35 cm
        var fenceMc = root.Find("block/fence")?.GetComponent<MeshCollider>();
        if (fenceMc != null) Undo.DestroyObjectImmediate(fenceMc);
        // suportul: collider pe forma lui (intre picioare se poate trece)
        var mountMc = mount.GetComponent<MeshCollider>();
        if (mountMc == null) mountMc = Undo.AddComponent<MeshCollider>(mount.gameObject);
        mountMc.sharedMesh = DoubleSided(mount.GetComponent<MeshFilter>().sharedMesh);

        // platforma: mesh-ul "stairs" n-are fata de sus, deci punem cutii invizibile.
        // Masuratorile sunt in coordonatele locale ale radacinii roatii (merg la orice scara):
        // podea de 0,39 m (la scara 0,47), cate o treapta pe fata si pe spate, perete pe o latura.
        var stairsMc = root.Find("block/stairs")?.GetComponent<MeshCollider>();
        if (stairsMc != null) Undo.DestroyObjectImmediate(stairsMc);
        var oldBase = root.Find("_BaseColliders"); if (oldBase != null) Undo.DestroyObjectImmediate(oldBase.gameObject);
        var baseGo = NewChild(root, "_BaseColliders").gameObject;
        AddBox(baseGo, new Vector3(0.215f, -8.085f, -1.86f), new Vector3(7.05f, 0.83f, 6.82f));  // podeaua
        AddBox(baseGo, new Vector3(0.215f, -8.29f, 1.87f), new Vector3(7.05f, 0.42f, 0.64f));    // treapta fata
        AddBox(baseGo, new Vector3(0.215f, -8.29f, -5.59f), new Vector3(7.05f, 0.42f, 0.64f));   // treapta spate
        AddBox(baseGo, new Vector3(-3.685f, -7.57f, -1.855f), new Vector3(0.75f, 1.86f, 6.63f)); // peretele
        AddBox(baseGo, new Vector3(4.52f, -8.11f, 2.07f), new Vector3(0.7f, 0.79f, 0.7f));       // cosul de gunoi

        // Gardul: cutii pe balustradele lui (masurate din mesh), de la podea pana sus,
        // cu cate o deschidere de 3,1 m in fata cabinei de jos (fata si spate).
        var oldFence = root.Find("_FenceColliders"); if (oldFence != null) Undo.DestroyObjectImmediate(oldFence.gameObject);
        var fenceGo = NewChild(root, "_FenceColliders").gameObject;
        const float fy0 = -7.67f, fy1 = -5.65f, ft = 0.2f; // de la podeaua platformei la mana curenta
        void Rail(float x0, float x1, float z0, float z1) =>
            AddBox(fenceGo, new Vector3((x0 + x1) / 2, (fy0 + fy1) / 2, (z0 + z1) / 2),
                   new Vector3(Mathf.Max(x1 - x0, ft), fy1 - fy0, Mathf.Max(z0 - z1, ft)));
        foreach (var z in new[] { 0f, -3.75f })
        {
            Rail(-7.3f, -6.2f, z, z);
            Rail(-3.3f, -1.55f, z, z);  // golul -1,55..1,55 = intrarea in cabina
            Rail(1.55f, 7.25f, z, z);
        }
        Rail(4.0f, 7.3f, 1.25f, 1.25f);
        Rail(4.0f, 7.3f, -5.0f, -5.0f);
        Rail(7.25f, 7.25f, 1.25f, -5.0f);

        // 3. Cabinele
        var cabinRoot = root.Find("cabin");
        var cabins = cabinRoot.Cast<Transform>().ToList();
        foreach (var cabin in cabins)
        {
            var prev = cabin.Find("_Ride"); if (prev != null) Undo.DestroyObjectImmediate(prev.gameObject);
            var cmesh = cabin.GetComponent<MeshFilter>().sharedMesh;
            var b = cmesh.bounds; // spatiul local al cabinei (include si bara de prindere de sus)
            var s = cabin.lossyScale;
            var ride = NewChild(cabin, "_Ride");

            // capsula propriu-zisa: varfurile din jumatatea de jos (fara bara de sus)
            float bodyTop = b.min.y + b.size.y * 0.45f; // peretele plin se termina aici, deasupra sunt ferestre
            var pod = new Bounds(); bool any = false;
            foreach (var v in cmesh.vertices)
                if (v.y < bodyTop) { if (!any) { pod = new Bounds(v, Vector3.zero); any = true; } else pod.Encapsulate(v); }
            float rx = pod.extents.x, rz = pod.extents.z;
            var c = pod.center;

            // podeaua invizibila sta la nivelul podelei din interior (nu la fundul carcasei),
            // ca sa stai IN cabina, nu deasupra ei
            float floorTop = b.min.y + b.size.y * 0.12f; // fundul bolului cabinei
            var floor = NewChild(ride, "Floor");
            floor.localPosition = new Vector3(c.x, floorTop - FloorThickness / s.y * 0.5f, c.z);
            floor.localScale = new Vector3(rx * 2 * 0.85f, FloorThickness / s.y, rz * 2 * 0.85f);
            floor.gameObject.AddComponent<BoxCollider>();

            // punctul de teleport: intre stalpul din mijloc si usa din fata
            var seat = NewChild(ride, "Seat");
            seat.localPosition = new Vector3(c.x, floorTop, c.z + rz * 0.45f);

            // peretii capsulei: segmente pe elipsa, de la podea pana la ferestre,
            // cu cate o usa de ~1,45 m (in unitatile modelului) pe fiecare capat (spre scarile din fata si din spate)
            var walls = NewChild(ride, "Walls").gameObject;
            const int seg = 20; const float door = 0.75f, wt = 0.08f; // usa ~1 m (la scara 0,71)
            float wy0 = floorTop - 0.1f, wy1 = bodyTop;
            for (int k = 0; k < seg; k++)
            {
                float a0 = k * Mathf.PI * 2 / seg, a1 = (k + 1) * Mathf.PI * 2 / seg;
                var p0 = new Vector3(c.x + Mathf.Cos(a0) * (rx - 0.05f), 0, c.z + Mathf.Sin(a0) * (rz - 0.05f));
                var p1 = new Vector3(c.x + Mathf.Cos(a1) * (rx - 0.05f), 0, c.z + Mathf.Sin(a1) * (rz - 0.05f));
                var mid = (p0 + p1) / 2;
                if (Mathf.Abs(mid.x - c.x) < door) continue; // usa
                var w = NewChild(walls.transform, "W" + k);
                var d = p1 - p0;
                w.localPosition = new Vector3(mid.x, (wy0 + wy1) / 2, mid.z);
                w.localRotation = Quaternion.LookRotation(d.normalized, Vector3.up);
                w.gameObject.AddComponent<BoxCollider>().size = new Vector3(wt, wy1 - wy0, d.magnitude + 0.06f);
            }
            // stalpul din mijlocul cabinei
            AddBox(walls, new Vector3(c.x, (wy0 + b.min.y + b.size.y * 0.75f) / 2, c.z),
                   new Vector3(0.3f, b.min.y + b.size.y * 0.75f - wy0, 0.3f));

            var anchor = floor.gameObject.AddComponent<TeleportationAnchor>();
            anchor.teleportAnchorTransform = seat;
            anchor.matchOrientation = MatchOrientation.None;
            anchor.interactionLayers = InteractionLayerMask.GetMask("Default", "Teleport");

            // Fara balustrade fizice: te impiedicau sa intri si urcai pe ele.
            // FerrisWheel te tine in cabina cat timp ea e sus.
        }

        // 4. Nimic static: roata se misca
        foreach (var t in root.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);

        // 5. Componenta care invarte roata si poarta pasagerii
        var fw = rootGo.GetComponent<FerrisWheel>();
        if (fw == null) fw = Undo.AddComponent<FerrisWheel>(rootGo);
        fw.wheel = root.Find("wheel");
        fw.cabins = cabins;
        EditorUtility.SetDirty(fw);

        // 6. Gravitatie pe rig: fara ea, dupa ce urci scarile nu mai cobori
        //    (si JumpProvider da eroarea "Could not find Gravity Provider")
        var jump = Object.FindAnyObjectByType<UnityEngine.XR.Interaction.Toolkit.Locomotion.Jump.JumpProvider>(FindObjectsInactive.Include);
        var existing = Object.FindAnyObjectByType<UnityEngine.XR.Interaction.Toolkit.Locomotion.Gravity.GravityProvider>(FindObjectsInactive.Include);
        if (existing != null && !existing.gameObject.activeSelf) { Undo.RecordObject(existing.gameObject, "Gravity on"); existing.gameObject.SetActive(true); }
        if (jump != null && existing == null)
        {
            var g = new GameObject("Gravity");
            Undo.RegisterCreatedObjectUndo(g, "Setup Ferris Wheel");
            g.transform.SetParent(jump.transform.parent, false);
            Undo.AddComponent<UnityEngine.XR.Interaction.Toolkit.Locomotion.Gravity.GravityProvider>(g);
        }
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(rootGo.scene);
        return "Ferris Wheel: " + cabins.Count + " cabine pregatite, collidere pe suport, platforma, gard si cabine.";
    }

    // Unele piese din model au normalele intoarse (scarile: fetele privesc in jos),
    // iar fizica loveste doar fata din fata a triunghiurilor. Pentru coliziune
    // folosim o copie a mesh-ului cu fiecare triunghi pe ambele parti.
    static Mesh DoubleSided(Mesh src)
    {
        const string dir = "Assets/3dModelAsset/ferris-wheel/collision";
        if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/3dModelAsset/ferris-wheel", "collision");
        string path = dir + "/" + src.name + "_Collision.asset";
        var m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        bool created = m == null;
        if (created) m = new Mesh();
        m.Clear();
        m.name = src.name + "_Collision";
        m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        m.vertices = src.vertices;
        var tris = src.triangles;
        var both = new int[tris.Length * 2];
        for (int i = 0; i < tris.Length; i += 3)
        {
            both[i] = tris[i]; both[i + 1] = tris[i + 1]; both[i + 2] = tris[i + 2];
            int j = tris.Length + i;
            both[j] = tris[i]; both[j + 1] = tris[i + 2]; both[j + 2] = tris[i + 1];
        }
        m.triangles = both;
        m.RecalculateBounds();
        if (created) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m);
        return m;
    }

    // Inaltimea podelei din interiorul cabinei, in spatiul local al cabinei: raze verticale
    // prin mesh, aproape de centru; podeaua = prima suprafata, de jos in sus, peste 15%
    // din inaltime (sub ea e fundul rotunjit al carcasei). Fara rezultat: 25% din inaltime.
    static float InnerFloorY(Transform cabin, Bounds b)
    {
        var mesh = cabin.GetComponent<MeshFilter>().sharedMesh;
        var v = mesh.vertices; var t = mesh.triangles;
        float best = float.MaxValue;
        foreach (var off in new[] { Vector2.zero, new Vector2(0.15f, 0f), new Vector2(-0.15f, 0f), new Vector2(0f, 0.15f), new Vector2(0f, -0.15f) })
        {
            var o = new Vector3(b.center.x + off.x * b.size.x, b.min.y, b.center.z + off.y * b.size.z);
            float lowest = float.MaxValue;
            for (int i = 0; i < t.Length; i += 3)
            {
                if (!RayUpHit(o, v[t[i]], v[t[i + 1]], v[t[i + 2]], out float y)) continue;
                if (y > b.min.y + b.size.y * 0.15f && y < lowest) lowest = y;
            }
            if (lowest < float.MaxValue) best = Mathf.Min(best, lowest);
        }
        return best < b.min.y + b.size.y * 0.6f ? best : b.min.y + b.size.y * 0.25f;
    }

    // Raza verticala (in sus) din o, contra triunghiului abc (pe ambele fete)
    static bool RayUpHit(Vector3 o, Vector3 a, Vector3 b, Vector3 c, out float y)
    {
        y = 0;
        float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
        if (Mathf.Abs(d) < 1e-9f) return false;
        float l1 = ((b.z - c.z) * (o.x - c.x) + (c.x - b.x) * (o.z - c.z)) / d;
        float l2 = ((c.z - a.z) * (o.x - c.x) + (a.x - c.x) * (o.z - c.z)) / d;
        float l3 = 1 - l1 - l2;
        if (l1 < 0 || l2 < 0 || l3 < 0) return false;
        y = l1 * a.y + l2 * b.y + l3 * c.y;
        return y >= o.y;
    }

    static Transform NewChild(Transform parent, string name)
    {
        var go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, "Setup Ferris Wheel");
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    static void AddBox(GameObject go, Vector3 center, Vector3 size)
    {
        var c = go.AddComponent<BoxCollider>();
        c.center = center; c.size = size;
    }
}
