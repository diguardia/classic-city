using System;
using System.Collections.Generic;
using ClassicCity.Game;
using ClassicCity.Sim;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static ClassicCity.Skins.Classic.ClassicUi;

namespace ClassicCity.Skins
{
    /// <summary>
    /// Game HUD shared by every skin: top bar (date, funds, population, speed), tool palette, R/C/I demand,
    /// message line and the budget, evaluation, query and menu windows. Each skin supplies the look (the widget
    /// factory methods) and the layout of the always-visible parts; the windows and the game logic live here.
    /// </summary>
    public abstract class CityHud : MonoBehaviour
    {
        protected SimHost host;
        protected MapInput input;
        protected GameShell shell;
        protected Micropolis Sim => host.Sim;

        protected Text dateText, fundsText, popText, messageText, cityText;
        protected readonly List<(ToolInfo info, Button button)> toolButtons = new List<(ToolInfo, Button)>();
        protected Button handButton;
        protected readonly Button[] speedButtons = new Button[SimHost.SpeedNames.Length];
        protected RectTransform resBar, comBar, indBar;
        protected RectTransform canvasRoot, modalLayer;
        protected CanvasScaler scaler;
        protected int lastMessageX = -1, lastMessageY = -1;
        float messageTime;

        // ------------------------------------------------------------ the look (one per skin)

