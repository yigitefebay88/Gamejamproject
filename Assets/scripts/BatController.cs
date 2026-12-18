using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BatEcho
{
    /// <summary>
    /// First-person 3D bat flight controller using the new Unity Input System.
    /// Provides smooth inertia, subtle banking, sliding sphere collision, bump mini-echoes,
    /// and voluntary focused/360° echolocation pulses.
    /// </summary>
    public class BatController : MonoBehaviour
    {
        [Header("Flight Tuning")]
        public float flySpeed = 7.4f;
        public float boostMultiplier = 1.65f;
        public float verticalSpeed = 5.4f;
        public float acceleration = 10.5f;
        public float mouseSensitivity = 0.16f;
        public float batRadius = 0.62f;

        [Header("Sonar Cooldowns")]
        public float focusedCooldown = 0.42f;
        public float burstCooldown = 1.65f;

        public float FocusedReady01 => Mathf.Clamp01(1f - _focusedTimer / Mathf.Max(0.01f, focusedCooldown));
        public float BurstReady01 => Mathf.Clamp01(1f - _burstTimer / Mathf.Max(0.01f, burstCooldown));
        public float LastEchoDistance { get; private set; } = -1f;
        public int PulsesEmitted { get; private set; }
        public bool HasMoved { get; private set; }
        public bool HasPulsed { get; private set; }

        public event Action<MothTarget> OnMothCollected;
        public event Action OnExitReached;

        private Camera _cam;
        private BatAudioSynth _audio;
        private bool _controlEnabled;
        private float _yaw;
        private float _pitch;
        private float _currentRoll;
        private Vector3 _velocity;
        private float _focusedTimer;
        private float _burstTimer;
        private float _bumpSoundCooldown;
        private bool _exitTriggered;

        public void Initialize(Camera cam, BatAudioSynth audioSynth)
        {
            _cam = cam;
            _audio = audioSynth;
        }

        public void PlaceAt(Vector3 position, Quaternion rotation)
        {
            transform.position = position;
            Vector3 euler = rotation.eulerAngles;
            _yaw = euler.y;
            _pitch = euler.x > 180f ? euler.x - 360f : euler.x;
            _currentRoll = 0f;
            _velocity = Vector3.zero;
            _focusedTimer = 0f;
            _burstTimer = 0f;
            _exitTriggered = false;
            PulsesEmitted = 0;
            LastEchoDistance = -1f;
            HasMoved = false;
            HasPulsed = false;
            ApplyCameraTransform();
        }

        public void SetControlEnabled(bool enabled)
        {
            _controlEnabled = enabled;
            Cursor.lockState = enabled ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !enabled;
        }

        public void TriggerWelcomePulse()
        {
            if (SonarDotSystem.Instance == null) return;
            PulseReport r = SonarDotSystem.Instance.EmitFocusedPulse(
                transform.position + transform.forward * 0.2f,
                transform.forward,
                transform.right,
                transform.up
            );
            if (r.hitAnything) LastEchoDistance = r.closestDistance;
            _audio?.PlayFocusedPulse(r);
        }

        private void Update()
        {
            if (_focusedTimer > 0f) _focusedTimer -= Time.deltaTime;
            if (_burstTimer > 0f) _burstTimer -= Time.deltaTime;
            if (_bumpSoundCooldown > 0f) _bumpSoundCooldown -= Time.deltaTime;

            if (!_controlEnabled) return;

            var kb = Keyboard.current;
            var mouse = Mouse.current;

            // Mouse look
            if (mouse != null)
            {
                Vector2 delta = mouse.delta.ReadValue();
                _yaw += delta.x * mouseSensitivity;
                _pitch = Mathf.Clamp(_pitch - delta.y * mouseSensitivity, -78f, 78f);
            }

            // Movement input (3D flight relative to look orientation)
            Vector3 moveInput = Vector3.zero;
            float verticalInput = 0f;
            bool boost = false;

            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) moveInput.z += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) moveInput.z -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) moveInput.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) moveInput.x -= 1f;
                if (kb.eKey.isPressed) verticalInput += 1f;
                if (kb.cKey.isPressed || kb.leftCtrlKey.isPressed) verticalInput -= 1f;
                boost = kb.leftShiftKey.isPressed;
            }

            Quaternion lookRot = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 wishDir = lookRot * new Vector3(moveInput.x, 0f, moveInput.z);
            if (wishDir.sqrMagnitude > 1f) wishDir.Normalize();

            float speed = flySpeed * (boost ? boostMultiplier : 1f);
            Vector3 targetVel = wishDir * speed + Vector3.up * (verticalInput * verticalSpeed);

            if (moveInput.sqrMagnitude > 0.01f || Mathf.Abs(verticalInput) > 0.01f)
            {
                HasMoved = true;
            }

            _velocity = Vector3.Lerp(_velocity, targetVel, 1f - Mathf.Exp(-acceleration * Time.deltaTime));

            // Gentle banking roll during strafing for organic bat flight feel
            float targetRoll = -moveInput.x * 8.5f;
            _currentRoll = Mathf.Lerp(_currentRoll, targetRoll, 1f - Mathf.Exp(-7f * Time.deltaTime));

            // Move with sliding sphere collision
            MoveWithCollision(_velocity * Time.deltaTime);
            ApplyCameraTransform();

            // Check collectibles & exit
            CheckNearbyTargets();

            // Voluntary Echolocation Triggers
            bool wantFocused = (mouse != null && mouse.leftButton.wasPressedThisFrame)
                               || (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.fKey.wasPressedThisFrame));
            bool wantBurst = (mouse != null && mouse.rightButton.wasPressedThisFrame)
                             || (kb != null && kb.qKey.wasPressedThisFrame);

            if (wantFocused && _focusedTimer <= 0f)
            {
                EmitFocused();
            }
            else if (wantBurst && _burstTimer <= 0f)
            {
                EmitBurst();
            }
        }

        private void EmitFocused()
        {
            _focusedTimer = focusedCooldown;
            PulsesEmitted++;
            HasPulsed = true;

            if (SonarDotSystem.Instance != null)
            {
                PulseReport report = SonarDotSystem.Instance.EmitFocusedPulse(
                    transform.position + transform.forward * 0.25f,
                    transform.forward,
                    transform.right,
                    transform.up
                );
                if (report.hitAnything) LastEchoDistance = report.closestDistance;
                _audio?.PlayFocusedPulse(report);
            }
        }

        private void EmitBurst()
        {
            _burstTimer = burstCooldown;
            PulsesEmitted++;
            HasPulsed = true;

            if (SonarDotSystem.Instance != null)
            {
                PulseReport report = SonarDotSystem.Instance.EmitOmniBurst(
                    transform.position,
                    transform.right
                );
                if (report.hitAnything) LastEchoDistance = report.closestDistance;
                _audio?.PlayOmniBurst(report);
            }
        }

        private void MoveWithCollision(Vector3 displacement)
        {
            float dist = displacement.magnitude;
            if (dist > 0.0001f)
            {
                Vector3 dir = displacement / dist;
                if (Physics.SphereCast(transform.position, batRadius, dir, out RaycastHit hit, dist + 0.08f))
                {
                    EchoTarget target = hit.collider.GetComponent<EchoTarget>();
                    // Pass smoothly through moths and exit beacon
                    if (target != null && (target.surfaceType == EchoSurfaceType.Moth || target.surfaceType == EchoSurfaceType.ExitBeacon))
                    {
                        transform.position += displacement;
                    }
                    else
                    {
                        float moveAllowed = Mathf.Max(0f, hit.distance - 0.05f);
                        transform.position += dir * moveAllowed;

                        // Slide remaining velocity along surface plane
                        Vector3 remaining = displacement - dir * moveAllowed;
                        Vector3 slide = Vector3.ProjectOnPlane(remaining, hit.normal);
                        if (!Physics.SphereCast(transform.position, batRadius * 0.92f, slide.normalized, out _, slide.magnitude + 0.04f))
                        {
                            transform.position += slide;
                        }

                        float impactSpeed = Mathf.Abs(Vector3.Dot(_velocity, hit.normal));
                        _velocity = Vector3.ProjectOnPlane(_velocity, hit.normal) * 0.72f + hit.normal * 0.6f;

                        if (impactSpeed > 1.8f && _bumpSoundCooldown <= 0f)
                        {
                            _bumpSoundCooldown = 0.35f;
                            _audio?.PlayBump(Mathf.Clamp01(impactSpeed / 8f));
                            SonarDotSystem.Instance?.EmitCollisionSplash(hit.point, hit.normal);
                        }
                    }
                }
                else
                {
                    transform.position += displacement;
                }
            }

            // Extra depenetration safety against complex cave corners
            Collider[] overlaps = Physics.OverlapSphere(transform.position, batRadius);
            for (int i = 0; i < overlaps.Length; i++)
            {
                var col = overlaps[i];
                if (col is MeshCollider mc && !mc.convex)
                    continue;

                EchoTarget target = col.GetComponent<EchoTarget>();
                if (target != null && (target.surfaceType == EchoSurfaceType.Moth || target.surfaceType == EchoSurfaceType.ExitBeacon))
                    continue;

                Vector3 closest = col.ClosestPoint(transform.position);
                Vector3 push = transform.position - closest;
                float d = push.magnitude;
                if (d > 0.0001f && d < batRadius)
                {
                    transform.position += push.normalized * (batRadius - d + 0.01f);
                }
            }
        }

        private void CheckNearbyTargets()
        {
            Collider[] hits = Physics.OverlapSphere(transform.position, 1.55f);
            for (int i = 0; i < hits.Length; i++)
            {
                var moth = hits[i].GetComponent<MothTarget>();
                if (moth != null && !moth.IsCollected)
                {
                    moth.Collect();
                    _audio?.PlayMothCollect();
                    OnMothCollected?.Invoke(moth);
                }

                if (!_exitTriggered && hits[i].GetComponent<ExitBeacon>() != null)
                {
                    _exitTriggered = true;
                    _audio?.PlayExitVictory();
                    OnExitReached?.Invoke();
                }
            }

            // Generous exit trigger distance so reaching the sanctum feels rewarding
            if (!_exitTriggered && BatGameManager.Instance != null)
            {
                Vector3 exitPos = BatGameManager.Instance.ExitPosition;
                if ((transform.position - exitPos).sqrMagnitude < 4.2f * 4.2f)
                {
                    _exitTriggered = true;
                    _audio?.PlayExitVictory();
                    OnExitReached?.Invoke();
                }
            }
        }

        private void ApplyCameraTransform()
        {
            transform.rotation = Quaternion.Euler(_pitch, _yaw, _currentRoll);
            if (_cam != null)
            {
                // Tiny organic floating breath when hovering
                float bobY = Mathf.Sin(Time.time * 2.4f) * 0.035f;
                _cam.transform.position = transform.position + transform.up * bobY;
                _cam.transform.rotation = transform.rotation;
            }
        }
    }
}
