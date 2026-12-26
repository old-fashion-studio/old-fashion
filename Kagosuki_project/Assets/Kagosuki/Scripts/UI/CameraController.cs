using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Kagosuki
{
    /// <summary>
    /// マップのスクロールと拡大縮小。
    ///  ・ドラッグ（左・右・ホイールボタン）で移動
    ///  ・マウスホイールでカーソルの位置を中心に拡大縮小
    ///  ・WASD／矢印キーで移動、Q／E（または −／＋）で拡大縮小
    ///  ・スマホ・タブレットは1本指で移動、2本指でピンチ
    /// 左ドラッグで動かしたときは、指を離しても建物のクリックにしない（SuppressClick）。
    /// </summary>
    public class CameraController : MonoBehaviour
    {
        /// <summary>今回の押し下げでドラッグした。建物はこれが true ならクリックを無視する</summary>
        public static bool SuppressClick { get; private set; }

        /// <summary>true を返す間は操作しない（相談中など）</summary>
        public System.Func<bool> IsBlocked;

        public float MinSize = 3.5f;
        const float DragThreshold = 10f; // これだけ動いたらドラッグ扱い（ピクセル）
        const float ZoomStep = 1.15f;

        Camera cam;
        Rect bounds;
        bool pressing, dragging;
        Vector2 pressPos, prevPos;
        float pinchDist;

        readonly List<RaycastResult> hits = new List<RaycastResult>();

        public void Init(Rect worldBounds, Vector2 start, float size)
        {
            cam = GetComponent<Camera>();
            bounds = worldBounds;
            cam.orthographicSize = size;
            transform.position = new Vector3(start.x, start.y, transform.position.z);
            Clamp();
        }

        /// <summary>町の全体を見ている（建物が小さいので、クリックは地区への移動にする）</summary>
        public bool IsWide => cam.orthographicSize > 13f;

        const float GlideTime = 0.45f;
        bool gliding;
        float glideT, fromSize, toSize;
        Vector2 fromPos, toPos;

        /// <summary>なめらかに動いて、その場所を映す</summary>
        public void GoTo(Vector2 p, float size)
        {
            fromPos = transform.position;
            fromSize = cam.orthographicSize;
            toPos = p;
            toSize = Mathf.Clamp(size, MinSize, MaxSize);
            glideT = 0f;
            gliding = true;
        }

        public void ShowAll() => GoTo(bounds.center, MaxSize);

        void Glide()
        {
            glideT = Mathf.Min(1f, glideT + Time.unscaledDeltaTime / GlideTime);
            float k = Mathf.SmoothStep(0f, 1f, glideT);
            cam.orthographicSize = Mathf.Lerp(fromSize, toSize, k);
            var p = Vector2.Lerp(fromPos, toPos, k);
            transform.position = new Vector3(p.x, p.y, transform.position.z);
            Clamp();
            if (glideT >= 1f) gliding = false;
        }

        /// <summary>指定した場所をまん中に映す。全体を見ているときは、近くまで寄る</summary>
        public void Focus(Vector2 p)
        {
            gliding = false;
            if (IsWide) cam.orthographicSize = 8.5f;
            transform.position = new Vector3(p.x, p.y, transform.position.z);
            Clamp();
        }

        /// <summary>倒壊のときに画面をゆらす</summary>
        public void Shake() => StartCoroutine(ShakeRoutine());

        System.Collections.IEnumerator ShakeRoutine()
        {
            var home = transform.position;
            for (float t = 0f; t < 0.9f; t += Time.unscaledDeltaTime)
            {
                transform.position = home + (Vector3)(Random.insideUnitCircle * 0.22f * (1f - t / 0.9f));
                yield return null;
            }
            transform.position = home;
        }

        float MaxSize => Mathf.Max(MinSize, Mathf.Min(bounds.height / 2f, bounds.width / 2f / cam.aspect));

        void LateUpdate()
        {
            if (cam == null) return;
            if (gliding)
            {
                pressing = dragging = false;
                Glide();
                return;
            }
            if (IsBlocked != null && IsBlocked())
            {
                pressing = dragging = false;
                return;
            }
#if ENABLE_INPUT_SYSTEM
            if (!HandleTouch()) HandleMouse();
            HandleKeyboard();
#endif
            Clamp();
        }

#if ENABLE_INPUT_SYSTEM
        void HandleMouse()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;
            Vector2 pos = mouse.position.ReadValue();

            bool pressed = mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame || mouse.middleButton.wasPressedThisFrame;
            bool held = mouse.leftButton.isPressed || mouse.rightButton.isPressed || mouse.middleButton.isPressed;

            if (pressed)
            {
                SuppressClick = false;
                pressing = !OverUI(pos);
                dragging = false;
                pressPos = prevPos = pos;
            }
            if (pressing && held) DragTo(pos);
            if (!held) pressing = dragging = false;

            float scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f && !OverUI(pos))
                ZoomAt(pos, scroll > 0 ? 1f / ZoomStep : ZoomStep);
        }

        /// <summary>タッチ操作。指が触れていれば true（そのフレームはマウスを見ない）</summary>
        bool HandleTouch()
        {
            var ts = Touchscreen.current;
            if (ts == null) return false;

            int count = 0;
            Vector2 a = default, b = default;
            foreach (var t in ts.touches)
            {
                if (!t.press.isPressed) continue;
                if (count == 0) a = t.position.ReadValue(); else b = t.position.ReadValue();
                if (++count == 2) break;
            }
            if (count == 0)
            {
                if (pressing) pressing = dragging = false;
                return false;
            }

            if (count == 1)
            {
                if (!pressing)
                {
                    SuppressClick = false;
                    pressing = !OverUI(a);
                    dragging = false;
                    pressPos = prevPos = a;
                    pinchDist = 0f;
                }
                else if (pinchDist > 0f)
                {
                    prevPos = a; // ピンチから1本指に戻ったとき、急に飛ばないように
                    pinchDist = 0f;
                }
                if (pressing) DragTo(a);
                return true;
            }

            // 2本指：ピンチで拡大縮小
            float d = Vector2.Distance(a, b);
            Vector2 mid = (a + b) / 2f;
            if (pinchDist > 0f && d > 1f) ZoomAt(mid, pinchDist / d);
            pinchDist = d;
            SuppressClick = true;
            dragging = true;
            pressing = true;
            prevPos = mid;
            return true;
        }

        void HandleKeyboard()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            Vector2 dir = Vector2.zero;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) dir.x -= 1;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) dir.x += 1;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) dir.y -= 1;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) dir.y += 1;
            if (dir != Vector2.zero)
                transform.position += (Vector3)(dir.normalized * cam.orthographicSize * 1.4f * Time.unscaledDeltaTime);

            Vector2 center = new Vector2(Screen.width / 2f, Screen.height / 2f);
            if (kb.qKey.wasPressedThisFrame || kb.minusKey.wasPressedThisFrame || kb.numpadMinusKey.wasPressedThisFrame)
                ZoomAt(center, ZoomStep);
            if (kb.eKey.wasPressedThisFrame || kb.equalsKey.wasPressedThisFrame || kb.numpadPlusKey.wasPressedThisFrame)
                ZoomAt(center, 1f / ZoomStep);
        }
