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

public enum GameState { MainMenu, ModeSelect, CustomMatch, Rules, Settings, Matchmaking, CoinFlip, Playing, GameOver }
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
    
    public float clusterDistance = 2.025f; 
    public int magnetsPerPlayer = 20;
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

    private GameObject mainMenuPanel, modeSelectPanel, customMatchPanel, rulesPanel, settingsPanel, matchmakingPanel, coinFlipPanel, winPanel, quitMatchButton;
    private GameObject currentEgg;
    private bool isHoldingEgg;
    private float eggHoldTime;
    private List<GameObject> gameplayUIElements = new List<GameObject>();
    private bool isSoundOn = true;
    private AudioSource ambientSource;

    private Text p1CountText, p2CountText, p3CountText, p4CountText, globalTimerText, turnTimerText, siradaLbl, matchmakingText, winText, coinFlipText;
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
    private AudioClip placeSound, clusterSound, clickSound, winSound;
    private float lastDragSyncTime = 0f;
    private Color p1Color = new Color(1.0f, 0.25f, 0.0f); // Turuncu daha derinleştirildi (sarıdan uzak)
    private Color p2Color = new Color(0.0f, 0.95f, 1.0f);
    private Color p3Color = new Color(1.0f, 0.05f, 0.05f);
    private Color p4Color = new Color(0.1f, 0.95f, 0.1f); // Yeşil daha canlı yapıldı
    private Color placedColor = new Color(0.1f, 0.9f, 1.0f); 
    private float p1OrderZ, p2OrderZ, p3OrderX, p4OrderX; 
    private bool[] playerActiveStatus = new bool[4] { true, true, true, true };
    private Dictionary<ulong, int> clientIdToPlayerIdx = new Dictionary<ulong, int>();
    private int[] networkScores = new int[4] { 20, 20, 0, 0 }; 
    private bool isManuallyExiting = false;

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

        currentEnvThemeIndex = 0; 

        ambientSource = gameObject.AddComponent<AudioSource>();
        ambientSource.clip = GenerateAmbientMusic();
        ambientSource.loop = true;
        ambientSource.volume = 0.15f;
        ambientSource.Play();

        if (NetworkManager.Singleton != null) {
            NetworkManager.Singleton.OnClientDisconnectCallback += (clientId) => {
                if (currentState == GameState.Matchmaking) {
                    if(matchmakingText) matchmakingText.text = "BAĞLANTI KOPTU!";
                    Invoke(nameof(ForceReturnToMenu), 2.5f);
                } else if (currentState == GameState.Playing) {
                    ShowForfeitWin("RAKİP ÇIKTI!", Color.red);
                    Invoke(nameof(ForceReturnToMenu), 3.5f);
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
        isOnlineMode = false;
        isJoining = false;
        if(NetworkManager.Singleton != null) NetworkManager.Singleton.Shutdown();
        SwitchState(GameState.MainMenu);
    }

    private async System.Threading.Tasks.Task InitUnityServices() {
        try {
            InitializationOptions options = new InitializationOptions();
#if UNITY_EDITOR
            if (ParrelSync.ClonesManager.IsClone()) {
                options.SetProfile("KlonOyuncu"); 
            }
#endif
            await UnityServices.InitializeAsync(options);
            if (!AuthenticationService.Instance.IsSignedIn)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
        } catch (Exception e) {
            Debug.LogError("Unity Services Error: " + e.Message);
        }
    }

    // StartOfflineGame kaldırıldı

    private AudioClip GeneratePlaceSound() {
        int sr = 44100; int len = sr / 8; float[] d = new float[len];
        for (int i = 0; i < len; i++) {
            float t = (float)i / sr;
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
            float bubbleT = (t * 10f) % 1f; 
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
            float freq = Mathf.Lerp(400f, 200f, t / (len/(float)sr)); 
            d[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.2f * Mathf.Exp(-t * 120f);
        }
        AudioClip c = AudioClip.Create("Click", len, 1, sr, false); c.SetData(d, 0); return c;
    }

    private AudioClip GenerateAmbientMusic() {
        int sr = 44100; int len = sr * 4; float[] d = new float[len];
        for (int i = 0; i < len; i++) {
            float t = (float)i / sr;
            d[i] = Mathf.Sin(2f * Mathf.PI * 55f * t) * 0.12f +
                   Mathf.Sin(2f * Mathf.PI * 110f * t) * 0.06f +
                   Mathf.Sin(2f * Mathf.PI * 82.5f * t) * 0.05f +
                   Mathf.Sin(2f * Mathf.PI * 165f * t) * 0.03f;
            d[i] *= 1f + Mathf.Sin(2f * Mathf.PI * 0.25f * t) * 0.3f;
        }
        AudioClip c = AudioClip.Create("Ambient", len, 1, sr, false); c.SetData(d, 0); return c;
    }

    public Color GetPlayerColor(int index) {
        if (index == 0) return p1Color; 
        if (index == 1) return p2Color; 
        if (index == 2) return p3Color; 
        if (index == 3) return p4Color;
        return Color.white;
    }

    private void Setup3DScene() {
        if (Camera.main == null) return;
        Camera.main.clearFlags = CameraClearFlags.SolidColor;
        Camera.main.backgroundColor = BgColor;
        Camera.main.orthographic = false;
        
        SetupLighting();
        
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

        // Eski yıldızları sil ve yeniden oluştur
        GameObject oldStardust = GameObject.Find("StardustParent");
        if(oldStardust != null) { if(stardustAnim != null) StopCoroutine(stardustAnim); Destroy(oldStardust); }
        
        {
            GameObject p = new GameObject("StardustParent");
            for(int i=0; i<120; i++) {
                GameObject s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                s.name = "Stardust"; s.transform.SetParent(p.transform);
                s.transform.position = new Vector3(Random.Range(-60f,60f), Random.Range(-30f,15f), Random.Range(-60f,60f));
                float size = Random.Range(0.04f, 0.25f);
                s.transform.localScale = Vector3.one * size;
                Destroy(s.GetComponent<Collider>());
                Material sMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                Color starCol = Color.Lerp(Color.white, new Color(0.6f, 0.8f, 1f), Random.Range(0f, 1f));
                sMat.SetColor("_BaseColor", starCol * Random.Range(0.4f, 1.2f));
                sMat.EnableKeyword("_EMISSION");
                sMat.SetColor("_EmissionColor", starCol * Random.Range(0.5f, 1.5f));
                s.GetComponent<MeshRenderer>().material = sMat;
            }
            stardustAnim = StartCoroutine(AnimateStardust(p.transform));
        }

        if(p1Launcher == null) p1Launcher = CreateLauncher(0);
        if(p2Launcher == null) p2Launcher = CreateLauncher(1);
        if(p3Launcher == null) p3Launcher = CreateLauncher(2);
        if(p4Launcher == null) p4Launcher = CreateLauncher(3);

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

    private void SetupLighting() {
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
            globalTimer -= Time.deltaTime;
            turnTimer -= Time.deltaTime;
            
            if (!isOnlineMode || IsServer) {
                if (globalTimer <= 0) DetermineWinnerByMagnets();
                else if (turnTimer <= 0) ApplyTurnPenalty();
            }
            UpdateTimersUI();

            if (Pointer.current != null && Pointer.current.press != null) {
                if (Pointer.current.press.wasPressedThisFrame) {
                    Ray ray = Camera.main.ScreenPointToRay(Pointer.current.position.ReadValue());
                    if (Physics.Raycast(ray, out RaycastHit hit, 100f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide)) {
                        Magnet mag = hit.collider.GetComponent<Magnet>();
                        int myId = (isOnlineMode && NetworkManager.Singleton != null) ? GetMyPlayerIndex() : currentPlayer;
                        if (mag != null && !mag.isPlaced && mag.ownerIndex == myId && currentPlayer == myId) {
                            heldMagnet = mag;
                            heldMagnet.isDragging = true;
                            heldMagnet.StartDragVisuals();
                        }
                    }
                }
                
                if (heldMagnet != null) {
                    Ray ray = Camera.main.ScreenPointToRay(Pointer.current.position.ReadValue());
                    Plane p = new Plane(Vector3.up, new Vector3(0, 0.6f, 0)); 
                    if (p.Raycast(ray, out float enter)) {
                        Vector3 targetPos = ray.GetPoint(enter);
                        heldMagnet.transform.position = targetPos;
                        
                        if (isOnlineMode && NetworkManager.Singleton != null && NetworkManager.Singleton.IsConnectedClient) {
                            if (Time.time - lastDragSyncTime > 0.05f) { // 20 times per second max to prevent network flood and client lag
                                lastDragSyncTime = Time.time;
                                using (var writer = new FastBufferWriter(24, Unity.Collections.Allocator.Temp)) {
                                    writer.WriteValueSafe(heldMagnet.GetComponent<NetworkObject>().NetworkObjectId);
                                    writer.WriteValueSafe(heldMagnet.transform.position);
                                    if (IsServer) SyncDragToClients(heldMagnet.GetComponent<NetworkObject>().NetworkObjectId, heldMagnet.transform.position, NetworkManager.Singleton.LocalClientId);
                                    else NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage("DragMag", NetworkManager.ServerClientId, writer);
                                }
                            }
                        }
                    }

                    if (Pointer.current.press.wasReleasedThisFrame) {
                        heldMagnet.isDragging = false;
                        heldMagnet.StopDragVisuals();
                        Vector3 dropPos = heldMagnet.transform.position;
                        ulong mNetId = 0;
                        if(heldMagnet.GetComponent<NetworkObject>() != null) mNetId = heldMagnet.GetComponent<NetworkObject>().NetworkObjectId;

                        if (IsInsideBoard(dropPos)) {
                            if (!isOnlineMode || IsServer) StartCoroutine(DropMagnetRoutine(dropPos, heldMagnet));
                            else {
                                using (var writer = new FastBufferWriter(20, Unity.Collections.Allocator.Temp)) {
                                    writer.WriteValueSafe(mNetId);
                                    writer.WriteValueSafe(dropPos); 
                                    NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage("ClientDrop", NetworkManager.ServerClientId, writer);
                                }
                            }
                        } else {
                            ReturnToStock(heldMagnet);
                        }
                        heldMagnet = null;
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

    private int GetMyPlayerIndex() {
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

        int penaltyToAdd = Math.Min(2, 24 - currentCount);
        for(int i=0; i<penaltyToAdd; i++) {
            if (!IsServer && isOnlineMode) continue;

            if (magnetPrefab == null) {
                magnetPrefab = Resources.Load<GameObject>("MagnetPrefab");
            }
            
            GameObject mGo = Instantiate(magnetPrefab);
            mGo.transform.localScale = new Vector3(0.935f, 0.935f, 0.935f); 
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
        if(isSoundOn && audioSource && clusterSound) audioSource.PlayOneShot(clusterSound, 0.6f);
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
            if (isSoundOn && audioSource && clusterSound) audioSource.PlayOneShot(clusterSound, 0.4f);
        }

        yield return new WaitForSeconds(0.15f);
        if (isSoundOn && audioSource && clusterSound) audioSource.PlayOneShot(clusterSound, 0.9f);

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
            if(currentPlayer == 1) activeLauncher = p2Launcher;
            if(currentPlayer == 2) activeLauncher = p3Launcher;
            if(currentPlayer == 3) activeLauncher = p4Launcher;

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
                mag.isPlaced = true;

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
        if(isSoundOn && audioSource && placeSound) audioSource.PlayOneShot(placeSound, 0.7f);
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
        if (currentSize == BoardSize.Small) return 3.0f; 
        if (currentSize == BoardSize.Large) return 5.7f; 
        return 4.3f; 
    }

    private void UpdateTheme() {
        if (Camera.main != null) Camera.main.backgroundColor = BgColor;
        GameObject oldCanvas = GameObject.Find("UICanvas");
        if(oldCanvas != null) Destroy(oldCanvas);
        
        UpdateBoard3D(); 
        UpdateBackgroundVisuals(); 
        UpdateCameraMode(); 
        CreateUltraMinimalUI(); 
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

        bool isPlayer2 = false;
        if (isOnlineMode && NetworkManager.Singleton != null && (NetworkManager.Singleton.IsConnectedClient || NetworkManager.Singleton.IsServer)) {
            if (GetMyPlayerIndex() == 1) isPlayer2 = true;
        }

        if (is3DMode) {
            Camera.main.orthographic = false; Camera.main.fieldOfView = 48f; 
            
            float camDist = 38f; float camX = 0f;
            if (activePlayerCount == 3) { camDist = 42f; camX = 0f; } // Kırmızı ikiye bölündüğü için kaydırmaya gerek yok
            else if (activePlayerCount == 4) camDist = 48f; // 46'dan 48'e çıkarıldı ki kenarlar sığsın
            
            Camera.main.transform.position = isPlayer2 ? new Vector3(-camX, camDist, 7f) : new Vector3(camX, camDist, -7f); 
            Camera.main.transform.rotation = Quaternion.Euler(80f, isPlayer2 ? 180f : 0f, 0);
        } else {
            Camera.main.orthographic = true; Camera.main.orthographicSize = 20.0f; 
            Camera.main.transform.position = new Vector3(0, 32f, 0f); 
            Camera.main.transform.rotation = Quaternion.Euler(90f, isPlayer2 ? 180f : 0f, 0); 
        }
    }

    private IEnumerator MatchmakingRoutine() {
        string[] dots = { ".", "..", "...", "" }; float t = 0; float duration = UnityEngine.Random.Range(2.5f, 4.0f);
        while (t < duration) { if(matchmakingText) matchmakingText.text = "RAKİP ARANIYOR" + dots[(int)(Time.time * 4) % 4]; t += Time.deltaTime; yield return null; }
        if(matchmakingText) matchmakingText.text = "RAKİP BULUNDU!"; yield return new WaitForSeconds(0.4f);
        RefreshAllMagnetsList(); foreach(var m in allMagnets) if(m) Destroy(m.gameObject); 
        allMagnets.Clear(); SpawnMagnets(); RepositionAllStocks(); StartCoinFlip();
    }

    private void StartMatchmaking() { SwitchState(GameState.Matchmaking); StartCoroutine(MatchmakingRoutine()); }


    private void UpdateTurnUI() { 
        UpdateScoreUI();
        if (turnAnim != null) StopCoroutine(turnAnim);
        
        Color startC = Color.white;
        if (boardLR != null && boardLR.material != null) startC = boardLR.material.GetColor("_BaseColor") / 3.5f;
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
                boardLR.material.SetColor("_BaseColor", c * 3.5f);
                boardLR.material.SetColor("_EmissionColor", c * 6.5f);
                if (bStrip != null) bStrip.GetComponent<Image>().color = c;
            }
            if (boardGlowLR != null) {
                Color glowC = c * 0.3f; glowC.a = 0.15f;
                boardGlowLR.material.SetColor("_BaseColor", glowC);
            }
            yield return null;
        }

        if (boardLR != null) {
            boardLR.material.SetColor("_BaseColor", targetC * 3.5f);
            boardLR.material.SetColor("_EmissionColor", targetC * 6.5f);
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
        if(winText) { winText.text = m; winText.color = winColor; }
        isGameOver = true;
        SwitchState(GameState.GameOver); StartCoroutine(VictoryCelebration(winColor));
    }
    
    private IEnumerator VictoryCelebration(Color winColor) {
        if(isSoundOn && audioSource && winSound) audioSource.PlayOneShot(winSound, 1.3f);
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
        // Her yıldıza rastgele hız ve yön ata
        List<Transform> stars = new List<Transform>();
        List<Vector3> velocities = new List<Vector3>();
        List<float> twinkleOffsets = new List<float>();
        
        foreach (Transform child in parent) {
            stars.Add(child);
            float speed = Random.Range(0.3f, 1.5f);
            Vector3 dir = new Vector3(
                Random.Range(-0.3f, 0.3f),
                Random.Range(0.2f, 0.8f), // Yukarı doğru süzülme
                Random.Range(-0.3f, 0.3f)
            ).normalized * speed;
            velocities.Add(dir);
            twinkleOffsets.Add(Random.Range(0f, Mathf.PI * 2f));
        }

        while (true) {
            for (int i = 0; i < stars.Count; i++) {
                if (stars[i] == null) continue;
                
                // Hareket
                stars[i].position += velocities[i] * Time.deltaTime;
                
                // Kırpışma (twinkle) efekti
                float twinkle = 0.5f + 0.5f * Mathf.Sin(Time.time * 1.5f + twinkleOffsets[i]);
                MeshRenderer mr = stars[i].GetComponent<MeshRenderer>();
                if (mr != null && mr.material != null) {
                    Color baseCol = mr.material.GetColor("_BaseColor");
                    baseCol.a = twinkle; // Alpha ile kırpışma
                }
                
                // Sınır kontrolü: çok uzağa giderse yeniden doğ
                if (stars[i].position.y > 20f || stars[i].position.magnitude > 70f) {
                    stars[i].position = new Vector3(
                        Random.Range(-60f, 60f),
                        Random.Range(-30f, -10f),
                        Random.Range(-60f, 60f)
                    );
                }
            }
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
        lrMat.SetColor("_BaseColor", rimColor * 3.5f); lrMat.EnableKeyword("_EMISSION"); lrMat.SetColor("_EmissionColor", rimColor * 4.5f); 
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

        // Elipsin dolgulu yüzeyi (koyu, metalik, sabit renk)
        GameObject surface = new GameObject("BoardSurface"); surface.transform.SetParent(boardCenter);
        surface.transform.localPosition = new Vector3(0, 0.04f, 0); surface.transform.localRotation = Quaternion.identity; 
        MeshFilter mf = surface.AddComponent<MeshFilter>(); mf.mesh = GenerateBoardMesh(r_val);
        MeshRenderer mr = surface.AddComponent<MeshRenderer>();
        Material surfaceMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        surfaceMat.SetColor("_BaseColor", new Color(0.015f, 0.02f, 0.035f)); // Çok koyu lacivert-siyah
        surfaceMat.SetFloat("_Smoothness", 0.92f); // Yüksek yansıma → cam/ayna efekti
        surfaceMat.SetFloat("_Metallic", 0.4f); // Hafif metalik hissi
        mr.material = surfaceMat; mr.enabled = true; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = true;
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
        m.SetStatic(true);
        m.GetComponent<MeshRenderer>().material.color = Color.white;
        m.GetComponent<MeshRenderer>().material.EnableKeyword("_EMISSION");
        m.GetComponent<MeshRenderer>().material.SetColor("_EmissionColor", placedColor * 3.5f); 
        
        CheckForClustering(m);
        UpdateScoreUI(); 
        RepositionAllStocks(); // Hamle biter bitmez stokları yenile (yedek magnetler gelsin)
        NextTurn();
    }

    private void NextTurn() {
        turnTimer = 20f; 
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
                if (isGameOver) {
                    // Oyun bittiyse tüm client'lara bildir
                    using (var writer = new Unity.Netcode.FastBufferWriter(4, Unity.Collections.Allocator.Temp)) {
                        writer.WriteValueSafe(winnerIndex_Global); // global bir winnerIndex tutalım
                        NetworkManager.Singleton.CustomMessagingManager.SendNamedMessageToAll("GameOver", writer);
                    }
                    return;
                }
                UpdateScoreUI(); 
                SyncTurnToClients();
                RepositionAllStocks(); // Başlangıçta diz
            }
        }
    }

    private void CheckForClustering(Magnet m) {
        RefreshAllMagnetsList();
        List<Magnet> cl = allMagnets.Where(x => x!=m && x.isPlaced && Vector3.Distance(m.transform.position, x.transform.position) < clusterDistance*0.75f).ToList();
        if(cl.Count > 0) {
            cl.Add(m);
            ExecuteClustering(cl);
        }
    }

    public void TriggerClusterAt(Vector3 pos) {
        if (isGameOver) return;
        RefreshAllMagnetsList();
        List<Magnet> cl = allMagnets.Where(x => x.isPlaced && Vector3.Distance(pos, x.transform.position) < clusterDistance * 1.5f).ToList();
        if(cl.Count > 1) ExecuteClustering(cl);
    }

    private void ExecuteClustering(List<Magnet> cl) {
        if(isSoundOn && audioSource && clusterSound) audioSource.PlayOneShot(clusterSound);
        
        // Birleşme noktasını hesapla ve efektleri çalıştır
        Vector3 clusterCenter = Vector3.zero;
        foreach(var mag in cl) clusterCenter += mag.transform.position;
        clusterCenter /= cl.Count;
        StartCoroutine(ClusterShockwave(clusterCenter));
        StartCoroutine(ClusterSparks(clusterCenter));
        StartCoroutine(CameraShakeRoutine(0.2f, 0.15f));
        
        // Online modda sadece server kümeleme yapabilir
        if (isOnlineMode && !IsServer) return;
        
        Color pCol = GetPlayerColor(currentPlayer);
        foreach(var mag in cl) { mag.ChangeOwner(currentPlayer, pCol); ReturnToStock(mag); }
        RepositionAllStocks();
        UpdateScoreUI(); // Host ekranını güncelle
        
        // Server kümeleme sonucunu client'lara bildir
        if (isOnlineMode && IsServer) {
            RefreshAllMagnetsList();
            int[] counts = new int[4];
            for(int i=0; i<activePlayerCount; i++) {
                counts[i] = allMagnets.Count(x => x != null && x.ownerIndex == i && !x.isPlaced);
            }
            
            using (var writer = new Unity.Netcode.FastBufferWriter(512, Unity.Collections.Allocator.Temp)) {
                writer.WriteValueSafe(cl.Count);
                writer.WriteValueSafe(currentPlayer);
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
        m.isPlaced=false; m.col.isTrigger=true; m.SetStatic(true); 
        Color teamColor = GetPlayerColor(m.ownerIndex);
        m.ChangeOwner(m.ownerIndex, teamColor);
        m.GetComponent<MeshRenderer>().material.color = teamColor;
        m.GetComponent<MeshRenderer>().material.EnableKeyword("_EMISSION");
        m.GetComponent<MeshRenderer>().material.SetColor("_EmissionColor", teamColor * 1.5f);
    }

    private IEnumerator ClusterShockwave(Vector3 center) {
        // Genişleyen şok dalgası halkası
        GameObject wave = new GameObject("Shockwave");
        wave.transform.position = center + Vector3.up * 0.3f;
        LineRenderer lr = wave.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.loop = true;
        lr.positionCount = 40;
        lr.startWidth = lr.endWidth = 0.15f;
        
        Material waveMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        Color waveColor = GetPlayerColor(currentPlayer);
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

    private IEnumerator ClusterSparks(Vector3 center) {
        Color sparkColor = GetPlayerColor(currentPlayer);
        List<GameObject> sparks = new List<GameObject>();
        List<Vector3> velocities = new List<Vector3>();
        
        // 8-12 kıvılcım oluştur
        int count = Random.Range(8, 13);
        for (int i = 0; i < count; i++) {
            GameObject spark = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            spark.name = "Spark";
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

    private void GetStockPlacement(int p, out Vector3 basePos, out Vector3 rowDir, out Vector3 colDir) {
        basePos = Vector3.zero; rowDir = Vector3.right; colDir = Vector3.forward;
        
        if (activePlayerCount == 2) {
            // 20 magnets. 5x4 layout. rowLength = 5. Width = 4 * 1.15 = 4.6. Center = 2.3.
            if (p == 0) { basePos = new Vector3(-2.3f, 0.62f, -12.5f); rowDir = Vector3.right; colDir = Vector3.back; }
            else if (p == 1) { basePos = new Vector3(2.3f, 0.62f, 12.5f); rowDir = Vector3.left; colDir = Vector3.forward; }
        } 
        else if (activePlayerCount == 3) {
            // P0, P1: 18 magnets. 6x3. rowLength = 6. Width = 5 * 1.15 = 5.75. Center = 2.875.
            if (p == 0) { basePos = new Vector3(-2.875f, 0.62f, -12.5f); rowDir = Vector3.right; colDir = Vector3.back; }
            else if (p == 1) { basePos = new Vector3(2.875f, 0.62f, 12.5f); rowDir = Vector3.left; colDir = Vector3.forward; }
            // P2: 18 magnets. 9x2 (split). rowLength = 9. Width = 8 * 1.15 = 9.2. Center = 4.6.
            else if (p == 2) { basePos = new Vector3(9.5f, 0.62f, -4.6f); rowDir = Vector3.forward; colDir = Vector3.right; }
        }
        else {
            // 4 players. 14 magnets. 7x2. rowLength = 7. Width = 6 * 1.15 = 6.9. Center = 3.45.
            if (p == 0) { basePos = new Vector3(-3.45f, 0.62f, -12.5f); rowDir = Vector3.right; colDir = Vector3.back; }
            else if (p == 1) { basePos = new Vector3(3.45f, 0.62f, 12.5f); rowDir = Vector3.left; colDir = Vector3.forward; }
            else if (p == 2) { basePos = new Vector3(9.0f, 0.62f, -3.45f); rowDir = Vector3.forward; colDir = Vector3.right; }
            else if (p == 3) { basePos = new Vector3(-9.0f, 0.62f, 3.45f); rowDir = Vector3.back; colDir = Vector3.left; }
        }
    }

    public void RepositionAllStocks() {
        RefreshAllMagnetsList();
        for (int p = 0; p < 4; p++) {
            var mags = allMagnets.Where(x => x != null && x.ownerIndex == p && !x.isPlaced && !x.isDragging).ToList();
            if (mags.Count == 0) continue;
            if (!playerActiveStatus[p]) {
                // Eğer oyuncu ayrılmışsa ama magneti kalmışsa (temizlik amaçlı)
                foreach(var m in mags) Destroy(m.gameObject);
                continue;
            }

            Vector3 basePos, rowDir, colDir;
            GetStockPlacement(p, out basePos, out rowDir, out colDir);

            for (int i = 0; i < mags.Count; i++) {
                if (i >= magnetsPerPlayer) { 
                    mags[i].transform.position = new Vector3(0, -100, 0); 
                    continue; 
                }
                
                int rowLength = 6;
                if (activePlayerCount == 2) rowLength = 5;
                else if (activePlayerCount == 3) rowLength = (p == 2) ? 9 : 6;
                else if (activePlayerCount == 4) rowLength = 7;
                
                int row = (p == 2 && activePlayerCount == 3) ? (i % 9) : (i % rowLength);
                int col = (p == 2 && activePlayerCount == 3) ? 0 : (i / rowLength);
                
                Vector3 currentBasePos = basePos;
                Vector3 currentRowDir = rowDir;
                Vector3 currentColDir = colDir;

                // Kırmızı (Player 2) için 7 sağa, 7 sola (veya yarı yarıya) ayırma mantığı
                if (p == 2 && activePlayerCount == 3) {
                    int half = Mathf.CeilToInt(mags.Count / 2.0f);
                    int sideIdx = (i < half) ? i : (i - half);
                    
                    if (i < half) {
                        currentBasePos = new Vector3(8.5f, 0.62f, -3.5f);
                        currentRowDir = Vector3.forward;
                        currentColDir = Vector3.right;
                    } else {
                        currentBasePos = new Vector3(-8.5f, 0.62f, -3.5f);
                        currentRowDir = Vector3.forward;
                        currentColDir = Vector3.left;
                    }
                    row = sideIdx % 9;
                    col = sideIdx / 9;
                }

                // Y değerini 1.2f yaparak masadan uzaklaştırıyoruz (dağılmayı önlemek için)
                float spacing1 = (p == 2 && activePlayerCount == 3) ? 1.0f : 1.15f; 
                float spacing2 = (p == 2 && activePlayerCount == 3) ? 1.0f : 1.35f; 
                Vector3 pos = currentBasePos + (currentRowDir * row * spacing1) + (currentColDir * col * spacing2);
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
        RefreshAllMagnetsList();
        
        int minCount = 999;
        int winnerIndex = -1;

        // Sadece aktif oyuncular arasından en az taşı olanı bul
        for (int i=0; i<4; i++) {
            if (!playerActiveStatus[i]) continue;
            int c = allMagnets.Count(x => x.ownerIndex == i && !x.isPlaced);
            if (c < minCount) {
                minCount = c;
                winnerIndex = i;
            }
        }
        
        if (winnerIndex == -1) return;

        string wName = (winnerIndex==0)?p1Name : (winnerIndex==1)?p2Name : (winnerIndex==2)?p3Name : p4Name;
        string msg = "SÜRE BİTTİ!\n" + wName + " KAZANDI!";
        Color winColor = GetPlayerColor(winnerIndex);
        
        ShowWinScreen(msg, winColor); 

        if (IsServer) {
            using (var writer = new Unity.Netcode.FastBufferWriter(4, Unity.Collections.Allocator.Temp)) {
                writer.WriteValueSafe(winnerIndex);
                NetworkManager.Singleton.CustomMessagingManager.SendNamedMessageToAll("GameOver", writer);
            }
        }
    }

    private void UpdateScoreUI() {
        RefreshAllMagnetsList();
        
        // Metinleri ve alt yazıları oyuncu sayısına göre aç/kapa
        if (p1CountText) {
            p1CountText.gameObject.SetActive(playerActiveStatus[0]);
            if (p1CountText.transform.parent.childCount > 1) p1CountText.transform.parent.GetChild(1).gameObject.SetActive(playerActiveStatus[0]);
        }
        if (p2CountText) {
            p2CountText.gameObject.SetActive(playerActiveStatus[1]);
            if (p2CountText.transform.parent.childCount > 3) p2CountText.transform.parent.GetChild(3).gameObject.SetActive(playerActiveStatus[1]);
        }
        if (p3CountText) {
            p3CountText.gameObject.SetActive(playerActiveStatus[2]);
            if (p3CountText.transform.parent.childCount > 5) p3CountText.transform.parent.GetChild(5).gameObject.SetActive(playerActiveStatus[2]);
        }
        if (p4CountText) {
            p4CountText.gameObject.SetActive(playerActiveStatus[3]);
            if (p4CountText.transform.parent.childCount > 7) p4CountText.transform.parent.GetChild(7).gameObject.SetActive(playerActiveStatus[3]);
        }

        Text[] texts = { p1CountText, p2CountText, p3CountText, p4CountText };
        for (int i = 0; i < 4; i++) {
            if (texts[i] != null) {
                if(!playerActiveStatus[i]) { 
                    texts[i].text = "X"; 
                    texts[i].color = new Color(0.5f, 0.5f, 0.5f, 0.5f);
                    continue; 
                }

                // Online modda client isek server'ın gönderdiği kesin skoru göster, yoksa yerel hesapla
                int c = (isOnlineMode && !IsServer) ? networkScores[i] : allMagnets.Count(x => x != null && x.ownerIndex == i && !x.isPlaced);
                
                texts[i].text = c.ToString();
                texts[i].color = GetPlayerColor(i);
            }
        }
    }

    private void CheckWin() {
        if (isGameOver || !IsServer) return;
        RefreshAllMagnetsList();
        for (int i=0; i<4; i++) {
            if (!playerActiveStatus[i]) continue;
            int c = allMagnets.Count(x => x.ownerIndex == i && !x.isPlaced);
            if (c == 0) {
                isGameOver = true;
                winnerIndex_Global = i;
                
                // Server'da göster
                string wName = (i==0)?p1Name : (i==1)?p2Name : (i==2)?p3Name : p4Name;
                ShowWinScreen("KAZANAN: " + wName, GetPlayerColor(i)); 

                // Client'lara gönder
                using (var writer = new Unity.Netcode.FastBufferWriter(4, Unity.Collections.Allocator.Temp)) {
                    writer.WriteValueSafe(i);
                    NetworkManager.Singleton.CustomMessagingManager.SendNamedMessageToAll("GameOver", writer);
                }
                return;
            }
        }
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
        if (s == GameState.Playing || s == GameState.CoinFlip || s == GameState.CustomMatch || s == GameState.MainMenu) UpdateCameraMode();
        
        foreach(var ui in gameplayUIElements) ui.SetActive(s==GameState.Playing);
        if(s==GameState.Playing) UpdateTurnUI();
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
                mag.transform.localScale = new Vector3(0.935f, 0.935f, 0.935f);
                
                if (isOnlineMode && IsServer) {
                    magGo.GetComponent<NetworkObject>().Spawn(true);
                }
                
                int row = i % 6;
                int col = i / 6;
                mag.transform.position = basePos + (rowDir * row * 1.15f) + (colDir * col * 1.35f);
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
        cs.referenceResolution = new Vector2(1080, 1920); cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight; cs.matchWidthOrHeight = 0.5f; 
        cv.AddComponent<GraphicRaycaster>();

        CreateGameplayUI(cv.transform); CreateMainMenu(cv.transform); CreateSettingsPanel(cv.transform);
        CreateModeSelectPanel(cv.transform); CreateCustomMatchPanel(cv.transform); CreateRulesPanel(cv.transform);
        CreateMatchmakingPanel(cv.transform); SetupEggScreenUI(cv.transform);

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
        playBtn.GetComponent<Image>().color = p1Color; playBtn.transform.GetChild(0).GetComponent<Text>().color = Color.white;
        CreateGlassButton(mainMenuPanel.transform, "K U R A L L A R", new Vector2(0, -480), () => SwitchState(GameState.Rules), 720, 110, 36);
        CreateGlassButton(mainMenuPanel.transform, "A Y A R L A R", new Vector2(0, -620), () => SwitchState(GameState.Settings), 720, 110, 36);
    }

    private void OnQuitMatch() {
        if (isGameOver) return;
        string winnerMsg = (currentPlayer == 0) ? p2Name + " KAZANDI!" : p1Name + " KAZANDI!";
        Color winColor = (currentPlayer == 0) ? p2Color : p1Color;
        ShowForfeitWin(winnerMsg, winColor);
    }

    private void ShowForfeitWin(string msg, Color col) {
        isGameOver = true; winText.text = msg; winText.color = col; SwitchState(GameState.GameOver);
        if(isSoundOn && audioSource && winSound) audioSource.PlayOneShot(winSound, 1f);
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
        CreateElegantText(modeSelectPanel.transform, "ÇEVRİMİÇİ OYNA", new Vector2(0, 750), 90, p1Color, 1000, 150, true);

        void AddMatchBtn(string t, int maxPlayers, Vector2 pos, Color c) {
            CreateGlassButton(modeSelectPanel.transform, t, pos, () => {
                StartCoroutine(AutoLobbyMatchmaking(maxPlayers));
            }, 750, 130, 36).GetComponent<Image>().color = c;
        }

        AddMatchBtn("2 KİŞİLİK ODA", 2, new Vector2(0, 350), p1Color);
        AddMatchBtn("3 KİŞİLİK ODA", 3, new Vector2(0, 180), p3Color);
        AddMatchBtn("4 KİŞİLİK ODA", 4, new Vector2(0, 10), p4Color);

        CreateGlassButton(modeSelectPanel.transform, "←  ANA MENÜ", new Vector2(0, -450), () => SwitchState(GameState.MainMenu), 400, 100, 32);
    }

    private Lobby _currentLobby;
    private float _lobbyPollTimer;

    private async void PollLobbyChanges() {
        if (currentState != GameState.Matchmaking) return; 
        if (_currentLobby == null || string.IsNullOrEmpty(_currentLobby.Id)) return;
        try {
            _currentLobby = await LobbyService.Instance.GetLobbyAsync(_currentLobby.Id);
            if (_currentLobby == null) return;
            if (NetworkManager.Singleton != null && !NetworkManager.Singleton.IsHost && !NetworkManager.Singleton.IsConnectedClient) {
                if (_currentLobby.Data.ContainsKey("RelayCode")) {
                    string code = _currentLobby.Data["RelayCode"].Value;
                    if (!string.IsNullOrEmpty(code) && code.Length >= 6) {
                        StartCoroutine(JoinGameRoutine(code));
                        _currentLobby = null; 
                    }
                }
            }
        } catch (Exception e) { Debug.Log("Lobi hatası: " + e.Message); }
    }

    // ShowOnlinePlayerCountSelect kaldırıldı, içeriği CreateModeSelectPanel'e taşındı

    private IEnumerator AutoLobbyMatchmaking(int maxPlayers) {
        isOnlineMode = true;
        activePlayerCount = maxPlayers; 
        SwitchState(GameState.Matchmaking);
        if (matchmakingText) matchmakingText.text = "Odalar taranıyor...";

        int retryCount = 3;
        bool joined = false;

        while (retryCount > 0 && !joined) {
            yield return new WaitForSeconds(1.5f);
            System.Threading.Tasks.Task<Unity.Services.Lobbies.Models.QueryResponse> queryTask = null;
            try { queryTask = LobbyService.Instance.QueryLobbiesAsync(); } catch (Exception e) { Debug.LogWarning("Lobi sorgulama hatası: " + e.Message); }

            if (queryTask != null) {
                yield return new WaitUntil(() => queryTask.IsCompleted);
                if (queryTask.IsCompletedSuccessfully) {
                    var lobbies = queryTask.Result.Results;
                    foreach (var lobby in lobbies) {
                        if (lobby.MaxPlayers == maxPlayers && lobby.AvailableSlots > 0) {
                            if (matchmakingText) matchmakingText.text = "Uygun oda bulundu! Giriş yapılıyor...";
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
                if (matchmakingText) matchmakingText.text = "Oda aranıyor (Tekrar: " + retryCount + ")...";
            }
        }

        if (!joined) {
            if (matchmakingText) matchmakingText.text = "Uygun oda yok, yeni oda kuruluyor...";
            StartCoroutine(CreateLobbyRoutine(maxPlayers));
        }
    }

    private IEnumerator CreateLobbyRoutine(int maxPlayers) {
        var relayTask = RelayService.Instance.CreateAllocationAsync(maxPlayers);
        yield return new WaitUntil(() => relayTask.IsCompleted);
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

        var lobbyTask = LobbyService.Instance.CreateLobbyAsync("KlusterRoom", maxPlayers, lobbyOptions);
        yield return new WaitUntil(() => lobbyTask.IsCompleted);
        _currentLobby = lobbyTask.Result;

        if (NetworkManager.Singleton == null) { Debug.LogError("NetworkManager BULUNAMADI!"); yield break; }
        var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
        var relayServerData = new RelayServerData(allocation, "udp");
        transport.SetRelayServerData(relayServerData);

        NetworkManager.Singleton.StartHost();
        if (matchmakingText) matchmakingText.text = maxPlayers + " Kişilik Oda Kuruldu!\nRakip bekleniyor...";
        NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;
        NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnected;
        
        // HOST: İstemcilerden gelen sürükleme mesajlarını diğerlerine dağıtır (Loop Engelleme)
        NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler("DragMag", (senderId, reader) => {
            reader.ReadValueSafe(out ulong netId);
            reader.ReadValueSafe(out Vector3 pos);
            SyncDragToClients(netId, pos, senderId);
            UpdateMagPos(netId, pos);
        });

        NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler("ClientDrop", (senderId, reader) => {
            if (currentPlayer == (int)senderId && !isDropping) {
                reader.ReadValueSafe(out ulong netId);
                reader.ReadValueSafe(out Vector3 targetPos);
                var mag = allMagnets.FirstOrDefault(x => x != null && x.GetComponent<NetworkObject>() != null && x.GetComponent<NetworkObject>().NetworkObjectId == netId);
                StartCoroutine(DropMagnetRoutine(targetPos, mag));
            }
        });
    }

    private void OnClientConnected(ulong clientId) {
        if (IsServer) {
            int count = NetworkManager.Singleton.ConnectedClientsIds.Count;
            if (matchmakingText) matchmakingText.text = $"{activePlayerCount} Kişilik Oda\nOyuncu Bekleniyor: {count}/{activePlayerCount}";
            
            if (count >= activePlayerCount) {
                NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
                Invoke("StartNetworkMatch", 0.8f);
            }
        }

        if (!IsServer && clientId == NetworkManager.Singleton.LocalClientId) {
            if (matchmakingText) matchmakingText.text = "Odaya Girildi!\nDiğer oyuncular bekleniyor...";
            // Sıra değişikliğini ve zamanlayıcıyı server'dan al
            NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler("SyncTurn", (sender, reader) => {
                reader.ReadValueSafe(out int turn);
                reader.ReadValueSafe(out float tTimer);
                reader.ReadValueSafe(out float gTimer);
                int[] counts = new int[4];
                for(int i=0; i<4; i++) reader.ReadValueSafe(out counts[i]);
                for(int i=0; i<4; i++) networkScores[i] = counts[i];
                for(int i=0; i<4; i++) reader.ReadValueSafe(out playerActiveStatus[i]);
                
                currentPlayer = turn;
                turnTimer = tTimer;
                globalTimer = gTimer;
                UpdateTurnUI();
                UpdateScoreUI();
            });

            NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler("GameStart", (sender, reader) => {
                reader.ReadValueSafe(out int playerCount);
                activePlayerCount = playerCount; // SAYIYI ANINDA EŞİTLE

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

                if (activePlayerCount == 2) magnetsPerPlayer = 20; 
                else if (activePlayerCount == 3) magnetsPerPlayer = 14; 
                else if (activePlayerCount == 4) magnetsPerPlayer = 10; 
                else magnetsPerPlayer = 20;

                UpdateBoard3D(); // Client sahasını şeklini sunucuya göre ayarla
                UpdateScoreUI(); 
                StartNetworkMatch_Client(); 
                RepositionAllStocks(); // Oyuncu sayısı netleştiği an tekrar diz
            });

            // Kümeleme senkronizasyonu
            NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler("SyncCluster", (sender, reader) => {
                reader.ReadValueSafe(out int clusterCount); // Kümedeki taş sayısı
                reader.ReadValueSafe(out int ownerIdx);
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
                
                if(isSoundOn && audioSource && clusterSound) audioSource.PlayOneShot(clusterSound);
            });

            NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler("SyncMags", (sender, reader) => {
                reader.ReadValueSafe(out int count);
                RefreshAllMagnetsList();
                for(int i=0; i<count; i++) {
                    reader.ReadValueSafe(out ulong netId);
                    reader.ReadValueSafe(out int oIdx);
                    var mag = allMagnets.FirstOrDefault(x => x != null && x.GetComponent<NetworkObject>() != null && x.GetComponent<NetworkObject>().NetworkObjectId == netId);
                    if (mag != null) {
                        mag.ownerIndex = oIdx;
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

            NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler("GameOver", (sender, reader) => {
                reader.ReadValueSafe(out int winnerIdx);
                int myIdx = GetMyPlayerIndex();
                if (winnerIdx == myIdx) {
                    ShowWinScreen("RAKİP OYUNDAN AYRILDI!\nTEBRİKLER, SİZ KAZANDINIZ!", GetPlayerColor(winnerIdx));
                } else {
                    ShowWinScreen("OYUN BİTTİ!\nKAZANAN: " + ((winnerIdx==0)?p1Name:(winnerIdx==1)?p2Name:(winnerIdx==2)?p3Name:p4Name), GetPlayerColor(winnerIdx));
                }
            });

            // Rakip ayrıldı bildirimi
            NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler("PlayerLeft", (sender, reader) => {
                reader.ReadValueSafe(out int winnerIdx);
                if (!isGameOver) {
                    isGameOver = true;
                    int myIdx = GetMyPlayerIndex();
                    if (winnerIdx == myIdx) {
                        ShowWinScreen("RAKİP OYUNDAN AYRILDI!\nTEBRİKLER, SİZ KAZANDINIZ!", GetPlayerColor(winnerIdx));
                    } else {
                        ShowWinScreen("RAKİP AYRILDI!", GetPlayerColor(winnerIdx));
                    }
                }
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
            var clients = NetworkManager.Singleton.ConnectedClientsIds;
            activePlayerCount = clients.Count;
            clientIdToPlayerIdx.Clear();
            for(int i=0; i<4; i++) playerActiveStatus[i] = (i < activePlayerCount);
            for(int i=0; i<activePlayerCount; i++) clientIdToPlayerIdx[clients[i]] = i;
        } else {
            for(int i=0; i<4; i++) playerActiveStatus[i] = (i < activePlayerCount);
        }

        if (activePlayerCount == 2) magnetsPerPlayer = 20; 
        else if (activePlayerCount == 3) magnetsPerPlayer = 14; 
        else if (activePlayerCount == 4) magnetsPerPlayer = 10; 
        else magnetsPerPlayer = 20;

        // Skor dizisini başlangıç değerleriyle doldur
        for(int i=0; i<4; i++) networkScores[i] = (i < activePlayerCount) ? magnetsPerPlayer : 0;

        UpdateBoard3D(); // Masa elips boyutlarını oyuncu sayısına göre yeniden oluştur

        isGameOver = false; globalTimer = 600f;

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

        SwitchState(GameState.Playing);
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
            }
            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessageToAll("SyncMags", writer);
        }
    }

    private void StartNetworkMatch_Client() {
        SwitchState(GameState.Playing);
        var oldMags = UnityEngine.Object.FindObjectsByType<Magnet>(FindObjectsInactive.Include);
        foreach(var m in oldMags) { if(!m.IsSpawned) Destroy(m.gameObject); }
        
        RefreshAllMagnetsList();
        foreach(var m in allMagnets) if(m) m.gameObject.SetActive(false);
        
        StartCoroutine(ForceRepositionRoutine(2.0f));
        UpdateCameraMode();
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

        isJoining = true; 
        isOnlineMode = true;
        SwitchState(GameState.Matchmaking);
        
        if (matchmakingText) matchmakingText.text = "Oda Bulundu!\nSahaya iniliyor...";

        var joinTask = RelayService.Instance.JoinAllocationAsync(code);
        yield return new WaitUntil(() => joinTask.IsCompleted);

        if (joinTask.IsFaulted) {
            if (matchmakingText) matchmakingText.text = "Bağlantı Başarısız!";
            isJoining = false; 
            yield return new WaitForSeconds(2);
            SwitchState(GameState.ModeSelect);
            yield break;
        }

        var allocation = joinTask.Result;
        var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
        var relayServerData = new RelayServerData(allocation, "udp");
        transport.SetRelayServerData(relayServerData);

        NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;
        NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnected;
        NetworkManager.Singleton.StartClient();
        isJoining = false; 
    }

    private void OnClientDisconnected(ulong clientId) {
        // Eğer manuel olarak çıkıyorsak veya oyun zaten bittiyse hiçbir şey yapma
        if (!isOnlineMode || isGameOver || isManuallyExiting) return;
        
        // Kendi kopma mesajımızı işlemeyelim
        if (NetworkManager.Singleton != null && clientId == NetworkManager.Singleton.LocalClientId) return;

        if (IsServer) {
            if (!clientIdToPlayerIdx.TryGetValue(clientId, out int leftIdx)) return;
            if (!playerActiveStatus[leftIdx]) return; 

            playerActiveStatus[leftIdx] = false;
            int activeCount = 0; int winnerIdx = 0;
            for(int i=0; i<4; i++) if(playerActiveStatus[i]) { activeCount++; winnerIdx = i; }

            if (activeCount <= 1) {
                isGameOver = true;
                if (winnerIdx == GetMyPlayerIndex()) {
                    ShowWinScreen("RAKİP OYUNDAN AYRILDI!\nTEBRİKLER, SİZ KAZANDINIZ!", GetPlayerColor(winnerIdx));
                } else {
                    // Bu senaryoda genellikle buraya düşmez ama güvenlik için
                    SwitchState(GameState.MainMenu);
                }
                
                using (var writer = new Unity.Netcode.FastBufferWriter(4, Unity.Collections.Allocator.Temp)) {
                    writer.WriteValueSafe(winnerIdx);
                    NetworkManager.Singleton.CustomMessagingManager.SendNamedMessageToAll("GameOver", writer);
                }
            } else {
                if (currentPlayer == leftIdx) NextTurn(); else SyncTurnToClients();
            }
        } else {
            // Client tarafında host koptuysa
            if (clientId == NetworkManager.ServerClientId) {
                isGameOver = true;
                ShowWinScreen("RAKİP OYUNDAN AYRILDI!\nTEBRİKLER, SİZ KAZANDINIZ!", GetPlayerColor(GetMyPlayerIndex()));
            }
        }
    }

    private void SyncTurnToClients() {
        if (!IsServer) return;
        RefreshAllMagnetsList();
        int[] counts = new int[4];
        for(int i=0; i<4; i++) {
            counts[i] = allMagnets.Count(x => x != null && x.ownerIndex == i && !x.isPlaced);
        }
        using (var writer = new Unity.Netcode.FastBufferWriter(64, Unity.Collections.Allocator.Temp)) {
            writer.WriteValueSafe(currentPlayer);
            writer.WriteValueSafe(turnTimer);
            writer.WriteValueSafe(globalTimer);
            for(int i=0; i<4; i++) writer.WriteValueSafe(counts[i]);
            for(int i=0; i<4; i++) writer.WriteValueSafe(playerActiveStatus[i]);
            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessageToAll("SyncTurn", writer);
        }
    }

    private void CreateCustomMatchPanel(Transform cv) {
        customMatchPanel = CreateSolidPanel(cv, "CustomMatch", BgColor);
        StartCoroutine(AnimateSpaceBackground(customMatchPanel.transform));
        CreateCorner(customMatchPanel.transform, new Vector2(0, 1), p2Color); CreateCorner(customMatchPanel.transform, new Vector2(1, 0), p1Color);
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

        string[] tNames = envThemes.Select(t => t.name).ToArray(); string[] bSizes = { "KÜÇÜK", "ORTA", "BÜYÜK" };
        string[] bShapes = { "ÇEMBER", "ELİPS", "KARE", "ÜÇGEN", "YILDIZ" }; string[] mCounts = { "12", "18", "20", "24" };

        CreateSettingRow("ORTAM TEMASI", tNames, new Vector2(0, 520), currentEnvThemeIndex, (idx) => { currentEnvThemeIndex = idx; UpdateTheme(); });
        CreateSettingRow("SAHA BOYUTU", bSizes, new Vector2(0, 350), (int)currentSize, (idx) => { currentSize = (BoardSize)idx; UpdateTheme(); });
        CreateSettingRow("SAHA ŞEKLİ", bShapes, new Vector2(0, 180), (int)currentShape, (idx) => { currentShape = (BoardShape)idx; UpdateTheme(); });
        int mmIdx = (magnetsPerPlayer == 12) ? 0 : (magnetsPerPlayer == 18 ? 1 : (magnetsPerPlayer == 20 ? 2 : 3));
        CreateSettingRow("BAŞLANGIÇ TAŞ", mCounts, new Vector2(0, 10), mmIdx, (idx) => { magnetsPerPlayer = (idx==0) ? 12 : (idx==1 ? 18 : (idx==2 ? 20 : 24)); UpdateTheme(); });
        CreateSettingRow("GÖRÜNÜM", new string[]{ "2D", "3D" }, new Vector2(0, -160), is3DMode ? 1 : 0, (idx) => { is3DMode = (idx == 1); UpdateTheme(); });

        GameObject playBtnCustom = CreateGlassButton(customMatchPanel.transform, isOnlineMode ? "🚀  RAKİP ARA" : "⚡  OYUNA BAŞLA", new Vector2(0, -420), () => {
           if (isOnlineMode) StartMatchmaking(); else { RefreshAllMagnetsList(); foreach(var m in allMagnets) if(m) Destroy(m.gameObject); allMagnets.Clear(); SpawnMagnets(); CheckWin(); RepositionAllStocks(); StartCoinFlip(); }
        }, 800, 130, 42);
        playBtnCustom.GetComponent<Image>().color = p1Color;
        CreateGlassButton(customMatchPanel.transform, "←  GERİ DÖN", new Vector2(0, -600), () => SwitchState(GameState.ModeSelect), 450, 100, 32);
    }

    private void CreateRulesPanel(Transform cv) {
        rulesPanel = CreateSolidPanel(cv, "Rules", new Color(0.02f, 0.02f, 0.05f));
        StartCoroutine(AnimateSpaceBackground(rulesPanel.transform));
        CreateCorner(rulesPanel.transform, new Vector2(0, 1), p2Color); CreateCorner(rulesPanel.transform, new Vector2(1, 0), p1Color);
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
        
        winPanel = CreateSolidPanel(cv, "Win", new Color(0, 0, 0, 0.95f)); StartCoroutine(AnimateSpaceBackground(winPanel.transform));
        winText = CreateElegantText(winPanel.transform, "KAZANDI!", new Vector2(0, 350), 120, p1Color, 1000, 250, true, true);
        
        GameObject restartBtn = CreateGlassButton(winPanel.transform, "YENİDEN OYNA", new Vector2(0, -50), () => { RestartMatch(); }, 550, 120, 36);
        restartBtn.GetComponent<Image>().color = p1Color;
        GameObject mBack = CreateGlassButton(winPanel.transform, "ANA MENÜYE DÖN", new Vector2(0, -230), () => { 
            if (isOnlineMode && NetworkManager.Singleton != null) NetworkManager.Singleton.Shutdown();
            StopAllCoroutines(); 
            SwitchState(GameState.MainMenu); 
        }, 550, 110, 32);
        
        winPanel.SetActive(false);
    } 

    private void RestartMatch() {
        if (isOnlineMode && NetworkManager.Singleton != null) {
            NetworkManager.Singleton.Shutdown();
            StartMatchmaking(); // Yeni oda ara/kur
            return;
        }
        StopAllCoroutines();
        isGameOver = false; globalTimer = 300f; turnTimer = 20f;
        
        RefreshAllMagnetsList();
        foreach(var m in allMagnets) if(m) Destroy(m.gameObject); 
        allMagnets.Clear(); 
        
        UpdateFieldVisuals(); UpdateBoard3D(); UpdateBackgroundVisuals();
        
        if(winPanel) winPanel.SetActive(false);
        
        SpawnMagnets(); CheckWin(); RepositionAllStocks(); StartCoinFlip(); 
    }

    private void CreateGameplayUI(Transform cv) {
        // === TEK BİR ÜST BAR (Tüm skorlar, süre, sıra, buton) ===
        GameObject topBar = CreateSolidPanel(cv, "TopUIBar", new Color(0.04f, 0.04f, 0.06f, 0.95f)); 
        RectTransform tbRT = topBar.GetComponent<RectTransform>();
        tbRT.anchorMin = new Vector2(0, 1); tbRT.anchorMax = new Vector2(1, 1); tbRT.pivot = new Vector2(0.5f, 1);
        tbRT.anchoredPosition = new Vector2(0, 0); tbRT.sizeDelta = new Vector2(0, 130); // 100'den 130'a çıkarıldı (Daha geniş bar)

        // --- SKORLAR (Sol Tarafa Hizalı, Sıkışık Düzen) ---
        p1CountText = CreateElegantText(topBar.transform, "24", new Vector2(40, 0), 55, p1Color, 80, 60, true, false, TextAnchor.MiddleLeft);
        CreateElegantText(topBar.transform, "TUR", new Vector2(40, -45), 20, p1Color, 80, 40, true, false, TextAnchor.MiddleLeft);

        p2CountText = CreateElegantText(topBar.transform, "24", new Vector2(120, 0), 55, p2Color, 80, 60, true, false, TextAnchor.MiddleLeft);
        CreateElegantText(topBar.transform, "MAV", new Vector2(120, -45), 20, p2Color, 80, 40, true, false, TextAnchor.MiddleLeft);
        
        p3CountText = CreateElegantText(topBar.transform, "14", new Vector2(200, 0), 55, p3Color, 80, 60, true, false, TextAnchor.MiddleLeft);
        CreateElegantText(topBar.transform, "KIR", new Vector2(200, -45), 20, p3Color, 80, 40, true, false, TextAnchor.MiddleLeft);
        if (activePlayerCount < 3) { p3CountText.gameObject.SetActive(false); p3CountText.transform.parent.GetChild(5).gameObject.SetActive(false); }
        
        p4CountText = CreateElegantText(topBar.transform, "9", new Vector2(280, 0), 55, p4Color, 80, 60, true, false, TextAnchor.MiddleLeft);
        CreateElegantText(topBar.transform, "YEŞ", new Vector2(280, -45), 20, p4Color, 80, 40, true, false, TextAnchor.MiddleLeft);
        if (activePlayerCount < 4) { p4CountText.gameObject.SetActive(false); p4CountText.transform.parent.GetChild(7).gameObject.SetActive(false); }

        // --- SÜRE VE SIRA ---
        // Süre tam ortada
        globalTimerText = CreateElegantText(topBar.transform, "10:00", new Vector2(0, 0), 45, new Color(0.8f, 0.8f, 0.8f), 150, 60, true, false, TextAnchor.MiddleCenter);
        
        // Sıra metni (Sağ tarafta)
        siradaLbl = CreateElegantText(topBar.transform, "TURUNCU SIRASI", new Vector2(-80, 0), 38, p1Color, 300, 60, true, false, TextAnchor.MiddleRight);

        // --- ÇIKIŞ BUTONU (En Sağda) ---
        GameObject exitBtn = new GameObject("ExitButton");
        exitBtn.transform.SetParent(topBar.transform, false);
        RectTransform exitRT = exitBtn.AddComponent<RectTransform>();
        exitRT.anchorMin = exitRT.anchorMax = new Vector2(1, 0.5f); exitRT.pivot = new Vector2(1, 0.5f);
        exitRT.anchoredPosition = new Vector2(-25, 0); exitRT.sizeDelta = new Vector2(50, 50);
        Image eImg = exitBtn.AddComponent<Image>(); eImg.color = new Color(0.8f, 0.1f, 0.1f);
        Button eBtn = exitBtn.AddComponent<Button>(); eBtn.onClick.AddListener(() => { 
            isManuallyExiting = true; // Win screen gelmesini engelle
            if (isOnlineMode && NetworkManager.Singleton != null) {
                NetworkManager.Singleton.Shutdown();
            }
            SwitchState(GameState.MainMenu); 
        });
        CreateElegantText(exitBtn.transform, "X", Vector2.zero, 32, Color.white, 50, 50, true);

        // ALTTAN SIRA/SÜRE ŞERİDİ (Zamanlayıcı olarak küçülür)
        bStrip = CreateSolidPanel(cv, "BottomStrip", p1Color);
        RectTransform bsRT = bStrip.GetComponent<RectTransform>();
        bsRT.anchorMin = new Vector2(0, 0); bsRT.anchorMax = new Vector2(1, 0); bsRT.pivot = new Vector2(0, 0);
        bsRT.anchoredPosition = Vector2.zero; bsRT.sizeDelta = new Vector2(0, 10); 

        // Eski yan çıkış butonunu kaldır
        quitMatchButton = null;

        gameplayUIElements.Add(topBar); 
        gameplayUIElements.Add(exitBtn);
        gameplayUIElements.Add(bStrip);
    }

    private GameObject CreateSolidPanel(Transform p, string n, Color c) {
        GameObject go = new GameObject(n); go.transform.SetParent(p); Image img = go.AddComponent<Image>(); img.color = c;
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

    private GameObject CreateGlassButton(Transform p, string txt, Vector2 pos, UnityEngine.Events.UnityAction act, float w=600, float h=140, int f=55) {
        GameObject go = new GameObject("Btn"); go.transform.SetParent(p); Image img = go.AddComponent<Image>(); img.sprite = GetRoundedSprite(); img.type = Image.Type.Sliced; img.color = new Color(1,1,1,0.08f);
        RectTransform rt = go.GetComponent<RectTransform>(); rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(w, h);
        Outline ol = go.AddComponent<Outline>(); ol.effectColor = new Color(1,1,1,0.06f); ol.effectDistance = new Vector2(2,2);
        CreateElegantText(go.transform, txt, Vector2.zero, f, TextColor, w, h);
        Button b = go.AddComponent<Button>(); b.onClick.AddListener(() => { if (isSoundOn && audioSource && clickSound) audioSource.PlayOneShot(clickSound, 0.4f); if (act != null) act.Invoke(); });
        customButtons[rt] = act; return go;
    }

    public int eggClicks = 0;
    private void StartCoinFlip() { 
        currentPlayer = Random.Range(0, activePlayerCount); eggClicks = 0; isHoldingEgg = false; SwitchState(GameState.CoinFlip);
        GameObject cv = GameObject.Find("Canvas"); if (cv) SetupEggScreenUI(cv.transform);
        StartCoroutine(EggCrackRoutine());
    }

    private IEnumerator EggCrackRoutine() {
        if (Camera.main != null) { Camera.main.orthographic = false; Camera.main.fieldOfView = 30f; Camera.main.transform.position = new Vector3(0, 7f, -14f); Camera.main.transform.rotation = Quaternion.Euler(20f, 0, 0); }
        if(isSoundOn && audioSource) audioSource.PlayOneShot(GenerateLetsPlay());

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
        Destroy(burst); Destroy(mRev); SwitchState(GameState.Playing);
    }

    private AudioClip GenerateLetsPlay() {
        int sr = 44100; int len = (int)(sr * 1.5f); float[] d = new float[len];
        for (int i = 0; i < len; i++) {
            float t = (float)i / sr; float carrierFreq = 0; float modFreq = 0; float env = 0;
            if (t < 0.22f) { carrierFreq = 160f; modFreq = 320f; env = Mathf.Sin((t / 0.22f) * Mathf.PI); } 
            else if (t < 0.35f) { d[i] = (UnityEngine.Random.value - 0.5f) * 0.15f * Mathf.Sin(((t-0.22f)/0.13f) * Mathf.PI); continue; } 
            else if (t > 0.45f && t < 0.9f) { float pt = (t - 0.45f) / 0.45f; carrierFreq = Mathf.Lerp(140f, 300f, pt); modFreq = carrierFreq * 1.5f; env = Mathf.Sin(pt * Mathf.PI); } 
            else { continue; }
            float val = Mathf.Sin(2f * Mathf.PI * carrierFreq * t + 1.2f * Mathf.Sin(2f * Mathf.PI * modFreq * t)); d[i] = val * env * 0.35f;
        }
        AudioClip c = AudioClip.Create("LetsPlay", len, 1, sr, false); c.SetData(d, 0); return c;
    }

    private AudioClip GenerateWinSound() {
        int sr = 44100; int len = (int)(sr * 1.5f); float[] d = new float[len]; float[] seq = { 523.25f, 659.25f, 783.99f, 1046.50f }; 
        for (int i = 0; i < len; i++) {
            float t = (float)i / sr; int noteIdx = Mathf.Clamp((int)(t * 8f), 0, seq.Length - 1); float f = seq[noteIdx];
            float v = Mathf.Sin(2f * Mathf.PI * f * t) + Mathf.Sign(Mathf.Sin(2f * Mathf.PI * f * t)) * 0.15f;
            d[i] = v * 0.3f * Mathf.Exp(-(t - noteIdx*0.125f) * 10f); 
            if (noteIdx == seq.Length - 1) d[i] = v * 0.3f * Mathf.Exp(-(t - noteIdx*0.125f) * 2f); 
            d[i] = Mathf.Clamp(d[i], -0.3f, 0.3f);
        }
        AudioClip c = AudioClip.Create("WinFanfare", len, 1, sr, false); c.SetData(d, 0); return c;
    }

    private AudioClip GenerateEggCrackSound() {
        int sr = 44100; int len = sr / 3; float[] d = new float[len];
        for (int i = 0; i < len; i++) { float t = (float)i / sr; float noise = (UnityEngine.Random.value * 2f - 1f) * 0.4f; d[i] = noise * Mathf.Exp(-t * 25f); }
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
        if(stardustParent != null) {
            Color dustCol = envThemes[currentEnvThemeIndex].lineCol;
            foreach(Transform t in stardustParent.transform) { Material m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); m.SetColor("_BaseColor", dustCol * (t.name == "Stardust" ? 0.6f : 0.35f)); if(t.name == "DigitalShard") { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", dustCol * 0.8f); } t.GetComponent<MeshRenderer>().material = m; }
        }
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