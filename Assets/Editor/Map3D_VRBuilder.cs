using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Map3D_VRBuilder
{
    private const string SourceScene = "Assets/Scenes/BasicScene.unity";
    private const string TargetScene = "Assets/Scenes/Map3D_VR.unity";

    [MenuItem("Build/Map3D VR Scene")]
    public static void Build()
    {
        EditorSceneManager.OpenScene(SourceScene, OpenSceneMode.Single);

        var xr = GameObject.Find("XR Origin (XR Rig)");
        if (xr != null)
        {
            xr.transform.position = new Vector3(24f, 0f, -26f);
            xr.transform.rotation = Quaternion.identity;
        }
        else
        {
            Debug.LogError("Map3D_VRBuilder: XR Origin (XR Rig) not found in BasicScene.");
        }

        var root = new GameObject("Map3D VR Blockout");

        CreateMarker(root.transform, "A - Nibiru Arena", -16f, -19f, new Color(0.85f, 0.2f, 0.2f), "Biggest open-air club");
        CreateMarker(root.transform, "B - Nibiru Central Stage", 26f, 8f, new Color(1f, 0.55f, 0.1f), "Central stage");
        CreateMarker(root.transform, "C - Beraria Nibiru", 3f, -22f, new Color(0.95f, 0.8f, 0.15f), "Beer garden by URSUS");
        CreateMarker(root.transform, "D - The Fool", 15.5f, -11.8f, new Color(0.55f, 0.25f, 0.8f), "Stand-up comedy");
        CreateMarker(root.transform, "E - Hype Play", 18.2f, -15.1f, new Color(0.15f, 0.5f, 0.95f), "3500 sqm playground");
        CreateMarker(root.transform, "G - Museum of Planets", -19.1f, 6f, new Color(0.2f, 0.8f, 0.4f), "Planets trail");

        CreateMarker(root.transform, "Spawn - Entrance", 24f, -26f, new Color(0.75f, 0.75f, 0.75f), "Player start");

        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), TargetScene);
        AssetDatabase.Refresh();
        Debug.Log("Map3D_VRBuilder: saved " + TargetScene);
    }

    private static void CreateMarker(Transform parent, string name, float x, float z, Color color, string note)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(x, 0.15f, z);
        go.transform.localScale = new Vector3(1f, 0.15f, 1f);

        var ren = go.GetComponent<Renderer>();
        var mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
        mat.color = color;
        ren.material = mat;

        var marker = go.AddComponent<MapMarker>();
        marker.Init(name, x, z, note);

        CreateLabel(parent, name, new Vector3(x, 0.95f, z), color);
    }

    private static void CreateLabel(Transform parent, string text, Vector3 position, Color color)
    {
        var go = new GameObject("Label - " + text);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

        var tm = go.AddComponent<TextMesh>();
        tm.text = text;
        tm.font = GetFont();
        tm.characterSize = 0.08f;
        tm.fontSize = 48;
        tm.anchor = TextAnchor.LowerCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = color;
    }

    private static Font GetFont()
    {
        var f = Font.CreateDynamicFontFromOSFont(new[] { "Arial", "Liberation Sans", "DejaVu Sans" }, 72);
        if (f != null) return f;
        try
        {
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }
        catch
        {
            return null;
        }
    }

    public static void Verify()
    {
        var scene = EditorSceneManager.OpenScene(TargetScene, OpenSceneMode.Single);
        var markers = UnityEngine.Object.FindObjectsOfType<MapMarker>();
        Debug.Log($"VERIFY scene={scene.path} markers={markers.Length}");
        foreach (var m in markers)
            Debug.Log($"MARKER {m.zoneName} pos={m.transform.position} map={m.mapX},{m.mapZ} note={m.note}");

        var xr = GameObject.Find("XR Origin (XR Rig)");
        Debug.Log(xr != null
            ? $"XR pos={xr.transform.position} rot={xr.transform.eulerAngles}"
            : "XR NOT FOUND");

        Debug.Log($"LABELS {UnityEngine.Object.FindObjectsOfType<TextMesh>().Length}");
    }
}