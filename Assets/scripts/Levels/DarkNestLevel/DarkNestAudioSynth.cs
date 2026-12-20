using System.Collections;
using UnityEngine;
using Yanki.Core;

namespace Yanki.Levels.DarkNestLevel
{
    /// <summary>
    /// Procedural audio synthesizer for the dark nest level:
    /// human shout + stereo echo returns, continuous repellent spray hiss,
    /// owl hoot/screech, treasure chimes, tension pulse, and ambience.
    /// </summary>
    public class DarkNestAudioSynth : MonoBehaviour
    {
        public bool IsMuted { get; private set; }

        private AudioSource _sfxSource;
        private AudioSource _echoSource;
        private AudioSource _spraySource;
        private AudioSource _ambienceSource;
        private AudioSource _tensionSource;
        private AudioSource _oceanSurfSource;

        private AudioClip _humanShoutClip;
        private AudioClip _wideShoutClip;
        private AudioClip _echoShoutClip;
        private AudioClip _sprayLoopClip;
        private AudioClip _owlHootClip;
        private AudioClip _owlScreechClip;
        private AudioClip _treasureChime;
        private AudioClip _damageThud;
        private AudioClip _unlockChime;
        private AudioClip _portcullisClip;
        private AudioClip _victoryChord;
        private AudioClip _rockCrackClip;
        private AudioClip _windFallClip;
        private AudioClip _landingThudClip;
        private AudioClip _giantBellClip;
        private AudioClip _chainBreakClip;
        private AudioClip _oceanSurfClip;
        private AudioClip _oceanSplashClip;
        private AudioClip _grassStepClip;
        private AudioClip _uiClickClip;
        private AudioClip _ambienceClip;
        private AudioClip _tensionClip;

        private const int SampleRate = 44100;
        private const float BaseAmbienceVolume = 0.38f;
        private const float DuckedAmbienceVolume = 0.06f;
        private const float MaxThreatVolume = 0.62f;

        public void Initialize()
        {
            _sfxSource = CreateSource(false, 1f);
            _echoSource = CreateSource(false, 1f);
            _spraySource = CreateSource(true, 0.45f);
            _ambienceSource = CreateSource(true, BaseAmbienceVolume);
            _tensionSource = CreateSource(true, 0f);
            _oceanSurfSource = CreateSource(true, 0.34f);

            _humanShoutClip = BuildVocalShoutClip("HumanShout", 0.32f, 220f, 340f, 260f, 0.65f);
            _wideShoutClip = BuildVocalShoutClip("WideShout", 0.44f, 180f, 290f, 195f, 0.72f);
            _echoShoutClip = BuildVocalShoutClip("EchoShout", 0.26f, 280f, 210f, 190f, 0.40f);
            _sprayLoopClip = BuildSprayLoopClip("SprayLoop", 1.2f);
            _owlHootClip = BuildOwlHootClip("OwlHoot", 0.75f);
            _owlScreechClip = Resources.Load<AudioClip>("Audio/owl_death") ?? BuildOwlScreechClip("OwlScreech", 0.55f);
            _treasureChime = BuildChimeClip("TreasureChime", 0.68f, new[] { 784f, 1046.5f, 1568f });
            _unlockChime = BuildChimeClip("ExitUnlockChime", 1.0f, new[] { 523.25f, 659.25f, 783.99f, 1046.5f });
            _portcullisClip = BuildPortcullisGrindClip("PortcullisRaise", 2.5f);
            _damageThud = BuildThudClip("DamageThud", 0.28f);
            _rockCrackClip = BuildRockCrackClip("RockCrack", 0.85f);
            _windFallClip = BuildWindFallClip("WindFall", 2.2f);
            _landingThudClip = BuildThudClip("LandingThud", 0.52f);
            _giantBellClip = BuildGiantBellClip("GiantBell", 3.6f);
            _chainBreakClip = BuildRockCrackClip("ChainBreak", 0.62f);
            _oceanSurfClip = BuildOceanSurfLoopClip("OceanSurf", 6.0f);
            _oceanSplashClip = BuildRockCrackClip("OceanSplash", 0.55f);
            _grassStepClip = BuildGrassStepClip("GrassStep", 0.19f);
            _uiClickClip = BuildUiClickClip("UiClick", 0.075f);
            _victoryChord = BuildChimeClip("VictoryChord", 1.9f, new[] { 261.63f, 329.63f, 392f, 523.25f, 659.25f });
            _ambienceClip = Resources.Load<AudioClip>("Audio/threat_parade") ?? BuildAmbienceClip("DarkAmbience", 6.0f);
            _tensionClip = Resources.Load<AudioClip>("Audio/bg_drone") ?? BuildTensionLoopClip("TensionLoop", 2.0f);

            _spraySource.clip = _sprayLoopClip;
            _ambienceSource.clip = _ambienceClip;
            _ambienceSource.Play();

            _tensionSource.clip = _tensionClip;
            _tensionSource.Play();

            _oceanSurfSource.clip = _oceanSurfClip;
        }

