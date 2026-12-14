using System;
using System.IO;
using ClassicCity.Sim;
using UnityEngine;

namespace ClassicCity.Game
{
    /// <summary>
    /// Owns the simulation and runs it at the chosen speed. Knows nothing about how the city looks:
    /// skins read <see cref="Sim"/> and subscribe to <see cref="Events"/>.
    /// </summary>
    public sealed class SimHost : MonoBehaviour
    {
        // Speed presets, like the web version of Micropolis: ticks per second and passes per tick.
        public static readonly string[] SpeedNames = { "Pausa", "Lento", "Normal", "Rápido", "Turbo" };
        static readonly int[] TicksPerSecond = { 0, 10, 30, 60, 120 };
        static readonly int[] PassesPerTick = { 1, 1, 1, 1, 4 };

        public Micropolis Sim { get; private set; }
        public SimEvents Events { get; private set; }
        public int SpeedIndex { get; private set; } = 2;
        public string CityLabel { get; private set; } = "";

        /// <summary>Raised after a new city is generated or loaded (the whole map changed).</summary>
        public event Action CityReset;
        public event Action<int> SpeedChanged;

        /// <summary>Information map laid over the city (none by default). Presentation only.</summary>
        public OverlayKind Overlay { get; private set; }
        public event Action<OverlayKind> OverlayChanged;

        public void SetOverlay(OverlayKind kind)
        {
            if (kind == Overlay) return;
            Overlay = kind;
            OverlayChanged?.Invoke(kind);
        }

        float accumulator;
        float autosaveTimer;
        const float AutosaveSeconds = 60f;

        public static string SavePath => Path.Combine(Application.persistentDataPath, "ciudad.cty");

        void Awake()
        {
            Events = new SimEvents();
            Sim = new Micropolis();
            Sim.callback = Events;
            Sim.resourceLoader = LoadResource;
            Sim.init();
        }

        static byte[] LoadResource(string path)
        {
            // The engine asks for files like "cities/scenario_tokyo.cty"; they live in Resources/Cities/*.bytes.
            string name = Path.GetFileNameWithoutExtension(path);
            var asset = Resources.Load<TextAsset>("Cities/" + name);
            return asset != null ? asset.bytes : null;
        }

        void Update()
        {
            int tps = TicksPerSecond[SpeedIndex];
            if (tps == 0) return;
            accumulator += Time.unscaledDeltaTime;
            float step = 1f / tps;
            int done = 0;
            while (accumulator >= step && done < 8)
            {
                Sim.simTick();
                if (Sim.doAnimation) Sim.animateTiles();
                accumulator -= step;
                done++;
            }
            if (done == 8) accumulator = 0; // too slow a device: drop time instead of spiralling

            autosaveTimer += Time.unscaledDeltaTime;
            if (autosaveTimer >= AutosaveSeconds) Save();
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) Save();
        }

        void OnApplicationQuit() => Save();

        public void SetSpeed(int index)
        {
            SpeedIndex = Mathf.Clamp(index, 0, TicksPerSecond.Length - 1);
            Sim.setPasses(PassesPerTick[SpeedIndex]);
            accumulator = 0;
            SpeedChanged?.Invoke(SpeedIndex);
        }

        // ------------------------------------------------------------ starting a city

        public void NewCity(int seed, GameLevel level, string name)
        {
            Sim.generateMap(seed);
            // The engine keeps the previous city's population until the next census: a new city starts empty.
            Sim.cityPop = 0;
            Sim.setGameLevelFunds(level);
            Sim.setCityName(name);
            AfterStart(name);
        }

        public bool LoadCity(byte[] data, string label)
        {
            if (data == null || !Sim.loadCityFromBytes(data, label)) return false;
            AfterStart(label);
            return true;
        }

        public bool LoadBundledCity(string resourceName, string label)
        {
            var asset = Resources.Load<TextAsset>("Cities/" + resourceName);
            return asset != null && LoadCity(asset.bytes, label);
        }

        public void LoadScenario(Scenario scenario, string label)
        {
            Sim.loadScenario(scenario);
            AfterStart(label);
        }

        void AfterStart(string label)
        {
            CityLabel = label;
            Sim.setSpeed(3);
            Sim.resume();
            SetSpeed(SpeedIndex == 0 ? 2 : SpeedIndex);
            autosaveTimer = 0;
            CityReset?.Invoke();
        }

        /// <summary>Tells freshly mounted views to read the whole city again (after a skin switch).</summary>
        public void CityResetForViews() => CityReset?.Invoke();

        // ------------------------------------------------------------ saving

        public bool HasSave => File.Exists(SavePath);

        /// <summary>Off only while measuring on a phone with another city loaded (see GameShell).</summary>
        public bool SavingEnabled { get; set; } = true;

        public void Save()
        {
            if (!SavingEnabled) return;
            autosaveTimer = 0;
            if (Sim == null || Sim.map == null) return;
            try
            {
                if (Sim.saveCityToBytes(out byte[] data)) File.WriteAllBytes(SavePath, data);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[ClassicCity] No se pudo guardar: " + e.Message);
            }
        }

        public bool LoadSave() => HasSave && LoadCity(File.ReadAllBytes(SavePath), "Mi ciudad");

        // ------------------------------------------------------------ tools

        public ToolResult ApplyTool(EditingTool tool, int x, int y)
        {
            if (x < 0 || y < 0 || x >= Micropolis.WORLD_W || y >= Micropolis.WORLD_H) return ToolResult.TOOLRESULT_FAILED;
            return Sim.doTool(tool, (short)x, (short)y);
        }
    }
}
