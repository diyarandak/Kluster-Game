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
public enum BoardShape { Circle, Ellipse, Square, Triangle, Star } // Diamond Kaldırıldı
public enum BoardSize { Small, Normal, Large }

public class GameManager : MonoBehaviour
{
    public float clusterDistance = 2.025f; 
    public int magnetsPerPlayer = 12;
    public BoardShape currentShape = BoardShape.Circle;
    public BoardSize currentSize = BoardSize.Normal;

    public Transform boardCenter;
    public GameObject magnetPrefab;

    public Color p1Color; 
    public Color p2Color; 

    private RectTransform hoveredBtn = null;
    private Color originalOutlineCol;

    public string p1Name = "TURUNCU";
    public string p2Name = "MAVİ";
    public GameState currentState = GameState.MainMenu;
    public bool isDarkMode = true;
    private bool isOnlineMode = false;
    private bool is3DMode = false;

    private List<Magnet> allMagnets = new List<Magnet>();
    private int currentPlayer = 0; 
    private bool isGameOver = false;

    private struct EnvTheme {
        public string name;
        public Color bgColor;
        public Color inStart;
        public Color inEnd;
        public Color lineCol;
    }
    private EnvTheme[] envThemes = new EnvTheme[] {
        new EnvTheme { name = "NEON VOID", bgColor = new Color(0.05f, 0.02f, 0.12f), inStart = new Color(0.15f, 0.05f, 0.35f), inEnd = new Color(0.04f, 0, 0.1f), lineCol = new Color(0.0f, 1.0f, 1.0f) }, 
        new EnvTheme { name = "VOLCANIC", bgColor = new Color(0.18f, 0.04f, 0.02f), inStart = new Color(0.45f, 0.1f, 0.05f), inEnd = new Color(0.15f, 0.02f, 0), lineCol = new Color(1.0f, 0.45f, 0.1f) }, 
        new EnvTheme { name = "DEEP OCEAN", bgColor = new Color(0.02f, 0.08f, 0.18f), inStart = new Color(0.05f, 0.25f, 0.55f), inEnd = new Color(0.02f, 0.08f, 0.2f), lineCol = new Color(0.0f, 0.9f, 1.0f) }, 
        new EnvTheme { name = "TOXIC GRID", bgColor = new Color(0.08f, 0.12f, 0.08f), inStart = new Color(0.2f, 0.45f, 0.2f), inEnd = new Color(0.05f, 0.12f, 0.05f), lineCol = new Color(0.7f, 1.0f, 0.2f) }, 
        new EnvTheme { name = "SYNTH WAVE", bgColor = new Color(0.12f, 0.04f, 0.22f), inStart = new Color(0.45f, 0.1f, 0.55f), inEnd = new Color(0.15f, 0.05f, 0.25f), lineCol = new Color(1.0f, 0.2f, 0.9f) }, 
        new EnvTheme { name = "FROST BITE", bgColor = new Color(0.08f, 0.15f, 0.25f), inStart = new Color(0.35f, 0.55f, 0.75f), inEnd = new Color(0.1f, 0.2f, 0.35f), lineCol = new Color(0.5f, 1.0f, 1.0f) }, 
        new EnvTheme { name = "EMERALD", bgColor = new Color(0.04f, 0.15f, 0.08f), inStart = new Color(0.1f, 0.45f, 0.25f), inEnd = new Color(0.04f, 0.15f, 0.1f), lineCol = new Color(0.2f, 1.0f, 0.5f) }, 
        new EnvTheme { name = "SOLARIS", bgColor = new Color(0.18f, 0.12f, 0.04f), inStart = new Color(0.55f, 0.35f, 0.1f), inEnd = new Color(0.22f, 0.12f, 0.04f), lineCol = new Color(1.0f, 0.85f, 0.15f) }, 
        new EnvTheme { name = "COBALT", bgColor = new Color(0.04f, 0.08f, 0.22f), inStart = new Color(0.2f, 0.35f, 0.85f), inEnd = new Color(0.05f, 0.1f, 0.35f), lineCol = new Color(0.4f, 0.7f, 1.0f) }, 
        new EnvTheme { name = "MONOCHROME", bgColor = new Color(0.12f, 0.12f, 0.15f), inStart = new Color(0.35f, 0.35f, 0.35f), inEnd = new Color(0.15f, 0.15f, 0.2f), lineCol = new Color(0.9f, 0.9f, 1.0f) }
    };
    private int currentEnvThemeIndex = 0;

    private Color BgColor => isDarkMode ? envThemes[currentEnvThemeIndex].bgColor : new Color(0.97f, 0.98f, 1.0f);
    private Color TextColor => isDarkMode ? new Color(0.98f, 0.98f, 0.98f, 1f) : new Color(0.01f, 0.03f, 0.08f, 1f);
    private Color TopBarColor => isDarkMode ? new Color(0.15f, 0.06f, 0.25f, 1f) : new Color(0.88f, 0.92f, 0.96f, 1f);
    private Color CapsuleColor => isDarkMode ? new Color(1f, 1f, 1f, 0.035f) : new Color(1f, 1f, 1f, 0.92f);
    
    private float globalTimer = 150f; 
    private float turnTimer = 20f;
    private Coroutine boardBoundaryAnim;

    private GameObject mainMenuPanel, modeSelectPanel, customMatchPanel, rulesPanel, settingsPanel, matchmakingPanel, coinFlipPanel, winPanel, quitMatchButton;
    private GameObject currentEgg;
    private bool isHoldingEgg;
    private float eggHoldTime;
    private Text matchmakingText;
    private List<GameObject> gameplayUIElements = new List<GameObject>();
    private bool isSoundOn = true;
    private AudioSource ambientSource;

    private Text siradaLbl, turnTimerText, sureLbl, globalTimerText, p1CountText, p2CountText, winText, coinFlipText;
    private Image topTurnStrip, bottomTurnStrip;
    private Image coinImage;
    private Dictionary<RectTransform, UnityEngine.Events.UnityAction> customButtons = new Dictionary<RectTransform, UnityEngine.Events.UnityAction>();
    private LineRenderer boardLR;
    private Coroutine turnAnim;
    private AudioSource audioSource;
    private GameObject p1Launcher, p2Launcher;
    private AudioClip placeSound;
    private AudioClip clusterSound;
    private AudioClip clickSound;
    private AudioClip winSound;
    private Color stockColor = new Color(1.0f, 0.45f, 0.0f);
    private Color placedColor = new Color(0.1f, 0.9f, 1.0f); 
    private float p1OrderZ, p2OrderZ; 

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoBoot() {
        if (UnityEngine.Object.FindAnyObjectByType<GameManager>() == null) {
            GameObject go = new GameObject("GameManager (Auto)");
            go.AddComponent<GameManager>();
            Debug.Log("🚀 Kluster 3D: Sahne otomatik olarak inşa edildi!");
        }

        // --- ANDROID DOKUNMATİK FIX: EventSystem Kontrolü ---
        if (UnityEngine.Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() == null) {
            GameObject esGo = new GameObject("EventSystem (Auto)");
            esGo.AddComponent<UnityEngine.EventSystems.EventSystem>();
            // Yeni Input System için gerekli UI modülü
            esGo.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            Debug.Log("📱 Kluster 3D: Dokunmatik sistem aktif edildi!");
        }
    }

    private void Start()
    {
        // VIBRANT FUN ARCADE COLORS (Neon Orange & Cyber Cyan)
        p1Color = new Color(1.0f, 0.45f, 0.0f);    // Turuncuya Dönüş
        p2Color = new Color(0.0f, 0.95f, 1.0f);    // Cyber Cyan (Parlak Açık Mavi)

        audioSource = gameObject.AddComponent<AudioSource>();
        placeSound = GeneratePlaceSound();
        clusterSound = GenerateClusterSound();
        clickSound = GenerateClickSound();
        winSound = GenerateWinSound();

        currentEnvThemeIndex = 0; // Default: CYBER VOID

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
        int sr = 44100; int len = sr / 8; float[] d = new float[len];
        for (int i = 0; i < len; i++) {
            float t = (float)i / sr;
            // Yumuşak, robotik tatlı bir baloncuk "bloop" efekti
            float freq = 300f + Mathf.Sin(t * 100f) * 150f; 
            float v = Mathf.Sin(2f * Mathf.PI * freq * t);
            d[i] = v * 0.3f * Mathf.Exp(-t * 25f);
        }
        AudioClip c = AudioClip.Create("Place", len, 1, sr, false); c.SetData(d, 0); return c;
    }

    private AudioClip GenerateClusterSound() {
        int sr = 44100; int len = (int)(sr * 0.8f); float[] d = new float[len];
        for (int i = 0; i < len; i++) {
            float t = (float)i / sr;
            // Titreşen, su altı robotu gibi "bloop-bloop-bloop" baloncuk sesleri
            float bubbleT = (t * 10f) % 1f; // Saniyede 10 baloncuk
            float volumeEnv = Mathf.Clamp01(1f - bubbleT) * Mathf.Exp(-t * 2.5f); 
            float freq = Mathf.Lerp(150f, 800f, bubbleT); 
            float v = Mathf.Sin(2f * Mathf.PI * freq * t);
            d[i] = v * volumeEnv * 0.35f;
        }
        AudioClip c = AudioClip.Create("Cluster", len, 1, sr, false); c.SetData(d, 0); return c;
    }

    private AudioClip GenerateClickSound() {
        int sr = 44100; int len = sr / 50; float[] d = new float[len];
        for (int i = 0; i < len; i++) {
            float t = (float)i / sr;
            float freq = Mathf.Lerp(400f, 200f, t / (len/(float)sr)); // Soft thick tick 
            d[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.2f * Mathf.Exp(-t * 120f);
        }
        AudioClip c = AudioClip.Create("Click", len, 1, sr, false); c.SetData(d, 0); return c;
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
        
        SetupLighting();
        
        // --- MASA, ZEMİN VE BACKDROP (ATMOSPHERIC OVERHAUL) ---
        if(GameObject.Find("GameTable") == null) {
            GameObject table = GameObject.CreatePrimitive(PrimitiveType.Cube);
            table.name = "GameTable";
            table.transform.position = new Vector3(0, -0.4f, 0);
            table.transform.localScale = new Vector3(18f, 0.5f, 15f);
            
            Material tableMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            tableMat.SetColor("_BaseColor", BgColor * 1.55f);
            table.GetComponent<MeshRenderer>().material = tableMat;
            table.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            table.GetComponent<MeshRenderer>().receiveShadows = false;
            Destroy(table.GetComponent<Collider>());
        }
        
        if(GameObject.Find("Floor") == null) {
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Quad);
            floor.name = "Floor"; floor.transform.position = new Vector3(0, -4.5f, 0);
            floor.transform.rotation = Quaternion.Euler(90, 0, 0); floor.transform.localScale = new Vector3(80, 80, 1);
            
            Material floorMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            floorMat.mainTexture = CreateAtmosphericTexture();
            floorMat.SetColor("_BaseColor", BgColor * 0.75f);
            floor.GetComponent<MeshRenderer>().material = floorMat;
            Destroy(floor.GetComponent<Collider>());
        }

        if(GameObject.Find("Backdrop") == null) {
            GameObject backdrop = GameObject.CreatePrimitive(PrimitiveType.Quad);
            backdrop.name = "Backdrop";
            backdrop.transform.position = new Vector3(0, -30f, 0); // Altta, çok derinde
            backdrop.transform.localScale = new Vector3(300f, 300f, 1f);
            backdrop.transform.rotation = Quaternion.Euler(90, 0, 0);
            Destroy(backdrop.GetComponent<Collider>());
        }

        // --- PREMİUM ATMOSFER: Yıldıztozu ve Parçacıklar ---
        if(GameObject.Find("StardustParent") == null) {
            GameObject p = new GameObject("StardustParent");
            for(int i=0; i<100; i++) {
                GameObject s = GameObject.CreatePrimitive(PrimitiveType.Cube);
                s.name = "Stardust"; s.transform.SetParent(p.transform);
                s.transform.position = new Vector3(Random.Range(-50f,50f), Random.Range(-25f,10f), Random.Range(-50f,50f));
                s.transform.localScale = Vector3.one * Random.Range(0.05f, 0.25f);
                Destroy(s.GetComponent<Collider>());
            }
        }

        // --- FIRLATICILAR VE MOD AYARLARI ---
        if(p1Launcher == null) p1Launcher = CreateLauncher(0);
        if(p2Launcher == null) p2Launcher = CreateLauncher(1);

        UpdateFieldVisuals();

        // 3D Konsistensi: SİMETRİK ÜSTTEN (TOP-DOWN) BAKIŞ AÇISI (Hafif Açılı)
        float bZPos = (boardCenter != null) ? boardCenter.position.z : 0f;
        Camera.main.transform.position = new Vector3(0, 32f, -6f);
        Camera.main.transform.rotation = Quaternion.Euler(80f, 0, 0);
        Camera.main.fieldOfView = 55f;
        
        // --- ARCADE REVERSE LAYOUT (Stok -> Fırlatıcı -> Saha) ---
        p1OrderZ = bZPos - 15.0f; // En dıştaki mıknatıs sırası (1920p için hizalı)
        p2OrderZ = bZPos + 15.0f; 
        float launcherZ = 10.2f; // Fırlatıcı sahaya daha yakın (Dengeli)

        if(p1Launcher) p1Launcher.transform.position = new Vector3(0, 0.7f, bZPos - launcherZ);
        if(p2Launcher) p2Launcher.transform.position = new Vector3(0, 0.7f, bZPos + launcherZ);
    }

