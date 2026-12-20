using System;
using System.Collections.Generic;
using UnityEngine;
using Yanki.Core;
using Yanki.Player;

namespace Yanki.Enemies
{
    public enum OwlState
    {
        Patrol,
        AlertChase,
        Respawning
    }

    /// <summary>
    /// Prince Owl enemy haunting its grand dark castle.
    /// Listens for the player's shouts, stalks across the wings, turns player sonar rays RED
    /// while close/visible, and vanishes when sprayed to respawn at a random spot in the castle after 5 seconds.
    /// </summary>
    public class OwlEnemy : MonoBehaviour
    {
        [Header("Swappable Visual Prefab (Optional)")]
        public GameObject customOwlPrefab;

        [Header("Ground Clearance")]
        public float minGroundClearance = 1.6f;
        public float groundProbeUp = 6f;
        public float groundProbeDown = 40f;

        [Header("AI Tuning")]
        public float patrolSpeed = 4.2f;
        public float chaseSpeed = 5.0f;
        public float minRespawnDistanceFromPlayer = 12f;
        public float respawnDuration = 12.0f;
        public float playerDetectRadius = 14f;
        public float attackRadius = 2.05f;
        public float redDotMaxRange = 26f;
        public float redDotFullRange = 4.5f;

        public OwlState State { get; private set; } = OwlState.Patrol;
        public bool IsInPlayerView { get; private set; }
        public bool IsRespawning => State == OwlState.Respawning;
        public float ProximityToPlayer01 { get; private set; }
        public float RespawnRemaining => State == OwlState.Respawning ? Mathf.Max(0f, _respawnTimer) : 0f;
        public Vector3 CenterPosition => transform.position;
        public Transform VisualSocket { get; private set; }

        public event Action OnOwlAlerted;
        public event Action OnOwlScreechRetreat;
        public event Action OnOwlRespawned;

        private Vector3 _nestHome;
        private Bounds _castleBounds = new Bounds(new Vector3(0f, 3.2f, 2f), new Vector3(81f, 6f, 85f));
        private readonly List<Vector3> _patrolPoints = new List<Vector3>();
        private int _patrolIndex;
        private Vector3 _lastHeardPos;
        private Vector3 _respawnPosition;
        private float _alertMemoryTimer;
        private float _respawnTimer;
        private float _pingTimer = 2.2f;
        private float _flapPhase;

        private CapsuleCollider _collider;
        private Transform _leftWing;
        private Transform _rightWing;
        private Transform _leftWingElbow;
        private Transform _rightWingElbow;
        private PlayerController _player;
        private bool _active;
        private static readonly RaycastHit[] _groundHits = new RaycastHit[24];

        public void Initialize(Vector3 nestHome, List<Vector3> patrolWaypoints, Material blackMat)
        {
            _nestHome = nestHome;
            _patrolPoints.Clear();
            _patrolPoints.AddRange(patrolWaypoints);
            _patrolIndex = 0;

            BuildVisual(blackMat);
            ResetOwl();
        }

        public void SetCastleBounds(Bounds bounds)
        {
            _castleBounds = bounds;
        }

        public void ReconfigureArena(Vector3 nestHome, List<Vector3> patrolWaypoints, Bounds bounds)
        {
            _nestHome = nestHome;
            _patrolPoints.Clear();
            _patrolPoints.AddRange(patrolWaypoints);
            _castleBounds = bounds;
            ResetOwl();
        }

        public void SetPlayerReference(PlayerController player)
        {
            _player = player;
        }

        public void SetActive(bool active)
        {
            _active = active;
            if (!active)
            {
                IsInPlayerView = false;
                ProximityToPlayer01 = 0f;
                SonarDotSystem.Instance?.SetOwlProximity(0f);
            }

            // An inactive owl must not leave a frozen silhouette or a live hit collider behind:
            // the castle keeps it hidden until the code gate opens, and a visible but inert owl
            // reads as a bug because the spray does nothing and sonar still paints it red.
            SetPresenceVisible(active && State != OwlState.Respawning);
        }

        public void ResetOwl()
        {
            transform.position = _nestHome;
            ClampAboveGround();
            State = OwlState.Patrol;
            _patrolIndex = 0;
            _alertMemoryTimer = 0f;
            _respawnTimer = 0f;
            _pingTimer = 1.6f;
            IsInPlayerView = false;
            ProximityToPlayer01 = 0f;
            SetPresenceVisible(true);
        }

        public void HearShout(Vector3 shoutPos, float hearingRange)
        {
            if (!_active) return;
            if (State == OwlState.Respawning) return;

            float dist = Vector3.Distance(transform.position, shoutPos);
            if (dist <= hearingRange)
            {
                _lastHeardPos = shoutPos + Vector3.up * 1.4f;
                _alertMemoryTimer = 8.5f;
                if (State != OwlState.AlertChase)
                {
                    State = OwlState.AlertChase;
                    OnOwlAlerted?.Invoke();
                }
            }
        }

        public void AlertFromTreasureStolen(Vector3 thiefPos)
        {
            if (!_active) return;
            if (State == OwlState.Respawning) return;

            _lastHeardPos = thiefPos + Vector3.up * 1.4f;
            _alertMemoryTimer = 11f;
            State = OwlState.AlertChase;
            OnOwlAlerted?.Invoke();
        }

