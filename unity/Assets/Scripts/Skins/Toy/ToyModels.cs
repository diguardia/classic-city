using System.Collections.Generic;
using LosCocos.Juguetes;
using UnityEngine;

namespace ClassicCity.Skins.Toy
{
    /// <summary>
    /// Every building, road piece and decoration of the house skin, built from kit pieces in tile units (one map
    /// tile = 1 unit; kit models, made at "casillero" scale, are shrunk by <see cref="Kit"/>). A model is identified
    /// by an int (kind &lt;&lt; 16 | variant) and baked once into a <see cref="ToyTemplate"/>. Models face +Z (their
    /// front, with the door); zone models are centred on the zone and stand on y = 0.
    /// </summary>
    public static class ToyModels
    {
        public const int House = 1, Res = 2, Hospital = 3, Church = 4, Com = 5, Ind = 6, EmptyZone = 7, Port = 8,
            Airport = 9, Coal = 10, Nuclear = 11, FireStation = 12, Police = 13, Stadium = 14, Road = 15, Rail = 16,
            Power = 17, Trees = 18, Fountain = 19, Rubble = 20, Radiation = 21, Ash = 22, Cars = 23, Bridge = 24;

        /// <summary>Kit units per map tile (a kit house is ~1.7 wide: about two thirds of a tile).</summary>
        public const float KitPerTile = 2.4f;
        public static float Kit => 1f / KitPerTile;

        public static int Id(int kind, int variant) => (kind << 16) | (variant & 0xFFFF);

        static readonly Dictionary<int, ToyTemplate> cache = new Dictionary<int, ToyTemplate>();

        public static ToyTemplate Get(int id)
        {
            if (cache.TryGetValue(id, out var t)) return t;
            int kind = id >> 16, v = id & 0xFFFF;
            t = ToyKit.Bake((p, root) => Build(p, root, kind, v));
            cache[id] = t;
            return t;
        }

        public static void ClearCache() { cache.Clear(); tops.Clear(); }

        static readonly Dictionary<int, float> tops = new Dictionary<int, float>();

        /// <summary>Highest point of a model (its roof), in tile units.</summary>
        public static float Top(int id)
        {
            if (tops.TryGetValue(id, out var top)) return top;
            top = 0f;
            foreach (var part in Get(id).parts)
            {
                var b = part.mesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var c = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                    top = Mathf.Max(top, part.matrix.MultiplyPoint3x4(c).y);
                }
            }
            tops[id] = top;
            return top;
        }

        static void Build(ToyParts p, Transform t, int kind, int v)
        {
            switch (kind)
            {
                case House: SmallHouse(p, t, v); break;
                case Res: Residential(p, t, v & 3, (v >> 2) & 3, v >> 4); break;
                case Hospital: HospitalModel(p, t); break;
                case Church: ChurchModel(p, t); break;
                case Com: Commercial(p, t, v % 5, (v / 5) % 4, v / 20); break;
                case Ind: Industrial(p, t, v & 3, (v >> 2) & 1, v >> 3); break;
                case EmptyZone: Empty(p, t, v); break;
                case Port: PortModel(p, t); break;
                case Airport: AirportModel(p, t); break;
                case Coal: CoalPlant(p, t); break;
                case Nuclear: NuclearPlant(p, t); break;
                case FireStation: FireStationModel(p, t); break;
                case Police: PoliceModel(p, t); break;
                case Stadium: StadiumModel(p, t, v != 0); break;
                case Road: RoadPiece(p, t, v & 15, (v >> 4) & 1); break;
                case Bridge: BridgePiece(p, t, v & 15); break;
                case Rail: RailPiece(p, t, v & 15, (v >> 4) & 1); break;
                case Power: PowerPiece(p, t, v & 15, (v >> 4) & 1); break;
                case Trees: TreeTile(p, t, v); break;
                case Fountain: FountainModel(p, t); break;
                case Rubble: RubbleModel(p, t, v); break;
                case Radiation: RadiationModel(p, t, v); break;
                case Ash: AshModel(p, t, v); break;
                case Cars: CarsModel(p, t, v); break;
            }
        }

        // ------------------------------------------------------------ helpers

        /// <summary>
        /// Like <see cref="ToyParts.Box"/> but cheap: thin details are plain boxes (24 vertices) and bodies get one
        /// bevel segment. A city has thousands of these; the look at map zoom is the same.
        /// </summary>
        static GameObject B(ToyParts p, string name, Transform t, string mat, float x, float baseY, float z, Vector3 size, float radius,
            bool shadows = true) =>
            BA(p, name, t, mat, new Vector3(x, baseY + size.y * 0.5f, z), size, radius, null, shadows);

        static GameObject BA(ToyParts p, string name, Transform t, string mat, Vector3 center, Vector3 size, float radius,
            Quaternion? rot = null, bool shadows = true)
        {
            var mesh = radius <= 0.025f ? p.Meshes.Box(size) : p.Meshes.RoundedBox(size, radius, 1);
            return p.Part(name, t, mesh, mat, center, rot, null, shadows);
        }

        static float H01(int v, int salt) => ToyHash.Hash01(v, salt, 77);
        static int HI(int v, int salt, int n) => (int)(ToyHash.Hash(v, salt, 77) % (uint)n);

        static GameObject Block(ToyParts p, Transform t, string mat, float x, float z, float w, float d, float h, float y = 0f, bool shadows = true)
        {
            float r = Mathf.Min(0.04f, Mathf.Min(w, Mathf.Min(d, h)) * 0.25f);
            return B(p, "Block", t, mat, x, y, z, new Vector3(w, h, d), r, shadows);
        }

        static void Flat(ToyParts p, Transform t, string mat, float x, float z, float w, float d, float y = 0f, float h = 0.03f) =>
            B(p, "Flat", t, mat, x, y, z, new Vector3(w, h, d), Mathf.Min(0.012f, h * 0.4f), false);

        /// <summary>A storeyed block with a glass band per floor and a flat roof cap.</summary>
        static void Tower(ToyParts p, Transform t, string wall, string roof, float x, float z, float w, float d, int floors,
            float floorH = 0.3f, string glass = "Glass")
        {
            float h = floors * floorH;
            Block(p, t, wall, x, z, w, d, h);
            for (int f = 0; f < floors; f++)
                B(p, "Windows", t, glass, x, f * floorH + floorH * 0.38f, z, new Vector3(w + 0.02f, floorH * 0.34f, d + 0.02f), 0.01f, false);
            Block(p, t, roof, x, z, w + 0.06f, d + 0.06f, 0.06f, h);
        }

