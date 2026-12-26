using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Kagosuki
{
    /// <summary>
    /// 文字を、左から右へ1文字ずつ流して出す。クリック（タップ）か Space で、残りを一気に出せる。
    /// 文字の場所は先に決めておき、見せる数だけを増やすので、途中で行がずれない。
    /// </summary>
    public class TypeText : BaseMeshEffect
    {
        /// <summary>1秒に出す文字の数</summary>
        public const float Speed = 32f;

        float shown;
        float speed = Speed;
        bool done;
        int startFrame;
        int total = int.MaxValue; // 見える文字の数

        public bool Done => done;

        public void Begin(float delay, float charsPerSecond)
        {
            speed = charsPerSecond;
            shown = -delay * speed;
            done = false;
            startFrame = Time.frameCount;
            graphic.SetVerticesDirty();
        }

        public void Finish()
        {
            done = true;
            graphic.SetVerticesDirty();
        }

        void Update()
        {
            if (done) return;
            shown += Mathf.Min(Time.unscaledDeltaTime, 0.1f) * speed;
            // 画面を開いたクリックで、そのまま全部出てしまわないようにする
            if (Time.frameCount > startFrame + 1 && Pressed()) Finish();
            else if (shown >= Mathf.Min(total, ((Text)graphic).text.Length)) Finish();
            else graphic.SetVerticesDirty();
        }

        static bool Pressed()
        {
#if ENABLE_INPUT_SYSTEM
            return (Pointer.current != null && Pointer.current.press.wasPressedThisFrame)
                || (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame);
#else
            return Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space);
#endif
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (done || !IsActive()) return;
            total = vh.currentVertCount / 4;
            int from = Mathf.Max(0, (int)shown) * 4; // 1文字 = 頂点4つ
            var v = new UIVertex();
            for (int i = from; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref v, i);
                v.color.a = 0;
                vh.SetUIVertex(v, i);
            }
        }
    }

    public static class TypeTextExtension
    {
        /// <summary>この文字を、左から右へ流して出す</summary>
        public static Text Type(this Text t, float delay = 0f, float charsPerSecond = TypeText.Speed)
        {
            if (!t.TryGetComponent<TypeText>(out var type)) type = t.gameObject.AddComponent<TypeText>();
            type.Begin(delay, charsPerSecond);
            return t;
        }
    }
}