        /// <summary>
        /// Called by the player's Owl Repellent Spray.
        /// Vanishes the Prince Owl and schedules a respawn at a random clear spot in the castle after 5 seconds.
        /// </summary>
        public bool ApplyRepellentSpray()
        {
            // An inactive owl is not present in the level, so there is nothing to repel.
            // Without this guard the respawn timer would start while Update is skipped,
            // leaving the owl invisible until something else re-activated it.
            if (!_active) return false;
            if (State == OwlState.Respawning)
                return false;

            Vector3 referencePos = _player != null ? _player.transform.position : transform.position;
            _respawnPosition = FindRandomRespawnPoint(referencePos);
            _respawnTimer = respawnDuration;
            _alertMemoryTimer = 0f;
            State = OwlState.Respawning;

            IsInPlayerView = false;
            ProximityToPlayer01 = 0f;
            SonarDotSystem.Instance?.SetOwlProximity(0f);

            // Hide visuals & disable hit collider during respawn cooldown.
            // Keep transform at hit spot briefly so EmitRepelBurst bursts right on the owl;
            // position moves to _respawnPosition when respawn completes.
            SetPresenceVisible(false);

            OnOwlScreechRetreat?.Invoke();
            return true;
        }

        private void SetPresenceVisible(bool visible)
        {
            if (VisualSocket != null) VisualSocket.gameObject.SetActive(visible);
            if (_collider != null) _collider.enabled = visible;
        }

        private Vector3 FindRandomRespawnPoint(Vector3 playerPos)
        {
            bool tallArena = _castleBounds.size.y > 10f;
            float minDistSqr = minRespawnDistanceFromPlayer * minRespawnDistanceFromPlayer;

            Vector3 fallback = _nestHome;
            float bestDistSqr = -1f;

            // Pick a random unobstructed spot anywhere inside the arena (avoiding right on top of the player)
            for (int attempt = 0; attempt < 40; attempt++)
            {
                float x = UnityEngine.Random.Range(_castleBounds.min.x, _castleBounds.max.x);
                float y = tallArena
                    ? UnityEngine.Random.Range(_castleBounds.min.y + 2f, _castleBounds.max.y - 2f)
                    : Mathf.Clamp(_nestHome.y, 2.8f, 4.5f);
                float z = UnityEngine.Random.Range(_castleBounds.min.z, _castleBounds.max.z);
                Vector3 candidate = new Vector3(x, y, z);

                float dx = candidate.x - playerPos.x;
                float dz = candidate.z - playerPos.z;
                float distSqr = dx * dx + dz * dz;

                if (distSqr > bestDistSqr)
                {
                    bestDistSqr = distSqr;
                    fallback = candidate;
                }

                if (distSqr < minDistSqr) continue;

                bool clear = !Physics.CheckSphere(candidate, 1.35f, ~0, QueryTriggerInteraction.Ignore);
                if (clear)
                    return candidate;
            }

            return fallback;
        }

        private int FindNearestPatrolIndex(Vector3 pos)
        {
            if (_patrolPoints.Count == 0) return 0;
            int best = 0;
            float bestSqr = float.MaxValue;
            for (int i = 0; i < _patrolPoints.Count; i++)
            {
                float sqr = (_patrolPoints[i] - pos).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = i;
                }
            }
            return best;
        }

