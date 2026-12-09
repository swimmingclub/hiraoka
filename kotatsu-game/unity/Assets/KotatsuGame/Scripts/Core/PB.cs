using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace KotatsuGame
{
    /// <summary>
    /// Prop builder: collects simple shapes and merges them into ONE mesh (one sub-mesh per colour),
    /// so every prop is a single renderer. Keeps the game light on low-end PCs and phones.
    /// </summary>
    public class PB
    {
        struct Part { public Mesh mesh; public Matrix4x4 m; public Color c; }

        readonly List<Part> parts = new List<Part>();
        static readonly Dictionary<string, KeyValuePair<Mesh, Material[]>> cache = new Dictionary<string, KeyValuePair<Mesh, Material[]>>();

        public int Count => parts.Count;

        public PB Add(Mesh mesh, Vector3 center, Vector3 size, Color c, Vector3 euler = default)
        {
            parts.Add(new Part { mesh = mesh, m = Matrix4x4.TRS(center, Quaternion.Euler(euler), size), c = c });
            return this;
        }

        /// <summary>Box whose BOTTOM sits at y (handy for stacking).</summary>
        public PB Box(float x, float y, float z, float w, float h, float d, Color c, Vector3 euler = default)
            => Add(MeshKit.Box, new Vector3(x, y + h * 0.5f, z), new Vector3(w, h, d), c, euler);

        /// <summary>Box centred at 'center'.</summary>
        public PB BoxC(Vector3 center, Vector3 size, Color c, Vector3 euler = default)
            => Add(MeshKit.Box, center, size, c, euler);

        /// <summary>Prism whose bottom sits at y.</summary>
        public PB Prism(int sides, float topRatio, float x, float y, float z, float w, float h, float d, Color c, Vector3 euler = default)
            => Add(MeshKit.Prism(sides, topRatio), new Vector3(x, y + h * 0.5f, z), new Vector3(w, h, d), c, euler);

        public PB Ball(float x, float y, float z, float diameter, Color c)
            => Add(MeshKit.Ico, new Vector3(x, y, z), Vector3.one * diameter, c);

        public Mesh BuildMesh(out Material[] mats)
        {
            var groups = new List<Color>();
            var byColor = new Dictionary<Color, List<CombineInstance>>();
            int verts = 0;
            foreach (var p in parts)
            {
                if (!byColor.TryGetValue(p.c, out var list))
                {
                    list = new List<CombineInstance>();
                    byColor[p.c] = list;
                    groups.Add(p.c);
                }
                list.Add(new CombineInstance { mesh = p.mesh, transform = p.m });
                verts += p.mesh.vertexCount;
            }
            var subs = new CombineInstance[groups.Count];
            mats = new Material[groups.Count];
            for (int i = 0; i < groups.Count; i++)
            {
                var sub = new Mesh();
                if (verts > 65000) sub.indexFormat = IndexFormat.UInt32;
                sub.CombineMeshes(byColor[groups[i]].ToArray(), true, true);
                subs[i] = new CombineInstance { mesh = sub, transform = Matrix4x4.identity };
                mats[i] = Mats.Lit(groups[i]);
            }
            var mesh = new Mesh { name = "prop" };
            if (verts > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.CombineMeshes(subs, false, false);
            mesh.RecalculateBounds();
            foreach (var s in subs) Object.Destroy(s.mesh);
            return mesh;
        }

        /// <summary>
        /// Creates the GameObject: root (collider + logic) with a child "v" that holds the mesh.
        /// Give a cacheKey when many copies look identical so they share one mesh.
        /// </summary>
        public GameObject Make(string name, Transform parent, Vector3 pos, float rotY, string cacheKey = null, bool collider = true, bool trigger = false)
        {
            Mesh mesh;
            Material[] mats;
            if (cacheKey != null && cache.TryGetValue(cacheKey, out var hit) && hit.Key != null)
            {
                mesh = hit.Key;
                mats = hit.Value;
            }
            else
            {
                mesh = BuildMesh(out mats);
                if (cacheKey != null) cache[cacheKey] = new KeyValuePair<Mesh, Material[]>(mesh, mats);
            }

            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;
            root.transform.localRotation = Quaternion.Euler(0, rotY, 0);

            var v = new GameObject("v");
            v.transform.SetParent(root.transform, false);
            v.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = v.AddComponent<MeshRenderer>();
            mr.sharedMaterials = mats;
            var b = mesh.bounds;
            mr.shadowCastingMode = b.size.magnitude > 0.3f ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;

            if (cacheKey == null) v.AddComponent<OwnedMesh>().mesh = mesh;

            if (collider)
            {
                var bc = root.AddComponent<BoxCollider>();
                bc.center = b.center;
                bc.size = Vector3.Max(b.size, Vector3.one * 0.05f);
                bc.isTrigger = trigger;
            }
            return root;
        }

        public static void ClearCache() => cache.Clear();
    }

    /// <summary>Frees a mesh that belongs to one object only, so streamed chunks don't leak memory.</summary>
    public class OwnedMesh : MonoBehaviour
    {
        public Mesh mesh;
        void OnDestroy() { if (mesh != null) Destroy(mesh); }
    }
}