    private void SetupLighting() {
        GameObject lightObj = GameObject.Find("KlusterLight");
        if(lightObj == null) {
            lightObj = new GameObject("KlusterLight");
            Light l = lightObj.AddComponent<Light>();
            l.type = LightType.Directional;
            l.intensity = 1.6f;
            l.shadows = LightShadows.Soft;
            l.shadowStrength = 0.85f;
            lightObj.transform.rotation = Quaternion.Euler(50, -30, 0);
        }
        
        GameObject l2 = GameObject.Find("KlusterFill");
        if(l2 == null) {
            l2 = new GameObject("KlusterFill");
            Light fl = l2.AddComponent<Light>(); fl.type = LightType.Point;
            fl.intensity = 1.8f; fl.range = 50; fl.color = new Color(0.85f, 0.9f, 1f);
            l2.transform.position = new Vector3(0, 15, -5);
        }
        
        GameObject rimObj = GameObject.Find("KlusterRim");
        if(rimObj == null) {
            rimObj = new GameObject("KlusterRim");
            Light rl = rimObj.AddComponent<Light>(); rl.type = LightType.Spot;
            rl.intensity = 2.5f; rl.range = 40; rl.spotAngle = 90;
            rl.color = new Color(0.5f, 0.6f, 0.9f);
            rimObj.transform.position = new Vector3(0, 8, 10);
            rimObj.transform.rotation = Quaternion.Euler(35, 180, 0);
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
            else if (turnTimer <= 0) ApplyTurnPenalty();
            UpdateTimersUI();

            if (is3DMode && !isDropping && Pointer.current != null && Pointer.current.press.wasPressedThisFrame) {
                Ray ray = Camera.main.ScreenPointToRay(Pointer.current.position.ReadValue());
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
            if (Pointer.current != null && Pointer.current.press.isPressed) {
                isHoldingEgg = true;
            } else {
                isHoldingEgg = false;
            }
        }

        if (Pointer.current != null) {
            Vector2 mPos = Pointer.current.position.ReadValue();
            RectTransform newHover = null;
            foreach(var kvp in customButtons) {
                if(kvp.Key && kvp.Key.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(kvp.Key, mPos, null)) {
                    newHover = kvp.Key; break;
                }
            }

            if(newHover != hoveredBtn) {
                if(hoveredBtn) {
                    Outline o = hoveredBtn.GetComponent<Outline>();
                    if(o) o.effectColor = originalOutlineCol;
                }
                hoveredBtn = newHover;
                if(hoveredBtn) {
                    Outline o = hoveredBtn.GetComponent<Outline>();
                    if(o) { originalOutlineCol = o.effectColor; o.effectColor = Color.white; }
                }
            }
        }

        if (Pointer.current != null && Pointer.current.press.wasPressedThisFrame)
        {
            if (hoveredBtn != null) {
                if (customButtons.TryGetValue(hoveredBtn, out var act)) act.Invoke();
            }
        }
    }

    private void ApplyTurnPenalty() {
        if (isGameOver || currentState != GameState.Playing) return;
        
        int currentCount = allMagnets.Count(x => x.ownerIndex == currentPlayer && !x.isPlaced);
        Color playerCol = (currentPlayer == 0) ? p1Color : p2Color;

        // --- 24 TAŞ SINIRI VE CEZA EKLEME (+2 KURALI) ---
        int penaltyToAdd = Math.Min(2, 24 - currentCount);
        for(int i=0; i<penaltyToAdd; i++) {
            GameObject mGo = Instantiate(magnetPrefab);
            Magnet m = mGo.GetComponent<Magnet>();
            m.Setup(currentPlayer, playerCol);
            m.isPlaced = false;
            mGo.name = "PenaltyMagnet_" + currentPlayer + "_" + (currentCount + i);
            allMagnets.Add(m);
            currentCount++;
        }
        
        ShowPenaltyUI(currentPlayer);
        StartCoroutine(FlashPenaltyUI(currentPlayer, currentCount));

        currentPlayer = (currentPlayer == 0) ? 1 : 0;
        turnTimer = 20f;
        UpdateTurnUI();
        RepositionAllStocks();
        if(isSoundOn && audioSource && clusterSound) audioSource.PlayOneShot(clusterSound, 0.6f);
    }

    private IEnumerator FlashPenaltyUI(int pIdx, int count) {
        Text t = (pIdx == 0) ? p1CountText : p2CountText;
        Color original = (pIdx == 0) ? p1Color : p2Color;
        if (t) {
            t.text = count.ToString();
            t.color = Color.red;
            t.fontStyle = FontStyle.Bold;
            yield return new WaitForSeconds(1.5f);
            t.color = original;
            t.fontStyle = FontStyle.Normal;
        }
    }

    private bool hasPlayedIntro = false;
    private IEnumerator AnimateIntroTitle(List<RectTransform> letters, float[] targetsX) {
        if (letters == null || letters.Count < 7) yield break;
        
        if (hasPlayedIntro) {
            for(int i=0; i<7; i++) {
                if (letters[i] != null) letters[i].anchoredPosition = new Vector2(targetsX[i], 320);
            }
            yield break;
        }

        RectTransform K = letters[0];
        if (K == null) yield break;
        
        // 1. Initial State: L U S T E R yerlerinde, K harfi R'nin hemen sağında başlar.
        for(int i=1; i<7; i++) {
            if (letters[i] != null) letters[i].anchoredPosition = new Vector2(targetsX[i], 320);
        }
        K.anchoredPosition = new Vector2(targetsX[6] + 130, 320); 
        
        yield return new WaitForSeconds(0.4f); // Menü açılırken gerilim beklemesi
        
        // 2. K'nın Zıplaması: R(6)'dan L(1)'e sırayla sekme ve en son kendi yerine(0) inme
        for(int i = 6; i >= 0; i--) {
            if (K == null) yield break;
            Vector2 startPos = K.anchoredPosition;
            // Diğer harflerin üzerine basarken (Y: 420), kendi yerine otururken (Y: 320)
            Vector2 endPos = new Vector2(targetsX[i], (i > 0) ? 420 : 320); 

            float t = 0;
            float jumpDur = (i > 0) ? 0.30f : 0.40f; // Son adım daha epik ve ağır
            while(t < 1f) {
                if (K == null) yield break;
                t += Time.deltaTime / jumpDur;
                float easedT = Mathf.SmoothStep(0, 1, t);
                // Mükemmel kavisli sekmeler
                float height = Mathf.Sin(easedT * Mathf.PI) * ((i > 0) ? 140f : 180f); 
                K.anchoredPosition = Vector2.Lerp(startPos, endPos, easedT) + new Vector2(0, height);
                yield return null;
            }
            if (isSoundOn && audioSource && clusterSound) audioSource.PlayOneShot(clusterSound, 0.4f);
        }

        // 3. Magnetic Cluster (Bütün harfler devasa bir mıknatıs misali birbirine çekilip yaylanır)
        yield return new WaitForSeconds(0.15f);
        if (isSoundOn && audioSource && clusterSound) audioSource.PlayOneShot(clusterSound, 0.9f);

        float ct = 0;
        while(ct < 1f) {
            ct += Time.deltaTime / 0.18f;
            float pull = Mathf.Sin(Mathf.Clamp01(ct) * Mathf.PI); // Çekilip geri bırakılma
            for(int i=0; i<7; i++) {
                if (letters[i] == null) continue;
                Vector2 center = new Vector2(0, 320); // Merkezdeki S harfinin lokasyonu
                Vector2 original = new Vector2(targetsX[i], 320);
                // Harfler merkeze %30 oranında yoğunlaşıyor
                letters[i].anchoredPosition = Vector2.Lerp(original, center, pull * 0.30f); 
            }
            yield return null;
        }
        
        // Konumları kusursuz hizaya kilitle
        for(int i=0; i<7; i++) {
            if (letters[i] != null) letters[i].anchoredPosition = new Vector2(targetsX[i], 320);
        }
        
        hasPlayedIntro = true;
    }

    private void ShowPenaltyUI(int pIdx) {
        Canvas cv = UnityEngine.Object.FindAnyObjectByType<Canvas>();
        if (!cv) return;
        Vector2 pos = (pIdx == 0) ? new Vector2(-650, -380) : new Vector2(650, -380); 
        StartCoroutine(ShowPenaltyTextRoutine(cv.transform, pos));
    }

    private IEnumerator ShowPenaltyTextRoutine(Transform parent, Vector2 screenPos) {
        GameObject go = new GameObject("PenaltyText");
        go.transform.SetParent(parent);
        Text t = go.AddComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.text = "+2";
        t.fontSize = 120;
        t.color = Color.red;
        t.alignment = TextAnchor.MiddleCenter;
        t.fontStyle = FontStyle.Bold;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = screenPos;
        rt.sizeDelta = new Vector2(300, 200);

        float dur = 1.5f; float elapsed = 0;
        while (elapsed < dur) {
            elapsed += Time.deltaTime;
            float p = elapsed / dur;
            rt.anchoredPosition = screenPos + Vector2.up * (p * 150f);
            t.color = new Color(1, 0, 0, 1f - p);
            yield return null;
        }
        Destroy(go);
    }
    
    private bool isDropping = false;
    private IEnumerator DropMagnetRoutine(Vector3 targetPos) {
        if (isDropping) yield break;
        // HAYALET ATIŞ SİSTEMİ: Görünmeyen taşlara (24 sınırı üstü) öncelik ver
        var mag = allMagnets.Where(x => x.ownerIndex == currentPlayer && !x.isPlaced)
                            .OrderBy(x => x.gameObject.activeSelf) // false (gizli) olanlar önce gelir
                            .FirstOrDefault();
        if (mag == null) yield break;

        isDropping = true;

        GameObject activeLauncher = (currentPlayer == 0) ? p1Launcher : p2Launcher;
        if (activeLauncher != null) {
            Vector3 barrelMuzzle = activeLauncher.transform.position + activeLauncher.transform.forward * 1.6f;
            activeLauncher.transform.LookAt(new Vector3(targetPos.x, activeLauncher.transform.position.y, targetPos.z));
            
            // --- CANNON RECOIL & FLASH ---
            StartCoroutine(LauncherRecoilRoutine(activeLauncher));
            GameObject flash = new GameObject("MuzzleFlash");
            flash.transform.position = barrelMuzzle;
            Light fl = flash.AddComponent<Light>(); 
            fl.type = LightType.Point; fl.color = (currentPlayer == 0) ? p1Color : p2Color;
            fl.intensity = 15f; fl.range = 5f;
            Destroy(flash, 0.15f);

            mag.gameObject.SetActive(true);
            mag.transform.position = barrelMuzzle;
            mag.SetStatic(true);
            mag.isPlaced = true;

            float dur = 0.45f; float elapsed = 0;
            Vector3 startPos = barrelMuzzle;
            while (elapsed < dur) {
                elapsed += Time.deltaTime;
                float p = elapsed / dur;
                float arc = Mathf.Sin(p * Mathf.PI) * 2.2f;
                mag.transform.position = Vector3.Lerp(startPos, targetPos, p) + Vector3.up * arc;
                yield return null;
            }
        }
        
        mag.transform.position = targetPos;
        mag.SetStatic(false);
        mag.isPlaced = true;
        
        OnMagnetPlaced(mag);
        if(isSoundOn && audioSource && placeSound) audioSource.PlayOneShot(placeSound, 0.7f);
        isDropping = false;
    }

    private IEnumerator LauncherRecoilRoutine(GameObject launcher) {
        Vector3 startPos = launcher.transform.position;
        Vector3 backPos = startPos - launcher.transform.forward * 0.8f;
        
        float t = 0; 
        while(t < 0.05f) { // Hızlı geri tepme
            t += Time.deltaTime;
            launcher.transform.position = Vector3.Lerp(startPos, backPos, t/0.05f);
            yield return null;
        }
        t = 0;
        while(t < 0.2f) { // Yavaş geri dönüş
            t += Time.deltaTime;
            launcher.transform.position = Vector3.Lerp(backPos, startPos, t/0.2f);
            yield return null;
        }
        launcher.transform.position = startPos;
    }

    public void ToggleTheme() { isDarkMode = !isDarkMode; UpdateTheme(); SwitchState(currentState); }

    private float GetBoardRadius() {
        if (currentSize == BoardSize.Small) return 3.0f; // %7 Küçültme (Önceki %15 idi)
        if (currentSize == BoardSize.Large) return 5.7f; // %7 Küçültme (Önceki %17 idi)
        return 4.3f; // %7 Küçültme (Normal)
    }

    private void UpdateTheme() {
        if (Camera.main != null) Camera.main.backgroundColor = BgColor;
        GameObject oldCanvas = GameObject.Find("UICanvas");
        if(oldCanvas != null) Destroy(oldCanvas);
        
        UpdateBoard3D(); // 1. Önce dünyayı kur
        UpdateBackgroundVisuals(); // 2. Materyalleri ayarla
        UpdateCameraMode(); // 3. Kamerayı doğru yere odakla (boardCenter artık var)
        CreateUltraMinimalUI(); // 4. Arayüzü en son ekle
    }
    private Texture2D CreateDashTexture() {
        Texture2D tex = new Texture2D(256, 4, TextureFormat.RGBA32, false);
        Color[] p = new Color[256 * 4];
        for(int x=0; x<256; x++) {
            // Kesik çizgiler: Dalgalı enerji seli %40 dolu, %60 boş gibi
            float wave = Mathf.Sin(x * Mathf.PI * 2f / 64f); 
            Color c = (wave > 0.2f) ? Color.white : new Color(1,1,1, 0.1f);
            for(int y=0; y<4; y++) p[y*256+x] = c;
        }
        tex.SetPixels(p); tex.Apply();
        return tex;
    }

    private Mesh GenerateBoardMesh(float radius) {
        Mesh m = new Mesh();
        int segments = 80;
        Vector3[] v = new Vector3[segments + 1];
        int[] t = new int[segments * 3];
        Vector2[] uv = new Vector2[segments + 1];
        
        v[0] = Vector3.zero; uv[0] = new Vector2(0.5f, 0.5f);
        for(int i=0; i<segments; i++) {
            float a = i * Mathf.PI * 2f / segments;
            v[i+1] = GetShapePoint(a, radius);
            uv[i+1] = new Vector2(v[i+1].x / (radius*4) + 0.5f, v[i+1].z / (radius*4) + 0.5f);
            
            t[i*3] = 0;
            t[i*3+1] = i+1;
            t[i*3+2] = (i == segments-1) ? 1 : i + 2;
        }
        m.vertices = v; m.triangles = t; m.uv = uv;
        m.RecalculateNormals();
        return m;
    }

    private IEnumerator AnimateBoardBoundary(LineRenderer lr, Color emitCol) {
        if(lr == null) yield break;
        Material m = lr.material;
        m.mainTexture = CreateDashTexture();
        m.SetColor("_Color", emitCol);
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", emitCol * 3.0f);
        m.SetFloat("_Surface", 1); 
        m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = 3000;
        
        float offset = 0;
        while(true) {
            if(lr == null) yield break;
            offset -= Time.deltaTime * 3.5f; 
            m.mainTextureOffset = new Vector2(offset, 0);
            yield return null;
        }
    }

    public void UpdateBoard3D() {
        if (boardCenter == null) {
            boardCenter = new GameObject("BoardCenter").transform;
            boardCenter.position = new Vector3(0, 0.2f, 0); 
        }
        
        foreach (Transform child in boardCenter.Cast<Transform>().ToList()) {
            DestroyImmediate(child.gameObject);
        }

        float r_val = GetBoardRadius();
        
        GameObject ring = new GameObject("NeonRing"); 
        ring.transform.SetParent(boardCenter);
        ring.transform.localPosition = Vector3.zero;
        
        int segments = 80;
        Color rimColor = envThemes[currentEnvThemeIndex].lineCol;
        
        boardLR = ring.AddComponent<LineRenderer>();
        boardLR.useWorldSpace = false; 
        boardLR.startWidth = boardLR.endWidth = 0.25f;
        boardLR.material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        boardLR.textureMode = LineTextureMode.Tile;
        boardLR.loop = true;
        boardLR.positionCount = segments;
        for(int i=0; i<segments; i++) boardLR.SetPosition(i, GetShapePoint(i * Mathf.PI * 2f / segments, r_val) + Vector3.up * 0.15f);
        
        Material lrMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        lrMat.SetColor("_BaseColor", rimColor * 3.5f);
        lrMat.EnableKeyword("_EMISSION");
        lrMat.SetColor("_EmissionColor", rimColor * 4.5f); 
        boardLR.material = lrMat;
        boardLR.startColor = boardLR.endColor = Color.white; 

        if (boardBoundaryAnim != null) StopCoroutine(boardBoundaryAnim);
        boardBoundaryAnim = StartCoroutine(AnimateBoardBoundary(boardLR, rimColor));

        GameObject alObj = GameObject.Find("ArenaGlow");
        if(alObj == null) alObj = new GameObject("ArenaGlow");
        Light al = alObj.GetComponent<Light>();
        if(al == null) al = alObj.AddComponent<Light>();
        al.type = LightType.Spot; al.spotAngle = 70; al.range = 35; al.intensity = isDarkMode ? 8.0f : 4.0f;
        al.color = isDarkMode ? envThemes[currentEnvThemeIndex].lineCol : Color.white;
        alObj.transform.position = new Vector3(0, 16, -2); 
        alObj.transform.rotation = Quaternion.Euler(80,0,0);

        GameObject surface = new GameObject("BoardSurface");
        surface.transform.SetParent(boardCenter);
        surface.transform.localPosition = new Vector3(0, 0.04f, 0); 
        surface.transform.localRotation = Quaternion.identity; 
        MeshFilter mf = surface.AddComponent<MeshFilter>();
        mf.mesh = GenerateBoardMesh(r_val);
        MeshRenderer mr = surface.AddComponent<MeshRenderer>();
        Material surfaceMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        surfaceMat.SetColor("_BaseColor", isDarkMode ? envThemes[currentEnvThemeIndex].inStart * 1.2f : new Color(0.95f, 0.95f, 0.95f));
        mr.material = surfaceMat;
        mr.enabled = true; 
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
    }

    private Vector3 GetShapePoint(float angle, float radius) {
        if (currentShape == BoardShape.Circle) return new Vector3(Mathf.Cos(angle) * radius, 0, Mathf.Sin(angle) * radius);
        float ellipseXMod = (currentSize == BoardSize.Large) ? 1.215f : 1.35f;
        if (currentShape == BoardShape.Ellipse) return new Vector3(Mathf.Cos(angle) * radius * ellipseXMod, 0, Mathf.Sin(angle) * radius * 1.75f);
        if (currentShape == BoardShape.Square) {
            float s = radius * 1.0f;
            float cos = Mathf.Cos(angle); float sin = Mathf.Sin(angle);
            float x = Mathf.Clamp(cos * 1000, -s, s); float z = Mathf.Clamp(sin * 1000, -s, s);
            return new Vector3(x, 0, z);
        }
        if (currentShape == BoardShape.Triangle) {
            float rot = angle + Mathf.PI/2f;
            float r = radius * 1.45f;
            Vector3 v1 = new Vector3(0, 0, r);
            Vector3 v2 = new Vector3(Mathf.Cos(Mathf.PI*7/6f)*r, 0, Mathf.Sin(Mathf.PI*7/6f)*r);
            Vector3 v3 = new Vector3(Mathf.Cos(Mathf.PI*11/6f)*r, 0, Mathf.Sin(Mathf.PI*11/6f)*r);
            float side = (rot * 3 / (Mathf.PI*2) % 3 + 3) % 3;
            if(side < 1) return Vector3.Lerp(v1, v2, side);
            if(side < 2) return Vector3.Lerp(v2, v3, side-1);
            return Vector3.Lerp(v3, v1, side-2);
        }
        if (currentShape == BoardShape.Star) {
            float r_out = radius * 1.45f; float r_in = radius * 0.75f;
            float p = (angle * 5 / (Mathf.PI*2) % 1 + 1) % 1;
            float a1 = Mathf.Floor(angle * 5 / (Mathf.PI*2)) * (Mathf.PI*2/5);
            float a2 = a1 + (Mathf.PI/5); float a3 = a1 + (Mathf.PI*2/5);
            Vector3 v_out1 = new Vector3(Mathf.Cos(a1)*r_out, 0, Mathf.Sin(a1)*r_out);
            Vector3 v_in = new Vector3(Mathf.Cos(a2)*r_in, 0, Mathf.Sin(a2)*r_in);
            Vector3 v_out2 = new Vector3(Mathf.Cos(a3)*r_out, 0, Mathf.Sin(a3)*r_out);
            return (p < 0.5f) ? Vector3.Lerp(v_out1, v_in, p*2) : Vector3.Lerp(v_in, v_out2, (p-0.5f)*2);
        }
        return new Vector3(Mathf.Cos(angle) * radius, 0, Mathf.Sin(angle) * radius);
    }

    public bool IsInsideBoard(Vector3 pos) {
        if (!boardCenter) return true;
        Vector3 lp = boardCenter.InverseTransformPoint(pos);
        // --- KESİN SINIRLAR: Mıknatıs tamamen içeride olmalı (%8 güvenlik payı içeri çekildi) ---
        float r = GetBoardRadius() * 0.92f; 
        if (currentShape == BoardShape.Circle) return new Vector2(lp.x, lp.z).magnitude <= r;
        if (currentShape == BoardShape.Ellipse) {
            float a = r * 1.35f; float b = r * 1.75f;
            return (lp.x*lp.x)/(a*a) + (lp.z*lp.z)/(b*b) <= 1f;
        }
        if (currentShape == BoardShape.Square) return Mathf.Abs(lp.x) <= r && Mathf.Abs(lp.z) <= r;
        if (currentShape == BoardShape.Triangle) {
            float tr = r * 1.45f;
            Vector2 p = new Vector2(lp.x, lp.z);
            Vector2 v1 = new Vector2(0, tr);
            Vector2 v2 = new Vector2(Mathf.Cos(Mathf.PI*7/6f)*tr, Mathf.Sin(Mathf.PI*7/6f)*tr);
            Vector2 v3 = new Vector2(Mathf.Cos(Mathf.PI*11/6f)*tr, Mathf.Sin(Mathf.PI*11/6f)*tr);
            float d1 = (p.x-v2.x)*(v1.y-v2.y)-(v1.x-v2.x)*(p.y-v2.y);
            float d2 = (p.x-v3.x)*(v2.y-v3.y)-(v2.x-v3.x)*(p.y-v3.y);
            float d3 = (p.x-v1.x)*(v3.y-v1.y)-(v3.x-v1.x)*(p.y-v1.y);
            return !((d1<0 || d2<0 || d3<0) && (d1>0 || d2>0 || d3>0));
        }
        float buffer = 1.45f;
        return new Vector2(lp.x, lp.z).magnitude <= r * buffer;
    }

    public void OnMagnetPlaced(Magnet m) {
        m.SetStatic(true);
        // --- STELLAR UNITY: Yıldız gibi parlar ---
        m.GetComponent<MeshRenderer>().material.color = Color.white;
        m.GetComponent<MeshRenderer>().material.EnableKeyword("_EMISSION");
        m.GetComponent<MeshRenderer>().material.SetColor("_EmissionColor", placedColor * 3.5f); // Ekstra Parlaklık
        
        CheckForClustering(m);
        NextTurn();
    }

    private void NextTurn() {
        turnTimer = 20f; 
        CheckWin(); 
        if(!isGameOver) { 
            currentPlayer = (currentPlayer == 0) ? 1 : 0; 
            UpdateTurnUI(); 
        }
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
        Color teamColor = (m.ownerIndex == 0) ? p1Color : p2Color;
        m.ChangeOwner(m.ownerIndex, teamColor);
        // --- REVERT: Fırlatıcıya dönerken oyuncu rengini geri alır ---
        m.GetComponent<MeshRenderer>().material.color = teamColor;
        m.GetComponent<MeshRenderer>().material.EnableKeyword("_EMISSION");
        m.GetComponent<MeshRenderer>().material.SetColor("_EmissionColor", teamColor * 1.5f);
    }

    public void RepositionAllStocks() {
        for(int p=0; p<2; p++) {
            // Elimizdeki unplaced magnetleri al
            var mags = allMagnets.Where(x => x.ownerIndex == p && !x.isPlaced).ToList();
            int total = mags.Count;
            if (total == 0) continue;

            // --- DINAMIK VE DENGELI DIZILIM ---
            // 12 -> 6+6 (2 sıra), 20 -> 7+7+6 (3 sıra), 24 -> 8+8+8 (3 sıra)
            int rows = (total <= 6) ? 1 : (total <= 14 ? 2 : 3);
            int baseCols = Mathf.CeilToInt((float)total / rows);

            for(int i=0; i<total; i++) {
                mags[i].gameObject.SetActive(true);
                mags[i].transform.localScale = new Vector3(0.935f, 0.935f, 0.935f);
                mags[i].SetStatic(true);
                

                // --- DİNAMİK 3-SIRA DİZİLİM (Dinamik 8-8-8, 6-6-6, 5-5-4 vb.) ---
                if (i >= 24) { mags[i].gameObject.SetActive(false); continue; }
                mags[i].gameObject.SetActive(true);

                float baseZ = (p == 0) ? p1OrderZ : p2OrderZ;
                Vector3 pos = Vector3.zero;

                // Dinamik parça hesabı (Gösterilecek Maksimum 24 Mıknatısı 3 Sıraya Böl)
                int totalInStock = Mathf.Min(total, 24);
                int row0Count = Mathf.CeilToInt(totalInStock / 3.0f);
                int row1Count = Mathf.CeilToInt((totalInStock - row0Count) / 2.0f);
                int row2Count = totalInStock - (row0Count + row1Count);

                int row = 0; int col = 0; int itemsInThisRow = 0;
                if (i < row0Count) { row = 0; col = i; itemsInThisRow = row0Count; }
                else if (i < row0Count + row1Count) { row = 1; col = i - row0Count; itemsInThisRow = row1Count; }
                else { row = 2; col = i - (row0Count + row1Count); itemsInThisRow = row2Count; }

                float spacingX = 1.15f;
                float spacingZ = 1.35f;

                // X'i kendi satır sayısına göre merkezle (Simetri İçin)
                float rowCenterX = -((itemsInThisRow - 1) * spacingX) / 2f;
                float xPos = rowCenterX + (col * spacingX);
                
                // Z'yi kenardan içeri doğru arttır
                float zOffsetRow = row * spacingZ;
                pos = new Vector3(xPos, 0.62f, baseZ + (p==0 ? zOffsetRow : -zOffsetRow));
                
                mags[i].transform.position = pos;
                mags[i].transform.rotation = Quaternion.identity;
            }
        }
    }

    private void DetermineWinnerByMagnets() { 
        isGameOver = true;
        int c1 = allMagnets.Count(x => x.ownerIndex == 0 && !x.isPlaced);
        int c2 = allMagnets.Count(x => x.ownerIndex == 1 && !x.isPlaced);
        
        string msg = "SÜRE BİTTİ!\n";
        Color winColor = Color.white;
        if (c1 < c2) { msg += p1Name + " KAZANDI!"; winColor = p1Color; }
        else if (c2 < c1) { msg += p2Name + " KAZANDI!"; winColor = p2Color; }
        else msg += "BERABERE!";
        
        ShowWinScreen(msg, winColor); 
    }
    private void CheckWin() {
        int c1 = allMagnets.Count(x => x.ownerIndex==0 && !x.isPlaced);
        int c2 = allMagnets.Count(x => x.ownerIndex==1 && !x.isPlaced);
        if(p1CountText) p1CountText.text = c1.ToString();
        if(p2CountText) p2CountText.text = c2.ToString();
        if(c1==0) { isGameOver=true; ShowWinScreen("KAZANAN: " + p1Name, p1Color); }
        else if(c2==0) { isGameOver=true; ShowWinScreen("KAZANAN: " + p2Name, p2Color); }
    }

    private void SwitchState(GameState s) {
        if(isSoundOn && audioSource && clickSound) audioSource.PlayOneShot(clickSound, 0.4f);
        currentState = s;
        if(mainMenuPanel) mainMenuPanel.SetActive(s==GameState.MainMenu);
        if(modeSelectPanel) modeSelectPanel.SetActive(s==GameState.ModeSelect);
        if(customMatchPanel) customMatchPanel.SetActive(s==GameState.CustomMatch);
        if(rulesPanel) rulesPanel.SetActive(s==GameState.Rules);
        if(settingsPanel) settingsPanel.SetActive(s==GameState.Settings);
        if(matchmakingPanel) matchmakingPanel.SetActive(s==GameState.Matchmaking);
        if(coinFlipPanel) coinFlipPanel.SetActive(s==GameState.CoinFlip);
        if(winPanel) winPanel.SetActive(s==GameState.GameOver);
        
        if (quitMatchButton) quitMatchButton.SetActive(s == GameState.Playing);
        
        // --- CAMERA SYNC (FİX: BLANK SCREEN) ---
        if (s == GameState.Playing || s == GameState.CoinFlip || s == GameState.CustomMatch || s == GameState.MainMenu) UpdateCameraMode();
        
        foreach(var ui in gameplayUIElements) ui.SetActive(s==GameState.Playing);
        if(s==GameState.Playing) UpdateTurnUI();
    }

    private GameObject CreateLauncher(int pIdx) {
        GameObject unit = new GameObject("LauncherPlayer_" + pIdx);
        // Ana gövde (Küp)
        GameObject baseObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        baseObj.transform.SetParent(unit.transform);
        baseObj.transform.localScale = new Vector3(1.5f, 0.8f, 1.5f);
        
        // Namlu (Silindir)
        GameObject barrel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        barrel.transform.SetParent(unit.transform);
        barrel.transform.Rotate(90, 0, 0);
        barrel.transform.localPosition = new Vector3(0, 0.4f, 0.8f);
        barrel.transform.localScale = new Vector3(0.6f, 0.8f, 0.6f);
        
        // Renkler
        Color col = (pIdx == 0) ? p1Color : p2Color;
        Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.SetColor("_BaseColor", col);
        mat.SetFloat("_Metallic", 0.9f);
        mat.SetFloat("_Smoothness", 0.8f);
        
        // --- CYBER-CANNON UPGRADE ---
        // Gövde (Layered Tech)
        GameObject techBase = GameObject.CreatePrimitive(PrimitiveType.Cube);
        techBase.transform.SetParent(unit.transform);
        techBase.transform.localScale = new Vector3(1.8f, 0.5f, 1.8f);
        techBase.transform.localPosition = new Vector3(0, -0.4f, 0);
        techBase.GetComponent<MeshRenderer>().material = mat;

        baseObj.GetComponent<MeshRenderer>().material = mat;
        barrel.GetComponent<MeshRenderer>().material = mat;
        
        // Enerji Halkası (Glow Ring)
        GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ring.transform.SetParent(barrel.transform);
        ring.transform.localScale = new Vector3(1.2f, 0.1f, 1.2f);
        ring.transform.localPosition = new Vector3(0, 0.8f, 0);
        Material ringMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        ringMat.SetColor("_BaseColor", col);
        ringMat.EnableKeyword("_EMISSION");
        ringMat.SetColor("_EmissionColor", col * 5.0f);
        ring.GetComponent<MeshRenderer>().material = ringMat;

        // Konumlandır (Daha uca çekildi: +/- 8.5f)
        unit.transform.position = (pIdx == 0) ? new Vector3(0, 0.7f, -8.5f) : new Vector3(0, 0.7f, 8.5f);
        if(pIdx == 1) unit.transform.Rotate(0, 180, 0);
        
        return unit;
    }

    private GameObject CreateMagnetTemplate() {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        obj.name = "MagnetTemplate";
        obj.transform.localScale = new Vector3(0.9f, 0.9f, 0.9f);
        
        DestroyImmediate(obj.GetComponent<SphereCollider>());
        var col = obj.AddComponent<SphereCollider>();
        col.radius = 0.5f;
        
        var rb = obj.AddComponent<Rigidbody>();
        rb.useGravity = false; rb.linearDamping = 8f; rb.angularDamping = 8f;
        
        var mScript = obj.AddComponent<Magnet>();
        mScript.meshRenderer = obj.GetComponent<MeshRenderer>();
        // Light support is crucial for shadows
        mScript.meshRenderer.material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        
        obj.SetActive(false); 
        return obj;
    }

    private void SpawnMagnets() {
        // --- FORCE SPHERE TEMPLATE ---
        if (magnetPrefab != null && magnetPrefab.name != "MagnetTemplate") magnetPrefab = null;
        if (magnetPrefab == null) magnetPrefab = CreateMagnetTemplate();
        
        for(int p=0; p<2; p++) {
            for(int i=0; i<magnetsPerPlayer; i++) {
                var mag = Instantiate(magnetPrefab).GetComponent<Magnet>();
                mag.gameObject.SetActive(true);
                mag.Setup(p, (p==0)?p1Color:p2Color);
                mag.transform.localScale = new Vector3(0.935f, 0.935f, 0.935f);
                allMagnets.Add(mag);
            }
        }
    }

    private GameObject CreateUIEl(Transform p, string n, Color c) {
        GameObject go = new GameObject(n); go.transform.SetParent(p);
        Image img = go.AddComponent<Image>(); img.color = c;
        return go;
    }

    private void CreateCorner(Transform parent, Vector2 anchor, Color col) {
        GameObject vLine = CreateUIEl(parent, "V", col);
        RectTransform vRt = vLine.GetComponent<RectTransform>();
        vRt.anchorMin = vRt.anchorMax = vRt.pivot = anchor;
        vRt.sizeDelta = new Vector2(4, 150);
        vRt.anchoredPosition = new Vector2(anchor.x == 0 ? 40 : -40, anchor.y == 1 ? -40 : 40);

        GameObject hLine = CreateUIEl(parent, "H", col);
        RectTransform hRt = hLine.GetComponent<RectTransform>();
        hRt.anchorMin = hRt.anchorMax = hRt.pivot = anchor;
        hRt.sizeDelta = new Vector2(150, 4);
        hRt.anchoredPosition = new Vector2(anchor.x == 0 ? 40 : -40, anchor.y == 1 ? -40 : 40);
    }
    
    private IEnumerator AnimateSpaceBackground(Transform parent) {
        Texture2D gridTex = new Texture2D(128, 128);
        Color baseCol = new Color(0,0,0,0);
        Color lineCol = isDarkMode ? new Color(1f, 1f, 1f, 0.04f) : new Color(0f, 0.1f, 0.2f, 0.08f);
        for(int y=0; y<128; y++) for(int x=0; x<128; x++) {
            gridTex.SetPixel(x, y, (x < 2 || y < 2) ? lineCol : baseCol);
        }
        gridTex.Apply();
        
        GameObject gridObj = new GameObject("BgGrid");
        gridObj.transform.SetParent(parent);
        gridObj.transform.SetAsFirstSibling();
        gridObj.transform.localScale = Vector3.one;
        RawImage ri = gridObj.AddComponent<RawImage>();
        ri.texture = gridTex;
        ri.uvRect = new Rect(0,0, 10, 20); 
        RectTransform riRt = gridObj.GetComponent<RectTransform>();
        riRt.anchorMin = Vector2.zero; riRt.anchorMax = Vector2.one;
        riRt.offsetMin = riRt.offsetMax = Vector2.zero;
        
        List<RectTransform> stars = new List<RectTransform>();
        List<float> speeds = new List<float>();
        Color[] sCols = isDarkMode ? 
            new Color[]{ p2Color, p1Color, Color.white, new Color(1, 0, 1) } :
            new Color[]{ p2Color * 0.7f, p1Color * 0.7f, new Color(0.1f, 0.15f, 0.25f, 0.4f), new Color(0.5f, 0, 0.5f, 0.4f) };
        for(int i=0; i<45; i++) {
            GameObject star = new GameObject("Star"); star.transform.SetParent(parent);
            star.transform.SetAsFirstSibling();
            Image img = star.AddComponent<Image>(); 
            img.color = sCols[UnityEngine.Random.Range(0, sCols.Length)];
            RectTransform sRt = star.GetComponent<RectTransform>();
            sRt.anchorMin = sRt.anchorMax = new Vector2(0.5f, 0.5f);
            sRt.sizeDelta = new Vector2(UnityEngine.Random.Range(4, 8), UnityEngine.Random.Range(4, 8));
            sRt.anchoredPosition = new Vector2(UnityEngine.Random.Range(-550, 550), UnityEngine.Random.Range(-1000, 1000));
            stars.Add(sRt);
            speeds.Add(UnityEngine.Random.Range(20f, 75f));
        }

        while(true) {
            if(ri == null) yield break;
            ri.uvRect = new Rect(ri.uvRect.x, ri.uvRect.y - Time.deltaTime * 0.05f, 10, 20);
            for(int i=0; i<stars.Count; i++) {
                if(!stars[i]) continue;
                Vector2 pos = stars[i].anchoredPosition;
                pos.y += Time.deltaTime * speeds[i];
                if(pos.y > 1100) {
                    pos.y = -1100; pos.x = UnityEngine.Random.Range(-550, 550);
                }
                stars[i].anchoredPosition = pos;
            }
            yield return null;
        }
    }

    private void CreateUltraMinimalUI() {
        customButtons.Clear(); gameplayUIElements.Clear();
        GameObject cv = new GameObject("UICanvas");
        Canvas c = cv.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler cs = cv.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1080, 1920); 
        cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        cs.matchWidthOrHeight = 0.5f; 
        cv.AddComponent<GraphicRaycaster>();

        CreateGameplayUI(cv.transform);
        CreateMainMenu(cv.transform);
        CreateSettingsPanel(cv.transform);
        CreateModeSelectPanel(cv.transform);
        CreateCustomMatchPanel(cv.transform);
        CreateRulesPanel(cv.transform);
        CreateMatchmakingPanel(cv.transform);
        SetupEggScreenUI(cv.transform);

        SwitchState(currentState);
    }

