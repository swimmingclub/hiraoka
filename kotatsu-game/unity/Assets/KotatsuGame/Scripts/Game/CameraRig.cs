using UnityEngine;

namespace KotatsuGame
{
    /// <summary>Fixed-angle follow camera. Screen up = world north.</summary>
    public class CameraRig : MonoBehaviour
    {
        public static CameraRig I;
        public static readonly Color Sky = new Color(0.62f, 0.82f, 0.96f);

        public Camera cam;
        KotatsuController target;
        Vector3 focus;
        float dist, shake, shadowT;
        const float Pitch = 52f;

        public static CameraRig Create(KotatsuController k)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            var rig = go.AddComponent<CameraRig>();
            rig.cam = go.AddComponent<Camera>();
            rig.cam.clearFlags = CameraClearFlags.SolidColor;
            rig.cam.backgroundColor = Sky;
            rig.cam.fieldOfView = 45f;
            go.AddComponent<AudioListener>();
            rig.target = k;
            I = rig;
            return rig;
        }

        float WantedDist()
        {
            float d = 6.5f + KotatsuController.Size * 6.5f;
            if (cam.aspect < 1f) d *= 1.25f / Mathf.Max(cam.aspect, 0.45f) * 0.8f; // portrait phones see less sideways
            return d;
        }

        public void Snap()
        {
            focus = target.transform.position;
            dist = WantedDist();
            LateUpdate();
        }

        public static void Shake(float amount) { if (I) I.shake = Mathf.Max(I.shake, amount); }

        void LateUpdate()
        {
            if (target == null) return;
            float dt = Time.deltaTime;
            focus = Vector3.Lerp(focus, target.transform.position, 1f - Mathf.Exp(-8f * dt));
            dist = Mathf.Lerp(dist, WantedDist(), 1f - Mathf.Exp(-2f * dt));
            var rot = Quaternion.Euler(Pitch, 0f, 0f);
            var pos = focus + Vector3.up * KotatsuController.Size * 0.3f - rot * Vector3.forward * dist;
            if (shake > 0f)
            {
                pos += Random.insideUnitSphere * shake * 0.25f * Mathf.Sqrt(KotatsuController.Size);
                shake = Mathf.MoveTowards(shake, 0f, dt * 1.8f);
            }
            transform.SetPositionAndRotation(pos, rot);

            float view = KotatsuController.ViewRadius;
            cam.nearClipPlane = Mathf.Max(0.1f, dist * 0.02f);
            cam.farClipPlane = dist + view * 1.6f;
            RenderSettings.fogStartDistance = dist + view * 0.55f;
            RenderSettings.fogEndDistance = dist + view * 1.05f;

            shadowT -= dt;
            if (shadowT <= 0f)
            {
                shadowT = 1f;
                GameManager.SetShadowDistance(dist * 2.2f);
            }
        }
    }

    /// <summary>
    /// Movement input for PC and phones: WASD / arrow keys, or drag anywhere on the screen
    /// (a joystick appears where the finger / mouse went down).
    /// </summary>
    public class InputReader : MonoBehaviour
    {
        public static Vector2 Move;
        public static bool Dragging;
        public static Vector2 DragOrigin, DragPos;
        public static bool BlockPointer;

        void Update()
        {
            Vector2 key = Vector2.zero;
            bool down = false;
            Vector2 pos = Vector2.zero;
#if ENABLE_INPUT_SYSTEM
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) key.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) key.y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) key.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) key.x -= 1f;
            }
            var ts = UnityEngine.InputSystem.Touchscreen.current;
            if (ts != null && ts.primaryTouch.press.isPressed)
            {
                down = true;
                pos = ts.primaryTouch.position.ReadValue();
            }
            else
            {
                var m = UnityEngine.InputSystem.Mouse.current;
                if (m != null && m.leftButton.isPressed)
                {
                    down = true;
                    pos = m.position.ReadValue();
                }
            }
#else
            key = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            if (Input.touchCount > 0)
            {
                down = true;
                pos = Input.GetTouch(0).position;
            }
            else if (Input.GetMouseButton(0))
            {
                down = true;
                pos = Input.mousePosition;
            }
#endif
            if (BlockPointer) down = false;
            if (down && !Dragging) { Dragging = true; DragOrigin = pos; }
            if (!down) Dragging = false;
            DragPos = pos;

            Vector2 drag = Vector2.zero;
            if (Dragging)
            {
                float radius = Mathf.Min(Screen.width, Screen.height) * 0.12f;
                var d = (pos - DragOrigin) / radius;
                if (d.magnitude > 1f)
                {
                    DragOrigin = pos - d.normalized * radius; // joystick base follows the finger
                    d = d.normalized;
                }
                drag = d.magnitude < 0.12f ? Vector2.zero : d;
            }
            var mv = key + drag;
            Move = mv.sqrMagnitude > 1f ? mv.normalized : mv;
        }
    }
}
