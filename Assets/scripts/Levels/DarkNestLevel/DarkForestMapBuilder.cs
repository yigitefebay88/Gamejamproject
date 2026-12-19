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

                // Natural jagged curb stones framing the left and right edges of the path
                Vector3 curbScaleL = new Vector3(0.85f + (i % 3) * 0.12f, 0.48f, 1.45f + (i % 2) * 0.20f);
                var stoneL = CreateJaggedBoulder(pathRoot.transform, $"PathCurbL_{i}",
                    o + new Vector3(centerX - wL, curbScaleL.y * 0.16f, z),
                    curbScaleL, i * 19 + 3, _stoneMat);
                stoneL.transform.localRotation = Quaternion.Euler(0f, (i * 29f) % 45f - 22f, 0f);

                Vector3 curbScaleR = new Vector3(0.85f + ((i + 1) % 3) * 0.12f, 0.48f, 1.45f + ((i + 1) % 2) * 0.20f);
                var stoneR = CreateJaggedBoulder(pathRoot.transform, $"PathCurbR_{i}",
                    o + new Vector3(centerX + wR, curbScaleR.y * 0.16f, z),
                    curbScaleR, i * 23 + 7, _stoneMat);
                stoneR.transform.localRotation = Quaternion.Euler(0f, (i * 37f) % 45f - 22f, 0f);

                // Occasional smaller pebble beside the curb stone
                if (i % 3 == 0)
                {
                    float side = (i % 2 == 0) ? -1f : 1f;
                    var pebble = CreateJaggedBoulder(pathRoot.transform, $"PathPebble_{i}",
                        o + new Vector3(centerX + side * (wL + 0.55f), 0.06f, z + 0.45f),
                        new Vector3(0.45f, 0.30f, 0.42f), i * 41 + 11, _crackedStoneMat);
                    pebble.transform.localRotation = Quaternion.Euler(0f, i * 67f, 0f);
                }

                // Natural flat stepping stone slabs along the center of the path
                if (i % 2 == 0)
                {
                    Vector3 slabScale = new Vector3(1.65f + (i % 3) * 0.18f, 0.22f, 1.32f + (i % 2) * 0.15f);
                    var slab = CreateJaggedBoulder(pathRoot.transform, $"PathSlab_{i}",
                        o + new Vector3(centerX + ((i % 4 == 0) ? 0.35f : -0.35f), 0.01f, z + 0.4f),
                        slabScale, i * 53 + 17, (i % 4 == 0) ? _crackedStoneMat : _stoneMat);
                    slab.transform.localRotation = Quaternion.Euler(0f, (i * 31f) % 50f - 25f, 0f);
                }
            }
        }

        private void BuildDenseTreesAndBranches(Vector3 o)
        {
            var treesRoot = new GameObject("DenseTrees");
            treesRoot.transform.SetParent(transform, false);

            // Pre-build a handful of organic mesh variants to share across all trees for crisp visuals & high FPS
            Mesh[] trunkVariants = new Mesh[4];
            Mesh[] pineTierVariants = new Mesh[4];
            Mesh[] canopyVariants = new Mesh[5];
            for (int v = 0; v < 4; v++)
            {
                trunkVariants[v] = BuildTaperedTrunkMesh(200 + v * 19);
                pineTierVariants[v] = BuildPineTierMesh(300 + v * 23);
            }
            for (int v = 0; v < 5; v++)
            {
                canopyVariants[v] = BuildFoliageClusterMesh(400 + v * 31);
            }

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

                float baseRadius = Mathf.Lerp(0.42f, 0.92f, (float)rng.NextDouble());
                float height = Mathf.Lerp(10.5f, 18.5f, (float)rng.NextDouble());
                float treeYaw = (float)(rng.NextDouble() * 360.0);
                float leanX = (float)(rng.NextDouble() * 4.0 - 2.0);
                float leanZ = (float)(rng.NextDouble() * 4.0 - 2.0);

                var treeGo = new GameObject($"Tree_{i}");
                treeGo.transform.SetParent(treesRoot.transform, false);
                treeGo.transform.position = o + new Vector3(x, 0f, z);
                treeGo.transform.rotation = Quaternion.Euler(leanX, treeYaw, leanZ);

                // Tapered, root-flared tree trunk
                var trunkGo = new GameObject("Trunk");
                trunkGo.transform.SetParent(treeGo.transform, false);
                trunkGo.transform.localScale = new Vector3(baseRadius * 2f, height, baseRadius * 2f);
                trunkGo.AddComponent<MeshFilter>().sharedMesh = trunkVariants[i % trunkVariants.Length];
                trunkGo.AddComponent<MeshRenderer>();

                var trunkCol = trunkGo.AddComponent<CapsuleCollider>();
                trunkCol.center = new Vector3(0f, 0.5f, 0f);
                trunkCol.radius = 0.42f;
                trunkCol.height = 1.0f;
                ConfigureEchoRenderer(trunkGo, _barkMat, EchoSurfaceType.Environment, 1.08f);

                bool isPine = (i % 2 == 0);
                Material leafMat = (i % 3 == 0) ? _foliageDarkMat : _foliageMat;

                if (isPine)
                {
                    // Multi-tiered evergreen pine silhouette (4 overlapping conical bough tiers)
                    int tiers = 4;
                    float startY = height * 0.28f;
                    float topY = height * 1.04f;
                    for (int t = 0; t < tiers; t++)
                    {
                        float u = t / (float)(tiers - 1);
                        float ty = Mathf.Lerp(startY, topY - height * 0.22f, u);
                        float tierRadius = Mathf.Lerp(baseRadius * 5.2f, baseRadius * 2.1f, u);
                        float tierHeight = Mathf.Lerp(height * 0.36f, height * 0.26f, u);

                        var tierGo = new GameObject($"PineTier_{t}");
                        tierGo.transform.SetParent(treeGo.transform, false);
                        tierGo.transform.localPosition = new Vector3(0f, ty, 0f);
                        tierGo.transform.localRotation = Quaternion.Euler(0f, t * 41f, 0f);
                        tierGo.transform.localScale = new Vector3(tierRadius, tierHeight, tierRadius);
                        tierGo.AddComponent<MeshFilter>().sharedMesh = pineTierVariants[(i + t) % pineTierVariants.Length];
                        tierGo.AddComponent<MeshRenderer>();
                        ConfigureEchoRenderer(tierGo, (t % 2 == 0) ? leafMat : _foliageDarkMat, EchoSurfaceType.Environment, 1.05f);
                    }
                }
                else
                {
                    // Broadleaf forest tree: forked limbs + asymmetric multi-cluster foliage crown
                    int branchCount = 3 + (i % 2);
                    for (int b = 0; b < branchCount; b++)
                    {
                        float by = Mathf.Lerp(height * 0.45f, height * 0.72f, (float)rng.NextDouble());
                        float bLen = Mathf.Lerp(2.4f, 4.4f, (float)rng.NextDouble());
                        float bYaw = (b * (360f / branchCount)) + (float)(rng.NextDouble() * 36.0 - 18.0);
                        float tilt = Mathf.Lerp(32f, 52f, (float)rng.NextDouble());

                        Quaternion bRot = Quaternion.Euler(tilt, bYaw, 0f);
                        Vector3 bDir = bRot * Vector3.up;
                        Vector3 bCenter = new Vector3(0f, by, 0f) + bDir * (bLen * 0.5f);

                        var limb = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                        limb.name = $"Limb_{b}";
                        Destroy(limb.GetComponent<Collider>());
                        limb.transform.SetParent(treeGo.transform, false);
                        limb.transform.localPosition = bCenter;
                        limb.transform.localRotation = bRot;
                        float limbThick = baseRadius * 0.36f;
                        limb.transform.localScale = new Vector3(limbThick, bLen * 0.5f, limbThick);
                        ConfigureEchoRenderer(limb, _barkMat, EchoSurfaceType.Environment, 1.10f);

                        // Foliage cluster at the tip of each major limb
                        Vector3 tipLocal = new Vector3(0f, by, 0f) + bDir * bLen;
                        float subScale = Mathf.Lerp(2.6f, 3.8f, (float)rng.NextDouble());
                        var subCluster = new GameObject($"LeafCluster_{b}");
                        subCluster.transform.SetParent(treeGo.transform, false);
                        subCluster.transform.localPosition = tipLocal;
                        subCluster.transform.localRotation = Quaternion.Euler(0f, bYaw + 25f, 0f);
                        subCluster.transform.localScale = new Vector3(subScale * 1.15f, subScale * 0.78f, subScale * 1.05f);
                        subCluster.AddComponent<MeshFilter>().sharedMesh = canopyVariants[(i + b) % canopyVariants.Length];
                        subCluster.AddComponent<MeshRenderer>();
                        ConfigureEchoRenderer(subCluster, (b % 2 == 0) ? leafMat : _foliageDarkMat, EchoSurfaceType.Environment, 1.05f);
                    }

                    // Main upper crown cluster tying the canopy together
                    float topScale = Mathf.Lerp(3.8f, 5.2f, (float)rng.NextDouble());
                    var mainCrown = new GameObject("MainCanopy");
                    mainCrown.transform.SetParent(treeGo.transform, false);
                    mainCrown.transform.localPosition = new Vector3(0f, height * 0.92f, 0f);
                    mainCrown.transform.localRotation = Quaternion.Euler(0f, i * 37f, 0f);
                    mainCrown.transform.localScale = new Vector3(topScale * 1.15f, topScale * 0.85f, topScale * 1.1f);
                    mainCrown.AddComponent<MeshFilter>().sharedMesh = canopyVariants[i % canopyVariants.Length];
                    mainCrown.AddComponent<MeshRenderer>();
                    ConfigureEchoRenderer(mainCrown, leafMat, EchoSurfaceType.Environment, 1.05f);
                }
            }
        }

        private static Mesh BuildTaperedTrunkMesh(int seed)
        {
            const int sides = 7;
            const int rings = 4; // y = 0, 0.28, 0.65, 1.0
            float[] ys = { 0f, 0.28f, 0.65f, 1.0f };
            float[] radii = { 0.68f, 0.44f, 0.34f, 0.20f };
            Vector3[] bendOffsets =
            {
                Vector3.zero,
                new Vector3(Mathf.Sin(seed) * 0.06f, 0f, Mathf.Cos(seed) * 0.06f),
                new Vector3(Mathf.Sin(seed * 1.7f) * 0.10f, 0f, Mathf.Cos(seed * 1.3f) * 0.08f),
                new Vector3(Mathf.Sin(seed * 2.1f) * 0.07f, 0f, Mathf.Cos(seed * 1.9f) * 0.09f),
            };

            var ringVerts = new Vector3[rings, sides];
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < sides; s++)
                {
                    float ang = (s / (float)sides) * Mathf.PI * 2f;
                    // Root flare irregularity at base
                    float flare = (r == 0) ? (1f + 0.18f * Mathf.Sin(s * 2.7f + seed)) : (1f + 0.07f * Mathf.Cos(s * 3.1f + r + seed));
                    float rad = radii[r] * flare;
                    ringVerts[r, s] = bendOffsets[r] + new Vector3(Mathf.Cos(ang) * rad, ys[r], Mathf.Sin(ang) * rad);
                }
            }

            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int r = 0; r < rings - 1; r++)
            {
                for (int s = 0; s < sides; s++)
                {
                    int next = (s + 1) % sides;
                    Vector3 v00 = ringVerts[r, s];
                    Vector3 v01 = ringVerts[r, next];
                    Vector3 v10 = ringVerts[r + 1, s];
                    Vector3 v11 = ringVerts[r + 1, next];

                    int idx = verts.Count;
                    verts.Add(v00); verts.Add(v10); verts.Add(v11);
                    tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);

                    idx = verts.Count;
                    verts.Add(v00); verts.Add(v11); verts.Add(v01);
                    tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);
                }
            }

            var mesh = new Mesh { name = $"TaperedTrunk_{seed}" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildPineTierMesh(int seed)
        {
            const int sides = 10;
            Vector3 apex = new Vector3(0f, 1.0f, 0f);
            Vector3 bottomCenter = new Vector3(0f, 0.08f, 0f);

            var rim = new Vector3[sides];
            for (int s = 0; s < sides; s++)
            {
                float ang = (s / (float)sides) * Mathf.PI * 2f;
                // Alternating longer/shorter jagged pine boughs
                float r = (s % 2 == 0 ? 1.05f : 0.78f) + Mathf.Sin(s * 2.3f + seed) * 0.08f;
                float y = (s % 2 == 0 ? 0f : 0.10f);
                rim[s] = new Vector3(Mathf.Cos(ang) * r, y, Mathf.Sin(ang) * r);
            }

            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int s = 0; s < sides; s++)
            {
                int next = (s + 1) % sides;
                // Outer sloped bough face
                int idx = verts.Count;
                verts.Add(rim[s]); verts.Add(apex); verts.Add(rim[next]);
                tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);

                // Underside face
                idx = verts.Count;
                verts.Add(rim[next]); verts.Add(bottomCenter); verts.Add(rim[s]);
                tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);
            }

            var mesh = new Mesh { name = $"PineTier_{seed}" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildFoliageClusterMesh(int seed)
        {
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

            float sx = seed * 0.43f;
            float sy = seed * 0.89f;
            for (int i = 0; i < baseVerts.Count; i++)
            {
                Vector3 n = baseVerts[i];
                float puff = 0.5f * (1f + Mathf.Sin(n.x * 3.8f + sx) * 0.16f + Mathf.Cos(n.z * 3.4f + sy) * 0.14f);
                Vector3 p = n * puff;
                if (p.y < -0.22f) p.y = Mathf.Lerp(p.y, -0.22f, 0.5f);
                baseVerts[i] = p;
            }

            var flatVerts = new Vector3[tris.Count];
            var flatTris = new int[tris.Count];
            for (int i = 0; i < tris.Count; i++)
            {
                flatVerts[i] = baseVerts[tris[i]];
                flatTris[i] = i;
            }

            var mesh = new Mesh { name = $"FoliageCluster_{seed}" };
            mesh.vertices = flatVerts;
            mesh.triangles = flatTris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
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
                Vector3 groundedPos = new Vector3(l.pos.x, l.rad * 0.72f, l.pos.z);
                CreateRealisticFallenLog(props.transform, $"FallenLog_{i}", o + groundedPos, l.yaw, l.len, l.rad, i * 29 + 7);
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

        private void CreateRealisticFallenLog(Transform parent, string name, Vector3 pos, float yaw, float len, float rad, int seed)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            // Main organic bark trunk lying along Z
            var body = new GameObject("LogTrunk");
            body.transform.SetParent(root.transform, false);
            body.transform.localScale = new Vector3(rad * 2f, rad * 2f, len);
            Mesh logMesh = BuildFallenLogMesh(seed);
            body.AddComponent<MeshFilter>().sharedMesh = logMesh;
            body.AddComponent<MeshRenderer>();
            var mc = body.AddComponent<MeshCollider>();
            mc.sharedMesh = logMesh;
            mc.convex = true;
            ConfigureEchoRenderer(body, _barkMat, EchoSurfaceType.Environment, 1.15f);

            // Cut / splintered inner-wood end caps (lighter heartwood tone)
            Shader lit = _barkMat.shader;
            Material heartwoodMat = CreateLitMat("Forest_Heartwood", lit, new Color(0.45f, 0.33f, 0.21f, 1f), 0.12f);

            var capFront = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            capFront.name = "LogCap_Front";
            Destroy(capFront.GetComponent<Collider>());
            capFront.transform.SetParent(root.transform, false);
            capFront.transform.localPosition = new Vector3(0f, 0f, len * 0.495f);
            capFront.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            capFront.transform.localScale = new Vector3(rad * 1.42f, 0.04f, rad * 1.42f);
            ConfigureEchoRenderer(capFront, heartwoodMat, EchoSurfaceType.Environment, 1.10f);

            var capBack = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            capBack.name = "LogCap_Back";
            Destroy(capBack.GetComponent<Collider>());
            capBack.transform.SetParent(root.transform, false);
            capBack.transform.localPosition = new Vector3(0f, 0f, -len * 0.495f);
            capBack.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            capBack.transform.localScale = new Vector3(rad * 1.85f, 0.04f, rad * 1.85f);
            ConfigureEchoRenderer(capBack, heartwoodMat, EchoSurfaceType.Environment, 1.10f);

            // Broken branch stubs & knots sticking out of the fallen log
            for (int s = 0; s < 3; s++)
            {
                float zOff = Mathf.Lerp(-len * 0.28f, len * 0.30f, s / 2f);
                float side = (s % 2 == 0) ? 1f : -1f;
                float stubLen = rad * (1.4f + (s % 2) * 0.6f);
                var stub = new GameObject($"BranchStub_{s}");
                stub.transform.SetParent(root.transform, false);
                stub.transform.localPosition = new Vector3(side * rad * 0.55f, rad * 0.35f, zOff);
                stub.transform.localRotation = Quaternion.Euler(18f * (s - 1), side * 38f, -side * 46f);
                stub.transform.localScale = new Vector3(rad * 0.55f, stubLen, rad * 0.55f);
                stub.AddComponent<MeshFilter>().sharedMesh = BuildTaperedTrunkMesh(seed + s * 13);
                stub.AddComponent<MeshRenderer>();
                ConfigureEchoRenderer(stub, _barkMat, EchoSurfaceType.Environment, 1.12f);
            }

            // Moss patch clinging to the damp upper surface of the log
            var moss = new GameObject("LogMoss");
            moss.transform.SetParent(root.transform, false);
            moss.transform.localPosition = new Vector3(0.05f, rad * 0.62f, -len * 0.06f);
            moss.transform.localScale = new Vector3(rad * 1.25f, rad * 0.48f, len * 0.36f);
            moss.AddComponent<MeshFilter>().sharedMesh = BuildFoliageClusterMesh(seed + 5);
            moss.AddComponent<MeshRenderer>();
            ConfigureEchoRenderer(moss, _foliageDarkMat, EchoSurfaceType.Environment, 1.05f);

            // Scattered broken sticks resting beside the log on the ground
            for (int t = 0; t < 2; t++)
            {
                float side = (t == 0) ? 1f : -1f;
                var twig = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                twig.name = $"LogTwig_{t}";
                Destroy(twig.GetComponent<Collider>());
                twig.transform.SetParent(root.transform, false);
                twig.transform.localPosition = new Vector3(side * (rad * 1.65f + 0.35f), -rad * 0.58f, (t == 0 ? 0.8f : -0.9f));
                twig.transform.localRotation = Quaternion.Euler(88f, side * 26f + 12f, 0f);
                twig.transform.localScale = new Vector3(0.11f, len * 0.20f, 0.11f);
                ConfigureEchoRenderer(twig, _barkMat, EchoSurfaceType.Environment, 1.05f);
            }
        }

        private static Mesh BuildFallenLogMesh(int seed)
        {
            const int sides = 8;
            const int rings = 5;
            float[] zs = { -0.5f, -0.25f, 0f, 0.25f, 0.5f };
            float[] radii = { 0.58f, 0.50f, 0.48f, 0.44f, 0.38f };
            Vector3[] bends =
            {
                Vector3.zero,
                new Vector3(Mathf.Sin(seed) * 0.04f, 0.02f, 0f),
                new Vector3(Mathf.Sin(seed * 1.4f) * 0.05f, 0.03f, 0f),
                new Vector3(Mathf.Sin(seed * 1.9f) * 0.03f, 0.01f, 0f),
                Vector3.zero
            };

            var ringVerts = new Vector3[rings, sides];
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < sides; s++)
                {
                    float ang = (s / (float)sides) * Mathf.PI * 2f;
                    float barkRidge = 1f + 0.11f * Mathf.Sin(s * 3.1f + r * 1.7f + seed);
                    float rad = radii[r] * barkRidge;
                    ringVerts[r, s] = bends[r] + new Vector3(Mathf.Cos(ang) * rad, Mathf.Sin(ang) * rad, zs[r]);
                }
            }

            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int r = 0; r < rings - 1; r++)
            {
                for (int s = 0; s < sides; s++)
                {
                    int next = (s + 1) % sides;
                    Vector3 v00 = ringVerts[r, s];
                    Vector3 v01 = ringVerts[r, next];
                    Vector3 v10 = ringVerts[r + 1, s];
                    Vector3 v11 = ringVerts[r + 1, next];

                    int idx = verts.Count;
                    verts.Add(v00); verts.Add(v01); verts.Add(v11);
                    tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);

                    idx = verts.Count;
                    verts.Add(v00); verts.Add(v11); verts.Add(v10);
                    tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);
                }
            }

            var mesh = new Mesh { name = $"FallenLog_{seed}" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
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
