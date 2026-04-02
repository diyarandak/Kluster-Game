using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using System.Linq;
using Random = UnityEngine.Random;

public enum GameState { MainMenu, ModeSelect, CustomMatch, Rules, Settings, Matchmaking, CoinFlip, Playing, GameOver }
public enum BoardShape { Circle, Square, Triangle, Ellipse }
public enum BoardSize { Small, Normal, Large }

public class GameManager : MonoBehaviour
{
    public float clusterDistance = 1.35f; 
    public int magnetsPerPlayer = 12;
    public BoardShape currentShape = BoardShape.Circle;
    public BoardSize currentSize = BoardSize.Normal;

    public Transform boardCenter;
    public GameObject magnetPrefab;

    public Color p1Color; 
    public Color p2Color; 
    private float boardSizeMultiplier = 1.0f;
    public string p1Name = "TURUNCU";
    public string p2Name = "MAVİ";
    public GameState currentState = GameState.MainMenu;
    public bool isDarkMode = true;
    private bool isOnlineMode = false;
    private bool is3DMode = false;

    private List<Magnet> allMagnets = new List<Magnet>();
    private int currentPlayer = 0; 
    private bool isGameOver = false;

    private Color BgColor => isDarkMode ? new Color(0.06f, 0.07f, 0.10f, 1f) : new Color(0.95f, 0.96f, 0.98f, 1f); 
    private Color TextColor => isDarkMode ? new Color(0.95f, 0.95f, 0.95f, 1f) : new Color(0.15f, 0.15f, 0.18f, 1f);
    private Color TopBarColor => isDarkMode ? new Color(0.12f, 0.15f, 0.20f, 1f) : new Color(0.85f, 0.88f, 0.92f, 1f);
    private Color CapsuleColor => isDarkMode ? new Color(0.08f, 0.10f, 0.13f, 0.95f) : new Color(0.2f, 0.2f, 0.25f, 0.95f);
    
    private float globalTimer = 300f; 
    private float turnTimer = 20f;    

    private GameObject mainMenuPanel, modeSelectPanel, customMatchPanel, rulesPanel, settingsPanel, matchmakingPanel, coinFlipPanel, winPanel;
    private GameObject currentEgg;
    private bool isHoldingEgg;
    private float eggHoldTime;
    private Text matchmakingText;
    private List<GameObject> gameplayUIElements = new List<GameObject>();
    private bool isSoundOn = true;
    private AudioSource ambientSource;

    private Text turnText, siradaLbl, turnTimerText, sureLbl, globalTimerText, p1CountText, p2CountText, winText, coinFlipText;
    private Image topTurnStrip, bottomTurnStrip;
    private Image coinImage;
    private Dictionary<RectTransform, UnityEngine.Events.UnityAction> customButtons = new Dictionary<RectTransform, UnityEngine.Events.UnityAction>();
    private LineRenderer boardLR;
    private Coroutine turnAnim;
    private AudioSource audioSource;
    private AudioClip placeSound;
    private AudioClip clusterSound;
    private Color stockColor = new Color(1.0f, 0.45f, 0.0f);
    private Color placedColor = new Color(0.1f, 0.9f, 0.3f);  // Bu sadece "yapışınca" yanıp sönmek için kullanılabilir, normalde takım rengi kalacak

    // --- SİHİRLİ OTOMATİK BAŞLATICI ---
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoBoot() {
        if (UnityEngine.Object.FindAnyObjectByType<GameManager>() == null) {
            GameObject go = new GameObject("GameManager (Auto)");
            go.AddComponent<GameManager>();
            Debug.Log("🚀 Kluster 3D: Sahne otomatik olarak inşa edildi!");
        }
    }

    private void Start()
    {
        p1Color = new Color(1.0f, 0.45f, 0.0f);   
        p2Color = new Color(0f, 0.75f, 1.0f);   

        // Ses sistemi
        audioSource = gameObject.AddComponent<AudioSource>();
        placeSound = GeneratePlaceSound();
        clusterSound = GenerateClusterSound();

        // Arka plan müziği
        ambientSource = gameObject.AddComponent<AudioSource>();
        ambientSource.clip = GenerateAmbientMusic();
        ambientSource.loop = true;
        ambientSource.volume = 0.15f;
        ambientSource.Play();

        if (magnetPrefab == null) magnetPrefab = Resources.Load<GameObject>("MagnetPrefab");
        
        if (boardCenter == null) {
            GameObject bc = new GameObject("BoardCenter (Auto)");
            bc.transform.position = new Vector3(0, 0.1f, 0);
            boardCenter = bc.transform;
        }

        Setup3DScene(); 
        UpdateTheme();
        UpdateBoard3D(); 
        SwitchState(GameState.MainMenu); 
    }

    private AudioClip GeneratePlaceSound() {
        int sr = 44100; int len = sr / 4;
        float[] d = new float[len];
        for (int i = 0; i < len; i++) {
            float t = (float)i / sr;
            float env = Mathf.Exp(-t * 18f);
            d[i] = (Mathf.Sin(2f * Mathf.PI * 120f * t) * 0.6f + 
                    Mathf.Sin(2f * Mathf.PI * 80f * t) * 0.3f) * env;
        }
        AudioClip c = AudioClip.Create("PlaceThud", len, 1, sr, false);
        c.SetData(d, 0); return c;
    }

    private AudioClip GenerateClusterSound() {
        int sr = 44100; int len = sr / 5;
        float[] d = new float[len];
        for (int i = 0; i < len; i++) {
            float t = (float)i / sr;
            float env = Mathf.Exp(-t * 30f);
            d[i] = (Mathf.Sin(2f * Mathf.PI * 1200f * t) * 0.4f + 
                    Mathf.Sin(2f * Mathf.PI * 2400f * t) * 0.2f +
                    Mathf.Sin(2f * Mathf.PI * 600f * t) * 0.3f) * env;
        }
        AudioClip c = AudioClip.Create("ClusterSnap", len, 1, sr, false);
        c.SetData(d, 0); return c;
    }
    private AudioClip GenerateAmbientMusic() {
        int sr = 44100; int len = sr * 4;
        float[] d = new float[len];
        for (int i = 0; i < len; i++) {
            float t = (float)i / sr;
            d[i] = Mathf.Sin(2f * Mathf.PI * 55f * t) * 0.12f +
                   Mathf.Sin(2f * Mathf.PI * 110f * t) * 0.06f +
                   Mathf.Sin(2f * Mathf.PI * 82.5f * t) * 0.05f +
                   Mathf.Sin(2f * Mathf.PI * 165f * t) * 0.03f;
            d[i] *= 1f + Mathf.Sin(2f * Mathf.PI * 0.25f * t) * 0.3f;
        }
        AudioClip c = AudioClip.Create("Ambient", len, 1, sr, false);
        c.SetData(d, 0); return c;
    }

