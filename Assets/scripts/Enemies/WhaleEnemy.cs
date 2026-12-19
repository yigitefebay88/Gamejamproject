using System;
using System.Collections.Generic;
using UnityEngine;
using Yanki.Core;
using Yanki.Player;

namespace Yanki.Enemies
{
    /// <summary>
    /// Giant deep-sea whale that chases the player through the underwater obstacle course
    /// toward the submarine escape hatch. Scales red sonar threat proximity as it closes in.
    /// </summary>
    public class WhaleEnemy : MonoBehaviour
    {
        [Header("Chase Tuning")]
        public float baseChaseSpeed = 6.2f;
        public float catchupSpeed = 9.4f;
        public float catchupDistance = 24f;
        public float minY = -10.5f;
        public float maxY = -1.5f;

        [Header("Bite (body-relative)")]
        public float mouthOffset = 6.6f;
        public float tailOffset = -5.2f;
        public float biteRadius = 2.6f;
        public float bodyBiteRadius = 2.2f;

        [Header("Body Clearance")]
        public float bodyRadius = 1.9f;
        public float bodyHalfHeight = 1.40f;
        public float bodyTopHeight = 2.55f;
        public float boundsPadding = 0.45f;

        [Header("Obstacle Avoidance")]
        public float avoidanceProbeDistance = 16f;
        public float avoidanceProbeRadius = 1.7f;
        public float avoidanceTurnRate = 3.2f;
        public int avoidanceYawSteps = 6;
        public float avoidanceYawStepDegrees = 18f;
        public int avoidancePitchSteps = 2;
        public float avoidancePitchStepDegrees = 22f;
        public float avoidanceDeviationPenalty = 0.14f;

        public bool IsActive { get; private set; }
        public float DistanceToPlayer { get; private set; } = 999f;
        public float DistanceToMouth { get; private set; } = 999f;
        public float DistanceToBody { get; private set; } = 999f;
        public Vector3 CenterPosition => transform.position;
        public Vector3 MouthPosition => transform.position + transform.forward * mouthOffset;

        public event Action OnWhaleBite;

        private PlayerController _player;
        private Transform _bodyRoot;
        private Transform _tailPivot;
        private Transform _finL;
        private Transform _finR;
        private float _swimPhase;
        private float _biteCooldown;
        private float _pingTimer = 1.4f;
        private bool _built;

        private Bounds _arenaBounds;
        private bool _hasArenaBounds;
        private Vector3 _steerDir = Vector3.forward;
        private static readonly RaycastHit[] _avoidHits = new RaycastHit[16];

        public void Initialize()
        {
            if (_built) return;
            _built = true;
            BuildWhaleVisual();
            SetActive(false);
        }

        public void SetPlayerReference(PlayerController player)
        {
            _player = player;
        }

        public void PlaceAndActivate(Vector3 startPos, Quaternion startRot)
        {
            transform.SetPositionAndRotation(startPos, startRot);
            _biteCooldown = 1.2f;
            _pingTimer = 0.8f;
            _steerDir = startRot * Vector3.forward;
            DistanceToPlayer = _player != null ? Vector3.Distance(transform.position, _player.transform.position) : 999f;
            DistanceToMouth = DistanceToPlayer;
            DistanceToBody = DistanceToPlayer;
            SetActive(true);
        }

        /// <summary>
        /// Binds the whale to the underwater arena so it can never swim out of the canyon
        /// or sink through the sea floor. Vertical limits are derived from the arena and
        /// the body height, which keeps the whale able to follow the player's full swim range.
        /// </summary>
        public void SetArenaBounds(Bounds bounds)
        {
            _arenaBounds = bounds;
            _hasArenaBounds = true;
            // The pivot sits at the middle of the hull, so the clearance has to cover the
            // body half height as well as the padding or the back breaks the surface and
            // the belly sinks into the sea floor. The upper limit is larger because the
            // dorsal fin and the swim bob both reach above the hull.
            minY = bounds.min.y + bodyHalfHeight + boundsPadding;
            maxY = bounds.max.y - bodyTopHeight - boundsPadding;
            if (minY > maxY)
            {
                float mid = (bounds.min.y + bounds.max.y) * 0.5f;
                minY = mid;
                maxY = mid;
            }
        }

