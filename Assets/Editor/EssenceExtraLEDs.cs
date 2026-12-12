
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Video;

public static class EssenceExtraLEDs
{
    [MenuItem("Beach Please/Configure Extra Essence LEDs")]
    public static void Configure()
    {
        if (EditorApplication.isPlaying)
            return;

        GameObject stage = GameObject.Find("BP_EssenceStage");

        if (stage == null)
        {
            Debug.LogError("Essence Stage not found.");
            return;
        }

        string folder =
            "Assets/EssenceEnvironment/ExtraLEDs";

        if (!AssetDatabase.IsValidFolder(folder))
            AssetDatabase.CreateFolder(
                "Assets/EssenceEnvironment", "ExtraLEDs");

        int count = 0;

        foreach (Transform obj in
            stage.GetComponentsInChildren<Transform>(true))
        {
            if (obj.name == "CentralScreen")
            {
                SetupLED(obj.gameObject,
                    "CentralVideo", 1280, 720, folder);

                count++;
            }

            else if (obj.name == "CircularVideoFace")
            {
                SetupLED(obj.gameObject,
                    "CircleVideo", 512, 512, folder);

                count++;
            }

            else if (obj.name == "ArchLED")
            {
                MeshFilter mf = obj.GetComponent<MeshFilter>();

                if (mf == null || mf.sharedMesh == null)
                    continue;

                // Only the large central arch.
                // Do not modify the small side arches.

                if (Mathf.Abs(
                    mf.sharedMesh.bounds.center.x) < 10f)
                {
                    SetupLED(obj.gameObject,
                        "UpperArchVideo", 1280, 256, folder);

                    count++;
                }
            }
        }

        AssetDatabase.SaveAssets();

        EditorSceneManager.MarkSceneDirty(stage.scene);

        Debug.Log("Extra Essence LED screens configured: " + count);
    }

    static void SetupLED(
        GameObject screen,
        string name,
        int width,
        int height,
        string folder)
    {
        Renderer renderer = screen.GetComponent<Renderer>();

        if (renderer == null)
            return;

        Shader shader = Shader.Find(
            "Universal Render Pipeline/Unlit");

        if (shader == null)
        {
            Debug.LogError("URP Unlit shader not found.");
            return;
        }

        string rtPath =
            folder + "/" + name + ".renderTexture";

        RenderTexture rt =
            AssetDatabase.LoadAssetAtPath<RenderTexture>(rtPath);

        if (rt == null)
        {
            rt = new RenderTexture(
                width, height, 0,
                RenderTextureFormat.ARGB32);

            rt.useMipMap = false;

            AssetDatabase.CreateAsset(rt, rtPath);
        }

        string matPath =
            folder + "/" + name + ".mat";

        Material mat =
            AssetDatabase.LoadAssetAtPath<Material>(matPath);

        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, matPath);
        }

        mat.SetColor("_BaseColor", Color.white);
        mat.SetTexture("_BaseMap", rt);

        if (mat.HasProperty("_Cull"))
            mat.SetFloat("_Cull", 0);

        Undo.RecordObject(renderer, "Configure LED");

        renderer.sharedMaterial = mat;

        VideoPlayer player =
            screen.GetComponent<VideoPlayer>();

        if (player == null)
            player = Undo.AddComponent<VideoPlayer>(screen);

        Undo.RecordObject(player, "Configure Video Player");

        player.source = VideoSource.VideoClip;

        player.renderMode = VideoRenderMode.RenderTexture;
        player.targetTexture = rt;

        player.playOnAwake = true;
        player.isLooping = true;
        player.waitForFirstFrame = true;

        player.aspectRatio = VideoAspectRatio.Stretch;

        player.audioOutputMode = VideoAudioOutputMode.None;

        EditorUtility.SetDirty(mat);
        EditorUtility.SetDirty(player);

        Debug.Log("LED ready: " + screen.name);
    }
}
