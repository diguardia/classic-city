using ClassicCity.Sim;

namespace ClassicCity.Game
{
    /// <summary>How a tool is applied by touch/mouse.</summary>
    public enum ToolStroke
    {
        Tap,   // one doTool at the touched cell (zones, buildings, query)
        Line,  // drag paints every cell along the path (roads, rails, wires, bulldozer, park)
    }

    public sealed class ToolInfo
    {
        public EditingTool tool;
        public string label;     // Spanish, short
        public string icon;      // file under Resources/Classic/Tools without extension
        public int cost;         // per cell or per building, from tool.cpp gCostOf
        public int size;         // footprint in cells (1, 3, 4 or 6)
        public ToolStroke stroke;
    }

    /// <summary>The tool palette, in the order of the original game.</summary>
    public static class ToolCatalog
    {
        public static readonly ToolInfo[] All =
        {
            T(EditingTool.TOOL_BULLDOZER, "Topadora", "tool_bulldozer", 1, 1, ToolStroke.Line),
            T(EditingTool.TOOL_ROAD, "Calle", "tool_road", 10, 1, ToolStroke.Line),
            T(EditingTool.TOOL_RAILROAD, "Vía", "tool_railroad", 20, 1, ToolStroke.Line),
            T(EditingTool.TOOL_WIRE, "Cable", "tool_wire", 5, 1, ToolStroke.Line),
            T(EditingTool.TOOL_PARK, "Plaza", "tool_park", 10, 1, ToolStroke.Line),
            T(EditingTool.TOOL_RESIDENTIAL, "Viviendas", "tool_residential", 100, 3, ToolStroke.Tap),
            T(EditingTool.TOOL_COMMERCIAL, "Comercio", "tool_commercial", 100, 3, ToolStroke.Tap),
            T(EditingTool.TOOL_INDUSTRIAL, "Industria", "tool_industrial", 100, 3, ToolStroke.Tap),
            T(EditingTool.TOOL_POLICESTATION, "Policía", "tool_policestation", 500, 3, ToolStroke.Tap),
            T(EditingTool.TOOL_FIRESTATION, "Bomberos", "tool_firestation", 500, 3, ToolStroke.Tap),
            T(EditingTool.TOOL_STADIUM, "Estadio", "tool_stadium", 5000, 4, ToolStroke.Tap),
            T(EditingTool.TOOL_SEAPORT, "Puerto", "tool_seaport", 3000, 4, ToolStroke.Tap),
            T(EditingTool.TOOL_COALPOWER, "Usina a carbón", "tool_coalpower", 3000, 4, ToolStroke.Tap),
            T(EditingTool.TOOL_NUCLEARPOWER, "Usina nuclear", "tool_nuclearpower", 5000, 4, ToolStroke.Tap),
            T(EditingTool.TOOL_AIRPORT, "Aeropuerto", "tool_airport", 10000, 6, ToolStroke.Tap),
            T(EditingTool.TOOL_QUERY, "Consultar", "tool_query", 0, 1, ToolStroke.Tap),
        };

        static ToolInfo T(EditingTool tool, string label, string icon, int cost, int size, ToolStroke stroke) =>
            new ToolInfo { tool = tool, label = label, icon = icon, cost = cost, size = size, stroke = stroke };

        /// <summary>Top-left cell of the footprint for a tool applied at (x, y), as tool.cpp places buildings.</summary>
        public static void Footprint(ToolInfo t, int x, int y, out int left, out int top)
        {
            // buildBuildingTool treats (x, y) as the building's center-ish tile: one cell in from the top-left.
            int offset = t.size >= 3 ? 1 : 0;
            left = x - offset;
            top = y - offset;
        }
    }
}
