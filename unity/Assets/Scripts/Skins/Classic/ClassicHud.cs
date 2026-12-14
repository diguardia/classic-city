using System;
using ClassicCity.Game;
using UnityEngine;
using UnityEngine.UI;

namespace ClassicCity.Skins.Classic
{
    /// <summary>The 1989 look of the HUD: grey bevelled panels, a two-column tool palette on the left.</summary>
    public sealed class ClassicHud : CityHud
    {
        protected override RectTransform Panel(string name, Transform parent, Color? face = null, bool sunken = false) =>
            ClassicUi.Panel(name, parent, face, sunken);
        protected override RectTransform FaceOf(RectTransform panel) => ClassicUi.FaceOf(panel);
        protected override Text Label(Transform parent, string text, int size = 30, TextAnchor anchor = TextAnchor.MiddleLeft,
            FontStyle style = FontStyle.Normal) => ClassicUi.Label(parent, Loc.T(text), size, anchor, style);
        protected override Button Button(Transform parent, string text, Action onClick, int fontSize = 30) =>
            ClassicUi.Button(parent, Loc.T(text), onClick, fontSize);
        protected override void SetSelected(Button b, bool selected) => ClassicUi.SetFace(b, selected ? ClassicUi.Selected : ClassicUi.Face);

        protected override void PlaceOverlayChip(RectTransform chip) =>
            chip.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-560, -200), new Vector2(560, -110));

        protected override void BuildLayout()
        {
            BuildTopBar();
            BuildPalette();
            BuildDemand();
            BuildMessageBar();
        }

        protected override RectTransform ModalFrame(RectTransform dim, string title, float width, float height)
        {
            var win = Panel("Window", dim);
            win.anchorMin = win.anchorMax = new Vector2(0.5f, 0.5f);
            win.sizeDelta = new Vector2(width, height);
            win.gameObject.AddComponent<Button>().transition = Selectable.Transition.None; // swallow taps
            var face = FaceOf(win);
            var titleBar = Panel("Title", face, new Color32(0x20, 0x30, 0x80, 0xFF)).Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -64), Vector2.zero);
            var t = Label(FaceOf(titleBar), title, 32, TextAnchor.MiddleCenter, FontStyle.Bold);
            t.color = Color.white;
            var body = ClassicUi.Rect("Body", face).Place(Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0, -64));
            ClassicUi.VStack(body);
            return body;
        }

        void BuildTopBar()
        {
            var bar = Panel("TopBar", canvasRoot).Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -96), Vector2.zero);
            var row = ClassicUi.Rect("Row", FaceOf(bar)).Place(Vector2.zero, Vector2.one, new Vector2(8, 6), new Vector2(-8, -6));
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
            var grid = ClassicUi.Rect("Grid", FaceOf(panel)).Place(Vector2.zero, Vector2.one, new Vector2(6, 6), new Vector2(-6, -6));
            var g = grid.gameObject.AddComponent<GridLayoutGroup>();
            g.cellSize = new Vector2(104, 100);
            g.spacing = new Vector2(4, 4);
            g.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            g.constraintCount = 2;

            handButton = Button(grid, "Mano", () => input.SelectTool(null), 26);
            foreach (var info in ToolCatalog.All)
            {
                var t = info;
                var icon = ClassicUi.LoadSprite("Classic/Tools/" + t.icon);
                var b = icon != null ? ClassicUi.IconButton(grid, icon, () => input.SelectTool(t)) : Button(grid, t.label, () => input.SelectTool(t), 22);
                toolButtons.Add((t, b));
            }
        }

        void BuildDemand()
        {
            var panel = Panel("Demand", canvasRoot).Place(new Vector2(1, 0), new Vector2(1, 0), new Vector2(-190, 104), new Vector2(-8, 330));
            var face = FaceOf(panel);
            Label(face, "R   C   I", 24, TextAnchor.UpperCenter, FontStyle.Bold);
            var area = ClassicUi.Rect("Bars", face).Place(Vector2.zero, Vector2.one, new Vector2(10, 10), new Vector2(-10, -34));
            var zero = ClassicUi.Rect("Zero", area).Place(new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, -1), new Vector2(0, 1));
            zero.gameObject.AddComponent<Image>().color = ClassicUi.Ink;
            resBar = Bar(area, 0, ClassicUi.Res);
            comBar = Bar(area, 1, ClassicUi.Com);
            indBar = Bar(area, 2, ClassicUi.Ind);
        }

        static RectTransform Bar(RectTransform area, int i, Color c)
        {
            var rt = ClassicUi.Rect("Bar", area);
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
    }
}
