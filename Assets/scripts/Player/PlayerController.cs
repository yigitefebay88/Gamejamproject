using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Yanki.Core;
using Yanki.Enemies;

namespace Yanki.Player
{
    /// <summary>
    /// Grounded first-person walking controller for the temporary human player.
    /// WASD = Walk, Shift = Sprint, Space = Jump, F = Shout/Echolocation, Q = 360° Shout, Left Click = Owl Repellent Spray.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement")]
        public float walkSpeed = 5.4f;
        public float sprintSpeed = 8.4f;
        public float jumpHeight = 1.2f;
        public float gravity = -19.6f;
        public float mouseSensitivity = 0.16f;
        public float eyeHeight = 1.62f;

        [Header("Shout Cooldowns")]
        public float shoutCooldown = 0.55f;
        public float burstCooldown = 2.0f;

        [Header("Health")]
        public int maxHealth = 3;

        [Header("Underwater Swimming")]
        public float swimSpeed = 6.8f;
        public float swimSprintSpeed = 10.6f;
        public float swimExhaustedSpeed = 4.4f;
        public float swimStaminaDrainSeconds = 5.0f;
        public float swimStaminaRefillSeconds = 4.0f;
        public float swimVerticalSpeed = 5.4f;
        public float swimMinY = -11.2f;
        public float swimMaxY = -3.4f;

        public int Health { get; private set; }
        public bool SwimmingEnabled { get; set; }
        public float SwimStamina01 { get; private set; } = 1f;
        public bool IsSwimStaminaExhausted => _swimStaminaExhausted;
        public float ShoutReady01 => Mathf.Clamp01(1f - _shoutTimer / Mathf.Max(0.01f, shoutCooldown));
        public float BurstReady01 => Mathf.Clamp01(1f - _burstTimer / Mathf.Max(0.01f, burstCooldown));
        public float SprayCharge01 => _spray != null ? _spray.Charge01 : 1f;
        public bool IsSpraying => _spray != null && _spray.IsSpraying;
        public float LastEchoDistance { get; private set; } = -1f;
        public int ShoutsEmitted { get; private set; }
        public bool HasMoved { get; private set; }
        public bool HasShouted { get; private set; }
        public bool HasSprayed { get; private set; }
        public bool SprayEnabled { get; set; } = true;
        public bool EcholocationDotsEnabled { get; set; } = true;
        public Transform CameraTransform => _cam != null ? _cam.transform : transform;

        public event Action<PulseReport> OnShoutEmitted;
        public event Action<bool> OnFootstep;
        public event Action<PulseReport> OnWideBurstEmitted;
        public event Action<bool> OnSprayStateChanged;
        public event Action OnOwlRepelled;
        public event Action<int> OnDamaged;
        public event Action OnDied;

        private CharacterController _cc;
        private Camera _cam;
        private CharacterPlaceholderRig _rig;
        private OwlRepellentSpray _spray;
        private OwlEnemy _owl;

        private bool _controlEnabled;
        private bool _swimStaminaExhausted;
        private float _yaw;
        private float _pitch;
        private float _verticalVel;
        private float _shoutTimer;
        private float _burstTimer;
        private float _stepTimer;
        private float _bobPhase;
        private float _invulnTimer;
        private bool _wasSpraying;
        private Vector3 _knockbackVel;

        public void Initialize(Camera cam, Material blackMat, Material ringMat)
        {
            _cam = cam;
            _cc = GetComponent<CharacterController>();
            _cc.height = 1.8f;
            _cc.radius = 0.40f;
            _cc.center = new Vector3(0f, 0.9f, 0f);
            _cc.slopeLimit = 50f;
            _cc.stepOffset = 0.42f;

            _cam.transform.SetParent(transform, false);
            _cam.transform.localPosition = new Vector3(0f, eyeHeight, 0f);
            _cam.transform.localRotation = Quaternion.identity;

            _rig = gameObject.AddComponent<CharacterPlaceholderRig>();
            _rig.Build(_cam.transform, blackMat, ringMat);

            _spray = gameObject.AddComponent<OwlRepellentSpray>();
            _spray.Initialize(_cam, _rig.SprayNozzle);
            _spray.OnSprayRepelledOwl += () => OnOwlRepelled?.Invoke();

            Health = maxHealth;
        }

