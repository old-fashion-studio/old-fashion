using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Kagosuki
{
    /// <summary>
    /// 4択クイズの画面。答えると ○× と解説を出し、onDone に正解したかどうかを返す。
    /// 連続で正解すると、魅力度のボーナスが増える。
    /// </summary>
    public class QuizPanel : MonoBehaviour
    {
        static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        static readonly Color Good = new Color(0.16f, 0.5f, 0.28f);
        static readonly Color Bad = new Color(0.72f, 0.2f, 0.16f);

        GameBalance balance;
        TimeManager time;
        StatsManager stats;
        RectTransform window;

        public static QuizPanel Create(Transform canvas, GameBalance b, TimeManager t, StatsManager s)
        {
            var dim = UIKit.CreateImage(canvas, new Color(0f, 0f, 0f, 0.6f), "QuizPanel");
            UIKit.Stretch(dim.rectTransform);
            var win = UIKit.CreateWindow(dim.transform, new Vector2(1560f, 952f));
            var p = dim.gameObject.AddComponent<QuizPanel>();
            p.balance = b;
            p.time = t;
            p.stats = s;
            p.window = win;
            dim.gameObject.SetActive(false);
            return p;
        }

        /// <summary>クイズを出す。問題がないときは、正解したことにして先へ進む</summary>
        public void Show(string category, string title, Sprite picture, string situation, Action<bool> onDone)
        {
            var quiz = QuizBank.Next(category);
            if (quiz == null)
            {
                onDone(true);
                return;
            }

            time.Paused = true;
            gameObject.SetActive(true);
            Clear();
            Header(title);
            Picture(picture, 60f, 130f, 250f);

            var bubble = UIKit.CreateImage(window, Color.white, "Situation").Skin("frame_bubble");
            UIKit.Place(bubble.rectTransform, TopLeft, new Vector2(340f, -130f), new Vector2(1160f, 130f));
            var st = UIKit.CreateText(bubble.transform, situation, 30, UIKit.Ink);
            UIKit.Stretch(st.rectTransform, 28, 10, 28, 10);
            st.Type();
            Label("Q．" + quiz.question, 34, 340f, 270f, 1160f, 120f, UIKit.Indigo).Type(situation.Length / TypeText.Speed);

            var order = Enumerable.Range(0, 4).OrderBy(_ => UnityEngine.Random.value).ToArray();
            for (int i = 0; i < 4; i++)
            {
                int choice = order[i];
                var b = UIKit.CreateButton(window, $"<color=#1f3f7f>{"ABCD"[i]}</color>　{quiz.choices[choice]}", 28,
                    () => Answer(quiz, choice, picture, title, onDone));
                UIKit.Place((RectTransform)b.transform, TopLeft, new Vector2(60f + i % 2 * 725f, -430f - i / 2 * 220f), new Vector2(705f, 200f));
            }
        }

        void Answer(Quiz quiz, int choice, Sprite picture, string title, Action<bool> onDone)
        {
            bool ok = choice == 0;
            int bonus = stats.RecordQuiz(ok, balance.quizBonus, balance.quizStreakMax);
            Sound.Play(ok ? "se_correct" : "se_wrong");

            Clear();
            Header(title);
            Picture(picture, 60f, 130f, 250f);
            var mark = Label(ok ? "○ 正解！" : "× ざんねん", 88, 360f, 120f, 1100f, 140f, ok ? Good : Bad);
            string sub = ok ? $"魅力度 +{bonus}" + (stats.QuizStreak >= 2 ? $"（{stats.QuizStreak}問 連続正解！）" : "") : $"えらんだ答え：{quiz.choices[choice]}";
            Label(sub, 30, 360f, 262f, 1140f, 70f, UIKit.Ink);
            Label("こたえ", 28, 60f, 410f, 300f, 44f, UIKit.Accent);
            Label(quiz.choices[0], 38, 60f, 452f, 1440f, 80f, Good);
            Label("かいせつ", 28, 60f, 556f, 300f, 44f, UIKit.Accent);
            Label(quiz.explanation, 32, 60f, 600f, 1440f, 170f, UIKit.Ink, TextAnchor.UpperLeft).Type(0.4f);
            if (quiz.source != "") Label("出典：" + quiz.source, 22, 60f, 790f, 1440f, 36f, new Color(0.4f, 0.35f, 0.3f));

            var next = UIKit.CreateButton(window, "つぎへ", 34, () =>
            {
                StopAllCoroutines();
                gameObject.SetActive(false);
                time.Paused = false;
                onDone(ok); // 続きの画面を開くときは、そこでもう一度時間を止める
            });
            UIKit.Place((RectTransform)next.transform, new Vector2(0.5f, 0f), new Vector2(0f, 52f), new Vector2(480f, 84f));
            StartCoroutine(Pop(mark.rectTransform));
        }

        IEnumerator Pop(RectTransform rt)
        {
            for (float t = 0f; t < 0.3f && rt != null; t += Time.unscaledDeltaTime)
            {
                rt.localScale = Vector3.one * Mathf.Lerp(1.35f, 1f, t / 0.3f);
                yield return null;
            }
            if (rt != null) rt.localScale = Vector3.one;
        }

        void Header(string title)
        {
            UIKit.CreateTitle(window, title, 42);
            Label($"正解 {stats.QuizCorrect}/{stats.QuizTotal}　連続 {stats.QuizStreak}", 26, 1030f, 52f, 450f, 60f, UIKit.Pale, TextAnchor.MiddleRight);
        }

        void Clear() => UIKit.Clear(window);

        Text Label(string text, int size, float x, float y, float w, float h, Color color, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var t = UIKit.CreateText(window, text, size, color, align);
            UIKit.Place(t.rectTransform, TopLeft, new Vector2(x, -y), new Vector2(w, h));
            return t;
        }

        void Picture(Sprite s, float x, float y, float size)
        {
            if (s == null) return;
            var img = UIKit.CreateImage(window, Color.white, "Picture");
            img.sprite = s;
            img.preserveAspect = true;
            UIKit.Place(img.rectTransform, TopLeft, new Vector2(x, -y), new Vector2(size, size));
        }
    }
}
