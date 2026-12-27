using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Kagosuki
{
    /// <summary>暮らしの環境。移住する人の種類ごとに、必要なものがちがう</summary>
    public enum Env { Work, Shopping, Childcare, Transport }

    /// <summary>移住する世帯の種類</summary>
    public enum Household { Young, Family, Senior, Founder }

    /// <summary>
    /// 「家を直すだけでは、人はもどらない」を表す部分。
    ///  ・町の資金、地域交流度、暮らしの環境（仕事・買い物・子育て・交通と医療）
    ///  ・住む人を待つ家に、移住希望者が相談に来る（環境が整っていないと決まらない）
    ///  ・1年に1回、交流度が低いと移住者が町を出ていく（定着）
    /// </summary>
    public class TownLife : MonoBehaviour
    {
        public const int MaxLevel = 3;

        public event Action OnChanged;
        public int Funds { get; private set; }
        /// <summary>地域交流度（0〜100）</summary>
        public int Exchange { get; private set; }
        public int Demolished { get; set; }
        public int LeftPeople { get; private set; }

        readonly int[] env = new int[4];
        readonly int[] households = new int[4];

        GameBalance balance;
        StatsManager stats;
        TownManager town;
        EventPanel panel;
        EventQueue queue;
        TownEvents events;
        int nextMigrantMonth = 1;
        int lastVacant, lastNewcomers, lastAttraction;

        public void Init(GameBalance b, TimeManager t, StatsManager s, TownManager tw, EventPanel p, EventQueue q, TownEvents ev)
        {
            balance = b;
            stats = s;
            town = tw;
            panel = p;
            queue = q;
            events = ev;
            Funds = b.startFunds;
            Exchange = b.startExchange;
            lastVacant = s.VacantCount;
            lastAttraction = s.Attraction;
            t.OnMonthPassed += HandleMonth;
        }

        public void Save(SaveData d)
        {
            (d.funds, d.exchange, d.demolished, d.leftPeople) = (Funds, Exchange, Demolished, LeftPeople);
            d.env = (int[])env.Clone();
            d.households = (int[])households.Clone();
            (d.nextMigrantMonth, d.lastVacant, d.lastNewcomers, d.lastAttraction, d.lastLine) = (nextMigrantMonth, lastVacant, lastNewcomers, lastAttraction, lastLine);
        }

        public void Load(SaveData d)
        {
            (Funds, Exchange, Demolished, LeftPeople) = (d.funds, d.exchange, d.demolished, d.leftPeople);
            d.env.CopyTo(env, 0);
            d.households.CopyTo(households, 0);
            (nextMigrantMonth, lastVacant, lastNewcomers, lastAttraction, lastLine) = (d.nextMigrantMonth, d.lastVacant, d.lastNewcomers, d.lastAttraction, d.lastLine);
            OnChanged?.Invoke();
        }

        // ===== 数値 =====

        public static string EnvName(Env e) => e switch
        {
            Env.Work => "仕事",
            Env.Shopping => "買い物",
            Env.Childcare => "子育て",
            _ => "交通と医療",
        };

        public static string TypeName(Household h) => h switch
        {
            Household.Young => "若者",
            Household.Family => "子育て世帯",
            Household.Senior => "高齢の世帯",
            _ => "起業したい人",
        };

        public int CountOf(Household h) => households[(int)h];
        public int Facilities => town.Buildings.Count(b => b.State == BuildingState.Facility);

        /// <summary>環境の段階（0〜3）。再生したカフェ2軒ごとに、買い物が1つ上がる</summary>
        public int Level(Env e) => Mathf.Min(MaxLevel, env[(int)e] + (e == Env.Shopping ? Facilities / 2 : 0));
        public string Stars(Env e) => new string('★', Level(e)) + new string('☆', MaxLevel - Level(e));
        public string EnvSummary => string.Join("　", Enumerable.Range(0, 4).Select(i => $"{EnvName((Env)i)}{Stars((Env)i)}"));

        public void RaiseEnv(Env e, int n = 1)
        {
            env[(int)e] = Mathf.Min(MaxLevel, env[(int)e] + n);
            OnChanged?.Invoke();
        }

        public void AddFunds(int n)
        {
            Funds = Mathf.Max(0, Funds + n);
            OnChanged?.Invoke();
        }

        public void AddExchange(int n)
        {
            if (n > 0 && Exchange >= 60) n = Mathf.CeilToInt(n / 2f); // 高くなるほど、上がりにくい
            Exchange = Mathf.Clamp(Exchange + n, 0, 100);
            OnChanged?.Invoke();
        }

        /// <summary>住む人を待っている家</summary>
        public List<Building> OpenHomes => town.Buildings.Where(b => b.NeedsResident).ToList();

        /// <summary>自分で置いた施設からの、毎月の収入</summary>
        public System.Func<int> PlacedIncome = () => 0;
        public int MonthlyIncome => balance.baseIncome + PlacedIncome() + Facilities * balance.incomePerFacility + Level(Env.Work) * balance.incomePerWork + stats.Newcomers / 5;

        // ===== 毎月 =====

        void HandleMonth(int month)
        {
            AddFunds(MonthlyIncome);
            if (Goals.Step > Goals.ForExchange) AddExchange(-balance.exchangeDecay); // つながりは、放っておくと少しずつうすれる

            if (month % 12 == 0) queue.Add(() => YearReport(month / 12));

            // 魅力度が高い町ほど、移住したい人が早く来る
            if (Goals.Step >= Goals.ForMigrants && month >= nextMigrantMonth && OpenHomes.Count > 0)
            {
                nextMigrantMonth = month + (Goals.Step == Goals.ForMigrants ? 1 : stats.Stage >= 2 ? 3 : 4);
                queue.Add(MigrantConsult);
            }
        }

        // ===== 移住希望者の相談 =====

        static readonly (Household type, string line)[] Lines =
        {
            (Household.Young, "「都会で働いて3年。地元に近い町で暮らしたいです。\n　でも、毎月の収入がないと不安で……」"),
            (Household.Young, "「大学を出たら、鹿児島にもどりたいんです。\n　ここで、自分の力を生かせる場所はありますか？」"),
            (Household.Family, "「4歳と1歳の子がいます。のびのび育てたくて。\n　共働きなので、昼間のことと毎日のごはんが心配です」"),
            (Household.Family, "「来年、上の子が小学生。引っこすなら今だと思って。\n　おむつや食べ物が近くで買えると助かるなあ」"),
            (Household.Senior, "「定年になって、生まれ故郷に帰りたくてね。\n　もう車の運転は、やめようと思っているんだ」"),
            (Household.Senior, "「主人のひざが悪くて、月に2回は通院があるの。\n　静かな町は好きなんだけど、ちょっと心配でね」"),
            (Household.Founder, "「パン屋を開くのが夢なんです！\n　道具はそろえました。あとは、始める場所だけなんです」"),
            (Household.Founder, "「古い建物の味わいを生かした、本屋をやりたくて。\n　お客さんと話せる場所をさがしています」"),
        };

        int lastLine = -1;

        void MigrantConsult()
        {
            var homes = OpenHomes;
            if (homes.Count == 0) return;
            int i;
            // 1組目は、いまの町で暮らせる人が来る
            bool first = households.Sum() == 0 && Enumerable.Range(0, 4).Any(h => Ready((Household)h));
            do i = UnityEngine.Random.Range(0, Lines.Length); while (first ? !Ready(Lines[i].type) : i == lastLine);
            lastLine = i;
            var (type, line) = Lines[i];
            var face = Townsfolk.Portrait(type == Household.Senior);
            Sound.Play("se_click");

            var answers = new (Household fits, string label, string note, string icon, Color strip)[]
            {
                (Household.Young, "地元の働き口を紹介する", $"仕事 {Stars(Env.Work)}", "env_work", UIKit.Gold),
                (Household.Family, "保育所と、近くのお店を案内する", $"子育て {Stars(Env.Childcare)}　買い物 {Stars(Env.Shopping)}", "env_childcare", UIKit.Pink),
                (Household.Senior, "バスの路線と、病院を案内する", $"交通と医療 {Stars(Env.Transport)}", "env_transport", UIKit.Sky),
                (Household.Founder, "再生した建物で、店を開けると伝える", $"カフェなどの施設 {Facilities}軒（使用中 {CountOf(Household.Founder)}）", "env_shopping", UIKit.Crimson),
            };
            int choices = Goals.Step <= Goals.ForExchange ? 2 : Goals.Step <= Goals.ForProducts ? 3 : 4; // 慣れるにつれてふやす
            panel.Show("移住したい人が来た！", face,
                line,
                answers.OrderByDescending(a => a.fits == type).ThenBy(_ => UnityEngine.Random.value).Take(choices).OrderBy(_ => UnityEngine.Random.value).Select(a => new EventPanel.Option
                {
                    label = a.label,
                    note = a.note,
                    icon = Resources.Load<Sprite>("Art/Icons/" + a.icon),
                    strip = a.strip,
                    onClick = () => Answer(type, a.fits, homes[0], face),
                }).ToList(), null, $"家は {homes[0].Label} が空いている。何を話す？");
        }

        bool Ready(Household h) => h switch
        {
            Household.Young => Level(Env.Work) >= 1,
            Household.Family => Level(Env.Childcare) >= 1 && Level(Env.Shopping) >= 1,
            Household.Senior => Level(Env.Transport) >= 1,
            _ => Facilities > CountOf(Household.Founder),
        };

        static string Need(Household h) => h switch
        {
            Household.Young => "左の「町づくり」で、仕事をふやそう。",
            Household.Family => "左の「町づくり」で、保育所と商店街をととのえよう。",
            Household.Senior => "左の「町づくり」で、バスと病院への足をととのえよう。",
            _ => "空き家を「施設として再利用」すると、店を開ける場所ができる。",
        };

        void Answer(Household type, Household chosen, Building home, Sprite face)
        {
            string name = TypeName(type);
            if (chosen != type)
            {
                events.Result("話がかみ合わなかった……", face,
                    $"「うーん、知りたかったのは、そこじゃなくて……」\n\nこの人は<color=#b3472a>{name}</color>。暮らしの心配は、人によってちがう。\n必要だったのは「{Wants(type)}」の話だった。", false);
                return;
            }
            if (!Ready(type))
            {
                AddExchange(1);
                events.Result("話は合った。でも……", face,
                    $"「わかってくれて、うれしいです。でも、今の町ではまだ難しいかな」\n\n<color=#b3472a>家を直すだけでは、人はもどらない。</color>\n{Need(type)}", false);
                return;
            }

            int people = type switch
            {
                Household.Young => 1 + Level(Env.Work),
                Household.Family => 3 + UnityEngine.Random.Range(0, 2),
                Household.Senior => 2,
                _ => 2,
            };
            ChangeLog changes = null;
            events.Change($"{name}の移住が決まった！", () => $"「ここなら暮らせそう。よろしくお願いします！」\n{home.Label}の家に、明かりがともった。\n{changes.Text()}",
                face, home.CurrentSprite, home.transform.position, () =>
                {
                    changes = new ChangeLog(stats, this);
                    home.SetInhabited(true);
                    households[(int)type]++;
                    stats.CompleteTask();
                    stats.AddNewcomers(people);
                    stats.AddAttraction(balance.attractionSettle);
                    AddExchange(3);
                    if (type == Household.Founder) AddFunds(40);
                });
        }

        static string Wants(Household h) => h switch
        {
            Household.Young => "仕事",
            Household.Family => "子育てと買い物",
            Household.Senior => "交通と医療",
            _ => "店を開く場所",
        };

        // ===== 1年のまとめ（定着） =====

        void YearReport(int year)
        {
            int rate = Exchange >= balance.settleExchange ? 0 : Exchange >= balance.settleExchange / 2 ? 10 : 25;
            int leave = stats.Newcomers > 0 && rate > 0 && Goals.Step > Goals.ForExchange ? Mathf.Max(1, stats.Newcomers * rate / 100) : 0;
            string settle;
            if (stats.Newcomers == 0) settle = "住む人をむかえる準備は、これからだ。";
            else if (leave == 0) settle = "<color=#2f7d46>町の人とのつながりができて、移住者はみんな町に残った！</color>";
            else
            {
                var moved = town.Buildings.Where(b => b.Inhabited && !b.IsGrandma).OrderBy(_ => UnityEngine.Random.value).FirstOrDefault();
                if (moved != null) moved.SetInhabited(false); // 出ていった家は、また住む人を待つ
                int kinds = households.Sum();
                if (kinds > 0)
                {
                    int k;
                    do k = UnityEngine.Random.Range(0, 4); while (households[k] == 0);
                    households[k]--;
                }
                LeftPeople += leave;
                stats.AddNewcomers(-leave);
                settle = $"<color=#c0392b>なじめずに、移住者が {leave}人 町を出ていった……</color>\n交流度が{balance.settleExchange}以上あると、みんな町に残ってくれる（今 {Exchange}）。";
            }

            string numbers = $"空き家 {lastVacant}→{stats.VacantCount}軒　移住者 {lastNewcomers}→{stats.Newcomers}人　魅力度 {lastAttraction}→{stats.Attraction}";
            lastVacant = stats.VacantCount;
            lastNewcomers = stats.Newcomers;
            lastAttraction = stats.Attraction;
            panel.Show($"{year}年目のまとめ", Resources.Load<Sprite>("Art/Icons/stat_stage"),
                $"{numbers}\n\n{settle}\n\n住民の声：{Voice()}", null, $"{year + 1}年目へ");
            Sound.Play(leave > 0 ? "se_fail" : "se_success");
        }

        /// <summary>1つの数字だけを上げても、町全体が良くなるとは限らないことを伝える</summary>
        public string Voice()
        {
            if (stats.Meter >= 1f) return "「夜になっても、となりの窓は暗いまま。さびしいねえ」";
            int weakest = Enumerable.Range(0, 4).Min(i => Level((Env)i));
            if (stats.Stage >= 1 && weakest == 0)
                return $"「観光の人は増えたけど、私たちの暮らしは楽になっていないよ。{EnvName((Env)Enumerable.Range(0, 4).First(i => Level((Env)i) == 0))}のことも考えてほしいな」";
            if (Demolished >= 4) return "「安全にはなったけど、昔ながらの町並みがさびしくなったね」";
            if (Level(Env.Work) >= 2 && Exchange < 40) return "「会社は増えたけど、地元の人との付き合いは少ないねえ」";
            if (Funds < 40) return "「行事は楽しいけど、町のお金は大丈夫かい？」";
            if (Exchange >= 60 && stats.Newcomers > 0) return "「新しい人とも、すっかり顔なじみだよ。いい町になってきたね」";
            return "「少しずつ、町に声がもどってきた気がするよ」";
        }
    }
}