    private void CreateMainMenu(Transform cv) {
        mainMenuPanel = CreateSolidPanel(cv, "Main", new Color(0.02f, 0.02f, 0.05f)); 
        StartCoroutine(AnimateSpaceBackground(mainMenuPanel.transform));
        CreateCorner(mainMenuPanel.transform, new Vector2(0, 1), p2Color); 
        CreateCorner(mainMenuPanel.transform, new Vector2(1, 0), p1Color); 
        
        string word = "KLUSTER";
        List<RectTransform> titleLetters = new List<RectTransform>();
        float[] xPos = { -345, -230, -115, 0, 115, 230, 345 }; 
        for(int i=0; i<word.Length; i++) {
            Text lt = CreateElegantText(mainMenuPanel.transform, word[i].ToString(), new Vector2(xPos[i], 320), 160, (i == 0) ? p1Color : TextColor, 180, 200, true, true);
            titleLetters.Add(lt.GetComponent<RectTransform>());
        }
        StartCoroutine(AnimateIntroTitle(titleLetters, xPos));
        CreateElegantText(mainMenuPanel.transform, "M  A  G  N  E  T", new Vector2(0, 150), 32, p2Color, 600, 80, true);
        
        GameObject playBtn = CreateGlassButton(mainMenuPanel.transform, "▶  O Y U N A  B A Ş L A", new Vector2(0, -320), () => SwitchState(GameState.ModeSelect), 720, 130, 42);
        playBtn.GetComponent<Image>().color = p1Color;
        playBtn.transform.GetChild(0).GetComponent<Text>().color = Color.white;
        
        CreateGlassButton(mainMenuPanel.transform, "K U R A L L A R", new Vector2(0, -480), () => SwitchState(GameState.Rules), 720, 110, 36);
        CreateGlassButton(mainMenuPanel.transform, "A Y A R L A R", new Vector2(0, -620), () => SwitchState(GameState.Settings), 720, 110, 36);
    }

