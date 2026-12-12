// Pune acest fisier in Assets/Editor/ (numele trebuie sa ramana FestivalRoadEditor.cs).
// FestivalRoad.cs si SlowSpin.cs trebuie sa fie in Assets/Scripts/.
// Meniul "Beach Please":
//   - "Drum nou"                 -> creeaza un drum gol; apoi Shift + click pe harta ca sa pui puncte
//   - "Planeta de la intrare"    -> pune planeta roz unde te uiti in Scene view
#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

[CustomEditor(typeof(FestivalRoad))]
public class FestivalRoadEditor : Editor
{
    const string GenDir = "Assets/Generated";
    const string RoadDir = GenDir + "/Roads";

    // ---------------------------------------------------------------- Inspector

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        var road = (FestivalRoad)target;

        EditorGUILayout.Space();
        EditorGUILayout.HelpBox(
            "Cu drumul selectat: Shift + click pe harta (in Scene view) adauga un punct la capatul drumului.\n" +
            "Ctrl + click pe un stalp il scoate (sau il readuce, daca dai Ctrl + click din nou pe locul lui).\n" +
            "Punctele P0, P1... le poti muta cu unealta Move.\n" +
            "Apoi apasa 'Construieste drumul'. Dupa orice modificare, apasa din nou.",
            MessageType.Info);

        EditorGUILayout.LabelField("Puncte: " + road.GetPoints().Count + "   Stalpi scosi: " + road.stalpiScosi.Count);
        if (road.stalpiScosi.Count > 0 && GUILayout.Button("Readu toti stalpii scosi"))
        {
            Undo.RecordObject(road, "Readu stalpii");
            road.stalpiScosi.Clear();
            if (road.transform.Find("_Generated") != null) Build(road);
        }

