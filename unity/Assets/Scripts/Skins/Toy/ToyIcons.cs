using System;
using System.Collections.Generic;
using ClassicCity.Sim;
using LosCocos.Juguetes;
using UnityEngine;

namespace ClassicCity.Skins.Toy
{
    /// <summary>
    /// Tool icons made by photographing the toy models themselves (house rule: icons are made by code, with the
    /// palette): each model is built in a hidden corner, lit and shot with an isometric camera into a texture.
    /// </summary>
    public static class ToyIcons
    {
        const int Size = 160;
        const int Layer = 31;
        static readonly Dictionary<EditingTool, Texture2D> cache = new Dictionary<EditingTool, Texture2D>();

        public static Texture2D For(EditingTool tool)
        {
            if (cache.TryGetValue(tool, out var tex) && tex != null) return tex;
            Action<ToyParts, Transform> build;
            float extent;
            switch (tool)
            {
                case EditingTool.TOOL_RESIDENTIAL: build = Model(ToyModels.Res, 0 | (1 << 2)); extent = 3f; break;
                case EditingTool.TOOL_COMMERCIAL: build = Model(ToyModels.Com, 1 + 5); extent = 3f; break;
                case EditingTool.TOOL_INDUSTRIAL: build = Model(ToyModels.Ind, 2 | (1 << 2)); extent = 3f; break;
                case EditingTool.TOOL_FIRESTATION: build = Model(ToyModels.FireStation, 0); extent = 3f; break;
                case EditingTool.TOOL_POLICESTATION: build = Model(ToyModels.Police, 0); extent = 3f; break;
                case EditingTool.TOOL_STADIUM: build = Model(ToyModels.Stadium, 1); extent = 4f; break;
                case EditingTool.TOOL_SEAPORT: build = Model(ToyModels.Port, 0); extent = 4f; break;
                case EditingTool.TOOL_COALPOWER: build = Model(ToyModels.Coal, 0); extent = 4.4f; break;
                case EditingTool.TOOL_NUCLEARPOWER: build = Model(ToyModels.Nuclear, 0); extent = 4f; break;
                case EditingTool.TOOL_AIRPORT: build = Model(ToyModels.Airport, 0); extent = 6f; break;
                case EditingTool.TOOL_ROAD: build = Tiles(ToyModels.Road, 5, 10, "Asphalt"); extent = 1.6f; break;
                case EditingTool.TOOL_RAILROAD: build = Tiles(ToyModels.Rail, 5, 10, "Ripio"); extent = 1.6f; break;
                case EditingTool.TOOL_WIRE: build = Tiles(ToyModels.Power, 5, 10, "Grass"); extent = 1.7f; break;
                case EditingTool.TOOL_PARK: build = Tiles(ToyModels.Trees, 8 + 3, 8 + 5, "ParkLawn"); extent = 1.7f; break;
                case EditingTool.TOOL_BULLDOZER: build = Bulldozer; extent = 1.3f; break;
                default: build = Magnifier; extent = 1.2f; break;
            }
            tex = Shoot(build, extent);
            cache[tool] = tex;
            return tex;
        }

        static Action<ToyParts, Transform> Model(int kind, int v) => (p, t) =>
        {
            Stamp(p, t, ToyModels.Get(ToyModels.Id(kind, v)), Matrix4x4.Rotate(Quaternion.Euler(0, 180, 0)));
        };

        /// <summary>Two tiles of a network on their ground (vertical piece, then horizontal).</summary>
        static Action<ToyParts, Transform> Tiles(int kind, int maskA, int maskB, string ground) => (p, t) =>
        {
            p.Box("Ground", t, ground, 0, -0.04f, 0, new Vector3(2f, 0.04f, 1f), 0.02f, false);
            Stamp(p, t, ToyModels.Get(ToyModels.Id(kind, maskB)), Matrix4x4.Translate(new Vector3(-0.5f, 0, 0)));
            Stamp(p, t, ToyModels.Get(ToyModels.Id(kind, maskB)), Matrix4x4.Translate(new Vector3(0.5f, 0, 0)));
        };

        static void Stamp(ToyParts p, Transform t, ToyTemplate tpl, Matrix4x4 at)
        {
            foreach (var part in tpl.parts)
            {
                var m = at * part.matrix;
                var go = new GameObject("Part");
                go.transform.SetParent(t, false);
                go.transform.localPosition = m.GetColumn(3);
                go.transform.localRotation = m.rotation;
                go.transform.localScale = m.lossyScale;
                go.AddComponent<MeshFilter>().sharedMesh = part.mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = part.material;
            }
        }

        static void Bulldozer(ToyParts p, Transform t)
        {
            p.Box("Body", t, "Crane", 0, 0.12f, 0, new Vector3(0.5f, 0.3f, 0.7f), 0.06f);
            p.Box("Cab", t, "Crane", 0, 0.42f, -0.1f, new Vector3(0.4f, 0.3f, 0.35f), 0.05f);
            p.Box("Glass", t, ToyPalette.Window, 0, 0.5f, -0.1f, new Vector3(0.42f, 0.14f, 0.37f), 0.03f, false);
            for (int s = -1; s <= 1; s += 2) p.Box("Track", t, "Ash", s * 0.3f, 0, 0, new Vector3(0.14f, 0.2f, 0.8f), 0.06f);
            p.Box("Blade", t, "Steel", 0, 0.02f, 0.5f, new Vector3(0.8f, 0.3f, 0.08f), 0.03f);
        }

        static void Magnifier(ToyParts p, Transform t)
        {
            var g = ToyParts.Group("Lens", t, new Vector3(0, 0.6f, 0), Quaternion.Euler(70, 0, 0));
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30f * Mathf.Deg2Rad;
                p.Sphere("Ring", g, "Bronze", new Vector3(Mathf.Cos(a) * 0.35f, Mathf.Sin(a) * 0.35f, 0), 0.08f);
            }
            p.Cylinder("Glass", g, "Glass", new Vector3(0, 0, -0.02f), 0.32f, 0.04f, 16, false);
            p.BoxAt("Handle", t, ToyPalette.Wood, new Vector3(0.3f, 0.2f, -0.3f), new Vector3(0.12f, 0.12f, 0.5f), 0.05f, Quaternion.Euler(-20, 45, 0));
        }

        static Texture2D Shoot(Action<ToyParts, Transform> build, float extent)
        {
            var root = new GameObject("IconStage").transform;
            root.position = new Vector3(-1000, -1000, -1000);
            build(ToyKit.Parts, root);
            foreach (var r in root.GetComponentsInChildren<Transform>(true)) r.gameObject.layer = Layer;

            var camGo = new GameObject("IconCam");
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = extent * 0.62f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0, 0, 0, 0);
            cam.cullingMask = 1 << Layer;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;
            var rot = Quaternion.Euler(30, 45, 0);
            cam.transform.SetPositionAndRotation(root.position + new Vector3(0, extent * 0.22f, 0) - rot * Vector3.forward * 30f, rot);

            var lightGo = new GameObject("IconLight");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.93f, 0.82f);
            light.intensity = 1.2f;
            light.cullingMask = 1 << Layer;
            light.transform.rotation = Quaternion.Euler(45, -30, 0);

            var rt = RenderTexture.GetTemporary(Size, Size, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { name = "ToolIcon" };
            tex.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            cam.targetTexture = null;
            RenderTexture.ReleaseTemporary(rt);
            UnityEngine.Object.DestroyImmediate(camGo);
            UnityEngine.Object.DestroyImmediate(lightGo);
            UnityEngine.Object.DestroyImmediate(root.gameObject);
            return tex;
        }
    }
}
