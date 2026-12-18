using System.Collections.Generic;
using UnityEngine;

namespace BatEcho
{
    /// <summary>
    /// Generates a winding, multi-chamber 3D bat cave with inward-facing black occluder geometry,
    /// stalactites, stalagmites, pillars, arches, echo moths, and an exit sanctum beacon.
    /// </summary>
    public class CaveGenerator : MonoBehaviour
    {
        [Header("Generation Settings")]
        public int seed = 42;
        public int tunnelRings = 112;
        public int ringSegments = 28;

        public Vector3 SpawnPosition { get; private set; }
        public Quaternion SpawnRotation { get; private set; }
        public Vector3 ExitPosition { get; private set; }
        public List<MothTarget> Moths { get; private set; } = new List<MothTarget>();
        public List<ZoneMarker> Zones { get; private set; } = new List<ZoneMarker>();

        private readonly List<Vector3> _splinePoints = new List<Vector3>();
        private readonly List<Vector3> _splineTangents = new List<Vector3>();
        private readonly List<float> _splineRadiiX = new List<float>();
        private readonly List<float> _splineRadiiY = new List<float>();

        public struct ZoneMarker
        {
            public string Name;
            public float TStart;
            public Vector3 Center;
        }

        public void Generate(Material blackOccluderMat, Material waveRingMat)
        {
            ClearExisting();
            var rng = new System.Random(seed);

            BuildSpline();
            BuildMainTunnelMesh(blackOccluderMat);
            BuildEndCaps(blackOccluderMat);
            BuildInteriorFeatures(blackOccluderMat, rng);
            BuildMothsAndExit(blackOccluderMat, waveRingMat);

            SpawnPosition = _splinePoints[4] + Vector3.up * 0.6f;
            Vector3 lookDir = (_splinePoints[10] - _splinePoints[4]).normalized;
            SpawnRotation = Quaternion.LookRotation(lookDir, Vector3.up);

            Zones.Clear();
            Zones.Add(new ZoneMarker { Name = "Giriş Kubbesi", TStart = 0.00f, Center = SamplePoint(0.05f) });
            Zones.Add(new ZoneMarker { Name = "Sarkıt Ormanı", TStart = 0.22f, Center = SamplePoint(0.36f) });
            Zones.Add(new ZoneMarker { Name = "Yankı Boğazı", TStart = 0.54f, Center = SamplePoint(0.68f) });
            Zones.Add(new ZoneMarker { Name = "Çıkış Mabedi", TStart = 0.80f, Center = SamplePoint(0.92f) });
        }

        public string GetZoneNameAt(Vector3 position)
        {
            int closestIdx = 0;
            float bestDistSq = float.MaxValue;
            for (int i = 0; i < _splinePoints.Count; i++)
            {
                float dSq = (_splinePoints[i] - position).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    closestIdx = i;
                }
            }

            float t = closestIdx / (float)(_splinePoints.Count - 1);
            string current = Zones.Count > 0 ? Zones[0].Name : "Mağara";
            for (int i = 0; i < Zones.Count; i++)
            {
                if (t >= Zones[i].TStart)
                    current = Zones[i].Name;
            }
            return current;
        }

