using System.Collections.Generic;
using ClassicCity.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace ClassicCity.Skins.Toy
{
    /// <summary>
    /// The city as a clay model: the map is cut into 20x20 chunks; each chunk is one combined mesh per material
    /// (ground quads, shore skirts and stamped <see cref="ToyTemplate"/>s), rebuilt only when one of its tiles
    /// changes look. World: tile (x, y) has its centre at (x + 0.5, 0, -(y + 0.5)).
    /// </summary>
    public sealed class ToyMapView : MonoBehaviour
    {
        const int C = 20;
        const float WaterY = -0.12f, SoilTop = -0.14f, BoardDepth = 0.5f;
        static readonly int CW = Micropolis.WORLD_W / C, CH = Micropolis.WORLD_H / C;

        Micropolis sim;
        Chunk[] chunks;
        int scanCursor;
        ToyEffects effects;

        sealed class Chunk
        {
            public int cx, cy;
            public readonly int[] sig = new int[C * C];
            public bool dirty = true;
            public bool built;
            public readonly List<GameObject> parts = new List<GameObject>();
            public readonly List<Mesh> meshes = new List<Mesh>();
        }

        public void Init(Micropolis sim, ToyEffects effects)
        {
            this.sim = sim;
            this.effects = effects;
            chunks = new Chunk[CW * CH];
            for (int i = 0; i < chunks.Length; i++) chunks[i] = new Chunk { cx = i % CW, cy = i / CW };
            BuildBoard();
            RebuildAll();
        }

        public void RebuildAll()
        {
            if (sim?.map == null) return;
            foreach (var c in chunks) c.built = false; // a whole new city: no puffs
            var sw = System.Diagnostics.Stopwatch.StartNew();
            kindVerts.Clear();
            collectStats = true;
            foreach (var c in chunks) { Scan(c); Rebuild(c); }
            collectStats = false;
            long verts = 0;
            int renderers = 0;
            foreach (var c in chunks) foreach (var m in c.meshes) { verts += m.vertexCount; renderers++; }
            LastStats = $"{verts / 1000}k vértices, {renderers} renderers, armado en {sw.ElapsedMilliseconds} ms";
            var top = new List<KeyValuePair<int, long>>(kindVerts);
            top.Sort((a, b) => b.Value.CompareTo(a.Value));
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < Mathf.Min(8, top.Count); i++) sb.Append($" k{top[i].Key}:{top[i].Value / 1000}k");
            Debug.Log("[ClassicCity] Mapa de juguete: " + LastStats + " |" + sb);
        }

        public static string LastStats { get; private set; } = "";

        void Update()
        {
            if (sim?.map == null) return;
            // Look for changes in a few chunks per frame and rebuild at most two.
            for (int i = 0; i < 6; i++)
            {
                Scan(chunks[scanCursor]);
                scanCursor = (scanCursor + 1) % chunks.Length;
            }
            int rebuilt = 0;
            foreach (var c in chunks)
            {
                if (!c.dirty) continue;
                Rebuild(c);
                if (++rebuilt >= 2) break;
            }
        }

        void Scan(Chunk c)
        {
            var map = sim.map;
            var d = new TileDesc();
            for (int ly = 0; ly < C; ly++)
                for (int lx = 0; lx < C; lx++)
                {
                    ToyTiles.Describe(map, c.cx * C + lx, c.cy * C + ly, ref d);
                    int s = d.Signature();
                    int i = ly * C + lx;
                    if (c.sig[i] == s) continue;
                    c.sig[i] = s;
                    c.dirty = true;
                    // Nothing appears out of nowhere: a building that changes gets a little clay puff.
                    if (c.built && d.m0 != 0 && (d.m0 >> 16) != ToyModels.Trees)
                        effects?.Puff(new Vector3(c.cx * C + lx + 0.5f + d.ox, 0.3f, -(c.cy * C + ly + 0.5f) + d.oz), d.ox > 0 ? 2f : 1.4f);
                }
        }

        // ------------------------------------------------------------ building a chunk

        readonly Dictionary<(Material, bool), List<CombineInstance>> groups = new Dictionary<(Material, bool), List<CombineInstance>>();
        readonly Dictionary<Ground, GroundMesh> ground = new Dictionary<Ground, GroundMesh>();
        readonly List<ToyEffects.Fx> chunkFx = new List<ToyEffects.Fx>();

        sealed class GroundMesh
        {
            public readonly List<Vector3> v = new List<Vector3>();
            public readonly List<Vector3> n = new List<Vector3>();
            public readonly List<int> i = new List<int>();

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
            {
                int k = v.Count;
                v.Add(a); v.Add(b); v.Add(c); v.Add(d);
                for (int j = 0; j < 4; j++) n.Add(normal);
                i.Add(k); i.Add(k + 1); i.Add(k + 2); i.Add(k); i.Add(k + 2); i.Add(k + 3);
            }

            /// <summary>A flat-shaded triangle facing up, whatever order its corners come in.</summary>
            public void Tri(Vector3 a, Vector3 b, Vector3 c)
            {
                var normal = Vector3.Cross(b - a, c - a);
                if (normal.y < 0) { var t = b; b = c; c = t; normal = -normal; }
                normal.Normalize();
                int k = v.Count;
                v.Add(a); v.Add(b); v.Add(c);
                n.Add(normal); n.Add(normal); n.Add(normal);
                i.Add(k); i.Add(k + 1); i.Add(k + 2);
            }

            public void Clear() { v.Clear(); n.Clear(); i.Clear(); }
        }

        static string GroundKey(Ground g) => g switch
        {
            Ground.Water => "Water",
            Ground.Soil => "Soil",
            Ground.Road => "Asphalt",
            Ground.Ripio => "Ripio",
            Ground.Plaza => "Plaza",
            Ground.Stone => "Concrete",
            Ground.Lawn => "ParkLawn",
            Ground.Sand => "Sand",
            _ => "Grass",
        };

        GroundMesh G(Ground g)
        {
            if (!ground.TryGetValue(g, out var m)) ground[g] = m = new GroundMesh();
            return m;
        }

        void Rebuild(Chunk c)
        {
            c.dirty = false;
            c.built = true;
            foreach (var l in groups.Values) l.Clear();
            foreach (var g in ground.Values) g.Clear();
            chunkFx.Clear();

            var map = sim.map;
            var d = new TileDesc();
            for (int ly = 0; ly < C; ly++)
                for (int lx = 0; lx < C; lx++)
                {
                    int x = c.cx * C + lx, y = c.cy * C + ly;
                    ToyTiles.Describe(map, x, y, ref d);
                    float x0 = x, x1 = x + 1, z0 = -y, z1 = -(y + 1);
                    float gy = d.ground == Ground.Water ? WaterY : 0f;
                    if (d.coast != 0 && ToyTiles.Natural(d))
                    {
                        // Coast on bare ground: water everywhere, and a rounded beach rising out of it.
                        G(Ground.Water).Quad(new Vector3(x0, WaterY, z1), new Vector3(x0, WaterY, z0), new Vector3(x1, WaterY, z0), new Vector3(x1, WaterY, z1), Vector3.up);
                        Shore(map, x, y);
                    }
                    else
                    {
                        G(d.ground).Quad(new Vector3(x0, gy, z1), new Vector3(x0, gy, z0), new Vector3(x1, gy, z0), new Vector3(x1, gy, z1), Vector3.up);
                        if (d.waterEdges != 0) Skirts(G(Ground.Ripio), d.waterEdges, x0, x1, z0, z1, 0f, WaterY);
                        if (d.coast != 0 && d.ground != Ground.Water) BuiltShoreSides(map, x, y, x0, x1, z0, z1);
                    }
                    int border = (y == 0 ? 1 : 0) | (x == Micropolis.WORLD_W - 1 ? 2 : 0) | (y == Micropolis.WORLD_H - 1 ? 4 : 0) | (x == 0 ? 8 : 0);
                    if (border != 0) Skirts(G(Ground.Soil), border, x0, x1, z0, z1, gy, SoilTop);

                    var centre = new Vector3(x + 0.5f, 0f, -(y + 0.5f));
                    if (d.m0 != 0)
                        Stamp(ToyModels.Get(d.m0), Matrix4x4.TRS(centre + new Vector3(d.ox, 0, d.oz), Quaternion.Euler(0, d.rot0 * 90f, 0), Vector3.one), d.m0);
                    if (d.m1 != 0) Stamp(ToyModels.Get(d.m1), Matrix4x4.Translate(centre), d.m1);
                    if (d.m2 != 0) Stamp(ToyModels.Get(d.m2), Matrix4x4.Translate(centre), d.m2);
                    if (d.fx != TileFx.None) chunkFx.Add(new ToyEffects.Fx { x = x, y = y, kind = d.fx, ox = d.ox, oz = d.oz, rot = d.rot0, top = d.m0 != 0 ? ToyModels.Top(d.m0) : 0f });
                }

            foreach (var kv in ground)
            {
                if (kv.Value.v.Count == 0) continue;
                var m = new Mesh { indexFormat = IndexFormat.UInt32 };
                m.SetVertices(kv.Value.v);
                m.SetNormals(kv.Value.n);
                m.SetTriangles(kv.Value.i, 0);
                c.meshes.Add(m); // temporary: freed after combining
                List(ToyKit.Mat(GroundKey(kv.Key)), false).Add(new CombineInstance { mesh = m, transform = Matrix4x4.identity });
            }

            // Replace the chunk's renderers.
            foreach (var go in c.parts) Destroy(go);
            c.parts.Clear();
            var temps = new List<Mesh>(c.meshes);
            c.meshes.Clear();
            foreach (var kv in groups)
            {
                if (kv.Value.Count == 0) continue;
                var mesh = new Mesh { indexFormat = IndexFormat.UInt32, name = "Chunk" };
                mesh.CombineMeshes(kv.Value.ToArray(), true, true, false);
                mesh.RecalculateBounds();
                var go = new GameObject(kv.Key.Item1.name);
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = kv.Key.Item1;
                mr.shadowCastingMode = kv.Key.Item2 ? ShadowCastingMode.On : ShadowCastingMode.Off;
                mr.receiveShadows = true;
                c.parts.Add(go);
                c.meshes.Add(mesh);
            }
            foreach (var m in temps) Destroy(m);
            effects?.SetChunk(c.cx + c.cy * CW, chunkFx);
        }

        List<CombineInstance> List(Material m, bool shadows)
        {
            if (!groups.TryGetValue((m, shadows), out var l)) groups[(m, shadows)] = l = new List<CombineInstance>();
            return l;
        }

        bool collectStats;
        readonly Dictionary<int, long> kindVerts = new Dictionary<int, long>();

        void Stamp(ToyTemplate t, Matrix4x4 at, int id = 0)
        {
            if (collectStats)
            {
                long n = 0;
                foreach (var p in t.parts) n += p.mesh.vertexCount;
                kindVerts.TryGetValue(id >> 16, out long sum);
                kindVerts[id >> 16] = sum + n;
            }
            foreach (var p in t.parts)
                List(p.material, p.castShadows).Add(new CombineInstance { mesh = p.mesh, transform = at * p.matrix });
        }

        // ------------------------------------------------------------ rounded coast

        const int ShoreSteps = 5;
        const float BeachTop = 0.64f, GrassFrom = 0.7f, ShoreLine = 0.44f;
        readonly float[] shoreS = new float[(ShoreSteps + 1) * (ShoreSteps + 1)];
        readonly Vector3[] shoreP = new Vector3[(ShoreSteps + 1) * (ShoreSteps + 1)];
        readonly List<Vector3> above = new List<Vector3>(), below = new List<Vector3>();

        /// <summary>
        /// How much "land" there is at a point: tile centres are 1 (land) or 0 (water), smoothly blended between
        /// them. The coast is where it crosses <see cref="ShoreLine"/> (a bit under one half, so the beach
        /// reaches a little into the water and the trees near a corner stay dry); corners and staircases come
        /// out rounded.
        /// </summary>
        static float Landness(ushort[,] map, float fx, float fy)
        {
            // Quadratic B-spline over tile centres: a straight shore stays on the tile edge (one half there),
            // while steps and corners are smoothed over three tiles.
            float gx = fx - 0.5f, gy = fy - 0.5f;
            int i0 = Mathf.RoundToInt(gx), j0 = Mathf.RoundToInt(gy);
            float sum = 0f;
            for (int dj = -1; dj <= 1; dj++)
            {
                float wy = B2(gy - (j0 + dj));
                if (wy <= 0f) continue;
                for (int di = -1; di <= 1; di++)
                {
                    float wx = B2(gx - (i0 + di));
                    if (wx > 0f) sum += wx * wy * ToyTiles.LandAt(map, i0 + di, j0 + dj);
                }
            }
            return sum;
        }

        static float B2(float d)
        {
            d = Mathf.Abs(d);
            if (d < 0.5f) return 0.75f - d * d;
            if (d < 1.5f) { float e = 1.5f - d; return 0.5f * e * e; }
            return 0f;
        }

        /// <summary>Flat land, then a sandy slope down into the water.</summary>
        static float ShoreHeight(float s)
        {
            if (s >= BeachTop) return 0f;
            if (s >= ShoreLine) return Mathf.Lerp(WaterY, 0f, (s - ShoreLine) / (BeachTop - ShoreLine));
            return WaterY - (ShoreLine - s) * 0.12f;
        }

        void Shore(ushort[,] map, int x, int y)
        {
            const int N = ShoreSteps, R = ShoreSteps + 1;
            for (int j = 0; j <= N; j++)
                for (int i = 0; i <= N; i++)
                {
                    float fx = x + (float)i / N, fy = y + (float)j / N;
                    float s = Landness(map, fx, fy);
                    shoreS[j * R + i] = s;
                    shoreP[j * R + i] = new Vector3(fx, ShoreHeight(s), -fy);
                }
            for (int j = 0; j < N; j++)
                for (int i = 0; i < N; i++)
                {
                    int a = j * R + i, b = a + 1, c = a + R + 1, d = a + R;
                    ShoreTri(a, b, c);
                    ShoreTri(a, c, d);
                }
        }

        /// <summary>One triangle of beach: grass above the line, sand below it; nothing if all of it is under water.</summary>
        void ShoreTri(int ia, int ib, int ic)
        {
            float sa = shoreS[ia], sb = shoreS[ib], sc = shoreS[ic];
            const float under = ShoreLine - 0.04f;
            if (sa < under && sb < under && sc < under) return;
            above.Clear(); below.Clear();
            Clip(ia, ib); Clip(ib, ic); Clip(ic, ia);
            Fan(G(Ground.Grass), above);
            Fan(G(Ground.Sand), below);
        }

        void Clip(int i, int j)
        {
            float si = shoreS[i], sj = shoreS[j];
            Vector3 pi = shoreP[i], pj = shoreP[j];
            (si >= GrassFrom ? above : below).Add(pi);
            if ((si >= GrassFrom) != (sj >= GrassFrom))
            {
                var q = Vector3.Lerp(pi, pj, (GrassFrom - si) / (sj - si));
                above.Add(q);
                below.Add(q);
            }
        }

        static void Fan(GroundMesh g, List<Vector3> poly)
        {
            for (int k = 1; k + 1 < poly.Count; k++) g.Tri(poly[0], poly[k], poly[k + 1]);
        }

        /// <summary>
        /// A road or building on the coast stays on its square: where its bare neighbour's beach slopes down
        /// beside it, a little wall of earth closes the gap.
        /// </summary>
        void BuiltShoreSides(ushort[,] map, int x, int y, float x0, float x1, float z0, float z1)
        {
            int edges = 0;
            if (BeachAt(map, x, y - 1)) edges |= 1;
            if (BeachAt(map, x + 1, y)) edges |= 2;
            if (BeachAt(map, x, y + 1)) edges |= 4;
            if (BeachAt(map, x - 1, y)) edges |= 8;
            if (edges != 0) Skirts(G(Ground.Sand), edges, x0, x1, z0, z1, 0f, WaterY);
        }

        static bool BeachAt(ushort[,] map, int x, int y)
        {
            if (x < 0 || y < 0 || x >= Micropolis.WORLD_W || y >= Micropolis.WORLD_H) return false;
            var n = new TileDesc();
            ToyTiles.Describe(map, x, y, ref n);
            return n.ground != Ground.Water && n.coast != 0 && ToyTiles.Natural(n);
        }

        static void Skirts(GroundMesh g, int edges, float x0, float x1, float z0, float z1, float top, float bottom)
        {
            if ((edges & 1) != 0) g.Quad(new Vector3(x0, bottom, z0), new Vector3(x1, bottom, z0), new Vector3(x1, top, z0), new Vector3(x0, top, z0), Vector3.forward);
            if ((edges & 4) != 0) g.Quad(new Vector3(x1, bottom, z1), new Vector3(x0, bottom, z1), new Vector3(x0, top, z1), new Vector3(x1, top, z1), Vector3.back);
            if ((edges & 2) != 0) g.Quad(new Vector3(x1, bottom, z0), new Vector3(x1, bottom, z1), new Vector3(x1, top, z1), new Vector3(x1, top, z0), Vector3.right);
            if ((edges & 8) != 0) g.Quad(new Vector3(x0, bottom, z1), new Vector3(x0, bottom, z0), new Vector3(x0, top, z0), new Vector3(x0, top, z1), Vector3.left);
        }

        /// <summary>The wooden board the model city sits on, with its sides showing.</summary>
        void BuildBoard()
        {
            // Soil under the whole map (its top hides below the water), on a wooden board a bit larger.
            float w = Micropolis.WORLD_W, h = Micropolis.WORLD_H, pad = 0.8f;
            ToyKit.Live("Board", transform, (p, t) =>
            {
                p.Box("Soil", t, "Soil", w * 0.5f, -BoardDepth, -h * 0.5f, new Vector3(w, BoardDepth + SoilTop, h), 0.02f, false);
                p.Box("Board", t, "Wood", w * 0.5f, -BoardDepth - 0.35f, -h * 0.5f, new Vector3(w + pad * 2, 0.35f, h + pad * 2), 0.2f, false);
            });
        }

        void OnDestroy()
        {
            if (chunks == null) return;
            foreach (var c in chunks) foreach (var m in c.meshes) Destroy(m);
        }
    }
}
