using System.Collections.Generic;
using UnityEngine;

namespace ClassicCity.Skins.Toy
{
    /// <summary>
    /// The moving extras on the map that do not belong in the combined chunk meshes: flames on burning tiles,
    /// smoke puffs from chimneys and the bobbing "no power" bolt over zones without electricity. Pooled.
    /// </summary>
    public sealed class ToyEffects : MonoBehaviour
    {
        public struct Fx
        {
            public int x, y;
            public TileFx kind;
            public float ox, oz;
            public byte rot;
            /// <summary>Height of the model on the tile, so the "no power" bolt floats above its roof.</summary>
            public float top;
        }

        sealed class Live
        {
            public Transform root;
            public Transform[] parts;
            public Vector3[] baseScale;
            public Fx fx;
            public float phase;
        }

        readonly Dictionary<int, List<Live>> byChunk = new Dictionary<int, List<Live>>();
        readonly Dictionary<TileFx, Stack<Live>> pools = new Dictionary<TileFx, Stack<Live>>();

        public void SetChunk(int chunk, List<Fx> fxs)
        {
            if (byChunk.TryGetValue(chunk, out var old))
                foreach (var l in old) Release(l);
            else byChunk[chunk] = old = new List<Live>();
            old.Clear();
            foreach (var f in fxs) old.Add(Get(f));
        }

        public void Clear()
        {
            foreach (var l in byChunk.Values) foreach (var live in l) Release(live);
            byChunk.Clear();
        }

        void Release(Live l)
        {
            l.root.gameObject.SetActive(false);
            Pool(l.fx.kind).Push(l);
        }

        Stack<Live> Pool(TileFx k)
        {
            if (!pools.TryGetValue(k, out var s)) pools[k] = s = new Stack<Live>();
            return s;
        }

        Live Get(Fx f)
        {
            var pool = Pool(f.kind);
            var l = pool.Count > 0 ? pool.Pop() : Create(f.kind);
            l.fx = f;
            l.phase = Random.value * 10f;
            var centre = new Vector3(f.x + 0.5f + f.ox, 0f, -(f.y + 0.5f) + f.oz);
            var rot = Quaternion.Euler(0, f.rot * 90f, 0);
            switch (f.kind)
            {
                case TileFx.Smoke: centre += rot * new Vector3(0.9f, 2.0f, -0.85f); break;
                case TileFx.BigSmoke: centre += new Vector3(-0.85f, 3.4f, 0.7f); break;
                case TileFx.NoPower: centre += new Vector3(0, NoPowerY(f), 0); break;
            }
            l.root.localPosition = centre;
            l.root.gameObject.SetActive(true);
            return l;
        }

        static float NoPowerY(Fx f) => f.top + 0.9f;

        Live Create(TileFx kind)
        {
            var l = new Live();
            switch (kind)
            {
                case TileFx.Fire:
                    l.root = ToyKit.Live("Fire", transform, (p, t) =>
                    {
                        p.Part("Flame", t, p.Meshes.Cone(0.22f, 0.6f, 8), "Flame", new Vector3(0, 0, 0));
                        p.Part("Flame", t, p.Meshes.Cone(0.14f, 0.45f, 8), "ToyYellow", new Vector3(0.18f, 0, 0.12f));
                        p.Part("Flame", t, p.Meshes.Cone(0.12f, 0.38f, 8), "Flame", new Vector3(-0.17f, 0, -0.1f));
                    });
                    break;
                case TileFx.Smoke:
                case TileFx.BigSmoke:
                    float s = kind == TileFx.BigSmoke ? 1.6f : 1f;
                    l.root = ToyKit.Live("Smoke", transform, (p, t) =>
                    {
                        for (int i = 0; i < 3; i++) p.Sphere("Puff", t, "Smoke", Vector3.zero, 0.14f * s, null, false);
                    });
                    break;
                default:
                    l.root = ToyKit.Live("NoPower", transform, (p, t) =>
                    {
                        // A yellow bolt on a dark disc, big enough to spot from far away.
                        p.Cylinder("Badge", t, "Coal", new Vector3(0, -0.2f, 0), 0.2f, 0.03f, 16, false);
                        p.BoxAt("Bolt", t, "Bolt", new Vector3(0.05f, 0.22f, 0), new Vector3(0.1f, 0.3f, 0.06f), 0.02f, Quaternion.Euler(0, 45, -25f), false);
                        p.BoxAt("Bolt", t, "Bolt", new Vector3(0, 0.08f, 0), new Vector3(0.22f, 0.07f, 0.06f), 0.02f, Quaternion.Euler(0, 45, 0), false);
                        p.BoxAt("Bolt", t, "Bolt", new Vector3(-0.05f, -0.08f, 0), new Vector3(0.1f, 0.3f, 0.06f), 0.02f, Quaternion.Euler(0, 45, -25f), false);
                    });
                    l.root.localScale = Vector3.one * 2.2f;
                    break;
            }
            l.parts = new Transform[l.root.childCount];
            l.baseScale = new Vector3[l.parts.Length];
            for (int i = 0; i < l.parts.Length; i++) { l.parts[i] = l.root.GetChild(i); l.baseScale[i] = l.parts[i].localScale; }
            return l;
        }

