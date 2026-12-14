using System;
using System.Collections.Generic;
using UnityEngine;

namespace LosCocos.Juguetes
{
    /// <summary>
    /// Caché de mallas procedurales por clave. Garantiza que objetos con la misma
    /// forma compartan una única malla (menos memoria y mejor batching).
    /// </summary>
    public sealed class MeshLibrary
    {
        private readonly Dictionary<string, Mesh> _meshes = new Dictionary<string, Mesh>();

        public IEnumerable<Mesh> All => _meshes.Values;

        public Mesh Get(string key, Func<Mesh> factory)
        {
            if (_meshes.TryGetValue(key, out var mesh) && mesh != null) return mesh;
            mesh = factory();
            mesh.name = key;
            _meshes[key] = mesh;
            return mesh;
        }

        public Mesh RoundedBox(Vector3 size, float radius, int segments = 2)
        {
            string key = $"rbox_{size.x:0.00}_{size.y:0.00}_{size.z:0.00}_r{radius:0.00}_s{segments}";
            return Get(key, () => ProceduralMeshes.RoundedBox(size, radius, segments));
        }

        /// <summary>Caja recta sin bisel (ver <see cref="ProceduralMeshes.Box"/>).</summary>
        public Mesh Box(Vector3 size)
        {
            string key = $"box_{size.x:0.000}_{size.y:0.000}_{size.z:0.000}";
            return Get(key, () => ProceduralMeshes.Box(size));
        }

        public Mesh GableRoof(float width, float depth, float height, float overhang)
        {
            string key = $"roof_{width:0.00}_{depth:0.00}_{height:0.00}_o{overhang:0.00}";
            return Get(key, () => ProceduralMeshes.GableRoof(width, depth, height, overhang));
        }

        public Mesh Sphere(int subdivisions = 2) =>
            Get($"ico_s{subdivisions}", () => ProceduralMeshes.Icosphere(subdivisions));

        public Mesh Cone(float radius, float height, int sides = 10)
        {
            string key = $"cone_{radius:0.00}_{height:0.00}_n{sides}";
            return Get(key, () => ProceduralMeshes.Cone(sides, radius, height));
        }

        public Mesh Cylinder(float radius, float height, int sides = 12)
        {
            string key = $"cyl_{radius:0.00}_{height:0.00}_n{sides}";
            return Get(key, () => ProceduralMeshes.Cylinder(sides, radius, height));
        }

        /// <summary>Cápsula vertical con base en y=0 (ver <see cref="ProceduralMeshes.Capsule"/>).</summary>
        public Mesh Capsule(float radius, float height, int sides = 10, int rings = 3)
        {
            string key = $"capsule_{radius:0.00}_{height:0.00}_n{sides}_r{rings}";
            return Get(key, () => ProceduralMeshes.Capsule(sides, rings, radius, height));
        }
    }
}
