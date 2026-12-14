using System;
using UnityEngine;
using UnityEngine.UI;

namespace LosCocos.Juguetes
{
    /// <summary>
    /// Marco de un modal: capa a pantalla completa con fondo atenuado (bloquea los toques al
    /// mundo) y una tarjeta centrada que aparece con fundido y un leve "pop" (tiempo no
    /// escalado). Tocar el fondo llama a <c>onDimTap</c> si se pasó (cerrar / cancelar).
    /// </summary>
    public sealed class ModalFrame
    {
        const float FadeDuration = 0.2f;

        public readonly RectTransform Layer, Card;
        readonly CanvasGroup _group;
        float _t;
        bool _visible;

        public ModalFrame(RectTransform modalLayer, string name, Vector2 size, Action onDimTap = null)
        {
            Layer = UIFactory.Stretch(UIFactory.Rect(name, modalLayer));
            _group = Layer.gameObject.AddComponent<CanvasGroup>();
            var dim = UIFactory.AddImage(Layer, "Dim", null, UIStyle.Dim, true);
            UIFactory.Stretch(dim.rectTransform);
            if (onDimTap != null)
            {
                var b = dim.gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                var nav = b.navigation;
                nav.mode = Navigation.Mode.None;
                b.navigation = nav;
                b.onClick.AddListener(() => onDimTap());
            }
            Card = UIFactory.Place(UIFactory.AddPanel(Layer, "Card", UIStyle.Cream, out _, 32f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
            Layer.gameObject.SetActive(false);
        }

        public bool Visible => _visible;

        public void Show()
        {
            if (_visible) return;
            _visible = true;
            _t = Application.isPlaying ? 0f : 1f;
            Layer.gameObject.SetActive(true);
            Layer.SetAsLastSibling(); // el último abierto queda arriba
            _group.blocksRaycasts = true;
            _group.interactable = true;
            Apply();
        }

        public void Hide()
        {
            if (!_visible) return;
            _visible = false;
            _group.blocksRaycasts = false;
            _group.interactable = false;
            if (!Application.isPlaying)
            {
                _t = 0f;
                Layer.gameObject.SetActive(false);
            }
        }

        public void Tick(float dt)
        {
            if (!Layer.gameObject.activeSelf) return;
            float target = _visible ? 1f : 0f;
            if (_t == target) return;
            _t = Mathf.MoveTowards(_t, target, dt / FadeDuration);
            Apply();
            if (!_visible && _t <= 0f) Layer.gameObject.SetActive(false);
        }

        void Apply()
        {
            float e = 1f - (1f - _t) * (1f - _t);
            _group.alpha = _t;
            float scale = _visible ? Mathf.LerpUnclamped(0.9f, 1f, e) : 1f;
            Card.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
