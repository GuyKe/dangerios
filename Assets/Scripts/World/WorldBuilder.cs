using System.Collections.Generic;
using UnityEngine;

namespace Dangerios
{
    /// <summary>
    /// Generates the whole map at startup: a quiet, hazy suburb of pale houses on rolling
    /// grass hills with white picket fences, a water tower on the biggest hill, a dirt path
    /// and an empty road. Add it to a scene yourself, or let the bootstrap create it.
    /// </summary>
    public class WorldBuilder : MonoBehaviour
    {
        struct Plateau { public Vector2 c; public float r0, r1, y; }

        const float TerrainSize = 280f;
        const int TerrainRes = 160;
        const float RoadZ = -14f;
        static readonly Vector2 FlatCenter = new Vector2(8f, 0f);
        static readonly Vector2 TowerXZ = new Vector2(-12f, 72f);

        readonly List<Plateau> plateaus = new();
        Transform worldRoot;
        DayNightCycle cycle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (FindFirstObjectByType<WorldBuilder>() != null) return;
            new GameObject("Dangerios World").AddComponent<WorldBuilder>();
        }

        // ---------- terrain shape ----------

        static float Hill(float x, float z, float cx, float cz, float sigma, float amp)
        {
            float dx = x - cx, dz = z - cz;
            return amp * Mathf.Exp(-(dx * dx + dz * dz) / (2f * sigma * sigma));
        }

