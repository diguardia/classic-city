using System;
using System.Collections.Generic;
using ClassicCity.Game;
using ClassicCity.Sim;
using LosCocos.Juguetes;
using UnityEngine;
using UnityEngine.UI;

namespace ClassicCity.Skins.Toy
{
    /// <summary>
    /// HUD in the house style (kit UI: cream rounded cards, toy buttons with a lip, Fredoka): info pills on top,
    /// a tool shelf at the bottom with icons photographed from the models, R/C/I demand on the right.
    /// </summary>
    public sealed class ToyHud : CityHud
    {
        readonly Dictionary<Button, UIButton> kitButtons = new Dictionary<Button, UIButton>();
        Color selectedBg = UIStyle.Gold;

        // ------------------------------------------------------------ the look

        protected override RectTransform Panel(string name, Transform parent, Color? face = null, bool sunken = false)
        {
            var color = face ?? UIStyle.Cream;
            var root = UIFactory.AddPanel(parent, name, sunken ? UIStyle.CreamDark : color, out _, sunken ? 14f : UIStyle.SpriteRadius, !sunken);
            AddLayoutElement(root);
            return root;
        }

        protected override RectTransform FaceOf(RectTransform panel)
        {
            var face = panel.Find("Face") as RectTransform;
            if (face != null) return face;
            face = UIFactory.Stretch(UIFactory.Rect("Face", panel), 10, 8, 10, 8);
            return face;
        }

        protected override Text Label(Transform parent, string text, int size = 30, TextAnchor anchor = TextAnchor.MiddleLeft,
            FontStyle style = FontStyle.Normal)
        {
            var t = UIFactory.AddLabel(parent, "Label", Loc.T(text), Mathf.Max(UIStyle.MinFontSize, size), UIStyle.Ink, style == FontStyle.Bold, anchor);
            UIFactory.Stretch(t.rectTransform);
            AddLayoutElement(t.rectTransform);
            return t;
        }

        protected override Button Button(Transform parent, string text, Action onClick, int fontSize = 30)
        {
            var b = UIFactory.AddButton(parent, "Button", Loc.T(text), UIStyle.Card, UIStyle.Ink, Mathf.Max(UIStyle.MinFontSize, fontSize), onClick, 22f);
            AddLayoutElement(b.Button.GetComponent<RectTransform>());
            kitButtons[b.Button] = b;
            return b.Button;
        }

        UIButton ColorButton(Transform parent, string text, Color bg, Color fg, Action onClick, int fontSize = 30)
        {
            var b = UIFactory.AddButton(parent, "Button", Loc.T(text), bg, fg, fontSize, onClick, 22f);
            AddLayoutElement(b.Button.GetComponent<RectTransform>());
            kitButtons[b.Button] = b;
            return b;
        }

        protected override void SetSelected(Button b, bool selected)
        {
            if (b != null && kitButtons.TryGetValue(b, out var kb)) kb.SetColors(selected ? selectedBg : UIStyle.Card, UIStyle.Ink);
        }

        protected override Color FieldColor => UIStyle.CreamDark;

        protected override string PopulationText(int pop) => Loc.F("{0} vecinos", Texts.Thousands(pop));
        protected override string[] SeriesNames => new[] { "Casas", "Negocios", "Fábricas", "Plata", "Delito", "Contaminación" };
        protected override Color32[] SeriesColors => new Color32[]
        {
            new Color32(0x6C, 0xC0, 0x5A, 0xFF), new Color32(0x5B, 0x9B, 0xE0, 0xFF), new Color32(0xE8, 0xB0, 0x3C, 0xFF),
            new Color32(0x3E, 0xB8, 0xA8, 0xFF), new Color32(0xE0, 0x5A, 0x4E, 0xFF), new Color32(0x9A, 0x74, 0x5A, 0xFF),
        };
        protected override Color32 ChartBackground => new Color32(0xFF, 0xFB, 0xF2, 0xFF);
        protected override Color32 ChartGrid => new Color32(0xEA, 0xDF, 0xCC, 0xFF);

        static void AddLayoutElement(RectTransform rt)
        {
            if (rt.GetComponent<LayoutElement>() == null) rt.gameObject.AddComponent<LayoutElement>();
        }