        public void SetOceanAmbience(bool active)
        {
            if (_oceanSurfSource == null) return;
            if (active && !_oceanSurfSource.isPlaying) _oceanSurfSource.Play();
            else if (!active && _oceanSurfSource.isPlaying) _oceanSurfSource.Stop();
        }

        private AudioSource CreateSource(bool loop, float vol)
        {
            var src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = loop;
            src.volume = vol;
            src.spatialBlend = 0f;
            return src;
        }

        public void ToggleMute()
        {
            IsMuted = !IsMuted;
            AudioListener.volume = IsMuted ? 0f : 1f;
        }

        public void SetThreatIntensity(float blend01)
        {
            float t = Mathf.Clamp01(blend01);
            if (_tensionSource != null)
            {
                _tensionSource.volume = Mathf.Lerp(0f, MaxThreatVolume, t);
            }
            if (_ambienceSource != null)
            {
                _ambienceSource.volume = Mathf.Lerp(BaseAmbienceVolume, DuckedAmbienceVolume, Mathf.Clamp01(t * 1.4f));
            }
        }

        public void SetSpraying(bool active)
        {
            if (_spraySource == null) return;
            if (active && !_spraySource.isPlaying) _spraySource.Play();
            else if (!active && _spraySource.isPlaying) _spraySource.Stop();
        }

        /// <summary>
        /// Freezes the looping beds while the pause panel is open. One-shot SFX are left
        /// alone so a hit that already started is not cut off mid-tail.
        /// </summary>
        public void SetPaused(bool paused)
        {
            SetLoopPaused(_ambienceSource, paused);
            SetLoopPaused(_tensionSource, paused);
            SetLoopPaused(_oceanSurfSource, paused);
            SetLoopPaused(_spraySource, paused);
        }

        private static void SetLoopPaused(AudioSource src, bool paused)
        {
            if (src == null) return;
            if (paused)
            {
                if (src.isPlaying) src.Pause();
            }
            else if (!src.isPlaying && src.clip != null && src.time > 0f)
            {
                src.UnPause();
            }
        }

        /// <summary>
        /// The F shout is silent by design: the pulse is read through the dot cloud only, so no
        /// vocal clip and no echo returns are played. Kept as a no-op so every caller stays valid.
        /// </summary>
        public void PlayHumanShout(PulseReport report)
        {
        }

        public void PlayWideShout(PulseReport report)
        {
            if (IsMuted) return;
            _sfxSource.panStereo = 0f;
            _sfxSource.pitch = Random.Range(0.92f, 1.02f);
            _sfxSource.PlayOneShot(_wideShoutClip, 0.78f);

            ScheduleEchoes(report);
        }

        private void ScheduleEchoes(PulseReport report)
        {
            if (!report.hitAnything) return;
            float delay1 = Mathf.Clamp(report.closestDistance * 0.025f, 0.09f, 0.75f);
            float vol1 = Mathf.Lerp(0.32f, 0.08f, Mathf.Clamp01(report.closestDistance / 34f));
            StartCoroutine(PlayEchoDelayed(delay1, vol1, report.closestPan, Random.Range(0.92f, 1.05f)));

            float delay2 = Mathf.Clamp(report.averageDistance * 0.036f, delay1 + 0.14f, 1.15f);
            StartCoroutine(PlayEchoDelayed(delay2, vol1 * 0.5f, -report.closestPan * 0.5f, 0.82f));
        }

        private IEnumerator PlayEchoDelayed(float delay, float volume, float pan, float pitch)
        {
            yield return new WaitForSeconds(delay);
            if (!IsMuted && _echoSource != null && _echoShoutClip != null)
            {
                _echoSource.panStereo = pan;
                _echoSource.pitch = pitch;
                _echoSource.PlayOneShot(_echoShoutClip, volume);
            }
        }

        public void PlayOwlAlert()
        {
            if (IsMuted) return;
            _sfxSource.panStereo = 0f;
            _sfxSource.pitch = Random.Range(0.93f, 1.05f);
            _sfxSource.PlayOneShot(_owlHootClip, 0.58f);
        }

