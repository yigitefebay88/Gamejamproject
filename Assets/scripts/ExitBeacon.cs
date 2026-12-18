using UnityEngine;

namespace BatEcho
{
    /// <summary>
    /// Final sanctuary beacon that pulses gently with echoing silver-blue rings to guide the bat home.
    /// </summary>
    public class ExitBeacon : MonoBehaviour
    {
        private Material _ringMat;
        private Transform _ringVisual;
        private float _pulseTimer = 0.8f;
        private float _ringAge = 99f;
        private float _ambientDotTimer = 0.25f;

        private const float PulseInterval = 2.6f;
        private const float RingDuration = 2.2f;

        public void Initialize(Material waveRingMat)
        {
            if (waveRingMat != null)
            {
                _ringMat = new Material(waveRingMat);
                _ringMat.SetColor("_Color", new Color(0.35f, 0.85f, 1.0f, 0.35f));

                var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                sphere.name = "ExitBeaconRing";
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
            _pulseTimer -= Time.deltaTime;
            if (_pulseTimer <= 0f)
            {
                _pulseTimer = PulseInterval;
                _ringAge = 0f;
            }

            _ambientDotTimer -= Time.deltaTime;
            if (_ambientDotTimer <= 0f)
            {
                _ambientDotTimer = 0.9f;
                if (SonarDotSystem.Instance != null)
                {
                    SonarDotSystem.Instance.EmitPassiveMarker(transform.position, EchoSurfaceType.ExitBeacon, 28, 1.8f);
                }
            }

            if (_ringVisual != null)
            {
                _ringAge += Time.deltaTime;
                if (_ringAge < RingDuration)
                {
                    float u = _ringAge / RingDuration;
                    float scale = Mathf.Lerp(0.8f, 6.2f, 1f - Mathf.Pow(1f - u, 2f));
                    _ringVisual.localScale = Vector3.one * scale;
                    _ringMat.SetColor("_Color", new Color(0.45f, 0.95f, 1.0f, (1f - u) * 0.42f));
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
