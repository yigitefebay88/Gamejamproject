using System.Collections.Generic;
using UnityEngine;

namespace Yanki.Core
{
    public struct PulseReport
    {
        public bool hitAnything;
        public bool hitOwl;
        public float closestDistance;
        public float averageDistance;
        public float closestPan;
        public int hitCount;
    }

    /// <summary>
    /// Renders an expanding 3D echolocation dot cloud using one dynamic billboard Mesh.
    /// Calm echoes render depth-graded blue; when the owl enters the player's view,
    /// rays and active dots shift dynamically from blue to crimson red.
    /// </summary>
    public class SonarDotSystem : MonoBehaviour
    {
        public static SonarDotSystem Instance { get; private set; }

        [Header("Capacity")]
        public int maxDots = 22000;

        [Header("Shout Pulse (F)")]
        public float shoutRange = 54f;
        public float shoutConeDegrees = 74f;
        public int shoutRayCount = 1480;
        public float shoutWaveSpeed = 32f;

        [Header("Wide Burst (Q)")]
        public float burstRange = 28f;
        public int burstRayCount = 1020;
        public float burstWaveSpeed = 24f;

        [Header("Repellent Spray Pulse (Left Click)")]
        public float sprayPulseRange = 6.2f;
        public float sprayPulseConeDegrees = 62f;
        public int sprayPulseRayCount = 1150;
        public float sprayPulseWaveSpeed = 17f;

        [Header("Appearance")]
        public float dotLifetime = 8.5f;
        public float maxColorDepth = 36f;
        public float baseDotSize = 0.092f;

        [Header("Threat Tint")]
        public float maxRedDotRatio = 0.16f;
        public float redDotRamp = 0.45f;

        public float ThreatBlend01 => _owlProximity01;
        public bool IsThreatInView => _owlProximity01 > 0.35f;

        /// <summary>
        /// Number of dots that had to recycle a still-live slot because the pool was full.
        /// Stays at zero while the reclaim scan finds free or expired slots.
        /// </summary>
        public int PoolOverflows => _poolOverflows;

        /// <summary>
        /// Only a small slice of the echo cloud ever turns crimson, so a nearby threat
        /// reads as red accents inside a blue scene instead of flooding the screen.
        /// </summary>
        private float RedDotChance => Mathf.Min(maxRedDotRatio, _owlProximity01 * redDotRamp);

        private struct DotData
        {
            public bool active;
            public Vector3 position;
            public float birthTime;
            public float life;
            public float size;
            public float depth01;
            public EchoSurfaceType surface;
            public float brightness;
            public Color customColor;
            public bool useCustomColor;
            public bool isRedDot;
        }

        private struct PendingHit
        {
            public float triggerTime;
            public Vector3 position;
            public float depth01;
            public EchoSurfaceType surface;
            public float size;
            public float life;
            public float brightness;
            public bool isRedDot;
            public bool useCustomColor;
            public Color customColor;
        }

        private struct WaveRingVisual
        {
            public GameObject go;
            public Material mat;
            public Transform tr;
            public float startTime;
            public float speed;
            public float maxRadius;
            public bool active;
        }

        private DotData[] _dots;
        private int _writeCursor;
        private int _activeDotHighWater;
        private int _poolOverflows;

        private readonly List<PendingHit> _pendingHits = new List<PendingHit>(4096);
        private readonly List<WaveRingVisual> _waveRings = new List<WaveRingVisual>();

        private Mesh _mesh;
        private Vector3[] _verts;
        private Vector2[] _uvs;
        private Color[] _colors;
        private int[] _tris;

        private Material _dotMaterial;
        private Material _ringMaterial;
        private Camera _mainCam;

        private float _owlProximity01;
        private float _pulseFlashOverride;

        // Calm depth-graded blue palette
        private static readonly Color BlueNear = new Color(0.58f, 0.96f, 1.00f, 1f);
        private static readonly Color BlueMid = new Color(0.10f, 0.56f, 1.00f, 1f);
        private static readonly Color BlueFar = new Color(0.03f, 0.22f, 0.78f, 1f);
        private static readonly Color BlueDeep = new Color(0.015f, 0.08f, 0.36f, 1f);