    private void OnQuitMatch() {
        if (isGameOver) return;
        // Kimin sırasındaysa o pes etti sayılsın, diğeri kazansın
        string winnerMsg = (currentPlayer == 0) ? "MAVİ KAZANDI!" : "TURUNCU KAZANDI!";
        Color winColor = (currentPlayer == 0) ? p2Color : p1Color;
        ShowForfeitWin(winnerMsg, winColor);
    }

    private void ShowForfeitWin(string msg, Color col) {
        isGameOver = true;
        winText.text = msg;
        winText.color = col;
        SwitchState(GameState.GameOver);
        if(isSoundOn && audioSource && winSound) audioSource.PlayOneShot(winSound, 1f);
    }

    private void CreateSettingsPanel(Transform canvasTransform) {
        settingsPanel = CreateSolidPanel(canvasTransform, "Settings", new Color(0.02f, 0.02f, 0.05f));
        StartCoroutine(AnimateSpaceBackground(settingsPanel.transform));
        
        CreateCorner(settingsPanel.transform, new Vector2(0, 1), p2Color); 
        CreateCorner(settingsPanel.transform, new Vector2(1, 0), p1Color); 

        CreateElegantText(settingsPanel.transform, "AYARLAR", new Vector2(0, 750), 100, p1Color, 1000, 150, true);
        GameObject sLine = CreateSolidPanel(settingsPanel.transform, "SLine", p1Color);
        RectTransform slRt = sLine.GetComponent<RectTransform>();
        slRt.anchorMin = slRt.anchorMax = slRt.pivot = new Vector2(0.5f, 0.5f);
        slRt.anchoredPosition = new Vector2(0, 670); slRt.sizeDelta = new Vector2(160, 4);

        void CreateSettingsCard(string t, Vector2 pos, string btnTxt, Color btnCol, UnityEngine.Events.UnityAction act) {
            GameObject card = new GameObject(t); card.transform.SetParent(settingsPanel.transform);
            Image cardImg = card.AddComponent<Image>(); cardImg.color = CapsuleColor; 
            RectTransform rt = card.GetComponent<RectTransform>(); rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(950, 150);
            CreateElegantText(card.transform, t, new Vector2(50, 0), 28, TextColor, 600, 100, false, false, TextAnchor.MiddleLeft);
            GameObject toggle = CreateGlassButton(card.transform, btnTxt, new Vector2(320, 0), act, 240, 85, 34);
            toggle.GetComponent<Image>().color = btnCol;
        }

        CreateSettingsCard("KARANLIK TEMA", new Vector2(0, 420), isDarkMode ? "AÇIK" : "KAPALI", isDarkMode ? p1Color : new Color(0.5f, 0.5f, 0.6f, 0.2f), () => { isDarkMode = !isDarkMode; UpdateTheme(); SwitchState(GameState.Settings); });
        CreateSettingsCard("SES EFEKTLERİ", new Vector2(0, 240), isSoundOn ? "AÇIK" : "KAPALI", isSoundOn ? p2Color : new Color(0.5f, 0.5f, 0.6f, 0.2f), () => { isSoundOn = !isSoundOn; UpdateTheme(); SwitchState(GameState.Settings); });
        
        bool isMusicOn = ambientSource != null && !ambientSource.mute;
        CreateSettingsCard("FON MÜZİĞİ", new Vector2(0, 60), isMusicOn ? "AÇIK" : "KAPALI", isMusicOn ? new Color(1f, 0f, 0.6f) : new Color(0.5f, 0.5f, 0.6f, 0.2f), () => { if(ambientSource) ambientSource.mute = !ambientSource.mute; UpdateTheme(); SwitchState(GameState.Settings); });

        CreateGlassButton(settingsPanel.transform, "←  GERİ DÖN", new Vector2(0, -550), () => SwitchState(GameState.MainMenu), 450, 100, 32);
    }

