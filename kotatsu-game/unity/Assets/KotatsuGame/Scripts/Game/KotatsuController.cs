using System.Collections.Generic;
using UnityEngine;

namespace KotatsuGame
{
    /// <summary>
    /// The player: a spinning kotatsu. Its size never changes; swallowing raises the RPM. The closer the RPM is
    /// to the stage's maximum, the faster and nimbler it gets (heavy and sluggish at low RPM), and the more it burns.
    /// Swallowed people end up sitting at the kotatsu; swallowed mikan pile up on its top.
    /// </summary>
    public class KotatsuController : MonoBehaviour
    {
        public static KotatsuController I;

        public Tuning T;
        public float Rpm, MaxRpm, StageMaxRpm = 2000f;
        public const float Size = 1f;
        public int Count;
        public bool Dead;
        [System.NonSerialized] public bool Paused; // stage cleared: stop everything but the spin
        public string LastName = "";

        public System.Action<Prop> OnSwallowed;
        public System.Action OnDied;

        Rigidbody rb;
        SphereCollider sc;
        Transform body, spinner;
        readonly List<Transform> trails = new List<Transform>();
        readonly List<GameObject> extras = new List<GameObject>();   // seated people and mikan on top
        readonly List<Transform> flames = new List<Transform>();
        Transform flameRoot;
        int seated, mikans;
        readonly Collider[] buf = new Collider[512];
        float spinAngle, spinVel, gulp, bumpCd, wobble, flameSpin;
        Vector3 knock, wish;

        public float Radius => 0.85f * Size;
        public const float ViewRadius = 40f;
        /// <summary>0 at RPM 0, 1 at the stage's maximum RPM.</summary>
        public float Power01 => Mathf.Clamp01(Rpm / Mathf.Max(1f, StageMaxRpm));
        public float MaxSpeed => Mathf.Lerp(T.speedMin, T.speedMax, Power01);
        public float Accel => Mathf.Lerp(T.accelMin, T.accelMax, Mathf.Pow(Power01, 0.8f));

        static readonly Color Futon = Mats.Hex("#d63a2f"), Stripe = Mats.Hex("#a82a22"), Cream = Mats.Hex("#f3e3c3"),
            Wood = Mats.Hex("#9a6433"), Tan = Mats.Hex("#b5874e"), Mikan = Mats.Hex("#ff9a1f"), Tea = Mats.Hex("#3d6b55");

        public static KotatsuController Create(Tuning t)
        {
            var go = new GameObject("Kotatsu");
            var k = go.AddComponent<KotatsuController>();
            k.T = t;
            k.Build();
            return k;
        }

        void Awake() { I = this; }

