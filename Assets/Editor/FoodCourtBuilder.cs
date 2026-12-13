using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Standurile de mancare din BeachPlease_Main, pe randul 7..13 de pe harta de sol
/// (marginea drumului de sus, intre scena F si B). Foloseste modelul lui vlad (FoodStand_Base.fbx).
/// Meniul "Beach Please/Build Food Court (Main)" reface obiectul _FoodCourt.
/// </summary>
public static class FoodCourtBuilder
{
    const string FbxPath = "Assets/Models/Promenada/FoodStand_Base.fbx";
    const string GenDir = "Assets/Generated/FoodCourt";
    const string RootName = "_FoodCourt";

    struct Vendor
    {
        public string id, name; public Color color;
        public Vendor(string id, string name, Color color) { this.id = id; this.name = name; this.color = color; }
    }

    static readonly Vendor[] Vendors =
    {
        new Vendor("nibiru_beer", "NIBIRU Beer", new Color(0.95f, 0.72f, 0.10f)),
        new Vendor("trenta_pizza", "Trenta Pizza", new Color(0.90f, 0.38f, 0.12f)),
        new Vendor("shaormeria_baneasa", "Shaormeria Baneasa", new Color(0.75f, 0.18f, 0.45f)),
        new Vendor("5togo", "5 to go", new Color(0.20f, 0.65f, 0.78f)),
        new Vendor("tacos", "Street Tacos", new Color(0.22f, 0.72f, 0.35f)),
    };

    // randul de standuri de pe harta (centrele standurilor 7 si 13, in lume)
    static readonly Vector3 RowStart = new Vector3(12.4f, 0f, 36.7f);
    static readonly Vector3 RowEnd = new Vector3(39.3f, 0f, 34.18f);
    const float StandWidth = 6f, Gap = 0.3f;

    [MenuItem("Beach Please/Build Food Court (Main)")]
    public static void Build() => Debug.Log(BuildInternal());

    internal static string BuildInternal()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (!scene.path.EndsWith("BeachPlease_Main.unity")) return "Build Food Court: deschide intai BeachPlease_Main.";
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
        if (fbx == null) return "Build Food Court: lipseste " + FbxPath;
        Directory.CreateDirectory(GenDir);