    private void CreateModeSelectPanel(Transform cv) {
        modeSelectPanel = CreateSolidPanel(cv, "Mode", BgColor);
        StartCoroutine(AnimateSpaceBackground(modeSelectPanel.transform));
        CreateCorner(modeSelectPanel.transform, new Vector2(0, 1), p2Color);
        CreateCorner(modeSelectPanel.transform, new Vector2(1, 0), p1Color);
        CreateElegantText(modeSelectPanel.transform, "MOD SEÇİMİ", new Vector2(0, 750), 100, p1Color, 1000, 150, true);

        void CreateModeCard(string t, string sub, Vector2 pos, UnityEngine.Events.UnityAction act, bool disabled, Color accentColor) {
            GameObject card = new GameObject(t); card.transform.SetParent(modeSelectPanel.transform);
            Image img = card.AddComponent<Image>(); img.color = disabled ? new Color(1,1,1,0.03f) : new Color(1,1,1,0.07f);
            RectTransform rt = card.GetComponent<RectTransform>(); rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(900, 220);
            CreateElegantText(card.transform, t, new Vector2(40, 30), 48, disabled ? new Color(0.5f,0.5f,0.5f,0.4f) : TextColor, 750, 80, true, false, TextAnchor.MiddleLeft);
            CreateElegantText(card.transform, sub, new Vector2(40, -40), 28, disabled ? new Color(0.5f,0.5f,0.5f,0.3f) : (isDarkMode ? new Color(1,1,1,0.45f) : new Color(0,0,0,0.55f)), 750, 60, false, false, TextAnchor.MiddleLeft);
            if(!disabled) customButtons[rt] = act;
        }

        CreateModeCard("ÇEVRİMDIŞI OYNA", "Aynı cihazda iki oyuncu", new Vector2(0, 300), () => { isOnlineMode = false; SwitchState(GameState.CustomMatch); }, false, p1Color);
        CreateModeCard("RASTGELE EŞLEŞ", "Online eşleşme", new Vector2(0, 0), () => { isOnlineMode = true; SwitchState(GameState.CustomMatch); }, false, p2Color);
        
        CreateGlassButton(modeSelectPanel.transform, "←  GERİ DÖN", new Vector2(0,-550), () => SwitchState(GameState.MainMenu), 450, 100, 32);
    }

    private void CreateCustomMatchPanel(Transform cv) {
        customMatchPanel = CreateSolidPanel(cv, "CustomMatch", BgColor);
        StartCoroutine(AnimateSpaceBackground(customMatchPanel.transform));
        CreateCorner(customMatchPanel.transform, new Vector2(0, 1), p2Color);
        CreateCorner(customMatchPanel.transform, new Vector2(1, 0), p1Color);
        CreateElegantText(customMatchPanel.transform, "ODA AYARLARI", new Vector2(0, 750), 80, p2Color, 800, 150, true);

        void CreateSettingRow(string t, string[] options, Vector2 pos, int curIdx, Action<int> onValChanged) {
            GameObject row = new GameObject("Row_" + t); row.transform.SetParent(customMatchPanel.transform);
            RectTransform rt = row.AddComponent<RectTransform>(); rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(900, 150);
            CreateElegantText(row.transform, t, new Vector2(0, 45), 28, new Color(1,1,1,0.5f), 800, 60, false, false, TextAnchor.MiddleCenter);
            GameObject vBox = new GameObject("ValBox"); vBox.transform.SetParent(row.transform);
            Image vImg = vBox.AddComponent<Image>(); vImg.color = new Color(1,1,1,0.06f);
            RectTransform vRt = vBox.GetComponent<RectTransform>(); vRt.anchorMin = vRt.anchorMax = vRt.pivot = new Vector2(0.5f, 0.5f);
            vRt.anchoredPosition = new Vector2(0, -35); vRt.sizeDelta = new Vector2(400, 80);
            CreateElegantText(vBox.transform, options[curIdx], Vector2.zero, 36, p2Color, 350, 80, true);

            CreateGlassButton(row.transform, "◄", new Vector2(-260, -35), () => { if(isSoundOn && audioSource && clickSound) audioSource.PlayOneShot(clickSound, 0.3f); onValChanged((curIdx - 1 + options.Length) % options.Length); }, 100, 80, 36);
            CreateGlassButton(row.transform, "►", new Vector2(260, -35), () => { if(isSoundOn && audioSource && clickSound) audioSource.PlayOneShot(clickSound, 0.3f); onValChanged((curIdx + 1) % options.Length); }, 100, 80, 36);
        }

        string[] tNames = envThemes.Select(t => t.name).ToArray();
        string[] bSizes = { "KÜÇÜK", "ORTA", "BÜYÜK" };
        string[] bShapes = { "ÇEMBER", "ELİPS", "KARE", "ÜÇGEN", "YILDIZ" }; // DİAMOND Kaldırıldı
        string[] mCounts = { "12", "18", "20", "24" };

        CreateSettingRow("ORTAM TEMASI", tNames, new Vector2(0, 520), currentEnvThemeIndex, (idx) => { currentEnvThemeIndex = idx; UpdateTheme(); });
        CreateSettingRow("SAHA BOYUTU", bSizes, new Vector2(0, 350), (int)currentSize, (idx) => { currentSize = (BoardSize)idx; UpdateTheme(); });
        CreateSettingRow("SAHA ŞEKLİ", bShapes, new Vector2(0, 180), (int)currentShape, (idx) => { currentShape = (BoardShape)idx; UpdateTheme(); });
        int mmIdx = (magnetsPerPlayer == 12) ? 0 : (magnetsPerPlayer == 18 ? 1 : (magnetsPerPlayer == 20 ? 2 : 3));
        CreateSettingRow("BAŞLANGIÇ TAŞ", mCounts, new Vector2(0, 10), mmIdx, (idx) => { magnetsPerPlayer = (idx==0) ? 12 : (idx==1 ? 18 : (idx==2 ? 20 : 24)); UpdateTheme(); });
        CreateSettingRow("GÖRÜNÜM", new string[]{ "2D", "3D" }, new Vector2(0, -160), is3DMode ? 1 : 0, (idx) => { is3DMode = (idx == 1); UpdateTheme(); });

        GameObject playBtnCustom = CreateGlassButton(customMatchPanel.transform, isOnlineMode ? "🚀  RAKİP ARA" : "⚡  OYUNA BAŞLA", new Vector2(0, -420), () => {
           if (isOnlineMode) StartMatchmaking(); else { foreach(var m in allMagnets) if(m) Destroy(m.gameObject); allMagnets.Clear(); SpawnMagnets(); CheckWin(); RepositionAllStocks(); StartCoinFlip(); }
        }, 800, 130, 42);
        playBtnCustom.GetComponent<Image>().color = p1Color;

        CreateGlassButton(customMatchPanel.transform, "←  GERİ DÖN", new Vector2(0, -600), () => SwitchState(GameState.ModeSelect), 450, 100, 32);
    }

