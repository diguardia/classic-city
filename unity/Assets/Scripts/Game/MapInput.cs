using System;
using System.Collections.Generic;
using ClassicCity.Sim;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace ClassicCity.Game
{
    /// <summary>
    /// Camera and pointer handling shared by every skin. The map lives in world space with one unit per cell:
    /// cell (x, y) covers [x, x+1] × [-y-1, -y] on the XY plane for top-down skins. 3D skins provide their own
    /// <see cref="ScreenToCell"/> by overriding <see cref="CellPicker"/>.
    ///
    /// One finger / left mouse: uses the selected tool, or pans when no tool is selected.
    /// Two fingers: pan and pinch zoom. Mouse: right or middle drag pans, wheel zooms.
    /// </summary>
    public sealed class MapInput : MonoBehaviour
    {
        public SimHost host;
        public Camera cam;

        /// <summary>Selected tool, or null for the hand (pan) tool.</summary>
        public ToolInfo Tool { get; private set; }
        public event Action<ToolInfo> ToolChanged;
        public event Action<ToolResult, int, int> ToolApplied;
        /// <summary>Footprint under the finger while placing: left, top, size; size 0 hides it.</summary>
        public event Action<int, int, int> PreviewChanged;

        /// <summary>Maps a screen point to a cell. Top-down by default; 3D skins replace it.</summary>
        public Func<Vector2, Vector2Int> CellPicker;
        /// <summary>Pans the view by a screen delta. Top-down by default; 3D skins replace it.</summary>
        public Action<Vector2> Panner;
        /// <summary>Zooms by a factor around a screen point. Top-down by default; 3D skins replace it.</summary>
        public Action<float, Vector2> Zoomer;

        public float minOrtho = 4f, maxOrtho = 60f;

        const float DragThresholdPixels = 12f;

        bool gestureActive, gestureOverUi, dragging, twoFinger;
        Vector2 pressPos, lastPos;
        Vector2Int lastCell;
        float lastPinch;
        Vector2 lastMid;

        void Awake() => ResetToTopDown();

        /// <summary>Restores the top-down camera behaviour (each skin calls this or installs its own).</summary>
        public void ResetToTopDown()
        {
            CellPicker = TopDownCell;
            Panner = TopDownPan;
            Zoomer = TopDownZoom;
            CenterHandler = null;
        }

        /// <summary>Optional custom "look at cell" for 3D skins.</summary>
        public Action<int, int> CenterHandler;

        public void SelectTool(ToolInfo tool)
        {
            Tool = tool;
            PreviewChanged?.Invoke(0, 0, 0);
            ToolChanged?.Invoke(tool);
        }

        public void CenterOn(int x, int y)
        {
            if (CenterHandler != null) { CenterHandler(x, y); return; }
            cam.transform.position = new Vector3(x + 0.5f, -y - 0.5f, cam.transform.position.z);
            ClampCamera();
        }

        void Update()
        {
            if (cam == null || host == null) return;
            var touch = Touchscreen.current;
            int touches = 0;
            Vector2 t0 = default, t1 = default;
            if (touch != null)
            {
                foreach (var t in touch.touches)
                {
                    if (!t.press.isPressed) continue;
                    if (touches == 0) t0 = t.position.ReadValue(); else if (touches == 1) t1 = t.position.ReadValue();
                    touches++;
                }
            }

            if (touches >= 2)
            {
                HandleTwoFingers(t0, t1);
                return;
            }
            if (twoFinger)
            {
                // Lifting one of two fingers ends the gesture; wait for all fingers up before a new one.
                if (touches == 0) twoFinger = false;
                return;
            }

            var mouse = Mouse.current;
            if (touches == 1)
            {
                HandlePrimary(true, t0);
            }
            else if (mouse != null)
            {
                Vector2 mp = mouse.position.ReadValue();
                float wheel = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(wheel) > 0.01f && !OverUi(mp)) Zoomer(wheel > 0 ? 1f / 1.15f : 1.15f, mp);

                if (mouse.rightButton.isPressed || mouse.middleButton.isPressed)
                {
                    if (mouse.rightButton.wasPressedThisFrame || mouse.middleButton.wasPressedThisFrame) lastPos = mp;
                    Panner(mp - lastPos);
                    lastPos = mp;
                    return;
                }
                HandlePrimary(mouse.leftButton.isPressed, mp);
            }
            else
            {
                HandlePrimary(false, default);
            }

            var kb = Keyboard.current;
            if (kb != null)
            {
                Vector2 move = Vector2.zero;
                if (kb.leftArrowKey.isPressed || kb.aKey.isPressed) move.x += 1;
                if (kb.rightArrowKey.isPressed || kb.dKey.isPressed) move.x -= 1;
                if (kb.upArrowKey.isPressed || kb.wKey.isPressed) move.y -= 1;
                if (kb.downArrowKey.isPressed || kb.sKey.isPressed) move.y += 1;
                if (move != Vector2.zero) Panner(move * 900f * Time.unscaledDeltaTime);
                if (kb.escapeKey.wasPressedThisFrame) SelectTool(null);
            }
        }

        void HandleTwoFingers(Vector2 a, Vector2 b)
        {
            Vector2 mid = (a + b) * 0.5f;
            float dist = Vector2.Distance(a, b);
            if (!twoFinger)
            {
                twoFinger = true;
                gestureActive = false;
                dragging = false;
                PreviewChanged?.Invoke(0, 0, 0);
                lastMid = mid;
                lastPinch = dist;
                return;
            }
            Panner(mid - lastMid);
            if (lastPinch > 1f && dist > 1f) Zoomer(lastPinch / dist, mid);
            lastMid = mid;
            lastPinch = dist;
        }

        void HandlePrimary(bool pressed, Vector2 pos)
        {
            if (pressed && !gestureActive)
            {
                gestureActive = true;
                gestureOverUi = OverUi(pos);
                dragging = false;
                pressPos = lastPos = pos;
                if (gestureOverUi) return;
                lastCell = CellPicker(pos);
                if (Tool != null && Tool.stroke == ToolStroke.Line) Apply(lastCell);
                ShowPreview(lastCell);
                return;
            }

            if (pressed && gestureActive)
            {
                if (gestureOverUi) return;
                if (!dragging && Vector2.Distance(pos, pressPos) > DragThresholdPixels) dragging = true;
                if (Tool == null)
                {
                    if (dragging) Panner(pos - lastPos);
                }
                else
                {
                    var cell = CellPicker(pos);
                    if (cell != lastCell)
                    {
                        if (Tool.stroke == ToolStroke.Line) ApplyLine(lastCell, cell);
                        lastCell = cell;
                        ShowPreview(cell);
                    }
                }
                lastPos = pos;
                return;
            }

            if (!pressed && gestureActive)
            {
                gestureActive = false;
                if (!gestureOverUi && Tool != null && Tool.stroke == ToolStroke.Tap) Apply(lastCell);
                if (!gestureOverUi && Tool == null && !dragging)
                {
                    // A short tap with the hand tool asks the engine what is there.
                    var cell = CellPicker(pos == default ? lastPos : pos);
                    host.ApplyTool(EditingTool.TOOL_QUERY, cell.x, cell.y);
                }
                PreviewChanged?.Invoke(0, 0, 0);
            }
        }

        void ShowPreview(Vector2Int cell)
        {
            if (Tool == null) { PreviewChanged?.Invoke(0, 0, 0); return; }
            ToolCatalog.Footprint(Tool, cell.x, cell.y, out int left, out int top);
            PreviewChanged?.Invoke(left, top, Tool.size);
        }

        void ApplyLine(Vector2Int from, Vector2Int to)
        {
            // Bresenham from the last applied cell (exclusive) to the new one (inclusive), 4-connected so roads join.
            int x = from.x, y = from.y;
            while (x != to.x || y != to.y)
            {
                int dx = to.x - x, dy = to.y - y;
                if (Mathf.Abs(dx) >= Mathf.Abs(dy)) x += Math.Sign(dx); else y += Math.Sign(dy);
                Apply(new Vector2Int(x, y));
            }
        }

        void Apply(Vector2Int cell)
        {
            if (Tool == null) return;
            var r = host.ApplyTool(Tool.tool, cell.x, cell.y);
            ToolApplied?.Invoke(r, cell.x, cell.y);
        }

        static readonly List<RaycastResult> uiHits = new List<RaycastResult>();

        static bool OverUi(Vector2 pos)
        {
            var es = EventSystem.current;
            if (es == null) return false;
            var data = new PointerEventData(es) { position = pos };
            uiHits.Clear();
            es.RaycastAll(data, uiHits);
            return uiHits.Count > 0;
        }

        // ------------------------------------------------------------ top-down defaults

        Vector2Int TopDownCell(Vector2 screen)
        {
            Vector3 w = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -cam.transform.position.z));
            return new Vector2Int(Mathf.FloorToInt(w.x), Mathf.FloorToInt(-w.y));
        }

        void TopDownPan(Vector2 screenDelta)
        {
            float unitsPerPixel = cam.orthographicSize * 2f / Screen.height;
            cam.transform.position -= new Vector3(screenDelta.x, screenDelta.y, 0) * unitsPerPixel;
            ClampCamera();
        }

        void TopDownZoom(float factor, Vector2 screenPivot)
        {
            Vector3 before = cam.ScreenToWorldPoint(new Vector3(screenPivot.x, screenPivot.y, -cam.transform.position.z));
            cam.orthographicSize = Mathf.Clamp(cam.orthographicSize * factor, minOrtho, maxOrtho);
            Vector3 after = cam.ScreenToWorldPoint(new Vector3(screenPivot.x, screenPivot.y, -cam.transform.position.z));
            cam.transform.position += new Vector3(before.x - after.x, before.y - after.y, 0);
            ClampCamera();
        }

        void ClampCamera()
        {
            if (!cam.orthographic) return;
            var p = cam.transform.position;
            p.x = Mathf.Clamp(p.x, 0, Micropolis.WORLD_W);
            p.y = Mathf.Clamp(p.y, -Micropolis.WORLD_H, 0);
            cam.transform.position = p;
        }
    }
}