        /// <summary>A framed panel; its content goes into <see cref="FaceOf"/>.</summary>
        protected abstract RectTransform Panel(string name, Transform parent, Color? face = null, bool sunken = false);
        protected abstract RectTransform FaceOf(RectTransform panel);
        protected abstract Text Label(Transform parent, string text, int size = 30, TextAnchor anchor = TextAnchor.MiddleLeft,
            FontStyle style = FontStyle.Normal);
        protected abstract Button Button(Transform parent, string text, Action onClick, int fontSize = 30);
        protected abstract void SetSelected(Button b, bool selected);
        /// <summary>Builds the always-visible parts and fills the text, button and bar fields.</summary>
        protected abstract void BuildLayout();
        /// <summary>Window frame with a title; returns the body, a vertical stack.</summary>
        protected abstract RectTransform ModalFrame(RectTransform dim, string title, float width, float height);
        /// <summary>Color of a value field (budget rows).</summary>
        protected virtual Color FieldColor => new Color32(0xE8, 0xE8, 0xE8, 0xFF);
        protected virtual string PopulationText(int pop) => Loc.F("{0} hab.", Texts.Thousands(pop));
        /// <summary>Names of the six histories (residential, commercial, industrial, money, crime, pollution).</summary>
        protected virtual string[] SeriesNames => new[] { "Residencial", "Comercial", "Industrial", "Plata", "Delito", "Contaminación" };
        protected virtual Color32[] SeriesColors => new Color32[]
        {
            new Color32(0x00, 0xB0, 0x00, 0xFF), new Color32(0x00, 0x60, 0xFF, 0xFF), new Color32(0xE0, 0xC0, 0x00, 0xFF),
            new Color32(0x00, 0xC0, 0xC0, 0xFF), new Color32(0xE0, 0x30, 0x30, 0xFF), new Color32(0xA0, 0x60, 0x20, 0xFF),
        };
        protected virtual Color32 ChartBackground => new Color32(0xF4, 0xF4, 0xF4, 0xFF);
        protected virtual Color32 ChartGrid => new Color32(0xC8, 0xC8, 0xC8, 0xFF);
        /// <summary>Where the "information map on" chip goes; by default centered under the top bar.</summary>
        protected virtual void PlaceOverlayChip(RectTransform chip) =>
            chip.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-520, -330), new Vector2(520, -230));

        public void Init(SimHost host, MapInput input, GameShell shell)
        {
            this.host = host;
            this.input = input;
            this.shell = shell;
            BuildCanvas();
            BuildLayout();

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
            host.OverlayChanged += OnOverlay;
            input.ToolChanged += OnToolChanged;
            input.ToolApplied += OnToolApplied;
            OnCityReset();
            OnSpeed(host.SpeedIndex);
            OnToolChanged(input.Tool);
            OnOverlay(host.Overlay);
        }

        public virtual void Detach()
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
            host.OverlayChanged -= OnOverlay;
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

        // ------------------------------------------------------------ live values

        void OnCityReset()
        {
            // The engine stores a "clean" name with underscores for spaces (it was a file name too).
            cityText.text = CityDisplayName(string.IsNullOrEmpty(Sim.cityName) ? host.CityLabel : Sim.cityName.Replace('_', ' '));
            OnDate(Sim.cityYear, Sim.cityMonth);
            OnFunds(Sim.totalFunds);
            input.CenterOn(Micropolis.WORLD_W / 2, Micropolis.WORLD_H / 2);
        }

        void OnDate(int year, int month)
        {
            dateText.text = Texts.Month(month) + " " + year;
        }

        void OnFunds(int funds) => fundsText.text = Texts.Money(funds);

        void OnDemand(float r, float c, float i)
        {
            SetBar(resBar, r);
            SetBar(comBar, c);
            SetBar(indBar, i);
        }

        protected static void SetBar(RectTransform bar, float v)
        {
            // Valves range about -2000..2000 (residential) / -1500..1500; draw ±1500 as full height.
            float f = Mathf.Clamp(v / 1500f, -1f, 1f) * 0.5f;
            if (f >= 0) { bar.anchorMin = new Vector2(bar.anchorMin.x, 0.5f); bar.anchorMax = new Vector2(bar.anchorMax.x, 0.5f + f); }
            else { bar.anchorMin = new Vector2(bar.anchorMin.x, 0.5f + f); bar.anchorMax = new Vector2(bar.anchorMax.x, 0.5f); }
            bar.offsetMin = bar.offsetMax = Vector2.zero;
        }

        protected virtual void Update()
        {
            if (host == null || Sim == null) return;
            // Wide phones scale by height; 4:3 tablets by width so the top bar always fits 1920 units.
            scaler.matchWidthOrHeight = Screen.height > 0 && (float)Screen.width / Screen.height < 1.7f ? 0f : 1f;
            popText.text = PopulationText(Sim.cityPop);
            FitToScreen();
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
            for (int i = 0; i < speedButtons.Length; i++) SetSelected(speedButtons[i], i == index);
        }

        void OnToolChanged(ToolInfo tool)
        {
            if (handButton != null) SetSelected(handButton, tool == null);
            foreach (var (info, button) in toolButtons) SetSelected(button, info == tool);
            if (tool != null)
            {
                messageText.text = Loc.T(tool.label) + (tool.cost > 0 ? "  " + Texts.Money(tool.cost) : "");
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

        protected RectTransform OpenModal(string title, float width, float height)
        {
            CloseModal();
            var dim = Rect("Dim", modalLayer).Place(Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            dim.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.35f);
            var dimBtn = dim.gameObject.AddComponent<Button>();
            dimBtn.transition = Selectable.Transition.None;
            dimBtn.onClick.AddListener(CloseModal);

            var body = ModalFrame(dim, title, width, height);
            fitWindow = (RectTransform)dim.GetChild(0);
            fitSize = new Vector2(width, height);
            FitToScreen();
            return body;
        }

        /// <summary>Shrinks a window that would not fit (wide phones are only ~960 units tall) instead of cutting it.</summary>
        /// <remarks>Checked again every frame: the screen can change size (rotation, split screen).</remarks>
        void FitToScreen()
        {
            if (fitWindow == null) return;
            var area = modalLayer.rect.size;
            if (area.x <= 0 || area.y <= 0) return;
            const float margin = 24f;
            float s = Mathf.Min(1f, (area.y - 2 * margin) / fitSize.y, (area.x - 2 * margin) / fitSize.x);
            fitWindow.localScale = new Vector3(s, s, 1f);
        }

        RectTransform fitWindow;
        Vector2 fitSize;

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

        public void ShowMenu()
        {
            var body = OpenModal("Classic City", 900, 700);
            PrimaryButton(body, "Seguir jugando", CloseModal).Height(104);
            Pair(body, ("Gráficos", ShowGraphs), ("Mapas", ShowOverlays));
            Pair(body, ("Ciudad nueva", ShowNewCity), ("Escenarios", ShowScenarios));
            Pair(body, ("Ciudades de ejemplo", ShowBundledCities),
                ("Guardar ahora", () => { host.Save(); OnMessageText(Loc.T("Ciudad guardada.")); CloseModal(); }));
            Pair(body, ("Opciones", ShowOptions), ("Acerca de", ShowAbout));
        }

        void Pair(Transform body, (string text, Action action) a, (string text, Action action) b)
        {
            var row = HRow(body, 96, 12);
            Button(row.transform, a.text, a.action, 28);
            Button(row.transform, b.text, b.action, 28);
        }

        /// <summary>The main action of a window (skins may paint it in their accent color).</summary>
        protected virtual Button PrimaryButton(Transform parent, string text, Action onClick) => Button(parent, text, onClick);

        /// <summary>Color of the second line of a setting row.</summary>
        protected virtual Color SubtleText => new Color32(0x50, 0x50, 0x50, 0xFF);

        public void ShowOptions()
        {
            var body = OpenModal("Opciones", 1100, 730);
            ToggleRow(body, "Desastres", "Incendios, inundaciones, terremotos y algún monstruo",
                () => Sim.enableDisasters, v => Sim.setEnableDisasters(v));
            ToggleRow(body, "Presupuesto automático", "La ciudad reparte su plata sola cada año",
                () => Sim.autoBudget, v => Sim.setAutoBudget(v));
            ToggleRow(body, "Sonido", "Los ruidos de la ciudad y de las herramientas",
                () => shell.Sounds == null || shell.Sounds.enabledSound, v => { if (shell.Sounds != null) shell.Sounds.enabledSound = v; });
            SettingRow(body, "Aspecto", "", "Cambiar", () => { CloseModal(); shell.NextSkin(); }, out _, out var skinNow);
            skinNow.text = Loc.F("Ahora: {0}", Loc.T(shell.SkinName));
            // Always in both languages, so anyone can find it; the button names the language it switches to.
            var lang = SettingRow(body, "", "", "", NextLanguage, out var langTitle, out var langNow);
            langTitle.text = "Idioma · Language";
            langNow.text = Loc.NativeName(Loc.Current);
            SetText(lang, Loc.NativeName(Loc.All[(Array.IndexOf(Loc.All, Loc.Current) + 1) % Loc.All.Length]));
        }

        void ToggleRow(Transform body, string title, string subtitle, Func<bool> get, Action<bool> set)
        {
            Button b = null;
            void Show() { SetText(b, Loc.T(get() ? "Sí" : "No")); SetSelected(b, get()); }
            b = SettingRow(body, title, subtitle, "", () => { set(!get()); Show(); }, out _, out _);
            Show();
        }

        /// <summary>A row with a title, a one-line explanation under it and a button on the right.</summary>
        Button SettingRow(Transform body, string title, string subtitle, string buttonText, Action onClick, out Text titleText, out Text sub)
        {
            var row = HRow(body, 112, 20);
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;
            row.childAlignment = TextAnchor.MiddleLeft;
            var col = Rect("Text", row.transform);
            col.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            var v = col.gameObject.AddComponent<VerticalLayoutGroup>();
            v.childControlWidth = v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            v.childAlignment = TextAnchor.MiddleLeft;
            titleText = Label(col, title, 32).Height(50);
            sub = Label(col, subtitle, 24).Height(38);
            sub.color = SubtleText;
            return Button(row.transform, buttonText, onClick, 28).Width(260).Height(84);
        }

        /// <summary>The game's default names follow the language; names the player or a scenario chose stay as they are.</summary>
        static string CityDisplayName(string name) => name == "Nueva ciudad" || name == "Mi ciudad" ? Loc.T(name) : name;

        /// <summary>Puts already-translated text on a button (widgets translate what they are created with).</summary>
        protected static void SetText(Button b, string text) => b.GetComponentInChildren<Text>().text = text;

        void NextLanguage()
        {
            CloseModal();
            int i = Array.IndexOf(Loc.All, Loc.Current);
            Loc.Set(Loc.All[(i + 1) % Loc.All.Length]); // the shell rebuilds the skin in the new language
        }

        void OnMessageText(string s)
        {
            messageText.text = s;
            messageTime = Time.unscaledTime;
        }

        public void ShowNewCity()
        {
            var body = OpenModal("Ciudad nueva", 800, 560);
            Label(body, "Elegí la dificultad. El terreno se genera al azar.", 28).Height(80);
            SetText(Button(body, "", () => NewCity(GameLevel.LEVEL_EASY)).Height(96), Loc.F("Fácil ({0})", Texts.Money(20000)));
            SetText(Button(body, "", () => NewCity(GameLevel.LEVEL_MEDIUM)).Height(96), Loc.F("Normal ({0})", Texts.Money(10000)));
            SetText(Button(body, "", () => NewCity(GameLevel.LEVEL_HARD)).Height(96), Loc.F("Difícil ({0})", Texts.Money(5000)));
        }

        void NewCity(GameLevel level)
        {
            CloseModal();
            host.NewCity(UnityEngine.Random.Range(1, int.MaxValue), level, Loc.T("Nueva ciudad"));
            OnMessage(Micropolis.MESSAGE_STARTED_NEW_CITY, -1, -1, false, false);
        }

        static readonly (Scenario id, string name)[] scenarios =
        {
            (Scenario.SC_DULLSVILLE, "Dullsville 1900"), (Scenario.SC_SAN_FRANCISCO, "San Francisco 1906"),
            (Scenario.SC_HAMBURG, "Hamburgo 1944"), (Scenario.SC_BERN, "Berna 1965"), (Scenario.SC_TOKYO, "Tokio 1957"),
            (Scenario.SC_DETROIT, "Detroit 1972"), (Scenario.SC_BOSTON, "Boston 2010"), (Scenario.SC_RIO, "Río de Janeiro 2047"),
        };

        public void ShowScenarios()
        {
            var body = OpenModal("Escenarios", 1000, 600);
            Action Load(Scenario sid, string name) => () =>
            {
                CloseModal();
                host.LoadScenario(sid, Loc.T(name));
                OnMessage(Micropolis.MESSAGE_SCENARIO_DULLSVILLE + (int)sid - 1, -1, -1, false, false);
            };
            for (int i = 0; i < scenarios.Length; i += 2)
                Pair(body, (scenarios[i].name, Load(scenarios[i].id, scenarios[i].name)),
                    (scenarios[i + 1].name, Load(scenarios[i + 1].id, scenarios[i + 1].name)));
        }

        static readonly string[] bundled =
        {
            "haight", "kobe", "kyoto", "kowloon", "yokohama", "joffburg", "badnews", "happisle", "med_isle", "deadwood",
            "freds", "radial", "linecity", "senri", "southpac", "wetcity", "bruce", "ndulls",
        };

        public void ShowBundledCities()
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

        public void ShowAbout()
        {
            var body = OpenModal("Acerca de", 1100, 760);
            Label(body, AboutText, 26, TextAnchor.UpperLeft).Height(520);
            Button(body, "Cerrar", CloseModal).Height(96);
        }

        const string AboutText =
                "Classic City, de Los Cocos.\n\n" +
                "Basado en Micropolis, la versión libre (GPL-3) de SimCity, el juego de 1989 de Will Wright (Maxis). " +
                "Código original © 1989-2007 Electronic Arts; versión modificada, sin relación con Electronic Arts. " +
                "Micropolis es marca registrada de Micropolis Corporation (Micropolis GmbH) y se menciona por cortesía.\n\n" +
                "Este juego es software libre bajo la licencia GPL-3: podés pedir y modificar su código fuente.";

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

        public void ShowBudget()
        {
            RecomputeBudget();
            var body = OpenModal("Presupuesto anual", 1100, 820);
            Text summary = Label(body, "", 28).Height(120);
            Text tax = null, roads = null, fire = null, police = null;
            void Refresh()
            {
                RecomputeBudget();
                Sim.updateFundEffects();
                tax.text = Loc.F("Impuestos: {0}%   (recaudación: {1})", Sim.cityTax, Texts.Money(Sim.taxFund));
                roads.text = Loc.F("Calles: {0}%  {1} de {2}", Mathf.RoundToInt(Sim.roadPercent * 100), Texts.Money(Sim.roadValue), Texts.Money(Sim.roadFund));
                fire.text = Loc.F("Bomberos: {0}%  {1} de {2}", Mathf.RoundToInt(Sim.firePercent * 100), Texts.Money(Sim.fireValue), Texts.Money(Sim.fireFund));
                police.text = Loc.F("Policía: {0}%  {1} de {2}", Mathf.RoundToInt(Sim.policePercent * 100), Texts.Money(Sim.policeValue), Texts.Money(Sim.policeFund));
                int expenses = Sim.roadValue + Sim.fireValue + Sim.policeValue;
                summary.text = Loc.F("Fondos: {0}\nIngresos {1} − gastos {2} = {3}", Texts.Money(Sim.totalFunds), Texts.Money(Sim.taxFund), Texts.Money(expenses), Texts.Money(Sim.taxFund - expenses));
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
            var p = Panel("Value", row.transform, FieldColor, sunken: true);
            var t = Label(FaceOf(p), "", 28, TextAnchor.MiddleCenter);
            Button(row.transform, "+", () => { plus(); refresh(); }, 40).Width(110);
            return t;
        }

        // Evaluation ------------------------------------------------------------

        public void ShowEvaluation()
        {
            Sim.cityEvaluation();
            var body = OpenModal("Evaluación de la ciudad", 1100, 900);
            string Signed(int v) => (v >= 0 ? "+" : "-") + Texts.Thousands(Mathf.Abs(v));
            Label(body, "", 28, TextAnchor.UpperLeft).Height(330).text = Loc.F(EvaluationText,
                Sim.cityYes, 100 - Sim.cityYes, Sim.cityScore, Signed(Sim.cityScoreDelta),
                Texts.Thousands(Sim.cityPop), Signed(Sim.cityPopDelta), Texts.Money(Sim.cityAssessedValue), Texts.CityClass((int)Sim.cityClass));
            Label(body, "Los problemas más votados:", 28, TextAnchor.MiddleLeft, FontStyle.Bold).Height(60);
            for (int i = 0; i < Sim.problemOrder.Length; i++)
            {
                int p = Sim.problemOrder[i];
                if (Sim.problemVotes == null || p < 0 || p >= Sim.problemVotes.Length || Sim.problemVotes[p] == 0) continue;
                Label(body, "", 28).Height(50).text = $"   {Texts.Problem(p)}: {Sim.problemVotes[p]}%";
            }
            var row = HRow(body, 96);
            Button(row.transform, "Ver gráficos", ShowGraphs);
            Button(row.transform, "Cerrar", CloseModal);
        }

        // Graphs ----------------------------------------------------------------

        readonly bool[] seriesVisible = { true, true, true, true, true, true };
        int graphScale = Micropolis.HISTORY_SCALE_SHORT;
        Texture2D graphTex;

        public void ShowGraphs()
        {
            var body = OpenModal("Cómo viene la ciudad", 1400, 960);
            if (graphTex == null)
                graphTex = new Texture2D(1300, 520, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var img = Rect("Chart", body).gameObject.AddComponent<RawImage>();
            img.texture = graphTex;
            img.Height(520);

            var names = Array.ConvertAll(SeriesNames, Loc.T);
            var colors = SeriesColors;
            void Redraw() => HistoryChart.Draw(Sim, graphScale, seriesVisible, graphTex, ChartBackground, ChartGrid, colors);

            for (int r = 0; r < 2; r++)
            {
                var row = HRow(body, 90);
                for (int k = 0; k < 3; k++)
                {
                    int t = r * 3 + k;
                    Button b = null;
                    string Caption() => $"<color=#{ColorUtility.ToHtmlStringRGB(colors[t])}>{(seriesVisible[t] ? "■" : "□")}</color> {names[t]}";
                    b = Button(row.transform, "", () =>
                    {
                        seriesVisible[t] = !seriesVisible[t];
                        SetText(b, Caption());
                        Redraw();
                    }, 28);
                    var label = b.GetComponentInChildren<Text>();
                    label.supportRichText = true;
                    label.text = Caption();
                }
            }
            var bottom = HRow(body, 96);
            Button period = null;
            string PeriodText() => Loc.T(graphScale == Micropolis.HISTORY_SCALE_SHORT ? "Últimos 10 años" : "Últimos 120 años");
            period = Button(bottom.transform, "", () =>
            {
                graphScale = graphScale == Micropolis.HISTORY_SCALE_SHORT ? Micropolis.HISTORY_SCALE_LONG : Micropolis.HISTORY_SCALE_SHORT;
                SetText(period, PeriodText());
                Redraw();
            });
            SetText(period, PeriodText());
            Button(bottom.transform, "Cerrar", CloseModal);
            Redraw();
        }

        // Information maps ---------------------------------------------------------

        RectTransform overlayChip;
        Text overlayChipText;

        public void ShowOverlays()
        {
            var body = OpenModal("Mapas de la ciudad", 1000, 760);
            var kinds = MapOverlays.All;
            for (int i = 0; i < kinds.Length; i += 3)
            {
                var row = HRow(body, 110);
                for (int k = i; k < Mathf.Min(i + 3, kinds.Length); k++)
                {
                    var kind = kinds[k];
                    var b = Button(row.transform, "", () => { host.SetOverlay(kind); CloseModal(); }, 28);
                    SetText(b, MapOverlays.Name(kind));
                    if (host.Overlay == kind) SetSelected(b, true);
                }
            }
            var last = HRow(body, 110);
            Button(last.transform, "Sin mapa", () => { host.SetOverlay(OverlayKind.None); CloseModal(); }, 28);
            Button(last.transform, "Cerrar", CloseModal, 28);
        }

        void OnOverlay(OverlayKind kind)
        {
            if (kind == OverlayKind.None)
            {
                if (overlayChip != null) overlayChip.gameObject.SetActive(false);
                return;
            }
            if (overlayChip == null)
            {
                overlayChip = Panel("OverlayChip", canvasRoot);
                PlaceOverlayChip(overlayChip);
                var face = FaceOf(overlayChip);
                var row = face.gameObject.AddComponent<HorizontalLayoutGroup>();
                row.padding = new RectOffset(16, 8, 6, 6);
                row.spacing = 8;
                row.childControlWidth = row.childControlHeight = true;
                row.childForceExpandWidth = false;
                row.childForceExpandHeight = true;
                overlayChipText = Label(face, "", 26);
                overlayChipText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                Button(face, "Cambiar", ShowOverlays, 26).Width(170);
                Button(face, "Quitar", () => host.SetOverlay(OverlayKind.None), 26).Width(150);
            }
            overlayChip.gameObject.SetActive(true);
            overlayChipText.text = Loc.F("Mapa: {0}   ·   {1}", MapOverlays.Name(kind), MapOverlays.Legend(kind));
        }

        const string EvaluationText =
            "¿La intendencia está haciendo un buen trabajo?  Sí: {0}%   No: {1}%\n\n" +
            "Puntaje: {2}  ({3})\nHabitantes: {4}  ({5})\nValor de la ciudad: {6}\nCategoría: {7}";

        // Query -----------------------------------------------------------------

        public void OnZoneStatus(SimEvents.ZoneStatus z)
        {
            var body = OpenModal("Consulta", 760, 620);
            Label(body, "", 30, TextAnchor.UpperLeft).Height(380).text = Loc.F(
                "{0}\n\nDensidad: {1}\nValor del suelo: {2}\nDelito: {3}\nContaminación: {4}\nCrecimiento: {5}",
                Texts.TileCategory(z.tileCategory), Texts.Level(z.populationDensity), Texts.Level(z.landValue),
                Texts.Level(z.crimeRate), Texts.Level(z.pollution), Texts.Level(z.growthRate));
            Button(body, "Cerrar", CloseModal).Height(96);
        }

        // Win / lose -----------------------------------------------------------

        public void OnWon()
        {
            var body = OpenModal("¡Ganaste!", 800, 400);
            Label(body, "", 30).Height(160).text = Texts.Message(Micropolis.MESSAGE_SCENARIO_WON) + " " + Loc.T("Podés seguir jugando con esta ciudad.");
            Button(body, "Seguir", CloseModal).Height(96);
        }

        public void OnLost()
        {
            var body = OpenModal("Fin del escenario", 800, 400);
            Label(body, "", 30).Height(160).text = Texts.Message(Micropolis.MESSAGE_SCENARIO_LOST) + " " + Loc.T("Probá de nuevo desde el menú.");
            Button(body, "Cerrar", CloseModal).Height(96);
        }
    }
}
