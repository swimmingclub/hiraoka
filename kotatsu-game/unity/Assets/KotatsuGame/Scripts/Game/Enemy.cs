using System.Collections.Generic;
using UnityEngine;

namespace KotatsuGame
{
    public enum EnemyType { Police, Mom, PoliceCar }

    /// <summary>
    /// Police officers, police cars and "mothers from all over Japan".
    /// They chase and hit the kotatsu (lowers RPM). With enough RPM the kotatsu flicks them away;
    /// a flicked enemy lies dizzy for a while and can then be swallowed.
    /// </summary>
    public class Enemy : MonoBehaviour
    {
        public static readonly List<Enemy> All = new List<Enemy>();

        enum St { Chase, Windup, Cool, Fly, Stun }

        public EnemyType type;
        public int flickRpm;
        [System.NonSerialized] public Prop prop;

        St st;
        float t, scale, radius, speed, phase, range;
        int dmg;
        string hitLabel;
        Vector3 vel, chargeDir;

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public void Setup(EnemyType ty, float sc, Tuning T)
        {
            type = ty;
            scale = sc;
            prop = GetComponent<Prop>();
            prop.swallowable = false;
            phase = Random.value * 10f;
            switch (ty)
            {
                case EnemyType.Police:
                    speed = 3.4f; dmg = T.dmgPolice; flickRpm = T.rpmFlickPerson; radius = 0.3f; range = 0.7f; hitLabel = "警棒でゴンッ！";
                    break;
                case EnemyType.Mom:
                    speed = 3.8f; dmg = T.dmgMom; flickRpm = T.rpmFlickPerson; radius = 0.3f; range = 0.7f; hitLabel = "おたまでバシッ！";
                    break;
                default:
                    speed = 9f; dmg = T.dmgCar; flickRpm = T.rpmFlickCar; radius = 1.1f; range = 0.2f; hitLabel = "パトカーがドカン！";
                    break;
            }
            float s = Mathf.Sqrt(sc);
            speed *= s;
            dmg = Mathf.RoundToInt(dmg * Mathf.Lerp(1f, s, 0.3f));
            radius *= sc;
            range *= sc;
            st = St.Chase;
        }

        void Update()
        {
            var k = KotatsuController.I;
            if (k == null || prop == null || prop.gone) return;
            float dt = Time.deltaTime;
            phase += dt * 10f;
            var to = k.transform.position - transform.position;
            to.y = 0f;
            float d = to.magnitude;
            var dir = d > 0.001f ? to / d : Vector3.forward;
            float gap = d - k.Radius - radius;

            if (k.Dead && st != St.Fly)
            {
                Bob(0.3f, 0f);
                return;
            }

            switch (st)
            {
                case St.Chase:
                    if (gap < 0.15f * scale && k.CanFlick(this)) { Flick(-dir, k); break; }
                    if (type == EnemyType.PoliceCar)
                    {
                        if (chargeDir == Vector3.zero) chargeDir = dir;
                        chargeDir = Vector3.RotateTowards(chargeDir, dir, 1.6f * dt, 0f);
                        Move(chargeDir, speed, dt);
                        if (gap < range) { k.TakeHit(dmg, chargeDir, hitLabel); st = St.Cool; t = 1.6f; }
                    }
                    else
                    {
                        Move(dir, speed, dt);
                        if (gap < range) { st = St.Windup; t = 0.35f; }
                    }
                    Bob(1f, 0f);
                    break;

                case St.Windup:
                    t -= dt;
                    Face(dir, dt);
                    if (gap < 0.15f * scale && k.CanFlick(this)) { Flick(-dir, k); break; }
                    Lean(-25f);
                    if (t <= 0f)
                    {
                        if (gap < range + 0.5f * scale) k.TakeHit(dmg, dir, hitLabel);
                        st = St.Cool;
                        t = 0.9f;
                        Lean(30f);
                    }
                    break;

                case St.Cool:
                    t -= dt;
                    if (type == EnemyType.PoliceCar) Move(chargeDir, speed, dt);
                    else Move(-dir, speed * 0.4f, dt);
                    if (gap < 0.15f * scale && k.CanFlick(this)) { Flick(-dir, k); break; }
                    if (t <= 0f) { st = St.Chase; Lean(0f); }
                    break;

                case St.Fly:
                    vel.y -= 22f * Mathf.Sqrt(scale) * dt;
                    transform.position += vel * dt;
                    if (prop.visual) prop.visual.Rotate(new Vector3(540f, 0f, 300f) * dt, Space.Self);
                    if (transform.position.y <= 0f)
                    {
                        var p = transform.position; p.y = 0f; transform.position = p;
                        st = St.Stun;
                        t = k.T.stunTime;
                        prop.swallowable = true;
                        if (prop.visual) { prop.visual.localRotation = Quaternion.Euler(-90f, 0f, 0f); prop.visual.localPosition = Vector3.up * 0.2f; }
                    }
                    break;

                case St.Stun:
                    t -= dt;
                    if (prop.visual) prop.visual.localRotation = Quaternion.Euler(-90f, phase * 30f, 0f);
                    if (t <= 0f)
                    {
                        st = St.Chase;
                        prop.swallowable = false;
                        if (prop.visual) { prop.visual.localRotation = Quaternion.identity; prop.visual.localPosition = Vector3.zero; }
                    }
                    break;
            }
        }

