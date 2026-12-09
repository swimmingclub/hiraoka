using System.Collections.Generic;
using UnityEngine;

namespace KotatsuGame
{
    /// <summary>
    /// Family members and police. Each has a "power" in RPM:
    ///  - kotatsu RPM below it → the enemy is stronger: it comes at the kotatsu and hits it (RPM goes down).
    ///  - kotatsu RPM at or above it → the enemy is weaker: it runs away, and can be swallowed when caught.
    /// A marker above the head shows which: red ▼ = strong, blue ▼ = weak.
    /// </summary>
    public class Enemy : MonoBehaviour
    {
        public static readonly List<Enemy> All = new List<Enemy>();

        enum St { Idle, Chase, Windup, Cool, Flee }

        public int power, dmg;
        public float speed = 3f;
        public string hitLabel = "バシッ！";
        [System.NonSerialized] public Prop prop;

        St st;
        float t, phase, steerT, seeT, scale, aggro, flee;
        bool weak, wasWeak, alerted, sees;
        Vector3 home, wanderDir, steerDir;
        Renderer marker;
        static Material strongMat, weakMat;
        static readonly RaycastHit[] hits = new RaycastHit[8];

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public static Enemy Make(GameObject go, int power, int dmg, float speed, string hitLabel, Tuning T)
        {
            var e = go.AddComponent<Enemy>();
            e.power = power;
            e.dmg = dmg;
            e.speed = speed;
            e.hitLabel = hitLabel;
            e.aggro = T.aggroRange;
            e.flee = T.fleeRange;
            return e;
        }

        void Start()
        {
            prop = GetComponent<Prop>();
            prop.kind = PropKind.Enemy;
            if (prop.col) prop.col.isTrigger = true; // walks through the kotatsu's space to hit it
            var w = GetComponent<Wanderer>(); if (w) Destroy(w);
            scale = transform.localScale.x;
            home = transform.position;
            phase = Random.value * 10f;
            wanderDir = Vector3.zero;
            t = Random.Range(0.5f, 2f);

            if (strongMat == null) { strongMat = Mats.Unlit(new Color(1f, 0.25f, 0.2f)); weakMat = Mats.Unlit(new Color(0.35f, 0.75f, 1f)); }
            var m = new GameObject("marker");
            m.transform.SetParent(transform, false);
            m.transform.localPosition = new Vector3(0f, 2.15f, 0f);
            m.transform.localRotation = Quaternion.Euler(180f, 0f, 0f);
            m.transform.localScale = new Vector3(0.28f, 0.3f, 0.28f);
            m.AddComponent<MeshFilter>().sharedMesh = MeshKit.Prism(4, 0f);
            marker = m.AddComponent<MeshRenderer>();
            marker.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            marker.sharedMaterial = strongMat;
        }

