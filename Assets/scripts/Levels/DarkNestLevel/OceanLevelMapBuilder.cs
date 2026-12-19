using System.Collections.Generic;
using UnityEngine;
using Yanki.Core;

namespace Yanki.Levels.DarkNestLevel
{
    public class OceanBeacon
    {
        public string label;
        public Vector3 position;
        public GameObject flameObj;
        public Light flameLight;
        public bool isLit;
    }

    /// <summary>
    /// Builds Chapter 4: The Midnight Ocean ("Karanlık Okyanus").
    /// Features a subdivided rolling ocean mesh with the custom RealisticOcean wave shader,
    /// weathered wooden piers, a tilted half-sunken shipwreck, craggy sea-rock islands,
    /// a towering stone lighthouse, 2 storm beacons to ignite, and a bobbing escape boat.
    /// Placed at an isolated world offset so it never overlaps with Forest, Castle, or Tower.
    /// </summary>
    public class OceanLevelMapBuilder : MonoBehaviour
    {
        public static readonly Vector3 OceanOrigin = new Vector3(0f, 0f, 360f);

        public Vector3 PlayerSpawnPosition { get; private set; }
        public float PlayerSpawnYaw { get; private set; }
        public Vector3 OwlHomePosition { get; private set; }
        public Vector3 ExitPosition { get; private set; }
        public Bounds OceanArenaBounds { get; private set; }
        public List<OceanBeacon> Beacons { get; private set; } = new List<OceanBeacon>();
        public List<Vector3> OwlPatrolWaypoints { get; private set; } = new List<Vector3>();

        private Material _woodMat;
        private Material _darkWoodMat;
        private Material _rockMat;
        private Material _darkRockMat;
        private Material _lighthouseMat;
        private Material _lanternMat;
        private Material _oceanMat;

        private Transform _escapeBoat;
        private Vector3 _boatBasePos;
        private Transform _lighthouseBeamPivot;

        public void Build()
        {
            ClearExisting();
            EnsureOceanMaterials();

            Vector3 o = OceanOrigin;
            OceanArenaBounds = new Bounds(o + new Vector3(0f, 6f, 6f), new Vector3(54f, 10f, 96f));

            BuildOceanWaterMesh(o);
            BuildStartDockAndBridges(o);
            BuildSeaStackIslands(o);
            BuildSunkenShipwreck(o);
            BuildLighthouseIsland(o);
            BuildBeacons(o);
            BuildEscapeBoat(o);
            BuildPatrolWaypoints(o);

            PlayerSpawnPosition = o + new Vector3(0f, 1.35f, -38f);
            PlayerSpawnYaw = 0f;
            OwlHomePosition = o + new Vector3(0f, 7.5f, 18f);
            ExitPosition = o + new Vector3(0f, 1.2f, 51.5f);
        }

