using System.Collections.Generic;
using UnityEngine;

namespace KotatsuGame
{
    /// <summary>The player: a spinning kotatsu that swallows things and grows.</summary>
    public class KotatsuController : MonoBehaviour
    {
        public static KotatsuController I;

        public Tuning T;
        public float Rpm, Size = 1f, MaxRpm, MaxSize;
        public int Count;
        public bool Dead;
        public string LastName = "";

        public System.Action<Prop> OnSwallowed;
        public System.Action OnDied;

        Rigidbody rb;
        SphereCollider sc;
        Transform body, spinner;
        readonly List<Transform> trails = new List<Transform>();
        readonly List<GameObject> stuck = new List<GameObject>();
        readonly Collider[] buf = new Collider[512];
        float visSize = 1f, spinAngle, spinVel, gulp, bumpCd, wobble;
        Vector3 knock;

        public float Radius => 0.85f * Size;
        public float ViewRadius => Mathf.Max(55f, Size * 24f);
        public float MaxSpeed => (T.baseSpeed + Rpm * T.speedPerRpm) * Mathf.Pow(Size, 0.8f);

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
        }

        public void Begin(Vector3 pos, float size, float rpm, int count)
        {
            foreach (var g in stuck) if (g) Destroy(g);
            stuck.Clear();
            transform.position = new Vector3(pos.x, 0f, pos.z);
            rb.position = transform.position;
            SetVel(Vector3.zero);
            Size = visSize = size;
            Rpm = rpm;
            Count = count;
            MaxRpm = rpm;
            MaxSize = size;
            Dead = false;
            knock = Vector3.zero;
            LastName = "";
            ApplySize();
        }

