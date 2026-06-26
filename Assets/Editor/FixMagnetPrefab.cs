using UnityEngine;
using UnityEditor;
using Unity.Netcode;
using Unity.Netcode.Components;

[InitializeOnLoad]
public class FixMagnetPrefab
{
    static FixMagnetPrefab()
    {
        EditorApplication.delayCall += FixPrefab;
    }

    static void FixPrefab()
    {
        string path = "Assets/Resources/MagnetPrefab.prefab";
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        
        if (prefab != null)
        {
            bool modified = false;
            
            if (prefab.GetComponent<NetworkObject>() == null)
            {
                prefab.AddComponent<NetworkObject>();
                modified = true;
            }
            
            if (prefab.GetComponent<NetworkTransform>() == null)
            {
                var netTransform = prefab.AddComponent<NetworkTransform>();
                netTransform.SyncPositionX = true;
                netTransform.SyncPositionY = true;
                netTransform.SyncPositionZ = true;
                modified = true;
            }

            if (modified)
            {
                PrefabUtility.SavePrefabAsset(prefab);
                Debug.Log("✅ [OTOMATİK DÜZELTME] MagnetPrefab içine NetworkObject eklendi! Artık oyuna girebilirsin.");
            }
        }
    }
}