        private void BuildVisual(Material blackMat)
        {
            // Sonar hit collider shaped like the whole owl (body + head + crown) so echo dots
            // cover the full silhouette instead of a single sphere around the torso.
            _collider = gameObject.AddComponent<CapsuleCollider>();
            _collider.direction = 1;
            _collider.radius = 0.72f;
            _collider.height = 2.7f;
            _collider.center = new Vector3(0f, 0.35f, 0.15f);
            _collider.isTrigger = false;

            var echo = gameObject.AddComponent<EchoTarget>();
            echo.surfaceType = EchoSurfaceType.Owl;
            echo.dotBrightness = 2.5f;
            echo.dotSizeScale = 2.0f;

            // Pure black on pure black is invisible. A faint cool tint keeps the silhouette
            // readable while still reading as a shadow creature in the dark.
            Material owlMat = blackMat;
            if (blackMat != null)
            {
                owlMat = new Material(blackMat);
                owlMat.name = "OwlBody_Shadow";
                if (owlMat.HasProperty("_BaseColor"))
                    owlMat.SetColor("_BaseColor", new Color(0.075f, 0.095f, 0.135f, 1f));
                if (owlMat.HasProperty("_Color"))
                    owlMat.SetColor("_Color", new Color(0.075f, 0.095f, 0.135f, 1f));
            }

            var socketGo = new GameObject("OwlVisualSocket");
            socketGo.transform.SetParent(transform, false);
            VisualSocket = socketGo.transform;

            if (customOwlPrefab != null)
            {
                Instantiate(customOwlPrefab, VisualSocket);
                return;
            }

            // Procedural Prince Owl: lofted body, head with facial disc, feathered wings,
            // hooked beak, ear tufts, tail fan and talons. No primitive placeholders.
            var root = new GameObject("PrinceOwl");
            root.transform.SetParent(VisualSocket, false);

            CreateMeshPart("Body", root.transform, Vector3.zero, BuildOwlBodyMesh(), owlMat);
            CreateMeshPart("Head", root.transform, new Vector3(0f, 0.88f, 0.24f), BuildOwlHeadMesh(), owlMat);
            CreateMeshPart("FacialDisc", root.transform, new Vector3(0f, 0.88f, 0.54f), BuildOwlDiscMesh(), owlMat);

            // Feathered ear tufts, swept back and slightly outward
            var earLPath = new List<Vector3>
            {
                new Vector3(-0.26f, 1.16f, 0.20f),
                new Vector3(-0.31f, 1.34f, 0.18f),
                new Vector3(-0.35f, 1.50f, 0.14f),
                new Vector3(-0.37f, 1.62f, 0.09f)
            };
            CreateMeshPart("EarTuft_L", root.transform, Vector3.zero, BuildTaperedTube("OwlEar_L", earLPath, new[] { 0.10f, 0.075f, 0.045f, 0.008f }, 8), owlMat);

            var earRPath = new List<Vector3>
            {
                new Vector3(0.26f, 1.16f, 0.20f),
                new Vector3(0.31f, 1.34f, 0.18f),
                new Vector3(0.35f, 1.50f, 0.14f),
                new Vector3(0.37f, 1.62f, 0.09f)
            };
            CreateMeshPart("EarTuft_R", root.transform, Vector3.zero, BuildTaperedTube("OwlEar_R", earRPath, new[] { 0.10f, 0.075f, 0.045f, 0.008f }, 8), owlMat);

            // Subtle royal prince crown silhouette perched between the ear tufts
            Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
            var crownMat = new Material(unlitShader != null ? unlitShader : Shader.Find("BatEcho/BlackOccluder"));
            crownMat.SetColor("_BaseColor", new Color(0.95f, 0.78f, 0.22f, 1f));
            CreatePart(PrimitiveType.Cylinder, "PrinceCrownBand", root.transform, new Vector3(0f, 1.30f, 0.22f), new Vector3(0.46f, 0.08f, 0.46f), crownMat);
            CreatePart(PrimitiveType.Cube, "CrownSpire_C", root.transform, new Vector3(0f, 1.46f, 0.38f), new Vector3(0.09f, 0.22f, 0.07f), crownMat);
            CreatePart(PrimitiveType.Cube, "CrownSpire_L", root.transform, new Vector3(-0.15f, 1.42f, 0.31f), new Vector3(0.07f, 0.16f, 0.07f), crownMat);
            CreatePart(PrimitiveType.Cube, "CrownSpire_R", root.transform, new Vector3(0.15f, 1.42f, 0.31f), new Vector3(0.07f, 0.16f, 0.07f), crownMat);

            // Hooked beak curving down over the facial disc
            var beakPath = new List<Vector3>
            {
                new Vector3(0f, 0.86f, 0.60f),
                new Vector3(0f, 0.80f, 0.76f),
                new Vector3(0f, 0.71f, 0.86f),
                new Vector3(0f, 0.62f, 0.88f)
            };
            CreateMeshPart("Beak", root.transform, Vector3.zero, BuildTaperedTube("OwlBeak", beakPath, new[] { 0.115f, 0.085f, 0.050f, 0.010f }, 8), owlMat);

            // Glowing crimson eye discs so player immediately locks onto the owl's gaze in darkness
            Shader eyeShader = Shader.Find("Universal Render Pipeline/Unlit");
            var eyeMat = new Material(eyeShader != null ? eyeShader : Shader.Find("BatEcho/BlackOccluder"));
            eyeMat.SetColor("_BaseColor", new Color(1.0f, 0.16f, 0.12f, 1f));
            CreatePart(PrimitiveType.Sphere, "Eye_L", root.transform, new Vector3(-0.20f, 0.90f, 0.70f), new Vector3(0.17f, 0.17f, 0.11f), eyeMat);
            CreatePart(PrimitiveType.Sphere, "Eye_R", root.transform, new Vector3(0.20f, 0.90f, 0.70f), new Vector3(0.17f, 0.17f, 0.11f), eyeMat);

            // Two-segment wings: shoulder flap plus an elbow that lags behind it, with
            // separate primary feathers fanning off the hand.
            var lwPivot = new GameObject("LeftWingPivot");
            lwPivot.transform.SetParent(root.transform, false);
            lwPivot.transform.localPosition = new Vector3(-0.34f, 0.34f, -0.02f);
            CreateMeshPart("Wing_L_Inner", lwPivot.transform, Vector3.zero,
                BuildOwlWingMesh("OwlWing_L_Inner", -1f, 0.62f, 0.70f, 0.46f, 0.15f, 0.09f, 0.10f, 3), owlMat);
            AddCovertFeathers(lwPivot.transform, -1f, owlMat);
            _leftWing = lwPivot.transform;

            var lwElbow = new GameObject("LeftWingElbow");
            lwElbow.transform.SetParent(lwPivot.transform, false);
            lwElbow.transform.localPosition = new Vector3(-0.62f, 0f, -0.05f);
            CreateMeshPart("Wing_L_Outer", lwElbow.transform, Vector3.zero,
                BuildOwlWingMesh("OwlWing_L_Outer", -1f, 0.58f, 0.46f, 0.16f, 0.09f, 0.02f, 0.16f, 4), owlMat);
            AddPrimaryFeathers(lwElbow.transform, -1f, owlMat);
            _leftWingElbow = lwElbow.transform;

            var rwPivot = new GameObject("RightWingPivot");
            rwPivot.transform.SetParent(root.transform, false);
            rwPivot.transform.localPosition = new Vector3(0.34f, 0.34f, -0.02f);
            CreateMeshPart("Wing_R_Inner", rwPivot.transform, Vector3.zero,
                BuildOwlWingMesh("OwlWing_R_Inner", 1f, 0.62f, 0.70f, 0.46f, 0.15f, 0.09f, 0.10f, 3), owlMat);
            AddCovertFeathers(rwPivot.transform, 1f, owlMat);
            _rightWing = rwPivot.transform;

            var rwElbow = new GameObject("RightWingElbow");
            rwElbow.transform.SetParent(rwPivot.transform, false);
            rwElbow.transform.localPosition = new Vector3(0.62f, 0f, -0.05f);
            CreateMeshPart("Wing_R_Outer", rwElbow.transform, Vector3.zero,
                BuildOwlWingMesh("OwlWing_R_Outer", 1f, 0.58f, 0.46f, 0.16f, 0.09f, 0.02f, 0.16f, 4), owlMat);
            AddPrimaryFeathers(rwElbow.transform, 1f, owlMat);
            _rightWingElbow = rwElbow.transform;

            // Short tail fan behind the body
            CreateMeshPart("Tail", root.transform, new Vector3(0f, -0.72f, -0.30f), BuildOwlTailMesh(), owlMat);

            // Talons tucked under the body
            for (int side = -1; side <= 1; side += 2)
            {
                for (int toe = -1; toe <= 1; toe++)
                {
                    var toePath = new List<Vector3>
                    {
                        new Vector3(side * 0.16f, -0.88f, 0.02f + toe * 0.05f),
                        new Vector3(side * 0.18f, -0.99f, 0.12f + toe * 0.09f),
                        new Vector3(side * 0.19f, -1.02f, 0.20f + toe * 0.12f)
                    };
                    CreateMeshPart($"Talon_{side}_{toe}", root.transform, Vector3.zero,
                        BuildTaperedTube("OwlTalon", toePath, new[] { 0.045f, 0.030f, 0.008f }, 6), owlMat);
                }
            }

            // Faint crimson aura so the owl is spottable before the first echo returns
            var glowGo = new GameObject("OwlGlowLight");
            glowGo.transform.SetParent(root.transform, false);
            glowGo.transform.localPosition = new Vector3(0f, 0.9f, 0.35f);
            var glow = glowGo.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(1.0f, 0.22f, 0.16f, 1f);
            glow.intensity = 1.9f;
            glow.range = 7.5f;
        }

