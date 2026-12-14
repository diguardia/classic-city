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

        // Test APKs (CLASSICCITY_DEVTOOLS) log how smooth the game runs (adb logcat -s Unity), every 10 seconds.
        float fpsWindow, fpsWorst;
        int fpsFrames;

        void Update()
        {
#if !CLASSICCITY_DEVTOOLS
            return;
#else
            if (Application.isEditor) return;
            float dt = Time.unscaledDeltaTime;
            fpsWindow += dt;
            fpsFrames++;
            fpsWorst = Mathf.Max(fpsWorst, dt);
            if (fpsWindow < 10f) return;
            Debug.Log($"[ClassicCity] fps {fpsFrames / fpsWindow:0.0}, peor cuadro {fpsWorst * 1000f:0} ms, ciudad {Host.Sim.cityName}, zoom {Cam.orthographicSize:0.0}");
            fpsWindow = fpsWorst = 0;
            fpsFrames = 0;
#endif
        }

        /// <summary>
        /// Test APKs (CLASSICCITY_DEVTOOLS) on Android only: start on a given city and view, for measuring on a phone without
        /// touching it, e.g. <c>adb shell am start -n com.loscocos.classiccity/com.unity3d.player.UnityPlayerGameActivity
        /// -e city haight -e zoom 7 -e speed 4</c>.
        /// </summary>
        void DevLaunchOptions()
        {
#if CLASSICCITY_DEVTOOLS
            if (Application.platform != RuntimePlatform.Android) return;
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                using var intent = activity.Call<AndroidJavaObject>("getIntent");
                string Extra(string key) => intent.Call<string>("getStringExtra", key);
                string city = Extra("city");
                // Measuring must never touch the player's own city: no saving at all in this session.
                if (!string.IsNullOrEmpty(city)) Host.SavingEnabled = false;
                if (!string.IsNullOrEmpty(city)) Host.LoadBundledCity(city, city.Substring(0, 1).ToUpper() + city.Substring(1));
                if (float.TryParse(Extra("zoom"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float zoom))
                {
                    Cam.orthographicSize = zoom;
                    Input.CenterOn(Micropolis.WORLD_W / 2, Micropolis.WORLD_H / 2);
                }
                if (int.TryParse(Extra("speed"), out int speed)) Host.SetSpeed(speed);
                Debug.Log($"[ClassicCity] dev launch: city={city} zoom={Cam.orthographicSize} speed={Host.SpeedIndex}");
            }
            catch (System.Exception e)
            {
                Debug.Log("[ClassicCity] dev launch options unavailable: " + e.Message);
            }
#endif
        }

        void OnApplicationFocus(bool focused)
        {
            if (focused) Immersive();
        }

        void OnEnable() => Loc.Changed += OnLanguage;
        void OnDisable() => Loc.Changed -= OnLanguage;

        /// <summary>A new language: rebuild the skin (HUD, windows) around the same city.</summary>
        void OnLanguage()
        {
            if (skin == null) return;
            Mount(skinIndex);
            Host.CityResetForViews();
        }

        void Start()
        {
            Debug.Log("[ClassicCity] Start");
            Immersive();
            Mount(Mathf.Clamp(PlayerPrefs.GetInt(SkinPref, DefaultSkin), 0, skinFactories.Count - 1));
            if (!Host.LoadSave())
                Host.NewCity(UnityEngine.Random.Range(1, int.MaxValue), GameLevel.LEVEL_EASY, Loc.T("Nueva ciudad"));
            Debug.Log("[ClassicCity] city ready");
            DevLaunchOptions();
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
