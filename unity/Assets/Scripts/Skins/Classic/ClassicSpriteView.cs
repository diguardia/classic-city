using System.Collections.Generic;
using ClassicCity.Sim;
using UnityEngine;

namespace ClassicCity.Skins.Classic
{
    /// <summary>
    /// Trains, helicopters, planes, ships, monster, tornado, explosions and buses with the original images
    /// (Resources/Classic/Sprites/sprite_{type}_{frame-1}.png). Engine sprite coordinates are in pixels, 16 per cell.
    /// </summary>
    public sealed class ClassicSpriteView : MonoBehaviour
    {
        Micropolis sim;
        readonly List<SpriteRenderer> pool = new List<SpriteRenderer>();
        readonly Dictionary<int, Sprite> cache = new Dictionary<int, Sprite>();

        public void Init(Micropolis sim) => this.sim = sim;

        Sprite Get(int type, int frame)
        {
            int key = type * 100 + frame;
            if (cache.TryGetValue(key, out var s)) return s;
            var tex = Resources.Load<Texture2D>($"Classic/Sprites/sprite_{type}_{frame - 1}");
            if (tex != null)
            {
                tex.filterMode = FilterMode.Point;
                s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0, 1), 16f);
            }
            cache[key] = s;
            return s;
        }

        void LateUpdate()
        {
            if (sim == null) return;
            int used = 0;
            for (var s = sim.spriteList; s != null; s = s.next)
            {
                if (s.frame == 0) continue;
                var sprite = Get(s.type, s.frame);
                if (sprite == null) continue;
                if (used == pool.Count)
                {
                    var go = new GameObject("Sprite");
                    go.transform.SetParent(transform, false);
                    var r = go.AddComponent<SpriteRenderer>();
                    r.sortingOrder = 10;
                    pool.Add(r);
                }
                var sr = pool[used++];
                sr.enabled = true;
                sr.sprite = sprite;
                sr.transform.localPosition = new Vector3((s.x + s.xOffset) / 16f, -(s.y + s.yOffset) / 16f, -0.1f);
            }
            for (int i = used; i < pool.Count; i++) pool[i].enabled = false;
        }
    }
}