        if (GUILayout.Button("Construieste drumul", GUILayout.Height(32)))
            Build(road);
        if (GUILayout.Button("Sterge ultimul punct"))
        {
            RemoveLastPoint(road);
            Refresh(road);
        }
        if (GUILayout.Button("Sterge TOATE punctele si drumul"))
        {
            if (EditorUtility.DisplayDialog("Sterge tot", "Sterg toate punctele si drumul generat?", "Da", "Nu"))
            {
                foreach (var t in PointTransforms(road)) Undo.DestroyObjectImmediate(t.gameObject);
                ClearGenerated(road);
            }
        }
        if (GUILayout.Button("Sterge drumul generat (pastreaza punctele)"))
            ClearGenerated(road);
    }

    void OnSceneGUI()
    {
        var road = (FestivalRoad)target;
        var e = Event.current;

        if ((e.shift || e.control) && e.type == EventType.Layout)
            HandleUtility.AddDefaultControl(GUIUtility.GetControlID(FocusType.Passive));

        // Ctrl + click: scoate / readuce stalpul cel mai apropiat
        if (e.type == EventType.MouseDown && e.button == 0 && e.control && !e.shift)
        {
            var ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);
            var ground = new Plane(Vector3.up, Vector3.zero);
            if (ground.Raycast(ray, out float dist))
            {
                var hit = ray.GetPoint(dist);
                var all = ComputePoles(road, out _, out _, out _);
                string best = null;
                float bestD = 2f; // raza de cautare, in metri
                foreach (var pole in all)
                {
                    var flat = new Vector3(pole.pos.x - hit.x, 0f, pole.pos.z - hit.z);
                    if (flat.magnitude < bestD) { bestD = flat.magnitude; best = pole.key; }
                }
                if (best != null)
                {
                    Undo.RecordObject(road, "Scoate stalp");
                    if (road.stalpiScosi.Contains(best)) road.stalpiScosi.Remove(best);
                    else road.stalpiScosi.Add(best);
                    EditorUtility.SetDirty(road);
                    Build(road);
                }
            }
            e.Use();
            return;
        }

        if (e.type == EventType.MouseDown && e.button == 0 && e.shift)
        {
            var ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);
            var ground = new Plane(Vector3.up, Vector3.zero);
            if (ground.Raycast(ray, out float d))
            {
                var hit = ray.GetPoint(d);
                hit.y = 0f;
                AddPoint(road, hit);
                Refresh(road);
                e.Use();
            }
        }
    }

    static List<Transform> PointTransforms(FestivalRoad road)
    {
        var list = new List<Transform>();
        foreach (Transform c in road.transform)
            if (c.name.Length > 1 && c.name[0] == 'P' && char.IsDigit(c.name[1]))
                list.Add(c);
        return list;
    }

    // Dupa adaugare/stergere: renumeroteaza punctele si actualizeaza drumul deja construit,
    // ca sa nu ramana vizibila forma veche.
    static void Refresh(FestivalRoad road)
    {
        var pts = PointTransforms(road);
        for (int i = 0; i < pts.Count; i++)
            if (pts[i].name != "P" + i)
            {
                Undo.RecordObject(pts[i].gameObject, "Renumeroteaza");
                pts[i].name = "P" + i;
            }

        bool built = road.transform.Find("_Generated") != null;
        if (!built) return;
        if (pts.Count >= 2) Build(road);
        else ClearGenerated(road);
    }

    static void AddPoint(FestivalRoad road, Vector3 pos)
    {
        int n = PointTransforms(road).Count;
        var p = new GameObject("P" + n);
        Undo.RegisterCreatedObjectUndo(p, "Adauga punct");
        p.transform.SetParent(road.transform, true);
        p.transform.position = pos;
    }

    static void RemoveLastPoint(FestivalRoad road)
    {
        Transform last = null;
        foreach (Transform c in road.transform)
            if (c.name.Length > 1 && c.name[0] == 'P' && char.IsDigit(c.name[1]))
                last = c;
        if (last != null) Undo.DestroyObjectImmediate(last.gameObject);
    }

    static void ClearGenerated(FestivalRoad road)
    {
        var gen = road.transform.Find("_Generated");
        if (gen != null) Undo.DestroyObjectImmediate(gen.gameObject);
    }

    // ---------------------------------------------------------------- Constructie

    struct Pole { public Vector3 pos; public int side; public int index; public string key; }

    // Toti stalpii posibili ai drumului (inclusiv cei scosi).
    static List<Pole> ComputePoles(FestivalRoad road, out List<Vector3> samples, out float[] cum, out float total)
    {
        samples = FestivalRoad.Sample(road.GetPoints(), road.netezire, 0.5f);
        cum = new float[samples.Count];
        for (int i = 1; i < samples.Count; i++) cum[i] = cum[i - 1] + Vector3.Distance(samples[i - 1], samples[i]);
        total = samples.Count > 0 ? cum[samples.Count - 1] : 0f;

        var poles = new List<Pole>();
        if (samples.Count < 2) return poles;
        int idx = 0;
        for (float s = road.distantaStalpi * 0.5f; s <= total; s += road.distantaStalpi, idx++)
        {
            PointAt(samples, cum, s, out var p, out var tangent);
            var right = Vector3.Cross(Vector3.up, tangent).normalized;
            float off = road.latime * 0.5f + road.departareDeMargine;
            poles.Add(new Pole { pos = p - right * off, side = 0, index = idx, key = idx + "_0" });
            poles.Add(new Pole { pos = p + right * off, side = 1, index = idx, key = idx + "_1" });
        }
        return poles;
    }

    public static void Build(FestivalRoad road) => Generate(road, false);

    // onlyMeshes = true: nu atinge Undo si nici obiectele din scena (doar daca lipseste o parte);
    // rescrie doar mesh-urile, ca sa se potriveasca din nou cu setarile drumului. Folosit dupa
    // Undo/Redo si la deschiderea scenei (vezi FestivalRoadSync).
    static void Generate(FestivalRoad road, bool onlyMeshes)
    {
        var pts = road.GetPoints();
        if (pts.Count < 2)
        {
            if (!onlyMeshes)
                EditorUtility.DisplayDialog("Prea putine puncte", "Un drum are nevoie de cel putin 2 puncte (Shift + click pe harta).", "OK");
            return;
        }

        EnsureFolders();
        Transform container;
        if (onlyMeshes)
        {
            container = road.transform.Find("_Generated");
            if (container == null) return;
        }
        else
        {
            // Fiecare drum are nevoie de un cod unic (copiile facute cu Ctrl+D il mostenesc).
            if (string.IsNullOrEmpty(road.id) || HasDuplicateId(road))
            {
                Undo.RecordObject(road, "Id drum");
                road.id = System.Guid.NewGuid().ToString("N").Substring(0, 8);
                EditorUtility.SetDirty(road);
            }

            ClearGenerated(road);
            var go = new GameObject("_Generated");
            Undo.RegisterCreatedObjectUndo(go, "Construieste drumul");
            go.transform.SetParent(road.transform, false);
            container = go.transform;
        }
        var toLocal = container.worldToLocalMatrix;

        var allPoles = ComputePoles(road, out var samples, out var cum, out float total);

        var cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        var cyl = Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");
        var sph = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");

        string baseName = RoadDir + "/Road_" + road.id;

        // Pavaj
        Mesh paving = null;
        if (road.pavaj)
        {
            float y = 0.03f + (Mathf.Abs(road.id.GetHashCode()) % 5) * 0.004f; // evita palpairea la intersectii
            paving = StripMesh(samples, cum, road.latime, y, toLocal);
        }
        Part(container, "Pavaj", paving, PavingMat(), baseName + "_Pavaj.asset", true);

        // Stalpi (fara cei scosi cu Ctrl + click)
        var poles = new List<Pole>();
        foreach (var pole in allPoles)
            if (!road.stalpiScosi.Contains(pole.key)) poles.Add(pole);

        var poleParts = new List<CombineInstance>();
        var pinkParts = new List<CombineInstance>();
        var whiteParts = new List<CombineInstance>();
        float h = road.inaltimeStalp;
        foreach (var pole in poles)
        {
            poleParts.Add(CI(cyl, toLocal * Matrix4x4.TRS(pole.pos + Vector3.up * (h * 0.5f), Quaternion.identity, new Vector3(0.1f, h * 0.5f, 0.1f))));
            poleParts.Add(CI(cube, toLocal * Matrix4x4.TRS(pole.pos + Vector3.up * 0.05f, Quaternion.identity, new Vector3(0.3f, 0.1f, 0.3f))));
            var bulb = CI(sph, toLocal * Matrix4x4.TRS(pole.pos + Vector3.up * (h + 0.12f), Quaternion.identity, Vector3.one * 0.28f));
            if ((pole.index + pole.side) % 2 == 0) pinkParts.Add(bulb); else whiteParts.Add(bulb);
        }

        // Ghirlande intre stalpii de pe aceeasi parte
        var wireParts = new List<CombineInstance>();
        var garlandParts = new List<CombineInstance>();
        if (road.ghirlande)
        {
            for (int side = 0; side < 2; side++)
            {
                Vector3? prev = null;
                foreach (var pole in poles)
                {
                    if (pole.side != side) continue;
                    var top = pole.pos + Vector3.up * (h - 0.05f);
                    if (prev.HasValue) AddGarland(prev.Value, top, road.lasareGhirlanda, road.becuriPeDeschidere, toLocal, cube, sph, wireParts, garlandParts);
                    prev = top;
                }
            }
        }

        Part(container, "Stalpi", Combine("Stalpi", poleParts), LitMat("M_Road_Pole", new Color(0.08f, 0.08f, 0.09f), 0.5f, 0.6f), baseName + "_Stalpi.asset", false);
        Part(container, "Becuri_Roz", Combine("Becuri_Roz", pinkParts), EmissiveMat("M_Road_BulbPink", new Color(1f, 0.2f, 0.7f), 4f), baseName + "_Roz.asset", false);
        Part(container, "Becuri_Albe", Combine("Becuri_Albe", whiteParts), EmissiveMat("M_Road_BulbWhite", new Color(1f, 0.95f, 0.9f), 3f), baseName + "_Albe.asset", false);
        Part(container, "Ghirlande_Fir", Combine("Ghirlande_Fir", wireParts), LitMat("M_Road_Wire", new Color(0.05f, 0.05f, 0.05f), 0.3f, 0f), baseName + "_Fir.asset", false);
        Part(container, "Ghirlande_Becuri", Combine("Ghirlande_Becuri", garlandParts), EmissiveMat("M_Road_GarlandBulb", new Color(1f, 0.75f, 0.45f), 3f), baseName + "_Ghirlande.asset", false);
        PoleColliders(container, poles, h);

        WriteState(road);
        AssetDatabase.SaveAssets();
        if (!onlyMeshes)
        {
            EditorSceneManager.MarkSceneDirty(road.gameObject.scene);
            Debug.Log("Drum construit: " + road.name + ", " + total.ToString("0") + " m, " + poles.Count + " stalpi.");
        }
    }

    // Un CapsuleCollider pe obiectul Stalpi pentru fiecare stalp, ca jucatorul sa nu treaca prin ei.
    // Se refac doar cand s-au schimbat (altfel deschiderea scenei ar marca-o mereu ca modificata).
    static void PoleColliders(Transform container, List<Pole> poles, float h)
    {
        var stalpi = container.Find("Stalpi");
        if (stalpi == null) return;
        var toLocal = stalpi.worldToLocalMatrix;
        var wanted = new List<Vector3>();
        foreach (var pole in poles) wanted.Add(toLocal.MultiplyPoint3x4(pole.pos + Vector3.up * ((h + 0.2f) * 0.5f)));
        float radius = 0.15f, height = h + 0.2f;

        var existing = stalpi.GetComponents<CapsuleCollider>();
        bool same = existing.Length == wanted.Count;
        for (int i = 0; same && i < wanted.Count; i++)
            same = (existing[i].center - wanted[i]).sqrMagnitude < 1e-6f
                && Mathf.Approximately(existing[i].height, height) && Mathf.Approximately(existing[i].radius, radius);
        if (same) return;

        foreach (var c in existing) Object.DestroyImmediate(c);
        foreach (var center in wanted)
        {
            var c = stalpi.gameObject.AddComponent<CapsuleCollider>();
            c.direction = 1;
            c.center = center;
            c.radius = radius;
            c.height = height;
        }
        EditorUtility.SetDirty(stalpi.gameObject);
    }

    static bool HasDuplicateId(FestivalRoad road)
    {
        foreach (var other in Object.FindObjectsByType<FestivalRoad>(FindObjectsInactive.Include))
            if (other != road && other.id == road.id) return true;
        return false;
    }

    // ---------------------------------------------------------------- Sincronizare
    // Mesh-urile se salveaza pe disc imediat, dar setarile drumului (de ex. stalpiScosi) abia cand
    // se salveaza scena, iar Ctrl+Z le intoarce doar pe ele. Ca sa nu ramana mesh-uri care nu se
    // potrivesc cu scena, fiecare constructie scrie langa mesh-uri o "semnatura" a setarilor.
    // Dupa Undo/Redo si la deschiderea scenei, drumurile cu alta semnatura sunt regenerate.

    static string StatePath(FestivalRoad road) => RoadDir + "/Road_" + road.id + "_Stare.txt";

    static string Signature(FestivalRoad road)
    {
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        var sb = new System.Text.StringBuilder();
        sb.Append(road.id).Append('|');
        foreach (var p in road.GetPoints()) sb.Append(p.ToString("F3", inv)).Append(';');
        sb.Append('|').Append(road.latime.ToString(inv)).Append(road.netezire).Append(road.pavaj)
          .Append(road.distantaStalpi.ToString(inv)).Append(road.inaltimeStalp.ToString(inv))
          .Append(road.departareDeMargine.ToString(inv)).Append(road.ghirlande)
          .Append(road.lasareGhirlanda.ToString(inv)).Append(road.becuriPeDeschidere).Append('|');
        var scosi = new List<string>(road.stalpiScosi);
        scosi.Sort(System.StringComparer.Ordinal);
        sb.Append(string.Join(",", scosi));
        return Hash128.Compute(sb.ToString()).ToString();
    }

    static void WriteState(FestivalRoad road)
    {
        var path = StatePath(road);
        var sig = Signature(road);
        if (System.IO.File.Exists(path) && System.IO.File.ReadAllText(path).Trim() == sig) return;
        System.IO.File.WriteAllText(path, sig + "\n");
        AssetDatabase.ImportAsset(path);
    }

    internal static void SyncAll()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        foreach (var road in Object.FindObjectsByType<FestivalRoad>(FindObjectsInactive.Include))
        {
            if (string.IsNullOrEmpty(road.id) || road.transform.Find("_Generated") == null) continue;
            if (HasDuplicateId(road)) continue; // se rezolva la urmatorul "Construieste drumul"
            var path = StatePath(road);
            if (!System.IO.File.Exists(path)) continue; // construit inainte de fisierul de stare
            if (System.IO.File.ReadAllText(path).Trim() == Signature(road)) continue;
            Generate(road, true);
            Debug.Log("Drum resincronizat cu scena: " + road.name);
        }
    }

    static void AddGarland(Vector3 a, Vector3 b, float sag, int bulbs, Matrix4x4 toLocal, Mesh cube, Mesh sph,
        List<CombineInstance> wire, List<CombineInstance> bulbsOut)
    {
        const int segs = 10;
        Vector3 Curve(float t) => Vector3.Lerp(a, b, t) - Vector3.up * (sag * 4f * t * (1f - t));
        for (int i = 0; i < segs; i++)
        {
            var p1 = Curve(i / (float)segs);
            var p2 = Curve((i + 1) / (float)segs);
            var d = p2 - p1;
            float len = d.magnitude;
            if (len < 0.001f) continue;
            wire.Add(CI(cube, toLocal * Matrix4x4.TRS((p1 + p2) * 0.5f, Quaternion.LookRotation(d / len, Vector3.up), new Vector3(0.015f, 0.015f, len))));
        }
        for (int j = 0; j < bulbs; j++)
        {
            float t = (j + 1f) / (bulbs + 1f);
            bulbsOut.Add(CI(sph, toLocal * Matrix4x4.TRS(Curve(t) - Vector3.up * 0.05f, Quaternion.identity, Vector3.one * 0.09f)));
        }
    }

    static void PointAt(List<Vector3> s, float[] cum, float dist, out Vector3 pos, out Vector3 tangent)
    {
        int i = 1;
        while (i < s.Count - 1 && cum[i] < dist) i++;
        float segLen = Mathf.Max(0.0001f, cum[i] - cum[i - 1]);
        float t = Mathf.Clamp01((dist - cum[i - 1]) / segLen);
        pos = Vector3.Lerp(s[i - 1], s[i], t);
        tangent = s[i] - s[i - 1];
        tangent.y = 0f;
        tangent = tangent.sqrMagnitude > 0f ? tangent.normalized : Vector3.forward;
    }

    static Mesh StripMesh(List<Vector3> s, float[] cum, float width, float y, Matrix4x4 toLocal)
    {
        var v = new List<Vector3>();
        var uv = new List<Vector2>();
        var tri = new List<int>();
        for (int i = 0; i < s.Count; i++)
        {
            var t = s[Mathf.Min(i + 1, s.Count - 1)] - s[Mathf.Max(i - 1, 0)];
            t.y = 0f;
            t = t.sqrMagnitude > 0f ? t.normalized : Vector3.forward;
            var right = Vector3.Cross(Vector3.up, t).normalized;
            var p = s[i] + Vector3.up * y;
            v.Add(toLocal.MultiplyPoint3x4(p - right * width * 0.5f));
            v.Add(toLocal.MultiplyPoint3x4(p + right * width * 0.5f));
            uv.Add(new Vector2(0f, cum[i] / 2f));
            uv.Add(new Vector2(width / 2f, cum[i] / 2f));
        }
        for (int i = 0; i < s.Count - 1; i++)
        {
            int a = i * 2, b = a + 1, c = a + 2, d = a + 3;
            tri.Add(a); tri.Add(c); tri.Add(b);
            tri.Add(b); tri.Add(c); tri.Add(d);
        }
        var m = new Mesh { name = "RoadStrip", indexFormat = IndexFormat.UInt32 };
        m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
        m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }

    static CombineInstance CI(Mesh m, Matrix4x4 mat) => new CombineInstance { mesh = m, transform = mat };

    static Mesh Combine(string name, List<CombineInstance> parts)
    {
        if (parts.Count == 0) return null;
        var m = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
        m.CombineMeshes(parts.ToArray(), true, true);
        m.RecalculateBounds();
        return m;
    }

    // Salveaza mesh-ul in asset si il pune pe copilul 'name' din _Generated (il creeaza daca lipseste).
    // mesh == null: partea nu mai are nimic; daca obiectul exista deja (dupa Undo), asset-ul lui se goleste.
    static void Part(Transform container, string name, Mesh mesh, Material mat, string path, bool paving)
    {
        var child = container.Find(name);
        if (mesh == null)
        {
            if (child == null) return;
            mesh = new Mesh { name = name };
        }
        mesh = SaveMesh(mesh, path);
        if (child == null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(container, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            if (paving)
            {
                go.AddComponent<MeshCollider>().sharedMesh = mesh;
                AddTeleportArea(go);
            }
            else r.shadowCastingMode = ShadowCastingMode.Off;
            return;
        }
        var mf = child.GetComponent<MeshFilter>();
        if (mf != null && mf.sharedMesh != mesh) mf.sharedMesh = mesh;
        var mc = child.GetComponent<MeshCollider>();
        if (mc != null) { mc.sharedMesh = null; mc.sharedMesh = mesh; } // colliderul nu vede singur mesh-ul schimbat
    }

    // Teleportul merge pe pavaj. Clasa are alt namespace in versiuni diferite de XRI.
    static void AddTeleportArea(GameObject go)
    {
        var type = System.Type.GetType("UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation.TeleportationArea, Unity.XR.Interaction.Toolkit")
                ?? System.Type.GetType("UnityEngine.XR.Interaction.Toolkit.TeleportationArea, Unity.XR.Interaction.Toolkit");
        if (type != null) go.AddComponent(type);
        else Debug.LogWarning("Nu am gasit TeleportationArea; adaug-o manual pe obiectul Pavaj.");
    }

    // ---------------------------------------------------------------- Meniuri

    [MenuItem("Beach Please/Drum nou")]
    static void NewRoad()
    {
        var parent = GameObject.Find("_Roads");
        if (parent == null)
        {
            parent = new GameObject("_Roads");
            Undo.RegisterCreatedObjectUndo(parent, "Drum nou");
        }
        int n = parent.transform.childCount + 1;
        var go = new GameObject("Drum_" + n);
        Undo.RegisterCreatedObjectUndo(go, "Drum nou");
        go.transform.SetParent(parent.transform, false);
        go.AddComponent<FestivalRoad>();
        Selection.activeGameObject = go;
        EditorSceneManager.MarkSceneDirty(go.scene);
        Debug.Log("Drum nou creat. Shift + click pe harta in Scene view ca sa pui puncte, apoi 'Construieste drumul'.");
    }

    [MenuItem("Beach Please/Planeta de la intrare")]
    static void Planet()
    {
        EnsureFolders();
        var view = SceneView.lastActiveSceneView;
        var pos = view != null ? view.pivot : Vector3.zero;
        pos.y = 0f;

        var root = new GameObject("Intrare_Planeta");
        Undo.RegisterCreatedObjectUndo(root, "Planeta");
        root.transform.position = pos;

        var plaza = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        plaza.name = "Piateta";
        Object.DestroyImmediate(plaza.GetComponent<Collider>());
        plaza.transform.SetParent(root.transform, false);
        plaza.transform.localPosition = new Vector3(0, 0.04f, 0);
        plaza.transform.localScale = new Vector3(12f, 0.03f, 12f);
        plaza.GetComponent<Renderer>().sharedMaterial = PavingMat();
        AddTeleportArea(plaza.AddComponent<MeshCollider>().gameObject);

        var pedestal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pedestal.name = "Soclu";
        pedestal.transform.SetParent(root.transform, false);
        pedestal.transform.localPosition = new Vector3(0, 0.4f, 0);
        pedestal.transform.localScale = new Vector3(1.8f, 0.4f, 1.8f);
        pedestal.GetComponent<Renderer>().sharedMaterial = LitMat("M_Road_Pole", new Color(0.08f, 0.08f, 0.09f), 0.5f, 0.6f);

        var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ring.name = "Inel_Neon";
        Object.DestroyImmediate(ring.GetComponent<Collider>());
        ring.transform.SetParent(root.transform, false);
        ring.transform.localPosition = new Vector3(0, 0.82f, 0);
        ring.transform.localScale = new Vector3(1.95f, 0.02f, 1.95f);
        ring.GetComponent<Renderer>().sharedMaterial = EmissiveMat("M_Road_BulbPink", new Color(1f, 0.2f, 0.7f), 4f);

        var planet = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        planet.name = "Planeta";
        planet.transform.SetParent(root.transform, false);
        planet.transform.localPosition = new Vector3(0, 0.85f + 2f, 0);
        planet.transform.localScale = Vector3.one * 4f;
        planet.GetComponent<Renderer>().sharedMaterial = PlanetMat();
        var spin = planet.AddComponent<SlowSpin>();
        spin.axa = new Vector3(0.15f, 1f, 0f).normalized;

        Selection.activeGameObject = root;
        EditorSceneManager.MarkSceneDirty(root.scene);
        Debug.Log("Planeta pusa la " + pos + ". Mut-o cu unealta Move pe locul intrarii.");
    }

    // Sterge din Assets/Generated/Roads mesh-urile (si fisierele de stare) pe care nu le mai foloseste
    // nicio scena si niciun prefab din proiect, nici scenele deschise acum (chiar nesalvate).
    // Fisierele merg in Recycle Bin, deci se pot recupera; si raman oricum in istoricul git.
    [MenuItem("Beach Please/Curata asset-uri drumuri nefolosite")]
    static void CleanUnusedRoadAssets()
    {
        var unused = FindUnusedRoadAssets(out long bytes);
        if (unused.Count == 0)
        {
            EditorUtility.DisplayDialog("Curatare drumuri", "Nu exista asset-uri de drum nefolosite.", "OK");
            return;
        }
        Debug.Log("Asset-uri de drum nefolosite (" + unused.Count + "):\n" + string.Join("\n", unused));
        string mb = (bytes / (1024f * 1024f)).ToString("0.0");
        if (!EditorUtility.DisplayDialog("Curatare drumuri",
                unused.Count + " fisiere nefolosite (" + mb + " MB) in " + RoadDir + ".\n" +
                "Lista completa e in Console.\n\nLe mut in Recycle Bin?", "Sterge", "Anuleaza"))
            return;
        var failed = new List<string>();
        AssetDatabase.MoveAssetsToTrash(unused.ToArray(), failed);
        if (failed.Count > 0) Debug.LogWarning("Nu am putut sterge:\n" + string.Join("\n", failed));
        Debug.Log("Curatare drumuri: sterse " + (unused.Count - failed.Count) + " fisiere, " + mb + " MB.");
    }

    internal static List<string> FindUnusedRoadAssets(out long bytes)
    {
        bytes = 0;
        var result = new List<string>();
        if (!AssetDatabase.IsValidFolder(RoadDir)) return result;

        // Ce folosesc scenele si prefab-urile salvate
        var used = new HashSet<string>();
        foreach (var guid in AssetDatabase.FindAssets("t:Scene t:Prefab", new[] { "Assets" }))
            foreach (var dep in AssetDatabase.GetDependencies(AssetDatabase.GUIDToAssetPath(guid), true))
                if (dep.StartsWith(RoadDir + "/")) used.Add(dep);

        // ... si scenele deschise acum, cu tot cu modificarile nesalvate
        var liveIds = new HashSet<string>();
        for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
            if (!scene.isLoaded) continue;
            foreach (var obj in EditorUtility.CollectDependencies(scene.GetRootGameObjects()))
            {
                var p = obj != null ? AssetDatabase.GetAssetPath(obj) : null;
                if (!string.IsNullOrEmpty(p) && p.StartsWith(RoadDir + "/")) used.Add(p);
            }
            foreach (var root in scene.GetRootGameObjects())
                foreach (var road in root.GetComponentsInChildren<FestivalRoad>(true))
                    if (!string.IsNullOrEmpty(road.id)) liveIds.Add(road.id);
        }

        // Id-ul drumului e a doua parte din nume: Road_<id>_<parte>
        string IdOf(string path)
        {
            var parts = System.IO.Path.GetFileNameWithoutExtension(path).Split('_');
            return parts.Length >= 3 ? parts[1] : null;
        }
        foreach (var p in used) { var id = IdOf(p); if (id != null) liveIds.Add(id); }

        foreach (var guid in AssetDatabase.FindAssets("", new[] { RoadDir }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (AssetDatabase.IsValidFolder(path) || used.Contains(path)) continue;
            bool isState = path.EndsWith("_Stare.txt");
            // Fisierul de stare ramane cat timp drumul lui exista undeva
            if (isState && liveIds.Contains(IdOf(path))) continue;
            result.Add(path);
            var fi = new System.IO.FileInfo(path);
            if (fi.Exists) bytes += fi.Length;
        }
        result.Sort(System.StringComparer.Ordinal);
        return result;
    }

    // ---------------------------------------------------------------- Materiale

    static void EnsureFolders()
    {
        if (!AssetDatabase.IsValidFolder(GenDir)) AssetDatabase.CreateFolder("Assets", "Generated");
        if (!AssetDatabase.IsValidFolder(RoadDir)) AssetDatabase.CreateFolder(GenDir, "Roads");
    }

    static Material LitMat(string name, Color c, float smoothness, float metallic)
    {
        var path = GenDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", smoothness);
        m.SetFloat("_Metallic", metallic);
        m.enableInstancing = true;
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static Material EmissiveMat(string name, Color c, float intensity)
    {
        var path = GenDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", c * 0.3f);
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", c * intensity);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        m.enableInstancing = true;
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static Material PavingMat()
    {
        var path = GenDir + "/M_Road_Paving.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetTexture("_BaseMap", PavingTexture());
        m.SetColor("_BaseColor", new Color(0.55f, 0.55f, 0.62f));
        m.SetFloat("_Smoothness", 0.25f);
        m.SetFloat("_Metallic", 0f);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    // Placi de pavaj gri, 1 textura = 2 x 2 m.
    static Texture2D PavingTexture()
    {
        var path = GenDir + "/T_Road_Paving.asset";
        var t = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (t != null) return t;
        const int s = 256;
        t = new Texture2D(s, s, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat };
        var rnd = new System.Random(7);
        var tile = new float[8, 4];
        for (int a = 0; a < 8; a++) for (int b = 0; b < 4; b++) tile[a, b] = 0.38f + (float)rnd.NextDouble() * 0.12f;
        for (int y = 0; y < s; y++)
        for (int x = 0; x < s; x++)
        {
            int row = y / 32;                       // 8 randuri
            int shift = (row % 2) * 32;             // asezare decalata
            int col = ((x + shift) % s) / 64;       // 4 placi pe rand
            bool mortar = (y % 32) < 2 || ((x + shift) % 64) < 2;
            float v = mortar ? 0.18f : tile[row, col] + Mathf.PerlinNoise(x * 0.08f, y * 0.08f) * 0.05f;
            t.SetPixel(x, y, new Color(v, v, v * 1.06f));
        }
        t.Apply();
        AssetDatabase.CreateAsset(t, path);
        return t;
    }

    static Material PlanetMat()
    {
        var path = GenDir + "/M_Planeta_Roz.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        var tex = PlanetTexture();
        m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Smoothness", 0.7f);
        m.EnableKeyword("_EMISSION");
        m.SetTexture("_EmissionMap", tex);
        m.SetColor("_EmissionColor", new Color(1f, 0.55f, 0.85f) * 1.4f);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    // Marmura roz cu dungi albe, fara cusatura pe sfera.
    static Texture2D PlanetTexture()
    {
        var path = GenDir + "/T_Planeta_Roz.asset";
        var t = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (t != null) return t;
        const int w = 512, h = 256;
        t = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat };
        var hot = new Color(1f, 0.18f, 0.6f);
        var light = new Color(1f, 0.72f, 0.9f);
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            float a = x / (float)w * Mathf.PI * 2f;
            float v = y / (float)h;
            float n = Mathf.PerlinNoise(3f + Mathf.Cos(a) * 1.5f + v * 2f, 5f + Mathf.Sin(a) * 1.5f + v * 1.3f)
                    + 0.5f * Mathf.PerlinNoise(9f + Mathf.Cos(a) * 3f + v * 4f, 2f + Mathf.Sin(a) * 3f);
            float band = 0.5f + 0.5f * Mathf.Sin(a * 3f + v * 9f + n * 6f);
            var c = Color.Lerp(hot, light, band);
            if (band > 0.93f) c = Color.Lerp(c, Color.white, (band - 0.93f) / 0.07f);
            t.SetPixel(x, y, c);
        }
        t.Apply();
        AssetDatabase.CreateAsset(t, path);
        return t;
    }

    static Mesh SaveMesh(Mesh m, string path)
    {
        // Numele mesh-ului = numele fisierului, altfel Unity avertizeaza la fiecare salvare.
        m.name = System.IO.Path.GetFileNameWithoutExtension(path);
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing == null)
        {
            AssetDatabase.CreateAsset(m, path);
            return m;
        }
        // Rescrie complet datele mesh-ului existent (CopySerialized nu e sigur cand se schimba numarul de varfuri)
        existing.Clear();
        existing.indexFormat = m.indexFormat;
        existing.SetVertices(m.vertices);
        existing.SetNormals(m.normals);
        if (m.uv != null && m.uv.Length == m.vertexCount) existing.SetUVs(0, m.uv);
        if (m.tangents != null && m.tangents.Length == m.vertexCount) existing.SetTangents(m.tangents);
        existing.subMeshCount = m.subMeshCount;
        for (int i = 0; i < m.subMeshCount; i++)
            existing.SetTriangles(m.GetTriangles(i), i, false);
        existing.RecalculateBounds();
        existing.name = m.name;
        Object.DestroyImmediate(m);
        EditorUtility.SetDirty(existing); // altfel Unity reincarca versiunea veche la Play
        return existing;
    }
}

// Pastreaza mesh-urile drumurilor potrivite cu scena dupa Undo/Redo, la deschiderea scenei si dupa recompilare.
[InitializeOnLoad]
static class FestivalRoadSync
{
    static FestivalRoadSync()
    {
        Undo.undoRedoPerformed += Schedule;
        EditorSceneManager.sceneOpened += (s, mode) => Schedule();
        Schedule();
    }

    static void Schedule()
    {
        EditorApplication.delayCall -= FestivalRoadEditor.SyncAll;
        EditorApplication.delayCall += FestivalRoadEditor.SyncAll;
    }
}
#endif
