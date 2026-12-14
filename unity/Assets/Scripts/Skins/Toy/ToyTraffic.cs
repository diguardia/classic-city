using System.Collections.Generic;
using ClassicCity.Game;
using ClassicCity.Sim;
using UnityEngine;
using UnityEngine.Rendering;
using static ClassicCity.Sim.Micropolis;

namespace ClassicCity.Skins.Toy
{
    /// <summary>
    /// Little cars driving on the right and neighbours walking on the sidewalks. How many there are follows
    /// the engine's traffic and population density maps, and they spawn where those are highest; then each one
    /// wanders the road network on its own. Pure decoration: the simulation never sees them.
    /// All of them go into one mesh rebuilt every frame (a handful of boxes each), so hundreds cost one draw
    /// call per color and need no instancing shader variants on the phone.
    /// </summary>
    public sealed class ToyTraffic : MonoBehaviour
    {
        const int MaxCars = 220, MaxWalkers = 160;
        const float TrafficPerCar = 130f, PopulationPerWalker = 200f;
        const float CarLane = 0.17f, WalkLane = 0.42f;
        const float BridgeY = 0.1f, SidewalkY = 0.05f;

        // Directions: 0 N, 1 E, 2 S, 3 W (mask bits 1, 2, 4, 8), in world space (map north = +z).
        static readonly Vector3[] Dir = { new Vector3(0, 0, 1), new Vector3(1, 0, 0), new Vector3(0, 0, -1), new Vector3(-1, 0, 0) };
        static readonly int[] DX = { 0, 1, 0, -1 }, DY = { -1, 0, 1, 0 };

        sealed class Shape
        {
            public Vector3[] v, n;
            public readonly List<(int slot, int[] tris)> parts = new List<(int, int[])>();
        }

        sealed class Agent
        {
            public int x, y, from, to;
            public float s, speed, lane, phase;
            public bool walker;
            public Shape shape;
        }

        SimHost host;
        Micropolis sim;
        readonly List<Agent> agents = new List<Agent>();
        readonly List<Material> mats = new List<Material>();
        readonly Dictionary<Material, int> slotOf = new Dictionary<Material, int>();
        Shape[] carShapes, walkerShapes;

        Mesh mesh;
        MeshRenderer mr;
        bool topologyDirty = true;
        readonly List<Vector3> verts = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        List<int>[] slotTris;

        float nextCensus;
        int targetCars, targetWalkers;
        readonly List<int> carTiles = new List<int>(), walkTiles = new List<int>();
        readonly List<float> carWeights = new List<float>(), walkWeights = new List<float>();
        float carWeightSum, walkWeightSum;
        System.Random rng = new System.Random(12345);

        System.Func<Vector3> focus;
        System.Func<float> viewRadius;
        float cx, cy, radius = 1000f;

        /// <summary><paramref name="focus"/>: the world point the camera looks at; <paramref name="viewRadius"/>:
        /// about how many tiles around it are on screen. Cars and walkers live only there.</summary>
        public void Init(SimHost host, System.Func<Vector3> focus, System.Func<float> viewRadius)
        {
            this.host = host;
            this.focus = focus;
            this.viewRadius = viewRadius;
            sim = host.Sim;
            carShapes = new Shape[ToyModels.CarColors.Length];
            for (int i = 0; i < carShapes.Length; i++)
            {
                string c = ToyModels.CarColors[i];
                carShapes[i] = Flatten(ToyKit.Bake((p, t) => ToyModels.MovingCar(p, t, c)));
            }
            walkerShapes = new Shape[ToyModels.ShirtColors.Length];
            for (int i = 0; i < walkerShapes.Length; i++)
            {
                string c = ToyModels.ShirtColors[i];
                walkerShapes[i] = Flatten(ToyKit.Bake((p, t) => ToyModels.Walker(p, t, c)));
            }
            slotTris = new List<int>[mats.Count];
            for (int i = 0; i < slotTris.Length; i++) slotTris[i] = new List<int>();

            mesh = new Mesh { name = "ToyTraffic", indexFormat = IndexFormat.UInt32 };
            mesh.MarkDynamic();
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            mr = gameObject.AddComponent<MeshRenderer>();
            mr.sharedMaterials = mats.ToArray();
            mr.shadowCastingMode = ShadowCastingMode.On;
            mr.receiveShadows = true;

            host.CityReset += Clear;
        }

