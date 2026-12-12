
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Video;
using UnityEngine.Rendering;

public static class EssenceStageUpgrade
{
    const string Folder =
        "Assets/EssenceEnvironment/LEDUpgrade";

    [MenuItem("Beach Please/Update Essence LEDs")]
    public static void Apply()
    {
        if (EditorApplication.isPlaying) return;

        var scene = EditorSceneManager.GetActiveScene();

        if (scene.name != "EssenceStage")
        {
            Debug.LogError("Open EssenceStage first.");
            return;
        }

        GameObject stage = null;

        foreach (var obj in scene.GetRootGameObjects())
            if (obj.name == "BP_EssenceStage")
                stage = obj;

        if (stage == null)
        {
            Debug.LogError("BP_EssenceStage not found.");
            return;
        }

        var shader = Shader.Find(
            "Universal Render Pipeline/Unlit");

        if (shader == null)
        {
            Debug.LogError("URP Unlit shader not found.");
            return;
        }

        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder(
                "Assets/EssenceEnvironment", "LEDUpgrade");

        var black = GetMaterial("DecorativeBlack", shader);

        black.SetTexture("_BaseMap", null);
        black.SetColor("_BaseColor",
            new Color(.035f, .035f, .035f));

        EditorUtility.SetDirty(black);

        int count = 0;
        int index = 0;

        foreach (var r in
            stage.GetComponentsInChildren<Renderer>(true))
        {
            var go = r.gameObject;
            string n = go.name;

            // Remove video from small lateral arches.
            // Keep their original geometry.
            if (n == "ArchLED")
            {
                var mf = go.GetComponent<MeshFilter>();

                if (mf == null || mf.sharedMesh == null)
                    continue;

                if (Mathf.Abs(
                    mf.sharedMesh.bounds.center.x) > 10f)
                {
                    RemoveVideo(go, r, black);
                    continue;
                }
            }

            // Preserve decorative front banner.
            if (n == "FrontHeader" ||
                n == "DiagonalPanel")
            {
                var vp = go.GetComponent<VideoPlayer>();

                if (vp != null)
                    RemoveVideo(go, r, black);

                continue;
            }

            // Add circular video screen.
            if (n == "EmblemCenter")
            {
                var existing =
                    go.transform.Find("CircularVideoFace");

                var face = existing != null
                    ? existing.gameObject
                    : CreateCircle(go.transform);

                var old = go.GetComponent<VideoPlayer>();

                var clip = old != null ? old.clip : null;

                RemoveVideo(go, r, black);

                Configure(face, "CircularLED",
                    512, 512, shader);

                if (clip != null)
                    face.GetComponent<VideoPlayer>().clip =
                        clip;

                count++;
                continue;
            }

            // Configure all remaining LED screens.
            if (n != "CentralScreen" &&
                n != "LEDDisplay" &&
                n != "ArchLED")
                continue;

            float w = n == "ArchLED"
                ? r.GetComponent<MeshFilter>()
                    .sharedMesh.bounds.size.x
                : go.transform.localScale.x;

            float h = n == "ArchLED"
                ? r.GetComponent<MeshFilter>()
                    .sharedMesh.bounds.size.y
                : go.transform.localScale.y;

            int tw = Mathf.Clamp(
                Mathf.RoundToInt(
                    1024 * w / Mathf.Max(w, h)),
                64, 1024);

            int th = Mathf.Clamp(
                Mathf.RoundToInt(
                    1024 * h / Mathf.Max(w, h)),
                64, 1024);

            Configure(go, n + "_" + (++index),
                tw, th, shader);

            count++;
        }

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);

        Debug.Log("Essence updated: " + count +
            " video screens. Geometry unchanged.");
    }

    static Material GetMaterial(
        string name, Shader shader)
    {
        string path = Folder + "/" + name + ".mat";

        var mat =
            AssetDatabase.LoadAssetAtPath<Material>(path);

        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }

        return mat;
    }

    static void RemoveVideo(
        GameObject go, Renderer r, Material black)
    {
        var vp = go.GetComponent<VideoPlayer>();

        if (vp != null)
            Undo.DestroyObjectImmediate(vp);

        Undo.RecordObject(r, "Remove LED");

        r.sharedMaterial = black;

        PrefabUtility
            .RecordPrefabInstancePropertyModifications(r);
    }

    static void Configure(
        GameObject go, string name,
        int w, int h, Shader shader)
    {
        string path =
            Folder + "/" + name + ".renderTexture";

        var rt =
            AssetDatabase.LoadAssetAtPath<RenderTexture>(
                path);

        if (rt == null)
        {
            rt = new RenderTexture(
                w, h, 0, RenderTextureFormat.ARGB32);

            rt.useMipMap = false;
            rt.wrapMode = TextureWrapMode.Clamp;

            AssetDatabase.CreateAsset(rt, path);
        }

        var mat = GetMaterial(name, shader);

        mat.SetColor("_BaseColor", Color.white);
        mat.SetTexture("_BaseMap", rt);

        if (mat.HasProperty("_Cull"))
            mat.SetFloat("_Cull", 0);

        EditorUtility.SetDirty(mat);

        var r = go.GetComponent<Renderer>();

        Undo.RecordObject(r, "Configure LED");

        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;

        var player = go.GetComponent<VideoPlayer>();

        if (player == null)
            player = Undo.AddComponent<VideoPlayer>(go);

        Undo.RecordObject(player, "Configure video");

        player.renderMode = VideoRenderMode.RenderTexture;
        player.targetTexture = rt;
        player.playOnAwake = true;
        player.isLooping = true;
        player.waitForFirstFrame = true;
        player.aspectRatio = VideoAspectRatio.Stretch;
        player.audioOutputMode = VideoAudioOutputMode.None;

        PrefabUtility
            .RecordPrefabInstancePropertyModifications(r);

        PrefabUtility
            .RecordPrefabInstancePropertyModifications(player);

        EditorUtility.SetDirty(player);

        var prev = RenderTexture.active;

        rt.Create();
        RenderTexture.active = rt;

        GL.Clear(false, true, Color.black);

        RenderTexture.active = prev;
    }

    static GameObject CreateCircle(Transform parent)
    {
        string path = Folder + "/CircleVideoMesh.asset";

        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);

        if (mesh == null)
        {
            const int n = 64;

            var v = new Vector3[n + 1];
            var uv = new Vector2[n + 1];
            var t = new int[n * 3];

            uv[0] = new Vector2(.5f, .5f);

            for (int i = 0; i < n; i++)
            {
                float a = i * 2 * Mathf.PI / n;

                float x = .5f * Mathf.Cos(a);
                float y = .5f * Mathf.Sin(a);

                v[i + 1] = new Vector3(x, y, 0);

                uv[i + 1] =
                    new Vector2(x + .5f, y + .5f);

                t[i * 3] = 0;
                t[i * 3 + 1] = (i + 1) % n + 1;
                t[i * 3 + 2] = i + 1;
            }

            mesh = new Mesh();
            mesh.vertices = v;
            mesh.uv = uv;
            mesh.triangles = t;

            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            AssetDatabase.CreateAsset(mesh, path);
        }

        var go = new GameObject("CircularVideoFace");

        Undo.RegisterCreatedObjectUndo(
            go, "Add circular LED");

        go.transform.SetParent(parent, false);

        go.transform.localPosition =
            new Vector3(0, -1.03f, 0);

        go.transform.localRotation =
            Quaternion.Euler(-90, 0, 0);

        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>();

        return go;
    }
}
