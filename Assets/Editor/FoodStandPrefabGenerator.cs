// Beach Please - Food Stand Prefab Generator (Unity-native, no Blender required)
// Creates entrance and drink stand prefabs directly in Unity
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class FoodStandPrefabGenerator
{
    const string BasePrefabPath = "Assets/Prefabs/Environment/FoodStand_Base.prefab";
    const string EntrancePrefabPath = "Assets/Prefabs/Environment/FoodStand_Entrance.prefab";
    const string DrinkPrefabPath = "Assets/Prefabs/Environment/FoodStand_Drink.prefab";

    [MenuItem("Beach Please/Promenada/Generate Stand Prefabs")]
    public static void GeneratePrefabs()
    {
        CreateEntrancePrefab();
        CreateDrinkPrefab();
        AssetDatabase.SaveAssets();
        Debug.Log("Food stand prefabs generated successfully!");
    }

    static GameObject CreateEntrancePrefab()
    {
        var basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BasePrefabPath);
        if (basePrefab == null)
        {
            Debug.LogError("Base prefab not found. Run 'Build Base Prefab' first.");
            return null;
        }

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
        instance.name = "FoodStand_Entrance";

        var root = instance.transform;
        foreach (Transform child in root)
        {
            child.localScale = new Vector3(child.localScale.x * 1.2f, 
                child.localScale.y, child.localScale.z);
        }

        var col = instance.GetComponent<BoxCollider>();
        if (col != null)
        {
            col.size = new Vector3(7.2f, 3.0f, 2.5f);
        }

        PrefabUtility.SaveAsPrefabAsset(instance, EntrancePrefabPath);
        Object.DestroyImmediate(instance);
        Debug.Log($"Created: {EntrancePrefabPath}");
        return AssetDatabase.LoadAssetAtPath<GameObject>(EntrancePrefabPath);
    }

    static GameObject CreateDrinkPrefab()
    {
        var basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BasePrefabPath);
        if (basePrefab == null)
        {
            Debug.LogError("Base prefab not found. Run 'Build Base Prefab' first.");
            return null;
        }

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
        instance.name = "FoodStand_Drink";

        var root = instance.transform;
        foreach (Transform child in root)
        {
            child.localScale = new Vector3(child.localScale.x * 0.67f,
                child.localScale.y, child.localScale.z);
        }

        var col = instance.GetComponent<BoxCollider>();
        if (col != null)
        {
            col.size = new Vector3(4.0f, 3.0f, 2.5f);
        }

        PrefabUtility.SaveAsPrefabAsset(instance, DrinkPrefabPath);
        Object.DestroyImmediate(instance);
        Debug.Log($"Created: {DrinkPrefabPath}");
        return AssetDatabase.LoadAssetAtPath<GameObject>(DrinkPrefabPath);
    }
}
#endif