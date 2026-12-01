using System.Collections.Generic;
using UnityEngine;

namespace Dangerios
{
    /// <summary>Accumulates boxes/quads/triangles into one mesh (one draw call per material).</summary>
    public class BoxBatch
    {
        readonly List<Vector3> verts = new();
        readonly List<Vector2> uvs = new();
        readonly List<int> tris = new();

        /// <summary>Transform applied to everything added (rotation + translation only).</summary>
        public Matrix4x4 Frame = Matrix4x4.identity;

        Vector3 P(Vector3 p) => Frame.MultiplyPoint3x4(p);
        Vector3 N(Vector3 n) => Frame.MultiplyVector(n);

        static Vector2 PlanarUV(Vector3 p, Vector3 n)
        {
            Vector3 a = new Vector3(Mathf.Abs(n.x), Mathf.Abs(n.y), Mathf.Abs(n.z));
            if (a.y >= a.x && a.y >= a.z) return new Vector2(p.x, p.z);
            if (a.x >= a.z) return new Vector2(p.z, p.y);
            return new Vector2(p.x, p.y);
        }

        // Points are already in batch space. 'normal' is the wanted facing direction.
        void QuadRaw(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
        {
            // Unity front faces are clockwise: front normal = cross(b-a, c-a).
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), normal) < 0f) { var t = b; b = d; d = t; }
            int i = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
            uvs.Add(PlanarUV(a, normal)); uvs.Add(PlanarUV(b, normal));
            uvs.Add(PlanarUV(c, normal)); uvs.Add(PlanarUV(d, normal));
            tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
            tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
        }

        void TriRaw(Vector3 a, Vector3 b, Vector3 c, Vector3 normal)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), normal) < 0f) { var t = b; b = c; c = t; }
            int i = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c);
            uvs.Add(PlanarUV(a, normal)); uvs.Add(PlanarUV(b, normal)); uvs.Add(PlanarUV(c, normal));
            tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
        }

        public void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, bool doubleSided = false)
        {
            QuadRaw(P(a), P(b), P(c), P(d), N(normal));
            if (doubleSided) QuadRaw(P(a), P(b), P(c), P(d), -N(normal));
        }

        public void AddTri(Vector3 a, Vector3 b, Vector3 c, Vector3 normal, bool doubleSided = false)
        {
            TriRaw(P(a), P(b), P(c), N(normal));
            if (doubleSided) TriRaw(P(a), P(b), P(c), -N(normal));
        }

        static readonly Vector3[] Axes = { Vector3.right, Vector3.up, Vector3.forward };

        public void AddBox(Vector3 center, Vector3 size, float yaw = 0f)
        {
            var rot = Quaternion.Euler(0f, yaw, 0f);
            Vector3 h = size * 0.5f;
            for (int a = 0; a < 3; a++)
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 n = Axes[a] * s;
                Vector3 u = Axes[(a + 1) % 3], v = Axes[(a + 2) % 3];
                float hn = h[a], hu = h[(a + 1) % 3], hv = h[(a + 2) % 3];
                Vector3 c = n * hn;
                Vector3 p0 = c - u * hu - v * hv, p1 = c + u * hu - v * hv;
                Vector3 p2 = c + u * hu + v * hv, p3 = c - u * hu + v * hv;
                QuadRaw(P(center + rot * p0), P(center + rot * p1), P(center + rot * p2), P(center + rot * p3), N(rot * n));
            }
        }

        /// <summary>Flat strip following a polyline (points carry their own height).</summary>
        public void AddRibbon(IList<Vector3> pts, float width)
        {
            for (int i = 0; i < pts.Count - 1; i++)
            {
                Vector3 dir = pts[i + 1] - pts[i]; dir.y = 0f;
                if (dir.sqrMagnitude < 1e-6f) continue;
                Vector3 r = Vector3.Cross(Vector3.up, dir.normalized) * (width * 0.5f);
                AddQuad(pts[i] - r, pts[i] + r, pts[i + 1] + r, pts[i + 1] - r, Vector3.up);
            }
        }

        public Mesh ToMesh(string name)
        {
            var m = new Mesh { name = name, indexFormat = verts.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }

    /// <summary>One BoxBatch per material; Build() turns each into a child object.</summary>
    public class MultiBatch
    {
        readonly Dictionary<Material, BoxBatch> map = new();
        Matrix4x4 frame = Matrix4x4.identity;

        public Matrix4x4 Frame { get => frame; set => frame = value; }

        public BoxBatch this[Material m]
        {
            get
            {
                if (!map.TryGetValue(m, out var b)) map[m] = b = new BoxBatch();
                b.Frame = frame;
                return b;
            }
        }

        public void Build(Transform parent, ICollection<Material> withCollider = null)
        {
            foreach (var kv in map)
            {
                var go = new GameObject(kv.Key.name);
                go.transform.SetParent(parent, false);
                var mesh = kv.Value.ToMesh(kv.Key.name);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = kv.Key;
                if (withCollider != null && withCollider.Contains(kv.Key))
                    go.AddComponent<MeshCollider>().sharedMesh = mesh;
            }
        }
    }
}
