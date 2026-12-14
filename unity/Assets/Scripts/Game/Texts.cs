namespace ClassicCity.Game
{
    /// <summary>
    /// Spanish (rioplatense) versions of the engine's texts. Indexes follow the engine: message numbers from
    /// Text.cs (MESSAGE_*), zone-status indexes from tool.cpp doZoneStatus (1-based, like stri.202/stri.219).
    /// </summary>
    public static class Texts
    {
        static readonly string[] messages =
        {
            "",
            "Hacen falta más zonas de viviendas.",
            "Hacen falta más zonas de comercio.",
            "Hacen falta más zonas de industria.",
            "Hacen falta más calles.",
            "El sistema de trenes no alcanza.",
            "Construí una usina eléctrica.",
            "Los vecinos piden un estadio.",
            "La industria necesita un puerto.",
            "El comercio necesita un aeropuerto.",
            "La contaminación está muy alta.",
            "El delito está muy alto.",
            "Hay embotellamientos seguido.",
            "Los vecinos piden un cuartel de bomberos.",
            "Los vecinos piden una comisaría.",
            "Hay apagones. Revisá el mapa de energía.",
            "La gente está enojada: los impuestos son muy altos.",
            "Las calles se deterioran por falta de fondos.",
            "Los bomberos necesitan fondos.",
            "La policía necesita fondos.",
            "¡Hay un incendio!",
            "¡Vieron un monstruo!",
            "¡Se viene un tornado!",
            "¡Terremoto fuerte!",
            "¡Se cayó un avión!",
            "¡Naufragó un barco!",
            "¡Chocó un tren!",
            "¡Se cayó un helicóptero!",
            "Hay mucho desempleo.",
            "¡LA CIUDAD SE QUEDÓ SIN PLATA!",
            "¡Bombardeo incendiario!",
            "Hacen falta más plazas.",
            "¡Hubo una explosión!",
            "No alcanza la plata para eso.",
            "Primero hay que despejar el terreno.",
            "¡Ya son 2.000 habitantes! Ahora es un pueblo.",
            "¡Ya son 10.000 habitantes! Ahora es una ciudad.",
            "¡Ya son 50.000 habitantes! Ahora es una capital.",
            "¡Ya son 100.000 habitantes! Ahora es una metrópolis.",
            "¡Ya son 500.000 habitantes! Ahora es una megalópolis.",
            "Bajones de tensión: construí otra usina.",
            "Mucho tránsito.",
            "¡Inundación!",
            "¡Hubo una fusión en la usina nuclear!",
            "¡Hay disturbios en las calles!",
            "Empezaste una ciudad nueva.",
            "Recuperaste una ciudad guardada.",
            "¡Ganaste el escenario!",
            "Perdiste el escenario.",
            "Classic City, basado en Micropolis (GPL-3).",
            "Dullsville, 1900: una ciudad aburrida. Hacela crecer en 30 años.",
            "San Francisco, 1906: un terremoto. Reconstruí la ciudad.",
            "Hamburgo, 1944: bombardeos. Reconstruí la ciudad.",
            "Berna, 1965: embotellamientos. Arreglá el tránsito.",
            "Tokio, 1957: ¡un monstruo! Reconstruí la ciudad.",
            "Detroit, 1972: el delito por las nubes. Bajalo.",
            "Boston, 2010: una fusión nuclear. Reconstruí la ciudad.",
            "Río de Janeiro, 2047: el mar sube. Salvá la ciudad.",
        };

        public static string Message(int index) =>
            index > 0 && index < messages.Length ? Loc.T(messages[index]) : "";

        static readonly string[] tileCategories =
        {
            "", "Terreno libre", "Agua", "Árboles", "Escombros", "Inundación", "Residuos radiactivos", "Fuego",
            "Calle", "Cable", "Vía", "Viviendas", "Comercio", "Industria", "Puerto", "Aeropuerto", "Usina a carbón",
            "Bomberos", "Policía", "Estadio", "Usina nuclear", "Puente levadizo", "Radar", "Fuente", "Industria",
            "Estadio con partido", "Puente levadizo", "Uranio 238", "Terreno libre", "Terreno libre",
        };

        public static string TileCategory(int index) =>
            Loc.T(index > 0 && index < tileCategories.Length ? tileCategories[index] : "Terreno libre");

        // stri.202: 1-4 density, 5-8 land value, 9-12 crime, 13-16 pollution, 17-20 growth.
        static readonly string[] levels =
        {
            "", "Baja", "Media", "Alta", "Muy alta", "Villa", "Clase baja", "Clase media", "Clase alta",
            "Seguro", "Leve", "Moderado", "Peligroso", "Nula", "Moderada", "Alta", "Muy alta",
            "En baja", "Estable", "Crece lento", "Crece rápido",
        };

        public static string Level(int index) => index > 0 && index < levels.Length ? Loc.T(levels[index]) : "";

        public static string Month(int m) => Loc.T(months[UnityEngine.Mathf.Clamp(m, 0, 11)]);

        static readonly string[] months =
            { "Ene", "Feb", "Mar", "Abr", "May", "Jun", "Jul", "Ago", "Sep", "Oct", "Nov", "Dic" };

        public static string Money(long v)
        {
            return (v < 0 ? "-$" : "$") + Thousands(System.Math.Abs(v));
        }

        /// <summary>1234567 → "1.234.567" (Spanish) or "1,234,567" (English), without depending on device cultures.</summary>
        public static string Thousands(long v)
        {
            string digits = v.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < digits.Length; i++)
            {
                if (i > 0 && (digits.Length - i) % 3 == 0) sb.Append(Loc.ThousandsSeparator);
                sb.Append(digits[i]);
            }
            return sb.ToString();
        }

        static readonly string[] cityClasses = { "Pueblito", "Pueblo", "Ciudad", "Capital", "Metrópolis", "Megalópolis" };

        static readonly string[] problems =
            { "Delito", "Contaminación", "Vivienda", "Impuestos", "Tránsito", "Desempleo", "Incendios" };
    
        public static string CityClass(int c) => Loc.T(cityClasses[UnityEngine.Mathf.Clamp(c, 0, cityClasses.Length - 1)]);

        public static string Problem(int p) => Loc.T(p >= 0 && p < problems.Length ? problems[p] : "Otro");
    }
}