    private void Setup3DScene() {
        if (Camera.main == null) return;
        Camera.main.clearFlags = CameraClearFlags.SolidColor;
        Camera.main.backgroundColor = BgColor;
        Camera.main.orthographic = false;
        Camera.main.fieldOfView = 45f;
        Camera.main.transform.position = new Vector3(0, 18f, -15f);
        Camera.main.transform.rotation = Quaternion.Euler(52f, 0, 0);
        Camera.main.nearClipPlane = 0.1f;
        Camera.main.farClipPlane = 100f;
        
        // === 2. ANA IŞIK (Gölgesiz - Yeni Stil) ===
        GameObject lightObj = GameObject.Find("KlusterLight");
        if(lightObj == null) {
            lightObj = new GameObject("KlusterLight");
            Light l = lightObj.AddComponent<Light>();
            l.type = LightType.Directional;
            l.intensity = 1.6f;
            l.shadows = LightShadows.None; // GÖLGELER KAPATILDI
            l.color = new Color(1f, 0.98f, 0.95f);
            lightObj.transform.rotation = Quaternion.Euler(50, -30, 0);
        }
        
        // === 3. DOLGU IŞIĞI (Derinlik) ===
        GameObject l2 = GameObject.Find("KlusterFill");
        if(l2 == null) {
            l2 = new GameObject("KlusterFill");
            Light fl = l2.AddComponent<Light>(); fl.type = LightType.Point;
            fl.intensity = 1.8f; fl.range = 50; fl.color = new Color(0.85f, 0.9f, 1f);
            l2.transform.position = new Vector3(0, 15, -5);
        }
        
        // === 4. RIM IŞIĞI (Arkadan Aydınlatma — 3D Hissi) ===
        GameObject rimObj = GameObject.Find("KlusterRim");
        if(rimObj == null) {
            rimObj = new GameObject("KlusterRim");
            Light rl = rimObj.AddComponent<Light>(); rl.type = LightType.Spot;
            rl.intensity = 2.5f; rl.range = 40; rl.spotAngle = 90;
            rl.color = new Color(0.5f, 0.6f, 0.9f);
            rimObj.transform.position = new Vector3(0, 8, 10);
            rimObj.transform.rotation = Quaternion.Euler(35, 180, 0);
        }
        
        // === 5. 3D MASA ===
        if(GameObject.Find("GameTable") == null) {
            // Masa Üstü
            GameObject table = GameObject.CreatePrimitive(PrimitiveType.Cube);
            table.name = "GameTable";
            table.transform.position = new Vector3(0, -0.4f, -1.5f);
            table.transform.localScale = new Vector3(18f, 0.5f, 14f);
            Material tableMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            tableMat.SetColor("_Color", BgColor); // TAM TEK RENK
            table.GetComponent<MeshRenderer>().material = tableMat;
            table.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            table.GetComponent<MeshRenderer>().receiveShadows = false;
            Destroy(table.GetComponent<Collider>());
            
            // Masa Bacakları (4 adet)
            float legH = 3f; float legW = 0.5f;
            Vector3[] legPositions = {
                new Vector3(-8f, -0.4f - legH/2f, -7f),
                new Vector3( 8f, -0.4f - legH/2f, -7f),
                new Vector3(-8f, -0.4f - legH/2f,  4f),
                new Vector3( 8f, -0.4f - legH/2f,  4f)
            };
            foreach(var lp in legPositions) {
                GameObject leg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                leg.name = "TableLeg";
                leg.transform.position = lp;
                leg.transform.localScale = new Vector3(legW, legH, legW);
                leg.GetComponent<MeshRenderer>().material = tableMat;
                leg.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                leg.GetComponent<MeshRenderer>().receiveShadows = false;
                Destroy(leg.GetComponent<Collider>());
            }
        }
        
        // === 6. ZEMİN (Arka planla aynı renk) ===
        if(GameObject.Find("Floor") == null) {
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Quad);
            floor.name = "Floor";
            floor.transform.position = new Vector3(0, -4.5f, 0);
            floor.transform.rotation = Quaternion.Euler(90, 0, 0);
            floor.transform.localScale = new Vector3(80, 80, 1);
            Material floorMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            floorMat.SetColor("_Color", BgColor); // TAM TEK RENK
            floor.GetComponent<MeshRenderer>().material = floorMat;
            floor.GetComponent<MeshRenderer>().receiveShadows = false;
            Destroy(floor.GetComponent<Collider>());
        }
    }

    public bool IsOnlineMode() => isOnlineMode;
    public bool Is3DMode() => is3DMode;

    private void Update()
    {
        if (currentState == GameState.Playing && !isGameOver)
        {
            globalTimer -= Time.deltaTime;
            turnTimer -= Time.deltaTime;
            if (globalTimer <= 0) DetermineWinnerByMagnets();
            else if (turnTimer <= 0) { turnTimer=20f; currentPlayer = (currentPlayer==0)?1:0; UpdateTurnUI(); }
            UpdateTimersUI();

            // --- 3D MOD: TIKLA-DÜŞÜR MEKANİĞİ ---
            if (is3DMode && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) {
                Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
                Plane tablePlane = new Plane(Vector3.up, new Vector3(0, 0.2f, 0));
                float enter;
                if (tablePlane.Raycast(ray, out enter)) {
                    Vector3 worldPos = ray.GetPoint(enter);
                    if (IsInsideBoard(worldPos)) {
                        StartCoroutine(DropMagnetRoutine(worldPos));
                    }
                }
            }
        }
        else if (currentState == GameState.CoinFlip) {
            if (Mouse.current != null && Mouse.current.leftButton.isPressed) {
                isHoldingEgg = true;
            } else {
                isHoldingEgg = false;
            }
        }

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (currentState == GameState.GameOver) { SceneManager.LoadScene(SceneManager.GetActiveScene().name); return; }
            Vector2 mPos = Mouse.current.position.ReadValue();
            foreach (var kvp in customButtons) {
                if (kvp.Key != null && kvp.Key.gameObject.activeInHierarchy) {
                    if (RectTransformUtility.RectangleContainsScreenPoint(kvp.Key, mPos, null)) { kvp.Value.Invoke(); break; }
                }
            }
        }
    }

    private IEnumerator DropMagnetRoutine(Vector3 targetPos) {
        // Sıradaki uygun mıknatısı bul
        var mag = allMagnets.FirstOrDefault(x => x.ownerIndex == currentPlayer && !x.isPlaced);
        if (mag == null) yield break;

        mag.gameObject.SetActive(true);
        mag.isPlaced = true; // Ön-seçim
        mag.col.isTrigger = true;
        mag.SetStatic(false);
        mag.rb.useGravity = true;
        mag.rb.linearDamping = 0.5f;

        // Gökyüzünden başlat
        mag.transform.position = targetPos + Vector3.up * 7f;
        mag.transform.rotation = Random.rotation;

        // Yere çakılana kadar bekle
        while (mag.transform.position.y > 0.6f) {
            yield return null;
        }

        // Çarpışma Efekti
        mag.rb.useGravity = false;
        mag.rb.linearVelocity = Vector3.zero;
        mag.transform.position = new Vector3(targetPos.x, 0.5f, targetPos.z);
        mag.col.isTrigger = false;
        
        // Impact Glow
        GameObject impact = new GameObject("Impact");
        impact.transform.position = mag.transform.position;
        Light l = impact.AddComponent<Light>(); 
        l.color = (currentPlayer == 0) ? p1Color : p2Color;
        l.intensity = 15f; l.range = 10f;
        
        // Kamera Sarsıntısı + Ses
        StartCoroutine(CameraShakeRoutine(0.15f, 0.2f));
        if(isSoundOn && audioSource && placeSound) audioSource.PlayOneShot(placeSound, 0.8f);
        
        OnMagnetPlaced(mag);
        
        float t = 0;
        while(t < 0.3f) {
            t += Time.deltaTime;
            l.intensity = Mathf.Lerp(15f, 0, t/0.3f);
            yield return null;
        }
        Destroy(impact);
    }

    public void ToggleTheme() { isDarkMode = !isDarkMode; UpdateTheme(); SwitchState(currentState); }

    private float GetBoardRadius() {
        if (currentSize == BoardSize.Small) return 2.8f;
        if (currentSize == BoardSize.Large) return 5.2f;
        return 4.0f;
    }

    private void UpdateTheme() {
        if (Camera.main != null) Camera.main.backgroundColor = BgColor;
        GameObject oldCanvas = GameObject.Find("UICanvas");
        if(oldCanvas != null) Destroy(oldCanvas);
        CreateUltraMinimalUI();
        UpdateCameraMode();
    }

    public void UpdateBoard3D() {
        if (boardCenter == null) return;
        
        // --- TEMİZLİK: Eski tüm çocukları sil (Hayalet görüntüleri engellemek için) ---
        foreach (Transform child in boardCenter.Cast<Transform>().ToList()) {
            DestroyImmediate(child.gameObject);
        }

        // --- 1. ARENA İPİ / MASASI ---
        GameObject rope = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        rope.name = "BoardRope";
        rope.transform.SetParent(boardCenter);
        
        float r_val = GetBoardRadius(); // Gets 2.8, 4.0, or 5.2 (Size dependent)
        
        if (currentShape == BoardShape.Ellipse) {
            // DİKEY ELİPS: X dar (0.75), Z geniş (1.35)
            rope.transform.localScale = new Vector3(r_val * 2f * 0.75f, 0.02f, r_val * 2f * 1.35f);
        } else {
            // DİĞER ŞEKİLLER: Standart çap
            rope.transform.localScale = new Vector3(r_val * 2f, 0.02f, r_val * 2f);
        }

        rope.transform.localPosition = Vector3.zero;
        
        Material rm = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        rm.SetColor("_Color", new Color(0.85f, 0.85f, 0.85f));
        rope.GetComponent<MeshRenderer>().material = rm;
        rope.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rope.GetComponent<MeshRenderer>().receiveShadows = false;
        Destroy(rope.GetComponent<Collider>());
        GameObject logo = GameObject.Find("Logo"); if(logo) logo.SetActive(false);
        GameObject splash = GameObject.Find("Splash"); if(splash) splash.SetActive(false);
        
        // Ring'i boardCenter'a parent yapıyoruz
        GameObject ring = new GameObject("NeonRing"); 
        ring.transform.SetParent(boardCenter);
        ring.transform.localPosition = Vector3.zero;
        
        // --- 3D SEGMENTLİ FİZİKSEL SINIR ---
        int segments = 80;
        Material borderMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        Color rimColor = (currentPlayer == 0 ? p1Color : p2Color);
        borderMat.SetColor("_BaseColor", rimColor);
        borderMat.EnableKeyword("_EMISSION");
        borderMat.SetColor("_EmissionColor", rimColor * 2.0f);
        
        for (int i = 0; i < segments; i++) {
            float a1 = i * Mathf.PI * 2f / segments;
            float a2 = (i + 1) * Mathf.PI * 2f / segments;
            
            Vector3 p1 = GetShapePoint(a1, r_val);
            Vector3 p2 = GetShapePoint(a2, r_val);
            
            GameObject segment = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            segment.name = "BoardSegment";
            segment.transform.SetParent(ring.transform);
            segment.transform.localPosition = (p1 + p2) / 2f + Vector3.up * 0.15f;
            segment.transform.LookAt(boardCenter.TransformPoint(p2 + Vector3.up * 0.15f));
            segment.transform.Rotate(90, 0, 0); 
            
            float dist = Vector3.Distance(p1, p2);
            segment.transform.localScale = new Vector3(0.25f, dist * 0.5f, 0.25f);
            segment.GetComponent<MeshRenderer>().material = borderMat;
            Destroy(segment.GetComponent<Collider>());
        }
        
        boardLR = ring.AddComponent<LineRenderer>();
        boardLR.useWorldSpace = false; 
        boardLR.startWidth = boardLR.endWidth = 0.15f;
        boardLR.material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        boardLR.loop = true;
        boardLR.positionCount = segments;
        for(int i=0; i<segments; i++) boardLR.SetPosition(i, GetShapePoint(i * Mathf.PI * 2f / segments, r_val) + Vector3.up * 0.25f);
        boardLR.startColor = boardLR.endColor = rimColor * 3.0f;

        // === 3. ARENA AYDINLATMASI ===
        GameObject alObj = GameObject.Find("ArenaGlow");
        if(alObj == null) alObj = new GameObject("ArenaGlow");
        Light al = alObj.GetComponent<Light>();
        if(al == null) al = alObj.AddComponent<Light>();
        al.type = LightType.Spot; al.spotAngle = 70; al.range = 35; al.intensity = 5.0f;
        al.color = Color.white;
        alObj.transform.position = new Vector3(0, 16, -2); 
        alObj.transform.rotation = Quaternion.Euler(80,0,0);
    }

    private Vector3 GetShapePoint(float angle, float radius) {
        if (currentShape == BoardShape.Circle) return new Vector3(Mathf.Cos(angle) * radius, 0, Mathf.Sin(angle) * radius);
        if (currentShape == BoardShape.Ellipse) return new Vector3(Mathf.Cos(angle) * radius * 0.75f, 0, Mathf.Sin(angle) * radius * 1.35f);
        if (currentShape == BoardShape.Square) {
            float s_val = radius * 0.85f;
            float x = Mathf.Clamp(Mathf.Cos(angle) * 100, -s_val, s_val);
            float z = Mathf.Clamp(Mathf.Sin(angle) * 100, -s_val, s_val);
            return new Vector3(x, 0, z);
        }
        if (currentShape == BoardShape.Triangle) {
            // EŞKENAR ÜÇGEN: 3 Köşe arasında Lerp ile kenar çizimi
            float side = ((angle * 3f / (Mathf.PI * 2f)) % 3f + 3f) % 3f;
            float r = radius * 1.15f;
            Vector3 v1 = new Vector3(0, 0, r);
            Vector3 v2 = new Vector3(Mathf.Cos(Mathf.PI * 7f/6f) * r, 0, Mathf.Sin(Mathf.PI * 7f/6f) * r);
            Vector3 v3 = new Vector3(Mathf.Cos(Mathf.PI * 11f/6f) * r, 0, Mathf.Sin(Mathf.PI * 11f/6f) * r);
            
            if (side < 1f) return Vector3.Lerp(v1, v2, side);
            if (side < 2f) return Vector3.Lerp(v2, v3, side - 1f);
            return Vector3.Lerp(v3, v1, side - 2f);
        }
        float tr = radius * 0.95f;
        return new Vector3(Mathf.Cos(angle) * tr, 0, Mathf.Sin(angle) * tr);
    }

    public bool IsInsideBoard(Vector3 pos) {
        Vector3 lPos = boardCenter.InverseTransformPoint(pos);
        float r = GetBoardRadius();
        if (currentShape == BoardShape.Circle) return new Vector2(lPos.x, lPos.z).magnitude <= r;
        if (currentShape == BoardShape.Square) { float sqS = r*0.85f; return Mathf.Abs(lPos.x) <= sqS && Mathf.Abs(lPos.z) <= sqS; }
        if (currentShape == BoardShape.Ellipse) {
            // DİKEY ELİPS: X dar, Z geniş
            float a = r * 0.75f; float b = r * 1.35f;
            return (lPos.x*lPos.x)/(a*a) + (lPos.z*lPos.z)/(b*b) <= 1f;
        }
        if (currentShape == BoardShape.Triangle) {
            float tr = r * 1.15f;
            Vector2 p = new Vector2(lPos.x, lPos.z);
            Vector2 v1 = new Vector2(0, tr);
            Vector2 v2 = new Vector2(Mathf.Cos(Mathf.PI * 7f/6f) * tr, Mathf.Sin(Mathf.PI * 7f/6f) * tr);
            Vector2 v3 = new Vector2(Mathf.Cos(Mathf.PI * 11f/6f) * tr, Mathf.Sin(Mathf.PI * 11f/6f) * tr);
            
            float d1 = (p.x - v2.x) * (v1.y - v2.y) - (v1.x - v2.x) * (p.y - v2.y);
            float d2 = (p.x - v3.x) * (v2.y - v3.y) - (v2.x - v3.x) * (p.y - v3.y);
            float d3 = (p.x - v1.x) * (v3.y - v1.y) - (v3.x - v1.x) * (p.y - v1.y);
            bool has_neg = (d1 < 0) || (d2 < 0) || (d3 < 0);
            bool has_pos = (d1 > 0) || (d2 > 0) || (d3 > 0);
            return !(has_neg && has_pos);
        }
        return false;
    }

    public void OnMagnetPlaced(Magnet m) {
        m.SetStatic(true); // Kesinlikle sabitlenmeli - Kullanıcı isteği: "aşağı düşüp sabitlencek"
        
        // Sahaya koyunca takım rengini KORU
        Color teamColor = (currentPlayer == 0) ? p1Color : p2Color;
        m.ChangeOwner(currentPlayer, teamColor);
        
        if(isSoundOn && !is3DMode && audioSource && placeSound) audioSource.PlayOneShot(placeSound, 0.8f);
        
        // Mesafe kontrolünü daha esnek yapıyoruz (Çünkü artık fizik devreye giriyor)
        // Eğer çok yakınsa hemen patlat, ama asıl olay Collision'da
        CheckForClustering(m);

        turnTimer = 20f; CheckWin(); if(!isGameOver) { currentPlayer=(currentPlayer==0)?1:0; UpdateTurnUI(); }
    }

    private void CheckForClustering(Magnet m) {
        List<Magnet> cl = allMagnets.Where(x => x!=m && x.isPlaced && Vector3.Distance(m.transform.position, x.transform.position) < clusterDistance*0.75f).ToList();
        if(cl.Count > 0) {
            cl.Add(m);
            ExecuteClustering(cl);
        }
    }

    public void TriggerClusterAt(Vector3 pos) {
        if (isGameOver) return;
        // Çarpışma anında yakındaki tüm taşları topla
        List<Magnet> cl = allMagnets.Where(x => x.isPlaced && Vector3.Distance(pos, x.transform.position) < clusterDistance * 1.5f).ToList();
        if(cl.Count > 1) ExecuteClustering(cl);
    }

    private void ExecuteClustering(List<Magnet> cl) {
        if(isSoundOn && audioSource && clusterSound) audioSource.PlayOneShot(clusterSound);
        foreach(var mag in cl) { mag.ChangeOwner(currentPlayer, stockColor); ReturnToStock(mag); }
        RepositionAllStocks();
    }

    public void ReturnToStock(Magnet m) { 
        m.isPlaced=false; m.col.isTrigger=true; m.SetStatic(true); 
        // Stoğa dönünce kendi takım rengine dön (Turuncu / Mavi)
        Color teamColor = (m.ownerIndex == 0) ? p1Color : p2Color;
        m.ChangeOwner(m.ownerIndex, teamColor);
    }

    public void RepositionAllStocks() {
        if (is3DMode) {
            // 3D'de mıknatıslar sadece sayı olarak var, masada görünmezler
            foreach(var m in allMagnets) {
                if (!m.isPlaced) m.gameObject.SetActive(false);
            }
            return;
        }

        for(int p=0; p<2; p++) {
            var mags = allMagnets.Where(x => x.ownerIndex==p && !x.isPlaced).ToList();
            int cap = Mathf.Max(magnetsPerPlayer / 2, 1); 
            for(int i=0; i<mags.Count; i++) {
                mags[i].gameObject.SetActive(true);
                float x = (i%cap - (cap-1)/2f)*1.45f;
                float z = (p==0)? -8.5f : 8.5f; 
                z += (i/cap) * 1.5f * ((p==0)? -1f : 1f);
                mags[i].transform.position = new Vector3(x, 0.5f, z);
                mags[i].transform.localScale = new Vector3(0.85f, 0.55f, 0.85f);
            }
        }
    }

    private void DetermineWinnerByMagnets() { isGameOver=true; ShowWinScreen("SÜRE BİTTİ!"); }
    private void CheckWin() {
        int c1 = allMagnets.Count(x => x.ownerIndex==0 && !x.isPlaced);
        int c2 = allMagnets.Count(x => x.ownerIndex==1 && !x.isPlaced);
        if(p1CountText) p1CountText.text = c1.ToString();
        if(p2CountText) p2CountText.text = c2.ToString();
        if(c1==0) { isGameOver=true; ShowWinScreen(p1Name+" KAZANDI!"); }
        else if(c2==0) { isGameOver=true; ShowWinScreen(p2Name+" KAZANDI!"); }
    }

    public void SwitchState(GameState s) {
        currentState = s;
        if(mainMenuPanel) mainMenuPanel.SetActive(s==GameState.MainMenu);
        if(modeSelectPanel) modeSelectPanel.SetActive(s==GameState.ModeSelect);
        if(customMatchPanel) customMatchPanel.SetActive(s==GameState.CustomMatch);
        if(rulesPanel) rulesPanel.SetActive(s==GameState.Rules);
        if(settingsPanel) settingsPanel.SetActive(s==GameState.Settings);
        if(matchmakingPanel) matchmakingPanel.SetActive(s==GameState.Matchmaking);
        if(coinFlipPanel) coinFlipPanel.SetActive(s==GameState.CoinFlip);
        if(winPanel) winPanel.SetActive(s==GameState.GameOver);
        
        if (s == GameState.Playing || s == GameState.CoinFlip || s == GameState.CustomMatch) UpdateCameraMode();
        
        foreach(var ui in gameplayUIElements) ui.SetActive(s==GameState.Playing);
        if(s==GameState.Playing) UpdateTurnUI();
    }

    private GameObject CreateMagnetTemplate() {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        obj.name = "MagnetTemplate";
        obj.transform.localScale = new Vector3(0.65f, 0.32f, 0.65f);
        obj.transform.rotation = Quaternion.Euler(90, 0, 0);
        
        DestroyImmediate(obj.GetComponent<CapsuleCollider>());
        var col = obj.AddComponent<CapsuleCollider>();
        col.radius = 0.5f; col.height = 2f; col.direction = 1;
        
        var rb = obj.AddComponent<Rigidbody>();
        rb.useGravity = false; rb.linearDamping = 10f; rb.angularDamping = 10f;
        
        var mScript = obj.AddComponent<Magnet>();
        mScript.meshRenderer = obj.GetComponent<MeshRenderer>();
        mScript.meshRenderer.material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        
        obj.SetActive(false); // Template olarak sakla
        return obj;
    }

    private void SpawnMagnets() {
        // Prefab yoksa koddan yarat
        if (magnetPrefab == null) magnetPrefab = CreateMagnetTemplate();
        
        for(int p=0; p<2; p++) {
            for(int i=0; i<magnetsPerPlayer; i++) {
                var mag = Instantiate(magnetPrefab).GetComponent<Magnet>();
                mag.gameObject.SetActive(true);
                mag.Setup(p, (p==0)?p1Color:p2Color);
                mag.transform.localScale = new Vector3(0.85f, 0.55f, 0.85f);
                allMagnets.Add(mag);
            }
        }
    }

    private void CreateUltraMinimalUI()
    {
        customButtons.Clear(); gameplayUIElements.Clear();
        GameObject cv = new GameObject("UICanvas");
        Canvas c = cv.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler cs = cv.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1080, 1920); // REFERANS ÇÖZÜNÜRLÜK EKLENDİ
        cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        cs.matchWidthOrHeight = 1f; // Dikey listeler için yüksekliğe odaklan
        cv.AddComponent<GraphicRaycaster>();
        CreateGameplayUI(cv.transform);

        // --- 1. ANA MENÜ (PREMIUM) ---
        mainMenuPanel = CreateSolidPanel(cv.transform, "Main", BgColor);
        
        // Ayarlar Butonu (Sağ üst köşe)
        GameObject settingsBtn = CreateGlassButton(mainMenuPanel.transform, "⚙", new Vector2(-60, -60), () => SwitchState(GameState.Settings), 100, 100, 50);
        RectTransform tRt = settingsBtn.GetComponent<RectTransform>(); tRt.anchorMin = tRt.anchorMax = tRt.pivot = Vector2.one;
        settingsBtn.GetComponent<Image>().color = new Color(1,1,1,0.05f);
        
        // LOGO: KLUSTER
        Text titleTxt = CreateElegantText(mainMenuPanel.transform, "<color=#FF7300>K</color>LUSTER", new Vector2(0, 320), 130, TextColor, 1000, 200, true, true);
        titleTxt.supportRichText = true;
        
        // SUBTITLE: MAGNET
        CreateElegantText(mainMenuPanel.transform, "M  A  G  N  E  T", new Vector2(0, 180), 36, new Color(p2Color.r, p2Color.g, p2Color.b, 0.7f), 1000, 80, true);
        
        // Turuncu Glow Line
        GameObject glowLine = CreateSolidPanel(mainMenuPanel.transform, "GlowLine", p1Color);
        RectTransform glRt = glowLine.GetComponent<RectTransform>();
        glRt.anchorMin = glRt.anchorMax = glRt.pivot = new Vector2(0.5f, 0.5f);
        glRt.anchoredPosition = new Vector2(0, 130); glRt.sizeDelta = new Vector2(200, 4);
        
        // OYUNA BAŞLA
        GameObject playBtn = CreateGlassButton(mainMenuPanel.transform, "▶   O Y U N A   B A Ş L A", new Vector2(0, -300), () => SwitchState(GameState.ModeSelect), 800, 150, 48);
        playBtn.GetComponent<Image>().color = p1Color;
        playBtn.transform.GetChild(0).GetComponent<Text>().color = Color.white;
        playBtn.GetComponent<Outline>().effectColor = new Color(1f, 0.6f, 0.1f, 0.3f);
        
        // KURALLAR
        GameObject rulesBtn = CreateGlassButton(mainMenuPanel.transform, "K U R A L L A R", new Vector2(0, -500), () => SwitchState(GameState.Rules), 400, 80, 30);
        rulesBtn.GetComponent<Image>().color = Color.clear;
        rulesBtn.GetComponent<Outline>().effectColor = Color.clear;
        rulesBtn.transform.GetChild(0).GetComponent<Text>().color = new Color(TextColor.r, TextColor.g, TextColor.b, 0.35f);

        // --- AYARLAR PANELİ ---
        settingsPanel = CreateSolidPanel(cv.transform, "Settings", BgColor);
        CreateElegantText(settingsPanel.transform, "⚙  AYARLAR", new Vector2(0, 700), 90, p1Color, 1000, 150, true);
        GameObject sLine = CreateSolidPanel(settingsPanel.transform, "SLine", p1Color);
        RectTransform slRt = sLine.GetComponent<RectTransform>();
        slRt.anchorMin = slRt.anchorMax = slRt.pivot = new Vector2(0.5f, 0.5f);
        slRt.anchoredPosition = new Vector2(0, 610); slRt.sizeDelta = new Vector2(180, 4);

        // Dark Mode Toggle
        GameObject darkCard = new GameObject("DarkCard"); darkCard.transform.SetParent(settingsPanel.transform);
        Image dcImg = darkCard.AddComponent<Image>(); dcImg.color = new Color(1,1,1,0.07f);
        RectTransform dcRt = darkCard.GetComponent<RectTransform>();
        dcRt.anchorMin = dcRt.anchorMax = dcRt.pivot = new Vector2(0.5f, 0.5f);
        dcRt.anchoredPosition = new Vector2(0, 400); dcRt.sizeDelta = new Vector2(900, 140);
        darkCard.AddComponent<Outline>().effectColor = new Color(1,1,1,0.06f);
        CreateElegantText(darkCard.transform, isDarkMode ? "🌙  KARANLIK MOD" : "☀  AYDINLIK MOD", new Vector2(-50, 0), 38, TextColor, 600, 100, true, false, TextAnchor.MiddleLeft);
        GameObject darkToggle = CreateGlassButton(darkCard.transform, isDarkMode ? "AÇIK" : "KAPALI", new Vector2(330, 0), () => ToggleTheme(), 200, 80, 28);
        darkToggle.GetComponent<Image>().color = isDarkMode ? p1Color : new Color(1,1,1,0.1f);
        darkToggle.transform.GetChild(0).GetComponent<Text>().color = isDarkMode ? Color.white : new Color(1,1,1,0.5f);

        // Sound Toggle
        GameObject soundCard = new GameObject("SoundCard"); soundCard.transform.SetParent(settingsPanel.transform);
        Image scImg = soundCard.AddComponent<Image>(); scImg.color = new Color(1,1,1,0.07f);
        RectTransform scRt = soundCard.GetComponent<RectTransform>();
        scRt.anchorMin = scRt.anchorMax = scRt.pivot = new Vector2(0.5f, 0.5f);
        scRt.anchoredPosition = new Vector2(0, 220); scRt.sizeDelta = new Vector2(900, 140);
        soundCard.AddComponent<Outline>().effectColor = new Color(1,1,1,0.06f);
        CreateElegantText(soundCard.transform, "🔊  SES EFEKTLERİ", new Vector2(-50, 0), 38, TextColor, 600, 100, true, false, TextAnchor.MiddleLeft);
        GameObject soundToggle = CreateGlassButton(soundCard.transform, isSoundOn ? "AÇIK" : "KAPALI", new Vector2(330, 0), () => { 
            isSoundOn = !isSoundOn; 
            if(ambientSource) ambientSource.mute = !isSoundOn;
            UpdateTheme(); SwitchState(GameState.Settings); 
        }, 200, 80, 28);
        soundToggle.GetComponent<Image>().color = isSoundOn ? p2Color : new Color(1,1,1,0.1f);
        soundToggle.transform.GetChild(0).GetComponent<Text>().color = isSoundOn ? Color.white : new Color(1,1,1,0.5f);

        // Müzik Toggle
        GameObject musicCard = new GameObject("MusicCard"); musicCard.transform.SetParent(settingsPanel.transform);
        Image mcImg = musicCard.AddComponent<Image>(); mcImg.color = new Color(1,1,1,0.07f);
        RectTransform mcRt = musicCard.GetComponent<RectTransform>();
        mcRt.anchorMin = mcRt.anchorMax = mcRt.pivot = new Vector2(0.5f, 0.5f);
        mcRt.anchoredPosition = new Vector2(0, 40); mcRt.sizeDelta = new Vector2(900, 140);
        musicCard.AddComponent<Outline>().effectColor = new Color(1,1,1,0.06f);
        CreateElegantText(musicCard.transform, "🎵  ARKA PLAN MÜZİĞİ", new Vector2(-50, 0), 38, TextColor, 600, 100, true, false, TextAnchor.MiddleLeft);
        bool isMusicOn = ambientSource != null && !ambientSource.mute;
        GameObject musicToggle = CreateGlassButton(musicCard.transform, isMusicOn ? "AÇIK" : "KAPALI", new Vector2(330, 0), () => { 
            if(ambientSource) ambientSource.mute = !ambientSource.mute;
            UpdateTheme(); SwitchState(GameState.Settings); 
        }, 200, 80, 28);
        musicToggle.GetComponent<Image>().color = isMusicOn ? new Color(0.6f, 0.3f, 1f) : new Color(1,1,1,0.1f);
        musicToggle.transform.GetChild(0).GetComponent<Text>().color = isMusicOn ? Color.white : new Color(1,1,1,0.5f);

        // Versiyon bilgisi
        CreateElegantText(settingsPanel.transform, "Kluster 3D  v1.0", new Vector2(0, -400), 24, new Color(1,1,1,0.2f), 400, 50, false);

        GameObject sBack = CreateGlassButton(settingsPanel.transform, "←  GERİ DÖN", new Vector2(0, -550), () => SwitchState(GameState.MainMenu), 400, 100, 32);
        sBack.GetComponent<Image>().color = new Color(0.95f, 0.94f, 0.92f, 1f);
        sBack.transform.GetChild(0).GetComponent<Text>().color = Color.black;

        // --- 2. MOD SEÇİMİ (KARTLAR) ---
        modeSelectPanel = CreateSolidPanel(cv.transform, "Mode", BgColor);
        CreateElegantText(modeSelectPanel.transform, "OYUN MODU", new Vector2(0, 650), 90, p1Color, 1000, 150, true);
        // Turuncu alt çizgi
        GameObject modeLine = CreateSolidPanel(modeSelectPanel.transform, "ModeLine", p1Color);
        RectTransform mlRt = modeLine.GetComponent<RectTransform>();
        mlRt.anchorMin = mlRt.anchorMax = mlRt.pivot = new Vector2(0.5f, 0.5f);
        mlRt.anchoredPosition = new Vector2(0, 560); mlRt.sizeDelta = new Vector2(250, 4);

        void CreateModeCard(string t, string sub, Vector2 pos, UnityEngine.Events.UnityAction act, bool disabled, Color accentColor) {
            GameObject card = new GameObject(t); card.transform.SetParent(modeSelectPanel.transform);
            Image img = card.AddComponent<Image>();
            img.color = disabled ? new Color(1,1,1,0.03f) : new Color(1,1,1,0.07f);
            RectTransform rt = card.GetComponent<RectTransform>(); 
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(900, 220);
            Outline cardOl = card.AddComponent<Outline>(); cardOl.effectColor = disabled ? Color.clear : new Color(accentColor.r, accentColor.g, accentColor.b, 0.15f); cardOl.effectDistance = new Vector2(2,2);
            // Sol kenar şerit
            GameObject strip = CreateSolidPanel(card.transform, "Strip", disabled ? new Color(1,1,1,0.1f) : accentColor);
            RectTransform sRt = strip.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0,0); sRt.anchorMax = new Vector2(0,1); sRt.pivot = new Vector2(0,0.5f);
            sRt.anchoredPosition = Vector2.zero; sRt.sizeDelta = new Vector2(6, 0);
            // Başlık ve açıklama
            CreateElegantText(card.transform, t, new Vector2(20, 30), 48, disabled ? new Color(1,1,1,0.2f) : TextColor, 750, 80, true, false, TextAnchor.MiddleLeft);
            CreateElegantText(card.transform, sub, new Vector2(20, -40), 28, disabled ? new Color(1,1,1,0.12f) : new Color(1,1,1,0.45f), 750, 60, false, false, TextAnchor.MiddleLeft);
            if(disabled) {
                // "YAKINDA" badge
                CreateElegantText(card.transform, "YAKINDA", new Vector2(340, 30), 22, new Color(1,1,1,0.3f), 200, 50, true);
            }
            if(!disabled) customButtons[rt] = act;
        }
        CreateModeCard("ÇEVRİMDIŞI OYNA", "Aynı cihazda iki oyuncu", new Vector2(0, 350), () => { isOnlineMode = false; SwitchState(GameState.CustomMatch); }, false, p1Color);
        CreateModeCard("RASTGELE EŞLEŞ", "Online eşleşme", new Vector2(0, 80), () => { isOnlineMode = true; SwitchState(GameState.CustomMatch); }, false, p2Color);
        
        GameObject backBtn = CreateGlassButton(modeSelectPanel.transform, "←  GERİ DÖN", new Vector2(0,-650), () => SwitchState(GameState.MainMenu), 400, 100, 32);
        backBtn.GetComponent<Image>().color = new Color(0.95f,0.94f,0.92f); backBtn.transform.GetChild(0).GetComponent<Text>().color = Color.black;

        // --- 3. ÖZEL OYUN (SETTINGS DASHBOARD) ---
        customMatchPanel = CreateSolidPanel(cv.transform, "Custom", BgColor);
        CreateElegantText(customMatchPanel.transform, isOnlineMode ? "ONLINE AYARLAR" : "YEREL AYARLAR", new Vector2(0, 780), 90, p1Color, 1000, 150, true);
        // Alt çizgi
        GameObject customLine = CreateSolidPanel(customMatchPanel.transform, "CustomLine", p1Color);
        RectTransform clRt = customLine.GetComponent<RectTransform>();
        clRt.anchorMin = clRt.anchorMax = clRt.pivot = new Vector2(0.5f, 0.5f);
        clRt.anchoredPosition = new Vector2(0, 690); clRt.sizeDelta = new Vector2(180, 4);

        void CreateSettingRow(string label, string[] options, Vector2 startPos, System.Action<int> onSelect, System.Func<int, bool> isSelected) {
            // Kategori Başlığı
            CreateElegantText(customMatchPanel.transform, label, startPos + new Vector2(0, 95), 26, new Color(1,1,1,0.4f), 900, 50, true);
            
            // Mevcut seçili olanı bul
            int cur = 0;
            for(int i=0; i<options.Length; i++) if(isSelected(i)) { cur = i; break; }

            // Sol Ok
            CreateGlassButton(customMatchPanel.transform, "<", startPos + new Vector2(-400, 0), () => {
                int next = (cur - 1 + options.Length) % options.Length;
                onSelect(next); UpdateTheme(); SwitchState(GameState.CustomMatch);
            }, 120, 110, 40).GetComponent<Image>().color = new Color(1,1,1,0.05f);

            // Seçim Alanı (Merkez)
            GameObject dRow = CreateGlassButton(customMatchPanel.transform, options[cur], startPos, null, 620, 110, 36);
            dRow.GetComponent<Image>().color = p1Color;
            dRow.transform.GetChild(0).GetComponent<Text>().color = Color.white;
            dRow.GetComponent<Outline>().effectColor = new Color(p1Color.r, p1Color.g, p1Color.b, 0.4f);

            // Sağ Ok
            CreateGlassButton(customMatchPanel.transform, ">", startPos + new Vector2(400, 0), () => {
                int next = (cur + 1) % options.Length;
                onSelect(next); UpdateTheme(); SwitchState(GameState.CustomMatch);
            }, 120, 110, 40).GetComponent<Image>().color = new Color(1,1,1,0.05f);
        }

        string[] shapes = { "ÇEMBER", "KARE", "ÜÇGEN", "ELİPS" };
        CreateSettingRow("SAHA ŞEKLİ", shapes, new Vector2(0, 500), 
            (i) => { currentShape = (BoardShape)i; UpdateBoard3D(); }, 
            (i) => (int)currentShape == i);

        string[] counts = { "12 TAŞ", "14 TAŞ", "16 TAŞ" };
        int[] countsVal = { 12, 14, 16 };
        CreateSettingRow("TAŞ SAYISI", counts, new Vector2(0, 280), 
            (i) => magnetsPerPlayer = countsVal[i], 
            (i) => magnetsPerPlayer == countsVal[i]);

        string[] sizes = { "KÜÇÜK", "ORTA", "BÜYÜK" };
        float[] sizeMults = { 0.75f, 1.0f, 1.35f };
        CreateSettingRow("SAHA BOYUTU", sizes, new Vector2(0, 60), 
            (i) => { currentSize = (BoardSize)i; boardSizeMultiplier = sizeMults[i]; UpdateBoard3D(); }, 
            (i) => (int)currentSize == i);

        string[] views = { "2D VİEW", "3D VİEW" };
        CreateSettingRow("GÖRÜNÜM", views, new Vector2(0, -160), 
            (i) => { is3DMode = (i == 1); }, 
            (i) => (is3DMode ? 1 : 0) == i);

        GameObject playBtnCustom = CreateGlassButton(customMatchPanel.transform, isOnlineMode ? "🚀  RAKİP ARA" : "⚡  OYUNA BAŞLA", new Vector2(0, -380), () => {
           if (isOnlineMode) {
               StartMatchmaking();
           } else {
               foreach(var m in allMagnets) if(m) Destroy(m.gameObject); allMagnets.Clear(); SpawnMagnets(); RepositionAllStocks(); StartCoinFlip();
           }
        }, 850, 140, 48);
        playBtnCustom.GetComponent<Image>().color = p1Color; 
        playBtnCustom.transform.GetChild(0).GetComponent<Text>().color = Color.white;
        playBtnCustom.GetComponent<Outline>().effectColor = new Color(p1Color.r, p1Color.g, p1Color.b, 0.4f);

        GameObject customBack = CreateGlassButton(customMatchPanel.transform, "←  GERİ DÖN", new Vector2(0, -560), () => SwitchState(GameState.MainMenu), 350, 90, 30);
        customBack.GetComponent<Image>().color = Color.clear; customBack.GetComponent<Outline>().effectColor = Color.clear;
        customBack.transform.GetChild(0).GetComponent<Text>().color = new Color(1,1,1,0.4f);

        // --- 4. KURALLAR (PREMIUM CARDS) ---
        rulesPanel = CreateSolidPanel(cv.transform, "Rules", new Color(BgColor.r, BgColor.g, BgColor.b, 0.98f));
        CreateElegantText(rulesPanel.transform, "KURALLAR", new Vector2(0, 780), 90, p1Color, 1000, 150, true);
        GameObject rulesLine = CreateSolidPanel(rulesPanel.transform, "RulesLine", p1Color);
        RectTransform rlRt = rulesLine.GetComponent<RectTransform>();
        rlRt.anchorMin = rlRt.anchorMax = rlRt.pivot = new Vector2(0.5f, 0.5f);
        rlRt.anchoredPosition = new Vector2(0, 690); rlRt.sizeDelta = new Vector2(180, 4);
        
        string[] ruleTxts = { 
            "Herkese seçilen sayıda <color=#FF7300><b>taş</b></color> verilir.", 
            "Her hamle için <color=#FF7300><b>20 saniye</b></color> süre vardır.", 
            "Birleşen tüm taşları <color=#FF7300><b>eli oynayan oyuncu</b></color> geri alır.", 
            "Maç süresi <color=#FF7300><b>5 dakika</b></color>dır.", 
            "<color=#FF7300><b>Sıfıra</b></color> ilk ulaşan oyunu kazanır!" 
        };

        for(int i=0; i<5; i++) {
            float y = 520 - (i * 215); 
            GameObject card = new GameObject("RuleCard"+i); card.transform.SetParent(rulesPanel.transform);
            Image cardImg = card.AddComponent<Image>(); 
            cardImg.color = new Color(0.09f, 0.11f, 0.16f, 1f);
            RectTransform cardRt = card.GetComponent<RectTransform>();
            cardRt.anchorMin = cardRt.anchorMax = cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.anchoredPosition = new Vector2(0, y); cardRt.sizeDelta = new Vector2(950, 175);
            Outline cardOl = card.AddComponent<Outline>(); cardOl.effectColor = new Color(p1Color.r, p1Color.g, p1Color.b, 0.08f); cardOl.effectDistance = new Vector2(1,1);
            
            // Numara dairesi (sol)
            GameObject numBg = CreateSolidPanel(card.transform, "NumBg", p1Color);
            RectTransform nbRt = numBg.GetComponent<RectTransform>();
            nbRt.anchorMin = nbRt.anchorMax = nbRt.pivot = new Vector2(0, 0.5f);
            nbRt.anchoredPosition = new Vector2(60, 0); nbRt.sizeDelta = new Vector2(70, 70);
            CreateElegantText(numBg.transform, (i+1).ToString(), Vector2.zero, 36, Color.white, 70, 70, true);
            
            // Kural metni (sağ)
            Text rText = CreateElegantText(card.transform, ruleTxts[i], new Vector2(100, 0), 32, Color.white, 700, 160, false, false, TextAnchor.MiddleLeft);
            rText.supportRichText = true;
        }

        GameObject rBack = CreateGlassButton(rulesPanel.transform, "←  GERİ DÖN", new Vector2(0, -620), () => SwitchState(GameState.MainMenu), 400, 100, 32);
        rBack.GetComponent<Image>().color = new Color(0.95f, 0.94f, 0.92f, 1f);
        rBack.transform.GetChild(0).GetComponent<Text>().color = Color.black;

        // --- 5. MATCHMAKING ---
        matchmakingPanel = CreateSolidPanel(cv.transform, "Matchmaking", BgColor);
        matchmakingText = CreateElegantText(matchmakingPanel.transform, "RAKİP ARANIYOR...", new Vector2(0, 50), 60, TextColor);
        CreateElegantText(matchmakingPanel.transform, "Lütfen bekleyin...", new Vector2(0, -100), 30, new Color(1,1,1,0.4f), 800, 80, false);
        
        // --- 6. COINFLIP / WIN ---
        coinFlipPanel = CreateSolidPanel(cv.transform, "Coin", Color.clear);
        coinFlipText = CreateElegantText(coinFlipPanel.transform, "...", new Vector2(0, 450), 80, TextColor);
        GameObject cImgGo = new GameObject("CoinImage"); cImgGo.transform.SetParent(coinFlipPanel.transform);
        coinImage = cImgGo.AddComponent<Image>(); coinImage.rectTransform.anchoredPosition = Vector2.zero; 
        coinImage.rectTransform.sizeDelta = new Vector2(400,400); coinImage.color = Color.clear;
        cImgGo.SetActive(false); 
        
        // Win Panel — Kazanan renginde vignette
        winPanel = CreateSolidPanel(cv.transform, "Win", new Color(0,0,0,0.92f));
        winText = CreateElegantText(winPanel.transform, "KAZANDI!", new Vector2(0, 150), 110, TextColor, 1000, 200, true, true);
        CreateElegantText(winPanel.transform, "Tekrar oynamak için ekrana dokun", new Vector2(0, -200), 28, new Color(1,1,1,0.4f), 800, 80, false);
        
        SwitchState(currentState); 
    }

    private void CreateGameplayUI(Transform cv) {
        // --- 1. TOP & BOTTOM TURN STRIPS (Akan Süre - Keep as is) ---
        GameObject tStrip = CreateSolidPanel(cv, "TopTurnStrip", Color.clear);
        RectTransform rtT = tStrip.GetComponent<RectTransform>();
        rtT.anchorMin = new Vector2(0,1); rtT.anchorMax = new Vector2(1,1); rtT.pivot = new Vector2(0,1);
        rtT.anchoredPosition = Vector2.zero; rtT.sizeDelta = new Vector2(0, 16);
        topTurnStrip = tStrip.GetComponent<Image>();

        GameObject bStrip = CreateSolidPanel(cv, "BottomTurnStrip", Color.clear);
        RectTransform rtB = bStrip.GetComponent<RectTransform>();
        rtB.anchorMin = new Vector2(0,0); rtB.anchorMax = new Vector2(1,0); rtB.pivot = new Vector2(0,0);
        rtB.anchoredPosition = Vector2.zero; rtB.sizeDelta = new Vector2(0, 16);
        bottomTurnStrip = bStrip.GetComponent<Image>();

        // --- 2. SIDE HEADER BAR (Left-Center, Rotated 90) ---
        GameObject header = CreateSolidPanel(cv, "Header", new Color(0,0,0,0.6f));
        RectTransform rtH = header.GetComponent<RectTransform>();
        rtH.anchorMin = rtH.anchorMax = rtH.pivot = new Vector2(0, 0.5f);
        // HUD'ı biraz aşağı kaydırarak merkezledik
        rtH.anchoredPosition = new Vector2(42, -250); rtH.sizeDelta = new Vector2(800, 100);
        rtH.localEulerAngles = new Vector3(0, 0, 90);

        // Skorlar ve Etiketler
        p1CountText = CreateElegantText(header.transform, "12", new Vector2(-300, 0), 80, p1Color, 150, 100, true);
        if(p1CountText) p1CountText.rectTransform.localEulerAngles = Vector3.zero;

        globalTimerText = CreateElegantText(header.transform, "05:00", Vector2.zero, 65, Color.white, 300, 100, true);
        if(globalTimerText) globalTimerText.rectTransform.localEulerAngles = Vector3.zero;

        p2CountText = CreateElegantText(header.transform, "12", new Vector2(300, 0), 80, p2Color, 150, 100, true);
        if(p2CountText) p2CountText.rectTransform.localEulerAngles = Vector3.zero;

        // Turn Label — Ayrı bir eleman olarak (header'ın dışında)
        GameObject siradaGo = new GameObject("SiradaLabel"); siradaGo.transform.SetParent(cv);
        RectTransform siradaRt = siradaGo.AddComponent<RectTransform>();
        siradaRt.anchorMin = new Vector2(0.5f, 0); siradaRt.anchorMax = new Vector2(0.5f, 0); siradaRt.pivot = new Vector2(0.5f, 0);
        siradaRt.anchoredPosition = new Vector2(0, 80); siradaRt.sizeDelta = new Vector2(600, 70);
        siradaLbl = siradaGo.AddComponent<Text>();
        siradaLbl.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if(siradaLbl.font == null) siradaLbl.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        siradaLbl.text = "OYUN BAŞLIYOR"; siradaLbl.fontSize = 45; siradaLbl.color = Color.white;
        siradaLbl.alignment = TextAnchor.MiddleCenter; siradaLbl.fontStyle = FontStyle.Bold;

        gameplayUIElements.Add(tStrip); gameplayUIElements.Add(bStrip); gameplayUIElements.Add(header); gameplayUIElements.Add(siradaGo);
    }
    private GameObject CreateSolidPanel(Transform p, string n, Color c) {
        GameObject go = new GameObject(n); go.transform.SetParent(p);
        Image img = go.AddComponent<Image>(); img.color = c;
        RectTransform rt = go.GetComponent<RectTransform>(); rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        return go;
    }

    private Text CreateElegantText(Transform p, string c, Vector2 pos, int s, Color col, float w=800, float h=150, bool b=true, bool sh=false, TextAnchor a=TextAnchor.MiddleCenter) {
        GameObject go = new GameObject("Text"); go.transform.SetParent(p);
        Text t = go.AddComponent<Text>(); 
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if(t.font == null) t.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        t.text = c; t.fontSize = s; t.color = col; t.alignment = a; t.supportRichText = true;
        t.horizontalOverflow = HorizontalWrapMode.Wrap; 
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.lineSpacing = 1.15f;
        if(b) t.fontStyle = FontStyle.Bold;
        if(sh) { Shadow sdw = go.AddComponent<Shadow>(); sdw.effectColor = new Color(0,0,0,0.6f); sdw.effectDistance = new Vector2(3,-3); }
        t.rectTransform.anchoredPosition = pos; t.rectTransform.sizeDelta = new Vector2(w, h);
        return t;
    }

    private GameObject CreateGlassButton(Transform p, string txt, Vector2 pos, UnityEngine.Events.UnityAction act, float w=600, float h=140, int f=55) {
        GameObject go = new GameObject("Btn"); go.transform.SetParent(p);
        Image img = go.AddComponent<Image>(); img.sprite = null; img.type = Image.Type.Sliced; 
        img.color = new Color(1,1,1,0.08f);
        RectTransform rt = go.GetComponent<RectTransform>(); rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(w, h);
        // Border glow
        Outline ol = go.AddComponent<Outline>(); ol.effectColor = new Color(1,1,1,0.06f); ol.effectDistance = new Vector2(2,2);
        CreateElegantText(go.transform, txt, Vector2.zero, f, TextColor, w, h);
        customButtons[rt] = act; return go;
    }

    private void StartCoinFlip() { 
        currentPlayer = Random.Range(0, 2); eggHoldTime = 0; isHoldingEgg = false;
        SwitchState(GameState.CoinFlip); StartCoroutine(EggCrackRoutine());
    }

    private IEnumerator EggCrackRoutine() {
        if (Camera.main != null) {
            Camera.main.orthographic = false;
            Camera.main.fieldOfView = 30f;
            Camera.main.transform.position = new Vector3(0, 7f, -10f);
            Camera.main.transform.rotation = Quaternion.Euler(35f, 0, 0);
        }

        if(isSoundOn && audioSource) audioSource.PlayOneShot(GenerateLetsPlay());

        coinFlipText.text = "BAŞLAMAK İÇİN\nBASILI TUT!";
        coinFlipText.color = TextColor;

        currentEgg = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        currentEgg.name = "RealEgg";
        currentEgg.transform.position = new Vector3(0, 1.0f, -1.5f);
        currentEgg.transform.localScale = new Vector3(2.1f, 2.8f, 2.1f);
        
        Material m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", new Color(0.96f, 0.94f, 0.90f));
        m.SetFloat("_Smoothness", 0.7f);
        currentEgg.GetComponent<MeshRenderer>().material = m;

        float targetHold = 2f; 
        AudioClip crackSfx = GenerateEggCrackSound();

        while (eggHoldTime < targetHold) {
            float progress = eggHoldTime / targetHold;
            if (isHoldingEgg) {
                eggHoldTime += Time.deltaTime;
                float spinSpeed = progress * 800f + 50f;
                currentEgg.transform.Rotate(0, spinSpeed * Time.deltaTime, 0, Space.World);
                float shake = progress * 0.12f;
                float tilt = Mathf.Sin(Time.time * 20f) * progress * 10f;
                currentEgg.transform.position = new Vector3(Random.Range(-shake, shake), 1.0f + Random.Range(-shake, shake), -1.5f + Random.Range(-shake, shake));
                currentEgg.transform.localScale = new Vector3(2.1f + progress * 0.4f, 2.8f - progress * 0.15f, 2.1f + progress * 0.4f);
                m.SetColor("_BaseColor", Color.Lerp(new Color(0.96f, 0.94f, 0.90f), Color.gray, progress));
                if (Random.value < 0.08f && isSoundOn) audioSource.PlayOneShot(crackSfx, 0.5f);
            } else {
                eggHoldTime = Mathf.Max(0, eggHoldTime - Time.deltaTime);
                currentEgg.transform.position = Vector3.Lerp(currentEgg.transform.position, new Vector3(0, 1.0f, -1.5f), Time.deltaTime * 5f);
                currentEgg.transform.localScale = Vector3.Lerp(currentEgg.transform.localScale, new Vector3(2.1f, 2.8f, 2.1f), Time.deltaTime * 5f);
            }
            yield return null;
        }

        if(isSoundOn) audioSource.PlayOneShot(crackSfx, 1.4f);
        StartCoroutine(CameraShakeRoutine(0.5f, 0.8f));

        for(int i=0; i<30; i++) {
            GameObject shard = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shard.transform.position = currentEgg.transform.position + Random.insideUnitSphere * 0.5f;
            shard.transform.localScale = Vector3.one * Random.Range(0.12f, 0.42f);
            shard.AddComponent<Rigidbody>().AddExplosionForce(800f, currentEgg.transform.position, 8f);
            shard.GetComponent<MeshRenderer>().material = m;
            Destroy(shard.GetComponent<Collider>()); Destroy(shard, 2.0f);
        }

        GameObject burst = new GameObject("Burst"); burst.transform.position = currentEgg.transform.position;
        Light l = burst.AddComponent<Light>(); l.color = (currentPlayer == 0) ? p1Color : p2Color; l.intensity = 150f; l.range = 50f;

        GameObject mRev = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        mRev.transform.position = currentEgg.transform.position; mRev.transform.localScale = new Vector3(1.1f, 0.45f, 1.1f);
        mRev.transform.rotation = Quaternion.Euler(90, 0, 0);
        Material mMat = new Material(Shader.Find("Universal Render Pipeline/Unlit")); mMat.color = l.color;
        mRev.GetComponent<MeshRenderer>().material = mMat; Destroy(mRev.GetComponent<Collider>());

        Destroy(currentEgg);
        coinFlipText.text = (currentPlayer == 0 ? p1Name : p2Name) + " BAŞLIYOR!";
        coinFlipText.color = mMat.color;
        
        float fadeT = 0;
        Vector3 startCamPos = Camera.main.transform.position;
        Quaternion startCamRot = Camera.main.transform.rotation;
        
        while(fadeT < 3.0f) {
            fadeT += Time.deltaTime;
            float p = fadeT / 3.0f;
            mRev.transform.position += (Vector3.up * 4.5f + Vector3.back * 2.5f) * Time.deltaTime;
            mRev.transform.Rotate(450f * Time.deltaTime, 200f * Time.deltaTime, 150f * Time.deltaTime);
            l.intensity = Mathf.Lerp(150f, 0, p);
            
            if (p > 0.4f) {
                float cp = (p - 0.4f) * 1.66f;
                Vector3 targetCamPos = is3DMode ? new Vector3(0, 18f, -15f) : new Vector3(0, 20f, -8f);
                Quaternion targetCamRot = Quaternion.Euler(is3DMode ? 52f : 68f, 0, 0);
                Camera.main.transform.position = Vector3.Lerp(startCamPos, targetCamPos, cp);
                Camera.main.transform.rotation = Quaternion.Lerp(startCamRot, targetCamRot, cp);
            }
            yield return null;
        }
        Destroy(burst); Destroy(mRev);
        SwitchState(GameState.Playing);
    }

    private AudioClip GenerateLetsPlay() {
        int sr = 44100; float[] d = new float[sr];
        float[] notes = { 392.00f, 523.25f, 659.25f };
        for (int i = 0; i < sr; i++) {
            float t = (float)i / sr; int n = (int)(t * 6); if(n >= 3) continue;
            d[i] = Mathf.Sin(2f * Mathf.PI * notes[n] * t) * 0.4f * Mathf.Exp(-(t % 0.16f) * 12f);
        }
        AudioClip c = AudioClip.Create("LetsPlay", sr, 1, sr, false); c.SetData(d, 0); return c;
    }

    private AudioClip GenerateEggCrackSound() {
        int sr = 44100; int len = sr / 2; float[] d = new float[len];
        for (int i = 0; i < len; i++) {
            float t = (float)i / sr;
            d[i] = ((Random.value * 2f - 1f) * 0.3f + Mathf.Sin(2f * Mathf.PI * 40f * t) * 0.2f) * Mathf.Exp(-t * 12f);
        }
        AudioClip c = AudioClip.Create("EggCrack", len, 1, sr, false); c.SetData(d, 0); return c;
    }

    private void UpdateCameraMode() {
        if (Camera.main == null) return;
        if (is3DMode) {
            Camera.main.orthographic = false;
            Camera.main.fieldOfView = 45f;
            Camera.main.transform.position = new Vector3(0, 18f, -15f);
            Camera.main.transform.rotation = Quaternion.Euler(52f, 0, 0);
        } else {
            Camera.main.orthographic = true;
            Camera.main.orthographicSize = 13.0f;
            Camera.main.transform.position = new Vector3(0, 20f, -8f);
            Camera.main.transform.rotation = Quaternion.Euler(68f, 0, 0); 
        }
    }

    private void StartMatchmaking() {
        SwitchState(GameState.Matchmaking);
        StartCoroutine(MatchmakingRoutine());
    }

    private IEnumerator MatchmakingRoutine() {
        string[] dots = { ".", "..", "...", "" };
        float t = 0;
        float duration = Random.Range(2.5f, 4.0f);
        while (t < duration) {
            matchmakingText.text = "RAKİP ARANIYOR" + dots[(int)(Time.time * 4) % 4];
            t += Time.deltaTime;
            yield return null;
        }
        matchmakingText.text = "RAKİP BULUNDU!";
        yield return new WaitForSeconds(0.4f);
        
        // Kullanıcı ayarlarını koruyoruz (Artık sabit değil)
        UpdateBoard3D();
        
        foreach(var m in allMagnets) if(m) Destroy(m.gameObject); 
        allMagnets.Clear(); 
        SpawnMagnets(); 
        RepositionAllStocks(); 
        StartCoinFlip();
    }
    private void UpdateTurnUI() { 
        if (turnAnim != null) StopCoroutine(turnAnim);
        turnAnim = StartCoroutine(TurnAnimRoutine());
        
        Color turnC = (currentPlayer == 0) ? p1Color : p2Color;
        if (siradaLbl) {
            siradaLbl.text = (currentPlayer == 0 ? p1Name : p2Name) + " SIRASI";
            siradaLbl.color = turnC;
        }

        if(boardLR) { Color c = turnC * 4.0f; c.a = 1f; boardLR.startColor = boardLR.endColor = c; }
        GameObject alObj = GameObject.Find("ArenaGlow");
        if(alObj) { Light al = alObj.GetComponent<Light>(); if(al) al.color = turnC; }
    }

    private IEnumerator TurnAnimRoutine() {
        float t = 0;
        Color targetC = (currentPlayer == 0 ? p1Color : p2Color);
        while(t < 0.5f) {
            t += Time.deltaTime; float f = t/0.5f;
            if(topTurnStrip) topTurnStrip.color = Color.Lerp(topTurnStrip.color, targetC, f);
            if(bottomTurnStrip) bottomTurnStrip.color = Color.Lerp(bottomTurnStrip.color, targetC, f);
            
            // 3D modda şeritleri daha belirgin yap
            if (is3DMode) {
                float height = Mathf.Lerp(16, 60, f);
                if(topTurnStrip) topTurnStrip.rectTransform.sizeDelta = new Vector2(0, height);
                if(bottomTurnStrip) bottomTurnStrip.rectTransform.sizeDelta = new Vector2(0, height);
            } else {
                if(topTurnStrip) topTurnStrip.rectTransform.sizeDelta = new Vector2(0, 16);
                if(bottomTurnStrip) bottomTurnStrip.rectTransform.sizeDelta = new Vector2(0, 16);
            }
            
            yield return null;
        }
    }
    private IEnumerator CameraShakeRoutine(float dur, float mag) {
        Vector3 startP = Camera.main.transform.position;
        float t = 0;
        while(t < dur) {
            t += Time.deltaTime;
            Camera.main.transform.position = startP + Random.insideUnitSphere * mag;
            yield return null;
        }
        Camera.main.transform.position = startP;
    }

    private void UpdateTimersUI() { 
        if(globalTimerText) { int m = Mathf.FloorToInt(globalTimer/60f); int sc = Mathf.FloorToInt(globalTimer%60f); globalTimerText.text = string.Format("{0:00}:{1:00}", m, sc); } 
        float ratio = turnTimer / 20f;
        if(topTurnStrip) topTurnStrip.rectTransform.localScale = new Vector3(ratio, 1, 1);
        if(bottomTurnStrip) bottomTurnStrip.rectTransform.localScale = new Vector3(ratio, 1, 1);
    }
    private void ShowWinScreen(string m) { 
        winText.text = m; 
        SwitchState(GameState.GameOver); 
        StartCoroutine(ConfettiRoutine());
    }
    
    private IEnumerator ConfettiRoutine() {
        List<GameObject> confetti = new List<GameObject>();
        Color[] colors = { p1Color, p2Color, Color.white, new Color(1f,0.85f,0f), new Color(0.2f,1f,0.4f) };
        
        for(int i=0; i<40; i++) {
            GameObject c = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(c.GetComponent<Collider>());
            c.transform.position = new Vector3(Random.Range(-8f,8f), Random.Range(18f,28f), Random.Range(-10f,2f));
            c.transform.localScale = new Vector3(Random.Range(0.2f,0.5f), Random.Range(0.05f,0.15f), Random.Range(0.2f,0.5f));
            c.transform.rotation = Random.rotation;
            Material cm = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            cm.color = colors[Random.Range(0, colors.Length)];
            cm.EnableKeyword("_EMISSION"); cm.SetColor("_EmissionColor", cm.color * 1.5f);
            c.GetComponent<MeshRenderer>().material = cm;
            confetti.Add(c);
        }
        
        float t = 0;
        while(t < 5f) {
            t += Time.deltaTime;
            foreach(var c in confetti) {
                if(c == null) continue;
                c.transform.position += new Vector3(Mathf.Sin(Time.time*3f + c.GetHashCode())*0.02f, -3f * Time.deltaTime, 0);
                c.transform.Rotate(Random.Range(50f,150f)*Time.deltaTime, Random.Range(50f,150f)*Time.deltaTime, 0);
            }
            yield return null;
        }
        foreach(var c in confetti) if(c) Destroy(c);
    }
    
    public int GetCurrentPlayer() => currentPlayer;
    public bool IsGameActive() => currentState == GameState.Playing;
}
