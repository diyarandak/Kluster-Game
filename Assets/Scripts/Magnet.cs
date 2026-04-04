using UnityEngine;
using System.Collections.Generic;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(SphereCollider))]
public class Magnet : MonoBehaviour
{
    public int ownerIndex;
    public bool isPlaced = false;
    public bool isDragging = false;
    
    public Rigidbody rb;
    private GameManager gameManager;
    private Vector3 offset;
    private Camera mainCamera;
    public SphereCollider col;

    public MeshRenderer meshRenderer;

    // --- MAGNET PHYSICS SETTINGS ---
    public static float MagneticStrength = 120f; 
    public static float MaxForce = 400f;
    public static float ActivationThreshold = 2.45f; // Bu mesafeden uzaktaysa tamamen SABİT kalacak
    public Vector3 magneticPole = Vector3.forward; 

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.linearDamping = 12f; // Daha ağır ve tok bir his
        rb.angularDamping = 12f;
        
        col = GetComponent<SphereCollider>();
        col.isTrigger = true; 
        col.radius = 0.5f;
        mainCamera = Camera.main;
        gameManager = UnityEngine.Object.FindAnyObjectByType<GameManager>();
        
        // Rastgele kutup yönü (Gerçek yumurta hissi için)
        magneticPole = Random.onUnitSphere;
    }

    public void Setup(int owner, Color color)
    {
        ownerIndex = owner;
        // Bekleme alanında oyuncunun kendi rengi (Turuncu / Mavi)
        if(meshRenderer != null) {
            Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            else if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            mat.SetFloat("_Smoothness", 0.8f);
            mat.SetFloat("_Metallic", 0.6f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color * 0.4f);
            meshRenderer.material = mat;
            meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            meshRenderer.receiveShadows = true;
        }
    }

    public void ChangeOwner(int newOwner, Color newColor)
    {
        ownerIndex = newOwner;
        if(meshRenderer != null) {
            if (meshRenderer.material.HasProperty("_BaseColor")) 
                meshRenderer.material.SetColor("_BaseColor", newColor);
            else 
                meshRenderer.material.color = newColor;
            // Emission rengini de güncelle — ton farkı olmasın
            if (meshRenderer.material.HasProperty("_EmissionColor"))
                meshRenderer.material.SetColor("_EmissionColor", newColor * 0.4f);
        }
    }

    public void SetStatic(bool state)
    {
        rb.isKinematic = state; 
        if (!state) {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.linearDamping = 12f; 
            rb.angularDamping = 12f;
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!isPlaced) return;
        
        Magnet other = collision.gameObject.GetComponent<Magnet>();
        if (other != null && other.isPlaced)
        {
            // İki taş çarpıştıysa kümelenme (yanma) gerçekleşir
            if (gameManager != null) {
                gameManager.TriggerClusterAt(transform.position);
            }
        }
    }

    void FixedUpdate() 
    {
        if (!isPlaced || gameManager == null || !gameManager.IsGameActive()) return;
        
        // --- RESTORED MAGNETIC ATTRACTION ---
        Magnet[] allMags = UnityEngine.Object.FindObjectsByType<Magnet>(FindObjectsInactive.Exclude);
        foreach (var other in allMags)
        {
            if (other == this || !other.isPlaced) continue;
            
            float dist = Vector3.Distance(transform.position, other.transform.position);
            if (dist < ActivationThreshold)
            {
                Vector3 dir = (other.transform.position - transform.position).normalized;
                float force = MagneticStrength / (dist * dist);
                rb.AddForce(dir * Mathf.Min(force, MaxForce));
            }
        }
    }

    void Update()
    {
        if (gameManager == null || !gameManager.IsGameActive() || gameManager.GetCurrentPlayer() != ownerIndex || isPlaced) return;
        
        // --- 3D MODDA SÜRÜKLEME KAPALI (TIKLA-DÜŞÜR GEÇEKLİ) ---
        if (gameManager.Is3DMode()) return;

        if (Mouse.current == null) return;
        
        Vector2 mouseScreenPos = Mouse.current.position.ReadValue();
        Ray ray = mainCamera.ScreenPointToRay(mouseScreenPos);
        
        // Masa düzlemiyle (Y=0.2) kesişim noktası bul - Zeminle mükemmel çakışma için Y güncellendi
        Plane tablePlane = new Plane(Vector3.up, new Vector3(0, 0.2f, 0));
        float enter;
        Vector3 mouseWorldPos = Vector3.zero;

        if (tablePlane.Raycast(ray, out enter))
        {
            mouseWorldPos = ray.GetPoint(enter);
        }

        bool isMouseClickDown = Mouse.current.leftButton.wasPressedThisFrame;
        bool isMouseHeld = Mouse.current.leftButton.isPressed;
        bool isMouseUp = Mouse.current.leftButton.wasReleasedThisFrame;

        if (isMouseClickDown)
        {
            RaycastHit hit;
            if (Physics.Raycast(ray, out hit))
            {
                if (hit.collider == col)
                {
                    isDragging = true;
                    offset = transform.position - mouseWorldPos;
                    col.isTrigger = true; 
                    SetStatic(false);
                }
            }
        }

        if (isDragging && isMouseHeld)
        {
            Vector3 targetPos = mouseWorldPos + offset;
            targetPos.y = 0.5f; 
            transform.position = targetPos;
        }

        if (isDragging && isMouseUp)
        {
            isDragging = false;
            
            if (gameManager.IsInsideBoard(transform.position)) {
                isPlaced = true;
                col.isTrigger = false; 
                gameManager.OnMagnetPlaced(this);
            } else {
                gameManager.ReturnToStock(this); 
            }
        }
    }
}
