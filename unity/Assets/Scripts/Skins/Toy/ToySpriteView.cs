using System.Collections.Generic;
using ClassicCity.Sim;
using LosCocos.Juguetes;
using UnityEngine;

namespace ClassicCity.Skins.Toy
{
    /// <summary>
    /// The engine's moving sprites (train, helicopter, plane, ship, monster, tornado, explosion, bus) as toys.
    /// Each sprite keeps its own model while it lives; heading comes from its movement, smoothed.
    /// </summary>
    public sealed class ToySpriteView : MonoBehaviour
    {
        Micropolis sim;

        sealed class Live
        {
            public Transform root, spin;
            public Vector3 last;
            public float yaw, age;
            public bool seen;
        }

        readonly Dictionary<SimSprite, Live> live = new Dictionary<SimSprite, Live>();
        readonly List<SimSprite> gone = new List<SimSprite>();

        public void Init(Micropolis sim) => this.sim = sim;

        public void Clear()
        {
            foreach (var l in live.Values) Destroy(l.root.gameObject);
            live.Clear();
        }

        static float Height(int type) => type switch
        {
            Micropolis.SPRITE_AIRPLANE => 2.6f,
            Micropolis.SPRITE_HELICOPTER => 2.0f,
            Micropolis.SPRITE_SHIP => -0.1f,
            Micropolis.SPRITE_EXPLOSION => 0.4f,
            _ => 0.02f,
        };

        void LateUpdate()
        {
            if (sim == null) return;
            foreach (var l in live.Values) l.seen = false;
            for (var s = sim.spriteList; s != null; s = s.next)
            {
                if (s.frame == 0) continue;
                var pos = new Vector3((s.x + s.xOffset + s.width * 0.5f) / 16f, Height(s.type), -(s.y + s.yOffset + s.height * 0.5f) / 16f);
                if (!live.TryGetValue(s, out var l))
                {
                    l = new Live { root = Create(s.type), last = pos };
                    l.spin = l.root.Find("Spin");
                    l.root.localPosition = pos;
                    live[s] = l;
                }
                l.seen = true;
                l.age += Time.deltaTime;
                var delta = pos - l.last;
                delta.y = 0;
                if (delta.sqrMagnitude > 0.0004f)
                {
                    float target = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;
                    l.yaw = Mathf.MoveTowardsAngle(l.yaw, target, 360f * Time.deltaTime);
                    l.last = pos;
                }
                // Glide towards the engine position (sprites jump a few pixels per tick).
                l.root.localPosition = Vector3.Lerp(l.root.localPosition, pos, 1f - Mathf.Exp(-12f * Time.deltaTime));
                l.root.localRotation = Quaternion.Euler(0, l.yaw, 0);
                Animate(s, l);
            }
            gone.Clear();
            foreach (var kv in live) if (!kv.Value.seen) gone.Add(kv.Key);
            foreach (var s in gone) { Destroy(live[s].root.gameObject); live.Remove(s); }
        }

        static void Animate(SimSprite s, Live l)
        {
            switch (s.type)
            {
                case Micropolis.SPRITE_HELICOPTER:
                    if (l.spin != null) l.spin.localRotation = Quaternion.Euler(0, l.age * 900f, 0);
                    break;
                case Micropolis.SPRITE_TORNADO:
                    if (l.spin != null) l.spin.localRotation = Quaternion.Euler(0, l.age * -540f, 0);
                    break;
                case Micropolis.SPRITE_MONSTER:
                    float step = Mathf.Abs(Mathf.Sin(l.age * 6f));
                    l.root.localPosition += new Vector3(0, step * 0.15f, 0);
                    break;
                case Micropolis.SPRITE_EXPLOSION:
                    float k = 0.4f + Mathf.Clamp01(s.frame / 6f) * 1.4f;
                    l.root.localScale = Vector3.one * k;
                    break;
                case Micropolis.SPRITE_SHIP:
                    l.root.localRotation *= Quaternion.Euler(Mathf.Sin(l.age * 2f) * 3f, 0, Mathf.Sin(l.age * 1.3f) * 4f);
                    break;
            }
        }

        Transform Create(int type) => type switch
        {
            Micropolis.SPRITE_TRAIN => ToyKit.Live("Train", transform, Train),
            Micropolis.SPRITE_HELICOPTER => ToyKit.Live("Helicopter", transform, Helicopter),
            Micropolis.SPRITE_AIRPLANE => ToyKit.Live("Plane", transform, (p, t) => { var g = ToyParts.Group("Body", t); g.localScale = Vector3.one * 1.3f; ToyModels.Plane(p, g); }),
            Micropolis.SPRITE_SHIP => ToyKit.Live("Ship", transform, Ship),
            Micropolis.SPRITE_MONSTER => ToyKit.Live("Monster", transform, Monster),
            Micropolis.SPRITE_TORNADO => ToyKit.Live("Tornado", transform, Tornado),
            Micropolis.SPRITE_EXPLOSION => ToyKit.Live("Explosion", transform, Explosion),
            _ => ToyKit.Live("Bus", transform, (p, t) =>
            {
                var g = ToyParts.Group("Bus", t, Vector3.zero, Quaternion.Euler(0, -90, 0));
                g.localScale = Vector3.one * ToyModels.Kit;
                VehicleModel.BuildBus(g, ToyKit.Mat, p.Meshes);
            }),
        };

