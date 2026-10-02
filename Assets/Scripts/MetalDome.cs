using UnityEngine;

namespace Dangerios
{
    /// <summary>
    /// A flat sheet of metal that gets hammered into a dome. Each hit pushes nearby
    /// vertices toward the target dome profile; progress is how close the sheet is to it.
    /// Attach to an object with MeshFilter, MeshRenderer and MeshCollider.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshCollider))]
    public class MetalDome : MonoBehaviour
    {
        [SerializeField] int resolution = 32;
        [SerializeField] float radius = 0.15f;       // metres, sheet radius
        [SerializeField] float domeHeight = 0.09f;   // metres, final dome height
        [SerializeField] float hitRadius = 0.04f;    // area affected per hit
        [SerializeField] float strengthPerMetrePerSecond = 0.06f;
        [SerializeField] float maxStrengthPerHit = 0.35f;

        public float Progress { get; private set; }
        public bool Finished => Progress >= 0.95f;
        public event System.Action<float> ProgressChanged;
        public event System.Action Completed;

        Mesh mesh;
        Vector3[] verts;
        float[] target;     // target Y per vertex
        float[] current;    // current Y per vertex (0 = flat)
        MeshCollider meshCollider;
        bool completedFired;

        void Awake()
        {
            meshCollider = GetComponent<MeshCollider>();
            Build();
        }

        void Build()
        {
            int n = resolution + 1;
            verts = new Vector3[n * n];
            target = new float[n * n];
            current = new float[n * n];
            var uv = new Vector2[n * n];
            var tris = new int[resolution * resolution * 6];

            for (int z = 0; z < n; z++)
            for (int x = 0; x < n; x++)
            {
                int i = z * n + x;
                float px = ((float)x / resolution - 0.5f) * 2f * radius;
                float pz = ((float)z / resolution - 0.5f) * 2f * radius;
                verts[i] = new Vector3(px, 0f, pz);
                uv[i] = new Vector2((float)x / resolution, (float)z / resolution);
                float r = Mathf.Sqrt(px * px + pz * pz) / radius;
                target[i] = r < 1f ? domeHeight * Mathf.Sqrt(1f - r * r) : 0f;
            }

            int t = 0;
            for (int z = 0; z < resolution; z++)
            for (int x = 0; x < resolution; x++)
            {
                int i = z * n + x;
                tris[t++] = i; tris[t++] = i + n; tris[t++] = i + 1;
                tris[t++] = i + 1; tris[t++] = i + n; tris[t++] = i + n + 1;
            }

            mesh = new Mesh { name = "MetalDome" };
            mesh.vertices = verts;
            mesh.uv = uv;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            GetComponent<MeshFilter>().sharedMesh = mesh;
            meshCollider.sharedMesh = mesh;
            RecomputeProgress();
        }

        /// <summary>Called by the hammer with a world-space hit point and impact speed (m/s).</summary>
        public void Hit(Vector3 worldPoint, float impactSpeed)
        {
            if (Finished) return;
            Vector3 local = transform.InverseTransformPoint(worldPoint);
            float strength = Mathf.Min(impactSpeed * strengthPerMetrePerSecond, maxStrengthPerHit);
            float r2 = hitRadius * hitRadius;

            for (int i = 0; i < verts.Length; i++)
            {
                float dx = verts[i].x - local.x, dz = verts[i].z - local.z;
                float d2 = dx * dx + dz * dz;
                if (d2 > r2) continue;
                float falloff = 1f - d2 / r2;
                current[i] = Mathf.MoveTowards(current[i], target[i], strength * falloff * domeHeight);
                verts[i].y = current[i];
            }

            mesh.vertices = verts;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            meshCollider.sharedMesh = null;   // force physics rebuild
            meshCollider.sharedMesh = mesh;
            RecomputeProgress();
        }

        void RecomputeProgress()
        {
            float err = 0f, max = 0f;
            for (int i = 0; i < current.Length; i++)
            {
                err += Mathf.Abs(target[i] - current[i]);
                max += target[i];
            }
            Progress = max > 0f ? 1f - err / max : 1f;
            ProgressChanged?.Invoke(Progress);
            if (Finished && !completedFired) { completedFired = true; Completed?.Invoke(); }
        }
    }
}
