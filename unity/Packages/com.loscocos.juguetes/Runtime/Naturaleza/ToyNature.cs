using UnityEngine;

namespace LosCocos.Juguetes
{
    /// <summary>
    /// Árboles y arbustos de la casa: el mismo árbol en todos los juegos. Todo se arma con <see cref="ToyParts"/>
    /// (mallas compartidas + materiales de <see cref="ToyPalette"/>) sobre un Transform vacío que pone el juego.
    ///
    /// Dos familias:
    /// <list type="bullet">
    /// <item><b>De paisaje</b> (<see cref="Tree"/>, <see cref="Pine"/>, <see cref="Cypress"/>, <see cref="Aromo"/>,
    /// <see cref="Bush"/>): pocas piezas, para calles, sierras y fondos donde hay cientos.</item>
    /// <item><b>De plantar</b> (<see cref="PlantedAromo"/>, <see cref="PlantedCypress"/>): con tierra y más detalle,
    /// para lo que el jugador pone y ve de cerca.</item>
    /// </list>
    /// Escala: 1 unidad = 1 casillero; un árbol común mide ≈ 1,5 y un ciprés ≈ 2.
    /// <paramref name="detail"/> (donde está) es la subdivisión de las esferas: 2 normal, 1 para lo lejano.
    /// </summary>
    public static class ToyNature
    {
        /// <summary>Cantidad de variantes de <see cref="Tree"/>.</summary>
        public const int TreeVariants = 6;

        /// <summary>
        /// Árbol de paisaje. <paramref name="variant"/> % 6: 0 copa redonda, 1 copa doble, 2 copa alta, 3 pino,
        /// 4 ciprés, 5 aromo. Las tres primeras usan la semilla para girar, correrse un poco, cambiar de tamaño
        /// (±15 %) y elegir uno de los tres verdes: <b>modifican</b> la rotación, posición y escala locales de <paramref name="t"/>.
        /// </summary>
        public static void Tree(ToyParts p, Transform t, int variant, int seedX, int seedZ, int detail = 2)
        {
            float jitter = 0.85f + ToyHash.Hash01(seedX, seedZ, 1) * 0.3f;
            t.localRotation = Quaternion.Euler(0, ToyHash.Hash01(seedX, seedZ, 2) * 360f, 0);
            t.localPosition += new Vector3(ToyHash.Hash01(seedX, seedZ, 3) - 0.5f, 0, ToyHash.Hash01(seedX, seedZ, 4) - 0.5f) * 0.25f;
            t.localScale = Vector3.one * jitter;

            string leaves = ToyPalette.Pick(ToyPalette.Leaves, (int)(ToyHash.Hash(seedX, seedZ, 5) % 3));
            var sphere = p.Meshes.Sphere(detail);
            switch (variant % 6)
            {
                case 3: Pine(p, t); return;
                case 4: Cypress(p, t, detail); return;
                case 5: Aromo(p, t, detail); return;
            }
            switch (variant % 3)
            {
                case 0:
                    p.Part("Trunk", t, p.Meshes.Cylinder(0.11f, 0.75f, 8), ToyPalette.Trunk, Vector3.zero);
                    p.Part("Canopy", t, sphere, leaves, new Vector3(0, 1.1f, 0), null, Vector3.one * 0.6f);
                    break;
                case 1:
                    p.Part("Trunk", t, p.Meshes.Cylinder(0.11f, 0.7f, 8), ToyPalette.Trunk, Vector3.zero);
                    p.Part("Canopy", t, sphere, leaves, new Vector3(0, 0.95f, 0), null, Vector3.one * 0.55f);
                    p.Part("Canopy", t, sphere, leaves, new Vector3(0.05f, 1.5f, 0.03f), null, Vector3.one * 0.38f);
                    break;
                default:
                    p.Part("Trunk", t, p.Meshes.Cylinder(0.1f, 0.85f, 8), ToyPalette.Trunk, Vector3.zero);
                    p.Part("Canopy", t, sphere, leaves, new Vector3(0, 1.35f, 0), null, new Vector3(0.48f, 0.85f, 0.48f));
                    break;
            }
        }

        /// <summary>Pino de las sierras: tres conos apilados.</summary>
        public static void Pine(ToyParts p, Transform t)
        {
            p.Part("Trunk", t, p.Meshes.Cylinder(0.09f, 0.5f, 8), ToyPalette.Trunk, Vector3.zero);
            p.Part("Needles", t, p.Meshes.Cone(0.55f, 1.0f), ToyPalette.Pine, new Vector3(0, 0.4f, 0));
            p.Part("Needles", t, p.Meshes.Cone(0.43f, 0.85f), ToyPalette.Pine, new Vector3(0, 0.9f, 0));
            p.Part("Needles", t, p.Meshes.Cone(0.3f, 0.7f), ToyPalette.Pine, new Vector3(0, 1.35f, 0));
        }

