
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using System.IO;

public static class MainStageGenerator
{
    private static Transform root;

    private static Material metalDark;
    private static Material metalMid;
    private static Material metalLight;
    private static Material panelDark;
    private static Material panelMid;
    private static Material panelLight;
    private static Material screenDark;
    private static Material accentLight;
    private static Material speakerBlack;
    private static Material speakerGrille;
    private static Material logoMaterial;

    private const string BasePath = "Assets/BPEnvironment";

    // ==================================================
    // GENERATE MAIN STAGE
    // ==================================================

    [MenuItem("Beach Please/Generate Main Stage")]
    public static void GenerateStage()
    {
        if (EditorApplication.isPlaying)
            return;

        var scene = UnityEngine.SceneManagement
            .SceneManager.GetActiveScene();

        int existingCount = 0;

        foreach (GameObject obj in scene.GetRootGameObjects())
        {
            if (obj.name.StartsWith("BP_MainStage"))
                existingCount++;
        }

        if (existingCount > 0)
        {
            bool replace = EditorUtility.DisplayDialog(
                "Main Stage",
                "Replace previously generated main stages?",
                "Replace",
                "Cancel");

            if (!replace)
                return;
        }

        CreateMaterials();

        foreach (GameObject obj in scene.GetRootGameObjects())
        {
            if (obj.name.StartsWith("BP_MainStage"))
                Undo.DestroyObjectImmediate(obj);
        }

        GameObject stage = new GameObject("BP_MainStage");

        UnityEngine.SceneManagement.SceneManager
            .MoveGameObjectToScene(stage, scene);

        Undo.RegisterCreatedObjectUndo(
            stage, "Generate Main Stage");

        root = stage.transform;
        root.position = new Vector3(0, 0, 90);

        CreateMainPlatform();
        CreateCentralStage();
        CreateSideFrameStructures();
        CreateRearPanels();
        CreateFrontFacadePanels();
        CreateScreens();
        CreateLogo();
        CreateCatwalk();
        CreateSpeakers();
        CreateTopDetails();
        CreateStageLights();

        Selection.activeGameObject = stage;

        EditorSceneManager.MarkSceneDirty(stage.scene);

        AssetDatabase.SaveAssets();

        if (SceneView.lastActiveSceneView != null)
            SceneView.lastActiveSceneView.FrameSelected();

        Debug.Log("Beach Please Main Stage generated successfully!");
    }

    // ==================================================
    // MATERIALS
    // ==================================================

    private static void CreateMaterials()
    {
        EnsureFolder("Assets", "BPEnvironment");
        EnsureFolder(BasePath, "Materials");
        EnsureFolder(BasePath, "Textures");

        metalDark = MakeMaterial(
            "BP_MetalDark",
            new Color(0.08f, 0.08f, 0.08f));

        metalMid = MakeMaterial(
            "BP_MetalMid",
            new Color(0.18f, 0.18f, 0.18f));

        metalLight = MakeMaterial(
            "BP_MetalLight",
            new Color(0.36f, 0.36f, 0.36f));

        panelDark = MakeMaterial(
            "BP_PanelDark",
            new Color(0.10f, 0.10f, 0.10f));

        panelMid = MakeMaterial(
            "BP_PanelMid",
            new Color(0.23f, 0.23f, 0.23f));

        panelLight = MakeMaterial(
            "BP_PanelLight",
            new Color(0.38f, 0.38f, 0.38f));

        screenDark = MakeMaterial(
            "BP_ScreenDark",
            new Color(0.025f, 0.025f, 0.025f));

        accentLight = MakeMaterial(
            "BP_AccentLight",
            new Color(0.65f, 0.65f, 0.65f),
            0.4f);

        speakerBlack = MakeMaterial(
            "BP_SpeakerBlack",
            new Color(0.025f, 0.025f, 0.025f));

        speakerGrille = MakeMaterial(
            "BP_SpeakerGrille",
            new Color(0.14f, 0.14f, 0.14f));

        logoMaterial = CreateLogoMaterial();

        AssetDatabase.SaveAssets();
    }

    private static void EnsureFolder(
        string parent, string folder)
    {
        if (!AssetDatabase.IsValidFolder(
            parent + "/" + folder))
        {
            AssetDatabase.CreateFolder(parent, folder);
        }
    }

    private static Material MakeMaterial(
        string name,
        Color color,
        float emission = 0f)
    {
        string path =
            BasePath + "/Materials/" + name + ".mat";

        Material mat =
            AssetDatabase.LoadAssetAtPath<Material>(path);

        Shader shader = Shader.Find(
            "Universal Render Pipeline/Lit");

        if (shader == null)
            shader = Shader.Find("Standard");

        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }

        mat.color = color;

        if (mat.HasProperty("_Metallic"))
            mat.SetFloat("_Metallic", 0.15f);

        if (mat.HasProperty("_Smoothness"))
            mat.SetFloat("_Smoothness", 0.25f);

        if (emission > 0)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color * emission);
        }
        else
        {
            mat.DisableKeyword("_EMISSION");

            if (mat.HasProperty("_EmissionColor"))
                mat.SetColor("_EmissionColor", Color.black);
        }

        EditorUtility.SetDirty(mat);

        return mat;
    }

    // ==================================================
    // LOGO: REMOVE PINK BACKGROUND AND CROP IMAGE
    // ==================================================

    private static Material CreateLogoMaterial()
    {
        string textureFolder = BasePath + "/Textures";

        string source = null;

        string[] candidates =
        {
            textureFolder + "/BP_Logo.jpg",
            textureFolder + "/BP_Logo.jpeg",
            textureFolder + "/BP_Logo.png",
            textureFolder + "/BP_Logo.jpg.jpeg"
        };

        foreach (string candidate in candidates)
        {
            if (File.Exists(candidate))
            {
                source = candidate;
                break;
            }
        }

        if (source == null)
        {
            Debug.LogError(
                "Original BP_Logo image not found.");
            return null;
        }

        Texture2D image = new Texture2D(
            2, 2, TextureFormat.RGBA32, false);

        if (!image.LoadImage(File.ReadAllBytes(source)))
        {
            Object.DestroyImmediate(image);
            Debug.LogError("Cannot load logo image.");
            return null;
        }

        Color32[] pixels = image.GetPixels32();

        int width = image.width;
        int height = image.height;

        int minX = width;
        int minY = height;
        int maxX = -1;
        int maxY = -1;

        // Remove magenta/pink pixels.
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int index = y * width + x;

                Color32 p = pixels[index];

                bool isPink =
                    p.r > 135 &&
                    p.b > 110 &&
                    p.r > p.g + 45 &&
                    p.b > p.g + 35;

                if (isPink)
                {
                    pixels[index] =
                        new Color32(0, 0, 0, 0);
                }
                else if (p.a > 0)
                {
                    minX = Mathf.Min(minX, x);
                    minY = Mathf.Min(minY, y);

                    maxX = Mathf.Max(maxX, x);
                    maxY = Mathf.Max(maxY, y);
                }
            }
        }

        // Crop unnecessary transparent margins.
        if (maxX < minX || maxY < minY)
        {
            Object.DestroyImmediate(image);
            Debug.LogError("Logo became empty.");
            return null;
        }

        int padding = 6;

        minX = Mathf.Max(0, minX - padding);
        minY = Mathf.Max(0, minY - padding);

        maxX = Mathf.Min(width - 1, maxX + padding);
        maxY = Mathf.Min(height - 1, maxY + padding);

        int cropWidth = maxX - minX + 1;
        int cropHeight = maxY - minY + 1;

        Color32[] croppedPixels =
            new Color32[cropWidth * cropHeight];

        for (int y = 0; y < cropHeight; y++)
        {
            for (int x = 0; x < cropWidth; x++)
            {
                croppedPixels[y * cropWidth + x] =
                    pixels[(minY + y) * width + minX + x];
            }
        }

        Texture2D cropped = new Texture2D(
            cropWidth,
            cropHeight,
            TextureFormat.RGBA32,
            false);

        cropped.SetPixels32(croppedPixels);
        cropped.Apply();

        string texturePath =
            textureFolder + "/BP_Logo_Transparent.png";

        File.WriteAllBytes(
            texturePath,
            cropped.EncodeToPNG());

        Object.DestroyImmediate(cropped);
        Object.DestroyImmediate(image);

        AssetDatabase.ImportAsset(
            texturePath,
            ImportAssetOptions.ForceSynchronousImport |
            ImportAssetOptions.ForceUpdate);

        TextureImporter importer =
            AssetImporter.GetAtPath(texturePath)
            as TextureImporter;

        if (importer != null)
        {
            importer.textureType =
                TextureImporterType.Default;

            importer.alphaSource =
                TextureImporterAlphaSource.FromInput;

            importer.alphaIsTransparency = true;

            importer.mipmapEnabled = true;

            importer.wrapMode = TextureWrapMode.Clamp;

            importer.textureCompression =
                TextureImporterCompression.Uncompressed;

            importer.npotScale =
                TextureImporterNPOTScale.None;

            importer.SaveAndReimport();
        }

        Texture2D logoTexture =
            AssetDatabase.LoadAssetAtPath<Texture2D>(
                texturePath);

        if (logoTexture == null)
        {
            Debug.LogError("Cannot import transparent logo.");
            return null;
        }

        // Use a new material name so that old settings
        // from the previous opaque material cannot interfere.

        string materialPath =
            BasePath +
            "/Materials/BP_LogoTransparentMaterial.mat";

        Material mat =
            AssetDatabase.LoadAssetAtPath<Material>(
                materialPath);

        Shader shader = Shader.Find(
            "Universal Render Pipeline/Unlit");

        if (shader == null)
        {
            Debug.LogError("URP Unlit shader not found.");
            return null;
        }

        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, materialPath);
        }
        else
        {
            mat.shader = shader;
        }

        mat.SetTexture("_BaseMap", logoTexture);
        mat.SetColor("_BaseColor", Color.white);

        // Configure transparency.
        mat.SetFloat("_Surface", 1f);
        mat.SetFloat("_Blend", 0f);
        mat.SetFloat("_AlphaClip", 0f);

        mat.SetOverrideTag(
            "RenderType", "Transparent");

        mat.SetInt(
            "_SrcBlend", (int)BlendMode.SrcAlpha);

        mat.SetInt(
            "_DstBlend", (int)BlendMode.OneMinusSrcAlpha);

        if (mat.HasProperty("_SrcBlendAlpha"))
            mat.SetInt(
                "_SrcBlendAlpha", (int)BlendMode.One);

        if (mat.HasProperty("_DstBlendAlpha"))
            mat.SetInt(
                "_DstBlendAlpha",
                (int)BlendMode.OneMinusSrcAlpha);

        mat.SetInt("_ZWrite", 0);

        mat.SetInt("_Cull", 0);

        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");

        mat.DisableKeyword("_ALPHATEST_ON");
        mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        mat.DisableKeyword("_ALPHAMODULATE_ON");

        mat.renderQueue = (int)RenderQueue.Transparent;

        EditorUtility.SetDirty(mat);

        AssetDatabase.SaveAssets();

        Debug.Log(
            "Logo successfully generated without pink background.");

        return mat;
    }

    // ==================================================
    // BASIC GEOMETRY
    // ==================================================

    private static Transform Group(string name)
    {
        GameObject go = new GameObject(name);

        go.transform.SetParent(root, false);

        return go.transform;
    }

    private static GameObject Cube(
        string name,
        Vector3 position,
        Vector3 scale,
        Material material,
        Transform parent,
        bool collision = false)
    {
        GameObject go =
            GameObject.CreatePrimitive(PrimitiveType.Cube);

        go.name = name;
        go.transform.SetParent(parent, false);

        go.transform.localPosition = position;
        go.transform.localScale = scale;

        go.GetComponent<Renderer>().sharedMaterial =
            material;

        if (!collision)
        {
            Object.DestroyImmediate(
                go.GetComponent<Collider>());
        }

        go.isStatic = true;

        return go;
    }

    private static void Beam(
        string name,
        Vector3 start,
        Vector3 end,
        float thickness,
        float depth,
        Material material,
        Transform parent)
    {
        Vector3 direction = end - start;

        GameObject go = Cube(
            name,
            (start + end) / 2f,
            new Vector3(
                thickness,
                direction.magnitude,
                depth),
            material,
            parent);

        go.transform.localRotation =
            Quaternion.FromToRotation(
                Vector3.up,
                direction.normalized);
    }

    // ==================================================
    // MAIN PLATFORM
    // ==================================================

    private static void CreateMainPlatform()
    {
        Transform g = Group("01_MainPlatform");

        Cube(
            "Foundation",
            new Vector3(0, 2, 5),
            new Vector3(150, 4, 30),
            panelDark, g, true);

        Cube(
            "FrontFace",
            new Vector3(0, 2, -10.2f),
            new Vector3(150, 4, 0.35f),
            metalDark, g);

        Cube(
            "StageDeck",
            new Vector3(0, 4.5f, 6),
            new Vector3(148, 1, 26),
            panelMid, g, true);

        for (int i = -7; i <= 7; i++)
        {
            Cube(
                "FoundationSupport_" + i,
                new Vector3(i * 10, 2, -10.5f),
                new Vector3(0.5f, 4, 0.5f),
                metalMid, g);
        }
    }

    // ==================================================
    // CENTRAL PERFORMANCE STAGE
    // ==================================================

    private static void CreateCentralStage()
    {
        Transform g = Group("02_CentralStage");

        Cube(
            "BackMass",
            new Vector3(0, 16, 13),
            new Vector3(28, 26, 2),
            metalDark, g);

        Cube(
            "CentralBackPanel",
            new Vector3(0, 16, 11.7f),
            new Vector3(24, 21, 0.8f),
            panelMid, g);

        Cube(
            "CentralScreen",
            new Vector3(0, 16, 11.1f),
            new Vector3(22, 18, 0.2f),
            screenDark, g);

        Cube(
            "LeftMainColumn",
            new Vector3(-14, 17, -2),
            new Vector3(2.5f, 25, 5),
            metalDark, g);

        Cube(
            "RightMainColumn",
            new Vector3(14, 17, -2),
            new Vector3(2.5f, 25, 5),
            metalDark, g);

        Cube(
            "RoofMain",
            new Vector3(0, 29.5f, 3),
            new Vector3(32, 2.4f, 24),
            metalDark, g);

        Cube(
            "UpperInnerFrame",
            new Vector3(0, 25.5f, -7.5f),
            new Vector3(26, 1.2f, 1.2f),
            metalLight, g);

        Cube(
            "LowerInnerFrame",
            new Vector3(0, 5.8f, -7.5f),
            new Vector3(26, 1.2f, 1.2f),
            metalLight, g);

        for (int side = -1; side <= 1; side += 2)
        {
            Cube(
                "InnerColumn_" + side,
                new Vector3(side * 12.8f, 15.6f, -7.5f),
                new Vector3(1.2f, 18, 1.2f),
                metalLight, g);

            Cube(
                "SideWall_" + side,
                new Vector3(side * 14, 16, 3),
                new Vector3(1.5f, 22, 19),
                panelDark, g);
        }

        for (int i = -2; i <= 2; i++)
        {
            Cube(
                "RoofSupport_" + i,
                new Vector3(i * 5, 27.5f, 3),
                new Vector3(0.45f, 0.6f, 21),
                metalLight, g);
        }
    }

    // ==================================================
    // SIDE STRUCTURES
    // ==================================================

    private static void CreateSideFrameStructures()
    {
        Transform left = Group("03_LeftStructures");
        Transform right = Group("04_RightStructures");

        float[] xs = { 20, 31, 43, 55, 67 };
        float[] heights = { 26, 32, 38, 33, 26 };
        float[] widths = { 12, 14, 16, 14, 12 };
        float[] zs = { -5, -3, -1, -3, -5 };

        for (int i = 0; i < xs.Length; i++)
        {
            CreateFrame(
                -xs[i],
                heights[i],
                widths[i],
                zs[i],
                left);

            CreateFrame(
                xs[i],
                heights[i],
                widths[i],
                zs[i],
                right);
        }
    }

    private static void CreateFrame(
        float centerX,
        float topY,
        float width,
        float z,
        Transform parent)
    {
        float baseY = 5f;
        float corner = 3f;

        Vector3[] points =
        {
            new Vector3(
                centerX - width / 2, baseY, z),

            new Vector3(
                centerX - width / 2, topY - corner, z),

            new Vector3(
                centerX - width / 2 + corner, topY, z),

            new Vector3(
                centerX + width / 2 - corner, topY, z),

            new Vector3(
                centerX + width / 2, topY - corner, z),

            new Vector3(
                centerX + width / 2, baseY, z),

            new Vector3(
                centerX + width / 2 - corner,
                baseY - 1.2f, z),

            new Vector3(
                centerX - width / 2 + corner,
                baseY - 1.2f, z),

            new Vector3(
                centerX - width / 2, baseY, z)
        };

        for (int i = 0; i < points.Length - 1; i++)
        {
            Beam(
                "StructuralBeam",
                points[i],
                points[i + 1],
                2.2f, 3.2f,
                metalMid, parent);

            Vector3 offset = new Vector3(0, 0, -1.72f);

            Beam(
                "FrontDecorativeStrip",
                points[i] + offset,
                points[i + 1] + offset,
                0.65f, 0.18f,
                metalLight, parent);
        }

        Cube(
            "TopCap",
            new Vector3(centerX, topY + 0.5f, z),
            new Vector3(width * 0.55f, 1.2f, 3.4f),
            metalLight, parent);

        Cube(
            "BottomCap",
            new Vector3(centerX, baseY - 1.8f, z),
            new Vector3(width * 0.55f, 1, 3.4f),
            metalLight, parent);

        for (int side = -1; side <= 1; side += 2)
        {
            Cube(
                "RearConnection",
                new Vector3(
                    centerX + side * width / 2,
                    topY - 3,
                    z + 4),
                new Vector3(1, 1, 8),
                metalDark, parent);
        }
    }

    // ==================================================
    // REAR PANELS
    // ==================================================

    private static void CreateRearPanels()
    {
        Transform g = Group("05_RearPanels");

        float[] xs = { 20, 31, 43, 55, 67 };
        float[] heights = { 22, 28, 34, 29, 22 };
        float[] widths = { 12, 13, 16, 14, 12 };

        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < xs.Length; i++)
            {
                float x = side * xs[i];
                float h = heights[i];
                float w = widths[i];

                Cube(
                    "RearPanel_" + side + "_" + i,
                    new Vector3(x, 5 + h / 2, 7),
                    new Vector3(w, h, 0.9f),
                    panelMid, g);

                Cube(
                    "RearPanelUpperAccent",
                    new Vector3(
                        x, 5 + h * 0.85f, 6.4f),
                    new Vector3(w * 0.8f, 2.2f, 0.3f),
                    panelLight, g);

                Cube(
                    "RearPanelLowerAccent",
                    new Vector3(x, 7, 6.4f),
                    new Vector3(w * 0.85f, 3, 0.3f),
                    panelDark, g);

                for (int j = 1; j <= 3; j++)
                {
                    Cube(
                        "PanelVerticalDivision",
                        new Vector3(
                            x - w / 2 + j * w / 4,
                            5 + h / 2,
                            6.4f),
                        new Vector3(0.12f, h, 0.12f),
                        metalLight, g);
                }
            }

            Cube(
                "WingBackWall_" + side,
                new Vector3(side * 45, 15, 11),
                new Vector3(60, 20, 1),
                panelDark, g);
        }
    }

    // ==================================================
    // FRONT FACADE
    // ==================================================

    private static void CreateFrontFacadePanels()
    {
        Transform g = Group("06_FrontFacade");

        float[] xs =
        {
            -67, -55, -43, -31, -19,
             19, 31, 43, 55, 67
        };

        for (int i = 0; i < xs.Length; i++)
        {
            Cube(
                "FacadePanel_" + i,
                new Vector3(xs[i], 3, -10),
                new Vector3(11, 5, 1.2f),
                i % 2 == 0 ? panelMid : panelDark,
                g);

            Cube(
                "FacadeTrim_" + i,
                new Vector3(xs[i], 5.2f, -10.7f),
                new Vector3(10, 0.5f, 0.3f),
                metalLight, g);
        }
    }

    // ==================================================
    // LED SCREENS
    // ==================================================

    private static void CreateScreens()
    {
        Transform g = Group("07_Screens");

        CreateScreen(-27, 16, 9.5f, 18, -8, g);
        CreateScreen(27, 16, 9.5f, 18, -8, g);

        CreateScreen(-43, 18, 8.5f, 17, -6.5f, g);
        CreateScreen(43, 18, 8.5f, 17, -6.5f, g);

        CreateScreen(-65, 13, 7.5f, 13, -8, g);
        CreateScreen(65, 13, 7.5f, 13, -8, g);
    }

    private static void CreateScreen(
        float x,
        float y,
        float width,
        float height,
        float z,
        Transform parent)
    {
        Cube(
            "ScreenHousing",
            new Vector3(x, y, z),
            new Vector3(
                width + 0.8f,
                height + 0.8f,
                1),
            metalDark, parent);

        Cube(
            "LEDDisplay",
            new Vector3(x, y, z - 0.65f),
            new Vector3(width, height, 0.2f),
            screenDark, parent);

        for (int side = -1; side <= 1; side += 2)
        {
            Cube(
                "ScreenSideFrame",
                new Vector3(
                    x + side * (width / 2 + 0.2f),
                    y,
                    z - 0.4f),
                new Vector3(0.35f, height + 0.8f, 0.8f),
                metalMid, parent);
        }
    }

    // ==================================================
    // CENTRAL TRIANGLE AND TRANSPARENT LOGO
    // ==================================================

    private static void CreateLogo()
    {
        Transform g = Group("08_Logo");

        Vector3 a = new Vector3(-8, 31.5f, -10);
        Vector3 b = new Vector3(8, 31.5f, -10);
        Vector3 c = new Vector3(0, 21.5f, -10);

        Beam(
            "TriangleTop",
            a, b,
            1.3f, 1.2f,
            metalLight, g);

        Beam(
            "TriangleLeft",
            a, c,
            1.3f, 1.2f,
            metalLight, g);

        Beam(
            "TriangleRight",
            b, c,
            1.3f, 1.2f,
            metalLight, g);

        // Black triangular backing.
        Mesh mesh = new Mesh();

        mesh.name = "BP_TriangleMesh";

        mesh.vertices = new Vector3[]
        {
            new Vector3(-8, 31.5f, -10),
            new Vector3(8, 31.5f, -10),
            new Vector3(0, 21.5f, -10)
        };

        mesh.triangles = new int[] { 0, 1, 2 };

        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        string meshPath =
            BasePath + "/BP_TriangleMesh.asset";

        Mesh savedMesh =
            AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);

        if (savedMesh == null)
        {
            AssetDatabase.CreateAsset(mesh, meshPath);
            savedMesh = mesh;
        }
        else
        {
            EditorUtility.CopySerialized(mesh, savedMesh);
            Object.DestroyImmediate(mesh);
            EditorUtility.SetDirty(savedMesh);
        }

        GameObject backing =
            new GameObject("TriangleBacking");

        backing.transform.SetParent(g, false);

        backing.AddComponent<MeshFilter>().sharedMesh =
            savedMesh;

        backing.AddComponent<MeshRenderer>().sharedMaterial =
            panelDark;

        // Place the original logo inside the triangle.
        if (logoMaterial != null)
        {
            GameObject logo =
                GameObject.CreatePrimitive(
                    PrimitiveType.Quad);

            logo.name = "BeachPleaseLogo";

            logo.transform.SetParent(g, false);

            // Logo position.
            logo.transform.localPosition =
                new Vector3(0, 27.9f, -10.85f);

            // Preserve the original image aspect ratio.
            Texture tex =
                logoMaterial.GetTexture("_BaseMap");

            float aspect = 1f;

            if (tex != null && tex.height > 0)
            {
                aspect = (float)tex.width / tex.height;
            }

            float maxWidth = 7.2f;
            float maxHeight = 5.8f;

            float logoWidth = maxWidth;
            float logoHeight = logoWidth / aspect;

            if (logoHeight > maxHeight)
            {
                logoHeight = maxHeight;
                logoWidth = logoHeight * aspect;
            }

            logo.transform.localScale =
                new Vector3(
                    logoWidth,
                    logoHeight,
                    1);

            logo.transform.localRotation =
                Quaternion.identity;

            Renderer renderer =
                logo.GetComponent<Renderer>();

            renderer.sharedMaterial =
                logoMaterial;

            renderer.shadowCastingMode =
                ShadowCastingMode.Off;

            renderer.receiveShadows = false;

            Object.DestroyImmediate(
                logo.GetComponent<Collider>());
        }
        else
        {
            GameObject textObject =
                new GameObject("FestivalTitle");

            textObject.transform.SetParent(g, false);

            textObject.transform.localPosition =
                new Vector3(0, 28, -10.85f);

            TextMesh text =
                textObject.AddComponent<TextMesh>();

            text.text = "BEACH,\nPLEASE!";
            text.fontSize = 100;
            text.characterSize = 0.065f;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.fontStyle = FontStyle.Bold;
            text.color = Color.white;
        }
    }

    // ==================================================
    // CATWALK AND FRONT PLATFORM
    // ==================================================

    private static void CreateCatwalk()
    {
        Transform g = Group("09_Catwalk");

        Cube(
            "MainCatwalk",
            new Vector3(0, 1.3f, -22),
            new Vector3(10, 2.6f, 20),
            panelMid, g, true);

        Cube(
            "FrontPlatform",
            new Vector3(0, 1.3f, -36),
            new Vector3(26, 2.6f, 10),
            panelMid, g, true);

        Cube(
            "DJBooth",
            new Vector3(0, 3.5f, -36),
            new Vector3(7, 1.8f, 2.5f),
            metalDark, g, true);

        for (int i = 0; i < 8; i++)
        {
            float height = Mathf.Lerp(
                5f, 2.6f, (i + 1) / 8f);

            Cube(
                "Stair_" + i,
                new Vector3(
                    0,
                    height / 2,
                    -10.4f - i * 0.7f),
                new Vector3(10, height, 0.7f),
                panelMid, g, true);
        }

        for (int side = -1; side <= 1; side += 2)
        {
            Cube(
                "CatwalkSideTrim",
                new Vector3(side * 5.1f, 1.6f, -22),
                new Vector3(0.2f, 0.5f, 20),
                metalLight, g);
        }

        Cube(
            "FrontPlatformTrim",
            new Vector3(0, 1.6f, -41.1f),
            new Vector3(25, 0.5f, 0.2f),
            metalLight, g);
    }

    // ==================================================
    // SPEAKERS
    // ==================================================

    private static void CreateSpeakers()
    {
        Transform g = Group("10_Speakers");

        for (int side = -1; side <= 1; side += 2)
        {
            CreateLineArray(
                "MainLineArray_" + side,
                new Vector3(side * 16.5f, 24, -12),
                10,
                2.2f,
                g);

            CreateLineArray(
                "SecondaryLineArray_" + side,
                new Vector3(side * 51, 24, -9),
                8,
                1.8f,
                g);

            for (int i = 0; i < 7; i++)
            {
                CreateSpeaker(
                    "Subwoofer_" + side + "_" + i,
                    new Vector3(
                        side * (8 + i * 2.5f),
                        1.15f,
                        -13),
                    new Vector3(2.3f, 2.1f, 2),
                    g);
            }

            CreateSpeakerTower(side, g);

            for (int i = 0; i < 3; i++)
            {
                GameObject monitor = CreateSpeaker(
                    "StageMonitor_" + side + "_" + i,
                    new Vector3(
                        side * (2 + i * 3),
                        5.5f,
                        -5),
                    new Vector3(1.3f, 0.7f, 1),
                    g);

                monitor.transform.localRotation =
                    Quaternion.Euler(25, 180, 0);
            }
        }
    }

    private static GameObject CreateSpeaker(
        string name,
        Vector3 position,
        Vector3 size,
        Transform parent)
    {
        GameObject speaker = new GameObject(name);

        speaker.transform.SetParent(parent, false);

        speaker.transform.localPosition = position;

        Cube(
            "Cabinet",
            Vector3.zero,
            size,
            speakerBlack,
            speaker.transform);

        Cube(
            "FrontGrille",
            new Vector3(
                0, 0, -size.z / 2 - 0.025f),
            new Vector3(
                size.x * 0.91f,
                size.y * 0.87f,
                0.06f),
            speakerGrille,
            speaker.transform);

        for (int i = 0; i < 5; i++)
        {
            float y =
                -size.y * 0.33f +
                i * size.y * 0.165f;

            Cube(
                "GrilleBar_" + i,
                new Vector3(
                    0, y, -size.z / 2 - 0.065f),
                new Vector3(
                    size.x * 0.85f,
                    0.035f,
                    0.025f),
                speakerBlack,
                speaker.transform);
        }

        for (int side = -1; side <= 1; side += 2)
        {
            Cube(
                "SideHandle",
                new Vector3(
                    side * (size.x / 2 + 0.03f),
                    0,
                    0),
                new Vector3(
                    0.07f,
                    size.y * 0.25f,
                    size.z * 0.45f),
                speakerGrille,
                speaker.transform);
        }

        return speaker;
    }

    // ==================================================
    // LINE ARRAYS
    // ==================================================

    private static void CreateLineArray(
        string name,
        Vector3 topPosition,
        int count,
        float width,
        Transform parent)
    {
        GameObject array = new GameObject(name);

        array.transform.SetParent(parent, false);

        array.transform.localPosition = topPosition;

        Cube(
            "SuspensionFrame",
            new Vector3(0, 0.7f, 0),
            new Vector3(width + 0.35f, 0.25f, 1.7f),
            metalMid,
            array.transform);

        for (int i = 0; i < count; i++)
        {
            float offset = i * 1.08f;

            float curve =
                -Mathf.Pow(i, 2) * 0.008f;

            GameObject speaker = CreateSpeaker(
                "Speaker_" + i,
                new Vector3(0, -offset, curve),
                new Vector3(width, 1f, 1.5f),
                array.transform);

            speaker.transform.localRotation =
                Quaternion.Euler(i * -1.8f, 0, 0);
        }

        for (int side = -1; side <= 1; side += 2)
        {
            Beam(
                "SuspensionCable",
                new Vector3(
                    side * width * 0.4f, 0.7f, 0),
                new Vector3(
                    side * width * 0.4f, 3, 0),
                0.07f, 0.07f,
                metalDark,
                array.transform);
        }
    }

    // ==================================================
    // EXTERNAL SPEAKER TOWERS
    // ==================================================

    private static void CreateSpeakerTower(
        int side,
        Transform parent)
    {
        GameObject tower =
            new GameObject("SpeakerTower_" + side);

        tower.transform.SetParent(parent, false);

        tower.transform.localPosition =
            new Vector3(side * 83, 0, -6);

        Transform g = tower.transform;

        float height = 28;
        float halfWidth = 1.1f;

        Cube(
            "TowerBase",
            new Vector3(0, 0.3f, 0),
            new Vector3(4, 0.6f, 4),
            metalDark, g, true);

        for (int x = -1; x <= 1; x += 2)
        {
            for (int z = -1; z <= 1; z += 2)
            {
                Beam(
                    "VerticalTruss",
                    new Vector3(
                        x * halfWidth, 0, z * halfWidth),
                    new Vector3(
                        x * halfWidth,
                        height,
                        z * halfWidth),
                    0.18f, 0.18f,
                    metalLight, g);
            }
        }

        for (int i = 0; i < 9; i++)
        {
            float y = i * 3f;
            float nextY = y + 3f;

            for (int s = -1; s <= 1; s += 2)
            {
                Beam(
                    "HorizontalBrace",
                    new Vector3(
                        -halfWidth, y, s * halfWidth),
                    new Vector3(
                        halfWidth, y, s * halfWidth),
                    0.13f, 0.13f,
                    metalLight, g);

                Beam(
                    "SideHorizontalBrace",
                    new Vector3(
                        s * halfWidth, y, -halfWidth),
                    new Vector3(
                        s * halfWidth, y, halfWidth),
                    0.13f, 0.13f,
                    metalLight, g);

                Beam(
                    "DiagonalBrace",
                    new Vector3(
                        -halfWidth, y, s * halfWidth),
                    new Vector3(
                        halfWidth, nextY, s * halfWidth),
                    0.12f, 0.12f,
                    metalLight, g);

                Beam(
                    "SideDiagonalBrace",
                    new Vector3(
                        s * halfWidth, y, -halfWidth),
                    new Vector3(
                        s * halfWidth, nextY, halfWidth),
                    0.12f, 0.12f,
                    metalLight, g);
            }
        }

        Beam(
            "SuspensionArm",
            new Vector3(0, 27.5f, 0),
            new Vector3(-side * 6, 27.5f, 0),
            0.8f, 0.8f,
            metalMid, g);

        Beam(
            "ArmSupport",
            new Vector3(0, 23, 0),
            new Vector3(-side * 5, 27.5f, 0),
            0.25f, 0.25f,
            metalLight, g);

        CreateLineArray(
            "OuterLineArray",
            new Vector3(-side * 5, 24, 0),
            10,
            2f,
            g);
    }

    // ==================================================
    // DECORATIVE TRIANGLES
    // ==================================================

    private static void CreateTopDetails()
    {
        Transform g = Group("11_TopDetails");

        float[] xs =
        {
            -67, -55, -43, -31, -20,
             20, 31, 43, 55, 67
        };

        float[] ys =
        {
            26, 33, 38, 32, 26,
            26, 32, 38, 33, 26
        };

        float[] zs =
        {
            -5, -3, -1, -3, -5,
            -5, -3, -1, -3, -5
        };

        for (int i = 0; i < xs.Length; i++)
        {
            float z = zs[i] - 2f;

            Beam(
                "TopTriangleLeft_" + i,
                new Vector3(xs[i] - 2, ys[i] + 1, z),
                new Vector3(xs[i], ys[i] - 1.6f, z),
                0.65f, 0.8f,
                metalLight, g);

            Beam(
                "TopTriangleRight_" + i,
                new Vector3(xs[i] + 2, ys[i] + 1, z),
                new Vector3(xs[i], ys[i] - 1.6f, z),
                0.65f, 0.8f,
                metalLight, g);

            Beam(
                "TopTriangleHorizontal_" + i,
                new Vector3(xs[i] - 2, ys[i] + 1, z),
                new Vector3(xs[i] + 2, ys[i] + 1, z),
                0.65f, 0.8f,
                metalLight, g);
        }
    }

    // ==================================================
    // STAGE LIGHTS
    // ==================================================

    private static void CreateStageLights()
    {
        Transform g = Group("12_Lights");

        for (int i = 0; i < 16; i++)
        {
            float x = -67.5f + i * 9f;

            Cube(
                "SpotHousing_" + i,
                new Vector3(x, 6.4f, -11),
                new Vector3(0.9f, 0.9f, 1.1f),
                metalDark, g);

            Cube(
                "SpotLens_" + i,
                new Vector3(x, 6.4f, -11.65f),
                new Vector3(0.6f, 0.6f, 0.12f),
                accentLight, g);
        }

        for (int i = 0; i < 8; i++)
        {
            float x = -10.5f + i * 3;

            Cube(
                "OverheadSpotlight_" + i,
                new Vector3(x, 26.4f, -5),
                new Vector3(0.8f, 1, 0.8f),
                speakerBlack, g);

            Cube(
                "OverheadLens_" + i,
                new Vector3(x, 25.85f, -5),
                new Vector3(0.6f, 0.1f, 0.6f),
                accentLight, g);
        }

        for (int i = 0; i < 6; i++)
        {
            float x = -50 + i * 20;

            GameObject lightObject =
                new GameObject("StageLight_" + i);

            lightObject.transform.SetParent(g, false);

            lightObject.transform.localPosition =
                new Vector3(x, 18, -12);

            lightObject.transform.localRotation =
                Quaternion.Euler(25, 180, 0);

            Light light = lightObject.AddComponent<Light>();

            light.type = LightType.Spot;
            light.color = Color.white;
            light.intensity = 6;
            light.range = 52;
            light.spotAngle = 60;
            light.shadows = LightShadows.None;

            // Atmosphere team will activate them later.
            light.enabled = false;
        }
    }
}
