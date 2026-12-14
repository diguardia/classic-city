using System.Collections.Generic;
using UnityEngine;

namespace LosCocos.Juguetes
{
    /// <summary>
    /// Generadores de mallas low-poly "de juguete": cajas con bordes redondeados,
    /// techos a dos aguas, icoesferas y cilindros. Son baratas y se comparten
    /// mediante <see cref="MeshLibrary"/>.
    /// </summary>
    public static class ProceduralMeshes
    {
        /// <summary>
        /// Caja centrada en el origen con aristas redondeadas.
        /// <paramref name="bevelSegments"/> controla la suavidad del redondeo (1–3 recomendado).
        /// </summary>
        public static Mesh RoundedBox(Vector3 size, float radius, int bevelSegments)
        {
            Vector3 h = size * 0.5f;
            float maxR = Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.98f;
            float r = Mathf.Clamp(radius, 0.001f, maxR);
            int seg = Mathf.Max(1, bevelSegments);

            float[][] axisCoords = { AxisCoords(h.x, r, seg), AxisCoords(h.y, r, seg), AxisCoords(h.z, r, seg) };

            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            // Cada cara: eje normal, signo, eje U, eje V.
            int[,] faces =
            {
                { 0, 1, 2, 1 }, { 0, -1, 2, 1 },
                { 1, 1, 0, 2 }, { 1, -1, 0, 2 },
                { 2, 1, 0, 1 }, { 2, -1, 0, 1 },
            };

            for (int f = 0; f < 6; f++)
            {
                int n = faces[f, 0], sign = faces[f, 1], u = faces[f, 2], v = faces[f, 3];
                float[] cu = axisCoords[u], cv = axisCoords[v];
                int baseIndex = verts.Count;
                var faceNormal = Vector3.zero;
                faceNormal[n] = sign;

                for (int j = 0; j < cv.Length; j++)
                {
                    for (int i = 0; i < cu.Length; i++)
                    {
                        var p = Vector3.zero;
                        p[n] = sign * h[n];
                        p[u] = cu[i];
                        p[v] = cv[j];

                        var inner = new Vector3(
                            Mathf.Clamp(p.x, -h.x + r, h.x - r),
                            Mathf.Clamp(p.y, -h.y + r, h.y - r),
                            Mathf.Clamp(p.z, -h.z + r, h.z - r));
                        var d = p - inner;
                        Vector3 normal = d.sqrMagnitude > 1e-10f ? d.normalized : faceNormal;
                        verts.Add(inner + normal * r);
                        normals.Add(normal);
                        uvs.Add(new Vector2((cu[i] + h[u]) / size[u], (cv[j] + h[v]) / size[v]));
                    }
                }

                int row = cu.Length;
                for (int j = 0; j < cv.Length - 1; j++)
                {
                    for (int i = 0; i < cu.Length - 1; i++)
                    {
                        int a = baseIndex + j * row + i;
                        int b = a + 1;
                        int c = a + row;
                        int e = c + 1;
                        AddQuad(tris, verts, faceNormal, a, b, e, c);
                    }
                }
            }

            var mesh = new Mesh { name = $"RoundedBox {size.x:0.##}x{size.y:0.##}x{size.z:0.##}" };
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        // Coordenadas a lo largo de un eje: más densas en la zona del bisel para que
        // el redondeo quede con ángulos uniformes (tan θ, θ ∈ [0°, 45°] por cara).
        private static float[] AxisCoords(float half, float r, int seg)
        {
            var list = new float[(seg + 1) * 2];
            for (int i = 0; i <= seg; i++)
            {
                float theta = (seg - i) / (float)seg * Mathf.PI * 0.25f;
                list[i] = -half + r - r * Mathf.Tan(theta);
            }
            for (int i = 0; i <= seg; i++)
            {
                float theta = i / (float)seg * Mathf.PI * 0.25f;
                list[seg + 1 + i] = half - r + r * Mathf.Tan(theta);
            }
            return list;
        }

        // Agrega un quad (a,b,c,d en orden de contorno) orientándolo hacia la normal dada.
        private static void AddQuad(List<int> tris, List<Vector3> verts, Vector3 outward, int a, int b, int c, int d)
        {
            Vector3 n = Vector3.Cross(verts[b] - verts[a], verts[c] - verts[a]);
            if (n.sqrMagnitude < 1e-12f)
                n = Vector3.Cross(verts[c] - verts[a], verts[d] - verts[a]);
            if (Vector3.Dot(n, outward) >= 0f)
            {
                tris.Add(a); tris.Add(b); tris.Add(c);
                tris.Add(a); tris.Add(c); tris.Add(d);
            }
            else
            {
                tris.Add(a); tris.Add(c); tris.Add(b);
                tris.Add(a); tris.Add(d); tris.Add(c);
            }
        }

        /// <summary>
        /// Techo a dos aguas con la cumbrera a lo largo del eje X. La base está en y=0,
        /// centrada en el origen; <paramref name="overhang"/> extiende los aleros.
        /// Sombreado plano (vértices no compartidos entre caras).
        /// </summary>
        public static Mesh GableRoof(float width, float depth, float height, float overhang)
        {
            float x0 = -width * 0.5f - overhang, x1 = width * 0.5f + overhang;
            float z0 = -depth * 0.5f - overhang, z1 = depth * 0.5f + overhang;
            float t = 0.08f; // espesor visible del alero

            var verts = new List<Vector3>();
            var tris = new List<int>();

            void Face(Vector3 outward, params Vector3[] pts)
            {
                int start = verts.Count;
                verts.AddRange(pts);
                if (pts.Length == 3)
                {
                    Vector3 n = Vector3.Cross(pts[1] - pts[0], pts[2] - pts[0]);
                    if (Vector3.Dot(n, outward) >= 0) { tris.Add(start); tris.Add(start + 1); tris.Add(start + 2); }
                    else { tris.Add(start); tris.Add(start + 2); tris.Add(start + 1); }
                }
                else
                {
                    AddQuad(tris, verts, outward, start, start + 1, start + 2, start + 3);
                }
            }

            var ridgeA = new Vector3(x0, height, 0);
            var ridgeB = new Vector3(x1, height, 0);
            // Faldones
            Face(new Vector3(0, 1, 1), new Vector3(x0, 0, z1), new Vector3(x1, 0, z1), ridgeB, ridgeA);
            Face(new Vector3(0, 1, -1), new Vector3(x0, 0, z0), ridgeA, ridgeB, new Vector3(x1, 0, z0));
            // Hastiales
            Face(Vector3.left, new Vector3(x0, 0, z0), new Vector3(x0, 0, z1), ridgeA);
            Face(Vector3.right, new Vector3(x1, 0, z0), ridgeB, new Vector3(x1, 0, z1));
            // Canto de los aleros (da espesor de juguete)
            Face(Vector3.forward, new Vector3(x0, -t, z1), new Vector3(x1, -t, z1), new Vector3(x1, 0, z1), new Vector3(x0, 0, z1));
            Face(Vector3.back, new Vector3(x0, -t, z0), new Vector3(x0, 0, z0), new Vector3(x1, 0, z0), new Vector3(x1, -t, z0));
            Face(Vector3.left, new Vector3(x0, -t, z0), new Vector3(x0, -t, z1), new Vector3(x0, 0, z1), new Vector3(x0, 0, z0));
            Face(Vector3.right, new Vector3(x1, -t, z0), new Vector3(x1, 0, z0), new Vector3(x1, 0, z1), new Vector3(x1, -t, z1));
            // Base
            Face(Vector3.down, new Vector3(x0, -t, z0), new Vector3(x1, -t, z0), new Vector3(x1, -t, z1), new Vector3(x0, -t, z1));

            var mesh = new Mesh { name = $"GableRoof {width:0.##}x{depth:0.##}x{height:0.##}" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Icoesfera de radio 1 con normales suaves.</summary>
        public static Mesh Icosphere(int subdivisions)
        {
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var verts = new List<Vector3>
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
            };
            for (int i = 0; i < verts.Count; i++) verts[i] = verts[i].normalized;

            var faces = new List<int>
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11,
                1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9,
                4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1,
            };

            var cache = new Dictionary<long, int>();
            int Mid(int a, int b)
            {
                long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                if (cache.TryGetValue(key, out int idx)) return idx;
                verts.Add(((verts[a] + verts[b]) * 0.5f).normalized);
                cache[key] = verts.Count - 1;
                return verts.Count - 1;
            }

            for (int s = 0; s < subdivisions; s++)
            {
                var next = new List<int>(faces.Count * 4);
                for (int i = 0; i < faces.Count; i += 3)
                {
                    int a = faces[i], b = faces[i + 1], c = faces[i + 2];
                    int ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                    next.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }
                faces = next;
            }

            // Orientar todos los triángulos hacia afuera (convención de Unity).
            for (int i = 0; i < faces.Count; i += 3)
            {
                Vector3 a = verts[faces[i]], b = verts[faces[i + 1]], c = verts[faces[i + 2]];
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), a + b + c) < 0)
                {
                    (faces[i + 1], faces[i + 2]) = (faces[i + 2], faces[i + 1]);
                }
            }

