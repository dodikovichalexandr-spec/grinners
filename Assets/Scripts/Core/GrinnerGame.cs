// ============================================================================
// GRINNERS — ядро игры: бутстрап, состояния, камера, игровой цикл.
// Сцена Main.unity содержит единственный объект GRINNERS с этим скриптом.
// Весь мир, персонажи и UI строятся кодом (runtime-build), поэтому проект
// не зависит от вручную расставленных объектов в сценах.
// ============================================================================
using System;
using System.Collections;
using UnityEngine;
using static UnityEngine.Object;
using Grinner.UI;
using Grinner.Character;
using Grinner.World;
using Grinner.Net;

namespace Grinner
{
    public enum AppState { Boot, Menu, Loading, InGame }

    public class RoomSetup
    {
        public bool AsHost;
        public string RoomName = "Комната";
        public string HostNick = "";
        public string MapId = "backrooms";
        public string ModeId = "free";
        public bool IsPrivate = false;
        public string JoinCode = "";
        public string HostIP = "";
        public int Port = 7778;
    }

    public class GrinnerGame : MonoBehaviour
    {
        public static GrinnerGame I { get; private set; }

        public AppState State { get; private set; } = AppState.Boot;
        public bool IsOnline => NetManager.IsActive;

        public Transform WorldRoot;
        public Transform PlayerRoot;
        public Transform UiRoot;
        public Transform VfxRoot;

        public Camera Cam;
        public PlayerCamera PlayerCam;
        public TouchInputManager Input;
        public HUD Hud;
        public MainMenuUI Menu;
        public MapLoader Loader;
        public ModeManager.Modes ModeSystem;
        public PlayerController LocalPlayer;
        public GrinnerAvatar PreviewAvatar;

        public static PlayerProfile Profile => SaveSystem.Profile;

        float playtimeTick;
        float autoSaveTick;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoCreate()
        {
            if (I == null)
            {
                var go = new GameObject("GRINNERS");
                go.AddComponent<GrinnerGame>();
            }
        }

        void Awake()
        {
            if (I != null && I != this) { Destroy(gameObject); return; }
            I = this;
            DontDestroyOnLoad(gameObject);

            // --- физика ---
            Time.fixedDeltaTime = 0.02f;
            Physics.gravity = new Vector3(0, -9.81f, 0);
            Physics.defaultContactOffset = 0.02f;

            // --- корни сцены ---
            WorldRoot = new GameObject("WorldRoot").transform;
            PlayerRoot = new GameObject("PlayerRoot").transform;
            VfxRoot = new GameObject("VfxRoot").transform;
            WorldRoot.SetParent(transform);
            PlayerRoot.SetParent(transform);
            VfxRoot.SetParent(transform);

            var uiGo = new GameObject("UIRoot");
            uiGo.transform.SetParent(transform);
            UiRoot = uiGo.transform;

            // --- менеджер корутин ---
            var runnerGo = new GameObject("CoroutineRunner");
            runnerGo.AddComponent<CoroutineRunner>();

            // --- камера ---
            if (Cam == null)
            {
                var camGo = GameObject.FindGameObjectWithTag("MainCamera");
                Cam = camGo != null ? camGo.GetComponent<Camera>() : Camera.main;
                if (Cam == null && camGo == null)
                {
                    var c = new GameObject("Main Camera");
                    c.tag = "MainCamera";
                    Cam = c.AddComponent<Camera>();
                    c.AddComponent<AudioListener>();
                    Cam.transform.position = new Vector3(0, 1.4f, -3.6f);
                    Cam.backgroundColor = new Color(0.07f, 0.07f, 0.12f);
                    Cam.nearClipPlane = 0.1f;
                    Cam.farClipPlane = 800f;
                    Cam.allowMSAA = true;
                }
            }
            PlayerCam = Cam.GetComponent<PlayerCamera>();
            if (PlayerCam == null) PlayerCam = Cam.gameObject.AddComponent<PlayerCamera>();

            // --- системы ---
            gameObject.AddComponent<AudioManager>();
            gameObject.AddComponent<Progression>();
            Input = gameObject.AddComponent<TouchInputManager>();
            Loader = gameObject.AddComponent<MapLoader>();
            ModeSystem = gameObject.AddComponent<ModeManager.Modes>();

            SaveSystem.Load();
            ApplySettings();
        }

