using System.Collections.Generic;
using UnityEngine;
using Yanki.Core;

namespace Yanki.Levels.DarkNestLevel
{
    /// <summary>
    /// Builds the single pitch-black playable level:
    /// entry/escape gate -> dark pillar hall -> raised giant owl nest with 5 valuable treasures.
    /// </summary>
    public class DarkNestMapBuilder : MonoBehaviour
    {
        public Vector3 PlayerSpawnPosition { get; private set; }
        public float PlayerSpawnYaw { get; private set; }
        public Vector3 NestCenter { get; private set; }
        public Vector3 OwlHomePosition { get; private set; }
        public Vector3 ExitPosition { get; private set; }
        public LevelExitZone ExitZone { get; private set; }
        public List<NestTreasure> Treasures { get; private set; } = new List<NestTreasure>();
        public List<Vector3> OwlPatrolWaypoints { get; private set; } = new List<Vector3>();

        public void Build(Material blackMat, Material waveRingMat)
        {
            ClearExisting();

            // Single level arena bounds: X in [-24, 24], Z in [-24, 26], height 13m
            BuildArenaShell(blackMat);
            BuildEntryGate(blackMat, waveRingMat);
            BuildDarkHallObstacles(blackMat);
            BuildOwlNest(blackMat, waveRingMat);
            BuildPatrolWaypoints();

            PlayerSpawnPosition = new Vector3(0f, 0.05f, -19.5f);
            PlayerSpawnYaw = 0f; // Looking straight north (+Z) toward the pillar hall & owl nest
        }

