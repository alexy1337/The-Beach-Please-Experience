using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Meniul "Beach Please/Build Crowd": reface obiectul _Crowd cu publicul celor 3 scene
/// si oamenii care se plimba pe drumuri. Oamenii sunt mesh-uri low-poly generate aici
/// (fara modele descarcate), desenate instantiat de CrowdGroup si animate in shader.
/// Zonele de public sunt in sistemul obiectelor _ConcertLights/Lights_* (z = spre public).
/// </summary>
public static class CrowdBuilder
{
    const string MeshDir = "Assets/Generated/Crowd";
    const string MatPath = "Assets/BPEnvironment/Crowd/Crowd.mat";
    const float PhoneAngle = 125f; // cat de sus tine telefonul (grade, de la bratul lasat in jos)

    class Area
    {
        public string name, lights;
        public int count;
        public float zFront, zBack, halfFront, halfBack;
        public float stageX; // spre ce punct (x local) se uita
        public float lightHeight = 9f;
    }

    static Area[] Areas() => new[]
    {
        new Area { name = "Crowd_Main", lights = "Lights_Main", count = 300, zFront = 5.5f, zBack = 34f, halfFront = 15f, halfBack = 27f },
        new Area { name = "Crowd_Nibiru", lights = "Lights_Nibiru", count = 200, zFront = 4.5f, zBack = 28f, halfFront = 10f, halfBack = 19f },
        new Area { name = "Crowd_Essence", lights = "Lights_Essence", count = 150, zFront = 4.5f, zBack = 24f, halfFront = 9f, halfBack = 14f },
    };

    [MenuItem("Beach Please/Build Crowd")]
    public static void Build()
    {
        var report = BuildInternal();
        Debug.Log(report);
    }

    internal static string BuildInternal()
    {
        var scene = EditorSceneManager.GetActiveScene();
        var meshes = BuildMeshes();
        var mat = GetMaterial();

        var old = GameObject.Find("_Crowd");
        if (old != null) Undo.DestroyObjectImmediate(old);
        var root = new GameObject("_Crowd");
        Undo.RegisterCreatedObjectUndo(root, "Build Crowd");

        var log = new System.Text.StringBuilder("Build Crowd:");
        int seed = 1;
        foreach (var a in Areas())
        {
            var lightsGo = GameObject.Find("_ConcertLights/" + a.lights);
            if (lightsGo == null) { log.Append($" {a.name}: lipseste _ConcertLights/{a.lights} (ruleaza Build Concert Lights);"); continue; }
            var go = new GameObject(a.name);
            go.transform.SetParent(root.transform, false);
            go.transform.SetPositionAndRotation(lightsGo.transform.position, lightsGo.transform.rotation);
            var g = go.AddComponent<CrowdGroup>();
            g.material = mat;
            g.meshes = meshes;
            g.music = lightsGo.GetComponent<StageMusic>();
            g.lights = lightsGo.GetComponent<ConcertLights>();
            var lightPoint = new GameObject("StageLight").transform;
            lightPoint.SetParent(go.transform, false);
            lightPoint.localPosition = new Vector3(0f, a.lightHeight, 0f);
            g.stageLight = lightPoint;
            int placed = PlaceAudience(g, a, lightsGo.transform, new System.Random(1000 + seed++));
            g.Rebuild();
            log.Append($" {a.name} {placed}/{a.count};");
        }

        // oamenii care se plimba pe drumuri
        var walkGo = new GameObject("Crowd_Walkers");
        walkGo.transform.SetParent(root.transform, false);
        var w = walkGo.AddComponent<CrowdGroup>();
        w.material = mat;
        w.meshes = meshes;
        w.stageColor = new Color(1f, 0.55f, 0.75f) * 0.35f; // lumina roz a becurilor de pe drum
        int walkers = PlaceWalkers(w, new System.Random(77));
        w.Rebuild();
        log.Append($" Crowd_Walkers {walkers} pe {w.paths.Count} drumuri.");

        EditorSceneManager.MarkSceneDirty(scene);
        return log.ToString();
    }

    // ------------------------------------------------------------------ public la scene

