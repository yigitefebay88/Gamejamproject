using System.Collections.Generic;
using UnityEngine;
using Yanki.Core;

namespace Yanki.Levels.DarkNestLevel
{
    /// <summary>
    /// Builds Chapter 4: The Midnight Ocean & Underwater Submarine Escape.
    /// - Behind spawn (-Z): visual silhouette of Prince Owl's Castle towering atop the sea cliff.
    /// - Entrance parkour (z = -40 to -4): broken docks & sea-stacks leading to a plunge into the ocean.
    /// - Underwater chase corridor (z = 0 to 92, depth y = -12 to -1): rocks, sunken ship ribs, arches,
    ///   and moored sea mines to dodge while a giant whale pursues the player.
    /// - Finale: detailed yellow-steel Escape Submarine with spinning propeller & floodlights.
    /// </summary>
    public class OceanLevelMapBuilder : MonoBehaviour
    {
        public static readonly Vector3 OceanOrigin = new Vector3(0f, 0f, 360f);

        public Vector3 PlayerSpawnPosition { get; private set; }
        public float PlayerSpawnYaw { get; private set; }
        private const float DiveEntrySidePad = 2.0f;
        private const float WhaleSpawnPad = 3.0f; // body radius + bounds padding used by WhaleEnemy.ClampToArena
        private const float WhaleLeadDistance = 14.0f;
        public Vector3 SubmarinePosition { get; private set; }
        public float ParkourEndZ { get; private set; }
        public Bounds OceanArenaBounds { get; private set; }
        public Vector3 DiveZoneCenter { get; private set; }
        public float DiveZoneRadius { get; private set; }

        private Material _woodMat;
        private Material _darkWoodMat;
        private Material _rockMat;
        private Material _darkRockMat;
        private Material _castleStoneMat;
        private Material _castleWindowMat;
        private Material _lanternMat;
        private Material _subYellowMat;
        private Material _subDarkMat;
        private Material _subGlassMat;
        private Material _seabedMat;
        private Material _mineMat;
        private Material _oceanMat;

        private Transform _submarineRoot;
        private Transform _submarinePropeller;
        private Vector3 _submarineBasePos;

        public void Build()
        {
            ClearExisting();
            EnsureOceanMaterials();

            Vector3 o = OceanOrigin;
            OceanArenaBounds = new Bounds(o + new Vector3(0f, -6f, 60f), new Vector3(34f, 12f, 140f));

            BuildOceanWaterMesh(o);
            BuildRearCastleBackdrop(o);
            BuildEntranceParkour(o);
            BuildDiveZoneWater(o);
            BuildUnderwaterArena(o);
            BuildUnderwaterObstacles(o);
            BuildEscapeSubmarine(o);

            PlayerSpawnPosition = o + new Vector3(0f, 1.45f, -37.5f);
            PlayerSpawnYaw = 0f; // Looking north (+Z) over the parkour toward the open sea; turn around to see the castle!
            ParkourEndZ = o.z + 8.0f;
            SubmarinePosition = o + new Vector3(0f, -6.2f, 123.5f);
            DiveZoneCenter = o + new Vector3(0f, 0f, ParkourEndZ - o.z + 1.5f);
            DiveZoneRadius = 7.5f;
        }

        /// <summary>
        /// Projects the point where the player left the parkour into the underwater arena, so the
        /// dive starts below the actual drop instead of a fixed spot that skips the parkour.
        /// </summary>
        public Vector3 ComputeUnderwaterEntry(Vector3 dropPosition)
        {
            Bounds arena = OceanArenaBounds;
            // Leave room behind the entry for the whale so the chase still starts from behind.
            float backPad = WhaleSpawnPad + WhaleLeadDistance;
            float x = Mathf.Clamp(dropPosition.x, arena.min.x + DiveEntrySidePad, arena.max.x - DiveEntrySidePad);
            float z = Mathf.Clamp(dropPosition.z, arena.min.z + backPad, arena.max.z - DiveEntrySidePad);
            // Start just under the surface so the dive reads as a plunge, not a fall into the abyss.
            float y = Mathf.Clamp(arena.max.y - 3.6f, arena.min.y + 2f, arena.max.y - 3.6f);
            return new Vector3(x, y, z);
        }