            var mesh = new Mesh { name = $"Icosphere s{subdivisions}" };
            mesh.SetVertices(verts);
            mesh.SetNormals(verts);
            mesh.SetTriangles(faces, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Cono con base en y=0 y punta en y=height (normales suaves en el lateral).</summary>
        public static Mesh Cone(int sides, float radius, float height)
        {
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var tris = new List<int>();
            float slope = radius / height;
            for (int i = 0; i < sides; i++)
            {
                float a0 = i / (float)sides * Mathf.PI * 2f;
                float a1 = (i + 1) / (float)sides * Mathf.PI * 2f;
                float am = (a0 + a1) * 0.5f;
                var d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0));
                var d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                var dm = new Vector3(Mathf.Cos(am), 0, Mathf.Sin(am));
                int s = verts.Count;
                verts.Add(d0 * radius); normals.Add((d0 + Vector3.up * slope).normalized);
                verts.Add(d1 * radius); normals.Add((d1 + Vector3.up * slope).normalized);
                verts.Add(Vector3.up * height); normals.Add((dm + Vector3.up * slope).normalized);
                Vector3 n = Vector3.Cross(verts[s + 1] - verts[s], verts[s + 2] - verts[s]);
                if (Vector3.Dot(n, dm) >= 0) { tris.Add(s); tris.Add(s + 1); tris.Add(s + 2); }
                else { tris.Add(s); tris.Add(s + 2); tris.Add(s + 1); }

                // Base
                int b = verts.Count;
                verts.Add(Vector3.zero); verts.Add(d0 * radius); verts.Add(d1 * radius);
                normals.Add(Vector3.down); normals.Add(Vector3.down); normals.Add(Vector3.down);
                n = Vector3.Cross(verts[b + 1] - verts[b], verts[b + 2] - verts[b]);
                if (n.y <= 0) { tris.Add(b); tris.Add(b + 1); tris.Add(b + 2); }
                else { tris.Add(b); tris.Add(b + 2); tris.Add(b + 1); }
            }
            var mesh = new Mesh { name = $"Cone r{radius:0.##} h{height:0.##}" };
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Cilindro con base en y=0 y tapa en y=height.</summary>
        public static Mesh Cylinder(int sides, float radius, float height)
        {
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var tris = new List<int>();

            for (int i = 0; i <= sides; i++)
            {
                float a = i / (float)sides * Mathf.PI * 2f;
                var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                verts.Add(dir * radius);
                verts.Add(dir * radius + Vector3.up * height);
                normals.Add(dir);
                normals.Add(dir);
            }
            for (int i = 0; i < sides; i++)
            {
                int b0 = i * 2, t0 = b0 + 1, b1 = b0 + 2, t1 = b0 + 3;
                AddQuad(tris, verts, normals[b0] + normals[b1], b0, b1, t1, t0);
            }

            void Cap(float y, Vector3 n)
            {
                int center = verts.Count;
                verts.Add(new Vector3(0, y, 0));
                normals.Add(n);
                for (int i = 0; i <= sides; i++)
                {
                    float a = i / (float)sides * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(a) * radius, y, Mathf.Sin(a) * radius));
                    normals.Add(n);
                }
                for (int i = 0; i < sides; i++)
                {
                    int a = center + 1 + i, b = a + 1;
                    Vector3 tn = Vector3.Cross(verts[a] - verts[center], verts[b] - verts[center]);
                    if (Vector3.Dot(tn, n) >= 0) { tris.Add(center); tris.Add(a); tris.Add(b); }
                    else { tris.Add(center); tris.Add(b); tris.Add(a); }
                }
            }
            Cap(height, Vector3.up);
            Cap(0f, Vector3.down);

            var mesh = new Mesh { name = $"Cylinder r{radius:0.##} h{height:0.##}" };
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Caja recta centrada en el origen (24 vértices, 12 triángulos, sombreado plano). Para
        /// detalles chicos (marcos, alféizares, cordones) donde el bisel no se nota y el
        /// <see cref="RoundedBox"/> costaría 9 veces más triángulos.
        /// </summary>
        public static Mesh Box(Vector3 size)
        {
            Vector3 h = size * 0.5f;
            var verts = new List<Vector3>(24);
            var normals = new List<Vector3>(24);
            var tris = new List<int>(36);
            for (int axis = 0; axis < 3; axis++)
            {
                int u = (axis + 1) % 3, v = (axis + 2) % 3;
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    var n = Vector3.zero;
                    n[axis] = sign;
                    int start = verts.Count;
                    for (int k = 0; k < 4; k++)
                    {
                        var p = Vector3.zero;
                        p[axis] = sign * h[axis];
                        p[u] = (k == 0 || k == 3 ? -1 : 1) * h[u];
                        p[v] = (k < 2 ? -1 : 1) * h[v];
                        verts.Add(p);
                        normals.Add(n);
                    }
                    AddQuad(tris, verts, n, start, start + 1, start + 2, start + 3);
                }
            }
            var mesh = new Mesh { name = $"Box {size.x:0.##}x{size.y:0.##}x{size.z:0.##}" };
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Cápsula vertical con base en y=0 y punta en y=height (normales suaves).
        /// <paramref name="rings"/> es la cantidad de anillos por media esfera (2–4 recomendado).
        /// Sirve para cuerpos de muñequitos (visitantes, jugadores del metegol).
        /// </summary>
        public static Mesh Capsule(int sides, int rings, float radius, float height)
        {
            float r = Mathf.Min(radius, height * 0.5f);
            int ringSteps = Mathf.Max(1, rings);
            float bottomCenter = r, topCenter = height - r;

            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var tris = new List<int>();
            int ringCount = 0;

            void Ring(float phi, float centerY)
            {
                for (int i = 0; i <= sides; i++)
                {
                    float theta = i / (float)sides * Mathf.PI * 2f;
                    var dir = new Vector3(Mathf.Cos(phi) * Mathf.Cos(theta), Mathf.Sin(phi), Mathf.Cos(phi) * Mathf.Sin(theta));
                    verts.Add(new Vector3(0f, centerY, 0f) + dir * r);
                    normals.Add(dir);
                }
                ringCount++;
            }

            // Media esfera inferior (del polo sur al ecuador) y superior (del ecuador al polo norte).
            // Los dos ecuadores duplicados forman el tramo cilíndrico.
            for (int k = 0; k <= ringSteps; k++) Ring(-Mathf.PI * 0.5f + Mathf.PI * 0.5f * k / ringSteps, bottomCenter);
            for (int k = 0; k <= ringSteps; k++) Ring(Mathf.PI * 0.5f * k / ringSteps, topCenter);

            int row = sides + 1;
            for (int k = 0; k < ringCount - 1; k++)
            {
                for (int i = 0; i < sides; i++)
                {
                    int a = k * row + i, b = a + 1, c = b + row, d = a + row;
                    Vector3 outward = normals[a] + normals[b] + normals[c] + normals[d];
                    AddQuad(tris, verts, outward, a, b, c, d);
                }
            }

            var mesh = new Mesh { name = $"Capsule r{radius:0.##} h{height:0.##}" };
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