        // Owl-in-view crimson threat palette
        private static readonly Color RedNear = new Color(1.00f, 0.38f, 0.30f, 1f);
        private static readonly Color RedMid = new Color(0.98f, 0.09f, 0.12f, 1f);
        private static readonly Color RedFar = new Color(0.58f, 0.03f, 0.06f, 1f);
        private static readonly Color RedDeep = new Color(0.24f, 0.01f, 0.03f, 1f);

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public void Initialize(Material dotMaterial, Material waveRingMaterial)
        {
            _dotMaterial = dotMaterial;
            _ringMaterial = waveRingMaterial;
            _mainCam = Camera.main;

            _dots = new DotData[maxDots];
            _verts = new Vector3[maxDots * 4];
            _uvs = new Vector2[maxDots * 4];
            _colors = new Color[maxDots * 4];
            _tris = new int[maxDots * 6];

            for (int i = 0; i < maxDots; i++)
            {
                int v = i * 4;
                int t = i * 6;
                _uvs[v + 0] = new Vector2(0f, 0f);
                _uvs[v + 1] = new Vector2(1f, 0f);
                _uvs[v + 2] = new Vector2(1f, 1f);
                _uvs[v + 3] = new Vector2(0f, 1f);

                _tris[t + 0] = v + 0;
                _tris[t + 1] = v + 2;
                _tris[t + 2] = v + 1;
                _tris[t + 3] = v + 0;
                _tris[t + 4] = v + 3;
                _tris[t + 5] = v + 2;
            }

            _mesh = new Mesh
            {
                name = "YankiSonarDotCloud",
                indexFormat = UnityEngine.Rendering.IndexFormat.UInt32
            };
            _mesh.MarkDynamic();
            _mesh.vertices = _verts;
            _mesh.uv = _uvs;
            _mesh.colors = _colors;
            _mesh.triangles = _tris;
            _mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 2400f);

            var mf = GetComponent<MeshFilter>();
            if (mf == null) mf = gameObject.AddComponent<MeshFilter>();
            mf.sharedMesh = _mesh;

            var mr = GetComponent<MeshRenderer>();
            if (mr == null) mr = gameObject.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _dotMaterial;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;

            transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            transform.localScale = Vector3.one;

            for (int i = 0; i < 4; i++)
            {
                var ringGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                ringGo.name = $"WaveRing_{i}";
                Destroy(ringGo.GetComponent<Collider>());
                ringGo.transform.SetParent(transform, false);
                ringGo.SetActive(false);

                var rMat = new Material(_ringMaterial);
                var rmr = ringGo.GetComponent<MeshRenderer>();
                rmr.sharedMaterial = rMat;
                rmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rmr.receiveShadows = false;

                _waveRings.Add(new WaveRingVisual
                {
                    go = ringGo,
                    mat = rMat,
                    tr = ringGo.transform,
                    active = false
                });
            }
        }

        /// <summary>
        /// Sets how close the active owl is (0 = far/safe, 1 = very close).
        /// On F/Q pulses, this ratio determines how many blue dots are replaced with red dots.
        /// </summary>
        public void SetOwlProximity(float proximity01)
        {
            _owlProximity01 = Mathf.Clamp01(proximity01);
        }

        public void SetThreatInView(bool inView)
        {
            if (!inView && _owlProximity01 < 0.01f)
                _owlProximity01 = 0f;
        }

        public void ClearAllDots()
        {
            if (_dots == null) return;
            for (int i = 0; i < maxDots; i++) _dots[i].active = false;
            _pendingHits.Clear();
            _writeCursor = 0;
            _activeDotHighWater = 0;
            _poolOverflows = 0;
            _owlProximity01 = 0f;

            for (int i = 0; i < _waveRings.Count; i++)
            {
                var w = _waveRings[i];
                w.active = false;
                w.go.SetActive(false);
                _waveRings[i] = w;
            }
        }

