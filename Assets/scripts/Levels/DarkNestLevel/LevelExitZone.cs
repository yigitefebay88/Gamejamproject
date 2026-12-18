using UnityEngine;
using Yanki.Core;

namespace Yanki.Levels.DarkNestLevel
{
    /// <summary>
    /// Escape gate at the south entrance of the castle.
    /// Holds a physical iron portcullis that grinds loudly upward when the player steals enough treasures.
    /// </summary>
    public class LevelExitZone : MonoBehaviour
    {
        public bool IsUnlocked { get; private set; }

        private Material _ringMat;
        private Transform _ringVisual;
        private Transform _portcullisRoot;
        private Collider _portcullisCollider;
        private Vector3 _portcullisClosedPos;
        private float _openProgress;
        private float _shudderDustTimer;
        private float _pulseTimer = 0.5f;
        private float _ringAge = 99f;

        private const float PortcullisLiftHeight = 5.4f;
        private const float OpenDuration = 2.6f;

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

        public void AttachPortcullis(Transform portcullisRoot, Collider blockingCollider)
        {
            _portcullisRoot = portcullisRoot;
            _portcullisCollider = blockingCollider;
            if (_portcullisRoot != null)
                _portcullisClosedPos = _portcullisRoot.position;
            _openProgress = 0f;
            if (_portcullisCollider != null)
                _portcullisCollider.enabled = true;
        }

        public void SetUnlocked(bool unlocked)
        {
            IsUnlocked = unlocked;
            if (!unlocked)
            {
                if (_ringVisual != null)
                    _ringVisual.gameObject.SetActive(false);

                _openProgress = 0f;
                if (_portcullisRoot != null)
                    _portcullisRoot.position = _portcullisClosedPos;
                if (_portcullisCollider != null)
                    _portcullisCollider.enabled = true;
            }
            else
            {
                _pulseTimer = 0.05f;
                _shudderDustTimer = 0f;
            }
        }

        private void Update()
        {
            if (!IsUnlocked) return;

            // Animate iron portcullis grinding noisily upward into the gatehouse arch
            if (_portcullisRoot != null && _openProgress < 1f)
            {
                _openProgress = Mathf.Min(1f, _openProgress + Time.deltaTime / OpenDuration);
                float eased = _openProgress * _openProgress * (3f - 2f * _openProgress);
                float shudderX = Mathf.Sin(Time.time * 48f) * 0.06f * (1f - _openProgress);
                _portcullisRoot.position = _portcullisClosedPos + new Vector3(shudderX, eased * PortcullisLiftHeight, 0f);

                if (_portcullisCollider != null && eased > 0.36f)
                    _portcullisCollider.enabled = false;

                _shudderDustTimer -= Time.deltaTime;
                if (_shudderDustTimer <= 0f)
                {
                    _shudderDustTimer = 0.22f;
                    SonarDotSystem.Instance?.EmitPassiveMarker(
                        _portcullisClosedPos + new Vector3(Random.Range(-2.6f, 2.6f), 0.35f + eased * 1.4f, 0f),
                        EchoSurfaceType.ExitGate,
                        18,
                        1.4f,
                        1.2f
                    );
                }
            }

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

