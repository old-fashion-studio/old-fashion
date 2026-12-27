using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Kagosuki
{
    /// <summary>
    /// 「いまの目標」。いつも1つだけ出し、クリアするたびに、できることが1つふえる。
    /// 月日ではなく、プレイヤーが1つできたら次へ進むので、慣れる速さに合わせてむずかしくなる。
    /// クリアした目標の割合が「達成度」になる。
    /// </summary>
    public class Goals : MonoBehaviour
    {
        // この番号の目標まで来たら、使えるようになる
        public const int ForPlan = 3, ForMigrants = 4, ForAoi = 5, ForExchange = 6, ForFacility = 7,
            ForResearch = 8, ForProducts = 9, ForSns = 10, ForShop = 11;

        /// <summary>いま何番目の目標か（0から）。クリアした数でもある</summary>
        public static int Step { get; private set; }

        class Goal
        {
            public string title, why;
            public string unlock;           // この目標といっしょに、できるようになること
            public Func<int> now;
            public int need = 1;
            public Func<Transform> place;   // 矢印を出す場所（町の中）
            public string menu;             // 矢印を出すメニュー
        }

        Goal[] list;
        GameBalance balance;
        TimeManager time;
        StatsManager stats;
        TownManager town;
        CameraController cam;
        HUD hud;

        RectTransform layer, card, arrow;
        Transform looked; // さっき映した行き先
        Image back;
        Text head, label, count;
        float cheer; // クリアの表示を出している残り秒数
        string cheerText;

        public static int Total { get; private set; } = 16;
        public static int Percent => Mathf.RoundToInt(100f * Step / Total);

        public static Goals Create(GameBalance b, TimeManager t, StatsManager s, TownManager tw, TownLife life, TownEvents ev, Festivals fes,
            FacilityPlacer placer, Residents res, CameraController c, HUD h)
        {
            var root = UIKit.CreateRect("Goals", h.transform); // 大きな画面が開いたら、その下にかくれる
            UIKit.Stretch(root);
            var g = root.gameObject.AddComponent<Goals>();
            g.layer = root;
            (g.balance, g.time, g.stats, g.town, g.cam, g.hud) = (b, t, s, tw, c, h);
            Transform Asking() => tw.Buildings.Where(x => x.Asking).Select(x => x.transform).FirstOrDefault();
            g.list = new[]
            {
                new Goal { title = "祖母の家に、明かりをともそう", why = "矢印の家をクリック", now = () => tw.Grandma.State == BuildingState.Renovated ? 1 : 0, place = () => tw.Grandma.transform },
                new Goal { title = "空き家の相談に、のってみよう", why = "マークの出ている家をクリック", now = () => tw.Solved, place = Asking },
                new Goal { title = "空き家を、あと2軒よみがえらせよう", why = "悩みは、持ち主によってちがう", now = () => tw.Solved - 1, need = 2, place = Asking },
                new Goal { title = "「町づくり」で、暮らしを1つととのえよう", why = "家を直すだけでは、人はもどらない", unlock = "町づくり", now = () => Enumerable.Range(0, 4).Sum(i => life.Level((Env)i)), menu = "plan" },
                new Goal { title = "移住者を、1組むかえよう", why = "もうすぐ、住みたい人が相談に来る", now = () => Enumerable.Range(0, 4).Sum(i => life.CountOf((Household)i)) },
                new Goal { title = "引っこしてきた葵さんと、話そう", why = "「！」の出ている人をクリック", unlock = "移住者との会話", now = () => res.Progress[0], place = () => res.Body(0) },
                new Goal { title = "交流会か、町のそうじをひらこう", why = "なかよくなると、移住者が町に残ってくれる", unlock = "交流会とそうじ", now = () => ev.Gatherings, menu = "plan" },
                new Goal { title = "施設を1つ、町に置こう", why = "どの地区に置くかで、効果が変わる", unlock = "施設配置", now = () => placer.Items.Count, menu = "facility" },
                new Goal { title = "空き家を、ぜんぶで6軒よみがえらせよう", why = "本音をかくす人もいる。「くわしく調べる」が役に立つ", unlock = "くわしく調べる", now = () => tw.Solved, need = 6 },
                new Goal { title = "特産品を1つ、商品にしよう", why = "できあがるまで、2か月かかる", unlock = "特産品", now = () => ev.ProductCount, menu = "product" },
                new Goal { title = "町のことを、発信しよう", why = "町でしたことを組み合わせると、広まりやすい", unlock = "広報", now = () => ev.Posts, menu = "sns" },
                new Goal { title = "「にぎわう町」にしよう", why = $"魅力度を {b.stageThresholds[1]} まで上げる", now = () => s.Attraction, need = b.stageThresholds[1] },
                new Goal { title = "川内大綱引を、ひらこう", why = "毎年8月に準備、9月に本番", now = () => fes.Ropes },
                new Goal { title = "移住者を、10人にしよう", why = "暮らしが整うほど、いろいろな人が来る", now = () => s.Newcomers, need = 10 },
                new Goal { title = "空き家を、ぜんぶで12軒よみがえらせよう", why = "暗い窓は、あと少し", now = () => tw.Solved, need = 12 },
                new Goal { title = "「活気ある町」にしよう", why = $"魅力度を {b.goodAttraction} まで上げる", now = () => s.Attraction, need = b.goodAttraction },
                // ここまでで、いちばん良いエンディングの条件がそろう。あとは、もっと上をめざす人のための目標
                new Goal { title = "移住者を、20人にしよう", why = "来た人が、次の人を呼んでくれる", now = () => s.Newcomers, need = 20 },
                new Goal { title = "空き家を、ぜんぶで15軒よみがえらせよう", why = "町じゅうの窓に、明かりを", now = () => tw.Solved, need = 15 },
                new Goal { title = "だれかに自慢したくなる町にしよう", why = "魅力度を 8000 まで上げる", now = () => s.Attraction, need = 8000 },
            };
            Total = g.list.Length;
            Step = 0;
            g.Build();
            return g;
        }

        // ===== 保存 =====

        /// <summary>町を作る前に呼ぶ。前に遊んだときの番号を消す</summary>
        public static void Clear() => Step = 0;

        /// <summary>はじめから遊ぶとき</summary>
        public void Begin() => Apply();

        public void Save(SaveData d) => d.goalStep = Step;

        public void Load(SaveData d)
        {
            // 前の版のデータには番号がないので、できていることから数える
            Step = Mathf.Max(0, d.goalStep);
            if (d.goalStep < 0) while (Step < list.Length && Done) Step++;
            cheer = 0f;
            Apply();
        }

        bool Done => list[Step].now() >= list[Step].need;

        /// <summary>目標が進んだことを、町に伝える</summary>
        void Apply()
        {
            time.Hold = Step < 2; // はじめの2つは、月を進めずにゆっくり
            town.UpdateMarks();
            stats.Touch();
        }

        // ===== 画面 =====

        void Build()
        {
            back = UIKit.CreateImage(layer, Color.white, "GoalCard").Skin("frame_bubble");
            card = back.rectTransform;
            UIKit.Place(card, new Vector2(0.5f, 1f), new Vector2(0f, -136f), new Vector2(980f, 112f));
            var b = card.gameObject.AddComponent<Button>();
            b.onClick.AddListener(Guide);
            head = UIKit.CreateText(card, "", 22, UIKit.Accent, TextAnchor.MiddleLeft, "Head");
            UIKit.Place(head.rectTransform, new Vector2(0f, 1f), new Vector2(34f, -12f), new Vector2(740f, 30f));
            label = UIKit.CreateText(card, "", 34, UIKit.Ink, TextAnchor.MiddleLeft, "Goal");
            label.supportRichText = true;
            UIKit.Place(label.rectTransform, new Vector2(0f, 0f), new Vector2(34f, 16f), new Vector2(780f, 50f));
            count = UIKit.CreateText(card, "", 34, UIKit.Crimson, TextAnchor.MiddleRight, "Count");
            UIKit.Place(count.rectTransform, new Vector2(1f, 0.5f), new Vector2(-34f, 0f), new Vector2(260f, 60f));
            var a = UIKit.CreateImage(layer, Color.white, "Arrow");
            a.sprite = Resources.Load<Sprite>("Art/Icons/guide_arrow");
            a.raycastTarget = false;
            arrow = a.rectTransform;
            arrow.anchorMin = arrow.anchorMax = Vector2.zero;
            arrow.sizeDelta = Vector2.one * 96f;
        }

        /// <summary>目標のカードをクリックすると、その場所まで案内する</summary>
        void Guide()
        {
            if (time.Paused || time.Finished || Step >= list.Length) return;
            Sound.Play("se_click");
            var g = list[Step];
            var p = g.place?.Invoke();
            if (p == null && g.menu == null) p = town.Buildings.Where(x => x.Asking).Select(x => x.transform).FirstOrDefault();
            if (p != null) cam.GoTo(p.position, 7f);
            else if (g.menu != null) hud.Press(g.menu);
        }

        void Update()
        {
            if (time.Finished) return;
            if (cheer > 0f)
            {
                if (!time.Paused) cheer -= Time.deltaTime;
            }
            else if (!time.Paused && Step < list.Length && Done)
            {
                cheerText = list[Step].title;
                cheer = 2.6f;
                Step++;
                Sound.Play("se_correct");
                stats.AddAttraction(balance.goalBonus);
                Apply();
            }
            else if (!time.Paused && Step < list.Length) Look();
            Show();
        }

        /// <summary>新しい行き先が画面の外にあるときは、1回だけ、そこを映す</summary>
        void Look()
        {
            var p = list[Step].place?.Invoke();
            if (p == null || p == looked) return;
            looked = p;
            var v = cam.GetComponent<Camera>().WorldToViewportPoint(p.position);
            if (v.x < 0.2f || v.x > 0.9f || v.y < 0.12f || v.y > 0.7f) cam.GoTo(p.position, 7f);
        }

        void Show()
        {
            bool cheering = cheer > 0f, all = Step >= list.Length;
            float pulse = cheering ? 1f + 0.05f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6f)) : 1f;
            card.localScale = Vector3.one * pulse;
            back.color = cheering ? UIKit.Gold : Color.white;
            if (cheering)
            {
                string open = all ? null : list[Step].unlock;
                head.text = $"目標クリア！　魅力度 +{balance.goalBonus}";
                label.text = open != null ? $"新しくできること：<color=#B70C2E>{open}</color>" : cheerText;
                count.text = "";
            }
            else if (all)
            {
                head.text = "目標は、ぜんぶクリア！";
                label.text = "5年目の終わりまで、すきな町にしよう";
                count.text = "";
            }
            else
            {
                var g = list[Step];
                head.text = $"いまの目標　{g.why}";
                label.text = g.title;
                count.text = g.need > 1 ? $"{Mathf.Clamp(g.now(), 0, g.need)} / {g.need}" : "";
            }
            ShowArrow(!cheering && !all && !time.Paused ? list[Step] : null);
        }

        void ShowArrow(Goal g)
        {
            var world = g?.place?.Invoke();
            var ui = g?.menu != null ? hud.MenuRect(g.menu) : null;
            bool on = world != null || ui != null && ui.gameObject.activeInHierarchy;
            if (arrow.gameObject.activeSelf != on) arrow.gameObject.SetActive(on);
            if (!on) return;
            float bob = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f)) * 22f;
            float scale = layer.rect.width / Screen.width;
            if (ui != null)
            {
                var corners = new Vector3[4];
                ui.GetWorldCorners(corners);
                arrow.localEulerAngles = new Vector3(0f, 0f, -90f);
                arrow.anchoredPosition = new Vector2(corners[2].x * scale + 58f + bob, (corners[0].y + corners[2].y) / 2f * scale);
                return;
            }
            arrow.localEulerAngles = Vector3.zero;
            var p = (Vector2)cam.GetComponent<Camera>().WorldToScreenPoint(world.position + Vector3.up * 2f) * scale;
            // 目的の場所が画面の外にあるときは、はしに出して方向がわかるようにする
            p = new Vector2(Mathf.Clamp(p.x, 340f, layer.rect.width - 120f), Mathf.Clamp(p.y, 150f, layer.rect.height - 330f));
            arrow.anchoredPosition = p + new Vector2(0f, 40f + bob);
        }

        // ===== 「？」で読める、遊びかたの本 =====

        public static AlbumBook.Page[] Book(GameBalance b) => new[]
        {
            new AlbumBook.Page
            {
                picture = "guide1", title = "1　5年後の目標",
                body = $"5年間で、<color=#B70C2E>魅力度 {b.goodAttraction}</color>の町をめざそう。\n\n上に出る「いまの目標」を\n1つずつクリアしていけば、\n町は育っていく。\n\nクリアした割合が「達成度」。\n<color=#B70C2E>達成度{b.goodAchievement}%と魅力度{b.goodAttraction}</color>で、\nいちばん良いエンディングになる。",
            },
            new AlbumBook.Page
            {
                picture = "guide2", title = "2　空き家の相談",
                body = "マークの出ている家をクリックして、\n持ち主の悩みを読み、\n合う提案を1つえらぼう。\n\nまちがえても、理由を聞いて\nもう一度えらべる。\n（上がる魅力度は少しへる）\n\n赤いマークは、傷みがひどい家。\n放っておくと、倒れてしまう。",
            },
            new AlbumBook.Page
            {
                picture = "guide3", title = "3　町づくり",
                body = "家を直すだけでは、人はもどらない。\n\n仕事があると、若者が、\n子育てと買い物で、親子が、\n交通と医療で、お年寄りが来る。\n\n移住者は、交流度が低いと\n1年の終わりに出ていくことがある。\n交流会やそうじで上げよう。",
            },
            new AlbumBook.Page
            {
                picture = "guide4", title = "4　施設を置く",
                body = "公園・カフェ・直売所・バス停を、\n好きな場所に置ける。\n\n<color=#B70C2E>置く地区で、効果が変わる。</color>\nどこに何を置くか、考えよう。\n\n同じ施設は、\n1つの地区に1つまで。",
            },
            new AlbumBook.Page
            {
                picture = "guide5", title = "5　移住者との会話",
                body = "「！」が出ている人に、\n話しかけてみよう。\n\n町が育つと、話せる人もふえる。\nみんな、ちがう悩みをもっている。\n\n会話は、1人につき2回。\nえらんだ答えは、\nあとから変えられない。",
            },
            new AlbumBook.Page
            {
                picture = "guide6", title = "6　時間とセーブ",
                body = "することがないときは、\n右上の「はやく」をおすと、\n時間が3倍で進む。\n\nやめるときは、\n左の「セーブ」をおそう。\n自動では保存されない。\n\nタイトルの「つづきから」で、\n続きを遊べる。",
            },
        };
    }
}