        static void Train(ToyParts p, Transform t)
        {
            // Engine and two cars along +Z.
            p.Box("Engine", t, "ChaletRed", 0, 0.05f, 0.45f, new Vector3(0.36f, 0.32f, 0.6f), 0.06f);
            p.Box("Cab", t, "ChaletRed", 0, 0.37f, 0.3f, new Vector3(0.34f, 0.18f, 0.28f), 0.05f);
            p.Cylinder("Stack", t, "Ash", new Vector3(0, 0.37f, 0.62f), 0.05f, 0.14f, 8);
            for (int i = 0; i < 2; i++)
            {
                float z = -0.25f - i * 0.62f;
                p.Box("Car", t, i == 0 ? "WallButter" : "WallMint", 0, 0.05f, z, new Vector3(0.34f, 0.34f, 0.56f), 0.06f);
                p.Box("Windows", t, ToyPalette.Window, 0, 0.22f, z, new Vector3(0.36f, 0.08f, 0.46f), 0.02f, false);
            }
        }

        static void Helicopter(ToyParts p, Transform t)
        {
            p.Sphere("Body", t, "ToyBlue", Vector3.zero, 0.25f, new Vector3(0.22f, 0.2f, 0.3f));
            p.Sphere("Glass", t, ToyPalette.Window, new Vector3(0, 0.04f, 0.16f), 0.12f, new Vector3(0.15f, 0.13f, 0.14f), false);
            p.Box("Tail", t, "ToyBlue", 0, -0.02f, -0.42f, new Vector3(0.06f, 0.06f, 0.5f), 0.02f);
            p.Box("TailFin", t, "WallWhite", 0, 0.0f, -0.64f, new Vector3(0.03f, 0.18f, 0.1f), 0.01f);
            var spin = ToyParts.Group("Spin", t, new Vector3(0, 0.24f, 0));
            p.Box("Blade", spin, "Ash", 0, 0, 0, new Vector3(0.9f, 0.02f, 0.06f), 0.01f, false);
            p.Box("Blade", spin, "Ash", 0, 0, 0, new Vector3(0.06f, 0.02f, 0.9f), 0.01f, false);
        }

        static void Ship(ToyParts p, Transform t)
        {
            p.Box("Hull", t, "ContainerRed", 0, 0, 0, new Vector3(0.5f, 0.2f, 1.3f), 0.08f);
            p.Box("Deck", t, "WallWhite", 0, 0.2f, -0.25f, new Vector3(0.36f, 0.22f, 0.45f), 0.05f);
            p.Box("Windows", t, ToyPalette.Window, 0, 0.32f, -0.25f, new Vector3(0.38f, 0.06f, 0.47f), 0.02f, false);
            p.Cylinder("Funnel", t, "Crane", new Vector3(0, 0.42f, -0.3f), 0.07f, 0.22f, 8);
            for (int i = 0; i < 2; i++) p.Box("Container", t, i == 0 ? "ContainerBlue" : "ContainerGreen", 0, 0.2f, 0.2f + i * 0.25f, new Vector3(0.34f, 0.16f, 0.22f), 0.03f);
        }

        /// <summary>A big friendly clay lizard (original design): round body, spikes, tiny arms.</summary>
        static void Monster(ToyParts p, Transform t)
        {
            const string skin = "PickupGreen";
            p.Sphere("Body", t, skin, new Vector3(0, 0.75f, 0), 0.5f, new Vector3(0.55f, 0.75f, 0.5f));
            p.Sphere("Belly", t, "WallButter", new Vector3(0, 0.7f, 0.22f), 0.4f, new Vector3(0.38f, 0.55f, 0.32f));
            p.Sphere("Head", t, skin, new Vector3(0, 1.55f, 0.15f), 0.34f);
            p.Sphere("Snout", t, skin, new Vector3(0, 1.48f, 0.42f), 0.2f, new Vector3(0.22f, 0.16f, 0.22f));
            for (int s = -1; s <= 1; s += 2)
            {
                p.Sphere("Eye", t, "WallWhite", new Vector3(s * 0.13f, 1.7f, 0.4f), 0.08f);
                p.Sphere("Pupil", t, "HairBlack", new Vector3(s * 0.13f, 1.7f, 0.47f), 0.04f);
                p.Sphere("Arm", t, skin, new Vector3(s * 0.45f, 1.0f, 0.25f), 0.1f, new Vector3(0.1f, 0.1f, 0.2f));
                p.Sphere("Leg", t, skin, new Vector3(s * 0.28f, 0.18f, 0.05f), 0.2f, new Vector3(0.2f, 0.2f, 0.26f));
            }
            p.Sphere("Tail", t, skin, new Vector3(0, 0.35f, -0.6f), 0.3f, new Vector3(0.2f, 0.18f, 0.5f));
            for (int i = 0; i < 4; i++)
                p.Part("Spike", t, p.Meshes.Cone(0.09f, 0.22f, 6), "Aromo", new Vector3(0, 1.75f - i * 0.38f, -0.18f - i * 0.12f), Quaternion.Euler(-30f, 0, 0));
        }

        static void Tornado(ToyParts p, Transform t)
        {
            var spin = ToyParts.Group("Spin", t);
            for (int i = 0; i < 5; i++)
            {
                float r = 0.18f + i * 0.13f;
                p.Cylinder("Ring", spin, i % 2 == 0 ? "Smoke" : "Pirca", new Vector3(Mathf.Sin(i) * 0.08f, i * 0.42f, Mathf.Cos(i) * 0.08f), r, 0.4f, 10, i > 1);
            }
        }

        static void Explosion(ToyParts p, Transform t)
        {
            p.Sphere("Core", t, "ToyYellow", Vector3.zero, 0.35f, null, false);
            for (int i = 0; i < 5; i++)
            {
                float a = i * 72f * Mathf.Deg2Rad;
                p.Sphere("Puff", t, i % 2 == 0 ? "Flame" : "Smoke", new Vector3(Mathf.Cos(a) * 0.35f, 0.1f + (i % 2) * 0.15f, Mathf.Sin(a) * 0.35f), 0.22f, null, false);
            }
        }
    }
}
