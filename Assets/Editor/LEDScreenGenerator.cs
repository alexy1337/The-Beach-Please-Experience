
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Video;

public static class LEDScreenGenerator
{
    private const string BasePath =
        "Assets/BPEnvironment";

    [MenuItem("Beach Please/Enable LED Video Screens")]
    public static void EnableScreens()
    {
        GameObject stage = GameObject.Find("BP_MainStage");

        if (stage == null)
        {
            Debug.LogError("Main Stage not found!");
            return;
        }

        EnsureFolder(BasePath, "Videos");
        EnsureFolder(BasePath, "LEDDisplays");

        Transform[] objects =
            stage.GetComponentsInChildren<Transform>(true);

        int screenNumber = 0;

        foreach (Transform obj in objects)
        {
            if (obj.name == "LEDDisplay" ||
                obj.name == "CentralScreen")
            {
                screenNumber++;

                ConfigureScreen(
                    obj.gameObject,
                    screenNumber);
            }
        }

        AssetDatabase.SaveAssets();

        EditorSceneManager.MarkSceneDirty(stage.scene);

        Debug.Log(
            screenNumber +
            " LED video screens configured successfully!");
    }

    private static void ConfigureScreen(
        GameObject screen,
        int number)
    {
        string screenName = "BP_LED_" + number;

        // Create a persistent Render Texture.
        string texturePath =
            BasePath + "/LEDDisplays/" +
            screenName + ".renderTexture";

        RenderTexture rt =
            AssetDatabase.LoadAssetAtPath<RenderTexture>(
                texturePath);

        if (rt == null)
        {
            rt = new RenderTexture(
                1024, 1024, 0,
                RenderTextureFormat.ARGB32);

            rt.name = screenName;
            rt.useMipMap = false;
            rt.antiAliasing = 1;

            AssetDatabase.CreateAsset(rt, texturePath);
        }

        // Create an independent material for each screen.
        string materialPath =
            BasePath + "/LEDDisplays/" +
            screenName + ".mat";

        Material mat =
            AssetDatabase.LoadAssetAtPath<Material>(
                materialPath);

        if (mat == null)
        {
            Shader shader = Shader.Find(
                "Universal Render Pipeline/Unlit");

            mat = new Material(shader);

            AssetDatabase.CreateAsset(
                mat, materialPath);
        }

        mat.SetColor("_BaseColor", Color.white);
        mat.SetTexture("_BaseMap", rt);

        Renderer renderer =
            screen.GetComponent<Renderer>();

        Undo.RecordObject(renderer, "Configure LED Material");

        renderer.sharedMaterial = mat;

        renderer.shadowCastingMode =
            UnityEngine.Rendering.ShadowCastingMode.Off;

        renderer.receiveShadows = false;

        // Add Video Player.
        VideoPlayer player =
            screen.GetComponent<VideoPlayer>();

        if (player == null)
        {
            player = Undo.AddComponent<VideoPlayer>(screen);
        }

        Undo.RecordObject(player, "Configure Video Player");

        player.source = VideoSource.VideoClip;

        player.renderMode =
            VideoRenderMode.RenderTexture;

        player.targetTexture = rt;

        player.playOnAwake = true;
        player.isLooping = true;
        player.waitForFirstFrame = true;

        player.aspectRatio =
            VideoAspectRatio.Stretch;

        // No sound from individual screens.
        player.audioOutputMode =
            VideoAudioOutputMode.None;

        EditorUtility.SetDirty(mat);
        EditorUtility.SetDirty(player);

        Debug.Log("LED screen ready: " + screenName);
    }

    private static void EnsureFolder(
        string parent,
        string folder)
    {
        if (!AssetDatabase.IsValidFolder(
            parent + "/" + folder))
        {
            AssetDatabase.CreateFolder(parent, folder);
        }
    }
}
