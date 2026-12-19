using System.Collections.Generic;
using UnityEngine;
using Yanki.Core;

namespace Yanki.Levels.DarkNestLevel
{
    /// <summary>
    /// Builds Chapter 1: The Forest ("Karanlık Orman") with real colored, lit 3D materials:
    /// mossy forest floor, brown tree trunks & branches, green foliage canopies, fallen logs,
    /// grey boulders, a broken stone path, and a ruined stone arch / collapsed well shaft.
    /// Placed at an isolated world offset so it never interferes with the pitch-black Castle.
    /// </summary>
    public class DarkForestMapBuilder : MonoBehaviour
    {
        public static readonly Vector3 ForestOrigin = new Vector3(320f, 0f, 0f);

        public Vector3 PlayerSpawnPosition { get; private set; }
        public float PlayerSpawnYaw { get; private set; }
        public Vector3 CollapseCenter { get; private set; }
        public Vector3 BeaconPosition { get; private set; }
        public Vector3 OwlShadowStart { get; private set; }
        public Vector3 OwlShadowEnd { get; private set; }

        private GameObject _crackedFloor;
        private readonly List<GameObject> _crackedShards = new List<GameObject>();

        private Material _grassMat;
        private Material _barkMat;
        private Material _foliageMat;
        private Material _foliageDarkMat;
        private Material _stoneMat;
        private Material _crackedStoneMat;

        public void Build()
        {
            ClearExisting();
            EnsureForestMaterials();

            Vector3 o = ForestOrigin;

            // Ground & perimeter ridge bounds (X in [-36, 36], Z in [-52, 52] relative to ForestOrigin)
            CreateBox(transform, "ForestFloor", o + new Vector3(0f, -0.5f, 0f), new Vector3(84f, 1f, 112f), _grassMat, EchoSurfaceType.Environment, 0.92f);

            CreateBox(transform, "ForestBound_W", o + new Vector3(-37f, 6f, 0f), new Vector3(2f, 14f, 112f), _barkMat, EchoSurfaceType.Environment, 0.85f);
            CreateBox(transform, "ForestBound_E", o + new Vector3(37f, 6f, 0f), new Vector3(2f, 14f, 112f), _barkMat, EchoSurfaceType.Environment, 0.85f);
            CreateBox(transform, "ForestBound_S", o + new Vector3(0f, 6f, -53f), new Vector3(76f, 14f, 2f), _barkMat, EchoSurfaceType.Environment, 0.85f);
            CreateBox(transform, "ForestBound_N", o + new Vector3(0f, 6f, 53f), new Vector3(76f, 14f, 2f), _barkMat, EchoSurfaceType.Environment, 0.85f);

            BuildBrokenStonePath(o);
            BuildDenseTreesAndBranches(o);
            BuildFallenLogsAndBoulders(o);
            BuildCollapsedWellAndArch(o);

            PlayerSpawnPosition = o + new Vector3(0f, 0.08f, -40f);
            PlayerSpawnYaw = 0f;

            CollapseCenter = o + new Vector3(0f, 0f, 34f);
            BeaconPosition = o + new Vector3(0f, 3.2f, 34f);

            OwlShadowStart = o + new Vector3(-18f, 9.5f, 8f);
            OwlShadowEnd = o + new Vector3(18f, 10.2f, 14f);
        }

        private void EnsureForestMaterials()
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) lit = Shader.Find("Standard");
            if (lit == null) lit = Shader.Find("Universal Render Pipeline/Unlit");

