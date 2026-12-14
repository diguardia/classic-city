using System.Collections.Generic;
using UnityEngine;

namespace LosCocos.Juguetes
{
    /// <summary>
    /// Paleta pastel y cálida del estilo "Clay / Soft Low Poly".
    /// Cada clave corresponde a un material compartido y mate.
    /// </summary>
    public static class ToyPalette
    {
        public readonly struct Entry
        {
            public readonly string Key;
            public readonly Color Color;
            public readonly float Emission;

            public Entry(string key, string hex, float emission = 0f)
            {
                Key = key;
                ColorUtility.TryParseHtmlString(hex, out Color);
                Emission = emission;
            }
        }

        // Terreno y calles
        public const string Grass = "Grass";
        public const string ParkLawn = "ParkLawn";
        public const string Road = "Road";
        public const string RoadLine = "RoadLine";
        public const string Sidewalk = "Sidewalk";
        /// <summary>Calles de ripio de las afueras.</summary>
        public const string Ripio = "Ripio";
        public const string Plaza = "Plaza";

        // Parque del jugador
        public const string Fence = "Fence";
        public const string ParkAccent = "ParkAccent";
        public const string ParkSign = "ParkSign";
        public const string SaleSign = "SaleSign";

        // Edificios
        public static readonly string[] Walls = { "WallWhite", "WallCream", "WallWhite", "WallPeach", "WallWhite", "WallButter", "WallMint", "WallSky" };
        public static readonly string[] Roofs = { "RoofTerracotta", "RoofTile", "RoofCoral", "RoofTerracotta", "RoofTile", "RoofTeal", "RoofTerracotta" };
        public static readonly string[] Awnings = { "AwningRed", "AwningBlue", "AwningYellow", "AwningGreen" };
        public const string RoofFlat = "RoofFlat";
        public const string Door = "Door";
        public const string Window = "Window";
        public const string Chimney = "Chimney";
        public const string Pirca = "Pirca";
        public const string Wood = "Wood";
        public const string Chapa = "Chapa";

        // Vegetación
        public const string Trunk = "Trunk";
        public static readonly string[] Leaves = { "LeavesA", "LeavesB", "LeavesC" };
        public const string Bush = "Bush";
        public const string Pine = "Pine";
        public const string Cypress = "Cypress";
        public const string Aromo = "Aromo";
        public const string Monte = "Monte";

        // Sierras de Córdoba
        public static readonly string[] Hills = { "HillA", "HillB", "HillC" };
        public const string Rock = "Rock";
        public const string SierraFoot = "SierraFoot";
        public const string SierraGold = "SierraGold";
        public const string SierraOlive = "SierraOlive";
        public const string SierraDark = "SierraDark";
        public const string SierraPath = "SierraPath";

        // El Mástil
        public const string MastilStone = "MastilStone";
        public const string FlagBlue = "FlagBlue";
        public const string FlagWhite = "FlagWhite";
        public const string FlagSun = "FlagSun";

        // Vehículos
        public static readonly string[] CarBodies = { "CarRed", "CarBlue", "CarCream" };
        /// <summary>Camionetitas y fititos del tránsito (D61).</summary>
        public static readonly string[] PickupBodies = { "PickupGreen", "CarCream", "CarBlue" };
        public static readonly string[] FititoBodies = { "FititoSky", "CarRed", "FititoMint" };
        public const string BusBody = "BusBody";
        public const string BusStripe = "BusStripe";
        public const string Tire = "Tire";

        // Mobiliario
        public const string LampPole = "LampPole";
        public const string LampLight = "LampLight";
        public const string Bench = "Bench";
        public const string Stone = "Stone";
        public const string Water = "Water";

        // Instalaciones (arcade, metegol, ping pong)
        public const string ToyRed = "ToyRed";
        public const string ToyBlue = "ToyBlue";
        public const string ToyYellow = "ToyYellow";
        public const string LineWhite = "LineWhite";
        public const string ArcadeBody = "ArcadeBody";
        public const string ArcadeStripe = "ArcadeStripe";
        public const string ArcadeBezel = "ArcadeBezel";
        public const string ArcadeScreen = "ArcadeScreen";
        public const string ArcadeMarquee = "ArcadeMarquee";
        public const string ArcadeCarpet = "ArcadeCarpet";
        public const string WoodDark = "WoodDark";
        public const string FoosballField = "FoosballField";
        public const string MetalRod = "MetalRod";
        public const string PingPongTable = "PingPongTable";
        public const string RubberFloor = "RubberFloor";
        public const string RubberFloorInner = "RubberFloorInner";
        public const string BallOrange = "BallOrange";

