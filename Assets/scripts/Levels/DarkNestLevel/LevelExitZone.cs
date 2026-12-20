using UnityEngine;
using Yanki.Core;

namespace Yanki.Levels.DarkNestLevel
{
    /// <summary>
    /// Escape gate portal used at the end of levels (Bell Tower summit and Castle north exit).
    /// Renders a sleek layered energy portal (animated elliptical veil, double rotating rings,
    /// glowing floor threshold seal, rising motes, and subtle ground echo pulses) and smoothly
    /// lifts an attached iron portcullis when unlocked.
    /// </summary>
    public class LevelExitZone : MonoBehaviour
    {
        public bool IsUnlocked { get; private set; }

        private Transform _portalRoot;
        private Transform _veilVisual;
        private Material _veilMat;
        private Transform _outerRing;
        private Transform _innerRing;
        private Material _outerRingMat;
        private Material _innerRingMat;
        private Transform _floorSeal;
        private Material _floorSealMat;
        private Transform _pulseRing;
        private Material _pulseRingMat;
        private ParticleSystem _motes;

        private Transform _portcullisRoot;
        private Collider _portcullisCollider;
        private Vector3 _portcullisClosedPos;

        private float _openProgress;
        private float _revealProgress;
        private float _shudderDustTimer;
        private float _pulseTimer = 0.5f;
        private float _ringAge = 99f;

        private const float PortcullisLiftHeight = 5.4f;
        private const float OpenDuration = 2.6f;
        private const float RevealDuration = 1.4f;
        private const float PortalCenterY = 2.5f;

        private static readonly Color CoreCyan = new Color(0.45f, 0.96f, 1.00f, 1f);
        private static readonly Color EdgeTeal = new Color(0.16f, 0.88f, 0.72f, 1f);

        public void Initialize(Material waveRingMat)
        {
            _portalRoot = new GameObject("EscapePortalVisuals").transform;
            _portalRoot.SetParent(transform, false);

            // 1. Animated energy veil quad inside the archway
            Shader portalShader = Shader.Find("BatEcho/ExitPortal");
            if (portalShader == null) portalShader = Shader.Find("BatEcho/WaveRing");
            if (portalShader == null) portalShader = Shader.Find("Universal Render Pipeline/Unlit");

            _veilMat = new Material(portalShader) { name = "ExitPortal_VeilMat" };
            if (_veilMat.HasProperty("_ColorCore")) _veilMat.SetColor("_ColorCore", CoreCyan);
            if (_veilMat.HasProperty("_ColorEdge")) _veilMat.SetColor("_ColorEdge", EdgeTeal);
            if (_veilMat.HasProperty("_Color")) _veilMat.SetColor("_Color", new Color(0.30f, 0.95f, 0.88f, 0.45f));
            if (_veilMat.HasProperty("_Intensity")) _veilMat.SetFloat("_Intensity", 0f);

            var veilGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            veilGo.name = "PortalVeil";
            Destroy(veilGo.GetComponent<Collider>());
            veilGo.transform.SetParent(_portalRoot, false);
            veilGo.transform.localPosition = new Vector3(0f, PortalCenterY, 0f);
            veilGo.transform.localScale = new Vector3(3.8f, 4.7f, 1f);
            ConfigureUnlitRenderer(veilGo.GetComponent<MeshRenderer>(), _veilMat);
            _veilVisual = veilGo.transform;

            // 2. Shared unlit additive ring material base
            Shader ringShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (ringShader == null && waveRingMat != null) ringShader = waveRingMat.shader;

            _outerRingMat = CreateGlowMat(ringShader, "ExitPortal_OuterRingMat", new Color(0.35f, 0.95f, 1.0f, 0.85f));
            _innerRingMat = CreateGlowMat(ringShader, "ExitPortal_InnerRingMat", new Color(0.28f, 1.0f, 0.78f, 0.70f));
            _floorSealMat = CreateGlowMat(ringShader, "ExitPortal_FloorSealMat", new Color(0.35f, 0.95f, 0.86f, 0.65f));

            // 3. Double sleek procedural concentric rings
            _outerRing = CreateRingObject("PortalOuterRing", _portalRoot, new Vector3(0f, PortalCenterY, 0f), 1.95f, 0.085f, 48, _outerRingMat);
            _innerRing = CreateRingObject("PortalInnerRing", _portalRoot, new Vector3(0f, PortalCenterY, 0f), 1.52f, 0.055f, 44, _innerRingMat);

            // 4. Crisp flat floor threshold ring marking the exact exit step-in spot
            _floorSeal = CreateRingObject("FloorThresholdSeal", _portalRoot, new Vector3(0f, 0.06f, 0f), 1.90f, 0.11f, 48, _floorSealMat);
            _floorSeal.localRotation = Quaternion.Euler(90f, 0f, 0f);

            // 5. Refined flat expanding sonar pulse ring along the floor
            _pulseRingMat = CreateGlowMat(ringShader, "ExitPortal_PulseRingMat", new Color(0.38f, 0.98f, 0.86f, 0.55f));
            _pulseRing = CreateRingObject("FloorEchoPulse", _portalRoot, new Vector3(0f, 0.08f, 0f), 1.0f, 0.045f, 48, _pulseRingMat);
            _pulseRing.localRotation = Quaternion.Euler(90f, 0f, 0f);
            _pulseRing.gameObject.SetActive(false);

            // 6. Lightweight rising energy motes particle system
            BuildPortalParticles(_portalRoot);

            _portalRoot.gameObject.SetActive(false);
        }