        static void Gable(ToyParts p, Transform t, string mat, float x, float y, float z, float w, float d, float h, float rotY = 0f) =>
            p.Part("Roof", t, p.Meshes.GableRoof(w, d, h, 0.03f), mat, new Vector3(x, y, z), Quaternion.Euler(0, rotY, 0));

        static void Door(ToyParts p, Transform t, float x, float z, float w = 0.14f, float h = 0.24f) =>
            B(p, "Door", t, ToyPalette.Door, x, 0f, z, new Vector3(w, h, 0.03f), 0.01f, false);

        /// <summary>
        /// A tree with the kit's silhouettes and greens (round, double, tall, pine, cypress, aromo) but few vertices:
        /// a city map has thousands. Sizes follow the kit tree shrunk to map scale.
        /// </summary>
        static void KitTree(ToyParts p, Transform t, float x, float z, int variant, int seed, float scale = 1f)
        {
            float k = 0.34f * scale * (0.85f + ToyHash.Hash01(seed, 3, 1) * 0.3f);
            var g = ToyParts.Group("Tree", t, new Vector3(x, 0, z), Quaternion.Euler(0, ToyHash.Hash01(seed, 5, 2) * 360f, 0));
            g.localScale = Vector3.one * k;
            string leaves = ToyPalette.Pick(ToyPalette.Leaves, seed);
            var sphere = p.Meshes.Sphere(1);
            switch (variant % 6)
            {
                case 3:
                    p.Part("Trunk", g, p.Meshes.Cylinder(0.1f, 0.3f, 5), ToyPalette.Trunk, Vector3.zero);
                    p.Part("Cone", g, p.Meshes.Cone(0.55f, 0.9f, 7), ToyPalette.Pine, new Vector3(0, 0.25f, 0));
                    p.Part("Cone", g, p.Meshes.Cone(0.4f, 0.75f, 7), ToyPalette.Pine, new Vector3(0, 0.75f, 0));
                    break;
                case 4:
                    p.Part("Trunk", g, p.Meshes.Cylinder(0.08f, 0.25f, 5), ToyPalette.Trunk, Vector3.zero);
                    p.Part("Canopy", g, sphere, ToyPalette.Cypress, new Vector3(0, 0.95f, 0), null, new Vector3(0.32f, 0.85f, 0.32f));
                    break;
                case 5:
                    p.Part("Trunk", g, p.Meshes.Cylinder(0.1f, 0.6f, 5), ToyPalette.Trunk, Vector3.zero);
                    p.Part("Canopy", g, sphere, ToyPalette.Aromo, new Vector3(0, 0.9f, 0), null, new Vector3(0.6f, 0.45f, 0.6f));
                    break;
                case 1:
                    p.Part("Trunk", g, p.Meshes.Cylinder(0.1f, 0.7f, 5), ToyPalette.Trunk, Vector3.zero);
                    p.Part("Canopy", g, sphere, leaves, new Vector3(0, 0.95f, 0), null, Vector3.one * 0.55f);
                    p.Part("Canopy", g, sphere, leaves, new Vector3(0.05f, 1.45f, 0.03f), null, Vector3.one * 0.36f);
                    break;
                case 2:
                    p.Part("Trunk", g, p.Meshes.Cylinder(0.1f, 0.8f, 5), ToyPalette.Trunk, Vector3.zero);
                    p.Part("Canopy", g, sphere, leaves, new Vector3(0, 1.3f, 0), null, new Vector3(0.46f, 0.82f, 0.46f));
                    break;
                default:
                    p.Part("Trunk", g, p.Meshes.Cylinder(0.1f, 0.75f, 5), ToyPalette.Trunk, Vector3.zero);
                    p.Part("Canopy", g, sphere, leaves, new Vector3(0, 1.1f, 0), null, Vector3.one * 0.6f);
                    break;
            }
        }

        static void Bush(ToyParts p, Transform t, float x, float z, float s = 0.12f) =>
            p.Sphere("Bush", t, ToyPalette.Bush, new Vector3(x, s * 0.7f, z), s, new Vector3(s, s * 0.8f, s));

        static string Wall(int v) => ToyPalette.Pick(new[] { "WallWhite", "WallCream", "WallPeach", "WallMint", "WallSky", "WallButter", "WallLilac" }, v);
        static string Roof(int v) => ToyPalette.Pick(new[] { "RoofTerracotta", "RoofTile", "RoofCoral", "RoofTeal", "RoofBlue", "RoofPlum" }, v);

        // ------------------------------------------------------------ residential

        /// <summary>One-tile house of an empty residential zone; <c>v</c> = house tile (0..11: value/3) * 8 + hash.</summary>
        static void SmallHouse(ToyParts p, Transform t, int v)
        {
            int value = (v >> 3) / 3, seed = v & 7;
            float w = 0.52f + value * 0.04f, d = 0.44f, h = 0.3f + (value >= 2 ? 0.04f : 0f);
            string wall = value == 0 ? ToyPalette.Pick(new[] { "WallCream", "WallWhite", "Pirca" }, seed) : Wall(seed + value);
            string roof = value == 0 ? (seed % 2 == 0 ? "Chapa" : "RoofTile") : Roof(seed + value * 2);
            Block(p, t, wall, 0, -0.04f, w, d, h);
            Gable(p, t, roof, 0, h, -0.04f, w + 0.08f, d + 0.08f, 0.2f);
            Door(p, t, 0.1f, d * 0.5f - 0.03f);
            B(p, "Window", t, ToyPalette.Window, -0.12f, 0.12f, d * 0.5f - 0.03f, new Vector3(0.13f, 0.1f, 0.03f), 0.01f, false);
            if (value >= 1) Bush(p, t, -0.3f, 0.32f, 0.08f);
            if (value >= 2) KitTree(p, t, 0.32f, -0.32f, seed, seed + 11, 0.7f);
            if (value >= 3) Flat(p, t, "SwimWater", -0.25f, 0.33f, 0.28f, 0.16f, 0.01f);
        }

