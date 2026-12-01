using System.Collections.Generic;
using UnityEngine;

namespace Dangerios
{
    public struct HouseSpec
    {
        public Vector3 pos;      // ground position of the footprint centre
        public float yaw;
        public float w, d;       // footprint (x, z). Front (door) faces local -z
        public int floors;       // 1 or 2
        public Color wall, roof;
        public bool annex;       // solid tan lean-to on the left side
        public bool workshop;    // workbench with metal sheet and hammer
    }

    /// <summary>
    /// Builds an enterable gabled house from boxes: walls with window/door openings, floors,
    /// stairs, roof, a bed and a food/water table on every floor, and a night lamp per floor.
    /// </summary>
    public static class HouseBuilder
    {
        public const float FloorH = 2.7f, T = 0.2f, Found = 0.15f, Slab = 0.2f;
        public static float FloorTop(int f) => Found + 0.02f + f * FloorH;

        struct Opening { public float cx, y, w, h; public bool door; }

        public static float DoorX(HouseSpec s) => s.w * 0.25f;

        public static GameObject Build(Transform parent, HouseSpec s, DayNightCycle cycle)
        {
            var root = new GameObject("House");
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(s.pos, Quaternion.Euler(0f, s.yaw, 0f));

            var mb = new MultiBatch();
            Material wall = Mats.Make("Wall", s.wall, 0.15f);
            Material roofM = Mats.Make("Roof", s.roof, 0.1f);
            Material trim = Mats.Trim, brick = Mats.Brick, wood = Mats.Wood, glass = Mats.Glass;

            float W = s.w, D = s.d;
            float wallTop = FloorTop(0) + s.floors * FloorH - 0.02f - 0.0f;
            float rise = W * 0.35f;
            float xl = -W / 2 + T, xr = W / 2 - T, zl = -D / 2 + T, zr = D / 2 - T;

            // Foundation and ground floor.
            mb[brick].AddBox(new Vector3(0f, Found / 2, 0f), new Vector3(W + 0.2f, Found, D + 0.2f));
            mb[wood].AddBox(new Vector3(0f, Found + 0.01f, 0f), new Vector3(W - 2 * T, 0.02f, D - 2 * T));

            // Walls.
            float doorX = DoorX(s);
            var front = new List<Opening>();
            var back = new List<Opening>();
            var left = new List<Opening>();
            var right = new List<Opening>();

            int nx = Mathf.Max(2, Mathf.RoundToInt(W / 2.8f));
            for (int f = 0; f < s.floors; f++)
            {
                float wy = FloorTop(f) + 0.9f;
                for (int i = 0; i < nx; i++)
                {
                    float cx = -W / 2 + (i + 0.5f) * W / nx;
                    back.Add(new Opening { cx = cx, y = wy, w = 0.9f, h = 1.2f });
                    if (Mathf.Abs(cx - doorX) < 1.5f) continue;
                    front.Add(new Opening { cx = cx, y = wy, w = 0.9f, h = 1.2f });
                }
                float sideLen = D - 2 * T;
                int nz = Mathf.Max(1, Mathf.RoundToInt(sideLen / 3.5f));
                for (int i = 0; i < nz; i++)
                {
                    float cx = -sideLen / 2 + (i + 0.5f) * sideLen / nz;
                    right.Add(new Opening { cx = cx, y = wy, w = 0.9f, h = 1.2f });
                    if (!(s.annex && f == 0)) left.Add(new Opening { cx = cx, y = wy, w = 0.9f, h = 1.2f });
                }
            }
            front.Add(new Opening { cx = doorX, y = 0f, w = 1.0f, h = FloorTop(0) + 2.1f, door = true });

            AddWall(mb, wall, trim, glass, new Vector3(0f, 0f, -D / 2 + T / 2), 0f, W, wallTop, front);
            AddWall(mb, wall, trim, glass, new Vector3(0f, 0f, D / 2 - T / 2), 0f, W, wallTop, back);
            AddWall(mb, wall, trim, glass, new Vector3(-W / 2 + T / 2, 0f, 0f), 90f, D - 2 * T, wallTop, left);
            AddWall(mb, wall, trim, glass, new Vector3(W / 2 - T / 2, 0f, 0f), 90f, D - 2 * T, wallTop, right);
            mb.Frame = Matrix4x4.identity;

            // Gable ends (with two small attic windows) and roof.
            foreach (float sz in new[] { -1f, 1f })
            {
                float z = sz * D / 2;
                Vector3 n = new Vector3(0f, 0f, sz);
                mb[wall].AddTri(new Vector3(-W / 2, wallTop, z), new Vector3(W / 2, wallTop, z), new Vector3(0f, wallTop + rise, z), n, true);
                foreach (float vx in new[] { -0.55f, 0.55f })
                {
                    Vector3 c = new Vector3(vx, wallTop + rise * 0.3f, z);
                    mb[trim].AddBox(c, new Vector3(0.7f, 0.7f, 0.06f));
                    mb[glass].AddBox(c, new Vector3(0.5f, 0.5f, 0.08f));
                }
            }
            AddGableRoof(mb[roofM], W, D, wallTop, rise, 0.4f);

            // Floors/ceilings. Two-storey houses get a stairwell along the left wall.
            float z0 = zl + 1.6f;
            const int steps = 15;
            const float run = 0.27f;
            float stepRise = FloorH / steps;
            float zEnd = z0 + steps * run;
            float holeX1 = xl + 1.2f;

            if (s.floors == 2)
            {
                float yTop = FloorTop(1);
                AddSlab(mb[wood], holeX1, xr, zl, zr, yTop);
                AddSlab(mb[wood], xl, holeX1, zl, z0, yTop);
                AddSlab(mb[wood], xl, holeX1, zEnd, zr, yTop);
                for (int i = 0; i < steps; i++)
                {
                    float h = (i + 1) * stepRise;
                    mb[wood].AddBox(new Vector3(xl + 0.5f, FloorTop(0) + h / 2, z0 + (i + 0.5f) * run), new Vector3(1.0f, h, run));
                }
            }
            AddSlab(mb[wall], xl, xr, zl, zr, wallTop);   // ceiling under the attic

            // Annex: a solid tan lean-to against the left wall.
            if (s.annex)
            {
                Material tan = Mats.Make("Annex", new Color(0.72f, 0.64f, 0.5f), 0.1f);
                mb[tan].AddBox(new Vector3(-W / 2 - 1.2f, 1.4f, 0f), new Vector3(2.4f, 2.8f, D - 2f));
                mb[trim].AddBox(new Vector3(-W / 2 - 1.2f, 2.84f, 0f), new Vector3(2.6f, 0.08f, D - 1.8f));
            }

            // Porch step.
            mb[brick].AddBox(new Vector3(doorX, 0.07f, -D / 2 - 0.45f), new Vector3(1.6f, 0.14f, 0.9f));

            var collide = new HashSet<Material> { wall, brick, wood, glass };   // trim is decorative
            mb.Build(root.transform, collide);

            // Per-floor furnishing and lighting.
            for (int f = 0; f < s.floors; f++)
            {
                float y = FloorTop(f);
                Props.MakeBed(root.transform, new Vector3(xr - 0.6f, y, zr - 1.1f));
                Props.MakePantry(root.transform, new Vector3(xl + 0.9f, y, zr - 0.4f));

                var lamp = new GameObject("Lamp");
                lamp.transform.SetParent(root.transform, false);
                lamp.transform.localPosition = new Vector3(0f, y + 2.2f, 0f);
                var light = lamp.AddComponent<Light>();
                light.type = LightType.Point;
                light.range = 8f;
                light.intensity = 1.3f;
                light.color = new Color(1f, 0.82f, 0.55f);
                light.shadows = LightShadows.None;
                cycle.RegisterLamp(light);
            }

            if (s.workshop) Props.MakeWorkbench(root.transform, new Vector3(xr - 0.5f, FloorTop(0), -0.8f));

            return root;
        }

