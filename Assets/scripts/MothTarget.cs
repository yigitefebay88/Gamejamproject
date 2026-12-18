using UnityEngine;

namespace BatEcho
{
    /// <summary>
    /// A collectible echo-moth that gently hovers in darkness and emits subtle periodic lure pings.
    /// </summary>
    public class MothTarget : MonoBehaviour
    {
        public bool IsCollected { get; private set; }

        private Vector3 _origin;
        private float _phase;
        private float _pingTimer;
        private Material _ringMat;
        private Transform _ringVisual;
        private float _ringAge = 99f;

        private const float PingInterval = 3.2f;
        private const float RingDuration = 1.4f;

        public void Initialize(Vector3 origin, Material waveRingMat, float phaseOffset)
        {
            _origin = origin;
            _phase = phaseOffset;
            _pingTimer = Random.Range(0.4f, PingInterval);

            if (waveRingMat != null)
            {
                _ringMat = new Material(waveRingMat);
                _ringMat.SetColor("_Color", new Color(0.45f, 0.92f, 1.0f, 0.28f));

                var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                sphere.name = "MothPingRing";
                Destroy(sphere.GetComponent<Collider>());
                sphere.transform.SetParent(transform, false);
                sphere.transform.localPosition = Vector3.zero;
                sphere.transform.localScale = Vector3.zero;

                var mr = sphere.GetComponent<MeshRenderer>();
                mr.sharedMaterial = _ringMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                _ringVisual = sphere.transform;
            }
        }

        private void Update()
        {
            if (IsCollected) return;

            float t = Time.time + _phase;
            transform.position = _origin + new Vector3(
                Mathf.Sin(t * 1.15f) * 0.9f,
                Mathf.Sin(t * 2.1f) * 0.45f,
                Mathf.Cos(t * 0.85f) * 0.7f
            );

            _pingTimer -= Time.deltaTime;
            if (_pingTimer <= 0f)
            {
                _pingTimer = PingInterval;
                _ringAge = 0f;
                if (SonarDotSystem.Instance != null)
                {
                    SonarDotSystem.Instance.EmitPassiveMarker(transform.position, EchoSurfaceType.Moth, 18, 0.95f);
                }
            }

            if (_ringVisual != null)
            {
                _ringAge += Time.deltaTime;
                if (_ringAge < RingDuration)
                {
                    float u = _ringAge / RingDuration;
                    float scale = Mathf.Lerp(0.4f, 4.8f, 1f - (1f - u) * (1f - u));
                    _ringVisual.localScale = Vector3.one * scale;
                    _ringMat.SetColor("_Color", new Color(0.55f, 0.95f, 1.0f, (1f - u) * 0.32f));
                    _ringVisual.gameObject.SetActive(true);
                }
                else
                {
                    _ringVisual.gameObject.SetActive(false);
                }
            }
        }

        public void Collect()
        {
            if (IsCollected) return;
            IsCollected = true;
            if (SonarDotSystem.Instance != null)
            {
                SonarDotSystem.Instance.EmitPassiveMarker(transform.position, EchoSurfaceType.Moth, 42, 1.6f);
            }
            gameObject.SetActive(false);
        }

        public void ResetMoth()
        {
            IsCollected = false;
            transform.position = _origin;
            _pingTimer = Random.Range(0.5f, 2.0f);
            _ringAge = 99f;
            gameObject.SetActive(true);
        }
    }
}