        /// <summary>Residential zone 3x3: <paramref name="den"/> 0..3 (houses → tower), <paramref name="value"/> 0..3.</summary>
        static void Residential(ToyParts p, Transform t, int den, int value, int seed)
        {
            string wallA = value == 0 ? ToyPalette.Pick(new[] { "WallCream", "Pirca", "WallWhite" }, seed) : Wall(seed + value);
            string wallB = value == 0 ? "WallWhite" : Wall(seed + value + 3);
            string roofA = value == 0 ? "Chapa" : Roof(seed + value);
            switch (den)
            {
                case 0:
                    for (int i = 0; i < 4; i++)
                    {
                        float x = (i % 2 == 0 ? -0.72f : 0.72f), z = (i < 2 ? -0.62f : 0.72f);
                        var g = ToyParts.Group("House", t, new Vector3(x, 0, z), Quaternion.Euler(0, i < 2 ? 180 : 0, 0));
                        string wall = i % 2 == 0 ? wallA : wallB;
                        Block(p, g, wall, 0, 0, 0.95f, 0.75f, 0.45f);
                        Gable(p, g, value == 0 ? roofA : Roof(seed + i + value), 0, 0.45f, 0, 1.05f, 0.85f, 0.32f);
                        Door(p, g, 0.2f, 0.37f, 0.16f, 0.28f);
                        B(p, "Window", g, ToyPalette.Window, -0.18f, 0.17f, 0.37f, new Vector3(0.22f, 0.16f, 0.03f), 0.01f, false);
                    }
                    break;
                case 1:
                    for (int i = 0; i < 2; i++)
                    {
                        float x = i == 0 ? -0.7f : 0.7f;
                        string wall = i == 0 ? wallA : wallB;
                        Block(p, t, wall, x, 0, 1.2f, 1.3f, 0.95f);
                        for (int f = 0; f < 2; f++)
                            B(p, "Windows", t, ToyPalette.Window, x, 0.14f + f * 0.42f, 0, new Vector3(1.22f, 0.15f, 1.32f), 0.01f, false);
                        Gable(p, t, value == 0 ? roofA : Roof(seed + i + 1 + value), x, 0.95f, 0, 1.3f, 1.4f, 0.4f, 90f);
                        Door(p, t, x + 0.25f, 0.65f, 0.18f, 0.3f);
                    }
                    Bush(p, t, 0, 1.15f);
                    break;
                case 2:
                    Tower(p, t, wallA, "RoofFlat", 0, -0.05f, 2.3f, 1.7f, 3, 0.34f, ToyPalette.Window);
                    for (int f = 1; f < 3; f++)
                        B(p, "Balcony", t, wallB, 0, f * 0.34f - 0.02f, 0.83f, new Vector3(2.1f, 0.05f, 0.18f), 0.02f, false);
                    p.Cylinder("Tank", t, "Steel", new Vector3(0.6f, 1.08f, -0.3f), 0.18f, 0.3f, 10);
                    Door(p, t, 0, 0.82f, 0.3f, 0.3f);
                    break;
                default:
                    Tower(p, t, wallA, "RoofFlat", 0, 0, 2.0f, 2.0f, 5, 0.36f, ToyPalette.Window);
                    Block(p, t, wallB, 0, 0, 0.8f, 0.8f, 0.3f, 1.86f);
                    p.Cylinder("Antenna", t, "Steel", new Vector3(0.2f, 2.1f, 0.2f), 0.03f, 0.4f, 6);
                    Door(p, t, 0, 0.92f, 0.35f, 0.32f);
                    break;
            }
            if (value >= 2) { KitTree(p, t, -1.15f, 1.15f, seed, seed + 5); KitTree(p, t, 1.15f, -1.1f, seed + 1, seed + 9); }
            if (value >= 3 && den >= 2) Flat(p, t, "SwimWater", 1.0f, 1.15f, 0.7f, 0.4f, 0.01f, 0.03f);
            if (value >= 1 && den <= 1) { Bush(p, t, -1.2f, -1.2f); Bush(p, t, 1.2f, 1.2f); }
        }

        static void HospitalModel(ToyParts p, Transform t)
        {
            Tower(p, t, "WallWhite", "RoofFlat", 0, -0.1f, 2.4f, 1.6f, 3, 0.36f);
            Block(p, t, "WallWhite", 0, 0.85f, 0.9f, 0.4f, 0.45f);
            B(p, "Cross", t, "CrossRed", 0, 1.14f, -0.1f, new Vector3(0.5f, 0.06f, 0.16f), 0.02f, false);
            B(p, "Cross", t, "CrossRed", 0, 1.14f, -0.1f, new Vector3(0.16f, 0.06f, 0.5f), 0.02f, false);
            B(p, "Sign", t, "CrossRed", 0, 0.47f, 1.06f, new Vector3(0.5f, 0.12f, 0.03f), 0.01f, false);
            Door(p, t, 0, 1.06f, 0.36f, 0.3f);
            KitTree(p, t, -1.2f, 1.1f, 0, 3); KitTree(p, t, 1.2f, 1.1f, 1, 4);
        }

        static void ChurchModel(ToyParts p, Transform t)
        {
            Block(p, t, "WallCream", 0, -0.2f, 1.1f, 1.9f, 0.85f);
            Gable(p, t, "RoofTerracotta", 0, 0.85f, -0.2f, 1.25f, 2.0f, 0.55f, 90f);
            Block(p, t, "WallCream", 0, 0.85f, 0.55f, 0.55f, 1.6f);
            p.Part("Spire", t, p.Meshes.Cone(0.36f, 0.7f, 8), "RoofTerracotta", new Vector3(0, 1.6f, 0.85f));
            B(p, "Bell", t, ToyPalette.Door, 0, 1.2f, 1.12f, new Vector3(0.2f, 0.26f, 0.03f), 0.02f, false);
            Door(p, t, 0, 1.12f, 0.24f, 0.4f);
            KitTree(p, t, -1.1f, 1.1f, 4, 2); KitTree(p, t, 1.1f, 1.0f, 4, 6);
        }

        // ------------------------------------------------------------ commercial

        static string Awning(int v) => ToyPalette.Pick(ToyPalette.Awnings, v);

        static void Shop(ToyParts p, Transform t, float x, float z, float w, string wall, string awning, float h = 0.6f)
        {
            const float d = 0.9f;
            Block(p, t, wall, x, z, w, d, h);
            Block(p, t, "RoofFlat", x, z, w + 0.06f, d + 0.06f, 0.06f, h);
            B(p, "Vidriera", t, ToyPalette.Window, x - w * 0.12f, 0.08f, z + d * 0.5f, new Vector3(w * 0.5f, 0.28f, 0.03f), 0.01f, false);
            Door(p, t, x + w * 0.3f, z + d * 0.5f, 0.16f, 0.32f);
            BA(p, "Awning", t, awning, new Vector3(x, 0.46f, z + d * 0.5f + 0.1f), new Vector3(w * 0.95f, 0.04f, 0.24f), 0.015f, Quaternion.Euler(22f, 0, 0));
            B(p, "Sign", t, "SignBoard", x, h + 0.06f, z + d * 0.5f - 0.08f, new Vector3(w * 0.6f, 0.16f, 0.04f), 0.02f);
        }

