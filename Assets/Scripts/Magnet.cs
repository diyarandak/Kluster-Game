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
            UpdateMagnetColor();
        } 
    }
    
    public bool isDragging = false;
    public bool isClustering = false; // Clustering animasyonu sırasında renk değişimini engeller
    public Rigidbody rb;
    private GameManager gameManager;
    private Vector3 offset;
    private Camera mainCamera;
    public SphereCollider col;
    public MeshRenderer meshRenderer;
    private TrailRenderer trail;
    private Light dragLight;
    private LineRenderer radiusLine;

    public static float MagneticStrength = 158f;       // Dengelendi
    public static float MaxForce = 255f;               
    public static float ActivationThreshold = 3.95f;   // Çekim alanı son kez ayarlandı (3.95).
    public Vector3 magneticPole = Vector3.forward; 

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.linearDamping = 16f;  // Titreşimi söndürmek için
        rb.angularDamping = 16f;
        col = GetComponent<SphereCollider>();
        col.isTrigger = false; // Başlangıçta trigger olmasın ki fizik çalışsın
        col.radius = 0.5f;
        mainCamera = Camera.main;
        gameManager = UnityEngine.Object.FindAnyObjectByType<GameManager>();
        magneticPole = Random.onUnitSphere;
        
        // Sürükleme ışık izi (Trail)
        trail = GetComponent<TrailRenderer>();
        if (trail == null) trail = gameObject.AddComponent<TrailRenderer>();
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
        
        // Tehlike Yarıçapı Çizgisi (Tutorial için)
        GameObject rObj = new GameObject("RadiusVisualizer");
        rObj.transform.SetParent(transform);
        rObj.transform.localPosition = Vector3.zero;
        radiusLine = rObj.AddComponent<LineRenderer>();
        radiusLine.useWorldSpace = true; // Yerde sabit kalması için world space kullanacağız
        radiusLine.startWidth = 0.08f;
        radiusLine.endWidth = 0.08f;
        radiusLine.positionCount = 51;
        radiusLine.loop = true;
        
        Material rMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        rMat.SetFloat("_Surface", 1); // Transparent
        rMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        rMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
        rMat.SetInt("_ZWrite", 0);
        rMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        radiusLine.material = rMat;
        radiusLine.enabled = false;
    }

    public override void OnNetworkSpawn() {
        base.OnNetworkSpawn();
        
        // Cache'i NetworkVariable'dan başlat
        _localOwnerIndex = netOwnerIndex.Value;
        _localIsPlaced = netIsPlaced.Value;
        UpdateMagnetColor();

        netOwnerIndex.OnValueChanged += (oldVal, newVal) => { 
            _localOwnerIndex = newVal; 
            UpdateMagnetColor(); 
        };
        netIsPlaced.OnValueChanged += (oldVal, newVal) => { 
            _localIsPlaced = newVal; 
            UpdateMagnetColor(); 
        };
    }

    public void UpdateMagnetColor() {
        if (meshRenderer == null) return;
        
        int myIdx = 0;
        if (gameManager == null) gameManager = Object.FindAnyObjectByType<GameManager>();
        if (gameManager != null) myIdx = gameManager.GetMyPlayerIndex();

        // Clustering sırasında magnetler beyaz kalmalı, renk değişmemeli
        Color targetColor;
        if (isClustering) {
            targetColor = Color.white;
        } else {
            targetColor = isPlaced ? Color.white : (gameManager != null ? gameManager.GetPlayerColor(ownerIndex) : Color.white);
        }
        
        if (meshRenderer.material == null || meshRenderer.material.shader.name != "Universal Render Pipeline/Lit") {
            Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetFloat("_Smoothness", 0.8f); mat.SetFloat("_Metallic", 0.6f); mat.EnableKeyword("_EMISSION");
            meshRenderer.material = mat;
        }

        meshRenderer.material.SetColor("_BaseColor", targetColor);
        meshRenderer.material.SetColor("_EmissionColor", targetColor * (isPlaced ? 1.5f : 0.2f));
    }

    public void Setup(int idx, Color color) {
        if (IsServer) netOwnerIndex.Value = idx;
        ownerIndex = idx;
        UpdateMagnetColor();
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

    public void ReturnToStock() {
        isPlaced = false;
        isDragging = false;
        if(trail) trail.enabled = false;
        if(dragLight) dragLight.intensity = 0f;
        ShowDangerRadius(false);
    }

    public void ShowDangerRadius(bool show) {
        if (radiusLine != null) {
            radiusLine.enabled = show;
            if (show) {
                // Her karede world pozisyonunu güncelle
                float rad = ActivationThreshold * 1.05f; // Sınırı belirginleştirmek için %5 tolerans
                for (int i = 0; i <= 50; i++) {
                    float angle = i * Mathf.PI * 2f / 50f;
                    Vector3 offset = new Vector3(Mathf.Cos(angle) * rad, 0.05f, Mathf.Sin(angle) * rad);
                    radiusLine.SetPosition(i, transform.position + offset);
                }
                
                // Nefes alma efekti (Pulsing)
                float alpha = 0.2f + 0.3f * Mathf.Abs(Mathf.Sin(Time.time * 6f));
                radiusLine.startColor = new Color(1f, 0f, 0.2f, alpha);
                radiusLine.endColor = new Color(1f, 0f, 0.2f, alpha);
            }
        }
    }

    public void ChangeOwner(int newOwner, Color newColor)
    {
        if(IsServer || !IsSpawned) netOwnerIndex.Value = newOwner;
        ownerIndex = newOwner;
        UpdateMagnetColor();
    }

    private void OnCollisionEnter(Collision collision)
    {
        // Clustering artık FixedUpdate'te mesafe kontrolü ile yapılıyor.
        // OnCollisionEnter sadece yedek olarak bırakıldı.
    }

    void FixedUpdate() 
    {
        // Magnet sahaya konulmadıysa fizik kuvveti uygulama
        if (!_localIsPlaced) {
            if (rb != null && !rb.isKinematic) rb.isKinematic = true;
            return;
        }

        // KRİTİK: Yerleşmiş magnetler TAMAMEN SABİT kalmalı!
        // isKinematic=true ile hiçbir fizik kuvveti onları hareket ettiremez.
        if (!rb.isKinematic) {
            rb.isKinematic = true;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        if (gameManager == null || !gameManager.IsGameActive()) return;
        if (isDragging) return; 

        // Mesafe bazlı clustering kontrolü (OnCollisionEnter yerine)
        if (!gameManager.isOnlineMode || IsServer) {
            Magnet[] allMags = UnityEngine.Object.FindObjectsByType<Magnet>(FindObjectsInactive.Exclude);
            foreach (var other in allMags)
            {
                if (other == this || !other._localIsPlaced) continue;
                
                float dist = Vector3.Distance(transform.position, other.transform.position);
                if (dist < ActivationThreshold * 0.85f) // Yeterince yakınsa birleşim (cluster) tetikle
                {
                    int responsible = gameManager.lastPlacedPlayerIndex >= 0 ? gameManager.lastPlacedPlayerIndex : this.ownerIndex;
                    gameManager.TriggerClusterAt(transform.position, responsible);
                    return; // Bir kere tetikle yeter
                }
            }
        }
    }

}
