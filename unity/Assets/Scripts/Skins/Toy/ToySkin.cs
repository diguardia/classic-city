using ClassicCity.Game;
using ClassicCity.Sim;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ClassicCity.Skins.Toy
{
    /// <summary>
    /// The house look ("juguete de arcilla"): the city as a clay model on a wooden board, seen with the house
    /// isometric camera (yaw 45, pitch 30, orthographic), warm late-afternoon light, kit UI and synthesized sounds.
    /// </summary>
    public sealed class ToySkin : ISkin
    {
        public string DisplayName => "Juguete";

        const float Pitch = 30f, Yaw = 45f;

        readonly GameShell shell;
        SimHost host;
        MapInput input;
        Camera cam;
        ToyHud hud;
        ToySounds sounds;
        ToyMapView map;
        ToySpriteView sprites;
        ToyEffects effects;
        Transform preview;
        Vector3 focus = new Vector3(60, 0, -50);

        public ToySkin(GameShell shell) => this.shell = shell;

        const float OverlayHeight = 6f; // above the tallest tower; the camera always sits farther back than this

        public void Attach(SimHost host, MapInput input, Camera cam, Transform root)
        {
            this.host = host;
            this.input = input;
            this.cam = cam;

            cam.orthographic = true;
            cam.orthographicSize = 9f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 200f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(0xC9, 0xE6, 0xF0, 0xFF);
            cam.transform.rotation = Quaternion.Euler(Pitch, Yaw, 0);
            input.minOrtho = 3f;
            input.maxOrtho = 40f;
            input.CellPicker = PickCell;
            input.Panner = Pan;
            input.Zoomer = Zoom;
            input.CenterHandler = (x, y) => { focus = new Vector3(x + 0.5f, 0, -(y + 0.5f)); Apply(); };

            // HUD first: its icons are photographed with their own light before the scene light exists.
            var soundGo = new GameObject("ToySounds");
            soundGo.transform.SetParent(root, false);
            sounds = soundGo.AddComponent<ToySounds>();
            shell.Sounds = sounds;
            host.Events.Sound += OnSound;

            var hudGo = new GameObject("ToyHud");
            hudGo.transform.SetParent(root, false);
            hud = hudGo.AddComponent<ToyHud>();
            hud.Init(host, input, shell);

            BuildLight(root);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.78f, 0.8f, 0.86f);
            RenderSettings.ambientEquatorColor = new Color(0.72f, 0.68f, 0.64f);
            RenderSettings.ambientGroundColor = new Color(0.5f, 0.44f, 0.4f);
            RenderSettings.fog = false;

            var effectsGo = new GameObject("ToyEffects");
            effectsGo.transform.SetParent(root, false);
            effects = effectsGo.AddComponent<ToyEffects>();

            var mapGo = new GameObject("ToyMap");
            mapGo.transform.SetParent(root, false);
            map = mapGo.AddComponent<ToyMapView>();
            map.Init(host.Sim, effects);

            var spritesGo = new GameObject("ToySprites");
            spritesGo.transform.SetParent(root, false);
            sprites = spritesGo.AddComponent<ToySpriteView>();
            sprites.Init(host.Sim);

            var trafficGo = new GameObject("ToyTraffic");
            trafficGo.transform.SetParent(root, false);
            trafficGo.AddComponent<ToyTraffic>().Init(host, () => focus, () => cam.orthographicSize * 2.2f + 2f);

            // The information map floats above the tallest building but is slid back along the view direction,
            // so with the orthographic camera it lands exactly on top of the ground it describes.
            Vector3 towardCamera = -(Quaternion.Euler(Pitch, Yaw, 0) * Vector3.forward);
            Vector3 lift = towardCamera * (OverlayHeight / towardCamera.y);
            OverlayView.Create(root, host, lift, Vector3.right, Vector3.back);

            preview = BuildPreview(root);
            input.PreviewChanged += OnPreview;
            host.CityReset += OnCityReset;
            Apply();
        }

        public void Detach()
        {
            hud.Detach();
            input.PreviewChanged -= OnPreview;
            host.Events.Sound -= OnSound;
            host.CityReset -= OnCityReset;
            if (shell.Sounds == (ISkinSounds)sounds) shell.Sounds = null;
            input.ResetToTopDown();
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.white;
        }

        void OnCityReset()
        {
            effects.Clear();
            sprites.Clear();
            map.RebuildAll();
        }

        void OnSound(string channel, string sound, int x, int y) => sounds.Play(sound, 0.6f);

        static void BuildLight(Transform root)
        {
            var go = new GameObject("Sun");
            go.transform.SetParent(root, false);
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.92f, 0.8f);
            light.intensity = 1.25f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.55f;
            go.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
        }

        // ------------------------------------------------------------ camera

        void Apply()
        {
            focus.x = Mathf.Clamp(focus.x, 0, Micropolis.WORLD_W);
            focus.z = Mathf.Clamp(focus.z, -Micropolis.WORLD_H, 0);
            // Far enough back that the near edge of the view (2 x size along the ground) is in front of the camera,
            // and shadows reach the far edge.
            float distance = cam.orthographicSize * 2.2f + 12f;
            cam.transform.position = focus - cam.transform.forward * distance;
            cam.farClipPlane = distance + cam.orthographicSize * 2.5f + 20f;
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
                urp.shadowDistance = distance + cam.orthographicSize * 2.3f;
        }

        /// <summary>Screen point to the ground plane (y = 0).</summary>
        Vector3 Ground(Vector2 screen)
        {
            var ray = cam.ScreenPointToRay(screen);
            if (Mathf.Abs(ray.direction.y) < 1e-4f) return focus;
            float t = -ray.origin.y / ray.direction.y;
            return ray.origin + ray.direction * t;
        }

        Vector2Int PickCell(Vector2 screen)
        {
            var g = Ground(screen);
            return new Vector2Int(Mathf.FloorToInt(g.x), Mathf.FloorToInt(-g.z));
        }

        void Pan(Vector2 screenDelta)
        {
            var a = Ground(new Vector2(Screen.width * 0.5f, Screen.height * 0.5f));
            var b = Ground(new Vector2(Screen.width * 0.5f, Screen.height * 0.5f) + screenDelta);
            focus -= b - a;
            focus.y = 0;
            Apply();
        }

        void Zoom(float factor, Vector2 screenPoint)
        {
            var before = Ground(screenPoint);
            cam.orthographicSize = Mathf.Clamp(cam.orthographicSize * factor, input.minOrtho, input.maxOrtho);
            Apply();
            var after = Ground(screenPoint);
            focus += before - after;
            focus.y = 0;
            Apply();
        }

        // ------------------------------------------------------------ tool preview

        static Transform BuildPreview(Transform root)
        {
            // No CreatePrimitive: it adds a collider, and the player build strips physics.
            var go = new GameObject("ToolPreview");
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            var mat = Resources.Load<Material>("Toy/Preview");
            var mr = go.AddComponent<MeshRenderer>();
            if (mat != null) mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            go.SetActive(false);
            return go.transform;
        }

        void OnPreview(int left, int top, int size)
        {
            if (size <= 0) { preview.gameObject.SetActive(false); return; }
            preview.gameObject.SetActive(true);
            preview.localPosition = new Vector3(left + size * 0.5f, 0.06f, -(top + size * 0.5f));
            preview.localScale = new Vector3(size - 0.04f, 0.12f, size - 0.04f);
        }
    }
}
