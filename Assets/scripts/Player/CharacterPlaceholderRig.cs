using UnityEngine;

namespace Yanki.Player
{
    /// <summary>
    /// Modular visual holder for the temporary human character & handheld spray can.
    /// To replace with final art later, assign customBodyPrefab / customSprayPrefab or drop meshes under the sockets.
    /// </summary>
    public class CharacterPlaceholderRig : MonoBehaviour
    {
        [Header("Swappable Visual Prefabs (Optional)")]
        [Tooltip("Leave empty to use temporary geometric human placeholder.")]
        public GameObject customBodyPrefab;
        [Tooltip("Leave empty to use temporary geometric spray can placeholder.")]
        public GameObject customSprayPrefab;

        public Transform VisualSocket { get; private set; }
        public Transform HeldSpraySocket { get; private set; }
        public Transform SprayNozzle { get; private set; }

        private Vector3 _sprayBaseLocalPos = new Vector3(0.36f, -0.28f, 0.54f);
        private Quaternion _sprayBaseLocalRot = Quaternion.Euler(-4f, -10f, 0f);
        private Material _canBodyMat;
        private Material _canNozzleMat;
        private float _recoil;
        private float _bobPhase;

        public void Build(Transform cameraTransform, Material blackMat, Material ringMat)
        {
            // 1. Third-person / world body socket (temporary human placeholder, easily swappable)
            var visualGo = new GameObject("CharacterVisualSocket");
            visualGo.transform.SetParent(transform, false);
            VisualSocket = visualGo.transform;

            if (customBodyPrefab != null)
            {
                Instantiate(customBodyPrefab, VisualSocket);
            }
            else
            {
                BuildTemporaryHumanBody(VisualSocket, blackMat);
            }

            // 2. First-person handheld spray socket attached to camera
            var spraySocketGo = new GameObject("HeldSpraySocket");
            spraySocketGo.transform.SetParent(cameraTransform, false);
            spraySocketGo.transform.localPosition = _sprayBaseLocalPos;
            spraySocketGo.transform.localRotation = _sprayBaseLocalRot;
            HeldSpraySocket = spraySocketGo.transform;

            if (customSprayPrefab != null)
            {
                var inst = Instantiate(customSprayPrefab, HeldSpraySocket);
                var nozzle = new GameObject("SprayNozzle");
                nozzle.transform.SetParent(inst.transform, false);
                nozzle.transform.localPosition = new Vector3(0f, 0.14f, 0.18f);
                SprayNozzle = nozzle.transform;
            }
            else
            {
                BuildTemporarySprayCan(HeldSpraySocket, ringMat);
            }
        }

        private void BuildTemporaryHumanBody(Transform parent, Material blackMat)
        {
            // Simple placeholder silhouette kept out of the FPS near-clip plane (not rendered to main cam via layer/offset)
            var placeholderRoot = new GameObject("PlaceholderHuman_SwapMeLater");
            placeholderRoot.transform.SetParent(parent, false);
            // Offset slightly behind camera center so capsule never obstructs first-person view
            placeholderRoot.transform.localPosition = new Vector3(0f, 0f, -0.35f);

            var torso = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            torso.name = "Torso";
            Destroy(torso.GetComponent<Collider>());
            torso.transform.SetParent(placeholderRoot.transform, false);
            torso.transform.localPosition = new Vector3(0f, 0.95f, 0f);
            torso.transform.localScale = new Vector3(0.46f, 0.55f, 0.30f);
            SetMat(torso, blackMat);

            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Head";
            Destroy(head.GetComponent<Collider>());
            head.transform.SetParent(placeholderRoot.transform, false);
            head.transform.localPosition = new Vector3(0f, 1.66f, 0f);
            head.transform.localScale = Vector3.one * 0.28f;
            SetMat(head, blackMat);
        }

        private void BuildTemporarySprayCan(Transform parent, Material ringMat)
        {
            var canRoot = new GameObject("PlaceholderSprayCan_SwapMeLater");
            canRoot.transform.SetParent(parent, false);

            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
            _canBodyMat = new Material(unlit != null ? unlit : Shader.Find("BatEcho/BlackOccluder"));
            _canBodyMat.SetColor("_BaseColor", new Color(0.03f, 0.09f, 0.14f, 1f));

            _canNozzleMat = new Material(unlit != null ? unlit : Shader.Find("BatEcho/BlackOccluder"));
            _canNozzleMat.SetColor("_BaseColor", new Color(0.18f, 0.58f, 0.65f, 1f));

            var cylinder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cylinder.name = "CanBody";
            Destroy(cylinder.GetComponent<Collider>());
            cylinder.transform.SetParent(canRoot.transform, false);
            cylinder.transform.localPosition = Vector3.zero;
            cylinder.transform.localScale = new Vector3(0.085f, 0.11f, 0.085f);
            SetMat(cylinder, _canBodyMat);

            var cap = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cap.name = "CanCap";
            Destroy(cap.GetComponent<Collider>());
            cap.transform.SetParent(canRoot.transform, false);
            cap.transform.localPosition = new Vector3(0f, 0.125f, 0f);
            cap.transform.localScale = new Vector3(0.042f, 0.025f, 0.042f);
            SetMat(cap, _canNozzleMat);

            var nozzleGo = new GameObject("SprayNozzle");
            nozzleGo.transform.SetParent(canRoot.transform, false);
            nozzleGo.transform.localPosition = new Vector3(0f, 0.135f, 0.08f);
            SprayNozzle = nozzleGo.transform;
        }

        private static void SetMat(GameObject go, Material mat)
        {
            var mr = go.GetComponent<MeshRenderer>();
            if (mr == null) return;
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        public void SetSprayVisible(bool visible)
        {
            if (HeldSpraySocket != null)
                HeldSpraySocket.gameObject.SetActive(visible);
        }

        public void UpdateViewmodel(float moveSpeed01, bool isSpraying, float dt)
        {
            if (HeldSpraySocket == null) return;

            if (moveSpeed01 > 0.05f)
                _bobPhase += dt * Mathf.Lerp(5f, 10f, moveSpeed01);

            float bobX = Mathf.Cos(_bobPhase) * 0.012f * moveSpeed01;
            float bobY = Mathf.Abs(Mathf.Sin(_bobPhase)) * 0.016f * moveSpeed01;

            float targetRecoil = isSpraying ? 1f : 0f;
            _recoil = Mathf.Lerp(_recoil, targetRecoil, 1f - Mathf.Exp(-14f * dt));

            Vector3 recoilPos = new Vector3(0f, -0.01f * _recoil, -0.045f * _recoil);
            Quaternion recoilRot = Quaternion.Euler(-7f * _recoil, 0f, Mathf.Sin(Time.time * 40f) * 1.2f * _recoil);

            HeldSpraySocket.localPosition = _sprayBaseLocalPos + new Vector3(bobX, bobY, 0f) + recoilPos;
            HeldSpraySocket.localRotation = _sprayBaseLocalRot * recoilRot;

            if (_canNozzleMat != null)
            {
                Color c = isSpraying
                    ? new Color(0.55f, 1.0f, 0.92f, 1f)
                    : new Color(0.14f, 0.45f, 0.52f, 1f);
                _canNozzleMat.SetColor("_BaseColor", c);
            }
        }
    }
}
