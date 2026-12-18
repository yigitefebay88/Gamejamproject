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
        private DarkNestMapBuilder _map;
        private PlayerController _player;
        private OwlEnemy _owl;
        private DarkNestAudioSynth _audio;
        private DarkNestUI _ui;

        private const string PrefMouseSens = "Yanki_MouseSens";
        private const string PrefMuted = "Yanki_Muted";
        private const string PrefBestTime = "Yanki_BestTime";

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

            // Sonar Point Cloud System
            var sonarGo = new GameObject("SonarDotSystem");
            sonarGo.transform.SetParent(transform, false);
            _sonar = sonarGo.AddComponent<SonarDotSystem>();
            _sonar.Initialize(sonarDotMaterial, waveRingMaterial);

            // Single Dark Nest Level Map
            var mapGo = new GameObject("DarkNestMap");
            mapGo.transform.SetParent(transform, false);
            _map = mapGo.AddComponent<DarkNestMapBuilder>();
            _map.Build(blackOccluderMaterial, waveRingMaterial);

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
                _ui?.ShowToast("Prens Baykuş uzaklaştırıldı! (5 sn)", new Color(0.45f, 1.0f, 0.88f, 1f), 2.4f);
            };
            _owl.OnOwlRespawned += () =>
            {
                _audio.PlayOwlAlert();
                _ui?.ShowToast("Prens Baykuş yeniden doğdu!", new Color(1.0f, 0.34f, 0.28f, 1f), 1.8f);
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
            _player.OnWideBurstEmitted += r => _audio.PlayWideShout(r);
            _player.OnSprayStateChanged += spraying => _audio.SetSpraying(spraying);
            _player.OnDamaged += _ =>
            {
                _audio.PlayDamage();
                _ui?.FlashDamage();
                _ui?.ShowToast("Baykuş saldırdı!", new Color(1.0f, 0.25f, 0.22f, 1f), 1.4f);
            };
            _player.OnDied += HandleDefeat;

            _owl.SetPlayerReference(_player);
            _owl.SetActive(false);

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
            _mainCam.backgroundColor = Color.black;
            _mainCam.nearClipPlane = 0.08f;
            _mainCam.farClipPlane = 180f;
            _mainCam.allowHDR = true;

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

        public void StartLevel()
        {
            _sonar.ClearAllDots();
            for (int i = 0; i < _map.Treasures.Count; i++)
            {
                _map.Treasures[i].ResetTreasure();
            }
            _stolenCount = 0;
            _exitUnlocked = false;
            _part1TreasureGrabbed = false;
            _enteredCode = "";
            _elapsed = 0f;
            _isNewRecord = false;
            _map.ExitZone.SetUnlocked(false);
            _map.CodeGate?.ResetGate();
            _player.PlaceAt(_map.PlayerSpawnPosition, _map.PlayerSpawnYaw);
            _owl.ResetOwl();
            _owl.SetActive(false);
            _player.SetSprayVisible(true);
            _player.SetControlEnabled(true);

            State = LevelState.Playing;
            _ui.SetState(State);
            _player.TriggerWelcomeShout();
        }

        public void ReturnToMainMenu()
        {
            _sonar.ClearAllDots();
            for (int i = 0; i < _map.Treasures.Count; i++)
            {
                _map.Treasures[i].ResetTreasure();
            }
            _stolenCount = 0;
            _exitUnlocked = false;
            _part1TreasureGrabbed = false;
            _enteredCode = "";
            _elapsed = 0f;
            _isNewRecord = false;
            _titleDemoTimer = 0.25f;
            _map.ExitZone.SetUnlocked(false);
            _map.CodeGate?.ResetGate();
            _audio.SetSpraying(false);
            _audio.SetThreatIntensity(0f);

            _owl.ResetOwl();
            _owl.SetActive(false);
            _player.PlaceAt(_map.PlayerSpawnPosition, _map.PlayerSpawnYaw);
            _player.SetControlEnabled(false);
            _player.SetSprayVisible(false);

            State = LevelState.Title;
            _ui.SetState(State);
            _ui.RefreshMenuData();
            PositionTitleCamera(Time.time);
            _sonar.EmitCastleEntranceCloud(-13f, 3.8f);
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
            State = LevelState.Playing;
            _ui.SetState(State);
            _player.SetControlEnabled(true);
        }

        public void PauseLevel()
        {
            if (State != LevelState.Playing) return;
            State = LevelState.Paused;
            _audio.SetSpraying(false);
            _ui.SetState(State);
            _player.SetControlEnabled(false);
        }

        public void RestartLevel()
        {
            _sonar.ClearAllDots();
            for (int i = 0; i < _map.Treasures.Count; i++)
            {
                _map.Treasures[i].ResetTreasure();
            }
            _stolenCount = 0;
            _exitUnlocked = false;
            _part1TreasureGrabbed = false;
            _enteredCode = "";
            _elapsed = 0f;
            _map.ExitZone.SetUnlocked(false);
            _map.CodeGate?.ResetGate();
            _audio.SetSpraying(false);
            _audio.SetThreatIntensity(0f);

            _player.PlaceAt(_map.PlayerSpawnPosition, _map.PlayerSpawnYaw);
            _owl.ResetOwl();
            _owl.SetActive(false);
            _player.SetSprayVisible(true);
            _player.SetControlEnabled(true);

            State = LevelState.Playing;
            _ui.SetState(State);
            _player.TriggerWelcomeShout();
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
                    _owl.SetActive(true);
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
            State = LevelState.Victory;
            _audio.SetSpraying(false);
            _audio.SetThreatIntensity(0f);
            _audio.PlayVictory();
            _owl.SetActive(false);
            _player.SetControlEnabled(false);
            _player.SetSprayVisible(false);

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
            State = LevelState.Defeat;
            _audio.SetSpraying(false);
            _audio.SetThreatIntensity(0f);
            _owl.SetActive(false);
            _player.SetControlEnabled(false);
            _player.SetSprayVisible(false);
            _ui.SetEndScreen(false, _elapsed, _stolenCount, _map.Treasures.Count, _player.ShoutsEmitted, _bestTime, false);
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
                if (kb.rKey.wasPressedThisFrame && State != LevelState.Title && State != LevelState.CodeEntry)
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
        }

        private string GetCurrentMissionText()
        {
            if (_map.CodeGate != null && !_map.CodeGate.IsUnlocked)
                return "KISIM 1/3: F ile duvarlardaki 4 renkli rakamı bul, kapıyı aç";
            if (!_part1TreasureGrabbed)
                return "KISIM 1/3: Açılan demir kapıdan geçip ilk hazineyi al";
            if (_exitUnlocked)
                return "KISIM 3/3: Güney çıkış kapısından kaç!";
            if (_stolenCount < 3)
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
                HandleVictory();
            }
        }
    }
}