        public void SetActive(bool active)
        {
            IsActive = active;
            gameObject.SetActive(active);
            if (!active)
            {
                SonarDotSystem.Instance?.SetOwlProximity(0f);
            }
        }

        private void BuildWhaleVisual()
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard") ?? Shader.Find("Universal Render Pipeline/Unlit");
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? lit;

            Material bodyMat = CreateMat("Whale_Skin", lit, new Color(0.052f, 0.092f, 0.148f, 1f), 0.66f);
            Material bellyMat = CreateMat("Whale_Belly", lit, new Color(0.40f, 0.455f, 0.52f, 1f), 0.44f);
            Material mouthMat = CreateMat("Whale_Mouth", lit, new Color(0.026f, 0.034f, 0.050f, 1f), 0.18f);
            Material eyeMat = new Material(unlit) { name = "Whale_Eye" };
            if (eyeMat.HasProperty("_BaseColor")) eyeMat.SetColor("_BaseColor", new Color(0.018f, 0.026f, 0.042f, 1f));
            if (eyeMat.HasProperty("_Color")) eyeMat.SetColor("_Color", new Color(0.018f, 0.026f, 0.042f, 1f));

            var col = gameObject.AddComponent<CapsuleCollider>();
            col.direction = 2;
            col.radius = 1.95f;
            col.height = 12.4f;
            col.center = new Vector3(0f, 0f, 0.4f);
            col.isTrigger = true;

            var echo = gameObject.AddComponent<EchoTarget>();
            echo.surfaceType = EchoSurfaceType.Owl;
            echo.dotBrightness = 2.0f;
            echo.dotSizeScale = 1.55f;

            // Everything visual hangs off a body root so the swim bob never moves the collider
            var bodyRoot = new GameObject("BodyRoot");
            bodyRoot.transform.SetParent(transform, false);
            _bodyRoot = bodyRoot.transform;

            // One continuous lofted body: rounded rostrum, deep chest, tapering tail stock,
            // split into a dark dorsal submesh and a pale ventral submesh.
            var bodyGo = new GameObject("Body");
            bodyGo.transform.SetParent(bodyRoot.transform, false);
            bodyGo.AddComponent<MeshFilter>().sharedMesh = BuildBodyMesh();
            var bodyMr = bodyGo.AddComponent<MeshRenderer>();
            bodyMr.sharedMaterials = new[] { bodyMat, bellyMat };
            bodyMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            bodyMr.receiveShadows = false;

            // Baleen mouth line running from the rostrum back along the jaw
            var mouthPath = new List<Vector3>();
            for (int i = 0; i <= 16; i++)
            {
                float t = Mathf.Lerp(0.015f, 0.30f, i / 16f);
                mouthPath.Add(BodySurfacePoint(t, -15f * Mathf.Deg2Rad, 0.015f));
            }
            var mouthGo = new GameObject("MouthLine");
            mouthGo.transform.SetParent(bodyRoot.transform, false);
            mouthGo.AddComponent<MeshFilter>().sharedMesh = BuildTubeAlongPath("WhaleMouthLine", mouthPath, 0.055f, 6);
            var mouthMr = mouthGo.AddComponent<MeshRenderer>();
            mouthMr.sharedMaterial = mouthMat;
            mouthMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mouthMr.receiveShadows = false;

            // Blowhole pair on the crown
            var blow = CreatePart(PrimitiveType.Sphere, "Blowhole", bodyRoot.transform, BodySurfacePoint(0.085f, 90f * Mathf.Deg2Rad, 0.01f), new Vector3(0.30f, 0.10f, 0.52f), mouthMat);
            blow.transform.localRotation = Quaternion.identity;