        private static GameObject CreateMeshPart(string name, Transform parent, Vector3 localPos, Mesh mesh, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go;
        }

        private static GameObject CreatePart(PrimitiveType prim, string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
        {
            var go = GameObject.CreatePrimitive(prim);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go;
        }

        private static readonly float[] OwlBodyKeys = { 0f, 0.12f, 0.30f, 0.50f, 0.72f, 0.88f, 1f };
        private static readonly float[] OwlBodyVals = { 0.10f, 0.34f, 0.52f, 0.55f, 0.50f, 0.42f, 0.34f };
        private const float OwlBodyBottom = -0.95f;
        private const float OwlBodyTop = 0.62f;

        private static float OwlBodyProfile(float t)
        {
            for (int i = 0; i < OwlBodyKeys.Length - 1; i++)
            {
                if (t <= OwlBodyKeys[i + 1])
                {
                    float u = Mathf.InverseLerp(OwlBodyKeys[i], OwlBodyKeys[i + 1], t);
                    u = u * u * (3f - 2f * u);
                    return Mathf.Lerp(OwlBodyVals[i], OwlBodyVals[i + 1], u);
                }
            }
            return OwlBodyVals[OwlBodyVals.Length - 1];
        }

        /// <summary>
        /// Lofted owl torso: narrow tail stock, broad chest, tapering neck, with a slight
        /// forward chest bulge so the silhouette reads as a perched bird rather than a pill.
        /// </summary>
        private static Mesh BuildOwlBodyMesh()
        {
            const int rings = 26;
            const int sides = 22;

            var verts = new List<Vector3>();
            var tris = new List<int>();

            for (int r = 0; r < rings; r++)
            {
                float t = r / (float)(rings - 1);
                float p = OwlBodyProfile(t);
                float y = Mathf.Lerp(OwlBodyBottom, OwlBodyTop, t);
                float rx = p;
                float rz = p * 0.88f;
                float zOff = 0.05f * Mathf.Sin(t * Mathf.PI);

                for (int s = 0; s < sides; s++)
                {
                    float ang = (s / (float)sides) * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(ang) * rx, y, Mathf.Sin(ang) * rz + zOff));
                }
            }

            StitchRings(verts, tris, rings, sides);
            CapRing(verts, tris, 0, sides, new Vector3(0f, OwlBodyBottom - 0.04f, 0f));
            CapRing(verts, tris, rings - 1, sides, new Vector3(0f, OwlBodyTop + 0.04f, 0f));