        public void PlayOwlRetreatScreech()
        {
            if (IsMuted) return;
            _sfxSource.panStereo = 0f;
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(_owlScreechClip, 0.70f);
        }

        public void PlayTreasureCollect()
        {
            if (IsMuted) return;
            _sfxSource.panStereo = 0f;
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(_treasureChime, 0.62f);
        }

        public void PlayExitUnlocked()
        {
            if (IsMuted) return;
            _sfxSource.panStereo = 0f;
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(_unlockChime, 0.62f);
            if (_portcullisClip != null)
                _echoSource.PlayOneShot(_portcullisClip, 0.78f);
        }

        public void PlayDamage()
        {
            if (IsMuted) return;
            _sfxSource.panStereo = 0f;
            _sfxSource.pitch = 0.9f;
            _sfxSource.PlayOneShot(_damageThud, 0.75f);
        }

        public void PlayVictory()
        {
            if (IsMuted) return;
            _sfxSource.panStereo = 0f;
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(_victoryChord, 0.68f);
        }

        public void PlayDistantOwlHoot()
        {
            if (IsMuted) return;
            _echoSource.panStereo = 0.25f;
            _echoSource.pitch = 0.88f;
            _echoSource.PlayOneShot(_owlHootClip, 0.24f);
        }

        public void PlayRockCrack()
        {
            if (IsMuted) return;
            _sfxSource.panStereo = 0f;
            _sfxSource.pitch = 0.96f;
            _sfxSource.PlayOneShot(_rockCrackClip, 0.85f);
        }

        public void PlayWindFall()
        {
            if (IsMuted) return;
            _echoSource.panStereo = 0f;
            _echoSource.pitch = 1f;
            _echoSource.PlayOneShot(_windFallClip, 0.72f);
        }

        public void PlayLandingThud()
        {
            if (IsMuted) return;
            _sfxSource.panStereo = 0f;
            _sfxSource.pitch = 0.74f;
            _sfxSource.PlayOneShot(_landingThudClip, 0.88f);
        }

        public void PlayGiantBellToll()
        {
            if (IsMuted) return;
            _echoSource.panStereo = 0f;
            _echoSource.pitch = Random.Range(0.97f, 1.03f);
            _echoSource.PlayOneShot(_giantBellClip, 0.82f);
        }

        public void PlayChainBreak()
        {
            if (IsMuted) return;
            _sfxSource.panStereo = 0f;
            _sfxSource.pitch = 1.38f;
            _sfxSource.PlayOneShot(_chainBreakClip, 0.85f);
            _echoSource.PlayOneShot(_treasureChime, 0.55f);
        }

        public void PlayOceanSplash()
        {
            if (IsMuted) return;
            _sfxSource.panStereo = 0f;
            _sfxSource.pitch = 0.78f;
            _sfxSource.PlayOneShot(_oceanSplashClip, 0.88f);
        }

        public void PlayGrassStep(bool sprint)
        {
            if (IsMuted || _grassStepClip == null) return;
            _sfxSource.panStereo = Random.Range(-0.18f, 0.18f);
            _sfxSource.pitch = sprint ? Random.Range(1.06f, 1.16f) : Random.Range(0.92f, 1.04f);
            _sfxSource.PlayOneShot(_grassStepClip, sprint ? 0.42f : 0.34f);
        }

        public void PlayBeaconIgnite()
        {
            if (IsMuted) return;
            _sfxSource.panStereo = 0f;
            _sfxSource.pitch = 1.05f;
            _sfxSource.PlayOneShot(_unlockChime, 0.65f);
        }

        /// <summary>
        /// Short, soft sonar blip for menu and HUD buttons: a two-tone rise with a fast decay,
        /// quiet enough to sit under the ambience and never mask a shout echo.
        /// </summary>
        public void PlayUiClick()
        {
            if (IsMuted || _uiClickClip == null) return;
            _sfxSource.panStereo = 0f;
            _sfxSource.pitch = Random.Range(0.97f, 1.03f);
            _sfxSource.PlayOneShot(_uiClickClip, 0.30f);
        }

        private AudioClip BuildVocalShoutClip(string name, float duration, float fStart, float fPeak, float fEnd, float amp)
        {
            int samples = Mathf.CeilToInt(duration * SampleRate);
            float[] data = new float[samples];
            float p1 = 0f, p2 = 0f, p3 = 0f, p4 = 0f;
            var rng = new System.Random(44);

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)(samples - 1);
                // Pitch arc like an energetic "HEY!" shout
                float freq = t < 0.25f
                    ? Mathf.Lerp(fStart, fPeak, t / 0.25f)
                    : Mathf.Lerp(fPeak, fEnd, (t - 0.25f) / 0.75f);