#endif

        void DragTo(Vector2 pos)
        {
            if (!dragging && (pos - pressPos).magnitude > DragThreshold)
            {
                dragging = true;
                SuppressClick = true;
            }
            if (dragging)
            {
                Vector3 delta = cam.ScreenToWorldPoint(prevPos) - cam.ScreenToWorldPoint(pos);
                delta.z = 0f;
                transform.position += delta;
            }
            prevPos = pos;
        }

        void ZoomAt(Vector2 screenPos, float factor)
        {
            Vector3 before = cam.ScreenToWorldPoint(screenPos);
            cam.orthographicSize = Mathf.Clamp(cam.orthographicSize * factor, MinSize, MaxSize);
            Vector3 after = cam.ScreenToWorldPoint(screenPos);
            Vector3 d = before - after;
            d.z = 0f;
            transform.position += d;
        }

        /// <summary>マップの外が見えないように、カメラを範囲内におさめる</summary>
        void Clamp()
        {
            cam.orthographicSize = Mathf.Clamp(cam.orthographicSize, MinSize, MaxSize);
            float hh = cam.orthographicSize, hw = hh * cam.aspect;
            var p = transform.position;
            p.x = bounds.width <= hw * 2f ? bounds.center.x : Mathf.Clamp(p.x, bounds.xMin + hw, bounds.xMax - hw);
            p.y = bounds.height <= hh * 2f ? bounds.center.y : Mathf.Clamp(p.y, bounds.yMin + hh, bounds.yMax - hh);
            transform.position = p;
        }

        /// <summary>画面の UI（上のバー・メータ・ボタン）の上なら true。町の建物は UI に数えない</summary>
        bool OverUI(Vector2 screenPos)
        {
            var es = EventSystem.current;
            if (es == null) return false;
            var data = new PointerEventData(es) { position = screenPos };
            hits.Clear();
            es.RaycastAll(data, hits);
            foreach (var h in hits)
                if (h.module is GraphicRaycaster) return true;
            return false;
        }
    }
}