        void Move(Vector3 dir, float sp, float dt)
        {
            transform.position += dir * sp * dt;
            Face(dir, dt);
        }

        void Face(Vector3 dir, float dt)
        {
            if (dir.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 8f * dt);
        }

        void Bob(float amount, float lean)
        {
            if (prop.visual == null || type == EnemyType.PoliceCar) return;
            prop.visual.localPosition = Vector3.up * Mathf.Abs(Mathf.Sin(phase)) * 0.1f * amount;
        }

        void Lean(float deg)
        {
            if (prop.visual == null || type == EnemyType.PoliceCar) return;
            prop.visual.localRotation = Quaternion.Euler(deg, 0f, 0f);
        }

        void Flick(Vector3 away, KotatsuController k)
        {
            st = St.Fly;
            float s = Mathf.Sqrt(scale);
            vel = (away * (8f + k.Rpm / 350f) + Vector3.up * 9f) * s;
            transform.position += Vector3.up * 0.05f;
            k.OnFlick(this);
            if (Hud.I) Hud.I.Popup("はじいた！", transform.position + Vector3.up * 2f * scale, Hud.Yellow, true);
        }
    }

    /// <summary>Sends enemies after the kotatsu once it has left the house. More swallowing = more heat.</summary>
    public class EnemyDirector : MonoBehaviour
    {
        public Tuning T;
        public bool active;
        public int heat;
        float spawnT = 3f;
        int nextWave;

        public void ResetAll()
        {
            for (int i = Enemy.All.Count - 1; i >= 0; i--)
                if (Enemy.All[i]) Destroy(Enemy.All[i].gameObject);
            Enemy.All.Clear();
            active = false;
            heat = 0;
            spawnT = 3f;
            nextWave = T.momWaveEvery;
        }

        void Update()
        {
            var k = KotatsuController.I;
            if (!active || k == null || k.Dead) return;

            spawnT -= Time.deltaTime;
            int max = Mathf.Min(T.maxEnemies, 2 + heat / Mathf.Max(1, T.heatPerEnemy));
            if (spawnT <= 0f && Enemy.All.Count < max)
            {
                spawnT = T.spawnInterval;
                float r = Random.value;
                var type = r < 0.45f ? EnemyType.Police : r < 0.85f || heat < 20 ? EnemyType.Mom : EnemyType.PoliceCar;
                Spawn(type, k, Random.value * Mathf.PI * 2f);
            }

            if (heat >= nextWave)
            {
                nextWave += T.momWaveEvery;
                float a0 = Random.value * Mathf.PI * 2f;
                for (int i = 0; i < 6; i++) Spawn(EnemyType.Mom, k, a0 + i * 0.25f);
                if (Hud.I) Hud.I.Toast("全国のお母さんが集結！");
            }

            float far = k.ViewRadius * 2.5f;
            for (int i = Enemy.All.Count - 1; i >= 0; i--)
            {
                var e = Enemy.All[i];
                if (e && (e.transform.position - k.transform.position).sqrMagnitude > far * far) Destroy(e.gameObject);
            }
        }

        public void Spawn(EnemyType type, KotatsuController k, float angle)
        {
            float sc = type == EnemyType.PoliceCar
                ? Mathf.Max(1f, k.Size / 3.2f * Random.Range(0.7f, 1.3f))
                : Mathf.Max(1f, k.Size / 1.1f * Random.Range(0.7f, 1.25f));
            float dist = k.ViewRadius * 0.55f;
            var pos = k.transform.position + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * dist;
            var go = type == EnemyType.PoliceCar ? Factory.PoliceCar(World.I.Dynamic, pos, 0f, sc)
                : Factory.EnemyPerson(World.I.Dynamic, pos, type == EnemyType.Mom, sc, Random.Range(0, 100000));
            var e = go.AddComponent<Enemy>();
            e.Setup(type, sc, T);
        }
    }
}
