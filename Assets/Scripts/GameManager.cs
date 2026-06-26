using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using System.Linq;
using Unity.Netcode;
using Unity.Services.Core;
using Unity.Services.Authentication;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using Unity.Networking.Transport.Relay;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using Unity.Netcode.Transports.UTP;
using Random = UnityEngine.Random;

public enum GameState { MainMenu, ModeSelect, OnlineRoomSelect, CustomMatch, Rules, Settings, Matchmaking, CoinFlip, Playing, GameOver, LobbyBrowser }
public enum BoardShape { Circle, Ellipse, Square, Triangle, Star }
public enum BoardSize { Small, Normal, Large }

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    public GameState currentState { 
        get => _localState; 
        set => _localState = value; 
    }
    private GameState _localState = GameState.MainMenu;

    public int currentPlayer { 
        get => _localPlayer; 
        set => _localPlayer = value; 
    }
    private int _localPlayer = 0;
    private int winnerIndex_Global = -1;
    public int lastPlacedPlayerIndex = -1; // Tahtanın dengesini bozan (son taşı koyan) oyuncuyu takip eder
    private Color currentWinColor = Color.white; // Kazanan oyuncunun tema rengi
    
    public float clusterDistance => Magnet.ActivationThreshold * 0.85f;
    public int magnetsPerPlayer = 10;
    public BoardShape currentShape = BoardShape.Ellipse;
    public BoardSize currentSize = BoardSize.Normal;

    public Transform boardCenter;
    public GameObject magnetPrefab;

    private RectTransform hoveredBtn = null;
    private Color originalOutlineCol;

    public string p1Name = "TURUNCU";
    public string p2Name = "MAVİ";
    public string p3Name = "KIRMIZI";
    public string p4Name = "YEŞİL";
    
    public int activePlayerCount = 2;

    public bool isDarkMode = true;
    public bool isOnlineMode = false;
    private bool isJoining = false; 
    public bool is3DMode = false;

    private List<Magnet> allMagnets = new List<Magnet>();
    private bool isGameOver = false;

    private struct EnvTheme {
        public string name; public Color bgColor; public Color inStart; public Color inEnd; public Color lineCol;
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

    private Color BgColor => Color.black;
    private Color TextColor => isDarkMode ? new Color(0.98f, 0.98f, 0.98f, 1f) : new Color(0.01f, 0.03f, 0.08f, 1f);
    private Color TopBarColor => isDarkMode ? new Color(0.15f, 0.06f, 0.25f, 1f) : new Color(0.88f, 0.92f, 0.96f, 1f);
    private Color CapsuleColor => isDarkMode ? new Color(1f, 1f, 1f, 0.035f) : new Color(1f, 1f, 1f, 0.92f);
    
    private float globalTimer = 600f; // 10 dakika
    private float turnTimer = 20f;
    private Coroutine boardBoundaryAnim;

    private GameObject mainMenuPanel, modeSelectPanel, onlineRoomSelectPanel, customMatchPanel, rulesPanel, settingsPanel, matchmakingPanel, coinFlipPanel, winPanel, lobbyBrowserPanel, quitMatchButton;
    private GameObject topBar; // Çevrimdışı modda yana alınacak
    private GameObject currentEgg;
    private bool isHoldingEgg;
    private float eggHoldTime;
    private List<GameObject> gameplayUIElements = new List<GameObject>();
    private bool isSoundOn = true;
    private AudioSource ambientSource;

    private Text p1CountText, p2CountText, p3CountText, p4CountText, globalTimerText, turnTimerText, siradaLbl, matchmakingText, winText, winSubtitleText, coinFlipText;
    private GameObject bStrip;
    private Image topTurnStrip, bottomTurnStrip;
    private Dictionary<RectTransform, UnityEngine.Events.UnityAction> customButtons = new Dictionary<RectTransform, UnityEngine.Events.UnityAction>();
    private LineRenderer boardLR;
    private LineRenderer boardGlowLR;
    private Coroutine turnAnim;
    private Coroutine stardustAnim;
    private Magnet heldMagnet;
    private AudioSource audioSource;
    private GameObject p1Launcher, p2Launcher, p3Launcher, p4Launcher;
    private AudioClip placeSound, clusterSound, clickSound, winSound, introChimeSound, powerUpSound, failSound, introBubbleSound, gameStartSound;
    private List<Image> ruleDots = new List<Image>();
    private List<Image> ruleChaseLights = new List<Image>();
    private Coroutine rulesChaseLightsCoroutine;
    private float winScreenTime = 0f;

    // İstatistik Değişkenleri
    private int[] statTotalMoves = new int[4];
    private int[] statClusterEaten = new int[4];
    private int[] statMagnetsReceived = new int[4];
    private float[] statFastestMove = new float[4] { 999f, 999f, 999f, 999f };
    private float[] statTotalMoveTime = new float[4];
    private float currentTurnStartTime = 0f;

    // Hızlı Mesaj Sistemi
    private string[] quickMessages = { "👋 Selam!", "👏 İyi hamle!", "😂 Hahaha!", "😱 Olamaz!", "🔥 Yakıyorsun!", "😤 Acele et!", "🍀 Şanslısın!", "🎉 GG!" };
    private GameObject quickMessageMenu;
    private Text floatingMessageText;
    private Coroutine messageFadeRoutine;
    private GameObject statsPanel;

    private bool IsInsideVortex(Vector3 pos) {
        // Elips boyutu = GetBoardRadius() * xMod/zMod + margin
        // Varsayılan: r=4.3, xMod=1.65, zMod=2.4 → yarıçaplar: 7.1, 10.3
        // +1.5 marjin ile yıldızlar elipsin kesinlikle dışında kalır
        float a = 8.6f; // X yarıçapı (7.1 + 1.5)
        float b = 11.8f; // Z yarıçapı (10.3 + 1.5)
        float x = pos.x; float z = pos.z;
        return (x*x)/(a*a) + (z*z)/(b*b) < 1.0f;
    }
    private Color p1Color = new Color(0.9f, 0.4f, 0.0f); // Turuncu: koyu turuncu (sarıya kaçmaması için)
    private Color p2Color = new Color(0.0f, 0.95f, 1.0f);
    private Color p3Color = new Color(1.0f, 0.05f, 0.05f);
    private Color p4Color = new Color(0.1f, 0.9f, 0.1f); // Yeşil daha canlı yapıldı
    private Color placedColor = Color.white; 
    private float p1OrderZ, p2OrderZ, p3OrderX, p4OrderX; 
    private bool[] playerActiveStatus = new bool[4] { true, true, true, true };
    private Dictionary<ulong, int> clientIdToPlayerIdx = new Dictionary<ulong, int>();
    private int[] networkScores = new int[4] { 20, 20, 0, 0 }; 
    private int[] finalScores = new int[4] { -1, -1, -1, -1 };
    private bool isManuallyExiting = false;
    private Text chatCooldownText;

    public bool IsServer => NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void AutoBoot() {
        if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() == null) {
            var esGo = new GameObject("EventSystem (Auto)");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            DontDestroyOnLoad(esGo);
        }

        if (UnityEngine.Object.FindAnyObjectByType<GameManager>() == null) {
            GameObject go = new GameObject("GameManager (Auto)");
            go.AddComponent<GameManager>();
            DontDestroyOnLoad(go);
        }

        if (NetworkManager.Singleton == null) {
            var nmGo = new GameObject("NetworkManager (Auto)");
            var nm = nmGo.AddComponent<NetworkManager>();
            var transport = nmGo.AddComponent<UnityTransport>();
            
            nm.NetworkConfig = new NetworkConfig();
            nm.NetworkConfig.NetworkTransport = transport;
            nm.NetworkConfig.ConnectionApproval = false;
            nm.NetworkConfig.EnableSceneManagement = false; 
            
            GameObject mPrefab = Resources.Load<GameObject>("MagnetPrefab");
            if (mPrefab != null) {
                nm.NetworkConfig.Prefabs.Add(new NetworkPrefab { Prefab = mPrefab });
            }
            DontDestroyOnLoad(nmGo);
        }
    }

    private void Awake() {
        Instance = this;
        // İsimler Awake'de set ediliyor, renkler field initializer'da
        p1Name = "TURUNCU"; p2Name = "MAVİ"; p3Name = "KIRMIZI"; p4Name = "YEŞİL";
    }

    private void Start()
    {
        _ = InitUnityServices();
        audioSource = gameObject.AddComponent<AudioSource>();
        placeSound = GeneratePlaceSound();
        clusterSound = GenerateClusterSound();
        clickSound = GenerateClickSound();
        winSound = GenerateWinSound();
        introChimeSound = GenerateIntroChime();
        powerUpSound = GeneratePowerUpSound();
        failSound = GenerateFailSound();
        introBubbleSound = GenerateIntroBubbleSound();
        gameStartSound = GenerateGameStartJingle();

        currentEnvThemeIndex = 0; 

        ambientSource = gameObject.AddComponent<AudioSource>();
        ambientSource.clip = GenerateAmbientMusic();
        ambientSource.loop = true;
        ambientSource.volume = 1.0f; // BGM sesi maksimuma çekildi
        ambientSource.spatialBlend = 0f; // 2D ses
        ambientSource.Play();
        Debug.Log("Procedural BGM Başlatıldı.");

        if (NetworkManager.Singleton != null) {
            NetworkManager.Singleton.OnClientDisconnectCallback += (clientId) => {
                if (currentState == GameState.Matchmaking) {
                    if(matchmakingText) matchmakingText.text = "BAĞLANTI KOPTU!";
                    Invoke(nameof(ForceReturnToMenu), 2.5f);
                } else if (currentState == GameState.Playing) {
                    // Host çıkarsa (server kapanırsa) tüm client'lar kazanmış sayılır
                    if (!IsServer) {
                        int myIdx = GetMyPlayerIndex();
                        Color myColor = GetPlayerColor(myIdx);
                        playerActiveStatus[0] = false;
                        ShowForfeitWin("RAKİBİNİZ AYRILDI!\nTEBRİKLER, KAZANDINIZ!", myColor);
                    }
                    // Server tarafı için OnClientDisconnected devreye girer
                }
            };
        }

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

    private void ForceReturnToMenu() {
        Debug.Log("Sistem Sıfırlanıyor: Ana Menüye Dönülüyor...");
        StopAllCoroutines();
        RestartVisualCoroutines();
        isOnlineMode = false;
        isJoining = false;
        isGameOver = false;
        isDropping = false;
        currentPlayer = 0;
        lastPlacedPlayerIndex = -1;
        globalTimer = 600f;
        turnTimer = 20f;
        if (_currentLobby != null) {
            try { LobbyService.Instance.RemovePlayerAsync(_currentLobby.Id, AuthenticationService.Instance.PlayerId); } catch {}
            _currentLobby = null;
        }

        if(NetworkManager.Singleton != null) {
            NetworkManager.Singleton.Shutdown();
            // Eski callback'leri temizle
            NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
        }
        
        // Tüm sahadaki magnetleri temizle
        var oldMags = UnityEngine.Object.FindObjectsByType<Magnet>(FindObjectsInactive.Include);
        foreach(var m in oldMags) {
            if (m != null) Destroy(m.gameObject);
        }
        allMagnets.Clear();

        SwitchState(GameState.MainMenu);
    }

    private async System.Threading.Tasks.Task InitUnityServices() {
        try {
            InitializationOptions options = new InitializationOptions();
#if UNITY_EDITOR
            if (ParrelSync.ClonesManager.IsClone()) {
                options.SetProfile("Klon_" + System.Guid.NewGuid().ToString().Substring(0, 5)); 
            } else {
                options.SetProfile("Host_" + System.Guid.NewGuid().ToString().Substring(0, 5));
            }
#endif
            await UnityServices.InitializeAsync(options);
            if (!AuthenticationService.Instance.IsSignedIn)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();

            string lastLobbyId = PlayerPrefs.GetString("LastCreatedLobbyId", "");
            if (!string.IsNullOrEmpty(lastLobbyId)) {
                try { await LobbyService.Instance.DeleteLobbyAsync(lastLobbyId); } catch { }
                PlayerPrefs.DeleteKey("LastCreatedLobbyId");
            }
        } catch (Exception e) {
            Debug.LogError("Unity Services Error: " + e.Message);
        }
    }

    // StartOfflineGame kaldırıldı

    private AudioClip GeneratePlaceSound() {
        int sr = 44100; int len = sr / 4; float[] d = new float[len];
        float phase = 0f;
        for (int i = 0; i < len; i++) {
            float t = (float)i / sr;
            float freq = Mathf.Lerp(600f, 1200f, t * 8f);
            if (t > 0.08f) freq = Mathf.Lerp(1200f, 300f, (t - 0.08f) * 6f);
            phase += 2f * Mathf.PI * freq / sr;
            float tri = Mathf.PingPong(phase / Mathf.PI, 2f) - 1f;
            float sine = Mathf.Sin(phase);
            float wave = sine * 0.6f + tri * 0.4f;
            d[i] = wave * 0.45f * Mathf.Exp(-t * 10f);
        }
        AudioClip c = AudioClip.Create("Place", len, 1, sr, false); c.SetData(d, 0); return c;
    }

    private AudioClip GenerateClusterSound() {
        int sr = 44100; int len = (int)(sr * 0.35f); float[] d = new float[len];
        float phase = 0f;
        for (int i = 0; i < len; i++) {
            float t = (float)i / sr;
            // Fun springy/bouncy retro frequency modulation
            float baseFreq = Mathf.Lerp(600f, 150f, t * 5f);
            float vibrato = Mathf.Sin(t * Mathf.PI * 45f) * 90f; // Snappy 22.5Hz vibrato
            float freq = baseFreq + vibrato;
            phase += 2f * Mathf.PI * freq / sr;
            
            // Retro square / triangle blend
            float sq = Mathf.Sign(Mathf.Sin(phase));
            float tri = Mathf.PingPong(phase / Mathf.PI, 2f) - 1f;
            float wave = Mathf.Lerp(sq, tri, 0.4f);
            
            // Envelope: snappy attack, quick exponential decay
            float env = Mathf.Exp(-t * 12f);
            d[i] = wave * 0.28f * env;
        }
        AudioClip c = AudioClip.Create("Cluster", len, 1, sr, false); c.SetData(d, 0); return c;
    }

    private AudioClip GenerateClickSound() {
        int sr = 44100; int len = sr / 20; float[] d = new float[len];
        float phase = 0f;
        for (int i = 0; i < len; i++) {
            float t = (float)i / sr;
            float freq = Mathf.Lerp(900f, 600f, t * 100f);
            phase += 2f * Mathf.PI * freq / sr;
            d[i] = Mathf.Sin(phase) * 0.1f * Mathf.Exp(-t * 220f);
        }
        AudioClip c = AudioClip.Create("Click", len, 1, sr, false); c.SetData(d, 0); return c;
    }

    private AudioClip GenerateAmbientMusic() {
        int sr = 44100; int len = sr * 8; float[] d = new float[len];
        float[] bassline = { 130.81f, 130.81f, 196.00f, 196.00f, 220.00f, 220.00f, 174.61f, 174.61f };
        for (int i = 0; i < len; i++) {
            float t = (float)i / sr;
            int bar = Mathf.Clamp((int)t, 0, bassline.Length - 1);
            float baseFreq = bassline[bar];
            float bass = (Mathf.PingPong(t * baseFreq, 1f) * 2f - 1f) * 0.15f;
            
            float arpTime = t * 4.5f;
            int arpStep = (int)arpTime % 4;
            float arpFreq = baseFreq * 2f;
            if (arpStep == 1) arpFreq = baseFreq * 2.5f;
            else if (arpStep == 2) arpFreq = baseFreq * 3f;
            else if (arpStep == 3) arpFreq = baseFreq * 4f;
            
            float arpEnv = Mathf.Exp(-(arpTime - (int)arpTime) * 4f);
            float arpWave = Mathf.Sin(2f * Mathf.PI * arpFreq * t) * 0.035f * arpEnv;
            
            d[i] = (bass + arpWave) * 1.10f; // Sesi bir kez daha 2.5 katına çıkardık (eski değer 0.44f)
        }
        AudioClip c = AudioClip.Create("Ambient", len, 1, sr, false); c.SetData(d, 0); return c;
    }

    private AudioClip GenerateIntroChime() {
        int sr = 44100; int len = (int)(sr * 0.22f); float[] d = new float[len];
        float phase = 0f;
        for (int i = 0; i < len; i++) {
            float t = (float)i / sr;
            // Cute rising arcade slide/chirp
            float freq = Mathf.Lerp(350f, 900f, Mathf.Pow(t / 0.22f, 1.3f));
            phase += 2f * Mathf.PI * freq / sr;
            
            // Retro square/triangle mix for arcade texture
            float sq = Mathf.Sign(Mathf.Sin(phase));
            float tri = Mathf.PingPong(phase / Mathf.PI, 2f) - 1f;
            float wave = Mathf.Lerp(sq, tri, 0.5f);
            
            float env = Mathf.Exp(-t * 18f); // Fast decay
            d[i] = wave * 0.22f * env;
        }
        AudioClip c = AudioClip.Create("IntroChime", len, 1, sr, false); c.SetData(d, 0); return c;
    }

    private AudioClip GeneratePowerUpSound() {
        int sr = 44100; 
        float duration = 1.3f; 
        int len = (int)(sr * duration); 
        float[] d = new float[len];
        
        // Pentatonic scale arpeggio rising up for a triumphant arcade feel
        float[] frequencies = { 261.63f, 293.66f, 329.63f, 392.00f, 440.00f, 523.25f, 587.33f, 659.25f, 783.99f, 880.00f, 1046.50f };
        float noteSpacing = 0.07f; 
        
        for (int i = 0; i < len; i++) {
            float t = (float)i / sr;
            float sampleVal = 0f;
            
            for (int n = 0; n < frequencies.Length; n++) {
                float noteStartTime = n * noteSpacing;
                if (t >= noteStartTime) {
                    float noteTime = t - noteStartTime;
                    float attack = Mathf.Clamp01(noteTime / 0.01f); 
                    float decay = Mathf.Exp(-noteTime * 6f); 
                    float env = attack * decay;
                    
                    float freq = frequencies[n];
                    float vib = 1f + 0.015f * Mathf.Sin(noteTime * Mathf.PI * 30f);
                    float phase = 2f * Mathf.PI * freq * vib * noteTime;
                    
                    float sq = Mathf.Sign(Mathf.Sin(phase));
                    float sub = Mathf.Sin(phase * 0.5f);
                    float tri = Mathf.PingPong(phase / Mathf.PI, 2f) - 1f;
                    
                    float wave = sq * 0.5f + sub * 0.25f + tri * 0.25f;
                    sampleVal += wave * env * 0.18f;
                }
            }
            d[i] = sampleVal * Mathf.Clamp01((duration - t) / 0.3f);
        }
        AudioClip c = AudioClip.Create("PowerUp", len, 1, sr, false); c.SetData(d, 0); return c;
    }

    private AudioClip GenerateFailSound() {
        int sr = 44100; int len = (int)(sr * 0.4f); float[] d = new float[len];
        for (int i = 0; i < len; i++) {
            float t = (float)i / sr;
            float freq = Mathf.Lerp(400f, 100f, t * 4f);
            float wave = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * freq * t));
            d[i] = wave * 0.15f * Mathf.Exp(-t * 8f);
        }
        AudioClip c = AudioClip.Create("Fail", len, 1, sr, false); c.SetData(d, 0); return c;
    }

    public Color GetPlayerColor(int index) {
        if (index == 0) return p1Color; 
        if (index == 1) return p2Color; 
        if (index == 2) return p3Color; 
        if (index == 3) return p4Color;
        return Color.white;
    }

    public string GetPlayerName(int index) {
        if (index == 0) return p1Name;
        if (index == 1) return p2Name;
        if (index == 2) return p3Name;
        if (index == 3) return p4Name;
        return "OYUNCU";
    }

    private void Setup3DScene() {
        if (Camera.main == null) return;
        
        // Ses duyulması için AudioListener kontrolü
        if (Camera.main.GetComponent<AudioListener>() == null) {
            Camera.main.gameObject.AddComponent<AudioListener>();
        }
        
        if(GameObject.Find("GameTable") == null) {
            GameObject table = GameObject.CreatePrimitive(PrimitiveType.Cube);
            table.name = "GameTable"; table.transform.position = new Vector3(0, -0.4f, 0);
            table.transform.localScale = new Vector3(35f, 0.5f, 35f);
            
            Material tableMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            tableMat.SetColor("_BaseColor", new Color(0.06f, 0.07f, 0.1f));
            tableMat.SetFloat("_Smoothness", 0.5f);
            tableMat.SetFloat("_Metallic", 0.3f);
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
            backdrop.name = "Backdrop"; backdrop.transform.position = new Vector3(0, -30f, 0); 
            backdrop.transform.localScale = new Vector3(300f, 300f, 1f);
            backdrop.transform.rotation = Quaternion.Euler(90, 0, 0);
            Destroy(backdrop.GetComponent<Collider>());
        }

        // Eski yıldızları temizle ve yeniden oluştur
        GameObject p = GameObject.Find("StardustParent");
        if (p == null) {
            p = new GameObject("StardustParent");
        } else {
            foreach (Transform t in p.transform) Destroy(t.gameObject);
        }
        
        for(int i=0; i<215; i++) {
            GameObject s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            s.name = "Stardust"; s.transform.SetParent(p.transform);
            
            // Yıldızları masanın hemen üstünde oluştur (masa üst yüz Y=-0.15)
            Vector3 sPos = new Vector3(Random.Range(-25f,25f), -0.12f, Random.Range(-25f,25f));

            s.transform.position = sPos;
            float size = Random.Range(0.15f, 0.5f);
            s.transform.localScale = Vector3.one * size;
            Destroy(s.GetComponent<Collider>());
            Material sMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            Color[] colors = { Color.white, Color.cyan, new Color(1f, 0.8f, 0.2f), new Color(0.8f, 0.5f, 1f), Color.red, Color.green, new Color(0.5f, 1f, 0.6f) };
            Color starCol = colors[Random.Range(0, colors.Length)];
            sMat.SetColor("_BaseColor", starCol * Random.Range(1.0f, 2.0f));
            sMat.EnableKeyword("_EMISSION");
            sMat.SetColor("_EmissionColor", starCol * Random.Range(2.5f, 4.5f));
            s.GetComponent<MeshRenderer>().material = sMat;
        }
        stardustAnim = StartCoroutine(AnimateStardust(p.transform));

        // Füze atarlar iptal edildi (kullanıcı isteği)
        // if(p1Launcher == null) p1Launcher = CreateLauncher(0);
        // if(p2Launcher == null) p2Launcher = CreateLauncher(1);
        // if(p3Launcher == null) p3Launcher = CreateLauncher(2);
        // if(p4Launcher == null) p4Launcher = CreateLauncher(3);

        UpdateFieldVisuals();

        float bZPos = (boardCenter != null) ? boardCenter.position.z : 0f;
        float bXPos = (boardCenter != null) ? boardCenter.position.x : 0f;
        
        // Oyuncu sayısına göre kamerayı ayarla (Sahayı daraltmamak için uzaklaştır)
        float camDist = 38f;
        float camX = 0f;
        if (activePlayerCount == 3) { camDist = 42f; camX = 2.5f; } // 3 kişilikte sağdaki oyuncuya yer açmak için kamerayı sağa kaydır (oyun sola kayar)
        else if (activePlayerCount == 4) camDist = 46f;
        
        Camera.main.transform.position = new Vector3(camX, camDist, -7f);
        Camera.main.transform.rotation = Quaternion.Euler(80f, 0, 0);
        Camera.main.fieldOfView = 48f;

        
        p1OrderZ = bZPos - 15.0f; 
        p2OrderZ = bZPos + 15.0f; 
        p3OrderX = bXPos - 15.0f;
        p4OrderX = bXPos + 15.0f;
        float launcherZ = 10.2f; 

        if(p1Launcher) p1Launcher.transform.position = new Vector3(0, 0.7f, bZPos - launcherZ);
        if(p2Launcher) p2Launcher.transform.position = new Vector3(0, 0.7f, bZPos + launcherZ);
        if(p3Launcher) p3Launcher.transform.position = new Vector3(bXPos - launcherZ, 0.7f, 0);
        if(p4Launcher) p4Launcher.transform.position = new Vector3(bXPos + launcherZ, 0.7f, 0);
    }

    private IEnumerator DelayedReturnToLobby(string warningMessage = "") {
        yield return new WaitForSeconds(2f);
        SwitchState(GameState.LobbyBrowser);
        if (!string.IsNullOrEmpty(warningMessage) && warningText != null) {
            warningText.text = warningMessage;
        }
    }

    private void CreateDisconnectPopup(string msg) {
        GameObject popup = CreateSolidPanel(lobbyBrowserPanel.transform, "DisconnectPopup", new Color(0.04f, 0.05f, 0.12f, 0.95f));
        popup.transform.SetAsLastSibling();
        
        CreateElegantText(popup.transform, msg, new Vector2(0, 50), 40, Color.white, 600, 300, false, false, TextAnchor.MiddleCenter);
        CreateGlassButton(popup.transform, "TAMAM", new Vector2(0, -120), () => {
            Destroy(popup);
        }, 300, 80, 32);
    }

    private Sprite CreateGradientCapsuleSprite(Color topCol, Color botCol, int width=140, int height=90) {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        float radius = Mathf.Min(width, height) / 2f;
        for (int y = 0; y < height; y++) {
            Color c = Color.Lerp(botCol, topCol, (float)y / (height - 1));
            for (int x = 0; x < width; x++) {
                float dx = 0, dy = 0;
                if (x < radius) dx = radius - x;
                else if (x > width - radius) dx = x - (width - radius);
                if (y < radius) dy = radius - y;
                else if (y > height - radius) dy = y - (height - radius);
                
                float d = Mathf.Sqrt(dx*dx + dy*dy);
                if (d > radius) tex.SetPixel(x, y, Color.clear);
                else {
                    float a = Mathf.Clamp01(radius - d + 0.5f);
                    tex.SetPixel(x, y, new Color(c.r, c.g, c.b, c.a * a));
                }
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f));
    }

    private void CreateRoomClosedOverlay() {
        // Yarı saydam arka plan (oda listesi) görünür kalır
        Canvas cv = UnityEngine.Object.FindAnyObjectByType<Canvas>();
        if (cv == null) return;
        
        GameObject overlay = new GameObject("RoomClosedOverlay");
        overlay.transform.SetParent(cv.transform, false); // Ölçeğin bozulmaması için false
        overlay.transform.SetAsLastSibling();
        Image overlayBg = overlay.AddComponent<Image>();
        overlayBg.color = new Color(0.02f, 0.02f, 0.08f, 0.5f); // Daha şeffaf, arkadaki renkleri öldürmeyen bir ton
        RectTransform oRt = overlay.GetComponent<RectTransform>();
        oRt.anchorMin = Vector2.zero; oRt.anchorMax = Vector2.one; oRt.offsetMin = oRt.offsetMax = Vector2.zero;
        
        // Şık uyarı kartı
        GameObject card = new GameObject("WarningCard");
        card.transform.SetParent(overlay.transform, false);
        Image cardImg = card.AddComponent<Image>();
        cardImg.sprite = GetRoundedSprite(); cardImg.type = Image.Type.Sliced;
        cardImg.color = new Color(0.06f, 0.06f, 0.14f, 0.7f); // Arka plan rengi daha soft, çerçeve yok
        RectTransform cardRt = card.GetComponent<RectTransform>();
        cardRt.anchorMin = cardRt.anchorMax = cardRt.pivot = new Vector2(0.5f, 0.5f);
        cardRt.anchoredPosition = new Vector2(0, 60);
        cardRt.sizeDelta = new Vector2(800, 400);
        
        // Ana mesaj
        Text mainMsg = CreateElegantText(card.transform, "ODANIZ KAPATILDI!", new Vector2(0, 90), 52, new Color(1f, 0.25f, 0.2f), 750, 80, true, true);
        mainMsg.horizontalOverflow = HorizontalWrapMode.Wrap;
        
        // Alt mesaj
        Text subMsg = CreateElegantText(card.transform, "Yeni bir oda kurabilir veya listedeki diğer odalara katılabilirsiniz.", new Vector2(0, 0), 32, new Color(0.8f, 0.8f, 0.9f, 0.9f), 700, 100, false);
        subMsg.horizontalOverflow = HorizontalWrapMode.Wrap;
        subMsg.lineSpacing = 1.3f;
        
        // Kapat butonu (ANLADIM)
        GameObject closeBtn = CreateGlassButton(card.transform, "ANLADIM", new Vector2(0, -100), () => {
            Destroy(overlay);
        }, 400, 100, 36);
        closeBtn.GetComponent<Image>().color = new Color(1f, 0.35f, 0.1f, 1f); // Tamamen opak
        closeBtn.GetComponent<Outline>().effectColor = new Color(1f, 0.6f, 0.2f, 0.8f);
        
        // Animasyon: Kart yukarıdan kayarak gelsin
        StartCoroutine(AnimateRoomClosedOverlay(cardRt, overlayBg));
    }

    private IEnumerator AnimateRoomClosedOverlay(RectTransform cardRt, Image overlayBg) {
        Vector2 startPos = new Vector2(0, 500);
        Vector2 endPos = new Vector2(0, 60);
        float duration = 0.4f;
        float t = 0;
        cardRt.anchoredPosition = startPos;
        overlayBg.color = new Color(0.02f, 0.02f, 0.08f, 0f);
        
        while (t < duration) {
            t += Time.deltaTime;
            float p = Mathf.SmoothStep(0, 1, t / duration);
            cardRt.anchoredPosition = Vector2.Lerp(startPos, endPos, p);
            overlayBg.color = new Color(0.02f, 0.02f, 0.08f, 0.5f * p);
            yield return null;
        }
        cardRt.anchoredPosition = endPos;
        overlayBg.color = new Color(0.02f, 0.02f, 0.08f, 0.5f);
    }

    private void CleanupAllConnections() {
        GameObject lightObj = GameObject.Find("KlusterLight");
        if(lightObj == null) {
            lightObj = new GameObject("KlusterLight");
            Light l = lightObj.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = 1.6f;
            l.shadows = LightShadows.Soft; l.shadowStrength = 0.85f;
            lightObj.transform.rotation = Quaternion.Euler(50, -30, 0);
        }
        GameObject l2 = GameObject.Find("KlusterFill");
        if(l2 == null) {
            l2 = new GameObject("KlusterFill");
            Light fl = l2.AddComponent<Light>(); fl.type = LightType.Point; fl.intensity = 1.8f; fl.range = 50; fl.color = new Color(0.85f, 0.9f, 1f);
            l2.transform.position = new Vector3(0, 15, -5);
        }
        GameObject rimObj = GameObject.Find("KlusterRim");
        if(rimObj == null) {
            rimObj = new GameObject("KlusterRim");
            Light rl = rimObj.AddComponent<Light>(); rl.type = LightType.Spot; rl.intensity = 2.5f; rl.range = 40; rl.spotAngle = 90;
            rl.color = new Color(0.5f, 0.6f, 0.9f);
            rimObj.transform.position = new Vector3(0, 8, 10); rimObj.transform.rotation = Quaternion.Euler(35, 180, 0);
        }
    }

    public bool IsOnlineMode() => isOnlineMode;
    public bool Is3DMode() => is3DMode;

    private bool IsPointerOverGameUI() {
        if (UnityEngine.EventSystems.EventSystem.current == null) return false;
        var ped = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
        if (UnityEngine.InputSystem.Pointer.current != null) ped.position = UnityEngine.InputSystem.Pointer.current.position.ReadValue();
        else ped.position = Input.mousePosition;
        var results = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
        UnityEngine.EventSystems.EventSystem.current.RaycastAll(ped, results);
        foreach (var res in results) {
            if (res.gameObject != null) {
                string n = res.gameObject.name;
                if (n.Contains("ChatBubble") || n == "Text" || n.Contains("Bubble") || n.Contains("Stardust")) continue;
                if (res.gameObject.layer == LayerMask.NameToLayer("Ignore Raycast")) continue;
                return true; 
            }
        }
        return false;
    }

    private void Update()
    {
        if (_currentLobby != null) {
            _lobbyPollTimer -= Time.deltaTime;
            if (_lobbyPollTimer <= 0f) {
                _lobbyPollTimer = 3.5f; 
                PollLobbyChanges();
            }
        }

        if (currentState == GameState.Playing && !isGameOver)
        {
            if (isOnlineMode && chatCooldownText != null && chatCooldownText.gameObject.activeInHierarchy) {
                int myIdx = GetMyPlayerIndex();
                float timePassed = Time.time - lastQuickMessageTimes[myIdx];
                Button cBtn = chatCooldownText.GetComponentInParent<Button>();
                Image cdBg = chatCooldownText.transform.parent.name == "CooldownOverlay" ? chatCooldownText.transform.parent.GetComponent<Image>() : null;
                Outline cdOut = chatCooldownText.transform.parent.name == "CooldownOverlay" ? chatCooldownText.transform.parent.GetComponent<Outline>() : null;

                if (timePassed < 15f) {
                    float remain = 15f - timePassed;
                    chatCooldownText.text = $"<color=#ff4444>🚫</color>\n<size=20>{remain:F1}s</size>";
                    chatCooldownText.lineSpacing = 0.8f;
                    if (cBtn != null) cBtn.interactable = false;
                    if (cdBg != null) {
                        cdBg.enabled = true;
                        cdBg.fillAmount = remain / 15f;
                    }
                    if (cdOut != null) cdOut.enabled = true;
                } else {
                    chatCooldownText.text = "";
                    if (cBtn != null) cBtn.interactable = true;
                    if (cdBg != null) cdBg.enabled = false;
                    if (cdOut != null) cdOut.enabled = false;
                }
            }

            globalTimer -= Time.deltaTime;
            turnTimer -= Time.deltaTime;
            
            if (!isOnlineMode || IsServer) {
                if (globalTimer <= 0) DetermineWinnerByMagnets();
                else if (turnTimer <= 0) {
                    Magnet draggedMag = null;
                    foreach(var m in allMagnets) {
                        if (m != null && !m.isPlaced && m.ownerIndex == currentPlayer && IsInsideBoard(m.transform.position)) {
                            draggedMag = m;
                            break;
                        }
                    }

                    if (draggedMag != null) {
                        if (IsInsideBoard(draggedMag.transform.position)) {
                            StartCoroutine(DropMagnetRoutine(draggedMag.transform.position, draggedMag));
                            turnTimer = 20f; 
                        } else {
                            ReturnToStock(draggedMag);
                            ApplyTurnPenalty();
                        }
                    } else {
                        ApplyTurnPenalty();
                    }
                }
            }
            UpdateTimersUI();

            int myId = (isOnlineMode && NetworkManager.Singleton != null) ? GetMyPlayerIndex() : currentPlayer;
            if (heldMagnet != null && (currentPlayer != myId || turnTimer <= 0)) {
                heldMagnet.isDragging = false;
                heldMagnet.StopDragVisuals();
                heldMagnet = null;
            }
            if (Pointer.current != null && Pointer.current.press != null) {
                if (Pointer.current.press.wasPressedThisFrame && currentPlayer == myId) {
                    if (IsPointerOverGameUI()) return;
                    if (quickMessageMenu != null) return;

                    Ray ray = Camera.main.ScreenPointToRay(Pointer.current.position.ReadValue());
                    Plane p = new Plane(Vector3.up, new Vector3(0, 0.6f, 0)); 
                    if (p.Raycast(ray, out float d)) {
                        Vector3 targetPos = ray.GetPoint(d);
                        if (IsInsideBoard(targetPos)) {
                            if (isOnlineMode && !IsServer && NetworkManager.Singleton != null) {
                                using (var writer = new FastBufferWriter(12, Unity.Collections.Allocator.Temp)) {
                                    writer.WriteValueSafe(targetPos); 
                                    NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage("ClientDrop", NetworkManager.ServerClientId, writer);
                                }
                            } else {
                                StartCoroutine(DropMagnetRoutine(targetPos, null));
                            }
                            turnTimer = 20f; 
                        }
                    }
                }
            }
        }
        else if (currentState == GameState.CoinFlip) {
            if (Pointer.current != null && Pointer.current.press != null && Pointer.current.press.isPressed) isHoldingEgg = true;
            else isHoldingEgg = false;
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

        if (Pointer.current != null && Pointer.current.press != null && Pointer.current.press.wasPressedThisFrame)
        {
            if (hoveredBtn != null) {
                if (customButtons.TryGetValue(hoveredBtn, out var act)) act.Invoke();
            }
        }
    }

    private void RefreshAllMagnetsList() {
        allMagnets.RemoveAll(x => x == null);
    }

    public int GetMyPlayerIndex() {
        if (!isOnlineMode) return 0;
        if (NetworkManager.Singleton == null) return 0;
        ulong myId = NetworkManager.Singleton.LocalClientId;
        
        // ÖNEMLİ: Dinamik ConnectedClientsIds listesi yerine stabil mapping'i kullan
        if (clientIdToPlayerIdx != null && clientIdToPlayerIdx.TryGetValue(myId, out int idx)) {
            return idx;
        }

        // Eğer mapping henüz gelmemişse (başlangıç aşaması) eski yöntemi fallback olarak kullan
        var sortedIds = NetworkManager.Singleton.ConnectedClientsIds.OrderBy(x => x).ToList();
        int fallbackIdx = sortedIds.IndexOf(myId);
        return fallbackIdx >= 0 ? fallbackIdx : 0;
    }

    private void ApplyTurnPenalty() {
        if (isGameOver || currentState != GameState.Playing) return;
        
        RefreshAllMagnetsList();
        int currentCount = allMagnets.Count(x => x.ownerIndex == currentPlayer && !x.isPlaced);
        Color playerCol = GetPlayerColor(currentPlayer);

        int penaltyToAdd = Math.Min(2, 100 - currentCount);
        for(int i=0; i<penaltyToAdd; i++) {
            if (!IsServer && isOnlineMode) continue;

            if (magnetPrefab == null) {
                magnetPrefab = Resources.Load<GameObject>("MagnetPrefab");
            }
            
            GameObject mGo = Instantiate(magnetPrefab);
            mGo.transform.localScale = new Vector3(1.65f, 1.65f, 1.65f); 
            Magnet m = mGo.GetComponent<Magnet>();
            m.Setup(currentPlayer, playerCol);
            m.isPlaced = false;
            mGo.name = "PenaltyMagnet_" + currentPlayer + "_" + (currentCount + i);
            allMagnets.Add(m);
            currentCount++;
            
            if (isOnlineMode && IsServer) {
                mGo.GetComponent<NetworkObject>().Spawn(true);
                m.ownerIndex = currentPlayer;
                m.netOwnerIndex.Value = currentPlayer;
            }
        }
        
        ShowPenaltyUI(currentPlayer);
        StartCoroutine(FlashPenaltyUI(currentPlayer, currentCount));
        NextTurn();
        RepositionAllStocks();
        if(isSoundOn && audioSource && failSound) audioSource.PlayOneShot(failSound, 0.8f);
    }

    private IEnumerator FlashPenaltyUI(int pIdx, int count) {
        Text t = null;
        if (pIdx == 0) t = p1CountText;
        else if (pIdx == 1) t = p2CountText;
        else if (pIdx == 2) t = p3CountText;
        else if (pIdx == 3) t = p4CountText;
        Color original = GetPlayerColor(pIdx);
        if (t) {
            t.text = count.ToString(); t.color = Color.red; t.fontStyle = FontStyle.Bold;
            yield return new WaitForSeconds(1.5f);
            t.color = original; t.fontStyle = FontStyle.Normal;
        }
    }

    private bool hasPlayedIntro = false;
    private IEnumerator AnimateIntroTitle(List<RectTransform> letters, float[] targetsX) {
        if (letters == null || letters.Count < 7) yield break;
        if (hasPlayedIntro) {
            for(int i=0; i<7; i++) if (letters[i] != null) letters[i].anchoredPosition = new Vector2(targetsX[i], 320);
            yield break;
        }

        RectTransform K = letters[0]; if (K == null) yield break;
        for(int i=1; i<7; i++) if (letters[i] != null) letters[i].anchoredPosition = new Vector2(targetsX[i], 320);
        K.anchoredPosition = new Vector2(targetsX[6] + 130, 320); 
        
        yield return new WaitForSeconds(0.4f); 
        
        for(int i = 6; i >= 0; i--) {
            if (K == null) yield break;
            Vector2 startPos = K.anchoredPosition;
            Vector2 endPos = new Vector2(targetsX[i], (i > 0) ? 420 : 320); 
            float t = 0; float jumpDur = (i > 0) ? 0.30f : 0.40f; 
            while(t < 1f) {
                if (K == null) yield break;
                t += Time.deltaTime / jumpDur;
                float easedT = Mathf.SmoothStep(0, 1, t);
                float height = Mathf.Sin(easedT * Mathf.PI) * ((i > 0) ? 140f : 180f); 
                K.anchoredPosition = Vector2.Lerp(startPos, endPos, easedT) + new Vector2(0, height);
                yield return null;
            }
            if (isSoundOn && audioSource && introChimeSound) audioSource.PlayOneShot(introChimeSound, 0.6f);
        }

        yield return new WaitForSeconds(0.15f);
        if (isSoundOn && audioSource && powerUpSound) audioSource.PlayOneShot(powerUpSound, 0.9f);

        float ct = 0;
        while(ct < 1f) {
            ct += Time.deltaTime / 0.18f;
            float pull = Mathf.Sin(Mathf.Clamp01(ct) * Mathf.PI); 
            for(int i=0; i<7; i++) {
                if (letters[i] == null) continue;
                Vector2 center = new Vector2(0, 320); 
                Vector2 original = new Vector2(targetsX[i], 320);
                letters[i].anchoredPosition = Vector2.Lerp(original, center, pull * 0.30f); 
            }
            yield return null;
        }
        
        for(int i=0; i<7; i++) if (letters[i] != null) letters[i].anchoredPosition = new Vector2(targetsX[i], 320);
        hasPlayedIntro = true;
    }

    private void ShowPenaltyUI(int pIdx) {
        Canvas cv = UnityEngine.Object.FindAnyObjectByType<Canvas>();
        if (!cv) return;
        Vector2 pos = (pIdx == 0) ? new Vector2(-650, -380) : new Vector2(650, -380); 
        StartCoroutine(ShowPenaltyTextRoutine(cv.transform, pos));
    }

    private IEnumerator ShowPenaltyTextRoutine(Transform parent, Vector2 screenPos) {
        GameObject go = new GameObject("PenaltyText"); go.transform.SetParent(parent);
        Text t = go.AddComponent<Text>(); t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.text = "+2"; t.fontSize = 120; t.color = Color.red; t.alignment = TextAnchor.MiddleCenter; t.fontStyle = FontStyle.Bold;
        RectTransform rt = go.GetComponent<RectTransform>(); rt.anchoredPosition = screenPos; rt.sizeDelta = new Vector2(300, 200);

        float dur = 1.5f; float elapsed = 0;
        while (elapsed < dur) {
            elapsed += Time.deltaTime; float p = elapsed / dur;
            rt.anchoredPosition = screenPos + Vector2.up * (p * 150f);
            t.color = new Color(1, 0, 0, 1f - p);
            yield return null;
        }
        Destroy(go);
    }
    
    private bool isDropping = false;
    private IEnumerator DropMagnetRoutine(Vector3 targetPos, Magnet specificMag = null) {
        if (isDropping) yield break;
        RefreshAllMagnetsList();
        
        Magnet mag = specificMag;
        if (mag == null) {
            mag = allMagnets.Where(x => x != null && x.ownerIndex == currentPlayer && !x.isPlaced)
                            .OrderBy(x => x.gameObject.activeSelf)
                            .FirstOrDefault();
        }

        if (mag == null) {
            Debug.LogError("Fırlatılacak taş bulunamadı! Oyuncu: " + currentPlayer);
            yield break;
        }
        isDropping = true;

        if (specificMag != null) {
            mag.transform.position = targetPos;
        } else {
            GameObject activeLauncher = p1Launcher;

            if (activePlayerCount == 2) {
                activeLauncher = (currentPlayer == 0) ? p1Launcher : p2Launcher;
            } else {
                activeLauncher = (currentPlayer == 0 || currentPlayer == 2) ? p1Launcher : p2Launcher;
            }

            if (activeLauncher != null) {
                Vector3 barrelMuzzle = activeLauncher.transform.position + activeLauncher.transform.forward * 1.6f;
                activeLauncher.transform.LookAt(new Vector3(targetPos.x, activeLauncher.transform.position.y, targetPos.z));
                
                StartCoroutine(LauncherRecoilRoutine(activeLauncher));
                GameObject flash = new GameObject("MuzzleFlash"); flash.transform.position = barrelMuzzle;
                Light fl = flash.AddComponent<Light>(); fl.type = LightType.Point; fl.color = GetPlayerColor(currentPlayer);
                fl.intensity = 15f; fl.range = 5f; Destroy(flash, 0.15f);

                mag.gameObject.SetActive(true);
                mag.transform.position = barrelMuzzle;
                mag.SetStatic(true);
                // mag.isPlaced = true; YANLIŞ: Animasyon sırasında true olursa havadayken çekim alanına girip saçmalar! Sadece yere inince true olmalı.

                float dur = 0.45f; float elapsed = 0;
                Vector3 startPos = barrelMuzzle;
                while (elapsed < dur) {
                    elapsed += Time.deltaTime; float p = elapsed / dur;
                    float arc = Mathf.Sin(p * Mathf.PI) * 2.2f;
                    mag.transform.position = Vector3.Lerp(startPos, targetPos, p) + Vector3.up * arc;
                    yield return null;
                }
            }
        }
        
        mag.transform.position = targetPos;
        mag.gameObject.SetActive(true);
        mag.SetStatic(false);
        mag.isPlaced = true;
        
        OnMagnetPlaced(mag);
        if(isSoundOn && audioSource && placeSound) audioSource.PlayOneShot(placeSound, 1.0f);
        isDropping = false;
    }

    private IEnumerator LauncherRecoilRoutine(GameObject launcher) {
        Vector3 startPos = launcher.transform.position;
        Vector3 backPos = startPos - launcher.transform.forward * 0.8f;
        float t = 0; 
        while(t < 0.05f) { t += Time.deltaTime; launcher.transform.position = Vector3.Lerp(startPos, backPos, t/0.05f); yield return null; }
        t = 0;
        while(t < 0.2f) { t += Time.deltaTime; launcher.transform.position = Vector3.Lerp(backPos, startPos, t/0.2f); yield return null; }
        launcher.transform.position = startPos;
    }

    public void ToggleTheme() { isDarkMode = !isDarkMode; UpdateTheme(); SwitchState(currentState); }

    private float GetBoardRadius() {
        if (currentSize == BoardSize.Small) return 3.9f; 
        if (currentSize == BoardSize.Large) return 7.5f; 
        return 5.2f; 
    }

    private void UpdateTheme() {
        if (Camera.main != null) Camera.main.backgroundColor = BgColor;
        GameObject oldCanvas = GameObject.Find("UICanvas");
        if(oldCanvas != null) Destroy(oldCanvas);
        
        UpdateBoard3D(); 
        UpdateBackgroundVisuals(); 
        UpdateCameraMode(); 
        CreateUltraMinimalUI(); 

        RestartVisualCoroutines();
    }
    
    private void RestartVisualCoroutines() {
        GameObject stars = GameObject.Find("StardustParent");
        if (stars != null) {
            if (stardustAnim != null) StopCoroutine(stardustAnim);
            stardustAnim = StartCoroutine(AnimateStardust(stars.transform));
            Debug.Log("Stardust Animasyonu Başlatıldı.");
        }
    }
    
    private Texture2D CreateDashTexture() {
        Texture2D tex = new Texture2D(256, 4, TextureFormat.RGBA32, false);
        Color[] p = new Color[256 * 4];
        for(int x=0; x<256; x++) {
            float wave = Mathf.Sin(x * Mathf.PI * 2f / 64f); 
            Color c = (wave > 0.2f) ? Color.white : new Color(1,1,1, 0.1f);
            for(int y=0; y<4; y++) p[y*256+x] = c;
        }
        tex.SetPixels(p); tex.Apply(); return tex;
    }
    
    private void UpdateCameraMode() {
        if (Camera.main == null) return;
        Camera.main.clearFlags = CameraClearFlags.SolidColor; Camera.main.backgroundColor = BgColor; Camera.main.farClipPlane = 100f; 

        if(p1Launcher) p1Launcher.SetActive(is3DMode); if(p2Launcher) p2Launcher.SetActive(is3DMode);
        if(p3Launcher) p3Launcher.SetActive(is3DMode); if(p4Launcher) p4Launcher.SetActive(is3DMode);

        int myIdx = 0;
        if (isOnlineMode && NetworkManager.Singleton != null && (NetworkManager.Singleton.IsConnectedClient || NetworkManager.Singleton.IsServer)) {
            myIdx = GetMyPlayerIndex();
        }

        float rotY = 0f;
        if (activePlayerCount == 2) {
            rotY = (myIdx == 0) ? 0f : 180f;
        } else if (activePlayerCount == 4) {
            rotY = (myIdx == 0 || myIdx == 2) ? 0f : 180f;
        } else if (activePlayerCount == 3) {
            rotY = (myIdx == 1) ? 180f : 0f;
        }

        if (is3DMode) {
            Camera.main.orthographic = false; Camera.main.fieldOfView = 48f; 
            
            float camDist = 38f; 
            if (activePlayerCount == 3) { camDist = 42f; } 
            else if (activePlayerCount == 4) camDist = 48f; 
            
            float camZ = (rotY == 180f) ? 5.5f : -5.5f; // 3D kamera için hafif düzeltme
            Camera.main.transform.position = new Vector3(0, camDist, camZ); 
            Camera.main.transform.rotation = Quaternion.Euler(80f, rotY, 0);
        } else {
            Camera.main.orthographic = true; Camera.main.orthographicSize = 20.0f; 
            Camera.main.transform.position = new Vector3(0, 32f, 0.5f); // Tüm oyun alanını bir tık yukarı kaydırmak için Z eksenindeki kaydırmayı +2.0'dan +0.5'e indirdik
            Camera.main.transform.rotation = Quaternion.Euler(90f, rotY, 0); 
        }
    }

    private IEnumerator MatchmakingRoutine() {
        Transform radarLine = null;
        if (matchmakingPanel != null) {
            Transform rb = matchmakingPanel.transform.Find("RadarBox");
            if (rb != null) radarLine = rb.Find("RadarLine");
        }
        
        string[] dots = { ".", "..", "...", "" }; float t = 0; float duration = UnityEngine.Random.Range(3.5f, 5.0f);
        while (t < duration) { 
            if(matchmakingText) {
                Color arcadeCol = Color.HSVToRGB(Mathf.Repeat(Time.time * 0.5f, 1f), 1f, 1f);
                matchmakingText.text = "UZAY BOŞLUĞU TARANIYOR" + dots[(int)(Time.time * 4) % 4]; 
                matchmakingText.color = arcadeCol;
            }
            if (radarLine != null) {
                radarLine.localRotation = Quaternion.Euler(0, 0, -Time.time * 360f);
            }
            t += Time.deltaTime; 
            yield return null; 
        }
        
        if(matchmakingText) {
            matchmakingText.text = "RAKİP BULUNDU!"; 
            matchmakingText.color = Color.green;
        }
        yield return new WaitForSeconds(0.8f);
        
        RefreshAllMagnetsList(); foreach(var m in allMagnets) if(m) Destroy(m.gameObject); 
        allMagnets.Clear(); SpawnMagnets(); RepositionAllStocks(); StartCoinFlip();
    }

    private void StartMatchmaking() { SwitchState(GameState.Matchmaking); StartCoroutine(MatchmakingRoutine()); }


    private void UpdateTurnUI() { 
        UpdateScoreUI();
        if (turnAnim != null) StopCoroutine(turnAnim);
        
        Color startC = Color.white;
        if (boardLR != null && boardLR.material != null) startC = boardLR.material.GetColor("_BaseColor") / 2.0f;
        Color targetC = GetPlayerColor(currentPlayer);
        turnAnim = StartCoroutine(TurnAnimRoutine(startC, targetC));
        
        if (siradaLbl) {
            string wName = (currentPlayer==0)?p1Name : (currentPlayer==1)?p2Name : (currentPlayer==2)?p3Name : p4Name;
            siradaLbl.text = wName + " SIRASI";
        }
    }

    private IEnumerator TurnAnimRoutine(Color startC, Color targetC) {
        float t = 0;
        while (t < 0.3f) {
            t += Time.deltaTime; float f = t / 0.3f;
            if (siradaLbl != null) siradaLbl.color = Color.Lerp(startC, targetC, f);
            Color c = Color.Lerp(startC, targetC, f);
            if (boardLR != null) {
                boardLR.material.SetColor("_BaseColor", c * 1.2f);
                boardLR.material.SetColor("_EmissionColor", c * 1.5f);
                if (bStrip != null) bStrip.GetComponent<Image>().color = c;
            }
            if (boardGlowLR != null) {
                Color glowC = c * 0.3f; glowC.a = 0.15f;
                boardGlowLR.material.SetColor("_BaseColor", glowC);
            }
            yield return null;
        }

        if (boardLR != null) {
            boardLR.material.SetColor("_BaseColor", targetC * 1.2f);
            boardLR.material.SetColor("_EmissionColor", targetC * 1.5f);
            if (bStrip != null) bStrip.GetComponent<Image>().color = targetC;
        }
        if (boardGlowLR != null) {
            Color glowFinal = targetC * 0.3f; glowFinal.a = 0.15f;
            boardGlowLR.material.SetColor("_BaseColor", glowFinal);
        }
    }

    public IEnumerator CameraShakeRoutine(float dur, float mag) {
        Vector3 startP = Camera.main.transform.position; float t = 0;
        while(t < dur) { t += Time.deltaTime; Camera.main.transform.position = startP + UnityEngine.Random.insideUnitSphere * mag; yield return null; }
        Camera.main.transform.position = startP;
    }

    private void UpdateTimersUI() { 
        if(globalTimerText) { 
            int m = Mathf.FloorToInt(globalTimer/60f); 
            int sc = Mathf.FloorToInt(globalTimer%60f); 
            globalTimerText.text = string.Format("{0:00}:{1:00}", m, sc); 
        } 
        
        float ratio = Mathf.Clamp01(turnTimer / 20f);
        if (bStrip != null) {
            RectTransform bsRT = bStrip.GetComponent<RectTransform>();
            // Şeridin sağ ucunu (anchorMax.x) zaman azaldıkça sola çeker
            bsRT.anchorMax = new Vector2(ratio, 0);
        }
    }

    private void ShowWinScreen(string m, Color winColor) { 
        currentWinColor = winColor; // Tematik renk ayarlandı
        // Mesajı subtitle ve title olarak ayır (\n varsa)
        if (m.Contains("\n")) {
            string[] parts = m.Split('\n');
            // Altın sarısı, daha parlak ve opak renk
            if (winSubtitleText) { winSubtitleText.text = parts[0]; winSubtitleText.color = new Color(1f, 0.85f, 0.1f, 1f); }
            if (winText) { winText.text = parts[1]; winText.color = winColor; }
        } else {
            if (winSubtitleText) { winSubtitleText.text = ""; }
            if (winText) { winText.text = m; winText.color = winColor; }
        }
        isGameOver = true;
        winScreenTime = Time.time;
        SwitchState(GameState.GameOver); StartCoroutine(VictoryCelebration(winColor));
    }
    
    private IEnumerator VictoryCelebration(Color winColor) {
        if(isSoundOn && audioSource && winSound) audioSource.PlayOneShot(winSound, 1.3f);
        StartCoroutine(VictoryFireworkEffect(winColor));
        yield return new WaitForSeconds(0.5f);
    }

    private void UpdateFieldVisuals() {
        GameObject table = GameObject.Find("GameTable"); 
        if(table == null) return;
        Material mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")); mat.color = BgColor;
        table.GetComponent<MeshRenderer>().material = mat;
    }

    public int GetCurrentPlayer() => currentPlayer;
    public bool IsGameActive() => currentState == GameState.Playing;

    private Mesh GenerateBoardMesh(float radius) {
        Mesh m = new Mesh(); int segments = 80;
        Vector3[] v = new Vector3[segments + 1]; int[] t = new int[segments * 3]; Vector2[] uv = new Vector2[segments + 1];
        float xOffset = (activePlayerCount == 3) ? -2.0f : 0f;
        v[0] = new Vector3(xOffset, 0, 0); uv[0] = new Vector2(0.5f, 0.5f);
        for(int i=0; i<segments; i++) {
            float a = i * Mathf.PI * 2f / segments; v[i+1] = GetShapePoint(a, radius);
            uv[i+1] = new Vector2(v[i+1].x / (radius*4) + 0.5f, v[i+1].z / (radius*4) + 0.5f);
            t[i*3] = 0; t[i*3+1] = i+1; t[i*3+2] = (i == segments-1) ? 1 : i + 2;
        }
        m.vertices = v; m.triangles = t; m.uv = uv; m.RecalculateNormals(); return m;
    }

    private IEnumerator AnimateBoardBoundary(LineRenderer lr, Color emitCol) {
        if(lr == null) yield break;
        Material m = lr.material;
        m.mainTexture = CreateDashTexture(); m.SetColor("_Color", emitCol); m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", emitCol * 3.0f); m.SetFloat("_Surface", 1); 
        m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = 3000;
        float offset = 0;
        while(true) {
            if(lr == null) yield break;
            offset -= Time.deltaTime * 3.5f; m.mainTextureOffset = new Vector2(offset, 0);
            yield return null;
        }
    }

    private IEnumerator AnimateStardust(Transform parent) {
        List<Transform> stars = new List<Transform>();
        List<Vector3> velocities = new List<Vector3>();
        List<float> twinkleOffsets = new List<float>();
        
        foreach (Transform child in parent) {
            stars.Add(child);
            float speed = Random.Range(0.3f, 1.5f);
            Vector3 dir = new Vector3(
                Random.Range(-0.8f, 0.8f),
                0f,
                Random.Range(-0.8f, 0.8f)
            ).normalized * speed;
            velocities.Add(dir);
            twinkleOffsets.Add(Random.Range(0f, Mathf.PI * 2f));
        }

        while (true) {
            try {
                for (int i = 0; i < stars.Count; i++) {
                    if (stars[i] == null) continue;
                    stars[i].position += velocities[i] * Time.deltaTime;
                    
                    // Vortex içinde olan yıldızları gizle, dışındakileri göster
                    MeshRenderer mr = stars[i].GetComponent<MeshRenderer>();
                    if (mr != null) {
                        bool inside = IsInsideVortex(stars[i].position);
                        if (mr.enabled == inside) mr.enabled = !inside;
                        
                        if (!inside && mr.sharedMaterial != null) {
                            float twinkle = 0.5f + 0.5f * Mathf.Sin(Time.time * 1.5f + twinkleOffsets[i]);
                            Color col = mr.sharedMaterial.GetColor("_BaseColor");
                            col.a = twinkle;
                            mr.sharedMaterial.SetColor("_BaseColor", col);
                        }
                    }
                    if (stars[i].position.magnitude > 30f) {
                        stars[i].position = new Vector3(Random.Range(-25f, 25f), -0.12f, Random.Range(-25f, 25f));
                    }
                }
            } catch (System.Exception) { }
            yield return null;
        }
    }

    public void UpdateBoard3D() {
        if (boardCenter == null) {
            boardCenter = new GameObject("BoardCenter").transform;
            boardCenter.position = new Vector3(0, 0.2f, 0); 
        }
        
        foreach (Transform child in boardCenter.Cast<Transform>().ToList()) { DestroyImmediate(child.gameObject); }

        float r_val = GetBoardRadius();
        GameObject ring = new GameObject("NeonRing"); ring.transform.SetParent(boardCenter); ring.transform.localPosition = Vector3.zero;
        int segments = 80; Color rimColor = envThemes[currentEnvThemeIndex].lineCol;
        
        // Ana kenar çizgisi (ince, parlak)
        boardLR = ring.AddComponent<LineRenderer>(); boardLR.useWorldSpace = false; boardLR.startWidth = boardLR.endWidth = 0.25f;
        boardLR.material = new Material(Shader.Find("Universal Render Pipeline/Unlit")); boardLR.textureMode = LineTextureMode.Tile;
        boardLR.loop = true; boardLR.positionCount = segments;
        for(int i=0; i<segments; i++) boardLR.SetPosition(i, GetShapePoint(i * Mathf.PI * 2f / segments, r_val) + Vector3.up * 0.15f);
        
        Material lrMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        lrMat.SetColor("_BaseColor", rimColor * 2.0f); lrMat.EnableKeyword("_EMISSION"); lrMat.SetColor("_EmissionColor", rimColor * 3.0f); 
        boardLR.material = lrMat; boardLR.startColor = boardLR.endColor = Color.white; 

        // Dış glow halkası (geniş, yarı-saydam, neon parıltı)
        GameObject glowRing = new GameObject("GlowRing"); glowRing.transform.SetParent(boardCenter); glowRing.transform.localPosition = Vector3.zero;
        boardGlowLR = glowRing.AddComponent<LineRenderer>(); boardGlowLR.useWorldSpace = false;
        boardGlowLR.startWidth = boardGlowLR.endWidth = 1.2f;
        boardGlowLR.loop = true; boardGlowLR.positionCount = segments;
        for(int i=0; i<segments; i++) boardGlowLR.SetPosition(i, GetShapePoint(i * Mathf.PI * 2f / segments, r_val) + Vector3.up * 0.12f);
        Material glowMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        glowMat.SetColor("_BaseColor", rimColor * 0.3f);
        glowMat.SetFloat("_Surface", 1); // Transparent
        glowMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        glowMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One); // Additive blend
        glowMat.SetInt("_ZWrite", 0);
        glowMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        glowMat.renderQueue = 3000;
        boardGlowLR.material = glowMat;
        boardGlowLR.startColor = boardGlowLR.endColor = new Color(1f, 1f, 1f, 0.2f);

        if (boardBoundaryAnim != null) StopCoroutine(boardBoundaryAnim);

        GameObject alObj = GameObject.Find("ArenaGlow");
        if(alObj == null) alObj = new GameObject("ArenaGlow");
        Light al = alObj.GetComponent<Light>(); if(al == null) al = alObj.AddComponent<Light>();
        al.type = LightType.Spot; al.spotAngle = 70; al.range = 35; al.intensity = isDarkMode ? 8.0f : 4.0f;
        al.color = isDarkMode ? envThemes[currentEnvThemeIndex].lineCol : Color.white;
        alObj.transform.position = new Vector3(0, 16, -2); alObj.transform.rotation = Quaternion.Euler(80,0,0);

        // Elipsin dolgulu yüzeyi (Sadece Karadelik)
        float surfaceXMod = 1.55f; float surfaceZMod = 1.95f; 
        if (activePlayerCount >= 2) { surfaceXMod = 1.65f; surfaceZMod = 2.4f; }
        
        GameObject surface = GameObject.CreatePrimitive(PrimitiveType.Quad);
        surface.name = "CosmicVortex";
        surface.transform.SetParent(boardCenter);
        surface.transform.localPosition = new Vector3(0, 0.04f, 0); 
        surface.transform.localRotation = Quaternion.Euler(90, 0, 0); 
        surface.transform.localScale = new Vector3(surfaceXMod * r_val * 2.0f, surfaceZMod * r_val * 2.0f, 1f);
        Destroy(surface.GetComponent<Collider>());

        // Opak siyah maske: Vortex'in altında, yıldızların üstünde
        // CosmicVortex shader yarı-saydam olabildiği için bu katman yıldızları kesinlikle örter
        GameObject vortexMask = GameObject.CreatePrimitive(PrimitiveType.Quad);
        vortexMask.name = "VortexMask";
        vortexMask.transform.SetParent(boardCenter);
        vortexMask.transform.localPosition = new Vector3(0, 0.02f, 0); // Vortex'in hemen altında
        vortexMask.transform.localRotation = Quaternion.Euler(90, 0, 0);
        vortexMask.transform.localScale = new Vector3(surfaceXMod * r_val * 2.2f, surfaceZMod * r_val * 2.2f, 1f); // %10 daha geniş
        Destroy(vortexMask.GetComponent<Collider>());
        Material maskMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        maskMat.SetColor("_BaseColor", Color.black);
        vortexMask.GetComponent<MeshRenderer>().material = maskMat;
        vortexMask.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        
        Material vortexMat = new Material(Shader.Find("URP/Unlit/CosmicVortex_URP"));
        vortexMat.SetFloat("_Distortion", 0.4f); // Siyah arka planda girdap daha belirgin olsun
        surface.GetComponent<MeshRenderer>().material = vortexMat;
        surface.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        BlackHoleController bh = boardCenter.gameObject.AddComponent<BlackHoleController>();
        bh.blackHoleVortexMaterial = vortexMat;
        
        // Rastgele gürültü dokusu oluştur ve ata (Daha büyük ve kalın lekeler için frekansı düşürdük: 0.02f)
        Texture2D noiseTex = new Texture2D(256, 256);
        for(int y=0; y<256; y++) {
            for(int x=0; x<256; x++) {
                float c = Mathf.PerlinNoise(x * 0.02f, y * 0.02f);
                noiseTex.SetPixel(x, y, new Color(c, c, c));
            }
        }
        noiseTex.Apply();
        vortexMat.SetTexture("_MainTex", noiseTex);
    }

    private Vector3 GetShapePoint(float angle, float radius) {
        if (currentShape == BoardShape.Circle) return new Vector3(Mathf.Cos(angle) * radius, 0, Mathf.Sin(angle) * radius);
        float xMod = 1.55f; float zMod = 1.95f; float xOffset = 0f;
        if (activePlayerCount == 2) { xMod = 1.65f; zMod = 2.4f; }
        else if (activePlayerCount == 3) { xMod = 1.65f; zMod = 2.4f; } // 2 kişilik ile aynı elips
        else if (activePlayerCount == 4) { xMod = 1.65f; zMod = 2.4f; } // 4 kişilik oyun da elips olmalı

        if (currentShape == BoardShape.Ellipse) return new Vector3(Mathf.Cos(angle) * radius * xMod + xOffset, 0, Mathf.Sin(angle) * radius * zMod);
        if (currentShape == BoardShape.Square) {
            float s = radius * 1.0f; float cos = Mathf.Cos(angle); float sin = Mathf.Sin(angle);
            float x = Mathf.Clamp(cos * 1000, -s, s); float z = Mathf.Clamp(sin * 1000, -s, s);
            return new Vector3(x, 0, z);
        }
        if (currentShape == BoardShape.Triangle) {
            float rot = angle + Mathf.PI/2f; float r = radius * 1.45f;
            Vector3 v1 = new Vector3(0, 0, r); Vector3 v2 = new Vector3(Mathf.Cos(Mathf.PI*7/6f)*r, 0, Mathf.Sin(Mathf.PI*7/6f)*r);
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
        float r = GetBoardRadius() * 0.97f; // Tolerans artırıldı (0.88'den 0.97'ye)
        if (currentShape == BoardShape.Circle) return new Vector2(lp.x, lp.z).magnitude <= r;
        float xMod = 1.55f; float zMod = 1.95f; float xOffset = 0f;
        if (activePlayerCount == 2) { xMod = 1.65f; zMod = 2.4f; }
        else if (activePlayerCount == 3) { xMod = 1.65f; zMod = 2.4f; }
        else if (activePlayerCount == 4) { xMod = 1.65f; zMod = 2.4f; }

        if (currentShape == BoardShape.Ellipse) {
            float a = r * xMod; float b = r * zMod; 
            float lx = lp.x - xOffset;
            return (lx*lx)/(a*a) + (lp.z*lp.z)/(b*b) <= 1f;
        }
        if (currentShape == BoardShape.Square) return Mathf.Abs(lp.x) <= r && Mathf.Abs(lp.z) <= r;
        if (currentShape == BoardShape.Triangle) {
            float tr = r * 1.45f; Vector2 p = new Vector2(lp.x, lp.z); Vector2 v1 = new Vector2(0, tr);
            Vector2 v2 = new Vector2(Mathf.Cos(Mathf.PI*7/6f)*tr, Mathf.Sin(Mathf.PI*7/6f)*tr);
            Vector2 v3 = new Vector2(Mathf.Cos(Mathf.PI*11/6f)*tr, Mathf.Sin(Mathf.PI*11/6f)*tr);
            float d1 = (p.x-v2.x)*(v1.y-v2.y)-(v1.x-v2.x)*(p.y-v2.y); float d2 = (p.x-v3.x)*(v2.y-v3.y)-(v2.x-v3.x)*(p.y-v3.y);
            float d3 = (p.x-v1.x)*(v3.y-v1.y)-(v3.x-v1.x)*(p.y-v1.y);
            return !((d1<0 || d2<0 || d3<0) && (d1>0 || d2>0 || d3>0));
        }
        return new Vector2(lp.x, lp.z).magnitude <= r * 1.45f;
    }

    public void OnMagnetPlaced(Magnet m) {
        lastPlacedPlayerIndex = m.ownerIndex; // Son taşı kimin koyduğunu kaydet (Ceza yerse kesin ona gidecek)
        
        float moveTime = Time.time - currentTurnStartTime;
        statTotalMoves[m.ownerIndex]++;
        statTotalMoveTime[m.ownerIndex] += moveTime;
        if (moveTime < statFastestMove[m.ownerIndex]) statFastestMove[m.ownerIndex] = moveTime;

        // Hareketi sıfırla ama SetStatic YAPMA! (isTrigger olursa çarpışmaları algılayamaz, hayalet gibi iç içe geçerler)
        if (m.rb != null) { m.rb.linearVelocity = Vector3.zero; m.rb.angularVelocity = Vector3.zero; }
        
        m.GetComponent<MeshRenderer>().material.SetColor("_BaseColor", Color.white);
        m.GetComponent<MeshRenderer>().material.EnableKeyword("_EMISSION");
        m.GetComponent<MeshRenderer>().material.SetColor("_EmissionColor", placedColor * 1.5f); 
        
        CheckForClustering(m);
        UpdateScoreUI(); 
        RepositionAllStocks(); // Hamle biter bitmez stokları yenile (yedek magnetler gelsin)
        NextTurn();
    }

    private void NextTurn() {
        turnTimer = 20f; 
        currentTurnStartTime = Time.time;
        CheckWin(); 
        if(!isGameOver) { 
            int nextPlayer = currentPlayer;
            int safety = 0;
            do {
                nextPlayer = (nextPlayer + 1) % 4;
                safety++;
            } while (!playerActiveStatus[nextPlayer] && safety < 10);
            
            currentPlayer = nextPlayer;
            UpdateTurnUI(); 
            
            // Sıra bilgisini, zamanlayıcıyı ve TÜM SKORLARI tüm client'lara gönder
            if (isOnlineMode && IsServer) {
                UpdateScoreUI(); 
                SyncTurnToClients();
                RepositionAllStocks(); // Başlangıçta diz
            }
        }
    }

    private void CheckForClustering(Magnet m) {
        RefreshAllMagnetsList();
        List<Magnet> cl = allMagnets.Where(x => x!=m && x.isPlaced && Vector3.Distance(m.transform.position, x.transform.position) < clusterDistance).ToList();
        if(cl.Count > 0) {
            cl.Add(m);
            // Sahaya koyan kişinin index'ini yolla
            ExecuteClustering(cl, m.ownerIndex);
        }
    }

    public void TriggerClusterAt(Vector3 pos, int responsiblePlayer = -1) {
        if (isGameOver) return;
        RefreshAllMagnetsList();
        List<Magnet> cl = allMagnets.Where(x => x.isPlaced && Vector3.Distance(pos, x.transform.position) < clusterDistance).ToList();
        if(cl.Count > 1) ExecuteClustering(cl, responsiblePlayer);
    }

    private void ExecuteClustering(List<Magnet> cl, int responsiblePlayer = -1) {
        if(isSoundOn && audioSource && clusterSound) audioSource.PlayOneShot(clusterSound);
        
        int ownerPlayer = (responsiblePlayer != -1) ? responsiblePlayer : ((lastPlacedPlayerIndex != -1) ? lastPlacedPlayerIndex : currentPlayer);

        statClusterEaten[ownerPlayer]++;
        statMagnetsReceived[ownerPlayer] += cl.Count;

        // KRİTİK: Önce isClustering'i aç ki isPlaced=false olunca renk değişmesin (beyaz kalsın)
        // AYRICA: Skorların titreşmemesi için (flicker) sahipliği hemen değiştir!
        Color pCol = GetPlayerColor(ownerPlayer);
        foreach(var mag in cl) {
            if(mag != null) {
                mag.ChangeOwner(ownerPlayer, pCol); // Skor titreşimini önler
                mag.isClustering = true;
                mag.isPlaced = false;
            }
        }

        // Birleşme noktasını hesapla ve efektleri çalıştır
        Vector3 clusterCenter = Vector3.zero;
        foreach(var mag in cl) clusterCenter += mag.transform.position;
        clusterCenter /= cl.Count;
        StartCoroutine(ClusterShockwave(clusterCenter, ownerPlayer));
        StartCoroutine(ClusterSparks(clusterCenter, ownerPlayer));
        StartCoroutine(CameraShakeRoutine(0.2f, 0.15f));
        
        // Client'lara anında görsel efekt mesajı gönder!
        if (isOnlineMode && IsServer && NetworkManager.Singleton != null) {
            using (var writer = new Unity.Netcode.FastBufferWriter(32, Unity.Collections.Allocator.Temp)) {
                writer.WriteValueSafe(clusterCenter);
                writer.WriteValueSafe(ownerPlayer);
                NetworkManager.Singleton.CustomMessagingManager.SendNamedMessageToAll("ClusterEffect", writer);
            }
        }
        
        // Online modda sadece server kümeleme yapabilir
        if (isOnlineMode && !IsServer) return;
        
        // Animasyonlu birleşme başlat
        StartCoroutine(ClusterMergeAnimation(cl, clusterCenter, ownerPlayer));
    }

    private IEnumerator ClusterMergeAnimation(List<Magnet> cl, Vector3 clusterCenter, int ownerPlayer) {
        // Ceza KESİNLİKLE son taşı koyup dengeyi bozan kişiye gitmeli
        Color pCol = GetPlayerColor(ownerPlayer);
        
        // Faz 1: Tüm magnetleri merkeze çek (birleşme animasyonu)
        float mergeDuration = 0.35f;
        float mergeElapsed = 0f;
        
        // Başlangıç pozisyonlarını kaydet
        Vector3[] startPositions = new Vector3[cl.Count];
        for (int i = 0; i < cl.Count; i++) {
            if (cl[i] != null) startPositions[i] = cl[i].transform.position;
        }
        
        // Magnetleri fiziksiz yap ki animasyon sırasında hareket etmesinler
        foreach (var mag in cl) {
            if (mag != null) mag.SetStatic(true);
        }
        
        while (mergeElapsed < mergeDuration) {
            mergeElapsed += Time.deltaTime;
            float progress = Mathf.SmoothStep(0f, 1f, mergeElapsed / mergeDuration);
            
            for (int i = 0; i < cl.Count; i++) {
                if (cl[i] == null) continue;
                cl[i].transform.position = Vector3.Lerp(startPositions[i], clusterCenter, progress);
                // Küçültme efekti: birleşirken biraz küçülsün
                float scale = Mathf.Lerp(1.65f, 0.5f, progress);
                cl[i].transform.localScale = Vector3.one * scale;
            }
            yield return null;
        }
        
        // Faz 2: Birleşme anında parlak flaş
        GameObject flashObj = new GameObject("ClusterFlash");
        flashObj.transform.position = clusterCenter + Vector3.up * 0.5f;
        Light flashLight = flashObj.AddComponent<Light>();
        flashLight.type = LightType.Point;
        flashLight.color = pCol;
        flashLight.intensity = 25f;
        flashLight.range = 8f;
        
        // Birleşme sesi
        if (isSoundOn && audioSource && placeSound) audioSource.PlayOneShot(placeSound, 0.9f);
        
        // Kısa bekleme (birleşme hissi)
        yield return new WaitForSeconds(0.15f);
        
        // Faz 3: Birleşen magnetleri oyuncunun stok alanına uçur
        // Hedef pozisyonu hesapla (oyuncunun stok bölgesinin merkezi)
        Vector3 stockBasePos;
        Vector3 stockRowDir, stockColDir;
        GetStockPlacement(ownerPlayer, out stockBasePos, out stockRowDir, out stockColDir);
        Vector3 stockTarget = stockBasePos + stockRowDir * 2f + Vector3.up * 2f; // Stok alanının üstüne hedefle
        
        // Sahipliği önceden değiştirdiğimiz için burada sadece görsel glow efektini uyguluyoruz
        foreach (var mag in cl) {
            if (mag != null) {
                // Parlak glow efekti
                if (mag.meshRenderer != null) {
                    mag.meshRenderer.material.EnableKeyword("_EMISSION");
                    mag.meshRenderer.material.SetColor("_EmissionColor", pCol * 4f);
                }
            }
        }
        
        float flyDuration = 0.45f;
        float flyElapsed = 0f;
        
        while (flyElapsed < flyDuration) {
            flyElapsed += Time.deltaTime;
            float progress = Mathf.SmoothStep(0f, 1f, flyElapsed / flyDuration);
            
            for (int i = 0; i < cl.Count; i++) {
                if (cl[i] == null) continue;
                // Yay şeklinde uçuş (arc)
                float arc = Mathf.Sin(progress * Mathf.PI) * 4f;
                Vector3 flyPos = Vector3.Lerp(clusterCenter, stockTarget, progress) + Vector3.up * arc;
                cl[i].transform.position = flyPos;
                
                // Yolda boyutu normale döndür
                float scale = Mathf.Lerp(0.5f, 1.65f, progress);
                cl[i].transform.localScale = Vector3.one * scale;
            }
            
            // Flaş ışığını azalt
            if (flashLight != null) flashLight.intensity = Mathf.Lerp(25f, 0f, flyElapsed / flyDuration);
            
            yield return null;
        }
        
        // Flaşı temizle
        if (flashObj != null) Destroy(flashObj);
        
        // Faz 4: Magnetleri stoka döndür (normal mantık)
        foreach (var mag in cl) {
            if (mag != null) {
                mag.transform.localScale = Vector3.one * 1.65f;
                mag.isClustering = false; // Clustering bitti, artık normal renk gösterebilir
                ReturnToStock(mag);
            }
        }
        RepositionAllStocks();
        UpdateScoreUI();
        
        // Server kümeleme sonucunu client'lara bildir
        if (isOnlineMode && IsServer) {
            RefreshAllMagnetsList();
            int[] counts = new int[4];
            for(int i=0; i<activePlayerCount; i++) {
                counts[i] = allMagnets.Count(x => x != null && x.ownerIndex == i && !x.isPlaced);
            }
            
            using (var writer = new Unity.Netcode.FastBufferWriter(512, Unity.Collections.Allocator.Temp)) {
                writer.WriteValueSafe(cl.Count);
                writer.WriteValueSafe(ownerPlayer);
                writer.WriteValueSafe(clusterCenter);
                for(int i=0; i<4; i++) writer.WriteValueSafe(counts[i]);
                foreach(var mag in cl) {
                    var netObj = mag.GetComponent<NetworkObject>();
                    writer.WriteValueSafe(netObj != null ? netObj.NetworkObjectId : (ulong)0);
                }
                NetworkManager.Singleton.CustomMessagingManager.SendNamedMessageToAll("SyncCluster", writer);
            }
        }
    }

    public void ReturnToStock(Magnet m) { 
        m.isClustering = false; // Güvenlik: clustering bayrağını her zaman temizle
        m.isPlaced=false; m.col.isTrigger=true; m.SetStatic(true); 
        Color teamColor = GetPlayerColor(m.ownerIndex);
        m.ChangeOwner(m.ownerIndex, teamColor);
        m.GetComponent<MeshRenderer>().material.color = teamColor;
        m.GetComponent<MeshRenderer>().material.EnableKeyword("_EMISSION");
        m.GetComponent<MeshRenderer>().material.SetColor("_EmissionColor", teamColor * 0.4f);
    }

    private IEnumerator ClusterShockwave(Vector3 center, int ownerPlayer) {
        // Genişleyen şok dalgası halkası
        GameObject wave = new GameObject("Shockwave");
        Destroy(wave, 1f); // Failsafe against StopAllCoroutines
        wave.transform.position = center + Vector3.up * 0.3f;
        LineRenderer lr = wave.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.loop = true;
        lr.positionCount = 40;
        lr.startWidth = lr.endWidth = 0.15f;
        
        Material waveMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        Color waveColor = GetPlayerColor(ownerPlayer);
        waveMat.SetColor("_BaseColor", waveColor * 3f);
        waveMat.SetFloat("_Surface", 1);
        waveMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        waveMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
        waveMat.SetInt("_ZWrite", 0);
        waveMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        waveMat.renderQueue = 3000;
        lr.material = waveMat;

        float duration = 0.5f;
        float t = 0;
        while (t < duration) {
            t += Time.deltaTime;
            float progress = t / duration;
            float radius = Mathf.Lerp(0.2f, 4f, progress);
            float alpha = Mathf.Lerp(1f, 0f, progress);
            
            lr.startWidth = lr.endWidth = Mathf.Lerp(0.3f, 0.05f, progress);
            lr.startColor = lr.endColor = new Color(waveColor.r, waveColor.g, waveColor.b, alpha);
            
            for (int i = 0; i < 40; i++) {
                float angle = i * Mathf.PI * 2f / 40;
                lr.SetPosition(i, center + new Vector3(Mathf.Cos(angle) * radius, 0.3f, Mathf.Sin(angle) * radius));
            }
            yield return null;
        }
        Destroy(wave);
    }

    private IEnumerator ClusterSparks(Vector3 center, int ownerPlayer) {
        Color sparkColor = GetPlayerColor(ownerPlayer);
        List<GameObject> sparks = new List<GameObject>();
        List<Vector3> velocities = new List<Vector3>();
        
        // 8-12 kıvılcım oluştur
        int count = Random.Range(8, 13);
        for (int i = 0; i < count; i++) {
            GameObject spark = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            spark.name = "Spark";
            Destroy(spark, 1f); // Failsafe against StopAllCoroutines
            spark.transform.position = center + Vector3.up * 0.4f;
            spark.transform.localScale = Vector3.one * Random.Range(0.08f, 0.18f);
            Destroy(spark.GetComponent<Collider>());
            
            Material sMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            sMat.SetColor("_BaseColor", sparkColor * 4f);
            spark.GetComponent<MeshRenderer>().material = sMat;
            
            Vector3 vel = new Vector3(
                Random.Range(-1f, 1f),
                Random.Range(0.5f, 1.5f),
                Random.Range(-1f, 1f)
            ).normalized * Random.Range(3f, 7f);
            
            sparks.Add(spark);
            velocities.Add(vel);
        }
        
        float duration = 0.4f;
        float t = 0;
        while (t < duration) {
            t += Time.deltaTime;
            float progress = t / duration;
            
            for (int i = 0; i < sparks.Count; i++) {
                if (sparks[i] == null) continue;
                velocities[i] += Vector3.down * 15f * Time.deltaTime; // Yerçekimi
                sparks[i].transform.position += velocities[i] * Time.deltaTime;
                float scale = Mathf.Lerp(0.15f, 0.01f, progress);
                sparks[i].transform.localScale = Vector3.one * scale;
            }
            yield return null;
        }
        
        foreach (var s in sparks) if (s != null) Destroy(s);
    }

    private void GetStockPlacement(int p, out Vector3 centerPos, out Vector3 rowDir, out Vector3 colDir) {
        float zOffsetTop = 14.5f;     // Çembere olan mesafe biraz artırıldı
        float zOffsetBottom = 14.5f;  // Çembere olan mesafe biraz artırıldı (Tamamen SİMETRİK)
        float xOffset = 4.0f; // 3 veya 4 oyuncu varken sağ/sol simetri mesafesi
        
        List<int> activeBottom = new List<int>();
        if (activePlayerCount >= 1 && playerActiveStatus[0]) activeBottom.Add(0);
        if (activePlayerCount >= 3 && playerActiveStatus[2]) activeBottom.Add(2);
        
        List<int> activeTop = new List<int>();
        if (activePlayerCount >= 2 && playerActiveStatus[1]) activeTop.Add(1);
        if (activePlayerCount >= 4 && playerActiveStatus[3]) activeTop.Add(3);

        if (p == 0 || p == 2) {
            rowDir = Vector3.right; colDir = Vector3.back;
            if (activeBottom.Count <= 1) {
                centerPos = new Vector3(0, 1.25f, -zOffsetBottom);
            } else {
                if (p == 0) centerPos = new Vector3(-xOffset, 1.25f, -zOffsetBottom); // Sol alt
                else centerPos = new Vector3(xOffset, 1.25f, -zOffsetBottom); // Sağ alt
            }
        } else {
            rowDir = Vector3.left; colDir = Vector3.forward;
            if (activeTop.Count <= 1) {
                centerPos = new Vector3(0, 1.25f, zOffsetTop);
            } else {
                if (p == 1) centerPos = new Vector3(xOffset, 1.25f, zOffsetTop); // Sağ üst (Blue)
                else centerPos = new Vector3(-xOffset, 1.25f, zOffsetTop); // Sol üst (Green)
            }
        }
    }

    public void RepositionAllStocks() {
        RefreshAllMagnetsList();
        for (int p = 0; p < 4; p++) {
            var mags = allMagnets.Where(x => x != null && x.ownerIndex == p && !x.isPlaced && !x.isDragging).ToList();
            if (mags.Count == 0) continue;
            if (!playerActiveStatus[p]) {
                // Ayrılan oyuncunun magnetleri zaten dağıtılmış olmalı, sadece atla
                continue;
            }

            Vector3 centerPos, rowDir, colDir;
            GetStockPlacement(p, out centerPos, out rowDir, out colDir);

            int maxVisible = magnetsPerPlayer; // Her zaman oyuna başlanan taş sayısı kadar göster
            int rowLength = 6; // 2 oyuncu (12 magnet) için 6x2
            if (activePlayerCount == 3) rowLength = 4; // 3 oyuncu (8 magnet) için 4x2
            else if (activePlayerCount == 4) rowLength = 3; // 4 oyuncu (6 magnet) için 3x2
            
            int visibleCount = Mathf.Min(mags.Count, maxVisible);
            int totalRows = Mathf.CeilToInt((float)visibleCount / rowLength);

            for (int i = 0; i < mags.Count; i++) {
                if (i >= maxVisible) { 
                    mags[i].transform.position = new Vector3(0, -100, 0); 
                    continue; 
                }
                
                int row = i % rowLength;
                int col = i / rowLength;
                
                float spacing1 = 1.43f; 
                float spacing2 = 1.65f; 
                
                int magnetsInThisCol = Mathf.Clamp(visibleCount - col * rowLength, 0, rowLength);
                
                // Tam simetrik ortalama matematiği
                float centeredRow = row - (magnetsInThisCol - 1) / 2f;
                float centeredCol = col - (totalRows - 1) / 2f;
                
                Vector3 pos = centerPos + (rowDir * centeredRow * spacing1) + (colDir * centeredCol * spacing2);
                pos.y = 1.25f; 
                mags[i].transform.position = pos;
                mags[i].transform.rotation = Quaternion.identity;
                
                // Stoktayken kesinlikle fizik kapalı ve trigger açık olmalı
                mags[i].SetStatic(true);
                mags[i].isPlaced = false;
            }
        }
        Physics.SyncTransforms(); // Fizik motoruna objelerin yeni yerlerini bildir
    }

    private void DetermineWinnerByMagnets() { 
        isGameOver = true;

        // SÜRE BİTTİĞİNDE ELDE TUTULAN MAGNET VARSA SONUÇLANDIR
        Magnet held = null;
        foreach(var m in allMagnets) {
            if (m != null && !m.isPlaced && IsInsideBoard(m.transform.position)) {
                held = m; break;
            }
        }
        if (held != null) {
            if (IsInsideBoard(held.transform.position)) {
                held.transform.position = new Vector3(held.transform.position.x, 0.61f, held.transform.position.z);
                held.isPlaced = true; held.SetStatic(false);
            } else {
                ReturnToStock(held);
            }
            UpdateScoreUI();
            if (isOnlineMode && IsServer) SyncTurnToClients();
        }

        RefreshAllMagnetsList();
        
        int minCount = 999;
        List<int> winners = new List<int>();

        // Sadece aktif oyuncular arasından en az taşı olanı bul
        for (int i=0; i<4; i++) {
            if (!playerActiveStatus[i]) continue;
            int c = allMagnets.Count(x => x.ownerIndex == i && !x.isPlaced);
            if (c < minCount) {
                minCount = c;
                winners.Clear();
                winners.Add(i);
            } else if (c == minCount) {
                winners.Add(i);
            }
        }
        
        if (winners.Count == 0) return;

        if (winners.Count > 1) {
            // Beraberlik Durumu
            ShowWinScreen("SÜRE BİTTİ!\nBERABERE KALDINIZ!", Color.white);
            if (IsServer) {
                SyncTurnToClients();
                using (var writer = new Unity.Netcode.FastBufferWriter(128, Unity.Collections.Allocator.Temp)) {
                    writer.WriteValueSafe(-2); // Özel beraberlik kodu
                    writer.WriteValueSafe(2);  // 2 = Draw
                    for(int _s=0; _s<4; _s++) writer.WriteValueSafe(statTotalMoves[_s]);
                    for(int _s=0; _s<4; _s++) writer.WriteValueSafe(statClusterEaten[_s]);
                    for(int _s=0; _s<4; _s++) writer.WriteValueSafe(statMagnetsReceived[_s]);
                    for(int _s=0; _s<4; _s++) writer.WriteValueSafe(statFastestMove[_s]);
                    for(int _s=0; _s<4; _s++) writer.WriteValueSafe(statTotalMoveTime[_s]);
                    NetworkManager.Singleton.CustomMessagingManager.SendNamedMessageToAll("GameOver", writer);
                }
            }
        } else {
            int winnerIndex = winners[0];
            string wName = (winnerIndex==0)?p1Name : (winnerIndex==1)?p2Name : (winnerIndex==2)?p3Name : p4Name;
            Color winColor = GetPlayerColor(winnerIndex);
            
            if (isOnlineMode) {
                int myId = GetMyPlayerIndex();
                if (winnerIndex == myId) {
                    ShowWinScreen("SÜRE BİTTİ!\nEN AZ MAGNETİ OLAN SİZ, SİZ KAZANDINIZ!", winColor);
                } else {
                    ShowWinScreen("SÜRE BİTTİ!\n" + wName + " KAZANDI! (EN AZ MAGNET)", winColor);
                }
            } else {
                ShowWinScreen("SÜRE BİTTİ!\n" + wName + " KAZANDI! (EN AZ MAGNET)", winColor);
            }

            if (IsServer) {
                SyncTurnToClients();
                using (var writer = new Unity.Netcode.FastBufferWriter(128, Unity.Collections.Allocator.Temp)) {
                    writer.WriteValueSafe(winnerIndex);
                    writer.WriteValueSafe(1);  // 1 = Time's up win
                    for(int _s=0; _s<4; _s++) writer.WriteValueSafe(statTotalMoves[_s]);
                    for(int _s=0; _s<4; _s++) writer.WriteValueSafe(statClusterEaten[_s]);
                    for(int _s=0; _s<4; _s++) writer.WriteValueSafe(statMagnetsReceived[_s]);
                    for(int _s=0; _s<4; _s++) writer.WriteValueSafe(statFastestMove[_s]);
                    for(int _s=0; _s<4; _s++) writer.WriteValueSafe(statTotalMoveTime[_s]);
                    NetworkManager.Singleton.CustomMessagingManager.SendNamedMessageToAll("GameOver", writer);
                }
            }
        }
    }

    private void UpdateScoreUI() {
        RefreshAllMagnetsList();
        
        float startX = isOnlineMode ? 120f : 30f;
        float spacing = 80f;
        int activeIndex = 0;

        Text[] texts = { p1CountText, p2CountText, p3CountText, p4CountText };
        for (int i = 0; i < 4; i++) {
            if (texts[i] != null) {
                bool isActive = playerActiveStatus[i];
                texts[i].gameObject.SetActive(isActive);
                
                int childIdx = texts[i].transform.GetSiblingIndex() + 1;
                Transform subtitle = null;
                if (texts[i].transform.parent.childCount > childIdx) {
                    subtitle = texts[i].transform.parent.GetChild(childIdx);
                    subtitle.gameObject.SetActive(isActive);
                }

                if (isActive) {
                    float currentX = startX + (activeIndex * spacing);
                    texts[i].rectTransform.anchoredPosition = new Vector2(currentX, 0);
                    if (subtitle != null) subtitle.GetComponent<RectTransform>().anchoredPosition = new Vector2(currentX, -45);
                    activeIndex++;

                    // Online modda client isek server'ın gönderdiği kesin skoru göster, yoksa yerel hesapla
                    int c = playerActiveStatus[i] 
                        ? ((isOnlineMode && !IsServer) ? networkScores[i] : allMagnets.Count(x => x != null && x.ownerIndex == i && !x.isPlaced))
                        : (finalScores[i] != -1 ? finalScores[i] : networkScores[i]);
                    
                    texts[i].text = c.ToString();
                    texts[i].color = GetPlayerColor(i);
                }
            }
        }
    }

    private void CheckWin() {
        if (isGameOver) return;
        // Online modda sadece server kontrol etsin
        if (isOnlineMode && !IsServer) return;
        
        RefreshAllMagnetsList();
        for (int i=0; i<4; i++) {
            if (!playerActiveStatus[i]) continue;
            int c = allMagnets.Count(x => x != null && x.ownerIndex == i && !x.isPlaced);
            if (c == 0) {
                isGameOver = true;
                winnerIndex_Global = i;
                
                string wName = (i==0)?p1Name : (i==1)?p2Name : (i==2)?p3Name : p4Name;
                if (isOnlineMode) {
                    int myId = GetMyPlayerIndex();
                    if (i == myId) {
                        ShowWinScreen("TEBRİKLER!\nTÜM TAŞLARINIZI BİTİRDİNİZ, SİZ KAZANDINIZ!", GetPlayerColor(i));
                    } else {
                        ShowWinScreen("OYUN BİTTİ!\n" + wName + " TÜM TAŞLARINI BİTİRDİ!", GetPlayerColor(i));
                    }
                } else {
                    ShowWinScreen("TEBRİKLER!\n" + wName + " KAZANDI!", GetPlayerColor(i));
                }

                // Online modda client'lara gönder
                if (isOnlineMode && IsServer && NetworkManager.Singleton != null) {
                    SyncTurnToClients();
                    using (var writer = new Unity.Netcode.FastBufferWriter(128, Unity.Collections.Allocator.Temp)) {
                        writer.WriteValueSafe(i);
                        writer.WriteValueSafe(0); // 0 = Placement win
                        for(int _s=0; _s<4; _s++) writer.WriteValueSafe(statTotalMoves[_s]);
                    for(int _s=0; _s<4; _s++) writer.WriteValueSafe(statClusterEaten[_s]);
                    for(int _s=0; _s<4; _s++) writer.WriteValueSafe(statMagnetsReceived[_s]);
                    for(int _s=0; _s<4; _s++) writer.WriteValueSafe(statFastestMove[_s]);
                    for(int _s=0; _s<4; _s++) writer.WriteValueSafe(statTotalMoveTime[_s]);
                        NetworkManager.Singleton.CustomMessagingManager.SendNamedMessageToAll("GameOver", writer);
                    }
                }
                return;
            }
        }
    }


    private void ReadStatsFromBuffer(ref Unity.Netcode.FastBufferReader reader) {
        for(int i=0; i<4; i++) reader.ReadValueSafe(out statTotalMoves[i]);
        for(int i=0; i<4; i++) reader.ReadValueSafe(out statClusterEaten[i]);
        for(int i=0; i<4; i++) reader.ReadValueSafe(out statMagnetsReceived[i]);
        for(int i=0; i<4; i++) reader.ReadValueSafe(out statFastestMove[i]);
        for(int i=0; i<4; i++) reader.ReadValueSafe(out statTotalMoveTime[i]);
    }

    private void SwitchState(GameState s) {
        if(isSoundOn && audioSource && clickSound) {
            audioSource.PlayOneShot(clickSound, 1f);
            Debug.Log("SFX: Click played");
        }
        currentState = s;
        if(mainMenuPanel) mainMenuPanel.SetActive(s==GameState.MainMenu);
        if(modeSelectPanel) modeSelectPanel.SetActive(s==GameState.ModeSelect);
        if(onlineRoomSelectPanel) onlineRoomSelectPanel.SetActive(s==GameState.OnlineRoomSelect);
        if(customMatchPanel) customMatchPanel.SetActive(s==GameState.CustomMatch);
        if(rulesPanel) rulesPanel.SetActive(s==GameState.Rules);
        if(settingsPanel) settingsPanel.SetActive(s==GameState.Settings);
        if(matchmakingPanel) {
            matchmakingPanel.SetActive(s==GameState.Matchmaking);
            if (s == GameState.Matchmaking) StartCoroutine(MatchmakingUIAnimRoutine());
        }
        if(coinFlipPanel) coinFlipPanel.SetActive(s==GameState.CoinFlip);
        if(winPanel) winPanel.SetActive(s==GameState.GameOver);
        if(lobbyBrowserPanel) {
            lobbyBrowserPanel.SetActive(s==GameState.LobbyBrowser);
            if (s == GameState.LobbyBrowser) {
                UpdateLobbyBrowserUI();
                if (_lobbyRefreshRoutine != null) StopCoroutine(_lobbyRefreshRoutine);
                _lobbyRefreshRoutine = StartCoroutine(LobbyAutoRefreshRoutine());
            } else {
                if (_lobbyRefreshRoutine != null) StopCoroutine(_lobbyRefreshRoutine);
            }
        }
        
        if (quitMatchButton) quitMatchButton.SetActive(s == GameState.Playing);
        if (s == GameState.Playing || s == GameState.CoinFlip || s == GameState.CustomMatch || s == GameState.MainMenu) UpdateCameraMode();
        
        gameplayUIElements.RemoveAll(x => x == null);
        foreach(var ui in gameplayUIElements) {
            if (ui != null) ui.SetActive(s == GameState.Playing);
        }

        // Chat Button özel durumu
        Transform chatBtn = null;
        if (topBar) chatBtn = topBar.transform.Find("ChatButton");
        if (chatBtn) chatBtn.gameObject.SetActive(s == GameState.Playing && isOnlineMode);

        // --- SKORLARI CHAT BUTONUNA GÖRE YASLA ---
        if (s == GameState.Playing || s == GameState.CoinFlip) {
            if (topBar && p1CountText && p2CountText && p3CountText && p4CountText) {
                float startX = isOnlineMode ? 120f : 30f;
                float stepX = 80f;
                var texts = new UnityEngine.UI.Text[] { p1CountText, p2CountText, p3CountText, p4CountText };
                for(int i = 0; i < 4; i++) {
                    if (texts[i] != null) {
                        texts[i].GetComponent<RectTransform>().anchoredPosition = new Vector2(startX + i * stepX, 0);
                        int labelIdx = texts[i].transform.GetSiblingIndex() + 1;
                        if (labelIdx < texts[i].transform.parent.childCount) {
                            var lblRt = texts[i].transform.parent.GetChild(labelIdx).GetComponent<RectTransform>();
                            if (lblRt) lblRt.anchoredPosition = new Vector2(startX + i * stepX, -45);
                        }
                    }
                }
            }
        }

        if(s==GameState.Playing) UpdateTurnUI();

        // Skor barı her zaman üstte yatay kalacak (Kullanıcı talebi)
        if (s == GameState.Playing || s == GameState.CoinFlip) {
            if (topBar != null) {
                RectTransform tbRT = topBar.GetComponent<RectTransform>();
                tbRT.anchorMin = new Vector2(0, 1); tbRT.anchorMax = new Vector2(1, 1); tbRT.pivot = new Vector2(0.5f, 1);
                tbRT.anchoredPosition = new Vector2(0, 0);
                tbRT.sizeDelta = new Vector2(0, 130); 
                tbRT.localRotation = Quaternion.identity;
            }
        }
    }
    
    private Coroutine _lobbyRefreshRoutine;
    private IEnumerator LobbyAutoRefreshRoutine() {
        while (currentState == GameState.LobbyBrowser) {
            StartCoroutine(FetchLobbiesRoutine(searchInputField != null ? searchInputField.text : "", true));
            yield return new WaitForSeconds(4f);
        }
    }

    private IEnumerator MatchmakingUIAnimRoutine() {
        RectTransform fillRt = null;
        if (matchmakingPanel != null) {
            Transform p = matchmakingPanel.transform.Find("LoadingBarBg/Pulser");
            if (p) fillRt = p.GetComponent<RectTransform>();
        }
        
        while (currentState == GameState.Matchmaking) {
            if(matchmakingText && !matchmakingText.text.Contains("BULUNDU")) {
                Color arcadeCol = Color.HSVToRGB(Mathf.Repeat(Time.time * 0.5f, 1f), 0.7f, 1f);
                matchmakingText.color = arcadeCol;
            }
            if (fillRt != null) {
                float w = 600f * (0.5f + 0.5f * Mathf.Sin(Time.time * 2f));
                fillRt.sizeDelta = new Vector2(w, 10);
            }
            yield return null;
        }
    }

    private GameObject CreateLauncher(int pIdx) {
        GameObject unit = new GameObject("LauncherPlayer_" + pIdx);
        GameObject baseObj = GameObject.CreatePrimitive(PrimitiveType.Cube); baseObj.transform.SetParent(unit.transform);
        baseObj.transform.localScale = new Vector3(1.5f, 0.8f, 1.5f);
        
        GameObject barrel = GameObject.CreatePrimitive(PrimitiveType.Cylinder); barrel.transform.SetParent(unit.transform);
        barrel.transform.Rotate(90, 0, 0); barrel.transform.localPosition = new Vector3(0, 0.4f, 0.8f);
        barrel.transform.localScale = new Vector3(0.6f, 0.8f, 0.6f);
        
        Color col = GetPlayerColor(pIdx);
        Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.SetColor("_BaseColor", col); mat.SetFloat("_Metallic", 0.9f); mat.SetFloat("_Smoothness", 0.8f);
        
        GameObject techBase = GameObject.CreatePrimitive(PrimitiveType.Cube); techBase.transform.SetParent(unit.transform);
        techBase.transform.localScale = new Vector3(1.8f, 0.5f, 1.8f); techBase.transform.localPosition = new Vector3(0, -0.4f, 0);
        techBase.GetComponent<MeshRenderer>().material = mat;

        baseObj.GetComponent<MeshRenderer>().material = mat; barrel.GetComponent<MeshRenderer>().material = mat;
        
        GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder); ring.transform.SetParent(barrel.transform);
        ring.transform.localScale = new Vector3(1.2f, 0.1f, 1.2f); ring.transform.localPosition = new Vector3(0, 0.8f, 0);
        Material ringMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        ringMat.SetColor("_BaseColor", col); ringMat.EnableKeyword("_EMISSION"); ringMat.SetColor("_EmissionColor", col * 5.0f);
        ring.GetComponent<MeshRenderer>().material = ringMat;

        if(pIdx == 1) unit.transform.Rotate(0, 180, 0);
        else if(pIdx == 2) unit.transform.Rotate(0, 90, 0);
        else if(pIdx == 3) unit.transform.Rotate(0, -90, 0);
        
        return unit;
    }

    private void SpawnMagnets() {
        if (isOnlineMode && !IsServer) return; 
        
        if (magnetPrefab == null) {
            magnetPrefab = Resources.Load<GameObject>("MagnetPrefab");
        }
        
        for(int p=0; p < activePlayerCount; p++) {
            Color pCol = GetPlayerColor(p);
            // Grid pozisyonlarını önceden hesapla
            Vector3 basePos, rowDir, colDir;
            GetStockPlacement(p, out basePos, out rowDir, out colDir);

            for(int i=0; i < magnetsPerPlayer; i++) {
                var magGo = Instantiate(magnetPrefab);
                var mag = magGo.GetComponent<Magnet>();
                mag.gameObject.SetActive(true);
                mag.transform.localScale = new Vector3(1.65f, 1.65f, 1.65f);
                
                if (isOnlineMode && IsServer) {
                    var no = magGo.GetComponent<NetworkObject>();
                    if (no == null) no = magGo.AddComponent<NetworkObject>();
                    no.Spawn(true);
                }
                
                int row = i % 6;
                int col = i / 6;
                int magnetsInThisCol = Mathf.Clamp(magnetsPerPlayer - col * 6, 0, 6);
                float rowCenterShift = ((6 - magnetsInThisCol) * 1.43f) / 2f;
                
                mag.transform.position = basePos + (rowDir * (row * 1.43f + rowCenterShift)) + (colDir * col * 1.65f);
                mag.transform.rotation = Quaternion.identity;
                
                mag.ownerIndex = p; 
                mag.isPlaced = false;
                mag.Setup(p, pCol);
                mag.SetStatic(true);
                
                allMagnets.Add(mag); // Listeye manuel ekle (eski silinmeyenleri almamak için)
            }
        }
        // RefreshAllMagnetsList(); çağrısını kaldırdık, çünkü destroy bekleyenleri de bulup skoru 24 yapıyor
    }

    private GameObject CreateUIEl(Transform p, string n, Color c) {
        GameObject go = new GameObject(n); go.transform.SetParent(p);
        Image img = go.AddComponent<Image>(); img.color = c; return go;
    }

    private void CreateCorner(Transform parent, Vector2 anchor, Color col) {
        GameObject vLine = CreateUIEl(parent, "V", col); RectTransform vRt = vLine.GetComponent<RectTransform>();
        vRt.anchorMin = vRt.anchorMax = vRt.pivot = anchor; vRt.sizeDelta = new Vector2(4, 150);
        vRt.anchoredPosition = new Vector2(anchor.x == 0 ? 40 : -40, anchor.y == 1 ? -40 : 40);
        GameObject hLine = CreateUIEl(parent, "H", col); RectTransform hRt = hLine.GetComponent<RectTransform>();
        hRt.anchorMin = hRt.anchorMax = hRt.pivot = anchor; hRt.sizeDelta = new Vector2(150, 4);
        hRt.anchoredPosition = new Vector2(anchor.x == 0 ? 40 : -40, anchor.y == 1 ? -40 : 40);
    }
    
    private IEnumerator AnimateSpaceBackground(Transform parent) {
        Texture2D gridTex = new Texture2D(128, 128); Color baseCol = new Color(0,0,0,0);
        Color lineCol = isDarkMode ? new Color(1f, 1f, 1f, 0.04f) : new Color(0f, 0.1f, 0.2f, 0.08f);
        for(int y=0; y<128; y++) for(int x=0; x<128; x++) gridTex.SetPixel(x, y, (x < 2 || y < 2) ? lineCol : baseCol);
        gridTex.Apply();
        
        GameObject gridObj = new GameObject("BgGrid"); gridObj.transform.SetParent(parent); gridObj.transform.SetAsFirstSibling();
        gridObj.transform.localScale = Vector3.one; RawImage ri = gridObj.AddComponent<RawImage>(); ri.texture = gridTex; ri.uvRect = new Rect(0,0, 10, 20); 
        RectTransform riRt = gridObj.GetComponent<RectTransform>(); riRt.anchorMin = Vector2.zero; riRt.anchorMax = Vector2.one; riRt.offsetMin = riRt.offsetMax = Vector2.zero;
        
        List<RectTransform> stars = new List<RectTransform>(); List<float> speeds = new List<float>();
        Color[] sCols = isDarkMode ? new Color[]{ p2Color, p1Color, Color.white, new Color(1, 0, 1) } : new Color[]{ p2Color * 0.7f, p1Color * 0.7f, new Color(0.1f, 0.15f, 0.25f, 0.4f), new Color(0.5f, 0, 0.5f, 0.4f) };
        for(int i=0; i<45; i++) {
            GameObject star = new GameObject("Star"); star.transform.SetParent(parent); star.transform.SetAsFirstSibling();
            Image img = star.AddComponent<Image>(); img.color = sCols[UnityEngine.Random.Range(0, sCols.Length)];
            RectTransform sRt = star.GetComponent<RectTransform>(); sRt.anchorMin = sRt.anchorMax = new Vector2(0.5f, 0.5f);
            sRt.sizeDelta = new Vector2(UnityEngine.Random.Range(4, 8), UnityEngine.Random.Range(4, 8));
            sRt.anchoredPosition = new Vector2(UnityEngine.Random.Range(-550, 550), UnityEngine.Random.Range(-1000, 1000));
            stars.Add(sRt); speeds.Add(UnityEngine.Random.Range(20f, 75f));
        }

        while(true) {
            if(ri == null) yield break;
            ri.uvRect = new Rect(ri.uvRect.x, ri.uvRect.y - Time.deltaTime * 0.05f, 10, 20);
            for(int i=0; i<stars.Count; i++) {
                if(!stars[i]) continue;
                Vector2 pos = stars[i].anchoredPosition; pos.y += Time.deltaTime * speeds[i];
                if(pos.y > 1100) { pos.y = -1100; pos.x = UnityEngine.Random.Range(-550, 550); }
                stars[i].anchoredPosition = pos;
            }
            yield return null;
        }
    }

    private void CreateUltraMinimalUI() {
        customButtons.Clear(); gameplayUIElements.Clear();
        GameObject cv = new GameObject("UICanvas");
        Canvas c = cv.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler cs = cv.AddComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1080, 1920); 
        cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight; 
        // Eğer ekran yataysa (PC) yüksekliğe göre eşleştir ki ekrana sığsın, dikeyse (Mobil) ortalama veya genişlik bazlı kalsın.
        cs.matchWidthOrHeight = ((float)Screen.width / Screen.height > 1.0f) ? 1f : 0.5f; 
        cv.AddComponent<GraphicRaycaster>();

        CreateGameplayUI(cv.transform); CreateMainMenu(cv.transform); CreateSettingsPanel(cv.transform);
        CreateModeSelectPanel(cv.transform); CreateOnlineRoomSelectPanel(cv.transform); CreateCustomMatchPanel(cv.transform); CreateRulesPanel(cv.transform);
        CreateMatchmakingPanel(cv.transform); SetupEggScreenUI(cv.transform); CreateLobbyBrowserPanel(cv.transform);

        SwitchState(currentState);
    }

    private void CreateMainMenu(Transform cv) {
        mainMenuPanel = CreateSolidPanel(cv, "Main", new Color(0.02f, 0.02f, 0.05f)); 
        StartCoroutine(AnimateSpaceBackground(mainMenuPanel.transform));
        CreateCorner(mainMenuPanel.transform, new Vector2(0, 1), p2Color); CreateCorner(mainMenuPanel.transform, new Vector2(1, 0), p1Color); 
        
        string word = "KLUSTER"; List<RectTransform> titleLetters = new List<RectTransform>(); float[] xPos = { -345, -230, -115, 0, 115, 230, 345 }; 
        for(int i=0; i<word.Length; i++) {
            Text lt = CreateElegantText(mainMenuPanel.transform, word[i].ToString(), new Vector2(xPos[i], 320), 160, (i == 0) ? p1Color : TextColor, 180, 200, true, true);
            titleLetters.Add(lt.GetComponent<RectTransform>());
        }
        StartCoroutine(AnimateIntroTitle(titleLetters, xPos));
        CreateElegantText(mainMenuPanel.transform, "M  A  G  N  E  T", new Vector2(0, 150), 32, p2Color, 600, 80, true);
        
        GameObject playBtn = CreateGlassButton(mainMenuPanel.transform, "▶  O Y U N A  B A Ş L A", new Vector2(0, -320), () => SwitchState(GameState.ModeSelect), 720, 130, 42);
        playBtn.GetComponent<Image>().color = new Color(1f, 0.45f, 0.05f, 0.95f); // Neon Turuncu
        playBtn.GetComponent<Outline>().effectColor = new Color(1f, 0.8f, 0f, 0.6f);
        CreateGlassButton(mainMenuPanel.transform, "K U R A L L A R", new Vector2(0, -480), () => SwitchState(GameState.Rules), 720, 110, 36);
        CreateGlassButton(mainMenuPanel.transform, "A Y A R L A R", new Vector2(0, -620), () => SwitchState(GameState.Settings), 720, 110, 36);
    }

    private void OnQuitMatch() {
        if (isGameOver) return;
        string winnerName = (currentPlayer == 0) ? p2Name : p1Name;
        string winnerMsg = "OYUNDAN ÇIKILDI!\n" + winnerName + " KAZANDI!";
        Color winColor = (currentPlayer == 0) ? p2Color : p1Color;
        ShowForfeitWin(winnerMsg, winColor);
    }

    private void ShowForfeitWin(string msg, Color col) {
        isGameOver = true; 
        currentWinColor = col; // Tematik renk ayarlandı
        // Mesajı subtitle ve title olarak ayır
        if (msg.Contains("\n")) {
            string[] parts = msg.Split('\n');
            // Daha opak ve altın renginde alt başlık
            if (winSubtitleText != null) { winSubtitleText.text = parts[0]; winSubtitleText.color = new Color(1f, 0.85f, 0.1f, 1f); }
            if (winText != null) { winText.text = parts[1]; winText.color = col; }
        } else {
            if (winSubtitleText != null) { winSubtitleText.text = ""; }
            if (winText != null) { winText.text = msg; winText.color = col; }
        }
        SwitchState(GameState.GameOver);
        
        // Kutlama efektleri
        StartCoroutine(VictoryCelebration(col));
    }

    private IEnumerator VictoryFireworkEffect(Color winColor) {
        GameObject flashObj = new GameObject("VictoryFlash");
        Destroy(flashObj, 5f); // Failsafe against StopAllCoroutines
        flashObj.transform.position = Vector3.up * 5f;
        Light flashLight = flashObj.AddComponent<Light>();
        flashLight.type = LightType.Point;
        flashLight.color = winColor;
        flashLight.intensity = 50f;
        flashLight.range = 100f;
        
        StartCoroutine(CameraShakeRoutine(0.6f, 0.3f));
        
        for (int burst = 0; burst < 10; burst++) { // Biraz daha fazla fişek
            StartCoroutine(SpawnFirework(
                new Vector3(Random.Range(-12f, 12f), Random.Range(6f, 14f), Random.Range(-6f, 6f)), 
                Color.HSVToRGB(Random.value, 1f, 1f) // Tamamen rastgele tüm gökkuşağı renkleri
            ));
            yield return new WaitForSeconds(0.25f);
        }

        float elapsed = 0;
        while (elapsed < 2f) {
            elapsed += Time.deltaTime;
            if (flashLight != null) flashLight.intensity = Mathf.Lerp(50f, 0f, elapsed / 2f);
            yield return null;
        }
        if (flashObj) Destroy(flashObj);
    }

    private IEnumerator SpawnFirework(Vector3 position, Color color) {
        if(isSoundOn && audioSource && clusterSound) audioSource.PlayOneShot(clusterSound, 0.8f);
        
        GameObject fwLightObj = new GameObject("FWLight");
        Destroy(fwLightObj, 2f); // Failsafe against StopAllCoroutines
        fwLightObj.transform.position = position;
        Light fwLight = fwLightObj.AddComponent<Light>();
        fwLight.type = LightType.Point;
        fwLight.color = color;
        fwLight.intensity = 40f;
        fwLight.range = 30f;

        int particleCount = 70;
        List<GameObject> particles = new List<GameObject>();
        List<Vector3> velocities = new List<Vector3>();

        for (int i = 0; i < particleCount; i++) {
            GameObject p = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(p, 2f); // Failsafe against StopAllCoroutines
            p.transform.position = position;
            p.transform.localScale = Vector3.one * Random.Range(0.25f, 0.55f);
            Destroy(p.GetComponent<Collider>());
            
            Material mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            mat.SetColor("_BaseColor", color * 8f); // Çok daha parlak (Opaklığı yüksek)
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color * 16f); // Flaş patlaması hissiyatı artırıldı
            p.GetComponent<MeshRenderer>().material = mat;

            TrailRenderer tr = p.AddComponent<TrailRenderer>();
            tr.time = 0.65f; // İzler daha uzun süre kalsın
            tr.startWidth = 0.5f; // İzler daha kalın
            tr.endWidth = 0f;
            tr.material = mat;
            
            particles.Add(p);
            velocities.Add(Random.onUnitSphere * Random.Range(10f, 22f));
        }

        float duration = 1.5f;
        float elapsed = 0f;
        while (elapsed < duration) {
            elapsed += Time.deltaTime;
            float progress = elapsed / duration;

            fwLight.intensity = Mathf.Lerp(40f, 0f, progress);

            for (int i = 0; i < particles.Count; i++) {
                if (particles[i] == null) continue;
                velocities[i] += Vector3.down * 15f * Time.deltaTime;
                particles[i].transform.position += velocities[i] * Time.deltaTime;
                particles[i].transform.localScale = Vector3.Lerp(particles[i].transform.localScale, Vector3.zero, Time.deltaTime * 2f);
            }
            yield return null;
        }

        foreach (var p in particles) if (p) Destroy(p);
        if (fwLightObj) Destroy(fwLightObj);
    }

    private void CreateSettingsPanel(Transform canvasTransform) {
        settingsPanel = CreateSolidPanel(canvasTransform, "Settings", new Color(0.02f, 0.02f, 0.05f));
        StartCoroutine(AnimateSpaceBackground(settingsPanel.transform));
        CreateCorner(settingsPanel.transform, new Vector2(0, 1), p2Color); CreateCorner(settingsPanel.transform, new Vector2(1, 0), p1Color); 
        CreateElegantText(settingsPanel.transform, "AYARLAR", new Vector2(0, 750), 100, p1Color, 1000, 150, true);
        GameObject sLine = CreateSolidPanel(settingsPanel.transform, "SLine", p1Color);
        RectTransform slRt = sLine.GetComponent<RectTransform>(); slRt.anchorMin = slRt.anchorMax = slRt.pivot = new Vector2(0.5f, 0.5f);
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
        CreateCorner(modeSelectPanel.transform, new Vector2(0, 1), p2Color); CreateCorner(modeSelectPanel.transform, new Vector2(1, 0), p1Color);
        
        CreateElegantText(modeSelectPanel.transform, "M O D   S E Ç İ M İ", new Vector2(0, 700), 80, new Color(1f, 0.85f, 0.1f), 1000, 150, true);

        // ÇEVRİMİÇİ OYNA butonu (Daha fütüristik / derin mavi)
        GameObject onlineBtn = CreateGlassButton(modeSelectPanel.transform, "🌐  Ç E V R İ M İ Ç İ   O Y N A", new Vector2(0, 250), () => {
            isOnlineMode = true;
            SwitchState(GameState.OnlineRoomSelect);
        }, 800, 150, 42);
        onlineBtn.GetComponent<Image>().color = new Color(0.1f, 0.4f, 1f, 0.9f); // Fütüristik Neon Mavi

        // ÇEVRİMDIŞI OYNA butonu (Yönlendirmesi OnlineRoomSelect'e değişti)
        GameObject offlineBtn = CreateGlassButton(modeSelectPanel.transform, "📱  Ç E V R İ M D I Ş I   O Y N A", new Vector2(0, 20), () => {
            isOnlineMode = false;
            SwitchState(GameState.OnlineRoomSelect);
        }, 800, 150, 42);
        offlineBtn.GetComponent<Image>().color = p1Color;

        CreateGlassButton(modeSelectPanel.transform, "←  ANA MENÜ", new Vector2(0, -500), () => SwitchState(GameState.MainMenu), 400, 100, 32);
    }


    private void CreateOnlineRoomSelectPanel(Transform cv) {
        onlineRoomSelectPanel = CreateSolidPanel(cv, "OnlineRoom", BgColor);
        StartCoroutine(AnimateSpaceBackground(onlineRoomSelectPanel.transform));
        CreateCorner(onlineRoomSelectPanel.transform, new Vector2(0, 1), p2Color); CreateCorner(onlineRoomSelectPanel.transform, new Vector2(1, 0), p1Color);
        
        CreateElegantText(onlineRoomSelectPanel.transform, "O Y U N C U   S A Y I S I", new Vector2(0, 700), 80, new Color(1f, 0.85f, 0.1f), 1000, 150, true);
        
        void AddMatchBtn(string t, int maxPlayers, Vector2 pos, Color c) {
            CreateGlassButton(onlineRoomSelectPanel.transform, t, pos, () => {
                activePlayerCount = maxPlayers;
                if (isOnlineMode) {
                    SwitchState(GameState.LobbyBrowser);
                } else {
                    // Çevrimdışı özel ayarlar: Elips, Neon Void (0), kişi sayısına göre taş
                    activePlayerCount = maxPlayers;
                    magnetsPerPlayer = (maxPlayers == 2) ? 12 : (maxPlayers == 3 ? 8 : 6);
                    currentShape = BoardShape.Ellipse;
                    currentEnvThemeIndex = 0; 
                    
                    for(int i=0; i<4; i++) playerActiveStatus[i] = (i < activePlayerCount);
                    RefreshAllMagnetsList(); foreach(var m in allMagnets) if(m) Destroy(m.gameObject); allMagnets.Clear();
                    UpdateTheme(); UpdateBoard3D(); SpawnMagnets(); CheckWin(); RepositionAllStocks(); StartCoinFlip();
                }
            }, 750, 140, 40).GetComponent<Image>().color = c;
        }
        AddMatchBtn("2 KİŞİLİK", 2, new Vector2(0, 300), p1Color);
        AddMatchBtn("3 KİŞİLİK", 3, new Vector2(0, 120), p3Color);
        AddMatchBtn("4 KİŞİLİK", 4, new Vector2(0, -60), p4Color);

        CreateGlassButton(onlineRoomSelectPanel.transform, "←  GERİ DÖN", new Vector2(0, -500), () => SwitchState(GameState.ModeSelect), 400, 100, 32);
    }

    private GameObject lobbyListContainer;
    private InputField searchInputField;
    private List<GameObject> lobbyButtons = new List<GameObject>();

    private bool isHostingLobby = false;
    private InputField roomNameInputField;
    private GameObject createRoomBtnObj;
    private GameObject closeRoomBtnObj;
    private Text lobbyBrowserTitle;
    private Text warningText;
    private GameObject hostInfoContainer;
    private Text hostRoomNameText;
    private Text hostRoomStatusText;

    private void CreateLobbyBrowserPanel(Transform cv) {
        lobbyBrowserPanel = CreateSolidPanel(cv, "LobbyBrowser", BgColor);
        StartCoroutine(AnimateSpaceBackground(lobbyBrowserPanel.transform));
        CreateCorner(lobbyBrowserPanel.transform, new Vector2(0, 1), p2Color); CreateCorner(lobbyBrowserPanel.transform, new Vector2(1, 0), p1Color);
        
        lobbyBrowserTitle = CreateElegantText(lobbyBrowserPanel.transform, "X KİŞİLİK ODALAR", new Vector2(0, 700), 75, new Color(1f, 0.85f, 0.1f), 1000, 150, true);
        
        searchInputField = CreateInputField(lobbyBrowserPanel.transform, "Oda Ara...", new Vector2(-150, 520), 450, 90, 35);
        GameObject araBtnGo = CreateGlassButton(lobbyBrowserPanel.transform, "ARA", new Vector2(250, 520), () => {
            StartCoroutine(FetchLobbiesRoutine(searchInputField.text));
        }, 150, 90, 30);
        araBtnGo.name = "ARA";
        araBtnGo.GetComponent<Image>().color = p2Color;

        lobbyListContainer = new GameObject("ListContainer");
        lobbyListContainer.transform.SetParent(lobbyBrowserPanel.transform);
        RectTransform listRt = lobbyListContainer.AddComponent<RectTransform>();
        listRt.anchorMin = new Vector2(0.5f, 0.5f); listRt.anchorMax = new Vector2(0.5f, 0.5f);
        listRt.pivot = new Vector2(0.5f, 0.5f);
        listRt.anchoredPosition = new Vector2(0, 100); listRt.sizeDelta = new Vector2(800, 600);

        hostInfoContainer = new GameObject("HostInfoContainer");
        hostInfoContainer.transform.SetParent(lobbyBrowserPanel.transform);
        RectTransform hiRt = hostInfoContainer.AddComponent<RectTransform>();
        hiRt.anchorMin = new Vector2(0.5f, 0.5f); hiRt.anchorMax = new Vector2(0.5f, 0.5f);
        hiRt.pivot = new Vector2(0.5f, 0.5f);
        hiRt.anchoredPosition = new Vector2(0, 300); hiRt.sizeDelta = new Vector2(800, 300);

        hostRoomNameText = CreateElegantText(hostInfoContainer.transform, "ODA ADI", new Vector2(0, 100), 60, new Color(0.2f, 0.8f, 0.2f), 800, 100, true);
        hostRoomStatusText = CreateElegantText(hostInfoContainer.transform, "OYUNCU BEKLENİYOR (1/2)", new Vector2(0, 0), 45, Color.white, 800, 100);
        CreateElegantText(hostInfoContainer.transform, "D İ Ğ E R   A Ç I K   O D A L A R", new Vector2(0, -140), 45, new Color(0.8f, 0.8f, 0.8f), 800, 80, true);

        warningText = CreateElegantText(lobbyBrowserPanel.transform, "", new Vector2(0, -180), 35, Color.red, 800, 80, true);

        roomNameInputField = CreateInputField(lobbyBrowserPanel.transform, "ODA İSMİ YAZIN", new Vector2(0, -280), 600, 90, 35);

        createRoomBtnObj = CreateGlassButton(lobbyBrowserPanel.transform, "YENİ ODA KUR", new Vector2(0, -390), () => {
            string rName = string.IsNullOrEmpty(roomNameInputField.text) ? "Kluster Odası" : roomNameInputField.text;
            StartCoroutine(CreateLobbyRoutine(activePlayerCount, rName));
        }, 600, 110, 40);
        createRoomBtnObj.GetComponent<Image>().color = p4Color;

        closeRoomBtnObj = CreateGlassButton(lobbyBrowserPanel.transform, "ODAMI KAPAT", new Vector2(0, -390), () => {
            ShowLobbyExitPopup(() => {
                StartCoroutine(CloseMyLobbyRoutine());
            }, false);
        }, 600, 110, 40);
        closeRoomBtnObj.GetComponent<Image>().color = new Color(0.8f, 0.1f, 0.1f, 0.9f);

        CreateGlassButton(lobbyBrowserPanel.transform, "←  GERİ DÖN", new Vector2(0, -520), () => {
            if (isHostingLobby || _currentLobby != null) {
                ShowLobbyExitPopup(() => {
                    StartCoroutine(CloseMyLobbyRoutine());
                    SwitchState(GameState.OnlineRoomSelect);
                }, true);
            } else {
                SwitchState(GameState.OnlineRoomSelect);
            }
        }, 400, 100, 32);
    }

    private void ShowLobbyExitPopup(Action onConfirm, bool isGoingBack = false) {
        if (lobbyBrowserPanel.transform.Find("ExitPopup") != null) return; // Zaten açıksa tekrar açma
        
        GameObject popup = CreateSolidPanel(lobbyBrowserPanel.transform, "ExitPopup", new Color(0,0,0,0.95f));
        popup.name = "ExitPopup";
        string title = isHostingLobby ? "ODANIZ KAPATILACAK" : "ODADAN AYRILACAKSINIZ";
        
        string subMsg;
        if (isHostingLobby) {
            subMsg = isGoingBack ? "Geri dönmek için odanızın kapatılması gerekiyor. Emin misiniz?" : "Odanızı kapatmak istediğinizden emin misiniz?";
        } else {
            subMsg = isGoingBack ? "Geri dönmek için odadan ayrılmanız gerekiyor. Emin misiniz?" : "Odadan ayrılmak istediğinizden emin misiniz?";
        }

        string btnText = isHostingLobby ? "EVET, KAPAT" : "EVET, AYRIL";
        
        CreateElegantText(popup.transform, title, new Vector2(0, 100), 50, new Color(1f, 0.25f, 0.2f), 700, 150, true);
        CreateElegantText(popup.transform, subMsg, new Vector2(0, 0), 32, Color.white, 700, 100, true);
        
        CreateGlassButton(popup.transform, btnText, new Vector2(-200, -150), () => {
            Destroy(popup);
            onConfirm?.Invoke();
        }, 350, 100, 32).GetComponent<Image>().color = new Color(0.8f, 0.1f, 0.1f, 0.9f);
        
        CreateGlassButton(popup.transform, "İPTAL", new Vector2(200, -150), () => {
            Destroy(popup);
        }, 350, 100, 32);
    }

    private void UpdateLobbyBrowserUI() {
        bool inRoom = _currentLobby != null || isJoining || isHostingLobby;

        if (warningText) warningText.text = "";
        if (createRoomBtnObj) createRoomBtnObj.SetActive(!inRoom);
        if (roomNameInputField) roomNameInputField.gameObject.SetActive(!inRoom);
        if (closeRoomBtnObj) {
            closeRoomBtnObj.SetActive(inRoom);
            if (inRoom) {
                Text btnTxt = closeRoomBtnObj.GetComponentInChildren<Text>();
                if (btnTxt != null) btnTxt.text = isHostingLobby ? "ODAMI KAPAT" : "ODADAN AYRIL";
            }
        }
        
        if (closeRoomBtnObj) {
            closeRoomBtnObj.transform.GetChild(0).GetComponent<Text>().text = isHostingLobby ? "ODAMI KAPAT" : "ODADAN AYRIL";
        }

        if (hostInfoContainer) hostInfoContainer.SetActive(inRoom);
        if (searchInputField) searchInputField.gameObject.SetActive(!inRoom);
        var araBtn = lobbyBrowserPanel.transform.Find("ARA");
        if (araBtn) araBtn.gameObject.SetActive(!inRoom);

        if (lobbyBrowserTitle) {
            if (isHostingLobby) lobbyBrowserTitle.text = "SENİN ODAN";
            else if (isJoining) lobbyBrowserTitle.text = "KATILDIĞIN ODA";
            else lobbyBrowserTitle.text = activePlayerCount + " KİŞİLİK ODALAR";
        }

        if (lobbyListContainer) {
            RectTransform listRt = lobbyListContainer.GetComponent<RectTransform>();
            if (inRoom) {
                listRt.anchoredPosition = new Vector2(0, -100); 
                listRt.sizeDelta = new Vector2(800, 400);
            } else {
                listRt.anchoredPosition = new Vector2(0, 100); 
                listRt.sizeDelta = new Vector2(800, 600);
            }
        }

        if (inRoom && _currentLobby != null) {
            if (hostRoomNameText) hostRoomNameText.text = _currentLobby.Name;
            int connectedCount = _currentLobby.MaxPlayers - _currentLobby.AvailableSlots;
            // Host için NetworkManager'dan daha güncel bilgi alabiliriz
            if (isHostingLobby && NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening) {
                int netCount = NetworkManager.Singleton.ConnectedClientsIds.Count;
                if (netCount > connectedCount) connectedCount = netCount;
            }
            if (hostRoomStatusText) hostRoomStatusText.text = $"BEKLENİYOR ({connectedCount}/{_currentLobby.MaxPlayers})...";
        }
    }

    private IEnumerator FetchLobbiesRoutine(string searchFilter, bool silent = false) {
        bool showLoading = !silent;
        GameObject loadingTxtObj = null;

        if (showLoading) {
            foreach (var b in lobbyButtons) Destroy(b);
            lobbyButtons.Clear();
            loadingTxtObj = CreateElegantText(lobbyListContainer.transform, "ODALAR ARANIYOR...", Vector2.zero, 40, Color.white, 800, 100).gameObject;
            loadingTxtObj.name = "LoadingTxt";
        }

        System.Threading.Tasks.Task<Unity.Services.Lobbies.Models.QueryResponse> queryTask = null;
        try { 
            var queryOptions = new QueryLobbiesOptions {
                Filters = new List<QueryFilter> {
                    new QueryFilter(QueryFilter.FieldOptions.AvailableSlots, "0", QueryFilter.OpOptions.GT)
                }
            };
            if (!string.IsNullOrEmpty(searchFilter)) {
                queryOptions.Filters.Add(new QueryFilter(QueryFilter.FieldOptions.Name, searchFilter, QueryFilter.OpOptions.CONTAINS));
            }
            queryTask = LobbyService.Instance.QueryLobbiesAsync(queryOptions); 
        } catch (Exception e) { Debug.LogWarning("Lobi sorgulama hatası: " + e.Message); }

        if (queryTask != null) {
            yield return new WaitUntil(() => queryTask.IsCompleted);
            
            if (loadingTxtObj) Destroy(loadingTxtObj);
            else {
                var loadingTxt = lobbyListContainer.transform.Find("LoadingTxt");
                if (loadingTxt) Destroy(loadingTxt.gameObject);
            }

            if (queryTask.IsCompletedSuccessfully) {
                foreach (var b in lobbyButtons) Destroy(b);
                lobbyButtons.Clear();
                var lobbies = queryTask.Result.Results;
                // Yerel filtreleme: Sadece activePlayerCount ile eşleşenleri al
                var filteredLobbies = lobbies.Where(l => l.MaxPlayers == activePlayerCount).ToList();

                if (filteredLobbies.Count == 0 && _currentLobby == null && !isHostingLobby && !isJoining) {
                    GameObject txt = CreateElegantText(lobbyListContainer.transform, "AÇIK ODA BULUNAMADI", Vector2.zero, 40, Color.gray, 800, 100).gameObject;
                    lobbyButtons.Add(txt);
                } else {
                    float yPos = (_currentLobby != null || isJoining || isHostingLobby) ? 50 : 250;
                    
                    if (isHostingLobby && _currentLobby != null) {
                        var myLobbyUpdated = lobbies.FirstOrDefault(l => l.Id == _currentLobby.Id);
                        if (myLobbyUpdated != null) {
                            _currentLobby = myLobbyUpdated;
                            UpdateLobbyBrowserUI();
                        }
                    }
                    
                    foreach (var lobby in filteredLobbies) {
                        if ((_currentLobby != null && lobby.Id == _currentLobby.Id) || lobby.Id == _joiningLobbyId) continue;
                        
                        int currentPlayers = lobby.MaxPlayers - lobby.AvailableSlots;
                        string btnText = $"{lobby.Name}  ({currentPlayers}/{lobby.MaxPlayers})";
                        GameObject btn = CreateGlassButton(lobbyListContainer.transform, btnText, new Vector2(0, yPos), () => {
                            if (_currentLobby != null) {
                                ShowLobbyWarning(isHostingLobby ? "Önce kendi odanızı kapatmalısınız!" : "Önce bulunduğunuz odadan ayrılmalısınız!");
                            } else {
                                StartCoroutine(JoinLobbyByIdRoutine(lobby.Id));
                            }
                        }, 750, 120, 35);
                        btn.GetComponent<Image>().color = p1Color;
                        lobbyButtons.Add(btn);
                        yPos -= 140;
                        if (yPos < -200) break; // Sadece ilk birkaç odayı göster
                    }
                }
            } else {
                if (!silent) {
                    foreach (var b in lobbyButtons) Destroy(b);
                    lobbyButtons.Clear();
                    GameObject txt = CreateElegantText(lobbyListContainer.transform, "BAĞLANTI HATASI!", Vector2.zero, 40, Color.red, 800, 100).gameObject;
                    lobbyButtons.Add(txt);
                }
            }
        }
    }

    private string _joiningLobbyId = "";
    private Coroutine _clearWarningRoutine;
    private void ShowLobbyWarning(string msg) {
        if (warningText) {
            warningText.text = msg;
            if (_clearWarningRoutine != null) StopCoroutine(_clearWarningRoutine);
            _clearWarningRoutine = StartCoroutine(ClearLobbyWarningRoutine());
        }
    }
    private IEnumerator ClearLobbyWarningRoutine() {
        yield return new WaitForSeconds(3f);
        if (warningText) warningText.text = "";
    }

    private IEnumerator JoinLobbyByIdRoutine(string lobbyId) {
        if ((isJoining || isHostingLobby) && _currentLobby != null && _currentLobby.Id == lobbyId) yield break;

        // Eski odadan çık
        if (isHostingLobby) {
            if (_heartbeatRoutine != null) { StopCoroutine(_heartbeatRoutine); _heartbeatRoutine = null; }
            if (_currentLobby != null) {
                var deleteTask = LobbyService.Instance.DeleteLobbyAsync(_currentLobby.Id);
                yield return new WaitUntil(() => deleteTask.IsCompleted);
            }
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening) NetworkManager.Singleton.Shutdown();
            isHostingLobby = false;
            _currentLobby = null;
            PlayerPrefs.DeleteKey("LastCreatedLobbyId");
        } else if (_currentLobby != null) {
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening) NetworkManager.Singleton.Shutdown();
            if (_currentLobby != null) {
                try { LobbyService.Instance.RemovePlayerAsync(_currentLobby.Id, AuthenticationService.Instance.PlayerId); } catch {}
            }
            _currentLobby = null;
        }

        isJoining = true;
        _joiningLobbyId = lobbyId;
        isOnlineMode = true;
        SwitchState(GameState.LobbyBrowser);
        UpdateLobbyBrowserUI();
        if (hostRoomStatusText) hostRoomStatusText.text = "ODAYA BAĞLANILIYOR...";
        
        var joinTask = LobbyService.Instance.JoinLobbyByIdAsync(lobbyId);
        yield return new WaitUntil(() => joinTask.IsCompleted);
        
        if (joinTask.IsCompletedSuccessfully) {
            _currentLobby = joinTask.Result;
            _joiningLobbyId = "";
            isJoining = false; // Bypass JoinGameRoutine's check
            StartCoroutine(JoinGameRoutine(_currentLobby.Data["RelayCode"].Value));
        } else {
            _joiningLobbyId = "";
            if (hostRoomStatusText) hostRoomStatusText.text = "ODAYA BAĞLANILAMADI!";
            yield return new WaitForSeconds(2f);
            isJoining = false;
            _currentLobby = null;
            UpdateLobbyBrowserUI();
        }
    }

    private Lobby _currentLobby;
    private float _lobbyPollTimer;

    private async void PollLobbyChanges() {
        if (currentState != GameState.Matchmaking && currentState != GameState.LobbyBrowser) return; 
        if (_currentLobby == null || string.IsNullOrEmpty(_currentLobby.Id)) return;
        try {
            _currentLobby = await LobbyService.Instance.GetLobbyAsync(_currentLobby.Id);
            if (_currentLobby == null) return;
            // Her zaman lobi bilgisini güncelle (hem host hem client için kişi sayısı doğru görünsün)
            UpdateLobbyBrowserUI();
        } catch (Exception e) { Debug.Log("Lobi hatası: " + e.Message); }
    }

    private IEnumerator AutoLobbyMatchmaking(int maxPlayers) {
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening) {
            NetworkManager.Singleton.Shutdown();
            yield return new WaitForSeconds(0.8f);
        }
        
        isOnlineMode = true;
        activePlayerCount = maxPlayers; 
        SwitchState(GameState.Matchmaking);
        if (matchmakingText) matchmakingText.text = $"RAKİP ARANIYOR (0/{maxPlayers})...";

        int retryCount = 5; // Daha fazla deneme
        bool joined = false;

        while (retryCount > 0 && !joined) {
            yield return new WaitForSeconds(1.0f); // Daha hızlı tarama
            System.Threading.Tasks.Task<Unity.Services.Lobbies.Models.QueryResponse> queryTask = null;
            try { 
                var queryOptions = new QueryLobbiesOptions {
                    Filters = new List<QueryFilter> {
                        new QueryFilter(QueryFilter.FieldOptions.AvailableSlots, "0", QueryFilter.OpOptions.GT)
                    }
                };
                queryTask = LobbyService.Instance.QueryLobbiesAsync(queryOptions); 
            } catch (Exception e) { Debug.LogWarning("Lobi sorgulama hatası: " + e.Message); }

            if (queryTask != null) {
                yield return new WaitUntil(() => queryTask.IsCompleted);
                if (queryTask.IsCompletedSuccessfully) {
                    var lobbies = queryTask.Result.Results;
                    foreach (var lobby in lobbies) {
                        if (lobby.MaxPlayers == maxPlayers && lobby.AvailableSlots > 0) {
                            if (matchmakingText) {
                                int currentPlayers = lobby.MaxPlayers - lobby.AvailableSlots;
                                matchmakingText.text = $"ODA BULUNDU ({currentPlayers}/{maxPlayers})\nBAĞLANILIYOR...";
                                matchmakingText.color = Color.green;
                            }
                            _currentLobby = lobby;
                            StartCoroutine(JoinGameRoutine(lobby.Data["RelayCode"].Value));
                            joined = true;
                            break;
                        }
                    }
                }
            }
            retryCount--;
            if (!joined && retryCount > 0) {
                if (matchmakingText) matchmakingText.text = $"RAKİP ARANIYOR (0/{maxPlayers})...";
            }
        }

        if (!joined) {
            if (matchmakingText) matchmakingText.text = "UYGUN ODA YOK\nYENİ ODA KURULUYOR...";
            StartCoroutine(CreateLobbyRoutine(maxPlayers, "Hızlı Eşleşme"));
        }
    }

    private bool isCreatingLobby = false;

    private IEnumerator CreateLobbyRoutine(int maxPlayers, string roomName) {
        if (isCreatingLobby) yield break;
        isCreatingLobby = true;

        // EĞER HALA ESKİ BAĞLANTI VARSA GÜVENLİCE KAPAT
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening) {
            Debug.Log("Önceki oda/bağlantı temizleniyor...");
            NetworkManager.Singleton.Shutdown();
            float t = 0;
            while (NetworkManager.Singleton.IsListening && t < 2f) { 
                t += Time.deltaTime; 
                yield return null; 
            }
        }
        
        var relayTask = RelayService.Instance.CreateAllocationAsync(maxPlayers);
        yield return new WaitUntil(() => relayTask.IsCompleted);
        
        if (relayTask.IsFaulted) {
            Debug.LogError("Relay Error: " + relayTask.Exception);
            isCreatingLobby = false;
            yield break;
        }

        var allocation = relayTask.Result;
        var codeTask = RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
        yield return new WaitUntil(() => codeTask.IsCompleted);
        string relayCode = codeTask.Result;

        var lobbyOptions = new CreateLobbyOptions {
            IsPrivate = false,
            Data = new Dictionary<string, DataObject> {
                { "RelayCode", new DataObject(DataObject.VisibilityOptions.Public, relayCode) },
                { "MaxPlayers", new DataObject(DataObject.VisibilityOptions.Public, maxPlayers.ToString()) }
            }
        };

        var lobbyTask = LobbyService.Instance.CreateLobbyAsync(roomName, maxPlayers, lobbyOptions);
        yield return new WaitUntil(() => lobbyTask.IsCompleted);
        
        if (lobbyTask.IsFaulted) {
            Debug.LogError("Lobby Error: " + lobbyTask.Exception);
            isCreatingLobby = false;
            yield break;
        }

        _currentLobby = lobbyTask.Result;
        PlayerPrefs.SetString("LastCreatedLobbyId", _currentLobby.Id);
        
        if (_heartbeatRoutine != null) StopCoroutine(_heartbeatRoutine);
        _heartbeatRoutine = StartCoroutine(HeartbeatLobbyCoroutine(_currentLobby.Id, 15f));

        if (NetworkManager.Singleton == null) { Debug.LogError("NetworkManager BULUNAMADI!"); isCreatingLobby = false; yield break; }
        var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
        var relayServerData = new RelayServerData(allocation, "udp");
        transport.SetRelayServerData(relayServerData);

        NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;
        NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnected;
        NetworkManager.Singleton.StartHost();
        
        RegisterGlobalNetworkHandlers();

        if (matchmakingText) matchmakingText.text = $"RAKİP ARANIYOR (1/{maxPlayers})...";
        
        // DragMag message handler removed
        // ClientDrop moved to RegisterGlobalNetworkHandlers

        isHostingLobby = true;
        isCreatingLobby = false;
        UpdateLobbyBrowserUI();
        StartCoroutine(FetchLobbiesRoutine(""));
    }

    private Coroutine _heartbeatRoutine;
    private IEnumerator HeartbeatLobbyCoroutine(string lobbyId, float waitSeconds) {
        var delay = new WaitForSecondsRealtime(waitSeconds);
        while (true) {
            var task = LobbyService.Instance.SendHeartbeatPingAsync(lobbyId);
            yield return new WaitUntil(() => task.IsCompleted);
            yield return delay;
        }
    }

    private IEnumerator CloseMyLobbyRoutine(bool updateUI = true) {
        isManuallyExiting = true;
        if (!isHostingLobby && _currentLobby != null) {
            if (_currentLobby != null) {
                try { LobbyService.Instance.RemovePlayerAsync(_currentLobby.Id, AuthenticationService.Instance.PlayerId); } catch {}
                _currentLobby = null;
            }
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening) {
                NetworkManager.Singleton.Shutdown();
                float t = 0;
                while (NetworkManager.Singleton.IsListening && t < 0.5f) {
                    t += Time.deltaTime;
                    yield return null;
                }
                yield return null;
            }
            isJoining = false;
            if (updateUI) { UpdateLobbyBrowserUI(); StartCoroutine(FetchLobbiesRoutine("")); }
            isManuallyExiting = false;
            yield break;
        }

        if (_heartbeatRoutine != null) { StopCoroutine(_heartbeatRoutine); _heartbeatRoutine = null; }
        // İLK OLARAK AĞI KAPAT Kİ BAĞLANMAYA ÇALIŞAN/BAĞLANMIŞ CLIENTLAR ANINDA DÜŞSÜN
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening) {
            if (NetworkManager.Singleton.IsServer) {
                // Sıkışmış bağlantıları veya timeoutları beklemeden aktif clientlara direkt paket yolla
                var clients = NetworkManager.Singleton.ConnectedClientsIds.ToList();
                foreach (var c in clients) {
                    if (c != NetworkManager.Singleton.LocalClientId) {
                        NetworkManager.Singleton.DisconnectClient(c, "RoomClosed");
                    }
                }
                yield return new WaitForSecondsRealtime(0.4f); // Paketlerin ulaşması için pay
            }

            NetworkManager.Singleton.Shutdown();
            float t = 0;
            while (NetworkManager.Singleton.IsListening && t < 0.5f) {
                t += Time.deltaTime;
                yield return null;
            }
            yield return null;
        }

        // SONRA LOBİYİ SİL
        if (_currentLobby != null) {
            var deleteTask = LobbyService.Instance.DeleteLobbyAsync(_currentLobby.Id);
            yield return new WaitUntil(() => deleteTask.IsCompleted);
            _currentLobby = null;
            PlayerPrefs.DeleteKey("LastCreatedLobbyId");
        }
        isHostingLobby = false;
        if (updateUI) { UpdateLobbyBrowserUI(); StartCoroutine(FetchLobbiesRoutine("")); }
        isManuallyExiting = false;
    }

    private float[] lastQuickMessageTimes = new float[4] { -15f, -15f, -15f, -15f };

    private void RegisterGlobalNetworkHandlers() {
        if (NetworkManager.Singleton == null || NetworkManager.Singleton.CustomMessagingManager == null) return;
        
        if (IsServer) {
            NetworkManager.Singleton.CustomMessagingManager.UnregisterNamedMessageHandler("ClientDrop");
            NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler("ClientDrop", (senderId, reader) => {
                if (clientIdToPlayerIdx.TryGetValue(senderId, out int pIdx) && currentPlayer == pIdx && !isDropping) {
                    reader.ReadValueSafe(out Vector3 targetPos);
                    StartCoroutine(DropMagnetRoutine(targetPos, null));
                }
            });
        }
        
        NetworkManager.Singleton.CustomMessagingManager.UnregisterNamedMessageHandler("QuickMessage");
        NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler("QuickMessage", (sender, reader) => {
            reader.ReadValueSafe(out int msgIdx);
            reader.ReadValueSafe(out int senderIdx);
            ShowFloatingMessage(msgIdx, senderIdx);
            
            // Server ise diğer herkese ilet
            if (IsServer) {
                foreach (ulong cId in NetworkManager.Singleton.ConnectedClientsIds) {
                    if (cId != sender && cId != NetworkManager.ServerClientId) {
                        using (var writer = new Unity.Netcode.FastBufferWriter(8, Unity.Collections.Allocator.Temp)) {
                            writer.WriteValueSafe(msgIdx);
                            writer.WriteValueSafe(senderIdx);
                            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage("QuickMessage", cId, writer);
                        }
                    }
                }
            }
        });
    }

    private void OnClientConnected(ulong clientId) {
        if (IsServer) {
            int count = NetworkManager.Singleton.ConnectedClientsIds.Count;
            if (matchmakingText) matchmakingText.text = $"RAKİP ARANIYOR ({count}/{activePlayerCount})...";
            
            if (count >= activePlayerCount) {
                NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
                Invoke("StartNetworkMatch", 0.8f);
            }
        }

        if (!IsServer && clientId == NetworkManager.Singleton.LocalClientId) {
            if (hostRoomStatusText) hostRoomStatusText.text = $"DİĞER OYUNCULAR BEKLENİYOR...";
            
            // Tüm oyuncuların mesaj alabilmesi için QuickMessage ortak alana taşındı.
            
            // Sıra değişikliğini ve zamanlayıcıyı server'dan al
            NetworkManager.Singleton.CustomMessagingManager.UnregisterNamedMessageHandler("SyncTurn");
            NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler("SyncTurn", (sender, reader) => {
                reader.ReadValueSafe(out int turn);
                reader.ReadValueSafe(out float tTimer);
                reader.ReadValueSafe(out float gTimer);
                int[] counts = new int[4];
                for(int i=0; i<4; i++) reader.ReadValueSafe(out counts[i]);
                for(int i=0; i<4; i++) networkScores[i] = counts[i];
                for(int i=0; i<4; i++) reader.ReadValueSafe(out playerActiveStatus[i]);
                
                for(int i=0; i<4; i++) reader.ReadValueSafe(out statTotalMoves[i]);
                for(int i=0; i<4; i++) reader.ReadValueSafe(out statClusterEaten[i]);
                for(int i=0; i<4; i++) reader.ReadValueSafe(out statMagnetsReceived[i]);
                for(int i=0; i<4; i++) reader.ReadValueSafe(out statFastestMove[i]);
                for(int i=0; i<4; i++) reader.ReadValueSafe(out statTotalMoveTime[i]);
                
                currentPlayer = turn;
                turnTimer = tTimer;
                globalTimer = gTimer;
                UpdateTurnUI();
                UpdateScoreUI();
            });

            NetworkManager.Singleton.CustomMessagingManager.UnregisterNamedMessageHandler("GameStart");
            NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler("GameStart", (sender, reader) => {
                reader.ReadValueSafe(out int playerCount);
                activePlayerCount = IsServer ? NetworkManager.Singleton.ConnectedClientsIds.Count : playerCount;
                if (activePlayerCount == 2) magnetsPerPlayer = 12; 
                else if (activePlayerCount == 3) magnetsPerPlayer = 8; 
                else if (activePlayerCount == 4) magnetsPerPlayer = 6; 
                else magnetsPerPlayer = 12;

                // Mapping'i al (GetMyPlayerIndex için kritik)
                reader.ReadValueSafe(out int mapCount);
                clientIdToPlayerIdx.Clear();
                for(int i=0; i<4; i++) playerActiveStatus[i] = false; // Temizle
                for(int i=0; i<mapCount; i++) {
                    reader.ReadValueSafe(out ulong cId);
                    reader.ReadValueSafe(out int pIdx);
                    clientIdToPlayerIdx[cId] = pIdx;
                    if (pIdx < 4) playerActiveStatus[pIdx] = true;
                }

                UpdateBoard3D(); // Client sahasını şeklini sunucuya göre ayarla
                UpdateScoreUI(); 
                StartNetworkMatch_Client(); 
                RepositionAllStocks(); // Oyuncu sayısı netleştiği an tekrar diz
            });

            // Kümeleme senkronizasyonu
            NetworkManager.Singleton.CustomMessagingManager.UnregisterNamedMessageHandler("SyncCluster");
            NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler("SyncCluster", (sender, reader) => {
                reader.ReadValueSafe(out int clusterCount); // Kümedeki taş sayısı
                reader.ReadValueSafe(out int ownerIdx);
                reader.ReadValueSafe(out Vector3 clusterCenter);
                int[] counts = new int[4];
                for(int i=0; i<4; i++) {
                    reader.ReadValueSafe(out counts[i]);
                    networkScores[i] = counts[i];
                }
                
                RefreshAllMagnetsList();
                for(int i = 0; i < clusterCount; i++) {
                    reader.ReadValueSafe(out ulong netId);
                    var mag = allMagnets.FirstOrDefault(x => x != null && x.GetComponent<NetworkObject>() != null && x.GetComponent<NetworkObject>().NetworkObjectId == netId);
                    if (mag != null) {
                        mag.ChangeOwner(ownerIdx, GetPlayerColor(ownerIdx));
                        ReturnToStock(mag);
                    }
                }
                RepositionAllStocks();
                UpdateScoreUI();
            });

            // SADECE GÖRSEL EFEKTLER (Anında Çalışır)
            NetworkManager.Singleton.CustomMessagingManager.UnregisterNamedMessageHandler("ClusterEffect");
            NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler("ClusterEffect", (sender, reader) => {
                reader.ReadValueSafe(out Vector3 clusterCenter);
                reader.ReadValueSafe(out int ownerIdx);
                
                StartCoroutine(ClusterShockwave(clusterCenter, ownerIdx));
                StartCoroutine(ClusterSparks(clusterCenter, ownerIdx));
                StartCoroutine(CameraShakeRoutine(0.2f, 0.15f));
                
                if(isSoundOn && audioSource && clusterSound) audioSource.PlayOneShot(clusterSound);
            });

            NetworkManager.Singleton.CustomMessagingManager.UnregisterNamedMessageHandler("SyncMags");
            NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler("SyncMags", (sender, reader) => {
                reader.ReadValueSafe(out int count);
                RefreshAllMagnetsList();
                for(int i=0; i<count; i++) {
                    reader.ReadValueSafe(out ulong netId);
                    reader.ReadValueSafe(out int oIdx);
                    reader.ReadValueSafe(out bool placed);
                    var mag = allMagnets.FirstOrDefault(x => x != null && x.GetComponent<NetworkObject>() != null && x.GetComponent<NetworkObject>().NetworkObjectId == netId);
                    if (mag != null) {
                        mag.ownerIndex = oIdx;
                        mag.isPlaced = placed;
                        mag.Setup(oIdx, GetPlayerColor(oIdx));
                    }
                }
                // ÖNEMLİ: Eğer aktif oyuncu sayısı hala düşükse, oIdx'e bakarak düzelt
                RepositionAllStocks();
                // Magnetleri artık göster (client'ta gizlenmiş olabilirler)
                RefreshAllMagnetsList();
                foreach(var mag2 in allMagnets) if(mag2 && !mag2.isPlaced) mag2.gameObject.SetActive(true);
                UpdateScoreUI();
            });

            NetworkManager.Singleton.CustomMessagingManager.UnregisterNamedMessageHandler("GameOver");
            NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler("GameOver", (sender, reader) => {
                Debug.Log($"GameOver received! Length: {reader.Length}");
                try {
                    reader.ReadValueSafe(out int winnerIdx);
                    int winReason = 0; // 0 = Placement, 1 = Time's up, 2 = Draw, 3 = Forfeit
                    if (reader.Length >= 8) reader.ReadValueSafe(out winReason);
                    if (reader.Length >= 88) ReadStatsFromBuffer(ref reader);

                isGameOver = true;
                int myIdx = GetMyPlayerIndex();
                
                if (winnerIdx == -2) {
                    // Beraberlik
                    ShowWinScreen("SÜRE BİTTİ!\nBERABERE KALDINIZ!", Color.white);
                } else if (winReason == 3) {
                    // Hükmen galibiyet (Forfeit)
                    if (winnerIdx == myIdx) {
                        ShowForfeitWin("RAKİBİNİZ AYRILDI!\nSİZ KAZANDINIZ!", GetPlayerColor(winnerIdx));
                    } else {
                        string wName = (winnerIdx==0)?p1Name:(winnerIdx==1)?p2Name:(winnerIdx==2)?p3Name:p4Name;
                        ShowWinScreen("OYUN BİTTİ!\n" + wName + " KAZANDI!", GetPlayerColor(winnerIdx));
                    }
                } else if (winReason == 1) {
                    // Süre bitti (Time's up)
                    if (winnerIdx == myIdx) {
                        ShowWinScreen("SÜRE BİTTİ!\nEN AZ MAGNETİ OLAN SİZ, SİZ KAZANDINIZ!", GetPlayerColor(winnerIdx));
                    } else {
                        string wName = (winnerIdx==0)?p1Name:(winnerIdx==1)?p2Name:(winnerIdx==2)?p3Name:p4Name;
                        ShowWinScreen("SÜRE BİTTİ!\n" + wName + " KAZANDI! (EN AZ MAGNET)", GetPlayerColor(winnerIdx));
                    }
                } else {
                    // Normal bitiş (Tüm magnetler yerleştirildi)
                    if (winnerIdx == myIdx) {
                        ShowWinScreen("TEBRİKLER!\nTÜM TAŞLARINIZI BİTİRDİNİZ, SİZ KAZANDINIZ!", GetPlayerColor(winnerIdx));
                    } else {
                        string wName = (winnerIdx==0)?p1Name:(winnerIdx==1)?p2Name:(winnerIdx==2)?p3Name:p4Name;
                        ShowWinScreen("OYUN BİTTİ!\n" + wName + " TÜM TAŞLARINI BİTİRDİ!", GetPlayerColor(winnerIdx));
                    }
                }
                } catch(System.Exception e) { Debug.LogError("GameOver Error: " + e.Message); }
            });

            // Rakip ayrıldı bildirimi (3+ kişilik oyunda magnet dağıtımı ile)
            NetworkManager.Singleton.CustomMessagingManager.UnregisterNamedMessageHandler("PlayerLeft");
            NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler("PlayerLeft", (sender, reader) => {
                reader.ReadValueSafe(out int leftIdx);
                reader.ReadValueSafe(out int newCurrentPlayer);
                
                bool[] activeStatus = new bool[4];
                for(int i=0; i<4; i++) reader.ReadValueSafe(out activeStatus[i]);
                
                if (reader.Position < reader.Length) {
                    reader.ReadValueSafe(out int fScore);
                    finalScores[leftIdx] = fScore;
                    networkScores[leftIdx] = fScore;
                }
                
                // Durumları güncelle
                for(int i=0; i<4; i++) playerActiveStatus[i] = activeStatus[i];
                currentPlayer = newCurrentPlayer;
                
                UpdateTurnUI();
                UpdateScoreUI();
                RepositionAllStocks(); // Magnetler netOwnerIndex ile otomatik senkron olacak
                
                string leftName = (leftIdx == 0) ? p1Name : (leftIdx == 1) ? p2Name : (leftIdx == 2) ? p3Name : p4Name;
                StartCoroutine(ShowDisconnectBanner(leftName + " AYRILDI!\nMagnetler aktarıldı.", GetPlayerColor(leftIdx)));
            });
        }
        
        if (!NetworkManager.Singleton.IsHost) return;
        if (NetworkManager.Singleton.ConnectedClientsIds != null && NetworkManager.Singleton.ConnectedClientsIds.Count >= activePlayerCount) {
            NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
            StartNetworkMatch();
        }
    }

    public void StartNetworkMatch() {
        isManuallyExiting = false; // Reset exit flag
        // Önceki magnetleri temizle (Online uyumlu)
        var oldMags = UnityEngine.Object.FindObjectsByType<Magnet>(FindObjectsInactive.Include);
        foreach(var m in oldMags) {
            if (m.IsSpawned && IsServer) m.GetComponent<NetworkObject>().Despawn();
            else Destroy(m.gameObject);
        }
        allMagnets.Clear();

        if (isOnlineMode && IsServer) {
            var clients = NetworkManager.Singleton.ConnectedClientsIds.ToList();
            // Host her zaman 0. index (Turuncu) olmalı
            ulong hostId = NetworkManager.Singleton.LocalClientId;
            if (clients.Contains(hostId)) {
                clients.Remove(hostId);
                clients.Insert(0, hostId);
            }
            
            activePlayerCount = clients.Count;
            clientIdToPlayerIdx.Clear();
            
            if (activePlayerCount == 2) {
                playerActiveStatus[0] = true;
                playerActiveStatus[1] = true;
                playerActiveStatus[2] = false;
                playerActiveStatus[3] = false;
                clientIdToPlayerIdx[clients[0]] = 0;
                clientIdToPlayerIdx[clients[1]] = 1;
            } else if (activePlayerCount == 3) {
                playerActiveStatus[0] = true;
                playerActiveStatus[1] = true;
                playerActiveStatus[2] = true;
                playerActiveStatus[3] = false;
                clientIdToPlayerIdx[clients[0]] = 0;
                clientIdToPlayerIdx[clients[1]] = 1;
                clientIdToPlayerIdx[clients[2]] = 2;
            } else {
                for(int i=0; i<4; i++) playerActiveStatus[i] = true;
                for(int i=0; i<4; i++) clientIdToPlayerIdx[clients[i]] = i;
            }
            
            // MAÇ BAŞLADI: Lobiyi sil ki başkaları devam eden maça girmesin
            if (_currentLobby != null) {
                try { LobbyService.Instance.DeleteLobbyAsync(_currentLobby.Id); _currentLobby = null; } catch { }
            }
        } else {
            if (activePlayerCount == 2) {
                playerActiveStatus[0] = true; playerActiveStatus[1] = true; playerActiveStatus[2] = false; playerActiveStatus[3] = false;
            } else if (activePlayerCount == 3) {
                playerActiveStatus[0] = true; playerActiveStatus[1] = true; playerActiveStatus[2] = true; playerActiveStatus[3] = false;
            } else {
                for(int i=0; i<4; i++) playerActiveStatus[i] = true;
            }
        }

        if (activePlayerCount == 2) magnetsPerPlayer = 12; 
        else if (activePlayerCount == 3) magnetsPerPlayer = 8; 
        else if (activePlayerCount == 4) magnetsPerPlayer = 6; 
        else magnetsPerPlayer = 12;

        // Skor dizisini başlangıç değerleriyle doldur
        for(int i=0; i<4; i++) {
            networkScores[i] = (i < activePlayerCount) ? magnetsPerPlayer : 0;
            statTotalMoves[i] = 0;
            statClusterEaten[i] = 0;
            statMagnetsReceived[i] = 0;
            statFastestMove[i] = 999f;
            statTotalMoveTime[i] = 0f;
            finalScores[i] = -1;
        }

        UpdateBoard3D(); // Masa elips boyutlarını oyuncu sayısına göre yeniden oluştur

        isGameOver = false; isDropping = false; globalTimer = 600f; turnTimer = 20f;
        currentPlayer = 0; // Her zaman turuncu oyuncudan başla
        currentTurnStartTime = Time.time;
        lastPlacedPlayerIndex = -1;
        if (bStrip != null) {
            bStrip.GetComponent<RectTransform>().anchorMax = new Vector2(1, 0);
        }
        SpawnMagnets(); 
        RepositionAllStocks(); 
        UpdateScoreUI(); // Başlangıçta skorları göster
        StartCoroutine(ForceRepositionRoutine(2.0f)); // Server'da da kilitle

        if (IsServer) {
            using (var writer = new Unity.Netcode.FastBufferWriter(128, Unity.Collections.Allocator.Temp)) {
                writer.WriteValueSafe(activePlayerCount);
                
                // Mapping'i tüm client'lara gönder ki herkes kim olduğunu bilsin
                writer.WriteValueSafe(clientIdToPlayerIdx.Count);
                foreach(var kvp in clientIdToPlayerIdx) {
                    writer.WriteValueSafe(kvp.Key);
                    writer.WriteValueSafe(kvp.Value);
                }

                NetworkManager.Singleton.CustomMessagingManager.SendNamedMessageToAll("GameStart", writer);
            }
            StartCoroutine(SyncMagnetsToClients());
            Invoke("SyncTurnToClients", 0.1f); // Hafif gecikme ile skorları kesinleştir
        }

        isHostingLobby = false;
        SwitchState(GameState.Playing);
        if (isSoundOn && audioSource && gameStartSound) audioSource.PlayOneShot(gameStartSound);
        UpdateCameraMode();
        StartCoroutine(ShowPlayerColorIntro());
    }

    private void SyncDragToClients(ulong netId, Vector3 pos, ulong excludedClientId) {
        var others = NetworkManager.Singleton.ConnectedClientsIds.Where(id => id != excludedClientId && id != NetworkManager.Singleton.LocalClientId).ToList();
        if (others.Count > 0) {
            using (var writer = new FastBufferWriter(24, Unity.Collections.Allocator.Temp)) {
                writer.WriteValueSafe(netId);
                writer.WriteValueSafe(pos);
                NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage("DragMag", others, writer);
            }
        }
    }

    private void UpdateMagPos(ulong netId, Vector3 pos) {
        var mag = allMagnets.FirstOrDefault(x => x != null && x.GetComponent<NetworkObject>() != null && x.GetComponent<NetworkObject>().NetworkObjectId == netId);
        if (mag != null && !mag.isDragging) mag.transform.position = pos;
    }

    private IEnumerator SyncMagnetsToClients() {
        yield return new WaitForSeconds(0.5f); 
        RefreshAllMagnetsList();
        using (var writer = new FastBufferWriter(1024, Unity.Collections.Allocator.Temp)) {
            writer.WriteValueSafe(allMagnets.Count);
            foreach(var m in allMagnets) {
                var netObj = m.GetComponent<NetworkObject>();
                writer.WriteValueSafe(netObj != null && netObj.IsSpawned ? netObj.NetworkObjectId : (ulong)0);
                writer.WriteValueSafe(m.ownerIndex);
                writer.WriteValueSafe(m.isPlaced);
            }
            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessageToAll("SyncMags", writer);
        }
    }

    private void StartNetworkMatch_Client() {
        // KRİTİK: Önceki oyunun state'ini tamamen sıfırla
        isGameOver = false;
        globalTimer = 600f;
        turnTimer = 20f;
        currentPlayer = 0;
        currentTurnStartTime = Time.time;
        lastPlacedPlayerIndex = -1;
        isDropping = false;
        
        for(int i=0; i<4; i++) {
            statTotalMoves[i] = 0;
            statClusterEaten[i] = 0;
            statMagnetsReceived[i] = 0;
            statFastestMove[i] = 999f;
            statTotalMoveTime[i] = 0f;
            finalScores[i] = -1;
        }
        
        SwitchState(GameState.Playing);
        if (!IsServer && isSoundOn && audioSource && gameStartSound) audioSource.PlayOneShot(gameStartSound);
        var oldMags = UnityEngine.Object.FindObjectsByType<Magnet>(FindObjectsInactive.Include);
        foreach(var m in oldMags) { if(!m.IsSpawned) Destroy(m.gameObject); }
        
        RefreshAllMagnetsList();
        foreach(var m in allMagnets) if(m) m.gameObject.SetActive(false);
        
        StartCoroutine(ForceRepositionRoutine(2.0f));
        UpdateCameraMode();
        UpdateTurnUI(); // İlk sıra bilgisini garanti et
        StartCoroutine(ShowPlayerColorIntro());
    }

    private IEnumerator ShowPlayerColorIntro() {
        if (GameObject.Find("IntroPanel")) yield break; // Çift çıkmasını engelle
        int myIdx = isOnlineMode ? GetMyPlayerIndex() : 0;
        string text = "";
        if (myIdx == 0) text = "SEN TURUNCUSUN!";
        else if (myIdx == 1) text = "SEN MAVİSİN!";
        else if (myIdx == 2) text = "SEN KIRMIZISIN!";
        else text = "SEN YEŞİLSİN!";
        Color col = GetPlayerColor(myIdx);
        
        GameObject cv = GameObject.Find("UICanvas");
        if (cv != null) {
            GameObject introPanel = CreateSolidPanel(cv.transform, "IntroPanel", new Color(0,0,0,0.85f));
            introPanel.transform.SetAsLastSibling();
            CreateElegantText(introPanel.transform, text, Vector2.zero, 80, col, 1000, 200, true, true, TextAnchor.MiddleCenter);
            yield return new WaitForSeconds(2.5f);
            if (introPanel) Destroy(introPanel);
        }
    }

    private IEnumerator ForceRepositionRoutine(float duration) {
        float elapsed = 0;
        while (elapsed < duration) {
            RepositionAllStocks();
            UpdateScoreUI();
            elapsed += Time.deltaTime;
            yield return null;
        }
        RepositionAllStocks(); // Son kez sağlamlaştır
        UpdateScoreUI();
    }

    public IEnumerator JoinGameRoutine(string code) {
        if (isJoining) yield break; 
        if (string.IsNullOrEmpty(code) || code.Length < 6) yield break;

        // EĞER HALA ESKİ BAĞLANTI VARSA GÜVENLİCE KAPAT
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening) {
            Debug.Log("Önceki bağlantı kapatılıyor...");
            NetworkManager.Singleton.Shutdown();
            float t = 0;
            while (NetworkManager.Singleton.IsListening && t < 2f) { 
                t += Time.deltaTime; 
                yield return null; 
            }
        }

        isJoining = true; 
        isOnlineMode = true;
        SwitchState(GameState.LobbyBrowser);
        UpdateLobbyBrowserUI();
        
        if (hostRoomStatusText) hostRoomStatusText.text = "Oda Bulundu!\nSahaya iniliyor...";

        var joinTask = RelayService.Instance.JoinAllocationAsync(code);
        yield return new WaitUntil(() => joinTask.IsCompleted);

        if (joinTask.IsFaulted) {
            if (matchmakingText) matchmakingText.text = "Bağlantı Başarısız!";
            isJoining = false; 
            if (_currentLobby != null) {
                try { LobbyService.Instance.RemovePlayerAsync(_currentLobby.Id, AuthenticationService.Instance.PlayerId); } catch {}
                _currentLobby = null;
            }
            yield return new WaitForSeconds(2);
            SwitchState(GameState.LobbyBrowser);
            yield break;
        }

        var allocation = joinTask.Result;
        var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
        var relayServerData = new RelayServerData(allocation, "udp");
        transport.SetRelayServerData(relayServerData);

        NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;
        NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnected;
        NetworkManager.Singleton.StartClient();
        
        RegisterGlobalNetworkHandlers();
        
        isJoining = false; 
    }

    private void OnClientDisconnected(ulong clientId) {
        // Eğer manuel olarak çıkıyorsak veya oyun zaten bittiyse hiçbir şey yapma
        if (!isOnlineMode || isGameOver || isManuallyExiting) return;
        
        // Kendi kopma mesajımızı işleyelim
        if (NetworkManager.Singleton != null && clientId == NetworkManager.Singleton.LocalClientId) {
            if (currentState == GameState.Matchmaking || currentState == GameState.LobbyBrowser) {
                if (_currentLobby != null) {
                    try { LobbyService.Instance.RemovePlayerAsync(_currentLobby.Id, AuthenticationService.Instance.PlayerId); } catch {}
                    _currentLobby = null;
                }
                isJoining = false;
                isHostingLobby = false;
                if (NetworkManager.Singleton.IsListening) NetworkManager.Singleton.Shutdown();
                
                // Lobi tarayıcısına geçiş yap — arka planda odalar görünsün
                SwitchState(GameState.LobbyBrowser);
                UpdateLobbyBrowserUI();
                StartCoroutine(FetchLobbiesRoutine(""));
                // Şık uyarı overlay'i göster (saydam arka plan, oda listesi görünür kalır)
                CreateRoomClosedOverlay();
            } else {
                // Oyun içindeysek
                if (!isManuallyExiting) {
                    StopAllCoroutines();
                    RestartVisualCoroutines();
                    isGameOver = false;
                    isDropping = false;
                    currentPlayer = 0;
                    lastPlacedPlayerIndex = -1;
                    
                    if (NetworkManager.Singleton != null) {
                        NetworkManager.Singleton.Shutdown();
                        NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
                    }
                    
                    var oldMags = UnityEngine.Object.FindObjectsByType<Magnet>(FindObjectsInactive.Include);
                    foreach (var m in oldMags) {
                        if (m != null) Destroy(m.gameObject);
                    }
                    allMagnets.Clear();
                    
                    // Lobi tarayıcısına geç ve uyarı göster
                    SwitchState(GameState.LobbyBrowser);
                    UpdateLobbyBrowserUI();
                    StartCoroutine(FetchLobbiesRoutine(""));
                    CreateRoomClosedOverlay();
                }
            }
            return;
        }

        if (IsServer) {
            if (currentState == GameState.Matchmaking) {
                int count = NetworkManager.Singleton.ConnectedClientsIds.Count;
                if (matchmakingText) matchmakingText.text = $"RAKİP ARANIYOR ({count}/{activePlayerCount})...";
                // Lobi servisinde de guncelle
                // Unity Lobbies handles slots based on Join/Remove operations.
                // It's complex to track client PlayerIds on the server, so we'll just update the local UI text.
                return;
            }

            if (!clientIdToPlayerIdx.TryGetValue(clientId, out int leftIdx)) return;
            if (!playerActiveStatus[leftIdx]) return; 

            playerActiveStatus[leftIdx] = false;
            finalScores[leftIdx] = allMagnets.Count(x => x != null && x.ownerIndex == leftIdx && !x.isPlaced);
            networkScores[leftIdx] = finalScores[leftIdx];
            
            // Aktif oyuncu sayısını hesapla
            List<int> activePlayers = new List<int>();
            for(int i=0; i<4; i++) if(playerActiveStatus[i]) activePlayers.Add(i);
            int activeCount = activePlayers.Count;

            if (activeCount <= 1) {
                // Son kalan oyuncu kazandı
                isGameOver = true;
                int winnerIdx = activeCount == 1 ? activePlayers[0] : 0;
                winnerIndex_Global = winnerIdx;
                
                if (winnerIdx == GetMyPlayerIndex()) {
                    ShowForfeitWin("RAKİBİNİZ AYRILDI!\nSİZ KAZANDINIZ!", GetPlayerColor(winnerIdx));
                }
                
                SyncTurnToClients();
                using (var writer = new Unity.Netcode.FastBufferWriter(128, Unity.Collections.Allocator.Temp)) {
                    writer.WriteValueSafe(winnerIdx);
                    writer.WriteValueSafe(3); // 3 = Forfeit
                    for(int _s=0; _s<4; _s++) writer.WriteValueSafe(statTotalMoves[_s]);
                    for(int _s=0; _s<4; _s++) writer.WriteValueSafe(statClusterEaten[_s]);
                    for(int _s=0; _s<4; _s++) writer.WriteValueSafe(statMagnetsReceived[_s]);
                    for(int _s=0; _s<4; _s++) writer.WriteValueSafe(statFastestMove[_s]);
                    for(int _s=0; _s<4; _s++) writer.WriteValueSafe(statTotalMoveTime[_s]);
                    NetworkManager.Singleton.CustomMessagingManager.SendNamedMessageToAll("GameOver", writer);
                }
            } else {
                // 3→2 veya 4→3 geçişi: ayrılan oyuncunun magnetlerini dağıt
                StartCoroutine(HandlePlayerLeftDistribution(leftIdx, activePlayers));
            }
        } else {
            // Client tarafında host koptuysa
            if (clientId == NetworkManager.ServerClientId) {
                isGameOver = true;
                playerActiveStatus[0] = false;
                ShowForfeitWin("RAKİBİNİZ AYRILDI!\nSİZ KAZANDINIZ!", GetPlayerColor(GetMyPlayerIndex()));
            }
        }
    }

    private IEnumerator HandlePlayerLeftDistribution(int leftIdx, List<int> activePlayers) {
        // 1. Durumu dondur ve bildirim göster
        turnTimer = 20f; 
        string leftName = (leftIdx == 0) ? p1Name : (leftIdx == 1) ? p2Name : (leftIdx == 2) ? p3Name : p4Name;
        StartCoroutine(ShowDisconnectBanner(leftName + " AYRILDI!\nMagnetler aktarılıyor...", GetPlayerColor(leftIdx)));
        
        yield return new WaitForSeconds(0.2f); // Çok kısa bir bekleme
        
        RefreshAllMagnetsList();
        
        // Ayrılanın stoktaki magnetlerini bul
        var leavingMagnets = allMagnets.Where(x => x != null && x.ownerIndex == leftIdx && !x.isPlaced).ToList();
        int totalToDistribute = leavingMagnets.Count;
        
        if (totalToDistribute > 0) {
            int remainingCount = activePlayers.Count;
            int perPlayer = Mathf.CeilToInt((float)totalToDistribute / remainingCount);
            int maxPerPlayer = (remainingCount >= 3) ? 2 : 4;
            perPlayer = Mathf.Clamp(perPlayer, 1, maxPerPlayer);
            
            int magIndex = 0;
            foreach (int targetPlayer in activePlayers) {
                Color playerColor = GetPlayerColor(targetPlayer);
                for (int count = 0; count < perPlayer; count++) {
                    if (magIndex < leavingMagnets.Count) {
                        // Elimizdeki magneti kullan
                        Magnet mag = leavingMagnets[magIndex];
                        if (mag != null) {
                            mag.ChangeOwner(targetPlayer, playerColor);
                            mag.ownerIndex = targetPlayer;
                        }
                        magIndex++;
                    } else {
                        // Kalan oyuncuların magnet sayısını eşitlemek için eksik olanı üret
                        if (magnetPrefab == null) {
                            magnetPrefab = Resources.Load<GameObject>("MagnetPrefab");
                        }
                        GameObject mGo = Instantiate(magnetPrefab);
                        mGo.transform.localScale = new Vector3(1.65f, 1.65f, 1.65f); 
                        Magnet m = mGo.GetComponent<Magnet>();
                        m.Setup(targetPlayer, playerColor);
                        m.isPlaced = false;
                        mGo.name = "PenaltyMagnet_LeftPlayer_" + targetPlayer + "_" + count;
                        allMagnets.Add(m);
                        
                        if (isOnlineMode && IsServer) {
                            mGo.GetComponent<NetworkObject>().Spawn(true);
                            m.ownerIndex = targetPlayer;
                            m.netOwnerIndex.Value = targetPlayer;
                        }
                    }
                }
            }
            
            // Eğer dağıtılmayan fazla magnet kaldıysa onları devre dışı bırak/uzaklaştır
            for (int i = magIndex; i < leavingMagnets.Count; i++) {
                Magnet mag = leavingMagnets[i];
                if (mag != null) {
                    mag.transform.position = new Vector3(0, -500, 0);
                    mag.ownerIndex = -1;
                }
            }
        }
        
        // 2. Turları ve skorları güncelle
        yield return new WaitForSeconds(0.1f);
        RefreshAllMagnetsList();
        RepositionAllStocks();
        UpdateScoreUI();
        
        // Sıra ayrılan oyuncudaysa sonraki aktif oyuncuya geç
        if (currentPlayer == leftIdx) {
            int nextPlayer = (currentPlayer + 1) % 4;
            int safety = 0;
            while (!playerActiveStatus[nextPlayer] && safety < 10) {
                nextPlayer = (nextPlayer + 1) % 4;
                safety++;
            }
            currentPlayer = nextPlayer;
            UpdateTurnUI();
        }
        
        // 3. Client'lara basit bir paket gönder (NetworkVariables zaten yolda)
        using (var writer = new Unity.Netcode.FastBufferWriter(128, Unity.Collections.Allocator.Temp)) {
            writer.WriteValueSafe(leftIdx);
            writer.WriteValueSafe(currentPlayer);
            
            // Aktiflik durumlarını gönder
            for(int i=0; i<4; i++) writer.WriteValueSafe(playerActiveStatus[i]);
            
            writer.WriteValueSafe(finalScores[leftIdx]);
            
            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessageToAll("PlayerLeft", writer);
        }
        
        SyncTurnToClients();
    }

    private IEnumerator ShowDisconnectBanner(string message, Color playerColor) {
        Canvas cv = UnityEngine.Object.FindAnyObjectByType<Canvas>();
        if (!cv) yield break;
        
        // Banner oluştur
        GameObject banner = new GameObject("DisconnectBanner"); banner.transform.SetParent(cv.transform);
        Image bannerImg = banner.AddComponent<Image>(); 
        bannerImg.color = new Color(playerColor.r * 0.3f, playerColor.g * 0.3f, playerColor.b * 0.3f, 0.9f);
        bannerImg.sprite = GetRoundedSprite(); bannerImg.type = Image.Type.Sliced;
        RectTransform bRt = banner.GetComponent<RectTransform>(); 
        bRt.anchorMin = bRt.anchorMax = bRt.pivot = new Vector2(0.5f, 0.5f);
        bRt.anchoredPosition = new Vector2(0, 200); bRt.sizeDelta = new Vector2(900, 140);
        
        // Outline
        Outline ol = banner.AddComponent<Outline>(); ol.effectColor = playerColor; ol.effectDistance = new Vector2(2, -2);
        
        // Metin
        Text txt = CreateElegantText(banner.transform, message, Vector2.zero, 32, Color.white, 850, 120, true, false);
        
        // Animasyon: yukarıdan kayarak gel
        Vector2 startPos = new Vector2(0, 500);
        Vector2 endPos = new Vector2(0, 200);
        float slideIn = 0.4f;
        float t = 0;
        while (t < slideIn) {
            t += Time.deltaTime;
            bRt.anchoredPosition = Vector2.Lerp(startPos, endPos, Mathf.SmoothStep(0, 1, t / slideIn));
            yield return null;
        }
        
        // 2 saniye bekle
        yield return new WaitForSeconds(2f);
        
        // Solarak kaybol
        float fadeOut = 0.5f;
        t = 0;
        while (t < fadeOut) {
            t += Time.deltaTime;
            float alpha = Mathf.Lerp(1f, 0f, t / fadeOut);
            bannerImg.color = new Color(bannerImg.color.r, bannerImg.color.g, bannerImg.color.b, alpha * 0.9f);
            if (txt) txt.color = new Color(1, 1, 1, alpha);
            yield return null;
        }
        
        Destroy(banner);
    }

    private void SyncTurnToClients() {
        if (!IsServer) return;
        RefreshAllMagnetsList();
        int[] counts = new int[4];
        for(int i=0; i<4; i++) {
            counts[i] = allMagnets.Count(x => x != null && x.ownerIndex == i && !x.isPlaced);
        }
        using (var writer = new Unity.Netcode.FastBufferWriter(256, Unity.Collections.Allocator.Temp)) {
            writer.WriteValueSafe(currentPlayer);
            writer.WriteValueSafe(turnTimer);
            writer.WriteValueSafe(globalTimer);
            for(int i=0; i<4; i++) writer.WriteValueSafe(counts[i]);
            for(int i=0; i<4; i++) writer.WriteValueSafe(playerActiveStatus[i]);
            
            for(int i=0; i<4; i++) writer.WriteValueSafe(statTotalMoves[i]);
            for(int i=0; i<4; i++) writer.WriteValueSafe(statClusterEaten[i]);
            for(int i=0; i<4; i++) writer.WriteValueSafe(statMagnetsReceived[i]);
            for(int i=0; i<4; i++) writer.WriteValueSafe(statFastestMove[i]);
            for(int i=0; i<4; i++) writer.WriteValueSafe(statTotalMoveTime[i]);
            
            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessageToAll("SyncTurn", writer);
        }
    }

    private void CreateCustomMatchPanel(Transform cv) {
        customMatchPanel = CreateSolidPanel(cv, "CustomMatch", BgColor);
        StartCoroutine(AnimateSpaceBackground(customMatchPanel.transform));
        CreateCorner(customMatchPanel.transform, new Vector2(0, 1), p2Color); CreateCorner(customMatchPanel.transform, new Vector2(1, 0), p1Color);
        CreateElegantText(customMatchPanel.transform, isOnlineMode ? "ODA AYARLARI" : "OYUN AYARLARI", new Vector2(0, 750), 80, isOnlineMode ? p2Color : p1Color, 800, 150, true);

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

            CreateGlassButton(row.transform, "◄", new Vector2(-260, -35), () => { if(isSoundOn && audioSource && clickSound) audioSource.PlayOneShot(clickSound, 1f); onValChanged((curIdx - 1 + options.Length) % options.Length); }, 100, 80, 36);
            CreateGlassButton(row.transform, "►", new Vector2(260, -35), () => { if(isSoundOn && audioSource && clickSound) audioSource.PlayOneShot(clickSound, 1f); onValChanged((curIdx + 1) % options.Length); }, 100, 80, 36);
        }

        string[] tNames = envThemes.Select(t => t.name).ToArray(); string[] bSizes = { "KÜÇÜK", "ORTA", "BÜYÜK" };
        string[] bShapes = { "ÇEMBER", "ELİPS", "KARE", "ÜÇGEN", "YILDIZ" }; string[] mCounts = { "12", "18", "20", "24" };
        string[] pCounts = { "2 KİŞİ", "3 KİŞİ", "4 KİŞİ" };

        // Çevrimdışı modda OYUNCU SAYISI satırı göster
        if (!isOnlineMode) {
            int pcIdx = (activePlayerCount == 2) ? 0 : (activePlayerCount == 3 ? 1 : 2);
            CreateSettingRow("OYUNCU SAYISI", pCounts, new Vector2(0, 560), pcIdx, (idx) => { activePlayerCount = idx + 2; UpdateTheme(); });
        }

        float yOffset = isOnlineMode ? 0 : -40; // Çevrimdışı modda satırları biraz aşağı kaydır (oyuncu sayısı satırına yer açmak için)
        CreateSettingRow("ORTAM TEMASI", tNames, new Vector2(0, 390 + yOffset), currentEnvThemeIndex, (idx) => { currentEnvThemeIndex = idx; UpdateTheme(); });
        CreateSettingRow("SAHA BOYUTU", bSizes, new Vector2(0, 220 + yOffset), (int)currentSize, (idx) => { currentSize = (BoardSize)idx; UpdateTheme(); });
        CreateSettingRow("SAHA ŞEKLİ", bShapes, new Vector2(0, 50 + yOffset), (int)currentShape, (idx) => { currentShape = (BoardShape)idx; UpdateTheme(); });
        CreateSettingRow("GÖRÜNÜM", new string[]{ "2D", "3D" }, new Vector2(0, -120 + yOffset), is3DMode ? 1 : 0, (idx) => { is3DMode = (idx == 1); UpdateTheme(); });

        GameObject playBtnCustom = CreateGlassButton(customMatchPanel.transform, isOnlineMode ? "🚀  RAKİP ARA" : "⚡  OYUNA BAŞLA", new Vector2(0, -500 + yOffset), () => {
           if (isOnlineMode) { StartMatchmaking(); } else {
               // Çevrimdışı modda oyuncu durumlarını ayarla
               if (activePlayerCount == 2) magnetsPerPlayer = 12;
               else if (activePlayerCount == 3) magnetsPerPlayer = 8;
               else if (activePlayerCount == 4) magnetsPerPlayer = 6;
               else magnetsPerPlayer = 12;
               for(int i=0; i<4; i++) playerActiveStatus[i] = (i < activePlayerCount);
               RefreshAllMagnetsList(); foreach(var m in allMagnets) if(m) Destroy(m.gameObject); allMagnets.Clear();
               isGameOver = false; isDropping = false; globalTimer = 600f; turnTimer = 20f; currentPlayer = 0; lastPlacedPlayerIndex = -1;
               UpdateBoard3D(); SpawnMagnets(); CheckWin(); RepositionAllStocks(); StartCoinFlip();
           }
        }, 800, 130, 42);
        playBtnCustom.GetComponent<Image>().color = p1Color;
        CreateGlassButton(customMatchPanel.transform, "←  GERİ DÖN", new Vector2(0, -660 + yOffset), () => SwitchState(GameState.ModeSelect), 450, 100, 32);
    }

    private int currentRuleIdx = 0;
    private readonly string[] rulesList = {
        "Amacın elindeki tüm magnetleri elips alanına yerleştirerek bitirmek.",
        "Sıran geldiğinde magneti elipsin içine stratejik bir şekilde bırakmalısın.",
        "Eğer magnetler birbirine yapışırsa, TÜM çekilen magnetleri ceza olarak geri alırsın!",
        "Her oyuncunun tur başına 20 saniyesi vardır. Toplam maç süresi 10 dakikadır.",
        "Maç sonunda en az magneti kalan veya ilk bitiren KAZANIR! İyi şanslar."
    };

    private void CreateRulesPanel(Transform cv) {
        rulesPanel = CreateSolidPanel(cv, "Rules", new Color(0.01f, 0.01f, 0.03f, 1f));
        StartCoroutine(AnimateSpaceBackground(rulesPanel.transform));
        
        currentRuleIdx = 0;
        
        string[] ruleTitles = {
            "TEMEL HEDEF",
            "STRATEJİK HAMLE",
            "ZİNCİRLEME CEZA",
            "SÜRE VE LİMİTLER",
            "ZAFER VE KAZANMA"
        };
        
        string[] ruleIcons = {
            "🧲",
            "🎯",
            "⚠️",
            "⏱️",
            "👑"
        };

        Color[] slideColors = {
            p2Color,                                   // Cyan
            new Color(0.4f, 0.7f, 1f),                // Soft blue
            p1Color,                                   // Orange (penalty)
            new Color(0.65f, 0.45f, 1f),               // Soft purple
            new Color(1f, 0.82f, 0.15f)                // Gold (victory)
        };
        
        // ── Minimal başlık ──
        Text headerText = CreateCleanText(rulesPanel.transform, "OYUN KURALLARI", new Vector2(0, 780), 52, new Color(1f, 1f, 1f, 0.9f), 800, 80, FontStyle.Bold, TextAnchor.MiddleCenter, true, true);
        
        // İnce yatay çizgi (başlık altı)
        GameObject headerLine = new GameObject("HeaderLine");
        headerLine.transform.SetParent(rulesPanel.transform, false);
        Image hlImg = headerLine.AddComponent<Image>();
        hlImg.color = new Color(p2Color.r, p2Color.g, p2Color.b, 0.3f);
        RectTransform hlRt = headerLine.GetComponent<RectTransform>();
        hlRt.anchorMin = hlRt.anchorMax = hlRt.pivot = new Vector2(0.5f, 0.5f);
        hlRt.anchoredPosition = new Vector2(0, 735);
        hlRt.sizeDelta = new Vector2(600, 2);

        // ── Kart Konteyneri (minimal, tek sınır) ──
        GameObject cardContainer = new GameObject("RuleCardContainer");
        cardContainer.transform.SetParent(rulesPanel.transform, false);
        RectTransform containerRt = cardContainer.AddComponent<RectTransform>();
        containerRt.anchorMin = containerRt.anchorMax = containerRt.pivot = new Vector2(0.5f, 0.5f);
        containerRt.anchoredPosition = new Vector2(0, 100);
        containerRt.sizeDelta = new Vector2(900, 650);

        // Tek ince neon sınır
        GameObject border = new GameObject("CardBorder");
        border.transform.SetParent(cardContainer.transform, false);
        Image borderImg = border.AddComponent<Image>();
        borderImg.color = p2Color;
        borderImg.sprite = GetRoundedSprite();
        borderImg.type = Image.Type.Sliced;
        RectTransform borderRt = border.GetComponent<RectTransform>();
        borderRt.anchorMin = Vector2.zero; borderRt.anchorMax = Vector2.one;
        borderRt.offsetMin = borderRt.offsetMax = Vector2.zero;
        
        Outline borderGlow = border.AddComponent<Outline>();
        borderGlow.effectColor = new Color(p2Color.r, p2Color.g, p2Color.b, 0.25f);
        borderGlow.effectDistance = new Vector2(3f, -3f);

        // Kart gövdesi
        GameObject card = new GameObject("RuleCardBody");
        card.transform.SetParent(cardContainer.transform, false);
        Image cardImg = card.AddComponent<Image>();
        cardImg.color = new Color(0.02f, 0.03f, 0.08f, 0.92f);
        cardImg.sprite = GetRoundedSprite();
        cardImg.type = Image.Type.Sliced;
        RectTransform cardRt = card.GetComponent<RectTransform>();
        cardRt.anchorMin = Vector2.zero; cardRt.anchorMax = Vector2.one;
        cardRt.offsetMin = new Vector2(2, 2); cardRt.offsetMax = new Vector2(-2, -2);

        // ── İkon dairesi ──
        GameObject iconCircle = new GameObject("IconCircle");
        iconCircle.transform.SetParent(card.transform, false);
        Image iconBg = iconCircle.AddComponent<Image>();
        iconBg.sprite = GetRoundedSprite();
        iconBg.type = Image.Type.Sliced;
        iconBg.color = new Color(p2Color.r, p2Color.g, p2Color.b, 0.1f);
        RectTransform icRt = iconCircle.GetComponent<RectTransform>();
        icRt.anchorMin = icRt.anchorMax = icRt.pivot = new Vector2(0.5f, 0.5f);
        icRt.anchoredPosition = new Vector2(0, 170);
        icRt.sizeDelta = new Vector2(120, 120);
        
        Outline iconGlow = iconCircle.AddComponent<Outline>();
        iconGlow.effectColor = new Color(p2Color.r, p2Color.g, p2Color.b, 0.3f);
        iconGlow.effectDistance = new Vector2(1.5f, -1.5f);

        Text iconText = CreateCleanText(iconCircle.transform, "🧲", Vector2.zero, 60, Color.white, 110, 110, FontStyle.Normal, TextAnchor.MiddleCenter);

        // ── Kural başlığı ──
        Text titleText = CreateCleanText(card.transform, "TEMEL HEDEF", new Vector2(0, 60), 36, p2Color, 800, 55, FontStyle.Bold, TextAnchor.MiddleCenter);
        
        // ── Sayfa göstergesi (pill badge) ──
        GameObject pill = new GameObject("PillBadge");
        pill.transform.SetParent(card.transform, false);
        Image pillImg = pill.AddComponent<Image>();
        pillImg.color = new Color(1f, 1f, 1f, 0.06f);
        pillImg.sprite = GetRoundedSprite();
        pillImg.type = Image.Type.Sliced;
        RectTransform pillRt = pill.GetComponent<RectTransform>();
        pillRt.anchorMin = pillRt.anchorMax = pillRt.pivot = new Vector2(0.5f, 0.5f);
        pillRt.anchoredPosition = new Vector2(0, 10);
        pillRt.sizeDelta = new Vector2(160, 36);
        
        Text pillTxt = CreateCleanText(pill.transform, "1 / 5", Vector2.zero, 18, new Color(1f, 1f, 1f, 0.5f), 150, 34, FontStyle.Normal, TextAnchor.MiddleCenter);

        // ── Kural açıklama metni ──
        Text ruleTxt = CreateCleanText(card.transform, rulesList[0], new Vector2(0, -80), 28, new Color(1f, 1f, 1f, 0.85f), 750, 180, FontStyle.Normal, TextAnchor.MiddleCenter);
        ruleTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
        ruleTxt.verticalOverflow = VerticalWrapMode.Overflow;
        ruleTxt.lineSpacing = 1.3f;

        // ── Noktalar ──
        GameObject dotsContainer = new GameObject("DotsContainer");
        dotsContainer.transform.SetParent(rulesPanel.transform, false);
        RectTransform dotsRt = dotsContainer.AddComponent<RectTransform>();
        dotsRt.anchorMin = dotsRt.anchorMax = dotsRt.pivot = new Vector2(0.5f, 0.5f);
        dotsRt.anchoredPosition = new Vector2(0, -270);
        dotsRt.sizeDelta = new Vector2(400, 30);

        ruleDots.Clear();
        float dotSpacing = 30f;
        float startX = -((rulesList.Length - 1) * dotSpacing) / 2f;
        for (int i = 0; i < rulesList.Length; i++) {
            GameObject dot = new GameObject("Dot_" + i);
            dot.transform.SetParent(dotsContainer.transform, false);
            Image dotImg = dot.AddComponent<Image>();
            dotImg.sprite = GetRoundedSprite();
            dotImg.type = Image.Type.Sliced;
            RectTransform dotRt = dot.GetComponent<RectTransform>();
            dotRt.anchorMin = dotRt.anchorMax = dotRt.pivot = new Vector2(0.5f, 0.5f);
            dotRt.anchoredPosition = new Vector2(startX + i * dotSpacing, 0);
            dotRt.sizeDelta = (i == 0) ? new Vector2(14, 14) : new Vector2(8, 8);
            dotImg.color = (i == 0) ? p2Color : new Color(1f, 1f, 1f, 0.2f);
            ruleDots.Add(dotImg);
        }

        // ── Navigasyon butonları ──
        // UpdateRulesUI delegate - önceden null tanımla, lambdalar kapanış olarak kullanır
        System.Action UpdateRulesUI = null;

        GameObject prevBtnGo = CreateGlassButton(rulesPanel.transform, "◀  GERİ", new Vector2(-220, -380), () => {
            if (currentRuleIdx > 0) {
                currentRuleIdx--;
                if (UpdateRulesUI != null) UpdateRulesUI();
                StartCoroutine(AnimateRuleEntry(cardContainer.transform));
                StartCoroutine(AnimateRuleContentBounce(iconCircle.transform, titleText.transform));
            }
        }, 340, 85, 30);
        // customButtons'tan kaldır → çift tıklama sorunu düzelir
        RectTransform prevBtnRt = prevBtnGo.GetComponent<RectTransform>();
        customButtons.Remove(prevBtnRt);

        GameObject nextBtnGo = CreateGlassButton(rulesPanel.transform, "İLERİ  ▶", new Vector2(220, -380), () => {
            currentRuleIdx++;
            if (currentRuleIdx >= rulesList.Length) {
                SwitchState(GameState.MainMenu);
            } else {
                if (UpdateRulesUI != null) UpdateRulesUI();
                StartCoroutine(AnimateRuleEntry(cardContainer.transform));
                StartCoroutine(AnimateRuleContentBounce(iconCircle.transform, titleText.transform));
            }
        }, 340, 85, 30);
        // customButtons'tan kaldır → çift tıklama sorunu düzelir
        RectTransform nextBtnRt = nextBtnGo.GetComponent<RectTransform>();
        customButtons.Remove(nextBtnRt);

        Button prevBtn = prevBtnGo.GetComponent<Button>();
        Image prevImg = prevBtnGo.GetComponent<Image>();
        Text prevTxt = prevBtnGo.GetComponentInChildren<Text>();
        Outline[] prevOutlines = prevBtnGo.GetComponents<Outline>();

        Text nextTxt = nextBtnGo.GetComponentInChildren<Text>();
        Outline[] nextOutlines = nextBtnGo.GetComponents<Outline>();

        // ── UpdateRulesUI delegate ──
        UpdateRulesUI = () => {
            Color c = slideColors[currentRuleIdx];
            
            // İçerik güncelle
            ruleTxt.text = rulesList[currentRuleIdx];
            pillTxt.text = (currentRuleIdx + 1) + " / " + rulesList.Length;
            titleText.text = ruleTitles[currentRuleIdx];
            iconText.text = ruleIcons[currentRuleIdx];
            
            // Renkleri güncelle
            titleText.color = c;
            hlImg.color = new Color(c.r, c.g, c.b, 0.3f);
            borderImg.color = c;
            borderGlow.effectColor = new Color(c.r, c.g, c.b, 0.25f);
            iconBg.color = new Color(c.r, c.g, c.b, 0.1f);
            iconGlow.effectColor = new Color(c.r, c.g, c.b, 0.3f);
            
            // Geri butonu (ilk sayfada gizle)
            if (currentRuleIdx == 0) {
                prevBtn.interactable = false;
                prevImg.color = new Color(0.04f, 0.05f, 0.12f, 0.25f);
                prevTxt.color = new Color(1f, 1f, 1f, 0.15f);
                foreach (var o in prevOutlines) o.effectColor = new Color(1f, 1f, 1f, 0.05f);
            } else {
                prevBtn.interactable = true;
                prevImg.color = new Color(0.04f, 0.05f, 0.12f, 0.95f);
                prevTxt.color = Color.white;
                for (int i = 0; i < prevOutlines.Length; i++) {
                    prevOutlines[i].effectColor = new Color(c.r, c.g, c.b, i == 0 ? 0.5f : 0.25f);
                }
            }

            // İleri / Başla butonu
            nextTxt.text = (currentRuleIdx == rulesList.Length - 1) ? "BAŞLA  ▶" : "İLERİ  ▶";
            for (int i = 0; i < nextOutlines.Length; i++) {
                nextOutlines[i].effectColor = new Color(c.r, c.g, c.b, i == 0 ? 0.5f : 0.25f);
            }
            
            // Noktalar
            for (int i = 0; i < ruleDots.Count; i++) {
                RectTransform dRt = ruleDots[i].GetComponent<RectTransform>();
                if (i == currentRuleIdx) {
                    dRt.sizeDelta = new Vector2(14, 14);
                    ruleDots[i].color = c;
                } else {
                    dRt.sizeDelta = new Vector2(8, 8);
                    ruleDots[i].color = new Color(1f, 1f, 1f, 0.2f);
                }
            }
        };

        // İlk sayfa
        UpdateRulesUI();

        CreateGlassButton(rulesPanel.transform, "←  MENÜYE DÖN", new Vector2(0, -560), () => SwitchState(GameState.MainMenu), 380, 80, 28);
    }



    private IEnumerator PulsePrompt(Text t) {
        while (t != null) {
            float alpha = 0.3f + Mathf.PingPong(Time.time * 1.5f, 0.5f);
            t.color = new Color(t.color.r, t.color.g, t.color.b, alpha);
            yield return null;
        }
    }

    private Vector2 GetPerimeterPosition(float u, float w, float h) {
        u = u % 1.0f;
        if (u < 0) u += 1.0f;
        float perimeter = 2f * w + 2f * h;
        float d = u * perimeter;
        if (d < w) {
            return new Vector2(-w/2f + d, h/2f);
        } else if (d < w + h) {
            return new Vector2(w/2f, h/2f - (d - w));
        } else if (d < 2f * w + h) {
            return new Vector2(w/2f - (d - (w + h)), -h/2f);
        } else {
            return new Vector2(-w/2f, -h/2f + (d - (2f * w + h)));
        }
    }

    private IEnumerator AnimateRulesChaseLights() {
        while (rulesPanel != null) {
            if (rulesPanel.activeInHierarchy && ruleChaseLights != null && ruleChaseLights.Count > 0) {
                float time = Time.time;
                for (int i = 0; i < ruleChaseLights.Count; i++) {
                    if (ruleChaseLights[i] == null) continue;
                    float wave = Mathf.Sin(i * 0.8f - time * 10f);
                    float intensity = 0.2f + 0.8f * Mathf.Clamp01(wave);
                    
                    Color c = ruleChaseLights[i].color;
                    ruleChaseLights[i].color = new Color(c.r, c.g, c.b, intensity);
                    
                    Outline o = ruleChaseLights[i].GetComponent<Outline>();
                    if (o != null) {
                        Color oc = o.effectColor;
                        o.effectColor = new Color(oc.r, oc.g, oc.b, intensity * 0.7f);
                    }
                }
            }
            yield return null;
        }
    }

    private IEnumerator AnimateRuleEntry(Transform t) {
        float d = 0.3f; float e = 0;
        while (e < d) {
            e += Time.deltaTime;
            float percent = e / d;
            float x = percent - 1f;
            float scale = 0.9f + 0.1f * (1f + 2.70158f * x * x * x + 1.70158f * x * x);
            t.localScale = Vector3.one * scale;
            yield return null;
        }
        t.localScale = Vector3.one;
    }

    private IEnumerator AnimateRuleContentBounce(Transform iconRing, Transform titleText) {
        float d = 0.25f; float e = 0;
        while (e < d) {
            e += Time.deltaTime;
            float percent = e / d;
            float scale = Mathf.Lerp(0.8f, 1.05f, Mathf.Sin(percent * Mathf.PI * 0.5f));
            if (iconRing != null) iconRing.localScale = Vector3.one * scale;
            if (titleText != null) titleText.localScale = Vector3.one * scale;
            yield return null;
        }
        if (iconRing != null) iconRing.localScale = Vector3.one;
        if (titleText != null) titleText.localScale = Vector3.one;
    }

    private void CreateMatchmakingPanel(Transform cv) {
        matchmakingPanel = CreateSolidPanel(cv, "Matchmaking", new Color(0.02f, 0.01f, 0.05f));
        StartCoroutine(AnimateSpaceBackground(matchmakingPanel.transform));
        
        matchmakingText = CreateElegantText(matchmakingPanel.transform, "RAKİP ARANIYOR...", new Vector2(0, 150), 55, p2Color, 1000, 150, true);
        
        // Daha modern bir yükleme barı tasarımı
        GameObject barBg = new GameObject("LoadingBarBg"); barBg.transform.SetParent(matchmakingPanel.transform);
        RectTransform bgrt = barBg.AddComponent<RectTransform>();
        bgrt.anchoredPosition = new Vector2(0, -50); bgrt.sizeDelta = new Vector2(600, 10);
        Image bgImg = barBg.AddComponent<Image>(); bgImg.color = new Color(1,1,1,0.1f);

        GameObject barFill = new GameObject("Pulser"); barFill.transform.SetParent(barBg.transform); // İsmi Pulser tutuyoruz ki Coroutine bulsun
        RectTransform frt = barFill.AddComponent<RectTransform>();
        frt.anchoredPosition = Vector2.zero; frt.sizeDelta = new Vector2(0, 10);
        Image fillImg = barFill.AddComponent<Image>(); fillImg.color = p2Color;

        CreateGlassButton(matchmakingPanel.transform, "← İPTAL ET", new Vector2(0, -350), () => {
            ForceReturnToMenu();
        }, 400, 100, 32);
    }

    private GameObject neonFrameContainer; 
    private List<Image> arcadeNeonLines = new List<Image>();
    private void SetupEggScreenUI(Transform cv) {
        while(GameObject.Find("ArcadeBar")) DestroyImmediate(GameObject.Find("ArcadeBar"));
        while(GameObject.Find("NeonFrameContainer")) DestroyImmediate(GameObject.Find("NeonFrameContainer"));
        while(GameObject.Find("Coin")) DestroyImmediate(GameObject.Find("Coin"));
        while(GameObject.Find("CoinFlipPanel")) DestroyImmediate(GameObject.Find("CoinFlipPanel"));
        while(GameObject.Find("NeonLine")) DestroyImmediate(GameObject.Find("NeonLine"));
        
        coinFlipPanel = new GameObject("CoinFlipPanel"); coinFlipPanel.transform.SetParent(cv);
        RectTransform cpRt = coinFlipPanel.AddComponent<RectTransform>();
        cpRt.anchorMin = Vector2.zero; cpRt.anchorMax = Vector2.one; cpRt.offsetMin = cpRt.offsetMax = Vector2.zero;
        
        neonFrameContainer = new GameObject("NeonFrameContainer"); neonFrameContainer.transform.SetParent(coinFlipPanel.transform);
        RectTransform barRt = neonFrameContainer.AddComponent<RectTransform>();
        barRt.anchorMin = new Vector2(0, 0.21f); barRt.anchorMax = new Vector2(1, 0.33f); barRt.offsetMin = Vector2.zero; barRt.offsetMax = Vector2.zero;

        arcadeNeonLines.Clear();
        void CreateNeonLine(bool top) {
            GameObject line = new GameObject("NeonLine"); line.transform.SetParent(neonFrameContainer.transform);
            Image lImg = line.AddComponent<Image>(); lImg.color = new Color(0, 0.9f, 1.0f, 0.9f); arcadeNeonLines.Add(lImg);
            RectTransform lRt = line.GetComponent<RectTransform>(); lRt.anchorMin = new Vector2(0, top ? 1 : 0); lRt.anchorMax = new Vector2(1, top ? 1 : 0);
            lRt.pivot = new Vector2(0.5f, top ? 1 : 0); lRt.anchoredPosition = Vector2.zero; lRt.sizeDelta = new Vector2(0, 5);
        }
        CreateNeonLine(true); CreateNeonLine(false);

        coinFlipText = CreateElegantText(neonFrameContainer.transform, "", Vector2.zero, 80, Color.clear, 1000, 150, false, false);
        
        winPanel = CreateSolidPanel(cv, "Win", new Color(0, 0, 0, 0.97f)); StartCoroutine(AnimateSpaceBackground(winPanel.transform));
        
        // Vignette efekti (koyu kenarlar)
        GameObject vignette = new GameObject("Vignette"); vignette.transform.SetParent(winPanel.transform);
        Image vigImg = vignette.AddComponent<Image>(); 
        vigImg.color = new Color(0, 0, 0, 0.3f);
        RectTransform vigRt = vignette.GetComponent<RectTransform>(); vigRt.anchorMin = Vector2.zero; vigRt.anchorMax = Vector2.one; vigRt.offsetMin = vigRt.offsetMax = Vector2.zero;
        
        // Üst dekoratif neon çizgi
        GameObject topLine = CreateSolidPanel(winPanel.transform, "TopNeon", new Color(1f, 0.5f, 0f, 0.8f));
        RectTransform tlRt = topLine.GetComponent<RectTransform>(); tlRt.anchorMin = new Vector2(0.1f, 0.5f); tlRt.anchorMax = new Vector2(0.9f, 0.5f); 
        tlRt.pivot = new Vector2(0.5f, 0.5f); tlRt.anchoredPosition = new Vector2(0, 380); tlRt.sizeDelta = new Vector2(0, 4);
        
        // Üst başlık/alt başlık (TEBRİKLER! veya OYUN BİTTİ!)
        winSubtitleText = CreateElegantText(winPanel.transform, "", new Vector2(0, 310), 42, new Color(1f, 0.85f, 0.1f, 1f), 900, 100, true, true);
        winSubtitleText.fontStyle = FontStyle.Normal;
        winSubtitleText.horizontalOverflow = HorizontalWrapMode.Wrap;
        winSubtitleText.verticalOverflow = VerticalWrapMode.Overflow;
        winSubtitleText.lineSpacing = 1.1f;
        
        // Ana kazanan yazısı — daha küçük font, Wrap aktif, taşma yok
        winText = CreateElegantText(winPanel.transform, "KAZANDI!", new Vector2(0, 160), 58, p1Color, 900, 200, true, true);
        winText.fontStyle = FontStyle.Bold;
        winText.horizontalOverflow = HorizontalWrapMode.Wrap;
        winText.verticalOverflow = VerticalWrapMode.Overflow;
        winText.lineSpacing = 1.05f;
        
        // Alt dekoratif neon çizgi
        GameObject bottomLine = CreateSolidPanel(winPanel.transform, "BotNeon", new Color(0f, 0.9f, 1f, 0.6f));
        RectTransform blRt = bottomLine.GetComponent<RectTransform>(); blRt.anchorMin = new Vector2(0.15f, 0.5f); blRt.anchorMax = new Vector2(0.85f, 0.5f); 
        blRt.pivot = new Vector2(0.5f, 0.5f); blRt.anchoredPosition = new Vector2(0, 50); blRt.sizeDelta = new Vector2(0, 3);
        
        // Butonlar — premium stil
        GameObject restartBtn = CreateGlassButton(winPanel.transform, isOnlineMode ? "▶  LOBİYE DÖN" : "▶  YENİDEN OYNA", new Vector2(0, -90), () => { 
            if (isGameOver && Time.time - winScreenTime < 1.5f) return;
            if (isOnlineMode) {
                ExitGame(GameState.LobbyBrowser);
            } else {
                RestartMatch();
            }
        }, 600, 110, 38);
        DecoratePremiumButton(restartBtn, new Color(1f, 0.55f, 0f), new Color(0.85f, 0.25f, 0f), 600, 110);

        GameObject statsBtn = CreateGlassButton(winPanel.transform, "📊 İSTATİSTİKLERİ GÖR", new Vector2(0, -220), () => { 
            ShowStatisticsPanel();
        }, 600, 110, 38);
        DecoratePremiumButton(statsBtn, new Color(0.2f, 0.7f, 1f), new Color(0.05f, 0.3f, 0.85f), 600, 110);
        
        GameObject mBack = CreateGlassButton(winPanel.transform, "←  ANA MENÜYE DÖN", new Vector2(0, -350), () => { 
            if (isGameOver && Time.time - winScreenTime < 1.5f) return;
            if (isOnlineMode) {
                ExitGame(GameState.MainMenu);
            } else {
                StopAllCoroutines();
                RestartVisualCoroutines();
                SwitchState(GameState.MainMenu);
            }
        }, 600, 110, 38);
        DecoratePremiumButton(mBack, new Color(0.25f, 0.3f, 0.35f), new Color(0.1f, 0.15f, 0.2f), 600, 110);
        
        // Pulsing glow animasyonu başlat
        StartCoroutine(WinPanelGlowAnim(winText, winSubtitleText, topLine.GetComponent<Image>(), bottomLine.GetComponent<Image>()));
        
        winPanel.SetActive(false);
    } 

    private void ExitGame(GameState targetState) {
        StopAllCoroutines();
        RestartVisualCoroutines();
        StartCoroutine(ExitGameRoutine(targetState));
    }

    private IEnumerator ExitGameRoutine(GameState targetState) {
        if (isOnlineMode) {
            yield return StartCoroutine(CloseMyLobbyRoutine(targetState == GameState.LobbyBrowser));
            if (targetState == GameState.MainMenu) isOnlineMode = false;
            isJoining = false;
        }
        SwitchState(targetState);
    } 

    private void ShowStatisticsPanel(int selectedPlayerIdx = 0) {
        if (statsPanel != null) { Destroy(statsPanel); statsPanel = null; }

        statsPanel = CreateSolidPanel(GameObject.Find("UICanvas").transform, "StatsPanel", new Color(0.02f, 0.02f, 0.05f, 1f));
        StartCoroutine(AnimateSpaceBackground(statsPanel.transform));
        statsPanel.transform.SetAsLastSibling(); // En öne al

        if (winPanel != null) winPanel.SetActive(false); // Win panelini geçici gizle

        CreateElegantText(statsPanel.transform, "MAÇ İSTATİSTİKLERİ", new Vector2(0, 600), 60, new Color(1f, 0.85f, 0.1f, 1f), 900, 100, true, true);

        GameObject closeBtn = CreateGlassButton(statsPanel.transform, "KAPAT", new Vector2(0, -600), () => { 
            Destroy(statsPanel); 
            statsPanel = null; 
            if (winPanel != null) winPanel.SetActive(true);
        }, 400, 80, 32);
        closeBtn.GetComponent<Image>().color = new Color(0.8f, 0.2f, 0.2f, 0.9f);

        // Tab Butonları
        float startX = -((activePlayerCount - 1) * 200f) / 2f;
        for (int i = 0; i < activePlayerCount; i++) {
            int pIdx = i; // Closure için
            Color pCol = GetPlayerColor(pIdx);
            string pName = GetPlayerName(pIdx);
            
            // Seçili oyuncuya göre buton rengi ve outline parlaklığı
            GameObject tabBtn = CreateGlassButton(statsPanel.transform, pName, new Vector2(startX + (i * 200), 450), () => {
                ShowStatisticsPanel(pIdx);
            }, 180, 70, 26);

            bool isSelected = (pIdx == selectedPlayerIdx);
            tabBtn.GetComponent<Image>().color = isSelected ? pCol : new Color(0.15f, 0.15f, 0.15f, 0.9f);
            
            var outlines = tabBtn.GetComponents<Outline>();
            if (outlines.Length >= 2) {
                outlines[0].effectColor = new Color(pCol.r, pCol.g, pCol.b, isSelected ? 0.9f : 0.4f);
                outlines[1].effectColor = new Color(pCol.r, pCol.g, pCol.b, isSelected ? 0.6f : 0.15f);
            }
        }

        // Seçili Oyuncu Detayları Paneli
        GameObject detailsPanel = CreateSolidPanel(statsPanel.transform, "Details", new Color(0,0,0,0));
        detailsPanel.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 50);

        Color sCol = GetPlayerColor(selectedPlayerIdx);
        string sName = GetPlayerName(selectedPlayerIdx);

        CreateElegantText(detailsPanel.transform, sName + " PERFORMANSI", new Vector2(0, 250), 50, sCol, 800, 80, true, true, TextAnchor.MiddleCenter);

        int successMoves = statTotalMoves[selectedPlayerIdx] - statClusterEaten[selectedPlayerIdx];
        if (successMoves < 0) successMoves = 0;
        int totalMove = statTotalMoves[selectedPlayerIdx];
        float successRate = totalMove > 0 ? ((float)successMoves / totalMove) * 100f : 0f;
        
        CreateElegantText(detailsPanel.transform, $"BAŞARILI HAMLE", new Vector2(0, 160), 28, Color.white, 800, 50, false, false, TextAnchor.MiddleCenter);
        CreateElegantText(detailsPanel.transform, $"{successMoves} / {totalMove}  (%{successRate:F0})", new Vector2(0, 120), 40, sCol, 800, 60, true, false, TextAnchor.MiddleCenter);

        CreateElegantText(detailsPanel.transform, $"CEZA / YENİLEN TAŞ", new Vector2(0, 50), 28, Color.white, 800, 50, false, false, TextAnchor.MiddleCenter);
        CreateElegantText(detailsPanel.transform, $"{statClusterEaten[selectedPlayerIdx]} Hata  ({statMagnetsReceived[selectedPlayerIdx]} Taş)", new Vector2(0, 10), 40, new Color(1f, 0.4f, 0.4f), 800, 60, true, false, TextAnchor.MiddleCenter);

        float avgTime = statTotalMoves[selectedPlayerIdx] > 0 ? statTotalMoveTime[selectedPlayerIdx] / statTotalMoves[selectedPlayerIdx] : 0f;
        float fastest = statFastestMove[selectedPlayerIdx] == 999f ? 0f : statFastestMove[selectedPlayerIdx];
        
        CreateElegantText(detailsPanel.transform, $"HIZ PERFORMANSI", new Vector2(0, -60), 28, Color.white, 800, 50, false, false, TextAnchor.MiddleCenter);
        CreateElegantText(detailsPanel.transform, $"Ortalama: {avgTime:F1}s   |   En Hızlı: {fastest:F1}s", new Vector2(0, -100), 36, new Color(0.6f, 0.9f, 1f), 800, 60, true, false, TextAnchor.MiddleCenter);

        int remainingMagnets = playerActiveStatus[selectedPlayerIdx] 
            ? ((isOnlineMode && !IsServer) ? networkScores[selectedPlayerIdx] : allMagnets.Count(x => x != null && x.ownerIndex == selectedPlayerIdx && !x.isPlaced))
            : (finalScores[selectedPlayerIdx] != -1 ? finalScores[selectedPlayerIdx] : networkScores[selectedPlayerIdx]);

        string ayrildiText = playerActiveStatus[selectedPlayerIdx] ? "" : " (AYRILDI)";

        CreateElegantText(detailsPanel.transform, $"OYUN BİLGİSİ", new Vector2(0, -170), 28, Color.white, 800, 50, false, false, TextAnchor.MiddleCenter);
        CreateElegantText(detailsPanel.transform, $"Toplam Düşünme: {statTotalMoveTime[selectedPlayerIdx]:F1}s   |   Kalan Taş: {remainingMagnets}{ayrildiText}", new Vector2(0, -210), 36, new Color(1f, 0.7f, 0.2f), 800, 60, true, false, TextAnchor.MiddleCenter);
    }

    private void RestartMatch() {
        if (isGameOver && Time.time - winScreenTime < 1.5f) return; // Yanlışlıkla çift tıklamayı önle

        if (isOnlineMode) {
            ExitGame(GameState.LobbyBrowser);
            return;
        }
        StopAllCoroutines();
        RestartVisualCoroutines();
        isGameOver = false; isDropping = false; globalTimer = 600f; turnTimer = 20f;
        currentPlayer = 0; // Her zaman turuncu oyuncudan başla
        lastPlacedPlayerIndex = -1;
        if (bStrip != null) {
            bStrip.GetComponent<RectTransform>().anchorMax = new Vector2(1, 0);
        }
        
        RefreshAllMagnetsList();
        foreach(var m in allMagnets) if(m) Destroy(m.gameObject); 
        allMagnets.Clear(); 
        
        UpdateFieldVisuals(); UpdateBoard3D(); UpdateBackgroundVisuals();
        
        if(winPanel) winPanel.SetActive(false);
        
        SpawnMagnets(); CheckWin(); RepositionAllStocks(); StartCoinFlip(); 
    }

    private IEnumerator WinPanelGlowAnim(Text titleText, Text subTitleText, Image topNeon, Image botNeon) {
        while (true) {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 2.5f);
            float fastPulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 5.0f);
            
            // Rengarenk Arcade Tema: Renkleri zamanla sürekli kaydır (Gökkuşağı şöleni)
            Color arcadeCol1 = Color.HSVToRGB(Mathf.Repeat(Time.time * 0.3f, 1f), 1f, 1f);
            Color arcadeCol2 = Color.HSVToRGB(Mathf.Repeat(Time.time * 0.3f + 0.5f, 1f), 1f, 1f);
            
            if (titleText != null) {
                titleText.color = Color.Lerp(arcadeCol1, Color.white, pulse * 0.2f);
            }
            if (subTitleText != null) {
                subTitleText.color = Color.Lerp(Color.white, arcadeCol2, 0.7f + fastPulse * 0.3f);
            }
            if (topNeon != null) {
                topNeon.color = new Color(arcadeCol1.r, arcadeCol1.g, arcadeCol1.b, Mathf.Lerp(0.6f, 1f, pulse));
            }
            if (botNeon != null) {
                botNeon.color = new Color(arcadeCol2.r, arcadeCol2.g, arcadeCol2.b, Mathf.Lerp(0.6f, 1f, 1f - pulse));
            }
            
            yield return null;
        }
    }

    private void CreateGameplayUI(Transform cv) {
        // === TEK BİR ÜST BAR (Tüm skorlar, süre, sıra, buton) ===
        topBar = CreateSolidPanel(cv, "TopUIBar", new Color(0.04f, 0.04f, 0.06f, 0.95f)); 
        RectTransform tbRT = topBar.GetComponent<RectTransform>();
        tbRT.anchorMin = new Vector2(0, 1); tbRT.anchorMax = new Vector2(1, 1); tbRT.pivot = new Vector2(0.5f, 1);
        tbRT.anchoredPosition = new Vector2(0, 0); tbRT.sizeDelta = new Vector2(0, 130); // 100'den 130'a çıkarıldı (Daha geniş bar)

        // --- HIZLI MESAJ BUTONU (En Solda Zarf İkonuyla) ---
        GameObject chatBtn = new GameObject("ChatButton");
        chatBtn.transform.SetParent(topBar.transform, false);
        RectTransform chatRT = chatBtn.AddComponent<RectTransform>();
        chatRT.anchorMin = chatRT.anchorMax = new Vector2(0, 0.5f); chatRT.pivot = new Vector2(0, 0.5f);
        chatRT.anchoredPosition = new Vector2(30, 0); chatRT.sizeDelta = new Vector2(90, 90); 
        Image cImg = chatBtn.AddComponent<Image>(); 
        cImg.sprite = CreateGradientCapsuleSprite(new Color(1f, 0.2f, 0.6f), new Color(0.6f, 0.1f, 0.9f), 90, 90);
        Button cBtn = chatBtn.AddComponent<Button>(); cBtn.onClick.AddListener(() => { 
            ToggleQuickMessageMenu(cv);
        });
        
        Shadow sh = chatBtn.AddComponent<Shadow>();
        sh.effectColor = new Color(0, 0, 0, 0.5f);
        sh.effectDistance = new Vector2(2, -2);

        // --- Custom Speech Bubble Icon (No Emoji) ---
        GameObject bubble = new GameObject("BubbleBody");
        bubble.transform.SetParent(chatBtn.transform, false);
        RectTransform bRT = bubble.AddComponent<RectTransform>();
        bRT.sizeDelta = new Vector2(46, 32);
        bRT.anchoredPosition = new Vector2(0, 4);
        Image bImg = bubble.AddComponent<Image>();
        bImg.sprite = CreateGradientCapsuleSprite(Color.white, Color.white, 46, 32); 

        GameObject tail = new GameObject("BubbleTail");
        tail.transform.SetParent(chatBtn.transform, false);
        RectTransform tRT = tail.AddComponent<RectTransform>();
        tRT.sizeDelta = new Vector2(14, 14);
        tRT.anchoredPosition = new Vector2(-10, -8);
        tRT.localRotation = Quaternion.Euler(0, 0, 45); 
        Image tImg = tail.AddComponent<Image>();
        tImg.color = Color.white;

        CreateElegantText(bubble.transform, "•••", new Vector2(0, 3), 20, new Color(0.6f, 0.1f, 0.9f), 50, 30, true);
        
        chatBtn.SetActive(false); // Varsayılan olarak kapalı, SwitchState'te açılacak

        GameObject cdOverlay = new GameObject("CooldownOverlay");
        cdOverlay.transform.SetParent(chatBtn.transform, false);
        Image cdImg = cdOverlay.AddComponent<Image>();
        cdImg.sprite = GetRoundedSprite(); 
        cdImg.type = Image.Type.Filled; 
        cdImg.fillMethod = Image.FillMethod.Radial360; 
        cdImg.fillOrigin = (int)Image.Origin360.Top;
        cdImg.color = new Color(0.1f, 0.0f, 0.0f, 0.85f);
        RectTransform cdRt = cdOverlay.GetComponent<RectTransform>();
        cdRt.anchorMin = Vector2.zero; cdRt.anchorMax = Vector2.one; cdRt.offsetMin = cdRt.offsetMax = Vector2.zero;
        Outline cdOut = cdOverlay.AddComponent<Outline>();
        cdOut.effectColor = new Color(1f, 0.1f, 0.1f, 0.8f);
        cdOut.effectDistance = new Vector2(2, -2);
        cdImg.enabled = false; cdOut.enabled = false;

        chatCooldownText = CreateElegantText(cdOverlay.transform, "", Vector2.zero, 28, new Color(1f, 0.4f, 0.4f), 90, 90, true, true, TextAnchor.MiddleCenter);
        chatCooldownText.gameObject.SetActive(true);

        // --- SKORLAR (Zarf butonunun sağına kaydırıldı) ---
        p1CountText = CreateElegantText(topBar.transform, "24", new Vector2(120, 0), 55, p1Color, 80, 60, true, false, TextAnchor.MiddleLeft);
        CreateElegantText(topBar.transform, "TUR", new Vector2(120, -45), 20, p1Color, 80, 40, true, false, TextAnchor.MiddleLeft);

        p2CountText = CreateElegantText(topBar.transform, "24", new Vector2(200, 0), 55, p2Color, 80, 60, true, false, TextAnchor.MiddleLeft);
        CreateElegantText(topBar.transform, "MAV", new Vector2(200, -45), 20, p2Color, 80, 40, true, false, TextAnchor.MiddleLeft);
        
        p3CountText = CreateElegantText(topBar.transform, "14", new Vector2(280, 0), 55, p3Color, 80, 60, true, false, TextAnchor.MiddleLeft);
        CreateElegantText(topBar.transform, "KIR", new Vector2(280, -45), 20, p3Color, 80, 40, true, false, TextAnchor.MiddleLeft);
        if (activePlayerCount < 3) { p3CountText.gameObject.SetActive(false); p3CountText.transform.parent.GetChild(p3CountText.transform.GetSiblingIndex() + 1).gameObject.SetActive(false); }
        
        p4CountText = CreateElegantText(topBar.transform, "9", new Vector2(360, 0), 55, p4Color, 80, 60, true, false, TextAnchor.MiddleLeft);
        CreateElegantText(topBar.transform, "YEŞ", new Vector2(360, -45), 20, p4Color, 80, 40, true, false, TextAnchor.MiddleLeft);
        if (activePlayerCount < 4) { p4CountText.gameObject.SetActive(false); p4CountText.transform.parent.GetChild(p4CountText.transform.GetSiblingIndex() + 1).gameObject.SetActive(false); }

        // --- SÜRE VE SIRA ---
        // Süre tam ortada
        globalTimerText = CreateElegantText(topBar.transform, "10:00", new Vector2(0, 0), 45, new Color(0.8f, 0.8f, 0.8f), 150, 60, true, false, TextAnchor.MiddleCenter);
        
        // Sıra metni (X Butonunun solunda)
        siradaLbl = CreateElegantText(topBar.transform, "TURUNCU SIRASI", new Vector2(-90, 0), 38, p1Color, 300, 60, true, false, TextAnchor.MiddleRight);

        // --- ÇIKIŞ BUTONU (En Sağda) ---
        GameObject exitBtn = new GameObject("ExitButton");
        exitBtn.transform.SetParent(topBar.transform, false);
        RectTransform exitRT = exitBtn.AddComponent<RectTransform>();
        exitRT.anchorMin = exitRT.anchorMax = new Vector2(1, 0.5f); exitRT.pivot = new Vector2(1, 0.5f);
        exitRT.anchoredPosition = new Vector2(-30, 0); exitRT.sizeDelta = new Vector2(50, 50);
        Image eImg = exitBtn.AddComponent<Image>(); eImg.color = new Color(0.8f, 0.1f, 0.1f);
        Button eBtn = exitBtn.AddComponent<Button>(); eBtn.onClick.AddListener(() => { 
            ShowExitConfirmation();
        });
        CreateElegantText(exitBtn.transform, "X", Vector2.zero, 32, Color.white, 50, 50, true);

        // ALTTAN SIRA/SÜRE ŞERİDİ (Zamanlayıcı olarak küçülür)
        bStrip = CreateSolidPanel(cv, "BottomStrip", p1Color);
        RectTransform bsRT = bStrip.GetComponent<RectTransform>();
        bsRT.anchorMin = new Vector2(0, 0); bsRT.anchorMax = new Vector2(1, 0); bsRT.pivot = new Vector2(0, 0);
        bsRT.offsetMin = new Vector2(0, 50); bsRT.offsetMax = new Vector2(0, 75); 

        gameplayUIElements.Add(topBar); 
        gameplayUIElements.Add(exitBtn);
        gameplayUIElements.Add(bStrip);
    }

    private void ShowExitConfirmation() {
        GameObject confirmPanel = CreateSolidPanel(GameObject.Find("UICanvas").transform, "ExitConfirmPanel", new Color(0.04f, 0.05f, 0.12f, 0.95f));
        confirmPanel.GetComponent<Image>().raycastTarget = true; 
        
        CreateElegantText(confirmPanel.transform, "OYUNDAN ÇIKMAK İSTEDİĞİNİZE\nEMİN MİSİNİZ?", new Vector2(0, 100), 42, Color.white, 800, 200, true, true, TextAnchor.MiddleCenter);

        GameObject yesBtn = CreateGlassButton(confirmPanel.transform, "EVET, ÇIK", new Vector2(-180, -100), () => {
            isManuallyExiting = true; 
            isDropping = false;
            Destroy(confirmPanel);
            ForceReturnToMenu();
        }, 300, 100, 34);
        DecoratePremiumButton(yesBtn, new Color(0.9f, 0.2f, 0.2f), new Color(0.6f, 0.05f, 0.05f), 300, 100);

        GameObject noBtn = CreateGlassButton(confirmPanel.transform, "HAYIR", new Vector2(180, -100), () => {
            if (gameplayUIElements.Contains(confirmPanel)) gameplayUIElements.Remove(confirmPanel);
            Destroy(confirmPanel);
        }, 300, 100, 34);
        DecoratePremiumButton(noBtn, new Color(0.2f, 0.6f, 1f), new Color(0.05f, 0.2f, 0.8f), 300, 100);
        
        gameplayUIElements.Add(confirmPanel);
    }

    private void ToggleQuickMessageMenu(Transform cv) {
        if (quickMessageMenu != null) { Destroy(quickMessageMenu); quickMessageMenu = null; return; }
        
        int myIdx = GetMyPlayerIndex();
        if (Time.time - lastQuickMessageTimes[myIdx] < 15f) {
            if(isSoundOn && audioSource && failSound) audioSource.PlayOneShot(failSound);
            return;
        }

        quickMessageMenu = CreateSolidPanel(cv, "QuickMessageMenu", new Color(0.1f, 0.12f, 0.2f, 0.98f));
        Image bgImg = quickMessageMenu.GetComponent<Image>();
        bgImg.sprite = GetRoundedSprite(); bgImg.type = Image.Type.Sliced;
        
        RectTransform qmRT = quickMessageMenu.GetComponent<RectTransform>();
        qmRT.anchorMin = new Vector2(0.5f, 0.5f); qmRT.anchorMax = new Vector2(0.5f, 0.5f); qmRT.pivot = new Vector2(0.5f, 0.5f);
        qmRT.anchoredPosition = new Vector2(0, 0); qmRT.sizeDelta = new Vector2(750, 480);
        
        Outline panelGlow = quickMessageMenu.AddComponent<Outline>();
        panelGlow.effectColor = new Color(0.3f, 0.8f, 1f, 0.6f);
        panelGlow.effectDistance = new Vector2(3f, -3f);

        CreateElegantText(quickMessageMenu.transform, "HIZLI MESAJ GÖNDER", new Vector2(0, 180), 38, new Color(1f, 0.8f, 0f, 1f), 600, 50, true);

        // Kapatma butonu (Top right)
        GameObject closeBtn = CreateGlassButton(quickMessageMenu.transform, "X", new Vector2(320, 190), () => { Destroy(quickMessageMenu); quickMessageMenu = null; }, 60, 60, 36);
        closeBtn.GetComponent<Image>().color = new Color(1f, 0.3f, 0.3f, 0.9f);
        closeBtn.GetComponent<Outline>().effectColor = new Color(1f, 0.5f, 0.5f, 0.6f);

        // 2x4 Grid yapısı
        for (int i = 0; i < quickMessages.Length; i++) {
            int idx = i; 
            int row = i / 2;
            int col = i % 2;
            float xPos = col == 0 ? -170 : 170;
            float yPos = 80 - (row * 90);

            GameObject btn = CreateGlassButton(quickMessageMenu.transform, quickMessages[i], new Vector2(xPos, yPos), () => { SendQuickMessage(idx); }, 320, 75, 26);
            DecoratePremiumButton(btn, new Color(0.15f, 0.3f, 0.5f, 0.9f), new Color(0.2f, 0.6f, 1f, 0.5f), 320f, 75f);
        }
        
        gameplayUIElements.Add(quickMessageMenu);
    }

    private void SendQuickMessage(int msgIndex) {
        if (quickMessageMenu != null) { gameplayUIElements.Remove(quickMessageMenu); Destroy(quickMessageMenu); quickMessageMenu = null; }
        
        int myIndex = GetMyPlayerIndex();
        
        if (Time.time - lastQuickMessageTimes[myIndex] < 15f) return;
        
        lastQuickMessageTimes[myIndex] = Time.time;
        
        ShowFloatingMessage(msgIndex, myIndex);

        if (isOnlineMode && NetworkManager.Singleton != null && (NetworkManager.Singleton.IsConnectedClient || NetworkManager.Singleton.IsServer)) {
            using (var writer = new Unity.Netcode.FastBufferWriter(8, Unity.Collections.Allocator.Temp)) {
                writer.WriteValueSafe(msgIndex);
                writer.WriteValueSafe(myIndex);
                if (IsServer) {
                    NetworkManager.Singleton.CustomMessagingManager.SendNamedMessageToAll("QuickMessage", writer);
                } else {
                    NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage("QuickMessage", NetworkManager.ServerClientId, writer);
                }
            }
        }
    }

    private void ShowFloatingMessage(int msgIndex, int senderIndex) {
        if (msgIndex < 0 || msgIndex >= quickMessages.Length) return;
        string text = GetPlayerName(senderIndex) + ": " + quickMessages[msgIndex];
        Color senderCol = GetPlayerColor(senderIndex);

        if(isSoundOn && audioSource && introBubbleSound) audioSource.PlayOneShot(introBubbleSound, 0.5f);

        GameObject bubbleCanvasObj = new GameObject("ChatBubbleCanvas");
        Canvas c = bubbleCanvasObj.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 200; // En üstte gözüksün
        
        GameObject bubble = CreateSolidPanel(bubbleCanvasObj.transform, "ChatBubble", new Color(0.04f, 0.05f, 0.12f, 0.9f));
        CanvasGroup cg = bubble.AddComponent<CanvasGroup>(); cg.blocksRaycasts = false; cg.interactable = false; cg.ignoreParentGroups = true;
        Image img = bubble.GetComponent<Image>();
        img.raycastTarget = false;
        
        RectTransform rt = bubble.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0, 0);
        rt.sizeDelta = new Vector2(600, 100);

        Outline outline = bubble.AddComponent<Outline>();
        outline.effectColor = new Color(senderCol.r, senderCol.g, senderCol.b, 0.5f);
        outline.effectDistance = new Vector2(3, -3);

        Text t = CreateElegantText(bubble.transform, text, Vector2.zero, 38, senderCol, 580, 80, true, true, TextAnchor.MiddleCenter);
        
        StartCoroutine(AnimateChatBubble(bubble, rt, bubble.GetComponent<Image>(), outline, t, bubbleCanvasObj));
    }

    private IEnumerator AnimateChatBubble(GameObject bubble, RectTransform rt, Image bg, Outline ol, Text txt, GameObject canvasObj) {
        float t = 0;
        float fadeDur = 0.2f;
        while(t < fadeDur) {
            t += Time.deltaTime; float p = t/fadeDur;
            rt.localScale = Vector3.Lerp(Vector3.zero, Vector3.one, p);
            rt.anchoredPosition = new Vector2(0, Mathf.Lerp(0, 150, p));
            yield return null;
        }
        rt.localScale = Vector3.one;
        
        yield return new WaitForSeconds(1.5f);
        
        t = 0;
        Vector2 startPos = rt.anchoredPosition;
        while(t < fadeDur) {
            t += Time.deltaTime; float p = t/fadeDur;
            rt.anchoredPosition = startPos + new Vector2(0, p * 50);
            bg.color = new Color(bg.color.r, bg.color.g, bg.color.b, 0.9f * (1-p));
            ol.effectColor = new Color(ol.effectColor.r, ol.effectColor.g, ol.effectColor.b, 0.5f * (1-p));
            txt.color = new Color(txt.color.r, txt.color.g, txt.color.b, 1-p);
            yield return null;
        }
        if (canvasObj != null) Destroy(canvasObj);
    }

    private GameObject CreateSolidPanel(Transform p, string n, Color c) {
        GameObject go = new GameObject(n); go.transform.SetParent(p, false); Image img = go.AddComponent<Image>(); img.color = c;
        RectTransform rt = go.GetComponent<RectTransform>(); rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        return go;
    }

    private Text CreateElegantText(Transform p, string c, Vector2 pos, int s, Color col, float w=800, float h=150, bool b=true, bool sh=false, TextAnchor a=TextAnchor.MiddleCenter) {
        GameObject go = new GameObject("Text"); go.transform.SetParent(p, false); Text txt = go.AddComponent<Text>();
        txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); if (txt.font == null) txt.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        txt.fontStyle = b ? FontStyle.BoldAndItalic : FontStyle.Italic; txt.lineSpacing = 1.15f; txt.text = c; txt.fontSize = s; txt.color = col; txt.alignment = a; txt.raycastTarget = false;
        txt.horizontalOverflow = HorizontalWrapMode.Overflow; txt.verticalOverflow = VerticalWrapMode.Overflow;
        
        RectTransform rt = go.GetComponent<RectTransform>();
        if(a == TextAnchor.MiddleCenter) { rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f); } 
        else if (a == TextAnchor.MiddleRight) { rt.anchorMin = new Vector2(1, 0.5f); rt.anchorMax = new Vector2(1, 0.5f); rt.pivot = new Vector2(1, 0.5f); }
        else { rt.anchorMin = new Vector2(0, 0.5f); rt.anchorMax = new Vector2(0, 0.5f); rt.pivot = new Vector2(0, 0.5f); }
        rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(w, h);
        
        if (b) { Outline o = go.AddComponent<Outline>(); o.effectColor = new Color(0.02f, 0.01f, 0.05f, 0.9f); o.effectDistance = new Vector2(2f, -2f); }
        if (sh) { Shadow sdw = go.AddComponent<Shadow>(); sdw.effectColor = new Color(0.05f, 0.02f, 0.1f, 1f); sdw.effectDistance = new Vector2(5f, -5f); }
        return txt;
    }

    private Text CreateCleanText(Transform p, string c, Vector2 pos, int s, Color col, float w=800, float h=150, FontStyle style = FontStyle.Normal, TextAnchor a=TextAnchor.MiddleCenter, bool b=false, bool sh=false) {
        GameObject go = new GameObject("CleanText"); go.transform.SetParent(p, false); Text txt = go.AddComponent<Text>();
        txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); if (txt.font == null) txt.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        txt.fontStyle = style; txt.lineSpacing = 1.25f; txt.text = c; txt.fontSize = s; txt.color = col; txt.alignment = a; txt.raycastTarget = false;
        txt.horizontalOverflow = HorizontalWrapMode.Overflow; txt.verticalOverflow = VerticalWrapMode.Overflow;
        
        RectTransform rt = go.GetComponent<RectTransform>();
        if(a == TextAnchor.MiddleCenter) { rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f); } 
        else if (a == TextAnchor.MiddleRight) { rt.anchorMin = new Vector2(1, 0.5f); rt.anchorMax = new Vector2(1, 0.5f); rt.pivot = new Vector2(1, 0.5f); }
        else { rt.anchorMin = new Vector2(0, 0.5f); rt.anchorMax = new Vector2(0, 0.5f); rt.pivot = new Vector2(0, 0.5f); }
        rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(w, h);
        
        if (b) { Outline o = go.AddComponent<Outline>(); o.effectColor = new Color(0.02f, 0.01f, 0.05f, 0.9f); o.effectDistance = new Vector2(2f, -2f); }
        if (sh) { Shadow sdw = go.AddComponent<Shadow>(); sdw.effectColor = new Color(0.05f, 0.02f, 0.1f, 1f); sdw.effectDistance = new Vector2(5f, -5f); }
        return txt;
    }

    private Sprite _roundedSprite;
    private Sprite GetRoundedSprite() {
        if (_roundedSprite != null) return _roundedSprite; int r = 16; int size = r * 2 + 2; Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false); Color[] p = new Color[size * size];
        for (int y = 0; y < size; y++) {
            for (int x = 0; x < size; x++) {
                float dx = 0; if (x < r) dx = r - x; else if (x >= size - r) dx = x - (size - r - 1);
                float dy = 0; if (y < r) dy = r - y; else if (y >= size - r) dy = y - (size - r - 1);
                float alpha = Mathf.Clamp01(r - Mathf.Sqrt(dx*dx + dy*dy) + 0.5f); p[y * size + x] = new Color(1,1,1, alpha);
            }
        }
        tex.SetPixels(p); tex.Apply(); _roundedSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r)); return _roundedSprite;
    }

    private InputField CreateInputField(Transform p, string placeholder, Vector2 pos, float w=600, float h=120, int f=50) {
        GameObject go = new GameObject("InputField"); go.transform.SetParent(p, false);
        Image img = go.AddComponent<Image>(); img.sprite = GetRoundedSprite(); img.type = Image.Type.Sliced;
        img.color = new Color(0.1f, 0.1f, 0.15f, 0.9f);
        RectTransform rt = go.GetComponent<RectTransform>(); rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(w, h);
        
        GameObject textObj = new GameObject("Text"); textObj.transform.SetParent(go.transform);
        Text txt = textObj.AddComponent<Text>(); txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        txt.fontSize = f; txt.color = Color.white; txt.alignment = TextAnchor.MiddleCenter;
        RectTransform txtRt = textObj.GetComponent<RectTransform>(); 
        txtRt.anchorMin = Vector2.zero; txtRt.anchorMax = Vector2.one; txtRt.offsetMin = new Vector2(20, 10); txtRt.offsetMax = new Vector2(-20, -10);

        GameObject phObj = new GameObject("Placeholder"); phObj.transform.SetParent(go.transform);
        Text phTxt = phObj.AddComponent<Text>(); phTxt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        phTxt.fontSize = f; phTxt.color = new Color(1, 1, 1, 0.4f); phTxt.alignment = TextAnchor.MiddleCenter; phTxt.text = placeholder;
        RectTransform phRt = phObj.GetComponent<RectTransform>(); 
        phRt.anchorMin = Vector2.zero; phRt.anchorMax = Vector2.one; phRt.offsetMin = new Vector2(20, 10); phRt.offsetMax = new Vector2(-20, -10);

        InputField inputField = go.AddComponent<InputField>();
        inputField.textComponent = txt;
        inputField.placeholder = phTxt;
        return inputField;
    }

    private GameObject CreateGlassButton(Transform p, string txt, Vector2 pos, UnityEngine.Events.UnityAction act, float w=600, float h=140, int f=55) {
        GameObject go = new GameObject("Btn"); go.transform.SetParent(p, false); 
        Image img = go.AddComponent<Image>(); img.sprite = GetRoundedSprite(); img.type = Image.Type.Sliced; 
        
        // Fütüristik karanlık neon arka plan
        img.color = new Color(0.04f, 0.05f, 0.12f, 0.95f);
        RectTransform rt = go.GetComponent<RectTransform>(); rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(w, h);
        
        // Fütüristik mavi/turkuaz neon outline ışınları (Çift katmanlı parıltı)
        Outline ol = go.AddComponent<Outline>(); ol.effectColor = new Color(0f, 0.9f, 1f, 0.5f); ol.effectDistance = new Vector2(2f, -3f);
        Outline ol2 = go.AddComponent<Outline>(); ol2.effectColor = new Color(0f, 0.5f, 1f, 0.3f); ol2.effectDistance = new Vector2(-2f, 3f);
        
        Text btnText = CreateElegantText(go.transform, txt, Vector2.zero, f, Color.white, w, h);
        btnText.fontStyle = FontStyle.Bold;
        
        Button b = go.AddComponent<Button>(); b.onClick.AddListener(() => { if (isSoundOn && audioSource && clickSound) audioSource.PlayOneShot(clickSound, 0.4f); if (act != null) act.Invoke(); });
        customButtons[rt] = act; return go;
    }

    private void DecoratePremiumButton(GameObject btn, Color topCol, Color botCol, float w, float h) {
        foreach (var o in btn.GetComponents<Outline>()) Destroy(o);
        Image img = btn.GetComponent<Image>();
        img.sprite = CreateGradientCapsuleSprite(topCol, botCol, (int)w, (int)h);
        img.color = Color.white;
        img.type = Image.Type.Simple;
        Shadow sh = btn.GetComponent<Shadow>(); if(sh==null) sh = btn.AddComponent<Shadow>();
        sh.effectColor = new Color(0, 0, 0, 0.6f); sh.effectDistance = new Vector2(0, -6f);
    }

    public int eggClicks = 0;
    private void StartCoinFlip() { 
        currentPlayer = 0; // Her zaman turuncu başlar (Kullanıcı talebi: turuncu mavi kırmızı yeşil sırası)
        eggClicks = 0; 
        isHoldingEgg = false; 
        currentTurnStartTime = Time.time;
        isGameOver = false; 
        isDropping = false; 
        globalTimer = 600f; 
        turnTimer = 20f; 
        lastPlacedPlayerIndex = -1;

        for(int i = 0; i < 4; i++) {
            statTotalMoves[i] = 0;
            statClusterEaten[i] = 0;
            statMagnetsReceived[i] = 0;
            statFastestMove[i] = 999f;
            statTotalMoveTime[i] = 0f;
            finalScores[i] = -1;
            networkScores[i] = 0;
        }

        SwitchState(GameState.Playing);
        if (isSoundOn && audioSource && gameStartSound) audioSource.PlayOneShot(gameStartSound);
    }

    private IEnumerator EggCrackRoutine() {
        if (Camera.main != null) { Camera.main.orthographic = false; Camera.main.fieldOfView = 30f; Camera.main.transform.position = new Vector3(0, 7f, -14f); Camera.main.transform.rotation = Quaternion.Euler(20f, 0, 0); }
        if (isSoundOn && audioSource && introBubbleSound) audioSource.PlayOneShot(introBubbleSound);

        coinFlipText.text = "B  A  S  I  L  I    T  U  T"; coinFlipText.fontSize = 80; coinFlipText.color = Color.cyan;
        GameObject stripObj = CreateSolidPanel(coinFlipText.transform, "StripBg", new Color(0, 0, 0, 0.25f)); stripObj.transform.SetAsFirstSibling();
        RectTransform sRt = stripObj.GetComponent<RectTransform>(); sRt.anchorMin = new Vector2(0.5f, 0.5f); sRt.anchorMax = new Vector2(0.5f, 0.5f); sRt.sizeDelta = new Vector2(1200, 150); sRt.anchoredPosition = Vector2.zero;
        Shadow glow = coinFlipText.gameObject.AddComponent<Shadow>(); glow.effectColor = new Color(0, 1f, 1f, 0.6f); glow.effectDistance = new Vector2(0, 0); 

        GameObject eggGroup = new GameObject("LegendaryEgg"); eggGroup.transform.position = new Vector3(0, 15f, -1.5f);
        currentEgg = GameObject.CreatePrimitive(PrimitiveType.Sphere); currentEgg.transform.SetParent(eggGroup.transform); currentEgg.transform.localPosition = Vector3.zero; currentEgg.transform.localScale = new Vector3(2.6f, 3.2f, 2.6f);
        
        Material m = new Material(Shader.Find("Universal Render Pipeline/Lit")); m.SetColor("_BaseColor", new Color(0.12f, 0.05f, 0.18f)); m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", new Color(0.7f, 0, 1f) * 0.8f); m.SetFloat("_Smoothness", 0.7f);
        currentEgg.GetComponent<MeshRenderer>().material = m; Destroy(currentEgg.GetComponent<Collider>());

        GameObject aura = GameObject.CreatePrimitive(PrimitiveType.Sphere); aura.transform.SetParent(eggGroup.transform); aura.transform.localPosition = Vector3.zero; aura.transform.localScale = new Vector3(2.8f, 3.4f, 2.8f);
        Material auraMat = new Material(Shader.Find("Universal Render Pipeline/Lit")); auraMat.SetColor("_BaseColor", new Color(0.8f, 0, 1f, 0.08f)); auraMat.SetFloat("_Surface", 1); auraMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha); auraMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha); auraMat.SetInt("_ZWrite", 0); auraMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); auraMat.renderQueue = 3000;
        aura.GetComponent<MeshRenderer>().material = auraMat; Destroy(aura.GetComponent<Collider>());

        for(int i=0; i<5; i++) {
            GameObject scale = GameObject.CreatePrimitive(PrimitiveType.Cylinder); scale.transform.SetParent(currentEgg.transform);
            float angle = i * 72f * Mathf.Deg2Rad; float y = Mathf.Sin(i * 45f) * 0.25f;
            scale.transform.localPosition = new Vector3(Mathf.Cos(angle) * 0.5f, y, Mathf.Sin(angle) * 0.5f); scale.transform.localScale = new Vector3(0.18f, 0.02f, 0.18f); scale.transform.localRotation = Quaternion.LookRotation(scale.transform.localPosition) * Quaternion.Euler(90, 0, 0);
            Material sM = new Material(m); sM.SetColor("_BaseColor", new Color(0.05f, 0.05f, 0.08f)); sM.SetColor("_EmissionColor", new Color(0.2f, 1f, 0.9f) * 1.5f); scale.GetComponent<MeshRenderer>().material = sM; Destroy(scale.GetComponent<Collider>());
        }

        float t0 = 0;
        while(t0 < 1f) {
            t0 += Time.deltaTime * 3.5f; eggGroup.transform.position = Vector3.Lerp(new Vector3(0, 15f, -1.5f), new Vector3(0, 1.0f, -1.5f), Mathf.SmoothStep(0, 1, t0)); eggGroup.transform.Rotate(0, 180f * Time.deltaTime, 0); yield return null;
        }

        float targetHold = 3.5f; eggHoldTime = 0; AudioClip crackSfx = GenerateEggCrackSound();

        while (eggHoldTime < targetHold) {
            float progress = eggHoldTime / targetHold; float pulse = 1f + Mathf.Sin(Time.time * 8f) * 0.08f;
            if(neonFrameContainer) neonFrameContainer.transform.localScale = Vector3.one * pulse;
            float flicker = 0.7f + Mathf.PerlinNoise(Time.time * 20f, 0) * 0.3f;
            foreach(var line in arcadeNeonLines) if(line) line.color = new Color(0, 0.9f, 1.0f, flicker);
            float hue = (Time.time * 0.5f) % 1f; coinFlipText.color = Color.HSVToRGB(hue, 0.8f, 1f);

            if (isHoldingEgg) {
                eggHoldTime += Time.deltaTime; float spinSpeed = progress * 1200f + 50f; eggGroup.transform.Rotate(0, spinSpeed * Time.deltaTime, 0, Space.World);
                float shake = progress * 0.2f; eggGroup.transform.position = new Vector3(Random.Range(-shake, shake), 1.0f + Random.Range(-shake, shake), -1.5f + Random.Range(-shake, shake));
                currentEgg.transform.localScale = new Vector3(2.4f + progress * 0.5f, 3.4f - progress * 0.3f, 2.4f + progress * 0.5f);
                Color neonTarget = GetPlayerColor(currentPlayer);
                m.SetColor("_EmissionColor", Color.Lerp(new Color(0.4f, 0, 0.8f), neonTarget, progress) * (2f + progress * 15f));
                if (Random.value < 0.12f && isSoundOn) audioSource.PlayOneShot(crackSfx, 0.6f);
            } else {
                eggHoldTime = Mathf.Max(0, eggHoldTime - Time.deltaTime); eggGroup.transform.position = Vector3.Lerp(eggGroup.transform.position, new Vector3(0, 1.0f, -1.5f), Time.deltaTime * 5f); currentEgg.transform.localScale = Vector3.Lerp(currentEgg.transform.localScale, new Vector3(2.4f, 3.4f, 2.4f), Time.deltaTime * 5f);
            }
            yield return null;
        }

        Color finalCol = GetPlayerColor(currentPlayer); if(isSoundOn) audioSource.PlayOneShot(crackSfx, 1.6f); StartCoroutine(CameraShakeRoutine(0.7f, 1.5f));

        for(int i=0; i<45; i++) {
            GameObject shard = GameObject.CreatePrimitive(PrimitiveType.Cube); shard.transform.position = currentEgg.transform.position + Random.insideUnitSphere * 1.0f; shard.transform.localScale = Vector3.one * Random.Range(0.1f, 0.6f);
            shard.AddComponent<Rigidbody>().AddExplosionForce(1500f, currentEgg.transform.position, 12f); Material sM = new Material(m); sM.SetColor("_EmissionColor", finalCol * 10f); shard.GetComponent<MeshRenderer>().material = sM; Destroy(shard.GetComponent<Collider>()); Destroy(shard, 2.5f);
        }

        GameObject burst = new GameObject("Burst"); burst.transform.position = currentEgg.transform.position; Light l = burst.AddComponent<Light>(); l.color = finalCol; l.intensity = 250f; l.range = 70f;
        GameObject mRev = GameObject.CreatePrimitive(PrimitiveType.Sphere); mRev.transform.position = eggGroup.transform.position; mRev.transform.localScale = new Vector3(1.1f, 1.1f, 1.1f); mRev.transform.rotation = Quaternion.Euler(90, 0, 0); Material mMat = new Material(Shader.Find("Universal Render Pipeline/Unlit")); mMat.color = finalCol; mRev.GetComponent<MeshRenderer>().material = mMat; Destroy(mRev.GetComponent<Collider>()); Destroy(eggGroup);

        string wName = (currentPlayer==0)?p1Name : (currentPlayer==1)?p2Name : (currentPlayer==2)?p3Name : p4Name;
        coinFlipText.text = wName + " BAŞLIYOR!"; coinFlipText.color = finalCol;
        if(coinFlipText.transform.Find("StripBg")) Destroy(coinFlipText.transform.Find("StripBg").gameObject);
        foreach(var s in coinFlipText.GetComponents<Shadow>()) s.effectColor = finalCol * 0.5f;
        
        float fadeT = 0; Vector3 startCamPos = Camera.main.transform.position; Quaternion startCamRot = Camera.main.transform.rotation;
        while(fadeT < 3.0f) {
            fadeT += Time.deltaTime; float p = fadeT / 3.0f; mRev.transform.position += (Vector3.up * 4.5f + Vector3.back * 2.5f) * Time.deltaTime; mRev.transform.Rotate(480f * Time.deltaTime, 220f * Time.deltaTime, 180f * Time.deltaTime); l.intensity = Mathf.Lerp(250f, 0, p);
            if (p > 0.4f) {
                float cp = (p - 0.4f) * 1.66f; Vector3 targetCamPos = is3DMode ? new Vector3(0, 38f, -7f) : new Vector3(0, 32f, 0f); Quaternion targetCamRot = Quaternion.Euler(is3DMode ? 80f : 90f, 0, 0);
                Camera.main.transform.position = Vector3.Lerp(startCamPos, targetCamPos, cp); Camera.main.transform.rotation = Quaternion.Lerp(startCamRot, targetCamRot, cp);
            }
            yield return null;
        }
        Destroy(burst); Destroy(mRev); currentTurnStartTime = Time.time; SwitchState(GameState.Playing);
        if (isSoundOn && audioSource && gameStartSound) audioSource.PlayOneShot(gameStartSound);
    }

    private AudioClip GenerateIntroBubbleSound() {
        int sr = 44100; float duration = 0.35f; int len = (int)(sr * duration); float[] d = new float[len];
        float phase1 = 0f, phase2 = 0f, phase3 = 0f;
        for (int i = 0; i < len; i++) {
            float t = (float)i / sr;
            float val = 0f;
            
            // Pop 1: quick pitch sweep from 900Hz to 2200Hz (higher, sweeter bubble)
            if (t >= 0 && t < 0.10f) {
                float tPop = t;
                float freq = Mathf.Lerp(900f, 2200f, tPop / 0.10f);
                phase1 += 2f * Mathf.PI * freq / sr;
                val += Mathf.Sin(phase1) * Mathf.Exp(-tPop * 85f) * 0.18f;
            }
            // Pop 2: quick pitch sweep from 1200Hz to 2600Hz
            if (t >= 0.05f && t < 0.15f) {
                float tPop = t - 0.05f;
                float freq = Mathf.Lerp(1200f, 2600f, tPop / 0.10f);
                phase2 += 2f * Mathf.PI * freq / sr;
                val += Mathf.Sin(phase2) * Mathf.Exp(-tPop * 85f) * 0.18f;
            }
            // Pop 3: quick pitch sweep from 1500Hz to 3000Hz
            if (t >= 0.10f && t < 0.22f) {
                float tPop = t - 0.10f;
                float freq = Mathf.Lerp(1500f, 3000f, tPop / 0.12f);
                phase3 += 2f * Mathf.PI * freq / sr;
                val += Mathf.Sin(phase3) * Mathf.Exp(-tPop * 85f) * 0.18f;
            }
            
            d[i] = Mathf.Clamp(val, -0.95f, 0.95f);
        }
        AudioClip c = AudioClip.Create("IntroBubble", len, 1, sr, false); c.SetData(d, 0); return c;
    }

    private AudioClip GenerateGameStartJingle() {
        // Hızlı Arcade Chiptune Ezgisi (Eğlenceli, hareketli ve tam bir atari oyunu başlangıcı)
        int sr = 44100; float duration = 1.0f; int len = (int)(sr * duration); float[] d = new float[len];
        
        // Hızlı yükselen 6-nota pentatonik dizi (0.05s aralıklarla)
        float[] noteFreqs  = { 523.25f, 587.33f, 659.25f, 783.99f, 880.00f, 1046.50f };
        float[] noteStarts = { 0.00f,   0.05f,   0.10f,   0.15f,   0.20f,   0.25f };
        float noteDur = 0.10f;
        
        // Final akoru (C5 + E5 + G5 + C6) - 0.32s'de tetiklenir
        float[] chordFreqs = { 523.25f, 659.25f, 783.99f, 1046.50f };
        float chordStart = 0.32f;
        
        // Üst arpej efekti notaları
        float[] sparkleFreqs = { 1046.50f, 1318.51f, 1567.98f, 2093.00f };
        
        float[] phases = new float[20];
        
        for (int i = 0; i < len; i++) {
            float t = (float)i / sr;
            float v = 0f;
            
            // 1. Hızlı Yükselen Chiptune Melodisi
            for (int n = 0; n < noteFreqs.Length; n++) {
                if (t >= noteStarts[n] && t < noteStarts[n] + noteDur) {
                    float tN = t - noteStarts[n];
                    float env = Mathf.Clamp01(1f - (tN / noteDur));
                    // Pitch slide: her notaya başlarken hızlı bir frekans kayması
                    float freq = noteFreqs[n];
                    if (tN < 0.02f) freq = Mathf.Lerp(freq * 0.85f, freq, tN / 0.02f);
                    
                    phases[n] += 2f * Mathf.PI * freq / sr;
                    
                    // Klasik NES %25 duty-cycle kare dalgası + parlaklık sine dalgası
                    float wave = (phases[n] % (2f * Mathf.PI) < 0.5f * Mathf.PI) ? 1f : -1f;
                    v += wave * env * 0.15f;
                }
            }
            
            // 2. Triumphant Final Akoru (8-bit vibrato ile)
            if (t >= chordStart) {
                float tC = t - chordStart;
                float env = Mathf.Clamp01(1f - (tC / (duration - chordStart)));
                float decay = Mathf.Exp(-tC * 3.5f) * env;
                
                // Klasik chiptune vibratosu (10Hz frekans dalgalanması)
                float vibrato = Mathf.Sin(tC * 2f * Mathf.PI * 10f) * 0.02f;
                
                for (int c = 0; c < chordFreqs.Length; c++) {
                    int pIdx = 6 + c;
                    float freq = chordFreqs[c] * (1f + vibrato);
                    phases[pIdx] += 2f * Mathf.PI * freq / sr;
                    
                    // Kare dalga (%50 duty) + yumuşatıcı üçgen dalga karışımı
                    float waveSquare = (phases[pIdx] % (2f * Mathf.PI) < Mathf.PI) ? 1f : -1f;
                    float waveTri = Mathf.PingPong(phases[pIdx] / Mathf.PI, 2f) - 1f;
                    
                    v += (waveSquare * 0.4f + waveTri * 0.6f) * decay * 0.12f;
                }
                
                // 3. Hızlı Döngülü Sparkle Arpej Efekti (40ms nota geçişi)
                int sparkleIdx = (int)(tC / 0.04f) % sparkleFreqs.Length;
                float sf = sparkleFreqs[sparkleIdx];
                phases[15] += 2f * Mathf.PI * sf / sr;
                float sparkleWave = (phases[15] % (2f * Mathf.PI) < 0.25f * Mathf.PI) ? 0.7f : -0.7f;
                v += sparkleWave * Mathf.Exp(-tC * 5.0f) * 0.06f;
            }
            
            d[i] = Mathf.Clamp(v * 1.5f, -0.95f, 0.95f);
        }
        AudioClip clip = AudioClip.Create("GameStartJingle", len, 1, sr, false);
        clip.SetData(d, 0);
        return clip;
    }

    private AudioClip GenerateWinSound() {
        int sr = 44100; int len = (int)(sr * 2.0f); float[] d = new float[len];
        float[] melody = { 523.25f, 659.25f, 783.99f, 1046.50f, 1318.51f, 1567.98f, 2093.00f };
        float[] durations = { 0.15f, 0.15f, 0.15f, 0.15f, 0.15f, 0.15f, 1.1f };
        int currentSample = 0;
        for (int noteIdx = 0; noteIdx < melody.Length; noteIdx++) {
            float freq = melody[noteIdx];
            int noteLength = (int)(durations[noteIdx] * sr);
            for (int i = 0; i < noteLength && currentSample < len; i++) {
                float t = (float)i / sr;
                float square = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * freq * t));
                float tri = (Mathf.PingPong(t * freq, 1f) * 2f - 1f) * 0.5f;
                float wave = square + tri;
                float decay = (noteIdx == melody.Length - 1) ? Mathf.Exp(-t * 1.5f) : Mathf.Exp(-t * 8f);
                d[currentSample] = wave * 0.2f * decay;
                currentSample++;
            }
        }
        AudioClip c = AudioClip.Create("WinFanfare", len, 1, sr, false); c.SetData(d, 0); return c;
    }

    private AudioClip GenerateEggCrackSound() {
        int sr = 44100; int len = sr / 8; float[] d = new float[len];
        for (int i = 0; i < len; i++) {
            float t = (float)i / sr;
            float freq = Mathf.Lerp(800f, 200f, t * 12f);
            float wave = Mathf.Sin(2f * Mathf.PI * freq * t);
            float noise = UnityEngine.Random.Range(-1f, 1f) * 0.15f;
            d[i] = (wave + noise) * 0.25f * Mathf.Exp(-t * 30f);
        }
        AudioClip c = AudioClip.Create("EggCrack", len, 1, sr, false); c.SetData(d, 0); return c;
    }

    private void UpdateBackgroundVisuals() {
        GameObject table = GameObject.Find("GameTable");
        if(table != null) { Material tableMat = new Material(Shader.Find("Universal Render Pipeline/Unlit")); if(isDarkMode) { tableMat.SetColor("_BaseColor", BgColor * 1.55f); } else { tableMat.SetColor("_BaseColor", new Color(0.85f, 0.88f, 0.94f)); } table.GetComponent<MeshRenderer>().material = tableMat; }
        GameObject floor = GameObject.Find("Floor");
        if(floor != null) { Material floorMat = new Material(Shader.Find("Universal Render Pipeline/Unlit")); floorMat.mainTexture = CreateAtmosphericTexture(); floorMat.SetColor("_BaseColor", isDarkMode ? BgColor * 0.75f : Color.white); floor.GetComponent<MeshRenderer>().material = floorMat; }
        GameObject backdrop = GameObject.Find("Backdrop");
        if(backdrop != null) { Material subMat = new Material(Shader.Find("Universal Render Pipeline/Unlit")); subMat.SetColor("_BaseColor", isDarkMode ? BgColor * 0.45f : BgColor * 0.95f); backdrop.GetComponent<MeshRenderer>().material = subMat; }
        GameObject stardustParent = GameObject.Find("StardustParent");
        // Yıldız renklerini burada eziyorduk (sadece mavi yapıyordu), bu satırı kaldırdım böylece renkli kalacaklar.
    }

    private Texture2D CreateAtmosphericTexture() {
        Texture2D tex = new Texture2D(128, 128); Color[] p = new Color[128 * 128]; Color themeRim = envThemes[currentEnvThemeIndex].lineCol;
        for (int y = 0; y < 128; y++) {
            for (int x = 0; x < 128; x++) {
                bool isBorder = x % 64 == 0 || y % 64 == 0; float dist = Vector2.Distance(new Vector2(x, y), new Vector2(64, 64)) / 64f;
                Color c = isBorder ? new Color(themeRim.r, themeRim.g, themeRim.b, 0.15f) : new Color(0, 0, 0, 0);
                float noise = (Mathf.Sin(x * 0.1f) + Mathf.Cos(y * 0.1f)) * 0.02f; p[y * 128 + x] = c + new Color(themeRim.r, themeRim.g, themeRim.b, Mathf.Max(0, noise));
            }
        }
        tex.SetPixels(p); tex.Apply(); return tex;
    }
}