using ClassicCity.Game;
using UnityEngine;

namespace ClassicCity.Skins.Classic
{
    /// <summary>The original look: top-down 16-pixel tiles, original sprites, sounds and a grey 1989-style HUD.</summary>
    public sealed class ClassicSkin : ISkin
    {
        public string DisplayName => "Clásico";

        SimHost host;
        MapInput input;
        ClassicHud hud;
        ClassicSounds sounds;
        GameShell shell;
        Transform preview;

        public ClassicSkin(GameShell shell) => this.shell = shell;

        public void Attach(SimHost host, MapInput input, Camera cam, Transform root)
        {
            this.host = host;
            this.input = input;

            cam.orthographic = true;
            cam.orthographicSize = 14f;
            cam.transform.rotation = Quaternion.identity;
            cam.transform.position = new Vector3(60, -50, -10);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(0x30, 0x28, 0x20, 0xFF);
            input.ResetToTopDown();
            input.minOrtho = 4f;
            input.maxOrtho = 55f;

            var mapGo = new GameObject("ClassicMap");
            mapGo.transform.SetParent(root, false);
            mapGo.AddComponent<ClassicMapView>().Init(host.Sim);

            var spritesGo = new GameObject("ClassicSprites");
            spritesGo.transform.SetParent(root, false);
            spritesGo.AddComponent<ClassicSpriteView>().Init(host.Sim);

            OverlayView.Create(root, host, new Vector3(0, 0, -0.5f), Vector3.right, Vector3.down, 5); // under the sprites (10) and the HUD

            preview = BuildPreview(root);
            input.PreviewChanged += OnPreview;

            var soundGo = new GameObject("ClassicSounds");
            soundGo.transform.SetParent(root, false);
            sounds = soundGo.AddComponent<ClassicSounds>();
            shell.Sounds = sounds;
            host.Events.Sound += OnSound;

            var hudGo = new GameObject("ClassicHud");
            hudGo.transform.SetParent(root, false);
            hud = hudGo.AddComponent<ClassicHud>();
            hud.Init(host, input, shell);
        }

        public void Detach()
        {
            hud.Detach();
            input.PreviewChanged -= OnPreview;
            host.Events.Sound -= OnSound;
            if (shell.Sounds == (ISkinSounds)sounds) shell.Sounds = null;
        }

        void OnSound(string channel, string sound, int x, int y) => sounds.Play(sound, 0.5f);

        static Transform BuildPreview(Transform root)
        {
            var go = new GameObject("ToolPreview");
            go.transform.SetParent(root, false);
            var sr = go.AddComponent<SpriteRenderer>();
            var tex = Texture2D.whiteTexture;
            sr.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0, 1), tex.width);
            sr.color = new Color(1f, 1f, 0.6f, 0.35f);
            sr.sortingOrder = 20;
            go.SetActive(false);
            return go.transform;
        }

        void OnPreview(int left, int top, int size)
        {
            if (size <= 0) { preview.gameObject.SetActive(false); return; }
            preview.gameObject.SetActive(true);
            preview.localPosition = new Vector3(left, -top, -0.2f);
            preview.localScale = new Vector3(size, size, 1);
        }
    }
}
