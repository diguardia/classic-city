using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace LosCocos.Juguetes
{
    /// <summary>
    /// Modelos de los vehículos de la casa: autos, camioneta, Fitito, colectivos, la camioneta de
    /// reparto y el camión de la basura (BuildCar, BuildTrafficCar, BuildBus, BuildVan, BuildGarbageTruck...), con la carrocería en un hijo aparte ("Body", para el rebote de la
    /// suspensión) y las ruedas como piezas separadas (giran; no proyectan sombra). Las ruedas
    /// quedan al ras de la carrocería (no sobresalen) para que entren dos autos por calle.
    /// El frente mira hacia +X local; la raíz va apoyada sobre la calzada.
    /// </summary>
    public static class VehicleModel
    {
        /// <summary>Piezas animables de un vehículo.</summary>
        public sealed class Parts
        {
            public Transform Root;
            public Transform Body;
            public Transform[] Wheels;
            public float WheelRadius;
            /// <summary>Faros y luces traseras (apagados: el tránsito los prende de noche).</summary>
            public GameObject Lights;
            /// <summary>Luz que alumbra la calle adelante (apagada de día).</summary>
            public Light Beam;
        }

        public static Parts BuildCar(Transform parent, int color, Func<string, Material> material, MeshLibrary meshes)
        {
            var p = NewRoot("Car", parent, ToyScale.Car);
            string body = ToyPalette.Pick(ToyPalette.CarBodies, color);
            Box(p.Body, meshes, material, "Body", body, Vector3.zero, new Vector3(1.7f, 0.42f, 0.82f), 0.15f, 0.12f, true);
            Box(p.Body, meshes, material, "Cabin", body, new Vector3(-0.12f, 0, 0), new Vector3(0.95f, 0.36f, 0.74f), 0.14f, 0.5f, true);
            Box(p.Body, meshes, material, "Glass", ToyPalette.Window, new Vector3(-0.12f, 0, 0), new Vector3(0.97f, 0.22f, 0.76f), 0.08f, 0.58f, false);
            AddWheels(p, meshes, material, 0.55f, 0.36f, 0.17f, 0.05f);
            AddLights(p, meshes, material, 0.86f, 0.33f, 0.27f, 0.055f);
            return p;
        }

        /// <summary>
        /// Auto del tránsito según su variante (D61): la mitad son autos comunes, y el resto camionetitas
        /// (con caja atrás) o fititos (Fiat 600: chiquito, redondo y alto). El tamaño en la calle es el mismo.
        /// </summary>
        public static Parts BuildTrafficCar(Transform parent, int variant, Func<string, Material> material, MeshLibrary meshes)
        {
            switch (((variant % 4) + 4) % 4)
            {
                case 2: return BuildPickup(parent, variant, material, meshes);
                case 3: return BuildFitito(parent, variant, material, meshes);
                default: return BuildCar(parent, variant, material, meshes);
            }
        }

        /// <summary>Camionetita: cabina adelante y caja abierta atrás, más alta que un auto.</summary>
        public static Parts BuildPickup(Transform parent, int color, Func<string, Material> material, MeshLibrary meshes)
        {
            var p = NewRoot("Pickup", parent, ToyScale.Car);
            string body = ToyPalette.Pick(ToyPalette.PickupBodies, color);
            Box(p.Body, meshes, material, "Body", body, Vector3.zero, new Vector3(1.78f, 0.36f, 0.84f), 0.12f, 0.16f, true);
            Box(p.Body, meshes, material, "Cabin", body, new Vector3(0.36f, 0, 0), new Vector3(0.7f, 0.44f, 0.78f), 0.14f, 0.48f, true);
            Box(p.Body, meshes, material, "Glass", ToyPalette.Window, new Vector3(0.36f, 0, 0), new Vector3(0.72f, 0.24f, 0.8f), 0.08f, 0.6f, false);
            // La caja: borde alto alrededor de un piso hundido.
            Box(p.Body, meshes, material, "Bed", ToyPalette.Tire, new Vector3(-0.42f, 0, 0), new Vector3(0.84f, 0.04f, 0.7f), 0.02f, 0.5f, false);
            Box(p.Body, meshes, material, "Tailgate", body, new Vector3(-0.86f, 0, 0), new Vector3(0.06f, 0.16f, 0.84f), 0.03f, 0.5f, false);
            AddWheels(p, meshes, material, 0.56f, 0.37f, 0.19f, 0.06f);
            AddLights(p, meshes, material, 0.88f, 0.36f, 0.28f, 0.055f);
            return p;
        }

        /// <summary>Fitito (Fiat 600): corto, con la trompa redonda y la cabina alta.</summary>
        public static Parts BuildFitito(Transform parent, int color, Func<string, Material> material, MeshLibrary meshes)
        {
            var p = NewRoot("Fitito", parent, ToyScale.Car);
            string body = ToyPalette.Pick(ToyPalette.FititoBodies, color);
            Box(p.Body, meshes, material, "Body", body, Vector3.zero, new Vector3(1.42f, 0.4f, 0.78f), 0.2f, 0.12f, true);
            Box(p.Body, meshes, material, "Cabin", body, new Vector3(-0.08f, 0, 0), new Vector3(0.86f, 0.42f, 0.72f), 0.2f, 0.46f, true);
            Box(p.Body, meshes, material, "Glass", ToyPalette.Window, new Vector3(-0.08f, 0, 0), new Vector3(0.88f, 0.24f, 0.74f), 0.1f, 0.58f, false);
            Box(p.Body, meshes, material, "Bumper", ToyPalette.Chrome, new Vector3(0.7f, 0, 0), new Vector3(0.06f, 0.06f, 0.7f), 0.03f, 0.18f, false);
            AddWheels(p, meshes, material, 0.44f, 0.33f, 0.16f, 0.05f);
            AddLights(p, meshes, material, 0.72f, 0.36f, 0.25f, 0.07f);
            return p;
        }

        public static Parts BuildBus(Transform parent, Func<string, Material> material, MeshLibrary meshes)
        {
            var p = NewRoot("Bus", parent, ToyScale.Bus);
            Box(p.Body, meshes, material, "Body", ToyPalette.BusBody, Vector3.zero, new Vector3(3.8f, 1.3f, 1.12f), 0.2f, 0.18f, true);
            Box(p.Body, meshes, material, "Stripe", ToyPalette.BusStripe, Vector3.zero, new Vector3(3.82f, 0.18f, 1.14f), 0.06f, 0.48f, false);
            Box(p.Body, meshes, material, "Windows", ToyPalette.Window, new Vector3(-0.1f, 0, 0), new Vector3(3.4f, 0.4f, 1.14f), 0.08f, 0.86f, false);
            Box(p.Body, meshes, material, "Windshield", ToyPalette.Window, new Vector3(1.86f, 0, 0), new Vector3(0.1f, 0.55f, 0.9f), 0.05f, 0.75f, false);
            AddWheels(p, meshes, material, 1.25f, 0.5f, 0.22f, 0.06f);
            AddLights(p, meshes, material, 1.91f, 0.42f, 0.4f, 0.08f);
            return p;
        }

        /// <summary>Texto del cartel del colectivo de la excursión.</summary>
        public const string SchoolSignText = "EXCURSIÓN";

        /// <summary>
        /// Minibús de la excursión escolar (genérico, sin marcas): blanco con franja y paragolpes
        /// naranja, puerta del lado de la vereda (−Z local, a la derecha de la marcha) y un cartel
        /// naranja sobre el techo que dice <see cref="SchoolSignText"/> de los dos lados.
        /// </summary>
        public static Parts BuildSchoolBus(Transform parent, Func<string, Material> material, MeshLibrary meshes)
        {
            var p = NewRoot("SchoolBus", parent, ToyScale.Bus);
            const float len = 3.6f, wid = 1.1f, h = 1.25f, baseY = 0.18f;
            Box(p.Body, meshes, material, "Body", ToyPalette.BusBody, Vector3.zero, new Vector3(len, h, wid), 0.22f, baseY, true);
            Box(p.Body, meshes, material, "Stripe", ToyPalette.BusOrange, Vector3.zero, new Vector3(len + 0.02f, 0.2f, wid + 0.02f), 0.06f, baseY + 0.28f, false);
            Box(p.Body, meshes, material, "Windows", ToyPalette.Window, new Vector3(-0.15f, 0, 0), new Vector3(len - 0.5f, 0.38f, wid + 0.02f), 0.08f, baseY + 0.7f, false);
            Box(p.Body, meshes, material, "Windshield", ToyPalette.Window, new Vector3(len * 0.5f - 0.04f, 0, 0), new Vector3(0.1f, 0.5f, wid - 0.2f), 0.05f, baseY + 0.62f, false);
            Box(p.Body, meshes, material, "BumperF", ToyPalette.BusOrange, new Vector3(len * 0.5f, 0, 0), new Vector3(0.14f, 0.16f, wid - 0.06f), 0.05f, baseY + 0.02f, false);
            Box(p.Body, meshes, material, "BumperR", ToyPalette.BusOrange, new Vector3(-len * 0.5f, 0, 0), new Vector3(0.14f, 0.16f, wid - 0.06f), 0.05f, baseY + 0.02f, false);
            Box(p.Body, meshes, material, "Door", ToyPalette.Door, new Vector3(len * 0.3f, 0, -wid * 0.5f), new Vector3(0.42f, 0.95f, 0.06f), 0.04f, baseY + 0.08f, false);

            // Cartel en el techo: tabla naranja con el texto a los dos lados (la cámara ve los costados).
            float roof = baseY + h;
            var sign = new GameObject("Sign").transform;
            sign.SetParent(p.Body, false);
            sign.localPosition = new Vector3(0.1f, roof, 0f);
            Box(sign, meshes, material, "Post", ToyPalette.MetalRod, new Vector3(-0.5f, 0, 0), new Vector3(0.06f, 0.12f, 0.06f), 0.02f, 0f, false);
            Box(sign, meshes, material, "Post2", ToyPalette.MetalRod, new Vector3(0.5f, 0, 0), new Vector3(0.06f, 0.12f, 0.06f), 0.02f, 0f, false);
            Box(sign, meshes, material, "Board", ToyPalette.BusOrange, Vector3.zero, new Vector3(1.7f, 0.36f, 0.1f), 0.05f, 0.1f, true);
            AddSignLabel(sign, SchoolSignText, 1.6f, 0.3f, 0.28f, 0.052f);

            AddWheels(p, meshes, material, 1.15f, 0.48f, 0.22f, 0.06f);
            AddLights(p, meshes, material, len * 0.5f + 0.02f, baseY + 0.32f, wid * 0.36f, 0.075f);
            return p;
        }

        /// <summary>Largo y ancho (antes de la escala) de la camioneta de reparto.</summary>
        public const float VanLength = 2.3f, VanWidth = 0.9f;

        /// <summary>
        /// Camioneta de reparto blanca tipo furgón, sin marcas: techo alto y largo, parabrisas grande
        /// e inclinado sobre una trompa corta, espejos, faja negra abajo, vidrios solo en la cabina,
        /// puerta corrediza del lado de la vereda (−Z local, a la derecha de la marcha) con su riel, y
        /// atrás dos puertas con vidrio y faros altos.
        /// </summary>
        public static Parts BuildVan(Transform parent, Func<string, Material> material, MeshLibrary meshes)
        {
            var p = NewRoot("Van", parent, ToyScale.Car);
            const float len = VanLength, wid = VanWidth, baseY = 0.14f, half = len * 0.5f;
            const string white = ToyPalette.LineWhite, black = ToyPalette.Tire;
            // Caja de carga y cabina, de una pieza hasta el parante del parabrisas.
            Box(p.Body, meshes, material, "Body", white, new Vector3(-0.265f, 0, 0), new Vector3(1.77f, 0.98f, wid), 0.12f, baseY, true);
            Box(p.Body, meshes, material, "Cab", white, new Vector3(0.76f, 0, 0), new Vector3(0.32f, 0.71f, wid), 0.1f, baseY, true);
            Box(p.Body, meshes, material, "Hood", white, new Vector3(0.86f, 0, 0), new Vector3(0.58f, 0.44f, wid - 0.02f), 0.12f, baseY, true);
            // Parabrisas inclinado 35° (arriba hacia atrás), con su marco blanco.
            Tilted(p.Body, meshes, material, "Pillar", white, new Vector3(0.76f, 0.82f, 0f), new Vector3(0.16f, 0.66f, wid), 0.07f, 35f, true);
            Tilted(p.Body, meshes, material, "Windshield", ToyPalette.Window, new Vector3(0.81f, 0.855f, 0f), new Vector3(0.06f, 0.52f, wid - 0.12f), 0.03f, 35f, false);
            Box(p.Body, meshes, material, "SideWindows", ToyPalette.Window, new Vector3(0.58f, 0, 0), new Vector3(0.32f, 0.26f, wid + 0.02f), 0.05f, baseY + 0.46f, false);
            // Faja negra abajo (paragolpes y protecciones laterales), parrilla, faros y espejos.
            Box(p.Body, meshes, material, "Band", black, Vector3.zero, new Vector3(len + 0.04f, 0.15f, wid + 0.03f), 0.05f, baseY - 0.04f, false);
            Box(p.Body, meshes, material, "Grille", black, new Vector3(half, 0, 0), new Vector3(0.05f, 0.12f, 0.52f), 0.03f, baseY + 0.2f, false);
            Box(p.Body, meshes, material, "HeadlampL", ToyPalette.Window, new Vector3(half - 0.02f, 0, wid * 0.33f), new Vector3(0.07f, 0.1f, 0.2f), 0.03f, baseY + 0.25f, false);
            Box(p.Body, meshes, material, "HeadlampR", ToyPalette.Window, new Vector3(half - 0.02f, 0, -wid * 0.33f), new Vector3(0.07f, 0.1f, 0.2f), 0.03f, baseY + 0.25f, false);
            Box(p.Body, meshes, material, "Mirrors", black, new Vector3(0.68f, 0, 0), new Vector3(0.05f, 0.13f, wid + 0.16f), 0.02f, baseY + 0.56f, false);
            // Puerta de la cabina (las dos) y corrediza del lado de la vereda: juntas negras y el riel.
            Box(p.Body, meshes, material, "CabSeam", black, new Vector3(0.4f, 0, 0), new Vector3(0.022f, 0.7f, wid + 0.012f), 0.008f, baseY + 0.11f, false);
            Box(p.Body, meshes, material, "SlideSeamF", black, new Vector3(0.34f, 0, -wid * 0.5f), new Vector3(0.022f, 0.74f, 0.02f), 0.008f, baseY + 0.11f, false);
            Box(p.Body, meshes, material, "SlideSeamR", black, new Vector3(-0.32f, 0, -wid * 0.5f), new Vector3(0.022f, 0.74f, 0.02f), 0.008f, baseY + 0.11f, false);
            Box(p.Body, meshes, material, "SlideRail", black, new Vector3(-0.66f, 0, -wid * 0.5f), new Vector3(0.66f, 0.03f, 0.02f), 0.01f, baseY + 0.62f, false);
            Box(p.Body, meshes, material, "Handle", black, new Vector3(0.26f, 0, -wid * 0.5f), new Vector3(0.08f, 0.03f, 0.03f), 0.01f, baseY + 0.44f, false);
            // Atrás: dos puertas con vidrio y faros altos.
            Box(p.Body, meshes, material, "RearWindow", ToyPalette.Window, new Vector3(-half, 0, 0), new Vector3(0.03f, 0.22f, wid - 0.26f), 0.02f, baseY + 0.6f, false);
            Box(p.Body, meshes, material, "RearSeam", black, new Vector3(-half, 0, 0), new Vector3(0.03f, 0.82f, 0.022f), 0.008f, baseY + 0.1f, false);
            Box(p.Body, meshes, material, "RearLamps", ToyPalette.Taillight, new Vector3(-half, 0, 0), new Vector3(0.03f, 0.26f, wid + 0.01f), 0.01f, baseY + 0.24f, false);
            AddWheels(p, meshes, material, 0.74f, 0.4f, 0.2f, 0.07f);
            AddLights(p, meshes, material, half + 0.01f, baseY + 0.3f, wid * 0.33f, 0.06f);
            return p;
        }

        /// <summary>Largo y ancho (antes de la escala) del camión de la basura.</summary>
        public const float GarbageTruckLength = 2.8f, GarbageTruckWidth = 0.96f;

        /// <summary>
        /// Camioncito de la basura azul: cabina adelante y atrás una caja abierta (sin techo), con
        /// barandas azules y refuerzos, y las bolsas de basura asomando por arriba.
        /// </summary>
        public static Parts BuildGarbageTruck(Transform parent, Func<string, Material> material, MeshLibrary meshes)
        {
            var p = NewRoot("GarbageTruck", parent, ToyScale.Car);
            const float len = GarbageTruckLength, wid = GarbageTruckWidth, baseY = 0.16f, half = len * 0.5f;
            const string cab = ToyPalette.ToyBlue, box = ToyPalette.FoosBlue, black = ToyPalette.Tire;
            float cabX = half - 0.38f;
            Box(p.Body, meshes, material, "Chassis", black, Vector3.zero, new Vector3(len, 0.14f, wid - 0.1f), 0.04f, baseY - 0.02f, false);
            Box(p.Body, meshes, material, "Cab", cab, new Vector3(cabX, 0, 0), new Vector3(0.74f, 0.82f, wid), 0.14f, baseY + 0.06f, true);
            Box(p.Body, meshes, material, "Windshield", ToyPalette.Window, new Vector3(cabX + 0.1f, 0, 0), new Vector3(0.56f, 0.3f, wid + 0.02f), 0.06f, baseY + 0.48f, false);
            Box(p.Body, meshes, material, "Bumper", black, new Vector3(half - 0.02f, 0, 0), new Vector3(0.08f, 0.12f, wid + 0.02f), 0.04f, baseY + 0.02f, false);
            Box(p.Body, meshes, material, "Grille", black, new Vector3(half, 0, 0), new Vector3(0.04f, 0.14f, 0.5f), 0.03f, baseY + 0.2f, false);
            // La caja abierta: piso, frente alto, barandas a los costados y compuerta atrás.
            const float bedX = -0.4f, bedLen = 1.96f, bedY = 0.3f, wall = 0.5f;
            Box(p.Body, meshes, material, "Bed", box, new Vector3(bedX, 0, 0), new Vector3(bedLen, 0.08f, wid), 0.03f, bedY, true);
            Box(p.Body, meshes, material, "Headboard", box, new Vector3(bedX + bedLen * 0.5f - 0.03f, 0, 0), new Vector3(0.06f, wall + 0.12f, wid), 0.03f, bedY + 0.06f, true);
            Box(p.Body, meshes, material, "SideL", box, new Vector3(bedX, 0, wid * 0.5f - 0.03f), new Vector3(bedLen, wall, 0.06f), 0.03f, bedY + 0.06f, true);
            Box(p.Body, meshes, material, "SideR", box, new Vector3(bedX, 0, -wid * 0.5f + 0.03f), new Vector3(bedLen, wall, 0.06f), 0.03f, bedY + 0.06f, true);
            Box(p.Body, meshes, material, "Tailgate", box, new Vector3(bedX - bedLen * 0.5f + 0.03f, 0, 0), new Vector3(0.06f, wall, wid), 0.03f, bedY + 0.06f, true);
            // Refuerzos verticales y borde de arriba, más claros (se ven de los dos lados).
            foreach (float rx in new[] { -0.95f, -0.4f, 0.15f })
                Box(p.Body, meshes, material, "Rib", cab, new Vector3(rx, 0, 0), new Vector3(0.05f, wall + 0.02f, wid + 0.03f), 0.015f, bedY + 0.05f, false);
            Box(p.Body, meshes, material, "RimL", cab, new Vector3(bedX, 0, wid * 0.5f - 0.03f), new Vector3(bedLen + 0.02f, 0.05f, 0.09f), 0.02f, bedY + 0.54f, false);
            Box(p.Body, meshes, material, "RimR", cab, new Vector3(bedX, 0, -wid * 0.5f + 0.03f), new Vector3(bedLen + 0.02f, 0.05f, 0.09f), 0.02f, bedY + 0.54f, false);
            // Bolsas de basura asomando.
            var sphere = meshes.Sphere(1);
            var bags = new[]
            {
                (new Vector3(-1.05f, 0.82f, 0.2f), 0.22f, black), (new Vector3(-0.72f, 0.86f, -0.18f), 0.24f, ToyPalette.BinGreen),
                (new Vector3(-0.38f, 0.84f, 0.16f), 0.23f, black), (new Vector3(-0.02f, 0.82f, -0.14f), 0.22f, black),
                (new Vector3(0.28f, 0.8f, 0.18f), 0.2f, ToyPalette.BinGreen), (new Vector3(-0.6f, 0.92f, 0.05f), 0.2f, black),
            };
            foreach (var (pos, r, key) in bags)
            {
                var bag = Part(p.Body, sphere, material(key), "Bag", pos, false);
                bag.localScale = new Vector3(r * 1.1f, r * 0.85f, r);
            }
            AddWheels(p, meshes, material, 0.92f, 0.4f, 0.21f, 0.08f);
            AddLights(p, meshes, material, half + 0.01f, baseY + 0.3f, wid * 0.34f, 0.06f);
            return p;
        }

        /// <summary>Caja redondeada centrada en <paramref name="center"/>, girada <paramref name="pitch"/>° sobre Z (+ = arriba hacia atrás).</summary>
        private static void Tilted(Transform parent, MeshLibrary meshes, Func<string, Material> material, string name, string key,
            Vector3 center, Vector3 size, float radius, float pitch, bool castShadows)
        {
            var part = Part(parent, meshes.RoundedBox(size, radius, 2), material(key), name, center, castShadows);
            part.localRotation = Quaternion.Euler(0f, 0f, pitch);
        }

        private static Font _font;

        /// <summary>Canvas World Space con el texto en las dos caras (±Z) de un cartel.</summary>
        private static void AddSignLabel(Transform sign, string text, float width, float height, float centerY, float halfDepth)
        {
            const float scale = 0.004f;
            if (_font == null) _font = Resources.Load<Font>("Fonts/Fredoka-SemiBold"); if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); // Fredoka (OFL), ver Assets/Resources/Fonts
            var go = new GameObject("SignLabel", typeof(RectTransform));
            go.transform.SetParent(sign, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(width / scale, height / scale);
            rt.localPosition = new Vector3(0f, centerY, 0f);
            rt.localScale = Vector3.one * scale;
            for (int k = 0; k < 2; k++)
            {
                var face = new GameObject(k == 0 ? "Front" : "Back", typeof(RectTransform));
                var f = (RectTransform)face.transform;
                f.SetParent(rt, false);
                f.anchorMin = Vector2.zero;
                f.anchorMax = Vector2.one;
                f.offsetMin = Vector2.zero;
                f.offsetMax = Vector2.zero;
                f.localPosition = new Vector3(0f, 0f, (k == 0 ? -halfDepth : halfDepth) / scale);
                f.localRotation = k == 0 ? Quaternion.identity : Quaternion.Euler(0f, 180f, 0f);
                var label = face.AddComponent<UnityEngine.UI.Text>();
                label.font = _font;
                label.text = text;
                label.color = Color.white;
                label.fontStyle = FontStyle.Bold;
                label.alignment = TextAnchor.MiddleCenter;
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                label.verticalOverflow = VerticalWrapMode.Overflow;
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 10;
                label.resizeTextMaxSize = 60;
                label.raycastTarget = false;
                label.supportRichText = false;
            }
        }

        private static Parts NewRoot(string name, Transform parent, float scale)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.localScale = Vector3.one * scale;
            var body = new GameObject("Body").transform;
            body.SetParent(root, false);
            return new Parts { Root = root, Body = body };
        }

        private static void AddWheels(Parts p, MeshLibrary meshes, Func<string, Material> material,
            float x, float z, float radius, float thickness)
        {
            var mesh = meshes.Sphere(1);
            p.Wheels = new Transform[4];
            p.WheelRadius = radius;
            int i = 0;
            foreach (float wx in new[] { -x, x })
                foreach (float wz in new[] { -z, z })
                {
                    var w = Part(p.Root, mesh, material(ToyPalette.Tire), "Wheel", new Vector3(wx, radius, wz), false);
                    w.localScale = new Vector3(radius, radius, thickness);
                    p.Wheels[i++] = w;
                }
        }

        /// <summary>Caja redondeada apoyada sobre <paramref name="baseY"/> (caja de juguete).</summary>
        /// <summary>
        /// Faros (adelante, +X) y luces traseras (rojas) en un grupo apagado, y una luz que alumbra la
        /// calle adelante, también apagada: el tránsito los prende de noche (los estacionados del
        /// pueblo son otros modelos y no tienen luces).
        /// </summary>
        private static void AddLights(Parts p, MeshLibrary meshes, Func<string, Material> material, float frontX, float y, float side, float r)
        {
            var g = new GameObject("Lights").transform;
            g.SetParent(p.Body, false);
            var sphere = meshes.Sphere(1);
            for (int s = -1; s <= 1; s += 2)
            {
                var h = Part(g, sphere, material(ToyPalette.Headlight), "Headlight", new Vector3(frontX, y, s * side), false);
                h.localScale = new Vector3(r * 0.6f, r, r);
                var t = Part(g, sphere, material(ToyPalette.Taillight), "Taillight", new Vector3(-frontX, y, s * side), false);
                t.localScale = new Vector3(r * 0.5f, r * 0.8f, r * 0.9f);
            }
            g.gameObject.SetActive(false);
            p.Lights = g.gameObject;

            var beamGo = new GameObject("Beam");
            beamGo.transform.SetParent(p.Root, false);
            beamGo.transform.localPosition = new Vector3(frontX + 0.05f, y + 0.15f, 0f);
            beamGo.transform.localRotation = Quaternion.LookRotation(new Vector3(1f, -0.5f, 0f).normalized, Vector3.up);
            var beam = beamGo.AddComponent<Light>();
            beam.type = LightType.Spot;
            beam.range = 5f;
            beam.spotAngle = 75f;
            beam.innerSpotAngle = 35f;
            beam.color = new Color(1f, 0.95f, 0.82f);
            beam.intensity = 0f;
            beam.shadows = LightShadows.None;
            beam.enabled = false;
            p.Beam = beam;
        }

        private static void Box(Transform parent, MeshLibrary meshes, Func<string, Material> material, string name, string key,
            Vector3 center, Vector3 size, float radius, float baseY, bool castShadows)
        {
            var mesh = meshes.RoundedBox(size, radius, 2);
            Part(parent, mesh, material(key), name, new Vector3(center.x, baseY + size.y * 0.5f, center.z), castShadows);
        }

        private static Transform Part(Transform parent, Mesh mesh, Material mat, string name, Vector3 localPos, bool castShadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = true;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return go.transform;
        }
    }
}