        void ApplySize()
        {
            body.localScale = Vector3.one * visSize;
            sc.radius = 0.85f * visSize;
            sc.center = new Vector3(0f, 0.3f * visSize, 0f);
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
            if (Dead) { SetVel(Vector3.Lerp(GetVel(), Vector3.zero, 0.1f)); return; }
            var input = InputReader.Move;
            var target = new Vector3(input.x, 0f, input.y) * MaxSpeed;
            var v = GetVel();
            v.y = 0f;
            v = Vector3.MoveTowards(v, target, T.accel * Mathf.Sqrt(Size) * Time.fixedDeltaTime);
            knock = Vector3.MoveTowards(knock, Vector3.zero, 18f * Mathf.Sqrt(Size) * Time.fixedDeltaTime);
            SetVel(v + knock);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            bumpCd -= dt;

            if (!Dead)
            {
                Rpm -= (T.rpmDecayBase + Rpm * T.rpmDecayRate) * dt;
                if (Rpm <= 0f) { Rpm = 0f; Die(); }
                MaxRpm = Mathf.Max(MaxRpm, Rpm);
                MaxSize = Mathf.Max(MaxSize, Size);
            }

            // visuals
            visSize = Mathf.Lerp(visSize, Size, 1f - Mathf.Exp(-5f * dt));
            gulp = Mathf.MoveTowards(gulp, 0f, dt * 3f);
            ApplySize();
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

            if (!Dead) Sweep();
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
                else if (CanBreak(p)) Break(p);
            }
        }

        public bool CanSwallowBulk(float bulk) => bulk <= Size * T.swallowRatio;

        public bool CanSwallow(Prop p)
        {
            if (!p.swallowable || p.gone) return false;
            float ratio = p.kind == PropKind.Enemy ? 1.3f : 1f;
            return p.bulk <= Size * T.swallowRatio * ratio;
        }

        public bool CanBreak(Prop p) => p.breakRpm > 0 && Rpm >= p.breakRpm && p.bulk <= Size * T.breakSizeRatio;

        public bool CanFlick(Enemy e) => !Dead && Rpm >= e.flickRpm && Size >= e.prop.bulk * 0.55f;

        void Swallow(Prop p)
        {
            p.gone = true;
            if (p.col) p.col.enabled = false;
            var w = p.GetComponent<Wanderer>(); if (w) w.enabled = false;
            var e = p.GetComponent<Enemy>(); if (e) e.enabled = false;
            var d = p.GetComponent<Debris>(); if (d) Destroy(d);
            if (World.I) World.I.MarkGone(p.id);
            p.transform.SetParent(World.I ? World.I.Dynamic : null, true);
            var anim = p.gameObject.AddComponent<SwallowAnim>();
            anim.target = transform;
            anim.targetSize = Size;

            Count++;
            float gain = T.gainBase + T.gainScale * Mathf.Clamp(p.bulk / Size, 0.02f, 1.5f);
            if (p.kind == PropKind.Person) gain *= T.personBonus;
            if (p.kind == PropKind.Enemy) gain *= T.enemyBonus;
            Rpm = Mathf.Min(T.maxRpm, Rpm + gain);
            float s3 = Size * Size * Size + T.growthK * p.bulk * p.bulk * p.bulk;
            Size = Mathf.Pow(s3, 1f / 3f);
            gulp = 1f;
            LastName = p.displayName;
            if (Hud.I) Hud.I.Popup("+1 " + p.displayName, p.transform.position + Vector3.up * p.bulk, Hud.Green);
            if ((p.kind == PropKind.Person || p.kind == PropKind.Enemy) && p.bulk > Size * 0.3f) AddStuckLegs(p);
            OnSwallowed?.Invoke(p);
        }

        void Break(Prop p)
        {
            p.gone = true;
            if (World.I) World.I.MarkGone(p.id);
            var b = p.col ? p.col.bounds : new Bounds(p.transform.position, Vector3.one * p.bulk);
            int pieces = Mathf.Clamp(Mathf.RoundToInt(p.bulk * 2f), 3, 7);
            float piece = Mathf.Clamp(p.bulk * 0.3f, 0.12f, 1000f);
            var away = b.center - transform.position;
            away.y = 0f;
            away = away.sqrMagnitude > 0.001f ? away.normalized : Random.onUnitSphere;
            var parent = World.I ? World.I.Dynamic : null;
            for (int i = 0; i < pieces; i++)
            {
                var pos = new Vector3(Random.Range(b.min.x, b.max.x), Random.Range(b.min.y, b.max.y), Random.Range(b.min.z, b.max.z));
                var size = new Vector3(Random.Range(0.6f, 1.2f), Random.Range(0.4f, 0.9f), Random.Range(0.3f, 0.8f)) * piece;
                World.SpawnDebris(parent, pos, size, p.debrisColor, (away + Random.insideUnitSphere * 0.7f + Vector3.up * 0.8f) * (5f + Rpm / 400f) * Mathf.Sqrt(piece / 0.3f));
            }
            Rpm = Mathf.Min(T.maxRpm, Rpm + T.breakGain);
            if (Hud.I) Hud.I.Popup(p.displayName + " 破壊！", b.center + Vector3.up * b.extents.y, Hud.Red);
            CameraRig.Shake(0.25f + Mathf.Min(p.bulk / Size, 1f) * 0.4f);
            Destroy(p.gameObject);
        }

        public void OnFlick(Enemy e)
        {
            Rpm = Mathf.Min(T.maxRpm, Rpm + T.flickGain);
            CameraRig.Shake(0.3f);
        }

        public void TakeHit(int dmg, Vector3 dirToKotatsu, string label)
        {
            if (Dead) return;
            Rpm = Mathf.Max(0f, Rpm - dmg);
            knock = dirToKotatsu.normalized * 7f * Mathf.Sqrt(Size);
            CameraRig.Shake(0.5f);
            if (Hud.I)
            {
                Hud.I.Popup(label + "  -" + dmg + " RPM", transform.position + Vector3.up * Size * 1.2f, Hud.Red, true);
                Hud.I.Flash();
            }
            if (Rpm <= 0f) Die();
        }

        void OnCollisionEnter(Collision c)
        {
            if (Dead || bumpCd > 0f) return;
            if (c.relativeVelocity.magnitude < 3.5f * Mathf.Sqrt(Size)) return;
            bumpCd = 0.6f;
            Rpm = Mathf.Max(0f, Rpm - T.bumpLoss);
            CameraRig.Shake(0.15f);
            if (Hud.I) Hud.I.Popup("ゴツン", transform.position + Vector3.up * Size, Color.white);
        }

        void Die()
        {
            if (Dead) return;
            Dead = true;
            CameraRig.Shake(0.4f);
            OnDied?.Invoke();
        }

        void AddStuckLegs(Prop p)
        {
            if (stuck.Count >= 6) { if (stuck[0]) Destroy(stuck[0]); stuck.RemoveAt(0); }
            float s = Mathf.Clamp(p.bulk / Size, 0.25f, 0.8f);
            var pb = new PB();
            foreach (float x in new[] { -0.1f, 0.1f })
            {
                pb.Box(x, -0.08f, 0.3f, 0.15f, 0.15f, 0.6f, p.pantsColor);
                pb.Box(x, -0.085f, 0.66f, 0.16f, 0.16f, 0.18f, Color.white);
            }
            float side = Random.Range(0, 4) * 90f + Random.Range(-25f, 25f);
            var legs = pb.Make("legs", spinner, Vector3.zero, side, "legs" + ColorUtility.ToHtmlStringRGB(p.pantsColor), collider: false);
            legs.transform.localPosition = Quaternion.Euler(0, side, 0) * new Vector3(0, 0.12f, 0.62f);
            legs.transform.localScale = Vector3.one * s;
            legs.transform.localRotation = Quaternion.Euler(Random.Range(-15f, 5f), side, 0);
            stuck.Add(legs);
        }
    }
}