        // Arcade: temas (gabinete, franjas, marquesina) y accesorios de mejoras
        public const string ArcadeRaceBody = "ArcadeRaceBody";
        public const string ArcadeGhostBody = "ArcadeGhostBody";
        public const string ArcadeGhostStripe = "ArcadeGhostStripe";
        public const string ArcadeCondorBody = "ArcadeCondorBody";
        public const string ArcadeCondorStripe = "ArcadeCondorStripe";
        public const string ArcadeMarqueeCyan = "ArcadeMarqueeCyan";
        public const string ArcadeMarqueePink = "ArcadeMarqueePink";
        public const string ArcadeMarqueeSunset = "ArcadeMarqueeSunset";
        public const string GhostWhite = "GhostWhite";
        public const string Blush = "Blush";
        public const string ToyGold = "ToyGold";
        public const string NeonPink = "NeonPink";
        public const string NeonCyan = "NeonCyan";
        public const string BulbWarm = "BulbWarm";
        public const string StarGlow = "StarGlow";
        public const string Flame = "Flame";

        // Instalaciones nuevas (dardos, pool, kiosco, heladería, calesita), decoraciones y entrada
        public const string DartsMat = "DartsMat";
        public const string DartsLane = "DartsLane";
        public const string PoolFelt = "PoolFelt";
        public const string PoolRug = "PoolRug";
        public const string KioskWall = "KioskWall";
        public const string KioskInside = "KioskInside";
        public const string AlfajorChoc = "AlfajorChoc";
        public const string DulceLeche = "DulceLeche";
        public const string JarGlass = "JarGlass";
        public const string IceWall = "IceWall";
        public const string IceTrim = "IceTrim";
        public const string Waffle = "Waffle";
        public const string ScoopPink = "ScoopPink";
        public const string ScoopMint = "ScoopMint";
        public const string ScoopChoc = "ScoopChoc";
        public const string CarouselDeck = "CarouselDeck";
        public const string CarouselRoofA = "CarouselRoofA";
        public const string CarouselRoofB = "CarouselRoofB";
        public const string Soil = "Soil";
        public const string BinGreen = "BinGreen";
        public const string AromoLight = "AromoLight";
        public const string SignBoard = "SignBoard";
        public const string LampGlow = "LampGlow";

        // Mejoras concretas de las instalaciones (docs/ECONOMY.md §4).
        public const string Chrome = "Chrome";
        public const string FoosSilver = "FoosSilver";
        public const string FoosGoldMetal = "FoosGoldMetal";
        public const string FoosBlue = "FoosBlue";
        public const string FoosYellow = "FoosYellow";
        public const string FoosRed = "FoosRed";
        public const string WoodPolished = "WoodPolished";
        public const string ScoreLed = "ScoreLed";
        public const string ArcadeScreenNew = "ArcadeScreenNew";
        public const string PingPongPro = "PingPongPro";
        public const string PoolFeltPro = "PoolFeltPro";
        public const string Sisal = "Sisal";
        public const string Maple = "Maple";
        public const string FridgeGlass = "FridgeGlass";
        public const string SignLit = "SignLit";
        public const string HorseFaded = "HorseFaded";

        // Visitores
        public static readonly string[] Skins = { "SkinLight", "SkinMedium", "SkinTan", "SkinDark" };
        public static readonly string[] Hairs = { "HairDark", "HairBrown", "HairBlond" };
        public static readonly string[] Clothes = { "AwningRed", "AwningBlue", "AwningYellow", "AwningGreen", "RoofTeal", "RoofPlum", "CarBlue", "RoofCoral" };
        public static readonly string[] SeniorClothes = { "WallLilac", "RoofBlue", "WallMint", "Bench" };
        public const string HairGrey = "HairGrey";
        /// <summary>Pelo blanco (más claro que el canoso <see cref="HairGrey"/>).</summary>
        public const string HairWhite = "HairWhite";
        /// <summary>Camisa rosa.</summary>
        public const string ShirtPink = "ShirtPink";
        public const string HatStraw = "HatStraw";
        public const string Guardapolvo = "Guardapolvo";

