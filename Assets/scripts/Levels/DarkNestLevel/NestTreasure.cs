using UnityEngine;
using Yanki.Core;

namespace Yanki.Levels.DarkNestLevel
{
    /// <summary>
    /// Valuable treasure resting in the owl's nest, ready to be stolen by the player.
    /// </summary>
    public class NestTreasure : MonoBehaviour
    {
        public string itemName = "Değerli Eşya";
        public bool IsCollected { get; private set; }

        private Vector3 _origin;
        private float _phase;
        private float _pingTimer;
        private Material _ringMat;
        private Transform _ringVisual;
        private float _ringAge = 99f;

        private const float PingInterval = 2.6f;
        private const float RingDuration = 1.3f;

        public void Initialize(string displayName, Vector3 origin, Material waveRingMat, float phaseOffset)
        {
            itemName = displayName;
            _origin = origin;
            _phase = phaseOffset;
            _pingTimer = Random.Range(0.2f, PingInterval);

            if (waveRingMat != null)
            {
                _ringMat = new Material(waveRingMat);
                _ringMat.SetColor("_Color", new Color(1.0f, 0.85f, 0.25f, 0.35f));

                var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                sphere.name = "TreasureRing";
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

        private void Update()
        {
            if (IsCollected) return;

            float t = Time.time + _phase;
            transform.position = _origin + Vector3.up * (Mathf.Sin(t * 2.2f) * 0.14f);
            transform.Rotate(0f, 42f * Time.deltaTime, 0f, Space.World);

            _pingTimer -= Time.deltaTime;
            if (_pingTimer <= 0f)
            {
                _pingTimer = PingInterval;
                _ringAge = 0f;
                SonarDotSystem.Instance?.EmitPassiveMarker(transform.position, EchoSurfaceType.Treasure, 20, 0.9f, 1.8f);
            }

            if (_ringVisual != null)
            {
                _ringAge += Time.deltaTime;
                if (_ringAge < RingDuration)
                {
                    float u = _ringAge / RingDuration;
                    float scale = Mathf.Lerp(0.3f, 2.8f, 1f - (1f - u) * (1f - u));
                    _ringVisual.localScale = Vector3.one * scale;
                    _ringMat.SetColor("_Color", new Color(1.0f, 0.86f, 0.28f, (1f - u) * 0.32f));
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
            SonarDotSystem.Instance?.EmitPassiveMarker(transform.position, EchoSurfaceType.Treasure, 40, 1.3f, 1.6f);
            gameObject.SetActive(false);
        }

        public void ResetTreasure()
        {
            IsCollected = false;
            transform.position = _origin;
            _pingTimer = Random.Range(0.4f, 1.8f);
            _ringAge = 99f;
            gameObject.SetActive(true);
        }
    }
}
