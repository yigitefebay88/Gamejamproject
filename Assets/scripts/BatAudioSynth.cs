using System.Collections;
using UnityEngine;

namespace BatEcho
{
    /// <summary>
    /// Procedural Web/Unity-safe audio synthesizer for bat chirps, distance-delayed stereo echoes,
    /// wing thuds, moth chimes, cave ambience, and sanctuary chords. Zero external assets required.
    /// </summary>
    public class BatAudioSynth : MonoBehaviour
    {
        public bool IsMuted { get; private set; }

        private AudioSource _sfxSource;
        private AudioSource _echoSource;
        private AudioSource _ambienceSource;

        private AudioClip _focusedChirp;
        private AudioClip _burstChirp;
        private AudioClip _echoReturn;
        private AudioClip _bumpThud;
        private AudioClip _mothChime;
        private AudioClip _exitChord;
        private AudioClip _caveAmbience;

        private const int SampleRate = 44100;

        public void Initialize()
        {
            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;

            _echoSource = gameObject.AddComponent<AudioSource>();
            _echoSource.playOnAwake = false;
            _echoSource.spatialBlend = 0f;

            _ambienceSource = gameObject.AddComponent<AudioSource>();
            _ambienceSource.playOnAwake = false;
            _ambienceSource.loop = true;
            _ambienceSource.volume = 0.22f;
            _ambienceSource.spatialBlend = 0f;

            _focusedChirp = BuildChirpClip("BatFocusedChirp", 0.095f, 3600f, 1280f, 0.42f, 0.14f);
            _burstChirp = BuildBurstClip("BatBurstChirp", 0.34f);
            _echoReturn = BuildChirpClip("BatEchoReturn", 0.13f, 2350f, 1020f, 0.30f, 0.08f);
            _bumpThud = BuildThudClip("BatBumpThud", 0.18f);
            _mothChime = BuildChimeClip("BatMothChime", 0.65f, new float[] { 880f, 1318.5f, 1760f });
            _exitChord = BuildChimeClip("BatExitChord", 1.85f, new float[] { 261.63f, 392f, 523.25f, 659.25f });
            _caveAmbience = BuildAmbienceClip("CaveAmbience", 6.0f);

            _ambienceSource.clip = _caveAmbience;
            _ambienceSource.Play();
        }

        public void ToggleMute()
        {
            IsMuted = !IsMuted;
            AudioListener.volume = IsMuted ? 0f : 1f;
        }

        public void PlayFocusedPulse(PulseReport report)
        {
            if (IsMuted) return;
            _sfxSource.panStereo = 0f;
            _sfxSource.pitch = Random.Range(0.95f, 1.07f);
            _sfxSource.PlayOneShot(_focusedChirp, 0.58f);

            if (report.hitAnything)
            {
                float delay1 = Mathf.Clamp(report.closestDistance * 0.028f, 0.07f, 0.95f);
                float vol1 = Mathf.Lerp(0.42f, 0.09f, Mathf.Clamp01(report.closestDistance / 36f));
                StartCoroutine(PlayEchoDelayed(delay1, vol1, report.closestPan, Random.Range(0.88f, 1.02f)));

                // Soft second cavern bounce based on average wall distance
                if (report.averageDistance > report.closestDistance + 2.5f)
                {
                    float delay2 = Mathf.Clamp(report.averageDistance * 0.036f, delay1 + 0.11f, 1.35f);
                    float vol2 = Mathf.Lerp(0.20f, 0.04f, Mathf.Clamp01(report.averageDistance / 40f));
                    StartCoroutine(PlayEchoDelayed(delay2, vol2, -report.closestPan * 0.45f, 0.78f));
                }
            }
        }

        public void PlayOmniBurst(PulseReport report)
        {
            if (IsMuted) return;
            _sfxSource.panStereo = 0f;
            _sfxSource.pitch = Random.Range(0.96f, 1.04f);
            _sfxSource.PlayOneShot(_burstChirp, 0.62f);

            if (report.hitAnything)
            {
                float delay1 = Mathf.Clamp(report.averageDistance * 0.03f, 0.14f, 0.85f);
                StartCoroutine(PlayEchoDelayed(delay1, 0.24f, report.closestPan * 0.5f, 0.72f));
                StartCoroutine(PlayEchoDelayed(delay1 + 0.26f, 0.11f, -report.closestPan * 0.3f, 0.58f));
            }
        }

