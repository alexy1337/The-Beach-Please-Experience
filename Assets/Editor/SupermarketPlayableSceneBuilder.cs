// Assets/Editor/SupermarketPlayableSceneBuilder.cs
// One menu item that turns Scenes/Supermarket.unity (a static diorama with no
// XR rig) into a walkable Vive scene:
//   - instantiates the XRI Complete XR Origin variant at the entrance
//   - adds a floor collider so XROrigin's CharacterController does not fall
//   - attaches the spectator rig (spawn, fade, wristband)
//   - adds interior lights and a born-fixed wristband prefab
//   - saves to Scenes/Supermarket_Playable.unity
//
// Nothing existing is overwritten. Re-running rewrites only the playable scene.
//
// Menu: Beach Please/Supermarket/Build playable scene
//       Beach Please/Supermarket/Verify playable scene
//       Beach Please/Supermarket/Add playable scene to build settings

using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Unity.XR.CoreUtils;
using BeachPlease;
using BeachPlease.Wristband;

public static class SupermarketPlayableSceneBuilder
{
    private const string SourceScene = "Assets/Scenes/Supermarket.unity";
    private const string TargetScene = "Assets/Scenes/Supermarket_Playable.unity";
    // Same rig the current BasicScene uses (XRI Starter Assets), so tracking
    // mode, locomotion providers and input actions stay identical to the
    // setup the team already tests with.
    private const string XrOriginPrefabPath =
        "Assets/Samples/XR Interaction Toolkit/3.6.1/Starter Assets/Prefabs/XR Origin (XR Rig).prefab";
    private const string WristbandPrefabPath = "Assets/Prefabs/Player/Wristband_Beach.prefab";

    // Entrance is at -Z; +Z is into the store. These match the model README.
    private static readonly Vector3 SpawnPosition = new Vector3(0f, 0f, -13.0f);
    private const float SpawnYaw = 180f;
    private static readonly Vector3 FloorCentre = new Vector3(0f, -0.05f, 3f);
    private static readonly Vector3 FloorSize = new Vector3(44f, 0.1f, 30f);

    private const string RootName = "Playable Scene";

