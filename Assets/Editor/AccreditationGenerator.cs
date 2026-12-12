
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

public static class AccreditationGenerator
{
    const string Dir = "Assets/AccreditationEnvironment";

    [MenuItem("Beach Please/Generate Accreditation Booth")]
    public static void Generate()
    {
        var scene = EditorSceneManager.GetActiveScene();

        if (EditorApplication.isPlaying ||
            scene.name != "Accreditation")
        {
            Debug.LogWarning("Open Accreditation scene first.");
            return;
        }

        Directory.CreateDirectory(Dir + "/Materials");
        Directory.CreateDirectory(Dir + "/Textures");
        Directory.CreateDirectory("Assets/Prefabs/Buildings");

        AssetDatabase.Refresh();

        var shader = Shader.Find("Universal Render Pipeline/Lit");

        if (!shader)
        {
            Debug.LogError("URP Lit shader missing");
            return;
        }

        // Remove previous container
        foreach (var old in scene.GetRootGameObjects())
        {
            if (old.name == "BP_Accreditation")
            {
                if (!EditorUtility.DisplayDialog(
                    "Accreditation",
                    "Replace existing booth?",
                    "Replace",
                    "Cancel"))
                    return;

                Undo.DestroyObjectImmediate(old);
            }
        }

        var root = new GameObject("BP_Accreditation");

        Undo.RegisterCreatedObjectUndo(root, "Generate booth");

        var p = root.transform;

        // ==========================================
        // MATERIALS
        // ==========================================

        var white = Mat(
            "White", new Color(.84f, .86f, .87f), shader);

        var steel = Mat(
            "Steel", new Color(.53f, .56f, .58f), shader);

        var dark = Mat(
            "Dark", new Color(.055f, .06f, .075f), shader);

        var glass = Mat(
            "WindowDark", new Color(.12f, .18f, .23f), shader);

        var pink = Mat(
            "Pink", new Color(.72f, .025f, .30f), shader);

        var facade = Mat(
            "Facade", Color.white, shader);

        facade.SetTexture("_BaseMap", FacadeTexture());

        EditorUtility.SetDirty(facade);

        // ==========================================
        // CONTAINER STRUCTURE
        // ==========================================

        Box("Floor", p,
            0, .1f, 0,
            6, .2f, 2.5f,
            steel, true);

        Box("Roof", p,
            0, 2.75f, 0,
            6.12f, .14f, 2.62f,
            white, true);

        Box("Back", p,
            0, 1.43f, 1.2f,
            6, 2.65f, .1f,
            steel, true);

        Box("LeftWall", p,
            -2.95f, 1.43f, 0,
            .1f, 2.65f, 2.4f,
            steel, true);

        Box("RightWall", p,
            2.95f, 1.43f, 0,
            .1f, 2.65f, 2.4f,
            steel, true);

        // ==========================================
        // PINK AND PURPLE FRONT FACADE
        // ==========================================

        Panel("LowerFacade", p,
            -3, 3, .2f, 1.03f, facade);

        Panel("UpperFacade", p,
            -3, 3, 2.15f, 2.68f, facade);

        // ==========================================
        // FOUR SERVICE WINDOWS
        // ==========================================

        float[] centers =
        {
            -2.15f, -.72f, .72f, 2.15f
        };

        float prev = -3;

        for (int i = 0; i < 4; i++)
        {
            float x = centers[i];
            float left = x - .62f;
            float right = x + .62f;

            Panel(
                "FacadePier_" + i,
                p,
                prev,
                left,
                1.03f,
                2.15f,
                facade);

            prev = right;

            // Service desk group

            var desk = new GameObject(
                i < 2
                ? "WristbandDesk_" + (i + 1)
                : "TopUpDesk_" + (i + 1));

            desk.transform.SetParent(p, false);

            desk.transform.localPosition =
                new Vector3(x, 0, 0);

            var d = desk.transform;

            // White window frames

            foreach (float side in new[] { -1f, 1f })
            {
                Box("WindowFrame", d,
                    side * .62f, 1.59f, -1.28f,
                    .065f, 1.15f, .12f,
                    white);
            }

            Box("TopFrame", d,
                0, 2.15f, -1.28f,
                1.3f, .065f, .12f,
                white);

            Box("BottomFrame", d,
                0, 1.03f, -1.28f,
                1.3f, .065f, .12f,
                white);

            // Service counter

            Box("Counter", d,
                0, 1.02f, -1.08f,
                1.25f, .09f, .65f,
                white, true);

            Box("DeskCabinet", d,
                0, .61f, -.85f,
                1.15f, .74f, .46f,
                dark);

            // Last window is closed

            if (i == 3)
            {
                Box("ClosedWindow", d,
                    0, 1.59f, -1.2f,
                    1.17f, 1.04f, .035f,
                    glass);
            }

            // ======================================
            // PAYMENT TERMINAL
            // ======================================

            var terminal = Box(
                "PaymentTerminal", d,
                .34f, 1.13f, -1.1f,
                .19f, .11f, .27f,
                dark);

            terminal.transform.localRotation =
                Quaternion.Euler(-12, 0, 0);

            Box("TerminalDisplay", d,
                .34f, 1.195f, -1.12f,
                .145f, .015f, .13f,
                glass);

            // ======================================
            // WRISTBANDS
            // ======================================

            if (i < 2)
            {
                for (int j = 0; j < 4; j++)
                {
                    var band = GameObject.CreatePrimitive(
                        PrimitiveType.Cylinder);

                    band.name = "WristbandPlaceholder_" + j;

                    band.transform.SetParent(d, false);

                    band.transform.localPosition =
                        new Vector3(
                            -.4f + j * .14f,
                            1.08f,
                            -1.18f);

                    band.transform.localScale =
                        new Vector3(.085f, .012f, .085f);

                    band.GetComponent<Renderer>()
                        .sharedMaterial = pink;

                    Object.DestroyImmediate(
                        band.GetComponent<Collider>());
                }
            }
        }

        Panel("LastPier", p,
            prev, 3, 1.03f, 2.15f, facade);

        // ==========================================
        // ACCREDITATION SIGN
        // ==========================================

        Label(
            "ACREDITĂRI",
            p,
            new Vector3(0, 2.42f, -1.34f),
            .28f);

        // ==========================================
        // EXTERIOR DETAILS
        // ==========================================

        foreach (float x in new[] { -3f, 3f })
        {
            Box("CornerTrim", p,
                x, 1.44f, -1.24f,
                .045f, 2.65f, .07f,
                steel);
        }

        // Side door

        Box("ServiceDoor", p,
            3.012f, 1.19f, .38f,
            .04f, 1.98f, .85f,
            white);

        Box("DoorHandle", p,
            3.06f, 1.13f, .07f,
            .07f, .08f, .18f,
            dark);

        // Rear metal details

        for (int i = 0; i < 7; i++)
        {
            Box("RearMetalRib", p,
                -2.7f + i * .9f, 1.43f, 1.26f,
                .045f, 2.5f, .06f,
                white);
        }

        // ==========================================
        // SAVE PREFAB AUTOMATICALLY
        // ==========================================

        AssetDatabase.SaveAssets();

        PrefabUtility.SaveAsPrefabAssetAndConnect(
            root,
            "Assets/Prefabs/Buildings/AccreditationBooth.prefab",
            InteractionMode.UserAction);

        EditorSceneManager.MarkSceneDirty(scene);

        Selection.activeGameObject = root;

        if (SceneView.lastActiveSceneView)
            SceneView.lastActiveSceneView.FrameSelected();

        Debug.Log("Accreditation booth and prefab created.");
    }

