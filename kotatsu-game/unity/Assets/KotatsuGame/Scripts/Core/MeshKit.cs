using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace KotatsuGame
{
    /// <summary>Flat-shaded low-poly unit meshes, built once and shared.</summary>
    public static class MeshKit
    {
        static Mesh box, ico;
        static readonly Dictionary<long, Mesh> prisms = new Dictionary<long, Mesh>();
        static readonly Dictionary<int, Mesh> arcs = new Dictionary<int, Mesh>();

        class Acc
        {
            public readonly List<Vector3> v = new List<Vector3>();
            public readonly List<Vector3> n = new List<Vector3>();
            public readonly List<int> t = new List<int>();

            // Adds a flat triangle whose front faces 'outward'.
            public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
            {
                Vector3 nrm = Vector3.Cross(b - a, c - a);
                if (Vector3.Dot(nrm, outward) < 0f) { var tmp = b; b = c; c = tmp; nrm = -nrm; }
                nrm.Normalize();
                int i = v.Count;
                v.Add(a); v.Add(b); v.Add(c);
                n.Add(nrm); n.Add(nrm); n.Add(nrm);
                t.Add(i); t.Add(i + 1); t.Add(i + 2);
            }

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
            {
                Tri(a, b, c, outward);
                Tri(a, c, d, outward);
            }

            public Mesh Build(string name)
            {
                var m = new Mesh { name = name };
                if (v.Count > 65000) m.indexFormat = IndexFormat.UInt32;
                m.SetVertices(v);
                m.SetNormals(n);
                m.SetTriangles(t, 0);
                m.RecalculateBounds();
                return m;
            }
        }

        /// <summary>Unit cube centred on the origin.</summary>
        public static Mesh Box
        {
            get
            {
                if (box != null) return box;
                var a = new Acc();
                Vector3[] dirs = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
                foreach (var d in dirs)
                {
                    Vector3 u = Vector3.Cross(d, Mathf.Abs(d.y) > 0.5f ? Vector3.right : Vector3.up);
                    Vector3 w = Vector3.Cross(d, u);
                    a.Quad((d - u - w) * 0.5f, (d - u + w) * 0.5f, (d + u + w) * 0.5f, (d + u - w) * 0.5f, d);
                }
                box = a.Build("kbox");
                return box;
            }
        }

        /// <summary>
        /// n-sided prism / frustum / pyramid, 1 unit tall, centred on the origin.
        /// Its apothem is 0.5, so a 4-sided prism has exactly a unit-square footprint.
        /// topRatio 0 makes a pyramid/cone.
        /// </summary>
        public static Mesh Prism(int sides, float topRatio)
        {
            sides = Mathf.Clamp(sides, 3, 32);
            topRatio = Mathf.Clamp01(topRatio);
            long key = sides * 1000L + Mathf.RoundToInt(topRatio * 100f);
            if (prisms.TryGetValue(key, out var cached)) return cached;

            var a = new Acc();
            float r = 0.5f / Mathf.Cos(Mathf.PI / sides);
            float start = Mathf.PI / sides;
            var bot = new Vector3[sides];
            var top = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float ang = start + i * Mathf.PI * 2f / sides;
                var dir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                bot[i] = dir * r + Vector3.down * 0.5f;
                top[i] = dir * r * topRatio + Vector3.up * 0.5f;
            }
            for (int i = 0; i < sides; i++)
            {
                int j = (i + 1) % sides;
                float mid = start + (i + 0.5f) * Mathf.PI * 2f / sides;
                var outward = new Vector3(Mathf.Cos(mid), 0.3f, Mathf.Sin(mid));
                if (topRatio <= 0.001f) a.Tri(bot[i], bot[j], top[i], outward);
                else a.Quad(bot[i], bot[j], top[j], top[i], outward);
            }
            for (int i = 1; i < sides - 1; i++)
            {
                a.Tri(bot[0], bot[i], bot[i + 1], Vector3.down);
                if (topRatio > 0.001f) a.Tri(top[0], top[i], top[i + 1], Vector3.up);
            }
            var m = a.Build("kprism" + key);
            prisms[key] = m;
            return m;
        }

        /// <summary>Low-poly ball (icosahedron), diameter 1.</summary>
        public static Mesh Ico
        {
            get
            {
                if (ico != null) return ico;
                float p = (1f + Mathf.Sqrt(5f)) / 2f;
                var vs = new[]
                {
                    new Vector3(-1, p, 0), new Vector3(1, p, 0), new Vector3(-1, -p, 0), new Vector3(1, -p, 0),
                    new Vector3(0, -1, p), new Vector3(0, 1, p), new Vector3(0, -1, -p), new Vector3(0, 1, -p),
                    new Vector3(p, 0, -1), new Vector3(p, 0, 1), new Vector3(-p, 0, -1), new Vector3(-p, 0, 1)
                };
                for (int i = 0; i < vs.Length; i++) vs[i] = vs[i].normalized * 0.5f;
                int[] f =
                {
                    0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                    3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
                };
                var a = new Acc();
                for (int i = 0; i < f.Length; i += 3)
                {
                    Vector3 A = vs[f[i]], B = vs[f[i + 1]], C = vs[f[i + 2]];
                    a.Tri(A, B, C, A + B + C);
                }
                ico = a.Build("kico");
                return ico;
            }
        }

        /// <summary>Thin flat ring arc in the XZ plane, radius 1, facing up. Used for spin trails.</summary>
        public static Mesh Arc(int degrees)
        {
            if (arcs.TryGetValue(degrees, out var cached)) return cached;
            var a = new Acc();
            const int seg = 20;
            float span = degrees * Mathf.Deg2Rad;
            for (int i = 0; i < seg; i++)
            {
                float a0 = span * i / seg, a1 = span * (i + 1) / seg;
                float w0 = 0.025f + 0.035f * i / seg, w1 = 0.025f + 0.035f * (i + 1) / seg;
                var d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0));
                var d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                a.Quad(d0 * (1 - w0), d1 * (1 - w1), d1, d0, Vector3.up);
            }
            var m = a.Build("karc" + degrees);
            arcs[degrees] = m;
            return m;
        }
    }

    /// <summary>One material per colour, shared by everything.</summary>
    public static class Mats
    {
        static Material litBase, unlitBase;
        static readonly Dictionary<int, Material> lit = new Dictionary<int, Material>();
        static readonly Dictionary<int, Material> unlit = new Dictionary<int, Material>();

        static int Key(Color c)
        {
            Color32 k = c;
            return (k.r << 24) | (k.g << 16) | (k.b << 8) | k.a;
        }

        static Material MakeBase(string resource, params string[] shaders)
        {
            var m = Resources.Load<Material>(resource);
            if (m != null) return m;
            foreach (var s in shaders)
            {
                var sh = Shader.Find(s);
                if (sh != null) return new Material(sh);
            }
            Debug.LogWarning("[Kotatsu] No base material found. Run menu Kotatsu > Setup.");
            return new Material(Shader.Find("Hidden/InternalErrorShader"));
        }

        static void SetColor(Material m, Color c)
        {
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        }

        public static Material Lit(Color c)
        {
            int k = Key(c);
            if (lit.TryGetValue(k, out var m) && m != null) return m;
            if (litBase == null) litBase = MakeBase("KotatsuLit", "Universal Render Pipeline/Simple Lit", "Universal Render Pipeline/Lit", "Standard");
            m = new Material(litBase) { enableInstancing = true };
            SetColor(m, c);
            lit[k] = m;
            return m;
        }

        public static Material Unlit(Color c)
        {
            int k = Key(c);
            if (unlit.TryGetValue(k, out var m) && m != null) return m;
            if (unlitBase == null) unlitBase = MakeBase("KotatsuUnlit", "Universal Render Pipeline/Unlit", "Unlit/Color");
            m = new Material(unlitBase);
            SetColor(m, c);
            unlit[k] = m;
            return m;
        }

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }
    }
}
