using System.Collections.Generic;
using UnityEngine;
using Yanki.Core;

namespace Yanki.Levels.DarkNestLevel
{
    /// <summary>
    /// Builds the large pitch-black royal castle of the Prince Owl:
    /// south entry arch -> grand courtyard with fountain -> central hall with
    /// West Library & East Banquet wings -> north Throne Room with NW Gallery & NE Armory -> north escape gate.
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
        public CodeGatePortcullis CodeGate { get; private set; }
        public int[] GateCodeDigits { get; private set; } = new int[4];
        public Color[] CodeDigitColors { get; private set; } =
        {
            new Color(0.25f, 1.00f, 0.42f, 1f), // 1. Rakam: Parlak Yeşil
            new Color(1.00f, 0.86f, 0.22f, 1f), // 2. Rakam: Altın Sarı
            new Color(0.86f, 0.36f, 1.00f, 1f), // 3. Rakam: Neon Mor
            new Color(0.25f, 0.95f, 1.00f, 1f), // 4. Rakam: Turkuaz
        };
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
            BuildEntryGate(blackMat);
            BuildCourtyard(blackMat);
            BuildHiddenCodeDigits(blackMat);
            BuildInteriorWallsAndArches(blackMat);
            BuildCodeGatePortcullis(blackMat);
            BuildGrandCentralHall(blackMat);
            BuildWestLibraryWing(blackMat);
            BuildEastBanquetWing(blackMat);
            BuildNorthGalleryWing(blackMat);
            BuildNorthArmoryWing(blackMat);
            BuildThroneRoom(blackMat);
            BuildNorthExitGate(blackMat, waveRingMat);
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

        private void BuildEntryGate(Material blackMat)
        {
            Vector3 entryPos = new Vector3(0f, 0f, -41.5f);
            var gateRoot = new GameObject("SouthEntryArch");
            gateRoot.transform.SetParent(transform, false);

            // Monumental sealed entrance arch at the south wall where the player begins
            CreateCylinder(gateRoot.transform, "EntryTower_L", entryPos + new Vector3(-4.2f, 5.0f, 0.2f), 1.35f, 10.0f, blackMat, EchoSurfaceType.Environment, 1.15f);
            CreateCylinder(gateRoot.transform, "EntryTower_R", entryPos + new Vector3(4.2f, 5.0f, 0.2f), 1.35f, 10.0f, blackMat, EchoSurfaceType.Environment, 1.15f);
            CreateBox(gateRoot.transform, "EntryLintel", entryPos + new Vector3(0f, 9.2f, 0.2f), new Vector3(10.8f, 1.8f, 1.9f), blackMat, EchoSurfaceType.Environment, 1.18f);

            for (int i = -4; i <= 4; i += 2)
            {
                CreateBox(gateRoot.transform, $"EntryMerlon_{i}", entryPos + new Vector3(i, 10.7f, 0.2f), new Vector3(1.1f, 1.4f, 1.6f), blackMat, EchoSurfaceType.Environment, 1.2f);
            }

            // Sealed iron bars behind the spawn point
            var portcullis = new GameObject("EntryIronGrille");
            portcullis.transform.SetParent(gateRoot.transform, false);
            portcullis.transform.position = entryPos + new Vector3(0f, 0f, 0.2f);

            var blockCol = portcullis.AddComponent<BoxCollider>();
            blockCol.center = new Vector3(0f, 3.2f, 0f);
            blockCol.size = new Vector3(5.8f, 6.4f, 0.06f);

            for (int b = -3; b <= 3; b++)
            {
                float bx = b * 0.80f;
                CreateBox(portcullis.transform, $"EntryBar_{b}", portcullis.transform.position + new Vector3(bx, 3.35f, 0f), new Vector3(0.14f, 6.0f, 0.20f), blackMat, EchoSurfaceType.Environment, 1.22f);
                var spike = CreateBox(portcullis.transform, $"EntrySpike_{b}", portcullis.transform.position + new Vector3(bx, 0.22f, 0f), new Vector3(0.13f, 0.44f, 0.18f), blackMat, EchoSurfaceType.Environment, 1.25f);
                spike.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            }
            float[] crossYs = { 1.15f, 2.75f, 4.35f, 5.95f };
            for (int r = 0; r < crossYs.Length; r++)
            {
                CreateBox(portcullis.transform, $"EntryCross_{r}", portcullis.transform.position + new Vector3(0f, crossYs[r], 0f), new Vector3(5.7f, 0.16f, 0.24f), blackMat, EchoSurfaceType.Environment, 1.24f);
            }
        }

