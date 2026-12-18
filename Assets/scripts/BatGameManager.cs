using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace BatEcho
{
    public enum GameState
    {
        Title,
        Playing,
        Paused,
        Victory
    }

    /// <summary>
    /// Orchestrates the bat echolocation simulator: darkness setup, cave generation,
    /// sonar dot cloud, audio synth, bat flight controller, UI, and automatic runtime bootstrap.
    /// </summary>
    public class BatGameManager : MonoBehaviour
    {
        public static BatGameManager Instance { get; private set; }

        [Header("Optional Pre-Assigned Materials")]
        public Material blackOccluderMaterial;
        public Material sonarDotMaterial;
        public Material waveRingMaterial;

        [Header("Cave Seed")]
        public int caveSeed = 42;

        public GameState CurrentState { get; private set; } = GameState.Title;
        public Vector3 ExitPosition => _cave != null ? _cave.ExitPosition : Vector3.zero;

        private CaveGenerator _cave;
        private SonarDotSystem _sonar;
        private BatAudioSynth _audio;
        private BatController _bat;
        private BatUI _ui;
        private Camera _mainCam;

        private int _mothsCollected;
        private float _elapsedTime;
        private float _titleDemoTimer = 0.35f;
        private bool _titleDemoAlt;
        private bool _initialized;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrap()
        {
            if (FindAnyObjectByType<BatGameManager>() != null)
                return;

            var go = new GameObject("BatGameManager");
            var manager = go.AddComponent<BatGameManager>();
            manager.SetupGame();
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
            if (!_initialized)
            {
                SetupGame();
            }
        }

        public void SetupGame()
        {
            if (_initialized) return;
            _initialized = true;

            ConfigurePitchBlackEnvironment();
            EnsureMaterials();

            // Audio
            var audioGo = new GameObject("BatAudioSynth");
            audioGo.transform.SetParent(transform, false);
            _audio = audioGo.AddComponent<BatAudioSynth>();
            _audio.Initialize();

            // Sonar Dot System
            _sonar = FindAnyObjectByType<SonarDotSystem>();
            if (_sonar == null)
            {
                var sonarGo = new GameObject("SonarDotSystem");
                sonarGo.transform.SetParent(transform, false);
                _sonar = sonarGo.AddComponent<SonarDotSystem>();
            }
            _sonar.Initialize(sonarDotMaterial, waveRingMaterial);

            // Procedural Cave
            _cave = FindAnyObjectByType<CaveGenerator>();
            if (_cave == null)
            {
                var caveGo = new GameObject("ProceduralCave");
                caveGo.transform.SetParent(transform, false);
                _cave = caveGo.AddComponent<CaveGenerator>();
            }
            _cave.seed = caveSeed;
            _cave.Generate(blackOccluderMaterial, waveRingMaterial);

            // Bat Player Controller
            _bat = FindAnyObjectByType<BatController>();
            if (_bat == null)
            {
                var batGo = new GameObject("BatPlayer");
                batGo.transform.SetParent(transform, false);
                _bat = batGo.AddComponent<BatController>();
            }
            _bat.Initialize(_mainCam, _audio);
            _bat.PlaceAt(_cave.SpawnPosition, _cave.SpawnRotation);
            _bat.SetControlEnabled(false);
            _bat.OnMothCollected += HandleMothCollected;
            _bat.OnExitReached += HandleExitReached;

            // Minimal Turkish UI
            _ui = FindAnyObjectByType<BatUI>();
            if (_ui == null)
            {
                var uiGo = new GameObject("BatUI");
                uiGo.transform.SetParent(transform, false);
                _ui = uiGo.AddComponent<BatUI>();
            }
            _ui.Initialize(this);

            CurrentState = GameState.Title;
            _ui.SetState(CurrentState);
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
            _mainCam.backgroundColor = Color.black;
            _mainCam.nearClipPlane = 0.12f;
            _mainCam.farClipPlane = 200f;
            _mainCam.allowHDR = true;

            // Kill all ambient light, skybox, fog, and directional lights for pure darkness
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

        public void StartGame()
        {
            _mothsCollected = 0;
            _elapsedTime = 0f;
            CurrentState = GameState.Playing;
            _ui.SetState(CurrentState);
            _bat.SetControlEnabled(true);
            // Fire an atmospheric initial echo so the player immediately sees the cavern ahead
            _bat.TriggerWelcomePulse();
        }

        public void ResumeGame()
        {
            if (CurrentState != GameState.Paused) return;
            CurrentState = GameState.Playing;
            _ui.SetState(CurrentState);
            _bat.SetControlEnabled(true);
        }

        public void PauseGame()
        {
            if (CurrentState != GameState.Playing) return;
            CurrentState = GameState.Paused;
            _ui.SetState(CurrentState);
            _bat.SetControlEnabled(false);
        }

        public void RestartGame()
        {
            _sonar.ClearAllDots();
            for (int i = 0; i < _cave.Moths.Count; i++)
            {
                _cave.Moths[i].ResetMoth();
            }
            _mothsCollected = 0;
            _elapsedTime = 0f;
            _bat.PlaceAt(_cave.SpawnPosition, _cave.SpawnRotation);
            CurrentState = GameState.Playing;
            _ui.SetState(CurrentState);
            _bat.SetControlEnabled(true);
            _bat.TriggerWelcomePulse();
        }

        private void HandleMothCollected(MothTarget moth)
        {
            _mothsCollected++;
        }

        private void HandleExitReached()
        {
            CurrentState = GameState.Victory;
            _bat.SetControlEnabled(false);
            _ui.SetVictoryStats(_elapsedTime, _mothsCollected, _cave.Moths.Count, _bat.PulsesEmitted);
            _ui.SetState(CurrentState);
        }

        private void Update()
        {
            if (!_initialized) return;

            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.mKey.wasPressedThisFrame)
                {
                    _audio.ToggleMute();
                }

                if (kb.escapeKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame)
                {
                    if (CurrentState == GameState.Playing) PauseGame();
                    else if (CurrentState == GameState.Paused) ResumeGame();
                }

                if (kb.rKey.wasPressedThisFrame && (CurrentState == GameState.Playing || CurrentState == GameState.Paused || CurrentState == GameState.Victory))
                {
                    RestartGame();
                }
            }

            if (CurrentState == GameState.Title)
            {
                // Gentle live echolocation preview pulsing across the pitch-black entry cavern
                _titleDemoTimer -= Time.deltaTime;
                if (_titleDemoTimer <= 0f)
                {
                    _titleDemoTimer = _titleDemoAlt ? 2.5f : 2.9f;
                    _titleDemoAlt = !_titleDemoAlt;

                    float swayYaw = Mathf.Sin(Time.time * 0.55f) * 14f;
                    Quaternion demoRot = _cave.SpawnRotation * Quaternion.Euler(-2f, swayYaw, 0f);
                    Vector3 fwd = demoRot * Vector3.forward;
                    Vector3 right = demoRot * Vector3.right;
                    Vector3 up = demoRot * Vector3.up;

                    _sonar.EmitFocusedPulse(_cave.SpawnPosition, fwd, right, up);
                }
            }
            else if (CurrentState == GameState.Playing)
            {
                _elapsedTime += Time.deltaTime;
                _ui.UpdateHud(
                    _cave.GetZoneNameAt(_bat.transform.position),
                    _mothsCollected,
                    _cave.Moths.Count,
                    _cave.GetProgress01(_bat.transform.position),
                    _bat.LastEchoDistance,
                    _elapsedTime,
                    _audio.IsMuted,
                    _bat.FocusedReady01,
                    _bat.BurstReady01,
                    _bat.HasMoved && _bat.HasPulsed
                );
            }
        }
    }
}
