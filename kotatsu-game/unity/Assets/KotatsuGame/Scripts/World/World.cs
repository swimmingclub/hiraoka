using System.Collections.Generic;
using UnityEngine;

namespace KotatsuGame
{
    /// <summary>
    /// One seamless world. The house and its yard (|x|,|z| &lt; 30 m) are hand-placed; everything beyond is
    /// generated in square rings whose cells get bigger the further you go:
    /// ring 1: 30 m residential lots, ring 2: 100 m town blocks (schools, shops...),
    /// ring 3: 500 m city blocks (towers), ring 4: 2.5 km countryside (mountains, castles...), forever.
    /// Cells stream in and out around the kotatsu. Swallowed objects stay swallowed when you come back.
    /// </summary>
    public class World : MonoBehaviour
    {
        public static World I;

        public struct Ring { public float inner, outer, cell; public Ring(float i, float o, float c) { inner = i; outer = o; cell = c; } }

        public const int HomeRing = 7;

        public static readonly Ring[] Rings =
        {
            new Ring(30f, 300f, 30f),
            new Ring(300f, 1500f, 100f),
            new Ring(1500f, 7500f, 500f),
            new Ring(7500f, 1e9f, 2500f),
        };

        public const float HomeHalf = 30f;
        public static readonly Rect HouseRect = new Rect(-13f, -9f, 26f, 18f);
        public static readonly Vector3 StartPos = new Vector3(-0.5f, 0f, -4.5f);

        public Transform Dynamic { get; private set; }
        public readonly List<Transform> houseWalls = new List<Transform>();

        Transform cellsRoot, homeRoot, ground;
        readonly Dictionary<long, GameObject> cells = new Dictionary<long, GameObject>();
        readonly HashSet<long> gone = new HashSet<long>();
        readonly List<long> toRemove = new List<long>();
        readonly List<KeyValuePair<float, long>> wanted = new List<KeyValuePair<float, long>>();
        float streamT;
        int debrisCount;

        public static World Create()
        {
            var go = new GameObject("World");
            var w = go.AddComponent<World>();
            I = w;
            w.cellsRoot = new GameObject("Cells").transform;
            w.cellsRoot.SetParent(go.transform, false);
            w.Dynamic = new GameObject("Dynamic").transform;
            w.Dynamic.SetParent(go.transform, false);

            var pb = new PB().Box(0, -0.05f, 0, 1f, 0.05f, 1f, Factory.Grass);
            w.ground = pb.Make("Ground", go.transform, Vector3.zero, 0f, "ground", false).transform;
            w.ground.GetComponentInChildren<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return w;
        }

        public void MarkGone(long id) { if (id >= 0) gone.Add(id); }

        public void ResetWorld()
        {
            foreach (var kv in cells) if (kv.Value) Destroy(kv.Value);
            cells.Clear();
            gone.Clear();
            for (int i = Dynamic.childCount - 1; i >= 0; i--) Destroy(Dynamic.GetChild(i).gameObject);
            if (homeRoot) Destroy(homeRoot.gameObject);
            houseWalls.Clear();
            debrisCount = 0;
            homeRoot = new GameObject("Home").transform;
            homeRoot.SetParent(transform, false);
            HomeBuilder.Build(homeRoot, this);
            streamT = 0f;
        }

        void Update()
        {
            var k = KotatsuController.I;
            if (k == null) return;
            var p = k.transform.position;
            float view = k.ViewRadius;
            float gs = view * 3f;
            ground.position = new Vector3(Mathf.Round(p.x / 10f) * 10f, 0f, Mathf.Round(p.z / 10f) * 10f);
            ground.localScale = new Vector3(gs, 1f, gs);

            CutawayWalls(p, k.Size);

            streamT -= Time.deltaTime;
            if (streamT <= 0f)
            {
                streamT = 0.3f;
                Stream(p, view, k.Size);
            }
            // spawn at most one cell per frame to avoid hitches
            if (wanted.Count > 0)
            {
                var key = wanted[wanted.Count - 1].Value;
                wanted.RemoveAt(wanted.Count - 1);
                if (!cells.ContainsKey(key)) cells[key] = BuildCell(key, k.Size);
            }
        }

        /// <summary>Lower the house walls between the camera and the kotatsu so you can always see it.</summary>
        void CutawayWalls(Vector3 p, float size)
        {
            if (houseWalls.Count == 0) return;
            bool near = HouseRect.Contains(new Vector2(p.x, p.z)) || Mathf.Abs(p.x) < 18f && Mathf.Abs(p.z) < 14f;
            for (int i = houseWalls.Count - 1; i >= 0; i--)
            {
                var t = houseWalls[i];
                if (t == null) { houseWalls.RemoveAt(i); continue; }
                var v = t.childCount > 0 ? t.GetChild(0) : null;
                if (v == null) continue;
                var wp = t.position;
                bool cut = near && wp.z < p.z + 0.5f && wp.z > p.z - 7f && Mathf.Abs(wp.x - p.x) < 7f;
                float target = cut ? 0.12f : 1f;
                var s = v.localScale;
                s.y = Mathf.MoveTowards(s.y, target, Time.deltaTime * 4f);
                v.localScale = s;
            }
        }

        // ring (3 bits) | i (20 bits) | j (20 bits). Ids of objects in a cell are (key << 12) + index.
        public static long Key(int ring, int i, int j) => ((long)ring << 40) | ((long)(i + 0x80000) << 20) | (long)(j + 0x80000);
        static void Unkey(long key, out int ring, out int i, out int j)
        {
            ring = (int)(key >> 40);
            i = (int)((key >> 20) & 0xFFFFF) - 0x80000;
            j = (int)(key & 0xFFFFF) - 0x80000;
        }