    // ==============================================
    // CREATE MATERIAL
    // ==============================================

    static Material Mat(
        string name,
        Color c,
        Shader shader)
    {
        string path =
            Dir + "/Materials/" + name + ".mat";

        var m = AssetDatabase.LoadAssetAtPath<Material>(path);

        if (!m)
        {
            m = new Material(shader);
            AssetDatabase.CreateAsset(m, path);
        }

        m.color = c;
        m.SetFloat("_Smoothness", .25f);

        EditorUtility.SetDirty(m);

        return m;
    }

    // ==============================================
    // CREATE CUBE
    // ==============================================

    static GameObject Box(
        string name,
        Transform p,
        float x,
        float y,
        float z,
        float w,
        float h,
        float d,
        Material m,
        bool collision = false)
    {
        var go = GameObject.CreatePrimitive(
            PrimitiveType.Cube);

        go.name = name;

        go.transform.SetParent(p, false);

        go.transform.localPosition =
            new Vector3(x, y, z);

        go.transform.localScale =
            new Vector3(w, h, d);

        go.GetComponent<Renderer>().sharedMaterial = m;

        if (!collision)
        {
            Object.DestroyImmediate(
                go.GetComponent<Collider>());
        }

        return go;
    }

    // ==============================================
    // CREATE FRONT FACADE PANEL
    // ==============================================

