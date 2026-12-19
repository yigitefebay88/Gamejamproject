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
        public float minGroundClearance = 1.45f;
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

        private SphereCollider _collider;
        private Transform _leftWing;
        private Transform _rightWing;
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
            // Physics/sonar hit collider covering owl body and wing silhouette
            _collider = gameObject.AddComponent<SphereCollider>();
            _collider.radius = 1.15f;
            _collider.isTrigger = false;

            var echo = gameObject.AddComponent<EchoTarget>();
            echo.surfaceType = EchoSurfaceType.Owl;
            echo.dotBrightness = 2.0f;
            echo.dotSizeScale = 1.35f;

            var socketGo = new GameObject("OwlVisualSocket");
            socketGo.transform.SetParent(transform, false);
            VisualSocket = socketGo.transform;

            if (customOwlPrefab != null)
            {
                Instantiate(customOwlPrefab, VisualSocket);
                return;
            }

            // Temporary geometric Prince Owl placeholder (swap cleanly later via customOwlPrefab)
            var root = new GameObject("PlaceholderPrinceOwl_SwapMeLater");
            root.transform.SetParent(VisualSocket, false);

            var body = CreatePart(PrimitiveType.Capsule, "Body", root.transform, Vector3.zero, new Vector3(1.1f, 0.95f, 0.95f), blackMat);
            body.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);

            CreatePart(PrimitiveType.Sphere, "Head", root.transform, new Vector3(0f, 0.85f, 0.25f), Vector3.one * 0.86f, blackMat);

            // Feathered ear tufts
            var earL = CreatePart(PrimitiveType.Cube, "EarTuft_L", root.transform, new Vector3(-0.32f, 1.30f, 0.22f), new Vector3(0.18f, 0.42f, 0.16f), blackMat);
            earL.transform.localRotation = Quaternion.Euler(0f, 0f, 22f);
            var earR = CreatePart(PrimitiveType.Cube, "EarTuft_R", root.transform, new Vector3(0.32f, 1.30f, 0.22f), new Vector3(0.18f, 0.42f, 0.16f), blackMat);
            earR.transform.localRotation = Quaternion.Euler(0f, 0f, -22f);

            // Subtle royal prince crown silhouette perched between the ear tufts
            Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
            var crownMat = new Material(unlitShader != null ? unlitShader : Shader.Find("BatEcho/BlackOccluder"));
            crownMat.SetColor("_BaseColor", new Color(0.95f, 0.78f, 0.22f, 1f));
            CreatePart(PrimitiveType.Cylinder, "PrinceCrownBand", root.transform, new Vector3(0f, 1.28f, 0.26f), new Vector3(0.46f, 0.08f, 0.46f), crownMat);
            CreatePart(PrimitiveType.Cube, "CrownSpire_C", root.transform, new Vector3(0f, 1.44f, 0.44f), new Vector3(0.10f, 0.22f, 0.08f), crownMat);
            CreatePart(PrimitiveType.Cube, "CrownSpire_L", root.transform, new Vector3(-0.16f, 1.40f, 0.36f), new Vector3(0.08f, 0.16f, 0.08f), crownMat);
            CreatePart(PrimitiveType.Cube, "CrownSpire_R", root.transform, new Vector3(0.16f, 1.40f, 0.36f), new Vector3(0.08f, 0.16f, 0.08f), crownMat);

            // Hooked beak
            var beak = CreatePart(PrimitiveType.Cube, "Beak", root.transform, new Vector3(0f, 0.78f, 0.72f), new Vector3(0.16f, 0.18f, 0.28f), blackMat);
            beak.transform.localRotation = Quaternion.Euler(35f, 0f, 0f);

            // Glowing crimson eye discs so player immediately locks onto the owl's gaze in darkness
            Shader eyeShader = Shader.Find("Universal Render Pipeline/Unlit");
            var eyeMat = new Material(eyeShader != null ? eyeShader : Shader.Find("BatEcho/BlackOccluder"));
            eyeMat.SetColor("_BaseColor", new Color(1.0f, 0.16f, 0.12f, 1f));
            CreatePart(PrimitiveType.Sphere, "Eye_L", root.transform, new Vector3(-0.21f, 0.92f, 0.62f), Vector3.one * 0.15f, eyeMat);
            CreatePart(PrimitiveType.Sphere, "Eye_R", root.transform, new Vector3(0.21f, 0.92f, 0.62f), Vector3.one * 0.15f, eyeMat);

            // Articulated wing pivots
            var lwPivot = new GameObject("LeftWingPivot");
            lwPivot.transform.SetParent(root.transform, false);
            lwPivot.transform.localPosition = new Vector3(-0.48f, 0.28f, -0.05f);
            CreatePart(PrimitiveType.Cube, "WingBlade_L", lwPivot.transform, new Vector3(-0.85f, 0f, 0f), new Vector3(1.75f, 0.10f, 0.72f), blackMat);
            _leftWing = lwPivot.transform;

            var rwPivot = new GameObject("RightWingPivot");
            rwPivot.transform.SetParent(root.transform, false);
            rwPivot.transform.localPosition = new Vector3(0.48f, 0.28f, -0.05f);
            CreatePart(PrimitiveType.Cube, "WingBlade_R", rwPivot.transform, new Vector3(0.85f, 0f, 0f), new Vector3(1.75f, 0.10f, 0.72f), blackMat);
            _rightWing = rwPivot.transform;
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

        private void Update()
        {
            float dt = Time.deltaTime;
            UpdateWingAnimation(dt);

            if (!_active) return;

            UpdateBehavior(dt);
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
                        float distToPlayer = Vector3.Distance(transform.position, _player.transform.position);
                        if (distToPlayer < playerDetectRadius + 4f)
                        {
                            _lastHeardPos = _player.transform.position + Vector3.up * 1.45f;
                            _alertMemoryTimer = Mathf.Max(_alertMemoryTimer, 4.5f);
                        }

                        if (distToPlayer <= attackRadius)
                        {
                            _player.TakeDamageFromOwl(transform.position);
                            // Slight swoop pullback after striking
                            Vector3 away = (transform.position - _player.transform.position).normalized;
                            transform.position += away * 2.2f + Vector3.up * 1.2f;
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
                // Only surfaces below the owl count as floor, never ceilings above it.
                if (h.point.y > p.y + 0.15f) continue;
                if (h.point.y > floorY) floorY = h.point.y;
            }

            float minY = floorY + minGroundClearance;
            if (p.y < minY) p.y = minY;

            float maxY = _castleBounds.max.y - 0.6f;
            if (maxY > minY && p.y > maxY) p.y = maxY;

            if (p.y != transform.position.y)
                transform.position = p;
        }

        private void UpdateWingAnimation(float dt)
        {
            if (_leftWing == null || _rightWing == null) return;

            if (State == OwlState.Respawning)
                return;

            float flapSpeed = State == OwlState.AlertChase ? 10.5f : 5.6f;
            float flapAmp = 32f;
            _flapPhase += dt * flapSpeed;
            float angle = Mathf.Sin(_flapPhase) * flapAmp;

            _leftWing.localRotation = Quaternion.Euler(0f, 0f, angle);
            _rightWing.localRotation = Quaternion.Euler(0f, 0f, -angle);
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
                    SonarDotSystem.Instance.EmitPassiveMarker(CenterPosition, EchoSurfaceType.Owl, 22, 1.8f, 1.15f);
                }
            }
        }
    }
}
