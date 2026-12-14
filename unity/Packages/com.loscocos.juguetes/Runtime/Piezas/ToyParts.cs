using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace LosCocos.Juguetes
{
    /// <summary>
    /// Ayudante para armar modelos "de juguete" con piezas de malla compartida
    /// (<see cref="MeshLibrary"/>) y materiales compartidos por clave de paleta.
    /// Cada pieza es un GameObject con MeshFilter + MeshRenderer.
    /// Recomendación: usar medidas con 2 decimales, porque la clave de malla las redondea.
    /// </summary>
    public readonly struct ToyParts
    {
        private readonly Func<string, Material> _material;
        public readonly MeshLibrary Meshes;

        public ToyParts(Func<string, Material> material, MeshLibrary meshes)
        {
            _material = material ?? throw new ArgumentNullException(nameof(material));
            Meshes = meshes ?? throw new ArgumentNullException(nameof(meshes));
        }

        public static Transform Group(string name, Transform parent, Vector3 localPos = default, Quaternion? localRot = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot ?? Quaternion.identity;
            return go.transform;
        }

        /// <summary>Pieza genérica con una malla ya obtenida de la biblioteca.</summary>
        public GameObject Part(string name, Transform parent, Mesh mesh, string matKey, Vector3 localPos,
            Quaternion? localRot = null, Vector3? localScale = null, bool castShadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot ?? Quaternion.identity;
            go.transform.localScale = localScale ?? Vector3.one;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _material(matKey);
            mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = true;
            return go;
        }

        /// <summary>Caja redondeada apoyada en <paramref name="baseY"/>, centrada en (x, z).</summary>
        public GameObject Box(string name, Transform parent, string matKey, float x, float baseY, float z,
            Vector3 size, float radius, bool castShadows = true) =>
            BoxAt(name, parent, matKey, new Vector3(x, baseY + size.y * 0.5f, z), size, radius, null, castShadows);

        /// <summary>Caja redondeada con el centro en <paramref name="center"/> (útil si va rotada).</summary>
        public GameObject BoxAt(string name, Transform parent, string matKey, Vector3 center, Vector3 size,
            float radius, Quaternion? rot = null, bool castShadows = true) =>
            Part(name, parent, Meshes.RoundedBox(size, radius, 2), matKey, center, rot, null, castShadows);

        /// <summary>Cilindro vertical con la base en <paramref name="basePos"/>.</summary>
        public GameObject Cylinder(string name, Transform parent, string matKey, Vector3 basePos, float radius,
            float height, int sides = 12, bool castShadows = true) =>
            Part(name, parent, Meshes.Cylinder(radius, height, sides), matKey, basePos, null, null, castShadows);

        /// <summary>Cilindro acostado a lo largo de +Z, empezando en <paramref name="start"/>.</summary>
        public GameObject RodZ(string name, Transform parent, string matKey, Vector3 start, float radius,
            float length, int sides = 8, bool castShadows = true) =>
            Part(name, parent, Meshes.Cylinder(radius, length, sides), matKey, start, Quaternion.Euler(90f, 0f, 0f), null, castShadows);

        /// <summary>Esfera de radio <paramref name="radius"/> (o elipsoide con <paramref name="scale"/>).</summary>
        public GameObject Sphere(string name, Transform parent, string matKey, Vector3 center, float radius,
            Vector3? scale = null, bool castShadows = true) =>
            Part(name, parent, Meshes.Sphere(), matKey, center, null, scale ?? Vector3.one * radius, castShadows);
    }
}