        /// <summary>
        /// Whale start position for a dive: directly behind the entry point and strictly inside the
        /// arena. WhaleEnemy clamps itself to OceanArenaBounds every frame, so a spawn outside them
        /// would snap the whale forward on the first tick instead of starting the chase from behind.
        /// </summary>
        public Vector3 ComputeWhaleSpawnBehind(Vector3 entryPosition)
        {
            Bounds arena = OceanArenaBounds;
            Vector3 spawn = new Vector3(entryPosition.x, entryPosition.y + 0.2f, entryPosition.z - WhaleLeadDistance);
            spawn.x = Mathf.Clamp(spawn.x, arena.min.x + WhaleSpawnPad, arena.max.x - WhaleSpawnPad);
            spawn.z = Mathf.Clamp(spawn.z, arena.min.z + WhaleSpawnPad, arena.max.z - WhaleSpawnPad);
            spawn.y = Mathf.Clamp(spawn.y, arena.min.y + 1.5f, arena.max.y - 1.5f);
            return spawn;
        }

        private void EnsureOceanMaterials()
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard") ?? Shader.Find("Universal Render Pipeline/Unlit");
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? lit;

            _woodMat = CreateLitMat("Ocean_Wood", lit, new Color(0.28f, 0.19f, 0.12f, 1f), 0.14f);
            _darkWoodMat = CreateLitMat("Ocean_DarkWood", lit, new Color(0.16f, 0.11f, 0.08f, 1f), 0.10f);
            _rockMat = CreateLitMat("Ocean_SeaRock", lit, new Color(0.20f, 0.24f, 0.29f, 1f), 0.22f);
            _darkRockMat = CreateLitMat("Ocean_WetRock", lit, new Color(0.10f, 0.14f, 0.20f, 1f), 0.48f);
            _seabedMat = CreateLitMat("Ocean_Seabed", lit, new Color(0.06f, 0.12f, 0.16f, 1f), 0.12f);
            _castleStoneMat = CreateLitMat("Ocean_CastleStone", lit, new Color(0.22f, 0.25f, 0.31f, 1f), 0.15f);
            _mineMat = CreateLitMat("Ocean_SeaMine", lit, new Color(0.16f, 0.17f, 0.19f, 1f), 0.45f);

            _subYellowMat = CreateLitMat("Sub_HullYellow", lit, new Color(0.88f, 0.68f, 0.12f, 1f), 0.55f);
            _subDarkMat = CreateLitMat("Sub_DarkSteel", lit, new Color(0.14f, 0.18f, 0.22f, 1f), 0.62f);

            _castleWindowMat = CreateUnlitMat("Ocean_CastleWindow", unlit, new Color(0.95f, 0.68f, 0.28f, 1f));
            _lanternMat = CreateUnlitMat("Ocean_LanternGlow", unlit, new Color(1.0f, 0.78f, 0.32f, 1f));
            _subGlassMat = CreateUnlitMat("Sub_CockpitGlow", unlit, new Color(0.45f, 0.96f, 0.90f, 1f));

            Shader oceanShader = Shader.Find("Yanki/RealisticOcean");
            if (oceanShader != null)
            {
                _oceanMat = new Material(oceanShader) { name = "Ocean_Water" };
            }
            else
            {
                _oceanMat = CreateLitMat("Ocean_WaterFallback", lit, new Color(0.03f, 0.14f, 0.24f, 1f), 0.85f);
            }
        }

        private static Material CreateLitMat(string name, Shader shader, Color color, float smoothness)
        {
            var mat = new Material(shader) { name = name };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            return mat;
        }

        private static Material CreateUnlitMat(string name, Shader shader, Color color)
        {
            var mat = new Material(shader) { name = name };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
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
            _submarineRoot = null;
            _submarinePropeller = null;
        }

        public void ResetOcean()
        {
            if (_submarineRoot != null)
            {
                _submarineRoot.position = _submarineBasePos;
            }
        }

        private void Update()
        {
            float t = Time.time;
            if (_submarineRoot != null)
            {
                float bob = Mathf.Sin(t * 1.15f) * 0.28f;
                float roll = Mathf.Sin(t * 0.85f) * 2.2f;
                _submarineRoot.position = _submarineBasePos + new Vector3(0f, bob, 0f);
                _submarineRoot.rotation = Quaternion.Euler(0f, 180f, roll);
            }
            if (_submarinePropeller != null)
            {
                _submarinePropeller.Rotate(0f, 0f, 240f * Time.deltaTime, Space.Self);
            }
        }