        void OnDestroy()
        {
            if (host != null) host.CityReset -= Clear;
            if (mesh != null) Destroy(mesh);
        }

        public void Clear()
        {
            agents.Clear();
            topologyDirty = true;
            nextCensus = 0;
        }

        Shape Flatten(ToyTemplate t)
        {
            var shape = new Shape();
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            foreach (var part in t.parts)
            {
                if (!slotOf.TryGetValue(part.material, out int slot))
                {
                    slot = mats.Count;
                    mats.Add(part.material);
                    slotOf[part.material] = slot;
                }
                int baseIndex = v.Count;
                var pv = part.mesh.vertices;
                var pn = part.mesh.normals;
                for (int i = 0; i < pv.Length; i++)
                {
                    v.Add(part.matrix.MultiplyPoint3x4(pv[i]));
                    n.Add(part.matrix.MultiplyVector(pn.Length > i ? pn[i] : Vector3.up).normalized);
                }
                var pt = part.mesh.triangles;
                var tris = new int[pt.Length];
                for (int i = 0; i < pt.Length; i++) tris[i] = pt[i] + baseIndex;
                shape.parts.Add((slot, tris));
            }
            shape.v = v.ToArray();
            shape.n = n.ToArray();
            return shape;
        }

        // ------------------------------------------------------------ road network

        static bool Road(Micropolis sim, int x, int y) =>
            x >= 0 && y >= 0 && x < WORLD_W && y < WORLD_H && ToyTiles.IsRoad(sim.map[x, y] & LOMASK);

        static bool Walkable(Micropolis sim, int x, int y) =>
            Road(sim, x, y) && !ToyTiles.IsBridge(sim.map[x, y] & LOMASK);

        int Exits(int x, int y, bool walker)
        {
            int mask = 0;
            for (int d = 0; d < 4; d++)
            {
                int nx = x + DX[d], ny = y + DY[d];
                if (walker ? Walkable(sim, nx, ny) : Road(sim, nx, ny)) mask |= 1 << d;
            }
            return mask;
        }

        int PickExit(int mask, int avoid)
        {
            int count = 0;
            for (int d = 0; d < 4; d++) if (d != avoid && (mask & (1 << d)) != 0) count++;
            if (count == 0) return avoid; // dead end: turn around
            int k = rng.Next(count);
            for (int d = 0; d < 4; d++)
                if (d != avoid && (mask & (1 << d)) != 0 && k-- == 0) return d;
            return avoid;
        }

        // ------------------------------------------------------------ how many, and where