        public void SetOwlReference(OwlEnemy owl)
        {
            _owl = owl;
        }

        public void PlaceAt(Vector3 position, float yawDegrees, bool resetStats = true)
        {
            bool prev = _cc.enabled;
            _cc.enabled = false;
            transform.position = position;
            transform.rotation = Quaternion.Euler(0f, yawDegrees, 0f);
            _cc.enabled = prev;

            _yaw = yawDegrees;
            _pitch = 0f;
            _verticalVel = 0f;
            _knockbackVel = Vector3.zero;
            _shoutTimer = 0f;
            _burstTimer = 0f;
            _stepTimer = 0.25f;
            _invulnTimer = 0f;
            _wasSpraying = false;
            if (resetStats)
            {
                Health = maxHealth;
                ShoutsEmitted = 0;
                LastEchoDistance = -1f;
                HasMoved = false;
                HasShouted = false;
                HasSprayed = false;
            }
            _spray?.ResetSpray();

            if (_cam != null)
            {
                _cam.transform.localPosition = new Vector3(0f, eyeHeight, 0f);
                _cam.transform.localRotation = Quaternion.identity;
            }
        }

        /// <summary>
        /// Refills health without touching the run stats. Used by the duel arena respawn,
        /// which must not end the run but also must not leave the player at zero health:
        /// TakeDamageFromOwl refuses to damage a player at zero, so a respawn without this
        /// would make the player permanently invulnerable.
        /// </summary>
        public void RestoreHealth()
        {
            Health = maxHealth;
            _invulnTimer = 1.6f;
        }

        public void SetSprayVisible(bool visible)
        {
            _rig?.SetSprayVisible(visible);
        }

        public void SetControlEnabled(bool enabled)
        {
            _controlEnabled = enabled;
            Cursor.lockState = enabled ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !enabled;
            if (!enabled && _wasSpraying)
            {
                _wasSpraying = false;
                OnSprayStateChanged?.Invoke(false);
            }
        }

        public void TriggerWelcomeShout()
        {
            if (!EcholocationDotsEnabled || SonarDotSystem.Instance == null || _cam == null) return;
            PulseReport r = SonarDotSystem.Instance.EmitShoutPulse(
                _cam.transform.position,
                _cam.transform.forward,
                _cam.transform.right,
                _cam.transform.up
            );
            if (r.hitAnything) LastEchoDistance = r.closestDistance;
            ShoutsEmitted++;
            OnShoutEmitted?.Invoke(r);
        }

        public bool TakeDamageFromOwl(Vector3 owlPos)
        {
            // Control is only enabled while the level is actually being played, so this
            // also blocks bites during pause, menus, code entry and transitions.
            if (!_controlEnabled) return false;
            if (_invulnTimer > 0f || Health <= 0) return false;

            _invulnTimer = 1.6f;
            Health = Mathf.Max(0, Health - 1);

            Vector3 push = transform.position - owlPos;
            push.y = 0f;
            if (push.sqrMagnitude < 0.001f) push = -transform.forward;
            _knockbackVel = push.normalized * 11f;
            _verticalVel = 3.5f;

            OnDamaged?.Invoke(Health);
            if (Health <= 0)
            {
                OnDied?.Invoke();
            }
            return true;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_shoutTimer > 0f) _shoutTimer -= dt;
            if (_burstTimer > 0f) _burstTimer -= dt;
            if (_invulnTimer > 0f) _invulnTimer -= dt;

            if (!_controlEnabled)
            {
                _spray?.Tick(false, _owl, dt);
                _rig?.UpdateViewmodel(0f, false, dt);
                return;
            }

            if (SwimmingEnabled)
            {
                UpdateSwimming(dt);
                return;
            }

            var kb = Keyboard.current;
            var mouse = Mouse.current;