        private void BuildNorthExitGate(Material blackMat, Material waveRingMat)
        {
            ExitPosition = new Vector3(0f, 0f, 45.6f);
            var gateRoot = new GameObject("NorthEscapeGate");
            gateRoot.transform.SetParent(transform, false);

            // Monumental castle portcullis arch at the far north end behind the Throne Room
            CreateCylinder(gateRoot.transform, "ExitTower_L", ExitPosition + new Vector3(-4.2f, 5.0f, 0.2f), 1.35f, 10.0f, blackMat, EchoSurfaceType.Environment, 1.18f);
            CreateCylinder(gateRoot.transform, "ExitTower_R", ExitPosition + new Vector3(4.2f, 5.0f, 0.2f), 1.35f, 10.0f, blackMat, EchoSurfaceType.Environment, 1.18f);
            CreateBox(gateRoot.transform, "ExitLintel", ExitPosition + new Vector3(0f, 9.2f, 0.2f), new Vector3(10.8f, 1.8f, 1.9f), blackMat, EchoSurfaceType.Environment, 1.22f);

            for (int i = -4; i <= 4; i += 2)
            {
                CreateBox(gateRoot.transform, $"ExitMerlon_{i}", ExitPosition + new Vector3(i, 10.7f, 0.2f), new Vector3(1.1f, 1.4f, 1.6f), blackMat, EchoSurfaceType.Environment, 1.24f);
            }

            // Iron Portcullis grille sealing the north escape arch until enough treasures are stolen
            var portcullis = new GameObject("IronPortcullis");
            portcullis.transform.SetParent(gateRoot.transform, false);
            portcullis.transform.position = ExitPosition + new Vector3(0f, 0f, 0.1f);

            var blockCol = portcullis.AddComponent<BoxCollider>();
            blockCol.center = new Vector3(0f, 3.2f, 0f);
            blockCol.size = new Vector3(5.8f, 6.4f, 0.06f);

            for (int b = -3; b <= 3; b++)
            {
                float bx = b * 0.80f;
                CreateBox(portcullis.transform, $"PortcullisBar_{b}", portcullis.transform.position + new Vector3(bx, 3.35f, 0f), new Vector3(0.14f, 6.0f, 0.20f), blackMat, EchoSurfaceType.ExitGate, 1.48f);
                var spike = CreateBox(portcullis.transform, $"PortcullisSpike_{b}", portcullis.transform.position + new Vector3(bx, 0.22f, 0f), new Vector3(0.13f, 0.44f, 0.18f), blackMat, EchoSurfaceType.ExitGate, 1.56f);
                spike.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            }
            float[] crossYs = { 1.15f, 2.75f, 4.35f, 5.95f };
            for (int r = 0; r < crossYs.Length; r++)
            {
                CreateBox(portcullis.transform, $"PortcullisCross_{r}", portcullis.transform.position + new Vector3(0f, crossYs[r], 0f), new Vector3(5.7f, 0.16f, 0.24f), blackMat, EchoSurfaceType.ExitGate, 1.52f);
            }

            var exitMarker = new GameObject("ExitZone");
            exitMarker.transform.SetParent(gateRoot.transform, false);
            exitMarker.transform.position = ExitPosition + Vector3.up * 0.05f;
            var echo = exitMarker.AddComponent<EchoTarget>();
            echo.surfaceType = EchoSurfaceType.ExitGate;
            echo.dotBrightness = 2.0f;
            ExitZone = exitMarker.AddComponent<LevelExitZone>();
            ExitZone.Initialize(waveRingMat);
            ExitZone.AttachPortcullis(portcullis.transform, blockCol);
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

            // Arched wall buttresses lining the courtyard outer walls
            float[] yardButtZs = { -35f, -26.5f, -18f };
            for (int i = 0; i < yardButtZs.Length; i++)
            {
                CreateWallButtress(yard.transform, $"YardButtress_W_{i}", new Vector3(MinX + 0.45f, 0f, yardButtZs[i]), 90f, blackMat);
                CreateWallButtress(yard.transform, $"YardButtress_E_{i}", new Vector3(MaxX - 0.45f, 0f, yardButtZs[i]), -90f, blackMat);
            }

            // Two royal sentinel knight suits greeting entrants at the castle keep approach
            CreateKnightArmor(yard.transform, "YardKnight_L", new Vector3(-8.8f, 0f, -16.8f), 180f, blackMat);
            CreateKnightArmor(yard.transform, "YardKnight_R", new Vector3(8.8f, 0f, -16.8f), 180f, blackMat);
        }

        private void BuildHiddenCodeDigits(Material blackMat)
        {
            var codeRoot = new GameObject("Part1_HiddenCodeDigits");
            codeRoot.transform.SetParent(transform, false);

            // Generate 4-digit code (distinct or random 0-9) for Part 1 puzzle
            for (int i = 0; i < 4; i++)
            {
                GateCodeDigits[i] = Random.Range(0, 10);
            }

            // 4 courtyard wall locations — 100% pitch-black until scanned with F!
            // 1. Yeşil (West courtyard wall facing East)
            CreateHiddenSonarDigit(codeRoot.transform, "Digit_1_Green", GateCodeDigits[0], CodeDigitColors[0],
                new Vector3(MinX + 0.25f, 3.0f, -30.5f), Quaternion.Euler(0f, -90f, 0f), blackMat);

            // 2. Altın Sarı (SW Keep wall facing South toward courtyard)
            CreateHiddenSonarDigit(codeRoot.transform, "Digit_2_Gold", GateCodeDigits[1], CodeDigitColors[1],
                new Vector3(-13.5f, 3.2f, -13.95f), Quaternion.Euler(0f, 0f, 0f), blackMat);

            // 3. Neon Mor (SE Keep wall facing South toward courtyard)
            CreateHiddenSonarDigit(codeRoot.transform, "Digit_3_Purple", GateCodeDigits[2], CodeDigitColors[2],
                new Vector3(13.5f, 3.2f, -13.95f), Quaternion.Euler(0f, 0f, 0f), blackMat);

            // 4. Turkuaz (East courtyard wall facing West)
            CreateHiddenSonarDigit(codeRoot.transform, "Digit_4_Cyan", GateCodeDigits[3], CodeDigitColors[3],
                new Vector3(MaxX - 0.25f, 3.0f, -30.5f), Quaternion.Euler(0f, 90f, 0f), blackMat);
        }

        private static void CreateHiddenSonarDigit(Transform parent, string name, int digit, Color color, Vector3 centerPos, Quaternion rot, Material blackMat)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = centerPos;
            root.transform.rotation = rot;

            // 7-segment layout: a(top), b(top-right), c(bot-right), d(bot), e(bot-left), f(top-left), g(mid)
            bool[][] segMap =
            {
                new[] { true,  true,  true,  true,  true,  true,  false }, // 0
                new[] { false, true,  true,  false, false, false, false }, // 1
                new[] { true,  true,  false, true,  true,  false, true  }, // 2
                new[] { true,  true,  true,  true,  false, false, true  }, // 3
                new[] { false, true,  true,  false, false, true,  true  }, // 4
                new[] { true,  false, true,  true,  false, true,  true  }, // 5
                new[] { true,  false, true,  true,  true,  true,  true  }, // 6
                new[] { true,  true,  true,  false, false, false, false }, // 7
                new[] { true,  true,  true,  true,  true,  true,  true  }, // 8
                new[] { true,  true,  true,  true,  false, true,  true  }, // 9
            };

            float w = 1.05f;
            float h = 0.95f;
            float barThick = 0.24f;
            float barDepth = 0.22f;

            (Vector3 pos, Vector3 scale)[] segGeoms =
            {
                (new Vector3(0f,     h,  0f), new Vector3(w, barThick, barDepth)), // a
                (new Vector3(w*0.5f, h*0.5f, 0f), new Vector3(barThick, h, barDepth)), // b
                (new Vector3(w*0.5f,-h*0.5f, 0f), new Vector3(barThick, h, barDepth)), // c
                (new Vector3(0f,    -h,  0f), new Vector3(w, barThick, barDepth)), // d
                (new Vector3(-w*0.5f,-h*0.5f,0f), new Vector3(barThick, h, barDepth)), // e
                (new Vector3(-w*0.5f, h*0.5f,0f), new Vector3(barThick, h, barDepth)), // f
                (new Vector3(0f,     0f, 0f), new Vector3(w, barThick, barDepth)), // g
            };