        void Census()
        {
            nextCensus = Time.unscaledTime + 1f;
            carTiles.Clear(); carWeights.Clear(); walkTiles.Clear(); walkWeights.Clear();
            carWeightSum = walkWeightSum = 0;
            float traffic = 0, people = 0;
            var f = focus();
            cx = f.x;
            cy = -f.z;
            radius = viewRadius();
            int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - radius)), x1 = Mathf.Min(WORLD_W - 1, Mathf.CeilToInt(cx + radius));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - radius)), y1 = Mathf.Min(WORLD_H - 1, Mathf.CeilToInt(cy + radius));
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    if (!Road(sim, x, y)) continue;
                    float t = sim.trafficDensityMap.worldGet(x, y);
                    if (t > 0)
                    {
                        traffic += t;
                        carWeightSum += t;
                        carTiles.Add(y * WORLD_W + x);
                        carWeights.Add(carWeightSum);
                    }
                    if (ToyTiles.IsBridge(sim.map[x, y] & LOMASK)) continue;
                    float p = sim.populationDensityMap.worldGet(x, y);
                    if (p > 0)
                    {
                        people += p;
                        walkWeightSum += p;
                        walkTiles.Add(y * WORLD_W + x);
                        walkWeights.Add(walkWeightSum);
                    }
                }
            targetCars = Mathf.Min(MaxCars, Mathf.RoundToInt(traffic / TrafficPerCar));
            targetWalkers = Mathf.Min(MaxWalkers, Mathf.RoundToInt(people / PopulationPerWalker));

            int cars = 0, walkers = 0;
            foreach (var a in agents) if (a.walker) walkers++; else cars++;
            // Grow a few at a time so they trickle in rather than pop up all at once.
            int carGap = targetCars - cars, walkGap = targetWalkers - walkers;
            for (int i = 0; i < Mathf.Min(carGap, Mathf.Max(12, carGap / 3)); i++) Spawn(false);
            for (int i = 0; i < Mathf.Min(walkGap, Mathf.Max(10, walkGap / 3)); i++) Spawn(true);
        }

        void Spawn(bool walker)
        {
            var tiles = walker ? walkTiles : carTiles;
            var weights = walker ? walkWeights : carWeights;
            float sum = walker ? walkWeightSum : carWeightSum;
            if (tiles.Count == 0) return;
            float r = (float)rng.NextDouble() * sum;
            int lo = 0, hi = weights.Count - 1;
            while (lo < hi) { int mid = (lo + hi) / 2; if (weights[mid] < r) lo = mid + 1; else hi = mid; }
            int x = tiles[lo] % WORLD_W, y = tiles[lo] / WORLD_W;
            int mask = Exits(x, y, walker);
            if (mask == 0) return;
            int from = PickExit(mask, -1);
            var a = new Agent
            {
                x = x, y = y, from = from, to = PickExit(mask, from),
                s = (float)rng.NextDouble(),
                walker = walker,
                speed = walker ? 0.3f + (float)rng.NextDouble() * 0.15f : 1.1f + (float)rng.NextDouble() * 0.5f,
                lane = walker ? WalkLane : CarLane,
                phase = (float)rng.NextDouble() * 10f,
                shape = walker ? walkerShapes[rng.Next(walkerShapes.Length)] : carShapes[rng.Next(carShapes.Length)],
            };
            agents.Add(a);
            topologyDirty = true;
        }

        // ------------------------------------------------------------ moving

        void Update()
        {
            if (sim == null) return;
            if (Time.unscaledTime >= nextCensus) Census();

            float dt = host.SpeedIndex == 0 ? 0f : Mathf.Min(Time.deltaTime, 0.1f);
            int cars = 0, walkers = 0;
            foreach (var a in agents) if (a.walker) walkers++; else cars++;

            for (int i = agents.Count - 1; i >= 0; i--)
            {
                var a = agents[i];
                if (!Road(sim, a.x, a.y)) { Remove(i); continue; } // bulldozed under it
                // Off screen after a pan or zoom: gone, the census brings new ones where the camera is.
                if (Mathf.Abs(a.x + 0.5f - cx) > radius * 1.25f + 2f || Mathf.Abs(a.y + 0.5f - cy) > radius * 1.25f + 2f)
                {
                    Remove(i);
                    if (a.walker) walkers--; else cars--;
                    continue;
                }
                a.s += a.speed * dt;
                a.phase += dt * 9f;
                if (a.s < 1f) continue;

                // Into the next tile.
                int over = a.walker ? walkers - targetWalkers : cars - targetCars;
                if (over > 0 && rng.NextDouble() < 0.35)
                {
                    Remove(i);
                    if (a.walker) walkers--; else cars--;
                    continue;
                }
                int nx = a.x + DX[a.to], ny = a.y + DY[a.to];
                bool ok = a.walker ? Walkable(sim, nx, ny) : Road(sim, nx, ny);
                if (ok)
                {
                    a.x = nx;
                    a.y = ny;
                    a.from = (a.to + 2) & 3;
                }
                else
                {
                    a.from = a.to; // the road ended: come back
                }
                int mask = Exits(a.x, a.y, a.walker);
                // Walkers sometimes turn back on their own; cars only at dead ends.
                a.to = a.walker && rng.NextDouble() < 0.06 ? a.from : PickExit(mask, a.from);
                a.s -= 1f;
            }

            WriteMesh();
        }

        void Remove(int i)
        {
            int last = agents.Count - 1;
            agents[i] = agents[last];
            agents.RemoveAt(last);
            topologyDirty = true;
        }

        void Pose(Agent a, out Vector3 pos, out Vector3 heading)
        {
            var center = new Vector3(a.x + 0.5f, 0, -(a.y + 0.5f));
            Vector3 inDir = -Dir[a.from], outDir = Dir[a.to];
            Vector3 rightIn = new Vector3(inDir.z, 0, -inDir.x), rightOut = new Vector3(outDir.z, 0, -outDir.x);
            Vector3 p0 = center + Dir[a.from] * 0.5f + rightIn * a.lane;
            Vector3 p2 = center + Dir[a.to] * 0.5f + rightOut * a.lane;
            Vector3 p1 = a.from == a.to ? center : center + (rightIn + rightOut) * a.lane;
            float t = Mathf.Clamp01(a.s), u = 1f - t;
            pos = u * u * p0 + 2f * u * t * p1 + t * t * p2;
            heading = 2f * u * (p1 - p0) + 2f * t * (p2 - p1);
            if (heading.sqrMagnitude < 1e-6f) heading = outDir;
            heading.y = 0;
            heading.Normalize();

            int tile = sim.map[a.x, a.y] & LOMASK;
            if (ToyTiles.IsBridge(tile)) pos.y = BridgeY;
            else if (a.walker) pos.y = SidewalkY + Mathf.Abs(Mathf.Sin(a.phase)) * 0.015f;
        }

        void WriteMesh()
        {
            if (topologyDirty)
            {
                foreach (var l in slotTris) l.Clear();
                int baseIndex = 0;
                foreach (var a in agents)
                {
                    foreach (var (slot, tris) in a.shape.parts)
                    {
                        var dst = slotTris[slot];
                        for (int k = 0; k < tris.Length; k++) dst.Add(tris[k] + baseIndex);
                    }
                    baseIndex += a.shape.v.Length;
                }
            }

            verts.Clear();
            normals.Clear();
            foreach (var a in agents)
            {
                Pose(a, out var pos, out var h);
                var sv = a.shape.v;
                var sn = a.shape.n;
                for (int k = 0; k < sv.Length; k++)
                {
                    var v = sv[k];
                    verts.Add(new Vector3(pos.x + v.x * h.x - v.z * h.z, pos.y + v.y, pos.z + v.x * h.z + v.z * h.x));
                    var n = sn[k];
                    normals.Add(new Vector3(n.x * h.x - n.z * h.z, n.y, n.x * h.z + n.z * h.x));
                }
            }

            if (topologyDirty)
            {
                mesh.Clear();
                mesh.SetVertices(verts);
                mesh.SetNormals(normals);
                mesh.subMeshCount = slotTris.Length;
                for (int s = 0; s < slotTris.Length; s++) mesh.SetTriangles(slotTris[s], s, false);
                topologyDirty = false;
            }
            else
            {
                mesh.SetVertices(verts);
                mesh.SetNormals(normals);
            }
            mesh.bounds = new Bounds(new Vector3(WORLD_W / 2f, 1f, -WORLD_H / 2f), new Vector3(WORLD_W + 2, 4f, WORLD_H + 2));
        }
    }
}
