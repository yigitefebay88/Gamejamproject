using System.Collections.Generic;
using UnityEngine;
using Yanki.Core;

namespace Yanki.Levels.DarkNestLevel
{
    /// <summary>
    /// Builds the large pitch-black royal castle of the Prince Owl:
    /// south entry/escape gate -> grand courtyard with fountain -> central hall with
    /// West Library & East Banquet wings -> north Throne Room with NW Gallery & NE Armory.
    /// Treasures are scattered across the entire castle.
    /// </summary>
    public class DarkNestMapBuilder : MonoBehaviour
    {
        public Vector3 PlayerSpawnPosition { get; private set; }
        public float PlayerSpawnYaw { get; private set; }
        public Vector3 NestCenter { get; private set; }
        public Vector3 OwlHomePosition { get; private set; }
        public Vector3 ExitPosition { get; private set; }
        public LevelExitZone ExitZone { get; private set; }
        public Bounds CastleInteriorBounds { get; private set; }
        public List<NestTreasure> Treasures { get; private set; } = new List<NestTreasure>();
        public List<Vector3> OwlPatrolWaypoints { get; private set; } = new List<Vector3>();

        private const float MinX = -44f;
        private const float MaxX = 44f;
        private const float MinZ = -44f;
        private const float MaxZ = 48f;
        private const float WallHeight = 16f;
        private const float WallThickness = 1.6f;