        /// <summary>Commercial zone 3x3: <paramref name="den"/> 0..4 (kiosks → office tower), <paramref name="value"/> 0..3.</summary>
        static void Commercial(ToyParts p, Transform t, int den, int value, int seed)
        {
            string wall = Wall(seed + value * 2 + 1);
            switch (den)
            {
                case 0:
                    Shop(p, t, -0.7f, 0.4f, 1.2f, wall, Awning(seed));
                    Shop(p, t, 0.75f, 0.4f, 1.1f, Wall(seed + 3), Awning(seed + 1));
                    Bush(p, t, -1.1f, -1.1f); Bush(p, t, 1.0f, -1.0f);
                    break;
                case 1:
                    for (int i = 0; i < 3; i++) Shop(p, t, -0.95f + i * 0.95f, 0.45f, 0.9f, Wall(seed + i + value), Awning(seed + i), 0.62f + 0.12f * (i % 2));
                    Block(p, t, "Concrete", 0, -0.8f, 2.6f, 1.0f, 0.04f, 0f, false);
                    break;
                case 2:
                    Block(p, t, wall, 0, 0, 2.5f, 2.0f, 1.0f);
                    B(p, "Vidriera", t, ToyPalette.Window, 0, 0.08f, 1.0f, new Vector3(2.1f, 0.3f, 0.03f), 0.01f, false);
                    B(p, "Windows", t, ToyPalette.Window, 0, 0.62f, 0, new Vector3(2.52f, 0.16f, 2.02f), 0.01f, false);
                    BA(p, "Awning", t, Awning(seed + value), new Vector3(0, 0.48f, 1.14f), new Vector3(2.3f, 0.05f, 0.3f), 0.02f, Quaternion.Euler(20f, 0, 0));
                    Block(p, t, "RoofFlat", 0, 0, 2.56f, 2.06f, 0.06f, 1.0f);
                    B(p, "Sign", t, "SignBoard", 0, 1.06f, 0.85f, new Vector3(1.4f, 0.3f, 0.05f), 0.03f);
                    break;
                case 3:
                    Tower(p, t, value >= 2 ? "WallSky" : wall, "RoofFlat", 0, 0, 2.3f, 2.1f, 4, 0.34f);
                    BA(p, "Awning", t, Awning(seed), new Vector3(0, 0.3f, 1.08f), new Vector3(1.0f, 0.05f, 0.24f), 0.02f, Quaternion.Euler(20f, 0, 0));
                    Door(p, t, 0, 1.01f, 0.4f, 0.28f);
                    break;
                default:
                    Tower(p, t, value >= 2 ? "WallSky" : "WallWhite", "RoofFlat", 0, 0, 2.1f, 2.1f, 7, 0.34f, value >= 1 ? "Glass" : ToyPalette.Window);
                    Block(p, t, "Steel", 0, 0, 1.0f, 1.0f, 0.25f, 2.44f);
                    p.Cylinder("Antenna", t, "Steel", new Vector3(0, 2.69f, 0), 0.04f, 0.6f, 6);
                    p.Sphere("Light", t, "CrossRed", new Vector3(0, 3.32f, 0), 0.06f);
                    Door(p, t, 0, 0.96f, 0.45f, 0.3f);
                    break;
            }
            if (value >= 2 && den >= 2) { KitTree(p, t, -1.25f, 1.25f, 0, seed); KitTree(p, t, 1.25f, 1.25f, 2, seed + 1); }
        }

        // ------------------------------------------------------------ industrial

        static void Chimney(ToyParts p, Transform t, float x, float z, float r, float h, string mat = "Chimney")
        {
            p.Cylinder("Chimney", t, mat, new Vector3(x, 0, z), r, h, 10);
            p.Cylinder("Band", t, "WallWhite", new Vector3(x, h - 0.22f, z), r + 0.015f, 0.1f, 10, false);
        }

        /// <summary>Industrial zone 3x3: <paramref name="den"/> 0..3 (shed → plant), <paramref name="value"/> 0..1.</summary>
        static void Industrial(ToyParts p, Transform t, int den, int value, int seed)
        {
            string wall = value == 0 ? ToyPalette.Pick(new[] { "Pirca", "WallCream", "Concrete" }, seed) : ToyPalette.Pick(new[] { "WallSky", "WallMint", "WallButter" }, seed);
            string roof = value == 0 ? "Chapa" : ToyPalette.Pick(new[] { "RoofTeal", "RoofBlue", "RoofTerracotta" }, seed);
            switch (den)
            {
                case 0:
                    Block(p, t, wall, -0.3f, -0.2f, 1.8f, 1.4f, 0.6f);
                    Gable(p, t, roof, -0.3f, 0.6f, -0.2f, 1.9f, 1.5f, 0.35f);
                    B(p, "Gate", t, "Chapa", -0.3f, 0, 0.5f, new Vector3(0.6f, 0.45f, 0.03f), 0.01f, false);
                    Crates(p, t, 0.95f, 0.8f, seed);
                    break;
                case 1:
                    Block(p, t, wall, 0, -0.3f, 2.4f, 1.6f, 0.75f);
                    Block(p, t, roof, 0, -0.3f, 2.46f, 1.66f, 0.08f, 0.75f);
                    B(p, "Gate", t, "Chapa", -0.5f, 0, 0.5f, new Vector3(0.7f, 0.55f, 0.03f), 0.01f, false);
                    Chimney(p, t, 0.8f, -0.6f, 0.13f, 1.5f);
                    Crates(p, t, 0.6f, 0.95f, seed);
                    break;
                case 2:
                    Block(p, t, wall, 0, -0.1f, 2.5f, 2.0f, 0.8f);
                    for (int i = 0; i < 4; i++)
                        BA(p, "Sawtooth", t, roof, new Vector3(-0.95f + i * 0.63f, 0.95f, -0.1f), new Vector3(0.6f, 0.06f, 2.0f), 0.02f, Quaternion.Euler(0, 0, 28f));
                    B(p, "Windows", t, "Glass", 0, 0.45f, -0.1f, new Vector3(2.52f, 0.14f, 2.02f), 0.01f, false);
                    Chimney(p, t, 0.9f, -0.85f, 0.15f, 2.0f);
                    Chimney(p, t, 0.5f, -0.85f, 0.12f, 1.6f);
                    break;
                default:
                    Block(p, t, wall, -0.35f, 0.1f, 1.9f, 2.4f, 1.0f);
                    Block(p, t, roof, -0.35f, 0.1f, 1.96f, 2.46f, 0.08f, 1.0f);
                    B(p, "Windows", t, "Glass", -0.35f, 0.55f, 0.1f, new Vector3(1.92f, 0.14f, 2.42f), 0.01f, false);
                    for (int i = 0; i < 2; i++)
                    {
                        p.Cylinder("Silo", t, "Steel", new Vector3(1.05f, 0, -0.75f + i * 0.75f), 0.32f, 1.3f, 12);
                        p.Sphere("Cap", t, "Steel", new Vector3(1.05f, 1.3f, -0.75f + i * 0.75f), 0.32f, new Vector3(0.32f, 0.16f, 0.32f));
                    }
                    Chimney(p, t, 1.05f, 0.9f, 0.18f, 2.6f);
                    break;
            }
        }

