using UnityEngine;
using Yanki.Core;

namespace Yanki.Levels.DarkNestLevel
{
    public enum TreasureJewelryKind
    {
        GoldCrown,
        GoldGoblet,
        GoldRing,
        GoldAmulet,
        GoldChest
    }

    /// <summary>
    /// Shiny golden jewelry/treasure resting in the castle.
    /// Has no aura or passive ring; gleams in bright metallic gold and can be collected by the player.
    /// </summary>
    public class NestTreasure : MonoBehaviour
    {
        public string itemName = "Altın Takı";
        public int partIndex = 1; // 1 = Kısım 1, 2 = Kısım 2, 3 = Kısım 3
        public bool IsCollected { get; private set; }

        private Vector3 _origin;
        private float _phase;
        private static Material _sharedGoldMat;
        private static Material _sharedGemMat;

        public static Material GetGoldMaterial()
        {
            if (_sharedGoldMat != null) return _sharedGoldMat;
            Shader s = Shader.Find("Universal Render Pipeline/Unlit");
            if (s == null) s = Shader.Find("BatEcho/BlackOccluder");
            _sharedGoldMat = new Material(s) { name = "ShinyGoldJewelry" };
            _sharedGoldMat.SetColor("_BaseColor", new Color(1.0f, 0.80f, 0.18f, 1f));
            return _sharedGoldMat;
        }

        private static Material GetGemMaterial()
        {
            if (_sharedGemMat != null) return _sharedGemMat;
            Shader s = Shader.Find("Universal Render Pipeline/Unlit");
            if (s == null) s = Shader.Find("BatEcho/BlackOccluder");
            _sharedGemMat = new Material(s) { name = "ShinyGoldAccent" };
            _sharedGemMat.SetColor("_BaseColor", new Color(1.0f, 0.93f, 0.52f, 1f));
            return _sharedGemMat;
        }

        public void Initialize(string displayName, int part, Vector3 origin, TreasureJewelryKind kind, float phaseOffset)
        {
            itemName = displayName;
            partIndex = part;
            _origin = origin;
            _phase = phaseOffset;

            // Ensure pickup collider exists without any visual aura ring
            var col = GetComponent<SphereCollider>();
            if (col == null) col = gameObject.AddComponent<SphereCollider>();
            col.radius = 0.65f;
            col.isTrigger = false;

            var echo = GetComponent<EchoTarget>();
            if (echo == null) echo = gameObject.AddComponent<EchoTarget>();
            echo.surfaceType = EchoSurfaceType.Treasure;
            echo.dotBrightness = 2.0f;
            echo.dotSizeScale = 1.35f;

            BuildJewelryVisual(kind);
        }

        private void BuildJewelryVisual(TreasureJewelryKind kind)
        {
            Material gold = GetGoldMaterial();
            Material brightGold = GetGemMaterial();

            switch (kind)
            {
                case TreasureJewelryKind.GoldCrown:
                    CreatePart(PrimitiveType.Cylinder, "Band", new Vector3(0f, 0f, 0f), new Vector3(0.70f, 0.12f, 0.70f), gold);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = (i / 6f) * Mathf.PI * 2f;
                        var p = CreatePart(PrimitiveType.Cube, $"Spike_{i}", new Vector3(Mathf.Cos(a) * 0.28f, 0.18f, Mathf.Sin(a) * 0.28f), new Vector3(0.10f, 0.26f, 0.10f), brightGold);
                        p.transform.localRotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);
                    }
                    break;

                case TreasureJewelryKind.GoldGoblet:
                    CreatePart(PrimitiveType.Cylinder, "Foot", new Vector3(0f, -0.24f, 0f), new Vector3(0.36f, 0.05f, 0.36f), gold);
                    CreatePart(PrimitiveType.Cylinder, "Stem", new Vector3(0f, -0.04f, 0f), new Vector3(0.11f, 0.18f, 0.11f), gold);
                    CreatePart(PrimitiveType.Cylinder, "Cup", new Vector3(0f, 0.22f, 0f), new Vector3(0.46f, 0.18f, 0.46f), brightGold);
                    break;

                case TreasureJewelryKind.GoldRing:
                    // Crafted golden signet ring made of torus-like segments + sparkling top bezel
                    int segs = 12;
                    for (int i = 0; i < segs; i++)
                    {
                        float a = (i / (float)segs) * Mathf.PI * 2f;
                        var s = CreatePart(PrimitiveType.Cube, $"RingSeg_{i}", new Vector3(Mathf.Cos(a) * 0.28f, Mathf.Sin(a) * 0.28f, 0f), new Vector3(0.16f, 0.10f, 0.14f), gold);
                        s.transform.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg + 90f);
                    }
                    CreatePart(PrimitiveType.Sphere, "RingBezel", new Vector3(0f, 0.34f, 0f), new Vector3(0.22f, 0.18f, 0.22f), brightGold);
                    break;

                case TreasureJewelryKind.GoldAmulet:
                    var chainL = CreatePart(PrimitiveType.Cube, "ChainL", new Vector3(-0.14f, 0.18f, 0f), new Vector3(0.05f, 0.34f, 0.05f), gold);
                    chainL.transform.localRotation = Quaternion.Euler(0f, 0f, -24f);
                    var chainR = CreatePart(PrimitiveType.Cube, "ChainR", new Vector3(0.14f, 0.18f, 0f), new Vector3(0.05f, 0.34f, 0.05f), gold);
                    chainR.transform.localRotation = Quaternion.Euler(0f, 0f, 24f);
                    var med = CreatePart(PrimitiveType.Cylinder, "Medallion", new Vector3(0f, -0.08f, 0f), new Vector3(0.46f, 0.05f, 0.46f), brightGold);
                    med.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    break;

                case TreasureJewelryKind.GoldChest:
                    CreatePart(PrimitiveType.Cube, "ChestBody", new Vector3(0f, -0.06f, 0f), new Vector3(0.68f, 0.34f, 0.46f), gold);
                    CreatePart(PrimitiveType.Cylinder, "ChestLid", new Vector3(0f, 0.12f, 0f), new Vector3(0.46f, 0.34f, 0.46f), brightGold).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    CreatePart(PrimitiveType.Cube, "Clasp", new Vector3(0f, 0.05f, -0.24f), new Vector3(0.12f, 0.16f, 0.05f), brightGold);
                    break;
            }
        }

        private GameObject CreatePart(PrimitiveType prim, string name, Vector3 localPos, Vector3 localScale, Material mat)
        {
            var go = GameObject.CreatePrimitive(prim);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go;
        }

        private void Update()
        {
            if (IsCollected) return;

            float t = Time.time + _phase;
            transform.position = _origin + Vector3.up * (Mathf.Sin(t * 2.1f) * 0.10f);
            transform.Rotate(0f, 48f * Time.deltaTime, 0f, Space.World);
        }

        public void Collect()
        {
            if (IsCollected) return;
            IsCollected = true;
            gameObject.SetActive(false);
        }

        public void ResetTreasure()
        {
            IsCollected = false;
            transform.position = _origin;
            gameObject.SetActive(true);
        }
    }
}