        private void BuildOceanWaterMesh(Vector3 o)
        {
            var waterGo = new GameObject("RealisticOceanSurface");
            waterGo.transform.SetParent(transform, false);
            waterGo.transform.position = o + new Vector3(0f, -0.25f, 28f);

            const int res = 120;
            const float size = 260f;
            float half = size * 0.5f;

            var verts = new Vector3[(res + 1) * (res + 1)];
            var tris = new int[res * res * 6];

            int vi = 0;
            for (int z = 0; z <= res; z++)
            {
                float pz = (z / (float)res) * size - half;
                for (int x = 0; x <= res; x++)
                {
                    float px = (x / (float)res) * size - half;
                    verts[vi++] = new Vector3(px, 0f, pz);
                }
            }

            int ti = 0;
            for (int z = 0; z < res; z++)
            {
                for (int x = 0; x < res; x++)
                {
                    int a = z * (res + 1) + x;
                    int b = a + 1;
                    int c = a + (res + 1);
                    int d = c + 1;

                    tris[ti++] = a; tris[ti++] = c; tris[ti++] = b;
                    tris[ti++] = b; tris[ti++] = c; tris[ti++] = d;
                }
            }

            var mesh = new Mesh
            {
                name = "SubdividedOceanMesh",
                indexFormat = UnityEngine.Rendering.IndexFormat.UInt32
            };
            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            waterGo.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = waterGo.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _oceanMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        /// <summary>
        /// Towering castle silhouette behind the player (-Z) so turning around shows where they came from.
        /// </summary>
        private void BuildRearCastleBackdrop(Vector3 o)
        {
            var castle = new GameObject("RearCastleSilhouette");
            castle.transform.SetParent(transform, false);
            Vector3 c = o + new Vector3(0f, 0f, -66f);

            // Craggy cliff foundation rising from the sea
            CreateJaggedRock(castle.transform, "CastleCliff_Center", c + new Vector3(0f, 3.0f, 0f), new Vector3(46f, 12f, 26f), 701, _darkRockMat);
            CreateJaggedRock(castle.transform, "CastleCliff_W", c + new Vector3(-22f, 1.5f, 3f), new Vector3(18f, 9f, 18f), 707, _darkRockMat);
            CreateJaggedRock(castle.transform, "CastleCliff_E", c + new Vector3(22f, 1.5f, 3f), new Vector3(18f, 9f, 18f), 713, _darkRockMat);

            // Main keep wall & high central citadel
            Vector3 keepBase = c + new Vector3(0f, 7.5f, 0f);
            CreateBox(castle.transform, "CastleCurtainWall", keepBase + new Vector3(0f, 8.5f, 4.5f), new Vector3(32f, 17f, 4.5f), _castleStoneMat, EchoSurfaceType.Environment, 1.15f);
            CreateBox(castle.transform, "CastleMainKeep", keepBase + new Vector3(0f, 15.5f, -3.5f), new Vector3(19f, 28f, 14f), _castleStoneMat, EchoSurfaceType.Environment, 1.18f);

            // Battlements along the curtain wall
            for (int bx = -14; bx <= 14; bx += 4)
            {
                CreateBox(castle.transform, $"WallMerlon_{bx}", keepBase + new Vector3(bx, 18.0f, 6.2f), new Vector3(2.0f, 2.2f, 1.4f), _castleStoneMat, EchoSurfaceType.Environment, 1.15f);
            }

            // 4 iconic castle corner towers with pointed roofs
            Vector3[] towerOffsets =
            {
                new Vector3(-16.5f, 12.5f, 5.5f),
                new Vector3(16.5f, 12.5f, 5.5f),
                new Vector3(-11.0f, 22.0f, -3.5f),
                new Vector3(11.0f, 22.0f, -3.5f),
            };
            float[] towerHeights = { 24f, 24f, 30f, 30f };
            float[] towerRadii = { 3.6f, 3.6f, 3.0f, 3.0f };

            for (int i = 0; i < towerOffsets.Length; i++)
            {
                Vector3 tp = keepBase + towerOffsets[i];
                CreateCylinder(castle.transform, $"CastleTower_{i}", tp, towerRadii[i], towerHeights[i], _castleStoneMat, EchoSurfaceType.Environment, 1.2f);
                // Stepped conical spire roof silhouette
                CreateCylinder(castle.transform, $"TowerRim_{i}", tp + Vector3.up * (towerHeights[i] * 0.5f + 0.6f), towerRadii[i] + 0.55f, 1.2f, _darkRockMat, EchoSurfaceType.Environment, 1.2f);
                CreateCylinder(castle.transform, $"TowerRoof_{i}", tp + Vector3.up * (towerHeights[i] * 0.5f + 3.4f), towerRadii[i] * 0.68f, 4.8f, _darkRockMat, EchoSurfaceType.Environment, 1.2f);
                CreateCylinder(castle.transform, $"TowerTip_{i}", tp + Vector3.up * (towerHeights[i] * 0.5f + 6.8f), towerRadii[i] * 0.22f, 2.8f, _darkRockMat, EchoSurfaceType.Environment, 1.2f);
            }

            // Warm faintly glowing castle windows & arched gatehouse exit behind the player
            Vector3[] winPositions =
            {
                keepBase + new Vector3(-5.0f, 21f, 3.6f),
                keepBase + new Vector3(5.0f, 21f, 3.6f),
                keepBase + new Vector3(0.0f, 23f, 3.6f),
                keepBase + new Vector3(-16.5f, 19f, 9.2f),
                keepBase + new Vector3(16.5f, 19f, 9.2f),
            };
            for (int i = 0; i < winPositions.Length; i++)
            {
                var w = CreateBox(castle.transform, $"CastleWindow_{i}", winPositions[i], new Vector3(1.5f, 2.8f, 0.4f), _castleWindowMat, EchoSurfaceType.Treasure, 1.4f);
                Destroy(w.GetComponent<Collider>());
            }

            // Arched exit doorway glow facing the player + soft rim light so the castle reads crisply in the night fog
            var gateGlow = CreateBox(castle.transform, "CastleExitArchGlow", keepBase + new Vector3(0f, 3.2f, 6.9f), new Vector3(4.8f, 6.4f, 0.4f), _castleWindowMat, EchoSurfaceType.Environment, 1.2f);
            Destroy(gateGlow.GetComponent<Collider>());

            var rimLightGo = new GameObject("CastleBackdropLight");
            rimLightGo.transform.SetParent(castle.transform, false);
            rimLightGo.transform.position = keepBase + new Vector3(0f, 14f, 18f);
            var rimLight = rimLightGo.AddComponent<Light>();
            rimLight.type = LightType.Point;
            rimLight.color = new Color(0.55f, 0.68f, 0.92f, 1f);
            rimLight.intensity = 22f;
            rimLight.range = 65f;
        }

        /// <summary>
        /// Short, engaging parkour path starting from the castle cliff dock and ending at a broken plunge edge.
        /// </summary>
        private void BuildEntranceParkour(Vector3 o)
        {
            var parkour = new GameObject("EntranceParkour");
            parkour.transform.SetParent(transform, false);

            // Solid starting dock right outside the castle gate (z = -43..-33)
            BuildWoodenDeck(parkour.transform, "StartDock", o + new Vector3(0f, 1.15f, -38.0f), 6.2f, 10.5f, 0f, true);

            // Lantern posts flanking the start dock so both the dock and the rear castle look atmospheric
            BuildDockLantern(parkour.transform, "Lantern_L", o + new Vector3(-2.6f, 1.25f, -40.5f));
            BuildDockLantern(parkour.transform, "Lantern_R", o + new Vector3(2.6f, 1.25f, -40.5f));

            // Stepping parkour sequence (comfortable jump gaps of ~2.2m to 2.9m)
            BuildWoodenDeck(parkour.transform, "Parkour_Plank1", o + new Vector3(-1.4f, 1.35f, -29.0f), 3.4f, 3.6f, -8f, true);
            CreateJaggedRock(parkour.transform, "Parkour_Rock1", o + new Vector3(1.6f, 0.85f, -23.4f), new Vector3(4.6f, 2.2f, 4.4f), 111, _rockMat);
            BuildWoodenDeck(parkour.transform, "Parkour_Plank2", o + new Vector3(-1.2f, 1.55f, -17.6f), 3.2f, 3.8f, 10f, true);
            CreateJaggedRock(parkour.transform, "Parkour_Rock2", o + new Vector3(1.4f, 1.05f, -11.6f), new Vector3(4.8f, 2.4f, 4.2f), 127, _rockMat);
            BuildWoodenDeck(parkour.transform, "Parkour_Plank3", o + new Vector3(-1.3f, 1.45f, -5.4f), 3.0f, 3.6f, -6f, true);
            CreateJaggedRock(parkour.transform, "Parkour_Rock3", o + new Vector3(1.5f, 0.95f, 0.4f), new Vector3(4.4f, 2.3f, 4.0f), 149, _rockMat);

            // Final inclined wooden jump-off plank heading straight out over the deep ocean drop-off!
            var divePlank = BuildWoodenDeck(parkour.transform, "Parkour_DivePlank", o + new Vector3(0f, 1.95f, 6.4f), 3.6f, 4.8f, 0f, false);
            divePlank.transform.rotation = Quaternion.Euler(-10f, 0f, 0f);
            BuildDockLantern(parkour.transform, "DiveLantern_L", o + new Vector3(-1.55f, 2.15f, 8.2f));
            BuildDockLantern(parkour.transform, "DiveLantern_R", o + new Vector3(1.55f, 2.15f, 8.2f));
        }

        private void BuildDockLantern(Transform parent, string name, Vector3 basePos)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            CreateCylinder(root.transform, "Post", basePos + Vector3.up * 1.1f, 0.12f, 2.2f, _darkWoodMat, EchoSurfaceType.Environment, 1.15f);
            var bulb = CreateSphere(root.transform, "Bulb", basePos + Vector3.up * 2.3f, 0.24f, _lanternMat, EchoSurfaceType.Treasure, 1.8f);
            Destroy(bulb.GetComponent<Collider>());

            var lGo = new GameObject("LanternLight");
            lGo.transform.SetParent(root.transform, false);
            lGo.transform.position = basePos + Vector3.up * 2.35f;
            var pt = lGo.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.color = new Color(1.0f, 0.72f, 0.26f, 1f);
            pt.intensity = 6.5f;
            pt.range = 16f;
        }