            _grassMat = CreateLitMat("Forest_Grass", lit, new Color(0.11f, 0.22f, 0.10f, 1f), 0.12f);
            _barkMat = CreateLitMat("Forest_Bark", lit, new Color(0.28f, 0.17f, 0.10f, 1f), 0.10f);
            _foliageMat = CreateLitMat("Forest_Foliage", lit, new Color(0.12f, 0.32f, 0.14f, 1f), 0.15f);
            _foliageDarkMat = CreateLitMat("Forest_FoliageDark", lit, new Color(0.08f, 0.22f, 0.10f, 1f), 0.12f);
            _stoneMat = CreateLitMat("Forest_Stone", lit, new Color(0.36f, 0.38f, 0.42f, 1f), 0.22f);
            _crackedStoneMat = CreateLitMat("Forest_CrackedStone", lit, new Color(0.22f, 0.23f, 0.27f, 1f), 0.18f);
        }

        private static Material CreateLitMat(string name, Shader shader, Color color, float smoothness)
        {
            var mat = new Material(shader) { name = name };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            return mat;
        }

        private void ClearExisting()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i).gameObject;
                if (Application.isPlaying) Destroy(child);
                else DestroyImmediate(child);
            }
            _crackedShards.Clear();
            _crackedFloor = null;
        }

        public void TriggerFloorCollapse()
        {
            if (_crackedFloor != null) _crackedFloor.SetActive(false);
            for (int i = 0; i < _crackedShards.Count; i++)
            {
                if (_crackedShards[i] != null)
                    _crackedShards[i].SetActive(false);
            }
        }

        public void ResetForest()
        {
            if (_crackedFloor != null) _crackedFloor.SetActive(true);
            for (int i = 0; i < _crackedShards.Count; i++)
            {
                if (_crackedShards[i] != null)
                    _crackedShards[i].SetActive(true);
            }
        }

        private void BuildBrokenStonePath(Vector3 o)
        {
            var pathRoot = new GameObject("BrokenStonePath");
            pathRoot.transform.SetParent(transform, false);

            for (int i = 0; i < 24; i++)
            {
                float u = i / 23f;
                float z = Mathf.Lerp(-38f, 26f, u);
                float centerX = Mathf.Sin(u * Mathf.PI * 2.2f) * 3.4f;

                float wL = 2.6f + (i % 3) * 0.25f;
                float wR = 2.6f + ((i + 1) % 3) * 0.25f;

                var stoneL = CreateBox(pathRoot.transform, $"PathCurbL_{i}",
                    o + new Vector3(centerX - wL, 0.14f, z),
                    new Vector3(0.65f, 0.28f, 1.35f), _stoneMat, EchoSurfaceType.Nest, 1.25f);
                stoneL.transform.localRotation = Quaternion.Euler(0f, (i * 17f) % 25f - 12f, 0f);

                var stoneR = CreateBox(pathRoot.transform, $"PathCurbR_{i}",
                    o + new Vector3(centerX + wR, 0.14f, z),
                    new Vector3(0.65f, 0.28f, 1.35f), _stoneMat, EchoSurfaceType.Nest, 1.25f);
                stoneR.transform.localRotation = Quaternion.Euler(0f, (i * 23f) % 25f - 12f, 0f);

                if (i % 2 == 0)
                {
                    var slab = CreateBox(pathRoot.transform, $"PathSlab_{i}",
                        o + new Vector3(centerX + ((i % 4 == 0) ? 0.35f : -0.35f), 0.04f, z + 0.4f),
                        new Vector3(1.45f, 0.08f, 1.15f), _stoneMat, EchoSurfaceType.Nest, 1.18f);
                    slab.transform.localRotation = Quaternion.Euler(0f, (i * 11f) % 20f - 10f, 0f);
                }
            }
        }

        private void BuildDenseTreesAndBranches(Vector3 o)
        {
            var treesRoot = new GameObject("DenseTrees");
            treesRoot.transform.SetParent(transform, false);

            var rng = new System.Random(1042);

            for (int i = 0; i < 95; i++)
            {
                float z = Mathf.Lerp(-48f, 46f, (float)rng.NextDouble());
                float pathU = Mathf.InverseLerp(-38f, 26f, z);
                float pathX = (z <= 28f) ? Mathf.Sin(pathU * Mathf.PI * 2.2f) * 3.4f : 0f;

                float x = Mathf.Lerp(-33f, 33f, (float)rng.NextDouble());

                float minClearance = (z > 24f && z < 43f) ? 7.8f : 4.2f;
                if (Mathf.Abs(x - pathX) < minClearance)
                {
                    x = pathX + (x >= pathX ? minClearance + 1.2f : -(minClearance + 1.2f));
                }

                float radius = Mathf.Lerp(0.45f, 1.05f, (float)rng.NextDouble());
                float height = Mathf.Lerp(10f, 18f, (float)rng.NextDouble());

                var trunk = CreateCylinder(treesRoot.transform, $"TreeTrunk_{i}",
                    o + new Vector3(x, height * 0.5f, z),
                    radius, height, _barkMat, EchoSurfaceType.Environment, 1.08f);
                trunk.transform.localRotation = Quaternion.Euler(
                    (float)(rng.NextDouble() * 4.0 - 2.0),
                    (float)(rng.NextDouble() * 360.0),
                    (float)(rng.NextDouble() * 4.0 - 2.0)
                );

                // Green foliage crown on top of each tree
                Material leafMat = (i % 2 == 0) ? _foliageMat : _foliageDarkMat;
                float crownRadius = Mathf.Lerp(2.3f, 3.8f, (float)rng.NextDouble());
                var crown = CreateSphere(treesRoot.transform, $"TreeCrown_{i}",
                    o + new Vector3(x, height * 0.88f, z), crownRadius, leafMat, EchoSurfaceType.Environment, 1.05f);
                crown.transform.localScale = new Vector3(crownRadius * 2.1f, crownRadius * 1.55f, crownRadius * 2.1f);

                int branchCount = 2 + (i % 2);
                for (int b = 0; b < branchCount; b++)
                {
                    float by = Mathf.Lerp(4.0f, height * 0.72f, (float)rng.NextDouble());
                    float bLen = Mathf.Lerp(2.6f, 5.0f, (float)rng.NextDouble());
                    float yaw = (float)(rng.NextDouble() * 360.0);
                    float tilt = Mathf.Lerp(10f, 32f, (float)rng.NextDouble());

                    Vector3 dir = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                    Vector3 bPos = o + new Vector3(x, by, z) + dir * (bLen * 0.42f);

                    var branch = CreateBox(treesRoot.transform, $"Branch_{i}_{b}",
                        bPos, new Vector3(0.24f, 0.24f, bLen), _barkMat, EchoSurfaceType.Environment, 1.12f);
                    branch.transform.localRotation = Quaternion.Euler(-tilt, yaw, 0f);
                }
            }
        }

        private void BuildFallenLogsAndBoulders(Vector3 o)
        {
            var props = new GameObject("ForestProps");
            props.transform.SetParent(transform, false);

            (Vector3 pos, float yaw, float len, float rad)[] logs =
            {
                (new Vector3(-5.8f, 0.42f, -26f), 28f, 6.2f, 0.48f),
                (new Vector3(6.4f, 0.45f, -14f), -35f, 7.0f, 0.52f),
                (new Vector3(-6.2f, 0.40f, 2f), 15f, 5.8f, 0.44f),
                (new Vector3(6.5f, 0.48f, 16f), -22f, 6.5f, 0.50f),
                (new Vector3(-11.5f, 0.55f, -6f), 72f, 8.0f, 0.60f),
                (new Vector3(12.0f, 0.50f, -32f), -65f, 7.4f, 0.54f),
            };

            for (int i = 0; i < logs.Length; i++)
            {
                var l = logs[i];
                var logGo = CreateCylinder(props.transform, $"FallenLog_{i}",
                    o + l.pos, l.rad, l.len, _barkMat, EchoSurfaceType.Environment, 1.15f);
                logGo.transform.localRotation = Quaternion.Euler(90f, l.yaw, 0f);
            }

            (Vector3 pos, Vector3 scale)[] boulders =
            {
                (new Vector3(-4.5f, 0.8f, -33f), new Vector3(2.2f, 1.6f, 1.9f)),
                (new Vector3(5.2f, 0.9f, -22f), new Vector3(2.5f, 1.8f, 2.3f)),
                (new Vector3(-5.5f, 1.1f, -8f), new Vector3(2.8f, 2.2f, 2.4f)),
                (new Vector3(5.0f, 0.85f, 6f), new Vector3(2.3f, 1.7f, 2.0f)),
                (new Vector3(-7.2f, 1.3f, 22f), new Vector3(3.1f, 2.6f, 2.8f)),
                (new Vector3(7.4f, 1.2f, 23f), new Vector3(2.9f, 2.4f, 2.6f)),
            };

            for (int i = 0; i < boulders.Length; i++)
            {
                var b = boulders[i];
                // Ground boulders firmly in the soil (rock bottom is ~-0.24 * scale.y)
                Vector3 groundedPos = new Vector3(b.pos.x, b.scale.y * 0.17f, b.pos.z);
                var rock = CreateJaggedBoulder(props.transform, $"ForestBoulder_{i}", o + groundedPos, b.scale, i * 37 + 11, _stoneMat);
                rock.transform.localRotation = Quaternion.Euler(0f, i * 53f, 0f);

                // Small companion rock shard sitting flush on the forest floor beside the main boulder
                Vector3 shardScale = b.scale * 0.42f;
                Vector3 shardPos = new Vector3(
                    groundedPos.x + (i % 2 == 0 ? 1f : -1f) * b.scale.x * 0.46f,
                    shardScale.y * 0.16f,
                    groundedPos.z + b.scale.z * 0.32f
                );
                var shard = CreateJaggedBoulder(props.transform, $"ForestBoulderShard_{i}", o + shardPos, shardScale, i * 71 + 5, _crackedStoneMat);
                shard.transform.localRotation = Quaternion.Euler(4f, i * 97f, -4f);
            }
        }

        private static GameObject CreateJaggedBoulder(Transform parent, string name, Vector3 pos, Vector3 scale, int seed, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;

            Mesh rockMesh = BuildJaggedRockMesh(seed);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = rockMesh;

            go.AddComponent<MeshRenderer>();

            var mc = go.AddComponent<MeshCollider>();
            mc.sharedMesh = rockMesh;
            mc.convex = true;

            ConfigureEchoRenderer(go, mat, EchoSurfaceType.Environment, 1.15f);
            return go;
        }

        private static Mesh BuildJaggedRockMesh(int seed)
        {
            // Base icosahedron (12 vertices, 20 triangles)
            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            var baseVerts = new List<Vector3>
            {
                new Vector3(-1f,  t, 0f).normalized, new Vector3( 1f,  t, 0f).normalized,
                new Vector3(-1f, -t, 0f).normalized, new Vector3( 1f, -t, 0f).normalized,
                new Vector3(0f, -1f,  t).normalized, new Vector3(0f,  1f,  t).normalized,
                new Vector3(0f, -1f, -t).normalized, new Vector3(0f,  1f, -t).normalized,
                new Vector3( t, 0f, -1f).normalized, new Vector3( t, 0f,  1f).normalized,
                new Vector3(-t, 0f, -1f).normalized, new Vector3(-t, 0f,  1f).normalized,
            };

            int[] baseTris =
            {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11,
                1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9,
                4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1
            };

            // Subdivide once -> 80 crisp facets
            var midCache = new Dictionary<long, int>();
            var tris = new List<int>(240);
            for (int i = 0; i < baseTris.Length; i += 3)
            {
                int a = baseTris[i];
                int b = baseTris[i + 1];
                int c = baseTris[i + 2];

                int ab = GetMidpoint(a, b, baseVerts, midCache);
                int bc = GetMidpoint(b, c, baseVerts, midCache);
                int ca = GetMidpoint(c, a, baseVerts, midCache);

                tris.Add(a); tris.Add(ab); tris.Add(ca);
                tris.Add(b); tris.Add(bc); tris.Add(ab);
                tris.Add(c); tris.Add(ca); tris.Add(bc);
                tris.Add(ab); tris.Add(bc); tris.Add(ca);
            }

            // Displace vertices deterministically into craggy stone planes
            float sx = seed * 0.37f;
            float sy = seed * 0.71f;
            float sz = seed * 1.13f;
            for (int i = 0; i < baseVerts.Count; i++)
            {
                Vector3 n = baseVerts[i];
                float noise =
                    Mathf.Sin(n.x * 3.1f + sx) * 0.14f +
                    Mathf.Cos(n.y * 4.3f + sy) * 0.12f +
                    Mathf.Sin((n.z + n.x) * 5.2f + sz) * 0.09f;
                float rad = 0.5f * (1f + noise);
                Vector3 p = n * rad;
                // Flatten underside slightly so boulders sit naturally in the soil
                if (p.y < -0.24f) p.y = Mathf.Lerp(p.y, -0.24f, 0.65f);
                baseVerts[i] = p;
            }

            // Split shared vertices for crisp flat-shaded stone faces
            var flatVerts = new Vector3[tris.Count];
            var flatTris = new int[tris.Count];
            for (int i = 0; i < tris.Count; i++)
            {
                flatVerts[i] = baseVerts[tris[i]];
                flatTris[i] = i;
            }

            var mesh = new Mesh { name = $"JaggedRock_{seed}" };
            mesh.vertices = flatVerts;
            mesh.triangles = flatTris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static int GetMidpoint(int i1, int i2, List<Vector3> verts, Dictionary<long, int> cache)
        {
            long key = i1 < i2 ? ((long)i1 << 32) | (uint)i2 : ((long)i2 << 32) | (uint)i1;
            if (cache.TryGetValue(key, out int idx)) return idx;

            Vector3 mid = ((verts[i1] + verts[i2]) * 0.5f).normalized;
            idx = verts.Count;
            verts.Add(mid);
            cache[key] = idx;
            return idx;
        }

        private void BuildCollapsedWellAndArch(Vector3 o)
        {
            var ruin = new GameObject("CollapsedWellRuin");
            ruin.transform.SetParent(transform, false);

            Vector3 wellCenter = o + new Vector3(0f, 0f, 34f);

            CreateCylinder(ruin.transform, "RuinPillar_L", wellCenter + new Vector3(-4.4f, 3.8f, -2.5f), 0.78f, 7.6f, _stoneMat, EchoSurfaceType.Nest, 1.25f);
            CreateCylinder(ruin.transform, "RuinPillar_R", wellCenter + new Vector3(4.4f, 3.8f, -2.5f), 0.78f, 7.6f, _stoneMat, EchoSurfaceType.Nest, 1.25f);

            var archL = CreateBox(ruin.transform, "RuinArch_L", wellCenter + new Vector3(-2.3f, 7.3f, -2.5f), new Vector3(4.6f, 1.0f, 1.3f), _stoneMat, EchoSurfaceType.Nest, 1.28f);
            archL.transform.localRotation = Quaternion.Euler(0f, 0f, 16f);
            var archR = CreateBox(ruin.transform, "RuinArch_R", wellCenter + new Vector3(2.4f, 7.1f, -2.5f), new Vector3(4.2f, 1.0f, 1.3f), _stoneMat, EchoSurfaceType.Nest, 1.28f);
            archR.transform.localRotation = Quaternion.Euler(0f, 0f, -18f);

            int segments = 12;
            for (int i = 0; i < segments; i++)
            {
                float deg = (i / (float)segments) * 360f;
                if (deg >= 235f && deg <= 305f) continue;

                float rad = deg * Mathf.Deg2Rad;
                Vector3 pos = wellCenter + new Vector3(Mathf.Cos(rad) * 4.2f, 0.55f, Mathf.Sin(rad) * 4.2f);
                var rim = CreateBox(ruin.transform, $"WellRim_{i}", pos, new Vector3(1.9f, 1.1f + (i % 2) * 0.35f, 0.85f), _stoneMat, EchoSurfaceType.Nest, 1.24f);
                rim.transform.localRotation = Quaternion.Euler(0f, -deg + 90f, 0f);
            }

            _crackedFloor = CreateBox(ruin.transform, "CrackedWellCap", wellCenter + new Vector3(0f, 0.06f, 0f), new Vector3(6.8f, 0.14f, 6.8f), _crackedStoneMat, EchoSurfaceType.ExitGate, 1.35f);
            for (int s = 0; s < 4; s++)
            {
                float ang = s * 45f;
                var crack = CreateBox(ruin.transform, $"CrackedShard_{s}",
                    wellCenter + new Vector3(Mathf.Cos(ang * Mathf.Deg2Rad) * 1.4f, 0.14f, Mathf.Sin(ang * Mathf.Deg2Rad) * 1.4f),
                    new Vector3(2.4f, 0.08f, 0.45f), _stoneMat, EchoSurfaceType.ExitGate, 1.42f);
                crack.transform.localRotation = Quaternion.Euler(0f, ang + 20f, 0f);
                _crackedShards.Add(crack);
            }
        }

        private static GameObject CreateBox(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, EchoSurfaceType type, float brightness = 1.0f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            ConfigureEchoRenderer(go, mat, type, brightness);
            return go;
        }

        private static GameObject CreateCylinder(Transform parent, string name, Vector3 pos, float radius, float height, Material mat, EchoSurfaceType type, float brightness = 1.0f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);

            var cap = go.GetComponent<CapsuleCollider>();
            if (cap != null)
            {
                if (Application.isPlaying) Destroy(cap);
                else DestroyImmediate(cap);
            }
            var mc = go.AddComponent<MeshCollider>();
            mc.sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
            mc.convex = true;

            ConfigureEchoRenderer(go, mat, type, brightness);
            return go;
        }

        private static GameObject CreateSphere(Transform parent, string name, Vector3 pos, float radius, Material mat, EchoSurfaceType type, float brightness = 1.0f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * (radius * 2f);
            ConfigureEchoRenderer(go, mat, type, brightness);
            return go;
        }

        private static void ConfigureEchoRenderer(GameObject go, Material mat, EchoSurfaceType type, float brightness)
        {
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            mr.receiveShadows = true;

            var echo = go.AddComponent<EchoTarget>();
            echo.surfaceType = type;
            echo.dotBrightness = brightness;
        }
    }
}