        static void Crates(ToyParts p, Transform t, float x, float z, int seed)
        {
            for (int i = 0; i < 3; i++)
                Block(p, t, i == 2 ? ToyPalette.Pick(new[] { "ContainerRed", "ContainerBlue", "ContainerGreen" }, seed) : ToyPalette.Wood,
                    x + (i == 1 ? 0.28f : 0f), z, 0.24f, 0.24f, 0.22f, i == 2 ? 0.22f : 0f);
        }

        // ------------------------------------------------------------ empty zones (0 res, 1 com, 2 ind)

        static void Empty(ToyParts p, Transform t, int kind)
        {
            string color = kind == 0 ? "ContainerGreen" : kind == 1 ? "ContainerBlue" : "Crane";
            // "Lote en venta": a post with a board in the zone colour, and stakes at the corners.
            p.Cylinder("Post", t, ToyPalette.Wood, new Vector3(0.6f, 0, 0.6f), 0.035f, 0.55f, 6);
            B(p, "Board", t, ToyPalette.SaleSign, 0.6f, 0.4f, 0.62f, new Vector3(0.5f, 0.3f, 0.04f), 0.02f);
            B(p, "Stripe", t, color, 0.6f, 0.47f, 0.645f, new Vector3(0.42f, 0.08f, 0.01f), 0.005f, false);
            for (int i = 0; i < 4; i++)
                B(p, "Stake", t, ToyPalette.Fence, (i % 2 == 0 ? -1.35f : 1.35f), 0, (i < 2 ? -1.35f : 1.35f), new Vector3(0.06f, 0.16f, 0.06f), 0.015f);
        }

        // ------------------------------------------------------------ services and big buildings

        static void FireStationModel(ToyParts p, Transform t)
        {
            Block(p, t, "ChaletRed", 0, -0.2f, 2.3f, 1.6f, 0.85f);
            Block(p, t, "RoofFlat", 0, -0.2f, 2.36f, 1.66f, 0.07f, 0.85f);
            for (int i = 0; i < 2; i++) B(p, "Garage", t, "WallWhite", -0.5f + i * 0.75f, 0, 0.6f, new Vector3(0.55f, 0.55f, 0.03f), 0.01f, false);
            Block(p, t, "ChaletRed", 0.85f, -0.6f, 0.5f, 0.5f, 1.5f);
            Block(p, t, "RoofFlat", 0.85f, -0.6f, 0.58f, 0.58f, 0.07f, 1.5f);
            var truck = ToyParts.Group("Truck", t, new Vector3(-0.15f, 0, 1.1f), Quaternion.Euler(0, 90, 0));
            Block(p, truck, "ChaletRed", 0, 0, 0.36f, 0.75f, 0.28f, 0.04f);
            B(p, "Ladder", truck, "Steel", 0, 0.32f, -0.05f, new Vector3(0.12f, 0.04f, 0.6f), 0.01f);
        }

        static void PoliceModel(ToyParts p, Transform t)
        {
            Tower(p, t, "WallSky", "RoofFlat", 0, -0.2f, 2.3f, 1.6f, 2, 0.42f, ToyPalette.Window);
            B(p, "Stripe", t, "ToyBlue", 0, 0.3f, -0.2f, new Vector3(2.32f, 0.08f, 1.62f), 0.01f, false);
            B(p, "Sign", t, "ToyBlue", 0, 0.9f, 0.62f, new Vector3(0.9f, 0.18f, 0.04f), 0.02f);
            p.Sphere("Siren", t, "ToyBlue", new Vector3(-0.2f, 0.93f, -0.2f), 0.09f);
            p.Sphere("Siren", t, "CrossRed", new Vector3(0.2f, 0.93f, -0.2f), 0.09f);
            Door(p, t, 0, 0.61f, 0.3f, 0.3f);
            var car = ToyParts.Group("Car", t, new Vector3(0.7f, 0, 1.1f), Quaternion.Euler(0, 0, 0));
            car.localScale = Vector3.one * Kit;
            VehicleModel.BuildCar(car, 1, ToyKit.Mat, p.Meshes);
        }

        static void CoalPlant(ToyParts p, Transform t)
        {
            Block(p, t, "Pirca", -0.4f, 0.2f, 2.6f, 2.4f, 1.2f);
            Block(p, t, "Ash", -0.4f, 0.2f, 2.66f, 2.46f, 0.1f, 1.2f);
            B(p, "Windows", t, "Glass", -0.4f, 0.7f, 0.2f, new Vector3(2.62f, 0.16f, 2.42f), 0.01f, false);
            Chimney(p, t, 1.35f, -1.2f, 0.25f, 3.4f);
            Chimney(p, t, 0.65f, -1.35f, 0.22f, 3.0f);
            for (int i = 0; i < 3; i++)
                p.Part("Coal", t, p.Meshes.Cone(0.45f, 0.45f, 8), "Coal", new Vector3(-1.3f + i * 0.5f, 0, -1.4f + (i % 2) * 0.2f));
        }

        static void NuclearPlant(ToyParts p, Transform t)
        {
            for (int i = 0; i < 2; i++)
            {
                float x = -1.0f + i * 1.3f;
                p.Cylinder("Tower", t, "Marble", new Vector3(x, 0, -0.9f), 0.62f, 1.9f, 16);
                p.Cylinder("Rim", t, "Concrete", new Vector3(x, 1.85f, -0.9f), 0.66f, 0.1f, 16, false);
            }
            p.Cylinder("Reactor", t, "WallWhite", new Vector3(0.6f, 0, 0.9f), 0.65f, 0.7f, 16);
            p.Sphere("Dome", t, "WallWhite", new Vector3(0.6f, 0.7f, 0.9f), 0.65f, new Vector3(0.65f, 0.5f, 0.65f));
            B(p, "Stripe", t, "FlagSun", 0.6f, 0.45f, 0.9f, new Vector3(1.34f, 0.1f, 1.34f), 0.05f, false);
            Block(p, t, "Concrete", -0.9f, 1.0f, 1.4f, 0.9f, 0.6f);
            B(p, "Windows", t, "Glass", -0.9f, 0.3f, 1.0f, new Vector3(1.42f, 0.12f, 0.92f), 0.01f, false);
        }

