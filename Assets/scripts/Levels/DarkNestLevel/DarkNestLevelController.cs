using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using Yanki.Core;
using Yanki.Enemies;
using Yanki.Player;

namespace Yanki.Levels.DarkNestLevel
{
    public enum LevelState
    {
        Title,
        Playing,
        FallingTransition,
        CodeEntry,
        Paused,
        Victory,
        Defeat
    }

    /// <summary>
    /// Controller for the single dark echolocation level ("Baykuşun Yuvası").
    /// Connects the black arena, sonar dot system, temporary human player, owl enemy, treasures, audio, and UI.
    /// </summary>
    public class DarkNestLevelController : MonoBehaviour
    {
        public static DarkNestLevelController Instance { get; private set; }

        [Header("Level Rules")]
        public int requiredTreasures = 5;

        [Header("Optional Pre-Assigned Materials")]
        public Material blackOccluderMaterial;
        public Material sonarDotMaterial;
        public Material waveRingMaterial;

        public LevelState State { get; private set; } = LevelState.Title;

        private Camera _mainCam;
        private SonarDotSystem _sonar;
        private DarkForestMapBuilder _forest;
        private Light _forestMoonLight;
        private DarkNestMapBuilder _map;
        private BellTowerMapBuilder _tower;
        private OceanLevelMapBuilder _ocean;
        private PlayerController _player;
        private OwlEnemy _owl;
        private WhaleEnemy _whale;
        private DarkNestAudioSynth _audio;
        private DarkNestUI _ui;

        private const string PrefMouseSens = "Yanki_MouseSens";
        private const string PrefMuted = "Yanki_Muted";
        private const string PrefBestTime = "Yanki_BestTime";
        private const string PrefUnlockedChapter = "Yanki_UnlockedChapter_v2";

        [Header("Test")]
        [Tooltip("Test icin tum bolumleri acik tutar. Yayinda kapali kalmali: bolumler sirayla acilir.")]
        public bool unlockAllChapters = false;

        private int _unlockedChapter = 1;

        private int _currentChapter = 1;
        private float _forestBeaconTimer;
        private bool _forestOwlShadowTriggered;
        private float _forestOwlShadowTimer;
        private bool _practiceCornerEntered;
        private bool _practiceUsedF;
        private bool _practiceUsedQ;
        private float _practiceMarkerTimer;
        private readonly List<bool> _practiceTargetHit = new List<bool>();
        private float _practiceSprayCooldown;
        private bool _duelActive;
        private int _duelDefeats;
        private int _sprayTutorialStep;
        private bool _sprayTutorialRepelled;
        private float _sprayTutorialTimer;
        private int _brokenSealsCount;
        private float _towerBellTimer;
        private bool _oceanUnderwater;
        private Vector3 _diveDropPosition;
        private Coroutine _transitionRoutine;

        private int _stolenCount;
        private bool _exitUnlocked;
        private bool _part1TreasureGrabbed;
        private string _enteredCode = "";
        private float _elapsed;
        private float _titleDemoTimer = 0.25f;
        private float _menuEchoCooldown;
        private float _bestTime = -1f;
        private bool _isNewRecord;
        private bool _initialized;

        public float MouseSensitivity => _player != null ? _player.mouseSensitivity : PlayerPrefs.GetFloat(PrefMouseSens, 0.16f);
        public bool IsMuted => _audio != null && _audio.IsMuted;
        public float BestTime => _bestTime;
        public bool IsNewRecord => _isNewRecord;
        public int UnlockedChapter => _unlockedChapter;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrap()
        {
            if (FindAnyObjectByType<DarkNestLevelController>() != null)
                return;

            var go = new GameObject("DarkNestLevelController");
            var ctrl = go.AddComponent<DarkNestLevelController>();
            ctrl.SetupLevel();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            if (!_initialized) SetupLevel();
        }

        public void SetupLevel()
        {
            if (_initialized) return;
            _initialized = true;

            ConfigurePitchBlackEnvironment();
            EnsureMaterials();

            // Audio
            var audioGo = new GameObject("DarkNestAudioSynth");
            audioGo.transform.SetParent(transform, false);
            _audio = audioGo.AddComponent<DarkNestAudioSynth>();
            _audio.Initialize();
            if (PlayerPrefs.GetInt(PrefMuted, 0) == 1 && !_audio.IsMuted)
                _audio.ToggleMute();

            _bestTime = PlayerPrefs.GetFloat(PrefBestTime, -1f);
            _unlockedChapter = unlockAllChapters
                ? 4
                : Mathf.Clamp(PlayerPrefs.GetInt(PrefUnlockedChapter, 1), 1, 4);

            // Sonar Point Cloud System
            var sonarGo = new GameObject("SonarDotSystem");
            sonarGo.transform.SetParent(transform, false);
            _sonar = sonarGo.AddComponent<SonarDotSystem>();
            _sonar.Initialize(sonarDotMaterial, waveRingMaterial);

            // Chapter 1: Lit Forest Map (isolated offset) + Moon Light (disabled in Castle!)
            var forestGo = new GameObject("DarkForestMap");
            forestGo.transform.SetParent(transform, false);
            _forest = forestGo.AddComponent<DarkForestMapBuilder>();
            _forest.Build();

            var moonGo = new GameObject("ForestMoonLight");
            moonGo.transform.SetParent(transform, false);
            moonGo.transform.rotation = Quaternion.Euler(42f, -28f, 0f);
            _forestMoonLight = moonGo.AddComponent<Light>();
            _forestMoonLight.type = LightType.Directional;
            _forestMoonLight.color = new Color(0.72f, 0.82f, 0.98f, 1f);
            _forestMoonLight.intensity = 1.05f;
            _forestMoonLight.shadows = LightShadows.Soft;
            _forestMoonLight.enabled = false;

            // Chapter 2: Pitch-Black Prince Owl's Castle Map
            var mapGo = new GameObject("DarkNestMap");
            mapGo.transform.SetParent(transform, false);
            _map = mapGo.AddComponent<DarkNestMapBuilder>();
            _map.Build(blackOccluderMaterial, waveRingMaterial);

            // Chapter 3: Pitch-Black Bell Tower Map (isolated offset)
            var towerGo = new GameObject("BellTowerMap");
            towerGo.transform.SetParent(transform, false);
            _tower = towerGo.AddComponent<BellTowerMapBuilder>();
            _tower.Build(blackOccluderMaterial, waveRingMaterial);

            // Chapter 4: Moonlit Realistic Ocean Map (isolated offset)
            var oceanGo = new GameObject("OceanLevelMap");
            oceanGo.transform.SetParent(transform, false);
            _ocean = oceanGo.AddComponent<OceanLevelMapBuilder>();
            _ocean.Build();

            // Owl Enemy (Prince Owl of the castle)
            var owlGo = new GameObject("OwlEnemy");
            owlGo.transform.SetParent(transform, false);
            _owl = owlGo.AddComponent<OwlEnemy>();
            _owl.SetCastleBounds(_map.CastleInteriorBounds);
            _owl.Initialize(_map.OwlHomePosition, _map.OwlPatrolWaypoints, blackOccluderMaterial);
            _owl.OnOwlAlerted += () => _audio.PlayOwlAlert();
            _owl.OnOwlScreechRetreat += () =>
            {
                _audio.PlayOwlRetreatScreech();
                _ui?.ShowToast("Prens Baykuş uzaklaştırıldı! (12 sn)", new Color(0.45f, 1.0f, 0.88f, 1f), 2.4f);
            };
            _owl.OnOwlRespawned += () =>
            {
                _audio.PlayOwlAlert();
                _ui?.ShowToast("Prens Baykuş yeniden doğdu!", new Color(1.0f, 0.34f, 0.28f, 1f), 1.8f);
            };

            // Whale Enemy (Chapter 4 underwater chaser)
            var whaleGo = new GameObject("WhaleEnemy");
            whaleGo.transform.SetParent(transform, false);
            _whale = whaleGo.AddComponent<WhaleEnemy>();
            _whale.Initialize();
            _whale.SetArenaBounds(_ocean.OceanArenaBounds);
            _whale.OnWhaleBite += () =>
            {
                _audio.PlayDamage();
                _ui?.FlashDamage();
                _ui?.ShowToast("Balina çarptı! Denizaltıya yüz!", new Color(1.0f, 0.28f, 0.24f, 1f), 1.6f);
            };

            // Temporary Human Player
            var playerGo = new GameObject("PlayerCharacter");
            playerGo.transform.SetParent(transform, false);
            _player = playerGo.AddComponent<PlayerController>();
            _player.Initialize(_mainCam, blackOccluderMaterial, waveRingMaterial);
            _player.SetOwlReference(_owl);
            _player.PlaceAt(_map.PlayerSpawnPosition, _map.PlayerSpawnYaw);
            _player.mouseSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(PrefMouseSens, 0.16f), 0.06f, 0.40f);
            _player.SetControlEnabled(false);
            _player.SetSprayVisible(false);

