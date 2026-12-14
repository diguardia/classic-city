using ClassicCity.Game;
using ClassicCity.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace ClassicCity.Skins
{
    /// <summary>
    /// Shows <see cref="SimHost.Overlay"/> as a see-through image over the map, refreshed every second while
    /// it is on. The skin says where the map's corners are in its world (tile (0,0) top-left corner, plus one
    /// tile step along x and along y), so the same view works flat (classic) and isometric (toy).
    /// </summary>
    public sealed class OverlayView : MonoBehaviour
    {
        SimHost host;
        Texture2D tex;
        Color32[] px;
        MeshRenderer mr;
        float nextRefresh;
        const float RefreshSeconds = 1f;

        public static OverlayView Create(Transform parent, SimHost host, Vector3 origin, Vector3 stepX, Vector3 stepY, int sortingOrder = 0)
        {
            var go = new GameObject("Overlay");
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<OverlayView>();
            v.Init(host, origin, stepX, stepY, sortingOrder);
            return v;
        }

        void Init(SimHost host, Vector3 origin, Vector3 stepX, Vector3 stepY, int sortingOrder)
        {
            this.host = host;
            const int W = Micropolis.WORLD_W, H = Micropolis.WORLD_H;
            tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            px = new Color32[W * H];

            // Texture row 0 is the bottom of the map (tile row H-1).
            var mesh = new Mesh { name = "OverlayQuad" };
            Vector3 bottomLeft = origin + stepY * H;
            mesh.vertices = new[]
            {
                bottomLeft, bottomLeft + stepX * W, origin + stepX * W, origin,
            };
            mesh.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2, 0, 1, 2, 0, 2, 3 }; // both faces: no culling surprises
            mesh.RecalculateBounds();
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;

            mr = gameObject.AddComponent<MeshRenderer>();
            var baseMat = Resources.Load<Material>("Toy/Preview"); // URP Unlit, transparent
            var mat = baseMat != null ? new Material(baseMat) : new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            mat.SetTexture("_BaseMap", tex);
            mat.mainTexture = tex;
            mat.SetColor("_BaseColor", Color.white);
            mat.color = Color.white;
            mat.renderQueue = (int)RenderQueue.Transparent + 50;
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.sortingOrder = sortingOrder;

            host.OverlayChanged += OnOverlay;
            OnOverlay(host.Overlay);
        }

        void OnDestroy()
        {
            if (host != null) host.OverlayChanged -= OnOverlay;
            if (tex != null) Destroy(tex);
        }

        void OnOverlay(OverlayKind kind)
        {
            gameObject.SetActive(kind != OverlayKind.None);
            nextRefresh = 0;
            if (kind != OverlayKind.None) Refresh();
        }

        void Update()
        {
            if (Time.unscaledTime >= nextRefresh) Refresh();
        }

        void Refresh()
        {
            nextRefresh = Time.unscaledTime + RefreshSeconds;
            if (host.Overlay == OverlayKind.None) return;
            MapOverlays.Fill(host.Sim, host.Overlay, px);
            tex.SetPixels32(px);
            tex.Apply(false);
        }
    }
}