        public void Build(Material blackMat, Material waveRingMat)
        {
            ClearExisting();

            // Playable interior bounds for owl spawning/relocation (clear of outer walls)
            CastleInteriorBounds = new Bounds(
                new Vector3(0f, 3.2f, 2f),
                new Vector3((MaxX - MinX) - 7f, 6f, (MaxZ - MinZ) - 7f)
            );

            BuildCastleShell(blackMat);
            BuildCornerTowers(blackMat);
            BuildEntryGate(blackMat, waveRingMat);
            BuildCourtyard(blackMat);
            BuildInteriorWallsAndArches(blackMat);
            BuildGrandCentralHall(blackMat);
            BuildWestLibraryWing(blackMat);
            BuildEastBanquetWing(blackMat);
            BuildNorthGalleryWing(blackMat);
            BuildNorthArmoryWing(blackMat);
            BuildThroneRoom(blackMat);
            BuildScatteredTreasures(blackMat, waveRingMat);
            BuildPatrolWaypoints();

            PlayerSpawnPosition = new Vector3(0f, 0.05f, -36.8f);
            PlayerSpawnYaw = 0f; // Looking straight north (+Z) into the grand courtyard and castle keep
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

        private void BuildCastleShell(Material blackMat)
        {
            var shell = new GameObject("CastleShell");
            shell.transform.SetParent(transform, false);

            float width = MaxX - MinX;
            float depth = MaxZ - MinZ;
            float centerZ = (MinZ + MaxZ) * 0.5f;

            // Floor & high vaulted ceiling
            CreateBox(shell.transform, "Floor", new Vector3(0f, -0.5f, centerZ), new Vector3(width + 4f, 1f, depth + 4f), blackMat, EchoSurfaceType.Environment);
            CreateBox(shell.transform, "Ceiling", new Vector3(0f, WallHeight + 0.5f, centerZ), new Vector3(width + 4f, 1f, depth + 4f), blackMat, EchoSurfaceType.Environment);

            // Outer castle perimeter walls
            CreateBox(shell.transform, "Wall_North", new Vector3(0f, WallHeight * 0.5f, MaxZ + WallThickness * 0.5f), new Vector3(width + 4f, WallHeight + 1f, WallThickness), blackMat, EchoSurfaceType.Environment);
            CreateBox(shell.transform, "Wall_South", new Vector3(0f, WallHeight * 0.5f, MinZ - WallThickness * 0.5f), new Vector3(width + 4f, WallHeight + 1f, WallThickness), blackMat, EchoSurfaceType.Environment);
            CreateBox(shell.transform, "Wall_West", new Vector3(MinX - WallThickness * 0.5f, WallHeight * 0.5f, centerZ), new Vector3(WallThickness, WallHeight + 1f, depth + 4f), blackMat, EchoSurfaceType.Environment);
            CreateBox(shell.transform, "Wall_East", new Vector3(MaxX + WallThickness * 0.5f, WallHeight * 0.5f, centerZ), new Vector3(WallThickness, WallHeight + 1f, depth + 4f), blackMat, EchoSurfaceType.Environment);

            // Overhead vaulted ceiling ribs for dramatic castle depth
            for (float z = -34f; z <= 42f; z += 12.5f)
            {
                CreateBox(shell.transform, $"CeilingRibZ_{z:F0}", new Vector3(0f, WallHeight - 0.9f, z), new Vector3(width - 1f, 1.5f, 1.4f), blackMat, EchoSurfaceType.Environment, 1.08f);
            }
            float[] xRibs = { -28f, -14f, 14f, 28f };
            for (int i = 0; i < xRibs.Length; i++)
            {
                CreateBox(shell.transform, $"CeilingRibX_{i}", new Vector3(xRibs[i], WallHeight - 1.1f, centerZ), new Vector3(1.4f, 1.5f, depth - 1f), blackMat, EchoSurfaceType.Environment, 1.05f);
            }
        }

        private void BuildCornerTowers(Material blackMat)
        {
            var towers = new GameObject("CornerTowers");
            towers.transform.SetParent(transform, false);

            Vector3[] corners =
            {
                new Vector3(-40f, 0f, -40f),
                new Vector3(40f, 0f, -40f),
                new Vector3(-40f, 0f, 44f),
                new Vector3(40f, 0f, 44f),
            };

            for (int i = 0; i < corners.Length; i++)
            {
                Vector3 c = corners[i];
                // Towering cylindrical castle turret rising from the corner
                CreateCylinder(towers.transform, $"Tower_{i}", c + Vector3.up * (WallHeight * 0.5f), 4.6f, WallHeight, blackMat, EchoSurfaceType.Environment, 1.18f);

                // Stepped battlement ring below the ceiling so sonar draws a crisp castle silhouette
                for (int b = 0; b < 8; b++)
                {
                    float a = (b / 8f) * Mathf.PI * 2f;
                    Vector3 bp = c + new Vector3(Mathf.Cos(a) * 5.2f, 12.2f, Mathf.Sin(a) * 5.2f);
                    CreateBox(towers.transform, $"TowerMerlon_{i}_{b}", bp, new Vector3(1.2f, 1.5f, 1.2f), blackMat, EchoSurfaceType.Environment, 1.2f);
                }
            }
        }

        private void BuildEntryGate(Material blackMat, Material waveRingMat)
        {
            ExitPosition = new Vector3(0f, 0f, -41.5f);
            var gateRoot = new GameObject("EntryEscapeGate");
            gateRoot.transform.SetParent(transform, false);

            // Monumental castle portcullis arch
            CreateCylinder(gateRoot.transform, "GateTower_L", ExitPosition + new Vector3(-4.2f, 5.0f, 0.2f), 1.35f, 10.0f, blackMat, EchoSurfaceType.Environment, 1.15f);
            CreateCylinder(gateRoot.transform, "GateTower_R", ExitPosition + new Vector3(4.2f, 5.0f, 0.2f), 1.35f, 10.0f, blackMat, EchoSurfaceType.Environment, 1.15f);
            CreateBox(gateRoot.transform, "GateLintel", ExitPosition + new Vector3(0f, 9.2f, 0.2f), new Vector3(10.8f, 1.8f, 1.9f), blackMat, EchoSurfaceType.Environment, 1.18f);

            // Decorative battlements along gate lintel
            for (int i = -4; i <= 4; i += 2)
            {
                CreateBox(gateRoot.transform, $"GateMerlon_{i}", ExitPosition + new Vector3(i, 10.7f, 0.2f), new Vector3(1.1f, 1.4f, 1.6f), blackMat, EchoSurfaceType.Environment, 1.2f);
            }

            var exitMarker = new GameObject("ExitZone");
            exitMarker.transform.SetParent(gateRoot.transform, false);
            exitMarker.transform.position = ExitPosition + Vector3.up * 0.7f;
            var echo = exitMarker.AddComponent<EchoTarget>();
            echo.surfaceType = EchoSurfaceType.ExitGate;
            echo.dotBrightness = 2.0f;
            ExitZone = exitMarker.AddComponent<LevelExitZone>();
            ExitZone.Initialize(waveRingMat);
            ExitZone.SetUnlocked(false);
        }

        private void BuildCourtyard(Material blackMat)
        {
            var yard = new GameObject("EntranceCourtyard");
            yard.transform.SetParent(transform, false);

            // Two symmetrical royal fountains flanking the grand entrance vista
            // (keeps the central sightline straight to the twin-towered castle gate completely open!)
            float[] fountainXs = { -18f, 18f };
            for (int fi = 0; fi < fountainXs.Length; fi++)
            {
                Vector3 fPos = new Vector3(fountainXs[fi], 0f, -26.5f);
                CreateCylinder(yard.transform, $"FountainBase_{fi}", fPos + Vector3.up * 0.40f, 2.8f, 0.8f, blackMat, EchoSurfaceType.Nest, 1.18f);
                CreateCylinder(yard.transform, $"FountainColumn_{fi}", fPos + Vector3.up * 1.85f, 0.7f, 3.0f, blackMat, EchoSurfaceType.Nest, 1.22f);
                CreateCylinder(yard.transform, $"FountainBowl_{fi}", fPos + Vector3.up * 2.75f, 1.65f, 0.42f, blackMat, EchoSurfaceType.Nest, 1.25f);
                CreateSphere(yard.transform, $"FountainFinial_{fi}", fPos + Vector3.up * 3.7f, 0.52f, blackMat, EchoSurfaceType.Nest, 1.3f);
            }

            // Courtyard colonnade pillars framing the royal approach
            float[] zCols = { -32f, -21f };
            float[] xCols = { -12.5f, 12.5f, -23.5f, 23.5f };
            for (int zi = 0; zi < zCols.Length; zi++)
            {
                for (int xi = 0; xi < xCols.Length; xi++)
                {
                    CreateCylinder(yard.transform, $"YardPillar_{zi}_{xi}", new Vector3(xCols[xi], WallHeight * 0.5f, zCols[zi]), 1.15f, WallHeight, blackMat, EchoSurfaceType.Environment, 1.1f);
                }
            }

            // SW Guard Post & SE Alcove crates / plinths
            CreateBox(yard.transform, "GuardBench_SW", new Vector3(-34.5f, 0.6f, -26.5f), new Vector3(1.8f, 1.2f, 5.2f), blackMat, EchoSurfaceType.Environment);
            CreateBox(yard.transform, "GuardCrate_SW", new Vector3(-28f, 0.75f, -34f), new Vector3(2.4f, 1.5f, 2.4f), blackMat, EchoSurfaceType.Environment);
            CreateBox(yard.transform, "AlcoveCrate_SE1", new Vector3(34.5f, 0.6f, -26.5f), new Vector3(1.8f, 1.2f, 5.2f), blackMat, EchoSurfaceType.Environment);
            CreateBox(yard.transform, "AlcoveCrate_SE2", new Vector3(28f, 0.75f, -34f), new Vector3(2.4f, 1.5f, 2.4f), blackMat, EchoSurfaceType.Environment);
        }

        private void BuildInteriorWallsAndArches(Material blackMat)
        {
            var walls = new GameObject("InteriorWalls");
            walls.transform.SetParent(transform, false);

            // === South dividing wall (Z = -13) between Courtyard & Grand Hall / Side Wings ===
            // Openings: West Arch [-29, -21] (8m), Center Royal Gate [-6, 6] (12m), East Arch [21, 29] (8m)
            CreateWallSegmentX(walls.transform, "SouthWall_W1", -44f, -29f, -13f, WallHeight, WallThickness, blackMat);
            CreateWallSegmentX(walls.transform, "SouthWall_W2", -21f, -6f, -13f, WallHeight, WallThickness, blackMat);
            CreateWallSegmentX(walls.transform, "SouthWall_E1", 6f, 21f, -13f, WallHeight, WallThickness, blackMat);
            CreateWallSegmentX(walls.transform, "SouthWall_E2", 29f, 44f, -13f, WallHeight, WallThickness, blackMat);
            // Overhead lintels forming clear castle archways
            CreateLintelX(walls.transform, "SouthArchLintel_W", -29f, -21f, -13f, 8.2f, WallHeight, WallThickness, blackMat);
            CreateLintelX(walls.transform, "SouthArchLintel_C", -6f, 6f, -13f, 9.6f, WallHeight, WallThickness, blackMat);
            CreateLintelX(walls.transform, "SouthArchLintel_E", 21f, 29f, -13f, 8.2f, WallHeight, WallThickness, blackMat);

            // Iconic twin flanking gate towers & battlements on the castle keep entrance (clear of [-6, 6] opening)
            CreateCylinder(walls.transform, "KeepGateTower_L", new Vector3(-7.8f, WallHeight * 0.5f, -13f), 1.75f, WallHeight, blackMat, EchoSurfaceType.Nest, 1.25f);
            CreateCylinder(walls.transform, "KeepGateTower_R", new Vector3(7.8f, WallHeight * 0.5f, -13f), 1.75f, WallHeight, blackMat, EchoSurfaceType.Nest, 1.25f);
            for (int mx = -5; mx <= 5; mx += 2)
            {
                CreateBox(walls.transform, $"KeepMerlon_{mx}", new Vector3(mx, 11.4f, -13.95f), new Vector3(1.1f, 1.8f, 0.7f), blackMat, EchoSurfaceType.Nest, 1.28f);
            }
            // Stepped arch corbels softening the top corners of the grand castle doorway
            CreateBox(walls.transform, "KeepArchCorbel_L", new Vector3(-5.25f, 8.95f, -13f), new Vector3(1.5f, 1.3f, WallThickness), blackMat, EchoSurfaceType.Nest, 1.22f);
            CreateBox(walls.transform, "KeepArchCorbel_R", new Vector3(5.25f, 8.95f, -13f), new Vector3(1.5f, 1.3f, WallThickness), blackMat, EchoSurfaceType.Nest, 1.22f);

            // === North dividing wall (Z = 18) between Grand Hall / Side Wings & Throne / NW / NE ===
            // Openings: West Gallery Arch [-31, -23] (8m), Center Throne Arch [-7, 7] (14m), East Armory Arch [23, 31] (8m)
            CreateWallSegmentX(walls.transform, "NorthWall_W1", -44f, -31f, 18f, WallHeight, WallThickness, blackMat);
            CreateWallSegmentX(walls.transform, "NorthWall_W2", -23f, -7f, 18f, WallHeight, WallThickness, blackMat);
            CreateWallSegmentX(walls.transform, "NorthWall_E1", 7f, 23f, 18f, WallHeight, WallThickness, blackMat);
            CreateWallSegmentX(walls.transform, "NorthWall_E2", 31f, 44f, 18f, WallHeight, WallThickness, blackMat);
            CreateLintelX(walls.transform, "NorthArchLintel_W", -31f, -23f, 18f, 8.2f, WallHeight, WallThickness, blackMat);
            CreateLintelX(walls.transform, "NorthArchLintel_C", -7f, 7f, 18f, 10.2f, WallHeight, WallThickness, blackMat);
            CreateLintelX(walls.transform, "NorthArchLintel_E", 23f, 31f, 18f, 8.2f, WallHeight, WallThickness, blackMat);

            // === West & East longitudinal walls separating Central Hall / Throne from side wings ===
            // X = -18 and X = 18, spanning Z = -13 to Z = 48
            // Openings: South-Wing Door [-7, 1] (8m), North-Wing Door [7, 14] (7m), Upper Throne Side Door [28, 36] (8m)
            float[] sideXs = { -18f, 18f };
            for (int i = 0; i < sideXs.Length; i++)
            {
                float wx = sideXs[i];
                string tag = i == 0 ? "West" : "East";

                CreateWallSegmentZ(walls.transform, $"{tag}Div_S", -13f, -7f, wx, WallHeight, WallThickness, blackMat);
                CreateWallSegmentZ(walls.transform, $"{tag}Div_M1", 1f, 7f, wx, WallHeight, WallThickness, blackMat);
                CreateWallSegmentZ(walls.transform, $"{tag}Div_M2", 14f, 28f, wx, WallHeight, WallThickness, blackMat);
                CreateWallSegmentZ(walls.transform, $"{tag}Div_N", 36f, 48f, wx, WallHeight, WallThickness, blackMat);

                CreateLintelZ(walls.transform, $"{tag}DoorLintel_1", -7f, 1f, wx, 7.8f, WallHeight, WallThickness, blackMat);
                CreateLintelZ(walls.transform, $"{tag}DoorLintel_2", 7f, 14f, wx, 7.8f, WallHeight, WallThickness, blackMat);
                CreateLintelZ(walls.transform, $"{tag}DoorLintel_3", 28f, 36f, wx, 8.5f, WallHeight, WallThickness, blackMat);
            }
        }

        private void BuildGrandCentralHall(Material blackMat)
        {
            var hall = new GameObject("GrandCentralHall");
            hall.transform.SetParent(transform, false);

            // Towering symmetrical pillars flanking the royal nave
            float[] zRows = { -6.5f, 2.5f, 11.5f };
            for (int i = 0; i < zRows.Length; i++)
            {
                CreateCylinder(hall.transform, $"HallPillar_L_{i}", new Vector3(-9.5f, WallHeight * 0.5f, zRows[i]), 1.35f, WallHeight, blackMat, EchoSurfaceType.Environment, 1.15f);
                CreateCylinder(hall.transform, $"HallPillar_R_{i}", new Vector3(9.5f, WallHeight * 0.5f, zRows[i]), 1.35f, WallHeight, blackMat, EchoSurfaceType.Environment, 1.15f);
            }

            // Subtle floor runner borders leading north toward the Throne Room
            CreateBox(hall.transform, "CarpetTrim_W", new Vector3(-3.4f, 0.06f, 2.5f), new Vector3(0.35f, 0.12f, 28f), blackMat, EchoSurfaceType.Nest, 1.25f);
            CreateBox(hall.transform, "CarpetTrim_E", new Vector3(3.4f, 0.06f, 2.5f), new Vector3(0.35f, 0.12f, 28f), blackMat, EchoSurfaceType.Nest, 1.25f);

            // Hanging chandelier rings high above the center hall
            CreateCylinder(hall.transform, "ChandelierChain", new Vector3(0f, 13.5f, 2.5f), 0.25f, 5.2f, blackMat, EchoSurfaceType.Environment, 1.2f);
            CreateCylinder(hall.transform, "ChandelierRing", new Vector3(0f, 10.6f, 2.5f), 3.6f, 0.45f, blackMat, EchoSurfaceType.Nest, 1.28f);

            // Two low stone benches / stealth cover blocks
            CreateBox(hall.transform, "HallBench_L", new Vector3(-13.5f, 0.65f, 2.5f), new Vector3(1.6f, 1.3f, 5.0f), blackMat, EchoSurfaceType.Environment);
            CreateBox(hall.transform, "HallBench_R", new Vector3(13.5f, 0.65f, 2.5f), new Vector3(1.6f, 1.3f, 5.0f), blackMat, EchoSurfaceType.Environment);
        }

        private void BuildWestLibraryWing(Material blackMat)
        {
            var lib = new GameObject("WestLibraryWing");
            lib.transform.SetParent(transform, false);

            // Tall bookshelves with wide aisles (>= 5m clearance)
            float[] shelfZs = { -5.5f, 10.5f };
            for (int i = 0; i < shelfZs.Length; i++)
            {
                CreateBox(lib.transform, $"Bookshelf_W_{i}", new Vector3(-37.5f, 3.6f, shelfZs[i]), new Vector3(2.0f, 7.2f, 8.2f), blackMat, EchoSurfaceType.Environment, 1.12f);
                CreateBox(lib.transform, $"Bookshelf_Mid_{i}", new Vector3(-24.8f, 3.2f, shelfZs[i]), new Vector3(1.6f, 6.4f, 6.2f), blackMat, EchoSurfaceType.Environment, 1.1f);
            }

            // Central low reading desk where the emerald ring rests nearby
            CreateBox(lib.transform, "ReadingDesk", new Vector3(-31.5f, 0.42f, 2.8f), new Vector3(4.2f, 0.84f, 2.2f), blackMat, EchoSurfaceType.Nest, 1.18f);
            CreateBox(lib.transform, "ReadingBench_S", new Vector3(-31.5f, 0.3f, 0.2f), new Vector3(3.2f, 0.6f, 0.7f), blackMat, EchoSurfaceType.Environment);
            CreateBox(lib.transform, "ReadingBench_N", new Vector3(-31.5f, 0.3f, 5.4f), new Vector3(3.2f, 0.6f, 0.7f), blackMat, EchoSurfaceType.Environment);
        }

        private void BuildEastBanquetWing(Material blackMat)
        {
            var banq = new GameObject("EastBanquetWing");
            banq.transform.SetParent(transform, false);

            // Grand long banquet table (low enough that treasure floating above is effortlessly collected)
            CreateBox(banq.transform, "BanquetTable", new Vector3(30.5f, 0.42f, 2.5f), new Vector3(3.2f, 0.84f, 16.5f), blackMat, EchoSurfaceType.Nest, 1.16f);

            // Side benches along the table (with comfortable walking room)
            CreateBox(banq.transform, "BanquetBench_W", new Vector3(26.4f, 0.3f, 2.5f), new Vector3(0.85f, 0.6f, 13.5f), blackMat, EchoSurfaceType.Environment);
            CreateBox(banq.transform, "BanquetBench_E", new Vector3(34.6f, 0.3f, 2.5f), new Vector3(0.85f, 0.6f, 13.5f), blackMat, EchoSurfaceType.Environment);

            // Grand stone fireplace hearth built along the east outer wall
            CreateBox(banq.transform, "FireplaceBase", new Vector3(41.8f, 2.4f, 2.5f), new Vector3(3.0f, 4.8f, 7.6f), blackMat, EchoSurfaceType.Environment, 1.18f);
            CreateBox(banq.transform, "FireplaceChimney", new Vector3(42.5f, 10.2f, 2.5f), new Vector3(2.2f, 11.4f, 4.2f), blackMat, EchoSurfaceType.Environment, 1.12f);

            // Wing columns for vertical scale
            CreateCylinder(banq.transform, "BanquetPillar_S", new Vector3(37.5f, WallHeight * 0.5f, -7.5f), 1.05f, WallHeight, blackMat, EchoSurfaceType.Environment);
            CreateCylinder(banq.transform, "BanquetPillar_N", new Vector3(37.5f, WallHeight * 0.5f, 12.5f), 1.05f, WallHeight, blackMat, EchoSurfaceType.Environment);
        }

        private void BuildNorthGalleryWing(Material blackMat)
        {
            var gal = new GameObject("NorthGalleryWing");
            gal.transform.SetParent(transform, false);

            // Royal portrait/statue plinths leading up to the scepter pedestal
            CreateCylinder(gal.transform, "GalleryPlinth_Main", new Vector3(-32.0f, 0.4f, 34.0f), 1.5f, 0.8f, blackMat, EchoSurfaceType.Nest, 1.25f);
            CreateCylinder(gal.transform, "GalleryColumn_NW", new Vector3(-24.5f, WallHeight * 0.5f, 27.5f), 1.15f, WallHeight, blackMat, EchoSurfaceType.Environment);
            CreateCylinder(gal.transform, "GalleryColumn_NE", new Vector3(-24.5f, WallHeight * 0.5f, 40.5f), 1.15f, WallHeight, blackMat, EchoSurfaceType.Environment);
            CreateBox(gal.transform, "DisplayCase_W", new Vector3(-40.5f, 1.4f, 32f), new Vector3(2.2f, 2.8f, 6.4f), blackMat, EchoSurfaceType.Environment);
        }

        private void BuildNorthArmoryWing(Material blackMat)
        {
            var arm = new GameObject("NorthArmoryWing");
            arm.transform.SetParent(transform, false);

            // Weapon rack silhouettes & shield plinth
            CreateBox(arm.transform, "WeaponRack_1", new Vector3(27.5f, 1.8f, 41.5f), new Vector3(6.5f, 3.6f, 0.9f), blackMat, EchoSurfaceType.Environment, 1.12f);
            CreateBox(arm.transform, "WeaponRack_2", new Vector3(40.0f, 1.8f, 32.5f), new Vector3(0.9f, 3.6f, 7.2f), blackMat, EchoSurfaceType.Environment, 1.12f);
            CreateBox(arm.transform, "ArmoryChest_1", new Vector3(25.5f, 0.65f, 26.0f), new Vector3(3.2f, 1.3f, 1.8f), blackMat, EchoSurfaceType.Environment);
            CreateCylinder(arm.transform, "ShieldPedestal", new Vector3(32.0f, 0.4f, 33.0f), 1.45f, 0.8f, blackMat, EchoSurfaceType.Nest, 1.25f);
            CreateCylinder(arm.transform, "ArmoryColumn", new Vector3(24.5f, WallHeight * 0.5f, 36.5f), 1.15f, WallHeight, blackMat, EchoSurfaceType.Environment);
        }

        private void BuildThroneRoom(Material blackMat)
        {
            NestCenter = new Vector3(0f, 0.75f, 36.5f);
            OwlHomePosition = NestCenter + Vector3.up * 2.8f;

            var throneRoot = new GameObject("PrinceThroneRoom");
            throneRoot.transform.SetParent(transform, false);

            // Low raised Royal Dais (y = 0..0.75, size 22x12)
            CreateBox(throneRoot.transform, "RoyalDais", new Vector3(0f, 0.375f, 36.5f), new Vector3(22f, 0.75f, 12f), blackMat, EchoSurfaceType.Nest, 1.16f);

            // 3 smooth walkable ramps (South main stair-ramp, West & East flank ramps)
            // Exact slope: rise 0.75m over run 4.8m => 8.88 degrees
            const float rise = 0.75f;
            const float run = 4.8f;
            const float rampThick = 0.36f;
            float slopeLen = Mathf.Sqrt(rise * rise + run * run);
            float angleDeg = Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
            float midY = (rise * 0.5f) - (rampThick * 0.5f * Mathf.Cos(angleDeg * Mathf.Deg2Rad));

            var southRamp = CreateBox(throneRoot.transform, "DaisRamp_South", new Vector3(0f, midY, 30.5f - run * 0.5f), new Vector3(9.6f, rampThick, slopeLen), blackMat, EchoSurfaceType.Nest, 1.16f);
            southRamp.transform.localRotation = Quaternion.Euler(-angleDeg, 0f, 0f);

            var westRamp = CreateBox(throneRoot.transform, "DaisRamp_West", new Vector3(-11f - run * 0.5f, midY, 36.5f), new Vector3(slopeLen, rampThick, 6.2f), blackMat, EchoSurfaceType.Nest, 1.14f);
            westRamp.transform.localRotation = Quaternion.Euler(0f, 0f, angleDeg);

            var eastRamp = CreateBox(throneRoot.transform, "DaisRamp_East", new Vector3(11f + run * 0.5f, midY, 36.5f), new Vector3(slopeLen, rampThick, 6.2f), blackMat, EchoSurfaceType.Nest, 1.14f);
            eastRamp.transform.localRotation = Quaternion.Euler(0f, 0f, -angleDeg);

            // Monumental Throne of the Prince Owl at the north edge of the dais
            Vector3 tPos = new Vector3(0f, 0.75f, 40.8f);
            CreateBox(throneRoot.transform, "ThroneSeat", tPos + new Vector3(0f, 0.65f, 0f), new Vector3(3.4f, 1.3f, 2.2f), blackMat, EchoSurfaceType.Nest, 1.28f);
            CreateBox(throneRoot.transform, "ThroneBack", tPos + new Vector3(0f, 3.3f, 0.9f), new Vector3(3.6f, 6.6f, 0.8f), blackMat, EchoSurfaceType.Nest, 1.32f);
            CreateBox(throneRoot.transform, "ThroneArm_L", tPos + new Vector3(-1.6f, 1.35f, -0.1f), new Vector3(0.55f, 1.4f, 2.2f), blackMat, EchoSurfaceType.Nest, 1.22f);
            CreateBox(throneRoot.transform, "ThroneArm_R", tPos + new Vector3(1.6f, 1.35f, -0.1f), new Vector3(0.55f, 1.4f, 2.2f), blackMat, EchoSurfaceType.Nest, 1.22f);

            // Towering backdrop pillars framing the royal throne
            CreateCylinder(throneRoot.transform, "ThronePillar_L", new Vector3(-8.2f, WallHeight * 0.5f, 42.5f), 1.65f, WallHeight, blackMat, EchoSurfaceType.Environment, 1.18f);
            CreateCylinder(throneRoot.transform, "ThronePillar_R", new Vector3(8.2f, WallHeight * 0.5f, 42.5f), 1.65f, WallHeight, blackMat, EchoSurfaceType.Environment, 1.18f);
            CreateCylinder(throneRoot.transform, "ThronePillar_FL", new Vector3(-13.5f, WallHeight * 0.5f, 24.5f), 1.35f, WallHeight, blackMat, EchoSurfaceType.Environment, 1.12f);
            CreateCylinder(throneRoot.transform, "ThronePillar_FR", new Vector3(13.5f, WallHeight * 0.5f, 24.5f), 1.35f, WallHeight, blackMat, EchoSurfaceType.Environment, 1.12f);
        }

        private void BuildScatteredTreasures(Material blackMat, Material waveRingMat)
        {
            var treasureRoot = new GameObject("CastleTreasures");
            treasureRoot.transform.SetParent(transform, false);

            // 7 royal treasures scattered across all wings of the Prince Owl's castle
            (string name, Vector3 pos, PrimitiveType shape, Vector3 scale)[] items =
            {
                ("Prensin Tacı",   new Vector3(0.0f, 1.65f, 36.8f),   PrimitiveType.Cylinder, new Vector3(0.68f, 0.28f, 0.68f)),
                ("Altın Kadeh",    new Vector3(30.5f, 1.45f, 2.5f),   PrimitiveType.Cylinder, new Vector3(0.48f, 0.52f, 0.48f)),
                ("Zümrüt Yüzük",   new Vector3(-31.5f, 1.45f, 2.8f),  PrimitiveType.Sphere,   new Vector3(0.58f, 0.58f, 0.58f)),
                ("Kraliyet Asası", new Vector3(-32.0f, 1.55f, 34.0f), PrimitiveType.Cylinder, new Vector3(0.26f, 0.92f, 0.26f)),
                ("Yakut Kalkan",   new Vector3(32.0f, 1.55f, 33.0f),  PrimitiveType.Cube,     new Vector3(0.76f, 0.82f, 0.24f)),
                ("Gümüş Sandık",   new Vector3(-30.5f, 1.25f, -26.5f),PrimitiveType.Cube,     new Vector3(0.78f, 0.52f, 0.56f)),
                ("Antik Tılsım",   new Vector3(30.5f, 1.25f, -26.5f), PrimitiveType.Cube,     new Vector3(0.54f, 0.68f, 0.28f)),
            };

            for (int i = 0; i < items.Length; i++)
            {
                var def = items[i];
                var go = GameObject.CreatePrimitive(def.shape);
                go.name = $"Treasure_{i + 1}_{def.name}";
                go.transform.SetParent(treasureRoot.transform, false);
                go.transform.position = def.pos;
                go.transform.localScale = def.scale;

                var mr = go.GetComponent<MeshRenderer>();
                mr.sharedMaterial = blackMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;

                var col = go.GetComponent<Collider>();
                if (col != null) col.isTrigger = false;

                var echo = go.AddComponent<EchoTarget>();
                echo.surfaceType = EchoSurfaceType.Treasure;
                echo.dotBrightness = 2.2f;
                echo.dotSizeScale = 1.5f;

                var tr = go.AddComponent<NestTreasure>();
                tr.Initialize(def.name, def.pos, waveRingMat, i * 0.95f);
                Treasures.Add(tr);
            }
        }

        private void BuildPatrolWaypoints()
        {
            // Wide sweeping patrol route across all wings of the castle through open archways
            OwlPatrolWaypoints.Add(new Vector3(0f, 4.0f, 34f));      // Throne Room
            OwlPatrolWaypoints.Add(new Vector3(0f, 4.2f, 12f));      // North Grand Hall
            OwlPatrolWaypoints.Add(new Vector3(26f, 3.8f, 10f));     // East Banquet Hall
            OwlPatrolWaypoints.Add(new Vector3(26f, 4.0f, 30f));     // NE Armory
            OwlPatrolWaypoints.Add(new Vector3(0f, 4.2f, 22f));      // Throne Approach
            OwlPatrolWaypoints.Add(new Vector3(-28f, 3.8f, 30f));    // NW Gallery
            OwlPatrolWaypoints.Add(new Vector3(-28f, 3.8f, 3f));     // West Library
            OwlPatrolWaypoints.Add(new Vector3(-25f, 4.0f, -24f));   // SW Courtyard
            OwlPatrolWaypoints.Add(new Vector3(0f, 4.2f, -20f));     // Courtyard Center
            OwlPatrolWaypoints.Add(new Vector3(25f, 4.0f, -24f));    // SE Courtyard
            OwlPatrolWaypoints.Add(new Vector3(0f, 4.2f, -3f));      // Central Hall
        }

        private static void CreateWallSegmentX(Transform parent, string name, float xMin, float xMax, float z, float height, float thickness, Material mat)
        {
            float len = xMax - xMin;
            if (len <= 0.05f) return;
            CreateBox(parent, name, new Vector3((xMin + xMax) * 0.5f, height * 0.5f, z), new Vector3(len, height, thickness), mat, EchoSurfaceType.Environment);
        }

        private static void CreateLintelX(Transform parent, string name, float xMin, float xMax, float z, float bottomY, float topY, float thickness, Material mat)
        {
            float len = xMax - xMin;
            float h = topY - bottomY;
            if (len <= 0.05f || h <= 0.05f) return;
            CreateBox(parent, name, new Vector3((xMin + xMax) * 0.5f, bottomY + h * 0.5f, z), new Vector3(len, h, thickness), mat, EchoSurfaceType.Environment, 1.12f);
        }

        private static void CreateWallSegmentZ(Transform parent, string name, float zMin, float zMax, float x, float height, float thickness, Material mat)
        {
            float len = zMax - zMin;
            if (len <= 0.05f) return;
            CreateBox(parent, name, new Vector3(x, height * 0.5f, (zMin + zMax) * 0.5f), new Vector3(thickness, height, len), mat, EchoSurfaceType.Environment);
        }

        private static void CreateLintelZ(Transform parent, string name, float zMin, float zMax, float x, float bottomY, float topY, float thickness, Material mat)
        {
            float len = zMax - zMin;
            float h = topY - bottomY;
            if (len <= 0.05f || h <= 0.05f) return;
            CreateBox(parent, name, new Vector3(x, bottomY + h * 0.5f, (zMin + zMax) * 0.5f), new Vector3(thickness, h, len), mat, EchoSurfaceType.Environment, 1.12f);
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