        private GameObject BuildWoodenDeck(Transform parent, string name, Vector3 center, float width, float length, float yawDeg, bool withPilings)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = center;
            root.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

            var deck = CreateBox(root.transform, "Deck", center, new Vector3(width, 0.28f, length), _woodMat, EchoSurfaceType.Nest, 1.16f);
            deck.transform.rotation = root.transform.rotation;

            int planks = Mathf.Max(3, Mathf.RoundToInt(length * 0.9f));
            for (int p = 0; p < planks; p++)
            {
                float zOff = Mathf.Lerp(-length * 0.46f, length * 0.46f, p / (float)(planks - 1));
                var rib = CreateBox(root.transform, $"Plank_{p}",
                    root.transform.TransformPoint(new Vector3(0f, 0.16f, zOff)),
                    new Vector3(width * 0.96f, 0.05f, 0.22f), _darkWoodMat, EchoSurfaceType.Environment, 1.05f);
                rib.transform.rotation = root.transform.rotation;
                Destroy(rib.GetComponent<Collider>());
            }

            if (withPilings)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float px = side * (width * 0.5f - 0.16f);
                    for (int k = 0; k < 2; k++)
                    {
                        float pz = Mathf.Lerp(-length * 0.38f, length * 0.38f, k);
                        Vector3 postPos = root.transform.TransformPoint(new Vector3(px, -0.85f, pz));
                        CreateCylinder(root.transform, $"Piling_{side}_{k}", postPos, 0.18f, 3.6f, _darkWoodMat, EchoSurfaceType.Environment, 1.10f);
                    }
                }
            }
            return root;
        }

        private void BuildUnderwaterArena(Vector3 o)
        {
            var uw = new GameObject("UnderwaterArena");
            uw.transform.SetParent(transform, false);

            // Seabed floor (y = -12.7) spanning z in [-25, 145]
            CreateBox(uw.transform, "SeabedFloor", o + new Vector3(0f, -12.7f, 60f), new Vector3(44f, 1.0f, 170f), _seabedMat, EchoSurfaceType.Environment, 0.9f);

            // Canyon walls guiding the chase cleanly toward the submarine (x = ±18.5)
            CreateBox(uw.transform, "CanyonWall_W", o + new Vector3(-18.5f, -6.5f, 60f), new Vector3(3.0f, 13.5f, 170f), _darkRockMat, EchoSurfaceType.Environment, 1.0f);
            CreateBox(uw.transform, "CanyonWall_E", o + new Vector3(18.5f, -6.5f, 60f), new Vector3(3.0f, 13.5f, 170f), _darkRockMat, EchoSurfaceType.Environment, 1.0f);
            CreateBox(uw.transform, "CanyonBackWall_N", o + new Vector3(0f, -6.5f, 139f), new Vector3(42f, 13.5f, 3.0f), _darkRockMat, EchoSurfaceType.Environment, 1.0f);

            // Overhead faint moonbeam lights illuminating the underwater obstacle lane
            for (float lz = 12f; lz <= 114f; lz += 17.5f)
            {
                var lGo = new GameObject($"UnderwaterShaftLight_{lz:F0}");
                lGo.transform.SetParent(uw.transform, false);
                lGo.transform.position = o + new Vector3(Mathf.Sin(lz * 0.1f) * 3.5f, -2.5f, lz);
                var pt = lGo.AddComponent<Light>();
                pt.type = LightType.Point;
                pt.color = new Color(0.24f, 0.68f, 0.88f, 1f);
                pt.intensity = 14f;
                pt.range = 28f;
            }
        }

        /// <summary>
        /// Bright blue water disc marking the one spot where the parkour drops into the ocean.
        /// It reads as a lit plunge pool against the dark sea and doubles as the dive trigger zone.
        /// </summary>
        private void BuildDiveZoneWater(Vector3 o)
        {
            var zone = new GameObject("DiveZoneWater");
            zone.transform.SetParent(transform, false);
            zone.transform.position = new Vector3(DiveZoneCenter.x, -0.22f, DiveZoneCenter.z);

            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Standard");
            var mat = CreateUnlitMat("Ocean_DiveZoneBlue", unlit, new Color(0.16f, 0.62f, 0.98f, 0.92f));

            var disc = CreateCylinder(zone.transform, "DiveZoneDisc", Vector3.zero, DiveZoneRadius, 0.06f, mat, EchoSurfaceType.ExitGate, 1.6f);
            Destroy(disc.GetComponent<Collider>());

            var rim = CreateCylinder(zone.transform, "DiveZoneRim", new Vector3(0f, 0.02f, 0f), DiveZoneRadius * 1.06f, 0.03f, _lanternMat, EchoSurfaceType.ExitGate, 1.8f);
            Destroy(rim.GetComponent<Collider>());

            var glowGo = new GameObject("DiveZoneGlow");
            glowGo.transform.SetParent(zone.transform, false);
            glowGo.transform.localPosition = new Vector3(0f, 0.6f, 0f);
            var pt = glowGo.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.color = new Color(0.24f, 0.68f, 1f, 1f);
            pt.intensity = 18f;
            pt.range = 22f;
        }

        private void BuildUnderwaterObstacles(Vector3 o)
        {
            var obs = new GameObject("UnderwaterObstacles");
            obs.transform.SetParent(transform, false);

            // Tall jagged coral / basalt pillars to weave left & right around
            (Vector3 pos, float r, float h)[] pillars =
            {
                (new Vector3(-6.5f, -6.5f, 15f), 2.4f, 11.8f),
                (new Vector3(6.8f,  -6.5f, 22f), 2.6f, 11.8f),
                (new Vector3(-1.2f, -6.5f, 31f), 2.2f, 11.8f),
                (new Vector3(-8.5f, -6.5f, 41f), 2.8f, 11.8f),
                (new Vector3(7.6f,  -6.5f, 44f), 2.5f, 11.8f),
                (new Vector3(0.5f,  -6.5f, 55f), 2.6f, 11.8f),
                (new Vector3(-7.2f, -6.5f, 66f), 2.4f, 11.8f),
                (new Vector3(6.2f,  -6.5f, 70f), 2.5f, 11.8f),
                (new Vector3(-3.0f, -6.5f, 79f), 2.1f, 11.8f),
                (new Vector3(5.8f,  -6.5f, 88f), 2.5f, 11.8f),
                (new Vector3(-6.4f, -6.5f, 97f), 2.3f, 11.8f),
                (new Vector3(2.2f,  -6.5f, 106f), 2.6f, 11.8f),
                (new Vector3(-5.0f, -6.5f, 115f), 2.2f, 11.8f),
            };
            for (int i = 0; i < pillars.Length; i++)
            {
                var p = pillars[i];
                CreateCylinder(obs.transform, $"ReefPillar_{i}", o + p.pos, p.r, p.h, _rockMat, EchoSurfaceType.Environment, 1.15f);
            }

            // Horizontal sunken-ship beams to swim OVER or UNDER
            CreateBox(obs.transform, "SunkenBeam_Low1", o + new Vector3(0f, -9.2f, 26f), new Vector3(18f, 2.2f, 1.8f), _darkWoodMat, EchoSurfaceType.Environment, 1.15f);
            CreateBox(obs.transform, "SunkenBeam_High1", o + new Vector3(0f, -3.1f, 49f), new Vector3(20f, 2.1f, 1.8f), _darkWoodMat, EchoSurfaceType.Environment, 1.15f);
            CreateBox(obs.transform, "SunkenBeam_Low2", o + new Vector3(2f, -9.0f, 61f), new Vector3(16f, 2.2f, 1.8f), _darkWoodMat, EchoSurfaceType.Environment, 1.15f);
            CreateBox(obs.transform, "SunkenBeam_High2", o + new Vector3(-1f, -3.4f, 92f), new Vector3(18f, 2.1f, 1.8f), _darkWoodMat, EchoSurfaceType.Environment, 1.15f);

            // Natural stone arches framing the final sprint to the submarine
            CreateCylinder(obs.transform, "ArchLeft", o + new Vector3(-9.5f, -6.5f, 74f), 1.8f, 11.5f, _darkRockMat, EchoSurfaceType.Environment, 1.15f);
            CreateCylinder(obs.transform, "ArchRight", o + new Vector3(9.5f, -6.5f, 74f), 1.8f, 11.5f, _darkRockMat, EchoSurfaceType.Environment, 1.15f);
            CreateBox(obs.transform, "ArchTop", o + new Vector3(0f, -1.6f, 74f), new Vector3(22f, 1.9f, 2.8f), _darkRockMat, EchoSurfaceType.Environment, 1.2f);

            // Second arch deeper in, so the longer corridor keeps its rhythm
            CreateCylinder(obs.transform, "ArchLeft_Far", o + new Vector3(-9.5f, -6.5f, 112f), 1.8f, 11.5f, _darkRockMat, EchoSurfaceType.Environment, 1.15f);
            CreateCylinder(obs.transform, "ArchRight_Far", o + new Vector3(9.5f, -6.5f, 112f), 1.8f, 11.5f, _darkRockMat, EchoSurfaceType.Environment, 1.15f);
            CreateBox(obs.transform, "ArchTop_Far", o + new Vector3(0f, -1.6f, 112f), new Vector3(22f, 1.9f, 2.8f), _darkRockMat, EchoSurfaceType.Environment, 1.2f);

            // Floating moored sea-mines adding dramatic vertical weaving
            Vector3[] mines =
            {
                new Vector3(-5.0f, -5.5f, 36f),
                new Vector3(5.2f,  -7.2f, 51f),
                new Vector3(-4.2f, -4.4f, 62f),
                new Vector3(4.0f,  -6.0f, 76f),
                new Vector3(-5.4f, -6.8f, 90f),
                new Vector3(4.8f,  -4.8f, 103f),
                new Vector3(-3.6f, -6.2f, 118f),
            };
            for (int i = 0; i < mines.Length; i++)
            {
                Vector3 mp = o + mines[i];
                CreateSphere(obs.transform, $"SeaMine_{i}", mp, 1.05f, _mineMat, EchoSurfaceType.Owl, 1.3f);
                CreateCylinder(obs.transform, $"MineChain_{i}", new Vector3(mp.x, (mp.y - 12.2f) * 0.5f, mp.z), 0.08f, mp.y - (-12.2f), _subDarkMat, EchoSurfaceType.Environment, 1.0f);
            }
        }

        private void BuildEscapeSubmarine(Vector3 o)
        {
            _submarineBasePos = o + new Vector3(0f, -6.2f, 123.5f);
            var sub = new GameObject("EscapeSubmarine");
            sub.transform.SetParent(transform, false);
            sub.transform.position = _submarineBasePos;
            sub.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            _submarineRoot = sub.transform;

            // Main yellow-steel submarine hull
            var hull = CreateCylinder(sub.transform, "SubHull", Vector3.zero, 2.6f, 11.2f, _subYellowMat, EchoSurfaceType.ExitGate, 1.7f);
            hull.transform.localPosition = Vector3.zero;
            hull.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            // Rounded bow & stern caps
            var bow = CreateSphere(sub.transform, "SubBow", Vector3.zero, 2.6f, _subYellowMat, EchoSurfaceType.ExitGate, 1.7f);
            bow.transform.localPosition = new Vector3(0f, 0f, 5.4f);
            var stern = CreateSphere(sub.transform, "SubStern", Vector3.zero, 2.1f, _subDarkMat, EchoSurfaceType.ExitGate, 1.5f);
            stern.transform.localPosition = new Vector3(0f, 0f, -5.6f);

            // Glowing teal cockpit viewport facing the incoming player
            var glass = CreateSphere(sub.transform, "CockpitGlass", Vector3.zero, 1.75f, _subGlassMat, EchoSurfaceType.ExitGate, 2.0f);
            glass.transform.localPosition = new Vector3(0f, 0.35f, 6.4f);
            Destroy(glass.GetComponent<Collider>());

            // Conning tower sail & periscope
            var tower = CreateBox(sub.transform, "ConningTower", Vector3.zero, new Vector3(1.8f, 2.4f, 3.6f), _subDarkMat, EchoSurfaceType.ExitGate, 1.6f);
            tower.transform.localPosition = new Vector3(0f, 3.0f, 0.4f);
            var scope = CreateCylinder(sub.transform, "Periscope", Vector3.zero, 0.16f, 2.0f, _subDarkMat, EchoSurfaceType.ExitGate, 1.5f);
            scope.transform.localPosition = new Vector3(0f, 4.9f, 1.1f);

            // Stabilizer fins
            var diveFin = CreateBox(sub.transform, "DiveFins", Vector3.zero, new Vector3(7.6f, 0.25f, 1.8f), _subDarkMat, EchoSurfaceType.ExitGate, 1.5f);
            diveFin.transform.localPosition = new Vector3(0f, 0f, 0.4f);

            // Spinning rear propeller
            var propPivot = new GameObject("PropellerPivot");
            propPivot.transform.SetParent(sub.transform, false);
            propPivot.transform.localPosition = new Vector3(0f, 0f, -7.8f);
            _submarinePropeller = propPivot.transform;
            var blade1 = CreateBox(propPivot.transform, "PropBlade1", Vector3.zero, new Vector3(3.4f, 0.48f, 0.18f), _subDarkMat, EchoSurfaceType.ExitGate, 1.5f);
            blade1.transform.localPosition = Vector3.zero;
            var blade2 = CreateBox(propPivot.transform, "PropBlade2", Vector3.zero, new Vector3(0.48f, 3.4f, 0.18f), _subDarkMat, EchoSurfaceType.ExitGate, 1.5f);
            blade2.transform.localPosition = Vector3.zero;

            // Bright welcoming beacon + forward floodlight so players spot the submarine clearly down the trench
            var subLightGo = new GameObject("SubBeaconLight");
            subLightGo.transform.SetParent(sub.transform, false);
            subLightGo.transform.localPosition = new Vector3(0f, 1.0f, 8.2f);
            var pt = subLightGo.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.color = new Color(0.38f, 1.0f, 0.88f, 1f);
            pt.intensity = 24f;
            pt.range = 42f;
        }

        private static GameObject CreateJaggedRock(Transform parent, string name, Vector3 pos, Vector3 scale, int seed, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;

            Mesh rockMesh = BuildRockMesh(seed);
            go.AddComponent<MeshFilter>().sharedMesh = rockMesh;
            go.AddComponent<MeshRenderer>();

            var mc = go.AddComponent<MeshCollider>();
            mc.sharedMesh = rockMesh;
            mc.convex = true;

            ConfigureEchoRenderer(go, mat, EchoSurfaceType.Environment, 1.12f);
            return go;
        }

        private static Mesh BuildRockMesh(int seed)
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
                int a = baseTris[i], b = baseTris[i + 1], c = baseTris[i + 2];
                int ab = GetMidpoint(a, b, baseVerts, midCache);
                int bc = GetMidpoint(b, c, baseVerts, midCache);
                int ca = GetMidpoint(c, a, baseVerts, midCache);
                tris.Add(a); tris.Add(ab); tris.Add(ca);
                tris.Add(b); tris.Add(bc); tris.Add(ab);
                tris.Add(c); tris.Add(ca); tris.Add(bc);
                tris.Add(ab); tris.Add(bc); tris.Add(ca);
            }

            float sx = seed * 0.37f, sy = seed * 0.71f, sz = seed * 1.13f;
            for (int i = 0; i < baseVerts.Count; i++)
            {
                Vector3 n = baseVerts[i];
                float noise = Mathf.Sin(n.x * 3.1f + sx) * 0.14f + Mathf.Cos(n.y * 4.3f + sy) * 0.12f + Mathf.Sin((n.z + n.x) * 5.2f + sz) * 0.09f;
                Vector3 p = n * (0.5f * (1f + noise));
                if (p.y > 0.28f) p.y = Mathf.Lerp(p.y, 0.32f, 0.6f);
                baseVerts[i] = p;
            }

            var flatVerts = new Vector3[tris.Count];
            var flatTris = new int[tris.Count];
            for (int i = 0; i < tris.Count; i++)
            {
                flatVerts[i] = baseVerts[tris[i]];
                flatTris[i] = i;
            }

            var mesh = new Mesh { name = $"OceanRock_{seed}" };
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