    static void Panel(
        string name,
        Transform p,
        float l,
        float r,
        float b,
        float t,
        Material m)
    {
        if (r - l < .001f)
            return;

        var go = new GameObject(name);

        go.transform.SetParent(p, false);

        var mesh = new Mesh();

        mesh.name = name;

        mesh.vertices = new[]
        {
            new Vector3(l, b, -1.255f),
            new Vector3(l, t, -1.255f),
            new Vector3(r, t, -1.255f),
            new Vector3(r, b, -1.255f)
        };

        mesh.uv = new[]
        {
            new Vector2((l + 3) / 6, b / 2.7f),
            new Vector2((l + 3) / 6, t / 2.7f),
            new Vector2((r + 3) / 6, t / 2.7f),
            new Vector2((r + 3) / 6, b / 2.7f)
        };

        mesh.triangles = new[]
        {
            0, 1, 2,
            0, 2, 3
        };

        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        string path =
            Dir + "/Materials/" + name + "Mesh.asset";

        var saved =
            AssetDatabase.LoadAssetAtPath<Mesh>(path);

        if (!saved)
        {
            AssetDatabase.CreateAsset(mesh, path);
            saved = mesh;
        }
        else
        {
            EditorUtility.CopySerialized(mesh, saved);

            Object.DestroyImmediate(mesh);

            EditorUtility.SetDirty(saved);
        }

        go.AddComponent<MeshFilter>().sharedMesh = saved;

        go.AddComponent<MeshRenderer>().sharedMaterial = m;

        var col = go.AddComponent<BoxCollider>();

        col.center = new Vector3(
            (l + r) / 2,
            (b + t) / 2,
            -1.255f);

        col.size = new Vector3(
            r - l,
            t - b,
            .08f);
    }

    // ==============================================
    // CREATE SIGN
    // ==============================================

    static void Label(
        string value,
        Transform p,
        Vector3 position,
        float size)
    {
        var go = new GameObject("AccreditationSign");

        go.transform.SetParent(p, false);
        go.transform.localPosition = position;

        var text = go.AddComponent<TextMesh>();

        text.text = value;
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;

        text.fontSize = 96;
        text.characterSize = size / 10f;

        text.fontStyle = FontStyle.Bold;
        text.color = Color.white;
    }

    // ==============================================
    // GENERATE PINK-PURPLE TEXTURE
    // ==============================================

    static Texture2D FacadeTexture()
    {
        const int w = 1024;
        const int h = 512;

        var tex = new Texture2D(
            w, h, TextureFormat.RGB24, false);

        var pixels = new Color[w * h];

        var purple = new Color(.13f, .065f, .23f);
        var magenta = new Color(.58f, .045f, .24f);

        // Gradient background

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)(w - 1);
                float v = y / (float)(h - 1);

                Color c = Color.Lerp(
                    magenta,
                    purple,
                    v);

                c = Color.Lerp(
                    c,
                    new Color(.85f, .035f, .37f),
                    .28f *
                    Mathf.Exp(-35 * (u - .12f) * (u - .12f))
                    * (1 - v));

                // Subtle geometric grid

                if (x % 64 == 0 || y % 40 == 0)
                {
                    c = Color.Lerp(
                        c,
                        Color.white,
                        .08f);
                }

                pixels[y * w + x] = c;
            }
        }

        // White diagonal decorative lines

        var random = new System.Random(35);

        for (int i = 0; i < 32; i++)
        {
            int x0 = random.Next(w);
            int y0 = random.Next(h);

            int x1 = random.Next(w);
            int y1 = random.Next(h);

            int steps = Mathf.Max(
                Mathf.Abs(x1 - x0),
                Mathf.Abs(y1 - y0));

            for (int j = 0; j <= steps; j++)
            {
                float t =
                    j / (float)Mathf.Max(1, steps);

                int x = Mathf.RoundToInt(
                    Mathf.Lerp(x0, x1, t));

                int y = Mathf.RoundToInt(
                    Mathf.Lerp(y0, y1, t));

                pixels[y * w + x] =
                    Color.Lerp(
                        pixels[y * w + x],
                        Color.white,
                        .38f);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();

        string path =
            Dir + "/Textures/AccreditationFacade.png";

        File.WriteAllBytes(
            path,
            tex.EncodeToPNG());

        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(
            path,
            ImportAssetOptions.ForceSynchronousImport |
            ImportAssetOptions.ForceUpdate);

        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
}
