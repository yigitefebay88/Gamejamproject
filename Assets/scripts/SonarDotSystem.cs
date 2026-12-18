using System.Collections.Generic;
using UnityEngine;

namespace BatEcho
{
    public struct PulseReport
    {
        public bool hitAnything;
        public float closestDistance;
        public float averageDistance;
        public float closestPan; // -1 left, +1 right
        public int hitCount;
    }

    /// <summary>
    /// Renders an expanding real-time 3D echolocation point cloud using a single dynamic billboard Mesh.
    /// Dots appear right when the expanding sound wavefront reaches each surface and are depth-graded in blue.
    /// </summary>
    public class SonarDotSystem : MonoBehaviour
    {
        public static SonarDotSystem Instance { get; private set; }

        [Header("Point Cloud Capacity")]
        public int maxDots = 16000;

        [Header("Sonar Tuning")]
        public float focusedRange = 44f;
        public float focusedConeDegrees = 62f;
        public int focusedRayCount = 1150;
        public float focusedWaveSpeed = 25f;

        public float burstRange = 24f;
        public int burstRayCount = 920;
        public float burstWaveSpeed = 19f;

        public float dotLifetime = 8.0f;
        public float maxColorDepth = 28f;
        public float baseDotSize = 0.095f;

        private struct DotData
        {
            public bool active;
            public Vector3 position;
            public float birthTime;
            public float life;
            public float size;
            public Color baseColor;
            public float brightness;
        }

        private struct PendingHit
        {
            public float triggerTime;
            public Vector3 position;
            public Color color;
            public float size;
            public float life;
            public float brightness;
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
                name = "SonarDotCloudMesh",
                indexFormat = UnityEngine.Rendering.IndexFormat.UInt32
            };
            _mesh.MarkDynamic();
            _mesh.vertices = _verts;
            _mesh.uv = _uvs;
            _mesh.colors = _colors;
            _mesh.triangles = _tris;
            _mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 800f);

            var mf = GetComponent<MeshFilter>();
            if (mf == null) mf = gameObject.AddComponent<MeshFilter>();
            mf.sharedMesh = _mesh;

            var mr = GetComponent<MeshRenderer>();
            if (mr == null) mr = gameObject.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _dotMaterial;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;

            transform.position = Vector3.zero;
            transform.rotation = Quaternion.identity;
            transform.localScale = Vector3.one;

