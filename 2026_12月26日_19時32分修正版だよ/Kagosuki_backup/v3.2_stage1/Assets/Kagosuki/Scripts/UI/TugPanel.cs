using System;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Kagosuki
{
    /// <summary>
    /// 川内大綱引のミニゲーム。ボタンか Space を連打して、時間内に綱を自分のほうへ引く。
    /// 町に人が多く、交流度が高いほど、1回で引ける力が強くなる。
    /// </summary>
    public class TugPanel : MonoBehaviour
    {
        const float Length = 8f;
        const float RangeX = 420f;
        const float RopeY = -58f; // 夜の広場の、地面の高さ

        TimeManager time;
        RectTransform rope, timeFill;
        Text message;
        Button pull, next;
        float position, left, power, ready;
        bool playing;
        Action<bool> onDone;

        public static TugPanel Create(Transform canvas, TimeManager t)
        {
            var dim = UIKit.CreateImage(canvas, new Color(0f, 0f, 0f, 0.6f), "TugPanel");
            UIKit.Stretch(dim.rectTransform);
            var p = dim.gameObject.AddComponent<TugPanel>();
            p.time = t;
            p.Build(UIKit.CreateWindow(dim.transform, new Vector2(1560f, 800f)));
            dim.gameObject.SetActive(false);
            return p;
        }

        static readonly Vector2 Top = new Vector2(0.5f, 1f);

        void Build(RectTransform win)
        {
            UIKit.CreateTitle(win, "川内大綱引！", 54, TextAnchor.MiddleCenter);
            message = UIKit.CreateText(win, "", 34, UIKit.Ink, TextAnchor.MiddleCenter);
            UIKit.Place(message.rectTransform, Top, new Vector2(0f, -128f), new Vector2(1400f, 60f));

            var field = UIKit.CreateImage(win, Color.white, "Field").Skin("tug_night");
            UIKit.Place(field.rectTransform, Top, new Vector2(0f, -192f), new Vector2(1440f, 300f));
            field.gameObject.AddComponent<RectMask2D>();
            var line = UIKit.CreateImage(field.transform, Color.white, "Center");
            UIKit.Place(line.rectTransform, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(8f, 100f));

            rope = UIKit.CreateRect("Rope", field.transform);
            UIKit.Place(rope, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(100f, 100f));
            var edge = UIKit.CreateImage(rope, UIKit.Ink, "BandEdge");
            UIKit.Place(edge.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(2400f, 36f));
            var band = UIKit.CreateImage(rope, UIKit.Gold, "Band");
            UIKit.Place(band.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(2400f, 26f));
            var flag = UIKit.CreateImage(rope, new Color(0.8f, 0.16f, 0.2f), "Flag");
            UIKit.Place(flag.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(26f, 70f));
            for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < 7; i++)
            {
                var img = UIKit.CreateImage(rope, Color.white, "Person");
                img.sprite = Townsfolk.Portrait(i % 4 == 3);
                img.preserveAspect = true;
                UIKit.Place(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(side * (130f + i * 92f), 6f), new Vector2(84f, 126f));
                img.rectTransform.localEulerAngles = new Vector3(0f, 0f, side * -14f); // 後ろへ体をたおして引く
            }

            var bar = UIKit.CreateImage(win, new Color(0.75f, 0.7f, 0.62f), "Time");
            UIKit.Place(bar.rectTransform, Top, new Vector2(0f, -502f), new Vector2(1440f, 20f));
            var fill = UIKit.CreateImage(bar.transform, UIKit.Accent, "Fill");
            timeFill = fill.rectTransform;
            UIKit.Stretch(timeFill);

            pull = UIKit.CreateButton(win, "引け！（Space でもOK）", 44, Pull, UIKit.Crimson);
            pull.GetComponentInChildren<Text>().color = UIKit.Pale;
            UIKit.Place((RectTransform)pull.transform, Top, new Vector2(0f, -544f), new Vector2(900f, 170f));
            next = UIKit.CreateButton(win, "結果を見る", 40, Close);
            UIKit.Place((RectTransform)next.transform, Top, new Vector2(0f, -570f), new Vector2(600f, 110f));
        }

        /// <param name="strength">町の人の力（0〜1）</param>
        public void Show(float strength, Action<bool> done)
        {
            time.Paused = true;
            gameObject.SetActive(true);
            onDone = done;
            power = strength;
            position = 0f;
            left = Length;
            ready = 1.5f;
            playing = true;
            pull.gameObject.SetActive(true);
            next.gameObject.SetActive(false);
            message.text = "こちらは左。用意……";
            Move();
        }

        void Pull()
        {
            if (!playing || ready > 0f) return;
            position += 0.035f + 0.03f * power;
            Sound.Play("se_click");
        }

        void Update()
        {
            if (!playing) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (ready > 0f)
            {
                ready -= dt;
                if (ready <= 0f) message.text = "よいしょ！ よいしょ！ 連打で引こう！";
                return;
            }
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) Pull();
#endif
            left -= dt;
            position -= (0.17f + 0.05f * Mathf.Sin(left * 3f)) * dt; // 相手の引く力。波がある
            Move();
            if (left > 0f && Mathf.Abs(position) < 1f) return;

            playing = false;
            bool win = position > 0f;
            message.text = win ? "勝った！！" : "おしい！ 相手の勝ち。";
            Sound.Play(win ? "se_stageup" : "se_fail");
            pull.gameObject.SetActive(false);
            next.gameObject.SetActive(true);
        }

        void Move()
        {
            position = Mathf.Clamp(position, -1f, 1f);
            rope.anchoredPosition = new Vector2(-position * RangeX, playing && ready <= 0f ? RopeY + Mathf.Sin(Time.unscaledTime * 22f) * 4f : RopeY);
            timeFill.anchorMax = new Vector2(Mathf.Clamp01(left / Length), 1f);
        }

        void Close()
        {
            gameObject.SetActive(false);
            time.Paused = false;
            onDone(position > 0f);
        }
    }
}
