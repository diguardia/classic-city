using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LosCocos.Juguetes
{
    /// <summary>
    /// Feedback táctil: el botón se achica un poco mientras se presiona. En los botones con
    /// volumen (<see cref="Depth"/> &gt; 0) además la cara y su contenido bajan sobre el canto
    /// (todo menos el canto, la sombra y la zona táctil); al soltar vuelven en el acto, así el
    /// onClick ve las posiciones originales.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PressScale : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        /// <summary>Nombre del canto inferior (no se mueve al presionar).</summary>
        public const string LipName = "Lip";

        const float PressedScale = 0.94f;
        /// <summary>Con volumen el hundimiento ya se ve: se achica menos.</summary>
        const float PressedScaleRaised = 0.97f;
        /// <summary>Escala por segundo: la animación dura ~60 ms.</summary>
        const float Speed = 1f;

        /// <summary>Unidades que baja la cara al presionar (0: solo escala).</summary>
        public float Depth { get; set; }

        /// <summary>La cara está hundida (para tests).</summary>
        public bool Pushed => _pushed > 0f;

        Selectable _selectable;
        float _target = 1f;
        float _current = 1f;
        float _pushed;
        readonly List<Transform> _moved = new List<Transform>();

        void Awake() => _selectable = GetComponent<Selectable>();

        void OnDisable()
        {
            _target = _current = 1f;
            transform.localScale = Vector3.one;
            Push(false);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_selectable != null && !_selectable.IsInteractable()) return;
            _target = Depth > 0f ? PressedScaleRaised : PressedScale;
            Push(true);
        }

        public void OnPointerUp(PointerEventData eventData) => Release();

        public void OnPointerExit(PointerEventData eventData) => Release();

        void Release()
        {
            _target = 1f;
            Push(false);
        }

        void Push(bool down)
        {
            float want = down ? Depth : 0f;
            if (want == _pushed) return;
            if (_pushed > 0f)
            {
                // Deshace exactamente lo aplicado (solo a los hijos que siguen acá).
                for (int i = 0; i < _moved.Count; i++)
                {
                    var t = _moved[i];
                    if (t != null && t.parent == transform) t.localPosition += new Vector3(0f, _pushed, 0f);
                }
                _moved.Clear();
                _pushed = 0f;
            }
            if (want <= 0f) return;
            for (int i = 0; i < transform.childCount; i++)
            {
                var t = transform.GetChild(i);
                string n = t.name;
                if (n == LipName || n == "Shadow" || n == "HitArea") continue;
                t.localPosition -= new Vector3(0f, want, 0f);
                _moved.Add(t);
            }
            _pushed = want;
        }

        void Update()
        {
            if (_current == _target) return;
            _current = Mathf.MoveTowards(_current, _target, Speed * Time.unscaledDeltaTime);
            transform.localScale = new Vector3(_current, _current, 1f);
        }
    }
}
