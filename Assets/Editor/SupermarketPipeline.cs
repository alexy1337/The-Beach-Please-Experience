// Assets/Editor/SupermarketPipeline.cs
// One command for the whole chain, so CI/batch runs don't need four separate
// Unity launches. Each step is the same code the individual menu items call.
//
// Menu: Beach Please/Supermarket/Run full pipeline
// Batch: -executeMethod SupermarketPipeline.RunAll

using UnityEditor;
using UnityEngine;

public static class SupermarketPipeline
{
    [MenuItem("Beach Please/Supermarket/Run full pipeline", priority = -1)]
    public static void RunAll()
    {
        Debug.Log("PIPELINE: 1/4 rebuilding Environment/Supermarket.prefab from the current FBX");
        SupermarketPrefabBuilder.Build();

        Debug.Log("PIPELINE: 2/4 building Scenes/Supermarket_Playable.unity");
        SupermarketPlayableSceneBuilder.Build();

        Debug.Log("PIPELINE: 3/4 verifying playable scene");
        SupermarketPlayableSceneBuilder.Verify();

        Debug.Log("PIPELINE: 4/4 adding playable scene to build settings");
        SupermarketPlayableSceneBuilder.AddToBuildSettings();

        AssetDatabase.SaveAssets();
        Debug.Log("PIPELINE: done");
    }
}