                p1 += 2f * Mathf.PI * freq / SampleRate;
                p2 += 2f * Mathf.PI * (freq * 2.0f) / SampleRate;
                p3 += 2f * Mathf.PI * (freq * 3.1f) / SampleRate;
                p4 += 2f * Mathf.PI * (freq * 4.7f) / SampleRate;

                float vocal =
                    Mathf.Sin(p1) * 0.45f +
                    Mathf.Sin(p2) * 0.28f +
                    Mathf.Sin(p3) * 0.18f +
                    Mathf.Sin(p4) * 0.09f;
                float breath = ((float)rng.NextDouble() * 2f - 1f) * 0.16f * Mathf.Exp(-t * 4.5f);

                float env = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.09f)) * Mathf.Pow(1f - t, 1.35f);
                data[i] = Mathf.Clamp((vocal + breath) * env * amp * 1.25f, -0.95f, 0.95f);
            }

            var clip = AudioClip.Create(name, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip BuildSprayLoopClip(string name, float duration)
        {
            int samples = Mathf.CeilToInt(duration * SampleRate);
            float[] data = new float[samples];
            var rng = new System.Random(19);
            float prev = 0f;

            for (int i = 0; i < samples; i++)
            {
                float white = (float)rng.NextDouble() * 2f - 1f;
                // Crisp high-passed aerosol hiss
                float hp = white - prev * 0.72f;
                prev = white;
                float mod = 0.88f + 0.12f * Mathf.Sin(i * 0.008f);
                data[i] = Mathf.Clamp(hp * 0.28f * mod, -0.8f, 0.8f);
            }

            var clip = AudioClip.Create(name, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip BuildOwlHootClip(string name, float duration)
        {
            int samples = Mathf.CeilToInt(duration * SampleRate);
            float[] data = new float[samples];
            float p = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)(samples - 1);
                float env = 0f;
                float freq = 420f;
                if (t < 0.34f)
                {
                    float u = t / 0.34f;
                    freq = Mathf.Lerp(510f, 380f, u);
                    env = Mathf.Sin(u * Mathf.PI);
                }
                else if (t > 0.44f)
                {
                    float u = (t - 0.44f) / 0.56f;
                    freq = Mathf.Lerp(470f, 315f, u);
                    env = Mathf.Sin(u * Mathf.PI) * 0.9f;
                }
                p += 2f * Mathf.PI * freq / SampleRate;
                data[i] = (Mathf.Sin(p) * 0.85f + Mathf.Sin(p * 2f) * 0.15f) * env * 0.52f;
            }

            var clip = AudioClip.Create(name, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip BuildOwlScreechClip(string name, float duration)
        {
            int samples = Mathf.CeilToInt(duration * SampleRate);
            float[] data = new float[samples];
            float p = 0f;
            var rng = new System.Random(55);

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)(samples - 1);
                float freq = Mathf.Lerp(1950f, 640f, Mathf.Pow(t, 0.7f)) + Mathf.Sin(t * 75f) * 65f;
                p += 2f * Mathf.PI * freq / SampleRate;
                float grit = ((float)rng.NextDouble() * 2f - 1f) * 0.2f;
                float env = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.05f)) * Mathf.Pow(1f - t, 1.4f);
                data[i] = Mathf.Clamp((Mathf.Sin(p) * 0.7f + Mathf.Sin(p * 1.9f) * 0.25f + grit) * env * 0.58f, -0.9f, 0.9f);
            }

            var clip = AudioClip.Create(name, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip BuildChimeClip(string name, float duration, float[] freqs)
        {
            int samples = Mathf.CeilToInt(duration * SampleRate);
            float[] data = new float[samples];
            float[] phases = new float[freqs.Length];

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)(samples - 1);
                float sum = 0f;
                for (int k = 0; k < freqs.Length; k++)
                {
                    float offset = k * 0.07f;
                    if (t < offset) continue;
                    float lt = (t - offset) / Mathf.Max(0.01f, 1f - offset);
                    phases[k] += 2f * Mathf.PI * freqs[k] / SampleRate;
                    float env = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(lt / 0.04f)) * Mathf.Pow(1f - lt, 1.8f);
                    sum += Mathf.Sin(phases[k]) * env;
                }
                data[i] = (sum / freqs.Length) * 0.65f;
            }

            var clip = AudioClip.Create(name, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip BuildPortcullisGrindClip(string name, float duration)
        {
            int samples = Mathf.CeilToInt(duration * SampleRate);
            float[] data = new float[samples];
            var rng = new System.Random(73);
            float lp = 0f;
            float p1 = 0f, p2 = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)(samples - 1);
                // Heavy iron chain clanks + low stone/iron rumble as the portcullis hoists open
                float clank = Mathf.Pow(Mathf.Abs(Mathf.Sin(t * Mathf.PI * 15f)), 8f);
                float rumbleFreq = 62f + Mathf.Sin(t * 23f) * 12f;
                p1 += 2f * Mathf.PI * rumbleFreq / SampleRate;
                p2 += 2f * Mathf.PI * (rumbleFreq * 3.17f) / SampleRate;

                float white = (float)rng.NextDouble() * 2f - 1f;
                lp = Mathf.Lerp(lp, white, 0.08f);
                float scrape = lp * (0.45f + 0.55f * clank);
                float metallic = (Mathf.Sin(p1) * 0.45f + Mathf.Sin(p2) * 0.20f) * (0.5f + 0.5f * clank);

                // Final heavy overhead clunk at t ~ 0.92
                float thud = Mathf.Exp(-Mathf.Pow((t - 0.92f) / 0.032f, 2f)) * Mathf.Sin(t * Mathf.PI * 2f * 78f) * 0.65f;
                float env = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.08f)) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - t) / 0.12f));
                data[i] = Mathf.Clamp((scrape * 0.55f + metallic * 0.55f) * env + thud, -0.95f, 0.95f);
            }

            var clip = AudioClip.Create(name, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip BuildOceanSurfLoopClip(string name, float duration)
        {
            int samples = Mathf.CeilToInt(duration * SampleRate);
            float[] data = new float[samples];
            var rng = new System.Random(108);
            float lp = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)samples;
                float white = (float)rng.NextDouble() * 2f - 1f;
                // Smooth swelling ocean waves crashing and receding every 3 seconds
                float swell = 0.35f + 0.65f * Mathf.Pow(0.5f - 0.5f * Mathf.Cos(t * Mathf.PI * 4f), 1.4f);
                lp = Mathf.Lerp(lp, white, Mathf.Lerp(0.018f, 0.085f, swell));
                data[i] = Mathf.Clamp(lp * swell * 0.75f, -0.85f, 0.85f);
            }

            var clip = AudioClip.Create(name, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip BuildGiantBellClip(string name, float duration)
        {
            int samples = Mathf.CeilToInt(duration * SampleRate);
            float[] data = new float[samples];
            float[] freqs = { 130.81f, 196.00f, 261.63f, 311.13f, 523.25f };
            float[] amps =  { 0.45f,   0.26f,   0.22f,   0.14f,   0.09f };
            float[] phases = new float[freqs.Length];

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)(samples - 1);
                float strike = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.015f));
                float sum = 0f;
                for (int k = 0; k < freqs.Length; k++)
                {
                    phases[k] += 2f * Mathf.PI * freqs[k] / SampleRate;
                    float decay = Mathf.Exp(-t * (1.1f + k * 0.55f));
                    sum += Mathf.Sin(phases[k]) * amps[k] * decay;
                }
                data[i] = Mathf.Clamp(sum * strike * 0.92f, -0.95f, 0.95f);
            }

            var clip = AudioClip.Create(name, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip BuildRockCrackClip(string name, float duration)
        {
            int samples = Mathf.CeilToInt(duration * SampleRate);
            float[] data = new float[samples];
            var rng = new System.Random(91);
            float lp = 0f;
            float p = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)(samples - 1);
                float white = (float)rng.NextDouble() * 2f - 1f;
                lp = Mathf.Lerp(lp, white, 0.22f);

                float crackEnv = Mathf.Exp(-t * 14f) + 0.65f * Mathf.Exp(-Mathf.Pow((t - 0.14f) / 0.035f, 2f));
                p += 2f * Mathf.PI * Mathf.Lerp(95f, 38f, t) / SampleRate;
                float rumble = Mathf.Sin(p) * Mathf.Exp(-t * 3.4f);

                data[i] = Mathf.Clamp(white * crackEnv * 0.72f + lp * 0.45f * Mathf.Exp(-t * 4f) + rumble * 0.55f, -0.95f, 0.95f);
            }

            var clip = AudioClip.Create(name, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip BuildWindFallClip(string name, float duration)
        {
            int samples = Mathf.CeilToInt(duration * SampleRate);
            float[] data = new float[samples];
            var rng = new System.Random(37);
            float lp = 0f;
            float prev = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)(samples - 1);
                float white = (float)rng.NextDouble() * 2f - 1f;
                lp = Mathf.Lerp(lp, white, Mathf.Lerp(0.03f, 0.14f, t));
                float band = lp - prev * 0.75f;
                prev = lp;

                float env = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.25f)) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - t) / 0.18f));
                float rush = Mathf.Lerp(0.25f, 1.0f, t * t);
                data[i] = Mathf.Clamp(band * 1.4f * rush * env, -0.9f, 0.9f);
            }

            var clip = AudioClip.Create(name, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip BuildThudClip(string name, float duration)
        {
            int samples = Mathf.CeilToInt(duration * SampleRate);
            float[] data = new float[samples];
            float p = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)(samples - 1);
                float freq = Mathf.Lerp(150f, 44f, t);
                p += 2f * Mathf.PI * freq / SampleRate;
                data[i] = Mathf.Sin(p) * Mathf.Pow(1f - t, 2.2f) * 0.72f;
            }
            var clip = AudioClip.Create(name, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>
        /// A short grass rustle: two cascaded low passes over noise for the leafy band,
        /// plus a soft low thump so the step still has weight under the swish.
        /// </summary>
        private AudioClip BuildGrassStepClip(string name, float duration)
        {
            int samples = Mathf.CeilToInt(duration * SampleRate);
            float[] data = new float[samples];
            float lp = 0f;
            float lp2 = 0f;
            var rng = new System.Random(20261219);
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)(samples - 1);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (noise - lp) * 0.12f;
                lp2 += (lp - lp2) * 0.12f;
                float rustle = lp2;

                float freq = Mathf.Lerp(120f, 62f, t);
                float thump = Mathf.Sin(2f * Mathf.PI * freq * i / SampleRate);

                float env = Mathf.Pow(1f - t, 2.6f) * Mathf.Min(1f, t * 26f);
                data[i] = (rustle * 0.85f + thump * 0.22f) * env * 0.62f;
            }
            var clip = AudioClip.Create(name, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip BuildUiClickClip(string name, float duration)
        {
            int samples = Mathf.CeilToInt(duration * SampleRate);
            float[] data = new float[samples];
            var rng = new System.Random(778821);
            float lp = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)(samples - 1);
                // Two-tone rise: 880 Hz settling to 1320 Hz, so it reads as a soft sonar tick.
                float freq = Mathf.Lerp(880f, 1320f, Mathf.Sqrt(t));
                float tone = Mathf.Sin(2f * Mathf.PI * freq * i / SampleRate);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (noise - lp) * 0.35f;
                float env = Mathf.Pow(1f - t, 3.2f) * Mathf.Min(1f, t * 40f);
                data[i] = (tone * 0.82f + lp * 0.18f) * env * 0.34f;
            }
            var clip = AudioClip.Create(name, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip BuildAmbienceClip(string name, float duration)
        {
            int samples = Mathf.CeilToInt(duration * SampleRate);
            float[] data = new float[samples];
            var rng = new System.Random(11);
            float lp = 0f;
            for (int i = 0; i < samples; i++)
            {
                float angle = (i / (float)samples) * Mathf.PI * 2f;
                float drone = Mathf.Sin(angle * 198f) * 0.012f + Mathf.Sin(angle * 132f) * 0.018f;
                float white = (float)rng.NextDouble() * 2f - 1f;
                lp = Mathf.Lerp(lp, white, 0.01f);
                data[i] = (drone + lp * 0.25f) * 0.35f;
            }
            var clip = AudioClip.Create(name, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip BuildTensionLoopClip(string name, float duration)
        {
            int samples = Mathf.CeilToInt(duration * SampleRate);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)samples;
                // Low eerie heartbeat-like pulse when the owl is in view
                float beat1 = Mathf.Exp(-Mathf.Pow((t - 0.15f) / 0.055f, 2f));
                float beat2 = Mathf.Exp(-Mathf.Pow((t - 0.30f) / 0.050f, 2f)) * 0.65f;
                float pulse = Mathf.Sin(t * Mathf.PI * 2f * 92f) * (beat1 + beat2);
                data[i] = pulse * 0.55f;
            }
            var clip = AudioClip.Create(name, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
