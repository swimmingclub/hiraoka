using System.Collections.Generic;
using UnityEngine;

namespace KotatsuGame
{
    /// <summary>One hand-made stage: what to build, where the kotatsu starts, and when it is cleared.</summary>
    public class StageDef
    {
        public string title;          // "ステージ1"
        public string name;           // "デカい家"
        public Vector3 start;
        public Rect area;             // floor area
        public float maxRpm = 2000f;  // the top of this stage: full speed, full flames
        public System.Action<Stage> build;
    }

    /// <summary>The list of stages. Add new hand-made stages here.</summary>
    public static class Stages
    {
        public static readonly StageDef[] All =
        {
            new StageDef
            {
                title = "ステージ1", name = "デカい家",
                start = HomeBuilder.StartPos, area = HomeBuilder.HouseRect, maxRpm = 2000f,
                build = HomeBuilder.Build,
            },
        };
    }

    /// <summary>
    /// Holds the stage that is being played: builds it, counts what is left to swallow,
    /// lowers walls that hide the kotatsu, and keeps flying debris in check.
    /// </summary>
    public class Stage : MonoBehaviour
    {
        public static Stage I;

        public StageDef Def { get; private set; }
        public Transform Root { get; private set; }
        public Transform Dynamic { get; private set; }
        public readonly List<Transform> walls = new List<Transform>();

        /// <summary>Things placed in the stage (furniture, people, family...). Walls and debris don't count.</summary>
        public int Total { get; private set; }
        public int Eaten { get; private set; }
        public float Progress => Total > 0 ? (float)Eaten / Total : 0f;

        public static Stage Create()
        {
            var go = new GameObject("Stage");
            var s = go.AddComponent<Stage>();
            I = s;
            return s;
        }

        public void Load(StageDef def)
        {
            if (Root) Destroy(Root.gameObject);
            if (Dynamic) Destroy(Dynamic.gameObject);
            walls.Clear();
            Def = def;
            Root = new GameObject(def.title).transform;
            Root.SetParent(transform, false);
            Dynamic = new GameObject("Dynamic").transform;
            Dynamic.SetParent(transform, false);
            def.build(this);

            Total = 0;
            Eaten = 0;
            foreach (var p in Root.GetComponentsInChildren<Prop>())
            {
                if (p.kind == PropKind.Wall || p.kind == PropKind.Debris) continue;
                p.counted = true;
                Total++;
            }
        }

        public void OnEaten(Prop p) { if (p.counted) Eaten++; }

        void Update()
        {
            var k = KotatsuController.I;
            if (k != null && Def != null) CutawayWalls(k.transform.position);
        }

        /// <summary>Lower the walls between the camera and the kotatsu so you can always see it.</summary>
        void CutawayWalls(Vector3 p)
        {
            for (int i = walls.Count - 1; i >= 0; i--)
            {
                var t = walls[i];
                if (t == null) { walls.RemoveAt(i); continue; }
                var v = t.childCount > 0 ? t.GetChild(0) : null;
                if (v == null) continue;
                var wp = t.position;
                bool cut = wp.z < p.z + 0.5f && wp.z > p.z - 7f && Mathf.Abs(wp.x - p.x) < 7f;
                var s = v.localScale;
                s.y = Mathf.MoveTowards(s.y, cut ? 0.12f : 1f, Time.deltaTime * 4f);
                v.localScale = s;
            }
        }

        public static void SpawnDebris(Transform parent, Vector3 pos, Vector3 size, Color c, Vector3 vel)
        {
            if (I != null && I.Dynamic.childCount > 300)
            {
                for (int i = 0; i < I.Dynamic.childCount; i++)
                {
                    var old = I.Dynamic.GetChild(i).GetComponent<Prop>();
                    if (old != null && old.kind == PropKind.Debris && !old.gone) { old.gone = true; Destroy(old.gameObject); break; }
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