            _player.OnShoutEmitted += r => _audio.PlayHumanShout(r);
            _player.OnFootstep += sprint =>
            {
                if (_currentChapter == 1 && State == LevelState.Playing)
                    _audio.PlayGrassStep(sprint);
            };
            _player.OnOwlRepelled += () => _sprayTutorialRepelled = true;
            _player.OnWideBurstEmitted += r => _audio.PlayWideShout(r);
            _player.OnSprayStateChanged += spraying => _audio.SetSpraying(spraying);
            _player.OnDamaged += _ =>
            {
                if (_currentChapter == 4 && _oceanUnderwater) return;
                _audio.PlayDamage();
                _ui?.FlashDamage();
                _ui?.ShowToast("Baykuş saldırdı!", new Color(1.0f, 0.25f, 0.22f, 1f), 1.4f);
            };
            _player.OnDied += HandleDefeat;

            _owl.SetPlayerReference(_player);
            _owl.SetActive(false);
            _whale.SetPlayerReference(_player);
            _whale.SetActive(false);

            // UI
            var uiGo = new GameObject("DarkNestUI");
            uiGo.transform.SetParent(transform, false);
            _ui = uiGo.AddComponent<DarkNestUI>();
            _ui.Initialize(this);

            State = LevelState.Title;
            _ui.SetState(State);
            PositionTitleCamera(0f);
            _sonar.EmitCastleEntranceCloud(-13f, 3.8f);
        }

        private void PositionTitleCamera(float t)
        {
            if (_mainCam == null) return;
            float yaw = Mathf.Sin(t * 0.22f) * 8.5f;
            float pitch = -6.2f + Mathf.Sin(t * 0.18f) * 1.8f; // slight upward tilt framing the tall arched gate & towers
            _mainCam.transform.position = new Vector3(Mathf.Sin(t * 0.16f) * 0.65f, 3.1f, -35.2f);
            _mainCam.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        }

        private void ConfigurePitchBlackEnvironment()
        {
            _mainCam = Camera.main;
            if (_mainCam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                _mainCam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }

            _mainCam.clearFlags = CameraClearFlags.SolidColor;
            _mainCam.nearClipPlane = 0.08f;
            _mainCam.farClipPlane = 180f;
            _mainCam.allowHDR = true;

            ApplyCastlePitchBlackAtmosphere();
        }

        private void ApplyCastlePitchBlackAtmosphere()
        {
            if (_mainCam != null)
                _mainCam.backgroundColor = Color.black;

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.black;
            RenderSettings.ambientIntensity = 0f;
            RenderSettings.reflectionIntensity = 0f;
            RenderSettings.fog = false;

            Light[] lights = FindObjectsByType<Light>(FindObjectsInactive.Exclude);
            for (int i = 0; i < lights.Length; i++)
            {
                lights[i].enabled = false;
            }
        }