        void Update()
        {
            var k = KotatsuController.I;
            if (k == null || prop == null || prop.gone) return;
            float dt = Time.deltaTime;
            phase += dt * 10f;

            weak = k.Rpm >= power;
            prop.swallowable = weak;
            marker.sharedMaterial = weak ? weakMat : strongMat;
            marker.transform.localPosition = new Vector3(0f, 2.15f + Mathf.Sin(phase * 0.4f) * 0.06f, 0f);
            if (weak != wasWeak && alerted && Hud.I)
                Hud.I.Popup(weak ? "ひぃっ！" : "反撃だ！", transform.position + Vector3.up * 2.2f * scale, weak ? Hud.Blue : Hud.Red);
            wasWeak = weak;

            var to = k.transform.position - transform.position;
            to.y = 0f;
            float d = to.magnitude;
            var dir = d > 0.001f ? to / d : Vector3.forward;
            float gap = d - k.Radius - 0.3f * scale;

            if (k.Dead || k.Paused) { st = St.Idle; Pose(0f, 0.3f); return; }

            if (weak)
            {
                if (st == St.Windup || st == St.Cool || st == St.Chase) st = St.Idle;
                if (d < flee) { st = St.Flee; alerted = true; }
                else if (st == St.Flee && d > flee * 1.6f) st = St.Idle;
            }
            else if (st == St.Flee || st == St.Idle)
            {
                seeT -= dt;
                if (seeT <= 0f) { seeT = 0.25f; sees = d < aggro && CanSee(k, d); }
                if (sees) { st = St.Chase; alerted = true; }
            }

            switch (st)
            {
                case St.Idle:
                    t -= dt;
                    if (t <= 0f)
                    {
                        t = Random.Range(1.5f, 3.5f);
                        var back = home - transform.position; back.y = 0f;
                        wanderDir = back.magnitude > 2.5f ? back.normalized
                            : Random.value < 0.4f ? Vector3.zero : Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
                    }
                    if (wanderDir != Vector3.zero) Walk(wanderDir, speed * 0.35f, dt);
                    Pose(0f, wanderDir == Vector3.zero ? 0.2f : 0.6f);
                    break;

                case St.Flee:
                    Walk(-dir, speed * 1.1f, dt);
                    Pose(-10f, 1.4f);
                    break;

                case St.Chase:
                    if (d > aggro * 1.5f) { st = St.Idle; break; }
                    Walk(dir, speed, dt);
                    Pose(0f, 1f);
                    if (gap < 0.5f) { st = St.Windup; t = 0.35f; }
                    break;

                case St.Windup:
                    t -= dt;
                    Face(dir, dt);
                    Pose(-25f, 0f);
                    if (t <= 0f)
                    {
                        if (gap < 1.0f) k.TakeHit(dmg, dir, hitLabel);
                        st = St.Cool;
                        t = 1.0f;
                    }
                    break;

                case St.Cool:
                    t -= dt;
                    Walk(-dir, speed * 0.4f, dt);
                    Pose(25f, 0.3f);
                    if (t <= 0f) st = St.Chase;
                    break;
            }
        }

        /// <summary>True unless a wall is between this enemy and the kotatsu (furniture doesn't block the view).</summary>
        bool CanSee(KotatsuController k, float d)
        {
            var from = transform.position + Vector3.up * 1.2f * scale;
            var to = k.transform.position + Vector3.up * 0.4f;
            int n = Physics.RaycastNonAlloc(from, to - from, hits, (to - from).magnitude, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var p = hits[i].collider.GetComponent<Prop>();
                if (p != null && p.kind == PropKind.Wall && !p.gone) return false;
            }
            return true;
        }

        /// <summary>Walk roughly in dir, turning away from walls and furniture (there is no navmesh).</summary>
        void Walk(Vector3 dir, float sp, float dt)
        {
            steerT -= dt;
            if (steerT <= 0f)
            {
                steerT = 0.15f;
                steerDir = Vector3.zero;
                foreach (float a in Angles)
                {
                    var c = Quaternion.Euler(0f, a, 0f) * dir;
                    if (!Blocked(c)) { steerDir = c; break; }
                }
            }
            if (steerDir == Vector3.zero) return;
            transform.position += steerDir * sp * dt;
            Face(steerDir, dt);
        }

        static readonly float[] Angles = { 0f, 35f, -35f, 70f, -70f, 110f, -110f, 150f, -150f };

        bool Blocked(Vector3 dir)
        {
            var origin = transform.position + Vector3.up * 0.5f * scale;
            int n = Physics.SphereCastNonAlloc(origin, 0.22f * scale, dir, hits, 0.55f * scale, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                if (hits[i].rigidbody != null) continue;              // the kotatsu
                if (hits[i].transform.IsChildOf(transform)) continue;
                if (hits[i].distance <= 0f) continue;                  // already overlapping: let it walk out
                return true;
            }
            return false;
        }

        void Face(Vector3 dir, float dt)
        {
            if (dir.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 8f * dt);
        }

        void Pose(float lean, float bob)
        {
            if (prop.visual == null) return;
            prop.visual.localPosition = Vector3.up * Mathf.Abs(Mathf.Sin(phase)) * 0.1f * bob;
            prop.visual.localRotation = Quaternion.Euler(lean, 0f, 0f);
        }
    }
}
