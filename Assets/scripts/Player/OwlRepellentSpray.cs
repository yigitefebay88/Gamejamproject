using System;
using UnityEngine;
using Yanki.Core;
using Yanki.Enemies;

namespace Yanki.Player
{
    /// <summary>
    /// Owl Repellent Spray triggered with Left Click.
    /// Emits pressurized mint-cyan mist dots and sends the owl fleeing back to its nest on hit.
    /// </summary>
    public class OwlRepellentSpray : MonoBehaviour
    {
        [Header("Spray Tuning")]
        public float range = 8.4f;
        public float coneHalfAngle = 28f;
        public float drainRate = 0.42f;
        public float rechargeRate = 0.28f;
        public float rechargeDelay = 0.55f;

        public float Charge01 { get; private set; } = 1f;
        public bool IsSpraying { get; private set; }

        public event Action OnSprayRepelledOwl;

        private Transform _nozzle;
        private Camera _cam;
        private float _rechargeCooldown;
        private float _mistTickTimer;
        private float _owlHitTick;

        public void Initialize(Camera cam, Transform nozzle)
        {
            _cam = cam;
            _nozzle = nozzle;
            Charge01 = 1f;
        }

        public void ResetSpray()
        {
            Charge01 = 1f;
            IsSpraying = false;
            _rechargeCooldown = 0f;
            _mistTickTimer = 0f;
            _owlHitTick = 0f;
        }

        public void Tick(bool wantSpray, OwlEnemy owl, float dt)
        {
            if (_rechargeCooldown > 0f) _rechargeCooldown -= dt;
            if (_owlHitTick > 0f) _owlHitTick -= dt;

            if (wantSpray && Charge01 > 0.02f)
            {
                IsSpraying = true;
                Charge01 = Mathf.Max(0f, Charge01 - drainRate * dt);
                _rechargeCooldown = rechargeDelay;

                _mistTickTimer -= dt;
                if (_mistTickTimer <= 0f)
                {
                    _mistTickTimer = 0.045f;
                    Vector3 origin = _nozzle != null ? _nozzle.position : _cam.transform.position + _cam.transform.forward * 0.4f;
                    SonarDotSystem.Instance?.EmitSprayMist(origin, _cam.transform.forward, range * 0.85f);
                }

                // Check cone hit against owl
                if (owl != null && _owlHitTick <= 0f && CanSprayHitOwl(owl))
                {
                    _owlHitTick = 0.4f;
                    if (owl.ApplyRepellentSpray())
                    {
                        SonarDotSystem.Instance?.EmitRepelBurst(owl.CenterPosition);
                        OnSprayRepelledOwl?.Invoke();
                    }
                }
            }
            else
            {
                IsSpraying = false;
                if (_rechargeCooldown <= 0f)
                {
                    Charge01 = Mathf.Min(1f, Charge01 + rechargeRate * dt);
                }
            }
        }

        private bool CanSprayHitOwl(OwlEnemy owl)
        {
            Vector3 eye = _cam.transform.position;
            Vector3 toOwl = owl.CenterPosition - eye;
            float dist = toOwl.magnitude;
            if (dist > range) return false;

            float angle = Vector3.Angle(_cam.transform.forward, toOwl);
            if (angle > coneHalfAngle) return false;

            if (Physics.Raycast(eye, toOwl.normalized, out RaycastHit hit, dist, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.GetComponentInParent<OwlEnemy>() == null)
                    return false;
            }
            return true;
        }
    }
}
