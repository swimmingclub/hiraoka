using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KotatsuGame
{
    /// <summary>
    /// Minimal on-screen UI, built from code with uGUI:
    /// RPM (top left), how much of the stage is swallowed (top right), short messages, popups,
    /// the touch joystick, and the clear / game over panel with stage select.
    /// </summary>
    public class Hud : MonoBehaviour
    {
        public static Hud I;
        public static readonly Color Green = new Color(0.49f, 1f, 0.54f), Red = new Color(1f, 0.42f, 0.35f),
            Yellow = new Color(1f, 0.88f, 0.31f), Blue = new Color(0.45f, 0.8f, 1f);
        static readonly Color Shade = new Color(0.08f, 0.06f, 0.12f, 0.55f), Ink = new Color(0.15f, 0.12f, 0.18f);

        Tuning T;
        Font font;
        RectTransform root;
        Text rpmText, progText, bigText, msgText, hintText;
        Image flash;
        RectTransform rpmFill, progFill;
        RectTransform joyBase, joyKnob;
        GameObject result;
        float flashA, bigT, msgT, hintT = 6f;
        int shownRpm = -1, shownPct = -1;
        static Sprite round, circle;

        class Pop { public RectTransform rt; public Text tx; public Vector3 world; public float t, dur; }
        readonly List<Pop> pops = new List<Pop>();
        int popNext;

        const float BarW = 240f;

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

            var mid = new Vector2(0.5f, 0.5f);
            flash = Img(Rect(root, "flash", mid, mid, Vector2.zero, new Vector2(4000f, 4000f)), new Color(1f, 0.1f, 0.1f, 0f));

            // RPM: number + thin bar (top left)
            var tl = new Vector2(0f, 1f);
            rpmText = Txt(Rect(root, "rpm", tl, tl, new Vector2(22f, -14f), new Vector2(320f, 60f)), "0", 50, Color.white, TextAnchor.UpperLeft);
            var rb = Rect(root, "rpmbar", tl, tl, new Vector2(24f, -76f), new Vector2(BarW, 8f));
            Img(rb, Shade, round);
            rpmFill = Rect(rb, "fill", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(8f, 8f));
            Img(rpmFill, Yellow, round);

            // progress toward the clear line (top right)
            var tr = new Vector2(1f, 1f);
            progText = Txt(Rect(root, "prog", tr, tr, new Vector2(-24f, -20f), new Vector2(320f, 40f)), "", 30, Color.white, TextAnchor.UpperRight);
            var pb = Rect(root, "progbar", tr, tr, new Vector2(-24f, -76f), new Vector2(BarW, 8f));
            Img(pb, Shade, round);
            progFill = Rect(pb, "fill", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(8f, 8f));
            Img(progFill, Green, round);
            Img(Rect(pb, "goal", new Vector2(0f, 0.5f), mid, new Vector2(BarW * T.clearPercent / 100f, 0f), new Vector2(3f, 18f)), Color.white);

            // messages
            bigText = Txt(Rect(root, "big", mid, mid, new Vector2(0f, 140f), new Vector2(900f, 80f)), "", 54, Yellow, TextAnchor.MiddleCenter);
            msgText = Txt(Rect(root, "msg", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(900f, 40f)), "", 28, Color.white, TextAnchor.MiddleCenter);
            hintText = Txt(Rect(root, "hint", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(900f, 30f)),
                "WASD・矢印キー／画面をなぞって移動　　<color=#ff6b5a>▼</color>強い敵は襲ってくる　<color=#73ccff>▼</color>弱い敵は逃げる", 20, Color.white, TextAnchor.MiddleCenter);

            // popups pool
            for (int i = 0; i < 20; i++)
            {
                var prt = Rect(root, "pop", Vector2.zero, mid, Vector2.zero, new Vector2(400f, 40f));
                var tx = Txt(prt, "", 22, Color.white, TextAnchor.MiddleCenter);
                prt.gameObject.SetActive(false);
                pops.Add(new Pop { rt = prt, tx = tx });
            }

            // joystick
            joyBase = Rect(root, "joy", Vector2.zero, mid, Vector2.zero, new Vector2(170f, 170f));
            Img(joyBase, new Color(1f, 1f, 1f, 0.22f), circle);
            joyKnob = Rect(joyBase, "knob", mid, mid, Vector2.zero, new Vector2(76f, 76f));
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
            p.tx.fontSize = big ? 32 : 22;
            p.tx.color = c;
            p.rt.gameObject.SetActive(true);
            PlacePop(p);
        }

        public void Big(string text, float seconds) { bigText.text = text; bigT = seconds; }

        public void Message(string text) { msgText.text = text; msgT = 3f; }

        public void Flash() { flashA = 0.35f; }

        public void HideResult()
        {
            if (result) Destroy(result);
            result = null;
            InputReader.BlockPointer = false;
        }

        /// <summary>Clear or game over: one line of stats, "もう一度", and the stage list.</summary>
        public void ShowResult(bool clear, KotatsuController k, Stage stage, float time, GameManager.StageRecord[] records)
        {
            HideResult();
            InputReader.BlockPointer = true;
            var mid = new Vector2(0.5f, 0.5f);
            var panel = Rect(root, "result", mid, mid, Vector2.zero, new Vector2(4000f, 4000f));
            result = panel.gameObject;
            Img(panel, new Color(0f, 0f, 0f, 0.6f)).raycastTarget = true;

            Txt(Rect(panel, "title", mid, mid, new Vector2(0f, 200f), new Vector2(900f, 80f)),
                clear ? "ステージクリア！" : "回転が止まった…", 60, clear ? Yellow : Red, TextAnchor.MiddleCenter);
            Txt(Rect(panel, "stats", mid, mid, new Vector2(0f, 130f), new Vector2(900f, 40f)),
                "呑みこんだ " + Mathf.RoundToInt(stage.Progress * 100f) + "%（" + k.Count + "こ）　最高 " + Mathf.RoundToInt(k.MaxRpm).ToString("N0") + " RPM　タイム " + TimeStr(time),
                22, Color.white, TextAnchor.MiddleCenter);

            int cur = GameManager.I.StageIndex;
            Button(panel, new Vector2(0f, 60f), "もう一度", Yellow, () => GameManager.I.StartStage(cur));

            for (int i = 0; i <= Stages.All.Length; i++)
            {
                var pos = new Vector2(0f, -10f - i * 56f);
                if (i == Stages.All.Length) { Button(panel, pos, "つぎのステージ（準備中）", new Color(0.45f, 0.45f, 0.5f, 0.8f), null); break; }
                int index = i;
                var def = Stages.All[i];
                var r = records[i];
                string label = def.title + "　" + def.name + (r.cleared ? "　<size=16>クリア " + TimeStr(r.bestTime) + "</size>" : "");
                Button(panel, pos, label, Color.white, () => GameManager.I.StartStage(index));
            }
        }

        void Button(RectTransform parent, Vector2 pos, string label, Color c, UnityEngine.Events.UnityAction onClick)
        {
            var mid = new Vector2(0.5f, 0.5f);
            var b = Rect(parent, "btn", mid, mid, pos, new Vector2(420f, 46f));
            var im = Img(b, c, round);
            Txt(Rect(b, "t", mid, mid, Vector2.zero, new Vector2(420f, 46f)), label, 22, onClick != null ? Ink : new Color(0.85f, 0.85f, 0.9f), TextAnchor.MiddleCenter, false);
            if (onClick == null) return;
            im.raycastTarget = true;
            var btn = b.gameObject.AddComponent<Button>();
            btn.targetGraphic = im;
            btn.onClick.AddListener(onClick);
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
                    rpmText.text = rpm.ToString("N0") + "<size=22> RPM</size>";
                    rpmFill.sizeDelta = new Vector2(Mathf.Max(8f, Mathf.Clamp01(rpm / T.maxRpm) * BarW), 8f);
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
                    progText.text = "<size=20>呑みこんだ</size> " + pct + "%";
                    progFill.sizeDelta = new Vector2(Mathf.Max(8f, st.Progress * BarW), 8f);
                }
            }

            bigT -= dt;
            var bc = bigText.color;
            bc.a = Mathf.Clamp01(bigT * 1.5f);
            bigText.color = bc;

            msgT -= dt;
            msgText.color = new Color(1f, 1f, 1f, Mathf.Clamp01(msgT * 2f));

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

            bool showJoy = InputReader.Dragging && result == null;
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