        static void StadiumModel(ToyParts p, Transform t, bool full)
        {
            Flat(p, t, "Pitch", 0, 0, 2.4f, 1.6f, 0.0f, 0.05f);
            B(p, "Line", t, "LineWhite", 0, 0.05f, 0, new Vector3(0.04f, 0.005f, 1.5f), 0.002f, false);
            p.Cylinder("Circle", t, "LineWhite", new Vector3(0, 0.045f, 0), 0.25f, 0.01f, 16, false);
            p.Cylinder("CircleIn", t, "Pitch", new Vector3(0, 0.05f, 0), 0.22f, 0.01f, 16, false);
            string[] crowd = { "ConfettiPink", "ToyBlue", "FlagSun", "WallWhite", "ContainerRed" };
            for (int side = 0; side < 4; side++)
            {
                bool longSide = side % 2 == 0;
                float len = longSide ? 3.1f : 2.2f, off = longSide ? 1.15f : 1.55f;
                var g = ToyParts.Group("Stand", t, Vector3.zero, Quaternion.Euler(0, side * 90, 0));
                for (int row = 0; row < 3; row++)
                    Block(p, g, row == 2 ? "WallWhite" : "Concrete", 0, off + row * 0.18f, len + row * 0.3f, 0.2f, 0.18f + row * 0.2f);
                if (full)
                    for (int i = 0; i < 9; i++)
                        p.Sphere("Fan", g, crowd[(i + side) % crowd.Length], new Vector3(-len * 0.45f + i * len * 0.11f, 0.42f + (i % 2) * 0.2f, off + 0.08f + (i % 2) * 0.18f), 0.06f);
            }
            for (int i = 0; i < 4; i++)
                p.Cylinder("Mast", t, "Steel", new Vector3(i % 2 == 0 ? -1.75f : 1.75f, 0, i < 2 ? -1.75f : 1.75f), 0.04f, 1.6f, 6);
        }

        static void PortModel(ToyParts p, Transform t)
        {
            Block(p, t, "Concrete", 0, 0, 3.8f, 3.8f, 0.1f, 0f, false);
            Block(p, t, "Chapa", -0.9f, -0.9f, 1.8f, 1.4f, 0.7f, 0.1f);
            Gable(p, t, "RoofTeal", -0.9f, 0.8f, -0.9f, 1.9f, 1.5f, 0.3f);
            string[] boxes = { "ContainerRed", "ContainerBlue", "ContainerGreen", "Crane" };
            for (int i = 0; i < 6; i++)
                Block(p, t, boxes[i % 4], 0.6f + (i % 3) * 0.45f, -1.2f + (i / 3) * 0.5f, 0.4f, 0.85f, 0.3f, 0.1f + (i == 1 ? 0.3f : 0f));
            for (int c = 0; c < 2; c++)
            {
                float x = -1.0f + c * 1.6f;
                B(p, "CraneLeg", t, "Crane", x - 0.3f, 0.1f, 1.2f, new Vector3(0.08f, 1.5f, 0.08f), 0.02f);
                B(p, "CraneLeg", t, "Crane", x + 0.3f, 0.1f, 1.2f, new Vector3(0.08f, 1.5f, 0.08f), 0.02f);
                B(p, "CraneArm", t, "Crane", x, 1.55f, 1.5f, new Vector3(0.7f, 0.1f, 1.6f), 0.02f);
                B(p, "Cabin", t, "WallWhite", x, 1.35f, 1.0f, new Vector3(0.3f, 0.2f, 0.25f), 0.03f);
            }
            for (int i = 0; i < 6; i++) p.Cylinder("Bollard", t, "Ash", new Vector3(-1.6f + i * 0.64f, 0.1f, 1.8f), 0.05f, 0.1f, 6);
        }

        static void AirportModel(ToyParts p, Transform t)
        {
            // Runway along x at the front, taxi apron behind, terminal and tower at the back.
            Flat(p, t, "Asphalt", 0, 1.6f, 5.8f, 1.2f, 0f, 0.04f);
            for (int i = 0; i < 8; i++) B(p, "Dash", t, "LineWhite", -2.45f + i * 0.7f, 0.04f, 1.6f, new Vector3(0.36f, 0.005f, 0.06f), 0.002f, false);
            Flat(p, t, "Concrete", 0.4f, 0.0f, 4.6f, 1.8f, 0f, 0.03f);
            Tower(p, t, "WallWhite", "RoofTeal", -0.9f, -1.9f, 3.2f, 1.2f, 2, 0.4f, "Glass");
            p.Cylinder("ControlTower", t, "WallWhite", new Vector3(1.6f, 0, -1.8f), 0.22f, 1.8f, 10);
            p.Cylinder("Cab", t, "Glass", new Vector3(1.6f, 1.8f, -1.8f), 0.38f, 0.3f, 10);
            p.Cylinder("CabRoof", t, "RoofTeal", new Vector3(1.6f, 2.1f, -1.8f), 0.42f, 0.08f, 10);
            Block(p, t, "Chapa", 2.3f, -0.6f, 1.0f, 1.4f, 0.7f);
            Gable(p, t, "Chapa", 2.3f, 0.7f, -0.6f, 1.06f, 1.46f, 0.25f, 90f);
            // A parked plane on the apron.
            var plane = ToyParts.Group("Plane", t, new Vector3(-0.2f, 0, 0.1f), Quaternion.Euler(0, 90, 0));
            Plane(p, plane);
            for (int i = 0; i < 10; i++)
                p.Sphere("Light", t, i % 2 == 0 ? "LampLight" : "ContainerBlue", new Vector3(-2.8f + i * 0.62f, 0.04f, 2.25f), 0.04f);
        }