        static void AddSlab(BoxBatch b, float x0, float x1, float z0, float z1, float topY)
        {
            if (x1 - x0 < 0.01f || z1 - z0 < 0.01f) return;
            b.AddBox(new Vector3((x0 + x1) / 2, topY - Slab / 2, (z0 + z1) / 2), new Vector3(x1 - x0, Slab, z1 - z0));
        }

        // Wall along local X (centre at 'center', bottom at y=0), rotated by yaw, with rectangular openings.
        static void AddWall(MultiBatch mb, Material wall, Material trim, Material glass,
                            Vector3 center, float yaw, float length, float height, List<Opening> openings)
        {
            mb.Frame = Matrix4x4.TRS(center, Quaternion.Euler(0f, yaw, 0f), Vector3.one);
            // Group openings into columns (stacked windows share cx), left to right.
            var columns = new SortedDictionary<float, List<Opening>>();
            foreach (var o in openings)
            {
                if (!columns.TryGetValue(o.cx, out var col)) columns[o.cx] = col = new List<Opening>();
                col.Add(o);
            }

            float x = -length / 2;
            foreach (var kv in columns)
            {
                var col = kv.Value;
                col.Sort((a, b) => a.y.CompareTo(b.y));
                float l = kv.Key - col[0].w / 2, r = kv.Key + col[0].w / 2;
                if (l > x) Piece(mb[wall], x, l, 0f, height);
                float y = 0f;
                foreach (var o in col)
                {
                    if (o.y > y) Piece(mb[wall], l, r, y, o.y);
                    y = o.y + o.h;
                }
                if (y < height) Piece(mb[wall], l, r, y, height);
                x = r;
            }
            if (x < length / 2) Piece(mb[wall], x, length / 2, 0f, height);

            foreach (var o in openings)
            {
                float cy = o.y + o.h / 2;
                var t = mb[trim];
                t.AddBox(new Vector3(o.cx, o.y + o.h + 0.04f, 0f), new Vector3(o.w + 0.16f, 0.08f, T + 0.06f));
                t.AddBox(new Vector3(o.cx - o.w / 2 - 0.04f, cy, 0f), new Vector3(0.08f, o.h, T + 0.06f));
                t.AddBox(new Vector3(o.cx + o.w / 2 + 0.04f, cy, 0f), new Vector3(0.08f, o.h, T + 0.06f));
                if (o.door) continue;
                t.AddBox(new Vector3(o.cx, o.y - 0.04f, 0f), new Vector3(o.w + 0.2f, 0.08f, T + 0.12f));
                t.AddBox(new Vector3(o.cx, cy, 0f), new Vector3(o.w, 0.04f, 0.05f));
                t.AddBox(new Vector3(o.cx, cy, 0f), new Vector3(0.04f, o.h, 0.05f));
                mb[glass].AddBox(new Vector3(o.cx, cy, 0f), new Vector3(o.w, o.h, 0.03f));
            }
        }

        static void Piece(BoxBatch b, float x0, float x1, float y0, float y1)
        {
            if (x1 - x0 < 0.001f || y1 - y0 < 0.001f) return;
            b.AddBox(new Vector3((x0 + x1) / 2, (y0 + y1) / 2, 0f), new Vector3(x1 - x0, y1 - y0, T));
        }

        // Ridge runs along Z. Both slopes double-sided so the eaves look right from below.
        static void AddGableRoof(BoxBatch b, float w, float d, float baseY, float rise, float overhang)
        {
            float hw = w / 2 + overhang, hd = d / 2 + overhang;
            float y0 = baseY - overhang * rise / (w / 2), y1 = baseY + rise;
            Vector3 nl = new Vector3(-(y1 - y0), hw, 0f).normalized;
            Vector3 nr = new Vector3(y1 - y0, hw, 0f).normalized;
            b.AddQuad(new Vector3(-hw, y0, -hd), new Vector3(-hw, y0, hd), new Vector3(0f, y1, hd), new Vector3(0f, y1, -hd), nl, true);
            b.AddQuad(new Vector3(hw, y0, -hd), new Vector3(hw, y0, hd), new Vector3(0f, y1, hd), new Vector3(0f, y1, -hd), nr, true);
        }
    }
}