        private void ClearExisting()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i).gameObject;
                if (Application.isPlaying) Destroy(child);
                else DestroyImmediate(child);
            }
            Treasures.Clear();
            OwlPatrolWaypoints.Clear();
        }

        private void BuildArenaShell(Material blackMat)
        {
            var shell = new GameObject("ArenaShell");
            shell.transform.SetParent(transform, false);

            // Floor & Ceiling
            CreateBox(shell.transform, "Floor", new Vector3(0f, -0.5f, 1f), new Vector3(52f, 1f, 54f), blackMat, EchoSurfaceType.Environment);
            CreateBox(shell.transform, "Ceiling", new Vector3(0f, 13.5f, 1f), new Vector3(52f, 1f, 54f), blackMat, EchoSurfaceType.Environment);

            // Perimeter walls
            CreateBox(shell.transform, "Wall_North", new Vector3(0f, 6.5f, 26.5f), new Vector3(52f, 14f, 1.5f), blackMat, EchoSurfaceType.Environment);
            CreateBox(shell.transform, "Wall_South", new Vector3(0f, 6.5f, -24.5f), new Vector3(52f, 14f, 1.5f), blackMat, EchoSurfaceType.Environment);
            CreateBox(shell.transform, "Wall_West", new Vector3(-24.5f, 6.5f, 1f), new Vector3(1.5f, 14f, 54f), blackMat, EchoSurfaceType.Environment);
            CreateBox(shell.transform, "Wall_East", new Vector3(24.5f, 6.5f, 1f), new Vector3(1.5f, 14f, 54f), blackMat, EchoSurfaceType.Environment);

            // Hanging ceiling ribs & stalactites for vertical depth perception
            for (int i = -16; i <= 16; i += 8)
            {
                CreateBox(shell.transform, $"CeilingBeam_{i}", new Vector3(0f, 12.2f, i), new Vector3(49f, 1.4f, 1.6f), blackMat, EchoSurfaceType.Environment);
            }
        }

        private void BuildEntryGate(Material blackMat, Material waveRingMat)
        {
            ExitPosition = new Vector3(0f, 0f, -22.2f);
            var gateRoot = new GameObject("EntryEscapeGate");
            gateRoot.transform.SetParent(transform, false);
            gateRoot.transform.position = ExitPosition;

            // Stone arch frame
            CreateCylinder(gateRoot.transform, "GatePillar_L", ExitPosition + new Vector3(-2.6f, 3.0f, 0f), 0.7f, 6.0f, blackMat, EchoSurfaceType.Environment);
            CreateCylinder(gateRoot.transform, "GatePillar_R", ExitPosition + new Vector3(2.6f, 3.0f, 0f), 0.7f, 6.0f, blackMat, EchoSurfaceType.Environment);
            CreateBox(gateRoot.transform, "GateLintel", ExitPosition + new Vector3(0f, 6.0f, 0f), new Vector3(6.8f, 1.1f, 1.3f), blackMat, EchoSurfaceType.Environment);

            var exitMarker = new GameObject("ExitZone");
            exitMarker.transform.SetParent(gateRoot.transform, false);
            exitMarker.transform.position = ExitPosition + Vector3.up * 0.6f;
            var echo = exitMarker.AddComponent<EchoTarget>();
            echo.surfaceType = EchoSurfaceType.ExitGate;
            echo.dotBrightness = 1.9f;
            ExitZone = exitMarker.AddComponent<LevelExitZone>();
            ExitZone.Initialize(waveRingMat);
            ExitZone.SetUnlocked(false);
        }

        private void BuildDarkHallObstacles(Material blackMat)
        {
            var obs = new GameObject("DarkHallObstacles");
            obs.transform.SetParent(transform, false);

            // Tall pillars creating tense peek-a-boo sightlines with the owl
            Vector3[] pillars =
            {
                new Vector3(-7.5f, 0f, -12f),
                new Vector3(7.5f, 0f, -12f),
                new Vector3(-13.5f, 0f, -4f),
                new Vector3(0f, 0f, -4.5f),
                new Vector3(13.5f, 0f, -4f),
                new Vector3(-9.5f, 0f, 4.5f),
                new Vector3(9.5f, 0f, 4.5f),
                new Vector3(-16.5f, 0f, 12f),
                new Vector3(16.5f, 0f, 12f),
            };
            for (int i = 0; i < pillars.Length; i++)
            {
                float r = (i == 3) ? 1.85f : 1.35f;
                CreateCylinder(obs.transform, $"HallPillar_{i}", pillars[i] + Vector3.up * 6.5f, r, 13f, blackMat, EchoSurfaceType.Environment, 1.12f);
            }

            // Low cover rocks / ruined wall segments for stealth ducking
            CreateBox(obs.transform, "CoverWall_SW", new Vector3(-5.5f, 1.25f, -7.8f), new Vector3(4.2f, 2.5f, 0.9f), blackMat, EchoSurfaceType.Environment);
            CreateBox(obs.transform, "CoverWall_SE", new Vector3(6.0f, 1.25f, -7.5f), new Vector3(4.2f, 2.5f, 0.9f), blackMat, EchoSurfaceType.Environment);
            CreateBox(obs.transform, "CoverWall_MW", new Vector3(-6.2f, 1.1f, 0.2f), new Vector3(3.6f, 2.2f, 1.0f), blackMat, EchoSurfaceType.Environment);
            CreateBox(obs.transform, "CoverWall_ME", new Vector3(6.2f, 1.1f, 0.2f), new Vector3(3.6f, 2.2f, 1.0f), blackMat, EchoSurfaceType.Environment);

            // Side boulders for organic cave feel
            CreateSphere(obs.transform, "Boulder_1", new Vector3(-18.5f, 1.4f, -11f), 2.4f, blackMat, EchoSurfaceType.Environment);
            CreateSphere(obs.transform, "Boulder_2", new Vector3(18.5f, 1.2f, -9f), 2.1f, blackMat, EchoSurfaceType.Environment);
            CreateSphere(obs.transform, "Boulder_3", new Vector3(-18f, 1.6f, 2.5f), 2.6f, blackMat, EchoSurfaceType.Environment);
            CreateSphere(obs.transform, "Boulder_4", new Vector3(18.8f, 1.5f, 3.8f), 2.4f, blackMat, EchoSurfaceType.Environment);
        }

        private void BuildOwlNest(Material blackMat, Material waveRingMat)
        {
            NestCenter = new Vector3(0f, 0.65f, 16.5f);
            OwlHomePosition = NestCenter + Vector3.up * 2.2f;

            var nestRoot = new GameObject("OwlNest");
            nestRoot.transform.SetParent(transform, false);

            // Low raised nest floor platform (y = 0..0.65) so entering from any side feels effortless
            CreateCylinder(nestRoot.transform, "NestBasePlatform", new Vector3(0f, 0.325f, 16.5f), 7.8f, 0.65f, blackMat, EchoSurfaceType.Nest, 1.15f);

            // Wide, gentle walkable South front ramp flush with floor (y=0) and platform (y=0.65)
            var southRamp = CreateBox(nestRoot.transform, "NestRamp_South", new Vector3(0f, 0.22f, 7.65f), new Vector3(7.4f, 0.36f, 4.9f), blackMat, EchoSurfaceType.Nest, 1.15f);
            southRamp.transform.localRotation = Quaternion.Euler(-9.5f, 0f, 0f);

            // West & East flank ramps so the player can sneak in or escape from 3 directions
            var westRamp = CreateBox(nestRoot.transform, "NestRamp_West", new Vector3(-8.85f, 0.22f, 16.5f), new Vector3(4.9f, 0.36f, 5.2f), blackMat, EchoSurfaceType.Nest, 1.12f);
            westRamp.transform.localRotation = Quaternion.Euler(0f, 0f, 9.5f);

            var eastRamp = CreateBox(nestRoot.transform, "NestRamp_East", new Vector3(8.85f, 0.22f, 16.5f), new Vector3(4.9f, 0.36f, 5.2f), blackMat, EchoSurfaceType.Nest, 1.12f);
            eastRamp.transform.localRotation = Quaternion.Euler(0f, 0f, -9.5f);

            // Woven twig rim segments around the nest with wide, clear openings at South (front), West, and East
            int twigSegments = 24;
            for (int i = 0; i < twigSegments; i++)
            {
                float deg = (i / (float)twigSegments) * 360f;
                // South main entrance opening (225°..315° -> ~10m wide)
                if (deg >= 225f && deg <= 315f) continue;
                // West flank entrance opening (158°..202° -> ~5.5m wide)
                if (deg >= 158f && deg <= 202f) continue;
                // East flank entrance opening (338°..360° and 0°..22° -> ~5.5m wide)
                if (deg >= 338f || deg <= 22f) continue;

                float angle = deg * Mathf.Deg2Rad;
                Vector3 rimPos = NestCenter + new Vector3(Mathf.Cos(angle) * 7.5f, 0.55f, Mathf.Sin(angle) * 7.5f);
                var twig = CreateBox(nestRoot.transform, $"NestTwig_{i}", rimPos, new Vector3(2.15f, 0.92f + (i % 2) * 0.26f, 0.85f), blackMat, EchoSurfaceType.Nest, 1.25f);
                // Strictly tangent to the nest circle so twigs never block any opening
                twig.transform.rotation = Quaternion.Euler(0f, -deg + 90f, 0f);
            }

            // Two dramatic backdrop monoliths flanking the owl's roost
            CreateCylinder(nestRoot.transform, "NestRoostPillar_L", new Vector3(-6.2f, 6.5f, 22.8f), 1.45f, 13f, blackMat, EchoSurfaceType.Environment);
            CreateCylinder(nestRoot.transform, "NestRoostPillar_R", new Vector3(6.2f, 6.5f, 22.8f), 1.45f, 13f, blackMat, EchoSurfaceType.Environment);

            // 5 Valuable Treasures placed inside the owl's nest (y = 1.0 above nest top)
            (string name, Vector3 offset, PrimitiveType shape, Vector3 scale)[] items =
            {
                ("Altın Kadeh", new Vector3(0.0f, 0.95f, 0.5f), PrimitiveType.Cylinder, new Vector3(0.45f, 0.48f, 0.45f)),
                ("Parlak Taç", new Vector3(-3.3f, 0.95f, 1.8f), PrimitiveType.Cylinder, new Vector3(0.62f, 0.24f, 0.62f)),
                ("Zümrüt Yüzük", new Vector3(3.4f, 0.95f, 1.6f), PrimitiveType.Sphere, new Vector3(0.55f, 0.55f, 0.55f)),
                ("Antik Tılsım", new Vector3(-2.4f, 0.95f, -2.5f), PrimitiveType.Cube, new Vector3(0.52f, 0.62f, 0.26f)),
                ("Gümüş Kutu", new Vector3(2.6f, 0.95f, -2.3f), PrimitiveType.Cube, new Vector3(0.72f, 0.46f, 0.52f)),
            };

            for (int i = 0; i < items.Length; i++)
            {
                var def = items[i];
                var go = GameObject.CreatePrimitive(def.shape);
                go.name = $"Treasure_{i + 1}_{def.name}";
                go.transform.SetParent(nestRoot.transform, false);
                Vector3 pos = NestCenter + def.offset;
                go.transform.position = pos;
                go.transform.localScale = def.scale;

                var mr = go.GetComponent<MeshRenderer>();
                mr.sharedMaterial = blackMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;

                var col = go.GetComponent<Collider>();
                if (col != null) col.isTrigger = false;

                var echo = go.AddComponent<EchoTarget>();
                echo.surfaceType = EchoSurfaceType.Treasure;
                echo.dotBrightness = 2.1f;
                echo.dotSizeScale = 1.45f;

                var tr = go.AddComponent<NestTreasure>();
                tr.Initialize(def.name, pos, waveRingMat, i * 1.15f);
                Treasures.Add(tr);
            }
        }

        private void BuildPatrolWaypoints()
        {
            OwlPatrolWaypoints.Add(new Vector3(0f, 3.6f, 16.5f));
            OwlPatrolWaypoints.Add(new Vector3(-9f, 4.0f, 9f));
            OwlPatrolWaypoints.Add(new Vector3(-11f, 3.4f, -3f));
            OwlPatrolWaypoints.Add(new Vector3(0f, 3.8f, -9f));
            OwlPatrolWaypoints.Add(new Vector3(11f, 3.5f, -2f));
            OwlPatrolWaypoints.Add(new Vector3(9f, 4.1f, 10f));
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

            // Replace Unity's default CapsuleCollider (which turns wide flat cylinders into huge domes!)
            // with an exact convex MeshCollider matching the visual cylinder mesh.
            var cap = go.GetComponent<CapsuleCollider>();
            if (cap != null)
            {
                if (Application.isPlaying) Object.Destroy(cap);
                else Object.DestroyImmediate(cap);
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
