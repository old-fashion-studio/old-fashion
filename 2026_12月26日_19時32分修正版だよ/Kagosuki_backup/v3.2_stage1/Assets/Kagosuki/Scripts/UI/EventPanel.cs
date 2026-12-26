using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Kagosuki
{
    /// <summary>
    /// 市役所・会社・お店・広報・一覧などで共通に使う画面。
    /// 絵と文章を上に、選択肢のボタンを下に並べる。開いている間は時間が止まる。
    /// </summary>
    public class EventPanel : MonoBehaviour
    {
        public class Option
        {
            public string label;
            public string note;       // ボタンの2行目（小さい文字）
            public Sprite icon;
            public bool enabled = true;
            public Color? color;
            public Color? strip;     // 左の色の帯。選択肢を見分けやすくする
            public Action onClick;
        }

        static readonly Color CloseColor = new Color(0.85f, 0.85f, 0.85f);

        TimeManager time;
        RectTransform window;

        public bool IsOpen => gameObject.activeSelf;

        public static EventPanel Create(Transform canvas, TimeManager time)
        {
            var dim = UIKit.CreateImage(canvas, new Color(0f, 0f, 0f, 0.6f), "EventPanel");
            UIKit.Stretch(dim.rectTransform);
            var win = UIKit.CreateWindow(dim.transform, new Vector2(1440f, 960f));
            var p = dim.gameObject.AddComponent<EventPanel>();
            p.time = time;
            p.window = win;
            dim.gameObject.SetActive(false);
            return p;
        }

        /// <param name="closeLabel">null なら閉じるボタンを出さない</param>
        /// <param name="question">あれば、body を吹き出しに入れて、その下に質問を出す</param>
        public void Show(string title, Sprite picture, string body, List<Option> options, string closeLabel = "町にもどる", string question = null)
        {
            time.Paused = true;
            gameObject.SetActive(true);
            UIKit.Clear(window);

            var topLeft = new Vector2(0f, 1f);
            UIKit.CreateTitle(window, title, 46);

            float textX = 70f;
            if (picture != null)
            {
                var img = UIKit.CreateImage(window, Color.white, "Picture");
                img.sprite = picture;
                img.preserveAspect = true;
                UIKit.Place(img.rectTransform, topLeft, new Vector2(70f, -136f), new Vector2(240f, 240f));
                textX = 350f;
            }
            var b = UIKit.CreateText(window, body, 32, UIKit.Ink, TextAnchor.MiddleLeft, "Body");
            b.supportRichText = true;
            // 絵がないときは、文章の長さに合わせてボタンを上につめる
            UIKit.Place(b.rectTransform, topLeft, new Vector2(textX, -130f), new Vector2(1370f - textX, 256f));
            float bodyH = picture != null ? 256f : Mathf.Clamp(b.preferredHeight + 16f, 80f, 256f);
            b.rectTransform.sizeDelta = new Vector2(1370f - textX, bodyH);
            float top = 130f + bodyH + 18f;
            if (question != null)
            {
                var bubble = UIKit.CreateImage(window, Color.white, "Bubble").Skin("frame_bubble");
                UIKit.Place(bubble.rectTransform, topLeft, new Vector2(textX, -138f), new Vector2(1370f - textX, 160f));
                b.transform.SetParent(bubble.transform, false);
                UIKit.Stretch(b.rectTransform, 30, 10, 24, 10);
                var q = UIKit.CreateText(window, $"<color=#A87138>◆</color> {question}", 32, UIKit.Ink, TextAnchor.MiddleLeft, "Question");
                UIKit.Place(q.rectTransform, topLeft, new Vector2(textX, -312f), new Vector2(1370f - textX, 70f));
                q.Type(body.Length / TypeText.Speed);
            }
            b.Type();

            int n = options?.Count ?? 0;
            // 選択肢が多いときは、下のボタンに重ならないよう高さをつめる
            // 6つ以上は2列にして、文字が枠にかからないようにする
            int cols = n >= 6 ? 2 : 1;
            int rows = (n + cols - 1) / cols;
            float step = n > 0 ? Mathf.Min(104f, 440f / rows) : 0f;
            float width = cols == 2 ? 645f : 1300f;
            int size = cols == 2 ? 26 : 30, noteSize = cols == 2 ? 20 : 22;
            // 選択肢の数に合わせて、画面の高さを変える
            window.sizeDelta = new Vector2(1440f, top + rows * step + (closeLabel != null ? 134f : 56f));
            for (int i = 0; i < n; i++)
            {
                var o = options[i];
                string label = string.IsNullOrEmpty(o.note) ? o.label : $"{o.label}\n<size={noteSize}><color={UIKit.NoteHex}>{o.note}</color></size>";
                var btn = UIKit.CreateButton(window, label, size, () => o.onClick?.Invoke(), o.color);
                btn.interactable = o.enabled;
                UIKit.Place((RectTransform)btn.transform, topLeft, new Vector2(70f + i % cols * 655f, -top - i / cols * step), new Vector2(width, step - 8f));
                UIKit.Decorate(btn, o.icon, o.strip, Mathf.Min(68f, step - 20f));
                if (o.icon != null)
                {
                    if (cols == 2) UIKit.Stretch(btn.GetComponentInChildren<UnityEngine.UI.Text>().rectTransform, 92, 10, 12, 2); // 絵と文字を重ねない
                }
            }

            if (closeLabel != null)
            {
                var c = UIKit.CreateButton(window, closeLabel, 30, Close, CloseColor);
                UIKit.Place((RectTransform)c.transform, new Vector2(0.5f, 0f), new Vector2(0f, 52f), new Vector2(480f, 70f));
            }
        }

        public void Close()
        {
            gameObject.SetActive(false);
            time.Paused = false;
        }
    }
}