        public float GetProgress01(Vector3 position)
        {
            int closestIdx = 0;
            float bestDistSq = float.MaxValue;
            for (int i = 0; i < _splinePoints.Count; i++)
            {
                float dSq = (_splinePoints[i] - position).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    closestIdx = i;
                }
            }
            return Mathf.Clamp01(closestIdx / (float)(_splinePoints.Count - 1));
        }

        private void ClearExisting()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i).gameObject;
                if (Application.isPlaying)
                    Destroy(child);
                else
                    DestroyImmediate(child);
            }
            Moths.Clear();
            _splinePoints.Clear();
            _splineTangents.Clear();
            _splineRadiiX.Clear();
            _splineRadiiY.Clear();
        }

        private Vector3 SampleCenter(float t)
        {
            // Total length ~ 138m along +Z with smooth organic S-curve & gentle elevation changes
            float z = t * 138f;
            float x =
                Mathf.Sin(t * Mathf.PI * 2.15f - 0.35f) * 10.5f * Mathf.SmoothStep(0.05f, 0.25f, t) * (1f - 0.6f * Mathf.SmoothStep(0.75f, 0.98f, t))
                + Mathf.Sin(t * Mathf.PI * 4.3f) * 2.2f * Mathf.SmoothStep(0.15f, 0.85f, t);

            float y =
                Mathf.Sin(t * Mathf.PI * 1.8f) * 2.4f
                - Mathf.Exp(-Mathf.Pow((t - 0.66f) / 0.14f, 2f)) * 2.8f
                + Mathf.SmoothStep(0.75f, 0.98f, t) * 2.4f;

            return new Vector3(x, y, z);
        }

        private void SampleRadii(float t, out float rx, out float ry)
        {
            // Entry dome -> narrow gate -> tall stalactite cathedral -> winding chasm -> exit sanctum
            float entryDome = Mathf.Exp(-Mathf.Pow((t - 0.06f) / 0.09f, 2f)) * 4.2f;
            float cathedral = Mathf.Exp(-Mathf.Pow((t - 0.36f) / 0.14f, 2f)) * 6.8f;
            float chasmTight = -Mathf.Exp(-Mathf.Pow((t - 0.66f) / 0.12f, 2f)) * 1.2f;
            float sanctum = Mathf.Exp(-Mathf.Pow((t - 0.92f) / 0.11f, 2f)) * 7.5f;

            rx = 6.2f + entryDome + cathedral * 0.85f + chasmTight + sanctum;
            ry = 5.4f + entryDome * 0.7f + cathedral + chasmTight * 0.5f + sanctum * 0.9f;

            // Gentle undulating wall rhythm
            rx += Mathf.Sin(t * 28f) * 0.55f;
            ry += Mathf.Cos(t * 22f) * 0.45f;

            rx = Mathf.Max(4.2f, rx);
            ry = Mathf.Max(3.9f, ry);
        }

        private Vector3 SamplePoint(float t)
        {
            int idx = Mathf.Clamp(Mathf.RoundToInt(t * (_splinePoints.Count - 1)), 0, _splinePoints.Count - 1);
            return _splinePoints[idx];
        }

        private void BuildSpline()
        {
            for (int i = 0; i <= tunnelRings; i++)
            {
                float t = i / (float)tunnelRings;
                Vector3 p = SampleCenter(t);
                _splinePoints.Add(p);
                SampleRadii(t, out float rx, out float ry);
                _splineRadiiX.Add(rx);
                _splineRadiiY.Add(ry);
            }

            for (int i = 0; i <= tunnelRings; i++)
            {
                Vector3 prev = _splinePoints[Mathf.Max(0, i - 1)];
                Vector3 next = _splinePoints[Mathf.Min(tunnelRings, i + 1)];
                _splineTangents.Add((next - prev).normalized);
            }
        }

        private void GetFrame(int idx, out Vector3 right, out Vector3 up)
        {
            Vector3 fwd = _splineTangents[idx];
            right = Vector3.Cross(Vector3.up, fwd).normalized;
            if (right.sqrMagnitude < 0.001f) right = Vector3.right;
            up = Vector3.Cross(fwd, right).normalized;
        }

        private float RockDisplacement(float t, float angle)
        {
            // Seamless around angle by sampling cos/sin in 2D Perlin noise
            float cx = Mathf.Cos(angle);
            float sy = Mathf.Sin(angle);
            float n1 = Mathf.PerlinNoise(t * 11.3f + cx * 1.4f + 5.7f, t * 5.9f + sy * 1.4f + 3.1f) - 0.5f;
            float n2 = Mathf.PerlinNoise(t * 23.7f + cx * 2.8f + 12.4f, t * 14.1f + sy * 2.8f + 8.3f) - 0.5f;
            float ribs = Mathf.Sin(t * 78f + Mathf.Sin(angle * 3f) * 0.4f) * 0.14f;
            return n1 * 1.85f + n2 * 0.65f + ribs;
        }

        private void BuildMainTunnelMesh(Material blackMat)
        {
            int ringStride = ringSegments;
            var verts = new List<Vector3>((tunnelRings + 1) * ringStride);
            var tris = new List<int>(tunnelRings * ringStride * 6);

            for (int i = 0; i <= tunnelRings; i++)
            {
                float t = i / (float)tunnelRings;
                Vector3 center = _splinePoints[i];
                GetFrame(i, out Vector3 right, out Vector3 up);
                float rx = _splineRadiiX[i];
                float ry = _splineRadiiY[i];

                // Slightly close off the very start and very end rings cleanly
                float endPinch = 1f;
                if (i == 0) endPinch = 0.08f;
                else if (i == 1) endPinch = 0.68f;
                else if (i == tunnelRings) endPinch = 0.08f;
                else if (i == tunnelRings - 1) endPinch = 0.72f;

                for (int j = 0; j < ringStride; j++)
                {
                    float angle = (j / (float)ringStride) * Mathf.PI * 2f;
                    float cosA = Mathf.Cos(angle);
                    float sinA = Mathf.Sin(angle);

                    // Flatten floor slightly so cavern feels grounded and readable
                    float floorFlatten = sinA < -0.25f ? Mathf.Lerp(1f, 0.72f, Mathf.Clamp01((-sinA - 0.25f) / 0.75f)) : 1f;
                    float disp = RockDisplacement(t, angle) * endPinch;

                    // Keep interior spacious even when rock displaces inward
                    float localRx = Mathf.Max(2.8f, rx + disp) * endPinch;
                    float localRy = Mathf.Max(2.6f, ry * floorFlatten + disp * 0.85f) * endPinch;

                    Vector3 pos = center + right * (cosA * localRx) + up * (sinA * localRy);
                    verts.Add(pos);
                }
            }

            // Build inward-facing triangles
            for (int i = 0; i < tunnelRings; i++)
            {
                int rowA = i * ringStride;
                int rowB = (i + 1) * ringStride;
                for (int j = 0; j < ringStride; j++)
                {
                    int jNext = (j + 1) % ringStride;

                    int a = rowA + j;
                    int b = rowA + jNext;
                    int c = rowB + jNext;
                    int d = rowB + j;

                    // Check winding against vector pointing toward tunnel centerline
                    Vector3 centerMid = (_splinePoints[i] + _splinePoints[i + 1]) * 0.5f;
                    Vector3 triCenter = (verts[a] + verts[b] + verts[c]) / 3f;
                    Vector3 inward = (centerMid - triCenter).normalized;
                    Vector3 normal = Vector3.Cross(verts[b] - verts[a], verts[c] - verts[a]);

                    if (Vector3.Dot(normal, inward) >= 0f)
                    {
                        tris.Add(a);
                        tris.Add(b);
                        tris.Add(c);
                        tris.Add(a);
                        tris.Add(c);
                        tris.Add(d);
                    }
                    else
                    {
                        tris.Add(a);
                        tris.Add(c);
                        tris.Add(b);
                        tris.Add(a);
                        tris.Add(d);
                        tris.Add(c);
                    }
                }
            }

            var mesh = new Mesh
            {
                name = "ProceduralCaveTunnel",
                indexFormat = UnityEngine.Rendering.IndexFormat.UInt32
            };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var tunnelGo = new GameObject("CaveTunnel");
            tunnelGo.transform.SetParent(transform, false);
            var mf = tunnelGo.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = tunnelGo.AddComponent<MeshRenderer>();
            mr.sharedMaterial = blackMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            var mc = tunnelGo.AddComponent<MeshCollider>();
            mc.sharedMesh = mesh;
            var target = tunnelGo.AddComponent<EchoTarget>();
            target.surfaceType = EchoSurfaceType.Rock;
            target.dotBrightness = 1.0f;
            target.dotSizeScale = 1.0f;
        }

        private void BuildEndCaps(Material blackMat)
        {
            // Solid rock plugs behind spawn and behind exit sanctum
            CreateRockSphere("StartCap", _splinePoints[0] - _splineTangents[0] * 1.4f, 4.2f, blackMat, EchoSurfaceType.Rock);
            CreateRockSphere("EndCap", _splinePoints[tunnelRings] + _splineTangents[tunnelRings] * 1.6f, 4.8f, blackMat, EchoSurfaceType.Rock);
        }

        private void BuildInteriorFeatures(Material blackMat, System.Random rng)
        {
            var featureRoot = new GameObject("CaveFeatures");
            featureRoot.transform.SetParent(transform, false);

            // 1. Entry framing pillars (gives instant awesome depth parallax on first ping!)
            PlaceArchPair(featureRoot.transform, 14, 0.56f, 1.3f, blackMat, "EntryArch");
            PlaceArchPair(featureRoot.transform, 24, 0.58f, 1.15f, blackMat, "CathedralGate");

            // 2. Stalactite Cathedral Pillars (Zone 2: rings 30..56)
            int[] cathedralRings = { 32, 38, 44, 50, 55 };
            for (int k = 0; k < cathedralRings.Length; k++)
            {
                int idx = cathedralRings[k];
                float side = (k % 2 == 0) ? -0.34f : 0.36f;
                float radius = (k == 2) ? 1.65f : 1.25f;
                PlaceFullPillar(featureRoot.transform, idx, side, radius, blackMat, $"CathedralPillar_{k}");
            }

            // 3. Echo Chasm jagged ribs & staggered pillars (Zone 3: rings 64..86)
            PlaceArchPair(featureRoot.transform, 64, 0.55f, 1.1f, blackMat, "ChasmGate");
            PlaceFullPillar(featureRoot.transform, 72, -0.28f, 1.1f, blackMat, "ChasmPillar_L");
            PlaceFullPillar(featureRoot.transform, 78, 0.30f, 1.15f, blackMat, "ChasmPillar_R");
            PlaceArchPair(featureRoot.transform, 85, 0.54f, 1.25f, blackMat, "SanctumArch");

            // 4. Sanctum Monolith Ring around Exit (Zone 4: ring 102)
            Vector3 sanctumCenter = _splinePoints[102];
            GetFrame(102, out Vector3 sRight, out Vector3 sUp);
            int monolithCount = 6;
            for (int m = 0; m < monolithCount; m++)
            {
                float a = (m / (float)monolithCount) * Mathf.PI * 2f + 0.25f;
                Vector3 pos = sanctumCenter + new Vector3(Mathf.Cos(a) * 6.8f, 0f, Mathf.Sin(a) * 6.8f);
                CreateRockCylinder(featureRoot.transform, $"SanctumMonolith_{m}", pos, 0.85f, 14f, blackMat, EchoSurfaceType.Pillar);
            }

            // 5. Scattered Stalactites (ceiling) & Stalagmites (floor) along the cave
            Mesh coneMesh = BuildJaggedConeMesh(10, 1.0f, 1.0f, rng);
            for (int i = 10; i < tunnelRings - 6; i += 2)
            {
                Vector3 center = _splinePoints[i];
                GetFrame(i, out Vector3 right, out Vector3 up);
                float rx = _splineRadiiX[i];
                float ry = _splineRadiiY[i];

                // Avoid blocking very center of narrow chasm or spawn zone
                float t = i / (float)tunnelRings;
                int clusterCount = (t > 0.24f && t < 0.54f) ? 3 : 2;
                if (t > 0.88f) clusterCount = 1;

                for (int c = 0; c < clusterCount; c++)
                {
                    bool hangFromCeiling = rng.NextDouble() > 0.42;
                    float lateral = ((float)rng.NextDouble() * 2f - 1f) * rx * 0.62f;
                    // Keep a guaranteed flyable corridor near center
                    if (Mathf.Abs(lateral) < 1.6f && !hangFromCeiling && t > 0.55f)
                        lateral = Mathf.Sign(lateral == 0f ? 1f : lateral) * 2.2f;

                    float heightFactor = Mathf.Sqrt(Mathf.Max(0.15f, 1f - Mathf.Pow(lateral / Mathf.Max(1f, rx), 2f)));
                    float baseRadius = Mathf.Lerp(0.45f, 1.15f, (float)rng.NextDouble());
                    float length = Mathf.Lerp(2.1f, Mathf.Min(5.4f, ry * 0.72f), (float)rng.NextDouble());

                    Vector3 anchor = center + right * lateral + up * ((hangFromCeiling ? 1f : -0.78f) * ry * heightFactor);
                    Vector3 dir = hangFromCeiling ? -up : up;
                    Quaternion rot = Quaternion.FromToRotation(Vector3.up, dir) * Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);

                    var spike = new GameObject(hangFromCeiling ? $"Stalactite_{i}_{c}" : $"Stalagmite_{i}_{c}");
                    spike.transform.SetParent(featureRoot.transform, false);
                    // Sink base slightly into rock wall so there's no floating seam
                    spike.transform.position = anchor - dir * 0.55f;
                    spike.transform.rotation = rot;
                    spike.transform.localScale = new Vector3(baseRadius, length, baseRadius);

                    var mf = spike.AddComponent<MeshFilter>();
                    mf.sharedMesh = coneMesh;
                    var mr = spike.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = blackMat;
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    mr.receiveShadows = false;
                    var mc = spike.AddComponent<MeshCollider>();
                    mc.sharedMesh = coneMesh;
                    mc.convex = true;

                    var target = spike.AddComponent<EchoTarget>();
                    target.surfaceType = EchoSurfaceType.Hazard;
                    target.dotBrightness = 1.25f;
                    target.dotSizeScale = 1.05f;
                }
            }
        }

        private void PlaceArchPair(Transform parent, int ringIdx, float normalizedOffset, float radius, Material blackMat, string label)
        {
            Vector3 c = _splinePoints[ringIdx];
            GetFrame(ringIdx, out Vector3 right, out Vector3 up);
            float rx = _splineRadiiX[ringIdx];
            float ry = _splineRadiiY[ringIdx];

            Vector3 leftPos = c - right * (rx * normalizedOffset);
            Vector3 rightPos = c + right * (rx * normalizedOffset);
            CreateRockCylinder(parent, label + "_L", leftPos, radius, ry * 2.4f, blackMat, EchoSurfaceType.Pillar);
            CreateRockCylinder(parent, label + "_R", rightPos, radius, ry * 2.4f, blackMat, EchoSurfaceType.Pillar);
        }

        private void PlaceFullPillar(Transform parent, int ringIdx, float normalizedOffset, float radius, Material blackMat, string label)
        {
            Vector3 c = _splinePoints[ringIdx];
            GetFrame(ringIdx, out Vector3 right, out _);
            float rx = _splineRadiiX[ringIdx];
            float ry = _splineRadiiY[ringIdx];
            Vector3 pos = c + right * (rx * normalizedOffset);
            CreateRockCylinder(parent, label, pos, radius, ry * 2.5f, blackMat, EchoSurfaceType.Pillar);
        }

        private void CreateRockCylinder(Transform parent, string name, Vector3 pos, float radius, float height, Material blackMat, EchoSurfaceType type)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);

            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = blackMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;

            var target = go.AddComponent<EchoTarget>();
            target.surfaceType = type;
            target.dotBrightness = type == EchoSurfaceType.Pillar ? 1.15f : 1.0f;
            target.dotSizeScale = 1.08f;
        }

        private void CreateRockSphere(string name, Vector3 pos, float radius, Material blackMat, EchoSurfaceType type)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * (radius * 2f);

            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = blackMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;

            var target = go.AddComponent<EchoTarget>();
            target.surfaceType = type;
            target.dotBrightness = 1.0f;
        }

        private Mesh BuildJaggedConeMesh(int sides, float radius, float height, System.Random rng)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();

            // Two-tier jagged stalactite cone for organic sonar silhouettes
            verts.Add(new Vector3(0f, height, 0f)); // Tip (0)

            int midStart = 1;
            for (int i = 0; i < sides; i++)
            {
                float a = (i / (float)sides) * Mathf.PI * 2f;
                float r = radius * Mathf.Lerp(0.42f, 0.58f, (float)rng.NextDouble());
                verts.Add(new Vector3(Mathf.Cos(a) * r, height * 0.5f, Mathf.Sin(a) * r));
            }

            int baseStart = midStart + sides;
            for (int i = 0; i < sides; i++)
            {
                float a = (i / (float)sides) * Mathf.PI * 2f;
                float r = radius * Mathf.Lerp(0.85f, 1.15f, (float)rng.NextDouble());
                verts.Add(new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r));
            }

            int baseCenter = baseStart + sides;
            verts.Add(Vector3.zero);

            for (int i = 0; i < sides; i++)
            {
                int iNext = (i + 1) % sides;
                // Upper tier
                tris.Add(0);
                tris.Add(midStart + iNext);
                tris.Add(midStart + i);
                // Lower tier
                tris.Add(midStart + i);
                tris.Add(midStart + iNext);
                tris.Add(baseStart + iNext);
                tris.Add(midStart + i);
                tris.Add(baseStart + iNext);
                tris.Add(baseStart + i);
                // Cap
                tris.Add(baseCenter);
                tris.Add(baseStart + i);
                tris.Add(baseStart + iNext);
            }

            var mesh = new Mesh { name = "JaggedStalactite" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private void BuildMothsAndExit(Material blackMat, Material waveRingMat)
        {
            // 5 Echo Moths placed gracefully along the cave chambers
            (int ring, Vector3 offset)[] mothPlacements =
            {
                (18, new Vector3(0.0f, 0.8f, 0.0f)),
                (36, new Vector3(2.8f, 1.6f, 0.0f)),
                (52, new Vector3(-2.6f, 0.5f, 0.0f)),
                (75, new Vector3(1.5f, -0.4f, 0.0f)),
                (94, new Vector3(0.0f, 2.0f, 0.0f)),
            };

            for (int i = 0; i < mothPlacements.Length; i++)
            {
                var p = mothPlacements[i];
                GetFrame(p.ring, out Vector3 right, out Vector3 up);
                Vector3 pos = _splinePoints[p.ring] + right * p.offset.x + up * p.offset.y;

                var mothGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                mothGo.name = $"EchoMoth_{i + 1}";
                mothGo.transform.SetParent(transform, false);
                mothGo.transform.position = pos;
                mothGo.transform.localScale = Vector3.one * 0.72f;

                var mr = mothGo.GetComponent<MeshRenderer>();
                mr.sharedMaterial = blackMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;

                var col = mothGo.GetComponent<SphereCollider>();
                col.isTrigger = false;

                var echo = mothGo.AddComponent<EchoTarget>();
                echo.surfaceType = EchoSurfaceType.Moth;
                echo.dotBrightness = 2.0f;
                echo.dotSizeScale = 1.6f;

                var moth = mothGo.AddComponent<MothTarget>();
                moth.Initialize(pos, waveRingMat, i * 1.13f);
                Moths.Add(moth);
            }

            // Exit Sanctum Beacon
            ExitPosition = _splinePoints[104] + Vector3.up * 0.4f;
            var exitGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            exitGo.name = "ExitBeacon";
            exitGo.transform.SetParent(transform, false);
            exitGo.transform.position = ExitPosition;
            exitGo.transform.localScale = Vector3.one * 2.8f;

            var exitMr = exitGo.GetComponent<MeshRenderer>();
            exitMr.sharedMaterial = blackMat;
            exitMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            exitMr.receiveShadows = false;

            var exitEcho = exitGo.AddComponent<EchoTarget>();
            exitEcho.surfaceType = EchoSurfaceType.ExitBeacon;
            exitEcho.dotBrightness = 2.1f;
            exitEcho.dotSizeScale = 1.75f;

            var beacon = exitGo.AddComponent<ExitBeacon>();
            beacon.Initialize(waveRingMat);
        }
    }
}