    static int PlaceAudience(CrowdGroup g, Area a, Transform frame, System.Random rnd)
    {
        float R() => (float)rnd.NextDouble();
        var placed = new List<Vector3>(); // local
        int tries = 0;
        while (placed.Count < a.count && tries++ < a.count * 60)
        {
            // mai des in fata, mai rar in spate
            float t = Mathf.Pow(R(), 1.7f);
            float z = Mathf.Lerp(a.zFront, a.zBack, t);
            float half = Mathf.Lerp(a.halfFront, a.halfBack, t);
            float x = (R() * 2f - 1f) * half;
            float minDist = Mathf.Lerp(0.55f, 1.6f, t);
            var local = new Vector3(x, 0f, z);
            bool close = false;
            foreach (var q in placed) if ((q - local).sqrMagnitude < minDist * minDist) { close = true; break; }
            if (close) continue;
            if (!Ground(frame.TransformPoint(local), frame.position.y, out var world)) continue;
            placed.Add(local);
            bool front = z < a.zFront + 2.6f; // primele 2-3 randuri: oameni detaliati
            var look = new Vector3(a.stageX + x * 0.25f, 0f, 0f) - local; // spre scena
            float yaw = Quaternion.LookRotation(frame.TransformDirection(look.normalized)).eulerAngles.y + (R() - 0.5f) * 40f;
            g.people.Add(NewPerson(rnd, world, yaw, front ? 1 + rnd.Next(2) : 0, front));
        }
        return placed.Count;
    }

    // Solul liber sub punct: nu pe scena, FOH, ziduri sau alte obiecte
    static bool Ground(Vector3 p, float groundY, out Vector3 hitPoint)
    {
        hitPoint = p;
        if (!Physics.Raycast(p + Vector3.up * 30f, Vector3.down, out var hit, 60f, ~0, QueryTriggerInteraction.Ignore)) return false;
        if (hit.point.y - groundY > 0.4f || hit.point.y - groundY < -0.5f) return false;
        if (Physics.CheckCapsule(hit.point + Vector3.up * 0.45f, hit.point + Vector3.up * 1.6f, 0.3f, ~0, QueryTriggerInteraction.Ignore)) return false;
        hitPoint = hit.point;
        return true;
    }

    internal static CrowdGroup.Person NewPerson(System.Random rnd, Vector3 pos, float yaw, int mesh, bool front)
    {
        float R() => (float)rnd.NextDouble();
        var shirts = new[]
        {
            new Color(0.92f, 0.92f, 0.9f), new Color(0.05f, 0.05f, 0.06f), new Color(0.08f, 0.08f, 0.1f),
            new Color(0.9f, 0.2f, 0.25f), new Color(0.2f, 0.45f, 0.9f), new Color(0.95f, 0.75f, 0.2f),
            new Color(0.3f, 0.8f, 0.4f), new Color(0.95f, 0.45f, 0.7f), new Color(0.6f, 0.4f, 0.9f),
            new Color(0.95f, 0.55f, 0.25f), new Color(0.5f, 0.85f, 0.9f), new Color(0.55f, 0.55f, 0.55f),
            new Color(0.85f, 1f, 0.2f), new Color(1f, 0.3f, 0.6f),
        };
        var pantsCols = new[]
        {
            new Color(0.15f, 0.22f, 0.4f), new Color(0.25f, 0.35f, 0.55f), new Color(0.06f, 0.06f, 0.07f),
            new Color(0.55f, 0.5f, 0.38f), new Color(0.85f, 0.85f, 0.82f), new Color(0.3f, 0.3f, 0.32f),
        };
        // spatele multimii: haine putin mai inchise (de departe se vad ca siluete)
        float dim = front ? 1f : 0.75f;
        var s = shirts[rnd.Next(shirts.Length)] * dim;
        var pc = pantsCols[rnd.Next(pantsCols.Length)] * dim;
        bool phone = R() < 0.1f;
        bool armsUp = !phone && R() < 0.45f;
        return new CrowdGroup.Person
        {
            position = pos,
            yaw = yaw,
            scale = Mathf.Lerp(0.92f, 1.08f, R()),
            mesh = mesh,
            shirt = new Vector4(s.r, s.g, s.b, R()),
            pants = new Vector4(pc.r, pc.g, pc.b, Mathf.Lerp(0.45f, 1f, R())),
            style = new Vector4(Mathf.Pow(R(), 1.5f), R(), armsUp ? 1f : 0f, phone ? 1f : 0f),
            extra = new Vector4(R() < 0.4f ? 1f : 0f, 0f, 0f, 0f),
            path = -1,
        };
    }

