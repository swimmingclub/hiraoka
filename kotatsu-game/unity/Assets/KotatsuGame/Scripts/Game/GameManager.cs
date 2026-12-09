using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;

namespace KotatsuGame
{
    /// <summary>
    /// Put this on one empty GameObject in an empty scene (menu Kotatsu &gt; Setup does it for you).
    /// It builds the whole game from code: no title screen, the kotatsu is already spinning.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager I;

        public Tuning tuning = new Tuning();
        [Tooltip("チェックすると到達済みの再開地点を消して最初から")] public bool resetProgressOnStart;

        [Serializable]
        public class Checkpoint
        {
            public bool unlocked;
            public float x, z, size, rpm;
            public int count;
        }

        public Checkpoint[] checkpoints;
        KotatsuController kotatsu;
        EnemyDirector director;
        World world;
        Hud hud;
        float zoneCheckT;
        int currentZone;
        const string SaveKey = "kotatsu_checkpoints_v1";

        [Serializable] class SaveData { public Checkpoint[] cps; }

        void Awake()
        {
            I = this;
            ApplyPlatformQuality();
            Factory.T = tuning;
            LoadCheckpoints();

            SetupLighting();
            world = World.Create();
            world.transform.SetParent(transform, false);
            kotatsu = KotatsuController.Create(tuning);
            kotatsu.transform.SetParent(transform, false);
            director = new GameObject("EnemyDirector").AddComponent<EnemyDirector>();
            director.transform.SetParent(transform, false);
            director.T = tuning;
            CameraRig.Create(kotatsu);
            gameObject.AddComponent<InputReader>();
            hud = Hud.Create(tuning);

            kotatsu.OnSwallowed += p => { if (director.active) director.heat++; };
            kotatsu.OnDied += () => Invoke(nameof(ShowGameOver), 1.6f);
        }

        void Start() => StartFrom(0);

        void SetupLighting()
        {
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.transform.SetParent(transform, false);
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.96f, 0.88f);
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Hard;
            sun.shadowStrength = 0.55f;
            sun.transform.rotation = Quaternion.Euler(55f, -35f, 0f);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.78f, 0.86f, 1f);
            RenderSettings.ambientEquatorColor = new Color(0.72f, 0.72f, 0.7f);
            RenderSettings.ambientGroundColor = new Color(0.45f, 0.4f, 0.32f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = CameraRig.Sky;
        }

        /// <summary>Restart the whole world from checkpoint i (0 = living room).</summary>
        public void StartFrom(int i)
        {
            CancelInvoke();
            var cp = checkpoints[Mathf.Clamp(i, 0, checkpoints.Length - 1)];
            if (!cp.unlocked) cp = checkpoints[0];
            director.ResetAll();
            world.ResetWorld();
            Vector3 pos = i == 0 ? World.StartPos : new Vector3(cp.x, 0f, cp.z);
            float size = i == 0 ? tuning.startSize : cp.size;
            float rpm = i == 0 ? tuning.startRpm : Mathf.Max(cp.rpm, tuning.startRpm * 2f);
            kotatsu.Begin(pos, size, rpm, i == 0 ? 0 : cp.count);
            director.active = i > 0;
            currentZone = World.ZoneIndex(pos);
            CameraRig.I.Snap();
            hud.HideGameOver();
            hud.Big(i == 0 ? "ゴゴゴゴゴ…" : World.ZoneNames[i] + "から再開！", 2.2f);
            CameraRig.Shake(i == 0 ? 0.6f : 0.2f);
        }

        void Update()
        {
            if (kotatsu == null || kotatsu.Dead) return;
            zoneCheckT -= Time.deltaTime;
            if (zoneCheckT > 0f) return;
            zoneCheckT = 0.5f;
            int z = World.ZoneIndex(kotatsu.transform.position);
            if (z > 0 && !director.active)
            {
                director.active = true;
                hud.Toast("外に出た！ 警察が出動した…");
            }
            if (z > currentZone)
            {
                currentZone = z;
                var cp = checkpoints[z];
                if (!cp.unlocked)
                {
                    cp.unlocked = true;
                    var p = kotatsu.transform.position;
                    cp.x = p.x; cp.z = p.z; cp.size = kotatsu.Size; cp.rpm = kotatsu.Rpm; cp.count = kotatsu.Count;
                    SaveCheckpoints();
                    hud.Toast("▶ " + World.ZoneNames[z] + " に到達！ 再開地点に追加");
                }
                else hud.Toast("▶ " + World.ZoneNames[z]);
            }
        }

        void ShowGameOver() => hud.ShowGameOver(kotatsu, checkpoints);

        void LoadCheckpoints()
        {
            checkpoints = null;
            if (!resetProgressOnStart && PlayerPrefs.HasKey(SaveKey))
            {
                try { checkpoints = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(SaveKey)).cps; }
                catch (Exception) { checkpoints = null; }
            }
            if (checkpoints == null || checkpoints.Length != World.ZoneNames.Length)
            {
                checkpoints = new Checkpoint[World.ZoneNames.Length];
                for (int i = 0; i < checkpoints.Length; i++) checkpoints[i] = new Checkpoint();
            }
            checkpoints[0].unlocked = true;
        }

        void SaveCheckpoints()
        {
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(new SaveData { cps = checkpoints }));
            PlayerPrefs.Save();
        }

        /// <summary>Phones get shorter shadows and no MSAA. 1 on PC.</summary>
        public static float ShadowScale = 1f;

        /// <summary>
        /// Frame pacing and quality per platform.
        /// Web: the browser drives the frame loop (requestAnimationFrame), so targetFrameRate must be -1
        /// and vSync off; any other value makes Unity skip frames on its own timer and stutter.
        /// Phones (Application.isMobilePlatform is true for a phone browser too): lighter shadows, no MSAA.
        /// </summary>
        static void ApplyPlatformQuality()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            Application.targetFrameRate = -1;
            QualitySettings.vSyncCount = 0;
#else
            Application.targetFrameRate = 60;
#endif
            if (Application.isMobilePlatform)
            {
                ShadowScale = 0.6f;
                SetPipelineProperty("msaaSampleCount", 1);
                QualitySettings.antiAliasing = 0;
            }
        }

        /// <summary>URP keeps shadow distance on the pipeline asset; set it by reflection so no URP reference is needed.</summary>
        public static void SetShadowDistance(float d)
        {
            d *= ShadowScale;
            if (GraphicsSettings.currentRenderPipeline == null) { QualitySettings.shadowDistance = d; return; }
            SetPipelineProperty("shadowDistance", d);
        }

        static void SetPipelineProperty(string name, object value)
        {
            var rp = GraphicsSettings.currentRenderPipeline;
            if (rp == null) return;
            var prop = rp.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
            if (prop == null || !prop.CanWrite) return;
            try { prop.SetValue(rp, Convert.ChangeType(value, prop.PropertyType)); }
            catch (Exception) { }
        }
    }
}