        /// <summary>Ciprés: columna verde oscura, muy típica de las casas serranas.</summary>
        public static void Cypress(ToyParts p, Transform t, int detail = 2)
        {
            p.Part("Trunk", t, p.Meshes.Cylinder(0.08f, 0.35f, 8), ToyPalette.Trunk, Vector3.zero);
            p.Part("Canopy", t, p.Meshes.Sphere(detail), ToyPalette.Cypress, new Vector3(0, 1.3f, 0), null, new Vector3(0.3f, 1.15f, 0.3f));
        }

        /// <summary>Ciprés del monte: como <see cref="Cypress"/> pero más liviano (para cientos en las laderas).</summary>
        public static void MountainCypress(ToyParts p, Transform t)
        {
            p.Part("Trunk", t, p.Meshes.Cylinder(0.08f, 0.4f, 6), ToyPalette.Trunk, Vector3.zero);
            p.Part("Canopy", t, p.Meshes.Sphere(1), ToyPalette.Cypress, new Vector3(0, 1.3f, 0), null, new Vector3(0.3f, 1.15f, 0.3f));
        }

        /// <summary>Aromo en flor: copa amarilla, acento de color del monte serrano.</summary>
        public static void Aromo(ToyParts p, Transform t, int detail = 2)
        {
            var sphere = p.Meshes.Sphere(detail);
            p.Part("Trunk", t, p.Meshes.Cylinder(0.1f, 0.7f, 8), ToyPalette.Trunk, Vector3.zero);
            p.Part("Canopy", t, sphere, ToyPalette.Aromo, new Vector3(0, 1.05f, 0), null, new Vector3(0.62f, 0.5f, 0.62f));
            p.Part("Canopy", t, sphere, ToyPalette.Aromo, new Vector3(0.18f, 1.4f, -0.1f), null, Vector3.one * 0.36f);
        }

        /// <summary>Arbusto: una bocha, o dos si la variante es par.</summary>
        public static void Bush(ToyParts p, Transform t, int variant, int detail = 2)
        {
            var sphere = p.Meshes.Sphere(detail);
            p.Part("Bush", t, sphere, ToyPalette.Bush, new Vector3(0, 0.22f, 0), null, new Vector3(0.42f, 0.32f, 0.42f));
            if (variant % 2 == 0)
                p.Part("Bush", t, sphere, ToyPalette.Bush, new Vector3(0.22f, 0.16f, 0.12f), null, new Vector3(0.26f, 0.22f, 0.26f));
        }

        /// <summary>Aromo de plantar: tronco y copa de 4 bochas amarillas (dos tonos) con un toque de hoja verde. 7 renderers.</summary>
        public static void PlantedAromo(ToyParts p, Transform t)
        {
            p.Cylinder("TreeSoil", t, ToyPalette.Soil, Vector3.zero, 0.20f, 0.04f, 10, false);
            p.Cylinder("Trunk", t, ToyPalette.Trunk, Vector3.zero, 0.06f, 0.80f, 8);
            p.Sphere("Foliage", t, "LeavesB", new Vector3(0.10f, 0.88f, -0.12f), 0.15f);
            p.Sphere("Blossom", t, ToyPalette.Aromo, new Vector3(0f, 1.02f, 0f), 0.30f);
            p.Sphere("Blossom", t, ToyPalette.AromoLight, new Vector3(-0.14f, 1.14f, -0.10f), 0.22f);
            p.Sphere("Blossom", t, ToyPalette.Aromo, new Vector3(0.15f, 1.18f, 0.10f), 0.20f);
            p.Sphere("Blossom", t, ToyPalette.AromoLight, new Vector3(0.04f, 1.32f, -0.04f), 0.18f);
        }

        /// <summary>Ciprés de plantar: columna verde oscura alta (≈ 2.15) de 3 cápsulas, tronquito y tierra. 5 renderers.</summary>
        public static void PlantedCypress(ToyParts p, Transform t)
        {
            p.Cylinder("TreeSoil", t, ToyPalette.Soil, Vector3.zero, 0.18f, 0.04f, 10, false);
            p.Cylinder("Trunk", t, ToyPalette.Trunk, Vector3.zero, 0.05f, 0.25f, 8);
            p.Part("Column", t, p.Meshes.Capsule(0.22f, 1.70f, 10, 3), ToyPalette.Cypress, new Vector3(0f, 0.18f, 0f));
            p.Part("ColumnSide", t, p.Meshes.Capsule(0.16f, 1.00f, 8, 2), ToyPalette.Pine, new Vector3(-0.09f, 0.30f, 0.07f));
            p.Part("ColumnTip", t, p.Meshes.Capsule(0.14f, 0.60f, 8, 2), ToyPalette.Cypress, new Vector3(0.03f, 1.55f, -0.03f));
        }
    }
}