        float Raw(float x, float z)
        {
            float dMain = Vector2.Distance(new Vector2(x, z), FlatCenter);
            float hillMask = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(30f, 55f, dMain));
            float h = Hill(x, z, TowerXZ.x, TowerXZ.y, 28f, 24f)
                    + Hill(x, z, -62f, 28f, 22f, 13f)
                    + Hill(x, z, 75f, 62f, 30f, 10f);
            h *= hillMask;
            float noise = (Mathf.PerlinNoise(x * 0.02f + 31.7f, z * 0.02f + 11.3f) - 0.5f) * 1.6f
                        * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(8f, 30f, dMain));
            h += noise;
            float road = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(5f, 10f, Mathf.Abs(z - RoadZ)));
            return Mathf.Lerp(h, 0f, road);
        }

        float Height(float x, float z)
        {
            float h = Raw(x, z);
            var p2 = new Vector2(x, z);
            foreach (var p in plateaus)
            {
                float t = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(p.r0, p.r1, Vector2.Distance(p2, p.c)));
                h = Mathf.Lerp(h, p.y, t);
            }
            return h;
        }

        void AddPlateau(Vector2 c, float r0, float r1)
        {
            plateaus.Add(new Plateau { c = c, r0 = r0, r1 = r1, y = Raw(c.x, c.y) });
        }

        float PlateauY(Vector2 c)
        {
            foreach (var p in plateaus) if (p.c == c) return p.y;
            return Raw(c.x, c.y);
        }

        // ---------- layout ----------

        static HouseSpec[] Houses() => new[]
        {
            // The big cream house beside the spawn meadow (has the workshop).
            new HouseSpec { pos = new Vector3(8f, 0f, 6f), yaw = 0f, w = 7.5f, d = 8.5f, floors = 2,
                wall = new Color(0.93f, 0.87f, 0.60f), roof = new Color(0.33f, 0.28f, 0.27f), annex = true, workshop = true },
            // Small white house on the big hill.
            new HouseSpec { pos = new Vector3(-12f, 0f, 49f), yaw = 15f, w = 5.2f, d = 5.6f, floors = 1,
                wall = new Color(0.94f, 0.94f, 0.90f), roof = new Color(0.40f, 0.36f, 0.33f) },
            new HouseSpec { pos = new Vector3(34f, 0f, 14f), yaw = 8f, w = 7f, d = 8f, floors = 2,
                wall = new Color(0.72f, 0.82f, 0.88f), roof = new Color(0.30f, 0.30f, 0.34f) },
            new HouseSpec { pos = new Vector3(-34f, 0f, -4f), yaw = -10f, w = 6f, d = 7f, floors = 1,
                wall = new Color(0.90f, 0.80f, 0.74f), roof = new Color(0.45f, 0.30f, 0.26f) },
            new HouseSpec { pos = new Vector3(-58f, 0f, 24f), yaw = 30f, w = 5f, d = 5f, floors = 1,
                wall = new Color(0.95f, 0.95f, 0.93f), roof = new Color(0.35f, 0.35f, 0.38f) },
        };

        void Awake()
        {
            worldRoot = transform;

            var cycleGo = new GameObject("Day Night Cycle");
            cycleGo.transform.SetParent(transform, false);
            cycle = cycleGo.AddComponent<DayNightCycle>();

            var needsGo = new GameObject("Player Needs");
            needsGo.transform.SetParent(transform, false);
            needsGo.AddComponent<PlayerNeeds>();

            var houses = Houses();
            for (int i = 0; i < houses.Length; i++)
            {
                var c = new Vector2(houses[i].pos.x, houses[i].pos.z);
                float r0 = Mathf.Max(houses[i].w, houses[i].d) / 2f + 3.5f;
                AddPlateau(c, r0, r0 + 7f);
            }
            AddPlateau(TowerXZ, 4f, 12f);

            BuildTerrain();

            var houseRoots = new Transform[houses.Length];
            for (int i = 0; i < houses.Length; i++)
            {
                houses[i].pos.y = PlateauY(new Vector2(houses[i].pos.x, houses[i].pos.z));
                houseRoots[i] = HouseBuilder.Build(transform, houses[i], cycle).transform;
            }

            BuildTower(new Vector3(TowerXZ.x, PlateauY(TowerXZ), TowerXZ.y));
            BuildFences();
            BuildPathsAndRoad(houses, houseRoots);

            StartCoroutine(PlaceRig());
        }

        // ---------- terrain ----------

        void BuildTerrain()
        {
            int n = TerrainRes, stride = n + 1;
            var v = new Vector3[stride * stride];
            var uv = new Vector2[v.Length];
            var tris = new int[n * n * 6];
            for (int z = 0; z <= n; z++)
            for (int x = 0; x <= n; x++)
            {
                float px = ((float)x / n - 0.5f) * TerrainSize;
                float pz = ((float)z / n - 0.5f) * TerrainSize;
                int i = z * stride + x;
                v[i] = new Vector3(px, Height(px, pz), pz);
                uv[i] = new Vector2(px, pz);
            }
            int t = 0;
            for (int z = 0; z < n; z++)
            for (int x = 0; x < n; x++)
            {
                int i = z * stride + x;
                tris[t++] = i; tris[t++] = i + stride; tris[t++] = i + 1;
                tris[t++] = i + 1; tris[t++] = i + stride; tris[t++] = i + stride + 1;
            }
            var mesh = new Mesh { name = "Terrain" };
            mesh.vertices = v; mesh.uv = uv; mesh.triangles = tris;
            mesh.RecalculateNormals(); mesh.RecalculateBounds();

            var go = new GameObject("Terrain");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = Mats.Grass;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;

            // Endless-looking ground just below the terrain edge (the fog hides the seam).
            var far = GameObject.CreatePrimitive(PrimitiveType.Quad);
            far.name = "Far Ground";
            Destroy(far.GetComponent<Collider>());
            far.transform.SetParent(transform, false);
            far.transform.SetPositionAndRotation(new Vector3(0f, -0.4f, 0f), Quaternion.Euler(90f, 0f, 0f));
            far.transform.localScale = new Vector3(4000f, 4000f, 1f);
            far.GetComponent<Renderer>().sharedMaterial = Mats.Make("FarGround", new Color(0.33f, 0.45f, 0.27f), 0.02f);
        }

        // ---------- water tower ----------

        void BuildTower(Vector3 b)
        {
            var go = new GameObject("Water Tower");
            go.transform.SetParent(transform, false);
            go.transform.position = b;

            var mb = new MultiBatch();
            var mat = Mats.Tower;
            foreach (float x in new[] { -1.6f, 1.6f })
            foreach (float z in new[] { -1.6f, 1.6f })
                mb[mat].AddBox(new Vector3(x, 5f, z), new Vector3(0.25f, 10f, 0.25f));
            foreach (float y in new[] { 3f, 6f, 9f })
            {
                mb[mat].AddBox(new Vector3(0f, y, -1.6f), new Vector3(3.45f, 0.12f, 0.12f));
                mb[mat].AddBox(new Vector3(0f, y, 1.6f), new Vector3(3.45f, 0.12f, 0.12f));
                mb[mat].AddBox(new Vector3(-1.6f, y, 0f), new Vector3(0.12f, 0.12f, 3.45f));
                mb[mat].AddBox(new Vector3(1.6f, y, 0f), new Vector3(0.12f, 0.12f, 3.45f));
            }
            mb.Build(go.transform, new[] { mat });

            var tank = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            tank.name = "Tank";
            Destroy(tank.GetComponent<Collider>());
            tank.transform.SetParent(go.transform, false);
            tank.transform.localPosition = new Vector3(0f, 11.1f, 0f);
            tank.transform.localScale = new Vector3(4.4f, 1.1f, 4.4f);
            tank.GetComponent<Renderer>().sharedMaterial = mat;

            var cap = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            cap.name = "Tank Cap";
            Destroy(cap.GetComponent<Collider>());
            cap.transform.SetParent(go.transform, false);
            cap.transform.localPosition = new Vector3(0f, 12.2f, 0f);
            cap.transform.localScale = new Vector3(4.4f, 1.8f, 4.4f);
            cap.GetComponent<Renderer>().sharedMaterial = mat;
        }

        // ---------- fences ----------

        void BuildFences()
        {
            var mb = new MultiBatch();
            AddFence(mb, new Vector2(-6f, -4f), new Vector2(-6f, 34f));
            AddFence(mb, new Vector2(-6f, 34f), new Vector2(-22f, 38f));
            AddFence(mb, new Vector2(22f, -6f), new Vector2(22f, 30f));
            var go = new GameObject("Fences");
            go.transform.SetParent(transform, false);
            mb.Build(go.transform, new[] { Mats.Fence });
        }

        void AddFence(MultiBatch mb, Vector2 a, Vector2 b)
        {
            var batch = mb[Mats.Fence];
            Vector2 dir2 = (b - a).normalized;
            float len = Vector2.Distance(a, b);
            float yaw = Mathf.Atan2(dir2.x, dir2.y) * Mathf.Rad2Deg;
            const float step = 0.2f;
            float sincePost = 99f;
            for (float d = 0f; d <= len; d += step)
            {
                Vector2 p = a + dir2 * d;
                float gy = Height(p.x, p.y);
                batch.AddBox(new Vector3(p.x, gy + 0.45f, p.y), new Vector3(0.09f, 0.9f, 0.03f), yaw);
                batch.AddBox(new Vector3(p.x, gy + 0.25f, p.y), new Vector3(0.03f, 0.06f, step + 0.02f), yaw);
                batch.AddBox(new Vector3(p.x, gy + 0.7f, p.y), new Vector3(0.03f, 0.06f, step + 0.02f), yaw);
                sincePost += step;
                if (sincePost >= 2f)
                {
                    sincePost = 0f;
                    batch.AddBox(new Vector3(p.x, gy + 0.5f, p.y), new Vector3(0.12f, 1.0f, 0.12f), yaw);
                }
            }
        }

        // ---------- paths and road ----------

        void BuildPathsAndRoad(HouseSpec[] houses, Transform[] roots)
        {
            var mb = new MultiBatch();

            // Dirt track from the meadow, past the hill house, up to the tower.
            Vector3 door = roots[1].TransformPoint(new Vector3(HouseBuilder.DoorX(houses[1]), 0f, -houses[1].d / 2 - 1.2f));
            var pts = new List<Vector3>();
            AddSway(pts, new Vector2(-2f, 14f), new Vector2(door.x, door.z), 18);
            AddSway(pts, new Vector2(door.x, door.z), new Vector2(TowerXZ.x + 2f, TowerXZ.y - 6f), 18);
            mb[Mats.Dirt].AddRibbon(pts, 1.5f);

            // Short walks to each front door.
            for (int i = 0; i < houses.Length; i++)
            {
                Vector3 d0 = roots[i].TransformPoint(new Vector3(HouseBuilder.DoorX(houses[i]), 0f, -houses[i].d / 2 - 0.9f));
                Vector3 d1 = roots[i].TransformPoint(new Vector3(HouseBuilder.DoorX(houses[i]), 0f, -houses[i].d / 2 - 5f));
                var walk = new List<Vector3>();
                AddSway(walk, new Vector2(d1.x, d1.z), new Vector2(d0.x, d0.z), 6, 0f);
                mb[Mats.Dirt].AddRibbon(walk, 1.2f);
            }

            // Empty road with a dashed centre line.
            var road = new List<Vector3>();
            for (float x = -130f; x <= 130f; x += 5f) road.Add(new Vector3(x, Height(x, RoadZ) + 0.03f, RoadZ));
            mb[Mats.Road].AddRibbon(road, 6f);
            for (float x = -128f; x < 128f; x += 6f)
            {
                var dash = new List<Vector3>
                {
                    new Vector3(x, Height(x, RoadZ) + 0.05f, RoadZ),
                    new Vector3(x + 2.5f, Height(x + 2.5f, RoadZ) + 0.05f, RoadZ),
                };
                mb[Mats.RoadLine].AddRibbon(dash, 0.15f);
            }

            var go = new GameObject("Paths");
            go.transform.SetParent(transform, false);
            mb.Build(go.transform);
        }

        void AddSway(List<Vector3> pts, Vector2 a, Vector2 b, int count, float sway = 2.5f)
        {
            Vector2 dir = (b - a).normalized;
            Vector2 side = new Vector2(-dir.y, dir.x);
            for (int i = 0; i <= count; i++)
            {
                float t = (float)i / count;
                Vector2 p = Vector2.Lerp(a, b, t) + side * (Mathf.Sin(t * Mathf.PI * 2f) * sway * Mathf.Sin(t * Mathf.PI));
                pts.Add(new Vector3(p.x, Height(p.x, p.y) + 0.05f, p.y));
            }
        }

        // ---------- player ----------

        System.Collections.IEnumerator PlaceRig()
        {
            yield return null;   // let the XR rig initialise
            var cam = Camera.main;
            if (cam == null)
            {
                Debug.LogWarning("Dangerios: no Main Camera / XR rig found in the scene. Add an XR Origin to play.");
                yield break;
            }
            Transform rig = cam.transform.root;
            var cc = rig.GetComponentInChildren<CharacterController>();
            if (cc != null) cc.enabled = false;
            Vector3 spawn = new Vector3(0f, Height(0f, -7f) + 0.05f, -7f);
            rig.SetPositionAndRotation(spawn, Quaternion.identity);
            if (cc != null) cc.enabled = true;
        }
    }
}
