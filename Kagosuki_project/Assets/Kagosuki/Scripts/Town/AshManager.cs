using UnityEngine;
using UnityEngine.UI;

namespace Kagosuki
{
    /// <summary>
    /// 毎月ふる桜島の火山灰。ふっている間は洗濯物が干せず、魅力度が下がる。
    /// 量は3段階で、「ドカ灰」の月はクイズに正解すると被害をふせげる。
    /// 市役所で「灰のそうじ」を頼むと、しばらく被害が半分になる。
    /// </summary>
    public class AshManager : MonoBehaviour
    {
        const int FlakeCount = 170;

        public static string LevelName(int level) => level switch { 1 => "少ない", 2 => "多い", 3 => "ドカ灰", _ => "なし" };

        /// <summary>今月の灰の量（0〜3）</summary>
        public int Level { get; private set; }
        public int CleanUntilMonth { get; private set; } = -1;
        public bool Cleaning => time.CurrentMonth < CleanUntilMonth;

        GameBalance balance;
        TimeManager time;
        StatsManager stats;
        TownManager town;
        Toast toast;
        QuizPanel quiz;
        EventQueue queue;

        Image veil;
        readonly RectTransform[] flakes = new RectTransform[FlakeCount];
        readonly float[] speeds = new float[FlakeCount];
        CanvasGroup group;
        bool falling;

        public void Init(GameBalance b, TimeManager t, StatsManager s, TownManager tw, Toast ts, QuizPanel q, EventQueue eq)
        {
            balance = b;
            time = t;
            stats = s;
            town = tw;
            toast = ts;
            quiz = q;
            queue = eq;
            BuildOverlay();
            time.OnMonthPassed += HandleMonth;
        }

        public void Restore(int level, int cleanUntil)
        {
            Level = level;
            CleanUntilMonth = cleanUntil;
        }

        public void StartCleaning() => CleanUntilMonth = time.CurrentMonth + balance.ashCleanMonths;

        void HandleMonth(int month)
        {
            // 夏は桜島の灰が鹿児島市など西側に流れやすいので、多めにする
            bool summer = Seasons.Of(month) == Season.Summer;
            float r = Random.value;
            float heavy = summer ? balance.ashHeavyChance * 2f : balance.ashHeavyChance;
            if (!town.QuizOk(month) || month % 12 == 4 || month % 12 == 5) heavy = 0f; // クイズの事件は間をあけ、大綱引とも重ねない
            Level = r < heavy ? 3 : r < heavy + (summer ? 0.45f : 0.3f) ? 2 : 1;

            if (Level == 3)
            {
                town.LastQuizMonth = month;
                queue.Add(() => quiz.Show("火山灰", "桜島が噴火した！　ドカ灰クイズ", Resources.Load<Sprite>("Art/Icons/sakurajima"),
                    "空が暗くなり、町じゅうに灰がつもりはじめた。\n洗濯物は干せないし、道もまっ白だ！", ok =>
                    {
                        if (ok) toast.Show("すばやく対応して、灰の被害をふせいだ！", Toast.Good);
                        else Damage(balance.ashLoss[2], "ドカ灰がつもった。洗濯物も外に干せない……");
                    }));
            }
            else if (Level == 2 && Goals.Step >= Goals.ForFacility) Damage(balance.ashLoss[1], "灰が多い月。洗濯物が外に干せない");
        }

        void Damage(int loss, string message)
        {
            if (Cleaning) loss = Mathf.CeilToInt(loss / 2f);
            stats.AddAttraction(-loss);
            if (message != null) toast.Show($"{message}（魅力度 -{loss}{(Cleaning ? "・そうじで半分" : "")}）", Level >= 2 ? Toast.Bad : Toast.Normal);
        }

        // ===== 灰がふる見た目 =====

        void BuildOverlay()
        {
            var canvas = UIKit.CreateCanvas("AshOverlay", -1);
            Destroy(canvas.GetComponent<GraphicRaycaster>()); // クリックのじゃまをしない
            group = canvas.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            veil = UIKit.CreateImage(canvas.transform, Color.clear, "Veil");
            veil.raycastTarget = false;
            UIKit.Stretch(veil.rectTransform);
            for (int i = 0; i < FlakeCount; i++)
            {
                float g = Random.value < 0.5f ? Random.Range(0.22f, 0.38f) : Random.Range(0.72f, 0.88f); // 暗い灰と明るい灰
                var img = UIKit.CreateImage(canvas.transform, new Color(g, g, g * 0.97f, 0.9f), "Ash");
                img.raycastTarget = false;
                float size = Random.Range(2, 5) * 3f;
                UIKit.Place(img.rectTransform, Vector2.zero, new Vector2(Random.Range(0f, 2200f), Random.Range(0f, 1200f)), new Vector2(size, size));
                flakes[i] = img.rectTransform;
                speeds[i] = Random.Range(110f, 260f);
            }
        }

        void Update()
        {
            if (group == null) return;
            // 少ない月は月のはじめだけ、ドカ灰の月は1か月ずっとふる
            falling = Level > 0 && time.MonthProgress < (Level == 1 ? 0.45f : Level == 2 ? 0.7f : 0.95f);
            group.alpha = Mathf.MoveTowards(group.alpha, falling ? 1f : 0f, Time.deltaTime * 1.5f);
            town.SetLaundry(!falling);
            if (group.alpha <= 0f) return;

            veil.color = new Color(0.42f, 0.4f, 0.4f, Level == 3 ? 0.4f : Level == 2 ? 0.22f : 0.1f);
            int count = Level == 3 ? FlakeCount : Level == 2 ? 90 : 36;
            for (int i = 0; i < FlakeCount; i++)
            {
                flakes[i].gameObject.SetActive(i < count);
                if (i >= count) continue;
                var p = flakes[i].anchoredPosition;
                p += new Vector2(-speeds[i] * 0.45f, -speeds[i]) * Time.deltaTime;
                if (p.y < -20f) p = new Vector2(Random.Range(0f, 2500f), 1200f);
                flakes[i].anchoredPosition = p;
            }
        }
    }
}