        public PulseReport EmitShoutPulse(Vector3 origin, Vector3 forward, Vector3 right, Vector3 up)
        {
            float redChance = RedDotChance;

            float now = Time.time;
            float halfRad = shoutConeDegrees * 0.5f * Mathf.Deg2Rad;
            float cosMax = Mathf.Cos(halfRad);
            const float goldenAngle = 2.39996323f;
            float jitter = Random.Range(0f, Mathf.PI * 2f);

            var report = new PulseReport
            {
                closestDistance = float.MaxValue
            };

            float distSum = 0f;
            for (int i = 0; i < shoutRayCount; i++)
            {
                float u = (i + 0.5f) / shoutRayCount;
                float shaped = Mathf.Pow(u, 0.85f);
                float cosTheta = Mathf.Lerp(1f, cosMax, shaped);
                float sinTheta = Mathf.Sqrt(Mathf.Max(0f, 1f - cosTheta * cosTheta));
                float phi = goldenAngle * i + jitter + Random.Range(-0.07f, 0.07f);

                Vector3 localDir = new Vector3(Mathf.Cos(phi) * sinTheta, Mathf.Sin(phi) * sinTheta, cosTheta);
                Vector3 dir = (right * localDir.x + up * localDir.y + forward * localDir.z).normalized;

                if (Physics.Raycast(origin, dir, out RaycastHit hit, shoutRange, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (hit.distance < 0.55f) continue;
                    bool isRedDot = Random.value < redChance;
                    bool isOwl = QueueHit(hit, now, shoutWaveSpeed, dotLifetime, 1.0f, isRedDot);
                    if (isOwl) report.hitOwl = true;
                    report.hitAnything = true;
                    report.hitCount++;
                    distSum += hit.distance;

                    if (hit.distance < report.closestDistance)
                    {
                        report.closestDistance = hit.distance;
                        report.closestPan = Mathf.Clamp(Vector3.Dot(dir, right) * 1.4f, -1f, 1f);
                    }
                }
            }

            if (report.hitCount > 0) report.averageDistance = distSum / report.hitCount;
            else report.closestDistance = shoutRange;

            return report;
        }

        public PulseReport EmitWideBurst(Vector3 origin, Vector3 right)
        {
            float redChance = RedDotChance;

            float now = Time.time;
            const float goldenAngle = 2.39996323f;
            float jitter = Random.Range(0f, Mathf.PI * 2f);

            var report = new PulseReport { closestDistance = float.MaxValue };
            float distSum = 0f;

            for (int i = 0; i < burstRayCount; i++)
            {
                float y = 1f - (i / (float)(burstRayCount - 1)) * 2f;
                float r = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
                float theta = goldenAngle * i + jitter;

                Vector3 dir = new Vector3(Mathf.Cos(theta) * r, y, Mathf.Sin(theta) * r);
                if (Physics.Raycast(origin, dir, out RaycastHit hit, burstRange, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (hit.distance < 0.55f) continue;
                    bool isRedDot = Random.value < redChance;
                    bool isOwl = QueueHit(hit, now, burstWaveSpeed, dotLifetime * 0.88f, 0.95f, isRedDot);
                    if (isOwl) report.hitOwl = true;
                    report.hitAnything = true;
                    report.hitCount++;
                    distSum += hit.distance;

                    if (hit.distance < report.closestDistance)
                    {
                        report.closestDistance = hit.distance;
                        report.closestPan = Mathf.Clamp(Vector3.Dot(dir, right), -1f, 1f);
                    }
                }
            }

            if (report.hitCount > 0) report.averageDistance = distSum / report.hitCount;
            else report.closestDistance = burstRange;

            return report;
        }

        public void EmitFootstepRipple(Vector3 footPos)
        {
            float now = Time.time;
            for (int i = 0; i < 16; i++)
            {
                float a = (i / 16f) * Mathf.PI * 2f + Random.Range(-0.15f, 0.15f);
                float rad = Random.Range(0.25f, 1.35f);
                Vector3 p = footPos + new Vector3(Mathf.Cos(a) * rad, 0.05f, Mathf.Sin(a) * rad);
                bool isRed = Random.value < RedDotChance;
                SpawnCustomDot(p, EvaluateDepthColor(rad / maxColorDepth, EchoSurfaceType.Environment, isRed), baseDotSize * 0.72f, 2.2f, 0.85f, now);
            }
        }

        /// <summary>
        /// Dense mint-cyan mist shell hugging the player, so the repellent reads as a thick
        /// close-range cloud instead of a long forward jet.
        /// </summary>
        public void EmitSprayMistCloud(Vector3 origin, float radius, int count = 26)
        {
            float now = Time.time;
            for (int i = 0; i < count; i++)
            {
                Vector3 dir = Random.onUnitSphere;
                float dist = Random.Range(0.25f, radius);
                Vector3 p = origin + dir * dist;
                Color mistCol = Color.Lerp(
                    new Color(0.55f, 1.0f, 0.92f, 1f),
                    new Color(0.85f, 0.98f, 1.0f, 1f),
                    Random.value
                );
                SpawnCustomDot(p, mistCol, baseDotSize * Random.Range(1.15f, 2.15f), Random.Range(0.24f, 0.55f), 1.55f, now);
            }
        }

        /// <summary>
        /// Short, very dense forward cone pulse used by the Owl Repellent Spray.
        /// Same raycast cone shape as the F shout, but confined to a few metres so the
        /// dots pile up into a tight, high-contrast cloud right in front of the player.
        /// </summary>
        public PulseReport EmitSprayPulse(Vector3 origin, Vector3 forward, Vector3 right, Vector3 up)
        {
            float redChance = RedDotChance;
            float now = Time.time;
            float halfRad = sprayPulseConeDegrees * 0.5f * Mathf.Deg2Rad;
            float cosMax = Mathf.Cos(halfRad);
            const float goldenAngle = 2.39996323f;
            float jitter = Random.Range(0f, Mathf.PI * 2f);

            var report = new PulseReport { closestDistance = float.MaxValue };
            float distSum = 0f;

            for (int i = 0; i < sprayPulseRayCount; i++)
            {
                float u = (i + 0.5f) / sprayPulseRayCount;
                float shaped = Mathf.Pow(u, 0.85f);
                float cosTheta = Mathf.Lerp(1f, cosMax, shaped);
                float sinTheta = Mathf.Sqrt(Mathf.Max(0f, 1f - cosTheta * cosTheta));
                float phi = goldenAngle * i + jitter + Random.Range(-0.05f, 0.05f);

                Vector3 localDir = new Vector3(Mathf.Cos(phi) * sinTheta, Mathf.Sin(phi) * sinTheta, cosTheta);
                Vector3 dir = (right * localDir.x + up * localDir.y + forward * localDir.z).normalized;

                if (Physics.Raycast(origin, dir, out RaycastHit hit, sprayPulseRange, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (hit.distance < 0.45f) continue;
                    bool isRedDot = Random.value < redChance;
                    bool isOwl = QueueHit(hit, now, sprayPulseWaveSpeed, dotLifetime * 0.35f, 1.3f, isRedDot, 1.35f);
                    if (isOwl) report.hitOwl = true;
                    report.hitAnything = true;
                    report.hitCount++;
                    distSum += hit.distance;

                    if (hit.distance < report.closestDistance)
                    {
                        report.closestDistance = hit.distance;
                        report.closestPan = Mathf.Clamp(Vector3.Dot(dir, right) * 1.4f, -1f, 1f);
                    }
                }
            }

            if (report.hitCount > 0) report.averageDistance = distSum / report.hitCount;
            else report.closestDistance = sprayPulseRange;

            return report;
        }

        public void EmitPassiveMarker(Vector3 worldPos, EchoSurfaceType type, int count, float radius, float life = 1.6f)
        {
            float now = Time.time;
            for (int i = 0; i < count; i++)
            {
                Vector3 offset = Random.onUnitSphere * Random.Range(0.08f, radius * 0.5f);
                WriteDot(new DotData
                {
                    active = true,
                    position = worldPos + offset,
                    birthTime = now,
                    life = life,
                    size = baseDotSize * Random.Range(0.9f, 1.45f),
                    depth01 = 0.05f,
                    surface = type,
                    brightness = type == EchoSurfaceType.Treasure ? 1.85f : 1.6f,
                    useCustomColor = false
                });
            }
        }

        public void EmitRepelBurst(Vector3 owlCenter)
        {
            float now = Time.time;
            _pulseFlashOverride = 0.35f;
            for (int i = 0; i < 75; i++)
            {
                Vector3 p = owlCenter + Random.onUnitSphere * Random.Range(0.3f, 2.2f);
                SpawnCustomDot(p, new Color(0.55f, 1.0f, 0.95f, 1f), baseDotSize * Random.Range(1.1f, 1.9f), Random.Range(0.8f, 1.8f), 2.0f, now);
            }
        }

        /// <summary>
        /// Emits a massive 3D echolocation wave from the giant overhead bell in Chapter 3,
        /// briefly illuminating the entire vertical tower, ramps, bridges, seals, and owl.
        /// </summary>
        public void EmitBellTowerShockwave(Vector3 bellOrigin, float range = 48f)
        {
            float now = Time.time;
            const int rayCount = 1360;
            const float goldenAngle = 2.39996323f;
            float jitter = Random.Range(0f, Mathf.PI * 2f);
            float waveSpeed = 30f;

            for (int i = 0; i < rayCount; i++)
            {
                float y = 1f - (i / (float)(rayCount - 1)) * 2f;
                float r = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
                float theta = goldenAngle * i + jitter;

                Vector3 dir = new Vector3(Mathf.Cos(theta) * r, y, Mathf.Sin(theta) * r);
                if (Physics.Raycast(bellOrigin, dir, out RaycastHit hit, range, ~0, QueryTriggerInteraction.Ignore))
                {
                    QueueHit(hit, now, waveSpeed, dotLifetime * 0.92f, 1.1f, false);
                }
            }
        }

        /// <summary>
        /// Immediately renders the castle entrance gate (twin towers, grand archway, battlements,
        /// side walls, and courtyard approach columns) as a crisp shimmering sonar dot cloud.
        /// Used on the main menu so the castle entrance is unmistakably visible from frame 1.
        /// </summary>
        public void EmitCastleEntranceCloud(float gateZ = -13f, float life = 3.2f)
        {
            float now = Time.time;
            float faceZ = gateZ - 0.88f;

            // Twin flanking cylindrical gate towers at x = ±7.8, radius 1.78, height 0..16
            float[] towerXs = { -7.8f, 7.8f };
            for (int ti = 0; ti < towerXs.Length; ti++)
            {
                float cx = towerXs[ti];
                for (int i = 0; i < 360; i++)
                {
                    // Front arc facing the camera (-160°..-20°)
                    float ang = Mathf.Lerp(-168f, -12f, Random.value) * Mathf.Deg2Rad;
                    float y = Random.Range(0.15f, 14.2f);
                    Vector3 p = new Vector3(cx + Mathf.Cos(ang) * 1.82f, y, gateZ + Mathf.Sin(ang) * 1.82f);
                    float d01 = Mathf.Clamp01((y / 16f) * 0.65f + 0.12f);
                    SpawnCustomDot(p, EvaluateDepthColor(d01, EchoSurfaceType.Environment, false), baseDotSize * Random.Range(1.05f, 1.55f), life * Random.Range(0.85f, 1.1f), 1.35f, now);
                }

                // Bright vertical rim edges & horizontal stone rings on each tower
                for (float y = 0.4f; y <= 13.8f; y += 2.2f)
                {
                    for (int s = 0; s <= 18; s++)
                    {
                        float ang = Mathf.Lerp(-165f, -15f, s / 18f) * Mathf.Deg2Rad;
                        Vector3 p = new Vector3(cx + Mathf.Cos(ang) * 1.84f, y, gateZ + Mathf.Sin(ang) * 1.84f);
                        SpawnCustomDot(p, BlueNear, baseDotSize * 1.25f, life, 1.5f, now);
                    }
                }
            }

            // Grand archway lintel, curved inner arch & battlements (x in [-6, 6])
            for (int s = 0; s <= 54; s++)
            {
                float u = s / 54f;
                float x = Mathf.Lerp(-6.0f, 6.0f, u);
                // Arch curve: vertical jambs up to y = 6.2, gentle arch peaking at y = 9.6
                float archY = 6.2f + Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((u - 0.5f) * 2f, 2f))) * 3.4f;
                SpawnCustomDot(new Vector3(x, archY, faceZ), BlueNear, baseDotSize * 1.55f, life, 1.75f, now);
                // Second slightly recessed row for 3D doorway depth
                SpawnCustomDot(new Vector3(x, archY, gateZ + 0.25f), BlueMid, baseDotSize * 1.3f, life, 1.25f, now);

                // Stone wall fill dots above the arch up to y = 12.2
                for (int r = 0; r < 5; r++)
                {
                    float fy = Random.Range(archY + 0.15f, 12.0f);
                    SpawnCustomDot(new Vector3(x + Random.Range(-0.12f, 0.12f), fy, faceZ), EvaluateDepthColor(0.28f + fy * 0.02f, EchoSurfaceType.Environment, false), baseDotSize * 1.1f, life * Random.Range(0.85f, 1.1f), 1.15f, now);
                }
            }

            // Vertical doorway jambs (left & right edges at x = ±6.0, y = 0..6.6)
            for (int side = -1; side <= 1; side += 2)
            {
                float jx = side * 6.0f;
                for (float y = 0.2f; y <= 6.6f; y += 0.28f)
                {
                    SpawnCustomDot(new Vector3(jx, y, faceZ), BlueNear, baseDotSize * 1.45f, life, 1.65f, now);
                    SpawnCustomDot(new Vector3(jx, y, gateZ + 0.5f), BlueMid, baseDotSize * 1.15f, life, 1.1f, now);
                }
            }

            // Battlement merlons across top of gate (x = -5, -3, -1, 1, 3, 5; y = 10.6..12.4)
            for (int mx = -5; mx <= 5; mx += 2)
            {
                for (int i = 0; i < 28; i++)
                {
                    float px = mx + Random.Range(-0.55f, 0.55f);
                    float py = Random.Range(10.55f, 12.35f);
                    SpawnCustomDot(new Vector3(px, py, gateZ - 1.32f), BlueNear, baseDotSize * 1.25f, life, 1.55f, now);
                }
            }

            // Flanking keep wall dots fading outward (x in [-22, -9.6] and [9.6, 22])
            for (int i = 0; i < 320; i++)
            {
                bool west = (i & 1) == 0;
                float x = west ? Random.Range(-21.2f, -9.6f) : Random.Range(9.6f, 21.2f);
                float y = Random.Range(0.2f, 12.4f);
                float d01 = Mathf.Clamp01(Mathf.Abs(x) / 26f);
                SpawnCustomDot(new Vector3(x, y, faceZ), EvaluateDepthColor(d01, EchoSurfaceType.Environment, false), baseDotSize * Random.Range(0.9f, 1.45f), life * Random.Range(0.8f, 1.1f), 1.05f, now);
            }

            // Leading floor dots guiding the eye from courtyard into the dark open doorway
            for (int i = 0; i < 220; i++)
            {
                float z = Random.Range(-32.5f, gateZ + 3.5f);
                float halfW = Mathf.Lerp(9.5f, 5.2f, Mathf.InverseLerp(-32.5f, gateZ + 3.5f, z));
                float x = Random.Range(-halfW, halfW);
                float d01 = Mathf.Clamp01(Mathf.InverseLerp(-34f, gateZ + 4f, z) * 0.72f);
                SpawnCustomDot(new Vector3(x, 0.06f, z), EvaluateDepthColor(d01, EchoSurfaceType.Environment, false), baseDotSize * Random.Range(0.75f, 1.15f), life * Random.Range(0.75f, 1.05f), 0.9f, now);
            }

            // Subtle distant royal glow inside the doorway to invite curiosity (soft gold specks far back)
            for (int i = 0; i < 42; i++)
            {
                Vector3 p = new Vector3(Random.Range(-4.0f, 4.0f), Random.Range(0.8f, 6.2f), Random.Range(gateZ + 4f, gateZ + 18f));
                float d01 = Mathf.InverseLerp(gateZ + 4f, gateZ + 18f, p.z);
                SpawnCustomDot(p, EvaluateDepthColor(0.55f + d01 * 0.4f, EchoSurfaceType.Environment, false), baseDotSize * 1.15f, life, 0.72f, now);
            }

            // Courtyard framing columns at x = ±12.5, z = -32 and -21
            float[] colXs = { -12.5f, 12.5f };
            float[] colZs = { -32f, -21f };
            for (int xi = 0; xi < colXs.Length; xi++)
            {
                for (int zi = 0; zi < colZs.Length; zi++)
                {
                    for (int i = 0; i < 75; i++)
                    {
                        float ang = Random.Range(0f, Mathf.PI * 2f);
                        float y = Random.Range(0.2f, 11.5f);
                        Vector3 p = new Vector3(colXs[xi] + Mathf.Cos(ang) * 1.18f, y, colZs[zi] + Mathf.Sin(ang) * 1.18f);
                        SpawnCustomDot(p, EvaluateDepthColor(zi == 0 ? 0.14f : 0.34f, EchoSurfaceType.Environment, false), baseDotSize * 1.1f, life * Random.Range(0.85f, 1.05f), 1.0f, now);
                    }
                }
            }
        }

        private bool QueueHit(RaycastHit hit, float now, float waveSpeed, float baseLife, float brightnessScale, bool isRedDot, float sizeScale = 1f)
        {
            float dist = hit.distance;
            float arrivalTime = now + dist / Mathf.Max(1f, waveSpeed);

            EchoTarget target = hit.collider.GetComponentInParent<EchoTarget>();
            EchoSurfaceType surface = target != null ? target.surfaceType : EchoSurfaceType.Environment;
            float targetBright = target != null ? target.dotBrightness : 1.0f;
            float targetSize = target != null ? target.dotSizeScale : 1.0f;

            float depth01 = Mathf.Clamp01(dist / maxColorDepth);
            float sizeDistFactor = Mathf.Lerp(0.76f, 1.88f, Mathf.Clamp01(dist / 28f));
            float size = baseDotSize * sizeDistFactor * targetSize * sizeScale;
            float life = baseLife * Mathf.Lerp(1.10f, 0.78f, Mathf.Clamp01(dist / 32f));

            _pendingHits.Add(new PendingHit
            {
                triggerTime = arrivalTime,
                position = hit.point + hit.normal * 0.04f,
                depth01 = depth01,
                surface = surface,
                size = size,
                life = life,
                brightness = brightnessScale * targetBright,
                isRedDot = isRedDot || surface == EchoSurfaceType.Owl,
                useCustomColor = target != null && target.useCustomColor,
                customColor = target != null ? target.customColor : Color.white
            });

            return surface == EchoSurfaceType.Owl;
        }

        private void SpawnCustomDot(Vector3 pos, Color color, float size, float life, float brightness, float now)
        {
            WriteDot(new DotData
            {
                active = true,
                position = pos,
                birthTime = now,
                life = life,
                size = size,
                brightness = brightness,
                customColor = color,
                useCustomColor = true
            });
        }

        /// <summary>
        /// Finds a slot that is free or already expired, scanning forward from the write
        /// cursor. A live dot is only recycled when every slot is genuinely in use, which
        /// stops a busy spray or shout from punching holes in dots that are still fading.
        /// </summary>
        private int AcquireSlot(float now)
        {
            for (int i = 0; i < maxDots; i++)
            {
                int idx = (_writeCursor + i) % maxDots;
                DotData d = _dots[idx];
                if (!d.active || now - d.birthTime >= d.life)
                    return idx;
            }

            _poolOverflows++;
            return _writeCursor;
        }

        /// <summary>
        /// Writes a dot into a reclaimed slot and advances the cursor past it.
        /// </summary>
        private void WriteDot(in DotData data)
        {
            int slot = AcquireSlot(data.birthTime);
            _dots[slot] = data;
            _writeCursor = (slot + 1) % maxDots;
            if (slot + 1 > _activeDotHighWater)
                _activeDotHighWater = Mathf.Min(maxDots, slot + 1);
        }

        private void SpawnWaveRing(Vector3 origin, float speed, float maxRadius, float redRatio)
        {
            for (int i = 0; i < _waveRings.Count; i++)
            {
                if (!_waveRings[i].active)
                {
                    var w = _waveRings[i];
                    w.active = true;
                    w.startTime = Time.time;
                    w.speed = speed;
                    w.maxRadius = maxRadius;
                    w.tr.position = origin;
                    w.tr.localScale = Vector3.one * 0.35f;
                    Color ringCol = Color.Lerp(new Color(0.18f, 0.72f, 1.0f, 0.20f), new Color(1.0f, 0.14f, 0.14f, 0.22f), redRatio);
                    w.mat.SetColor("_Color", ringCol);
                    w.go.SetActive(true);
                    _waveRings[i] = w;
                    return;
                }
            }
        }

        private Color EvaluateDepthColor(float depth01, EchoSurfaceType surface, bool isRedDot)
        {
            if (surface == EchoSurfaceType.Treasure)
            {
                // Distinct shimmering warm gold/amber so treasures stand out in the dark nest
                return Color.Lerp(new Color(1.0f, 0.86f, 0.30f, 1f), new Color(1.0f, 0.65f, 0.18f, 1f), depth01 * 0.5f);
            }

            if (surface == EchoSurfaceType.ExitGate)
            {
                return new Color(0.45f, 1.0f, 0.82f, 1f);
            }

            if (surface == EchoSurfaceType.Owl)
            {
                // Owl always glows unmistakably intense crimson-red when struck by sound waves
                return Color.Lerp(new Color(1.0f, 0.24f, 0.18f, 1f), new Color(0.85f, 0.04f, 0.06f, 1f), depth01 * 0.6f);
            }

            Color col = isRedDot
                ? SampleGradient(RedNear, RedMid, RedFar, RedDeep, depth01)
                : SampleGradient(BlueNear, BlueMid, BlueFar, BlueDeep, depth01);

            if (surface == EchoSurfaceType.Nest)
            {
                col = isRedDot
                    ? Color.Lerp(col, new Color(1.0f, 0.28f, 0.18f, 1f), 0.25f)
                    : Color.Lerp(col, new Color(0.45f, 0.82f, 1.0f, 1f), 0.32f);
            }

            return col;
        }

        private static Color SampleGradient(Color near, Color mid, Color far, Color deep, float t)
        {
            if (t < 0.28f) return Color.Lerp(near, mid, t / 0.28f);
            if (t < 0.65f) return Color.Lerp(mid, far, (t - 0.28f) / 0.37f);
            return Color.Lerp(far, deep, (t - 0.65f) / 0.35f);
        }

        private void Update()
        {
            if (_dots == null) return;
            if (_mainCam == null) _mainCam = Camera.main;
            if (_mainCam == null) return;

            float dt = Time.deltaTime;
            float now = Time.time;

            if (_pulseFlashOverride > 0f) _pulseFlashOverride = Mathf.Max(0f, _pulseFlashOverride - dt);

            // 1. Trigger pending hits when wavefront arrives
            for (int i = _pendingHits.Count - 1; i >= 0; i--)
            {
                if (now >= _pendingHits[i].triggerTime)
                {
                    var h = _pendingHits[i];
                    WriteDot(new DotData
                    {
                        active = true,
                        position = h.position,
                        birthTime = now,
                        life = h.life,
                        size = h.size,
                        depth01 = h.depth01,
                        surface = h.surface,
                        brightness = h.brightness,
                        useCustomColor = h.useCustomColor,
                        customColor = h.customColor,
                        isRedDot = h.isRedDot
                    });

                    int last = _pendingHits.Count - 1;
                    _pendingHits[i] = _pendingHits[last];
                    _pendingHits.RemoveAt(last);
                }
            }

            // 2. Update subtle expanding wave rings (preserving each ring's launch tint)
            for (int i = 0; i < _waveRings.Count; i++)
            {
                var w = _waveRings[i];
                if (!w.active) continue;

                float radius = (now - w.startTime) * w.speed;
                if (radius >= w.maxRadius)
                {
                    w.active = false;
                    w.go.SetActive(false);
                }
                else
                {
                    float u = radius / w.maxRadius;
                    w.tr.localScale = Vector3.one * (radius * 2f);
                    Color ringCol = w.mat.GetColor("_Color");
                    ringCol.a = (1f - u) * (1f - u) * 0.20f;
                    w.mat.SetColor("_Color", ringCol);
                }
                _waveRings[i] = w;
            }

            // 3. Update billboard mesh vertices & dynamic blue/red colors
            Vector3 camRight = _mainCam.transform.right;
            Vector3 camUp = _mainCam.transform.up;
            Vector3 zero = Vector3.zero;
            Color clear = new Color(0f, 0f, 0f, 0f);

            int count = _activeDotHighWater;
            for (int i = 0; i < count; i++)
            {
                int v = i * 4;
                if (!_dots[i].active)
                {
                    _verts[v + 0] = zero; _verts[v + 1] = zero; _verts[v + 2] = zero; _verts[v + 3] = zero;
                    _colors[v + 0] = clear; _colors[v + 1] = clear; _colors[v + 2] = clear; _colors[v + 3] = clear;
                    continue;
                }

                float age = now - _dots[i].birthTime;
                if (age >= _dots[i].life)
                {
                    _dots[i].active = false;
                    _verts[v + 0] = zero; _verts[v + 1] = zero; _verts[v + 2] = zero; _verts[v + 3] = zero;
                    _colors[v + 0] = clear; _colors[v + 1] = clear; _colors[v + 2] = clear; _colors[v + 3] = clear;
                    continue;
                }

                float u = age / _dots[i].life;
                float flash = Mathf.Exp(-age * 9.0f) * 0.42f;
                float fade = Mathf.Pow(1f - u, 1.65f);
                float hdr = Mathf.Min(1.35f, _dots[i].brightness * 0.72f + flash + _pulseFlashOverride * 0.25f);

                Color baseCol = _dots[i].useCustomColor
                    ? _dots[i].customColor
                    : EvaluateDepthColor(_dots[i].depth01, _dots[i].surface, _dots[i].isRedDot);

                Color c = new Color(baseCol.r * hdr, baseCol.g * hdr, baseCol.b * hdr, fade);

                float s = _dots[i].size * Mathf.Lerp(1.12f, 0.56f, u);
                Vector3 p = _dots[i].position;
                Vector3 rx = camRight * s;
                Vector3 ry = camUp * s;

                _verts[v + 0] = p - rx - ry;
                _verts[v + 1] = p + rx - ry;
                _verts[v + 2] = p + rx + ry;
                _verts[v + 3] = p - rx + ry;

                _colors[v + 0] = c; _colors[v + 1] = c; _colors[v + 2] = c; _colors[v + 3] = c;
            }

            _mesh.vertices = _verts;
            _mesh.colors = _colors;
        }
    }
}
