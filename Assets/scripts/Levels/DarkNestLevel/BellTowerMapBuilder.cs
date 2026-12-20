using System.Collections.Generic;
using UnityEngine;
using Yanki.Core;

namespace Yanki.Levels.DarkNestLevel
{
    public class BellChainSeal
    {
        public string label;
        public Vector3 position;
        public GameObject root;
        public bool isBroken;
    }

    /// <summary>
    /// Builds Chapter 3: The Bell Tower ("Çan Kulesi").
    /// A tall pitch-black gothic tower where the player climbs spiral ramps and narrow stone bridges
    /// from floor 0 (y = 0m) up to the belfry summit (y = 22.5m), breaks 3 chain seals,
    /// and escapes to the surface while the giant overhead bell periodically tolls and reveals the tower.
    /// Placed at an isolated world offset so it never overlaps with Forest or Castle.
    /// </summary>
    public class BellTowerMapBuilder : MonoBehaviour
    {
        public static readonly Vector3 TowerOrigin = new Vector3(-320f, 0f, 0f);

        public Vector3 PlayerSpawnPosition { get; private set; }
        public float PlayerSpawnYaw { get; private set; }
        public Vector3 BellPosition { get; private set; }
        public Vector3 OwlHomePosition { get; private set; }
        public Vector3 ExitPosition { get; private set; }
        public LevelExitZone ExitZone { get; private set; }
        public Bounds TowerInteriorBounds { get; private set; }
        public List<BellChainSeal> Seals { get; private set; } = new List<BellChainSeal>();
        public List<Vector3> OwlPatrolWaypoints { get; private set; } = new List<Vector3>();

        private const float TowerRadius = 15.5f;
        private const float TowerHeight = 32f;

        public void Build(Material blackMat, Material waveRingMat)
        {
            ClearExisting();

            Vector3 o = TowerOrigin;
            TowerInteriorBounds = new Bounds(
                o + new Vector3(0f, 13f, 0f),
                new Vector3(24f, 24f, 24f)
            );

            BuildTowerShell(o, blackMat);
            BuildFloorTiersAndRamps(o, blackMat);
            BuildClockworkGearsAndBridges(o, blackMat);
            BuildGiantBell(o, blackMat);
            BuildChainSeals(o, blackMat);
            BuildSummitExit(o, blackMat, waveRingMat);
            BuildPatrolWaypoints(o);

            PlayerSpawnPosition = o + new Vector3(0f, 0.1f, -11.5f);
            PlayerSpawnYaw = 0f;
        }

