using System.Collections.Generic;
using UnityEngine;

namespace MadluRelic
{
    /// <summary>
    /// Builds simple faceted meshes in code: tapered cylinders, cones, boxes,
    /// blades, tori and spheres. Shapes are built along +Y (the weapon's length
    /// axis) and merged into one mesh per material.
    /// </summary>
    public sealed class MeshKit
    {
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<int> triangles = new List<int>();

        public bool IsEmpty => triangles.Count == 0;

        private void Tri(Vector3 a, Vector3 b, Vector3 c)
        {
            // Unshared vertices give the faceted, low-poly look and clean normals.
            // Each triangle is added with both windings, so every face is visible
            // whatever the game shader's culling, at a tiny cost for meshes this small.
            int i = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c);
            triangles.Add(i); triangles.Add(i + 1); triangles.Add(i + 2);
            vertices.Add(a); vertices.Add(c); vertices.Add(b);
            triangles.Add(i + 3); triangles.Add(i + 4); triangles.Add(i + 5);
        }

        private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Tri(a, b, c);
            Tri(a, c, d);
        }

        /// <summary>Tapered cylinder from y0 (radius r0) to y1 (radius r1). Use r = 0 for a cone point.</summary>
        public MeshKit Cylinder(float y0, float y1, float r0, float r1, int sides = 10,
                                Vector3 offset = default, bool capEnds = true)
        {
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides;
                float a1 = (i + 1) * Mathf.PI * 2f / sides;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
                Vector3 d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                Vector3 b0 = offset + new Vector3(0f, y0, 0f) + d0 * r0;
                Vector3 b1 = offset + new Vector3(0f, y0, 0f) + d1 * r0;
                Vector3 t0 = offset + new Vector3(0f, y1, 0f) + d0 * r1;
                Vector3 t1 = offset + new Vector3(0f, y1, 0f) + d1 * r1;
                Quad(b0, t0, t1, b1);
                if (capEnds && r0 > 0f) Tri(offset + new Vector3(0f, y0, 0f), b0, b1);
                if (capEnds && r1 > 0f) Tri(offset + new Vector3(0f, y1, 0f), t1, t0);
            }
            return this;
        }

        /// <summary>Axis-aligned box.</summary>
        public MeshKit Box(Vector3 center, Vector3 size)
        {
            Vector3 h = size * 0.5f;
            Vector3 p(float x, float y, float z) => center + new Vector3(x * h.x, y * h.y, z * h.z);
            Quad(p(-1, -1, -1), p(-1, 1, -1), p(1, 1, -1), p(1, -1, -1));
            Quad(p(1, -1, 1), p(1, 1, 1), p(-1, 1, 1), p(-1, -1, 1));
            Quad(p(-1, -1, 1), p(-1, 1, 1), p(-1, 1, -1), p(-1, -1, -1));
            Quad(p(1, -1, -1), p(1, 1, -1), p(1, 1, 1), p(1, -1, 1));
            Quad(p(-1, 1, -1), p(-1, 1, 1), p(1, 1, 1), p(1, 1, -1));
            Quad(p(-1, -1, 1), p(-1, -1, -1), p(1, -1, -1), p(1, -1, 1));
            return this;
        }

        /// <summary>
        /// Flat double-edged blade with a diamond cross-section, from y0 to a point at
        /// y1. width/thickness are at the base; it narrows toward the tip.
        /// </summary>
        public MeshKit Blade(float y0, float y1, float width, float thickness, float tipStart = 0.85f,
                             Vector3 offset = default, float lean = 0f)
        {
            float yTip = Mathf.Lerp(y0, y1, tipStart);
            float w = width * 0.5f, t = thickness * 0.5f;
            Vector3 O(float x, float y, float z) => offset + new Vector3(x + lean * (y - y0), y, z);
            // Cross-section: left edge, front ridge, right edge, back ridge.
            Vector3[] baseRing = { O(-w, y0, 0), O(0, y0, t), O(w, y0, 0), O(0, y0, -t) };
            Vector3[] midRing = { O(-w * 0.8f, yTip, 0), O(0, yTip, t * 0.8f), O(w * 0.8f, yTip, 0), O(0, yTip, -t * 0.8f) };
            Vector3 tip = O(0, y1, 0);
            for (int i = 0; i < 4; i++)
            {
                int j = (i + 1) % 4;
                Quad(baseRing[i], midRing[i], midRing[j], baseRing[j]);
                Tri(midRing[i], tip, midRing[j]);
            }
            Quad(baseRing[3], baseRing[2], baseRing[1], baseRing[0]);
            return this;
        }

        /// <summary>Torus whose ring lies in the plane given by normal, centred at center.</summary>
        public MeshKit Torus(Vector3 center, Vector3 normal, float radius, float tube,
                             int segments = 20, int sides = 6)
        {
            Quaternion rot = Quaternion.FromToRotation(Vector3.up, normal.normalized);
            Vector3 Point(int s, int k)
            {
                float u = s * Mathf.PI * 2f / segments;
                float v = k * Mathf.PI * 2f / sides;
                Vector3 ringDir = new Vector3(Mathf.Cos(u), 0f, Mathf.Sin(u));
                Vector3 local = ringDir * (radius + tube * Mathf.Cos(v)) + Vector3.up * (tube * Mathf.Sin(v));
                return center + rot * local;
            }
            for (int s = 0; s < segments; s++)
                for (int k = 0; k < sides; k++)
                    Quad(Point(s, k), Point(s + 1, k), Point(s + 1, k + 1), Point(s, k + 1));
            return this;
        }

        /// <summary>Low-poly sphere.</summary>
        public MeshKit Sphere(Vector3 center, float radius, int rings = 6, int sides = 10)
        {
            Vector3 P(int r, int s)
            {
                float lat = Mathf.PI * r / rings - Mathf.PI / 2f;
                float lon = s * Mathf.PI * 2f / sides;
                return center + new Vector3(Mathf.Cos(lat) * Mathf.Cos(lon), Mathf.Sin(lat), Mathf.Cos(lat) * Mathf.Sin(lon)) * radius;
            }
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < sides; s++)
                    Quad(P(r, s), P(r + 1, s), P(r + 1, s + 1), P(r, s + 1));
            return this;
        }

        public Mesh Build(string name)
        {
            Mesh mesh = new Mesh { name = name };
            if (vertices.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            // Simple planar UVs so shaders that sample textures still get valid coordinates.
            Vector2[] uv = new Vector2[vertices.Count];
            for (int i = 0; i < uv.Length; i++) uv[i] = new Vector2(vertices[i].x + vertices[i].z, vertices[i].y);
            mesh.uv = uv;
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
