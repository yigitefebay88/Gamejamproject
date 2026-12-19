using System;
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
        public float biteRadius = 3.2f;
        public float minY = -10.4f;
        public float maxY = -2.2f;

        public bool IsActive { get; private set; }
        public float DistanceToPlayer { get; private set; } = 999f;
        public Vector3 CenterPosition => transform.position;

        public event Action OnWhaleBite;

        private PlayerController _player;
        private Transform _tailPivot;
        private Transform _finL;
        private Transform _finR;
        private float _swimPhase;
        private float _biteCooldown;
        private float _pingTimer = 1.4f;
        private bool _built;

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
            DistanceToPlayer = _player != null ? Vector3.Distance(transform.position, _player.transform.position) : 999f;
            SetActive(true);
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

            Material bodyMat = CreateMat("Whale_Skin", lit, new Color(0.08f, 0.14f, 0.24f, 1f), 0.55f);
            Material bellyMat = CreateMat("Whale_Belly", lit, new Color(0.32f, 0.42f, 0.54f, 1f), 0.35f);
            Material eyeMat = new Material(unlit) { name = "Whale_EyeGlow" };
            if (eyeMat.HasProperty("_BaseColor")) eyeMat.SetColor("_BaseColor", new Color(1.0f, 0.24f, 0.16f, 1f));
            if (eyeMat.HasProperty("_Color")) eyeMat.SetColor("_Color", new Color(1.0f, 0.24f, 0.16f, 1f));

            var col = gameObject.AddComponent<SphereCollider>();
            col.radius = 2.4f;
            col.isTrigger = true;

            var echo = gameObject.AddComponent<EchoTarget>();
            echo.surfaceType = EchoSurfaceType.Owl;
            echo.dotBrightness = 2.0f;
            echo.dotSizeScale = 1.55f;

            // Main streamlined torso facing +Z
            var torso = CreatePart(PrimitiveType.Capsule, "Body", transform, Vector3.zero, new Vector3(3.4f, 4.6f, 2.8f), bodyMat);
            torso.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            // Broad rounded whale head & brow
            CreatePart(PrimitiveType.Sphere, "Head", transform, new Vector3(0f, 0.25f, 3.6f), new Vector3(3.5f, 2.6f, 3.8f), bodyMat);

            // Pale grooved belly & lower jaw
            CreatePart(PrimitiveType.Sphere, "Belly", transform, new Vector3(0f, -0.78f, 1.4f), new Vector3(2.8f, 1.5f, 6.2f), bellyMat);
            var jaw = CreatePart(PrimitiveType.Cube, "Jaw", transform, new Vector3(0f, -0.62f, 4.2f), new Vector3(2.4f, 0.55f, 2.6f), bellyMat);
            jaw.transform.localRotation = Quaternion.Euler(10f, 0f, 0f);

            // Glowing amber-red eyes
            CreatePart(PrimitiveType.Sphere, "Eye_L", transform, new Vector3(-1.58f, 0.35f, 4.05f), Vector3.one * 0.38f, eyeMat);
            CreatePart(PrimitiveType.Sphere, "Eye_R", transform, new Vector3(1.58f, 0.35f, 4.05f), Vector3.one * 0.38f, eyeMat);

            // Dorsal ridge fin
            var dorsal = CreatePart(PrimitiveType.Cube, "DorsalFin", transform, new Vector3(0f, 1.58f, -1.8f), new Vector3(0.28f, 1.15f, 1.7f), bodyMat);
            dorsal.transform.localRotation = Quaternion.Euler(-34f, 0f, 0f);

            // Pectoral side fins
            var finLPivot = new GameObject("PectoralFin_L");
            finLPivot.transform.SetParent(transform, false);
            finLPivot.transform.localPosition = new Vector3(-1.55f, -0.45f, 1.35f);
            var fl = CreatePart(PrimitiveType.Cube, "Blade_L", finLPivot.transform, new Vector3(-1.55f, -0.15f, -0.55f), new Vector3(3.1f, 0.22f, 1.25f), bodyMat);
            fl.transform.localRotation = Quaternion.Euler(0f, 24f, -12f);
            _finL = finLPivot.transform;

            var finRPivot = new GameObject("PectoralFin_R");
            finRPivot.transform.SetParent(transform, false);
            finRPivot.transform.localPosition = new Vector3(1.55f, -0.45f, 1.35f);
            var fr = CreatePart(PrimitiveType.Cube, "Blade_R", finRPivot.transform, new Vector3(1.55f, -0.15f, -0.55f), new Vector3(3.1f, 0.22f, 1.25f), bodyMat);
            fr.transform.localRotation = Quaternion.Euler(0f, -24f, 12f);
            _finR = finRPivot.transform;

            // Articulated tail stock + broad fluke
            var tailPivot = new GameObject("TailPivot");
            tailPivot.transform.SetParent(transform, false);
            tailPivot.transform.localPosition = new Vector3(0f, 0.05f, -3.7f);
            var stock = CreatePart(PrimitiveType.Capsule, "TailStock", tailPivot.transform, new Vector3(0f, 0f, -2.0f), new Vector3(1.5f, 2.5f, 1.3f), bodyMat);
            stock.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var fluke = CreatePart(PrimitiveType.Cube, "TailFluke", tailPivot.transform, new Vector3(0f, 0.0f, -4.4f), new Vector3(5.6f, 0.26f, 1.85f), bodyMat);
            fluke.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
            _tailPivot = tailPivot.transform;

            // Soft red headlight aura around whale's brow so you can catch a terrifying glimpse if you look back
            var lGo = new GameObject("WhaleGlowLight");
            lGo.transform.SetParent(transform, false);
            lGo.transform.localPosition = new Vector3(0f, 0.8f, 4.6f);
            var pt = lGo.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.color = new Color(1.0f, 0.24f, 0.16f, 1f);
            pt.intensity = 6.5f;
            pt.range = 18f;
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

        private void Update()
        {
            if (!IsActive || _player == null) return;

            float dt = Time.deltaTime;
            if (_biteCooldown > 0f) _biteCooldown -= dt;

            // Swim animation (powerful tail strokes + graceful pectoral glide)
            _swimPhase += dt * 3.8f;
            if (_tailPivot != null)
                _tailPivot.localRotation = Quaternion.Euler(Mathf.Sin(_swimPhase) * 16f, 0f, 0f);
            if (_finL != null)
                _finL.localRotation = Quaternion.Euler(Mathf.Cos(_swimPhase * 0.7f) * 8f, 0f, Mathf.Sin(_swimPhase * 0.7f) * 10f);
            if (_finR != null)
                _finR.localRotation = Quaternion.Euler(Mathf.Cos(_swimPhase * 0.7f) * 8f, 0f, -Mathf.Sin(_swimPhase * 0.7f) * 10f);

            // Smooth pursuit toward player position
            Vector3 target = _player.transform.position + Vector3.up * 0.6f;
            Vector3 toPlayer = target - transform.position;
            DistanceToPlayer = toPlayer.magnitude;

            float tCatch = Mathf.Clamp01((DistanceToPlayer - 8f) / Mathf.Max(1f, catchupDistance));
            float speed = Mathf.Lerp(baseChaseSpeed, catchupSpeed, tCatch);

            if (DistanceToPlayer > 0.25f)
            {
                Vector3 dir = toPlayer / DistanceToPlayer;
                Vector3 nextPos = transform.position + dir * (speed * dt);
                nextPos.y = Mathf.Clamp(nextPos.y, minY, maxY);
                transform.position = nextPos;

                Quaternion targetRot = Quaternion.LookRotation(dir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 1f - Mathf.Exp(-3.4f * dt));
            }

            // Red sonar threat ramps up as whale closes in
            float proximity01 = 1f - Mathf.Clamp01((DistanceToPlayer - 5f) / 22f);
            SonarDotSystem.Instance?.SetOwlProximity(proximity01);

            // Periodic crimson sonar pulse around the whale so players feel it behind them
            _pingTimer -= dt;
            if (_pingTimer <= 0f)
            {
                _pingTimer = DistanceToPlayer < 12f ? 0.9f : 1.7f;
                SonarDotSystem.Instance?.EmitPassiveMarker(transform.position + transform.forward * 2.5f, EchoSurfaceType.Owl, 20, 3.0f, 1.0f);
            }

            // Bite / ram damage check
            if (DistanceToPlayer <= biteRadius && _biteCooldown <= 0f)
            {
                _biteCooldown = 2.0f;
                _player.TakeDamageFromOwl(transform.position);
                OnWhaleBite?.Invoke();

                // Brief recoil pullback so the player has a fair burst to swim away
                if (DistanceToPlayer > 0.01f)
                {
                    Vector3 back = (transform.position - target).normalized;
                    transform.position += back * 7.5f;
                }
            }
        }
    }
}