        // Ciclo "se siente bien": monedas de propina, colectivo de la excursión y confeti.
        public const string CoinGold = "CoinGold";
        public const string CoinShine = "CoinShine";
        public const string BusOrange = "BusOrange";
        public const string ConfettiPink = "ConfettiPink";
        public const string ConfettiMint = "ConfettiMint";
        // Hitos de Los Cocos (laberinto, aerosilla, capilla, museos, pileta, camping...).
        public const string Hedge = "Hedge";
        public const string HedgeLight = "HedgeLight";
        public const string PagodaPink = "PagodaPink";
        public const string Azulejo = "Azulejo";
        public const string ChaletRed = "ChaletRed";
        public const string VitralRed = "VitralRed";
        public const string VitralBlue = "VitralBlue";
        public const string VitralGold = "VitralGold";
        public const string Honey = "Honey";
        public const string Adobe = "Adobe";
        public const string TerrorPurple = "TerrorPurple";
        public const string Marble = "Marble";
        public const string Bronze = "Bronze";
        public const string Smoke = "Smoke";
        public const string BirdDark = "BirdDark";
        public const string PoolBlue = "PoolBlue";
        // Personajes reales (Cameos): camiseta de Boca, barba y camisa del "genio incomprendido".
        public const string BocaBlue = "BocaBlue";
        /// <summary>Gotas de la lluvia serrana (D55).</summary>
        public const string RainDrop = "RainDrop";
        /// <summary>El extraterrestre del Uritorco (D60).</summary>
        public const string AlienGreen = "AlienGreen";
        public const string AlienSuit = "AlienSuit";
        public const string BocaGold = "BocaGold";
        public const string Beard = "Beard";
        public const string GeniusShirt = "GeniusShirt";
        public const string KeeperBlack = "KeeperBlack";
        public const string KeeperGreen = "KeeperGreen";
        public const string ShirtWhite = "ShirtWhite";
        public const string ClubRed = "ClubRed";
        public const string HairBlack = "HairBlack";
        // Luces de los vehículos que circulan (de noche).
        public const string Headlight = "Headlight";
        public const string Taillight = "Taillight";
        public const string MayorBlazer = "MayorBlazer";
        public const string CelesteSash = "CelesteSash";
        public const string LubeOverall = "LubeOverall";
        // Canchas: pasto natural y sintético, y el azul de las canchas de pádel.
        public const string Pitch = "Pitch";
        public const string PitchLight = "PitchLight";
        public const string Synthetic = "Synthetic";
        public const string SyntheticLight = "SyntheticLight";
        public const string PadelBlue = "PadelBlue";

