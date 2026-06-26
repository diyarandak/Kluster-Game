using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;

public class GameGodSetup : EditorWindow
{
    [MenuItem("Kluster / 🚀 3D DÜNYAYI İNŞA ET")]
    public static void BuildTheGame3D()
    {
        // 1. Sahneyi Temizle (Kamera hariç)
        var allObjs = Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach(GameObject obj in allObjs) {
            if(obj != null && obj.name != "Main Camera") DestroyImmediate(obj);
        }

        // 2. Masa (Board Surface)
        GameObject table = GameObject.CreatePrimitive(PrimitiveType.Plane);
        table.name = "GameTable";
        table.transform.position = new Vector3(0, 0, 0);
        table.transform.localScale = new Vector3(2.5f, 1, 3.5f); // Daha geniş bir masa
        
        // URP LIT MATERIAL
        var mr = table.GetComponent<MeshRenderer>();
        mr.sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mr.sharedMaterial.SetColor("_BaseColor", new Color(0.04f, 0.05f, 0.08f));
        mr.sharedMaterial.SetFloat("_Smoothness", 0.3f);

        // 3. Mıknatıs Prefabı (3D Capsule)
        GameObject magnetObj = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        magnetObj.name = "MagnetPrefab";
        magnetObj.transform.localScale = new Vector3(0.65f, 0.32f, 0.65f); // Daha dolgun mıknatıslar
        magnetObj.transform.rotation = Quaternion.Euler(90, 0, 0);
        
        DestroyImmediate(magnetObj.GetComponent<CapsuleCollider>()); 
        var col = magnetObj.AddComponent<CapsuleCollider>();
        col.radius = 0.5f; col.height = 2f; col.direction = 1; 

        var rb = magnetObj.AddComponent<Rigidbody>();
        rb.useGravity = false;
        rb.linearDamping = 10f;
        rb.angularDamping = 10f;
        
        var mScript = magnetObj.AddComponent<Magnet>();
        mScript.meshRenderer = magnetObj.GetComponent<MeshRenderer>();
        mScript.meshRenderer.sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        
        magnetObj.AddComponent<Unity.Netcode.NetworkObject>();
        var netTransform = magnetObj.AddComponent<Unity.Netcode.Components.NetworkTransform>();
        netTransform.SyncPositionX = true;
        netTransform.SyncPositionY = true;
        netTransform.SyncPositionZ = true;
        
        if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(magnetObj, "Assets/Resources/MagnetPrefab.prefab");
        DestroyImmediate(magnetObj);

        // 4. GameManager Kurulumu
        GameObject gmObj = new GameObject("GameManager");
        var gm = gmObj.AddComponent<GameManager>();
        gm.magnetPrefab = prefab;
        
        GameObject boardCenter = new GameObject("BoardCenter");
        boardCenter.transform.position = new Vector3(0, 0.1f, 0);
        gm.boardCenter = boardCenter.transform;
        
        // 5. Işıklandırma (Daha dramatik 3D ışık)
        GameObject lightObj = new GameObject("Directional Light");
        var light = lightObj.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.3f;
        light.shadows = LightShadows.Soft;
        lightObj.transform.rotation = Quaternion.Euler(55, -25, 0);

        // 6. Kamera Ayarları (Apple Arcade Perspektifi)
        Camera.main.transform.position = new Vector3(0, 15, -11);
        Camera.main.transform.rotation = Quaternion.Euler(55, 0, 0);
        Camera.main.fieldOfView = 55;
        Camera.main.clearFlags = CameraClearFlags.SolidColor;
        Camera.main.backgroundColor = new Color(0.06f, 0.07f, 0.10f);

        // 7. APK Build için "Asset Stripping" Önleyici (Graphics Settings)
        // Shaders:
        var graphicsSettings = AssetDatabase.LoadAssetAtPath<GraphicsSettings>("ProjectSettings/GraphicsSettings.asset");
        var serializedObject = new SerializedObject(graphicsSettings);
        var arrayProp = serializedObject.FindProperty("m_AlwaysIncludedShaders");
        
        string[] shadersToAdd = {
            "Universal Render Pipeline/Lit",
            "Universal Render Pipeline/Unlit",
            "URP/Unlit/CosmicVortex_URP",
            "URP/Unlit/NeonRing_URP"
        };

        foreach (string sName in shadersToAdd) {
            Shader shader = Shader.Find(sName);
            if (shader == null) continue;
            
            bool exists = false;
            for (int i = 0; i < arrayProp.arraySize; i++) {
                var elem = arrayProp.GetArrayElementAtIndex(i);
                if (elem.objectReferenceValue == shader) {
                    exists = true; break;
                }
            }
            
            if (!exists) {
                arrayProp.InsertArrayElementAtIndex(arrayProp.arraySize);
                arrayProp.GetArrayElementAtIndex(arrayProp.arraySize - 1).objectReferenceValue = shader;
            }
        }
        serializedObject.ApplyModifiedProperties();

        // Font:
        GameObject keeperObj = new GameObject("AssetKeeper_DO_NOT_DELETE");
        var textComponent = keeperObj.AddComponent<UnityEngine.UI.Text>();
        textComponent.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (textComponent.font == null) textComponent.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        PrefabUtility.SaveAsPrefabAsset(keeperObj, "Assets/Resources/AssetKeeper.prefab");
        DestroyImmediate(keeperObj);
        
        Debug.Log("Asset Stripping Koruma Başarılı! Shader'lar Always Included listesine eklendi.");
    }
}