            bool[] activeSegs = segMap[Mathf.Clamp(digit, 0, 9)];
            for (int s = 0; s < 7; s++)
            {
                if (!activeSegs[s]) continue;
                var seg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                seg.name = $"Seg_{s}";
                seg.transform.SetParent(root.transform, false);
                seg.transform.localPosition = segGeoms[s].pos;
                seg.transform.localScale = segGeoms[s].scale;

                var mr = seg.GetComponent<MeshRenderer>();
                mr.sharedMaterial = blackMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;

                var echo = seg.AddComponent<EchoTarget>();
                echo.surfaceType = EchoSurfaceType.Environment;
                echo.dotBrightness = 2.15f;
                echo.dotSizeScale = 1.45f;
                echo.useCustomColor = true;
                echo.customColor = color;
            }
        }

        private void BuildCodeGatePortcullis(Material blackMat)
        {
            var gateObj = new GameObject("Part1_CodePortcullis");
            gateObj.transform.SetParent(transform, false);
            gateObj.transform.position = new Vector3(0f, 0f, -13f);

            // Seal West & East courtyard side arches with fixed iron bars so the coded main gate is the key entrance
            float[] sideCenters = { -25f, 25f };
            for (int sc = 0; sc < sideCenters.Length; sc++)
            {
                float cx = sideCenters[sc];
                var sideSeal = new GameObject($"SideArchGrille_{sc}");
                sideSeal.transform.SetParent(gateObj.transform, false);
                sideSeal.transform.position = new Vector3(cx, 0f, -13f);
                var sideCol = sideSeal.AddComponent<BoxCollider>();
                sideCol.center = new Vector3(0f, 4.1f, 0f);
                sideCol.size = new Vector3(8.0f, 8.2f, 0.2f);
                for (float bx = -3.2f; bx <= 3.21f; bx += 0.8f)
                {
                    CreateBox(sideSeal.transform, $"SideBar_{bx:F1}", new Vector3(cx + bx, 4.1f, -13f), new Vector3(0.14f, 8.2f, 0.22f), blackMat, EchoSurfaceType.Environment, 1.25f);
                }
            }

            // Moving central iron portcullis (x in [-6, 6], z = -13)
            var portcullis = new GameObject("CodePortcullisGrille");
            portcullis.transform.SetParent(gateObj.transform, false);
            portcullis.transform.position = new Vector3(0f, 0f, -13f);

            var blockCol = portcullis.AddComponent<BoxCollider>();
            blockCol.center = new Vector3(0f, 4.6f, 0f);
            blockCol.size = new Vector3(12.0f, 9.2f, 0.10f);

            for (float bx = -5.2f; bx <= 5.21f; bx += 0.86f)
            {
                CreateBox(portcullis.transform, $"CodeBar_{bx:F1}", new Vector3(bx, 4.7f, -13f), new Vector3(0.16f, 8.9f, 0.24f), blackMat, EchoSurfaceType.ExitGate, 1.45f);
                var spike = CreateBox(portcullis.transform, $"CodeSpike_{bx:F1}", new Vector3(bx, 0.25f, -13f), new Vector3(0.14f, 0.50f, 0.20f), blackMat, EchoSurfaceType.ExitGate, 1.55f);
                spike.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            }
            float[] crossYs = { 1.4f, 3.3f, 5.2f, 7.1f };
            for (int r = 0; r < crossYs.Length; r++)
            {
                CreateBox(portcullis.transform, $"CodeCross_{r}", new Vector3(0f, crossYs[r], -13f), new Vector3(11.6f, 0.18f, 0.28f), blackMat, EchoSurfaceType.ExitGate, 1.5f);
            }

            // Keypad pedestal right beside the left gate tower
            Vector3 keypadPos = new Vector3(-5.6f, 0f, -14.8f);
            CreateBox(gateObj.transform, "KeypadPedestal", keypadPos + Vector3.up * 0.65f, new Vector3(0.65f, 1.30f, 0.65f), blackMat, EchoSurfaceType.ExitGate, 1.55f);
            var padTop = CreateBox(gateObj.transform, "KeypadScreen", keypadPos + new Vector3(0f, 1.38f, -0.05f), new Vector3(0.46f, 0.34f, 0.42f), blackMat, EchoSurfaceType.ExitGate, 1.9f);
            padTop.transform.localRotation = Quaternion.Euler(-25f, 0f, 0f);

            CodeGate = gateObj.AddComponent<CodeGatePortcullis>();
            CodeGate.Initialize(portcullis.transform, blockCol, new Vector3(0f, 1.2f, -13f), keypadPos + Vector3.up * 1.2f);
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

            const float balconyY = 4.8f;
            const float deckThick = 0.40f;
            float deckCenterY = balconyY - deckThick * 0.5f;

            // Towering symmetrical pillars framing the royal nave & supporting the upper balconies
            float[] zRows = { -6.5f, 11.5f };
            for (int i = 0; i < zRows.Length; i++)
            {
                CreateCylinder(hall.transform, $"HallPillar_L_{i}", new Vector3(-11.2f, WallHeight * 0.5f, zRows[i]), 1.15f, WallHeight, blackMat, EchoSurfaceType.Environment, 1.15f);
                CreateCylinder(hall.transform, $"HallPillar_R_{i}", new Vector3(11.2f, WallHeight * 0.5f, zRows[i]), 1.15f, WallHeight, blackMat, EchoSurfaceType.Environment, 1.15f);
            }

            // Subtle floor runner borders leading north toward the Throne Room
            CreateBox(hall.transform, "CarpetTrim_W", new Vector3(-3.4f, 0.06f, 2.5f), new Vector3(0.35f, 0.12f, 28f), blackMat, EchoSurfaceType.Nest, 1.25f);
            CreateBox(hall.transform, "CarpetTrim_E", new Vector3(3.4f, 0.06f, 2.5f), new Vector3(0.35f, 0.12f, 28f), blackMat, EchoSurfaceType.Nest, 1.25f);

            // Hanging chandelier rings high above the central skybridge
            CreateCylinder(hall.transform, "ChandelierChain", new Vector3(0f, 13.5f, 2.5f), 0.25f, 5.2f, blackMat, EchoSurfaceType.Environment, 1.2f);
            CreateCylinder(hall.transform, "ChandelierRing", new Vector3(0f, 10.6f, 2.5f), 3.6f, 0.45f, blackMat, EchoSurfaceType.Nest, 1.28f);

            // === 2ND FLOOR BALCONY GALLERIES (West & East) ===
            // Leaves side-wing ground doors completely open underneath (4.4m headroom!)
            CreateBox(hall.transform, "BalconyDeck_West", new Vector3(-14.3f, deckCenterY, 2.5f), new Vector3(5.8f, deckThick, 29.4f), blackMat, EchoSurfaceType.Nest, 1.15f);
            CreateBox(hall.transform, "BalconyDeck_East", new Vector3(14.3f, deckCenterY, 2.5f), new Vector3(5.8f, deckThick, 29.4f), blackMat, EchoSurfaceType.Nest, 1.15f);

            // === CENTRAL SKYBRIDGE connecting West & East balconies (z in [0.1, 4.9]) ===
            CreateBox(hall.transform, "CentralSkybridge", new Vector3(0f, deckCenterY, 2.5f), new Vector3(22.8f, deckThick, 4.8f), blackMat, EchoSurfaceType.Nest, 1.22f);

            // Four sculpted bridge piers supporting the span underneath
            CreateCylinder(hall.transform, "BridgePier_WL", new Vector3(-9.4f, (balconyY - deckThick) * 0.5f, 0.65f), 0.62f, balconyY - deckThick, blackMat, EchoSurfaceType.Environment, 1.15f);
            CreateCylinder(hall.transform, "BridgePier_WR", new Vector3(-9.4f, (balconyY - deckThick) * 0.5f, 4.35f), 0.62f, balconyY - deckThick, blackMat, EchoSurfaceType.Environment, 1.15f);
            CreateCylinder(hall.transform, "BridgePier_EL", new Vector3(9.4f, (balconyY - deckThick) * 0.5f, 0.65f), 0.62f, balconyY - deckThick, blackMat, EchoSurfaceType.Environment, 1.15f);
            CreateCylinder(hall.transform, "BridgePier_ER", new Vector3(9.4f, (balconyY - deckThick) * 0.5f, 4.35f), 0.62f, balconyY - deckThick, blackMat, EchoSurfaceType.Environment, 1.15f);

            // Balcony guardrails with clear open junction onto the central skybridge (z in [0.1, 4.9])
            CreateBalconyRailingZ(hall.transform, "WestRail_S", -11.55f, -12.0f, 0.1f, balconyY, blackMat);
            CreateBalconyRailingZ(hall.transform, "WestRail_N", -11.55f, 4.9f, 17.0f, balconyY, blackMat);
            CreateBalconyRailingZ(hall.transform, "EastRail_S", 11.55f, -12.0f, 0.1f, balconyY, blackMat);
            CreateBalconyRailingZ(hall.transform, "EastRail_N", 11.55f, 4.9f, 17.0f, balconyY, blackMat);

            // Skybridge railings (North full length; South open where twin staircases arrive at |x| in [7.2, 10.6])
            CreateBalconyRailingX(hall.transform, "BridgeRail_North", 4.72f, -11.4f, 11.4f, balconyY, blackMat);
            CreateBalconyRailingX(hall.transform, "BridgeRail_SouthC", 0.28f, -7.2f, 7.2f, balconyY, blackMat);

            // === TWIN GRAND STAIRCASES climbing from floor (z=-9.8, y=0) to bridge junction (z=0.1, y=4.8) ===
            CreateWalkableStaircase(hall.transform, "GrandStair_West", -8.9f, 3.4f, -9.8f, 0.1f, balconyY, blackMat);
            CreateWalkableStaircase(hall.transform, "GrandStair_East", 8.9f, 3.4f, -9.8f, 0.1f, balconyY, blackMat);

            // Upper balcony treasure pedestals (West & East north alcoves)
            CreateCylinder(hall.transform, "BalconyPedestal_W", new Vector3(-14.3f, balconyY + 0.40f, 14.2f), 1.15f, 0.80f, blackMat, EchoSurfaceType.Nest, 1.28f);
            CreateCylinder(hall.transform, "BalconyPedestal_E", new Vector3(14.3f, balconyY + 0.40f, 14.2f), 1.15f, 0.80f, blackMat, EchoSurfaceType.Nest, 1.28f);

            // Low stealth benches tucked neatly under the north balcony alcoves
            CreateBox(hall.transform, "HallBench_L", new Vector3(-14.2f, 0.65f, 11.5f), new Vector3(1.5f, 1.3f, 4.4f), blackMat, EchoSurfaceType.Environment);
            CreateBox(hall.transform, "HallBench_R", new Vector3(14.2f, 0.65f, 11.5f), new Vector3(1.5f, 1.3f, 4.4f), blackMat, EchoSurfaceType.Environment);

            // Arched wall buttresses along the upper side walls of the hall
            float[] buttZs = { -9.5f, 3.8f, 15.8f };
            for (int i = 0; i < buttZs.Length; i++)
            {
                CreateWallButtress(hall.transform, $"HallButtress_W_{i}", new Vector3(-17.0f, 0f, buttZs[i]), 90f, blackMat);
                CreateWallButtress(hall.transform, $"HallButtress_E_{i}", new Vector3(17.0f, 0f, buttZs[i]), -90f, blackMat);
            }

            // Suits of knight armor standing sentinel along the grand hall nave & upper balconies
            CreateKnightArmor(hall.transform, "HallKnight_SW", new Vector3(-5.8f, 0f, -6.5f), 90f, blackMat);
            CreateKnightArmor(hall.transform, "HallKnight_SE", new Vector3(5.8f, 0f, -6.5f), -90f, blackMat);
            CreateKnightArmor(hall.transform, "HallKnight_NW", new Vector3(-5.8f, 0f, 11.5f), 90f, blackMat);
            CreateKnightArmor(hall.transform, "HallKnight_NE", new Vector3(5.8f, 0f, 11.5f), -90f, blackMat);
            CreateKnightArmor(hall.transform, "BalconyKnight_W", new Vector3(-14.3f, balconyY, -8.5f), 180f, blackMat);
            CreateKnightArmor(hall.transform, "BalconyKnight_E", new Vector3(14.3f, balconyY, -8.5f), 180f, blackMat);
        }

        private void BuildWestLibraryWing(Material blackMat)
        {
            var lib = new GameObject("WestLibraryWing");
            lib.transform.SetParent(transform, false);

            // Tall arched bookshelves with visible shelf ledges & wide aisles (>= 5m clearance)
            float[] shelfZs = { -5.5f, 10.5f };
            for (int i = 0; i < shelfZs.Length; i++)
            {
                CreateArchedBookshelf(lib.transform, $"ArchedShelf_W_{i}", new Vector3(-37.5f, 0f, shelfZs[i]), 8.2f, 2.0f, 7.2f, blackMat);
                CreateArchedBookshelf(lib.transform, $"ArchedShelf_Mid_{i}", new Vector3(-24.8f, 0f, shelfZs[i]), 6.2f, 1.6f, 6.4f, blackMat);
            }

            // Wall buttresses along the west outer library wall
            float[] libButtZs = { -9.5f, 2.5f, 14.5f };
            for (int i = 0; i < libButtZs.Length; i++)
            {
                CreateWallButtress(lib.transform, $"LibButtress_{i}", new Vector3(MinX + 0.45f, 0f, libButtZs[i]), 90f, blackMat);
            }

            // Central low reading desk where the emerald ring rests nearby
            CreateBox(lib.transform, "ReadingDesk", new Vector3(-31.5f, 0.42f, 2.8f), new Vector3(4.2f, 0.84f, 2.2f), blackMat, EchoSurfaceType.Nest, 1.18f);
            CreateBox(lib.transform, "ReadingBench_S", new Vector3(-31.5f, 0.3f, 0.2f), new Vector3(3.2f, 0.6f, 0.7f), blackMat, EchoSurfaceType.Environment);
            CreateBox(lib.transform, "ReadingBench_N", new Vector3(-31.5f, 0.3f, 5.4f), new Vector3(3.2f, 0.6f, 0.7f), blackMat, EchoSurfaceType.Environment);

            // Fallen & tilted stacks of dusty tomes across the library floor
            CreateBookStack(lib.transform, "BookStack_1", new Vector3(-34.6f, 0f, -1.6f), 25f, 4, blackMat);
            CreateBookStack(lib.transform, "BookStack_2", new Vector3(-27.9f, 0f, 6.4f), -40f, 5, blackMat);
            CreateBookStack(lib.transform, "BookStack_3", new Vector3(-39.6f, 0f, 2.8f), 12f, 3, blackMat);
            CreateBookStack(lib.transform, "BookStack_4", new Vector3(-29.2f, 0f, -8.8f), 68f, 4, blackMat);
            CreateBookStack(lib.transform, "BookStack_5", new Vector3(-33.8f, 0f, 14.2f), -18f, 3, blackMat);
        }

        private void BuildEastBanquetWing(Material blackMat)
        {
            var banq = new GameObject("EastBanquetWing");
            banq.transform.SetParent(transform, false);

            // Grand long banquet table (low enough that treasure floating above is effortlessly collected)
            CreateBox(banq.transform, "BanquetTable", new Vector3(30.5f, 0.42f, 2.5f), new Vector3(3.2f, 0.84f, 16.5f), blackMat, EchoSurfaceType.Nest, 1.16f);

            // Tall multi-arm candelabras running down the table (leaving z = 2.5 clear for Altın Kadeh)
            float[] candZs = { -4.0f, -0.8f, 5.8f, 9.0f };
            for (int i = 0; i < candZs.Length; i++)
            {
                CreateCandelabra(banq.transform, $"BanquetCandelabra_{i}", new Vector3(30.5f, 0.84f, candZs[i]), blackMat);
            }

            // High-back royal dining chairs flanking both sides of the banquet table
            float[] chairZs = { -4.5f, -1.8f, 0.9f, 3.6f, 6.3f, 9.0f };
            for (int i = 0; i < chairZs.Length; i++)
            {
                CreateHighBackChair(banq.transform, $"Chair_W_{i}", new Vector3(27.55f, 0f, chairZs[i]), 90f, blackMat);
                CreateHighBackChair(banq.transform, $"Chair_E_{i}", new Vector3(33.45f, 0f, chairZs[i]), -90f, blackMat);
            }

            // Grand stone fireplace hearth built along the east outer wall
            CreateBox(banq.transform, "FireplaceBase", new Vector3(41.8f, 2.4f, 2.5f), new Vector3(3.0f, 4.8f, 7.6f), blackMat, EchoSurfaceType.Environment, 1.18f);
            CreateBox(banq.transform, "FireplaceChimney", new Vector3(42.5f, 10.2f, 2.5f), new Vector3(2.2f, 11.4f, 4.2f), blackMat, EchoSurfaceType.Environment, 1.12f);

            // Wing columns & arched wall buttresses
            CreateCylinder(banq.transform, "BanquetPillar_S", new Vector3(37.5f, WallHeight * 0.5f, -7.5f), 1.05f, WallHeight, blackMat, EchoSurfaceType.Environment);
            CreateCylinder(banq.transform, "BanquetPillar_N", new Vector3(37.5f, WallHeight * 0.5f, 12.5f), 1.05f, WallHeight, blackMat, EchoSurfaceType.Environment);
            CreateWallButtress(banq.transform, "BanqButtress_S", new Vector3(MaxX - 0.45f, 0f, -9.5f), -90f, blackMat);
            CreateWallButtress(banq.transform, "BanqButtress_N", new Vector3(MaxX - 0.45f, 0f, 14.5f), -90f, blackMat);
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

            // Arched gallery buttresses & knight silhouette
            CreateWallButtress(gal.transform, "GalButtress_1", new Vector3(MinX + 0.45f, 0f, 25f), 90f, blackMat);
            CreateWallButtress(gal.transform, "GalButtress_2", new Vector3(MinX + 0.45f, 0f, 39f), 90f, blackMat);
            CreateKnightArmor(gal.transform, "GalleryKnight", new Vector3(-32.0f, 0f, 43.2f), 180f, blackMat);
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

            // Armory guard knight suits & wall buttresses
            CreateKnightArmor(arm.transform, "ArmoryKnight_1", new Vector3(36.2f, 0f, 23.5f), 0f, blackMat);
            CreateKnightArmor(arm.transform, "ArmoryKnight_2", new Vector3(36.2f, 0f, 41.0f), 180f, blackMat);
            CreateWallButtress(arm.transform, "ArmButtress_1", new Vector3(MaxX - 0.45f, 0f, 25f), -90f, blackMat);
            CreateWallButtress(arm.transform, "ArmButtress_2", new Vector3(MaxX - 0.45f, 0f, 39f), -90f, blackMat);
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

            // Twin sentinel Giant Owl Statues flanking the north escape gate
            CreateGiantOwlStatue(throneRoot.transform, "GiantOwlStatue_L", new Vector3(-14.5f, 0f, 44.5f), blackMat);
            CreateGiantOwlStatue(throneRoot.transform, "GiantOwlStatue_R", new Vector3(14.5f, 0f, 44.5f), blackMat);

            // Royal honor-guard knight suits flanking the throne dais approach
            CreateKnightArmor(throneRoot.transform, "ThroneKnight_L", new Vector3(-6.2f, 0f, 27.6f), 180f, blackMat);
            CreateKnightArmor(throneRoot.transform, "ThroneKnight_R", new Vector3(6.2f, 0f, 27.6f), 180f, blackMat);
        }

        private void BuildScatteredTreasures(Material blackMat, Material waveRingMat)
        {
            var treasureRoot = new GameObject("CastleTreasures");
            treasureRoot.transform.SetParent(transform, false);

            // Small pedestal right behind the Part 1 code-locked iron portcullis
            CreateCylinder(treasureRoot.transform, "Part1_TreasurePlinth", new Vector3(0f, 0.45f, -9.6f), 0.95f, 0.90f, blackMat, EchoSurfaceType.Nest, 1.25f);

            // 5 shiny gold jewelry treasures distributed across the 3 castle parts (no aura!)
            (string name, int part, Vector3 pos, TreasureJewelryKind kind)[] items =
            {
                ("Altın Mührü Yüzük", 1, new Vector3(0.0f, 1.35f, -9.6f),  TreasureJewelryKind.GoldRing),   // Part 1 reward behind code gate
                ("Kraliyet Kadehi",   2, new Vector3(30.5f, 1.35f, 2.5f),  TreasureJewelryKind.GoldGoblet), // Part 2 East Banquet
                ("Altın Tılsım",      2, new Vector3(-31.5f, 1.35f, 2.8f), TreasureJewelryKind.GoldAmulet), // Part 2 West Library
                ("Prensin Tacı",      3, new Vector3(0.0f, 1.55f, 36.8f),  TreasureJewelryKind.GoldCrown),  // Part 3 Throne Room
                ("Hazine Sandığı",    3, new Vector3(32.0f, 1.35f, 33.0f), TreasureJewelryKind.GoldChest),  // Part 3 NE Armory
            };

            for (int i = 0; i < items.Length; i++)
            {
                var def = items[i];
                var go = new GameObject($"Treasure_{i + 1}_{def.name}");
                go.transform.SetParent(treasureRoot.transform, false);
                go.transform.position = def.pos;

                var tr = go.AddComponent<NestTreasure>();
                tr.Initialize(def.name, def.part, def.pos, def.kind, i * 0.95f);
                Treasures.Add(tr);
            }
        }

        private void BuildPatrolWaypoints()
        {
            // Owl patrols inside Part 2 & Part 3 (north of the Part 1 code gate)
            OwlPatrolWaypoints.Add(new Vector3(0f, 4.2f, 34f));      // Throne Room
            OwlPatrolWaypoints.Add(new Vector3(0f, 7.6f, 12f));      // North Grand Hall (upper)
            OwlPatrolWaypoints.Add(new Vector3(26f, 3.8f, 10f));     // East Banquet Hall
            OwlPatrolWaypoints.Add(new Vector3(26f, 4.0f, 30f));     // NE Armory
            OwlPatrolWaypoints.Add(new Vector3(0f, 4.2f, 22f));      // Throne Approach
            OwlPatrolWaypoints.Add(new Vector3(-28f, 3.8f, 30f));    // NW Gallery
            OwlPatrolWaypoints.Add(new Vector3(-28f, 3.8f, 3f));     // West Library
            OwlPatrolWaypoints.Add(new Vector3(0f, 4.2f, -4f));      // Grand Hall South
            OwlPatrolWaypoints.Add(new Vector3(0f, 7.8f, 2.5f));     // Over Central Skybridge
        }

        private static void CreateBalconyRailingX(Transform parent, string name, float z, float xMin, float xMax, float floorY, Material mat)
        {
            float len = xMax - xMin;
            if (len <= 0.1f) return;
            float cx = (xMin + xMax) * 0.5f;
            CreateBox(parent, $"{name}_Top", new Vector3(cx, floorY + 1.02f, z), new Vector3(len, 0.12f, 0.14f), mat, EchoSurfaceType.Nest, 1.25f);
            int posts = Mathf.Max(2, Mathf.RoundToInt(len / 2.2f) + 1);
            for (int i = 0; i < posts; i++)
            {
                float px = Mathf.Lerp(xMin, xMax, i / (float)(posts - 1));
                CreateBox(parent, $"{name}_Post_{i}", new Vector3(px, floorY + 0.52f, z), new Vector3(0.14f, 1.02f, 0.14f), mat, EchoSurfaceType.Nest, 1.18f);
            }
        }

        private static void CreateBalconyRailingZ(Transform parent, string name, float x, float zMin, float zMax, float floorY, Material mat)
        {
            float len = zMax - zMin;
            if (len <= 0.1f) return;
            float cz = (zMin + zMax) * 0.5f;
            CreateBox(parent, $"{name}_Top", new Vector3(x, floorY + 1.02f, cz), new Vector3(0.14f, 0.12f, len), mat, EchoSurfaceType.Nest, 1.25f);
            int posts = Mathf.Max(2, Mathf.RoundToInt(len / 2.4f) + 1);
            for (int i = 0; i < posts; i++)
            {
                float pz = Mathf.Lerp(zMin, zMax, i / (float)(posts - 1));
                CreateBox(parent, $"{name}_Post_{i}", new Vector3(x, floorY + 0.52f, pz), new Vector3(0.14f, 1.02f, 0.14f), mat, EchoSurfaceType.Nest, 1.18f);
            }
        }

        private static void CreateWalkableStaircase(Transform parent, string name, float centerX, float width, float startZ, float endZ, float topY, Material mat)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);

            float run = endZ - startZ;
            float thick = 0.36f;
            float slopeLen = Mathf.Sqrt(topY * topY + run * run);
            float angleDeg = Mathf.Atan2(topY, run) * Mathf.Rad2Deg;
            float midY = (topY * 0.5f) - (thick * 0.5f * Mathf.Cos(angleDeg * Mathf.Deg2Rad));
            float midZ = (startZ + endZ) * 0.5f;

            // Smooth flush walkable ramp collider underneath visual step treads
            var ramp = CreateBox(root.transform, "RampDeck", new Vector3(centerX, midY, midZ), new Vector3(width, thick, slopeLen), mat, EchoSurfaceType.Nest, 1.16f);
            ramp.transform.localRotation = Quaternion.Euler(-angleDeg, 0f, 0f);

            // Crisp visual step treads (colliders kept so sonar draws every step; Player stepOffset=0.42 glides over 0.16m treads cleanly!)
            int steps = 16;
            for (int s = 0; s < steps; s++)
            {
                float u = (s + 0.5f) / steps;
                float sy = u * topY - 0.08f;
                float sz = Mathf.Lerp(startZ, endZ, u);
                CreateBox(root.transform, $"Step_{s}", new Vector3(centerX, sy, sz), new Vector3(width, 0.16f, (run / steps) * 1.05f), mat, EchoSurfaceType.Nest, 1.24f);
            }

            // Sloped side stringer banisters (colliders kept ON so sonar draws the railings clearly)
            for (int side = -1; side <= 1; side += 2)
            {
                float bx = centerX + side * (width * 0.5f - 0.08f);
                var rail = CreateBox(root.transform, $"Banister_{side}", new Vector3(bx, midY + 1.08f, midZ), new Vector3(0.14f, 0.14f, slopeLen), mat, EchoSurfaceType.Nest, 1.26f);
                rail.transform.localRotation = Quaternion.Euler(-angleDeg, 0f, 0f);

                // Side wall support posts at bottom, middle, top
                for (int p = 0; p <= 2; p++)
                {
                    float pu = p * 0.5f;
                    CreateBox(root.transform, $"RailPost_{side}_{p}", new Vector3(bx, pu * topY + 0.48f, Mathf.Lerp(startZ, endZ, pu)), new Vector3(0.16f, 0.96f, 0.16f), mat, EchoSurfaceType.Nest, 1.2f);
                }
            }
        }

        private static void CreateWallButtress(Transform parent, string name, Vector3 basePos, float yawDeg, Material mat)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = basePos;
            root.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

            // Tall pier column + stepped stone corbels angling toward vaulted ceiling ribs
            CreateBox(root.transform, "Pier", root.transform.TransformPoint(new Vector3(0f, 7.6f, 0.35f)), new Vector3(1.1f, 15.2f, 0.95f), mat, EchoSurfaceType.Environment, 1.12f).transform.rotation = root.transform.rotation;
            CreateBox(root.transform, "Plinth", root.transform.TransformPoint(new Vector3(0f, 0.65f, 0.55f)), new Vector3(1.45f, 1.3f, 1.35f), mat, EchoSurfaceType.Environment, 1.16f).transform.rotation = root.transform.rotation;
            var arch1 = CreateBox(root.transform, "Corbel_1", root.transform.TransformPoint(new Vector3(0f, 11.4f, 1.25f)), new Vector3(0.92f, 0.72f, 2.1f), mat, EchoSurfaceType.Environment, 1.18f);
            arch1.transform.rotation = root.transform.rotation * Quaternion.Euler(26f, 0f, 0f);
            var arch2 = CreateBox(root.transform, "Corbel_2", root.transform.TransformPoint(new Vector3(0f, 13.5f, 2.75f)), new Vector3(0.85f, 0.68f, 2.6f), mat, EchoSurfaceType.Environment, 1.20f);
            arch2.transform.rotation = root.transform.rotation * Quaternion.Euler(14f, 0f, 0f);
        }

        private static void CreateKnightArmor(Transform parent, string name, Vector3 basePos, float yawDeg, Material mat)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = basePos;
            root.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

            // Low square stone plinth
            CreateBox(root.transform, "Plinth", basePos + Vector3.up * 0.25f, new Vector3(1.15f, 0.5f, 1.15f), mat, EchoSurfaceType.Nest, 1.18f).transform.rotation = root.transform.rotation;

            // Armored legs & torso (colliders kept ON so echolocation rays draw the full knight silhouette)
            var legs = CreateBox(root.transform, "LegL", root.transform.TransformPoint(new Vector3(-0.18f, 0.92f, 0f)), new Vector3(0.22f, 0.85f, 0.24f), mat, EchoSurfaceType.Nest, 1.24f);
            legs.transform.rotation = root.transform.rotation;
            var legsR = CreateBox(root.transform, "LegR", root.transform.TransformPoint(new Vector3(0.18f, 0.92f, 0f)), new Vector3(0.22f, 0.85f, 0.24f), mat, EchoSurfaceType.Nest, 1.24f);
            legsR.transform.rotation = root.transform.rotation;

            var torso = CreateBox(root.transform, "Breastplate", root.transform.TransformPoint(new Vector3(0f, 1.72f, 0f)), new Vector3(0.68f, 0.82f, 0.42f), mat, EchoSurfaceType.Nest, 1.32f);
            torso.transform.rotation = root.transform.rotation;

            // Broad shoulder pauldrons
            CreateSphere(root.transform, "PauldronL", root.transform.TransformPoint(new Vector3(-0.48f, 1.98f, 0f)), 0.24f, mat, EchoSurfaceType.Nest, 1.30f);
            CreateSphere(root.transform, "PauldronR", root.transform.TransformPoint(new Vector3(0.48f, 1.98f, 0f)), 0.24f, mat, EchoSurfaceType.Nest, 1.30f);

            // Helmet & tall knight plume
            CreateSphere(root.transform, "Helmet", root.transform.TransformPoint(new Vector3(0f, 2.38f, 0.02f)), 0.24f, mat, EchoSurfaceType.Nest, 1.36f);
            var plume = CreateBox(root.transform, "Plume", root.transform.TransformPoint(new Vector3(0f, 2.70f, -0.08f)), new Vector3(0.10f, 0.28f, 0.36f), mat, EchoSurfaceType.Nest, 1.32f);
            plume.transform.rotation = root.transform.rotation * Quaternion.Euler(-14f, 0f, 0f);

            // Leaning greatsword blade & crossguard
            var blade = CreateBox(root.transform, "Greatsword", root.transform.TransformPoint(new Vector3(0.48f, 1.32f, 0.28f)), new Vector3(0.08f, 1.95f, 0.12f), mat, EchoSurfaceType.Nest, 1.34f);
            blade.transform.rotation = root.transform.rotation * Quaternion.Euler(0f, 0f, 6f);
            var guard = CreateBox(root.transform, "Crossguard", root.transform.TransformPoint(new Vector3(0.41f, 2.02f, 0.28f)), new Vector3(0.46f, 0.09f, 0.14f), mat, EchoSurfaceType.Nest, 1.30f);
            guard.transform.rotation = root.transform.rotation * Quaternion.Euler(0f, 0f, 6f);
        }

        private static void CreateGiantOwlStatue(Transform parent, string name, Vector3 basePos, Material mat)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = basePos;

            // Monumental stepped plinth behind the throne
            CreateBox(root.transform, "StatuePlinth_Low", basePos + new Vector3(0f, 0.75f, 0f), new Vector3(6.8f, 1.5f, 3.8f), mat, EchoSurfaceType.Nest, 1.24f);
            CreateBox(root.transform, "StatuePlinth_Top", basePos + new Vector3(0f, 2.05f, 0f), new Vector3(4.8f, 1.1f, 2.8f), mat, EchoSurfaceType.Nest, 1.28f);

            // Towering owl torso, head, tufted ears, hooked beak
            CreateCylinder(root.transform, "StatueBody", basePos + new Vector3(0f, 4.9f, 0f), 1.55f, 4.6f, mat, EchoSurfaceType.Nest, 1.34f);
            CreateSphere(root.transform, "StatueHead", basePos + new Vector3(0f, 7.65f, 0.2f), 1.35f, mat, EchoSurfaceType.Nest, 1.38f);

            var earL = CreateBox(root.transform, "StatueEar_L", basePos + new Vector3(-0.92f, 8.85f, 0.15f), new Vector3(0.45f, 1.25f, 0.35f), mat, EchoSurfaceType.Nest, 1.4f);
            earL.transform.localRotation = Quaternion.Euler(0f, 0f, 24f);
            var earR = CreateBox(root.transform, "StatueEar_R", basePos + new Vector3(0.92f, 8.85f, 0.15f), new Vector3(0.45f, 1.25f, 0.35f), mat, EchoSurfaceType.Nest, 1.4f);
            earR.transform.localRotation = Quaternion.Euler(0f, 0f, -24f);

            var beak = CreateBox(root.transform, "StatueBeak", basePos + new Vector3(0f, 7.35f, -1.2f), new Vector3(0.48f, 0.52f, 0.72f), mat, EchoSurfaceType.Nest, 1.42f);
            beak.transform.localRotation = Quaternion.Euler(32f, 0f, 0f);

            // Outstretched monumental carved stone wings
            var wingL = CreateBox(root.transform, "StatueWing_L", basePos + new Vector3(-3.3f, 6.2f, 0.35f), new Vector3(4.6f, 2.2f, 0.48f), mat, EchoSurfaceType.Nest, 1.36f);
            wingL.transform.localRotation = Quaternion.Euler(0f, 10f, 28f);
            var wingR = CreateBox(root.transform, "StatueWing_R", basePos + new Vector3(3.3f, 6.2f, 0.35f), new Vector3(4.6f, 2.2f, 0.48f), mat, EchoSurfaceType.Nest, 1.36f);
            wingR.transform.localRotation = Quaternion.Euler(0f, -10f, -28f);
        }

        private static void CreateCandelabra(Transform parent, string name, Vector3 basePos, Material mat)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = basePos;

            CreateCylinder(root.transform, "Base", basePos + Vector3.up * 0.08f, 0.28f, 0.16f, mat, EchoSurfaceType.Nest, 1.25f);
            CreateCylinder(root.transform, "Stem", basePos + Vector3.up * 0.85f, 0.07f, 1.55f, mat, EchoSurfaceType.Nest, 1.32f);
            CreateBox(root.transform, "Arms", basePos + Vector3.up * 1.48f, new Vector3(0.92f, 0.08f, 0.08f), mat, EchoSurfaceType.Nest, 1.35f);
            float[] xs = { -0.44f, 0f, 0.44f };
            for (int i = 0; i < xs.Length; i++)
            {
                CreateCylinder(root.transform, $"Candle_{i}", basePos + new Vector3(xs[i], 1.72f, 0f), 0.06f, 0.40f, mat, EchoSurfaceType.Nest, 1.42f);
            }
        }

        private static void CreateHighBackChair(Transform parent, string name, Vector3 basePos, float yawDeg, Material mat)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = basePos;
            root.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

            var seat = CreateBox(root.transform, "Seat", root.transform.TransformPoint(new Vector3(0f, 0.48f, 0f)), new Vector3(0.76f, 0.12f, 0.72f), mat, EchoSurfaceType.Environment, 1.15f);
            seat.transform.rotation = root.transform.rotation;
            var back = CreateBox(root.transform, "Back", root.transform.TransformPoint(new Vector3(0f, 1.12f, -0.32f)), new Vector3(0.74f, 1.28f, 0.12f), mat, EchoSurfaceType.Environment, 1.22f);
            back.transform.rotation = root.transform.rotation;
            var baseCol = CreateBox(root.transform, "Legs", root.transform.TransformPoint(new Vector3(0f, 0.24f, 0f)), new Vector3(0.68f, 0.48f, 0.64f), mat, EchoSurfaceType.Environment, 1.08f);
            baseCol.transform.rotation = root.transform.rotation;
        }

        private static void CreateArchedBookshelf(Transform parent, string name, Vector3 basePos, float lengthZ, float depthX, float height, Material mat)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = basePos;

            // Main bookcase frame
            CreateBox(root.transform, "CaseBody", basePos + Vector3.up * (height * 0.42f), new Vector3(depthX, height * 0.84f, lengthZ), mat, EchoSurfaceType.Environment, 1.10f);

            // Protruding horizontal shelf ledges so sonar distinctly draws rows of books
            for (int r = 1; r <= 4; r++)
            {
                float y = r * (height * 0.165f);
                CreateBox(root.transform, $"ShelfLedge_{r}", basePos + Vector3.up * y, new Vector3(depthX + 0.26f, 0.14f, lengthZ + 0.12f), mat, EchoSurfaceType.Nest, 1.22f);
            }

            // Graceful stepped gothic arch crown on top of the bookshelf
            CreateBox(root.transform, "ArchTier1", basePos + Vector3.up * (height * 0.90f), new Vector3(depthX + 0.22f, height * 0.12f, lengthZ * 0.80f), mat, EchoSurfaceType.Nest, 1.24f);
            CreateBox(root.transform, "ArchTier2", basePos + Vector3.up * (height * 1.00f), new Vector3(depthX + 0.22f, height * 0.10f, lengthZ * 0.50f), mat, EchoSurfaceType.Nest, 1.28f);
            CreateBox(root.transform, "ArchCrown", basePos + Vector3.up * (height * 1.08f), new Vector3(depthX + 0.26f, height * 0.08f, lengthZ * 0.22f), mat, EchoSurfaceType.Nest, 1.32f);
        }

        private static void CreateBookStack(Transform parent, string name, Vector3 basePos, float yawDeg, int count, Material mat)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = basePos;

            float y = 0.07f;
            for (int i = 0; i < count; i++)
            {
                float jitterX = ((i % 2) == 0 ? 0.06f : -0.05f);
                float jitterZ = ((i % 3) - 1) * 0.05f;
                var book = CreateBox(root.transform, $"Book_{i}", basePos + new Vector3(jitterX, y, jitterZ), new Vector3(0.56f, 0.14f, 0.74f), mat, EchoSurfaceType.Nest, 1.24f);
                book.transform.rotation = Quaternion.Euler(0f, yawDeg + i * 19f, 0f);
                y += 0.14f;
            }
            // One fallen open/leaning tome beside the pile
            var fallen = CreateBox(root.transform, "FallenBook", basePos + new Vector3(0.62f, 0.24f, 0.22f), new Vector3(0.14f, 0.54f, 0.68f), mat, EchoSurfaceType.Nest, 1.28f);
            fallen.transform.rotation = Quaternion.Euler(14f, yawDeg + 35f, -34f);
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