        private void ClearExisting()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i).gameObject;
                if (Application.isPlaying) Destroy(child);
                else DestroyImmediate(child);
            }
            Seals.Clear();
            OwlPatrolWaypoints.Clear();
        }

        public void ResetTower()
        {
            for (int i = 0; i < Seals.Count; i++)
            {
                Seals[i].isBroken = false;
                if (Seals[i].root != null)
                    Seals[i].root.SetActive(true);
            }
            ExitZone?.SetUnlocked(false);
        }

        private void BuildTowerShell(Vector3 o, Material blackMat)
        {
            var shell = new GameObject("TowerShell");
            shell.transform.SetParent(transform, false);

            // Base floor & high belfry ceiling
            CreateCylinder(shell.transform, "TowerBaseFloor", o + new Vector3(0f, -0.5f, 0f), TowerRadius + 1.5f, 1f, blackMat, EchoSurfaceType.Environment, 0.95f);
            CreateCylinder(shell.transform, "TowerCeiling", o + new Vector3(0f, TowerHeight + 0.5f, 0f), TowerRadius + 1.5f, 1f, blackMat, EchoSurfaceType.Environment, 0.95f);

            // 16-sided circular stone tower wall segments + interior gothic ribs
            int segs = 16;
            for (int i = 0; i < segs; i++)
            {
                float ang = (i / (float)segs) * Mathf.PI * 2f;
                Vector3 wp = o + new Vector3(Mathf.Cos(ang) * TowerRadius, TowerHeight * 0.5f, Mathf.Sin(ang) * TowerRadius);
                var wall = CreateBox(shell.transform, $"TowerWall_{i}", wp, new Vector3(6.6f, TowerHeight, 1.4f), blackMat, EchoSurfaceType.Environment, 1.0f);
                wall.transform.rotation = Quaternion.Euler(0f, -ang * Mathf.Rad2Deg + 90f, 0f);

                if (i % 2 == 0)
                {
                    Vector3 ribPos = o + new Vector3(Mathf.Cos(ang) * (TowerRadius - 0.9f), TowerHeight * 0.5f, Mathf.Sin(ang) * (TowerRadius - 0.9f));
                    CreateCylinder(shell.transform, $"WallRib_{i}", ribPos, 0.58f, TowerHeight, blackMat, EchoSurfaceType.Environment, 1.15f);
                }
            }
        }

        private void BuildFloorTiersAndRamps(Vector3 o, Material blackMat)
        {
            var tiers = new GameObject("TowerTiers");
            tiers.transform.SetParent(transform, false);

            // Outer ring balconies at y = 7.5m (Floor 1), y = 15.0m (Floor 2), y = 22.5m (Floor 3 Summit)
            // Built as wide walkable arc decks along the perimeter, leaving a dramatic central chasm!
            float[] floorYs = { 7.5f, 15.0f, 22.5f };
            for (int f = 0; f < floorYs.Length; f++)
            {
                float fy = floorYs[f];
                int segs = 16;
                for (int s = 0; s < segs; s++)
                {
                    // Leave a 45-degree landing opening for the ramp arriving from below (>= 2.75m headroom everywhere)
                    if (f == 0 && (s == 1 || s == 2)) continue;    // Ramp 0->1 arrives at 58° onto Deck_3 (67.5°)
                    if (f == 1 && (s == 8 || s == 9)) continue;    // Ramp 1->2 arrives at 228° onto Deck_10 (225°)
                    if (f == 2 && (s == 15 || s == 0)) continue;   // Ramp 2->3 arrives at 28° onto Deck_1 (22.5°)

                    float ang = (s / (float)segs) * Mathf.PI * 2f;
                    float midR = 11.4f;
                    Vector3 pos = o + new Vector3(Mathf.Cos(ang) * midR, fy - 0.25f, Mathf.Sin(ang) * midR);
                    var deck = CreateBox(tiers.transform, $"Floor{f + 1}_Deck_{s}", pos, new Vector3(5.4f, 0.5f, 5.8f), blackMat, EchoSurfaceType.Nest, 1.12f);
                    deck.transform.rotation = Quaternion.Euler(0f, -ang * Mathf.Rad2Deg + 90f, 0f);
                }
            }

            // Three wide, gentle spiral ramps connecting Floor 0 -> 1 -> 2 -> 3
            BuildSpiralRamp(tiers.transform, "Ramp_0_to_1", o, 0f, 7.5f, 11.4f, -75f, 58f, blackMat);
            BuildSpiralRamp(tiers.transform, "Ramp_1_to_2", o, 7.5f, 15.0f, 11.4f, 95f, 228f, blackMat);
            BuildSpiralRamp(tiers.transform, "Ramp_2_to_3", o, 15.0f, 22.5f, 11.4f, 255f, 388f, blackMat);
        }

        private void BuildSpiralRamp(Transform parent, string name, Vector3 o, float startY, float endY, float radius, float startDeg, float endDeg, Material blackMat)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);

            int steps = 14;
            for (int i = 0; i < steps; i++)
            {
                float u0 = i / (float)steps;
                float u1 = (i + 1) / (float)steps;
                float uMid = (u0 + u1) * 0.5f;

                float ang0 = Mathf.Lerp(startDeg, endDeg, u0) * Mathf.Deg2Rad;
                float ang1 = Mathf.Lerp(startDeg, endDeg, u1) * Mathf.Deg2Rad;
                float angMid = (ang0 + ang1) * 0.5f;

                Vector3 p0 = new Vector3(Mathf.Cos(ang0) * radius, Mathf.Lerp(startY, endY, u0), Mathf.Sin(ang0) * radius);
                Vector3 p1 = new Vector3(Mathf.Cos(ang1) * radius, Mathf.Lerp(startY, endY, u1), Mathf.Sin(ang1) * radius);
                Vector3 delta = p1 - p0;
                float segLen = delta.magnitude * 1.16f;

                Vector3 mid = o + (p0 + p1) * 0.5f - Vector3.up * 0.22f;
                var seg = CreateBox(root.transform, $"Seg_{i}", mid, new Vector3(4.2f, 0.44f, segLen), blackMat, EchoSurfaceType.Nest, 1.18f);
                seg.transform.rotation = Quaternion.LookRotation(delta.normalized, Vector3.up);

                // Inner edge stone curb/post every 2 segments so player feels the chasm dropoff
                if (i % 2 == 0)
                {
                    Vector3 innerPos = o + new Vector3(Mathf.Cos(angMid) * (radius - 1.95f), Mathf.Lerp(startY, endY, uMid) + 0.48f, Mathf.Sin(angMid) * (radius - 1.95f));
                    CreateBox(root.transform, $"Post_{i}", innerPos, new Vector3(0.24f, 0.96f, 0.24f), blackMat, EchoSurfaceType.Nest, 1.25f);
                }
            }
        }

        private void BuildClockworkGearsAndBridges(Vector3 o, Material blackMat)
        {
            var cw = new GameObject("ClockworkAndBridges");
            cw.transform.SetParent(transform, false);

            // Floor 1 cross-bridge (y = 7.5m, running West-East across the chasm)
            CreateBox(cw.transform, "Bridge_Floor1_WE", o + new Vector3(0f, 7.25f, 0f), new Vector3(19.6f, 0.5f, 3.2f), blackMat, EchoSurfaceType.Nest, 1.24f);
            CreateBridgeSideRails(cw.transform, "Bridge1Rails", o + new Vector3(0f, 7.5f, 0f), 19.6f, 3.2f, true, blackMat);

            // Floor 2 cross-bridge (y = 15.0m, running North-South across the chasm)
            CreateBox(cw.transform, "Bridge_Floor2_NS", o + new Vector3(0f, 14.75f, 0f), new Vector3(3.2f, 0.5f, 19.6f), blackMat, EchoSurfaceType.Nest, 1.24f);
            CreateBridgeSideRails(cw.transform, "Bridge2Rails", o + new Vector3(0f, 15.0f, 0f), 19.6f, 3.2f, false, blackMat);

            // Giant silhouette cogwheels mounted on the tower walls for unmistakable clockwork identity
            CreateCogwheel(cw.transform, "WallCog_W1", o + new Vector3(-13.8f, 11.0f, 0f), Quaternion.Euler(0f, 0f, 90f), 3.6f, blackMat);
            CreateCogwheel(cw.transform, "WallCog_E1", o + new Vector3(13.8f, 18.5f, 0f), Quaternion.Euler(0f, 0f, 90f), 4.0f, blackMat);
            CreateCogwheel(cw.transform, "WallCog_N1", o + new Vector3(0f, 13.5f, 13.8f), Quaternion.Euler(90f, 0f, 0f), 3.8f, blackMat);
        }

        private static void CreateBridgeSideRails(Transform parent, string name, Vector3 center, float length, float width, bool alongX, Material mat)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float off = side * (width * 0.5f - 0.14f);
                for (float p = -length * 0.42f; p <= length * 0.42f; p += 3.2f)
                {
                    Vector3 pos = alongX
                        ? center + new Vector3(p, 0.48f, off)
                        : center + new Vector3(off, 0.48f, p);
                    CreateBox(parent, $"{name}_{side}_{p:F0}", pos, new Vector3(0.20f, 0.96f, 0.20f), mat, EchoSurfaceType.Nest, 1.28f);
                }
            }
        }

        private static void CreateCogwheel(Transform parent, string name, Vector3 pos, Quaternion rot, float radius, Material mat)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = rot;

            var wheel = CreateCylinder(root.transform, "Wheel", pos, radius, 0.45f, mat, EchoSurfaceType.Environment, 1.16f);
            wheel.transform.rotation = rot;

            for (int t = 0; t < 10; t++)
            {
                float ang = (t / 10f) * Mathf.PI * 2f;
                Vector3 localTooth = new Vector3(Mathf.Cos(ang) * (radius + 0.35f), 0f, Mathf.Sin(ang) * (radius + 0.35f));
                var tooth = CreateBox(root.transform, $"Tooth_{t}", pos + rot * localTooth, new Vector3(0.7f, 0.45f, 0.7f), mat, EchoSurfaceType.Environment, 1.22f);
                tooth.transform.rotation = rot * Quaternion.Euler(0f, -ang * Mathf.Rad2Deg, 0f);
            }
        }

        private void BuildGiantBell(Vector3 o, Material blackMat)
        {
            BellPosition = o + new Vector3(0f, 24.5f, 0f);
            OwlHomePosition = o + new Vector3(0f, 18.5f, 6.5f);

            var bellRoot = new GameObject("GiantOverheadBell");
            bellRoot.transform.SetParent(transform, false);

            // Massive timber/iron crossbeam at y = 29m suspending the bell over the tower core
            CreateBox(bellRoot.transform, "BellBeam", o + new Vector3(0f, 29.2f, 0f), new Vector3(28f, 1.2f, 1.4f), blackMat, EchoSurfaceType.Environment, 1.18f);
            CreateCylinder(bellRoot.transform, "BellChain", o + new Vector3(0f, 27.2f, 0f), 0.28f, 4.0f, blackMat, EchoSurfaceType.Nest, 1.26f);

            // Bell dome & flared skirt
            CreateCylinder(bellRoot.transform, "BellCrown", BellPosition + Vector3.up * 1.1f, 1.6f, 2.2f, blackMat, EchoSurfaceType.Nest, 1.35f);
            CreateCylinder(bellRoot.transform, "BellSkirt", BellPosition - Vector3.up * 0.5f, 2.6f, 1.4f, blackMat, EchoSurfaceType.Nest, 1.42f);
            CreateSphere(bellRoot.transform, "BellClapper", BellPosition - Vector3.up * 1.5f, 0.65f, blackMat, EchoSurfaceType.Treasure, 1.55f);
        }

        private void BuildChainSeals(Vector3 o, Material blackMat)
        {
            var sealsRoot = new GameObject("ChainSeals");
            sealsRoot.transform.SetParent(transform, false);

            (string label, Vector3 localPos)[] sealDefs =
            {
                ("1. Kat Mührü", new Vector3(0f, 7.5f, 0f)),          // Center of Floor 1 Bridge
                ("2. Kat Mührü", new Vector3(0f, 15.0f, 0f)),         // Center of Floor 2 Bridge
                ("Zirve Mührü",  new Vector3(-11.4f, 22.5f, 0f)),     // Floor 3 West Belfry Balcony
            };

            for (int i = 0; i < sealDefs.Length; i++)
            {
                var def = sealDefs[i];
                Vector3 pos = o + def.localPos;

                var root = new GameObject($"ChainSeal_{i + 1}");
                root.transform.SetParent(sealsRoot.transform, false);
                root.transform.position = pos;

                CreateCylinder(root.transform, "SealPedestal", pos + Vector3.up * 0.55f, 0.68f, 1.1f, blackMat, EchoSurfaceType.Nest, 1.28f);
                var core = CreateSphere(root.transform, "SealCrystal", pos + Vector3.up * 1.6f, 0.48f, blackMat, EchoSurfaceType.Treasure, 2.0f);
                core.GetComponent<EchoTarget>().dotSizeScale = 1.45f;

                // Crossed chain links around the seal crystal
                var c1 = CreateBox(root.transform, "ChainRing1", pos + Vector3.up * 1.6f, new Vector3(1.25f, 0.14f, 0.14f), blackMat, EchoSurfaceType.Treasure, 1.7f);
                c1.transform.localRotation = Quaternion.Euler(0f, 35f, 35f);
                var c2 = CreateBox(root.transform, "ChainRing2", pos + Vector3.up * 1.6f, new Vector3(1.25f, 0.14f, 0.14f), blackMat, EchoSurfaceType.Treasure, 1.7f);
                c2.transform.localRotation = Quaternion.Euler(0f, -35f, -35f);

                Seals.Add(new BellChainSeal
                {
                    label = def.label,
                    position = pos + Vector3.up * 1.1f,
                    root = root,
                    isBroken = false
                });
            }
        }

        private void BuildSummitExit(Vector3 o, Material blackMat, Material waveRingMat)
        {
            ExitPosition = o + new Vector3(0f, 22.5f, 11.4f);
            var gateRoot = new GameObject("TowerSummitExit");
            gateRoot.transform.SetParent(transform, false);

            CreateCylinder(gateRoot.transform, "SummitPillar_L", ExitPosition + new Vector3(-2.6f, 2.5f, 0f), 0.65f, 5.0f, blackMat, EchoSurfaceType.ExitGate, 1.35f);
            CreateCylinder(gateRoot.transform, "SummitPillar_R", ExitPosition + new Vector3(2.6f, 2.5f, 0f), 0.65f, 5.0f, blackMat, EchoSurfaceType.ExitGate, 1.35f);
            CreateBox(gateRoot.transform, "SummitLintel", ExitPosition + new Vector3(0f, 5.2f, 0f), new Vector3(6.4f, 1.0f, 1.2f), blackMat, EchoSurfaceType.ExitGate, 1.4f);

            var exitMarker = new GameObject("SummitExitZone");
            exitMarker.transform.SetParent(gateRoot.transform, false);
            exitMarker.transform.position = ExitPosition + Vector3.up * 0.05f;
            var echo = exitMarker.AddComponent<EchoTarget>();
            echo.surfaceType = EchoSurfaceType.ExitGate;
            echo.dotBrightness = 2.1f;

            ExitZone = exitMarker.AddComponent<LevelExitZone>();
            ExitZone.Initialize(waveRingMat);
            ExitZone.SetUnlocked(false);
        }

        private void BuildPatrolWaypoints(Vector3 o)
        {
            OwlPatrolWaypoints.Add(o + new Vector3(0f, 18.5f, 6.5f));
            OwlPatrolWaypoints.Add(o + new Vector3(8.5f, 11.0f, 0f));
            OwlPatrolWaypoints.Add(o + new Vector3(0f, 11.5f, -8.5f));
            OwlPatrolWaypoints.Add(o + new Vector3(-8.5f, 18.5f, 0f));
            OwlPatrolWaypoints.Add(o + new Vector3(0f, 24.5f, 8.0f));
            OwlPatrolWaypoints.Add(o + new Vector3(-8.5f, 25.0f, 0f));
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
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;

            var echo = go.AddComponent<EchoTarget>();
            echo.surfaceType = type;
            echo.dotBrightness = brightness;
        }
    }
}