        void Start()
        {
            StartCoroutine(BootRoutine());
        }

        IEnumerator BootRoutine()
        {
            yield return null; // дать URP/рендеру инициализироваться
            ShowMenu();
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (State == AppState.InGame || State == AppState.Menu)
            {
                if (Profile != null && !string.IsNullOrEmpty(Profile.nick))
                {
                    Profile.playSeconds += dt;
                    playtimeTick += dt;
                    if (playtimeTick >= 5f)
                    {
                        playtimeTick = 0;
                        Progression.I?.TickPlaytime(5f);
                    }
                }
            }

            autoSaveTick += dt;
            if (autoSaveTick > 30f)
            {
                autoSaveTick = 0;
                SaveSystem.Save();
            }

            NetManager.I?.Tick(dt);
        }

        void OnApplicationPause(bool paused) { if (paused) SaveSystem.Save(); }
        void OnApplicationQuit() { SaveSystem.Save(); }

        // ------------------------------------------------------------------
        // Настройки (графика/FPS/звук) из профиля
        // ------------------------------------------------------------------
        public void ApplySettings()
        {
            if (Profile == null) return;
            var s = Profile.settings;
            QualitySettings.SetQualityLevel(Mathf.Clamp(s.qualityIndex, 0, QualitySettings.names.Length - 1), true);
            Application.targetFrameRate = s.fpsCap <= 0 ? -1 : s.fpsCap;
            QualitySettings.vSyncCount = 0;
            AudioManager.I?.SetVolumes(s.masterVol, s.musicVol, s.sfxVol);
            if (Hud != null) Hud.ApplySettings();
        }

        // ------------------------------------------------------------------
        // МЕНЮ
        // ------------------------------------------------------------------
        public void ShowMenu()
        {
            State = AppState.Menu;
            DespawnLocalPlayer();
            Loader.Unload();
            NetManager.I?.StopInstance();
            PlayerNetSync.ClearAll();
            ModeSystem.StopMode();
            if (Hud != null) Hud.Hide();
            SpawnPreviewAvatar();
            if (Menu == null)
            {
                var go = new GameObject("MainMenu");
                go.transform.SetParent(UiRoot);
                Menu = go.AddComponent<MainMenuUI>();
            }
            Menu.Show();
            if (PlayerCam != null) PlayerCam.SetMenuMode(true);
            AudioManager.I?.PlayMusic("mus_menu");
            RenderSettings.fog = false;
            Cam.clearFlags = CameraClearFlags.SolidColor;
            Cam.backgroundColor = new Color(0.05f, 0.05f, 0.10f);
        }

        void SpawnPreviewAvatar()
        {
            if (PreviewAvatar != null) return;
            var root = new GameObject("PreviewRig");
            root.transform.SetParent(WorldRoot);
            // подиум
            var ped = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ped.name = "Pedestal";
            ped.transform.SetParent(root.transform);
            ped.transform.localScale = new Vector3(1.4f, 0.08f, 1.4f);
            ped.transform.localPosition = new Vector3(0, -0.08f, 0);
            Destroy(ped.GetComponent<Collider>());
            ped.GetComponent<Renderer>().sharedMaterial = Util.GetMat("podium", new Color(0.16f, 0.17f, 0.24f), null, null, new Color(0.2f, 0.3f, 0.6f), 0.2f, 0.7f);
            // фон-сфера
            var sky = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sky.name = "MenuSky";
            sky.transform.SetParent(root.transform);
            sky.transform.localScale = Vector3.one * 60f;
            Destroy(sky.GetComponent<Collider>());
            sky.GetComponent<Renderer>().sharedMaterial = Util.GetMat("menuSky", new Color(0.09f, 0.09f, 0.16f), null, null, new Color(0.05f, 0.05f, 0.12f), 0f, 1f);
            sky.layer = 0;

            var avGo = new GameObject("PreviewAvatar");
            avGo.transform.SetParent(root.transform);
            PreviewAvatar = GrinnerAvatar.Spawn(Profile != null ? Profile.nick : "Гость", false, avGo.transform);
            PreviewAvatar.transform.localPosition = new Vector3(0, 0.02f, 0);
            if (Profile != null) PreviewAvatar.ApplyAppearance(Profile);

            var l1 = new GameObject("RimLight").AddComponent<Light>();
            l1.transform.SetParent(root.transform);
            l1.type = LightType.Directional;
            l1.intensity = 1.6f;
            l1.color = new Color(0.75f, 0.82f, 1f);
            l1.transform.rotation = Quaternion.Euler(35, 145, 0);
            var l2 = new GameObject("KeyLight").AddComponent<Light>();
            l2.transform.SetParent(root.transform);
            l2.type = LightType.Point;
            l2.range = 12f;
            l2.intensity = 2.2f;
            l2.color = Color.white;
            l2.transform.localPosition = new Vector3(1.6f, 2.2f, -2f);
        }