        // ------------------------------------------------------------ puffs

        sealed class PuffLive { public Transform root; public float age, size; }
        readonly List<PuffLive> puffs = new List<PuffLive>();
        readonly Stack<PuffLive> puffPool = new Stack<PuffLive>();
        const float PuffTime = 0.6f;

        public void Puff(Vector3 at, float size)
        {
            if (puffs.Count > 40) return;
            var p = puffPool.Count > 0 ? puffPool.Pop() : new PuffLive
            {
                root = ToyKit.Live("Puff", transform, (kit, t) =>
                {
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * 60f * Mathf.Deg2Rad;
                        kit.Sphere("Ball", t, i % 2 == 0 ? "Smoke" : "Sidewalk", new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.5f, 0.22f, null, false);
                    }
                }),
            };
            p.age = 0;
            p.size = size;
            p.root.localPosition = at;
            p.root.localScale = Vector3.zero;
            p.root.gameObject.SetActive(true);
            puffs.Add(p);
        }

        void UpdatePuffs()
        {
            for (int i = puffs.Count - 1; i >= 0; i--)
            {
                var p = puffs[i];
                p.age += Time.deltaTime;
                float u = p.age / PuffTime;
                if (u >= 1f)
                {
                    p.root.gameObject.SetActive(false);
                    puffPool.Push(p);
                    puffs.RemoveAt(i);
                    continue;
                }
                // Out quickly, then shrink away while rising a little.
                float grow = 1f - (1f - u) * (1f - u);
                float k = p.size * grow * (1f - u * u);
                p.root.localScale = new Vector3(k * (0.6f + grow), k, k * (0.6f + grow));
            }
        }

        void Update()
        {
            UpdatePuffs();
            float time = Time.time;
            foreach (var list in byChunk.Values)
                foreach (var l in list)
                {
                    float t = time + l.phase;
                    switch (l.fx.kind)
                    {
                        case TileFx.Fire:
                            for (int i = 0; i < l.parts.Length; i++)
                            {
                                float k = 0.75f + 0.35f * Mathf.Abs(Mathf.Sin(t * (7f + i * 2.3f) + i));
                                l.parts[i].localScale = Vector3.Scale(l.baseScale[i], new Vector3(1f, k, 1f));
                            }
                            break;
                        case TileFx.Smoke:
                        case TileFx.BigSmoke:
                            for (int i = 0; i < l.parts.Length; i++)
                            {
                                float u = Mathf.Repeat(t * 0.35f + i / 3f, 1f);
                                l.parts[i].localPosition = new Vector3(u * 0.4f, u * 1.4f, u * 0.25f);
                                l.parts[i].localScale = l.baseScale[i] * ((0.6f + u * 1.6f) * (1f - u * u * 0.6f));
                            }
                            break;
                        case TileFx.NoPower:
                            l.root.localRotation = Quaternion.Euler(0, t * 60f, 0);
                            var p = l.root.localPosition;
                            l.root.localPosition = new Vector3(p.x, NoPowerY(l.fx) + Mathf.Sin(t * 3f) * 0.15f, p.z);
                            break;
                    }
                }
        }
    }
}
