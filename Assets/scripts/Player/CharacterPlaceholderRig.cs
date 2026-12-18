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

        private Vector3 _sprayBaseLocalPos = new Vector3(0.35f, -0.27f, 0.56f);
        private Quaternion _sprayBaseLocalRot = Quaternion.Euler(-5f, -12f, 0f);
        private Material _canBodyMat;
        private Material _canMetalMat;
        private Material _canAccentMat;
        private Material _canNozzleMat;
        private Material _gaugeMat;
        private Transform _actuatorHead;
        private Transform _triggerLever;
        private Transform _gaugeBar;
        private float _gaugeFullHeight = 0.135f;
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
            if (unlit == null) unlit = Shader.Find("BatEcho/BlackOccluder");

            _canBodyMat = new Material(unlit);
            _canBodyMat.SetColor("_BaseColor", new Color(0.055f, 0.115f, 0.175f, 1f));

            _canMetalMat = new Material(unlit);
            _canMetalMat.SetColor("_BaseColor", new Color(0.16f, 0.27f, 0.36f, 1f));

            _canAccentMat = new Material(unlit);
            _canAccentMat.SetColor("_BaseColor", new Color(0.10f, 0.54f, 0.62f, 1f));

            _canNozzleMat = new Material(unlit);
            _canNozzleMat.SetColor("_BaseColor", new Color(0.28f, 0.85f, 0.88f, 1f));

            _gaugeMat = new Material(unlit);
            _gaugeMat.SetColor("_BaseColor", new Color(0.38f, 1.0f, 0.88f, 1f));

            // 1. Main pressurized aluminum canister body
            CreateSprayPart(PrimitiveType.Cylinder, "CanBody", canRoot.transform,
                Vector3.zero, Quaternion.identity, new Vector3(0.088f, 0.112f, 0.088f), _canBodyMat);

            // 2. Bottom & top crimped metallic rim rings
            CreateSprayPart(PrimitiveType.Cylinder, "BottomRim", canRoot.transform,
                new Vector3(0f, -0.108f, 0f), Quaternion.identity, new Vector3(0.095f, 0.012f, 0.095f), _canMetalMat);
            CreateSprayPart(PrimitiveType.Cylinder, "TopRim", canRoot.transform,
                new Vector3(0f, 0.106f, 0f), Quaternion.identity, new Vector3(0.096f, 0.011f, 0.096f), _canMetalMat);

            // 3. Textured mid-body grip bands & sleek cyan wing-stripe accent rings
            CreateSprayPart(PrimitiveType.Cylinder, "GripBand_Low", canRoot.transform,
                new Vector3(0f, -0.052f, 0f), Quaternion.identity, new Vector3(0.092f, 0.010f, 0.092f), _canAccentMat);
            CreateSprayPart(PrimitiveType.Cylinder, "GripBand_High", canRoot.transform,
                new Vector3(0f, 0.056f, 0f), Quaternion.identity, new Vector3(0.092f, 0.008f, 0.092f), _canAccentMat);

            // Stylized owl-wing V-chevron emblem on the side/rear of the canister
            CreateSprayPart(PrimitiveType.Cube, "WingChevron_L", canRoot.transform,
                new Vector3(-0.018f, 0.006f, -0.044f), Quaternion.Euler(0f, 20f, 28f), new Vector3(0.036f, 0.009f, 0.006f), _canNozzleMat);
            CreateSprayPart(PrimitiveType.Cube, "WingChevron_R", canRoot.transform,
                new Vector3(0.018f, 0.006f, -0.044f), Quaternion.Euler(0f, -20f, -28f), new Vector3(0.036f, 0.009f, 0.006f), _canNozzleMat);

            // 4. Pressurized domed shoulder + valve collar
            CreateSprayPart(PrimitiveType.Sphere, "ShoulderDome", canRoot.transform,
                new Vector3(0f, 0.108f, 0f), Quaternion.identity, new Vector3(0.088f, 0.048f, 0.088f), _canMetalMat);
            CreateSprayPart(PrimitiveType.Cylinder, "ValveCollar", canRoot.transform,
                new Vector3(0f, 0.132f, 0f), Quaternion.identity, new Vector3(0.048f, 0.012f, 0.048f), _canBodyMat);

            // 5. Rear charge gauge housing & dynamic glowing liquid strip facing player
            CreateSprayPart(PrimitiveType.Cube, "GaugeFrame", canRoot.transform,
                new Vector3(0f, -0.002f, -0.044f), Quaternion.identity, new Vector3(0.022f, _gaugeFullHeight + 0.016f, 0.010f), _canMetalMat);

            var gaugeGo = CreateSprayPart(PrimitiveType.Cube, "GaugeLiquidBar", canRoot.transform,
                new Vector3(0f, -0.002f, -0.049f), Quaternion.identity, new Vector3(0.011f, _gaugeFullHeight, 0.006f), _gaugeMat);
            _gaugeBar = gaugeGo.transform;

            // 6. Protective spray shroud & ergonomic rear trigger guard
            CreateSprayPart(PrimitiveType.Cube, "RearShroud", canRoot.transform,
                new Vector3(0f, 0.145f, -0.032f), Quaternion.Euler(14f, 0f, 0f), new Vector3(0.048f, 0.055f, 0.016f), _canBodyMat);
            CreateSprayPart(PrimitiveType.Cube, "SideFin_L", canRoot.transform,
                new Vector3(-0.028f, 0.148f, -0.008f), Quaternion.identity, new Vector3(0.008f, 0.052f, 0.048f), _canMetalMat);
            CreateSprayPart(PrimitiveType.Cube, "SideFin_R", canRoot.transform,
                new Vector3(0.028f, 0.148f, -0.008f), Quaternion.identity, new Vector3(0.008f, 0.052f, 0.048f), _canMetalMat);

            // 7. Animated actuator head & nozzle cone (depresses when spraying)
            var headPivot = new GameObject("ActuatorHead");
            headPivot.transform.SetParent(canRoot.transform, false);
            headPivot.transform.localPosition = new Vector3(0f, 0.156f, 0f);
            _actuatorHead = headPivot.transform;

            CreateSprayPart(PrimitiveType.Cylinder, "ActuatorButton", _actuatorHead,
                Vector3.zero, Quaternion.identity, new Vector3(0.042f, 0.020f, 0.042f), _canAccentMat);
            CreateSprayPart(PrimitiveType.Cylinder, "NozzleBarrel", _actuatorHead,
                new Vector3(0f, 0.004f, 0.028f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.018f, 0.024f, 0.018f), _canMetalMat);
            CreateSprayPart(PrimitiveType.Cylinder, "NozzleTip", _actuatorHead,
                new Vector3(0f, 0.004f, 0.054f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.024f, 0.010f, 0.024f), _canNozzleMat);

            // 8. Front-top squeeze trigger lever pivot
            var trigPivot = new GameObject("TriggerLeverPivot");
            trigPivot.transform.SetParent(canRoot.transform, false);
            trigPivot.transform.localPosition = new Vector3(0f, 0.146f, -0.022f);
            _triggerLever = trigPivot.transform;
            CreateSprayPart(PrimitiveType.Cube, "TriggerLever", _triggerLever,
                new Vector3(0f, -0.024f, -0.022f), Quaternion.Euler(22f, 0f, 0f), new Vector3(0.016f, 0.056f, 0.010f), _canAccentMat);

            // 9. Side pressurized mini pressure-tubing loop for industrial gadget silhouette
            CreateSprayPart(PrimitiveType.Cylinder, "SideTube", canRoot.transform,
                new Vector3(-0.048f, 0.068f, 0.008f), Quaternion.identity, new Vector3(0.012f, 0.068f, 0.012f), _canMetalMat);
            CreateSprayPart(PrimitiveType.Cube, "SideTubeClamp_L", canRoot.transform,
                new Vector3(-0.042f, 0.022f, 0.008f), Quaternion.identity, new Vector3(0.018f, 0.012f, 0.016f), _canAccentMat);
            CreateSprayPart(PrimitiveType.Cube, "SideTubeClamp_H", canRoot.transform,
                new Vector3(-0.042f, 0.118f, 0.008f), Quaternion.identity, new Vector3(0.018f, 0.012f, 0.016f), _canAccentMat);

            var nozzleGo = new GameObject("SprayNozzle");
            nozzleGo.transform.SetParent(_actuatorHead, false);
            nozzleGo.transform.localPosition = new Vector3(0f, 0.004f, 0.072f);
            SprayNozzle = nozzleGo.transform;
        }

        private static GameObject CreateSprayPart(PrimitiveType prim, string name, Transform parent, Vector3 localPos, Quaternion localRot, Vector3 localScale, Material mat)
        {
            var go = GameObject.CreatePrimitive(prim);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;
            SetMat(go, mat);
            return go;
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
            UpdateViewmodel(moveSpeed01, isSpraying, 1f, dt);
        }

        public void UpdateViewmodel(float moveSpeed01, bool isSpraying, float charge01, float dt)
        {
            if (HeldSpraySocket == null) return;

            if (moveSpeed01 > 0.05f)
                _bobPhase += dt * Mathf.Lerp(5f, 10f, moveSpeed01);

            float bobX = Mathf.Cos(_bobPhase) * 0.012f * moveSpeed01;
            float bobY = Mathf.Abs(Mathf.Sin(_bobPhase)) * 0.016f * moveSpeed01;

            float targetRecoil = isSpraying ? 1f : 0f;
            _recoil = Mathf.Lerp(_recoil, targetRecoil, 1f - Mathf.Exp(-14f * dt));

            Vector3 recoilPos = new Vector3(0f, -0.012f * _recoil, -0.048f * _recoil);
            Quaternion recoilRot = Quaternion.Euler(-8f * _recoil, 0f, Mathf.Sin(Time.time * 42f) * 1.4f * _recoil);

            HeldSpraySocket.localPosition = _sprayBaseLocalPos + new Vector3(bobX, bobY, 0f) + recoilPos;
            HeldSpraySocket.localRotation = _sprayBaseLocalRot * recoilRot;

            // Depress actuator head & squeeze trigger lever while spraying
            if (_actuatorHead != null)
            {
                _actuatorHead.localPosition = new Vector3(0f, 0.156f - 0.012f * _recoil, 0f);
            }
            if (_triggerLever != null)
            {
                _triggerLever.localRotation = Quaternion.Euler(-16f * _recoil, 0f, 0f);
            }

            // Live charge gauge on the back of the canister
            float c01 = Mathf.Clamp01(charge01);
            if (_gaugeBar != null)
            {
                float h = Mathf.Max(0.004f, _gaugeFullHeight * c01);
                _gaugeBar.localScale = new Vector3(0.011f, h, 0.006f);
                _gaugeBar.localPosition = new Vector3(0f, -0.002f - (_gaugeFullHeight - h) * 0.5f, -0.049f);
            }
            if (_gaugeMat != null)
            {
                Color lowCol = new Color(1.0f, 0.28f, 0.22f, 1f);
                Color fullCol = isSpraying
                    ? new Color(0.72f, 1.0f, 0.96f, 1f)
                    : new Color(0.32f, 0.96f, 0.86f, 1f);
                _gaugeMat.SetColor("_BaseColor", Color.Lerp(lowCol, fullCol, Mathf.SmoothStep(0f, 1f, c01)));
            }

            if (_canNozzleMat != null)
            {
                Color c = isSpraying
                    ? new Color(0.70f, 1.0f, 0.95f, 1f)
                    : new Color(0.24f, 0.78f, 0.84f, 1f);
                _canNozzleMat.SetColor("_BaseColor", c);
            }
        }
    }
}