        private void EnsureOceanMaterials()
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) lit = Shader.Find("Standard");
            if (lit == null) lit = Shader.Find("Universal Render Pipeline/Unlit");

            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlit == null) unlit = lit;

            _woodMat = CreateLitMat("Ocean_Wood", lit, new Color(0.28f, 0.19f, 0.12f, 1f), 0.14f);
            _darkWoodMat = CreateLitMat("Ocean_DarkWood", lit, new Color(0.16f, 0.11f, 0.08f, 1f), 0.10f);
            _rockMat = CreateLitMat("Ocean_SeaRock", lit, new Color(0.22f, 0.25f, 0.29f, 1f), 0.22f);
            _darkRockMat = CreateLitMat("Ocean_WetRock", lit, new Color(0.12f, 0.15f, 0.19f, 1f), 0.48f);
            _lighthouseMat = CreateLitMat("Ocean_Lighthouse", lit, new Color(0.56f, 0.58f, 0.62f, 1f), 0.18f);

            _lanternMat = new Material(unlit) { name = "Ocean_LanternGlow" };
            if (_lanternMat.HasProperty("_BaseColor")) _lanternMat.SetColor("_BaseColor", new Color(1.0f, 0.72f, 0.24f, 1f));
            if (_lanternMat.HasProperty("_Color")) _lanternMat.SetColor("_Color", new Color(1.0f, 0.72f, 0.24f, 1f));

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

        private void ClearExisting()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i).gameObject;
                if (Application.isPlaying) Destroy(child);
                else DestroyImmediate(child);
            }
            Beacons.Clear();
            OwlPatrolWaypoints.Clear();
            _escapeBoat = null;
            _lighthouseBeamPivot = null;
        }

        public void ResetOcean()
        {
            for (int i = 0; i < Beacons.Count; i++)
            {
                Beacons[i].isLit = false;
                if (Beacons[i].flameObj != null) Beacons[i].flameObj.SetActive(false);
                if (Beacons[i].flameLight != null) Beacons[i].flameLight.enabled = false;
            }
        }

        private void Update()
        {
            if (_escapeBoat != null)
            {
                float t = Time.time;
                float bob = Mathf.Sin(t * 1.45f) * 0.22f;
                float roll = Mathf.Sin(t * 1.1f) * 3.5f;
                float pitch = Mathf.Cos(t * 1.35f) * 2.4f;
                _escapeBoat.position = _boatBasePos + new Vector3(0f, bob, 0f);
                _escapeBoat.rotation = Quaternion.Euler(pitch, 0f, roll);
            }

            if (_lighthouseBeamPivot != null)
            {
                _lighthouseBeamPivot.Rotate(0f, 38f * Time.deltaTime, 0f, Space.World);
            }
        }

        private void BuildOceanWaterMesh(Vector3 o)
        {
            var waterGo = new GameObject("RealisticOceanSurface");
            waterGo.transform.SetParent(transform, false);
            waterGo.transform.position = o + new Vector3(0f, -0.2f, 6f);

            // High-density 130x130 grid over 240x240m for smooth Gerstner-style rolling waves
            const int res = 130;
            const float size = 240f;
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

        private void BuildStartDockAndBridges(Vector3 o)
        {
            var docks = new GameObject("WoodenDocksAndBridges");
            docks.transform.SetParent(transform, false);

            // Starting weathered castle sea-dock (z in [-42, -31], y = 1.2m)
            BuildWoodenDeck(docks.transform, "StartPier", o + new Vector3(0f, 1.15f, -36.5f), 5.2f, 11.0f, 0f, true);

            // Walkable plank bridge from StartPier (-31) to Sea-Stack Island 1 (-21)
            BuildWoodenDeck(docks.transform, "Bridge_StartToRock1", o + new Vector3(-1.4f, 1.22f, -26.2f), 2.8f, 10.6f, -15f, true);

            // Bridge from Island 1 (-15) to Shipwreck Stern (-6)
            BuildWoodenDeck(docks.transform, "Bridge_Rock1ToShip", o + new Vector3(1.0f, 1.48f, -10.5f), 2.8f, 11.5f, 38f, true);

            // Bridge from Shipwreck Bow (10) to Sea-Stack Island 2 (18)
            BuildWoodenDeck(docks.transform, "Bridge_ShipToRock2", o + new Vector3(0.5f, 1.55f, 14.0f), 2.8f, 11.8f, -44f, true);

            // Bridge from Island 2 (24) to Lighthouse Island (32)
            BuildWoodenDeck(docks.transform, "Bridge_Rock2ToLighthouse", o + new Vector3(-2.4f, 1.45f, 28.0f), 2.8f, 10.2f, 28f, true);

            // Final Boat Pier extending north from Lighthouse Island (z in [43, 50.5])
            BuildWoodenDeck(docks.transform, "BoatPier", o + new Vector3(0f, 1.15f, 46.8f), 3.6f, 8.2f, 0f, true);
        }

        private void BuildWoodenDeck(Transform parent, string name, Vector3 center, float width, float length, float yawDeg, bool withPilings)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = center;
            root.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

            // Solid walkable deck surface
            var deck = CreateBox(root.transform, "Deck", center, new Vector3(width, 0.24f, length), _woodMat, EchoSurfaceType.Nest, 1.15f);
            deck.transform.rotation = root.transform.rotation;

            // Plank seam ribs across the top for weathered detail
            int planks = Mathf.Max(4, Mathf.RoundToInt(length * 0.9f));
            for (int p = 0; p < planks; p++)
            {
                float zOff = Mathf.Lerp(-length * 0.46f, length * 0.46f, p / (float)(planks - 1));
                var rib = CreateBox(root.transform, $"Plank_{p}",
                    root.transform.TransformPoint(new Vector3(0f, 0.14f, zOff)),
                    new Vector3(width * 0.96f, 0.05f, 0.22f), _darkWoodMat, EchoSurfaceType.Environment, 1.05f);
                rib.transform.rotation = root.transform.rotation;
                Destroy(rib.GetComponent<Collider>());
            }

            if (withPilings)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float px = side * (width * 0.5f - 0.12f);
                    for (int k = 0; k < 3; k++)
                    {
                        float pz = Mathf.Lerp(-length * 0.42f, length * 0.42f, k / 2f);
                        Vector3 postPos = root.transform.TransformPoint(new Vector3(px, -0.55f, pz));
                        CreateCylinder(root.transform, $"Piling_{side}_{k}", postPos, 0.18f, 3.2f, _darkWoodMat, EchoSurfaceType.Environment, 1.10f);
                    }
                }
            }
        }

        private void BuildSeaStackIslands(Vector3 o)
        {
            var rocks = new GameObject("SeaStackIslands");
            rocks.transform.SetParent(transform, false);

            // Island 1 (Stepping plateau at (-3, 0, -18))
            CreateJaggedRock(rocks.transform, "Island1_Main", o + new Vector3(-3.2f, 0.35f, -18.0f), new Vector3(7.4f, 2.2f, 7.2f), 101, _rockMat);
            CreateJaggedRock(rocks.transform, "Island1_Spire", o + new Vector3(-7.6f, 1.6f, -19.2f), new Vector3(3.2f, 5.4f, 3.0f), 107, _darkRockMat);

            // Island 2 (High reef plateau at (-5, 0, 20))
            CreateJaggedRock(rocks.transform, "Island2_Main", o + new Vector3(-4.8f, 0.45f, 20.0f), new Vector3(7.8f, 2.3f, 7.6f), 203, _rockMat);
            CreateJaggedRock(rocks.transform, "Island2_Spire", o + new Vector3(-9.2f, 2.2f, 21.5f), new Vector3(3.4f, 6.8f, 3.4f), 211, _darkRockMat);

            // Distant dramatic sea-stacks emerging from the dark waves around the arena
            (Vector3 pos, Vector3 scale, int seed)[] seaStacks =
            {
                (new Vector3(-22f, 2.6f, -8f),  new Vector3(6.5f, 9.5f, 6.2f), 301),
                (new Vector3(24f, 3.2f, 4f),    new Vector3(7.5f, 11.5f, 7.0f), 307),
                (new Vector3(-24f, 2.4f, 30f),  new Vector3(6.8f, 8.8f, 6.5f), 313),
                (new Vector3(22f, 2.8f, 36f),   new Vector3(7.2f, 10.2f, 6.8f), 319),
                (new Vector3(18f, 1.4f, -28f),  new Vector3(5.2f, 5.5f, 5.0f), 325),
            };
            for (int i = 0; i < seaStacks.Length; i++)
            {
                var s = seaStacks[i];
                CreateJaggedRock(rocks.transform, $"SeaStack_{i}", o + s.pos, s.scale, s.seed, _darkRockMat);
            }
        }

        private void BuildSunkenShipwreck(Vector3 o)
        {
            var ship = new GameObject("TiltedShipwreck");
            ship.transform.SetParent(transform, false);

            Vector3 shipCenter = o + new Vector3(6.0f, 1.05f, 2.0f);
            Quaternion shipTilt = Quaternion.Euler(4f, -12f, -7f);

            // Walkable main ship hull deck
            var deck = CreateBox(ship.transform, "ShipDeck", shipCenter, new Vector3(5.6f, 0.5f, 16.5f), _woodMat, EchoSurfaceType.Nest, 1.18f);
            deck.transform.rotation = shipTilt;

            // Hull side bulwarks (left & right rails)
            var sideL = CreateBox(ship.transform, "ShipSide_L", shipCenter + shipTilt * new Vector3(-2.65f, 0.65f, 0f), new Vector3(0.32f, 1.1f, 16.2f), _darkWoodMat, EchoSurfaceType.Environment, 1.15f);
            sideL.transform.rotation = shipTilt;
            var sideR = CreateBox(ship.transform, "ShipSide_R", shipCenter + shipTilt * new Vector3(2.65f, 0.65f, 0f), new Vector3(0.32f, 1.1f, 16.2f), _darkWoodMat, EchoSurfaceType.Environment, 1.15f);
            sideR.transform.rotation = shipTilt;

            // Broken main mast & cross-yardarm silhouetted against the night sky
            var mast = CreateCylinder(ship.transform, "BrokenMast", shipCenter + shipTilt * new Vector3(0f, 4.2f, -1.5f), 0.34f, 8.2f, _darkWoodMat, EchoSurfaceType.Environment, 1.22f);
            mast.transform.rotation = shipTilt * Quaternion.Euler(8f, 0f, -10f);
            var yard = CreateCylinder(ship.transform, "Yardarm", shipCenter + shipTilt * new Vector3(0f, 6.2f, -1.2f), 0.16f, 6.8f, _darkWoodMat, EchoSurfaceType.Environment, 1.18f);
            yard.transform.rotation = shipTilt * Quaternion.Euler(0f, 0f, 82f);
        }

        private void BuildLighthouseIsland(Vector3 o)
        {
            var lh = new GameObject("LighthouseIsland");
            lh.transform.SetParent(transform, false);

            Vector3 islandCenter = o + new Vector3(0f, 0.35f, 38.0f);
            CreateJaggedRock(lh.transform, "LighthouseRock", islandCenter, new Vector3(13.5f, 2.5f, 12.5f), 401, _rockMat);

            // Towering stone lighthouse beside the pier (offset slightly east at x = +4.2 so pier path is open)
            Vector3 towerBase = o + new Vector3(4.5f, 1.2f, 38.5f);
            CreateCylinder(lh.transform, "LighthouseBase", towerBase + Vector3.up * 3.0f, 2.3f, 6.0f, _lighthouseMat, EchoSurfaceType.Nest, 1.22f);
            CreateCylinder(lh.transform, "LighthouseShaft", towerBase + Vector3.up * 9.0f, 1.8f, 6.2f, _lighthouseMat, EchoSurfaceType.Nest, 1.25f);
            CreateCylinder(lh.transform, "LighthouseGallery", towerBase + Vector3.up * 12.4f, 2.25f, 0.6f, _darkRockMat, EchoSurfaceType.Nest, 1.30f);

            // Glowing rotating lighthouse lantern room at top
            Vector3 lanternPos = towerBase + Vector3.up * 13.8f;
            CreateSphere(lh.transform, "LighthouseLantern", lanternPos, 1.15f, _lanternMat, EchoSurfaceType.Treasure, 1.85f);
            CreateCylinder(lh.transform, "LighthouseRoof", towerBase + Vector3.up * 15.2f, 1.8f, 1.2f, _darkRockMat, EchoSurfaceType.Environment, 1.2f);

            var beamPivot = new GameObject("LighthouseBeamPivot");
            beamPivot.transform.SetParent(lh.transform, false);
            beamPivot.transform.position = lanternPos;
            _lighthouseBeamPivot = beamPivot.transform;

            var spotGo = new GameObject("LighthouseSpotLight");
            spotGo.transform.SetParent(beamPivot.transform, false);
            spotGo.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);
            var spot = spotGo.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = new Color(1.0f, 0.84f, 0.48f, 1f);
            spot.intensity = 18f;
            spot.range = 75f;
            spot.spotAngle = 42f;
        }

        private void BuildBeacons(Vector3 o)
        {
            var bRoot = new GameObject("StormBeacons");
            bRoot.transform.SetParent(transform, false);

            (string label, Vector3 pos)[] defs =
            {
                ("Gemi İşaret Feneri", o + new Vector3(5.6f, 1.65f, 6.5f)),     // Shipwreck bow
                ("Deniz Feneri Ateşi", o + new Vector3(1.6f, 1.55f, 38.5f)),    // Lighthouse base
            };

            for (int i = 0; i < defs.Length; i++)
            {
                var d = defs[i];
                CreateCylinder(bRoot.transform, $"Brazier_{i}", d.pos + Vector3.up * 0.55f, 0.55f, 1.1f, _darkRockMat, EchoSurfaceType.Treasure, 1.65f);

                var flame = CreateSphere(bRoot.transform, $"BeaconFlame_{i}", d.pos + Vector3.up * 1.45f, 0.42f, _lanternMat, EchoSurfaceType.Treasure, 2.0f);
                Destroy(flame.GetComponent<Collider>());
                flame.SetActive(false);

                var lGo = new GameObject($"BeaconLight_{i}");
                lGo.transform.SetParent(bRoot.transform, false);
                lGo.transform.position = d.pos + Vector3.up * 1.75f;
                var pt = lGo.AddComponent<Light>();
                pt.type = LightType.Point;
                pt.color = new Color(1.0f, 0.70f, 0.22f, 1f);
                pt.intensity = 6.5f;
                pt.range = 16f;
                pt.enabled = false;

                Beacons.Add(new OceanBeacon
                {
                    label = d.label,
                    position = d.pos + Vector3.up * 1.0f,
                    flameObj = flame,
                    flameLight = pt,
                    isLit = false
                });
            }
        }

        private void BuildEscapeBoat(Vector3 o)
        {
            _boatBasePos = o + new Vector3(0f, 0.35f, 52.8f);
            var boat = new GameObject("EscapeBoat");
            boat.transform.SetParent(transform, false);
            boat.transform.position = _boatBasePos;
            _escapeBoat = boat.transform;

            CreateBox(boat.transform, "BoatHull", _boatBasePos, new Vector3(2.4f, 0.7f, 5.2f), _woodMat, EchoSurfaceType.ExitGate, 1.6f);
            CreateBox(boat.transform, "BoatBench1", _boatBasePos + new Vector3(0f, 0.45f, -0.9f), new Vector3(2.0f, 0.16f, 0.5f), _darkWoodMat, EchoSurfaceType.ExitGate, 1.4f);
            CreateBox(boat.transform, "BoatBench2", _boatBasePos + new Vector3(0f, 0.45f, 0.9f), new Vector3(2.0f, 0.16f, 0.5f), _darkWoodMat, EchoSurfaceType.ExitGate, 1.4f);

            var boatLantern = CreateSphere(boat.transform, "BoatLantern", _boatBasePos + new Vector3(0f, 1.15f, -1.9f), 0.22f, _lanternMat, EchoSurfaceType.ExitGate, 2.0f);
            Destroy(boatLantern.GetComponent<Collider>());

            var lGo = new GameObject("BoatLight");
            lGo.transform.SetParent(boat.transform, false);
            lGo.transform.position = _boatBasePos + new Vector3(0f, 1.4f, -1.9f);
            var pt = lGo.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.color = new Color(0.45f, 1.0f, 0.88f, 1f);
            pt.intensity = 4.8f;
            pt.range = 14f;
        }

        private void BuildPatrolWaypoints(Vector3 o)
        {
            OwlPatrolWaypoints.Add(o + new Vector3(-8f, 7.5f, -16f));
            OwlPatrolWaypoints.Add(o + new Vector3(8f, 8.2f, 2f));
            OwlPatrolWaypoints.Add(o + new Vector3(-7f, 7.8f, 20f));
            OwlPatrolWaypoints.Add(o + new Vector3(4f, 9.0f, 38f));
            OwlPatrolWaypoints.Add(o + new Vector3(0f, 7.5f, 12f));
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
                if (p.y > 0.28f) p.y = Mathf.Lerp(p.y, 0.32f, 0.6f); // Flatter walkable top on sea-stack plateaus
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