        public static readonly Entry[] Entries =
        {
            new Entry(Grass, "#A3CF7E"),
            new Entry(ParkLawn, "#C6E49A"),
            new Entry(Road, "#7A7F96"),
            new Entry(RoadLine, "#F6EDD3"),
            new Entry(Sidewalk, "#EADFCB"),
            new Entry(Ripio, "#D0B484"),
            new Entry(Plaza, "#EFD8B6"),

            new Entry(Fence, "#FFF6E6"),
            new Entry(ParkAccent, "#FF8D7A"),
            new Entry(ParkSign, "#FFD46E"),
            new Entry(SaleSign, "#FFE9A3"),

            new Entry("WallWhite", "#FBF7EF"),
            new Entry("WallCream", "#FFF2D9"),
            new Entry("WallPeach", "#FFD5BA"),
            new Entry("WallMint", "#CFEBD9"),
            new Entry("WallSky", "#D2E5F7"),
            new Entry("WallLilac", "#E5D6F2"),
            new Entry("WallButter", "#FFF0AE"),

            new Entry("RoofTerracotta", "#E07A5F"),
            new Entry("RoofTile", "#C9634E"),
            new Entry("RoofCoral", "#F6A08A"),
            new Entry("RoofTeal", "#72B8B5"),
            new Entry("RoofBlue", "#82A6DA"),
            new Entry("RoofPlum", "#B78DCB"),

            new Entry("AwningRed", "#FF7F7F"),
            new Entry("AwningBlue", "#7FC6F5"),
            new Entry("AwningYellow", "#FFC860"),
            new Entry("AwningGreen", "#9BDB8F"),

            new Entry(RoofFlat, "#E2D6C6"),
            new Entry(Door, "#9B6A50"),
            new Entry(Window, "#A6D8F2"),
            new Entry(Chimney, "#C98A78"),
            new Entry(Pirca, "#B8AE9F"),
            new Entry(Wood, "#C48E5E"),
            new Entry(Chapa, "#B4C0C8"),

            new Entry(Trunk, "#AE7D5E"),
            new Entry("LeavesA", "#6FBE6B"),
            new Entry("LeavesB", "#88CB72"),
            new Entry("LeavesC", "#5DAA62"),
            new Entry(Bush, "#7DC47C"),
            new Entry(Pine, "#4F9A6A"),
            new Entry(Cypress, "#3F6E4C"),
            new Entry(Aromo, "#F2D35A"),
            new Entry(Monte, "#5E8A4E"),

            new Entry("HillA", "#CDBB78"),
            new Entry("HillB", "#BDB673"),
            new Entry("HillC", "#D6C487"),
            new Entry(Rock, "#B9B4AC"),
            new Entry(SierraFoot, "#BCC97C"),
            new Entry(SierraGold, "#D8C27E"),
            new Entry(SierraOlive, "#B3B06C"),
            new Entry(SierraDark, "#829A5E"),
            new Entry(SierraPath, "#EBDDB8"),

            new Entry(MastilStone, "#DCD4C4"),
            new Entry(FlagBlue, "#74ACDF"),
            new Entry(FlagWhite, "#FFFFFF"),
            new Entry(FlagSun, "#F6B40E"),

            new Entry("CarRed", "#E8735F"),
            new Entry("CarBlue", "#6FA3D8"),
            new Entry("CarCream", "#F1E6CF"),
            new Entry(BusBody, "#F7F4EC"),
            new Entry(BusStripe, "#4FA3C7"),
            new Entry(Tire, "#4A4D5C"),

            new Entry(LampPole, "#646A82"),
            new Entry(LampLight, "#FFF2B0", 0.6f),
            new Entry(Bench, "#CF9466"),
            new Entry(Stone, "#DCD5CA"),
            new Entry(Water, "#82D3EA"),

            new Entry(ToyRed, "#F2636B"),
            new Entry(ToyBlue, "#4F8EE8"),
            new Entry(ToyYellow, "#FFC84A"),
            new Entry(LineWhite, "#FBFAF5"),
            new Entry(ArcadeBody, "#8D7BE3"),
            new Entry(ArcadeStripe, "#FF8DB6"),
            new Entry(ArcadeBezel, "#3E4161"),
            new Entry(ArcadeScreen, "#7DEFE0", 0.8f),
            new Entry(ArcadeMarquee, "#FFD86E", 0.6f),
            new Entry(ArcadeCarpet, "#6E6BA8"),
            new Entry(WoodDark, "#9A6844"),
            new Entry(FoosballField, "#5FBE69"),
            new Entry(MetalRod, "#C8D1DA"),
            new Entry(PingPongTable, "#3F87D0"),
            new Entry(RubberFloor, "#E59A79"),
            new Entry(RubberFloorInner, "#F2B896"),
            new Entry(BallOrange, "#FFA34D"),

            new Entry(ArcadeRaceBody, "#EF6F6C"),
            new Entry(ArcadeGhostBody, "#63C3B4"),
            new Entry(ArcadeGhostStripe, "#C59BEA"),
            new Entry(ArcadeCondorBody, "#86B6E3"),
            new Entry(ArcadeCondorStripe, "#F2B35E"),
            new Entry(ArcadeMarqueeCyan, "#A6F4FF", 0.6f),
            new Entry(ArcadeMarqueePink, "#FFB8DC", 0.6f),
            new Entry(ArcadeMarqueeSunset, "#FFC48E", 0.6f),
            new Entry(GhostWhite, "#F7F2FF"),
            new Entry(Blush, "#FF9EB8"),
            new Entry(ToyGold, "#E8B23C"),
            new Entry(NeonPink, "#FF86CF", 0.9f),
            new Entry(NeonCyan, "#7DF3FF", 0.9f),
            new Entry(BulbWarm, "#FFE7A3", 1.0f),
            new Entry(StarGlow, "#FFD45E", 0.8f),
            new Entry(Flame, "#FF9F4D", 0.7f),

            new Entry(DartsMat, "#6FA9C2"),
            new Entry(DartsLane, "#A6D3DD"),
            new Entry(PoolFelt, "#3FA36B"),
            new Entry(PoolRug, "#C98BB0"),
            new Entry(KioskWall, "#93D3C3"),
            new Entry(KioskInside, "#5E6A8A"),
            new Entry(AlfajorChoc, "#7A4E3A"),
            new Entry(DulceLeche, "#E9B97A"),
            new Entry(JarGlass, "#CDEBF5"),
            new Entry(IceWall, "#FFC4DA"),
            new Entry(IceTrim, "#FFF6EC"),
            new Entry(Waffle, "#E8B36A"),
            new Entry(ScoopPink, "#FF9CC2"),
            new Entry(ScoopMint, "#9FE3C8"),
            new Entry(ScoopChoc, "#9A6650"),
            new Entry(CarouselDeck, "#B9A6F0"),
            new Entry(CarouselRoofA, "#FF8FA3"),
            new Entry(CarouselRoofB, "#FFF3D6"),
            new Entry(Soil, "#8C6A52"),
            new Entry(BinGreen, "#7CC6A0"),
            new Entry(AromoLight, "#FFE27A"),
            new Entry(SignBoard, "#FFF0C8"),
            new Entry(LampGlow, "#FFE9A8", 0.35f),

            new Entry(Chrome, "#F2F6FB", 0.2f),
            new Entry(FoosSilver, "#C9D3DD", 0.12f),
            new Entry(FoosGoldMetal, "#F2C14E", 0.12f),
            new Entry(FoosBlue, "#2456B5"),
            new Entry(FoosYellow, "#FFD43B"),
            new Entry(FoosRed, "#E3363F"),
            new Entry(WoodPolished, "#8E4A33"),
            new Entry(ScoreLed, "#FF6E57", 0.9f),
            new Entry(ArcadeScreenNew, "#FF9BEA", 0.85f),
            new Entry(PingPongPro, "#2B67B0"),
            new Entry(PoolFeltPro, "#2F7FD3"),
            new Entry(Sisal, "#ECDDBA"),
            new Entry(Maple, "#F0D7A4"),
            new Entry(FridgeGlass, "#BDEFFF", 0.4f),
            new Entry(SignLit, "#FFF4D6", 0.5f),
            new Entry(HorseFaded, "#E3D5BF"),

            new Entry("SkinLight", "#F7D5B5"),
            new Entry("SkinMedium", "#E8B48C"),
            new Entry("SkinTan", "#CF9670"),
            new Entry("SkinDark", "#9E6A4A"),
            new Entry("HairDark", "#4B3B36"),
            new Entry("HairBrown", "#8B5D3D"),
            new Entry("HairBlond", "#E6C676"),
            new Entry(HairGrey, "#DAD6CF"),
            new Entry(HairWhite, "#F6F3EC"),
            new Entry(ShirtPink, "#F4A9BE"),
            new Entry(HatStraw, "#EBD08F"),
            new Entry(Guardapolvo, "#FAFAF6"),
            new Entry(CoinGold, "#F5B82E", 0.25f),
            new Entry(CoinShine, "#FFE27A", 0.45f),
            new Entry(BusOrange, "#F98E3A"),
            new Entry(ConfettiPink, "#FF8DC0", 0.2f),
            new Entry(ConfettiMint, "#7EE0BE", 0.2f),
            new Entry(Hedge, "#4F8B4E"),
            new Entry(HedgeLight, "#64A35C"),
            new Entry(PagodaPink, "#F2A7B8"),
            new Entry(Azulejo, "#3F7FC4"),
            new Entry(ChaletRed, "#C9483E"),
            new Entry(VitralRed, "#EE5F7A", 0.55f),
            new Entry(VitralBlue, "#5C93E6", 0.55f),
            new Entry(VitralGold, "#F5C451", 0.55f),
            new Entry(Honey, "#F0B23A"),
            new Entry(Adobe, "#D9A877"),
            new Entry(TerrorPurple, "#5E4A78"),
            new Entry(Marble, "#F1ECE2"),
            new Entry(Bronze, "#B9834E"),
            new Entry(Smoke, "#F2EFEA"),
            new Entry(BirdDark, "#45404A"),
            new Entry(PoolBlue, "#4FB8E6", 0.08f),
            new Entry(BocaBlue, "#1F3F94"),
            new Entry(RainDrop, "#9FB8D2", 0.05f),
            new Entry(AlienGreen, "#8FD16A"),
            new Entry("PickupGreen", "#5E8C5A"),
            new Entry("CourtOrange", "#E58A3A"),
            new Entry("TennisGreen", "#4F9A5E"),
            new Entry("Clay", "#C9653A"),
            new Entry("Snow", "#F2F6FA"),
            new Entry("SwimWater", "#5EC3E8", 0.05f),
            new Entry("TennisBall", "#D7F04A"),
            new Entry("FititoSky", "#8CC8E8"),
            new Entry("FititoMint", "#A8D8B9"),
            new Entry(AlienSuit, "#B9C3CF", 0.08f),
            new Entry(BocaGold, "#F8C630"),
            new Entry(Beard, "#5E4B43"),
            new Entry(GeniusShirt, "#E9774E"),
            new Entry(KeeperBlack, "#34343E"),
            new Entry(KeeperGreen, "#7BD35A"),
            new Entry(ShirtWhite, "#F7F5F0"),
            new Entry(ClubRed, "#D9343C"),
            new Entry(HairBlack, "#26211F"),
            new Entry(Headlight, "#FFF6D8", 1.0f),
            new Entry(Taillight, "#FF3B30", 0.9f),
            new Entry("FoxOrange", "#E8833A"),
            new Entry("CatGrey", "#8E8E94"),
            new Entry("CatStripe", "#55555C"),
            new Entry(MayorBlazer, "#5B6FB0"),
            new Entry(CelesteSash, "#8CC8F0"),
            new Entry(LubeOverall, "#3B5A8C"),
            new Entry(Pitch, "#6DBA5A"),
            new Entry(PitchLight, "#84CA6C"),
            new Entry(Synthetic, "#3E9C5C"),
            new Entry(SyntheticLight, "#52B06E"),
            new Entry(PadelBlue, "#4A86CF"),
        };

