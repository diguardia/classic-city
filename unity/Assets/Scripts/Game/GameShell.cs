using System;
using System.Collections.Generic;
using ClassicCity.Skins;
using ClassicCity.Skins.Classic;
using ClassicCity.Skins.Toy;
using ClassicCity.Sim;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace ClassicCity.Game
{
    /// <summary>
    /// Entry point: the Game scene only holds this component. It builds the camera, the event system, the
    /// simulation host and the pointer input, then mounts the chosen skin. Switching skins rebuilds only the
    /// presentation; the city keeps running.
    /// </summary>
    public sealed class GameShell : MonoBehaviour
    {
        const string SkinPref = "skin";
        const int DefaultSkin = 1; // "Juguete", the house look; "Clásico" is one tap away in the menu

        public SimHost Host { get; private set; }
        public MapInput Input { get; private set; }
        public Camera Cam { get; private set; }
        public ISkinSounds Sounds { get; set; }

        readonly List<Func<ISkin>> skinFactories = new List<Func<ISkin>>();
        readonly List<string> skinNames = new List<string>();
        int skinIndex;
        ISkin skin;
        Transform skinRoot;

        void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.SystemSetting;

            Cam = new GameObject("Main Camera").AddComponent<Camera>();
            Cam.tag = "MainCamera";
            Cam.orthographic = true;
            Cam.nearClipPlane = 0.1f;
            Cam.farClipPlane = 500f;
            Cam.gameObject.AddComponent<AudioListener>();

            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<InputSystemUIInputModule>();
            }

            Host = new GameObject("SimHost").AddComponent<SimHost>();
            Input = Host.gameObject.AddComponent<MapInput>();
            Input.host = Host;
            Input.cam = Cam;

            Register("Clásico", () => new ClassicSkin(this));
            Register("Juguete", () => new ToySkin(this));
            RegisterExtraSkins?.Invoke(this);
        }

        /// <summary>Lets other assemblies (the house skin) add themselves without this file knowing them.</summary>
        public static Action<GameShell> RegisterExtraSkins;

        public void Register(string name, Func<ISkin> factory)
        {
            skinNames.Add(name);
            skinFactories.Add(factory);
        }

        // Some Android skins (HyperOS among them) leave the status and navigation bars over the game unless
        // full screen is asked for again at runtime, and they bring them back after the notification shade.
        static void Immersive()
        {
            if (Application.platform != RuntimePlatform.Android) return;
            Screen.fullScreenMode = FullScreenMode.FullScreenWindow;
            Screen.fullScreen = true;
        }

        void OnApplicationFocus(bool focused)
        {
            if (focused) Immersive();
        }

        void Start()
        {
            Debug.Log("[ClassicCity] Start");
            Immersive();
            Mount(Mathf.Clamp(PlayerPrefs.GetInt(SkinPref, DefaultSkin), 0, skinFactories.Count - 1));
            if (!Host.LoadSave())
                Host.NewCity(UnityEngine.Random.Range(1, int.MaxValue), GameLevel.LEVEL_EASY, "Nueva ciudad");
            Debug.Log("[ClassicCity] city ready");
        }

        public string SkinName => skinNames[skinIndex];
        public string NextSkinName => skinNames[(skinIndex + 1) % skinNames.Count];

        public void NextSkin()
        {
            int next = (skinIndex + 1) % skinFactories.Count;
            PlayerPrefs.SetInt(SkinPref, next);
            Mount(next);
            Host.CityResetForViews();
        }

        /// <summary>Mounts a skin by its display name without saving the choice (for tests and tools).</summary>
        public void UseSkin(string name)
        {
            int index = skinNames.IndexOf(name);
            if (index < 0) throw new ArgumentException("No skin named " + name);
            if (index == skinIndex) return;
            Mount(index);
            Host.CityResetForViews();
        }

        void Mount(int index)
        {
            if (skin != null)
            {
                skin.Detach();
                Destroy(skinRoot.gameObject);
            }
            Input.SelectTool(null);
            skinIndex = index;
            skinRoot = new GameObject("Skin " + skinNames[index]).transform;
            skin = skinFactories[index]();
            skin.Attach(Host, Input, Cam, skinRoot);
        }
    }
}