        /// <summary>Small passenger plane facing +Z (also used by the flying sprite).</summary>
        public static void Plane(ToyParts p, Transform t)
        {
            p.Part("Fuselage", t, p.Meshes.Capsule(0.12f, 1.1f, 10, 3), "WallWhite", new Vector3(0, 0.25f, 0), Quaternion.Euler(90, 0, 0));
            B(p, "Wing", t, "WallWhite", 0, 0.2f, 0.05f, new Vector3(1.2f, 0.04f, 0.28f), 0.02f);
            B(p, "Tail", t, "ToyBlue", 0, 0.28f, -0.48f, new Vector3(0.04f, 0.26f, 0.2f), 0.02f);
            B(p, "Stab", t, "WallWhite", 0, 0.3f, -0.48f, new Vector3(0.45f, 0.03f, 0.14f), 0.01f);
            B(p, "Stripe", t, "ToyBlue", 0, 0.28f, 0, new Vector3(0.245f, 0.04f, 0.9f), 0.01f, false);
        }

        // ------------------------------------------------------------ networks (mask: 1 N, 2 E, 4 S, 8 W)

        static readonly Vector3[] dirs = { new Vector3(0, 0, 1), new Vector3(1, 0, 0), new Vector3(0, 0, -1), new Vector3(-1, 0, 0) };

