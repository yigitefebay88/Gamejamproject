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
        RetreatingToNest,
        Recovering
    }

    /// <summary>
    /// Owl enemy guarding its treasure nest.
    /// Listens for the player's shouts, stalks across the dark hall, turns player sonar rays RED
    /// while visible in the player's field of view, and retreats to its nest when hit by the spray.
    /// </summary>
    public class OwlEnemy : MonoBehaviour
    {
        [Header("Swappable Visual Prefab (Optional)")]
        public GameObject customOwlPrefab;

        [Header("AI Tuning")]
        public float patrolSpeed = 3.2f;
        public float chaseSpeed = 4.65f;
        public float retreatSpeed = 9.4f;
        public float recoverDuration = 5.5f;
        public float playerDetectRadius = 14f;
        public float attackRadius = 2.05f;
        public float redDotMaxRange = 26f;
        public float redDotFullRange = 4.5f;

        public OwlState State { get; private set; } = OwlState.Patrol;
        public bool IsInPlayerView { get; private set; }
        public float ProximityToPlayer01 { get; private set; }
        public Vector3 CenterPosition => transform.position;
        public Transform VisualSocket { get; private set; }

        public event Action OnOwlAlerted;
        public event Action OnOwlScreechRetreat;

        private Vector3 _nestHome;
        private readonly List<Vector3> _patrolPoints = new List<Vector3>();
        private int _patrolIndex;
        private Vector3 _lastHeardPos;
        private float _alertMemoryTimer;
        private float _recoverTimer;
        private float _pingTimer = 2.2f;
        private float _flapPhase;

        private Transform _leftWing;
        private Transform _rightWing;
        private PlayerController _player;
        private bool _active;

        public void Initialize(Vector3 nestHome, List<Vector3> patrolWaypoints, Material blackMat)
        {
            _nestHome = nestHome;
            _patrolPoints.Clear();
            _patrolPoints.AddRange(patrolWaypoints);
            _patrolIndex = 0;

            BuildVisual(blackMat);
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
            State = OwlState.Patrol;
            _patrolIndex = 0;
            _alertMemoryTimer = 0f;
            _recoverTimer = 0f;
            _pingTimer = 1.6f;
            IsInPlayerView = false;
        }

        public void HearShout(Vector3 shoutPos, float hearingRange)
        {
            if (!_active) return;
            if (State == OwlState.RetreatingToNest || State == OwlState.Recovering) return;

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
            if (State == OwlState.RetreatingToNest || State == OwlState.Recovering) return;

            _lastHeardPos = thiefPos + Vector3.up * 1.4f;
            _alertMemoryTimer = 11f;
            State = OwlState.AlertChase;
            OnOwlAlerted?.Invoke();
        }

        /// <summary>
        /// Called by the player's Owl Repellent Spray. Sends the owl fleeing back to its nest.
        /// </summary>
        public bool ApplyRepellentSpray()
        {
            if (State == OwlState.RetreatingToNest || State == OwlState.Recovering)
                return false;

            State = OwlState.RetreatingToNest;
            _alertMemoryTimer = 0f;
            IsInPlayerView = false;
            ProximityToPlayer01 = 0f;
            SonarDotSystem.Instance?.SetOwlProximity(0f);
            OnOwlScreechRetreat?.Invoke();
            return true;
        }

        private void BuildVisual(Material blackMat)
        {
            // Physics/sonar hit collider covering owl body and wing silhouette
            var col = gameObject.AddComponent<SphereCollider>();
            col.radius = 1.15f;
            col.isTrigger = false;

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

            // Temporary geometric owl placeholder (swap cleanly later via customOwlPrefab)
            var root = new GameObject("PlaceholderOwl_SwapMeLater");
            root.transform.SetParent(VisualSocket, false);

            var body = CreatePart(PrimitiveType.Capsule, "Body", root.transform, Vector3.zero, new Vector3(1.1f, 0.95f, 0.95f), blackMat);
            body.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);

            CreatePart(PrimitiveType.Sphere, "Head", root.transform, new Vector3(0f, 0.85f, 0.25f), Vector3.one * 0.86f, blackMat);

            // Feathered ear tufts
            var earL = CreatePart(PrimitiveType.Cube, "EarTuft_L", root.transform, new Vector3(-0.32f, 1.30f, 0.22f), new Vector3(0.18f, 0.42f, 0.16f), blackMat);
            earL.transform.localRotation = Quaternion.Euler(0f, 0f, 22f);
            var earR = CreatePart(PrimitiveType.Cube, "EarTuft_R", root.transform, new Vector3(0.32f, 1.30f, 0.22f), new Vector3(0.18f, 0.42f, 0.16f), blackMat);
            earR.transform.localRotation = Quaternion.Euler(0f, 0f, -22f);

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
                            _alertMemoryTimer = 3.5f;
                        }
                    }

                    MoveToward(_lastHeardPos, chaseSpeed, dt);

                    if (_alertMemoryTimer <= 0f)
                    {
                        State = OwlState.Patrol;
                    }
                    break;

                case OwlState.RetreatingToNest:
                    Vector3 retreatTarget = _nestHome + Vector3.up * 0.6f;
                    MoveToward(retreatTarget, retreatSpeed, dt);
                    if (Vector3.Distance(transform.position, retreatTarget) < 1.35f)
                    {
                        transform.position = _nestHome;
                        State = OwlState.Recovering;
                        _recoverTimer = recoverDuration;
                    }
                    break;

                case OwlState.Recovering:
                    _recoverTimer -= dt;
                    if (_recoverTimer <= 0f)
                    {
                        State = OwlState.Patrol;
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
        }

        private void UpdateWingAnimation(float dt)
        {
            if (_leftWing == null || _rightWing == null) return;

            if (State == OwlState.Recovering)
            {
                _leftWing.localRotation = Quaternion.Slerp(_leftWing.localRotation, Quaternion.Euler(0f, 0f, -55f), dt * 6f);
                _rightWing.localRotation = Quaternion.Slerp(_rightWing.localRotation, Quaternion.Euler(0f, 0f, 55f), dt * 6f);
                return;
            }

            float flapSpeed = State == OwlState.RetreatingToNest ? 16f : (State == OwlState.AlertChase ? 10.5f : 5.6f);
            float flapAmp = State == OwlState.RetreatingToNest ? 44f : 32f;
            _flapPhase += dt * flapSpeed;
            float angle = Mathf.Sin(_flapPhase) * flapAmp;

            _leftWing.localRotation = Quaternion.Euler(0f, 0f, angle);
            _rightWing.localRotation = Quaternion.Euler(0f, 0f, -angle);
        }

        private void UpdatePlayerViewThreatCheck()
        {
            bool visibleNow = false;
            float proximity01 = 0f;

            if (_player != null && State != OwlState.RetreatingToNest && State != OwlState.Recovering)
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
            _pingTimer -= dt;
            if (_pingTimer <= 0f)
            {
                _pingTimer = State == OwlState.AlertChase ? 1.5f : 3.1f;
                if (SonarDotSystem.Instance != null)
                {
                    EchoSurfaceType t = State == OwlState.RetreatingToNest ? EchoSurfaceType.ExitGate : EchoSurfaceType.Owl;
                    SonarDotSystem.Instance.EmitPassiveMarker(CenterPosition, t, 22, 1.8f, 1.15f);
                }
            }
        }
    }
}