    // ------------------------------------------------------------------ pe drumuri

    static int PlaceWalkers(CrowdGroup g, System.Random rnd)
    {
        float R() => (float)rnd.NextDouble();
        var roads = Object.FindObjectsByType<FestivalRoad>(FindObjectsInactive.Exclude)
            .Select(r => r.GetPoints()).Where(p => p.Count >= 2)
            .Select(p => new { pts = p, len = Enumerable.Range(1, p.Count - 1).Sum(i => Vector3.Distance(p[i - 1], p[i])) })
            .Where(r => r.len > 30f).OrderByDescending(r => r.len).Take(14).ToList();
        int total = 0;
        foreach (var r in roads)
        {
            // punctele drumului coborate pe sol (pavaj)
            var pts = r.pts.Select(p => Physics.Raycast(p + Vector3.up * 20f, Vector3.down, out var h, 40f, ~0, QueryTriggerInteraction.Ignore) ? h.point : new Vector3(p.x, 0f, p.z)).ToArray();
            var path = new CrowdGroup.Path { points = pts };
            g.paths.Add(path);
            int n = Mathf.Clamp(Mathf.RoundToInt(r.len / 25f), 1, 4);
            for (int k = 0; k < n; k++)
            {
                var p = NewPerson(rnd, pts[0], 0f, 1 + rnd.Next(2), true);
                p.style.z = 0f; p.style.w = R() < 0.15f ? 1f : 0f;
                p.path = g.paths.Count - 1;
                p.along = R() * r.len;
                p.speed = Mathf.Lerp(1.0f, 1.5f, R()) * (R() < 0.5f ? 1f : -1f);
                p.side = (R() * 2f - 1f) * 1.6f;
                p.extra.y = 1f;
                p.extra.z = Mathf.Abs(p.speed) / 1.4f; // pasi pe secunda
                // pozitia de start (pentru editor)
                float acc = 0f;
                for (int i = 1; i < pts.Length; i++)
                {
                    float seg = Vector3.Distance(pts[i - 1], pts[i]);
                    if (acc + seg >= p.along)
                    {
                        var dir = (pts[i] - pts[i - 1]).normalized;
                        p.position = Vector3.Lerp(pts[i - 1], pts[i], (p.along - acc) / seg) + new Vector3(dir.z, 0f, -dir.x) * p.side;
                        p.yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg + (p.speed < 0 ? 180f : 0f);
                        break;
                    }
                    acc += seg;
                }
                g.people.Add(p);
                total++;
            }
        }
        return total;
    }

    // ------------------------------------------------------------------ material

    static Material GetMaterial()
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        if (mat == null)
        {
            mat = new Material(Shader.Find("BeachPlease/Crowd")) { name = "Crowd" };
            AssetDatabase.CreateAsset(mat, MatPath);
        }
        mat.shader = Shader.Find("BeachPlease/Crowd");
        mat.enableInstancing = true;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // ------------------------------------------------------------------ mesh-uri

    class MB
    {
        public List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(), pivot = new List<Vector3>();
        public List<Vector2> uv = new List<Vector2>();
        public List<int> t = new List<int>();

        // cutie (cu varful mai ingust/lat: topScale pe x si z)
        public void Box(Vector3 c, Vector3 size, int slot, int part, Vector3 piv, float topScale = 1f)
        {
            var h = size * 0.5f;
            Vector3 P(float x, float y, float z)
            {
                float k = y > 0 ? topScale : 1f;
                return c + new Vector3(x * h.x * k, y * h.y, z * h.z * k);
            }
            var corners = new[]
            {
                P(-1,-1,-1), P(1,-1,-1), P(1,1,-1), P(-1,1,-1),
                P(-1,-1, 1), P(1,-1, 1), P(1,1, 1), P(-1,1, 1),
            };
            int[][] faces =
            {
                new[] { 0, 3, 2, 1 }, new[] { 5, 6, 7, 4 }, // -z, +z
                new[] { 4, 7, 3, 0 }, new[] { 1, 2, 6, 5 }, // -x, +x
                new[] { 3, 7, 6, 2 }, new[] { 4, 0, 1, 5 }, // +y, -y
            };
            foreach (var f in faces)
            {
                var a = corners[f[0]]; var b = corners[f[1]]; var d = corners[f[2]];
                var normal = Vector3.Cross(b - a, d - a).normalized;
                int s = v.Count;
                foreach (var i in f) { v.Add(corners[i]); n.Add(normal); uv.Add(new Vector2(slot, part)); pivot.Add(piv); }
                t.AddRange(new[] { s, s + 1, s + 2, s, s + 2, s + 3 });
            }
        }

