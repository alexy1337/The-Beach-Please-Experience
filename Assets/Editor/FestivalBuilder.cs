// Pune acest fisier in Assets/Editor/.
// BeamSway.cs trebuie sa fie in Assets/Scripts/ (NU in Editor).
// Meniul de sus "Beach Please":
//   - "Creeaza scenele (truss + lumini)"
//   - "Seteaza noaptea"
#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class FestivalBuilder
{
    const string GenDir = "Assets/Generated";
    const string PrefabDir = "Assets/Prefabs/Generated";
    const string PrefabPath = PrefabDir + "/StageRig.prefab";

    static readonly Color Magenta = new Color(1f, 0f, 0.8f);
    static readonly Color Cyan = new Color(0f, 0.9f, 1f);
    static readonly Color Purple = new Color(0.6f, 0.1f, 1f);
    static readonly Color Gold = new Color(1f, 0.75f, 0.1f);

    // ---------------------------------------------------------------- scene

    [MenuItem("Beach Please/Creeaza scenele (truss + lumini)")]
    public static void BuildStages()
    {
        if (Shader.Find("Universal Render Pipeline/Lit") == null)
        {
            EditorUtility.DisplayDialog("Lipseste URP", "Proiectul nu pare sa foloseasca URP.", "OK");
            return;
        }

        var existing = GameObject.Find("_Stages");
        if (existing != null &&
            !EditorUtility.DisplayDialog("Scenele exista deja",
                "Exista deja _Stages in scena. Le inlocuiesc?", "Da", "Nu"))
            return;

        EnsureFolders();
        BuildStagePrefab();

        if (existing != null) Undo.DestroyObjectImmediate(existing);

        var root = new GameObject("_Stages");
        Undo.RegisterCreatedObjectUndo(root, "Creeaza scenele");

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        PlaceStage(prefab, root.transform, "StageA_BeachPlease", new Vector3(-16, 0, -19), 0f, "M_LED_StageA", Magenta);
        PlaceStage(prefab, root.transform, "StageB_Essence", new Vector3(26, 0, 8), 240f, "M_LED_StageB", Cyan);
        PlaceStage(prefab, root.transform, "StageC_Nibiru", new Vector3(3, 0, -22), 0f, "M_LED_StageC", Purple);

        EditorSceneManager.MarkSceneDirty(root.scene);
        Selection.activeGameObject = root;
        Debug.Log("Scenele au fost create in _Stages. Dezactiveaza StageX_LED din _Greybox. Ctrl+S ca sa salvezi.");
    }

    static void PlaceStage(GameObject prefab, Transform parent, string name, Vector3 pos, float rotY,
        string ledMatName, Color ledColor)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        Undo.RegisterCreatedObjectUndo(go, "Creeaza scenele");
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0, rotY, 0);

        // Fiecare scena are propriul material de ecran, ca sa-i poti pune alt banner.
        var led = go.transform.Find("LED_Screen");
        if (led != null)
        {
            var r = led.GetComponent<Renderer>();
            r.sharedMaterial = UnlitMat(ledMatName, ledColor);
            PrefabUtility.RecordPrefabInstancePropertyModifications(r);
        }
    }

    static void BuildStagePrefab()
    {
        var trussMat = LitMat("M_Truss", new Color(0.12f, 0.12f, 0.14f), 0.5f, 0.9f);
        var fixtureMat = LitMat("M_Fixture", new Color(0.03f, 0.03f, 0.03f), 0.4f, 0.5f);
        var neonMat = EmissiveMat("M_Neon_Magenta", Magenta, 4f);
        var defaultLed = UnlitMat("M_LED_Default", Magenta);
        var fade = FadeTexture();
        var beamMats = new[]
        {
            BeamMat("M_Beam_Magenta", Magenta, fade),
            BeamMat("M_Beam_Cyan", Cyan, fade),
            BeamMat("M_Beam_Purple", Purple, fade),
            BeamMat("M_Beam_Gold", Gold, fade),
        };
        var cone = ConeMesh();
        var truss = TrussMesh();

        var root = new GameObject("StageRig");

        // Truss
        var t = new GameObject("Truss");
        t.transform.SetParent(root.transform, false);
        t.AddComponent<MeshFilter>().sharedMesh = truss;
        t.AddComponent<MeshRenderer>().sharedMaterial = trussMat;

        // Ecran LED (in spate, cu fata spre public = +Z)
        var led = GameObject.CreatePrimitive(PrimitiveType.Quad);
        led.name = "LED_Screen";
        Object.DestroyImmediate(led.GetComponent<Collider>());
        led.transform.SetParent(root.transform, false);
        led.transform.localPosition = new Vector3(0, 4.1f, -2.6f);
        led.transform.localRotation = Quaternion.Euler(0, 180, 0);
        led.transform.localScale = new Vector3(10, 5, 1);
        led.GetComponent<Renderer>().sharedMaterial = defaultLed;

        // Banda neon pe marginea din fata a platformei
        var neon = GameObject.CreatePrimitive(PrimitiveType.Cube);
        neon.name = "Neon_Front";
        Object.DestroyImmediate(neon.GetComponent<Collider>());
        neon.transform.SetParent(root.transform, false);
        neon.transform.localPosition = new Vector3(0, 1.22f, 3.02f);
        neon.transform.localScale = new Vector3(12, 0.05f, 0.05f);
        neon.GetComponent<Renderer>().sharedMaterial = neonMat;

        var lights = new GameObject("Lights");
        lights.transform.SetParent(root.transform, false);

        // 6 lumini pe grinda din fata, cu raze spre public
        float[] frontX = { -5f, -3f, -1f, 1f, 3f, 5f };
        for (int i = 0; i < frontX.Length; i++)
        {
            float yaw = (i % 2 == 0 ? -1f : 1f) * (10f + 4f * i);
            AddFixture(lights.transform, "Front_" + i, new Vector3(frontX[i], 8.3f, 2.8f),
                Quaternion.Euler(35f, yaw, 0), 22f, 3f, beamMats[i % beamMats.Length], fixtureMat, cone, 0.4f);
        }

        // 4 raze spre cer, pe grinda din spate
        float[] backX = { -5f, -1.7f, 1.7f, 5f };
        for (int i = 0; i < backX.Length; i++)
        {
            float yaw = (i < 2 ? -1f : 1f) * 15f;
            AddFixture(lights.transform, "Sky_" + i, new Vector3(backX[i], 8.3f, -2.8f),
                Quaternion.Euler(-65f, yaw, 0), 40f, 3f, beamMats[(i + 1) % beamMats.Length], fixtureMat, cone, 0.25f);
        }

        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
    }

    static void AddFixture(Transform parent, string name, Vector3 pos, Quaternion aim, float length,
        float endDiameter, Material beamMat, Material bodyMat, Mesh cone, float speed)
    {
        var fixture = new GameObject("Fixture_" + name);
        fixture.transform.SetParent(parent, false);
        fixture.transform.localPosition = pos;

        var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
        body.name = "Body";
        Object.DestroyImmediate(body.GetComponent<Collider>());
        body.transform.SetParent(fixture.transform, false);
        body.transform.localScale = new Vector3(0.3f, 0.35f, 0.3f);
        body.GetComponent<Renderer>().sharedMaterial = bodyMat;

        var pivot = new GameObject("BeamPivot");
        pivot.transform.SetParent(fixture.transform, false);
        pivot.transform.localRotation = aim;
        var sway = pivot.AddComponent<BeamSway>();
        sway.speed = speed;

        var beam = new GameObject("Beam");
        beam.transform.SetParent(pivot.transform, false);
        beam.transform.localScale = new Vector3(endDiameter, endDiameter, length);
        beam.AddComponent<MeshFilter>().sharedMesh = cone;
        var r = beam.AddComponent<MeshRenderer>();
        r.sharedMaterial = beamMat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    // ---------------------------------------------------------------- noaptea

    [MenuItem("Beach Please/Seteaza noaptea")]
    public static void SetNight()
    {
        EnsureFolders();

        // Cer de noapte
        var skyPath = GenDir + "/M_Skybox_Night.mat";
        var sky = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
        if (sky == null)
        {
            sky = new Material(Shader.Find("Skybox/Procedural"));
            sky.SetFloat("_SunSize", 0.02f);
            sky.SetFloat("_AtmosphereThickness", 0.6f);
            sky.SetColor("_SkyTint", new Color(0.25f, 0.15f, 0.45f));
            sky.SetColor("_GroundColor", new Color(0.02f, 0.02f, 0.05f));
            sky.SetFloat("_Exposure", 0.12f);
            AssetDatabase.CreateAsset(sky, skyPath);
        }
        RenderSettings.skybox = sky;

        // Lumina ambientala si ceata
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.06f, 0.05f, 0.12f);
        RenderSettings.reflectionIntensity = 0.3f;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.04f, 0.03f, 0.08f);
        RenderSettings.fogDensity = 0.008f;

        // Soarele devine luna
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (l.type != LightType.Directional) continue;
            Undo.RecordObject(l, "Seteaza noaptea");
            Undo.RecordObject(l.transform, "Seteaza noaptea");
            l.intensity = 0.25f;
            l.color = new Color(0.55f, 0.65f, 1f);
            l.transform.rotation = Quaternion.Euler(35f, -30f, 0f);
        }

        // Harta de pe sol: mai intunecata, altfel ramane luminata ca ziua
        var map = GameObject.Find("HartaSol");
        if (map != null)
        {
            var mat = map.GetComponent<Renderer>().sharedMaterial;
            if (mat != null)
            {
                var tex = mat.mainTexture;
                Undo.RecordObject(mat, "Seteaza noaptea");
                mat.shader = Shader.Find("Universal Render Pipeline/Unlit");
                if (tex != null) mat.SetTexture("_BaseMap", tex);
                mat.SetColor("_BaseColor", new Color(0.35f, 0.35f, 0.4f));
                EditorUtility.SetDirty(mat);
            }
        }

        // Bloom, ca neonul si razele sa straluceasca
        var profilePath = GenDir + "/Night_VolumeProfile.asset";
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, profilePath);
        }
        if (!profile.TryGet(out Bloom bloom))
        {
            bloom = profile.Add<Bloom>(true);
            AssetDatabase.AddObjectToAsset(bloom, profile);
        }
        bloom.threshold.Override(0.9f);
        bloom.intensity.Override(1.5f);
        bloom.scatter.Override(0.7f);
        EditorUtility.SetDirty(profile);

        var volumeGo = GameObject.Find("Night_Volume");
        if (volumeGo == null)
        {
            volumeGo = new GameObject("Night_Volume");
            Undo.RegisterCreatedObjectUndo(volumeGo, "Seteaza noaptea");
            var v = volumeGo.AddComponent<Volume>();
            v.isGlobal = true;
            v.priority = 10;
            v.sharedProfile = profile;
        }

        // Post-processing pornit pe camera jucatorului
        var cam = Camera.main;
        if (cam != null)
        {
            var data = cam.GetComponent<UniversalAdditionalCameraData>();
            if (data != null)
            {
                Undo.RecordObject(data, "Seteaza noaptea");
                data.renderPostProcessing = true;
            }
        }

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Noaptea a fost setata: cer, luna, ceata, bloom. Ctrl+S ca sa salvezi.");
    }

    // ---------------------------------------------------------------- asset-uri

    static void EnsureFolders()
    {
        if (!AssetDatabase.IsValidFolder(GenDir)) AssetDatabase.CreateFolder("Assets", "Generated");
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs")) AssetDatabase.CreateFolder("Assets", "Prefabs");
        if (!AssetDatabase.IsValidFolder(PrefabDir)) AssetDatabase.CreateFolder("Assets/Prefabs", "Generated");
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
        m.SetColor("_BaseColor", c * 0.2f);
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", c * intensity);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static Material UnlitMat(string name, Color c)
    {
        var path = GenDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        m.SetColor("_BaseColor", c);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static Material BeamMat(string name, Color c, Texture2D fade)
    {
        var path = GenDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        m.SetTexture("_BaseMap", fade);
        m.SetColor("_BaseColor", new Color(c.r, c.g, c.b, 0.35f));
        // Transparent, aditiv, vizibil din ambele parti
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 2f);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
        m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
        m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
        m.SetFloat("_ZWrite", 0f);
        m.SetFloat("_Cull", 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)RenderQueue.Transparent;
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static Texture2D FadeTexture()
    {
        var path = GenDir + "/T_BeamFade.asset";
        var t = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (t != null) return t;
        const int h = 64;
        t = new Texture2D(4, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < h; y++)
        {
            float a = Mathf.Pow(1f - y / (float)(h - 1), 1.6f);
            for (int x = 0; x < 4; x++) t.SetPixel(x, y, new Color(1, 1, 1, a));
        }
        t.Apply();
        AssetDatabase.CreateAsset(t, path);
        return t;
    }

    // Con deschis, lungime 1 pe +Z, diametru 1 la capat (se scaleaza din Transform).
    static Mesh ConeMesh()
    {
        var path = GenDir + "/Mesh_BeamCone.asset";
        var m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (m != null) return m;
        const int seg = 24;
        const float r0 = 0.02f, r1 = 0.5f;
        var verts = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();
        for (int i = 0; i <= seg; i++)
        {
            float a = i / (float)seg * Mathf.PI * 2f;
            float cx = Mathf.Cos(a), cy = Mathf.Sin(a);
            verts.Add(new Vector3(cx * r0, cy * r0, 0f)); uvs.Add(new Vector2(i / (float)seg, 0f));
            verts.Add(new Vector3(cx * r1, cy * r1, 1f)); uvs.Add(new Vector2(i / (float)seg, 1f));
        }
        for (int i = 0; i < seg; i++)
        {
            int a = i * 2, b = a + 1, c = a + 2, d = a + 3;
            tris.Add(a); tris.Add(b); tris.Add(c);
            tris.Add(c); tris.Add(b); tris.Add(d);
        }
        m = new Mesh { name = "BeamCone" };
        m.SetVertices(verts); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
        m.RecalculateNormals(); m.RecalculateBounds();
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    // Structura de truss: 4 turnuri + 4 grinzi sus, tot intr-un singur mesh.
    static Mesh TrussMesh()
    {
        var path = GenDir + "/Mesh_StageTruss.asset";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null) return existing;

        var cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        var parts = new List<CombineInstance>();
        const float x = 6.6f, z = 2.8f, top = 8.6f, w = 0.4f;

        // Turnuri
        AddTruss(parts, cube, new Vector3(-x, 0, -z), new Vector3(-x, top, -z), w);
        AddTruss(parts, cube, new Vector3(x, 0, -z), new Vector3(x, top, -z), w);
        AddTruss(parts, cube, new Vector3(-x, 0, z), new Vector3(-x, top, z), w);
        AddTruss(parts, cube, new Vector3(x, 0, z), new Vector3(x, top, z), w);
        // Grinzi sus
        AddTruss(parts, cube, new Vector3(-x, top, z), new Vector3(x, top, z), w);
        AddTruss(parts, cube, new Vector3(-x, top, -z), new Vector3(x, top, -z), w);
        AddTruss(parts, cube, new Vector3(-x, top, -z), new Vector3(-x, top, z), w);
        AddTruss(parts, cube, new Vector3(x, top, -z), new Vector3(x, top, z), w);

        var m = new Mesh { name = "StageTruss", indexFormat = IndexFormat.UInt32 };
        m.CombineMeshes(parts.ToArray(), true, true);
        m.RecalculateBounds();
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static void AddTruss(List<CombineInstance> parts, Mesh cube, Vector3 a, Vector3 b, float w)
    {
        var dir = b - a;
        float len = dir.magnitude;
        var fwd = dir / len;
        var up = Mathf.Abs(Vector3.Dot(fwd, Vector3.up)) > 0.9f ? Vector3.forward : Vector3.up;
        var q = Quaternion.LookRotation(fwd, up);
        float h = w * 0.5f;
        var corners = new[] { new Vector2(-h, -h), new Vector2(h, -h), new Vector2(h, h), new Vector2(-h, h) };

        // 4 bare lungi
        foreach (var c in corners)
            AddBar(parts, cube, a + q * new Vector3(c.x, c.y, 0), a + q * new Vector3(c.x, c.y, len), 0.05f);

        // Diagonale in zig-zag pe fiecare fata
        int n = Mathf.Max(1, Mathf.CeilToInt(len / w));
        float step = len / n;
        for (int f = 0; f < 4; f++)
        {
            var c1 = corners[f];
            var c2 = corners[(f + 1) % 4];
            for (int i = 0; i < n; i++)
            {
                var p1 = i % 2 == 0 ? c1 : c2;
                var p2 = i % 2 == 0 ? c2 : c1;
                AddBar(parts, cube,
                    a + q * new Vector3(p1.x, p1.y, i * step),
                    a + q * new Vector3(p2.x, p2.y, (i + 1) * step), 0.025f);
            }
        }
    }

    static void AddBar(List<CombineInstance> parts, Mesh cube, Vector3 p1, Vector3 p2, float thickness)
    {
        var d = p2 - p1;
        float len = d.magnitude;
        if (len < 0.0001f) return;
        var fwd = d / len;
        var up = Mathf.Abs(Vector3.Dot(fwd, Vector3.up)) > 0.9f ? Vector3.forward : Vector3.up;
        parts.Add(new CombineInstance
        {
            mesh = cube,
            transform = Matrix4x4.TRS((p1 + p2) * 0.5f, Quaternion.LookRotation(fwd, up),
                new Vector3(thickness, thickness, len))
        });
    }
}
#endif
