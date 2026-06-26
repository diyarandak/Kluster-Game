using UnityEditor;
using UnityEngine;

public class TestAddNetcode
{
    [InitializeOnLoadMethod]
    static void Test()
    {
        Debug.Log("TestAddNetcode running...");
        GameObject obj = new GameObject("TestNetcode");
        var no = obj.AddComponent<Unity.Netcode.NetworkObject>();
        Debug.Log("Added NetworkObject: " + (no != null));
        GameObject.DestroyImmediate(obj);
    }
}
