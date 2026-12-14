using System;
using System.Collections.Generic;
using ClassicCity.Game;
using ClassicCity.Sim;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static ClassicCity.Skins.Classic.ClassicUi;

namespace ClassicCity.Skins.Classic
{
    /// <summary>
    /// HUD of the classic skin: top bar (date, funds, population, speed), tool palette, R/C/I demand, message
    /// line and the budget, evaluation, query and menu windows.
    /// </summary>
    public sealed class ClassicHud : MonoBehaviour
    {
        SimHost host;
        MapInput input;
        GameShell shell;
        Micropolis Sim => host.Sim;

        Text dateText, fundsText, popText, messageText, cityText;
        readonly List<(ToolInfo info, Button button)> toolButtons = new List<(ToolInfo, Button)>();
        Button handButton;
        readonly Button[] speedButtons = new Button[SimHost.SpeedNames.Length];
        RectTransform resBar, comBar, indBar;
        RectTransform canvasRoot, modalLayer;
        CanvasScaler scaler;
        int lastMessageX = -1, lastMessageY = -1;
        float messageTime;

        public void Init(SimHost host, MapInput input, GameShell shell)
        {
            this.host = host;
            this.input = input;
            this.shell = shell;
            BuildCanvas();
            BuildTopBar();
            BuildPalette();
            BuildDemand();
            BuildMessageBar();

            host.Events.DateChanged += OnDate;
            host.Events.FundsChanged += OnFunds;
            host.Events.DemandChanged += OnDemand;
            host.Events.Message += OnMessage;
            host.Events.ZoneStatusShown += OnZoneStatus;
            host.Events.BudgetNeeded += OnBudgetNeeded;
            host.Events.Won += OnWon;
            host.Events.Lost += OnLost;
            host.SpeedChanged += OnSpeed;
            host.CityReset += OnCityReset;
            input.ToolChanged += OnToolChanged;
            input.ToolApplied += OnToolApplied;
            OnCityReset();
            OnSpeed(host.SpeedIndex);
            OnToolChanged(input.Tool);
        }

        public void Detach()
        {
            host.Events.DateChanged -= OnDate;
            host.Events.FundsChanged -= OnFunds;
            host.Events.DemandChanged -= OnDemand;
            host.Events.Message -= OnMessage;
            host.Events.ZoneStatusShown -= OnZoneStatus;
            host.Events.BudgetNeeded -= OnBudgetNeeded;
            host.Events.Won -= OnWon;
            host.Events.Lost -= OnLost;
            host.SpeedChanged -= OnSpeed;
            host.CityReset -= OnCityReset;
            input.ToolChanged -= OnToolChanged;
            input.ToolApplied -= OnToolApplied;
        }

        // ------------------------------------------------------------ layout

        void BuildCanvas()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;
            gameObject.AddComponent<GraphicRaycaster>();

            // Everything goes inside the safe area (notch).
            canvasRoot = Rect("SafeArea", transform);
            canvasRoot.gameObject.AddComponent<SafeArea>();
            modalLayer = Rect("Modals", transform).Place(Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        }

        void BuildTopBar()
        {
            var bar = Panel("TopBar", canvasRoot).Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -96), Vector2.zero);
            var row = Rect("Row", FaceOf(bar)).Place(Vector2.zero, Vector2.one, new Vector2(8, 6), new Vector2(-8, -6));
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 10;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = true;