    private void CreateRulesPanel(Transform cv) {
        rulesPanel = CreateSolidPanel(cv, "Rules", new Color(0.02f, 0.02f, 0.05f));
        StartCoroutine(AnimateSpaceBackground(rulesPanel.transform));
        CreateCorner(rulesPanel.transform, new Vector2(0, 1), p2Color);
        CreateCorner(rulesPanel.transform, new Vector2(1, 0), p1Color);
        CreateElegantText(rulesPanel.transform, "KURALLAR", new Vector2(0, 750), 100, p2Color, 1000, 150, true);

        void CreateRuleCard(string num, string text, Vector2 pos) {
            GameObject card = new GameObject("RuleCard"); card.transform.SetParent(rulesPanel.transform);
            Image cardImg = card.AddComponent<Image>(); cardImg.color = isDarkMode ? new Color(0.07f, 0.07f, 0.12f, 1f) : new Color(1f, 1f, 1f, 0.9f);
            RectTransform rt = card.GetComponent<RectTransform>(); rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(950, 160);
            CreateElegantText(card.transform, num, new Vector2(-400, 0), 60, p1Color, 100, 100, true);
            CreateElegantText(card.transform, text, new Vector2(110, 0), 32, TextColor, 750, 140, false, false, TextAnchor.MiddleLeft);
        }

        CreateRuleCard("01", "Amacın elindeki tüm taşları alana yerleştirmek.", new Vector2(0, 440));
        CreateRuleCard("02", "Alana taş koyarken KESİNLİKLE diğer taşların birbirine yapışmaması gerekir.", new Vector2(0, 240));
        CreateRuleCard("03", "Eğer taşlar birbirine değerse, yapışan tüm taşları CEZA OLARAK geri alırsın.", new Vector2(0, 40));
        CreateRuleCard("04", "Oyun süresi 150 saniyedir. Hızlı ve stratejik olmalısın.", new Vector2(0, -160));
        CreateRuleCard("05", "Süre biterse az taşı olan, veya SIFIRA ilk ulaşan kazanan ilan edilir!", new Vector2(0, -360));

        CreateGlassButton(rulesPanel.transform, "←  GERİ DÖN", new Vector2(0, -600), () => SwitchState(GameState.MainMenu), 450, 100, 32);
    }

    private void CreateMatchmakingPanel(Transform cv) {
        matchmakingPanel = CreateSolidPanel(cv, "Matchmaking", BgColor);
        matchmakingText = CreateElegantText(matchmakingPanel.transform, "RAKİP ARANIYOR...", new Vector2(0, 50), 60, TextColor);
        CreateElegantText(matchmakingPanel.transform, "Lütfen bekleyin...", new Vector2(0, -100), 30, new Color(1,1,1,0.4f), 800, 80, false);
    }

    private GameObject neonFrameContainer; // Renamed from arcadeBar for Caching Bypass
    private List<Image> arcadeNeonLines = new List<Image>();
    private void SetupEggScreenUI(Transform cv) {
        // --- 0. NUCLEAR PURGE (Destroy all duplicates by name) ---
        while(GameObject.Find("ArcadeBar")) DestroyImmediate(GameObject.Find("ArcadeBar"));
        while(GameObject.Find("NeonFrameContainer")) DestroyImmediate(GameObject.Find("NeonFrameContainer"));
        while(GameObject.Find("Coin")) DestroyImmediate(GameObject.Find("Coin"));
        while(GameObject.Find("CoinFlipPanel")) DestroyImmediate(GameObject.Find("CoinFlipPanel"));
        while(GameObject.Find("NeonLine")) DestroyImmediate(GameObject.Find("NeonLine"));
        
        // --- 1. COIN FLIP PANEL (Pure Transform - No Image) ---
        coinFlipPanel = new GameObject("CoinFlipPanel");
        coinFlipPanel.transform.SetParent(cv);
        RectTransform cpRt = coinFlipPanel.AddComponent<RectTransform>();
        cpRt.anchorMin = Vector2.zero; cpRt.anchorMax = Vector2.one; cpRt.offsetMin = cpRt.offsetMax = Vector2.zero;
        
        // --- 2. NEON FRAME CONTAINER (Pure Transform - No Image) ---
        neonFrameContainer = new GameObject("NeonFrameContainer");
        neonFrameContainer.transform.SetParent(coinFlipPanel.transform);
        RectTransform barRt = neonFrameContainer.AddComponent<RectTransform>();
        barRt.anchorMin = new Vector2(0, 0.21f); barRt.anchorMax = new Vector2(1, 0.33f); 
        barRt.offsetMin = Vector2.zero; barRt.offsetMax = Vector2.zero;

        // Üst ve Alt Neon Çizgiler
        arcadeNeonLines.Clear();
        void CreateNeonLine(bool top) {
            GameObject line = new GameObject("NeonLine"); line.transform.SetParent(neonFrameContainer.transform);
            Image lImg = line.AddComponent<Image>(); lImg.color = new Color(0, 0.9f, 1.0f, 0.9f);
            arcadeNeonLines.Add(lImg);
            RectTransform lRt = line.GetComponent<RectTransform>();
            lRt.anchorMin = new Vector2(0, top ? 1 : 0); lRt.anchorMax = new Vector2(1, top ? 1 : 0);
            lRt.pivot = new Vector2(0.5f, top ? 1 : 0);
            lRt.anchoredPosition = Vector2.zero; lRt.sizeDelta = new Vector2(0, 5);
        }
        CreateNeonLine(true); CreateNeonLine(false);

        // B A S I L I   T U T  (Kullanıcı Talebiyle Kaldırıldı - Sadece Saf Yumurta)
        coinFlipText = CreateElegantText(neonFrameContainer.transform, "", Vector2.zero, 80, Color.clear, 1000, 150, false, false);
        
        winPanel = CreateSolidPanel(cv, "Win", new Color(0, 0, 0, 0.95f));
        StartCoroutine(AnimateSpaceBackground(winPanel.transform));
        
        winText = CreateElegantText(winPanel.transform, "KAZANDI!", new Vector2(0, 350), 120, p1Color, 1000, 250, true, true);
        
        GameObject restartBtn = CreateGlassButton(winPanel.transform, "YENİDEN OYNA", new Vector2(0, -50), () => { RestartMatch(); }, 550, 120, 36);
        restartBtn.GetComponent<Image>().color = p1Color;
        
        GameObject mBack = CreateGlassButton(winPanel.transform, "ANA MENÜYE DÖN", new Vector2(0, -230), () => { 
            StopAllCoroutines(); 
            SwitchState(GameState.MainMenu); 
        }, 550, 110, 32);
        
        winPanel.SetActive(false);
    } // End SetupEggScreenUI

    private void RestartMatch() {
        StopAllCoroutines();
        // --- 1. STATE RESET ---
        isGameOver = false;
        globalTimer = 150f;
        turnTimer = 20f;
        
        // --- 2. BOARD CLEANUP (Kullanıcı Ayarlarını Korur: Çember, 3D, Magnet Adedi vb.) ---
        foreach(var m in allMagnets) if(m) Destroy(m.gameObject); 
        allMagnets.Clear(); 
        
        UpdateFieldVisuals();
        UpdateBoard3D();
        UpdateBackgroundVisuals();
        
        // --- 3. RESTART FAST ---
        if(winPanel) winPanel.SetActive(false);
        
        SpawnMagnets(); 
        CheckWin(); 
        RepositionAllStocks(); 
        StartCoinFlip(); // Bu SwitchState(CoinFlip) ve EggCrackRoutine'i başlatır
    }

    private void CreateGameplayUI(Transform cv) {
        // --- 1. TOP & BOTTOM TURN STRIPS (Akan Süre - Keep as is) ---
        GameObject tStrip = CreateSolidPanel(cv, "TopTurnStrip", Color.clear);
        RectTransform rtT = tStrip.GetComponent<RectTransform>();
        rtT.anchorMin = new Vector2(0,1); rtT.anchorMax = new Vector2(1,1); rtT.pivot = new Vector2(0,1);
        rtT.anchoredPosition = Vector2.zero; rtT.sizeDelta = new Vector2(0, 8);
        topTurnStrip = tStrip.GetComponent<Image>();

        GameObject bStrip = CreateSolidPanel(cv, "BottomTurnStrip", Color.clear);
        RectTransform rtB = bStrip.GetComponent<RectTransform>();
        rtB.anchorMin = new Vector2(0,0); rtB.anchorMax = new Vector2(1,0); rtB.pivot = new Vector2(0,0);
        rtB.anchoredPosition = Vector2.zero; rtB.sizeDelta = new Vector2(0, 8);
        bottomTurnStrip = bStrip.GetComponent<Image>();

        // --- 2. SIDE HEADER BAR (Left-Center, Rotated 90) ---
        GameObject header = CreateSolidPanel(cv, "Header", new Color(0,0,0,0.6f));
        RectTransform rtH = header.GetComponent<RectTransform>();
        rtH.anchorMin = rtH.anchorMax = rtH.pivot = new Vector2(0, 0.5f);
        // HUD dikeyde tam merkez (Daha da aşağıya çekildi: -365f)
        rtH.anchoredPosition = new Vector2(42, -365f); rtH.sizeDelta = new Vector2(800, 100);
        rtH.localEulerAngles = new Vector3(0, 0, 90);

        // Skorlar ve Etiketler
        p1CountText = CreateElegantText(header.transform, "12", new Vector2(-300, 0), 80, p1Color, 150, 100, true);
        if(p1CountText) p1CountText.rectTransform.localEulerAngles = Vector3.zero;

        globalTimerText = CreateElegantText(header.transform, "05:00", Vector2.zero, 65, Color.white, 300, 100, true);
        if(globalTimerText) globalTimerText.rectTransform.localEulerAngles = Vector3.zero;

        p2CountText = CreateElegantText(header.transform, "12", new Vector2(300, 0), 80, p2Color, 150, 100, true);
        if(p2CountText) p2CountText.rectTransform.localEulerAngles = Vector3.zero;

        // Header'dan 50px daha yukarıda simetri talebi (-150f)
        quitMatchButton = CreateGlassButton(cv, "ÇIKIŞ", new Vector2(-42, -150f), OnQuitMatch, 400, 55, 24);
        RectTransform qRt = quitMatchButton.GetComponent<RectTransform>();
        qRt.anchorMin = qRt.anchorMax = qRt.pivot = new Vector2(1, 0.5f);
        qRt.anchoredPosition = new Vector2(-42, -150f); 
        qRt.localEulerAngles = new Vector3(0, 0, 270);
        quitMatchButton.GetComponent<Image>().color = new Color(0.8f, 0.1f, 0.1f, 0.45f); 
        
        gameplayUIElements.Add(tStrip); gameplayUIElements.Add(bStrip); gameplayUIElements.Add(header); 
    }
    private GameObject CreateSolidPanel(Transform p, string n, Color c) {
        GameObject go = new GameObject(n); go.transform.SetParent(p);
        Image img = go.AddComponent<Image>(); img.color = c;
        RectTransform rt = go.GetComponent<RectTransform>(); rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        return go;
    }

    private Text CreateElegantText(Transform p, string c, Vector2 pos, int s, Color col, float w=800, float h=150, bool b=true, bool sh=false, TextAnchor a=TextAnchor.MiddleCenter) {
        GameObject go = new GameObject("Text");
        go.transform.SetParent(p);
        Text txt = go.AddComponent<Text>();
        
        // Yeni Unity sürümleri için "LegacyRuntime.ttf" kullanımı
        txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (txt.font == null) txt.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        
        // EĞLENCELİ ARCADE STİLİ: Kalın İtalik (Hareket ve aksiyon hissi)
        txt.fontStyle = b ? FontStyle.BoldAndItalic : FontStyle.Italic;
        txt.lineSpacing = 1.15f;
        
        txt.text = c;
        txt.fontSize = s;
        txt.color = col;
        txt.alignment = a;
        txt.raycastTarget = false;
        
        RectTransform rt = go.GetComponent<RectTransform>();
        if(a == TextAnchor.MiddleCenter) {
            rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f);
        } else {
            rt.anchorMin = new Vector2(0, 0.5f); rt.anchorMax = new Vector2(0, 0.5f); rt.pivot = new Vector2(0, 0.5f);
        }
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(w, h);
        
