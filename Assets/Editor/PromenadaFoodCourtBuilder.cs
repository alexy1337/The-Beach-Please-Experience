// Beach Please/Harta Nib - VR Experience
// Promenade Food Court Builder with multiple stand types
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class PromenadaFoodCourtBuilder
{
    private const string FbxPath = "Assets/Models/Promenada/FoodStand_Base.fbx";
    private const string EntranceFbxPath = "Assets/Models/Promenada/FoodStand_Entrance.fbx";
    private const string DrinkFbxPath = "Assets/Models/Promenada/FoodStand_Drink.fbx";
    private const string PrefabPath = "Assets/Prefabs/Environment/FoodStand_Base.prefab";
    private const string EntrancePrefabPath = "Assets/Prefabs/Environment/FoodStand_Entrance.prefab";
    private const string DrinkPrefabPath = "Assets/Prefabs/Environment/FoodStand_Drink.prefab";
    private const string TargetScene = "Assets/Scenes/Map3D_VR.unity";
    private const string RootName = "Promenada_FoodCourt";

    private struct VendorSpec
    {
        public string Id;
        public string DisplayName;
        public Color BrandColor;
        public string StandType;

        public VendorSpec(string id, string displayName, Color brandColor, string standType = "uniform")
        {
            Id = id;
            DisplayName = displayName;
            BrandColor = brandColor;
            StandType = standType;
        }
    }

    private static readonly VendorSpec[] Vendors =
    {
        new VendorSpec("entrance_left", "LEFT ENTRANCE", new Color(0.95f, 0.72f, 0.10f), "entrance"),
        new VendorSpec("nibiru_beer", "NIBIRU Beer", new Color(0.95f, 0.72f, 0.10f)),
        new VendorSpec("woodfire_pizza", "Woodfire Pizza", new Color(0.90f, 0.38f, 0.12f)),
        new VendorSpec("shaorma", "Shaorma & Grill", new Color(0.75f, 0.18f, 0.45f)),
        new VendorSpec("coffee_gelato", "Coffee & Gelato", new Color(0.20f, 0.65f, 0.78f), "drink"),
        new VendorSpec("tacos", "Street Tacos", new Color(0.22f, 0.72f, 0.35f)),
    };

    [MenuItem("Beach Please/Promenada/Build Food Court", priority = 10)]
    public static void Build()
    {
        var basePrefab = BuildBasePrefab();
        var entrancePrefab = BuildEntrancePrefab();
        var drinkPrefab = BuildDrinkPrefab();

        if (basePrefab == null)
        {
            Debug.LogError("PromenadaFoodCourtBuilder: Base prefab build failed");
            return;
        }

        if (!File.Exists(TargetScene))
        {
            Debug.LogError($"PromenadaFoodCourtBuilder: Target scene not found at {TargetScene}");
            return;
        }

        var scene = EditorSceneManager.OpenScene(TargetScene, OpenSceneMode.Single);
        var existing = GameObject.Find(RootName);
        if (existing != null)
            Object.DestroyImmediate(existing);

        var root = new GameObject(RootName);

        float spacing = 7.5f;
        float startX = -((Vendors.Length - 1) * spacing) * 0.5f;

        for (int i = 0; i < Vendors.Length; i++)
        {
            var v = Vendors[i];
            
            GameObject prefab = v.StandType switch
            {
                "entrance" => AssetDatabase.LoadAssetAtPath<GameObject>(EntrancePrefabPath) ?? basePrefab,
                "drink" => AssetDatabase.LoadAssetAtPath<GameObject>(DrinkPrefabPath) ?? basePrefab,
                _ => basePrefab
            };

            var stand = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            stand.name = $"FoodStand_{v.Id}";
            stand.transform.localPosition = new Vector3(startX + i * spacing, 0f, 12f);
            stand.transform.localRotation = Quaternion.identity;

            var logoMat = GetOrCreateVendorLogoMaterial(v);
            ApplyLogoMaterial(stand, logoMat);
        }

        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log($"PromenadaFoodCourtBuilder: Built {Vendors.Length} stands in {TargetScene}");
    }

    [MenuItem("Beach Please/Promenada/Verify Food Court", priority = 11)]
    public static void Verify()
    {
        var scene = EditorSceneManager.OpenScene(TargetScene, OpenSceneMode.Single);
        var root = GameObject.Find(RootName);
        
        if (root == null)
        {
            Debug.LogError($"PromenadaFoodCourtBuilder.Verify: Missing {RootName} in {TargetScene}");
            return;
        }

        int standCount = root.transform.childCount;
        int colliderCount = root.GetComponentsInChildren<BoxCollider>().Length;
        int fasciaCount = 0;
        
        foreach (Transform child in root.transform)
        {
            var fascia = child.Find("FasciaSign");
            if (fascia != null && fascia.GetComponent<Renderer>()?.sharedMaterial != null)
                fasciaCount++;
        }

        Debug.Log($"PromenadaFoodCourtBuilder.Verify: stands={standCount}, colliders={colliderCount}, fasciaSigns={fasciaCount}");
    }

    private static GameObject BuildBasePrefab()
    {
        Directory.CreateDirectory("Assets/Prefabs/Environment");
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
        
        if (fbx == null)
        {
            AssetDatabase.ImportAsset(FbxPath, ImportAssetOptions.ForceUpdate);
            fbx = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
        }

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
        instance.name = "FoodStand_Base";

        foreach (var r in instance.GetComponentsInChildren<Renderer>())
            r.gameObject.isStatic = true;

        var col = instance.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 1.5f, 0f);
        col.size = new Vector3(6.0f, 3.0f, 2.5f);

        var prefab = PrefabUtility.SaveAsPrefabAsset(instance, PrefabPath);
        Object.DestroyImmediate(instance);
        Debug.Log($"PromenadaFoodCourtBuilder: Saved base prefab to {PrefabPath}");
        return prefab;
    }

    private static GameObject BuildEntrancePrefab()
    {
        var fbxPath = EntranceFbxPath;
        
        if (!File.Exists(fbxPath))
        {
            Debug.LogWarning($"PromenadaFoodCourtBuilder: Entrance FBX not found at {fbxPath}, using base prefab");
            return BuildBasePrefab();
        }

        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
        instance.name = "FoodStand_Entrance";

        foreach (var r in instance.GetComponentsInChildren<Renderer>())
            r.gameObject.isStatic = true;

        var col = instance.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 1.5f, 0f);
        col.size = new Vector3(7.2f, 3.0f, 2.5f);

        var prefab = PrefabUtility.SaveAsPrefabAsset(instance, EntrancePrefabPath);
        Object.DestroyImmediate(instance);
        return prefab;
    }

    private static GameObject BuildDrinkPrefab()
    {
        var fbxPath = DrinkFbxPath;
        
        if (!File.Exists(fbxPath))
        {
            Debug.LogWarning($"PromenadaFoodCourtBuilder: Drink FBX not found at {fbxPath}, using base prefab");
            return BuildBasePrefab();
        }

        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
        instance.name = "FoodStand_Drink";

        foreach (var r in instance.GetComponentsInChildren<Renderer>())
            r.gameObject.isStatic = true;

        var col = instance.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 1.5f, 0f);
        col.size = new Vector3(4.0f, 3.0f, 2.5f);

        var prefab = PrefabUtility.SaveAsPrefabAsset(instance, DrinkPrefabPath);
        Object.DestroyImmediate(instance);
        return prefab;
    }

    private static Material GetOrCreateVendorLogoMaterial(VendorSpec vendor)
    {
        const string MaterialDir = "Assets/Materials/Promenada";
        Directory.CreateDirectory(MaterialDir);
        string matPath = $"{MaterialDir}/StandLogo_{vendor.Id}.mat";
        
        var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, matPath);
        }

        string texPath = $"Assets/Textures/Promenada/{vendor.Id}.png";
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        if (tex != null)
        {
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", Color.white);
        }
        else
        {
            mat.SetColor("_BaseColor", vendor.BrandColor);
        }

        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", vendor.BrandColor * 0.25f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void ApplyLogoMaterial(GameObject stand, Material logoMat)
    {
        var fascia = stand.transform.Find("FasciaSign");
        if (fascia == null) return;
        
        var renderer = fascia.GetComponent<Renderer>();
        if (renderer != null)
            renderer.sharedMaterial = logoMat;
    }
}
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class PromenadaFoodCourtBuilder
{
    private const string FbxPath = "Assets/Models/Promenada/FoodStand_Base.fbx";
    private const string PrefabPath = "Assets/Prefabs/Environment/FoodStand_Base.prefab";
    private const string MaterialDir = "Assets/Materials/Promenada";
    private const string TextureDir = "Assets/Textures/Promenada";
    private const string TargetScene = "Assets/Scenes/Map3D_VR.unity";
    private const string RootName = "Promenada_FoodCourt";

    private struct VendorSpec
    {
        public string Id;
        public string DisplayName;
        public Color BrandColor;

        public VendorSpec(string id, string displayName, Color brandColor)
        {
            Id = id;
            DisplayName = displayName;
            BrandColor = brandColor;
        }
    }

    private static readonly VendorSpec[] Vendors =
    {
        new VendorSpec("nibiru_beer", "NIBIRU Beer (Ursus)", new Color(0.95f, 0.72f, 0.10f)),
        new VendorSpec("burgers", "Smash Burgers", new Color(0.85f, 0.22f, 0.18f)),
        new VendorSpec("pizza", "Woodfire Pizza", new Color(0.90f, 0.38f, 0.12f)),
        new VendorSpec("shaorma", "Shaorma & Grill", new Color(0.75f, 0.18f, 0.45f)),
        new VendorSpec("coffee_gelato", "Coffee & Gelato", new Color(0.20f, 0.65f, 0.78f)),
        new VendorSpec("tacos", "Street Tacos", new Color(0.22f, 0.72f, 0.35f)),
    };

    [MenuItem("Beach Please/Promenada/Build Food Court", priority = 10)]
    public static void Build()
    {
        var prefab = BuildBasePrefab();
        if (prefab == null) return;

        if (!File.Exists(TargetScene))
        {
            Debug.LogError($"PromenadaFoodCourtBuilder: Target scene not found at {TargetScene}");
            return;
        }

        var scene = EditorSceneManager.OpenScene(TargetScene, OpenSceneMode.Single);
        var existing = GameObject.Find(RootName);
        if (existing != null)
            Object.DestroyImmediate(existing);

        var root = new GameObject(RootName);
        // Place along the Promenada walkway (z = 12, x from -18.75 to +18.75, 7.5m spacing)
        float spacing = 7.5f;
        float startX = -((Vendors.Length - 1) * spacing) * 0.5f;

        for (int i = 0; i < Vendors.Length; i++)
        {
            var v = Vendors[i];
            var stand = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
            stand.name = $"FoodStand_{v.Id}";
            stand.transform.localPosition = new Vector3(startX + i * spacing, 0f, 12f);
            stand.transform.localRotation = Quaternion.identity;

            var logoMat = GetOrCreateVendorLogoMaterial(v);
            ApplyLogoMaterial(stand, logoMat);
        }

        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log($"PromenadaFoodCourtBuilder: Built {Vendors.Length} stands in {TargetScene}.");
    }

    [MenuItem("Beach Please/Promenada/Verify Food Court", priority = 11)]
    public static void Verify()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab == null)
        {
            Debug.LogError($"PromenadaFoodCourtBuilder.Verify: Missing prefab at {PrefabPath}");
            return;
        }

        var scene = EditorSceneManager.OpenScene(TargetScene, OpenSceneMode.Single);
        var root = GameObject.Find(RootName);
        if (root == null)
        {
            Debug.LogError($"PromenadaFoodCourtBuilder.Verify: Missing {RootName} in {TargetScene}");
            return;
        }

        int standCount = root.transform.childCount;
        int colliderCount = root.GetComponentsInChildren<BoxCollider>().Length;
        int fasciaCount = 0;
        foreach (Transform child in root.transform)
        {
            var fascia = child.Find("FasciaSign");
            if (fascia != null && fascia.GetComponent<Renderer>()?.sharedMaterial != null)
                fasciaCount++;
        }

        Debug.Log($"PromenadaFoodCourtBuilder.Verify: stands={standCount}, colliders={colliderCount}, fasciaSigns={fasciaCount}");
    }

    private static GameObject BuildBasePrefab()
    {
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
        if (fbx == null)
        {
            Debug.LogError($"PromenadaFoodCourtBuilder: FBX not found at {FbxPath}");
            return null;
        }

        Directory.CreateDirectory("Assets/Prefabs/Environment");
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
        instance.name = "FoodStand_Base";

        // Mark static for batching & add a single enclosing BoxCollider for VR locomotion
        foreach (var r in instance.GetComponentsInChildren<Renderer>())
            r.gameObject.isStatic = true;

        var col = instance.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 1.5f, 0f);
        col.size = new Vector3(6.0f, 3.0f, 2.5f);

        var prefab = PrefabUtility.SaveAsPrefabAsset(instance, PrefabPath);
        Object.DestroyImmediate(instance);
        Debug.Log($"PromenadaFoodCourtBuilder: Saved base prefab to {PrefabPath}");
        return prefab;
    }

    private static Material GetOrCreateVendorLogoMaterial(VendorSpec vendor)
    {
        Directory.CreateDirectory(MaterialDir);
        string matPath = $"{MaterialDir}/StandLogo_{vendor.Id}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, matPath);
        }

        string texPath = $"{TextureDir}/{vendor.Id}.png";
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        if (tex != null)
        {
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", Color.white);
        }
        else
        {
            mat.SetColor("_BaseColor", vendor.BrandColor);
        }

        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", vendor.BrandColor * 0.25f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void ApplyLogoMaterial(GameObject stand, Material logoMat)
    {
        var fascia = stand.transform.Find("FasciaSign");
        if (fascia == null) return;
        var renderer = fascia.GetComponent<Renderer>();
        if (renderer != null)
            renderer.sharedMaterial = logoMat;
    }
}