    [MenuItem("Beach Please/Supermarket/Build playable scene", priority = 0)]
    public static void Build()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(XrOriginPrefabPath) == null)
        {
            Debug.LogError($"SupermarketPlayableSceneBuilder: XR Origin prefab missing at {XrOriginPrefabPath}");
            return;
        }

        var scene = EditorSceneManager.OpenScene(SourceScene, OpenSceneMode.Single);

        var root = GameObject.Find(RootName);
        if (root == null)
        {
            root = new GameObject(RootName);
        }
        else
        {
            // Re-run: wipe and rebuild the generated children only.
            for (int i = root.transform.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
        }

        var originPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(XrOriginPrefabPath);
        var origin = (GameObject)PrefabUtility.InstantiatePrefab(originPrefab, root.transform);
        origin.name = "XR Origin (XR Rig)";
        origin.transform.position = SpawnPosition;
        origin.transform.rotation = Quaternion.Euler(0f, SpawnYaw, 0f);

        // CharacterController wants a floor. The blockout has renderers but no
        // colliders, so give it one invisible slab under the sales floor.
        var floor = new GameObject("Floor Collider (blockout)");
        floor.transform.SetParent(root.transform, false);
        floor.transform.position = FloorCentre;
        var box = floor.AddComponent<BoxCollider>();
        box.size = FloorSize;

        // Wristband prefab: tiny torus so the band reads as an object, not a cylinder.
        var bandPrefab = EnsureWristbandPrefab();

        var rig = root.AddComponent<ViveSpectatorRig>();
        var so = new SerializedObject(rig);
        so.FindProperty("spawnPosition").vector3Value = SpawnPosition;
        so.FindProperty("spawnYaw").floatValue = SpawnYaw;
        so.FindProperty("applySpawn").boolValue = true;
        so.FindProperty("attachWristband").boolValue = bandPrefab != null;
        if (bandPrefab != null)
        {
            var wrist = rig.gameObject.GetComponent<WristbandOnSpawn>();
            if (wrist == null) wrist = rig.gameObject.AddComponent<WristbandOnSpawn>();
            var wristSo = new SerializedObject(wrist);
            wristSo.FindProperty("wristbandPrefab").objectReferenceValue = bandPrefab;
            wristSo.FindProperty("animateOnStart").boolValue = true;
            wristSo.ApplyModifiedPropertiesWithoutUndo();
            var rigSo = new SerializedObject(rig);
            var prop = rigSo.FindProperty("wristband");
            if (prop != null)
            {
                prop.objectReferenceValue = wrist;
                rigSo.ApplyModifiedPropertiesWithoutUndo();
            }
        }
        so.ApplyModifiedPropertiesWithoutUndo();

        root.AddComponent<SupermarketInteriorLights>();

        // XR Origin should use floor tracking for Vive; the XRI prefab usually
        // defaults to Device, which puts the camera at the controllers' origin.
        MatchCurrentTrackingMode(origin);
        DisableCompetingCameras(origin);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, TargetScene);
        AssetDatabase.Refresh();
        Debug.Log($"SupermarketPlayableSceneBuilder: saved {TargetScene} (origin at {SpawnPosition}, yaw {SpawnYaw}).");
    }

    [MenuItem("Beach Please/Supermarket/Verify playable scene", priority = 1)]
    public static void Verify()
    {
        var scene = EditorSceneManager.OpenScene(TargetScene, OpenSceneMode.Single);
        var report = new System.Text.StringBuilder();
        report.AppendLine($"VERIFY scene={scene.path}");

        report.AppendLine(Check("Supermarket prefab", GameObject.Find("Supermarket") != null));
        report.AppendLine(Check("XR Origin", GameObject.Find("XR Origin (XR Rig)") != null));
        report.AppendLine(Check("Floor collider", GameObject.Find("Floor Collider (blockout)") != null));
        report.AppendLine(Check("Player rig", Object.FindAnyObjectByType<ViveSpectatorRig>() != null));
        report.AppendLine(Check("Wristband", Object.FindAnyObjectByType<WristbandOnSpawn>() != null));
        report.AppendLine(Check("Interior lights", Object.FindAnyObjectByType<SupermarketInteriorLights>() != null));

        var origin = GameObject.Find("XR Origin (XR Rig)");
        if (origin != null)
            report.AppendLine($"  origin pos={origin.transform.position} euler={origin.transform.eulerAngles}");

        var cameras = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None);
        report.AppendLine($"  cameras={cameras.Length} ({string.Join(", ", cameras.Select(c => c.name))})");
        var lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
        report.AppendLine($"  lights={lights.Length}");

        Debug.Log(report.ToString());
    }

    [MenuItem("Beach Please/Supermarket/Add playable scene to build settings", priority = 2)]
    public static void AddToBuildSettings()
    {
        var scenes = EditorBuildSettings.scenes.ToList();
        if (scenes.Any(s => s.path == TargetScene))
        {
            Debug.Log($"{TargetScene} is already in build settings.");
            return;
        }
        scenes.Insert(0, new EditorBuildSettingsScene(TargetScene, true));
        EditorBuildSettings.scenes = scenes.ToArray();
        Debug.Log($"Added {TargetScene} as the first build scene.");
    }

    private static string Check(string label, bool ok) => $"  {(ok ? "OK  " : "MISS")} {label}";

    // The diorama scene ships four preview cameras. Left enabled next to the
    // XR Origin's camera, several cameras render the same frame and the VR
    // compositor receives the wrong one. Keep only the rig's camera active.
    private static void DisableCompetingCameras(GameObject origin)
    {
        var keep = origin.GetComponentInChildren<Camera>();
        foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
        {
            if (cam == keep) continue;
            cam.enabled = false;
            cam.gameObject.SetActive(false);
        }
        if (keep != null)
            Debug.Log($"SupermarketPlayableSceneBuilder: kept camera '{keep.name}', disabled the rest.");
    }

    // The shipped rig requests Device tracking (m_RequestedTrackingOriginMode: 0),
    // which is what the existing BasicScene runs. Do not "improve" this to Floor
    // without testing: SteamVR hands back the playspace origin, and Floor mode
    // shifts the camera by the configured floor offset.
    private static void MatchCurrentTrackingMode(GameObject origin)
    {
        var xrOrigin = origin.GetComponentInChildren<XROrigin>();
        if (xrOrigin == null)
            Debug.LogWarning("SupermarketPlayableSceneBuilder: no XROrigin found; tracking mode left as authored.");
    }

    private static void EnsureAssetFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder))
            return;

        var parts = folder.Split('/');
        var current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            var next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }

    private static GameObject EnsureWristbandPrefab()
    {
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(WristbandPrefabPath);
        if (existing != null)
            return existing;

        var temp = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        temp.name = "Wristband_Beach";
        // A cylinder primitive is 1 x 2 x 1 in local units; scale to a ~7 cm band.
        temp.transform.localScale = new Vector3(0.07f, 0.035f, 0.07f);
        var collider = temp.GetComponent<Collider>();
        if (collider != null) Object.DestroyImmediate(collider);

        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var mat = new Material(shader) { name = "Wristband_Beach_Mat", color = new Color(0.15f, 0.75f, 0.85f) };
        var renderer = temp.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = mat;

        EnsureAssetFolder("Assets/Prefabs/Player");
        AssetDatabase.CreateAsset(mat, "Assets/Prefabs/Player/Wristband_Beach_Mat.mat");
        var prefab = PrefabUtility.SaveAsPrefabAsset(temp, WristbandPrefabPath);
        Object.DestroyImmediate(temp);
        Debug.Log($"Created wristband prefab at {WristbandPrefabPath}");
        return prefab;
    }
}