        void DestroyPreview()
        {
            if (PreviewAvatar != null) { Destroy(PreviewAvatar.gameObject); PreviewAvatar = null; }
            var rig = WorldRoot != null ? WorldRoot.Find("PreviewRig") : null;
            if (rig != null) Destroy(rig.gameObject);
        }

        // ------------------------------------------------------------------
        // ИГРА
        // ------------------------------------------------------------------
        public void StartGame(MapDef map, string modeId, bool online, RoomSetup setup = null)
        {
            if (State == AppState.Loading) return;
            pendingModeId = modeId;
            pendingOnline = online;
            pendingSetup = setup;
            State = AppState.Loading;
            DestroyPreview();
            if (Menu != null) Menu.Hide();
            if (Hud != null) Hud.Hide();
            Loader.Load(map, modeId, online, OnMapReady);
        }

        string pendingModeId = "free";
        bool pendingOnline = false;
        RoomSetup pendingSetup = null;

        void OnMapReady(MapDef map)
        {
            SpawnLocalPlayer(map);
            State = AppState.InGame;
            if (Hud == null)
            {
                var go = new GameObject("HUD");
                go.transform.SetParent(UiRoot);
                Hud = go.AddComponent<HUD>();
            }
            Hud.Show();
            if (PlayerCam != null) PlayerCam.SetMenuMode(false);
            AudioManager.I?.PlayMusic(map.music);
            Progression.I?.OnMapVisited(map.id);
            ModeSystem.Start(map, pendingModeId, pendingOnline, pendingSetup);
        }

        void SpawnLocalPlayer(MapDef map)
        {
            DespawnLocalPlayer();
            var go = new GameObject("LocalPlayer");
            go.transform.SetParent(PlayerRoot);
            go.layer = 8; // игровой слой локальных игроков
            var av = GrinnerAvatar.Spawn(Profile != null ? Profile.nick : "Игрок", true, go.transform);
            SetLayerRecursive(go, 8);
            var pc = go.AddComponent<PlayerController>();
            pc.Init(av);
            LocalPlayer = pc;
            Vector3 spawn = map.spawnPoint;
            go.transform.position = spawn + Vector3.up * 0.6f;
            if (PlayerCam != null) PlayerCam.Target = av.Root;
            // онлайн: подключение/хостинг (setup может быть null — NetManager
            // уже активен из панели комнат, ему достаточно привязать синк)
            if (pendingOnline)
            {
                var s = pendingSetup ?? new RoomSetup { AsHost = false, MapId = map.id, ModeId = pendingModeId };
                s.MapId = map.id;
                s.ModeId = pendingModeId;
                s.HostNick = Profile != null ? Profile.nick : "Host";
                NetManager.I?.Start(s);
            }
        }

        static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform t in go.transform) SetLayerRecursive(t.gameObject, layer);
        }

        void DespawnLocalPlayer()
        {
            if (LocalPlayer != null) { Destroy(LocalPlayer.gameObject); LocalPlayer = null; }
            else
            {
                foreach (Transform t in PlayerRoot) Destroy(t.gameObject);
            }
            if (PlayerCam != null) PlayerCam.Target = null;
        }

        public void ReturnToMenu()
        {
            SaveSystem.Save();
            ShowMenu();
        }

        public static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
