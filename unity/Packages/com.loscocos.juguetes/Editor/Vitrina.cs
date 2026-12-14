using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace LosCocos.Juguetes.EditorTools
{
    /// <summary>
    /// Vitrina del kit: arma una escena nueva (sin guardar) con todas las piezas en fila, con la luz de tarde de la
    /// casa y la cámara isométrica, y la fotografía en <c>Documentation~/vitrina.png</c>. Sirve para ver de un vistazo
    /// que nada se rompió al tocar una pieza, y para elegir piezas para un juego nuevo.
    /// Modo batch: <c>-executeMethod LosCocos.Juguetes.EditorTools.Vitrina.CaptureBatch</c> (sin -nographics).
    /// </summary>
    public static class Vitrina
    {
        const string PackageName = "com.loscocos.juguetes";

        [MenuItem("Juguetes/Vitrina", priority = 1)]
        public static void FromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string path = Capture();
            EditorUtility.RevealInFinder(path);
        }

        public static void CaptureBatch() => Capture();

        /// <summary>Arma la vitrina y devuelve la ruta del PNG.</summary>
        public static string Capture()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Build();
            string folder = Path.Combine(Path.GetFullPath("Packages/" + PackageName), "Documentation~");
            Directory.CreateDirectory(folder);
            string file = Path.Combine(folder, "vitrina.png");
            Render(file);
            Debug.Log("[Juguetes] Vitrina guardada en " + file);
            return file;
        }

        static void Build()
        {
            // Luz de tarde de la casa (BRAND.md §3.2).
            var sun = new GameObject("Sol").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color32(0xFF, 0xDD, 0xB0, 0xFF);
            sun.intensity = 1.2f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.72f;
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color32(0xBF, 0xE3, 0xF5, 0xFF);
            RenderSettings.ambientEquatorColor = new Color32(0xE8, 0xDC, 0xC4, 0xFF);
            RenderSettings.ambientGroundColor = new Color32(0x9C, 0x8A, 0x6E, 0xFF);

            var meshes = new MeshLibrary();
            var p = new ToyParts(ToyPalette.GetRuntimeMaterial, meshes);
            var root = new GameObject("Vitrina").transform;

            // Piso: pasto con una calle.
            p.BoxAt("Pasto", root, ToyPalette.Grass, new Vector3(6f, -0.05f, 3f), new Vector3(18f, 0.1f, 12f), 0.05f, null, false);
            p.BoxAt("Calle", root, ToyPalette.Road, new Vector3(6f, 0.01f, -0.6f), new Vector3(18f, 0.04f, 2.2f), 0.02f, null, false);

            // Fila 1: árboles de paisaje (las 6 variantes) y el ciprés del monte.
            for (int v = 0; v < ToyNature.TreeVariants; v++)
                ToyNature.Tree(p, Slot(root, "Arbol_" + v, v * 1.7f, 6f), v, v, 1);
            ToyNature.MountainCypress(p, Slot(root, "CipresMonte", 6 * 1.7f, 6f));
            // Fila 2: arbustos y árboles de plantar.
            ToyNature.Bush(p, Slot(root, "Arbusto_0", 0f, 3.5f), 0);
            ToyNature.Bush(p, Slot(root, "Arbusto_1", 1.5f, 3.5f), 1);
            ToyNature.PlantedAromo(p, Slot(root, "AromoPlantado", 3.2f, 3.5f));
            ToyNature.PlantedCypress(p, Slot(root, "CipresPlantado", 4.8f, 3.5f));
            // Fila 3: vehículos sobre la calle.
            System.Func<string, Material> mat = ToyPalette.GetRuntimeMaterial;
            float x = -0.5f;
            for (int i = 0; i < 3; i++, x += 1.9f) VehicleModel.BuildTrafficCar(Car(root, "Auto_" + i, x), i, mat, meshes);
            VehicleModel.BuildPickup(Car(root, "Camioneta", x), 0, mat, meshes); x += 1.9f;
            VehicleModel.BuildFitito(Car(root, "Fitito", x), 0, mat, meshes); x += 2.4f;
            VehicleModel.BuildBus(Car(root, "Colectivo", x), mat, meshes); x += 3.4f;
            VehicleModel.BuildSchoolBus(Car(root, "Escolar", x), mat, meshes);
        }

        static Transform Slot(Transform root, string name, float x, float z)
        {
            var t = new GameObject(name).transform;
            t.SetParent(root, false);
            t.localPosition = new Vector3(x, 0f, z);
            return t;
        }

        static Transform Car(Transform root, string name, float x)
        {
            var t = Slot(root, name, x, -0.6f);
            t.localRotation = Quaternion.Euler(0f, 90f, 0f);
            return t;
        }

        static void Render(string file)
        {
            const int width = 1920, height = 1080;
            bool asyncWas = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;
            // Cámara de la casa: isométrica ortográfica, yaw 45°, pitch 30° (BRAND.md §3.3).
            var cam = new GameObject("Camara").AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.2f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(0xBF, 0xE3, 0xF5, 0xFF);
            var focus = new Vector3(6f, 0.6f, 2.6f);
            cam.transform.rotation = Quaternion.Euler(30f, 45f, 0f);
            cam.transform.position = focus - cam.transform.forward * 40f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 200f;

            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.aspect = width / (float)height;
            cam.Render();
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            cam.targetTexture = null;
            File.WriteAllBytes(file, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            rt.Release();
            Object.DestroyImmediate(rt);
            ShaderUtil.allowAsyncCompilation = asyncWas;
        }
    }
}