        private void ApplyForestAtmosphere()
        {
            if (_mainCam != null)
                _mainCam.backgroundColor = new Color(0.03f, 0.05f, 0.09f, 1f);

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.16f, 0.21f, 0.26f, 1f);
            RenderSettings.ambientIntensity = 1.0f;
            RenderSettings.reflectionIntensity = 0.25f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.03f, 0.05f, 0.08f, 1f);
            RenderSettings.fogDensity = 0.022f;

            Light[] lights = FindObjectsByType<Light>(FindObjectsInactive.Exclude);
            for (int i = 0; i < lights.Length; i++)
            {
                lights[i].enabled = (lights[i] == _forestMoonLight);
            }
            if (_forestMoonLight != null)
                _forestMoonLight.enabled = true;
        }

        private void ApplyOceanAtmosphere()
        {
            if (_mainCam != null)
                _mainCam.backgroundColor = new Color(0.02f, 0.045f, 0.095f, 1f);

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.14f, 0.20f, 0.28f, 1f);
            RenderSettings.ambientIntensity = 1.0f;
            RenderSettings.reflectionIntensity = 0.45f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.02f, 0.045f, 0.09f, 1f);
            RenderSettings.fogDensity = 0.011f;

            Light[] lights = FindObjectsByType<Light>(FindObjectsInactive.Exclude);
            for (int i = 0; i < lights.Length; i++)
            {
                bool isOceanLight = _ocean != null && lights[i].transform.IsChildOf(_ocean.transform);
                lights[i].enabled = (lights[i] == _forestMoonLight) || isOceanLight;
            }
            if (_forestMoonLight != null)
                _forestMoonLight.enabled = true;
        }

        private void ApplyUnderwaterAtmosphere()
        {
            if (_mainCam != null)
                _mainCam.backgroundColor = new Color(0.01f, 0.06f, 0.11f, 1f);

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.08f, 0.24f, 0.34f, 1f);
            RenderSettings.ambientIntensity = 1.0f;
            RenderSettings.reflectionIntensity = 0.2f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.015f, 0.09f, 0.16f, 1f);
            RenderSettings.fogDensity = 0.024f;

            Light[] lights = FindObjectsByType<Light>(FindObjectsInactive.Exclude);
            for (int i = 0; i < lights.Length; i++)
            {
                bool isOceanLight = _ocean != null && lights[i].transform.IsChildOf(_ocean.transform);
                bool isWhaleLight = _whale != null && lights[i].transform.IsChildOf(_whale.transform);
                lights[i].enabled = isOceanLight || isWhaleLight;
            }
            if (_forestMoonLight != null)
                _forestMoonLight.enabled = false;
        }

        private void EnsureMaterials()
        {
            if (blackOccluderMaterial == null)
            {
                Shader s = Shader.Find("BatEcho/BlackOccluder");
                if (s == null) s = Shader.Find("Universal Render Pipeline/Unlit");
                blackOccluderMaterial = new Material(s) { name = "Runtime_BlackOccluder" };
                blackOccluderMaterial.SetColor("_BaseColor", Color.black);
            }
            if (sonarDotMaterial == null)
            {
                Shader s = Shader.Find("BatEcho/SonarDot");
                if (s == null) s = Shader.Find("Universal Render Pipeline/Unlit");
                sonarDotMaterial = new Material(s) { name = "Runtime_SonarDot" };
            }
            if (waveRingMaterial == null)
            {
                Shader s = Shader.Find("BatEcho/WaveRing");
                if (s == null) s = Shader.Find("Universal Render Pipeline/Unlit");
                waveRingMaterial = new Material(s) { name = "Runtime_WaveRing" };
            }
        }

        public void StartLevel()
        {
            StartForestChapter();
        }

        public void StartForestChapter()
        {
            SetTimeScaleRunning();
            StopActiveTransition();
            _currentChapter = 1;
            _audio.SetOceanAmbience(false);
            ApplyForestAtmosphere();
            _sonar.ClearAllDots();
            _forest?.ResetForest();
            _forestBeaconTimer = 0.6f;
            _forestOwlShadowTriggered = false;
            _forestOwlShadowTimer = 0f;
            _practiceCornerEntered = false;
            _practiceUsedF = false;
            _practiceUsedQ = false;
            _practiceMarkerTimer = 0f;
            _practiceTargetHit.Clear();
            _practiceSprayCooldown = 0f;
            _duelActive = false;
            _duelDefeats = 0;
            _sprayTutorialStep = 0;
            _sprayTutorialRepelled = false;
            _sprayTutorialTimer = 0f;

            _stolenCount = 0;
            _exitUnlocked = false;
            _part1TreasureGrabbed = false;
            _enteredCode = "";
            _elapsed = 0f;
            _isNewRecord = false;

            _owl.ReconfigureArena(_map.OwlHomePosition, _map.OwlPatrolWaypoints, _map.CastleInteriorBounds);
            _owl.ResetOwl();
            _owl.SetActive(false);
            _player.PlaceAt(_forest.PlayerSpawnPosition, _forest.PlayerSpawnYaw);
            _player.EcholocationDotsEnabled = false;
            _player.SprayEnabled = false;
            _player.SetSprayVisible(false);
            _player.SetControlEnabled(true);

            State = LevelState.Playing;
            _ui.SetBlackFade(0f);
            _ui.SetChapterHudMode(true);
            _ui.SetSprayHudVisible(false);
            _ui.SetState(State);
        }

        /// <summary>
        /// Chapter 1 hands out the spray only inside the training areas (practice corner and duel
        /// arena); chapter 2 onwards keeps it for the whole level.
        /// </summary>
        private void SetSprayAvailable(bool available)
        {
            _player.SprayEnabled = available;
            _player.SetSprayVisible(available);
            _ui.SetSprayHudVisible(available);
        }

        /// <summary>
        /// Shared click feedback for every menu and HUD button, routed through the level synth so
        /// it obeys the mute toggle and the same output chain as the rest of the sound.
        /// </summary>
        public void PlayUiClick()
        {
            _audio?.PlayUiClick();
        }

        public void UnlockChapter(int chapter)
        {
            int clamped = Mathf.Clamp(chapter, 1, 4);
            if (clamped > _unlockedChapter)
            {
                _unlockedChapter = clamped;
                PlayerPrefs.SetInt(PrefUnlockedChapter, _unlockedChapter);
                PlayerPrefs.Save();
                _ui?.RefreshMenuData();
            }
        }

        public void StartUnlockedChapter(int chapter)
        {
            if (!unlockAllChapters && chapter > _unlockedChapter) return;
            if (chapter == 1) StartForestChapter();
            else if (chapter == 2) StartTowerChapter();
            else if (chapter == 3) StartCastleChapter();
            else if (chapter == 4) StartOceanChapter();
        }

        public void StartCastleChapter()
        {
            StartCastleChapterInternal(false);
        }

        private void StartCastleChapterInternal(bool fromTower)
        {
            SetTimeScaleRunning();
            if (!fromTower)
                StopActiveTransition();
            _currentChapter = 3;
            UnlockChapter(3);
            _audio.SetOceanAmbience(false);
            ApplyCastlePitchBlackAtmosphere();
            _sonar.ClearAllDots();
            for (int i = 0; i < _map.Treasures.Count; i++)
            {
                _map.Treasures[i].ResetTreasure();
            }
            _stolenCount = 0;
            _exitUnlocked = false;
            _part1TreasureGrabbed = false;
            _enteredCode = "";
            if (!fromTower) _elapsed = 0f;
            _isNewRecord = false;
            _map.ExitZone.SetUnlocked(false);
            _map.CodeGate?.ResetGate();
            _player.PlaceAt(_map.PlayerSpawnPosition, _map.PlayerSpawnYaw);
            _owl.ReconfigureArena(_map.OwlHomePosition, _map.OwlPatrolWaypoints, _map.CastleInteriorBounds);
            _owl.SetActive(false);
            _player.EcholocationDotsEnabled = true;
            _player.SprayEnabled = true;
            _player.SetSprayVisible(true);
            _player.SetControlEnabled(true);

            State = LevelState.Playing;
            _ui.SetInteractPromptText("[E] ŞİFRE KONSOLUNU AÇ");
            _ui.SetChapterHudMode(false);
            _ui.SetState(State);
            _player.TriggerWelcomeShout();

            if (fromTower)
            {
                _ui.ShowToast("Kulenin zirvesinden şatoya ulaştın! Hazineleri çal!", new Color(0.45f, 1.0f, 0.88f, 1f), 3.4f);
            }
            else
            {
                _ui.SetBlackFade(0f);
            }
        }

        public void StartTowerChapter()
        {
            StartTowerChapterInternal(false);
        }

        private void StartTowerChapterInternal(bool fromFall)
        {
            SetTimeScaleRunning();
            if (!fromFall)
                StopActiveTransition();
            _currentChapter = 2;
            UnlockChapter(2);
            _audio.SetOceanAmbience(false);
            ApplyCastlePitchBlackAtmosphere();
            _sonar.ClearAllDots();
            _tower?.ResetTower();
            _brokenSealsCount = 0;
            _towerBellTimer = 2.2f;
            _exitUnlocked = false;
            if (!fromFall) _elapsed = 0f;
            _isNewRecord = false;

            _player.PlaceAt(_tower.PlayerSpawnPosition, _tower.PlayerSpawnYaw);
            _owl.ReconfigureArena(_tower.OwlHomePosition, _tower.OwlPatrolWaypoints, _tower.TowerInteriorBounds);
            _owl.SetActive(true);
            _player.EcholocationDotsEnabled = true;
            _player.SprayEnabled = true;
            _player.SetSprayVisible(true);
            _player.SetControlEnabled(true);

            State = LevelState.Playing;
            _ui.SetInteractPromptText("[E] ZİNCİR MÜHRÜNÜ KIR");
            _ui.SetChapterHudMode(false);
            _ui.SetSprayHudVisible(true);
            _ui.SetTowerHudMode(0, _tower.Seals.Count);
            _ui.SetState(State);
            _player.TriggerWelcomeShout();

            if (fromFall)
                _ui.ShowToast("Karanlık bir çan kulesine düştün! F ile tara, sprey elinde!", new Color(0.45f, 1.0f, 0.88f, 1f), 3.6f);
            else
                _ui.SetBlackFade(0f);
        }

        public void StartOceanChapter()
        {
            StartOceanChapterInternal(false);
        }

        private void StartOceanChapterInternal(bool fromCastle)
        {
            SetTimeScaleRunning();
            if (!fromCastle)
                StopActiveTransition();
            _currentChapter = 4;
            UnlockChapter(4);
            _oceanUnderwater = false;
            _diveDropPosition = _ocean.PlayerSpawnPosition;
            _stolenCount = 0;
            _ocean?.ResetOcean();
            ApplyOceanAtmosphere();
            _sonar.ClearAllDots();
            _exitUnlocked = false;
            if (!fromCastle) _elapsed = 0f;
            _isNewRecord = false;

            _whale?.SetActive(false);
            _owl.SetActive(false);
            _player.SwimmingEnabled = false;
            _player.PlaceAt(_ocean.PlayerSpawnPosition, _ocean.PlayerSpawnYaw);
            _player.EcholocationDotsEnabled = false;
            _player.SprayEnabled = false;
            _player.SetSprayVisible(false);
            _player.SetControlEnabled(true);
            _audio.SetOceanAmbience(true);

            State = LevelState.Playing;
            _ui.SetInteractPromptText("");
            _ui.SetChapterHudMode(false);
            _ui.SetSprayHudVisible(false);
            _ui.SetOceanParkourHudMode();
            _ui.SetState(State);

            if (fromCastle)
                _ui.ShowToast("Şatodan kaçtın! Arkanda şato, önünde parkur... Denize atla!", new Color(0.45f, 1.0f, 0.88f, 1f), 4.0f);
            else
                _ui.SetBlackFade(0f);
        }

        public void ReturnToMainMenu()
        {
            SetTimeScaleRunning();
            StopActiveTransition();
            _audio.SetOceanAmbience(false);
            ApplyCastlePitchBlackAtmosphere();
            _sonar.ClearAllDots();
            _forest?.ResetForest();
            for (int i = 0; i < _map.Treasures.Count; i++)
            {
                _map.Treasures[i].ResetTreasure();
            }
            _stolenCount = 0;
            _exitUnlocked = false;
            _part1TreasureGrabbed = false;
            _enteredCode = "";
            _oceanUnderwater = false;
            _elapsed = 0f;
            _isNewRecord = false;
            _titleDemoTimer = 0.25f;
            _map.ExitZone.SetUnlocked(false);
            _map.CodeGate?.ResetGate();
            _audio.SetSpraying(false);
            _audio.SetThreatIntensity(0f);

            _owl.ResetOwl();
            _owl.SetActive(false);
            _whale?.SetActive(false);
            _player.SwimmingEnabled = false;
            _player.PlaceAt(_map.PlayerSpawnPosition, _map.PlayerSpawnYaw);
            _player.SetControlEnabled(false);
            _player.SprayEnabled = false;
            _player.SetSprayVisible(false);

            State = LevelState.Title;
            _ui.SetBlackFade(0f);
            _ui.SetState(State);
            _ui.RefreshMenuData();
            PositionTitleCamera(Time.time);
            _sonar.EmitCastleEntranceCloud(-13f, 3.8f);
        }

        private void StopActiveTransition()
        {
            if (_transitionRoutine != null)
            {
                StopCoroutine(_transitionRoutine);
                _transitionRoutine = null;
            }
        }

        public void ToggleMute()
        {
            if (_audio == null) return;
            _audio.ToggleMute();
            PlayerPrefs.SetInt(PrefMuted, _audio.IsMuted ? 1 : 0);
            PlayerPrefs.Save();
            _ui?.RefreshMenuData();
        }

        public void SetMouseSensitivity(float value)
        {
            float clamped = Mathf.Clamp(value, 0.06f, 0.40f);
            if (_player != null) _player.mouseSensitivity = clamped;
            PlayerPrefs.SetFloat(PrefMouseSens, clamped);
            PlayerPrefs.Save();
        }

        public void ResetBestTime()
        {
            _bestTime = -1f;
            PlayerPrefs.DeleteKey(PrefBestTime);
            PlayerPrefs.Save();
            _ui?.RefreshMenuData();
        }

        public void TriggerMenuEchoPulse()
        {
            if (State != LevelState.Title || _menuEchoCooldown > 0f || _sonar == null || _mainCam == null)
                return;

            _menuEchoCooldown = 0.35f;
            _titleDemoTimer = 2.6f;
            PulseReport report = _sonar.EmitShoutPulse(
                _mainCam.transform.position,
                _mainCam.transform.forward,
                _mainCam.transform.right,
                _mainCam.transform.up
            );
            _audio?.PlayHumanShout(report);
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void ResumeLevel()
        {
            if (State != LevelState.Paused) return;
            SetTimeScaleRunning();
            State = LevelState.Playing;
            _ui.SetState(State);
            _player.SetControlEnabled(true);
        }

        public void PauseLevel()
        {
            if (State != LevelState.Playing) return;
            State = LevelState.Paused;
            SetTimeScalePaused();
            _audio.SetSpraying(false);
            _ui.SetState(State);
            _player.SetControlEnabled(false);
        }

        /// <summary>
        /// Freezes the simulation so the owl and whale stop moving and cannot bite
        /// while the pause panel is open. Time.time and Time.deltaTime both stop,
        /// so sonar dots and timers freeze with the world.
        /// </summary>
        private void SetTimeScalePaused()
        {
            Time.timeScale = 0f;
            _audio?.SetPaused(true);
        }

        /// <summary>
        /// Restores normal simulation speed. Called on every state change that leaves
        /// the pause panel, so the game can never stay frozen after a restart, a
        /// defeat, a victory or a return to the main menu.
        /// </summary>
        private void SetTimeScaleRunning()
        {
            if (!Mathf.Approximately(Time.timeScale, 1f))
                Time.timeScale = 1f;
            _audio?.SetPaused(false);
        }

        private void OnDisable()
        {
            // Leaving play mode or disabling the controller must never leave the
            // editor frozen at timeScale 0.
            SetTimeScaleRunning();
        }

        public void RestartLevel()
        {
            SetTimeScaleRunning();
            _audio.SetSpraying(false);
            _audio.SetThreatIntensity(0f);
            if (_currentChapter == 1)
                StartForestChapter();
            else if (_currentChapter == 2)
                StartTowerChapterInternal(false);
            else if (_currentChapter == 3)
                StartCastleChapterInternal(false);
            else
                StartOceanChapterInternal(false);
        }

        public void OpenCodeKeypad()
        {
            if (State != LevelState.Playing || _map.CodeGate == null || _map.CodeGate.IsUnlocked) return;
            _enteredCode = "";
            _ui.SetKeypadDigits("");
            State = LevelState.CodeEntry;
            _audio.SetSpraying(false);
            _player.SetControlEnabled(false);
            _ui.SetState(State);
        }

        public void CloseCodeKeypad()
        {
            if (State != LevelState.CodeEntry) return;
            State = LevelState.Playing;
            _ui.SetState(State);
            _player.SetControlEnabled(true);
        }

        public void AppendCodeDigit(int digit)
        {
            if (State != LevelState.CodeEntry || _enteredCode.Length >= 4) return;
            _enteredCode += digit.ToString();
            _ui.SetKeypadDigits(_enteredCode);

            if (_enteredCode.Length == 4)
            {
                string target = $"{_map.GateCodeDigits[0]}{_map.GateCodeDigits[1]}{_map.GateCodeDigits[2]}{_map.GateCodeDigits[3]}";
                if (_enteredCode == target)
                {
                    _map.CodeGate.UnlockAndOpen();
                    _audio.PlayExitUnlocked();
                    // Only wake the owl if it is not mid-respawn, otherwise entering the
                    // code would yank a repelled owl straight back into the level.
                    if (!_owl.IsRespawning) _owl.SetActive(true);
                    State = LevelState.Playing;
                    _ui.SetState(State);
                    _player.SetControlEnabled(true);
                    _ui.ShowToast("Şifre doğru! Demir parmaklık açılıyor...", new Color(0.42f, 1.0f, 0.84f, 1f), 3.0f);
                }
                else
                {
                    _audio.PlayDamage();
                    _enteredCode = "";
                    _ui.SetKeypadDigits("", "Hatalı şifre! Duvarları F ile tara.");
                }
            }
        }

        public void BackspaceCodeDigit()
        {
            if (State != LevelState.CodeEntry || _enteredCode.Length == 0) return;
            _enteredCode = _enteredCode.Substring(0, _enteredCode.Length - 1);
            _ui.SetKeypadDigits(_enteredCode);
        }

        private void HandleVictory()
        {
            SetTimeScaleRunning();
            State = LevelState.Victory;
            _audio.SetSpraying(false);
            _audio.SetThreatIntensity(0f);
            _audio.SetOceanAmbience(false);
            _audio.PlayVictory();
            _owl.SetActive(false);
            _whale?.SetActive(false);
            _player.SwimmingEnabled = false;
            _player.SetControlEnabled(false);
            _player.SetSprayVisible(false);

            _oceanUnderwater = false;
            _isNewRecord = _bestTime < 0f || _elapsed < _bestTime;
            if (_isNewRecord)
            {
                _bestTime = _elapsed;
                PlayerPrefs.SetFloat(PrefBestTime, _bestTime);
                PlayerPrefs.Save();
            }

            _ui.SetEndScreen(true, _elapsed, _stolenCount, _map.Treasures.Count, _player.ShoutsEmitted, _bestTime, _isNewRecord);
            _ui.SetState(State);
        }

        private void HandleDefeat()
        {
            if (_duelActive && _currentChapter == 1)
            {
                RespawnInDuelArena();
                return;
            }

            SetTimeScaleRunning();
            bool fromWhale = _currentChapter == 4 && _oceanUnderwater;
            State = LevelState.Defeat;
            _audio.SetSpraying(false);
            _audio.SetThreatIntensity(0f);
            _audio.SetOceanAmbience(false);
            _owl.SetActive(false);
            _whale?.SetActive(false);
            _player.SwimmingEnabled = false;
            _player.SetControlEnabled(false);
            _player.SetSprayVisible(false);
            _ui.SetEndScreen(false, _elapsed, _stolenCount, _map.Treasures.Count, _player.ShoutsEmitted, _bestTime, false, fromWhale);
            _oceanUnderwater = false;
            _ui.SetState(State);
        }

        private void Update()
        {
            if (!_initialized) return;

            if (_menuEchoCooldown > 0f) _menuEchoCooldown -= Time.deltaTime;

            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.mKey.wasPressedThisFrame) ToggleMute();
                if (kb.escapeKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame)
                {
                    if (State == LevelState.Title) _ui?.CloseMenuSubpanels();
                    else if (State == LevelState.CodeEntry) CloseCodeKeypad();
                    else if (State == LevelState.Playing) PauseLevel();
                    else if (State == LevelState.Paused) ResumeLevel();
                }
                if (kb.fKey.wasPressedThisFrame && State == LevelState.Title)
                {
                    TriggerMenuEchoPulse();
                }
                if (kb.rKey.wasPressedThisFrame && State != LevelState.Title && State != LevelState.CodeEntry && State != LevelState.FallingTransition)
                {
                    RestartLevel();
                }

                if (State == LevelState.CodeEntry)
                {
                    HandleKeypadKeyboardInput(kb);
                }
            }

            if (State == LevelState.Title)
            {
                // Gentle cinematic sway facing straight at the dotted castle keep entrance
                PositionTitleCamera(Time.time);

                _titleDemoTimer -= Time.deltaTime;
                if (_titleDemoTimer <= 0f)
                {
                    _titleDemoTimer = 1.95f;
                    _sonar.EmitCastleEntranceCloud(-13f, 3.6f);
                    // Subtle live pulse sweeping across the courtyard so dots feel alive
                    _sonar.EmitShoutPulse(
                        _mainCam.transform.position,
                        _mainCam.transform.forward,
                        _mainCam.transform.right,
                        _mainCam.transform.up
                    );
                }
                _ui?.UpdateTitleAnimation();
                return;
            }

            if (State != LevelState.Playing) return;

            _elapsed += Time.deltaTime;

            if (_currentChapter == 1)
            {
                UpdateForestChapter();
                return;
            }
            if (_currentChapter == 2)
            {
                UpdateTowerChapter();
                return;
            }
            if (_currentChapter == 4)
            {
                UpdateOceanChapter();
                return;
            }

            _audio.SetThreatIntensity(_sonar.ThreatBlend01);

            CheckTreasuresAndExit();

            bool nearCodeGate = _map.CodeGate != null && !_map.CodeGate.IsUnlocked &&
                                (Vector3.Distance(_player.transform.position, _map.CodeGate.KeypadPosition) <= 4.4f ||
                                 Vector3.Distance(_player.transform.position, _map.CodeGate.GateCenterPosition) <= 4.4f);

            if (nearCodeGate && kb != null && kb.eKey.wasPressedThisFrame)
            {
                OpenCodeKeypad();
                return;
            }

            // Directional guide arrow for opened iron portcullis (Part 1) or final south escape gate
            bool showGuideArrow = false;
            float arrowAngleDeg = 0f;
            string arrowLabel = "";

            if (_exitUnlocked)
            {
                showGuideArrow = true;
                ComputeGuideArrow(_map.ExitPosition, "ÇIKIŞ", out arrowAngleDeg, out arrowLabel);
            }
            else if (_map.CodeGate != null && _map.CodeGate.IsUnlocked && _player.transform.position.z < -11.5f)
            {
                showGuideArrow = true;
                ComputeGuideArrow(_map.CodeGate.GateCenterPosition, "DEMİR KAPI", out arrowAngleDeg, out arrowLabel);
            }

            _ui.UpdateHud(
                GetCurrentMissionText(),
                _stolenCount,
                requiredTreasures,
                _map.Treasures.Count,
                _exitUnlocked,
                nearCodeGate,
                showGuideArrow,
                arrowAngleDeg,
                arrowLabel,
                _player.Health,
                _player.maxHealth,
                _player.LastEchoDistance,
                _sonar.ThreatBlend01,
                _player.ShoutReady01,
                _player.BurstReady01,
                _player.SprayCharge01,
                _audio.IsMuted,
                _player.HasMoved && _player.HasShouted && _player.HasSprayed
            );
            UpdateThreatIndicator(_owl != null ? _owl.transform : null, "BAYKUŞ");
        }

        private void UpdateForestChapter()
        {
            _audio.SetThreatIntensity(0f);

            _forestBeaconTimer -= Time.deltaTime;
            if (_forestBeaconTimer <= 0f)
            {
                _forestBeaconTimer = 2.75f;
                _sonar.EmitPassiveMarker(_forest.BeaconPosition, EchoSurfaceType.Treasure, 18, 2.2f, 2.0f);
                _sonar.EmitPassiveMarker(_forest.BeaconPosition + Vector3.up * 0.6f, EchoSurfaceType.ExitGate, 14, 2.6f, 2.0f);
                _sonar.EmitPassiveMarker(_forest.PracticeCornerCenter + Vector3.up * 1.2f, EchoSurfaceType.ExitGate, 10, 1.6f, 1.1f);
            }

            Vector3 flatPlayerPos = new Vector3(_player.transform.position.x, 0f, _player.transform.position.z);
            Vector3 flatPractice = new Vector3(_forest.PracticeCornerCenter.x, 0f, _forest.PracticeCornerCenter.z);
            if (Vector3.Distance(flatPlayerPos, flatPractice) <= _forest.PracticeCornerRadius)
            {
                if (!_practiceCornerEntered)
                {
                    _practiceCornerEntered = true;
                    _practiceUsedF = false;
                    _practiceUsedQ = false;
                    _practiceTargetHit.Clear();
                    _practiceSprayCooldown = 0f;
                    _player.EcholocationDotsEnabled = true;
                    SetSprayAvailable(true);
                    _audio.PlayBeaconIgnite();
                    _ui.ShowToast("EĞİTİM ALANI 1/3 — F tuşuna bas (ileri yönlü yankı gönder)", new Color(0.45f, 1.0f, 0.88f, 1f), 4.5f);
                }

                var kb = UnityEngine.InputSystem.Keyboard.current;
                if (kb != null)
                {
                    if (!_practiceUsedF && kb.fKey.wasPressedThisFrame)
                    {
                        _practiceUsedF = true;
                        _ui.ShowToast("EĞİTİM ALANI 2/3 — Q tuşuna bas (360° geniş yankı gönder)", new Color(0.45f, 1.0f, 0.88f, 1f), 4.0f);
                    }
                    else if (_practiceUsedF && !_practiceUsedQ && kb.qKey.wasPressedThisFrame)
                    {
                        _practiceUsedQ = true;
                        _ui.ShowToast("EĞİTİM ALANI 3/3 — Sol tık ile 3 hedefe sprey sık!", new Color(0.45f, 1.0f, 0.88f, 1f), 4.0f);
                    }
                }

                _practiceMarkerTimer -= Time.deltaTime;
                if (_practiceMarkerTimer <= 0f)
                {
                    _practiceMarkerTimer = 1.6f;
                    var targets = _forest.PracticeTargetPositions;
                    for (int i = 0; i < targets.Count; i++)
                        _sonar.EmitPassiveMarker(targets[i], EchoSurfaceType.Treasure, 8, 1.1f, 0.9f);
                }

                UpdatePracticeSpray();
            }
            else if (_practiceCornerEntered)
            {
                _practiceCornerEntered = false;
                _practiceUsedF = false;
                _practiceUsedQ = false;
                _practiceTargetHit.Clear();
                _practiceSprayCooldown = 0f;
                _player.EcholocationDotsEnabled = false;
                if (!_duelActive) SetSprayAvailable(false);
            }

            UpdateDuelArena(flatPlayerPos);

            float relZ = _player.transform.position.z - DarkForestMapBuilder.ForestOrigin.z;
            if (!_forestOwlShadowTriggered && relZ >= -6f)            {
                _forestOwlShadowTriggered = true;
                _forestOwlShadowTimer = 2.4f;
                _audio.PlayDistantOwlHoot();
            }

            if (_forestOwlShadowTimer > 0f)
            {
                _forestOwlShadowTimer -= Time.deltaTime;
                float u = 1f - Mathf.Clamp01(_forestOwlShadowTimer / 2.4f);
                Vector3 shadowPos = Vector3.Lerp(_forest.OwlShadowStart, _forest.OwlShadowEnd, u);
                _sonar.EmitPassiveMarker(shadowPos, EchoSurfaceType.Owl, 8, 1.4f, 0.85f);
            }

            _ui.UpdateHud(
                _duelActive ? DuelMissionText() : (_practiceCornerEntered ? PracticeMissionText() : ""),
                0,
                requiredTreasures,
                _map.Treasures.Count,
                false,
                false,
                false,
                0f,
                "",
                _player.Health,
                _player.maxHealth,
                _player.LastEchoDistance,
                0f,
                _player.ShoutReady01,
                _player.BurstReady01,
                _player.SprayCharge01,
                _audio.IsMuted,
                _player.HasMoved
            );

            Vector3 flatPlayer = new Vector3(_player.transform.position.x, 0f, _player.transform.position.z);
            Vector3 flatWell = new Vector3(_forest.CollapseCenter.x, 0f, _forest.CollapseCenter.z);
            if (Vector3.Distance(flatPlayer, flatWell) <= 2.95f)
            {
                _transitionRoutine = StartCoroutine(FallToCastleRoutine());
            }
        }

        private void UpdatePracticeSpray()
        {
            if (!_player.IsSpraying) return;

            _practiceSprayCooldown -= Time.deltaTime;
            if (_practiceSprayCooldown > 0f) return;

            var targets = _forest.PracticeTargetPositions;
            if (targets.Count == 0) return;

            while (_practiceTargetHit.Count < targets.Count) _practiceTargetHit.Add(false);

            Vector3 eye = _mainCam.transform.position;
            Vector3 fwd = _mainCam.transform.forward;

            // The corner is a range, not a duel: reach covers the farthest target plus a margin
            // so every stand can be hit from the middle of the clearing, not just the nearest.
            float reach = 0f;
            for (int i = 0; i < targets.Count; i++)
                reach = Mathf.Max(reach, Vector3.Distance(eye, targets[i]));
            reach += 1.5f;

            int hitThisTick = -1;
            for (int i = 0; i < targets.Count; i++)
            {
                if (_practiceTargetHit[i]) continue;

                Vector3 to = targets[i] - eye;
                if (to.magnitude > reach) continue;
                if (Vector3.Angle(fwd, to) > 39f) continue;

                _practiceTargetHit[i] = true;
                hitThisTick = i;
                _sonar.EmitRepelBurst(targets[i]);
                break;
            }

            if (hitThisTick < 0) return;

            _practiceSprayCooldown = 0.45f;
            _audio.PlayTreasureCollect();

            int done = 0;
            for (int i = 0; i < _practiceTargetHit.Count; i++) if (_practiceTargetHit[i]) done++;

            if (done >= targets.Count)
            {
                _audio.PlayExitUnlocked();
                _ui.ShowToast("SPREY EĞİTİMİ TAMAM! Üç hedef de isabet aldı — artık baykuşa karşı hazırsın.", new Color(0.45f, 1.0f, 0.88f, 1f), 3.4f);
            }
            else
            {
                _ui.ShowToast($"SPREY İSABETİ! Hedef {hitThisTick + 1}/3 — toplam {done}/{targets.Count}", new Color(0.45f, 1.0f, 0.88f, 1f), 1.8f);
            }
        }

        private void UpdateDuelArena(Vector3 flatPlayerPos)
        {
            Vector3 flatArena = new Vector3(_forest.DuelArenaCenter.x, 0f, _forest.DuelArenaCenter.z);
            bool inside = Vector3.Distance(flatPlayerPos, flatArena) <= _forest.DuelArenaRadius;

            if (inside && !_duelActive)
            {
                _duelActive = true;
                _owl.ReconfigureArena(_forest.DuelOwlHome, new List<Vector3>(_forest.DuelOwlWaypoints), _forest.DuelArenaBounds);
                _owl.respawnDuration = 3.5f;
                _owl.ResetOwl();
                _owl.SetActive(true);
                _sprayTutorialStep = 1;
                _sprayTutorialRepelled = false;
                _sprayTutorialTimer = 0f;
                SetSprayAvailable(true);
                _audio.PlayOwlAlert();
                _ui.ShowToast("PVP DENEME ALANI — Prens Baykuş ile düello! Yenilirsen arenada yeniden doğarsın.", new Color(1.0f, 0.38f, 0.30f, 1f), 4.5f);
                _ui.ShowToast("SPREY EĞİTİMİ 1/3 — Sol tıkı basılı tut, sprey ileri doğru koni yayar.", new Color(0.45f, 1.0f, 0.88f, 1f), 5.0f);
            }
            else if (!inside && _duelActive)
            {
                _duelActive = false;
                _sprayTutorialStep = 0;
                _sprayTutorialRepelled = false;
                _owl.respawnDuration = 12.0f;
                _owl.SetActive(false);
                _owl.ReconfigureArena(_map.OwlHomePosition, _map.OwlPatrolWaypoints, _map.CastleInteriorBounds);
                _owl.ResetOwl();
                if (!_practiceCornerEntered) SetSprayAvailable(false);
                _ui.ShowToast("Düellodan ayrıldın. Alıştırma köşesi batıda.", new Color(0.45f, 1.0f, 0.88f, 1f), 2.4f);
            }
            else if (inside)
            {
                UpdateSprayTutorial();
            }
        }

        private void UpdateSprayTutorial()
        {
            if (_sprayTutorialStep == 1 && _player.IsSpraying)
            {
                _sprayTutorialStep = 2;
                _sprayTutorialRepelled = false;
                _sprayTutorialTimer = 0f;
                _ui.ShowToast("SPREY EĞİTİMİ 2/3 — Baykuşa doğru bak ve sol tıkı basılı tut. Menzil 6 m, koni 31°; baykuş yaklaşınca sık.", new Color(0.45f, 1.0f, 0.88f, 1f), 5.0f);
                return;
            }

            if (_sprayTutorialStep == 2 && _sprayTutorialRepelled)
            {
                _sprayTutorialStep = 3;
                _sprayTutorialRepelled = false;
                _audio.PlayExitUnlocked();
                _ui.ShowToast("SPREY EĞİTİMİ 3/3 — İsabet! Baykuş arenada 3.5 sn sonra doğar (şatoda 12 sn). Şarj sağ alttaki çubuktan dolar.", new Color(0.45f, 1.0f, 0.88f, 1f), 5.5f);
                return;
            }

            if (_sprayTutorialStep == 2 && _player.SprayCharge01 < 0.15f)
            {
                _sprayTutorialTimer -= Time.deltaTime;
                if (_sprayTutorialTimer <= 0f)
                {
                    _sprayTutorialTimer = 6f;
                    _ui.ShowToast("Sprey şarjı bitti — tıkı bırak, çubuk dolunca tekrar bas.", new Color(1.0f, 0.78f, 0.32f, 1f), 2.8f);
                }
            }
        }

        private string PracticeMissionText()
        {
            int total = _forest.PracticeTargetPositions.Count;
            int done = 0;
            for (int i = 0; i < _practiceTargetHit.Count; i++)
                if (_practiceTargetHit[i]) done++;

            if (!_practiceUsedF)
                return "EĞİTİM ALANI 1/3: F tuşuna bas (ileri yankı)";
            if (!_practiceUsedQ)
                return "EĞİTİM ALANI 2/3: Q tuşuna bas (360° geniş yankı)";
            if (done < total)
                return $"EĞİTİM ALANI 3/3: Sol tık ile hedeflere sprey sık ({done}/{total})";
            return "EĞİTİM TAMAMLANDI! Doğudaki baykuş düellosunu dene veya kuyuya ilerle";
        }

        private string DuelMissionText()
        {
            switch (_sprayTutorialStep)
            {
                case 1: return "SPREY EĞİTİMİ 1/3: Sol tıkı basılı tut — sprey ileri koni yayar";
                case 2: return "SPREY EĞİTİMİ 2/3: Baykuşa doğru bak ve sol tıkı basılı tut (6 m)";
                case 3: return "SPREY EĞİTİMİ 3/3: İsabet! Şarj sağ alttaki çubuktan dolar";
                default: return "PVP DENEME ALANI: Prens Baykuş ile düello — sprey ile uzaklaştır!";
            }
        }

        private void RespawnInDuelArena()
        {
            _duelDefeats++;
            Vector3 respawn = _forest.DuelArenaCenter + new Vector3(0f, 0.08f, -5.2f);
            _player.PlaceAt(respawn, 0f, false);
            _player.RestoreHealth();
            _player.SetControlEnabled(true);
            _owl.ReconfigureArena(_forest.DuelOwlHome, new List<Vector3>(_forest.DuelOwlWaypoints), _forest.DuelArenaBounds);
            _audio.PlayDamage();
            _ui.ShowToast($"Arenada yenildin! Tekrar dene — yenilgi: {_duelDefeats}", new Color(1.0f, 0.38f, 0.30f, 1f), 2.6f);
        }

        private IEnumerator FallToCastleRoutine()
        {
            State = LevelState.FallingTransition;
            _player.SetControlEnabled(false);
            _forest.TriggerFloorCollapse();
            _audio.PlayRockCrack();

            Vector3 startPos = _mainCam.transform.position;
            Quaternion startRot = _mainCam.transform.rotation;
            Quaternion downRot = Quaternion.Euler(58f, startRot.eulerAngles.y, 0f);

            bool windStarted = false;
            float duration = 1.95f;
            float t = 0f;

            while (t < duration)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / duration);

                if (!windStarted && t >= 0.22f)
                {
                    windStarted = true;
                    _audio.PlayWindFall();
                }

                float dropY = 17.5f * (u * u);
                float shake = Mathf.Sin(t * 42f) * 0.06f * (1f - u * 0.5f);
                _mainCam.transform.position = startPos + new Vector3(shake, -dropY, 0f);
                _mainCam.transform.rotation = Quaternion.Slerp(startRot, downRot, Mathf.SmoothStep(0f, 1f, u * 1.15f));

                if (Random.value < 0.55f)
                {
                    float ang = Random.Range(0f, Mathf.PI * 2f);
                    Vector3 shaftWall = _mainCam.transform.position + new Vector3(Mathf.Cos(ang) * 2.8f, Random.Range(-3.5f, 1.5f), Mathf.Sin(ang) * 2.8f);
                    _sonar.EmitPassiveMarker(shaftWall, EchoSurfaceType.Environment, 6, 0.9f, 0.55f);
                }

                if (u > 0.65f)
                {
                    _ui.SetBlackFade((u - 0.65f) / 0.35f);
                }

                yield return null;
            }

            _ui.SetBlackFade(1f);
            yield return new WaitForSeconds(0.32f);

            _audio.PlayLandingThud();
            StartTowerChapterInternal(true);

            // Immediately fade in and emit a clear 360/forward echo so the player sees the castle around them
            float fadeIn = 0.45f;
            float f = 0f;
            while (f < fadeIn)
            {
                f += Time.deltaTime;
                _ui.SetBlackFade(1f - Mathf.Clamp01(f / fadeIn));
                yield return null;
            }

            _ui.SetBlackFade(0f);
            _player.TriggerWelcomeShout();
            _transitionRoutine = null;
        }

        private string GetCurrentMissionText()
        {
            if (_map.CodeGate != null && !_map.CodeGate.IsUnlocked)
                return "KISIM 1/3: F ile duvarlardaki 4 renkli rakamı bul, kapıyı aç";
            if (!_part1TreasureGrabbed)
                return "KISIM 1/3: Açılan demir kapıdan geçip ilk hazineyi al";
            if (_exitUnlocked)
                return "KISIM 3/3: Güney çıkış kapısından kaç!";
            if (_stolenCount < requiredTreasures)
                return "KISIM 2/3: Salon ve kanatlardaki altın hazineleri topla";
            return "KISIM 3/3: Kuzey Taht Odası ve kanatlardan kalanları al";
        }

        private void ComputeGuideArrow(Vector3 targetPos, string prefix, out float uiAngleDeg, out string label)
        {
            Vector3 fwd = _mainCam.transform.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
            fwd.Normalize();

            Vector3 toTarget = targetPos - _player.transform.position;
            float dist = toTarget.magnitude;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude < 0.001f) toTarget = fwd;
            toTarget.Normalize();

            float signedAngle = Vector3.SignedAngle(fwd, toTarget, Vector3.up);
            uiAngleDeg = -signedAngle;
            label = $"{prefix} · {dist:F0} m";
        }

        private void UpdateThreatIndicator(Transform threat, string label)
        {
            if (_ui == null) return;

            if (threat == null)
            {
                _ui.SetThreatIndicator(false, 0f, 0f, 0f, label);
                return;
            }

            Vector3 to = threat.position - _player.transform.position;
            float dist = to.magnitude;

            Vector3 flat = new Vector3(to.x, 0f, to.z);
            float angle = 0f;
            if (flat.sqrMagnitude > 0.001f)
            {
                Vector3 fwd = _mainCam.transform.forward;
                fwd.y = 0f;
                if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
                angle = -Vector3.SignedAngle(fwd.normalized, flat.normalized, Vector3.up);
            }

            _ui.SetThreatIndicator(true, angle, dist, _sonar.ThreatBlend01, label);
        }

        private void HandleKeypadKeyboardInput(Keyboard kb)
        {
            if (kb.digit0Key.wasPressedThisFrame || kb.numpad0Key.wasPressedThisFrame) AppendCodeDigit(0);
            else if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) AppendCodeDigit(1);
            else if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) AppendCodeDigit(2);
            else if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) AppendCodeDigit(3);
            else if (kb.digit4Key.wasPressedThisFrame || kb.numpad4Key.wasPressedThisFrame) AppendCodeDigit(4);
            else if (kb.digit5Key.wasPressedThisFrame || kb.numpad5Key.wasPressedThisFrame) AppendCodeDigit(5);
            else if (kb.digit6Key.wasPressedThisFrame || kb.numpad6Key.wasPressedThisFrame) AppendCodeDigit(6);
            else if (kb.digit7Key.wasPressedThisFrame || kb.numpad7Key.wasPressedThisFrame) AppendCodeDigit(7);
            else if (kb.digit8Key.wasPressedThisFrame || kb.numpad8Key.wasPressedThisFrame) AppendCodeDigit(8);
            else if (kb.digit9Key.wasPressedThisFrame || kb.numpad9Key.wasPressedThisFrame) AppendCodeDigit(9);
            else if (kb.backspaceKey.wasPressedThisFrame) BackspaceCodeDigit();
        }

        private void CheckTreasuresAndExit()
        {
            Vector3 pPos = _player.transform.position + Vector3.up * 0.9f;

            for (int i = 0; i < _map.Treasures.Count; i++)
            {
                var tr = _map.Treasures[i];
                if (tr.IsCollected) continue;

                if (Vector3.Distance(pPos, tr.transform.position) <= 2.75f)
                {
                    tr.Collect();
                    _stolenCount++;
                    if (tr.partIndex == 1) _part1TreasureGrabbed = true;
                    _audio.PlayTreasureCollect();
                    _owl.AlertFromTreasureStolen(_player.transform.position);

                    if (!_exitUnlocked && _stolenCount >= requiredTreasures)
                    {
                        _exitUnlocked = true;
                        _map.ExitZone.SetUnlocked(true);
                        _audio.PlayExitUnlocked();
                        _owl.HearShout(_map.ExitPosition, 60f);
                        _ui.ShowToast("Demir parmaklık gürültüyle kalktı! Çıkışa kaç!", new Color(0.42f, 1.0f, 0.84f, 1f), 3.4f);
                    }
                    else
                    {
                        _ui.ShowToast($"{tr.itemName} çalındı!", new Color(1.0f, 0.86f, 0.30f, 1f), 1.8f);
                    }
                }
            }

            if (_exitUnlocked && Vector3.Distance(_player.transform.position, _map.ExitPosition) <= 4.2f)
            {
                _transitionRoutine = StartCoroutine(TransitionToOceanRoutine());
            }
        }

        private IEnumerator TransitionToOceanRoutine()
        {
            State = LevelState.FallingTransition;
            _player.SetControlEnabled(false);
            _owl.SetActive(false);
            _audio.PlayExitUnlocked();

            float fadeOut = 0.65f;
            float t = 0f;
            while (t < fadeOut)
            {
                t += Time.deltaTime;
                _ui.SetBlackFade(Mathf.Clamp01(t / fadeOut));
                yield return null;
            }

            _ui.SetBlackFade(1f);
            yield return new WaitForSeconds(0.25f);

            StartOceanChapterInternal(true);

            float fadeIn = 0.55f;
            float f = 0f;
            while (f < fadeIn)
            {
                f += Time.deltaTime;
                _ui.SetBlackFade(1f - Mathf.Clamp01(f / fadeIn));
                yield return null;
            }

            _ui.SetBlackFade(0f);
            _transitionRoutine = null;
        }

        private void UpdateOceanChapter()
        {
            if (!_oceanUnderwater)
            {
                _audio.SetThreatIntensity(0f);

                // Only the marked blue plunge pool drops the player underwater; falling anywhere
                // else on the parkour is a normal fall, not a shortcut into the chase.
                Vector3 flatPos = new Vector3(_player.transform.position.x, 0f, _player.transform.position.z);
                Vector3 flatZone = new Vector3(_ocean.DiveZoneCenter.x, 0f, _ocean.DiveZoneCenter.z);
                bool inDiveZone = Vector3.Distance(flatPos, flatZone) <= _ocean.DiveZoneRadius;
                bool fellIntoZone = inDiveZone && _player.transform.position.y < -0.35f;
                bool ranPastZone = inDiveZone && _player.transform.position.z > _ocean.ParkourEndZ + 2.8f;

                if (fellIntoZone || ranPastZone)
                {
                    _diveDropPosition = _player.transform.position;
                    _transitionRoutine = StartCoroutine(DiveIntoOceanRoutine());
                    return;
                }

                // The parkour floats over open water with no floor: any fall into the sea drops the
                // player underwater instead of bouncing them back up onto the planks.
                if (_player.transform.position.y < -0.35f)
                {
                    _diveDropPosition = _player.transform.position;
                    _transitionRoutine = StartCoroutine(DiveIntoOceanRoutine());
                    return;
                }

                float parkourDist = Mathf.Max(0f, _ocean.ParkourEndZ - _player.transform.position.z);
                float arrowDegP;
                string arrowLblP;
                ComputeGuideArrow(new Vector3(_ocean.OceanArenaBounds.center.x, 1.5f, _ocean.ParkourEndZ), "DENİZE ATLA", out arrowDegP, out arrowLblP);

                _ui.UpdateHud(
                    "BÖLÜM 4/4: Parkuru geç ve denize atla! (Arkanda şato görünüyor)",
                    0,
                    1,
                    1,
                    false,
                    false,
                    parkourDist > 2.5f,
                    arrowDegP,
                    arrowLblP,
                    _player.Health,
                    _player.maxHealth,
                    _player.LastEchoDistance,
                    0f,
                    _player.ShoutReady01,
                    _player.BurstReady01,
                    _player.SprayCharge01,
                    _audio.IsMuted,
                    _player.HasMoved
                );
                _ui.SetOceanParkourHudMode();
                _ui.SetThreatIndicator(false, 0f, 0f, 0f, "");
                return;
            }

            // === Phase 2: Underwater Whale Chase toward the Escape Submarine ===
            _audio.SetThreatIntensity(_sonar.ThreatBlend01);

            float distToSub = Vector3.Distance(_player.transform.position, _ocean.SubmarinePosition);
            if (distToSub <= 7.2f)
            {
                _transitionRoutine = StartCoroutine(BoardSubmarineFinaleRoutine());
                return;
            }

            float arrowDeg;
            string arrowLbl;
            ComputeGuideArrow(_ocean.SubmarinePosition, "DENİZALTI", out arrowDeg, out arrowLbl);

            float whaleDist = _whale != null ? _whale.DistanceToBody : 99f;
            string mission = whaleDist < 14f
                ? "BALİNA ÇOK YAKIN! Engellerden kaçıp DENİZALTIYA yüz!"
                : "BÖLÜM 4/4: Balinadan kaç, engelleri aş ve DENİZALTIYA ulaş!";

            _ui.UpdateHud(
                mission,
                0,
                1,
                1,
                true,
                false,
                true,
                arrowDeg,
                arrowLbl,
                _player.Health,
                _player.maxHealth,
                _player.LastEchoDistance,
                _sonar.ThreatBlend01,
                _player.ShoutReady01,
                _player.BurstReady01,
                _player.SprayCharge01,
                _audio.IsMuted,
                _player.HasMoved
            );
            _ui.SetUnderwaterHudMode(whaleDist, distToSub);
            _ui.SetSwimStamina(true, _player.SwimStamina01, _player.IsSwimStaminaExhausted);
            UpdateThreatIndicator(_whale != null ? _whale.transform : null, "BALİNA");
        }

        private IEnumerator DiveIntoOceanRoutine()
        {
            State = LevelState.FallingTransition;
            _player.SetControlEnabled(false);
            _audio.PlayOceanSplash();

            float fadeOut = 0.42f;
            float t = 0f;
            while (t < fadeOut)
            {
                t += Time.deltaTime;
                _ui.SetBlackFade(Mathf.Clamp01(t / fadeOut));
                yield return null;
            }

            _oceanUnderwater = true;
            ApplyUnderwaterAtmosphere();
            _sonar.ClearAllDots();
            _player.SwimmingEnabled = true;
            _player.EcholocationDotsEnabled = true;
            Vector3 entry = _ocean.ComputeUnderwaterEntry(_diveDropPosition);
            _player.PlaceAt(entry, 0f, false);
            _player.SetSprayVisible(false);
            _player.SetControlEnabled(true);

            // Spawn the giant whale right behind the player!
            _whale.PlaceAndActivate(_ocean.ComputeWhaleSpawnBehind(entry), Quaternion.identity);
            _audio.PlayOwlAlert();

            State = LevelState.Playing;
            _ui.SetState(State);
            _ui.ShowToast("DENİZE DÜŞTÜN! Arkandan dev bir balina geliyor — DENİZALTIYA YÜZ!", new Color(1.0f, 0.38f, 0.30f, 1f), 4.0f);

            float fadeIn = 0.45f;
            float f = 0f;
            while (f < fadeIn)
            {
                f += Time.deltaTime;
                _ui.SetBlackFade(1f - Mathf.Clamp01(f / fadeIn));
                yield return null;
            }
            _ui.SetBlackFade(0f);
            _transitionRoutine = null;
        }

        private IEnumerator BoardSubmarineFinaleRoutine()
        {
            State = LevelState.FallingTransition;
            _player.SetControlEnabled(false);
            _whale?.SetActive(false);
            _audio.PlayExitUnlocked();
            _ui.ShowToast("Denizaltıya bindin! Kaçış başlıyor...", new Color(0.42f, 1.0f, 0.86f, 1f), 1.8f);

            float fadeOut = 1.05f;
            float t = 0f;
            while (t < fadeOut)
            {
                t += Time.deltaTime;
                _ui.SetBlackFade(Mathf.Clamp01(t / fadeOut));
                yield return null;
            }

            _ui.SetBlackFade(0f);
            HandleVictory();
            _transitionRoutine = null;
        }

        private IEnumerator TransitionToCastleRoutine()
        {
            State = LevelState.FallingTransition;
            _player.SetControlEnabled(false);
            _owl.SetActive(false);
            _audio.PlayExitUnlocked();

            float fadeOut = 0.65f;
            float t = 0f;
            while (t < fadeOut)
            {
                t += Time.deltaTime;
                _ui.SetBlackFade(Mathf.Clamp01(t / fadeOut));
                yield return null;
            }

            _ui.SetBlackFade(1f);
            yield return new WaitForSeconds(0.25f);

            StartCastleChapterInternal(true);

            float fadeIn = 0.50f;
            float f = 0f;
            while (f < fadeIn)
            {
                f += Time.deltaTime;
                _ui.SetBlackFade(1f - Mathf.Clamp01(f / fadeIn));
                yield return null;
            }

            _ui.SetBlackFade(0f);
            _transitionRoutine = null;
        }

        private void UpdateTowerChapter()
        {
            _audio.SetThreatIntensity(_sonar.ThreatBlend01);

            // Periodic Giant Overhead Bell: tolls every 17s, illuminating the vertical tower
            _towerBellTimer -= Time.deltaTime;
            if (_towerBellTimer <= 0f)
            {
                _towerBellTimer = 17f;
                _audio.PlayGiantBellToll();
                _sonar.EmitBellTowerShockwave(_tower.BellPosition, 50f);
                _owl.HearShout(_player.transform.position, 42f);
                _ui.ShowToast("Dev çan çaldı! Kule aydınlandı!", new Color(0.55f, 0.94f, 1.0f, 1f), 2.1f);
            }

            // Check nearest unbroken Chain Seal
            BellChainSeal nearestSeal = null;
            float nearestDist = float.MaxValue;
            for (int i = 0; i < _tower.Seals.Count; i++)
            {
                var seal = _tower.Seals[i];
                if (seal.isBroken) continue;
                float d = Vector3.Distance(_player.transform.position + Vector3.up * 0.9f, seal.position);
                if (d < nearestDist)
                {
                    nearestDist = d;
                    nearestSeal = seal;
                }
            }

            bool nearSeal = nearestSeal != null && nearestDist <= 3.6f;
            var kb = Keyboard.current;
            if (nearSeal && kb != null && kb.eKey.wasPressedThisFrame)
            {
                nearestSeal.isBroken = true;
                if (nearestSeal.root != null) nearestSeal.root.SetActive(false);
                _brokenSealsCount++;
                _audio.PlayChainBreak();
                _sonar.EmitPassiveMarker(nearestSeal.position, EchoSurfaceType.Treasure, 36, 1.8f, 1.6f);
                _owl.AlertFromTreasureStolen(_player.transform.position);

                if (_brokenSealsCount >= _tower.Seals.Count)
                {
                    _exitUnlocked = true;
                    _tower.ExitZone.SetUnlocked(true);
                    _audio.PlayExitUnlocked();
                    _ui.ShowToast("Tüm mühürler kırıldı! Zirvedeki çıkışa koş!", new Color(0.42f, 1.0f, 0.84f, 1f), 3.4f);
                }
                else
                {
                    _ui.ShowToast($"{nearestSeal.label} kırıldı! ({_brokenSealsCount}/{_tower.Seals.Count})", new Color(1.0f, 0.86f, 0.30f, 1f), 2.2f);
                }
            }

            // Check if player reached the summit exit -> transition to Chapter 3 (Castle)
            if (_exitUnlocked && Vector3.Distance(_player.transform.position, _tower.ExitPosition) <= 4.5f)
            {
                _transitionRoutine = StartCoroutine(TransitionToCastleRoutine());
                return;
            }

            // Guide arrow points to Summit Exit when unlocked, or next unbroken Chain Seal
            bool showGuide = false;
            float arrowDeg = 0f;
            string arrowLbl = "";
            if (_exitUnlocked)
            {
                showGuide = true;
                ComputeGuideArrow(_tower.ExitPosition, "ŞATO GEÇİDİ", out arrowDeg, out arrowLbl);
            }
            else if (nearestSeal != null)
            {
                showGuide = true;
                ComputeGuideArrow(nearestSeal.position, "MÜHÜR", out arrowDeg, out arrowLbl);
            }

            string mission = _exitUnlocked
                ? "BÖLÜM 2/3: Zirvedeki geçitten Prens'in Şatosu'na gir!"
                : $"BÖLÜM 2/3: Kuleye tırman ve 3 zincir mührünü kır ({_brokenSealsCount}/3)";

            _ui.UpdateHud(
                mission,
                _brokenSealsCount,
                _tower.Seals.Count,
                _tower.Seals.Count,
                _exitUnlocked,
                nearSeal,
                showGuide,
                arrowDeg,
                arrowLbl,
                _player.Health,
                _player.maxHealth,
                _player.LastEchoDistance,
                _sonar.ThreatBlend01,
                _player.ShoutReady01,
                _player.BurstReady01,
                _player.SprayCharge01,
                _audio.IsMuted,
                _player.HasMoved && _player.HasShouted
            );
            _ui.SetTowerHudMode(_brokenSealsCount, _tower.Seals.Count);
            UpdateThreatIndicator(_owl != null ? _owl.transform : null, "BAYKUŞ");
        }
    }
}
