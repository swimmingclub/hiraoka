using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;

namespace KotatsuGame
{
    /// <summary>
    /// Put this on one empty GameObject in an empty scene (menu Kotatsu &gt; Setup does it for you).
    /// It builds the whole game from code: no title screen, the kotatsu is already spinning in stage 1.
    /// Clear a stage by swallowing most of what is in it; RPM 0 is game over.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager I;

        public Tuning tuning = new Tuning();
        [Tooltip("チェックするとクリア記録を消して始める")] public bool resetProgressOnStart;

        [Serializable]
        public class StageRecord
        {
            public bool cleared;
            public float bestTime;
        }

        [Serializable] class SaveData { public StageRecord[] stages; }

        public StageRecord[] records;
        public int StageIndex { get; private set; }
        public float PlayTime { get; private set; }

        KotatsuController kotatsu;
        Stage stage;
        Hud hud;
        bool policeCame, cleared;
        const string SaveKey = "kotatsu_stages_v1";

        void Awake()
        {
            I = this;
            ApplyPlatformQuality();
            Factory.T = tuning;
            LoadRecords();

            SetupLighting();
            stage = Stage.Create();
            stage.transform.SetParent(transform, false);
            kotatsu = KotatsuController.Create(tuning);
            kotatsu.transform.SetParent(transform, false);
            CameraRig.Create(kotatsu);
            gameObject.AddComponent<InputReader>();
            hud = Hud.Create(tuning);

            kotatsu.OnDied += () => Invoke(nameof(ShowGameOver), 1.6f);
        }

        void Start() => StartStage(0);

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

        /// <summary>(Re)start stage i from the beginning.</summary>
        public void StartStage(int i)
        {
            CancelInvoke();
            StageIndex = Mathf.Clamp(i, 0, Stages.All.Length - 1);
            var def = Stages.All[StageIndex];
            stage.Load(def);
            kotatsu.Begin(def.start, tuning.startRpm);
            PlayTime = 0f;
            policeCame = false;
            cleared = false;
            CameraRig.I.Snap();
            hud.HideResult();
            hud.Big(def.title + "　" + def.name, 2.2f);
            CameraRig.Shake(0.6f);
        }

        void Update()
        {
            if (kotatsu == null || kotatsu.Dead || cleared) return;
            PlayTime += Time.deltaTime;
            float pct = stage.Progress * 100f;

            if (!policeCame && StageIndex == 0 && pct >= tuning.policePercent)
            {
                policeCame = true;
                HomeBuilder.SpawnPolice(stage.Root, 0);
                HomeBuilder.SpawnPolice(stage.Root, 1);
                hud.Message("玄関から警察が来た！");
            }

            if (pct >= tuning.clearPercent) Clear();
        }

        void Clear()
        {
            cleared = true;
            kotatsu.Paused = true;
            var r = records[StageIndex];
            bool best = !r.cleared || PlayTime < r.bestTime;
            r.cleared = true;
            if (best) r.bestTime = PlayTime;
            SaveRecords();
            hud.Big("ステージクリア！", 3f);
            CameraRig.Shake(0.4f);
            Invoke(nameof(ShowClear), 1.6f);
        }

        void ShowClear() => hud.ShowResult(true, kotatsu, stage, PlayTime, records);
        void ShowGameOver() => hud.ShowResult(false, kotatsu, stage, PlayTime, records);

        void LoadRecords()
        {
            records = null;
            if (!resetProgressOnStart && PlayerPrefs.HasKey(SaveKey))
            {
                try { records = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(SaveKey)).stages; }
                catch (Exception) { records = null; }
            }
            var fresh = new StageRecord[Stages.All.Length];
            for (int i = 0; i < fresh.Length; i++)
                fresh[i] = records != null && i < records.Length && records[i] != null ? records[i] : new StageRecord();
            records = fresh;
        }

        void SaveRecords()
        {
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(new SaveData { stages = records }));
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
