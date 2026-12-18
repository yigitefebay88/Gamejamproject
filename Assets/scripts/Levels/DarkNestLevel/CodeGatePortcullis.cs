using UnityEngine;
using Yanki.Core;

namespace Yanki.Levels.DarkNestLevel
{
    /// <summary>
    /// Code-locked iron portcullis separating Part 1 (Courtyard) from Part 2 (Grand Hall).
    /// Slowly grinds upward when the player enters the 4-digit code discovered on the courtyard walls.
    /// </summary>
    public class CodeGatePortcullis : MonoBehaviour
    {
        public bool IsUnlocked { get; private set; }
        public Vector3 GateCenterPosition { get; private set; }
        public Vector3 KeypadPosition { get; private set; }

        private Transform _portcullisRoot;
        private Collider _blockingCollider;
        private Vector3 _closedPos;
        private float _openProgress;
        private float _dustTimer;

        private const float LiftHeight = 6.2f;
        private const float OpenDuration = 3.2f;

        public void Initialize(Transform portcullisRoot, Collider blockingCollider, Vector3 gateCenter, Vector3 keypadPos)
        {
            _portcullisRoot = portcullisRoot;
            _blockingCollider = blockingCollider;
            GateCenterPosition = gateCenter;
            KeypadPosition = keypadPos;
            if (_portcullisRoot != null)
                _closedPos = _portcullisRoot.position;
            ResetGate();
        }

        public void ResetGate()
        {
            IsUnlocked = false;
            _openProgress = 0f;
            _dustTimer = 0f;
            if (_portcullisRoot != null)
                _portcullisRoot.position = _closedPos;
            if (_blockingCollider != null)
                _blockingCollider.enabled = true;
        }

        public void UnlockAndOpen()
        {
            if (IsUnlocked) return;
            IsUnlocked = true;
            _openProgress = 0f;
            _dustTimer = 0f;
        }

        private void Update()
        {
            if (!IsUnlocked || _portcullisRoot == null || _openProgress >= 1f)
                return;

            _openProgress = Mathf.Min(1f, _openProgress + Time.deltaTime / OpenDuration);
            float eased = _openProgress * _openProgress * (3f - 2f * _openProgress);
            float shudderX = Mathf.Sin(Time.time * 42f) * 0.055f * (1f - _openProgress);
            _portcullisRoot.position = _closedPos + new Vector3(shudderX, eased * LiftHeight, 0f);

            if (_blockingCollider != null && eased > 0.38f)
                _blockingCollider.enabled = false;

            _dustTimer -= Time.deltaTime;
            if (_dustTimer <= 0f)
            {
                _dustTimer = 0.20f;
                SonarDotSystem.Instance?.EmitPassiveMarker(
                    _closedPos + new Vector3(Random.Range(-4.5f, 4.5f), 0.45f + eased * 1.8f, 0f),
                    EchoSurfaceType.ExitGate,
                    18,
                    1.6f,
                    1.1f
                );
            }
        }
    }
}