        public void AttachPortcullis(Transform portcullisRoot, Collider blockingCollider)
        {
            _portcullisRoot = portcullisRoot;
            _portcullisCollider = blockingCollider;
            if (_portcullisRoot != null)
                _portcullisClosedPos = _portcullisRoot.position;
            _openProgress = 0f;
            if (_portcullisCollider != null)
                _portcullisCollider.enabled = true;
        }

        public void SetUnlocked(bool unlocked)
        {
            IsUnlocked = unlocked;
            if (!unlocked)
            {
                _revealProgress = 0f;
                if (_portalRoot != null)
                    _portalRoot.gameObject.SetActive(false);
                if (_pulseRing != null)
                    _pulseRing.gameObject.SetActive(false);
                if (_motes != null)
                    _motes.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

                _openProgress = 0f;
                if (_portcullisRoot != null)
                    _portcullisRoot.position = _portcullisClosedPos;
                if (_portcullisCollider != null)
                    _portcullisCollider.enabled = true;
            }
            else
            {
                _revealProgress = 0f;
                _pulseTimer = 0.05f;
                _shudderDustTimer = 0f;
                if (_portalRoot != null)
                    _portalRoot.gameObject.SetActive(true);
                if (_motes != null)
                    _motes.Play();
            }
        }

        private void Update()
        {
            if (!IsUnlocked) return;

            float dt = Time.deltaTime;
            float t = Time.time;

            // Smooth reveal fade-in when portal unlocks
            if (_revealProgress < 1f)
                _revealProgress = Mathf.Min(1f, _revealProgress + dt / RevealDuration);
            float reveal = _revealProgress * _revealProgress * (3f - 2f * _revealProgress);

            // Animate iron portcullis grinding noisily upward into the gatehouse arch
            if (_portcullisRoot != null && _openProgress < 1f)
            {
                _openProgress = Mathf.Min(1f, _openProgress + dt / OpenDuration);
                float eased = _openProgress * _openProgress * (3f - 2f * _openProgress);
                float shudderX = Mathf.Sin(t * 48f) * 0.06f * (1f - _openProgress);
                _portcullisRoot.position = _portcullisClosedPos + new Vector3(shudderX, eased * PortcullisLiftHeight, 0f);

                if (_portcullisCollider != null && eased > 0.36f)
                    _portcullisCollider.enabled = false;

                _shudderDustTimer -= dt;
                if (_shudderDustTimer <= 0f)
                {
                    _shudderDustTimer = 0.22f;
                    SonarDotSystem.Instance?.EmitPassiveMarker(
                        _portcullisClosedPos + new Vector3(Random.Range(-2.6f, 2.6f), 0.35f + eased * 1.4f, 0f),
                        EchoSurfaceType.ExitGate,
                        18,
                        1.4f,
                        1.2f
                    );
                }
            }

            // Animate portal veil
            if (_veilVisual != null && _veilMat != null)
            {
                float breath = 0.96f + Mathf.Sin(t * 2.1f) * 0.04f;
                _veilVisual.localScale = new Vector3(3.8f * breath * reveal, 4.7f * breath * Mathf.Lerp(0.3f, 1f, reveal), 1f);
                if (_veilMat.HasProperty("_Intensity"))
                    _veilMat.SetFloat("_Intensity", reveal * (0.92f + Mathf.Sin(t * 2.6f) * 0.12f));
                else if (_veilMat.HasProperty("_Color"))
                    _veilMat.SetColor("_Color", new Color(0.30f, 0.95f, 0.88f, 0.45f * reveal));
            }

            // Animate concentric rotating rings
            if (_outerRing != null)
            {
                _outerRing.localRotation = Quaternion.Euler(0f, Mathf.Sin(t * 0.6f) * 6f, t * 24f);
                float os = reveal * (0.98f + Mathf.Sin(t * 1.8f) * 0.02f);
                _outerRing.localScale = new Vector3(os, os * 1.18f, os);
                SetMatAlpha(_outerRingMat, CoreCyan, 0.85f * reveal);
            }
            if (_innerRing != null)
            {
                _innerRing.localRotation = Quaternion.Euler(Mathf.Sin(t * 0.9f) * 14f, Mathf.Cos(t * 0.7f) * 14f, -t * 38f);
                float ins = reveal * (0.97f + Mathf.Cos(t * 2.4f) * 0.03f);
                _innerRing.localScale = new Vector3(ins, ins * 1.14f, ins);
                SetMatAlpha(_innerRingMat, EdgeTeal, 0.72f * reveal);
            }

            // Breathing floor threshold seal
            if (_floorSeal != null)
            {
                float fs = reveal * (0.96f + Mathf.Sin(t * 2.2f) * 0.05f);
                _floorSeal.localScale = new Vector3(fs, fs, 1f);
                SetMatAlpha(_floorSealMat, CoreCyan, (0.48f + Mathf.Sin(t * 2.6f) * 0.18f) * reveal);
            }

            // Subtle periodic floor echo ring + sonar dots
            _pulseTimer -= dt;
            if (_pulseTimer <= 0f)
            {
                _pulseTimer = 2.4f;
                _ringAge = 0f;
                SonarDotSystem.Instance?.EmitPassiveMarker(transform.position + Vector3.up * 1.8f, EchoSurfaceType.ExitGate, 26, 2.1f, 1.9f);
            }

            if (_pulseRing != null)
            {
                _ringAge += dt;
                if (_ringAge < 1.9f)
                {
                    float u = _ringAge / 1.9f;
                    float easedOut = 1f - Mathf.Pow(1f - u, 2f);
                    float scale = Mathf.Lerp(1.8f, 6.2f, easedOut);
                    _pulseRing.localScale = new Vector3(scale, scale, 1f);
                    SetMatAlpha(_pulseRingMat, EdgeTeal, (1f - u) * 0.55f * reveal);
                    _pulseRing.gameObject.SetActive(true);
                }
                else
                {
                    _pulseRing.gameObject.SetActive(false);
                }
            }
        }