        static float Cheb(float x, float z) => Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));

        void Stream(Vector3 p, float view, float size)
        {
            wanted.Clear();
            for (int r = 0; r < Rings.Length; r++)
            {
                var ring = Rings[r];
                float c = ring.cell;
                int i0 = Mathf.FloorToInt((p.x - view) / c), i1 = Mathf.FloorToInt((p.x + view) / c);
                int j0 = Mathf.FloorToInt((p.z - view) / c), j1 = Mathf.FloorToInt((p.z + view) / c);
                if ((i1 - i0) * (j1 - j0) > 400) continue;
                for (int i = i0; i <= i1; i++)
                    for (int j = j0; j <= j1; j++)
                    {
                        float x0 = i * c, z0 = j * c;
                        // ring membership: the cell must lie fully inside [inner, outer] (Chebyshev distance)
                        float minC = Mathf.Max(DistTo0(x0, x0 + c), DistTo0(z0, z0 + c));
                        float maxC = Mathf.Max(Mathf.Max(Mathf.Abs(x0), Mathf.Abs(x0 + c)), Mathf.Max(Mathf.Abs(z0), Mathf.Abs(z0 + c)));
                        if (minC < ring.inner - 0.01f || maxC > ring.outer + 0.01f) continue;
                        float d = RectDist(p, x0, z0, c);
                        if (d > view) continue;
                        long key = Key(r, i, j);
                        if (!cells.ContainsKey(key)) wanted.Add(new KeyValuePair<float, long>(-d, key));
                    }
            }
            wanted.Sort((a, b) => a.Key.CompareTo(b.Key)); // nearest last

            toRemove.Clear();
            foreach (var kv in cells)
            {
                Unkey(kv.Key, out int r, out int i, out int j);
                float c = Rings[r].cell;
                if (RectDist(p, i * c, j * c, c) > view * 1.4f + c * 0.25f) toRemove.Add(kv.Key);
            }
            foreach (var key in toRemove)
            {
                if (cells[key]) Destroy(cells[key]);
                cells.Remove(key);
            }
        }

        static float DistTo0(float a, float b) => a <= 0f && b >= 0f ? 0f : Mathf.Min(Mathf.Abs(a), Mathf.Abs(b));

        static float RectDist(Vector3 p, float x0, float z0, float c)
        {
            float dx = Mathf.Max(x0 - p.x, 0f, p.x - (x0 + c));
            float dz = Mathf.Max(z0 - p.z, 0f, p.z - (z0 + c));
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        GameObject BuildCell(long key, float size)
        {
            Unkey(key, out int r, out int i, out int j);
            float c = Rings[r].cell;
            var root = new GameObject("cell" + r + "_" + i + "_" + j);
            root.transform.SetParent(cellsRoot, false);
            var ctx = new CellGen.Ctx
            {
                root = root.transform,
                rng = new System.Random(unchecked((int)(key * 2654435761L) ^ 0x5bd1e995)),
                baseId = key << 12,
                gone = gone,
                minBulk = size * 0.03f,
                x0 = i * c,
                z0 = j * c,
                cell = c,
                ring = r,
            };
            CellGen.Generate(ctx);
            return root;
        }

        public string ZoneName(Vector3 p) => ZoneNames[ZoneIndex(p)];

        public static readonly string[] ZoneNames = { "我が家の居間", "我が家の庭", "ご近所", "住宅街", "学校のある町", "ビル街", "日本のどこか" };

        public static int ZoneIndex(Vector3 p)
        {
            float d = Cheb(p.x, p.z);
            if (d > 7500f) return 6;
            if (d > 1500f) return 5;
            if (d > 300f) return 4;
            if (d > 120f) return 3;
            if (d > HomeHalf) return 2;
            if (!HouseRect.Contains(new Vector2(p.x, p.z))) return 1;
            return 0;
        }

        public static void SpawnDebris(Transform parent, Vector3 pos, Vector3 size, Color c, Vector3 vel)
        {
            var w = I;
            if (w != null)
            {
                w.debrisCount++;
                if (w.Dynamic.childCount > 400)
                {
                    for (int i = 0; i < w.Dynamic.childCount; i++)
                    {
                        var old = w.Dynamic.GetChild(i).GetComponent<Prop>();
                        if (old != null && old.kind == PropKind.Debris && !old.gone) { old.gone = true; Destroy(old.gameObject); break; }
                    }
                }
            }
            var pb = new PB().BoxC(Vector3.zero, Vector3.one, c);
            var go = pb.Make("がれき", parent, pos, Random.Range(0f, 360f), "debris" + ColorUtility.ToHtmlStringRGB(c), true, true);
            go.transform.localScale = size;
            var p = go.AddComponent<Prop>();
            p.displayName = "がれき";
            p.bulk = Mathf.Max(size.x, size.y, size.z);
            p.kind = PropKind.Debris;
            p.col = go.GetComponent<Collider>();
            p.visual = go.transform.Find("v");
            p.debrisColor = c;
            var d = go.AddComponent<Debris>();
            d.vel = vel;
            d.spin = Random.insideUnitSphere * 600f;
            d.half = size.y * 0.5f;
            d.gravity = 20f * Mathf.Sqrt(Mathf.Max(1f, p.bulk));
        }
    }
}