            // Mouse look
            if (mouse != null)
            {
                Vector2 delta = mouse.delta.ReadValue();
                _yaw += delta.x * mouseSensitivity;
                _pitch = Mathf.Clamp(_pitch - delta.y * mouseSensitivity, -75f, 75f);
            }

            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            _cam.transform.localRotation = Quaternion.Euler(_pitch, 0f, 0f);

            // Grounded WASD movement
            Vector2 input = Vector2.zero;
            bool sprint = false;
            bool jump = false;

            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) input.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) input.y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) input.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) input.x -= 1f;
                sprint = kb.leftShiftKey.isPressed;
                jump = kb.spaceKey.wasPressedThisFrame;
            }

            if (input.sqrMagnitude > 1f) input.Normalize();
            if (input.sqrMagnitude > 0.01f) HasMoved = true;

            Vector3 moveDir = transform.right * input.x + transform.forward * input.y;
            float speed = sprint ? sprintSpeed : walkSpeed;
            Vector3 horizontalVel = moveDir * speed + _knockbackVel;
            _knockbackVel = Vector3.Lerp(_knockbackVel, Vector3.zero, 1f - Mathf.Exp(-7.5f * dt));

            if (_cc.isGrounded)
            {
                if (_verticalVel < 0f) _verticalVel = -2f;
                if (jump) _verticalVel = Mathf.Sqrt(jumpHeight * -2f * gravity);
            }
            _verticalVel += gravity * dt;

            Vector3 motion = horizontalVel + Vector3.up * _verticalVel;
            _cc.Move(motion * dt);

            // Subtle walking headbob & footstep echo ripples
            float moveMag = Mathf.Clamp01(input.magnitude * (sprint ? 1.25f : 1f));
            if (_cc.isGrounded && moveMag > 0.1f)
            {
                _bobPhase += dt * (sprint ? 11.5f : 7.8f);
                _cam.transform.localPosition = new Vector3(0f, eyeHeight + Mathf.Sin(_bobPhase) * 0.045f, 0f);

                _stepTimer -= dt;
                if (_stepTimer <= 0f)
                {
                    _stepTimer = sprint ? 0.34f : 0.50f;
                    if (EcholocationDotsEnabled)
                        SonarDotSystem.Instance?.EmitFootstepRipple(transform.position);
                    OnFootstep?.Invoke(sprint);
                }
            }
            else
            {
                _cam.transform.localPosition = Vector3.Lerp(
                    _cam.transform.localPosition,
                    new Vector3(0f, eyeHeight, 0f),
                    1f - Mathf.Exp(-10f * dt)
                );
            }

            // F = Human Shout / Echolocation Pulse (disabled in lit Forest chapter)
            if (EcholocationDotsEnabled && kb != null && kb.fKey.wasPressedThisFrame && _shoutTimer <= 0f)
            {
                EmitShout();
            }
            else if (EcholocationDotsEnabled && kb != null && kb.qKey.wasPressedThisFrame && _burstTimer <= 0f)
            {
                EmitWideShout();
            }

            // Left Click = Owl Repellent Spray (only once acquired in Castle)
            bool wantSpray = SprayEnabled && mouse != null && mouse.leftButton.isPressed;
            _spray.Tick(wantSpray, _owl, dt);
            if (_spray.IsSpraying) HasSprayed = true;

            if (_spray.IsSpraying != _wasSpraying)
            {
                _wasSpraying = _spray.IsSpraying;
                OnSprayStateChanged?.Invoke(_wasSpraying);
            }

            _rig.UpdateViewmodel(moveMag, _spray.IsSpraying, _spray.Charge01, dt);
        }

        private void UpdateSwimming(float dt)
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;

            if (mouse != null)
            {
                Vector2 delta = mouse.delta.ReadValue();
                _yaw += delta.x * mouseSensitivity;
                _pitch = Mathf.Clamp(_pitch - delta.y * mouseSensitivity, -75f, 75f);
            }

            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            _cam.transform.localRotation = Quaternion.Euler(_pitch, 0f, 0f);

            Vector2 input = Vector2.zero;
            float vertInput = 0f;
            bool sprint = false;

            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) input.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) input.y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) input.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) input.x -= 1f;
                if (kb.spaceKey.isPressed || kb.eKey.isPressed) vertInput += 1f;
                if (kb.cKey.isPressed || kb.leftCtrlKey.isPressed) vertInput -= 1f;
                sprint = kb.leftShiftKey.isPressed;
            }

            if (input.sqrMagnitude > 1f) input.Normalize();
            if (input.sqrMagnitude > 0.01f || Mathf.Abs(vertInput) > 0.01f) HasMoved = true;

            // Swim along full 3D camera look direction for effortless dodging under/over obstacles
            Vector3 wishDir = _cam.transform.forward * input.y + _cam.transform.right * input.x + Vector3.up * vertInput;
            if (wishDir.sqrMagnitude > 1f) wishDir.Normalize();

            bool isMoving = wishDir.sqrMagnitude > 0.01f;
            bool canSprint = sprint && isMoving && !_swimStaminaExhausted && SwimStamina01 > 0f;
            if (canSprint)
            {
                SwimStamina01 = Mathf.Max(0f, SwimStamina01 - dt / Mathf.Max(0.01f, swimStaminaDrainSeconds));
                if (SwimStamina01 <= 0f) _swimStaminaExhausted = true;
            }
            else
            {
                SwimStamina01 = Mathf.Min(1f, SwimStamina01 + dt / Mathf.Max(0.01f, swimStaminaRefillSeconds));
                if (SwimStamina01 >= 1f) _swimStaminaExhausted = false;
            }

            float speed = canSprint ? swimSprintSpeed : (_swimStaminaExhausted ? swimExhaustedSpeed : swimSpeed);
            Vector3 vel = wishDir * speed + _knockbackVel;
            _knockbackVel = Vector3.Lerp(_knockbackVel, Vector3.zero, 1f - Mathf.Exp(-6.0f * dt));

            _cc.Move(vel * dt);

            // Clamp depth inside underwater canyon
            Vector3 pos = transform.position;
            if (pos.y < swimMinY || pos.y > swimMaxY)
            {
                bool prev = _cc.enabled;
                _cc.enabled = false;
                pos.y = Mathf.Clamp(pos.y, swimMinY, swimMaxY);
                transform.position = pos;
                _cc.enabled = prev;
            }

            // Gentle underwater float sway
            float swimMag = Mathf.Clamp01(wishDir.magnitude * (canSprint ? 1.2f : 1f));
            _bobPhase += dt * (canSprint ? 4.8f : 2.6f);
            float swayY = Mathf.Sin(_bobPhase) * 0.07f;
            _cam.transform.localPosition = new Vector3(0f, eyeHeight * 0.72f + swayY, 0f);

            // Sonar shouts are surface-only: underwater the whale hunts by sound, so F/Q stay silent.
            _spray.Tick(false, _owl, dt);
            _rig.UpdateViewmodel(swimMag * 0.4f, false, _spray.Charge01, dt);
        }

        private void EmitShout()
        {
            _shoutTimer = shoutCooldown;
            ShoutsEmitted++;
            HasShouted = true;

            // Sonar may not exist yet (or may have been torn down on scene reload);
            // the shout still counts and still alerts the owl, it just draws no dots.
            if (SonarDotSystem.Instance != null)
            {
                PulseReport r = SonarDotSystem.Instance.EmitShoutPulse(
                    _cam.transform.position,
                    _cam.transform.forward,
                    _cam.transform.right,
                    _cam.transform.up
                );
                if (r.hitAnything) LastEchoDistance = r.closestDistance;
                OnShoutEmitted?.Invoke(r);
            }

            // Alert owl if player shouted nearby
            _owl?.HearShout(transform.position, 34f);
        }

        private void EmitWideShout()
        {
            _burstTimer = burstCooldown;
            ShoutsEmitted++;
            HasShouted = true;

            if (SonarDotSystem.Instance != null)
            {
                PulseReport r = SonarDotSystem.Instance.EmitWideBurst(
                    _cam.transform.position,
                    _cam.transform.right
                );
                if (r.hitAnything) LastEchoDistance = r.closestDistance;
                OnWideBurstEmitted?.Invoke(r);
            }

            _owl?.HearShout(transform.position, 38f);
        }
    }
}