        public void PlayBump(float intensity)
        {
            if (IsMuted) return;
            _sfxSource.panStereo = 0f;
            _sfxSource.pitch = Random.Range(0.85f, 1.1f);
            _sfxSource.PlayOneShot(_bumpThud, Mathf.Clamp01(0.25f + intensity * 0.4f));
        }

        public void PlayMothCollect()
        {
            if (IsMuted) return;
            _sfxSource.panStereo = 0f;
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(_mothChime, 0.55f);
        }

        public void PlayExitVictory()
        {
            if (IsMuted) return;
            _sfxSource.panStereo = 0f;
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(_exitChord, 0.65f);
        }

        private IEnumerator PlayEchoDelayed(float delay, float volume, float pan, float pitch)
        {
            yield return new WaitForSeconds(delay);
            if (!IsMuted && _echoSource != null && _echoReturn != null)
            {
                _echoSource.panStereo = pan;
                _echoSource.pitch = pitch;
                _echoSource.PlayOneShot(_echoReturn, volume);
            }
        }

        private AudioClip BuildChirpClip(string name, float duration, float startFreq, float endFreq, float amp, float harmonic)
        {
            int samples = Mathf.CeilToInt(duration * SampleRate);
            float[] data = new float[samples];
            float phase = 0f;
            float phase2 = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)(samples - 1);
                float freq = Mathf.Lerp(startFreq, endFreq, Mathf.Pow(t, 0.65f));
                phase += (2f * Mathf.PI * freq) / SampleRate;
                phase2 += (2f * Mathf.PI * freq * 1.5f) / SampleRate;

                float attack = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.08f));
                float decay = Mathf.Pow(1f - t, 1.9f);
                float env = attack * decay;

                data[i] = (Mathf.Sin(phase) + Mathf.Sin(phase2) * harmonic) * env * amp;
            }

            var clip = AudioClip.Create(name, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip BuildBurstClip(string name, float duration)
        {
            int samples = Mathf.CeilToInt(duration * SampleRate);
            float[] data = new float[samples];
            float phase = 0f;
            float phaseLow = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)(samples - 1);
                float freq = Mathf.Lerp(1750f, 380f, Mathf.Pow(t, 0.55f));
                float subFreq = Mathf.Lerp(260f, 110f, t);
                phase += (2f * Mathf.PI * freq) / SampleRate;
                phaseLow += (2f * Mathf.PI * subFreq) / SampleRate;

                float env = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.05f)) * Mathf.Pow(1f - t, 1.6f);
                data[i] = (Mathf.Sin(phase) * 0.65f + Mathf.Sin(phaseLow) * 0.55f) * env * 0.45f;
            }

            var clip = AudioClip.Create(name, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip BuildThudClip(string name, float duration)
        {
            int samples = Mathf.CeilToInt(duration * SampleRate);
            float[] data = new float[samples];
            float phase = 0f;
            var rng = new System.Random(101);

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)(samples - 1);
                float freq = Mathf.Lerp(130f, 48f, t);
                phase += (2f * Mathf.PI * freq) / SampleRate;
                float noise = ((float)rng.NextDouble() * 2f - 1f) * 0.18f * Mathf.Pow(1f - t, 3.2f);
                float env = Mathf.Pow(1f - t, 2.5f);
                data[i] = (Mathf.Sin(phase) * env + noise) * 0.55f;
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
                    float startOffset = k * 0.08f;
                    if (t < startOffset) continue;
                    float localT = (t - startOffset) / Mathf.Max(0.01f, 1f - startOffset);
                    phases[k] += (2f * Mathf.PI * freqs[k]) / SampleRate;
                    float env = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(localT / 0.04f)) * Mathf.Pow(1f - localT, 1.85f);
                    sum += Mathf.Sin(phases[k]) * env;
                }
                data[i] = (sum / freqs.Length) * 0.65f;
            }

            var clip = AudioClip.Create(name, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip BuildAmbienceClip(string name, float duration)
        {
            int samples = Mathf.CeilToInt(duration * SampleRate);
            float[] data = new float[samples];
            var rng = new System.Random(7);
            float lp = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)samples;
                float angle = t * Mathf.PI * 2f;
                // Seamless low cavern air resonance
                float drone = Mathf.Sin(angle * 220f) * 0.008f + Mathf.Sin(angle * 165f) * 0.015f;
                float sub = Mathf.Sin(angle * 2f) * 0.5f + 0.5f;
                float white = (float)rng.NextDouble() * 2f - 1f;
                lp = Mathf.Lerp(lp, white, 0.012f);
                data[i] = (drone + lp * (0.28f + sub * 0.14f)) * 0.35f;
            }

            var clip = AudioClip.Create(name, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