            // Small dark eyes set low behind the mouth line
            CreatePart(PrimitiveType.Sphere, "Eye_L", bodyRoot.transform, BodySurfacePoint(0.175f, -7f * Mathf.Deg2Rad, 0.02f) + new Vector3(-0.10f, 0f, 0f), Vector3.one * 0.17f, eyeMat);
            CreatePart(PrimitiveType.Sphere, "Eye_R", bodyRoot.transform, BodySurfacePoint(0.175f, -7f * Mathf.Deg2Rad, 0.02f) + new Vector3(0.10f, 0f, 0f), Vector3.one * 0.17f, eyeMat);

            // Small hooked dorsal fin
            var dorsalGo = new GameObject("DorsalFin");
            dorsalGo.transform.SetParent(bodyRoot.transform, false);
            dorsalGo.transform.localPosition = new Vector3(0f, 1.12f, -1.55f);
            dorsalGo.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            dorsalGo.AddComponent<MeshFilter>().sharedMesh = BuildFinMesh("WhaleDorsal", 1.15f, 1.65f, 0.34f, 0.24f, 0.04f, 0.55f, 0.04f, 1f);
            var dorsalMr = dorsalGo.AddComponent<MeshRenderer>();
            dorsalMr.sharedMaterial = bodyMat;
            dorsalMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            dorsalMr.receiveShadows = false;

            // Long swept pectoral flippers
            var finLPivot = new GameObject("PectoralFin_L");
            finLPivot.transform.SetParent(bodyRoot.transform, false);
            finLPivot.transform.localPosition = new Vector3(-1.38f, -0.62f, 1.55f);
            finLPivot.transform.localRotation = Quaternion.Euler(0f, -18f, 14f);
            var flGo = new GameObject("Blade_L");
            flGo.transform.SetParent(finLPivot.transform, false);
            flGo.AddComponent<MeshFilter>().sharedMesh = BuildFinMesh("WhaleFin_L", 3.15f, 1.45f, 0.52f, 0.34f, 0.05f, 0.85f, 0.10f, -1f);
            var flMr = flGo.AddComponent<MeshRenderer>();
            flMr.sharedMaterial = bodyMat;
            flMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            flMr.receiveShadows = false;
            _finL = finLPivot.transform;

            var finRPivot = new GameObject("PectoralFin_R");
            finRPivot.transform.SetParent(bodyRoot.transform, false);
            finRPivot.transform.localPosition = new Vector3(1.38f, -0.62f, 1.55f);
            finRPivot.transform.localRotation = Quaternion.Euler(0f, 18f, -14f);
            var frGo = new GameObject("Blade_R");
            frGo.transform.SetParent(finRPivot.transform, false);
            frGo.AddComponent<MeshFilter>().sharedMesh = BuildFinMesh("WhaleFin_R", 3.15f, 1.45f, 0.52f, 0.34f, 0.05f, 0.85f, 0.10f, 1f);
            var frMr = frGo.AddComponent<MeshRenderer>();
            frMr.sharedMaterial = bodyMat;
            frMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            frMr.receiveShadows = false;
            _finR = finRPivot.transform;

            // Articulated tail stock + broad notched fluke
            var tailPivot = new GameObject("TailPivot");
            tailPivot.transform.SetParent(bodyRoot.transform, false);
            tailPivot.transform.localPosition = new Vector3(0f, 0.02f, -5.35f);
            var flukeGo = new GameObject("TailFluke");
            flukeGo.transform.SetParent(tailPivot.transform, false);
            flukeGo.transform.localPosition = new Vector3(0f, 0f, -1.05f);
            flukeGo.AddComponent<MeshFilter>().sharedMesh = BuildFlukeMesh();
            var flukeMr = flukeGo.AddComponent<MeshRenderer>();
            flukeMr.sharedMaterial = bodyMat;
            flukeMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            flukeMr.receiveShadows = false;
            _tailPivot = tailPivot.transform;

            // Cold sonar-lit aura so the silhouette reads if the player looks back
            var lGo = new GameObject("WhaleGlowLight");
            lGo.transform.SetParent(bodyRoot.transform, false);
            lGo.transform.localPosition = new Vector3(0f, 0.95f, 4.2f);
            var pt = lGo.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.color = new Color(0.42f, 0.72f, 1.0f, 1f);
            pt.intensity = 2.6f;
            pt.range = 14f;
        }

