using UnityEngine;
using System.Collections.Generic;
using UnityEngine.InputSystem;
using Unity.Netcode;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(SphereCollider))]
public class Magnet : NetworkBehaviour
{
    // Netcode Senkronizasyonu
    public NetworkVariable<int> netOwnerIndex = new NetworkVariable<int>(0);
    public NetworkVariable<bool> netIsPlaced = new NetworkVariable<bool>(false);

    // Yerel cache - client'ın da yazabilmesi için
    private int _localOwnerIndex = 0;
    private bool _localIsPlaced = false;

    public int ownerIndex { 
        get => _localOwnerIndex; 
        set { 
            _localOwnerIndex = value;
            if(IsServer) netOwnerIndex.Value = value; 
        } 
    }
    public bool isPlaced { 
        get => _localIsPlaced; 
        set { 
            _localIsPlaced = value;
            if(IsServer) netIsPlaced.Value = value; 
        } 
    }
    
    public bool isDragging = false;
    public Rigidbody rb;
    private GameManager gameManager;
    private Vector3 offset;
    private Camera mainCamera;
    public SphereCollider col;
    public MeshRenderer meshRenderer;
    private TrailRenderer trail;
    private Light dragLight;

    public static float MagneticStrength = 350f; 
    public static float MaxForce = 800f;
    public static float ActivationThreshold = 9.0f; 
    public Vector3 magneticPole = Vector3.forward; 

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.linearDamping = 12f; 
        rb.angularDamping = 12f;
        col = GetComponent<SphereCollider>();
        col.isTrigger = false; // Başlangıçta trigger olmasın ki fizik çalışsın
        col.radius = 0.5f;
        mainCamera = Camera.main;
        gameManager = UnityEngine.Object.FindAnyObjectByType<GameManager>();
        magneticPole = Random.onUnitSphere;
        
        // Sürükleme ışık izi (Trail)
        trail = gameObject.AddComponent<TrailRenderer>();
        trail.time = 0.3f;
        trail.startWidth = 0.4f;
        trail.endWidth = 0.0f;
        trail.minVertexDistance = 0.1f;
        Material trailMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        trailMat.SetFloat("_Surface", 1);
        trailMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        trailMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
        trailMat.SetInt("_ZWrite", 0);
        trailMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        trailMat.renderQueue = 3000;
        trail.material = trailMat;
        trail.enabled = false; // Başlangıçta kapalı
        
        // Sürükleme parıltı ışığı
        GameObject lightObj = new GameObject("DragLight");
        lightObj.transform.SetParent(transform);
        lightObj.transform.localPosition = Vector3.up * 0.5f;
        dragLight = lightObj.AddComponent<Light>();
        dragLight.type = LightType.Point;
        dragLight.range = 4f;
        dragLight.intensity = 0f; // Başlangıçta kapalı
        dragLight.shadows = LightShadows.None;
    }

    public override void OnNetworkSpawn()
    {
        // Cache'i NetworkVariable'dan başlat
        _localOwnerIndex = netOwnerIndex.Value;
        _localIsPlaced = netIsPlaced.Value;
        
        UpdateVisuals(netOwnerIndex.Value);
        netOwnerIndex.OnValueChanged += (oldVal, newVal) => {
            _localOwnerIndex = newVal;
            UpdateVisuals(newVal);
        };
        netIsPlaced.OnValueChanged += (oldVal, newVal) => {
            _localIsPlaced = newVal;
            if (newVal) {
                // Sahaya konulduğunda beyaza çevir (Tüm client'larda)
                if (meshRenderer != null) {
                    meshRenderer.material.SetColor("_BaseColor", Color.white);
                    meshRenderer.material.EnableKeyword("_EMISSION");
                    meshRenderer.material.SetColor("_EmissionColor", Color.white * 3.5f);
                }
            }
        };
    }

    private void UpdateVisuals(int index)
    {
        if (gameManager != null) Setup(index, gameManager.GetPlayerColor(index));
    }

    public void Setup(int owner, Color color)
    {
        if (IsServer) netOwnerIndex.Value = owner;
        if(meshRenderer != null) {
            Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", 0.8f);
            mat.SetFloat("_Metallic", 0.6f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color * 0.4f);
            meshRenderer.material = mat;
        }
    }

    // --- ESKİ KODUN İHTİYAÇ DUYDUĞU FONKSİYONLAR ---
    public void SetStatic(bool state)
    {
        rb.isKinematic = state; 
        if (!state) {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            if(col) col.isTrigger = false;
        } else {
            if(col) col.isTrigger = true;
        }
    }

    // Sürükleme başladığında trail'i aç
    public void StartDragVisuals() {
        Color pColor = gameManager != null ? gameManager.GetPlayerColor(ownerIndex) : Color.white;
        if (trail != null) {
            trail.Clear();
            trail.startColor = new Color(pColor.r, pColor.g, pColor.b, 0.8f);
            trail.endColor = new Color(pColor.r, pColor.g, pColor.b, 0.0f);
            trail.material.SetColor("_BaseColor", pColor * 2.0f);
            trail.enabled = true;
        }
        if (dragLight != null) {
            dragLight.color = pColor;
            dragLight.intensity = 3f;
        }
    }

    // Sürükleme bittiğinde trail'i kapat
    public void StopDragVisuals() {
        if (trail != null) {
            trail.enabled = false;
        }
        if (dragLight != null) {
            dragLight.intensity = 0f;
        }
    }

    public void ChangeOwner(int newOwner, Color newColor)
    {
        if(IsServer || !IsSpawned) netOwnerIndex.Value = newOwner;
        if(meshRenderer != null) {
            meshRenderer.material.SetColor("_BaseColor", newColor);
            meshRenderer.material.SetColor("_EmissionColor", newColor * 0.4f);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!netIsPlaced.Value) return;
        Magnet other = collision.gameObject.GetComponent<Magnet>();
        if (other != null && other.netIsPlaced.Value)
        {
            if ((!gameManager.isOnlineMode || IsServer) && gameManager != null) {
                gameManager.TriggerClusterAt(transform.position);
            }
        }
    }

    void FixedUpdate() 
    {
        // Magnet sahaya konulmadıysa fizik kuvveti uygulama (Dağılmayı önler)
        if (!netIsPlaced.Value) {
            if (rb != null && !rb.isKinematic) rb.isKinematic = true;
            return;
        }

        if (gameManager == null || !gameManager.IsGameActive()) return;
        if (isDragging) return; 
        
        // Online'da fizik sadece server'da hesaplanır
        if (gameManager.isOnlineMode && !IsServer) return;

        Magnet[] allMags = UnityEngine.Object.FindObjectsByType<Magnet>(FindObjectsInactive.Exclude);
        foreach (var other in allMags)
        {
            // Hem çeken hem de çekilen magnet sahada olmalı
            if (other == this || !this.netIsPlaced.Value || !other.netIsPlaced.Value) continue;
            
            float dist = Vector3.Distance(transform.position, other.transform.position);
            if (dist < ActivationThreshold)
            {
                Vector3 dir = (other.transform.position - transform.position).normalized;
                float force = MagneticStrength / (dist * dist);
                rb.AddForce(dir * Mathf.Min(force, MaxForce));
            }
        }
    }

    void Update() { 
        // Brute force fix for colors (özellikle orange/yellow karışıklığı için)
        if (!netIsPlaced.Value && gameManager != null) {
             Setup(ownerIndex, gameManager.GetPlayerColor(ownerIndex));
        }
    }
}