        private void BuildPortalParticles(Transform parent)
        {
            var go = new GameObject("PortalEnergyMotes");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0.2f, 0f);

            _motes = go.AddComponent<ParticleSystem>();
            var main = _motes.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 3.0f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.15f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.45f, 0.96f, 1.0f, 0.85f),
                new Color(0.22f, 1.0f, 0.78f, 0.75f)
            );
            main.maxParticles = 42;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;

            var emission = _motes.emission;
            emission.rateOverTime = 14f;

            var shape = _motes.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(3.2f, 0.2f, 0.5f);

            var vel = _motes.velocityOverLifetime;
            vel.enabled = true;
            vel.y = new ParticleSystem.MinMaxCurve(0.5f, 1.2f);
            vel.x = new ParticleSystem.MinMaxCurve(-0.25f, 0.25f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);

            var colOverLife = _motes.colorOverLifetime;
            colOverLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(CoreCyan, 0f), new GradientColorKey(EdgeTeal, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.25f), new GradientAlphaKey(0f, 1f) }
            );
            colOverLife.color = grad;

            var sizeOverLife = _motes.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.15f));

            var pr = go.GetComponent<ParticleSystemRenderer>();
            Shader pShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (pShader == null) pShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (pShader != null)
            {
                var pMat = new Material(pShader) { name = "ExitPortal_MoteMat" };
                var tex = BuildSoftDotTexture(32);
                if (pMat.HasProperty("_BaseMap")) pMat.SetTexture("_BaseMap", tex);
                if (pMat.HasProperty("_MainTex")) pMat.SetTexture("_MainTex", tex);
                if (pMat.HasProperty("_Surface")) pMat.SetFloat("_Surface", 1f);
                if (pMat.HasProperty("_Blend")) pMat.SetFloat("_Blend", 2f); // Additive
                pMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                pMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
                pMat.SetInt("_ZWrite", 0);
                pMat.renderQueue = 3003;
                pr.sharedMaterial = pMat;
            }
            pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pr.receiveShadows = false;
        }

        private static Material CreateGlowMat(Shader shader, string name, Color color)
        {
            var mat = new Material(shader) { name = name };
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 2f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
            mat.SetInt("_ZWrite", 0);
            mat.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = 3002;
            SetMatAlpha(mat, color, color.a);
            return mat;
        }

        private static void SetMatAlpha(Material mat, Color baseColor, float alpha)
        {
            if (mat == null) return;
            Color c = new Color(baseColor.r, baseColor.g, baseColor.b, alpha);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", c);
        }

        private static Transform CreateRingObject(string name, Transform parent, Vector3 localPos, float radius, float thickness, int segments, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = BuildRingMesh(radius, thickness, segments);
            var mr = go.AddComponent<MeshRenderer>();
            ConfigureUnlitRenderer(mr, mat);
            return go.transform;
        }

        private static Mesh BuildRingMesh(float radius, float thickness, int segments)
        {
            float inner = Mathf.Max(0.01f, radius - thickness * 0.5f);
            float outer = radius + thickness * 0.5f;

            var verts = new Vector3[segments * 2];
            var uvs = new Vector2[segments * 2];
            var tris = new int[segments * 6];

            for (int i = 0; i < segments; i++)
            {
                float u = i / (float)segments;
                float a = u * Mathf.PI * 2f;
                float cos = Mathf.Cos(a);
                float sin = Mathf.Sin(a);

                verts[i * 2 + 0] = new Vector3(cos * inner, sin * inner, 0f);
                verts[i * 2 + 1] = new Vector3(cos * outer, sin * outer, 0f);
                uvs[i * 2 + 0] = new Vector2(u, 0f);
                uvs[i * 2 + 1] = new Vector2(u, 1f);

                int next = (i + 1) % segments;
                int t = i * 6;
                tris[t + 0] = i * 2 + 0;
                tris[t + 1] = i * 2 + 1;
                tris[t + 2] = next * 2 + 1;
                tris[t + 3] = i * 2 + 0;
                tris[t + 4] = next * 2 + 1;
                tris[t + 5] = next * 2 + 0;
            }

            var mesh = new Mesh { name = "ProceduralRing" };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Texture2D BuildSoftDotTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return tex;
        }

        private static void ConfigureUnlitRenderer(MeshRenderer mr, Material mat)
        {
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }
    }
}
