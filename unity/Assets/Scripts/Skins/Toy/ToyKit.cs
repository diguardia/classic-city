using System;
using System.Collections.Generic;
using LosCocos.Juguetes;
using UnityEngine;
using UnityEngine.Rendering;

namespace ClassicCity.Skins.Toy
{
    /// <summary>
    /// A model built once with kit pieces and kept as a flat list of (mesh, material, matrix), so the map can stamp
    /// thousands of copies into combined chunk meshes without keeping a GameObject per piece.
    /// </summary>
    public sealed class ToyTemplate
    {
        public struct Part
        {
            public Mesh mesh;
            public Material material;
            public Matrix4x4 matrix;
            public bool castShadows;
        }

        public readonly List<Part> parts = new List<Part>();
    }

    /// <summary>Shared kit state for the house skin: one mesh library, palette materials and template baking.</summary>
    public static class ToyKit
    {
        static MeshLibrary meshes;
        static readonly Dictionary<string, Material> extra = new Dictionary<string, Material>();

        /// <summary>Colors the city needs that the kit palette does not have (kept in the same warm pastel range).</summary>
        static readonly Dictionary<string, string> extraColors = new Dictionary<string, string>
        {
            { "WaterDeep", "#6CC3DF" },
            { "Sand", "#F1DCA2" },
            { "Asphalt", "#8A8FA3" },
            { "Skin", "#E8B48C" },
            { "Rail", "#8E96A3" },
            { "Concrete", "#E4DDD2" },
            { "Glass", "#9FCFEA" },
            { "Ash", "#6E6460" },
            { "Coal", "#5B5560" },
            { "Steel", "#B9C2CC" },
            { "Crane", "#F2B33D" },
            { "ContainerRed", "#E76F61" },
            { "ContainerBlue", "#5C8FD6" },
            { "ContainerGreen", "#78BE84" },
            { "CrossRed", "#E5484D" },
            { "Bolt", "#FFD23F" },
            { "Rad", "#A6E05A" },
        };

        public static MeshLibrary Meshes => meshes ??= new MeshLibrary();
        public static ToyParts Parts => new ToyParts(Mat, Meshes);

        /// <summary>Palette material by key: the kit's first, then the city extras.</summary>
        public static Material Mat(string key)
        {
            if (extra.TryGetValue(key, out var m) && m != null) return m;
            if (extraColors.TryGetValue(key, out var hex))
            {
                m = ToyPalette.CreateMaterial(new ToyPalette.Entry(key, hex));
                extra[key] = m;
                return m;
            }
            return ToyPalette.GetRuntimeMaterial(key);
        }

        static Transform bakeRoot;

        /// <summary>Builds a model under a hidden root and flattens it into a template (the GameObjects go away).</summary>
        public static ToyTemplate Bake(Action<ToyParts, Transform> build)
        {
            if (bakeRoot == null)
            {
                var go = new GameObject("ToyBake");
                go.SetActive(false);
                go.hideFlags = HideFlags.HideAndDontSave;
                bakeRoot = go.transform;
            }
            var root = new GameObject("Model").transform;
            root.SetParent(bakeRoot, false);
            build(Parts, root);
            var t = new ToyTemplate();
            var toRoot = root.worldToLocalMatrix;
            foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mf = mr.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null || !ActiveUnder(mr.transform, root)) continue;
                t.parts.Add(new ToyTemplate.Part
                {
                    mesh = mf.sharedMesh,
                    material = mr.sharedMaterial,
                    matrix = toRoot * mr.transform.localToWorldMatrix,
                    castShadows = mr.shadowCastingMode != ShadowCastingMode.Off,
                });
            }
            UnityEngine.Object.DestroyImmediate(root.gameObject);
            return t;
        }

        /// <summary>Skips pieces the kit leaves switched off (car lights at daytime, for instance).</summary>
        static bool ActiveUnder(Transform t, Transform root)
        {
            for (; t != null && t != root; t = t.parent)
                if (!t.gameObject.activeSelf) return false;
            return true;
        }

        /// <summary>Instantiates a live (animatable) model: used for the few moving things (vehicles, monster...).</summary>
        public static Transform Live(string name, Transform parent, Action<ToyParts, Transform> build)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            build(Parts, root);
            return root;
        }
    }
}
