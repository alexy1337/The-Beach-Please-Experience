// Creates a Unity 6 prefab and a preview scene from the Blender supermarket FBX.
// Menu: Beach Please/Supermarket/Build prefab & scene
#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class SupermarketPrefabBuilder
{
    const string FbxPath = "Assets/Models/Supermarket/Supermarket.fbx";
    const string PrefabPath = "Assets/Prefabs/Environment/Supermarket.prefab";
    const string ScenePath = "Assets/Scenes/Supermarket.unity";

    [MenuItem("Beach Please/Supermarket/Build prefab & scene")]
    public static void Build()
    {
        EnsureFolders();

        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
        if (fbx == null)
        {
            AssetDatabase.ImportAsset(FbxPath, ImportAssetOptions.ForceUpdate);
            fbx = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
        }
        if (fbx == null)
        {
            Debug.LogError("SupermarketPrefabBuilder: FBX not found at " + FbxPath);
            return;
        }

        // Prefab from the full showcase.
        PrefabUtility.SaveAsPrefabAsset(fbx, PrefabPath);

        // Mark every renderer static so Unity's static batching can combine them.
        var contents = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            foreach (var r in contents.GetComponentsInChildren<Renderer>(true))
            {
                var flags = GameObjectUtility.GetStaticEditorFlags(r.gameObject);
                GameObjectUtility.SetStaticEditorFlags(
                    r.gameObject,
                    flags | StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI);

                string n = r.gameObject.name;
                if (n.Contains("Wall") || n.Contains("Gondola") || n.Contains("Endcap") ||
                    n.Contains("Checkout") || n.Contains("Fridge") || n.Contains("Freezer") ||
                    n.Contains("Pallet") || n.Contains("Crate") || n.Contains("Island") ||
                    n.Contains("Roof") || n.Contains("Gable"))
                {
                    if (r.gameObject.GetComponent<Collider>() == null)
                        r.gameObject.AddComponent<BoxCollider>();
                }
            }
            PrefabUtility.SaveAsPrefabAsset(contents, PrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(contents);
        }

        // Preview scene.
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var root = new GameObject("Supermarket");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        instance.name = "Supermarket_Blockout";
        instance.transform.SetParent(root.transform, false);

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.fieldOfView = 35f;
        var camPos = new Vector3(0f, 3.0f, -13.2f);
        camGo.transform.SetPositionAndRotation(camPos, Quaternion.LookRotation(new Vector3(0f, 4.0f, 1.4f) - camPos, Vector3.up));
        camGo.transform.SetParent(root.transform, false);

        // Secondary overview camera, not the active/MainCamera.
        var overviewGo = new GameObject("Overview Camera");
        var overview = overviewGo.AddComponent<Camera>();
        overview.clearFlags = CameraClearFlags.Skybox;
        overview.fieldOfView = 45f;
        var overviewPos = new Vector3(0f, 20f, -55f);
        overviewGo.transform.SetPositionAndRotation(overviewPos, Quaternion.LookRotation(Vector3.zero - overviewPos, Vector3.up));
        overviewGo.transform.SetParent(root.transform, false);

        // Front-left three-quarter view for the entrance/canopy/neutral sign.
        var frontGo = new GameObject("Front Camera");
        var front = frontGo.AddComponent<Camera>();
        front.clearFlags = CameraClearFlags.Skybox;
        front.fieldOfView = 50f;
        var frontPos = new Vector3(0f, 3.5f, -65f);
        frontGo.transform.SetPositionAndRotation(frontPos, Quaternion.LookRotation(new Vector3(0f, 2.0f, -14f) - frontPos, Vector3.up));
        frontGo.transform.SetParent(root.transform, false);

        // Lower side/central view for the floor and aisle depth.
        var sideGo = new GameObject("Side Camera");
        var side = sideGo.AddComponent<Camera>();
        side.clearFlags = CameraClearFlags.Skybox;
        side.fieldOfView = 55f;
        var sidePos = new Vector3(-6f, 2.2f, -11f);
        sideGo.transform.SetPositionAndRotation(sidePos, Quaternion.LookRotation(new Vector3(0f, 1.5f, 4f) - sidePos, Vector3.up));
        sideGo.transform.SetParent(root.transform, false);

        var lightGo = new GameObject("Directional Light");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 2.0f;
        light.shadows = LightShadows.None;
        lightGo.transform.SetPositionAndRotation(new Vector3(10f, 20f, 10f), Quaternion.Euler(50f, -30f, 0f));
        lightGo.transform.SetParent(root.transform, false);

        var interiorLightGo = new GameObject("Interior Light");
        var interiorLight = interiorLightGo.AddComponent<Light>();
        interiorLight.type = LightType.Point;
        interiorLight.intensity = 25f;
        interiorLight.range = 35f;
        interiorLight.shadows = LightShadows.None;
        interiorLightGo.transform.SetPositionAndRotation(new Vector3(0f, 3.0f, -6f), Quaternion.identity);
        interiorLightGo.transform.SetParent(root.transform, false);

        var foregroundLightGo = new GameObject("Foreground Light");
        var foregroundLight = foregroundLightGo.AddComponent<Light>();
        foregroundLight.type = LightType.Point;
        foregroundLight.intensity = 20f;
        foregroundLight.range = 15f;
        foregroundLight.shadows = LightShadows.None;
        foregroundLightGo.transform.SetPositionAndRotation(new Vector3(0f, 2.5f, -12.5f), Quaternion.identity);
        foregroundLightGo.transform.SetParent(root.transform, false);

        var aisleLightLeftGo = new GameObject("Aisle Light Left");
        var aisleLightLeft = aisleLightLeftGo.AddComponent<Light>();
        aisleLightLeft.type = LightType.Point;
        aisleLightLeft.intensity = 18f;
        aisleLightLeft.range = 22f;
        aisleLightLeft.shadows = LightShadows.None;
        aisleLightLeftGo.transform.SetPositionAndRotation(new Vector3(-12f, 3f, -2f), Quaternion.identity);
        aisleLightLeftGo.transform.SetParent(root.transform, false);

        var aisleLightRightGo = new GameObject("Aisle Light Right");
        var aisleLightRight = aisleLightRightGo.AddComponent<Light>();
        aisleLightRight.type = LightType.Point;
        aisleLightRight.intensity = 18f;
        aisleLightRight.range = 22f;
        aisleLightRight.shadows = LightShadows.None;
        aisleLightRightGo.transform.SetPositionAndRotation(new Vector3(12f, 3f, -2f), Quaternion.identity);
        aisleLightRightGo.transform.SetParent(root.transform, false);

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.55f, 0.6f, 0.7f);
        RenderSettings.ambientEquatorColor = new Color(0.35f, 0.37f, 0.42f);
        RenderSettings.ambientGroundColor = new Color(0.16f, 0.15f, 0.13f);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        Selection.activeGameObject = root;

        var renderers = root.GetComponentsInChildren<Renderer>(true);
        int materials = 0;
        foreach (var r in renderers)
            if (r.sharedMaterials != null)
                foreach (var m in r.sharedMaterials)
                    if (m != null) materials++;

        Bounds? bounds = null;
        foreach (var r in renderers)
        {
            if (bounds == null) bounds = r.bounds;
            else bounds = Union(bounds.Value, r.bounds);
        }

        Debug.Log($"Supermarket: prefab={PrefabPath}, scene={ScenePath}, renderers={renderers.Length}, materials={materials}, bounds={bounds}");
        Debug.Log("Supermarket: open Assets/Scenes/Supermarket.unity. The full model is a low-poly blockout; static batching is enabled on all renderers.");
    }

    [MenuItem("Beach Please/Supermarket/Inspect")]
    public static void Inspect()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab == null)
        {
            Debug.LogError("SupermarketPrefabBuilder: prefab not found at " + PrefabPath);
            return;
        }

        var contents = PrefabUtility.LoadPrefabContents(AssetDatabase.GetAssetPath(prefab));
        try
        {
            var renderers = contents.GetComponentsInChildren<Renderer>(true);
            int bad = 0;
            int finite = 0;
            Bounds? union = null;
            foreach (var r in renderers)
            {
                var b = r.bounds;
                bool ok = float.IsFinite(b.center.x) && float.IsFinite(b.center.y) && float.IsFinite(b.center.z)
                          && float.IsFinite(b.extents.x) && float.IsFinite(b.extents.y) && float.IsFinite(b.extents.z);
                if (!ok)
                {
                    bad++;
                    if (bad <= 30)
                        Debug.Log($"BAD_BOUNDS {r.name} pos={r.transform.position} bounds={b}");
                }
                else
                {
                    finite++;
                    union = union == null ? b : Union(union.Value, b);
                }
            }
            Debug.Log($"SupermarketInspect: renderers={renderers.Length}, finite={finite}, bad={bad}, union={union}");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(contents);
        }
    }

    [MenuItem("Beach Please/Supermarket/Verify")]
    public static void Verify()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var root = GameObject.Find("Supermarket");
        var instance = root != null ? root.transform.Find("Supermarket_Blockout") : null;
        var renderers = instance != null ? instance.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
        var cam = GameObject.Find("Main Camera");
        var light = GameObject.Find("Directional Light");
        var interiorLight = GameObject.Find("Interior Light");
        var foregroundLight = GameObject.Find("Foreground Light");
        var frontCamera = GameObject.Find("Front Camera");
        var sideCamera = GameObject.Find("Side Camera");
        var aisleLightLeft = GameObject.Find("Aisle Light Left");
        var aisleLightRight = GameObject.Find("Aisle Light Right");
        Debug.Log($"SupermarketVerify: scene={scene.path}, root={root != null}, instance={instance != null}, renderers={renderers.Length}, camera={cam != null}, light={light != null}, interiorLight={interiorLight != null}, foregroundLight={foregroundLight != null}, frontCamera={frontCamera != null}, sideCamera={sideCamera != null}, aisleLights={aisleLightLeft != null && aisleLightRight != null}");
    }

    public static void Capture()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var camGo = GameObject.Find("Main Camera");
        if (camGo == null)
        {
            Debug.LogError("SupermarketCapture: Main Camera not found in " + ScenePath);
            return;
        }

        const int w = 1600;
        const int h = 900;
        var cam = camGo.GetComponent<Camera>();
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        cam.Render();

        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        File.WriteAllBytes("/tmp/supermarket_unity.png", tex.EncodeToPNG());
        cam.targetTexture = null;

        var overviewGo = GameObject.Find("Overview Camera");
        if (overviewGo != null)
        {
            var overview = overviewGo.GetComponent<Camera>();
            var rt2 = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            overview.targetTexture = rt2;
            overview.Render();

            RenderTexture.active = rt2;
            var tex2 = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex2.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex2.Apply();
            File.WriteAllBytes("/tmp/supermarket_unity_exterior.png", tex2.EncodeToPNG());
            overview.targetTexture = null;

            Object.Destroy(rt2);
            Object.Destroy(tex2);
        }

        var frontGo = GameObject.Find("Front Camera");
        if (frontGo != null)
        {
            var front = frontGo.GetComponent<Camera>();
            var rt3 = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            front.targetTexture = rt3;
            front.Render();

            RenderTexture.active = rt3;
            var tex3 = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex3.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex3.Apply();
            File.WriteAllBytes("/tmp/supermarket_unity_front.png", tex3.EncodeToPNG());
            front.targetTexture = null;

            Object.Destroy(rt3);
            Object.Destroy(tex3);
        }

        var sideGo = GameObject.Find("Side Camera");
        if (sideGo != null)
        {
            var side = sideGo.GetComponent<Camera>();
            var rt4 = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            side.targetTexture = rt4;
            side.Render();

            RenderTexture.active = rt4;
            var tex4 = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex4.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex4.Apply();
            File.WriteAllBytes("/tmp/supermarket_unity_side.png", tex4.EncodeToPNG());
            side.targetTexture = null;

            Object.Destroy(rt4);
            Object.Destroy(tex4);
        }

        Object.Destroy(rt);
        Object.Destroy(tex);
        Debug.Log("SupermarketCapture: wrote /tmp/supermarket_unity.png, /tmp/supermarket_unity_exterior.png, /tmp/supermarket_unity_front.png and /tmp/supermarket_unity_side.png");
    }

    static Bounds? Union(Bounds a, Bounds b)
    {
        var min = Vector3.Min(a.min, b.min);
        var max = Vector3.Max(a.max, b.max);
        return new Bounds((min + max) * 0.5f, max - min);
    }

    static void EnsureFolders()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs")) AssetDatabase.CreateFolder("Assets", "Prefabs");
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs/Environment")) AssetDatabase.CreateFolder("Assets/Prefabs", "Environment");
        if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
    }
}
#endif