        static void RoadPiece(ToyParts p, Transform t, int mask, int power)
        {
            int arms = 0;
            for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) arms++;
            for (int i = 0; i < 4; i++)
            {
                var d = dirs[i];
                bool open = (mask & (1 << i)) != 0;
                var side = new Vector3(d.z, 0, -d.x);
                if (!open)
                {
                    // Curb and sidewalk where the road does not continue.
                    var c = d * 0.44f;
                    BA(p, "Sidewalk", t, ToyPalette.Sidewalk, new Vector3(c.x, 0.025f, c.z),
                        new Vector3(Mathf.Abs(d.x) > 0 ? 0.12f : 1f, 0.05f, Mathf.Abs(d.z) > 0 ? 0.12f : 1f), 0.015f, null, false);
                }
                else if (arms <= 2)
                {
                    var c = d * 0.3f;
                    BA(p, "Dash", t, ToyPalette.RoadLine, new Vector3(c.x, 0.006f, c.z),
                        new Vector3(Mathf.Abs(d.x) > 0 ? 0.22f : 0.05f, 0.01f, Mathf.Abs(d.z) > 0 ? 0.22f : 0.05f), 0.004f, null, false);
                }
                else
                {
                    // Zebra crossing at each arm of an intersection.
                    for (int k = -2; k <= 2; k++)
                    {
                        var c = d * 0.4f + side * (k * 0.15f);
                        BA(p, "Zebra", t, ToyPalette.RoadLine, new Vector3(c.x, 0.006f, c.z),
                            new Vector3(Mathf.Abs(d.x) > 0 ? 0.16f : 0.07f, 0.01f, Mathf.Abs(d.z) > 0 ? 0.16f : 0.07f), 0.004f, null, false);
                    }
                }
            }
            if (power != 0) Pole(p, t, new Vector3(0.42f, 0, 0.42f));
        }

        static void BridgePiece(ToyParts p, Transform t, int mask)
        {
            bool alongX = (mask & (2 | 8)) != 0 || mask == 0;
            var size = alongX ? new Vector3(1.0f, 0.06f, 0.8f) : new Vector3(0.8f, 0.06f, 1.0f);
            B(p, "Deck", t, "Asphalt", 0, 0.04f, 0, size, 0.02f);
            for (int s = -1; s <= 1; s += 2)
            {
                var off = alongX ? new Vector3(0, 0, s * 0.42f) : new Vector3(s * 0.42f, 0, 0);
                B(p, "Rail", t, ToyPalette.Fence, off.x, 0.1f, off.z, alongX ? new Vector3(1.0f, 0.08f, 0.05f) : new Vector3(0.05f, 0.08f, 1.0f), 0.02f);
            }
            p.Cylinder("Pillar", t, "Concrete", new Vector3(0, -0.2f, 0), 0.1f, 0.25f, 8, false);
            B(p, "Dash", t, ToyPalette.RoadLine, 0, 0.1f, 0, alongX ? new Vector3(0.3f, 0.01f, 0.05f) : new Vector3(0.05f, 0.01f, 0.3f), 0.004f, false);
        }

        static void RailPiece(ToyParts p, Transform t, int mask, int overWater)
        {
            if (mask == 0) mask = 2 | 8;
            if (overWater != 0) B(p, "Deck", t, ToyPalette.Wood, 0, 0.0f, 0, new Vector3(0.8f, 0.06f, 0.8f), 0.02f);
            float y = overWater != 0 ? 0.06f : 0f;
            for (int i = 0; i < 4; i++)
            {
                if ((mask & (1 << i)) == 0) continue;
                var d = dirs[i];
                var side = new Vector3(d.z, 0, -d.x);
                for (int k = 0; k < 3; k++)
                {
                    var c = d * (0.08f + k * 0.15f);
                    BA(p, "Sleeper", t, "WoodDark", new Vector3(c.x, y + 0.015f, c.z),
                        new Vector3(Mathf.Abs(d.x) > 0 ? 0.07f : 0.5f, 0.03f, Mathf.Abs(d.z) > 0 ? 0.07f : 0.5f), 0.01f, null, false);
                }
                for (int s = -1; s <= 1; s += 2)
                {
                    var c = d * 0.25f + side * (s * 0.14f);
                    BA(p, "Rail", t, "Rail", new Vector3(c.x, y + 0.045f, c.z),
                        new Vector3(Mathf.Abs(d.x) > 0 ? 0.52f : 0.035f, 0.035f, Mathf.Abs(d.z) > 0 ? 0.52f : 0.035f), 0.008f, null, false);
                }
            }
        }

        static void Pole(ToyParts p, Transform t, Vector3 at)
        {
            p.Cylinder("Pole", t, ToyPalette.Wood, at, 0.03f, 0.75f, 6);
            B(p, "Arm", t, ToyPalette.Wood, at.x, 0.68f, at.z, new Vector3(0.3f, 0.04f, 0.04f), 0.01f);
        }

        static void PowerPiece(ToyParts p, Transform t, int mask, int overWater)
        {
            if (mask == 0) mask = 2 | 8;
            if (overWater != 0) p.Cylinder("Base", t, "Concrete", new Vector3(0, -0.12f, 0), 0.08f, 0.14f, 8, false);
            Pole(p, t, Vector3.zero);
            for (int i = 0; i < 4; i++)
            {
                if ((mask & (1 << i)) == 0) continue;
                var d = dirs[i];
                var c = d * 0.25f;
                for (int s = -1; s <= 1; s += 2)
                {
                    var side = new Vector3(Mathf.Abs(d.z), 0, Mathf.Abs(d.x)) * (s * 0.12f);
                    BA(p, "Wire", t, "Ash", new Vector3(c.x + side.x, 0.71f, c.z + side.z),
                        new Vector3(Mathf.Abs(d.x) > 0 ? 0.5f : 0.015f, 0.015f, Mathf.Abs(d.z) > 0 ? 0.5f : 0.015f), 0.004f, null, false);
                }
            }
        }

        // ------------------------------------------------------------ nature and ruins

        /// <summary>Woods: <c>v</c> = density (0 edge, 1 thick) * 8 + seed.</summary>
        static void TreeTile(ToyParts p, Transform t, int v)
        {
            int seed = v & 7;
            bool thick = (v >> 3) != 0;
            int n = thick ? 2 + seed % 2 : 1;
            for (int i = 0; i < n; i++)
            {
                float x = n == 1 ? (H01(seed, 1) - 0.5f) * 0.3f : -0.22f + (i % 2) * 0.44f + (H01(seed, i + 3) - 0.5f) * 0.12f;
                float z = n == 1 ? (H01(seed, 2) - 0.5f) * 0.3f : (i < 2 ? 0.2f : -0.24f) + (H01(seed, i + 9) - 0.5f) * 0.12f;
                KitTree(p, t, x, z, HI(seed, i, 6), seed * 13 + i, thick ? 1.05f : 0.9f);
            }
        }

        static void FountainModel(ToyParts p, Transform t)
        {
            p.Cylinder("Basin", t, "Stone", Vector3.zero, 0.36f, 0.12f, 14);
            p.Cylinder("Water", t, "Water", new Vector3(0, 0.12f, 0), 0.31f, 0.01f, 14, false);
            p.Cylinder("Spout", t, "Stone", new Vector3(0, 0.12f, 0), 0.06f, 0.22f, 8);
            p.Sphere("Splash", t, "Water", new Vector3(0, 0.38f, 0), 0.08f);
            Bush(p, t, -0.4f, 0.4f, 0.09f); Bush(p, t, 0.4f, -0.4f, 0.09f);
        }

        static void RubbleModel(ToyParts p, Transform t, int seed)
        {
            for (int i = 0; i < 4; i++)
                BA(p, "Rock", t, i % 2 == 0 ? ToyPalette.Rock : "Pirca",
                    new Vector3((H01(seed, i) - 0.5f) * 0.6f, 0.05f, (H01(seed, i + 5) - 0.5f) * 0.6f),
                    new Vector3(0.18f, 0.1f, 0.14f), 0.02f, Quaternion.Euler(0, H01(seed, i + 9) * 90f, 12f));
        }

        static void RadiationModel(ToyParts p, Transform t, int seed)
        {
            for (int i = 0; i < 3; i++)
                p.Sphere("Glow", t, "Rad", new Vector3((H01(seed, i) - 0.5f) * 0.6f, 0.04f, (H01(seed, i + 4) - 0.5f) * 0.6f), 0.07f,
                    new Vector3(0.09f, 0.04f, 0.09f), false);
        }

        static void AshModel(ToyParts p, Transform t, int seed)
        {
            for (int i = 0; i < 3; i++)
                BA(p, "Charred", t, "Ash", new Vector3((H01(seed, i) - 0.5f) * 0.5f, 0.06f, (H01(seed, i + 3) - 0.5f) * 0.5f),
                    new Vector3(0.22f, 0.12f, 0.1f), 0.02f, Quaternion.Euler(0, H01(seed, i + 7) * 180f, 0));
        }

        public static readonly string[] CarColors = { "CarRed", "CarBlue", "CarCream", "FititoSky", "FititoMint", "PickupGreen", "BusOrange" };

        /// <summary>One moving car (front +X), plain boxes: hundreds drive around at once.</summary>
        public static void MovingCar(ToyParts p, Transform t, string body)
        {
            B(p, "Body", t, body, 0, 0.03f, 0, new Vector3(0.5f, 0.12f, 0.24f), 0f);
            B(p, "Cabin", t, body, -0.04f, 0.15f, 0, new Vector3(0.28f, 0.1f, 0.22f), 0f);
            B(p, "Glass", t, ToyPalette.Window, -0.04f, 0.17f, 0, new Vector3(0.29f, 0.06f, 0.23f), 0f, false);
        }

        public static readonly string[] ShirtColors = { "CarRed", "CarBlue", "FititoMint", "BusOrange", "CarCream" };

        /// <summary>A walking neighbour (front +X): legs, shirt and head, a few boxes.</summary>
        public static void Walker(ToyParts p, Transform t, string shirt)
        {
            B(p, "Legs", t, "Asphalt", 0, 0.0f, 0, new Vector3(0.06f, 0.09f, 0.08f), 0f, false);
            B(p, "Shirt", t, shirt, 0, 0.09f, 0, new Vector3(0.07f, 0.1f, 0.1f), 0f, false);
            B(p, "Head", t, "Skin", 0, 0.19f, 0, new Vector3(0.07f, 0.07f, 0.07f), 0f, false);
        }

        /// <summary>Traffic: <c>v</c> = (direction 0 along x / 1 along z) | count (1..3) &lt;&lt; 1 | seed &lt;&lt; 3.</summary>
        static void CarsModel(ToyParts p, Transform t, int v)
        {
            bool alongZ = (v & 1) != 0;
            int count = (v >> 1) & 3, seed = v >> 3;
            for (int i = 0; i < count; i++)
            {
                float along = -0.3f + i * 0.3f + (H01(seed, i) - 0.5f) * 0.08f;
                float lane = (i % 2 == 0 ? 0.17f : -0.17f);
                var pos = alongZ ? new Vector3(lane, 0, along) : new Vector3(along, 0, lane);
                float yaw = alongZ ? (lane > 0 ? -90f : 90f) : (lane > 0 ? 180f : 0f);
                var g = ToyParts.Group("Car", t, pos, Quaternion.Euler(0, yaw, 0));
                // Low-poly stand-in for the kit car (same proportions and body colours): there can be thousands.
                string body = ToyPalette.Pick(new[] { "CarRed", "CarBlue", "CarCream", "FititoSky", "FititoMint", "PickupGreen", "BusOrange" }, HI(seed, i + 20, 7));
                B(p, "Body", g, body, 0, 0.03f, 0, new Vector3(0.5f, 0.12f, 0.24f), 0.04f);
                B(p, "Cabin", g, body, -0.04f, 0.15f, 0, new Vector3(0.28f, 0.1f, 0.22f), 0.03f);
                B(p, "Glass", g, ToyPalette.Window, -0.04f, 0.17f, 0, new Vector3(0.29f, 0.06f, 0.23f), 0f, false);
            }
        }
    }
}