        public static IEnumerable<Entry> All => Entries;

        public static string Pick(string[] keys, int variant) => keys[((variant % keys.Length) + keys.Length) % keys.Length];

        private static readonly Dictionary<string, Material> RuntimeCache = new Dictionary<string, Material>();

        /// <summary>
        /// Material compartido de la paleta para objetos creados en runtime (instalaciones,
        /// visitantes). Una instancia por clave, para batching. CONTRATO estable.
        /// </summary>
        public static Material GetRuntimeMaterial(string key)
        {
            if (RuntimeCache.TryGetValue(key, out var mat) && mat != null) return mat;
            foreach (var entry in Entries)
            {
                if (entry.Key != key) continue;
                mat = CreateMaterial(entry);
                RuntimeCache[key] = mat;
                return mat;
            }
            throw new KeyNotFoundException("Material de paleta inexistente: " + key);
        }

        /// <summary>
        /// Crea un material mate (URP Simple Lit) para la entrada indicada.
        /// Se usa tanto en runtime como desde el generador de escena del editor.
        /// </summary>
        public static Material CreateMaterial(Entry entry)
        {
            var shader = Shader.Find("Universal Render Pipeline/Simple Lit");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");

            var mat = new Material(shader) { name = "Toy_" + entry.Key, enableInstancing = true };
            ApplyEntry(mat, entry);
            return mat;
        }

        /// <summary>
        /// Las fuentes de luz "de verdad" (pantallas, neones, faroles: emisión ≥ 0.5) se
        /// llevan a HDR para superar el umbral del bloom; los brillos sutiles (cromo, vidrio)
        /// quedan igual y no brillan.
        /// </summary>
        public static float EmissionHdrScale(float emission) => emission >= 0.5f ? 2.5f : 1f;

        public static void ApplyEntry(Material mat, Entry entry)
        {
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", entry.Color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", entry.Color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.05f);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.05f);

            if (entry.Emission > 0f && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", entry.Color * (entry.Emission * EmissionHdrScale(entry.Emission)));
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
        }
    }
}
