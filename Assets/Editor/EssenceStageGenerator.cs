
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class EssenceStageGenerator
{
    [MenuItem("Beach Please/Generate Essence Stage")]
    public static void Generate()
    {
        if (EditorApplication.isPlaying)
            return;

        var scene = EditorSceneManager.GetActiveScene();

        if (scene.name != "EssenceStage")
        {
            Debug.LogError("Open the EssenceStage scene first.");
            return;
        }

        // Replace the previous stage.
        foreach (GameObject obj in scene.GetRootGameObjects())
        {
            if (obj.name == "BP_EssenceStage")
                Undo.DestroyObjectImmediate(obj);
        }

        GameObject root = new GameObject("BP_EssenceStage");
        Undo.RegisterCreatedObjectUndo(root, "Generate Essence");

        Transform p = root.transform;

        // Materials
        Material black = Mat("Black", 0.045f);
        Material dark = Mat("Dark", 0.15f);
        Material gray = Mat("Gray", 0.38f);
        Material silver = Mat("Silver", 0.65f);
        Material led = Mat("LED", 0.025f);
        Material white = Mat("Light", 0.9f);

        // ==========================================
        // PLATFORM
        // ==========================================

        Box("Foundation", 0, 1, 0,
            76, 2, 16, black, p, true);

        Box("StageDeck", 0, 2.15f, 0,
            74, 0.3f, 15, dark, p, true);

        // Central stairs
        for (int i = 0; i < 10; i++)
        {
            float h = (i + 1) * 0.23f;

            Box("Step_" + i,
                0, h / 2, -13.7f + i * 0.6f,
                8, h, 0.6f, gray, p, true);
        }

        // ==========================================
        // CENTRAL PERFORMANCE AREA
        // ==========================================

        Box("BackWall", 0, 10, 6,
            30, 16, 1, black, p);

        Box("CentralScreen", 0, 10, 5.3f,
            27, 14.5f, 0.2f, led, p);

        Box("Roof", 0, 18.5f, 0,
            30, 1, 13, black, p);

        // DJ booth
        Box("DJBooth", 0, 3.1f, 0,
            5, 1.6f, 2, black, p);

        // ==========================================
        // CENTRAL HEADER
        // ==========================================

        Box("FrontHeader", 0, 19.8f, -6.5f,
            32, 3.8f, 1.4f, silver, p);

        // Diagonal decorative stripes
        for (int i = -4; i <= 4; i++)
        {
            if (i == 0) continue;

            GameObject stripe = Box(
                "DiagonalPanel",
                i * 3.5f, 19.8f, -7.25f,
                1.1f, 3.8f, 0.15f, dark, p);

            stripe.transform.localRotation =
                Quaternion.Euler(0, 0, -25);
        }

        // Central circular emblem
        Disc("EmblemFrame", 0, 19.8f, -7.5f,
            3.5f, 0.5f, silver, p);

        Disc("EmblemCenter", 0, 19.8f, -7.85f,
            2.5f, 0.2f, black, p);

        // ==========================================
        // FOUR TOWERS
        // ==========================================

        for (int side = -1; side <= 1; side += 2)
        {
            // Tall central tower
            Tower(side * 17, 29, 4.5f,
                side, dark, silver, led, white, p);

            // Smaller exterior tower
            Tower(side * 30, 23, 5.5f,
                side, dark, silver, led, white, p);

            // Large horizontal side LED
            Box("SideScreenHousing", side * 28, 5, -5,
                16, 5.5f, 2, gray, p);

            Box("LEDDisplay", side * 28, 5, -6.15f,
                14.8f, 4.5f, 0.2f, led, p);

            // Vertical LEDs inside central stage
            for (int i = 0; i < 2; i++)
            {
                float x = side * (11.8f + i * 1.8f);

                Box("InnerLEDHousing", x, 10, -5.7f,
                    1.5f, 15, 0.5f, dark, p);

                Box("LEDDisplay", x, 10, -6.1f,
                    1.15f, 14.5f, 0.15f, led, p);
            }

            // Side arch
            Arch(side * 26, 9, 6, 4,
                -4.5f, silver, led, white, p);

            // Horizontal lights above side screens
            Box("SideLightBar", side * 28, 8, -5.5f,
                16, 0.8f, 0.8f, dark, p);

            for (int i = 0; i < 12; i++)
            {
                Lamp(side * 28 - 7 + i * 1.27f,
                    8, -6, black, white, p);
            }

            // Speaker towers
            Truss(side * 21, 22, -5,
                silver, p);

            Speakers(side * 21, 18, -6.4f,
                10, black, gray, p);

            Speakers(side * 34, 17, -5,
                8, black, gray, p);

            // Ground subwoofers
            for (int i = 0; i < 6; i++)
            {
                Box("Subwoofer",
                    side * (5 + i * 2.2f), 0.8f, -9,
                    2, 1.6f, 1.8f, black, p);
            }
        }

        // ==========================================
        // LARGE CONTINUOUS TOP ARCH
        // ==========================================

        Arch(0, 21.7f, 17, 5,
            -6, silver, led, white, p);

        // ==========================================
        // OVERHEAD LIGHTING
        // ==========================================

        Box("OverheadLightRig", 0, 17.4f, -5.5f,
            28, 0.5f, 0.7f, dark, p);

        for (int i = 0; i < 24; i++)
        {
            Lamp(-13.5f + i * 1.17f,
                17.4f, -6,
                black, white, p);
        }

        // Lights along the stage floor
        Box("FloorLightBar", 0, 2.6f, -7.3f,
            30, 0.5f, 0.6f, dark, p);

        for (int i = 0; i < 20; i++)
        {
            Lamp(-14 + i * 1.47f,
                2.6f, -7.7f,
                black, white, p);
        }

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);

        Selection.activeGameObject = root;

        if (SceneView.lastActiveSceneView != null)
            SceneView.lastActiveSceneView.FrameSelected();

        Debug.Log("Essence Stage generated!");
    }

    // ==========================================
    // TOWERS
    // ==========================================

    static void Tower(
        float x, float height, float width, int side,
        Material dark, Material silver,
        Material led, Material white, Transform p)
    {
        float bottom = 2.3f;
        float h = height - bottom;

        Box("TowerBody", x, bottom + h / 2, -3,
            width, h, 3.8f, dark, p);

        // Vertical LED screen
        Box("LEDDisplay", x, bottom + h / 2, -5,
            width * 0.58f, h * 0.9f, 0.2f, led, p);

        // Silver borders
        for (int s = -1; s <= 1; s += 2)
        {
            float bx = x + s * width * 0.4f;

            Box("TowerBorder", bx,
                bottom + h / 2, -5.05f,
                width * 0.18f, h, 0.6f, silver, p);

            // Lights attached to the border
            for (float y = 3.5f;
                y < height - 0.5f; y += 2.2f)
            {
                Lamp(bx, y, -5.4f,
                    dark, white, p);
            }
        }

        // Angular top decoration
        GameObject cap = Box("AngularTop",
            x + side * 0.4f, height - 0.5f, -3,
            width * 0.85f, 1.8f, 3.8f,
            silver, p);

        cap.transform.localRotation =
            Quaternion.Euler(0, 0, side * 25);

        // Metallic side panels
        for (int i = 0; i < 5; i++)
        {
            GameObject panel = Box(
                "DecorativeSidePanel",
                x + side * width * 0.38f,
                5 + i * (h - 4) / 5,
                -5.15f,
                0.6f, 2.2f, 0.3f, silver, p);

            panel.transform.localRotation =
                Quaternion.Euler(0, 0, side * 25);
        }
    }

    // ==========================================
    // CONTINUOUS ARCH AND CURVED LED
    // ==========================================

    static void Arch(
        float cx, float y, float radius,
        float rise, float z,
        Material metal, Material led,
        Material white, Transform p)
    {
        int n = 20;

        Vector3[] vertices = new Vector3[(n + 1) * 2];
        Vector2[] uv = new Vector2[vertices.Length];
        int[] triangles = new int[n * 6];

        Vector3 previous = Vector3.zero;

        for (int i = 0; i <= n; i++)
        {
            float t = (float)i / n;
            float x = cx - radius + 2 * radius * t;
            float h = rise * Mathf.Sin(t * Mathf.PI);

            Vector3 current = new Vector3(x, y + h, z);

            if (i > 0)
            {
                Beam("ArchSegment",
                    previous, current,
                    0.65f, metal, p);
            }

            // Lights placed on the actual arch
            if (i % 2 == 0)
                Lamp(x, y + h, z - 0.4f,
                    metal, white, p);

            vertices[i * 2] =
                new Vector3(x, y - 0.3f, z + 0.5f);

            vertices[i * 2 + 1] =
                new Vector3(x, y + h, z + 0.5f);

            uv[i * 2] = new Vector2(t, 0);
            uv[i * 2 + 1] =
                new Vector2(t, (h + 0.3f) / (rise + 0.3f));

            if (i < n)
            {
                int k = i * 6;
                int v = i * 2;

                triangles[k] = v;
                triangles[k + 1] = v + 1;
                triangles[k + 2] = v + 2;

                triangles[k + 3] = v + 2;
                triangles[k + 4] = v + 1;
                triangles[k + 5] = v + 3;
            }

            previous = current;
        }

        Mesh mesh = new Mesh();
        mesh.vertices = vertices;
        mesh.uv = uv;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        string path = "Assets/EssenceEnvironment/Models/Arch_"
            + cx.ToString("0") + ".asset";

        Mesh saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);

        if (saved == null)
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

        GameObject screen = new GameObject("ArchLED");
        screen.transform.SetParent(p, false);
        screen.AddComponent<MeshFilter>().sharedMesh = saved;
        screen.AddComponent<MeshRenderer>().sharedMaterial = led;

        Box("ArchBottomSupport", cx, y - 0.3f, z,
            radius * 2, 0.6f, 0.6f, metal, p);
    }

    // ==========================================
    // SPEAKERS AND METAL TRUSS
    // ==========================================

    static void Speakers(
        float x, float y, float z, int count,
        Material black, Material gray, Transform p)
    {
        for (int i = 0; i < count; i++)
        {
            float yy = y - i * 0.85f;

            Box("Speaker", x, yy, z,
                1.7f, 0.8f, 1.3f, black, p);

            Box("SpeakerGrille", x, yy, z - 0.68f,
                1.5f, 0.65f, 0.06f, gray, p);
        }
    }

    static void Truss(
        float x, float height, float z,
        Material metal, Transform p)
    {
        for (int s = -1; s <= 1; s += 2)
        {
            Box("TrussColumn", x + s * 0.65f,
                height / 2, z,
                0.15f, height, 0.15f, metal, p);
        }

        for (int i = 0; i < 11; i++)
        {
            float y = i * height / 11;

            Box("HorizontalBrace", x, y, z,
                1.4f, 0.12f, 0.12f, metal, p);

            Beam("DiagonalBrace",
                new Vector3(x - 0.65f, y, z),
                new Vector3(x + 0.65f,
                    y + height / 11, z),
                0.12f, metal, p);
        }

        Box("SpeakerSupport", x, height - 0.5f, z - 0.5f,
            1.7f, 0.4f, 1.6f, metal, p);

        Beam("SpeakerSuspension",
            new Vector3(x, height - 0.7f, z - 1.4f),
            new Vector3(x, 18.4f, z - 1.4f),
            0.12f, metal, p);
    }

    // ==========================================
    // ROUND LIGHTS
    // ==========================================

    static void Lamp(
        float x, float y, float z,
        Material black, Material white, Transform p)
    {
        Disc("LightHousing", x, y, z,
            0.65f, 0.4f, black, p);

        Disc("LightLens", x, y, z - 0.23f,
            0.48f, 0.08f, white, p);
    }

    static void Disc(
        string name, float x, float y, float z,
        float diameter, float depth,
        Material mat, Transform p)
    {
        GameObject obj =
            GameObject.CreatePrimitive(PrimitiveType.Cylinder);

        obj.name = name;
        obj.transform.SetParent(p, false);
        obj.transform.localPosition = new Vector3(x, y, z);

        obj.transform.localRotation =
            Quaternion.Euler(90, 0, 0);

        obj.transform.localScale =
            new Vector3(diameter, depth / 2, diameter);

        obj.GetComponent<Renderer>().sharedMaterial = mat;

        Object.DestroyImmediate(obj.GetComponent<Collider>());
    }

    // ==========================================
    // BASIC GEOMETRY
    // ==========================================

    static GameObject Box(
        string name, float x, float y, float z,
        float sx, float sy, float sz,
        Material mat, Transform p,
        bool collision = false)
    {
        GameObject obj =
            GameObject.CreatePrimitive(PrimitiveType.Cube);

        obj.name = name;
        obj.transform.SetParent(p, false);
        obj.transform.localPosition = new Vector3(x, y, z);
        obj.transform.localScale = new Vector3(sx, sy, sz);

        obj.GetComponent<Renderer>().sharedMaterial = mat;

        if (!collision)
            Object.DestroyImmediate(obj.GetComponent<Collider>());

        return obj;
    }

    static void Beam(
        string name, Vector3 a, Vector3 b,
        float thickness, Material mat, Transform p)
    {
        Vector3 mid = (a + b) / 2;

        GameObject obj = Box(
            name, mid.x, mid.y, mid.z,
            thickness, Vector3.Distance(a, b) + thickness * 0.3f,
            thickness, mat, p);

        obj.transform.localRotation =
            Quaternion.FromToRotation(Vector3.up, b - a);
    }

    static Material Mat(string name, float value)
    {
        string folder = "Assets/EssenceEnvironment";

        if (!AssetDatabase.IsValidFolder(folder))
            AssetDatabase.CreateFolder("Assets", "EssenceEnvironment");

        if (!AssetDatabase.IsValidFolder(folder + "/Materials"))
            AssetDatabase.CreateFolder(folder, "Materials");

        if (!AssetDatabase.IsValidFolder(folder + "/Models"))
            AssetDatabase.CreateFolder(folder, "Models");

        string path = folder + "/Materials/Essence_" + name + ".mat";

        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);

        if (mat == null)
        {
            mat = new Material(
                Shader.Find("Universal Render Pipeline/Lit"));

            AssetDatabase.CreateAsset(mat, path);
        }

        mat.color = new Color(value, value, value);

        if (mat.HasProperty("_Metallic"))
            mat.SetFloat("_Metallic", name == "Silver" ? 0.6f : 0);

        if (mat.HasProperty("_Smoothness"))
            mat.SetFloat("_Smoothness", 0.3f);

        EditorUtility.SetDirty(mat);

        return mat;
    }
}