            return FinishMesh("OwlBody", verts, tris);
        }

        /// <summary>
        /// Lofted owl skull, slightly wider than tall with a flattened face so the disc sits
        /// flush against it.
        /// </summary>
        private static Mesh BuildOwlHeadMesh()
        {
            const int rings = 18;
            const int sides = 20;
            const float rx = 0.50f;
            const float ry = 0.48f;
            const float rz = 0.48f;

            var verts = new List<Vector3>();
            var tris = new List<int>();

            for (int r = 0; r < rings; r++)
            {
                float phi = Mathf.Lerp(-Mathf.PI * 0.5f, Mathf.PI * 0.5f, r / (float)(rings - 1));
                float cy = Mathf.Sin(phi);
                float cr = Mathf.Cos(phi);

                for (int s = 0; s < sides; s++)
                {
                    float ang = (s / (float)sides) * Mathf.PI * 2f;
                    float x = Mathf.Cos(ang) * cr * rx;
                    float z = Mathf.Sin(ang) * cr * rz;
                    if (z > 0f) z *= 0.90f;
                    verts.Add(new Vector3(x, cy * ry, z));
                }
            }

            StitchRings(verts, tris, rings, sides);
            return FinishMesh("OwlHead", verts, tris);
        }

        /// <summary>
        /// Shallow facial disc facing +Z, the flat heart-shaped plate real owls have around
        /// the eyes.
        /// </summary>
        private static Mesh BuildOwlDiscMesh()
        {
            const int rings = 8;
            const int sides = 24;
            const float radius = 0.42f;
            const float depth = 0.16f;

            var verts = new List<Vector3>();
            var tris = new List<int>();

            verts.Add(new Vector3(0f, 0f, depth));

            for (int r = 1; r <= rings; r++)
            {
                float u = r / (float)rings;
                float z = depth * (1f - u * u);
                for (int s = 0; s < sides; s++)
                {
                    float ang = (s / (float)sides) * Mathf.PI * 2f;
                    // Heart-shaped outline: pinch the top centre and widen the cheeks
                    float pinch = 1f - 0.22f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(ang)), 3f);
                    float rad = radius * u * pinch;
                    verts.Add(new Vector3(Mathf.Cos(ang) * rad, Mathf.Sin(ang) * rad * 1.05f, z));
                }
            }

            for (int s = 0; s < sides; s++)
            {
                int sNext = (s + 1) % sides;
                tris.Add(0);
                tris.Add(1 + s);
                tris.Add(1 + sNext);
            }

            for (int r = 0; r < rings - 1; r++)
            {
                int baseA = 1 + r * sides;
                int baseB = 1 + (r + 1) * sides;
                for (int s = 0; s < sides; s++)
                {
                    int sNext = (s + 1) % sides;
                    tris.Add(baseA + s); tris.Add(baseB + s); tris.Add(baseB + sNext);
                    tris.Add(baseA + s); tris.Add(baseB + sNext); tris.Add(baseA + sNext);
                }
            }

            return FinishMesh("OwlDisc", verts, tris);
        }

        /// <summary>
        /// Feathered wing blade: lofted along the span with a scalloped trailing edge so the
        /// primaries read as separate feathers instead of a flat plate.
        /// </summary>
        private static Mesh BuildOwlWingMesh(string name, float sign, float span, float rootChord, float tipChord, float rootThick, float tipThick, float sweep, int notches)
        {
            const int stations = 20;
            const int sides = 10;

            var verts = new List<Vector3>();
            var tris = new List<int>();

            for (int i = 0; i < stations; i++)
            {
                float u = i / (float)(stations - 1);
                float x = sign * u * span;
                float chord = Mathf.Lerp(rootChord, tipChord, Mathf.Pow(u, 0.85f));
                float thick = Mathf.Lerp(rootThick, tipThick, u);

                // Scalloped trailing edge: pull the rear of each feather notch inward
                float scallop = 0.5f + 0.5f * Mathf.Cos(u * notches * Mathf.PI * 2f);
                chord *= 1f - 0.13f * scallop;

                float cz = -sweep * u * u - 0.05f * scallop;
                float cy = 0.05f * Mathf.Sin(u * Mathf.PI);

                for (int s = 0; s < sides; s++)
                {
                    float ang = (s / (float)sides) * Mathf.PI * 2f;
                    verts.Add(new Vector3(
                        x,
                        cy + Mathf.Sin(ang) * thick * 0.5f,
                        cz + Mathf.Cos(ang) * chord * 0.5f));
                }
            }

            StitchRings(verts, tris, stations, sides);
            CapRing(verts, tris, 0, sides, RingCenter(verts, 0, sides));
            CapRing(verts, tris, stations - 1, sides, RingCenter(verts, stations - 1, sides));

            return FinishMesh(name, verts, tris);
        }

        /// <summary>
        /// Small overlapping covert feathers along the leading edge of the inner wing so the
        /// shoulder reads as layered plumage instead of one smooth plate.
        /// </summary>
        private static void AddCovertFeathers(Transform shoulder, float sign, Material mat)
        {
            const int count = 4;
            for (int i = 0; i < count; i++)
            {
                float u = i / (float)(count - 1);
                float length = Mathf.Lerp(0.34f, 0.24f, u);
                float width = Mathf.Lerp(0.20f, 0.15f, u);
                float yaw = sign * Mathf.Lerp(-4f, 18f, u);

                var covert = CreateMeshPart($"Covert_{i}", shoulder, Vector3.zero,
                    BuildFeatherBlade($"OwlCovert_{i}", length, width, 0.026f, sign), mat);
                covert.transform.localPosition = new Vector3(sign * (0.10f + u * 0.40f), 0.055f, -0.06f - u * 0.05f);
                covert.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            }
        }

        /// <summary>
        /// Fans five individual primary feathers off the hand so the wingtip reads as
        /// separate flight feathers instead of one solid blade.
        /// </summary>
        private static void AddPrimaryFeathers(Transform elbow, float sign, Material mat)
        {
            const int count = 5;
            for (int i = 0; i < count; i++)
            {
                float u = i / (float)(count - 1);
                float length = Mathf.Lerp(0.62f, 0.40f, u);
                float width = Mathf.Lerp(0.17f, 0.11f, u);
                float yaw = sign * Mathf.Lerp(-6f, 26f, u);
                float pitch = Mathf.Lerp(2f, -8f, u);

                var feather = CreateMeshPart($"Primary_{i}", elbow, Vector3.zero,
                    BuildFeatherBlade($"OwlPrimary_{i}", length, width, 0.030f, sign), mat);
                feather.transform.localPosition = new Vector3(sign * 0.50f, 0f, -0.02f - u * 0.06f);
                feather.transform.localRotation = Quaternion.Euler(pitch, yaw, 0f);
            }
        }

        /// <summary>
        /// Single flight feather: a thin lofted blade with a rounded tip, pointing along X.
        /// </summary>
        private static Mesh BuildFeatherBlade(string name, float length, float width, float thick, float sign)
        {
            const int stations = 10;
            const int sides = 8;

            var verts = new List<Vector3>();
            var tris = new List<int>();

            for (int i = 0; i < stations; i++)
            {
                float u = i / (float)(stations - 1);
                float x = sign * u * length;
                float taper = Mathf.Sin(Mathf.Clamp01(u * 1.15f) * Mathf.PI * 0.5f);
                float chord = width * Mathf.Lerp(0.55f, 1f, taper) * (1f - 0.55f * Mathf.Pow(u, 3f));
                float th = thick * (1f - 0.6f * u);

                for (int s = 0; s < sides; s++)
                {
                    float ang = (s / (float)sides) * Mathf.PI * 2f;
                    verts.Add(new Vector3(x, Mathf.Sin(ang) * th * 0.5f, Mathf.Cos(ang) * chord * 0.5f));
                }
            }

            StitchRings(verts, tris, stations, sides);
            CapRing(verts, tris, 0, sides, RingCenter(verts, 0, sides));
            CapRing(verts, tris, stations - 1, sides, RingCenter(verts, stations - 1, sides));

            return FinishMesh(name, verts, tris);
        }

        /// <summary>
        /// Short fanned tail: a lofted blade spanning X with a rounded, feathered rear edge.
        /// </summary>
        private static Mesh BuildOwlTailMesh()
        {
            const int stations = 15;
            const int sides = 10;
            const float halfSpan = 0.30f;

            var verts = new List<Vector3>();
            var tris = new List<int>();

            for (int i = 0; i < stations; i++)
            {
                float u = i / (float)(stations - 1);
                float x = Mathf.Lerp(-halfSpan, halfSpan, u);
                float a = Mathf.Abs(x) / halfSpan;
                float chord = Mathf.Lerp(0.36f, 0.20f, Mathf.Pow(a, 0.7f));
                float thick = Mathf.Lerp(0.075f, 0.025f, a);
                float cz = -0.06f * a * a;

                for (int s = 0; s < sides; s++)
                {
                    float ang = (s / (float)sides) * Mathf.PI * 2f;
                    verts.Add(new Vector3(x, Mathf.Sin(ang) * thick * 0.5f, cz + Mathf.Cos(ang) * chord * 0.5f));
                }
            }

            StitchRings(verts, tris, stations, sides);
            CapRing(verts, tris, 0, sides, RingCenter(verts, 0, sides));
            CapRing(verts, tris, stations - 1, sides, RingCenter(verts, stations - 1, sides));

            return FinishMesh("OwlTail", verts, tris);
        }

        /// <summary>
        /// Lofted tube along a curved path with per-point radii, used for ear tufts, the
        /// hooked beak and the talons.
        /// </summary>
        private static Mesh BuildTaperedTube(string name, List<Vector3> path, float[] radii, int sides)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();

            for (int i = 0; i < path.Count; i++)
            {
                Vector3 fwd = i < path.Count - 1 ? path[i + 1] - path[i] : path[i] - path[i - 1];
                if (fwd.sqrMagnitude < 1e-5f) fwd = Vector3.up;
                fwd.Normalize();

                Vector3 right = Vector3.Cross(Vector3.up, fwd);
                if (right.sqrMagnitude < 1e-4f) right = Vector3.right;
                right.Normalize();
                Vector3 up = Vector3.Cross(fwd, right).normalized;

                float rad = radii[Mathf.Min(i, radii.Length - 1)];
                for (int s = 0; s < sides; s++)
                {
                    float ang = (s / (float)sides) * Mathf.PI * 2f;
                    verts.Add(path[i] + right * (Mathf.Cos(ang) * rad) + up * (Mathf.Sin(ang) * rad));
                }
            }

            StitchRings(verts, tris, path.Count, sides);
            CapRing(verts, tris, 0, sides, path[0]);
            CapRing(verts, tris, path.Count - 1, sides, path[path.Count - 1]);

            return FinishMesh(name, verts, tris);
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

        private static Mesh FinishMesh(string name, List<Vector3> verts, List<int> tris)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            EnsureOutwardNormals(mesh);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Flips triangle winding if the generated normals point inward, so every lofted
        /// part is lit and culled correctly.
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
                var subTris = mesh.GetTriangles(sub);
                for (int i = 0; i < subTris.Length; i += 3)
                {
                    int tmp = subTris[i];
                    subTris[i] = subTris[i + 2];
                    subTris[i + 2] = tmp;
                }
                mesh.SetTriangles(subTris, sub);
            }
            mesh.RecalculateNormals();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            UpdateWingAnimation(dt);

            if (!_active) return;

            UpdateBehavior(dt);
            // Clamp every frame, not just while moving, so the owl can never sink into
            // the floor between waypoints or after a swoop pullback.
            ClampAboveGround();
            UpdatePlayerViewThreatCheck();
            UpdatePassiveThreatPing(dt);
        }

        private void UpdateBehavior(float dt)
        {
            switch (State)
            {
                case OwlState.Patrol:
                    if (_patrolPoints.Count > 0)
                    {
                        Vector3 target = _patrolPoints[_patrolIndex];
                        MoveToward(target, patrolSpeed, dt);
                        if (Vector3.Distance(transform.position, target) < 1.2f)
                        {
                            _patrolIndex = (_patrolIndex + 1) % _patrolPoints.Count;
                        }
                    }

                    if (_player != null && Vector3.Distance(transform.position, _player.transform.position) < playerDetectRadius)
                    {
                        _lastHeardPos = _player.transform.position + Vector3.up * 1.4f;
                        _alertMemoryTimer = 7f;
                        State = OwlState.AlertChase;
                        OnOwlAlerted?.Invoke();
                    }
                    break;

                case OwlState.AlertChase:
                    _alertMemoryTimer -= dt;
                    if (_player != null)
                    {
                        Vector3 playerCenter = _player.transform.position + Vector3.up * 0.9f;
                        Vector3 toPlayer = transform.position - playerCenter;
                        float distToPlayer = toPlayer.magnitude;
                        float horizDist = new Vector2(toPlayer.x, toPlayer.z).magnitude;
                        if (distToPlayer < playerDetectRadius + 4f)
                        {
                            _lastHeardPos = _player.transform.position + Vector3.up * 1.45f;
                            _alertMemoryTimer = Mathf.Max(_alertMemoryTimer, 4.5f);
                        }

                        if (horizDist <= attackRadius && Mathf.Abs(toPlayer.y) <= 2.2f && _player.TakeDamageFromOwl(transform.position))
                        {
                            // Slight swoop pullback after landing a strike
                            Vector3 away = transform.position - _player.transform.position;
                            away.y = 0f;
                            if (away.sqrMagnitude < 0.001f) away = -transform.forward;
                            transform.position += away.normalized * 2.2f + Vector3.up * 0.55f;
                            ClampAboveGround();
                            _alertMemoryTimer = 3.5f;
                        }
                    }

                    MoveToward(_lastHeardPos, chaseSpeed, dt);

                    if (_alertMemoryTimer <= 0f)
                    {
                        State = OwlState.Patrol;
                    }
                    break;

                case OwlState.Respawning:
                    _respawnTimer -= dt;
                    if (_respawnTimer <= 0f)
                    {
                        transform.position = _respawnPosition;
                        ClampAboveGround();
                        _patrolIndex = FindNearestPatrolIndex(_respawnPosition);
                        State = OwlState.Patrol;
                        _pingTimer = 2.4f;
                        SetPresenceVisible(true);
                        SonarDotSystem.Instance?.EmitPassiveMarker(CenterPosition, EchoSurfaceType.Owl, 34, 2.0f, 1.25f);
                        OnOwlRespawned?.Invoke();
                    }
                    break;
            }
        }

        private void MoveToward(Vector3 target, float speed, float dt)
        {
            Vector3 toTarget = target - transform.position;
            float dist = toTarget.magnitude;
            if (dist < 0.05f) return;

            Vector3 dir = toTarget / dist;
            // Gentle obstacle glide around pillars
            Vector3 step = dir * (speed * dt);
            transform.position += step;

            Vector3 flat = new Vector3(dir.x, 0f, dir.z);
            if (flat.sqrMagnitude > 0.001f)
            {
                Quaternion look = Quaternion.LookRotation(flat.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, look, 1f - Mathf.Exp(-5.5f * dt));
            }

            ClampAboveGround();
        }

        /// <summary>
        /// Keeps the owl from sinking into floors, ramps and ocean water.
        /// Probes straight down, ignores its own collider, and lifts the owl to a minimum
        /// clearance above the highest surface underneath it.
        /// </summary>
        private void ClampAboveGround()
        {
            Vector3 p = transform.position;

            float floorY = _castleBounds.min.y;
            Vector3 probeOrigin = new Vector3(p.x, p.y + groundProbeUp, p.z);
            int count = Physics.RaycastNonAlloc(
                probeOrigin,
                Vector3.down,
                _groundHits,
                groundProbeUp + groundProbeDown,
                ~0,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                RaycastHit h = _groundHits[i];
                if (h.collider == null) continue;
                if (h.collider.GetComponentInParent<OwlEnemy>() == this) continue;
                // Ignore the player so flying over them never lifts the owl above attack range.
                if (h.collider.GetComponentInParent<PlayerController>() != null) continue;
                // Only surfaces below the owl count as floor, never ceilings above it.
                if (h.point.y > p.y + 0.15f) continue;
                if (h.point.y > floorY) floorY = h.point.y;
            }

            float minY = floorY + minGroundClearance;
            if (p.y < minY) p.y = minY;

            float maxY = _castleBounds.max.y - 0.6f;
            if (maxY > minY && p.y > maxY) p.y = maxY;

            // Keep the owl inside the room so it cannot drift into walls or out of bounds
            float pad = 1.2f;
            p.x = Mathf.Clamp(p.x, _castleBounds.min.x + pad, _castleBounds.max.x - pad);
            p.z = Mathf.Clamp(p.z, _castleBounds.min.z + pad, _castleBounds.max.z - pad);

            if (p != transform.position)
                transform.position = p;
        }

        private void UpdateWingAnimation(float dt)
        {
            if (_leftWing == null || _rightWing == null) return;

            if (State == OwlState.Respawning)
                return;

            // Real owls beat fast and deep when hunting and glide with a slow, shallow
            // beat while patrolling. The elbow lags the shoulder so the wing folds and
            // unfolds instead of rotating as one rigid plank.
            bool hunting = State == OwlState.AlertChase;
            float flapSpeed = hunting ? 11.5f : 5.2f;
            float flapAmp = hunting ? 46f : 26f;
            float elbowAmp = hunting ? 30f : 16f;
            float elbowLag = 0.9f;

            _flapPhase += dt * flapSpeed;
            float shoulder = Mathf.Sin(_flapPhase) * flapAmp;
            float elbow = Mathf.Sin(_flapPhase - elbowLag) * elbowAmp;

            // Slight forward sweep on the downstroke reads as a real wing beat
            float sweep = Mathf.Cos(_flapPhase) * (hunting ? 9f : 5f);
            // Feathering: the wing twists about its own span so the blade turns edge-on at
            // the top of the beat and flat on the downstroke, like a real flight feather.
            float twist = Mathf.Cos(_flapPhase) * (hunting ? 16f : 9f);

            _leftWing.localRotation = Quaternion.Euler(sweep + twist, 0f, shoulder);
            _rightWing.localRotation = Quaternion.Euler(sweep - twist, 0f, -shoulder);

            if (_leftWingElbow != null)
                _leftWingElbow.localRotation = Quaternion.Euler(0f, 0f, elbow);
            if (_rightWingElbow != null)
                _rightWingElbow.localRotation = Quaternion.Euler(0f, 0f, -elbow);
        }

        private void UpdatePlayerViewThreatCheck()
        {
            bool visibleNow = false;
            float proximity01 = 0f;

            if (_player != null && State != OwlState.Respawning)
            {
                Transform camTr = _player.CameraTransform;
                Vector3 eye = camTr.position;
                Vector3 toOwl = CenterPosition - eye;
                float dist = toOwl.magnitude;

                // Smooth proximity curve: 0% red at >= 26m, ramps up steeply as owl gets close
                float linear = 1f - Mathf.Clamp01((dist - redDotFullRange) / Mathf.Max(0.1f, redDotMaxRange - redDotFullRange));
                proximity01 = Mathf.Pow(linear, 1.35f);

                if (dist <= redDotMaxRange + 6f)
                {
                    float angle = Vector3.Angle(camTr.forward, toOwl);
                    if (angle <= 48f)
                    {
                        if (Physics.Raycast(eye, toOwl.normalized, out RaycastHit hit, dist + 0.2f, ~0, QueryTriggerInteraction.Ignore))
                        {
                            if (hit.collider.GetComponentInParent<OwlEnemy>() == this)
                                visibleNow = true;
                        }
                        else
                        {
                            visibleNow = true;
                        }
                    }
                }
            }

            IsInPlayerView = visibleNow;
            ProximityToPlayer01 = proximity01;
            SonarDotSystem.Instance?.SetOwlProximity(proximity01);
        }

        private void UpdatePassiveThreatPing(float dt)
        {
            if (State == OwlState.Respawning) return;

            _pingTimer -= dt;
            if (_pingTimer <= 0f)
            {
                _pingTimer = State == OwlState.AlertChase ? 1.5f : 3.1f;
                if (SonarDotSystem.Instance != null)
                {
                    SonarDotSystem.Instance.EmitPassiveMarker(CenterPosition, EchoSurfaceType.Owl, 34, 2.4f, 1.35f);
                }
            }
        }
    }
}
