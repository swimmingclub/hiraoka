using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KotatsuGame
{
    /// <summary>
    /// Minimal on-screen UI, built from code with uGUI: RPM (top left), swallowed % (top right),
    /// the stage title, a red flash when hit, the touch joystick, and the end-of-stage panel.
    /// </summary>
    public class Hud : MonoBehaviour
    {
        public static Hud I;
        public static readonly Color Red = new Color(1f, 0.42f, 0.35f), Yellow = new Color(1f, 0.88f, 0.31f);
        static readonly Color Track = new Color(0f, 0f, 0f, 0.35f), Cool = new Color(1f, 0.95f, 0.85f), Hot = new Color(1f, 0.45f, 0.15f);

        Tuning T;
        Font font;
        RectTransform root;
        Text rpmText, progText, bigText;
        Image flash, rpmFillImg;
        RectTransform rpmFill, progFill;
        RectTransform joyBase, joyKnob;
        GameObject result;
        float flashA, bigT;
        int shownRpm = -1, shownPct = -1;
        static Sprite round, circle;

        const float BarW = 200f;

        public static Hud Create(Tuning t)
        {
            var go = new GameObject("HUD");
            var h = go.AddComponent<Hud>();
            h.T = t;
            I = h;
            h.Build();
            return h;
        }

        static string TimeStr(float s) => ((int)(s / 60f)) + ":" + ((int)(s % 60f)).ToString("00");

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
            if (round == null) round = MakeSprite(32, 3f, true);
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

            var mid = new Vector2(0.5f, 0.5f);
            flash = Img(Rect(root, "flash", mid, mid, Vector2.zero, new Vector2(4000f, 4000f)), new Color(1f, 0.1f, 0.1f, 0f));

            // RPM (top left): number, and a thin bar that fills toward the stage's max
            var tl = new Vector2(0f, 1f);
            rpmText = Txt(Rect(root, "rpm", tl, tl, new Vector2(24f, -16f), new Vector2(300f, 50f)), "0", 42, Color.white, TextAnchor.UpperLeft);
            var rb = Rect(root, "rpmbar", tl, tl, new Vector2(26f, -66f), new Vector2(BarW, 4f));
            Img(rb, Track, round);
            rpmFill = Rect(rb, "fill", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(4f, 4f));
            rpmFillImg = Img(rpmFill, Cool, round);

            // swallowed % (top right), with a tick at the clear line
            var tr = new Vector2(1f, 1f);
            progText = Txt(Rect(root, "prog", tr, tr, new Vector2(-24f, -16f), new Vector2(200f, 50f)), "0%", 42, Color.white, TextAnchor.UpperRight);
            var pb = Rect(root, "progbar", tr, tr, new Vector2(-24f, -66f), new Vector2(BarW, 4f));
            Img(pb, Track, round);
            progFill = Rect(pb, "fill", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(4f, 4f));
            Img(progFill, Color.white, round);
            Img(Rect(pb, "goal", new Vector2(0f, 0.5f), mid, new Vector2(BarW * T.clearPercent / 100f, 0f), new Vector2(2f, 12f)), Color.white);

            bigText = Txt(Rect(root, "big", mid, mid, new Vector2(0f, 140f), new Vector2(900f, 80f)), "", 48, Color.white, TextAnchor.MiddleCenter);

            // joystick
            joyBase = Rect(root, "joy", Vector2.zero, mid, Vector2.zero, new Vector2(160f, 160f));
            Img(joyBase, new Color(1f, 1f, 1f, 0.18f), circle);
            joyKnob = Rect(joyBase, "knob", mid, mid, Vector2.zero, new Vector2(70f, 70f));
            Img(joyKnob, new Color(1f, 1f, 1f, 0.45f), circle);
            joyBase.gameObject.SetActive(false);
        }

        // ---------------- public API ----------------

        public void Big(string text, float seconds) { bigText.text = text; bigT = seconds; }

        public void Flash() { flashA = 0.3f; }

        public void HideResult()
        {
            if (result) Destroy(result);
            result = null;
            InputReader.BlockPointer = false;
        }

        /// <summary>Clear or game over: title, % and time, "もう一度", and the stage list.</summary>
        public void ShowResult(bool clear, KotatsuController k, Stage stage, float time, GameManager.StageRecord[] records)
        {
            HideResult();
            InputReader.BlockPointer = true;
            var mid = new Vector2(0.5f, 0.5f);
            var panel = Rect(root, "result", mid, mid, Vector2.zero, new Vector2(4000f, 4000f));
            result = panel.gameObject;
            Img(panel, new Color(0f, 0f, 0f, 0.65f)).raycastTarget = true;

            Txt(Rect(panel, "title", mid, mid, new Vector2(0f, 170f), new Vector2(900f, 70f)),
                clear ? "クリア" : "停止", 56, clear ? Yellow : Red, TextAnchor.MiddleCenter, false);
            Txt(Rect(panel, "stats", mid, mid, new Vector2(0f, 110f), new Vector2(900f, 36f)),
                Mathf.FloorToInt(stage.Progress * 100f) + "%　　" + TimeStr(time), 26, Color.white, TextAnchor.MiddleCenter, false);

            int cur = GameManager.I.StageIndex;
            Button(panel, new Vector2(0f, 40f), "もう一度", () => GameManager.I.StartStage(cur));
            for (int i = 0; i < Stages.All.Length; i++)
            {
                int index = i;
                var def = Stages.All[i];
                var r = records[i];
                string label = def.title + "　" + def.name + (r.cleared ? "　<size=16>" + TimeStr(r.bestTime) + "</size>" : "");
                Button(panel, new Vector2(0f, -24f - i * 56f), label, () => GameManager.I.StartStage(index));
            }
        }

        void Button(RectTransform parent, Vector2 pos, string label, UnityEngine.Events.UnityAction onClick)
        {
            var mid = new Vector2(0.5f, 0.5f);
            var b = Rect(parent, "btn", mid, mid, pos, new Vector2(360f, 46f));
            var im = Img(b, new Color(1f, 1f, 1f, 0.92f), round);
            Txt(Rect(b, "t", mid, mid, Vector2.zero, new Vector2(360f, 46f)), label, 22, new Color(0.12f, 0.1f, 0.12f), TextAnchor.MiddleCenter, false);
            im.raycastTarget = true;
            var btn = b.gameObject.AddComponent<Button>();
            btn.targetGraphic = im;
            btn.onClick.AddListener(onClick);
        }

        // ---------------- per frame ----------------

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
                    rpmText.text = rpm.ToString() + "<size=18> rpm</size>";
                    rpmFill.sizeDelta = new Vector2(Mathf.Max(4f, k.Power01 * BarW), 4f);
                    rpmFillImg.color = Color.Lerp(Cool, Hot, Mathf.InverseLerp(0.45f, 1f, k.Power01));
                }
                bool danger = !k.Dead && k.Rpm < 100f;
                rpmText.color = danger && Mathf.Repeat(Time.time * 4f, 1f) < 0.5f ? Red : Color.white;
            }
            var st = Stage.I;
            if (st != null)
            {
                int pct = Mathf.FloorToInt(st.Progress * 100f);
                if (pct != shownPct)
                {
                    shownPct = pct;
                    progText.text = pct + "%";
                    progFill.sizeDelta = new Vector2(Mathf.Max(4f, st.Progress * BarW), 4f);
                }
            }

            bigT -= dt;
            var bc = bigText.color;
            bc.a = Mathf.Clamp01(bigT * 1.5f);
            bigText.color = bc;

            flashA = Mathf.MoveTowards(flashA, 0f, dt * 0.8f);
            flash.color = new Color(1f, 0.1f, 0.1f, flashA);

            bool showJoy = InputReader.Dragging && result == null;
            joyBase.gameObject.SetActive(showJoy);
            if (showJoy)
            {
                float scale = root.rect.width / Mathf.Max(1f, Screen.width);
                joyBase.anchoredPosition = InputReader.DragOrigin * scale;
                var d = (InputReader.DragPos - InputReader.DragOrigin) * scale;
                joyKnob.anchoredPosition = Vector2.ClampMagnitude(d, 55f);
            }
        }
    }
}