        if (b) {
            Outline o = go.AddComponent<Outline>();
            // ARCADE CHUNKY OUTLINE
            o.effectColor = new Color(0.02f, 0.01f, 0.05f, 0.9f);
            o.effectDistance = new Vector2(2f, -2f);
        }
        if (sh) {
            Shadow sdw = go.AddComponent<Shadow>();
            // ARCADE 3D SHADOW: Güçlü, sert ve derin blok gölge
            sdw.effectColor = new Color(0.05f, 0.02f, 0.1f, 1f);
            sdw.effectDistance = new Vector2(5f, -5f);
        }
        return txt;
    }

    private Sprite _roundedSprite;
    private Sprite GetRoundedSprite() {
        if (_roundedSprite != null) return _roundedSprite;
        int r = 16; int size = r * 2 + 2;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] p = new Color[size * size];
        for (int y = 0; y < size; y++) {
            for (int x = 0; x < size; x++) {
                float dx = 0; if (x < r) dx = r - x; else if (x >= size - r) dx = x - (size - r - 1);
                float dy = 0; if (y < r) dy = r - y; else if (y >= size - r) dy = y - (size - r - 1);
                float alpha = Mathf.Clamp01(r - Mathf.Sqrt(dx*dx + dy*dy) + 0.5f);
                p[y * size + x] = new Color(1,1,1, alpha);
            }
        }
        tex.SetPixels(p); tex.Apply();
        _roundedSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
        return _roundedSprite;
    }

    private GameObject CreateGlassButton(Transform p, string txt, Vector2 pos, UnityEngine.Events.UnityAction act, float w=600, float h=140, int f=55) {
        GameObject go = new GameObject("Btn"); go.transform.SetParent(p);
        Image img = go.AddComponent<Image>(); 
        img.sprite = GetRoundedSprite(); // Dinamik oval sprite
        img.type = Image.Type.Sliced; 
        img.color = new Color(1,1,1,0.08f);
        RectTransform rt = go.GetComponent<RectTransform>(); rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(w, h);
        Outline ol = go.AddComponent<Outline>(); ol.effectColor = new Color(1,1,1,0.06f); ol.effectDistance = new Vector2(2,2);
        CreateElegantText(go.transform, txt, Vector2.zero, f, TextColor, w, h);
        Button b = go.AddComponent<Button>();
        b.onClick.AddListener(() => {
            if (isSoundOn && audioSource && clickSound) audioSource.PlayOneShot(clickSound, 0.4f);
            if (act != null) act.Invoke();
        });
        
        customButtons[rt] = act; return go;
    }

    public int eggClicks = 0;
    private void StartCoinFlip() { 
        currentPlayer = Random.Range(0, 2); eggClicks = 0; isHoldingEgg = false;
        SwitchState(GameState.CoinFlip);
        
        // --- NUCLEAR FIX: ALWAYS RECREATE UI ---
        GameObject cv = GameObject.Find("Canvas");
        if (cv) SetupEggScreenUI(cv.transform);
        
        StartCoroutine(EggCrackRoutine());
    }

    private IEnumerator EggCrackRoutine() {
        if (Camera.main != null) {
            Camera.main.orthographic = false;
            Camera.main.fieldOfView = 30f;
            Camera.main.transform.position = new Vector3(0, 7f, -14f);
            Camera.main.transform.rotation = Quaternion.Euler(20f, 0, 0);
        }

        if(isSoundOn && audioSource) audioSource.PlayOneShot(GenerateLetsPlay());

        // BASILI TUT (Glow Efektli ve Şeffaf Şeritli Yeni Tasarım)
        coinFlipText.text = "B  A  S  I  L  I     T  U  T";
        coinFlipText.fontSize = 80;
        coinFlipText.color = Color.cyan;
        
        // Şık, aşırı şeffaf bir arka plan şeridi (Plaka gibi durmaması için)
        GameObject stripObj = CreateSolidPanel(coinFlipText.transform, "StripBg", new Color(0, 0, 0, 0.25f));
        stripObj.transform.SetAsFirstSibling();
        RectTransform sRt = stripObj.GetComponent<RectTransform>();
        sRt.anchorMin = new Vector2(0.5f, 0.5f); sRt.anchorMax = new Vector2(0.5f, 0.5f);
        sRt.sizeDelta = new Vector2(1200, 150); sRt.anchoredPosition = Vector2.zero;

        // Yazıya Neon Glow Efekti (Shadow ile)
        Shadow glow = coinFlipText.gameObject.AddComponent<Shadow>();
        glow.effectColor = new Color(0, 1f, 1f, 0.6f);
        glow.effectDistance = new Vector2(0, 0); // Yayılma efekti için 0,0 ama Blur/Glow hissi

        // --- ARCADE LEGENDARY EGG ---
        GameObject eggGroup = new GameObject("LegendaryEgg");
        eggGroup.transform.position = new Vector3(0, 15f, -1.5f);
        
        currentEgg = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        currentEgg.transform.SetParent(eggGroup.transform);
        currentEgg.transform.localPosition = Vector3.zero;
        currentEgg.transform.localScale = new Vector3(2.6f, 3.2f, 2.6f);
        
        Material m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        Color darkVibe = new Color(0.12f, 0.05f, 0.18f); 
        m.SetColor("_BaseColor", darkVibe);
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", new Color(0.7f, 0, 1f) * 0.8f);
        m.SetFloat("_Smoothness", 0.7f);
        currentEgg.GetComponent<MeshRenderer>().material = m;
        Destroy(currentEgg.GetComponent<Collider>());

        // Neon Aura Katmanı
        GameObject aura = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        aura.transform.SetParent(eggGroup.transform);
        aura.transform.localPosition = Vector3.zero;
        aura.transform.localScale = new Vector3(2.8f, 3.4f, 2.8f);
        Material auraMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        auraMat.SetColor("_BaseColor", new Color(0.8f, 0, 1f, 0.08f));
        auraMat.SetFloat("_Surface", 1); 
        auraMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        auraMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        auraMat.SetInt("_ZWrite", 0);
        auraMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        auraMat.renderQueue = 3000;
        aura.GetComponent<MeshRenderer>().material = auraMat;
        Destroy(aura.GetComponent<Collider>());

        // Çentiği (Yıldırım / Dağ motifleri)
        for(int i=0; i<5; i++) {
            GameObject scale = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            scale.transform.SetParent(currentEgg.transform);
            float angle = i * 72f * Mathf.Deg2Rad;
            float y = Mathf.Sin(i * 45f) * 0.25f;
            scale.transform.localPosition = new Vector3(Mathf.Cos(angle) * 0.5f, y, Mathf.Sin(angle) * 0.5f);
            scale.transform.localScale = new Vector3(0.18f, 0.02f, 0.18f); // Düz ve geniş
            scale.transform.localRotation = Quaternion.LookRotation(scale.transform.localPosition) * Quaternion.Euler(90, 0, 0);
            
            Material sM = new Material(m);
            sM.SetColor("_BaseColor", new Color(0.05f, 0.05f, 0.08f));
            sM.SetColor("_EmissionColor", new Color(0.2f, 1f, 0.9f) * 1.5f); // Cyan
            scale.GetComponent<MeshRenderer>().material = sM;
            Destroy(scale.GetComponent<Collider>());
        }

        float t0 = 0;
        while(t0 < 1f) {
            t0 += Time.deltaTime * 3.5f;
            eggGroup.transform.position = Vector3.Lerp(new Vector3(0, 15f, -1.5f), new Vector3(0, 1.0f, -1.5f), Mathf.SmoothStep(0, 1, t0));
            eggGroup.transform.Rotate(0, 180f * Time.deltaTime, 0);
            yield return null;
        }

        float targetHold = 3.5f; // Hızlı 3.5 saniye

        eggHoldTime = 0;
        AudioClip crackSfx = GenerateEggCrackSound();

        // Kırmak için basılı tutma evresi
        while (eggHoldTime < targetHold) {
            float progress = eggHoldTime / targetHold;
            // ARCADE BAR EFFECT (Aggressive Pulse)
            float pulse = 1f + Mathf.Sin(Time.time * 8f) * 0.08f;
            if(neonFrameContainer) neonFrameContainer.transform.localScale = Vector3.one * pulse;
            
            // NEON FLICKER (Titreme Efekti)
            float flicker = 0.7f + Mathf.PerlinNoise(Time.time * 20f, 0) * 0.3f;
            foreach(var line in arcadeNeonLines) if(line) line.color = new Color(0, 0.9f, 1.0f, flicker);

            // RAINBOW FLOWING COLORS (Akan Renkler - HSV)
            float hue = (Time.time * 0.5f) % 1f;
            coinFlipText.color = Color.HSVToRGB(hue, 0.8f, 1f);

            if (isHoldingEgg) {
                eggHoldTime += Time.deltaTime;
                float spinSpeed = progress * 1200f + 50f;
                eggGroup.transform.Rotate(0, spinSpeed * Time.deltaTime, 0, Space.World);
                
                float shake = progress * 0.2f;
                eggGroup.transform.position = new Vector3(Random.Range(-shake, shake), 1.0f + Random.Range(-shake, shake), -1.5f + Random.Range(-shake, shake));
                currentEgg.transform.localScale = new Vector3(2.4f + progress * 0.5f, 3.4f - progress * 0.3f, 2.4f + progress * 0.5f);
                
                // Aydınlanma Enerjisi
                Color neonTarget = (currentPlayer == 0 ? p1Color : p2Color);
                m.SetColor("_EmissionColor", Color.Lerp(new Color(0.4f, 0, 0.8f), neonTarget, progress) * (2f + progress * 15f));
                
                if (Random.value < 0.12f && isSoundOn) audioSource.PlayOneShot(crackSfx, 0.6f);
            } else {
                eggHoldTime = Mathf.Max(0, eggHoldTime - Time.deltaTime);
                eggGroup.transform.position = Vector3.Lerp(eggGroup.transform.position, new Vector3(0, 1.0f, -1.5f), Time.deltaTime * 5f);
                currentEgg.transform.localScale = Vector3.Lerp(currentEgg.transform.localScale, new Vector3(2.4f, 3.4f, 2.4f), Time.deltaTime * 5f);
            }
            yield return null;
        }

        Color finalCol = (currentPlayer == 0 ? p1Color : p2Color);
        if(isSoundOn) audioSource.PlayOneShot(crackSfx, 1.6f);
        StartCoroutine(CameraShakeRoutine(0.7f, 1.5f));

        // Dijital Patlama (Sıradaki Oyuncu Renginde)
        for(int i=0; i<45; i++) {
            GameObject shard = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shard.transform.position = currentEgg.transform.position + Random.insideUnitSphere * 1.0f;
            shard.transform.localScale = Vector3.one * Random.Range(0.1f, 0.6f);
            shard.AddComponent<Rigidbody>().AddExplosionForce(1500f, currentEgg.transform.position, 12f);
            Material sM = new Material(m);
            sM.SetColor("_EmissionColor", finalCol * 10f);
            shard.GetComponent<MeshRenderer>().material = sM;
            Destroy(shard.GetComponent<Collider>()); Destroy(shard, 2.5f);
        }

        GameObject burst = new GameObject("Burst"); burst.transform.position = currentEgg.transform.position;
        Light l = burst.AddComponent<Light>(); l.color = finalCol; l.intensity = 250f; l.range = 70f;

        GameObject mRev = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        mRev.transform.position = eggGroup.transform.position; mRev.transform.localScale = new Vector3(1.1f, 1.1f, 1.1f);
        mRev.transform.rotation = Quaternion.Euler(90, 0, 0);
        Material mMat = new Material(Shader.Find("Universal Render Pipeline/Unlit")); mMat.color = finalCol;
        mRev.GetComponent<MeshRenderer>().material = mMat; Destroy(mRev.GetComponent<Collider>());

        Destroy(eggGroup);

        coinFlipText.text = (currentPlayer == 0 ? "TURUNCU" : "MAVİ") + " BAŞLIYOR!";
        coinFlipText.color = finalCol;
        // Kura bitince şeridi ve glow'u temizle/güncelle
        if(coinFlipText.transform.Find("StripBg")) Destroy(coinFlipText.transform.Find("StripBg").gameObject);
        foreach(var s in coinFlipText.GetComponents<Shadow>()) s.effectColor = finalCol * 0.5f;
        
        float fadeT = 0;
        Vector3 startCamPos = Camera.main.transform.position;
        Quaternion startCamRot = Camera.main.transform.rotation;
        
        while(fadeT < 3.0f) {
            fadeT += Time.deltaTime;
            float p = fadeT / 3.0f;
            mRev.transform.position += (Vector3.up * 4.5f + Vector3.back * 2.5f) * Time.deltaTime;
            mRev.transform.Rotate(480f * Time.deltaTime, 220f * Time.deltaTime, 180f * Time.deltaTime);
            l.intensity = Mathf.Lerp(250f, 0, p);
            
            if (p > 0.4f) {
                float cp = (p - 0.4f) * 1.66f;
                float bZ_val = (boardCenter != null) ? boardCenter.position.z : 0f;
                // --- REFERANS GÖRSEL (Screenshot 2) KAMERA AYARI ---
                Vector3 targetCamPos = is3DMode ? new Vector3(0, 32f, -6f) : new Vector3(0, 32f, 0f);
                Quaternion targetCamRot = Quaternion.Euler(is3DMode ? 80f : 90f, 0, 0);
                Camera.main.transform.position = Vector3.Lerp(startCamPos, targetCamPos, cp);
                Camera.main.transform.rotation = Quaternion.Lerp(startCamRot, targetCamRot, cp);
            }
            yield return null;
        }

        Destroy(burst); Destroy(mRev);
        SwitchState(GameState.Playing);
    }

    private AudioClip GenerateLetsPlay() {
        int sr = 44100; int len = (int)(sr * 1.5f); float[] d = new float[len];
        for (int i = 0; i < len; i++) {
            float t = (float)i / sr;
            float carrierFreq = 0; float modFreq = 0; float env = 0;
            
            // "LET"
            if (t < 0.22f) { 
                carrierFreq = 160f; modFreq = 320f; 
                env = Mathf.Sin((t / 0.22f) * Mathf.PI);
            } 
            // "S"
            else if (t < 0.35f) { 
                d[i] = (UnityEngine.Random.value - 0.5f) * 0.15f * Mathf.Sin(((t-0.22f)/0.13f) * Mathf.PI);
                continue;
            } 
            // "PLAY"
            else if (t > 0.45f && t < 0.9f) { 
                float pt = (t - 0.45f) / 0.45f;
                carrierFreq = Mathf.Lerp(140f, 300f, pt); // Pitch glide
                modFreq = carrierFreq * 1.5f; 
                env = Mathf.Sin(pt * Mathf.PI);
            } 
            else { continue; }

            // FM Synthesis vocoder (Robot Sesi)
            float val = Mathf.Sin(2f * Mathf.PI * carrierFreq * t + 1.2f * Mathf.Sin(2f * Mathf.PI * modFreq * t));
            d[i] = val * env * 0.35f;
        }
        AudioClip c = AudioClip.Create("LetsPlay", len, 1, sr, false); c.SetData(d, 0); return c;
    }

    private AudioClip GenerateWinSound() {
        int sr = 44100; int len = (int)(sr * 1.5f); float[] d = new float[len];
        float[] seq = { 523.25f, 659.25f, 783.99f, 1046.50f }; // C-Major Arpeggio Retro
        for (int i = 0; i < len; i++) {
            float t = (float)i / sr;
            int noteIdx = Mathf.Clamp((int)(t * 8f), 0, seq.Length - 1);
            float f = seq[noteIdx];
            float v = Mathf.Sin(2f * Mathf.PI * f * t) + Mathf.Sign(Mathf.Sin(2f * Mathf.PI * f * t)) * 0.15f;
            d[i] = v * 0.3f * Mathf.Exp(-(t - noteIdx*0.125f) * 10f); 
            if (noteIdx == seq.Length - 1) d[i] = v * 0.3f * Mathf.Exp(-(t - noteIdx*0.125f) * 2f); // sustain final note
            d[i] = Mathf.Clamp(d[i], -0.3f, 0.3f);
        }
        AudioClip c = AudioClip.Create("WinFanfare", len, 1, sr, false); c.SetData(d, 0); return c;
    }

    private AudioClip GenerateEggCrackSound() {
        int sr = 44100; int len = sr / 3; float[] d = new float[len];
        for (int i = 0; i < len; i++) {
            float t = (float)i / sr;
            // Short bursts of white noise with a high-pass feel
            float noise = (UnityEngine.Random.value * 2f - 1f) * 0.4f;
            d[i] = noise * Mathf.Exp(-t * 25f);
        }
        AudioClip c = AudioClip.Create("EggCrack", len, 1, sr, false); c.SetData(d, 0); return c;
    }

    private void UpdateBackgroundVisuals() {
        GameObject table = GameObject.Find("GameTable");
        if(table != null) {
            Material tableMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            // Masa Rengi: Arka plana göre kontrast ayarı
            if(isDarkMode) {
                tableMat.SetColor("_BaseColor", BgColor * 1.55f); // Masayı görünür kıl
            } else {
                tableMat.SetColor("_BaseColor", new Color(0.85f, 0.88f, 0.94f)); 
            }
            table.GetComponent<MeshRenderer>().material = tableMat;
        }
        
        GameObject floor = GameObject.Find("Floor");
        if(floor != null) {
            Material floorMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            floorMat.mainTexture = CreateAtmosphericTexture();
            floorMat.SetColor("_BaseColor", isDarkMode ? BgColor * 0.75f : Color.white);
            floor.GetComponent<MeshRenderer>().material = floorMat;
        }

        GameObject backdrop = GameObject.Find("Backdrop");
        if(backdrop != null) {
            Material subMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            // Arka Plan Gradı: Atmosferik derinlik (BgColor -> InEnd geçişi gibi)
            subMat.SetColor("_BaseColor", isDarkMode ? BgColor * 0.45f : BgColor * 0.95f);
            backdrop.GetComponent<MeshRenderer>().material = subMat;
        }

        // --- PREMİUM ATMOSFER GÜNCELLEMESİ (PARÇACIK RENKLERİ) ---
        GameObject stardustParent = GameObject.Find("StardustParent");
        if(stardustParent != null) {
            Color dustCol = envThemes[currentEnvThemeIndex].lineCol;
            foreach(Transform t in stardustParent.transform) {
                Material m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                m.SetColor("_BaseColor", dustCol * (t.name == "Stardust" ? 0.6f : 0.35f));
                if(t.name == "DigitalShard") {
                    m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", dustCol * 0.8f);
                }
                t.GetComponent<MeshRenderer>().material = m;
            }
        }
    }

    private Texture2D CreateAtmosphericTexture() {
        Texture2D tex = new Texture2D(128, 128);
        Color[] p = new Color[128 * 128];
        Color themeRim = envThemes[currentEnvThemeIndex].lineCol;
        for (int y = 0; y < 128; y++) {
            for (int x = 0; x < 128; x++) {
                // Enerji Izgarası (Grid) ve Köşe Işımaları
                bool isBorder = x % 64 == 0 || y % 64 == 0;
                float dist = Vector2.Distance(new Vector2(x, y), new Vector2(64, 64)) / 64f;
                Color c = isBorder ? new Color(themeRim.r, themeRim.g, themeRim.b, 0.15f) : new Color(0, 0, 0, 0);
                // Hafif toz bulutu / Nebulae efekti (Procedural Noise simülasyonu)
                float noise = (Mathf.Sin(x * 0.1f) + Mathf.Cos(y * 0.1f)) * 0.02f;
                p[y * 128 + x] = c + new Color(themeRim.r, themeRim.g, themeRim.b, Mathf.Max(0, noise));
            }
        }
        tex.SetPixels(p); tex.Apply();
        return tex;
    }
    
    private void UpdateCameraMode() {
        if (Camera.main == null) return;
        
        Camera.main.clearFlags = CameraClearFlags.SolidColor;
        Camera.main.backgroundColor = BgColor;
        Camera.main.farClipPlane = 100f; // Hiçbir mıknatıs uzağa gidip kaybolmaz

        // --- LAUNCHER GÖRÜNÜRLÜĞÜ (2D'DE GİZLE) ---
        if(p1Launcher) p1Launcher.SetActive(is3DMode);
        if(p2Launcher) p2Launcher.SetActive(is3DMode);

        if (is3DMode) {
            Camera.main.orthographic = false;
            Camera.main.fieldOfView = 55f;
            // --- REFERANS GÖRSEL (Screenshot 2) KAMERA AYARI ---
            Camera.main.transform.position = new Vector3(0, 32f, -6f);
            Camera.main.transform.rotation = Quaternion.Euler(80f, 0, 0);
            
            // --- UNIFORM BACKGROUND: 3D'de de masayı gizle, saf arkaplan (BgColor) dolsun ---
            GameObject gt = GameObject.Find("GameTable"); if (gt) gt.GetComponent<MeshRenderer>().enabled = false;
            GameObject bs = GameObject.Find("BoardSurface"); if (bs) bs.GetComponent<MeshRenderer>().enabled = false;
        } else {
            Camera.main.orthographic = true;
            Camera.main.orthographicSize = 16.0f; 
            Camera.main.transform.position = new Vector3(0, 32f, 0f);
            Camera.main.transform.rotation = Quaternion.Euler(90f, 0, 0); 
            
            // --- 2D'DE MASA VE YÜZEYİ GİZLE (TEK RENK ARKA PLAN İÇİN) ---
            GameObject gt = GameObject.Find("GameTable"); if (gt) gt.GetComponent<MeshRenderer>().enabled = false; 
            GameObject bs = GameObject.Find("BoardSurface"); if (bs) bs.GetComponent<MeshRenderer>().enabled = false;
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
    private void ShowWinScreen(string m, Color winColor) { 
        winText.text = m; 
        winText.color = new Color(0.1f, 0.65f, 1f); // PARLAK MAVİ YAZI
        SwitchState(GameState.GameOver); 
        StartCoroutine(VictoryCelebration(winColor));
    }
    
    private IEnumerator VictoryCelebration(Color winColor) {
        // --- COŞKULU ZAFER SESİ ---
        if(isSoundOn && audioSource && winSound) {
            audioSource.PlayOneShot(winSound, 1.3f);
            for(int k=0; k<12; k++) {
                if(clickSound) audioSource.PlayOneShot(clickSound, 0.5f);
                yield return new WaitForSeconds(0.08f);
            }
        }

        // --- KONFETİ, KUPALAR VE YILDIZLAR (EMOJİ PAKETİ) ---
        string[] emojis = { "🏆", "⭐", "🎉", "🎊", "✨", "💎" };
        for(int i=0; i<50; i++) {
            GameObject pop = new GameObject("VictoryEmoji");
            pop.transform.SetParent(winPanel.transform);
            Text t = pop.AddComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (t.font == null) t.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            t.text = emojis[UnityEngine.Random.Range(0, emojis.Length)];
            t.fontSize = (t.text == "🏆") ? 65 : 45;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = (i % 2 == 0) ? winColor : Color.white;
            if (t.text == "🏆") t.color = new Color(1f, 0.85f, 0f); // Altın kupa

            RectTransform rt = pop.GetComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(UnityEngine.Random.Range(-550, 550), UnityEngine.Random.Range(-450, 450));
            rt.sizeDelta = new Vector2(100, 100);
            
            StartCoroutine(AnimateVictoryPop(rt, t));
            yield return new WaitForSeconds(0.035f);
        }
    }

    private IEnumerator AnimateVictoryPop(RectTransform rt, Text txt) {
        float t = 0; Vector2 startScale = Vector2.zero; Vector3 startRot = new Vector3(0,0, UnityEngine.Random.Range(0, 360));
        while(t < 1f) {
            t += Time.deltaTime * 1.8f;
            rt.localScale = Vector2.Lerp(startScale, Vector2.one * 2.5f, t);
            rt.localEulerAngles = startRot + new Vector3(0,0, t * 250f);
            txt.color = new Color(txt.color.r, txt.color.g, txt.color.b, 1f - t);
            yield return null;
        }
        Destroy(rt.gameObject);
    }

    private void UpdateFieldVisuals() {
        GameObject table = GameObject.Find("GameTable");
        GameObject floor = GameObject.Find("Floor");
        if(table == null) return;
        
        Material mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        mat.color = BgColor;
        
        table.GetComponent<MeshRenderer>().material = mat;
        if(floor) floor.GetComponent<MeshRenderer>().material = mat;
    }

    private Texture2D GenerateInnerTexture() {
        int res = 512;
        Texture2D tex = new Texture2D(res, res);
        Color[] p = new Color[res * res];
        
        EnvTheme t = envThemes[currentEnvThemeIndex];
        
        for(int y=0; y<res; y++) {
            for(int x=0; x<res; x++) {
                float ndX = (float)x / res; float ndY = (float)y / res;
                float dist = Vector2.Distance(new Vector2(ndX, ndY), new Vector2(0.5f, 0.5f)); // 0 = Center, 0.5 = Edge
                
                // Mükemmel Yumuşak Geçiş (Smoothstep) Arka plana tam kaynaşması için
                float blend = Mathf.SmoothStep(0f, 1f, dist * 2f); 
                p[y*res+x] = Color.Lerp(t.inStart, t.bgColor, blend);
            }
        }
        tex.SetPixels(p); tex.Apply();
        return tex;
    }
    
    public int GetCurrentPlayer() => currentPlayer;
    public bool IsGameActive() => currentState == GameState.Playing;
}
