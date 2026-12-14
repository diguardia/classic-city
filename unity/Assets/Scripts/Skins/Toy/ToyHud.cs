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
        protected override Color SubtleText => UIStyle.InkSoft;

        protected override Button PrimaryButton(Transform parent, string text, Action onClick) =>
            ColorButton(parent, text, UIStyle.Ok, UIStyle.OnColor, onClick, 32).Button;

        protected override void PlaceOverlayChip(RectTransform chip) =>
            UIFactory.Place(chip, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -230), new Vector2(880, 100));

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
            var t = UIFactory.AddLabel(card, "Title", Loc.T(title), 42, UIStyle.Ink, true, TextAnchor.MiddleLeft);
            UIFactory.Place(t.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -50), new Vector2(0, 80));
            t.rectTransform.anchorMin = new Vector2(0, 1); t.rectTransform.anchorMax = new Vector2(1, 1);
            t.rectTransform.offsetMin = new Vector2(40, -94); t.rectTransform.offsetMax = new Vector2(-100, -14);
            UIFactory.Place(UIFactory.AddCloseButton(card, CloseModal).Rect, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-28, -26), new Vector2(64, 64));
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

        const float Margin = 20f, RoundSize = 104f;

        /// <summary>A white glyph from <see cref="ToyUiIcons"/> centred in a button.</summary>
        static Image Icon(Transform parent, Sprite sprite, Color tint, float size)
        {
            var img = UIFactory.AddImage(parent, "Icon", sprite, tint, false);
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            UIFactory.Place(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size));
            return img;
        }

        /// <summary>A coin: gold disc with a "$".</summary>
        static RectTransform Coin(Transform parent, float size)
        {
            var disc = UIFactory.AddImage(parent, "Coin", UIStyle.Circle, UIStyle.Gold, false);
            disc.type = Image.Type.Simple;
            var ring = UIFactory.AddImage(disc.rectTransform, "Inner", UIStyle.Circle, UIStyle.Hex(0xF3CB66), false);
            ring.type = Image.Type.Simple;
            UIFactory.Stretch(ring.rectTransform, size * 0.1f, size * 0.1f, size * 0.1f, size * 0.1f);
            var t = UIFactory.AddLabel(disc.rectTransform, "Sign", "$", Mathf.RoundToInt(size * 0.6f), UIStyle.GoldDark, true, TextAnchor.MiddleCenter);
            UIFactory.Stretch(t.rectTransform);
            return disc.rectTransform;
        }

        /// <summary>Round button with a glyph (the right-hand column, as in the house games).</summary>
        UIButton RoundButton(int slot, Action onClick)
        {
            var b = UIFactory.AddButton(canvasRoot, "Round", "", UIStyle.Card, UIStyle.Ink, UIStyle.MinFontSize, onClick, RoundSize * 0.5f);
            UIFactory.Place(b.Rect, new Vector2(1, 1), new Vector2(1, 1),
                new Vector2(-Margin, -Margin - slot * (RoundSize + 18f)), new Vector2(RoundSize, RoundSize));
            return b;
        }

        void BuildTop()
        {
            BuildInfoCard();
            BuildSpeed();

            Icon(RoundButton(0, ShowMenu).Rect, ToyUiIcons.Menu, UIStyle.Ink, 52);
            Icon(RoundButton(1, ShowEvaluation).Rect, ToyUiIcons.Star, UIStyle.Gold, 62);
            UIFactory.Place(Coin(RoundButton(2, ShowBudget).Rect, 58), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(58, 58));
            Icon(RoundButton(3, ShowGraphs).Rect, ToyUiIcons.Chart, UIStyle.Accent, 56);
            Icon(RoundButton(4, ShowOverlays).Rect, ToyUiIcons.Map, UIStyle.Hex(0x5B8FD0), 60);
        }

        /// <summary>Top-left card: city and date, the money (big, with a coin) and the population. Tap: budget.</summary>
        void BuildInfoCard()
        {
            var card = UIFactory.AddPanel(canvasRoot, "Info", UIStyle.WithAlpha(UIStyle.Cream, UIStyle.PanelAlpha), out var bg, 28f);
            UIFactory.Place(card, new Vector2(0, 1), new Vector2(0, 1), new Vector2(Margin, -Margin), new Vector2(460, 176));
            var tap = card.gameObject.AddComponent<Button>();
            tap.targetGraphic = bg;
            tap.onClick.AddListener(ShowBudget);

            cityText = UIFactory.AddLabel(card, "City", "", 26, UIStyle.Accent, true, TextAnchor.MiddleLeft);
            UIFactory.TopLeft(cityText.rectTransform, 24, 12, 270, 38);
            UIFactory.BestFit(cityText, 20, 26);
            dateText = UIFactory.AddLabel(card, "Date", "", 26, UIStyle.InkSoft, true, TextAnchor.MiddleRight);
            UIFactory.TopLeft(dateText.rectTransform, 290, 12, 146, 38);

            UIFactory.TopLeft(Coin(card, 56), 24, 58, 56, 56);
            fundsText = UIFactory.AddLabel(card, "Funds", "", 50, UIStyle.Ink, true, TextAnchor.MiddleLeft);
            UIFactory.TopLeft(fundsText.rectTransform, 94, 52, 350, 68);
            UIFactory.BestFit(fundsText, 30, 50);

            var person = UIFactory.AddImage(card, "Person", ToyUiIcons.Person, UIStyle.InkSoft, false);
            person.type = Image.Type.Simple;
            UIFactory.TopLeft(person.rectTransform, 34, 128, 34, 34);
            popText = UIFactory.AddLabel(card, "Population", "", 26, UIStyle.InkSoft, true, TextAnchor.MiddleLeft);
            UIFactory.TopLeft(popText.rectTransform, 94, 124, 350, 42);
        }

        /// <summary>Pause and the four speeds as one segmented pill, left of the round buttons.</summary>
        void BuildSpeed()
        {
            var pill = UIFactory.AddPanel(canvasRoot, "Speed", UIStyle.WithAlpha(UIStyle.Cream, UIStyle.PanelAlpha), out _, 30f);
            const float w = 86f, gap = 6f, pad = 9f;
            float width = speedButtons.Length * w + (speedButtons.Length - 1) * gap + 2 * pad;
            UIFactory.Place(pill, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-Margin - RoundSize - 20f, -Margin), new Vector2(width, RoundSize));
            var row = UIFactory.Rect("Row", pill);
            UIFactory.Stretch(row, pad, pad + 4, pad, pad);
            Row(row, gap);
            for (int i = 0; i < speedButtons.Length; i++)
            {
                int idx = i;
                speedButtons[i] = Button(row, "", () => host.SetSpeed(idx), 30);
                speedButtons[i].GetComponent<LayoutElement>().preferredWidth = w;
                Icon(speedButtons[i].transform, i == 0 ? ToyUiIcons.Pause : ToyUiIcons.Speed(i), UIStyle.Ink, 46);
            }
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
            handButton = Button(row, "", () => input.SelectTool(null), 24);
            handButton.GetComponent<LayoutElement>().preferredWidth = 98;
            Icon(handButton.transform, ToyUiIcons.Magnifier, UIStyle.Ink, 54);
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

        /// <summary>R/C/I demand under the info card: one bar per kind, up when people want more of it.</summary>
        void BuildDemand()
        {
            var card = UIFactory.AddPanel(canvasRoot, "Demand", UIStyle.WithAlpha(UIStyle.Cream, UIStyle.PanelAlpha), out _, 26f);
            UIFactory.Place(card, new Vector2(0, 1), new Vector2(0, 1), new Vector2(Margin, -Margin - 176 - 16), new Vector2(460, 172));
            var title = UIFactory.AddLabel(card, "Title", Loc.T("Quieren"), 24, UIStyle.InkSoft, true, TextAnchor.MiddleLeft);
            UIFactory.TopLeft(title.rectTransform, 24, 8, 400, 34);
            var area = UIFactory.Rect("Bars", card);
            UIFactory.Stretch(area, 20, 44, 20, 44);
            var zero = UIFactory.AddImage(area, "Zero", UIStyle.Rounded, UIStyle.Divider, false, 2f);
            zero.rectTransform.anchorMin = new Vector2(0, 0.5f); zero.rectTransform.anchorMax = new Vector2(1, 0.5f);
            zero.rectTransform.offsetMin = new Vector2(0, -2); zero.rectTransform.offsetMax = new Vector2(0, 2);
            resBar = Bar(area, 0, UIStyle.Hex(0x7BC86C));
            comBar = Bar(area, 1, UIStyle.Hex(0x6FA3E0));
            indBar = Bar(area, 2, UIStyle.Hex(0xF2B33D));
            string[] names = { "Casas", "Negocios", "Fábricas" };
            for (int i = 0; i < 3; i++)
            {
                var l = UIFactory.AddLabel(card, "Name", Loc.T(names[i]), 22, UIStyle.Ink, true, TextAnchor.LowerCenter);
                l.rectTransform.anchorMin = new Vector2(i / 3f, 0); l.rectTransform.anchorMax = new Vector2((i + 1) / 3f, 0);
                l.rectTransform.offsetMin = new Vector2(8, 8); l.rectTransform.offsetMax = new Vector2(-8, 40);
            }
        }

        static RectTransform Bar(RectTransform area, int i, Color c)
        {
            var img = UIFactory.AddImage(area, "Bar", UIStyle.Rounded, c, false, 8f);
            var rt = img.rectTransform;
            rt.anchorMin = new Vector2(i / 3f + 0.11f, 0.5f);
            rt.anchorMax = new Vector2((i + 1) / 3f - 0.11f, 0.5f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        void BuildToast()
        {
            var toast = UIFactory.AddPanel(canvasRoot, "Toast", UIStyle.WithAlpha(UIStyle.Card, UIStyle.PanelAlpha), out var bg, 28f);
            toast.anchorMin = new Vector2(0.5f, 1); toast.anchorMax = new Vector2(0.5f, 1);
            toast.pivot = new Vector2(0.5f, 1);
            toast.sizeDelta = new Vector2(880, 72);
            toast.anchoredPosition = new Vector2(0, -Margin - RoundSize - 14f);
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
