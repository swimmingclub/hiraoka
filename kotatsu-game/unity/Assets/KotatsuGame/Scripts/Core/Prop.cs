using UnityEngine;

namespace KotatsuGame
{
    public enum PropKind { Item, Person, Animal, Furniture, Vehicle, Building, Wall, Debris, Enemy, Nature }

    /// <summary>Anything the kotatsu can swallow or break.</summary>
    public class Prop : MonoBehaviour
    {
        public string displayName = "なにか";
        [Tooltip("大きさの目安(m)。大きいほど呑むのに高い回転数が要る")] public float bulk = 1f;
        [Tooltip("0なら壊せない。この回転数以上で体当たりすると壊れる")] public int breakRpm;
        public bool swallowable = true;
        public PropKind kind;
        public long id = -1;
        public Color debrisColor = Color.gray;
        public Color pantsColor = new Color(0.2f, 0.22f, 0.3f);

        [System.NonSerialized] public bool gone;
        [System.NonSerialized] public bool counted; // part of the stage's "swallow N%" goal
        [System.NonSerialized] public Collider col;
        [System.NonSerialized] public Transform visual;

        public static Prop Setup(GameObject go, string name, float bulk, PropKind kind, int breakRpm = 0, bool swallowable = true)
        {
            var p = go.AddComponent<Prop>();
            p.displayName = name;
            p.bulk = bulk * go.transform.localScale.x;
            p.kind = kind;
            p.breakRpm = breakRpm;
            p.swallowable = swallowable;
            p.col = go.GetComponent<Collider>();
            p.visual = go.transform.Find("v");
            return p;
        }
    }

    /// <summary>Spirals a swallowed object into the kotatsu, then removes it.</summary>
    public class SwallowAnim : MonoBehaviour
    {
        public Transform target;
        public float targetSize = 1f;
        float t;
        Vector3 startPos, startScale;
        float startAng, startR;
        const float Dur = 0.4f;

        void Start()
        {
            startPos = transform.position;
            startScale = transform.localScale;
            var d = startPos - target.position;
            startAng = Mathf.Atan2(d.z, d.x);
            startR = new Vector2(d.x, d.z).magnitude;
        }

        void Update()
        {
            if (target == null) { Destroy(gameObject); return; }
            t += Time.deltaTime / Dur;
            float e = t * t;
            float ang = startAng + e * 7f;
            float r = Mathf.Lerp(startR, 0f, e);
            var c = target.position;
            float y = Mathf.Lerp(startPos.y, c.y + targetSize * 0.25f, e) + Mathf.Sin(t * Mathf.PI) * targetSize * 0.4f;
            transform.position = new Vector3(c.x + Mathf.Cos(ang) * r, y, c.z + Mathf.Sin(ang) * r);
            transform.localScale = startScale * Mathf.Max(0f, 1f - e);
            transform.Rotate(0f, 900f * Time.deltaTime, 400f * Time.deltaTime, Space.Self);
            if (t >= 1f) Destroy(gameObject);
        }
    }

    /// <summary>A flying piece of a broken wall / fence / building. Lands and stays as a swallowable prop.</summary>
    public class Debris : MonoBehaviour
    {
        public Vector3 vel;
        public Vector3 spin;
        public float gravity = 20f;
        public float half = 0.1f;

        void Update()
        {
            float dt = Time.deltaTime;
            vel.y -= gravity * dt;
            var p = transform.position + vel * dt;
            transform.Rotate(spin * dt, Space.World);
            if (p.y <= half)
            {
                p.y = half;
                transform.position = p;
                Destroy(this);
                return;
            }
            transform.position = p;
        }
    }

    /// <summary>Pets and bystanders: wander about, run away when the kotatsu can eat them.</summary>
    public class Wanderer : MonoBehaviour
    {
        public float speed = 1.2f;
        public float roam = 5f;
        Prop prop;
        Vector3 dir, home;
        float timer, checkT, phase, scale;

        void Start()
        {
            prop = GetComponent<Prop>();
            home = transform.position;
            phase = Random.value * 10f;
            scale = transform.localScale.x;
            PickDir();
        }

        void PickDir()
        {
            float a = Random.value * Mathf.PI * 2f;
            dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            timer = Random.Range(1.5f, 4f);
            if (Random.value < 0.3f) dir = Vector3.zero;
        }

        void Update()
        {
            var k = KotatsuController.I;
            if (k == null || prop == null || prop.gone) return;
            var to = transform.position - k.transform.position;
            to.y = 0f;
            float d = to.magnitude;
            float act = KotatsuController.ViewRadius;
            if (d > act) return;
            float dt = Time.deltaTime;

            bool flee = !k.Dead && d < k.Radius * 3f + 4f * scale && k.CanSwallow(prop);
            if (flee) dir = to / Mathf.Max(d, 0.01f);
            else
            {
                timer -= dt;
                if (timer <= 0f) PickDir();
                var fromHome = transform.position - home;
                fromHome.y = 0f;
                if (fromHome.sqrMagnitude > roam * roam * scale * scale) dir = -fromHome.normalized;
            }

            checkT -= dt;
            if (checkT <= 0f && dir != Vector3.zero)
            {
                checkT = 0.25f;
                if (Physics.Raycast(transform.position + Vector3.up * 0.5f * scale, dir, out var hit, 0.9f * scale, ~0, QueryTriggerInteraction.Ignore)
                    && hit.rigidbody == null)
                {
                    dir = Quaternion.Euler(0f, Random.Range(100f, 260f), 0f) * dir;
                }
            }

            float sp = speed * scale * (flee ? 2.4f : 1f);
            if (dir != Vector3.zero)
            {
                transform.position += dir * sp * dt;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 10f * dt);
            }

            if (prop.visual != null)
            {
                phase += dt * (flee ? 16f : 9f) * (dir == Vector3.zero ? 0.3f : 1f);
                prop.visual.localPosition = Vector3.up * Mathf.Abs(Mathf.Sin(phase)) * 0.08f;
                prop.visual.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(phase * 0.5f) * (flee ? 12f : 4f));
            }
        }
    }
}
