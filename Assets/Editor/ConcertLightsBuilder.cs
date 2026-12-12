// Construieste show-ul de lumini pe cele trei scene din BeachPlease_Main.
// Meniu: Beach Please > Build Concert Lights. Se poate rula de mai multe ori:
// sterge obiectul _ConcertLights vechi si il face din nou.
// Pozitiile sunt in sistemul scenei: x = dreapta, y = sus, z = spre public.
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class ConcertLightsBuilder
{
    const string Folder = "Assets/BPEnvironment/ConcertLights";

    class StageDef
    {
        public string name, path;
        public float audienceSign; // +1 = publicul e in fata (forward) scenei, -1 = in spate
        public Color[] palette;
        public Color blinderColor = new Color(1f, 0.75f, 0.45f);
        public Color strobeColor = Color.white;
        public float beamAngle = 3.5f;
        public Vector3[] heads, floorHeads, strobes, blinders, washes, lasers;
        public int lasersPerEmitter = 5;
        public float washRadius = 4f;
    }

    static StageDef[] Stages()
    {
        return new[]
        {
            new StageDef
            {
                name = "Main", path = "_Stages/StageA", audienceSign = -1f,
                palette = new[] { new Color(1f, 1f, 1f), new Color(0.15f, 1f, 0.3f), new Color(0.6f, 1f, 0.55f) },
                beamAngle = 3.2f,
                heads = Mirror(new Vector3(7.5f, 10.3f, 1.9f), new Vector3(11.6f, 12.5f, 1.1f),
                    new Vector3(16.1f, 14.8f, 0.4f), new Vector3(20.6f, 12.9f, 1.1f), new Vector3(25.1f, 10.3f, 1.9f)),
                floorHeads = Mirror(new Vector3(5f, 1.95f, 4.5f), new Vector3(14f, 1.95f, 4.5f)),
                strobes = Mirror(new Vector3(9.6f, 12.4f, 1.8f), new Vector3(13.7f, 14.6f, 1f), new Vector3(22.7f, 12.8f, 1.8f)),
                blinders = Mirror(new Vector3(3f, 2.1f, 6f), new Vector3(9f, 2.1f, 6f), new Vector3(15f, 2.1f, 6f)),
                washes = Grid(new[] { -18f, -6f, 6f, 18f }, new[] { 16f, 26f }),
                washRadius = 5f,
            },
            new StageDef
            {
                name = "Nibiru", path = "_Stages/Stage_Ring_StageC", audienceSign = 1f,
                palette = new[] { new Color(0.55f, 0.12f, 1f), new Color(1f, 0.15f, 0.7f), new Color(0.8f, 0.35f, 1f) },
                beamAngle = 3.5f,
                heads = Concat(Mirror(new Vector3(6.8f, 10.4f, 0.1f)), Mirror(new Vector3(3f, 10.25f, -2.8f)),
                    Mirror(new Vector3(6.6f, 8.05f, -2.2f), new Vector3(8.9f, 8.05f, -2.2f))),
                floorHeads = Mirror(new Vector3(2f, 1.25f, 2.8f), new Vector3(6f, 1.25f, 2.6f)),
                lasers = Concat(new[] { new Vector3(0f, 11.15f, -2.8f) }, Mirror(new Vector3(6.8f, 10.4f, 1.4f))),
                lasersPerEmitter = 6,
                strobes = Mirror(new Vector3(8.8f, 5.55f, -1.6f), new Vector3(10.3f, 3.05f, -1f)),
                blinders = Mirror(new Vector3(2f, 1.3f, 3.3f), new Vector3(5.5f, 1.3f, 3.3f)),
                washes = Grid(new[] { -6f, 0f, 6f }, new[] { 8f, 14f }),
            },
            new StageDef
            {
                name = "Essence", path = "StageB", audienceSign = -1f,
                palette = new[] { new Color(1f, 0.7f, 0.25f), new Color(1f, 0.45f, 0.1f), new Color(1f, 0.87f, 0.65f) },
                strobeColor = new Color(1f, 0.93f, 0.8f),
                blinderColor = new Color(1f, 0.68f, 0.3f),
                beamAngle = 3.8f,
                heads = Mirror(new Vector3(6.1f, 10.55f, 1f), new Vector3(10.6f, 8.55f, 1.1f),
                    new Vector3(1f, 7.65f, 2.3f), new Vector3(3f, 7.65f, 2.3f)),
                floorHeads = Mirror(new Vector3(3f, 0.85f, 3.4f), new Vector3(6f, 0.85f, 3f)),
                strobes = Mirror(new Vector3(7.3f, 6.5f, 2.2f), new Vector3(11.9f, 6.2f, 1.7f)),
                blinders = Mirror(new Vector3(9.8f, 2.95f, 1.9f), new Vector3(2.2f, 0.95f, 3.6f)),
                washes = Grid(new[] { -7f, 0f, 7f }, new[] { 10f, 17f }),
            },
        };
    }

    [MenuItem("Beach Please/Build Concert Lights")]
    public static void Build()
    {
        if (EditorApplication.isPlaying) return;
        var scene = EditorSceneManager.GetActiveScene();

        var assets = new Assets();
        foreach (var old in scene.GetRootGameObjects())
            if (old.name == "_ConcertLights") Undo.DestroyObjectImmediate(old);

        var root = new GameObject("_ConcertLights");
        Undo.RegisterCreatedObjectUndo(root, "Build Concert Lights");

        int built = 0;
        foreach (var def in Stages())
        {
            var stage = GameObject.Find(def.path);
            if (stage == null)
            {
                Debug.LogWarning($"Concert lights: nu gasesc scena {def.path}.");
                continue;
            }
            BuildStage(root.transform, stage, def, assets);
            built++;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log($"Concert lights: {built} scene gata.");
    }

    static void BuildStage(Transform root, GameObject stage, StageDef def, Assets a)
    {
        Vector3 audience = stage.transform.forward * def.audienceSign;
        audience.y = 0f;
        audience.Normalize();

        var go = new GameObject("Lights_" + def.name);
        go.transform.SetParent(root, false);
        go.transform.SetPositionAndRotation(stage.transform.position, Quaternion.LookRotation(audience, Vector3.up));

        var music = go.AddComponent<StageMusic>();
        music.setlist = stage.GetComponent<StageSetlist>();

        var show = go.AddComponent<ConcertLights>();
        show.music = music;
        show.palette = def.palette;
        show.strobeColor = def.strobeColor;
        show.blinderColor = def.blinderColor;
        show.beamAngle = def.beamAngle;
        show.groundY = stage.transform.position.y;

        var pools = Group(go.transform, "GroundPools");
        var fixtures = Group(go.transform, "MovingHeads");
        float maxX = 1f;
        foreach (var p in Concat(def.heads, def.floorHeads)) maxX = Mathf.Max(maxX, Mathf.Abs(p.x));

        void AddHeads(Vector3[] list, bool floor)
        {
            if (list == null) return;
            foreach (var p in list)
                show.heads.Add(MovingHead(fixtures, pools, p, p.x / maxX, floor, a));
        }
        AddHeads(def.heads, false);
        AddHeads(def.floorHeads, true);

        if (def.lasers != null)
        {
            var lg = Group(go.transform, "Lasers");
            float lmax = 1f;
            foreach (var p in def.lasers) lmax = Mathf.Max(lmax, Mathf.Abs(p.x));
            foreach (var p in def.lasers)
                show.lasers.Add(Laser(lg, p, def.lasersPerEmitter, p.x / lmax, a));
        }

        var sg = Group(go.transform, "Strobes");
        foreach (var p in def.strobes) show.strobes.Add(Strobe(sg, p, a));

        var bg = Group(go.transform, "Blinders");
        foreach (var p in def.blinders) show.blinders.AddRange(Blinder(bg, p, a));

        var wg = Group(go.transform, "AudienceWash");
        foreach (var p in def.washes)
        {
            var w = Quad(wg, "Wash", new Vector3(p.x, 0.05f, p.z), a.pool);
            w.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            w.transform.localScale = new Vector3(def.washRadius * 2f, def.washRadius * 2f, 1f);
            show.washes.Add(w.GetComponent<Renderer>());
        }
    }

    // ---------- corpuri de iluminat ----------

    static ConcertLights.MovingHead MovingHead(Transform parent, Transform pools, Vector3 pos, float slot, bool floor, Assets a)
    {
        var root = new GameObject(floor ? "MovingHead_Floor" : "MovingHead");
        root.transform.SetParent(parent, false);
        root.transform.localPosition = pos;

        Box(root.transform, "Base", new Vector3(0f, 0.06f, 0f), new Vector3(0.5f, 0.12f, 0.5f), a.fixture);
        var pan = new GameObject("Pan").transform;
        pan.SetParent(root.transform, false);
        pan.localPosition = new Vector3(0f, 0.12f, 0f);
        Box(pan, "YokeL", new Vector3(-0.2f, 0.22f, 0f), new Vector3(0.06f, 0.42f, 0.18f), a.fixture);
        Box(pan, "YokeR", new Vector3(0.2f, 0.22f, 0f), new Vector3(0.06f, 0.42f, 0.18f), a.fixture);

        var tilt = new GameObject("Tilt").transform;
        tilt.SetParent(pan, false);
        tilt.localPosition = new Vector3(0f, 0.34f, 0f);
        Box(tilt, "Head", Vector3.zero, new Vector3(0.3f, 0.3f, 0.48f), a.fixture);

        var lens = Quad(tilt, "Lens", new Vector3(0f, 0f, 0.26f), a.flare);
        lens.transform.localScale = Vector3.one * 0.9f;

        var beam = new GameObject("Beam");
        beam.transform.SetParent(tilt, false);
        beam.transform.localPosition = new Vector3(0f, 0f, 0.25f);
        beam.AddComponent<MeshFilter>().sharedMesh = a.cone;
        var br = beam.AddComponent<MeshRenderer>();
        br.sharedMaterial = a.beam;
        Quiet(br);

        var pool = Quad(pools, "Pool", Vector3.zero, a.pool);
        pool.GetComponent<Renderer>().enabled = false;

        return new ConcertLights.MovingHead
        {
            pan = pan, tilt = tilt, beam = beam.transform,
            beamRenderer = br, lens = lens.GetComponent<Renderer>(), pool = pool.GetComponent<Renderer>(),
            slot = slot, floor = floor,
        };
    }

    static ConcertLights.LaserEmitter Laser(Transform parent, Vector3 pos, int count, float slot, Assets a)
    {
        var root = new GameObject("LaserEmitter");
        root.transform.SetParent(parent, false);
        root.transform.localPosition = pos;
        Box(root.transform, "Body", new Vector3(0f, 0.12f, 0f), new Vector3(0.45f, 0.24f, 0.45f), a.fixture);

        var pivot = new GameObject("Pivot").transform;
        pivot.SetParent(root.transform, false);
        pivot.localPosition = new Vector3(0f, 0.15f, 0.24f);

        var em = new ConcertLights.LaserEmitter { pivot = pivot, slot = slot };
        for (int i = 0; i < count; i++)
        {
            var b = new GameObject("Laser_" + i);
            b.transform.SetParent(pivot, false);
            b.AddComponent<MeshFilter>().sharedMesh = a.cone;
            var r = b.AddComponent<MeshRenderer>();
            r.sharedMaterial = a.laser;
            Quiet(r);
            em.beams.Add(b.transform);
        }
        var flare = Quad(pivot, "Flare", Vector3.zero, a.flare);
        flare.transform.localScale = Vector3.one * 0.8f;
        em.flare = flare.GetComponent<Renderer>();
        return em;
    }

    static ConcertLights.Strobe Strobe(Transform parent, Vector3 pos, Assets a)
    {
        var root = new GameObject("Strobe");
        root.transform.SetParent(parent, false);
        root.transform.localPosition = pos;
        Box(root.transform, "Body", new Vector3(0f, 0.12f, 0f), new Vector3(0.9f, 0.24f, 0.2f), a.fixture);
        var panel = Quad(root.transform, "Panel", new Vector3(0f, 0.12f, 0.11f), a.panel);
        panel.transform.localScale = new Vector3(0.85f, 0.2f, 1f);
        var flare = Quad(root.transform, "Flare", new Vector3(0f, 0.12f, 0.15f), a.flare);
        flare.transform.localScale = Vector3.one * 4f;
        return new ConcertLights.Strobe { panel = panel.GetComponent<Renderer>(), flare = flare.GetComponent<Renderer>() };
    }

    static IEnumerable<Renderer> Blinder(Transform parent, Vector3 pos, Assets a)
    {
        var root = new GameObject("Blinder");
        root.transform.SetParent(parent, false);
        root.transform.localPosition = pos;
        Box(root.transform, "Body", new Vector3(0f, 0.17f, 0f), new Vector3(0.7f, 0.34f, 0.18f), a.fixture);
        foreach (float x in new[] { -0.17f, 0.17f })
        {
            var f = Quad(root.transform, "Cell", new Vector3(x, 0.17f, 0.1f), a.flare);
            f.transform.localScale = Vector3.one * 1.3f;
            yield return f.GetComponent<Renderer>();
        }
    }

    // ---------- ajutoare ----------

    static Transform Group(Transform parent, string name)
    {
        var g = new GameObject(name).transform;
        g.SetParent(parent, false);
        return g;
    }

    static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, Material m)
    {
        var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(b.GetComponent<Collider>());
        b.name = name;
        b.transform.SetParent(parent, false);
        b.transform.localPosition = pos;
        b.transform.localScale = size;
        var r = b.GetComponent<Renderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = ShadowCastingMode.Off;
        return b;
    }

    static GameObject Quad(Transform parent, string name, Vector3 pos, Material m)
    {
        var q = new GameObject(name);
        q.transform.SetParent(parent, false);
        q.transform.localPosition = pos;
        q.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        var r = q.AddComponent<MeshRenderer>();
        r.sharedMaterial = m;
        Quiet(r);
        return q;
    }

    static void Quiet(Renderer r)
    {
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.lightProbeUsage = LightProbeUsage.Off;
        r.reflectionProbeUsage = ReflectionProbeUsage.Off;
    }

    static Vector3[] Mirror(params Vector3[] right)
    {
        var list = new List<Vector3>();
        foreach (var p in right) { list.Add(new Vector3(-p.x, p.y, p.z)); }
        list.Reverse();
        foreach (var p in right) list.Add(p);
        return list.ToArray();
    }

    static Vector3[] Grid(float[] xs, float[] zs)
    {
        var list = new List<Vector3>();
        foreach (var z in zs) foreach (var x in xs) list.Add(new Vector3(x, 0f, z));
        return list.ToArray();
    }

    static Vector3[] Concat(params Vector3[][] parts)
    {
        var list = new List<Vector3>();
        foreach (var p in parts) if (p != null) list.AddRange(p);
        return list.ToArray();
    }

    // ---------- materiale si mesh ----------

    class Assets
    {
        public Material beam, laser, pool, flare, panel, fixture;
        public Mesh cone;

        public Assets()
        {
            if (!AssetDatabase.IsValidFolder(Folder))
                AssetDatabase.CreateFolder("Assets/BPEnvironment", "ConcertLights");

            var beamShader = Shader.Find("BeachPlease/ConcertBeam");
            var glowShader = Shader.Find("BeachPlease/ConcertGlow");

            beam = Mat("Beam", beamShader, m => { m.SetFloat("_EdgePower", 3f); m.SetFloat("_LengthFade", 1.6f); m.SetFloat("_Haze", 0.5f); m.SetFloat("_NearFade", 5f); });
            laser = Mat("Laser", beamShader, m => { m.SetFloat("_EdgePower", 0.5f); m.SetFloat("_LengthFade", 0.7f); m.SetFloat("_Haze", 0.55f); m.SetFloat("_NearFade", 3f); });
            pool = Mat("GroundPool", glowShader, m => { m.SetFloat("_Softness", 1.6f); m.SetFloat("_Billboard", 0f); });
            flare = Mat("Flare", glowShader, m => { m.SetFloat("_Softness", 3f); m.SetFloat("_Billboard", 1f); m.SetFloat("_CameraPush", 0.3f); });
            panel = Mat("StrobePanel", glowShader, m => { m.SetFloat("_Softness", 0.5f); m.SetFloat("_Billboard", 0f); });
            fixture = Mat("Fixture", Shader.Find("Universal Render Pipeline/Lit"), m =>
            {
                m.SetColor("_BaseColor", new Color(0.05f, 0.05f, 0.06f));
                m.SetFloat("_Metallic", 0.6f);
                m.SetFloat("_Smoothness", 0.45f);
            });
            cone = Cone();
            AssetDatabase.SaveAssets();
        }

        static Material Mat(string name, Shader shader, System.Action<Material> setup)
        {
            string path = $"{Folder}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = shader;
            setup(m);
            EditorUtility.SetDirty(m);
            return m;
        }

        // Con deschis, lungime 1 pe +Z, raza 1 la capat. UV.y = 0 la sursa, 1 la capat.
        static Mesh Cone()
        {
            string path = $"{Folder}/BeamCone.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh { name = "BeamCone" };
                AssetDatabase.CreateAsset(mesh, path);
            }
            mesh.Clear();
            const int seg = 20;
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var uv = new List<Vector2>();
            var tri = new List<int>();
            const float tip = 0.02f;
            for (int i = 0; i <= seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                var normal = new Vector3(dir.x, dir.y, -1f).normalized;
                v.Add(dir * tip); n.Add(normal); uv.Add(new Vector2((float)i / seg, 0f));
                v.Add(dir + Vector3.forward); n.Add(normal); uv.Add(new Vector2((float)i / seg, 1f));
            }
            for (int i = 0; i < seg; i++)
            {
                int a0 = i * 2, a1 = a0 + 1, b0 = a0 + 2, b1 = a0 + 3;
                tri.AddRange(new[] { a0, b0, a1, a1, b0, b1 });
            }
            mesh.SetVertices(v);
            mesh.SetNormals(n);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(tri, 0);
            mesh.bounds = new Bounds(new Vector3(0f, 0f, 0.5f), new Vector3(2f, 2f, 1f));
            EditorUtility.SetDirty(mesh);
            return mesh;
        }
    }
}