        var old = GameObject.Find(RootName);
        if (old != null) Undo.DestroyObjectImmediate(old);
        var root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, "Build Food Court");

        var dir = (RowEnd - RowStart).normalized;
        var front = new Vector3(dir.z, 0f, -dir.x);            // spre drumul de jos (sud)
        var rot = Quaternion.LookRotation(front);               // +Z local al standului = fata (tejgheaua)
        float total = Vendors.Length * StandWidth + (Vendors.Length - 1) * Gap;
        var mid = (RowStart + RowEnd) * 0.5f;
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");

        var crowd = new GameObject("Crowd_FoodCourt").AddComponent<CrowdGroup>();
        crowd.transform.SetParent(root.transform, false);
        crowd.material = AssetDatabase.LoadAssetAtPath<Material>("Assets/BPEnvironment/Crowd/Crowd.mat");
        crowd.meshes = new[]
        {
            AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Generated/Crowd/Crowd_Silhouette.asset"),
            AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Generated/Crowd/Crowd_PersonA.asset"),
            AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Generated/Crowd/Crowd_PersonB.asset"),
        };
        crowd.stageColor = new Color(1f, 0.85f, 0.6f) * 0.6f; // lumina calda de la standuri
        var glowPoint = new GameObject("LuminaStanduri").transform;
        glowPoint.SetParent(crowd.transform, false);
        glowPoint.position = Ground(mid) + new Vector3(dir.z, 0f, -dir.x) * 0.5f + Vector3.up * 2.5f;
        crowd.stageLight = glowPoint;
        var rnd = new System.Random(31);
        var log = new System.Text.StringBuilder("Build Food Court:");
        int people = 0, blocked = 0;

        for (int i = 0; i < Vendors.Length; i++)
        {
            var v = Vendors[i];
            float along = -total * 0.5f + StandWidth * 0.5f + i * (StandWidth + Gap);
            var pos = mid + dir * along;
            pos = Ground(pos);

            var stand = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            stand.name = "Stand_" + v.name;
            stand.transform.SetParent(root.transform, false);
            stand.transform.SetPositionAndRotation(pos, rot);

            // culorile brandului: copertina, firma
            SetMat(stand, "Stand_Awning", Mat(v.id + "_Awning", v.color * 0.8f, v.color * 0.15f));
            SetMat(stand, "FasciaSign", Mat(v.id + "_Sign", new Color(0.04f, 0.04f, 0.05f), v.color * 0.35f));

            // numele pe firma (TextMeshPro 3D, in fata firmei)
            var fascia = stand.transform.Find("FasciaSign");
            var textGo = new GameObject("Nume");
            textGo.transform.SetParent(fascia, false);
            textGo.transform.localPosition = new Vector3(0f, 0f, 0.05f);
            textGo.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // textul se citeste dinspre +Z
            var tmp = textGo.AddComponent<TextMeshPro>();
            if (font != null) tmp.font = font;
            tmp.text = v.name;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.enableAutoSizing = true; tmp.fontSizeMin = 1f; tmp.fontSizeMax = 6f;
            tmp.rectTransform.sizeDelta = new Vector2(4.5f, 0.6f);
            tmp.color = Color.Lerp(v.color, Color.white, 0.55f);

            // lumina din stand (pipeline-ul nu are lumini aditionale): banda calda sub firma si panou-meniu in spate
            Glow(stand.transform, "Banda_Lumina", new Vector3(0f, 2.2f, 1.22f), new Vector3(5.6f, 0.06f, 0.06f),
                Mat("LightStrip", new Color(1f, 0.9f, 0.7f), new Color(1f, 0.85f, 0.6f) * 2.5f));
            Glow(stand.transform, "Meniu", new Vector3(0f, 1.75f, -1.11f), new Vector3(3.2f, 0.9f, 0.03f),
                Mat(v.id + "_Menu", v.color * 0.4f, v.color * 0.9f));

            // coliziuni doar pe pereti si tejghea (te poti apropia de tejghea)
            foreach (var part in new[] { "Stand_Wall_Back", "Stand_Wall_Left", "Stand_Wall_Right", "Stand_Front_Lower", "Stand_ServingCounter", "Stand_InteriorPrep" })
            {
                var t = stand.transform.Find(part);
                if (t != null && t.GetComponent<Collider>() == null) t.gameObject.AddComponent<BoxCollider>();
            }

            // e ceva in cale? (stalpi de drum, alte obiecte)
            var hits = Physics.OverlapBox(pos + Vector3.up * 1.5f, new Vector3(2.9f, 1.3f, 1.2f), rot, ~0, QueryTriggerInteraction.Ignore);
            foreach (var h in hits) if (!h.transform.IsChildOf(stand.transform) && h.name != "HartaSol") { blocked++; log.Append($" [{v.name} atinge {h.name}]"); }

            // coada: 2-4 oameni in fata tejghelei, cu fata spre stand
            int q = 2 + rnd.Next(3);
            for (int k = 0; k < q; k++)
            {
                var local = new Vector3(((float)rnd.NextDouble() - 0.5f) * 1.6f + (k % 2 == 0 ? -0.6f : 0.6f) * (k > 0 ? 1 : 0), 0f, 2.0f + k * 0.8f);
                var wp = Ground(stand.transform.TransformPoint(local));
                float yaw = rot.eulerAngles.y + 180f + ((float)rnd.NextDouble() - 0.5f) * 30f;
                var p = CrowdBuilder.NewPerson(rnd, wp, yaw, 1 + rnd.Next(2), true);
                p.style.z = 0f; p.style.w = 0f; // la coada nu ridica mainile si nu filmeaza
                crowd.people.Add(p);
                people++;
            }
        }
        crowd.Rebuild();
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        log.Append($" {Vendors.Length} standuri, {people} oameni la coada, {blocked} obiecte in cale.");
        return log.ToString();
    }

    static Vector3 Ground(Vector3 p)
    {
        foreach (var h in Physics.RaycastAll(p + Vector3.up * 20f, Vector3.down, 40f, ~0, QueryTriggerInteraction.Ignore))
            if (h.collider.name == "HartaSol" || h.collider.GetComponentInParent<FestivalRoad>() != null) { p.y = Mathf.Max(p.y, h.point.y); }
        return p;
    }

    static void SetMat(GameObject stand, string child, Material m)
    {
        var t = stand.transform.Find(child);
        if (t != null && t.TryGetComponent<Renderer>(out var r)) r.sharedMaterial = m;
    }

    static void Glow(Transform parent, string name, Vector3 localPos, Vector3 size, Material m)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = m;
    }

    static Material Mat(string name, Color baseColor, Color emission)
    {
        string path = $"{GenDir}/M_Food_{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetColor("_BaseColor", baseColor);
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", emission);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }
}