            Button(row, "Menú", ShowMenu).Width(130);
            cityText = SunkenText(row, 230);
            dateText = SunkenText(row, 170);
            fundsText = SunkenText(row, 220);
            popText = SunkenText(row, 210);
            for (int i = 0; i < speedButtons.Length; i++)
            {
                int idx = i;
                speedButtons[i] = Button(row, SpeedGlyph(i), () => host.SetSpeed(idx), 30).Width(92);
            }
            Button(row, "$", ShowBudget, 34).Width(96);
            Button(row, "Evaluar", ShowEvaluation, 26).Width(130);
        }

        static string SpeedGlyph(int i) => i switch { 0 => "II", 1 => ">", 2 => ">>", 3 => ">>>", _ => ">>>>" };

        Text SunkenText(Transform parent, float width)
        {
            var p = Panel("Field", parent, new Color32(0xE8, 0xE8, 0xE8, 0xFF), sunken: true).Width(width);
            var t = Label(FaceOf(p), "", 28, TextAnchor.MiddleCenter);
            return t;
        }

        void BuildPalette()
        {
            var panel = Panel("Palette", canvasRoot).Place(new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 8), new Vector2(232, -104));
            var grid = Rect("Grid", FaceOf(panel)).Place(Vector2.zero, Vector2.one, new Vector2(6, 6), new Vector2(-6, -6));
            var g = grid.gameObject.AddComponent<GridLayoutGroup>();
            g.cellSize = new Vector2(104, 100);
            g.spacing = new Vector2(4, 4);
            g.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            g.constraintCount = 2;

            handButton = Button(grid, "Mano", () => input.SelectTool(null), 26);
            foreach (var info in ToolCatalog.All)
            {
                var t = info;
                var icon = LoadSprite("Classic/Tools/" + t.icon);
                var b = icon != null ? IconButton(grid, icon, () => input.SelectTool(t)) : Button(grid, t.label, () => input.SelectTool(t), 22);
                toolButtons.Add((t, b));
            }
        }

        void BuildDemand()
        {
            var panel = Panel("Demand", canvasRoot).Place(new Vector2(1, 0), new Vector2(1, 0), new Vector2(-190, 104), new Vector2(-8, 330));
            var face = FaceOf(panel);
            Label(face, "R   C   I", 24, TextAnchor.UpperCenter, FontStyle.Bold);
            var area = Rect("Bars", face).Place(Vector2.zero, Vector2.one, new Vector2(10, 10), new Vector2(-10, -34));
            var zero = Rect("Zero", area).Place(new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, -1), new Vector2(0, 1));
            zero.gameObject.AddComponent<Image>().color = Ink;
            resBar = Bar(area, 0, Res);
            comBar = Bar(area, 1, Com);
            indBar = Bar(area, 2, Ind);
        }

        static RectTransform Bar(RectTransform area, int i, Color c)
        {
            var rt = Rect("Bar", area);
            rt.anchorMin = new Vector2(i / 3f + 0.06f, 0.5f);
            rt.anchorMax = new Vector2((i + 1) / 3f - 0.06f, 0.5f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            rt.gameObject.AddComponent<Image>().color = c;
            return rt;
        }

        void BuildMessageBar()
        {
            var panel = Panel("Messages", canvasRoot).Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(240, 8), new Vector2(-198, 96));
            var btn = panel.gameObject.AddComponent<Button>();
            btn.targetGraphic = panel.GetComponent<Image>();
            btn.onClick.AddListener(() => { if (lastMessageX >= 0) input.CenterOn(lastMessageX, lastMessageY); });
            messageText = Label(FaceOf(panel), "", 30);
            messageText.rectTransform.offsetMin = new Vector2(14, 0);
        }

        // ------------------------------------------------------------ live values

        void OnCityReset()
        {
            cityText.text = string.IsNullOrEmpty(Sim.cityName) ? host.CityLabel : Sim.cityName;
            OnDate(Sim.cityYear, Sim.cityMonth);
            OnFunds(Sim.totalFunds);
            input.CenterOn(Micropolis.WORLD_W / 2, Micropolis.WORLD_H / 2);
        }

        void OnDate(int year, int month)
        {
            dateText.text = Texts.Months[Mathf.Clamp(month, 0, 11)] + " " + year;
        }

        void OnFunds(int funds) => fundsText.text = Texts.Money(funds);

        void OnDemand(float r, float c, float i)
        {
            SetBar(resBar, r);
            SetBar(comBar, c);
            SetBar(indBar, i);
        }

        static void SetBar(RectTransform bar, float v)
        {
            // Valves range about -2000..2000 (residential) / -1500..1500; draw ±1500 as full height.
            float f = Mathf.Clamp(v / 1500f, -1f, 1f) * 0.5f;
            if (f >= 0) { bar.anchorMin = new Vector2(bar.anchorMin.x, 0.5f); bar.anchorMax = new Vector2(bar.anchorMax.x, 0.5f + f); }
            else { bar.anchorMin = new Vector2(bar.anchorMin.x, 0.5f + f); bar.anchorMax = new Vector2(bar.anchorMax.x, 0.5f); }
            bar.offsetMin = bar.offsetMax = Vector2.zero;
        }

        void Update()
        {
            if (host == null || Sim == null) return;
            // Wide phones scale by height; 4:3 tablets by width so the top bar always fits 1920 units.
            scaler.matchWidthOrHeight = Screen.height > 0 && (float)Screen.width / Screen.height < 1.7f ? 0f : 1f;
            popText.text = Texts.Thousands(Sim.cityPop) + " hab.";
            if (Time.unscaledTime - messageTime > 12f && messageText.text.Length > 0 && input.Tool == null)
                messageText.text = "";
        }

        void OnMessage(int index, int x, int y, bool picture, bool important)
        {
            string text = Texts.Message(index);
            if (text.Length == 0) return;
            messageText.text = text;
            messageTime = Time.unscaledTime;
            lastMessageX = x; lastMessageY = y;
            if (important && x >= 0 && y >= 0) input.CenterOn(x, y);
        }

        void OnSpeed(int index)
        {
            for (int i = 0; i < speedButtons.Length; i++) SetFace(speedButtons[i], i == index ? Selected : Face);
        }

        void OnToolChanged(ToolInfo tool)
        {
            SetFace(handButton, tool == null ? Selected : Face);
            foreach (var (info, button) in toolButtons) SetFace(button, info == tool ? Selected : Face);
            if (tool != null)
            {
                messageText.text = tool.label + (tool.cost > 0 ? "  " + Texts.Money(tool.cost) : "");
                messageTime = Time.unscaledTime;
            }
        }

        void OnToolApplied(ToolResult result, int x, int y)
        {
            if (result == ToolResult.TOOLRESULT_NO_MONEY) OnMessage(Micropolis.MESSAGE_NOT_ENOUGH_FUNDS, -1, -1, false, false);
            else if (result == ToolResult.TOOLRESULT_NEED_BULLDOZE) OnMessage(Micropolis.MESSAGE_BULLDOZE_AREA_FIRST, -1, -1, false, false);
            shell.Sounds?.OnToolResult(input.Tool, result);
        }

        // ------------------------------------------------------------ modal windows

        RectTransform OpenModal(string title, float width, float height)
        {
            CloseModal();
            var dim = Rect("Dim", modalLayer).Place(Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            dim.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.35f);
            var dimBtn = dim.gameObject.AddComponent<Button>();
            dimBtn.transition = Selectable.Transition.None;
            dimBtn.onClick.AddListener(CloseModal);

            var win = Panel("Window", dim);
            win.anchorMin = win.anchorMax = new Vector2(0.5f, 0.5f);
            win.sizeDelta = new Vector2(width, height);
            win.gameObject.AddComponent<Button>().transition = Selectable.Transition.None; // swallow taps
            var face = FaceOf(win);
            var titleBar = Panel("Title", face, new Color32(0x20, 0x30, 0x80, 0xFF)).Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -64), Vector2.zero);
            var t = Label(FaceOf(titleBar), title, 32, TextAnchor.MiddleCenter, FontStyle.Bold);
            t.color = Color.white;
            var body = Rect("Body", face).Place(Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0, -64));
            VStack(body);
            return body;
        }

        public void CloseModal()
        {
            for (int i = modalLayer.childCount - 1; i >= 0; i--) Destroy(modalLayer.GetChild(i).gameObject);
        }

        bool resumeAfterModal;

        void PauseForModal()
        {
            if (host.SpeedIndex != 0) { resumeAfterModal = true; previousSpeed = host.SpeedIndex; host.SetSpeed(0); }
        }

        int previousSpeed = 2;

        void ResumeAfterModal()
        {
            if (resumeAfterModal) host.SetSpeed(previousSpeed);
            resumeAfterModal = false;
        }

        // Menu ---------------------------------------------------------------

        void ShowMenu()
        {
            var body = OpenModal("Classic City", 900, 900);
            Button(body, "Seguir jugando", CloseModal).Height(96);
            Button(body, "Ciudad nueva", ShowNewCity).Height(96);
            Button(body, "Escenarios", ShowScenarios).Height(96);
            Button(body, "Ciudades de ejemplo", ShowBundledCities).Height(96);
            Button(body, "Guardar ahora", () => { host.Save(); OnMessageText("Ciudad guardada."); CloseModal(); }).Height(96);
            var row = HRow(body, 96);
            Toggle(row, "Desastres", () => Sim.enableDisasters, v => Sim.setEnableDisasters(v));
            Toggle(row, "Presupuesto automático", () => Sim.autoBudget, v => Sim.setAutoBudget(v));
            var row2 = HRow(body, 96);
            Toggle(row2, "Sonido", () => shell.Sounds == null || shell.Sounds.enabledSound, v => { if (shell.Sounds != null) shell.Sounds.enabledSound = v; });
            Button(row2.transform, "Cambiar aspecto: " + shell.NextSkinName, () => { CloseModal(); shell.NextSkin(); }, 26);
            Button(body, "Acerca de", ShowAbout).Height(96);
        }

        void Toggle(HorizontalLayoutGroup row, string label, Func<bool> get, Action<bool> set)
        {
            Button b = null;
            b = Button(row.transform, "", () =>
            {
                set(!get());
                b.GetComponentInChildren<Text>().text = label + ": " + (get() ? "Sí" : "No");
            }, 26);
            b.GetComponentInChildren<Text>().text = label + ": " + (get() ? "Sí" : "No");
        }

        void OnMessageText(string s)
        {
            messageText.text = s;
            messageTime = Time.unscaledTime;
        }

        void ShowNewCity()
        {
            var body = OpenModal("Ciudad nueva", 800, 560);
            Label(body, "Elegí la dificultad. El terreno se genera al azar.", 28).Height(80);
            Button(body, "Fácil ($20.000)", () => NewCity(GameLevel.LEVEL_EASY)).Height(96);
            Button(body, "Normal ($10.000)", () => NewCity(GameLevel.LEVEL_MEDIUM)).Height(96);
            Button(body, "Difícil ($5.000)", () => NewCity(GameLevel.LEVEL_HARD)).Height(96);
        }

        void NewCity(GameLevel level)
        {
            CloseModal();
            host.NewCity(UnityEngine.Random.Range(1, int.MaxValue), level, "Nueva ciudad");
            OnMessage(Micropolis.MESSAGE_STARTED_NEW_CITY, -1, -1, false, false);
        }

        static readonly (Scenario id, string name)[] scenarios =
        {
            (Scenario.SC_DULLSVILLE, "Dullsville 1900"), (Scenario.SC_SAN_FRANCISCO, "San Francisco 1906"),
            (Scenario.SC_HAMBURG, "Hamburgo 1944"), (Scenario.SC_BERN, "Berna 1965"), (Scenario.SC_TOKYO, "Tokio 1957"),
            (Scenario.SC_DETROIT, "Detroit 1972"), (Scenario.SC_BOSTON, "Boston 2010"), (Scenario.SC_RIO, "Río de Janeiro 2047"),
        };

        void ShowScenarios()
        {
            var body = OpenModal("Escenarios", 900, 1000);
            foreach (var (id, name) in scenarios)
            {
                var sid = id;
                Button(body, name, () =>
                {
                    CloseModal();
                    host.LoadScenario(sid, name);
                    OnMessage(Micropolis.MESSAGE_SCENARIO_DULLSVILLE + (int)sid - 1, -1, -1, false, false);
                }).Height(96);
            }
        }

        static readonly string[] bundled =
        {
            "haight", "kobe", "kyoto", "kowloon", "yokohama", "joffburg", "badnews", "happisle", "med_isle", "deadwood",
            "freds", "radial", "linecity", "senri", "southpac", "wetcity", "bruce", "ndulls",
        };

        void ShowBundledCities()
        {
            var body = OpenModal("Ciudades de ejemplo", 900, 1000);
            var grid = Rect("Grid", body).Height(800);
            var g = grid.gameObject.AddComponent<GridLayoutGroup>();
            g.cellSize = new Vector2(410, 80);
            g.spacing = new Vector2(10, 8);
            g.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            g.constraintCount = 2;
            foreach (var name in bundled)
            {
                var n = name;
                string label = char.ToUpperInvariant(n[0]) + n.Substring(1).Replace('_', ' ');
                Button(grid, label, () => { CloseModal(); host.LoadBundledCity(n, label); }, 26);
            }
        }

        void ShowAbout()
        {
            var body = OpenModal("Acerca de", 1100, 760);
            Label(body,
                "Classic City, por Christian Di Guardia.\n\n" +
                "Basado en Micropolis, la versión libre (GPL-3) de SimCity, el juego de 1989 de Will Wright (Maxis). " +
                "Código original © 1989-2007 Electronic Arts; versión modificada, sin relación con Electronic Arts. " +
                "Micropolis es marca registrada de Micropolis Corporation (Micropolis GmbH) y se menciona por cortesía.\n\n" +
                "Este juego es software libre bajo la licencia GPL-3: podés pedir y modificar su código fuente.",
                26, TextAnchor.UpperLeft).Height(520);
            Button(body, "Cerrar", CloseModal).Height(96);
        }

        // Budget ---------------------------------------------------------------

        // doBudgetFromMenu() always calls back showBudgetAndWait(); this guard stops that from reopening the window.
        bool inBudgetCall;

        void RecomputeBudget()
        {
            inBudgetCall = true;
            try { Sim.doBudgetFromMenu(); }
            finally { inBudgetCall = false; }
        }

        void OnBudgetNeeded()
        {
            if (inBudgetCall) return;
            PauseForModal();
            ShowBudget();
        }

        void ShowBudget()
        {
            RecomputeBudget();
            var body = OpenModal("Presupuesto anual", 1100, 820);
            Text summary = Label(body, "", 28).Height(120);
            Text tax = null, roads = null, fire = null, police = null;
            void Refresh()
            {
                RecomputeBudget();
                Sim.updateFundEffects();
                tax.text = $"Impuestos: {Sim.cityTax}%   (recaudación: {Texts.Money(Sim.taxFund)})";
                roads.text = $"Calles: {Mathf.RoundToInt(Sim.roadPercent * 100)}%  {Texts.Money(Sim.roadValue)} de {Texts.Money(Sim.roadFund)}";
                fire.text = $"Bomberos: {Mathf.RoundToInt(Sim.firePercent * 100)}%  {Texts.Money(Sim.fireValue)} de {Texts.Money(Sim.fireFund)}";
                police.text = $"Policía: {Mathf.RoundToInt(Sim.policePercent * 100)}%  {Texts.Money(Sim.policeValue)} de {Texts.Money(Sim.policeFund)}";
                int expenses = Sim.roadValue + Sim.fireValue + Sim.policeValue;
                summary.text = $"Fondos: {Texts.Money(Sim.totalFunds)}\nIngresos {Texts.Money(Sim.taxFund)} − gastos {Texts.Money(expenses)} = {Texts.Money(Sim.taxFund - expenses)}";
            }
            tax = AdjustRow(body, () => Sim.setCityTax((short)Mathf.Clamp(Sim.cityTax - 1, 0, 20)),
                () => Sim.setCityTax((short)Mathf.Clamp(Sim.cityTax + 1, 0, 20)), Refresh);
            roads = AdjustRow(body, () => Sim.roadPercent = Step(Sim.roadPercent, -0.1f), () => Sim.roadPercent = Step(Sim.roadPercent, 0.1f), Refresh);
            fire = AdjustRow(body, () => Sim.firePercent = Step(Sim.firePercent, -0.1f), () => Sim.firePercent = Step(Sim.firePercent, 0.1f), Refresh);
            police = AdjustRow(body, () => Sim.policePercent = Step(Sim.policePercent, -0.1f), () => Sim.policePercent = Step(Sim.policePercent, 0.1f), Refresh);
            Button(body, "Listo", () => { CloseModal(); ResumeAfterModal(); }).Height(96);
            Refresh();
        }

        static float Step(float v, float d) => Mathf.Clamp01(Mathf.Round((v + d) * 10f) / 10f);

        Text AdjustRow(Transform body, Action minus, Action plus, Action refresh)
        {
            var row = HRow(body, 96);
            Button(row.transform, "−", () => { minus(); refresh(); }, 40).Width(110);
            var p = Panel("Value", row.transform, new Color32(0xE8, 0xE8, 0xE8, 0xFF), sunken: true);
            var t = Label(FaceOf(p), "", 28, TextAnchor.MiddleCenter);
            Button(row.transform, "+", () => { plus(); refresh(); }, 40).Width(110);
            return t;
        }

        // Evaluation ------------------------------------------------------------

        void ShowEvaluation()
        {
            Sim.cityEvaluation();
            var body = OpenModal("Evaluación de la ciudad", 1100, 900);
            int cls = Mathf.Clamp((int)Sim.cityClass, 0, Texts.CityClasses.Length - 1);
            Label(body,
                $"¿La intendencia está haciendo un buen trabajo?  Sí: {Sim.cityYes}%   No: {100 - Sim.cityYes}%\n\n" +
                $"Puntaje: {Sim.cityScore}  ({(Sim.cityScoreDelta >= 0 ? "+" : "")}{Sim.cityScoreDelta})\n" +
                $"Habitantes: {Texts.Thousands(Sim.cityPop)}  ({(Sim.cityPopDelta >= 0 ? "+" : "")}{Texts.Thousands(Sim.cityPopDelta)})\n" +
                $"Valor de la ciudad: {Texts.Money(Sim.cityAssessedValue)}\n" +
                $"Categoría: {Texts.CityClasses[cls]}",
                28, TextAnchor.UpperLeft).Height(330);
            Label(body, "Los problemas más votados:", 28, TextAnchor.MiddleLeft, FontStyle.Bold).Height(60);
            for (int i = 0; i < Sim.problemOrder.Length; i++)
            {
                int p = Sim.problemOrder[i];
                if (Sim.problemVotes == null || p < 0 || p >= Sim.problemVotes.Length || Sim.problemVotes[p] == 0) continue;
                string name = p < Texts.Problems.Length ? Texts.Problems[p] : "Otro";
                Label(body, $"   {name}: {Sim.problemVotes[p]}%", 28).Height(50);
            }
            Button(body, "Cerrar", CloseModal).Height(96);
        }

        // Query -----------------------------------------------------------------

        void OnZoneStatus(SimEvents.ZoneStatus z)
        {
            var body = OpenModal("Consulta", 760, 620);
            Label(body,
                $"{Texts.TileCategory(z.tileCategory)}\n\n" +
                $"Densidad: {Texts.Level(z.populationDensity)}\n" +
                $"Valor del suelo: {Texts.Level(z.landValue)}\n" +
                $"Delito: {Texts.Level(z.crimeRate)}\n" +
                $"Contaminación: {Texts.Level(z.pollution)}\n" +
                $"Crecimiento: {Texts.Level(z.growthRate)}",
                30, TextAnchor.UpperLeft).Height(380);
            Button(body, "Cerrar", CloseModal).Height(96);
        }

        // Win / lose -----------------------------------------------------------

        void OnWon()
        {
            var body = OpenModal("¡Ganaste!", 800, 400);
            Label(body, Texts.Message(Micropolis.MESSAGE_SCENARIO_WON) + " Podés seguir jugando con esta ciudad.", 30).Height(160);
            Button(body, "Seguir", CloseModal).Height(96);
        }

        void OnLost()
        {
            var body = OpenModal("Fin del escenario", 800, 400);
            Label(body, Texts.Message(Micropolis.MESSAGE_SCENARIO_LOST) + " Probá de nuevo desde el menú.", 30).Height(160);
            Button(body, "Cerrar", CloseModal).Height(96);
        }
    }

    /// <summary>Fits its RectTransform to Screen.safeArea.</summary>
    public sealed class SafeArea : MonoBehaviour
    {
        Rect last;

        void Update()
        {
            var sa = Screen.safeArea;
            if (sa == last || Screen.width == 0) return;
            last = sa;
            var rt = (RectTransform)transform;
            rt.anchorMin = new Vector2(sa.xMin / Screen.width, sa.yMin / Screen.height);
            rt.anchorMax = new Vector2(sa.xMax / Screen.width, sa.yMax / Screen.height);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
