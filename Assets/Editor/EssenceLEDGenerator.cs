
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Video;

public static class EssenceLEDGenerator
{
    [MenuItem("Beach Please/Enable Essence LED Screens")]
    public static void EnableScreens()
    {
        GameObject stage = GameObject.Find("BP_EssenceStage");

        if (stage == null)
        {
            Debug.LogError("Essence Stage not found!");
            return;
        }

        string folder = "Assets/EssenceEnvironment/LEDDisplays";

        if (!AssetDatabase.IsValidFolder(folder))
        {
            AssetDatabase.CreateFolder(
                "Assets/EssenceEnvironment",
                "LEDDisplays");
        }

        int count = 0;

        foreach (Transform obj in
            stage.GetComponentsInChildren<Transform>(true))
        {
            if (obj.name == "CentralScreen" ||
                obj.name == "LEDDisplay" ||
                obj.name == "ArchLED")
            {
                count++;
                SetupScreen(obj.gameObject, count, folder);
            }
        }

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(stage.scene);

        Debug.Log(count + " Essence LED screens configured!");
    }

    static void SetupScreen(
        GameObject screen, int number, string folder)
    {
        string name = "Essence_LED_" + number;

        string texturePath =
            folder + "/" + name + ".renderTexture";

        RenderTexture rt =
            AssetDatabase.LoadAssetAtPath<RenderTexture>(
                texturePath);

        if (rt == null)
        {
            rt = new RenderTexture(
                1024, 1024, 0,
                RenderTextureFormat.ARGB32);

            rt.name = name;
            rt.useMipMap = false;

            AssetDatabase.CreateAsset(rt, texturePath);
        }

        string materialPath =
            folder + "/" + name + ".mat";

        Material mat =
            AssetDatabase.LoadAssetAtPath<Material>(
                materialPath);

        if (mat == null)
        {
            mat = new Material(
                Shader.Find("Universal Render Pipeline/Unlit"));

            AssetDatabase.CreateAsset(mat, materialPath);
        }

        mat.SetColor("_BaseColor", Color.white);
        mat.SetTexture("_BaseMap", rt);

        Renderer renderer = screen.GetComponent<Renderer>();

        renderer.sharedMaterial = mat;

        renderer.shadowCastingMode =
            UnityEngine.Rendering.ShadowCastingMode.Off;

        renderer.receiveShadows = false;

        VideoPlayer player =
            screen.GetComponent<VideoPlayer>();

        if (player == null)
            player = screen.AddComponent<VideoPlayer>();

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
    }
}
