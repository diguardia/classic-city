using System.Collections.Generic;

namespace ClassicCity.Game
{
    /// <summary>
    /// Translations, keyed by the Spanish text written in the code (see <see cref="Loc"/>). To add a language,
    /// add it to <see cref="Language"/> and a table here with the same keys; the PlayMode tests walk every
    /// screen in English and fail on any text left without a translation.
    /// "context|text" keys disambiguate words that mean different things in different places.
    /// </summary>
    public static class LocTables
    {
        public static Dictionary<string, string> For(Language l) => l == Language.English ? English : null;

        static readonly Dictionary<string, string> English = Build(new[]
        {
            // ---- engine messages (Texts.Message)
            "Hacen falta más zonas de viviendas.", "More residential zones needed.",
            "Hacen falta más zonas de comercio.", "More commercial zones needed.",
            "Hacen falta más zonas de industria.", "More industrial zones needed.",
            "Hacen falta más calles.", "More roads needed.",
            "El sistema de trenes no alcanza.", "The rail system is not enough.",
            "Construí una usina eléctrica.", "Build a power plant.",
            "Los vecinos piden un estadio.", "Residents want a stadium.",
            "La industria necesita un puerto.", "Industry needs a seaport.",
            "El comercio necesita un aeropuerto.", "Commerce needs an airport.",
            "La contaminación está muy alta.", "Pollution is very high.",
            "El delito está muy alto.", "Crime is very high.",
            "Hay embotellamientos seguido.", "Frequent traffic jams.",
            "Los vecinos piden un cuartel de bomberos.", "Residents want a fire station.",
            "Los vecinos piden una comisaría.", "Residents want a police station.",
            "Hay apagones. Revisá el mapa de energía.", "Blackouts! Check the power map.",
            "La gente está enojada: los impuestos son muy altos.", "People are upset: taxes are too high.",
            "Las calles se deterioran por falta de fondos.", "Roads are falling apart for lack of funds.",
            "Los bomberos necesitan fondos.", "Fire stations need funding.",
            "La policía necesita fondos.", "The police need funding.",
            "¡Hay un incendio!", "Fire!",
            "¡Vieron un monstruo!", "A monster has been sighted!",
            "¡Se viene un tornado!", "A tornado is coming!",
            "¡Terremoto fuerte!", "Major earthquake!",
            "¡Se cayó un avión!", "A plane has crashed!",
            "¡Naufragó un barco!", "A ship has sunk!",
            "¡Chocó un tren!", "A train has crashed!",
            "¡Se cayó un helicóptero!", "A helicopter has crashed!",
            "Hay mucho desempleo.", "Unemployment is high.",
            "¡LA CIUDAD SE QUEDÓ SIN PLATA!", "THE CITY HAS GONE BROKE!",
            "¡Bombardeo incendiario!", "Firebombing!",
            "Hacen falta más plazas.", "More parks needed.",
            "¡Hubo una explosión!", "There was an explosion!",
            "No alcanza la plata para eso.", "Not enough money for that.",
            "Primero hay que despejar el terreno.", "Clear the land first.",
            "¡Ya son 2.000 habitantes! Ahora es un pueblo.", "2,000 people! It's a town now.",
            "¡Ya son 10.000 habitantes! Ahora es una ciudad.", "10,000 people! It's a city now.",
            "¡Ya son 50.000 habitantes! Ahora es una capital.", "50,000 people! It's a capital now.",
            "¡Ya son 100.000 habitantes! Ahora es una metrópolis.", "100,000 people! It's a metropolis now.",
            "¡Ya son 500.000 habitantes! Ahora es una megalópolis.", "500,000 people! It's a megalopolis now.",
            "Bajones de tensión: construí otra usina.", "Brownouts: build another power plant.",
            "Mucho tránsito.", "Heavy traffic.",
            "¡Inundación!", "Flood!",
            "¡Hubo una fusión en la usina nuclear!", "Nuclear meltdown!",
            "¡Hay disturbios en las calles!", "Riots in the streets!",
            "Empezaste una ciudad nueva.", "You started a new city.",
            "Recuperaste una ciudad guardada.", "You loaded a saved city.",
            "¡Ganaste el escenario!", "You won the scenario!",
            "Perdiste el escenario.", "You lost the scenario.",
            "Classic City, basado en Micropolis (GPL-3).", "Classic City, based on Micropolis (GPL-3).",
            "Dullsville, 1900: una ciudad aburrida. Hacela crecer en 30 años.", "Dullsville, 1900: a boring town. Make it grow in 30 years.",
            "San Francisco, 1906: un terremoto. Reconstruí la ciudad.", "San Francisco, 1906: an earthquake. Rebuild the city.",
            "Hamburgo, 1944: bombardeos. Reconstruí la ciudad.", "Hamburg, 1944: bombing raids. Rebuild the city.",
            "Berna, 1965: embotellamientos. Arreglá el tránsito.", "Bern, 1965: traffic jams. Fix the traffic.",
            "Tokio, 1957: ¡un monstruo! Reconstruí la ciudad.", "Tokyo, 1957: a monster! Rebuild the city.",
            "Detroit, 1972: el delito por las nubes. Bajalo.", "Detroit, 1972: crime through the roof. Bring it down.",
            "Boston, 2010: una fusión nuclear. Reconstruí la ciudad.", "Boston, 2010: a nuclear meltdown. Rebuild the city.",
            "Río de Janeiro, 2047: el mar sube. Salvá la ciudad.", "Rio de Janeiro, 2047: the sea is rising. Save the city.",

            // ---- what is on a tile (query window)
            "Terreno libre", "Clear land",
            "Agua", "Water",
            "Árboles", "Trees",
            "Escombros", "Rubble",
            "Inundación", "Flood",
            "Residuos radiactivos", "Radioactive waste",
            "Fuego", "Fire",
            "Calle", "Road",
            "Cable", "Power line",
            "Vía", "Railroad",
            "Viviendas", "Residential",
            "Comercio", "Commercial",
            "Industria", "Industrial",
            "Puerto", "Seaport",
            "Aeropuerto", "Airport",
            "Usina a carbón", "Coal power plant",
            "Bomberos", "Fire station",
            "Policía", "Police station",
            "Estadio", "Stadium",
            "Usina nuclear", "Nuclear power plant",
            "Puente levadizo", "Drawbridge",
            "Radar", "Radar",
            "Fuente", "Fountain",
            "Estadio con partido", "Stadium (game on)",
            "Uranio 238", "Uranium 238",

            // ---- levels (query window)
            "Baja", "Low",
            "Media", "Medium",
            "Alta", "High",
            "Muy alta", "Very high",
            "Villa", "Slum",
            "Clase baja", "Lower class",
            "Clase media", "Middle class",
            "Clase alta", "Upper class",
            "Seguro", "Safe",
            "Leve", "Light",
            "Moderado", "Moderate",
            "Peligroso", "Dangerous",
            "Nula", "None",
            "Moderada", "Moderate",
            "En baja", "Declining",
            "Estable", "Stable",
            "Crece lento", "Growing slowly",
            "Crece rápido", "Growing fast",

            // ---- dates, classes, problems
            "Ene", "Jan", "Feb", "Feb", "Mar", "Mar", "Abr", "Apr", "May", "May", "Jun", "Jun",
            "Jul", "Jul", "Ago", "Aug", "Sep", "Sep", "Oct", "Oct", "Nov", "Nov", "Dic", "Dec",
            "Pueblito", "Village",
            "Pueblo", "Town",
            "Ciudad", "City",
            "Capital", "Capital",
            "Metrópolis", "Metropolis",
            "Megalópolis", "Megalopolis",
            "Delito", "Crime",
            "Contaminación", "Pollution",
            "Vivienda", "Housing",
            "Impuestos", "Taxes",
            "Tránsito", "Traffic",
            "Desempleo", "Unemployment",
            "Incendios", "Fires",
            "Otro", "Other",

            // ---- tools
            "Topadora", "Bulldozer",
            "Plaza", "Park",
            "Consultar", "Query",

            // ---- speeds, looks, city names
            "Pausa", "Pause",
            "Lento", "Slow",
            "Normal", "Normal",
            "Rápido", "Fast",
            "Turbo", "Turbo",
            "Clásico", "Classic",
            "Juguete", "Toy",
            "Nueva ciudad", "New city",
            "Mi ciudad", "My city",
            "Nueva", "New",

            // ---- menu
            "Classic City", "Classic City",
            "Seguir jugando", "Keep playing",
            "Gráficos", "Graphs",
            "Mapas", "Maps",
            "Ciudad nueva", "New city",
            "Escenarios", "Scenarios",
            "Ciudades de ejemplo", "Sample cities",
            "Guardar ahora", "Save now",
            "Ciudad guardada.", "City saved.",
            "Desastres", "Disasters",
            "Presupuesto automático", "Auto budget",
            "Sonido", "Sound",
            "Sí", "Yes",
            "No", "No",
            "Acerca de", "About",
            "Opciones", "Options",
            "Incendios, inundaciones, terremotos y algún monstruo", "Fires, floods, earthquakes and the odd monster",
            "La ciudad reparte su plata sola cada año", "The city splits its money by itself every year",
            "Los ruidos de la ciudad y de las herramientas", "City and tool sounds",
            "Aspecto", "Look",
            "Ahora: {0}", "Now: {0}",

            // ---- new city, scenarios, sample cities
            "Elegí la dificultad. El terreno se genera al azar.", "Pick a difficulty. The land is generated at random.",
            "Fácil ({0})", "Easy ({0})",
            "Normal ({0})", "Normal ({0})",
            "Difícil ({0})", "Hard ({0})",
            "Dullsville 1900", "Dullsville 1900",
            "San Francisco 1906", "San Francisco 1906",
            "Hamburgo 1944", "Hamburg 1944",
            "Berna 1965", "Bern 1965",
            "Tokio 1957", "Tokyo 1957",
            "Detroit 1972", "Detroit 1972",
            "Boston 2010", "Boston 2010",
            "Río de Janeiro 2047", "Rio de Janeiro 2047",
            "Haight", "Haight", "Kobe", "Kobe", "Kyoto", "Kyoto", "Kowloon", "Kowloon", "Yokohama", "Yokohama",
            "Joffburg", "Joffburg", "Badnews", "Badnews", "Happisle", "Happisle", "Med isle", "Med isle",
            "Deadwood", "Deadwood", "Freds", "Freds", "Radial", "Radial", "Linecity", "Linecity", "Senri", "Senri",
            "Southpac", "Southpac", "Wetcity", "Wetcity", "Bruce", "Bruce", "Ndulls", "Ndulls",

            // ---- about
            "Classic City, de Los Cocos.\n\n" +
            "Basado en Micropolis, la versión libre (GPL-3) de SimCity, el juego de 1989 de Will Wright (Maxis). " +
            "Código original © 1989-2007 Electronic Arts; versión modificada, sin relación con Electronic Arts. " +
            "Micropolis es marca registrada de Micropolis Corporation (Micropolis GmbH) y se menciona por cortesía.\n\n" +
            "Este juego es software libre bajo la licencia GPL-3: podés pedir y modificar su código fuente.",
            "Classic City, by Los Cocos.\n\n" +
            "Based on Micropolis, the free (GPL-3) version of SimCity, Will Wright's 1989 game (Maxis). " +
            "Original code © 1989-2007 Electronic Arts; modified version, not affiliated with Electronic Arts. " +
            "Micropolis is a registered trademark of Micropolis Corporation (Micropolis GmbH) and is used courtesy of its owner.\n\n" +
            "This game is free software under the GPL-3 license: you can get and modify its source code.",

            // ---- budget
            "Presupuesto anual", "Annual budget",
            "Impuestos: {0}%   (recaudación: {1})", "Taxes: {0}%   (collected: {1})",
            "Calles: {0}%  {1} de {2}", "Roads: {0}%  {1} of {2}",
            "Bomberos: {0}%  {1} de {2}", "Fire: {0}%  {1} of {2}",
            "Policía: {0}%  {1} de {2}", "Police: {0}%  {1} of {2}",
            "Fondos: {0}\nIngresos {1} − gastos {2} = {3}", "Funds: {0}\nIncome {1} − expenses {2} = {3}",
            "Listo", "Done",

            // ---- evaluation
            "Evaluación de la ciudad", "City evaluation",
            "¿La intendencia está haciendo un buen trabajo?  Sí: {0}%   No: {1}%\n\n" +
            "Puntaje: {2}  ({3})\nHabitantes: {4}  ({5})\nValor de la ciudad: {6}\nCategoría: {7}",
            "Is the mayor doing a good job?  Yes: {0}%   No: {1}%\n\n" +
            "Score: {2}  ({3})\nPopulation: {4}  ({5})\nCity value: {6}\nCategory: {7}",
            "Los problemas más votados:", "Top problems:",
            "Ver gráficos", "See graphs",
            "Cerrar", "Close",

            // ---- graphs
            "Cómo viene la ciudad", "How the city is doing",
            "Últimos 10 años", "Last 10 years",
            "Últimos 120 años", "Last 120 years",
            "Residencial", "Residential",
            "Comercial", "Commercial",
            "Industrial", "Industrial",
            "Plata", "Money",
            "Casas", "Homes",
            "Negocios", "Shops",
            "Fábricas", "Factories",

            // ---- information maps
            "Mapas de la ciudad", "City maps",
            "Sin mapa", "No map",
            "Cambiar", "Change",
            "Quitar", "Remove",
            "Mapa: {0}   ·   {1}", "Map: {0}   ·   {1}",
            "Densidad", "Density",
            "Valor del suelo", "Land value",
            "Crecimiento", "Growth",
            "Luz", "Power",
            "map|Bomberos", "Fire coverage",
            "map|Policía", "Police coverage",
            "Verde: crece  ·  Rojo: se achica", "Green: growing  ·  Red: shrinking",
            "Amarillo: con luz  ·  Rojo: sin luz", "Yellow: powered  ·  Red: no power",
            "Más intenso: mejor cubierto", "Stronger: better covered",
            "Más intenso: más alto", "Stronger: higher",
            "Más intenso: peor", "Stronger: worse",

            // ---- query
            "Consulta", "Query",
            "{0}\n\nDensidad: {1}\nValor del suelo: {2}\nDelito: {3}\nContaminación: {4}\nCrecimiento: {5}",
            "{0}\n\nDensity: {1}\nLand value: {2}\nCrime: {3}\nPollution: {4}\nGrowth: {5}",

            // ---- win / lose
            "¡Ganaste!", "You won!",
            "Podés seguir jugando con esta ciudad.", "You can keep playing with this city.",
            "Seguir", "Continue",
            "Fin del escenario", "Scenario over",
            "Probá de nuevo desde el menú.", "Try again from the menu.",

            // ---- HUDs
            "{0} hab.", "{0} pop.",
            "{0} vecinos", "{0} neighbors",
            "Menú", "Menu",
            "Evaluar", "Evaluate",
            "Mano", "Hand",
            "¿Cómo vamos?", "How are we doing?",
            "Mirar", "Look",
            "Quieren", "Wanted",
            "R   C   I", "R   C   I",
            "II", "II",
        });

        static Dictionary<string, string> Build(string[] pairs)
        {
            var d = new Dictionary<string, string>(pairs.Length / 2);
            for (int i = 0; i + 1 < pairs.Length; i += 2) d[pairs[i]] = pairs[i + 1];
            return d;
        }
    }
}
