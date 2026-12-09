using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KotatsuGame
{
    /// <summary>All on-screen UI, built from code with uGUI: RPM meter, count, popups, joystick, game over / restart picker.</summary>
    public class Hud : MonoBehaviour
    {
        public static Hud I;
        public static readonly Color Green = new Color(0.49f, 1f, 0.54f), Red = new Color(1f, 0.42f, 0.35f),
            Yellow = new Color(1f, 0.88f, 0.31f), Panel = new Color(0.08f, 0.06f, 0.12f, 0.8f), Accent = new Color(1f, 0.81f, 0.25f);

        Tuning T;
        Font font;
        RectTransform root;
        Text rpmText, levelText, countText, lastText, sizeText, bigText, toastText, hintText;
        Image levelPill, flash, toastBg;
        RectTransform barFill;
        RectTransform joyBase, joyKnob;
        GameObject gameOver;
        float flashA, bigT, toastT, hintT = 7f;
        int shownRpm = -1, shownCount = -1;
        static Sprite round, circle;

        class Pop { public RectTransform rt; public Text tx; public Vector3 world; public float t, dur; }
        readonly List<Pop> pops = new List<Pop>();
        int popNext;

        const float BarW = 340f;
        static readonly string[] TickNames = { "ふすま", "壁", "外壁", "塀", "警察\nおかん", "家", "パトカー", "ビル" };

        public static Hud Create(Tuning t)
        {
            var go = new GameObject("HUD");
            var h = go.AddComponent<Hud>();
            h.T = t;
            I = h;
            h.Build();
            return h;
        }

        static float Frac(float rpm) => Mathf.Sqrt(Mathf.Clamp(rpm, 0f, 9999f) / 9999f);

        int[] TickValues() => new[] { T.rpmFusuma, T.rpmInnerWall, T.rpmOuterWall, T.rpmFence, T.rpmFlickPerson, T.rpmHouse, T.rpmFlickCar, T.rpmBuilding };

        static string LevelName(float rpm)
        {
            if (rpm < 250f) return "Lv.1 ヨロヨロ";
            if (rpm < 600f) return "Lv.2 ぬくぬく";
            if (rpm < 900f) return "Lv.3 ぐるぐる";
            if (rpm < 1500f) return "Lv.4 ぶん回し";
            if (rpm < 2500f) return "Lv.5 大回転";
            if (rpm < 4000f) return "Lv.6 超回転";
            if (rpm < 7000f) return "Lv.7 爆回転";
            return "Lv.MAX 神回転";
        }

        static string SizeStr(float s) => s < 10f ? s.ToString("0.00") + " m" : s < 1000f ? s.ToString("0.0") + " m" : (s / 1000f).ToString("0.00") + " km";

        // ---------------- building blocks ----------------

        static Sprite MakeSprite(int size, float radius, bool sliced)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            float c = (size - 1) / 2f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(Mathf.Abs(x - c) - (c - radius), 0f), dy = Mathf.Max(Mathf.Abs(y - c) - (c - radius), 0f);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    byte a = (byte)(Mathf.Clamp01(radius - d + 0.5f) * 255f);
                    px[y * size + x] = new Color32(255, 255, 255, a);
                }
            tex.SetPixels32(px);
            tex.Apply();
            float b = sliced ? radius + 1f : 0f;
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }

        static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        Image Img(RectTransform rt, Color c, Sprite s = null)
        {
            var im = rt.gameObject.AddComponent<Image>();
            im.sprite = s;
            if (s == round) im.type = Image.Type.Sliced;
            im.color = c;
            im.raycastTarget = false;
            return im;
        }

        Text Txt(RectTransform rt, string s, int size, Color c, TextAnchor anchor, bool outline = true)
        {
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font;
            t.text = s;
            t.fontSize = size;
            t.color = c;
            t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.supportRichText = true;
            if (outline)
            {
                var o = rt.gameObject.AddComponent<Outline>();
                o.effectColor = new Color(0.1f, 0.08f, 0.12f, 0.9f);
                o.effectDistance = new Vector2(2f, -2f);
            }
            return t;
        }

        static Font LoadFont()
        {
            var f = Resources.Load<Font>("KotatsuFont");
            if (f != null) return f;
            Debug.LogWarning("[Kotatsu] Resources/KotatsuFont not found; Japanese text may not show in WebGL builds.");
            return Font.CreateDynamicFontFromOSFont(new[] { "Hiragino Sans", "Yu Gothic", "Meiryo", "Noto Sans CJK JP", "Arial" }, 32);
        }

        void Build()
        {
            font = LoadFont();
            if (round == null) round = MakeSprite(32, 12f, true);
            if (circle == null) circle = MakeSprite(128, 63f, false);

            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();
            root = (RectTransform)transform;

#if UNITY_2023_1_OR_NEWER
            bool hasEs = FindFirstObjectByType<EventSystem>() != null;
#else
            bool hasEs = FindObjectOfType<EventSystem>() != null;
#endif
            if (!hasEs)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
                es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
                es.AddComponent<StandaloneInputModule>();
#endif
            }

            var tl = new Vector2(0f, 1f);
            flash = Img(Rect(root, "flash", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4000f, 4000f)), new Color(1f, 0.1f, 0.1f, 0f));

            // RPM panel
            var rp = Rect(root, "rpm", tl, tl, new Vector2(18f, -18f), new Vector2(376f, 168f));
            Img(rp, Panel, round);
            Txt(Rect(rp, "label", tl, tl, new Vector2(16f, -8f), new Vector2(200f, 24f)), "コタツ回転数", 17, Accent, TextAnchor.UpperLeft, false);
            rpmText = Txt(Rect(rp, "value", tl, tl, new Vector2(14f, -28f), new Vector2(340f, 56f)), "0", 46, Color.white, TextAnchor.UpperLeft);
            var bar = Rect(rp, "bar", tl, tl, new Vector2(18f, -88f), new Vector2(BarW, 16f));
            Img(bar, new Color(0.23f, 0.2f, 0.28f), round);
            barFill = Rect(bar, "fill", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(10f, 16f));
            Img(barFill, Yellow, round);
            var ticks = TickValues();
            for (int i = 0; i < ticks.Length; i++)
            {
                float x = Frac(ticks[i]) * BarW;
                Img(Rect(bar, "tick", new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, 0f), new Vector2(3f, 24f)), Color.white);
                Txt(Rect(bar, "tl", new Vector2(0f, 0.5f), new Vector2(0.5f, 1f), new Vector2(x, i % 2 == 0 ? -12f : -27f), new Vector2(60f, 14f)),
                    TickNames[i].Replace("\n", ""), 11, new Color(0.85f, 0.85f, 0.85f), TextAnchor.UpperCenter, false);
            }
            var pill = Rect(rp, "level", tl, tl, new Vector2(16f, -136f), new Vector2(170f, 24f));
            levelPill = Img(pill, Red, round);
            levelText = Txt(Rect(pill, "t", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(170f, 24f)), "", 16, Color.white, TextAnchor.MiddleCenter, false);

            // count panel
            var tr = new Vector2(1f, 1f);
            var cp = Rect(root, "count", tr, tr, new Vector2(-18f, -18f), new Vector2(270f, 140f));
            Img(cp, Panel, round);
            Txt(Rect(cp, "label", tr, tr, new Vector2(-16f, -8f), new Vector2(200f, 22f)), "呑みこんだ数", 15, new Color(0.75f, 0.75f, 0.8f), TextAnchor.UpperRight, false);
            countText = Txt(Rect(cp, "v", tr, tr, new Vector2(-16f, -26f), new Vector2(240f, 50f)), "0", 42, Color.white, TextAnchor.UpperRight);
            lastText = Txt(Rect(cp, "last", tr, tr, new Vector2(-16f, -80f), new Vector2(240f, 22f)), "", 16, Accent, TextAnchor.UpperRight, false);
            sizeText = Txt(Rect(cp, "size", tr, tr, new Vector2(-16f, -106f), new Vector2(240f, 24f)), "", 18, Color.white, TextAnchor.UpperRight, false);

            // messages
            bigText = Txt(Rect(root, "big", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 130f), new Vector2(900f, 80f)), "", 58, Yellow, TextAnchor.MiddleCenter);
            var tb = Rect(root, "toast", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -196f), new Vector2(560f, 46f));
            toastBg = Img(tb, new Color(0.08f, 0.06f, 0.12f, 0f), round);
            toastText = Txt(Rect(tb, "t", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 46f)), "", 22, Color.white, TextAnchor.MiddleCenter);
            hintText = Txt(Rect(root, "hint", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(900f, 30f)),
                "WASD・矢印キー／画面をドラッグで移動", 22, Color.white, TextAnchor.MiddleCenter);

            // popups pool
            for (int i = 0; i < 24; i++)
            {
                var prt = Rect(root, "pop", new Vector2(0f, 0f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400f, 40f));
                var tx = Txt(prt, "", 22, Color.white, TextAnchor.MiddleCenter);
                prt.gameObject.SetActive(false);
                pops.Add(new Pop { rt = prt, tx = tx });
            }

            // joystick
            joyBase = Rect(root, "joy", Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(170f, 170f));
            Img(joyBase, new Color(1f, 1f, 1f, 0.22f), circle);
            joyKnob = Rect(joyBase, "knob", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(76f, 76f));
            Img(joyKnob, new Color(1f, 1f, 1f, 0.55f), circle);
            joyBase.gameObject.SetActive(false);
        }

        // ---------------- public API ----------------

        public void Popup(string text, Vector3 world, Color c, bool big = false)
        {
            var p = pops[popNext];
            popNext = (popNext + 1) % pops.Count;
            p.world = world;
            p.t = 0f;
            p.dur = big ? 1.4f : 1.0f;
            p.tx.text = text;
            p.tx.fontSize = big ? 34 : 22;
            p.tx.color = c;
            p.rt.gameObject.SetActive(true);
            PlacePop(p);
        }

        public void Big(string text, float seconds) { bigText.text = text; bigT = seconds; }

        public void Toast(string text) { toastText.text = text; toastT = 3.2f; }

        public void Flash() { flashA = 0.35f; }

        public void HideGameOver()
        {
            if (gameOver) Destroy(gameOver);
            gameOver = null;
            InputReader.BlockPointer = false;
        }

        public void ShowGameOver(KotatsuController k, GameManager.Checkpoint[] cps)
        {
            HideGameOver();
            InputReader.BlockPointer = true;
            var panel = Rect(root, "gameover", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4000f, 4000f));
            gameOver = panel.gameObject;
            var dim = Img(panel, new Color(0f, 0f, 0f, 0.62f));
            dim.raycastTarget = true;
            var mid = new Vector2(0.5f, 0.5f);
            Txt(Rect(panel, "title", mid, mid, new Vector2(0f, 270f), new Vector2(900f, 80f)), "回転停止…", 64, Red, TextAnchor.MiddleCenter);
            Txt(Rect(panel, "stats", mid, mid, new Vector2(0f, 196f), new Vector2(640f, 60f)),
                "呑みこんだ数 " + k.Count.ToString("N0") + "\n最大サイズ " + SizeStr(k.MaxSize) + "　／　最高 " + Mathf.RoundToInt(k.MaxRpm).ToString("N0") + " RPM",
                21, Color.white, TextAnchor.MiddleCenter);
            Txt(Rect(panel, "q", mid, mid, new Vector2(0f, 144f), new Vector2(600f, 36f)), "どこから再開する？", 26, Accent, TextAnchor.MiddleCenter);

            for (int i = 0; i < cps.Length; i++)
            {
                int index = i;
                bool open = cps[i].unlocked;
                var b = Rect(panel, "cp" + i, mid, mid, new Vector2(0f, 96f - i * 52f), new Vector2(460f, 44f));
                var im = Img(b, open ? new Color(1f, 1f, 1f, 0.95f) : new Color(0.4f, 0.4f, 0.45f, 0.7f), round);
                im.raycastTarget = open;
                string label = open
                    ? World.ZoneNames[i] + (i == 0 ? "（最初から）" : "　<size=16>サイズ " + SizeStr(cps[i].size) + "</size>")
                    : "？？？　<size=16>まだ行ったことがない</size>";
                Txt(Rect(b, "t", mid, mid, Vector2.zero, new Vector2(460f, 44f)), label, 22, open ? new Color(0.15f, 0.12f, 0.18f) : new Color(0.8f, 0.8f, 0.85f), TextAnchor.MiddleCenter, false);
                if (open)
                {
                    var btn = b.gameObject.AddComponent<Button>();
                    btn.targetGraphic = im;
                    btn.onClick.AddListener(() => GameManager.I.StartFrom(index));
                }
            }
        }

        // ---------------- per frame ----------------

        void PlacePop(Pop p)
        {
            var cam = CameraRig.I ? CameraRig.I.cam : Camera.main;
            if (cam == null) return;
            var sp = cam.WorldToScreenPoint(p.world);
            if (sp.z < 0f) { p.rt.gameObject.SetActive(false); return; }
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, sp, null, out var local);
            p.rt.anchoredPosition = local + root.rect.size * 0.5f + Vector2.up * (p.t * 70f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            var k = KotatsuController.I;
            if (k != null)
            {
                int rpm = Mathf.RoundToInt(k.Rpm);
                if (rpm != shownRpm)
                {
                    shownRpm = rpm;
                    rpmText.text = rpm.ToString("N0") + "<size=20> RPM</size>";
                    barFill.sizeDelta = new Vector2(Mathf.Max(10f, Frac(rpm) * BarW), 16f);
                    levelText.text = LevelName(rpm);
                }
                bool danger = !k.Dead && k.Rpm < 120f;
                rpmText.color = danger && Mathf.Repeat(Time.time * 4f, 1f) < 0.5f ? Red : Color.white;
                if (k.Count != shownCount)
                {
                    shownCount = k.Count;
                    countText.text = k.Count.ToString("N0");
                    lastText.text = k.LastName.Length > 0 ? "+1 " + k.LastName : "— まだ何も —";
                }
                sizeText.text = "サイズ " + SizeStr(k.Size);
            }

            bigT -= dt;
            var bc = bigText.color;
            bc.a = Mathf.Clamp01(bigT * 1.5f);
            bigText.color = bc;

            toastT -= dt;
            float ta = Mathf.Clamp01(toastT * 2f);
            toastText.color = new Color(1f, 1f, 1f, ta);
            toastBg.color = new Color(0.08f, 0.06f, 0.12f, 0.75f * ta);

            hintT -= dt;
            hintText.color = new Color(1f, 1f, 1f, Mathf.Clamp01(hintT));

            flashA = Mathf.MoveTowards(flashA, 0f, dt * 0.8f);
            flash.color = new Color(1f, 0.1f, 0.1f, flashA);

            foreach (var p in pops)
            {
                if (!p.rt.gameObject.activeSelf) continue;
                p.t += dt / p.dur;
                if (p.t >= 1f) { p.rt.gameObject.SetActive(false); continue; }
                var c = p.tx.color;
                c.a = 1f - p.t * p.t;
                p.tx.color = c;
                PlacePop(p);
            }

            bool showJoy = InputReader.Dragging && gameOver == null;
            joyBase.gameObject.SetActive(showJoy);
            if (showJoy)
            {
                float scale = root.rect.width / Mathf.Max(1f, Screen.width);
                joyBase.anchoredPosition = InputReader.DragOrigin * scale;
                var d = (InputReader.DragPos - InputReader.DragOrigin) * scale;
                joyKnob.anchoredPosition = Vector2.ClampMagnitude(d, 60f);
            }
        }
    }
}