        protected override RectTransform ModalFrame(RectTransform dim, string title, float width, float height)
        {
            dim.GetComponent<Image>().color = UIStyle.Dim;
            var card = UIFactory.AddPanel(dim, "Card", UIStyle.Cream, out var bg, 32f);
            UIFactory.Place(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, height));
            card.gameObject.AddComponent<Button>().transition = Selectable.Transition.None; // swallow taps
            var t = UIFactory.AddLabel(card, "Title", Loc.T(title), 40, UIStyle.Ink, true, TextAnchor.MiddleCenter);
            UIFactory.Place(t.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -50), new Vector2(0, 80));
            t.rectTransform.anchorMin = new Vector2(0, 1); t.rectTransform.anchorMax = new Vector2(1, 1);
            t.rectTransform.offsetMin = new Vector2(30, -90); t.rectTransform.offsetMax = new Vector2(-80, -10);
            UIFactory.Place(UIFactory.AddCloseButton(card, CloseModal).Rect, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-50, -50), new Vector2(64, 64));
            var body = UIFactory.Rect("Body", card);
            body.anchorMin = Vector2.zero; body.anchorMax = Vector2.one;
            body.offsetMin = new Vector2(30, 24); body.offsetMax = new Vector2(-30, -100);
            var v = body.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = 12;
            v.childControlWidth = true; v.childControlHeight = true;
            v.childForceExpandWidth = true; v.childForceExpandHeight = false;
            return body;
        }

        // ------------------------------------------------------------ layout

        protected override void BuildLayout()
        {
            scaler.matchWidthOrHeight = 0.5f;
            BuildTop();
            BuildShelf();
            BuildDemand();
            BuildToast();
        }

        protected override void Update()
        {
            base.Update();
            scaler.matchWidthOrHeight = 0.5f;
        }

        HorizontalLayoutGroup Row(RectTransform rt, float spacing)
        {
            var h = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing;
            h.childControlWidth = true; h.childControlHeight = true;
            h.childForceExpandWidth = false; h.childForceExpandHeight = true;
            h.childAlignment = TextAnchor.MiddleLeft;
            return h;
        }

        Text Pill(Transform row, float width)
        {
            var p = UIFactory.AddPanel(row, "Pill", UIStyle.WithAlpha(UIStyle.Cream, UIStyle.PanelAlpha), out _, 30f);
            p.gameObject.AddComponent<LayoutElement>().preferredWidth = width;
            var t = UIFactory.AddLabel(p, "Text", "", 30, UIStyle.Ink, true, TextAnchor.MiddleCenter);
            UIFactory.Stretch(t.rectTransform, 12, 4, 12, 4);
            UIFactory.BestFit(t, 22, 30);
            return t;
        }

        void BuildTop()
        {
            var left = UIFactory.Rect("TopLeft", canvasRoot);
            left.anchorMin = new Vector2(0, 1); left.anchorMax = new Vector2(1, 1);
            left.offsetMin = new Vector2(20, -100); left.offsetMax = new Vector2(-20, -20);
            Row(left, 14);
            ColorButton(left, "Menú", UIStyle.Accent, UIStyle.OnColor, ShowMenu).Button.GetComponent<LayoutElement>().preferredWidth = 150;
            cityText = Pill(left, 250);
            dateText = Pill(left, 190);
            fundsText = Pill(left, 210);
            popText = Pill(left, 250);
            var spacer = UIFactory.Rect("Spacer", left);
            spacer.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            string[] speeds = { "II", "1", "2", "3", "4" };
            for (int i = 0; i < speedButtons.Length; i++)
            {
                int idx = i;
                speedButtons[i] = Button(left, speeds[i], () => host.SetSpeed(idx), 30);
                speedButtons[i].GetComponent<LayoutElement>().preferredWidth = 74;
            }
            var budget = ColorButton(left, "Plata", UIStyle.Ok, UIStyle.OnColor, ShowBudget);
            budget.Button.GetComponent<LayoutElement>().preferredWidth = 130;
            var eval = ColorButton(left, "¿Cómo vamos?", UIStyle.Gold, UIStyle.Ink, ShowEvaluation, 26);
            eval.Button.GetComponent<LayoutElement>().preferredWidth = 200;
        }

        void BuildShelf()
        {
            var shelf = UIFactory.AddPanel(canvasRoot, "Shelf", UIStyle.WithAlpha(UIStyle.Cream, UIStyle.PanelAlpha), out _, 30f);
            shelf.anchorMin = new Vector2(0.5f, 0); shelf.anchorMax = new Vector2(0.5f, 0);
            shelf.pivot = new Vector2(0.5f, 0);
            shelf.sizeDelta = new Vector2(1880, 132);
            shelf.anchoredPosition = new Vector2(0, 14);
            var row = UIFactory.Rect("Tools", shelf);
            UIFactory.Stretch(row, 14, 12, 14, 12);
            var h = Row(row, 6);
            h.childAlignment = TextAnchor.MiddleCenter;
            handButton = Button(row, "Mirar", () => input.SelectTool(null), 24);
            handButton.GetComponent<LayoutElement>().preferredWidth = 112;
            foreach (var info in ToolCatalog.All)
            {
                var t = info;
                var b = Button(row, "", () => input.SelectTool(t));
                b.GetComponent<LayoutElement>().preferredWidth = 98;
                var icon = new GameObject("Icon", typeof(RectTransform), typeof(RawImage));
                icon.transform.SetParent(b.transform, false);
                var ri = icon.GetComponent<RawImage>();
                ri.texture = ToyIcons.For(t.tool);
                ri.raycastTarget = false;
                UIFactory.Stretch((RectTransform)icon.transform, 4, 6, 4, 2);
                toolButtons.Add((t, b));
            }
        }

        void BuildDemand()
        {
            var card = UIFactory.AddPanel(canvasRoot, "Demand", UIStyle.WithAlpha(UIStyle.Cream, UIStyle.PanelAlpha), out _, 26f);
            card.anchorMin = card.anchorMax = new Vector2(1, 0.5f);
            card.pivot = new Vector2(1, 0.5f);
            card.sizeDelta = new Vector2(170, 300);
            card.anchoredPosition = new Vector2(-20, -20);
            var title = UIFactory.AddLabel(card, "Title", Loc.T("Quieren"), 24, UIStyle.InkSoft, true, TextAnchor.UpperCenter);
            UIFactory.Stretch(title.rectTransform, 6, 0, 6, 10);
            var area = UIFactory.Rect("Bars", card);
            UIFactory.Stretch(area, 16, 44, 16, 46);
            var zero = UIFactory.AddImage(area, "Zero", UIStyle.Rounded, UIStyle.Divider, false, 2f);
            zero.rectTransform.anchorMin = new Vector2(0, 0.5f); zero.rectTransform.anchorMax = new Vector2(1, 0.5f);
            zero.rectTransform.offsetMin = new Vector2(0, -2); zero.rectTransform.offsetMax = new Vector2(0, 2);
            resBar = Bar(area, 0, UIStyle.Hex(0x7BC86C));
            comBar = Bar(area, 1, UIStyle.Hex(0x6FA3E0));
            indBar = Bar(area, 2, UIStyle.Hex(0xF2B33D));
            string[] names = { "Casas", "Negocios", "Fábricas" };
            for (int i = 0; i < 3; i++)
            {
                var l = UIFactory.AddLabel(card, "Name", Loc.T(names[i]).Substring(0, 1), 24, UIStyle.Ink, true, TextAnchor.LowerCenter);
                l.rectTransform.anchorMin = new Vector2(i / 3f, 0); l.rectTransform.anchorMax = new Vector2((i + 1) / 3f, 0);
                l.rectTransform.offsetMin = new Vector2(0, 8); l.rectTransform.offsetMax = new Vector2(0, 42);
            }
        }

        static RectTransform Bar(RectTransform area, int i, Color c)
        {
            var img = UIFactory.AddImage(area, "Bar", UIStyle.Rounded, c, false, 8f);
            var rt = img.rectTransform;
            rt.anchorMin = new Vector2(i / 3f + 0.08f, 0.5f);
            rt.anchorMax = new Vector2((i + 1) / 3f - 0.08f, 0.5f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        void BuildToast()
        {
            var toast = UIFactory.AddPanel(canvasRoot, "Toast", UIStyle.WithAlpha(UIStyle.Card, UIStyle.PanelAlpha), out var bg, 28f);
            toast.anchorMin = new Vector2(0.5f, 1); toast.anchorMax = new Vector2(0.5f, 1);
            toast.pivot = new Vector2(0.5f, 1);
            toast.sizeDelta = new Vector2(1100, 70);
            toast.anchoredPosition = new Vector2(0, -116);
            var btn = toast.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.onClick.AddListener(() => { if (lastMessageX >= 0) input.CenterOn(lastMessageX, lastMessageY); });
            messageText = UIFactory.AddLabel(toast, "Text", "", 28, UIStyle.Ink, false, TextAnchor.MiddleCenter);
            UIFactory.Stretch(messageText.rectTransform, 20, 4, 20, 4);
            UIFactory.BestFit(messageText, 22, 28);
            toastRoot = toast.gameObject;
        }

        GameObject toastRoot;

        void LateUpdate()
        {
            if (toastRoot != null) toastRoot.SetActive(messageText.text.Length > 0);
        }
    }
}