        void Build()
        {
            rb = gameObject.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.mass = 50f;
            rb.constraints = RigidbodyConstraints.FreezeRotation | RigidbodyConstraints.FreezePositionY;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            sc = gameObject.AddComponent<SphereCollider>();
#if UNITY_6000_0_OR_NEWER
            var pm = new PhysicsMaterial("kotatsu") { dynamicFriction = 0f, staticFriction = 0f, bounciness = 0.1f,
                frictionCombine = PhysicsMaterialCombine.Minimum };
#else
            var pm = new PhysicMaterial("kotatsu") { dynamicFriction = 0f, staticFriction = 0f, bounciness = 0.1f,
                frictionCombine = PhysicMaterialCombine.Minimum };
#endif
            sc.sharedMaterial = pm;

            body = new GameObject("body").transform;
            body.SetParent(transform, false);
            spinner = new GameObject("spinner").transform;
            spinner.SetParent(body, false);

            var pb = new PB()
                .Prism(4, 0.68f, 0, 0, 0, 1.7f, 0.42f, 1.7f, Futon)
                .Prism(4, 0.97f, 0, 0.165f, 0, 1.46f, 0.07f, 1.46f, Stripe)
                .Prism(4, 1f, 0, 0.4f, 0, 1.18f, 0.05f, 1.18f, Cream)
                .Box(0, 0.42f, 0, 1.3f, 0.07f, 1.3f, Wood)
                .Prism(8, 0.75f, 0.1f, 0.49f, 0.05f, 0.38f, 0.07f, 0.38f, Tan)
                .Ball(0.04f, 0.62f, 0.02f, 0.17f, Mikan)
                .Ball(0.18f, 0.62f, 0.08f, 0.17f, Mikan)
                .Ball(0.1f, 0.69f, 0.13f, 0.17f, Mikan)
                .Prism(7, 0.85f, -0.35f, 0.49f, -0.28f, 0.12f, 0.12f, 0.12f, Tea);
            var vis = pb.Make("kotatsu_mesh", spinner, Vector3.zero, 0f, "kotatsu", collider: false);
            body.localScale = Vector3.one * Size;
            sc.radius = Radius;
            sc.center = new Vector3(0f, 0.3f * Size, 0f);
            foreach (var r in vis.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;

            var trailMat = Mats.Unlit(new Color(1f, 1f, 0.92f));
            int[] degs = { 200, 140, 250, 120, 180 };
            for (int i = 0; i < degs.Length; i++)
            {
                var t = new GameObject("trail" + i).transform;
                t.SetParent(body, false);
                t.localPosition = Vector3.up * (0.08f + i * 0.07f);
                float rr = 1.05f + i * 0.09f;
                t.localScale = new Vector3(rr, 1f, rr);
                t.localRotation = Quaternion.Euler(0, i * 77f, 0);
                t.gameObject.AddComponent<MeshFilter>().sharedMesh = MeshKit.Arc(degs[i]);
                var mr = t.gameObject.AddComponent<MeshRenderer>();
                mr.sharedMaterial = trailMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                trails.Add(t);
            }

            // flames around the futon: they appear from about half the stage's max RPM
            flameRoot = new GameObject("flames").transform;
            flameRoot.SetParent(body, false);
            var outer = Mats.Unlit(Mats.Hex("#ff5a1f"));
            var inner = Mats.Unlit(Mats.Hex("#ffd23f"));
            const int n = 14;
            for (int i = 0; i < n; i++)
            {
                float ang = i * 360f / n;
                var f = new GameObject("flame" + i).transform;
                f.SetParent(flameRoot, false);
                f.localPosition = Quaternion.Euler(0f, ang, 0f) * new Vector3(0f, 0.08f, 0.9f);
                f.localRotation = Quaternion.Euler(0f, ang, 0f);
                Cone(f, outer, new Vector3(1f, 1f, 1f), 0f);
                Cone(f, inner, new Vector3(0.55f, 0.7f, 0.55f), 0.12f);
                flames.Add(f);
            }
            flameRoot.gameObject.SetActive(false);
        }

        static void Cone(Transform parent, Material m, Vector3 scale, float forward)
        {
            var c = new GameObject("cone").transform;
            c.SetParent(parent, false);
            c.localPosition = new Vector3(0f, scale.y * 0.5f, forward);
            c.localScale = scale;
            c.gameObject.AddComponent<MeshFilter>().sharedMesh = MeshKit.Prism(5, 0f);
            var r = c.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        public void Begin(Vector3 pos, float rpm, float stageMaxRpm)
        {
            StopAllCoroutines();
            foreach (var g in extras) if (g) Destroy(g);
            extras.Clear();
            seated = mikans = 0;
            StageMaxRpm = stageMaxRpm;
            transform.position = new Vector3(pos.x, 0f, pos.z);
            rb.position = transform.position;
            SetVel(Vector3.zero);
            Rpm = rpm;
            Count = 0;
            MaxRpm = rpm;
            Dead = false;
            Paused = false;
            knock = Vector3.zero;
            LastName = "";
        }

        Vector3 GetVel()
        {
#if UNITY_6000_0_OR_NEWER
            return rb.linearVelocity;
#else
            return rb.velocity;
#endif
        }

        void SetVel(Vector3 v)
        {
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = v;
#else
            rb.velocity = v;
#endif
        }

        void FixedUpdate()
        {
            if (Dead || Paused) { SetVel(Vector3.Lerp(GetVel(), Vector3.zero, 0.1f)); return; }
            var input = InputReader.Move;
            wish = new Vector3(input.x, 0f, input.y) * MaxSpeed;
            var v = GetVel();
            v.y = 0f;
            v = Vector3.MoveTowards(v, wish, Accel * Time.fixedDeltaTime);
            knock = Vector3.MoveTowards(knock, Vector3.zero, 18f * Time.fixedDeltaTime);
            SetVel(StopAtWalls(v + knock));
        }

        /// <summary>
        /// Never move into something solid that we can neither eat nor break right now. The physics engine
        /// already blocks walls; this extra sweep stops fast moves or enemy knock-backs from slipping through.
        /// </summary>
        Vector3 StopAtWalls(Vector3 vel)
        {
            for (int pass = 0; pass < 2; pass++)
            {
                float speed = vel.magnitude;
                float step = speed * Time.fixedDeltaTime;
                if (step < 0.0001f) break;
                if (!rb.SweepTest(vel / speed, out var hit, step + 0.06f, QueryTriggerInteraction.Ignore)) break;
                var p = hit.collider.GetComponent<Prop>();
                if (p != null && !p.gone && (CanSwallow(p) || CanBreak(p) && Ramming(hit.collider))) break;
                var n = hit.normal; n.y = 0f;
                if (n.sqrMagnitude < 0.0001f) break;
                n.Normalize();
                float into = Vector3.Dot(vel, -n);
                if (into <= 0f) break;
                vel += n * into; // keep only the sliding part
            }
            return vel;
        }

        /// <summary>True when the player is pushing into this collider hard enough to smash it.</summary>
        bool Ramming(Collider col)
        {
            var c = transform.position + Vector3.up * 0.3f * Size;
            var to = col.ClosestPoint(c) - c;
            to.y = 0f;
            if (to.sqrMagnitude < 0.0001f) return true;
            return Vector3.Dot(wish, to.normalized) >= T.ramSpeed;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            bumpCd -= dt;

            if (!Dead && !Paused)
            {
                Rpm -= (T.rpmDecayBase + Rpm * T.rpmDecayRate) * dt;
                if (Rpm <= 0f) { Rpm = 0f; Die(); }
                MaxRpm = Mathf.Max(MaxRpm, Rpm);
            }

            // visuals
            gulp = Mathf.MoveTowards(gulp, 0f, dt * 3f);
            float targetSpin = Dead ? 0f : 4f + Mathf.Sqrt(Rpm) * 0.6f;
            spinVel = Mathf.Lerp(spinVel, Mathf.Min(targetSpin, 40f), 1f - Mathf.Exp(-3f * dt));
            spinAngle += spinVel * dt * Mathf.Rad2Deg;
            spinner.localRotation = Quaternion.Euler(0f, spinAngle, 0f);
            wobble += dt * (6f + spinVel * 0.3f);
            float tilt = Dead ? 0f : 2f + Mathf.Min(Rpm / 800f, 5f);
            body.localRotation = Quaternion.Euler(Mathf.Sin(wobble) * tilt, 0f, Mathf.Cos(wobble * 1.3f) * tilt);
            float sq = 1f + gulp * 0.18f;
            spinner.localScale = new Vector3(sq, 1f / sq, sq);
            int show = Dead ? 0 : Mathf.Clamp(1 + (int)(Rpm / 450f), 1, trails.Count);
            for (int i = 0; i < trails.Count; i++)
            {
                trails[i].gameObject.SetActive(i < show);
                trails[i].Rotate(0f, spinVel * dt * Mathf.Rad2Deg * (1.1f + i * 0.15f), 0f, Space.Self);
            }

            UpdateFlames(dt);

            if (!Dead && !Paused) Sweep();
        }

        void UpdateFlames(float dt)
        {
            float heat = Dead ? 0f : Mathf.InverseLerp(0.45f, 1f, Power01);
            bool on = heat > 0.01f;
            if (flameRoot.gameObject.activeSelf != on) flameRoot.gameObject.SetActive(on);
            if (!on) return;
            flameSpin += spinVel * 0.7f * dt * Mathf.Rad2Deg;
            flameRoot.localRotation = Quaternion.Euler(0f, flameSpin, 0f);
            float time = Time.time * 7f;
            for (int i = 0; i < flames.Count; i++)
            {
                float flicker = 0.55f + 0.45f * Mathf.PerlinNoise(time + i * 3.1f, i * 0.7f);
                float h = (0.25f + 0.75f * heat) * flicker * (0.5f + 0.9f * heat);
                float w = 0.16f + 0.16f * heat;
                var f = flames[i];
                f.localScale = new Vector3(w, h, w);
                // lean outward and trail behind the spin
                f.localRotation = Quaternion.Euler(0f, i * 360f / flames.Count, 0f) * Quaternion.Euler(18f + 20f * heat, 0f, -25f * heat);
            }
        }

        /// <summary>Everything touching the kotatsu gets swallowed or smashed.</summary>
        void Sweep()
        {
            var c = transform.position + Vector3.up * 0.3f * Size;
            float r = Radius * 1.12f + 0.05f;
            int n = Physics.OverlapSphereNonAlloc(c, r, buf, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                var col = buf[i];
                if (col == null || col.attachedRigidbody == rb) continue;
                var p = col.GetComponent<Prop>();
                if (p == null || p.gone) continue;
                if (CanSwallow(p)) Swallow(p);
                else if (CanBreak(p) && (p.kind != PropKind.Wall || Ramming(col))) Break(p);
            }
        }

        public int NeedRpm(Prop p)
        {
            if (p.kind == PropKind.Enemy) { var e = p.GetComponent<Enemy>(); return e ? e.power : 0; }
            return T.NeedRpm(p.bulk);
        }

        public bool CanSwallow(Prop p) => p.swallowable && !p.gone && Rpm >= NeedRpm(p);

        public bool CanBreak(Prop p) => p.breakRpm > 0 && Rpm >= p.breakRpm;

        void Swallow(Prop p)
        {
            p.gone = true;
            if (p.col) p.col.enabled = false;
            var w = p.GetComponent<Wanderer>(); if (w) w.enabled = false;
            var e = p.GetComponent<Enemy>(); if (e) e.enabled = false;
            var d = p.GetComponent<Debris>(); if (d) Destroy(d);
            p.transform.SetParent(Stage.I ? Stage.I.Dynamic : null, true);
            var anim = p.gameObject.AddComponent<SwallowAnim>();
            anim.target = transform;
            anim.targetSize = Size;

            Count++;
            float gain = T.gainBase + T.gainPerBulk * p.bulk;
            if (p.kind == PropKind.Person) gain *= T.personBonus;
            if (p.kind == PropKind.Enemy) gain *= T.enemyBonus;
            Rpm = Mathf.Min(StageMaxRpm, Rpm + gain);
            gulp = 1f;
            LastName = p.displayName;
            if (p.kind == PropKind.Person || p.kind == PropKind.Enemy)
            {
                Color shirt = p.shirtColor, hair = p.hairColor;   // copy now: p is destroyed when its animation ends
                float scale = p.transform.localScale.x;
                StartCoroutine(Later(0.4f, () => SeatPerson(shirt, hair, scale)));
            }
            else if (p.itemId == "mikan") StartCoroutine(Later(0.4f, AddMikan));
            if (Stage.I) Stage.I.OnEaten(p);
            OnSwallowed?.Invoke(p);
        }

        void Break(Prop p)
        {
            p.gone = true;
            var b = p.col ? p.col.bounds : new Bounds(p.transform.position, Vector3.one * p.bulk);
            int pieces = Mathf.Clamp(Mathf.RoundToInt(p.bulk * 2f), 3, 7);
            float piece = Mathf.Clamp(p.bulk * 0.3f, 0.12f, 1000f);
            var away = b.center - transform.position;
            away.y = 0f;
            away = away.sqrMagnitude > 0.001f ? away.normalized : Random.onUnitSphere;
            var parent = Stage.I ? Stage.I.Dynamic : null;
            for (int i = 0; i < pieces; i++)
            {
                var pos = new Vector3(Random.Range(b.min.x, b.max.x), Random.Range(b.min.y, b.max.y), Random.Range(b.min.z, b.max.z));
                var size = new Vector3(Random.Range(0.6f, 1.2f), Random.Range(0.4f, 0.9f), Random.Range(0.3f, 0.8f)) * piece;
                Stage.SpawnDebris(parent, pos, size, p.debrisColor, (away + Random.insideUnitSphere * 0.7f + Vector3.up * 0.8f) * (5f + Rpm / 400f) * Mathf.Sqrt(piece / 0.3f));
            }
            Rpm = Mathf.Min(StageMaxRpm, Rpm + T.breakGain);
            CameraRig.Shake(0.25f + Mathf.Min(p.bulk, 1f) * 0.4f);
            Destroy(p.gameObject);
        }

        public void TakeHit(int dmg, Vector3 dirToKotatsu, string label)
        {
            if (Dead) return;
            Rpm = Mathf.Max(0f, Rpm - dmg);
            knock = dirToKotatsu.normalized * 7f;
            CameraRig.Shake(0.5f);
            if (Hud.I) Hud.I.Flash();
            if (Rpm <= 0f) Die();
        }

        void OnCollisionEnter(Collision c)
        {
            if (Dead || bumpCd > 0f) return;
            if (c.relativeVelocity.magnitude < 3.5f) return;
            bumpCd = 0.6f;
            Rpm = Mathf.Max(0f, Rpm - T.bumpLoss);
            CameraRig.Shake(0.15f);
        }

        void Die()
        {
            if (Dead) return;
            Dead = true;
            CameraRig.Shake(0.4f);
            OnDied?.Invoke();
        }

        static System.Collections.IEnumerator Later(float t, System.Action a)
        {
            yield return new WaitForSeconds(t);
            a();
        }

        // 8 places around the kotatsu: (side angle, offset along the side). One per side first, then pairs.
        static readonly Vector2[] Seats =
        {
            new Vector2(0f, -0.36f), new Vector2(180f, -0.36f), new Vector2(90f, -0.36f), new Vector2(270f, -0.36f),
            new Vector2(0f, 0.36f), new Vector2(180f, 0.36f), new Vector2(90f, 0.36f), new Vector2(270f, 0.36f),
        };

        /// <summary>A swallowed person now sits at the kotatsu with their legs under the futon (spins along).</summary>
        void SeatPerson(Color shirt, Color hair, float scale)
        {
            if (seated >= Seats.Length || Dead) return;
            var seat = Seats[seated++];
            var skin = Mats.Hex("#f2c9a0");
            var black = Mats.Hex("#1b1b1b");
            var pb = new PB()
                .Box(0f, 0.1f, 0f, 0.42f, 0.5f, 0.26f, shirt)                    // body
                .Box(-0.2f, 0.32f, 0.16f, 0.1f, 0.1f, 0.34f, shirt)              // arms into the futon
                .Box(0.2f, 0.32f, 0.16f, 0.1f, 0.1f, 0.34f, shirt)
                .Box(0f, 0.6f, 0f, 0.32f, 0.32f, 0.3f, skin)                     // head
                .Box(-0.07f, 0.74f, 0.15f, 0.05f, 0.06f, 0.02f, black)
                .Box(0.07f, 0.74f, 0.15f, 0.05f, 0.06f, 0.02f, black)
                .Box(0f, 0.9f, -0.01f, 0.34f, 0.08f, 0.32f, hair)                // hair
                .Box(0f, 0.66f, -0.14f, 0.34f, 0.26f, 0.07f, hair);
            string key = "seat" + ColorUtility.ToHtmlStringRGB(shirt) + ColorUtility.ToHtmlStringRGB(hair);
            var go = pb.Make("seated", spinner, Vector3.zero, 0f, key, collider: false);
            // face the kotatsu: local +z points at its centre
            var rot = Quaternion.Euler(0f, seat.x + 180f, 0f);
            go.transform.localRotation = rot;
            go.transform.localPosition = Quaternion.Euler(0f, seat.x, 0f) * new Vector3(seat.y, 0f, 1.02f);
            go.transform.localScale = Vector3.one * Mathf.Clamp(scale, 0.7f, 1f);
            extras.Add(go);
        }

        /// <summary>A swallowed mikan lands on top of the kotatsu: a growing pile around the basket.</summary>
        void AddMikan()
        {
            if (mikans >= 60 || Dead) return;
            int i = mikans++;
            int layer = i / 20, j = i % 20;
            float ang = (j * 137.5f + layer * 23f) * Mathf.Deg2Rad;
            float r = 0.3f + 0.27f * (j / 20f);
            var pos = new Vector3(Mathf.Cos(ang) * r, 0.49f + layer * 0.075f, Mathf.Sin(ang) * r);
            var go = new PB().Ball(0f, 0f, 0f, 0.09f, Mikan).Make("mikan_top", spinner, Vector3.zero, 0f, "mikantop", collider: false);
            go.transform.localPosition = pos;
            extras.Add(go);
        }
    }
}
