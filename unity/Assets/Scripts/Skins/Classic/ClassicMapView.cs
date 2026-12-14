using ClassicCity.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace ClassicCity.Skins.Classic
{
    /// <summary>
    /// The original top-down map: one quad per cell textured from the original 16-pixel tile sheet
    /// (Resources/Classic/tiles.png, 16 columns × 60 rows = 960 tiles). Only cells whose tile changed get new UVs.
    /// </summary>
    public sealed class ClassicMapView : MonoBehaviour
    {
        const int W = Micropolis.WORLD_W, H = Micropolis.WORLD_H;
        const int SheetColumns = 16, SheetRows = 60;
        const float InsetPx = 0.25f; // keeps point sampling inside the tile

        Micropolis sim;
        Mesh mesh;
        Vector2[] uvs;
        int[] shown;

        public void Init(Micropolis sim)
        {
            this.sim = sim;
            var mf = gameObject.AddComponent<MeshFilter>();
            var mr = gameObject.AddComponent<MeshRenderer>();
            mr.sharedMaterial = LoadMaterial();
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;

            var verts = new Vector3[W * H * 4];
            var tris = new int[W * H * 6];
            uvs = new Vector2[W * H * 4];
            shown = new int[W * H];
            for (int x = 0; x < W; x++)
            {
                for (int y = 0; y < H; y++)
                {
                    int i = x * H + y, v = i * 4, t = i * 6;
                    verts[v] = new Vector3(x, -y - 1, 0);
                    verts[v + 1] = new Vector3(x, -y, 0);
                    verts[v + 2] = new Vector3(x + 1, -y, 0);
                    verts[v + 3] = new Vector3(x + 1, -y - 1, 0);
                    tris[t] = v; tris[t + 1] = v + 1; tris[t + 2] = v + 2;
                    tris[t + 3] = v; tris[t + 4] = v + 2; tris[t + 5] = v + 3;
                    shown[i] = -1;
                }
            }
            mesh = new Mesh { name = "ClassicMap", indexFormat = IndexFormat.UInt16 };
            mesh.MarkDynamic();
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.bounds = new Bounds(new Vector3(W / 2f, -H / 2f, 0), new Vector3(W, H, 1));
            mf.sharedMesh = mesh;
        }

        static Material LoadMaterial()
        {
            var m = Resources.Load<Material>("Classic/TileMaterial");
            if (m != null) return m;
            // Fallback for an un-setup project: URP unlit with the sheet.
            var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Texture");
            m = new Material(shader);
            var tex = Resources.Load<Texture2D>("Classic/tiles");
            tex.filterMode = FilterMode.Point;
            m.mainTexture = tex;
            return m;
        }

        public void ForceRefresh()
        {
            if (shown == null) return;
            for (int i = 0; i < shown.Length; i++) shown[i] = -1;
        }

        void LateUpdate()
        {
            if (sim == null || sim.map == null) return;
            bool blink = (Time.unscaledTime % 1f) < 0.5f;
            bool dirty = false;
            var map = sim.map;
            for (int x = 0; x < W; x++)
            {
                for (int y = 0; y < H; y++)
                {
                    int value = map[x, y];
                    int tile = value & Micropolis.LOMASK;
                    // Unpowered zones blink a lightning bolt, like the original.
                    if (blink && (value & Micropolis.ZONEBIT) != 0 && (value & Micropolis.PWRBIT) == 0)
                        tile = Micropolis.LIGHTNINGBOLT;
                    int i = x * H + y;
                    if (shown[i] == tile) continue;
                    shown[i] = tile;
                    SetTileUv(i * 4, tile);
                    dirty = true;
                }
            }
            if (dirty) mesh.uv = uvs;
        }

        void SetTileUv(int v, int tile)
        {
            if (tile < 0 || tile >= SheetColumns * SheetRows) tile = 0;
            int col = tile % SheetColumns, row = tile / SheetColumns;
            const float texW = SheetColumns * 16f, texH = SheetRows * 16f;
            float u0 = (col * 16 + InsetPx) / texW, u1 = ((col + 1) * 16 - InsetPx) / texW;
            float vTop = 1f - (row * 16 + InsetPx) / texH, vBottom = 1f - ((row + 1) * 16 - InsetPx) / texH;
            uvs[v] = new Vector2(u0, vBottom);
            uvs[v + 1] = new Vector2(u0, vTop);
            uvs[v + 2] = new Vector2(u1, vTop);
            uvs[v + 3] = new Vector2(u1, vBottom);
        }
    }
}