            // Create small pool of subtle expanding sphere wave hints
            for (int i = 0; i < 4; i++)
            {
                var ringGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                ringGo.name = $"WaveHint_{i}";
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

        public void ClearAllDots()
        {
            if (_dots == null) return;
            for (int i = 0; i < maxDots; i++)
            {
                _dots[i].active = false;
            }
            _pendingHits.Clear();
            _writeCursor = 0;
            _activeDotHighWater = 0;
            for (int i = 0; i < _waveRings.Count; i++)
            {
                var w = _waveRings[i];
                w.active = false;
                w.go.SetActive(false);
                _waveRings[i] = w;
            }
        }

        public PulseReport EmitFocusedPulse(Vector3 origin, Vector3 forward, Vector3 right, Vector3 up)
        {
            SpawnWaveRing(origin, focusedWaveSpeed, focusedRange * 0.42f);

            float now = Time.time;
            float halfAngleRad = focusedConeDegrees * 0.5f * Mathf.Deg2Rad;
            float cosMax = Mathf.Cos(halfAngleRad);
            const float goldenAngle = 2.39996323f;

            var report = new PulseReport
            {
                hitAnything = false,
                closestDistance = float.MaxValue,
                averageDistance = 0f,
                closestPan = 0f,
                hitCount = 0
            };

            float distSum = 0f;
            float jitterOffset = Random.Range(0f, Mathf.PI * 2f);

            for (int i = 0; i < focusedRayCount; i++)
            {
                float u = (i + 0.5f) / focusedRayCount;
                // Slightly bias density toward the center for crisp tunnel reading
                float shaped = Mathf.Pow(u, 0.85f);
                float cosTheta = Mathf.Lerp(1f, cosMax, shaped);
                float sinTheta = Mathf.Sqrt(Mathf.Max(0f, 1f - cosTheta * cosTheta));
                float phi = goldenAngle * i + jitterOffset + Random.Range(-0.08f, 0.08f);

                Vector3 localDir = new Vector3(Mathf.Cos(phi) * sinTheta, Mathf.Sin(phi) * sinTheta, cosTheta);
                Vector3 dir = (right * localDir.x + up * localDir.y + forward * localDir.z).normalized;

                if (Physics.Raycast(origin, dir, out RaycastHit hit, focusedRange))
                {
                    QueueHit(hit, origin, now, focusedWaveSpeed, dotLifetime, 1.0f);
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

            if (report.hitCount > 0)
            {
                report.averageDistance = distSum / report.hitCount;
            }
            else
            {
                report.closestDistance = focusedRange;
            }

            return report;
        }

        public PulseReport EmitOmniBurst(Vector3 origin, Vector3 right)
        {
            SpawnWaveRing(origin, burstWaveSpeed, burstRange * 0.65f);

            float now = Time.time;
            const float goldenAngle = 2.39996323f;
            float jitterOffset = Random.Range(0f, Mathf.PI * 2f);

            var report = new PulseReport
            {
                hitAnything = false,
                closestDistance = float.MaxValue,
                averageDistance = 0f,
                closestPan = 0f,
                hitCount = 0
            };

            float distSum = 0f;

            for (int i = 0; i < burstRayCount; i++)
            {
                float y = 1f - (i / (float)(burstRayCount - 1)) * 2f;
                float r = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
                float theta = goldenAngle * i + jitterOffset;

                Vector3 dir = new Vector3(Mathf.Cos(theta) * r, y, Mathf.Sin(theta) * r);
                if (Physics.Raycast(origin, dir, out RaycastHit hit, burstRange))
                {
                    QueueHit(hit, origin, now, burstWaveSpeed, dotLifetime * 0.92f, 0.95f);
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

            if (report.hitCount > 0)
            {
                report.averageDistance = distSum / report.hitCount;
            }
            else
            {
                report.closestDistance = burstRange;
            }

            return report;
        }

        public void EmitCollisionSplash(Vector3 point, Vector3 normal)
        {
            float now = Time.time;
            Vector3 ortho = Vector3.Cross(normal, Mathf.Abs(normal.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            Vector3 ortho2 = Vector3.Cross(normal, ortho).normalized;

            for (int i = 0; i < 42; i++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f);
                float rad = Random.Range(0.05f, 1.45f);
                Vector3 candidate = point + ortho * (Mathf.Cos(a) * rad) + ortho2 * (Mathf.Sin(a) * rad) + normal * 0.6f;

                if (Physics.Raycast(candidate, -normal, out RaycastHit hit, 1.4f))
                {
                    Color col = new Color(0.75f, 0.98f, 1.0f, 1.0f);
                    _pendingHits.Add(new PendingHit
                    {
                        triggerTime = now + rad * 0.06f,
                        position = hit.point + hit.normal * 0.04f,
                        color = col,
                        size = baseDotSize * Random.Range(0.9f, 1.25f),
                        life = 4.5f,
                        brightness = 1.65f
                    });
                }
            }
        }

        public void EmitPassiveMarker(Vector3 worldPos, EchoSurfaceType type, int count, float radius)
        {
            float now = Time.time;
            Color col = type == EchoSurfaceType.Moth
                ? new Color(0.65f, 1.0f, 0.88f, 0.95f)
                : new Color(0.45f, 0.92f, 1.0f, 1.0f);

            for (int i = 0; i < count; i++)
            {
                Vector3 offset = Random.onUnitSphere * Random.Range(0.1f, radius * 0.5f);
                SpawnDot(
                    worldPos + offset,
                    col,
                    baseDotSize * Random.Range(0.9f, 1.55f),
                    type == EchoSurfaceType.ExitBeacon ? 2.4f : 1.7f,
                    type == EchoSurfaceType.ExitBeacon ? 1.9f : 1.45f,
                    now
                );
            }
        }

        private void QueueHit(RaycastHit hit, Vector3 origin, float now, float waveSpeed, float baseLife, float brightnessScale)
        {
            float dist = hit.distance;
            float arrivalTime = now + dist / Mathf.Max(1f, waveSpeed);

            EchoTarget target = hit.collider.GetComponent<EchoTarget>();
            EchoSurfaceType surface = target != null ? target.surfaceType : EchoSurfaceType.Rock;
            float targetBright = target != null ? target.dotBrightness : 1.0f;
            float targetSize = target != null ? target.dotSizeScale : 1.0f;

            Color col = EvaluateDepthColor(dist, surface);

            // Slight distance scaling keeps far walls readable without making close dots huge
            float sizeDistFactor = Mathf.Lerp(0.78f, 1.95f, Mathf.Clamp01(dist / 30f));
            float size = baseDotSize * sizeDistFactor * targetSize;

            // Close hits linger slightly longer so nearby obstacles remain clear
            float life = baseLife * Mathf.Lerp(1.12f, 0.78f, Mathf.Clamp01(dist / 36f));

            // Push slightly off the surface along normal so ZTest LEqual never z-fights the black occluder
            Vector3 pos = hit.point + hit.normal * 0.045f;

            _pendingHits.Add(new PendingHit
            {
                triggerTime = arrivalTime,
                position = pos,
                color = col,
                size = size,
                life = life,
                brightness = brightnessScale * targetBright
            });
        }

        private Color EvaluateDepthColor(float distance, EchoSurfaceType surface)
        {
            float t = Mathf.Clamp01(distance / maxColorDepth);

            // Core depth spectrum: Electric ice-cyan (near) -> Vivid sonar blue (mid) -> Deep cobalt -> Abyssal indigo (far)
            Color cNear = new Color(0.58f, 0.96f, 1.00f, 1.0f);
            Color cMid = new Color(0.10f, 0.56f, 1.00f, 1.0f);
            Color cFar = new Color(0.03f, 0.22f, 0.78f, 1.0f);
            Color cDeep = new Color(0.015f, 0.08f, 0.36f, 1.0f);

            Color col;
            if (t < 0.28f)
                col = Color.Lerp(cNear, cMid, t / 0.28f);
            else if (t < 0.65f)
                col = Color.Lerp(cMid, cFar, (t - 0.28f) / 0.37f);
            else
                col = Color.Lerp(cFar, cDeep, (t - 0.65f) / 0.35f);

            switch (surface)
            {
                case EchoSurfaceType.Hazard:
                    // Subtle sharper electric blue-violet tint on sharp stalactites/stalagmites
                    col = Color.Lerp(col, new Color(0.32f, 0.68f, 1.0f, 1.0f), 0.32f);
                    break;
                case EchoSurfaceType.Pillar:
                    // Slightly crisper cobalt highlight on arches and columns
                    col *= 1.12f;
                    col.a = 1f;
                    break;
                case EchoSurfaceType.Moth:
                    // Luminous pale cyan-mint prey shimmer
                    col = new Color(0.75f, 1.0f, 0.90f, 1.0f);
                    break;
                case EchoSurfaceType.ExitBeacon:
                    // Shimmering silver-aqua sanctuary glow
                    col = new Color(0.60f, 0.96f, 1.0f, 1.0f);
                    break;
            }

            return col;
        }

        private void SpawnDot(Vector3 pos, Color color, float size, float life, float brightness, float now)
        {
            _dots[_writeCursor] = new DotData
            {
                active = true,
                position = pos,
                birthTime = now,
                life = life,
                size = size,
                baseColor = color,
                brightness = brightness
            };
            _writeCursor = (_writeCursor + 1) % maxDots;
            if (_activeDotHighWater < maxDots)
                _activeDotHighWater++;
        }

        private void SpawnWaveRing(Vector3 origin, float speed, float maxRadius)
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
                    w.tr.localScale = Vector3.one * 0.4f;
                    w.go.SetActive(true);
                    _waveRings[i] = w;
                    return;
                }
            }
        }

        private void Update()
        {
            if (_dots == null) return;
            if (_mainCam == null) _mainCam = Camera.main;
            if (_mainCam == null) return;

            float now = Time.time;

            // 1. Activate hits whose expanding wavefront has arrived
            for (int i = _pendingHits.Count - 1; i >= 0; i--)
            {
                if (now >= _pendingHits[i].triggerTime)
                {
                    var h = _pendingHits[i];
                    SpawnDot(h.position, h.color, h.size, h.life, h.brightness, now);

                    // Swap-remove for O(1)
                    int last = _pendingHits.Count - 1;
                    _pendingHits[i] = _pendingHits[last];
                    _pendingHits.RemoveAt(last);
                }
            }

            // 2. Update subtle expanding wavefront rings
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
                    w.mat.SetColor("_Color", new Color(0.18f, 0.72f, 1.0f, (1f - u) * (1f - u) * 0.16f));
                }
                _waveRings[i] = w;
            }

            // 3. Rebuild billboard vertices & depth-graded fading colors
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
                    _verts[v + 0] = zero;
                    _verts[v + 1] = zero;
                    _verts[v + 2] = zero;
                    _verts[v + 3] = zero;
                    _colors[v + 0] = clear;
                    _colors[v + 1] = clear;
                    _colors[v + 2] = clear;
                    _colors[v + 3] = clear;
                    continue;
                }

                float age = now - _dots[i].birthTime;
                if (age >= _dots[i].life)
                {
                    _dots[i].active = false;
                    _verts[v + 0] = zero;
                    _verts[v + 1] = zero;
                    _verts[v + 2] = zero;
                    _verts[v + 3] = zero;
                    _colors[v + 0] = clear;
                    _colors[v + 1] = clear;
                    _colors[v + 2] = clear;
                    _colors[v + 3] = clear;
                    continue;
                }

                float u = age / _dots[i].life;
                // Crisp initial bloom flash when wave first strikes the rock, then graceful fade
                float flash = Mathf.Exp(-age * 7.5f) * 1.15f;
                float fade = Mathf.Pow(1f - u, 1.65f);
                float hdr = (_dots[i].brightness + flash);

                Color c = new Color(
                    _dots[i].baseColor.r * hdr,
                    _dots[i].baseColor.g * hdr,
                    _dots[i].baseColor.b * hdr,
                    fade
                );

                // Slightly shrink as it fades out into darkness
                float s = _dots[i].size * Mathf.Lerp(1.12f, 0.58f, u);
                Vector3 p = _dots[i].position;
                Vector3 rx = camRight * s;
                Vector3 ry = camUp * s;

                _verts[v + 0] = p - rx - ry;
                _verts[v + 1] = p + rx - ry;
                _verts[v + 2] = p + rx + ry;
                _verts[v + 3] = p - rx + ry;

                _colors[v + 0] = c;
                _colors[v + 1] = c;
                _colors[v + 2] = c;
                _colors[v + 3] = c;
            }

            _mesh.vertices = _verts;
            _mesh.colors = _colors;
        }
    }
}