        // elipsoid low-poly; yMin/yMax (0..1) taie o calota (pentru par)
        public void Ellipsoid(Vector3 c, Vector3 r, int seg, int rings, int slot, int part, Vector3 piv, float yMin = 0f, float yMax = 1f)
        {
            int s = v.Count;
            for (int i = 0; i <= rings; i++)
            {
                float fy = Mathf.Lerp(yMin, yMax, (float)i / rings);
                float th = Mathf.PI * (1f - fy); // 0 = sus
                for (int j = 0; j <= seg; j++)
                {
                    float ph = 2f * Mathf.PI * j / seg;
                    var dir = new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph));
                    v.Add(c + Vector3.Scale(dir, r));
                    n.Add(new Vector3(dir.x / r.x, dir.y / r.y, dir.z / r.z).normalized);
                    uv.Add(new Vector2(slot, part)); pivot.Add(piv);
                }
            }
            for (int i = 0; i < rings; i++)
                for (int j = 0; j < seg; j++)
                {
                    int a = s + i * (seg + 1) + j, b = a + seg + 1;
                    t.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
                }
        }

        // aplica o rotatie (in jurul pivotului) pe varfurile adaugate de la indexul 'from'
        public void Rotate(int from, Vector3 piv, Quaternion q)
        {
            for (int i = from; i < v.Count; i++) { v[i] = piv + q * (v[i] - piv); n[i] = q * n[i]; }
        }

        public Mesh ToMesh(string name)
        {
            var m = new Mesh { name = name };
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetUVs(1, pivot); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }
    }

    static readonly Vector3 LShoulder = new Vector3(-0.22f, 1.40f, 0f), RShoulder = new Vector3(0.22f, 1.40f, 0f);
    static readonly Vector3 LHip = new Vector3(-0.1f, 0.92f, 0f), RHip = new Vector3(0.1f, 0.92f, 0f);
    static readonly Vector3 Neck = new Vector3(0f, 1.46f, 0f);

    // Telefonul e construit in pozitia "tinut sus", apoi rotit inapoi in poza de repaus a bratului;
    // shaderul il roteste cu -PhoneAngle si ajunge din nou sus, cu ecranul spre om.
    static void Phone(MB b)
    {
        int from = b.v.Count;
        var armDir = Quaternion.AngleAxis(-PhoneAngle, Vector3.right) * Vector3.down;
        var hand = RShoulder + armDir * 0.6f;
        var c = hand + Vector3.up * 0.07f;
        b.Box(c, new Vector3(0.075f, 0.15f, 0.012f), 6, 3, RShoulder);
        b.Box(c + new Vector3(0.02f, 0.055f, 0.012f), new Vector3(0.022f, 0.022f, 0.012f), 7, 3, RShoulder);
        b.Rotate(from, RShoulder, Quaternion.AngleAxis(PhoneAngle, Vector3.right));
    }

    static Mesh[] BuildMeshes()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Generated")) AssetDatabase.CreateFolder("Assets", "Generated");
        if (!AssetDatabase.IsValidFolder(MeshDir)) AssetDatabase.CreateFolder("Assets/Generated", "Crowd");

        // 0: silueta (putine poligoane, pentru spatele multimii)
        var s = new MB();
        foreach (var (hip, part) in new[] { (LHip, 4), (RHip, 5) })
        {
            s.Box(new Vector3(hip.x, 0.68f, 0f), new Vector3(0.15f, 0.48f, 0.17f), 2, part, hip);
            s.Box(new Vector3(hip.x, 0.24f, 0.01f), new Vector3(0.12f, 0.48f, 0.15f), 3, part, hip);
        }
        s.Box(new Vector3(0f, 1.15f, 0f), new Vector3(0.36f, 0.6f, 0.21f), 1, 0, Vector3.zero, 1.1f);
        s.Ellipsoid(new Vector3(0f, 1.61f, 0f), new Vector3(0.1f, 0.13f, 0.115f), 6, 4, 0, 1, Neck, 0f, 0.62f);
        s.Ellipsoid(new Vector3(0f, 1.62f, -0.005f), new Vector3(0.105f, 0.125f, 0.12f), 6, 2, 5, 1, Neck, 0.55f, 1f);
        foreach (var (sh, part) in new[] { (LShoulder, 2), (RShoulder, 3) })
        {
            s.Box(new Vector3(sh.x * 1.05f, 1.27f, 0f), new Vector3(0.09f, 0.28f, 0.1f), 1, part, sh);
            s.Box(new Vector3(sh.x * 1.05f, 0.95f, 0f), new Vector3(0.075f, 0.36f, 0.08f), 0, part, sh);
        }
        Phone(s);

        // 1 si 2: oameni detaliati (par scurt / par lung)
        Mesh Detailed(bool longHair, string name)
        {
            var b = new MB();
            foreach (var (hip, part) in new[] { (LHip, 4), (RHip, 5) })
            {
                b.Box(new Vector3(hip.x, 0.69f, 0f), new Vector3(0.15f, 0.46f, 0.17f), 2, part, hip, 0.9f);
                b.Box(new Vector3(hip.x, 0.27f, 0f), new Vector3(0.115f, 0.4f, 0.13f), 3, part, hip, 1.15f);
                b.Box(new Vector3(hip.x, 0.04f, 0.04f), new Vector3(0.12f, 0.08f, 0.26f), 4, part, hip);
            }
            b.Box(new Vector3(0f, 0.95f, 0f), new Vector3(0.34f, 0.16f, 0.2f), 2, 0, Vector3.zero);
            float shoulders = longHair ? 1.05f : 1.15f;
            b.Box(new Vector3(0f, 1.23f, 0f), new Vector3(0.33f, 0.42f, 0.2f), 1, 0, Vector3.zero, shoulders);
            b.Box(new Vector3(0f, 1.48f, 0f), new Vector3(0.09f, 0.08f, 0.09f), 0, 1, Neck);
            b.Ellipsoid(new Vector3(0f, 1.62f, 0.01f), new Vector3(0.095f, 0.12f, 0.11f), 8, 6, 0, 1, Neck);
            b.Ellipsoid(new Vector3(0f, 1.635f, -0.005f), new Vector3(0.104f, 0.118f, 0.118f), 8, 3, 5, 1, Neck, 0.5f, 1f);
            if (longHair) b.Box(new Vector3(0f, 1.5f, -0.075f), new Vector3(0.19f, 0.3f, 0.05f), 5, 1, Neck, 1.1f);
            foreach (var (sh, part) in new[] { (LShoulder, 2), (RShoulder, 3) })
            {
                float x = sh.x * 1.05f;
                b.Box(new Vector3(x, 1.29f, 0f), new Vector3(0.1f, 0.24f, 0.11f), 1, part, sh);
                b.Box(new Vector3(x, 1.03f, 0f), new Vector3(0.07f, 0.3f, 0.075f), 0, part, sh, 0.9f);
                b.Box(new Vector3(x, 0.83f, 0.01f), new Vector3(0.06f, 0.1f, 0.08f), 0, part, sh);
            }
            Phone(b);
            return Save(b.ToMesh(name));
        }

        return new[] { Save(s.ToMesh("Crowd_Silhouette")), Detailed(false, "Crowd_PersonA"), Detailed(true, "Crowd_PersonB") };
    }

    // rescrie mesh-ul existent (GUID-ul ramane acelasi)
    static Mesh Save(Mesh m)
    {
        string path = MeshDir + "/" + m.name + ".asset";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing == null) { AssetDatabase.CreateAsset(m, path); return m; }
        existing.Clear();
        existing.SetVertices(m.vertices); existing.SetNormals(m.normals);
        var uv0 = new List<Vector2>(); m.GetUVs(0, uv0); existing.SetUVs(0, uv0);
        var uv1 = new List<Vector3>(); m.GetUVs(1, uv1); existing.SetUVs(1, uv1);
        existing.SetTriangles(m.triangles, 0);
        existing.RecalculateBounds();
        EditorUtility.SetDirty(existing);
        Object.DestroyImmediate(m);
        return existing;
    }
}
