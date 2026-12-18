using UnityEngine;
using Yanki.Core;

namespace Yanki.Levels.DarkNestLevel
{
    /// <summary>
    /// Escape gate at the start of the dark level. Activates once the player steals enough treasures.
    /// </summary>
    public class LevelExitZone : MonoBehaviour
    {
        public bool IsUnlocked { get; private set; }

        private Material _ringMat;
        private Transform _ringVisual;
        private float _pulseTimer = 0.5f;
        private float _ringAge = 99f;

        public void Initialize(Material waveRingMat)
        {
            if (waveRingMat != null)
            {
                _ringMat = new Material(waveRingMat);
                _ringMat.SetColor("_Color", new Color(0.40f, 1.0f, 0.82f, 0.35f));

                var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                sphere.name = "ExitPulseRing";
                Destroy(sphere.GetComponent<Collider>());
                sphere.transform.SetParent(transform, false);
                sphere.transform.localScale = Vector3.zero;
                var mr = sphere.GetComponent<MeshRenderer>();
                mr.sharedMaterial = _ringMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                _ringVisual = sphere.transform;
            }
        }

        public void SetUnlocked(bool unlocked)
        {
            IsUnlocked = unlocked;
            if (!unlocked && _ringVisual != null)
                _ringVisual.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!IsUnlocked) return;

            _pulseTimer -= Time.deltaTime;
            if (_pulseTimer <= 0f)
            {
                _pulseTimer = 2.0f;
                _ringAge = 0f;
                SonarDotSystem.Instance?.EmitPassiveMarker(transform.position + Vector3.up * 1.4f, EchoSurfaceType.ExitGate, 28, 2.2f, 2.0f);
            }

            if (_ringVisual != null)
            {
                _ringAge += Time.deltaTime;
                if (_ringAge < 1.8f)
                {
                    float u = _ringAge / 1.8f;
                    float scale = Mathf.Lerp(0.8f, 6.4f, 1f - Mathf.Pow(1f - u, 2f));
                    _ringVisual.localScale = Vector3.one * scale;
                    _ringMat.SetColor("_Color", new Color(0.42f, 1.0f, 0.84f, (1f - u) * 0.44f));
                    _ringVisual.gameObject.SetActive(true);
                }
                else
                {
                    _ringVisual.gameObject.SetActive(false);
                }
            }
        }
    }
}