        private static Material CreateMat(string name, Shader shader, Color color, float smoothness)
        {
            var mat = new Material(shader) { name = name };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            return mat;
        }

        private static GameObject CreatePart(PrimitiveType prim, string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
        {
            var go = GameObject.CreatePrimitive(prim);
            go.name = name;
            var c = go.GetComponent<Collider>();
            if (c != null) Destroy(c);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go;
        }

        private static readonly float[] BodyProfileKeys = { 0f, 0.05f, 0.13f, 0.26f, 0.42f, 0.58f, 0.74f, 0.88f, 1f };
        private static readonly float[] BodyProfileVals = { 0.09f, 0.50f, 0.80f, 0.97f, 1.00f, 0.88f, 0.60f, 0.32f, 0.12f };
        private const float BodyNoseZ = 7.4f;
        private const float BodyTailZ = -6.6f;
        private const float BodyHalfWidth = 1.62f;
        private const float BodyHalfHeight = 1.40f;

        private static float BodyProfile(float t)
        {
            for (int i = 0; i < BodyProfileKeys.Length - 1; i++)
            {
                if (t <= BodyProfileKeys[i + 1])
                {
                    float u = Mathf.InverseLerp(BodyProfileKeys[i], BodyProfileKeys[i + 1], t);
                    u = u * u * (3f - 2f * u);
                    return Mathf.Lerp(BodyProfileVals[i], BodyProfileVals[i + 1], u);
                }
            }
            return BodyProfileVals[BodyProfileVals.Length - 1];
        }

        private static float BodyCenterY(float t)
        {
            return Mathf.Lerp(0.12f, -0.02f, t) + Mathf.Sin(t * Mathf.PI) * 0.05f;
        }

        private static Vector3 BodySurfacePoint(float t, float angleRad, float outward)
        {
            float p = BodyProfile(t);
            float rx = p * BodyHalfWidth;
            float ry = p * BodyHalfHeight;
            float ca = Mathf.Cos(angleRad);
            float sa = Mathf.Sin(angleRad);
            float y = sa * ry;
            if (y < 0f) y *= 0.90f;
            Vector3 n = new Vector3(ca / Mathf.Max(0.001f, rx), sa / Mathf.Max(0.001f, ry), 0f).normalized;
            return new Vector3(ca * rx, BodyCenterY(t) + y, Mathf.Lerp(BodyNoseZ, BodyTailZ, t)) + n * outward;
        }

        private static Mesh BuildBodyMesh()
        {
            const int rings = 34;
            const int sides = 26;

            var verts = new List<Vector3>();
            var backTris = new List<int>();
            var bellyTris = new List<int>();
            var ringCy = new float[rings];
            var ringRy = new float[rings];

            for (int r = 0; r < rings; r++)
            {
                float t = 1f - r / (float)(rings - 1);
                float p = BodyProfile(t);
                float rx = p * BodyHalfWidth;
                float ry = p * BodyHalfHeight;
                float cy = BodyCenterY(t);
                ringCy[r] = cy;
                ringRy[r] = ry;

                for (int s = 0; s < sides; s++)
                {
                    float ang = (s / (float)sides) * Mathf.PI * 2f;
                    float ca = Mathf.Cos(ang);
                    float sa = Mathf.Sin(ang);

                    // Ventral throat pleats: a shallow radial ripple on the belly only
                    float pleat = 1f;
                    if (sa < -0.12f)
                        pleat += 0.016f * Mathf.Cos(ang * 8f) * Mathf.Clamp01(-sa);

                    float y = sa * ry * pleat;
                    if (y < 0f) y *= 0.90f;

                    verts.Add(new Vector3(ca * rx * pleat, cy + y, Mathf.Lerp(BodyNoseZ, BodyTailZ, t)));
                }
            }

            for (int r = 0; r < rings - 1; r++)
            {
                float relThresh = -(ringRy[r] + ringRy[r + 1]) * 0.5f * 0.16f;
                float cyAvg = (ringCy[r] + ringCy[r + 1]) * 0.5f;
                for (int s = 0; s < sides; s++)
                {
                    int sNext = (s + 1) % sides;
                    int i00 = r * sides + s;
                    int i01 = r * sides + sNext;
                    int i10 = (r + 1) * sides + s;
                    int i11 = (r + 1) * sides + sNext;

                    float rel = (verts[i00].y + verts[i01].y + verts[i10].y + verts[i11].y) * 0.25f - cyAvg;
                    var target = rel < relThresh ? bellyTris : backTris;

                    target.Add(i00); target.Add(i11); target.Add(i10);
                    target.Add(i00); target.Add(i01); target.Add(i11);
                }
            }

            // Rounded rostrum cap
            int noseCenter = verts.Count;
            verts.Add(new Vector3(0f, ringCy[rings - 1] + 0.02f, BodyNoseZ + 0.42f));
            for (int s = 0; s < sides; s++)
            {
                int sNext = (s + 1) % sides;
                backTris.Add(noseCenter);
                backTris.Add((rings - 1) * sides + sNext);
                backTris.Add((rings - 1) * sides + s);
            }

            // Tail stock cap
            int tailCenter = verts.Count;
            verts.Add(new Vector3(0f, ringCy[0], BodyTailZ - 0.18f));
            for (int s = 0; s < sides; s++)
            {
                int sNext = (s + 1) % sides;
                backTris.Add(tailCenter);
                backTris.Add(s);
                backTris.Add(sNext);
            }

            var mesh = new Mesh { name = "WhaleBody" };
            mesh.SetVertices(verts);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(backTris, 0);
            mesh.SetTriangles(bellyTris, 1);
            EnsureOutwardNormals(mesh);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildFlukeMesh()
        {
            const int stations = 27;
            const int sides = 12;
            const float halfSpan = 2.95f;

            var verts = new List<Vector3>();
            var tris = new List<int>();

            for (int i = 0; i < stations; i++)
            {
                float u = i / (float)(stations - 1);
                float x = Mathf.Lerp(-halfSpan, halfSpan, u);
                float a = Mathf.Abs(x) / halfSpan;
                float chord = Mathf.Lerp(2.45f, 0.42f, Mathf.Pow(a, 0.8f));
                chord -= Mathf.Lerp(0.62f, 0f, Mathf.Clamp01(a / 0.16f));
                float thick = Mathf.Lerp(0.34f, 0.045f, Mathf.Pow(a, 0.65f));
                float cz = -0.62f * a * a;
                float cy = 0.06f * Mathf.Sin(a * Mathf.PI);

                for (int s = 0; s < sides; s++)
                {
                    float ang = (s / (float)sides) * Mathf.PI * 2f;
                    verts.Add(new Vector3(x, cy + Mathf.Sin(ang) * thick * 0.5f, cz + Mathf.Cos(ang) * chord * 0.5f));
                }
            }

            StitchRings(verts, tris, stations, sides);
            CapRing(verts, tris, 0, sides, RingCenter(verts, 0, sides));
            CapRing(verts, tris, stations - 1, sides, RingCenter(verts, stations - 1, sides));

            var mesh = new Mesh { name = "WhaleFluke" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            EnsureOutwardNormals(mesh);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildFinMesh(string name, float span, float rootChord, float tipChord, float rootThick, float tipThick, float sweep, float camber, float sign)
        {
            const int stations = 15;
            const int sides = 10;

            var verts = new List<Vector3>();
            var tris = new List<int>();

            for (int i = 0; i < stations; i++)
            {
                float u = i / (float)(stations - 1);
                float x = sign * u * span;
                float chord = Mathf.Lerp(rootChord, tipChord, Mathf.Pow(u, 0.85f));
                float thick = Mathf.Lerp(rootThick, tipThick, u);
                float cz = -sweep * u * u;
                float cy = camber * Mathf.Sin(u * Mathf.PI);

                for (int s = 0; s < sides; s++)
                {
                    float ang = (s / (float)sides) * Mathf.PI * 2f;
                    verts.Add(new Vector3(x, cy + Mathf.Sin(ang) * thick * 0.5f, cz + Mathf.Cos(ang) * chord * 0.5f));
                }
            }

            StitchRings(verts, tris, stations, sides);
            CapRing(verts, tris, 0, sides, RingCenter(verts, 0, sides));
            CapRing(verts, tris, stations - 1, sides, RingCenter(verts, stations - 1, sides));

            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            EnsureOutwardNormals(mesh);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildTubeAlongPath(string name, List<Vector3> path, float radius, int sides)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();

            for (int i = 0; i < path.Count; i++)
            {
                Vector3 fwd = i < path.Count - 1 ? path[i + 1] - path[i] : path[i] - path[i - 1];
                if (fwd.sqrMagnitude < 1e-5f) fwd = Vector3.forward;
                fwd.Normalize();

                Vector3 right = Vector3.Cross(Vector3.up, fwd);
                if (right.sqrMagnitude < 1e-4f) right = Vector3.right;
                right.Normalize();
                Vector3 up = Vector3.Cross(fwd, right).normalized;

                for (int s = 0; s < sides; s++)
                {
                    float ang = (s / (float)sides) * Mathf.PI * 2f;
                    verts.Add(path[i] + right * (Mathf.Cos(ang) * radius) + up * (Mathf.Sin(ang) * radius));
                }
            }

            StitchRings(verts, tris, path.Count, sides);
            CapRing(verts, tris, 0, sides, path[0]);
            CapRing(verts, tris, path.Count - 1, sides, path[path.Count - 1]);

            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            EnsureOutwardNormals(mesh);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void StitchRings(List<Vector3> verts, List<int> tris, int rings, int sides)
        {
            for (int r = 0; r < rings - 1; r++)
            {
                for (int s = 0; s < sides; s++)
                {
                    int sNext = (s + 1) % sides;
                    int i00 = r * sides + s;
                    int i01 = r * sides + sNext;
                    int i10 = (r + 1) * sides + s;
                    int i11 = (r + 1) * sides + sNext;

                    tris.Add(i00); tris.Add(i11); tris.Add(i10);
                    tris.Add(i00); tris.Add(i01); tris.Add(i11);
                }
            }
        }

        private static void CapRing(List<Vector3> verts, List<int> tris, int ringIndex, int sides, Vector3 center)
        {
            int c = verts.Count;
            verts.Add(center);
            for (int s = 0; s < sides; s++)
            {
                int sNext = (s + 1) % sides;
                tris.Add(c);
                tris.Add(ringIndex * sides + s);
                tris.Add(ringIndex * sides + sNext);
            }
        }

        private static Vector3 RingCenter(List<Vector3> verts, int ringIndex, int sides)
        {
            Vector3 c = Vector3.zero;
            for (int s = 0; s < sides; s++) c += verts[ringIndex * sides + s];
            return c / sides;
        }

        /// <summary>
        /// Flips triangle winding if the generated normals point inward, so every
        /// procedurally lofted part is lit and culled correctly.
        /// </summary>
        private static void EnsureOutwardNormals(Mesh mesh)
        {
            mesh.RecalculateNormals();

            var verts = mesh.vertices;
            var normals = mesh.normals;
            if (verts.Length == 0 || normals.Length != verts.Length) return;

            Vector3 center = Vector3.zero;
            for (int i = 0; i < verts.Length; i++) center += verts[i];
            center /= verts.Length;

            float dot = 0f;
            for (int i = 0; i < verts.Length; i++) dot += Vector3.Dot(verts[i] - center, normals[i]);
            if (dot >= 0f) return;

            for (int sub = 0; sub < mesh.subMeshCount; sub++)
            {
                var tris = mesh.GetTriangles(sub);
                for (int i = 0; i < tris.Length; i += 3)
                {
                    int tmp = tris[i];
                    tris[i] = tris[i + 2];
                    tris[i + 2] = tmp;
                }
                mesh.SetTriangles(tris, sub);
            }
            mesh.RecalculateNormals();
        }

        private void Update()
        {
            if (!IsActive || _player == null) return;

            float dt = Time.deltaTime;
            if (_biteCooldown > 0f) _biteCooldown -= dt;

            // Swim animation: vertical fluke strokes drive the body, flippers glide
            _swimPhase += dt * 3.1f;
            float stroke = Mathf.Sin(_swimPhase);
            if (_tailPivot != null)
                _tailPivot.localRotation = Quaternion.Euler(stroke * 19f, 0f, 0f);
            if (_finL != null)
                _finL.localRotation = Quaternion.Euler(Mathf.Cos(_swimPhase * 0.55f) * 7f, 0f, 14f + Mathf.Sin(_swimPhase * 0.55f) * 8f);
            if (_finR != null)
                _finR.localRotation = Quaternion.Euler(Mathf.Cos(_swimPhase * 0.55f) * 7f, 0f, -14f - Mathf.Sin(_swimPhase * 0.55f) * 8f);
            if (_bodyRoot != null)
                _bodyRoot.localPosition = new Vector3(0f, stroke * 0.14f, 0f);

            // Smooth pursuit toward player position
            Vector3 target = _player.transform.position + Vector3.up * 0.6f;
            Vector3 toPlayer = target - transform.position;
            DistanceToPlayer = toPlayer.magnitude;

            // Bite geometry is measured against the actual body, not the pivot:
            // the jaw sits mouthOffset ahead of the centre and the hull runs back to tailOffset.
            Vector3 mouth = MouthPosition;
            Vector3 tail = transform.position + transform.forward * tailOffset;
            DistanceToMouth = Vector3.Distance(mouth, target);
            DistanceToBody = DistanceToSegment(target, tail, mouth);

            float tCatch = Mathf.Clamp01((DistanceToPlayer - 8f) / Mathf.Max(1f, catchupDistance));
            float speed = Mathf.Lerp(baseChaseSpeed, catchupSpeed, tCatch);

            if (DistanceToPlayer > 0.25f)
            {
                Vector3 desired = toPlayer / DistanceToPlayer;

                // Steer around rocks, canyon walls and the submarine instead of phasing through
                Vector3 steer = ResolveSteerDirection(desired);
                _steerDir = Vector3.Slerp(_steerDir, steer, 1f - Mathf.Exp(-avoidanceTurnRate * dt)).normalized;
                if (_steerDir.sqrMagnitude < 0.01f) _steerDir = steer;

                Vector3 nextPos = transform.position + _steerDir * (speed * dt);
                transform.position = ClampToArena(nextPos);

                Quaternion targetRot = Quaternion.LookRotation(_steerDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 1f - Mathf.Exp(-3.4f * dt));
            }

            // Red sonar threat ramps up as the whale's hull closes in
            float proximity01 = 1f - Mathf.Clamp01((DistanceToBody - 5f) / 22f);
            SonarDotSystem.Instance?.SetOwlProximity(proximity01);

            // Periodic crimson sonar pulse around the whale so players feel it behind them
            _pingTimer -= dt;
            if (_pingTimer <= 0f)
            {
                _pingTimer = DistanceToBody < 12f ? 0.9f : 1.7f;
                SonarDotSystem.Instance?.EmitPassiveMarker(transform.position + transform.forward * 2.5f, EchoSurfaceType.Owl, 20, 3.0f, 1.0f);
            }

            // Bite / ram damage check: jaw contact or hull contact, both body-relative
            bool jawContact = DistanceToMouth <= biteRadius;
            bool hullContact = DistanceToBody <= bodyBiteRadius;
            if ((jawContact || hullContact) && _biteCooldown <= 0f)
            {
                // Only count the bite when the hit actually landed; a player who is still
                // invulnerable from a previous hit must not trigger the damage toast.
                if (_player.TakeDamageFromOwl(transform.position))
                {
                    _biteCooldown = 2.0f;
                    OnWhaleBite?.Invoke();

                    // Brief recoil pullback so the player has a fair burst to swim away
                    if (DistanceToPlayer > 0.01f)
                    {
                        Vector3 back = (transform.position - target).normalized;
                        transform.position = ClampToArena(transform.position + back * 7.5f);
                    }
                }
                else
                {
                    _biteCooldown = 0.35f;
                }
            }
        }

        /// <summary>
        /// Shortest distance from a point to a line segment, used to measure how close the
        /// player is to the whale's hull between its tail stock and its jaw.
        /// </summary>
        private static float DistanceToSegment(Vector3 point, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 1e-6f) return Vector3.Distance(point, a);
            float t = Mathf.Clamp01(Vector3.Dot(point - a, ab) / lenSq);
            return Vector3.Distance(point, a + ab * t);
        }

        /// <summary>
        /// Keeps the whale inside the canyon and above the sea floor. Horizontal limits use
        /// the body radius so the hull never pokes through a wall; vertical limits use the
        /// body height so the belly never sinks into the ground.
        /// </summary>
        private Vector3 ClampToArena(Vector3 p)
        {
            if (_hasArenaBounds)
            {
                float pad = bodyRadius + boundsPadding;
                p.x = Mathf.Clamp(p.x, _arenaBounds.min.x + pad, _arenaBounds.max.x - pad);
                p.z = Mathf.Clamp(p.z, _arenaBounds.min.z + pad, _arenaBounds.max.z - pad);
            }
            p.y = Mathf.Clamp(p.y, minY, maxY);
            return p;
        }

        /// <summary>
        /// Picks the heading closest to the desired one that still has a clear swim path.
        /// Candidates fan out in yaw and pitch; each is scored by free distance minus a
        /// penalty for how far it deviates, so the whale slides past obstacles smoothly.
        /// </summary>
        private Vector3 ResolveSteerDirection(Vector3 desired)
        {
            if (desired.sqrMagnitude < 1e-4f) return desired;
            desired.Normalize();

            float bestScore = float.NegativeInfinity;
            Vector3 best = desired;

            Vector3 pitchAxis = Vector3.Cross(Vector3.up, desired);
            if (pitchAxis.sqrMagnitude < 1e-4f) pitchAxis = Vector3.right;
            pitchAxis.Normalize();

            for (int yi = 0; yi <= avoidanceYawSteps; yi++)
            {
                float yaw = avoidanceYawStepDegrees * yi;
                int sides = yi == 0 ? 1 : 2;
                for (int ys = 0; ys < sides; ys++)
                {
                    float yawSigned = ys == 0 ? yaw : -yaw;
                    for (int pi = -avoidancePitchSteps; pi <= avoidancePitchSteps; pi++)
                    {
                        float pitch = avoidancePitchStepDegrees * pi;
                        Vector3 cand = Quaternion.AngleAxis(pitch, pitchAxis) * desired;
                        cand = Quaternion.AngleAxis(yawSigned, Vector3.up) * cand;
                        if (cand.sqrMagnitude < 1e-4f) continue;
                        cand.Normalize();

                        float free = ProbeFreeDistance(transform.position, cand);
                        float score = free - Vector3.Angle(desired, cand) * avoidanceDeviationPenalty;
                        if (score > bestScore)
                        {
                            bestScore = score;
                            best = cand;
                        }
                    }
                }
            }

            return best;
        }

        /// <summary>
        /// Sphere-casts along a heading and returns the free distance before the first
        /// solid surface. The whale's own parts and the player are ignored.
        /// </summary>
        private float ProbeFreeDistance(Vector3 origin, Vector3 dir)
        {
            int count = Physics.SphereCastNonAlloc(
                origin,
                avoidanceProbeRadius,
                dir,
                _avoidHits,
                avoidanceProbeDistance,
                ~0,
                QueryTriggerInteraction.Ignore);

            float nearest = avoidanceProbeDistance;
            for (int i = 0; i < count; i++)
            {
                RaycastHit h = _avoidHits[i];
                if (h.collider == null) continue;
                if (h.collider.transform.IsChildOf(transform)) continue;
                if (_player != null && h.collider.transform.IsChildOf(_player.transform)) continue;
                if (h.distance < nearest) nearest = h.distance;
            }
            return nearest;
        }
    }
}
