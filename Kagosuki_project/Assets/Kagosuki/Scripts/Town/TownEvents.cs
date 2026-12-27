using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Kagosuki
{
    /// <summary>
    /// 空き家の相談いがいのタスク。市役所（所有者さがし・補助金）、会社（特産品づくり・直売所）、
    /// お店（店頭アピール）、広報（SNS投稿）と、一覧の画面をまとめる。
    /// </summary>
    public class TownEvents : MonoBehaviour
    {
        static readonly Color Blue = new Color(0.7f, 0.82f, 1f);
        static readonly Color Green = new Color(0.75f, 0.9f, 0.7f);

        GameBalance balance;
        TimeManager time;
        StatsManager stats;
        TownManager town;
        EventPanel panel;
        Toast toast;

        readonly HashSet<ProductId> developed = new HashSet<ProductId>();
        ProductId developing;
        int developDoneMonth = -1;
        int nextSubsidyMonth, nextShopMonth, nextSnsMonth;
        int directShops; // 再生した施設のうち、直売所にした数

        public int ProductCount => developed.Count;
        public bool HasProduct(ProductId id) => developed.Contains(id);

        TownLife life;
        public void SetLife(TownLife l) => life = l;
        int nextPartyMonth, nextCleanupMonth;

        PickPanel pick;
        Residents residents;
        public void SetPick(PickPanel p) => pick = p;
        public void SetResidents(Residents r) => residents = r;
        /// <summary>交流会とそうじをした回数、発信した回数</summary>
        public int Gatherings { get; private set; }
        public int Posts { get; private set; }

        public void Save(SaveData d)
        {
            d.developed = developed.ToList();
            (d.gatherings, d.posts) = (Gatherings, Posts);
            (d.developing, d.developDoneMonth, d.directShops) = (developing, developDoneMonth, directShops);
            (d.nextSubsidyMonth, d.nextShopMonth, d.nextSnsMonth, d.nextPartyMonth, d.nextCleanupMonth) = (nextSubsidyMonth, nextShopMonth, nextSnsMonth, nextPartyMonth, nextCleanupMonth);
        }

        public void Load(SaveData d)
        {
            developed.Clear();
            (Gatherings, Posts) = (d.gatherings, d.posts);
            foreach (var p in d.developed) developed.Add(p);
            (developing, developDoneMonth, directShops) = (d.developing, d.developDoneMonth, d.directShops);
            (nextSubsidyMonth, nextShopMonth, nextSnsMonth, nextPartyMonth, nextCleanupMonth) = (d.nextSubsidyMonth, d.nextShopMonth, d.nextSnsMonth, d.nextPartyMonth, d.nextCleanupMonth);
        }

        // ===== 町づくり（暮らしの環境・交流） =====

        static readonly (Env env, string label, string what)[] Plans =
        {
            (Env.Work, "仕事をふやす", "若者が来られる"),
            (Env.Shopping, "商店街を応援する", "子育て世帯が来られる"),
            (Env.Childcare, "保育所と公園をととのえる", "子育て世帯が来られる"),
            (Env.Transport, "バスと病院への足をととのえる", "お年寄りの世帯が来られる"),
        };

        EventPanel.Option Invest(Env env)
        {
            var plan = Plans.First(p => p.env == env);
            bool max = life.Level(env) >= TownLife.MaxLevel;
            int cost = balance.envCost + balance.envCostStep * life.Level(env);
            bool rich = life.Funds >= cost;
            return new EventPanel.Option
            {
                label = $"{plan.label}　{life.Stars(env)}",
                note = max ? "いちばん上まで整った" : (rich ? $"資金 {cost}万円" : $"資金が足りない（{cost}万円）") + $"　→　{plan.what}",
                icon = Resources.Load<Sprite>("Art/Icons/env_" + env.ToString().ToLowerInvariant()),
                strip = env == Env.Work ? UIKit.Gold : env == Env.Childcare ? UIKit.Pink : env == Env.Transport ? UIKit.Sky : UIKit.Crimson,
                enabled = !max && rich,
                onClick = () =>
                {
                    if (env == Env.Work) { OpenWork(cost); return; }
                    Improve(env, cost, 40, 0, plan.label, env == Env.Shopping ? "あかりの消えていた大通りに、新しい店がならんだ。\n毎日の買い物が、歩いてできるようになった。"
                        : env == Env.Childcare ? "保育所の空きがふえ、新しい公園もできた。\n昼間の町に、子どもの声がもどってきた。"
                        : "町をまわるバスが走りだした。\n車がなくても、病院や買い物に行ける。");
                },
            };
        }

        /// <summary>暮らしの環境を1つ上げて、変わる場所を見せる</summary>
        void Improve(Env env, int cost, int attraction, int exchange, string title, string text)
        {
            string icon = "Art/Icons/env_" + env.ToString().ToLowerInvariant(), was = life.Stars(env);
            string art = env == Env.Work ? "workshop" : env == Env.Childcare ? "park" : env == Env.Transport ? "bus" : "yatai";
            ChangeLog changes = null;
            Change(title, () => $"{text}\n<color=#2f7d46>{TownLife.EnvName(env)} {was} → {life.Stars(env)}</color>　{changes.Text()}",
                Resources.Load<Sprite>(icon), Resources.Load<Sprite>("Art/Decor/" + art), env == Env.Work ? new Vector2(43f, 28f) : town.StartView, () =>
                {
                    changes = new ChangeLog(stats, life);
                    life.AddFunds(-cost);
                    life.RaiseEnv(env);
                    life.AddExchange(exchange);
                    stats.CompleteTask();
                    stats.AddAttraction(attraction);
                });
        }

        /// <summary>企業誘致。早く大きくするか、地元とのつながりを大事にするかを選ぶ</summary>
        void OpenWork(int cost)
        {
            void Do(int pay, int attraction, int exchange, string text) => Improve(Env.Work, pay, attraction, exchange, "新しい仕事ができた", text);
            const string local = "地元の会社が若い人をやとい、新しい事業が動きだした。\n大きくはないけれど、町の人が働ける場所だ。";
            if (Goals.Step < Goals.ForProducts) // はじめは、えらばずに決まる
            {
                Do(cost, 40, 5, local);
                return;
            }
            panel.Show("仕事をふやす　企業誘致", Spot.Art(SpotKind.Company),
                "社長「若い人が町を出るのは、働く場所が少ないからなんだ」\n\nどんな仕事を、町につくる？", new List<EventPanel.Option>
                {
                    new EventPanel.Option { label = "地元の会社と、新しい事業を始める", note = $"資金 {cost}万円　地元の人をやとう",
                        onClick = () => Do(cost, 40, 5, local) },
                    new EventPanel.Option { label = "特産品の加工場をつくる", note = developed.Count > 0 ? $"資金 {cost}万円　特産品を町の中で商品にする" : "会社で特産品をつくると選べる", enabled = developed.Count > 0,
                        onClick = () => Do(cost, 80, 3, "畑や海でとれたものを、町の中で商品にする加工場ができた。\n特産品づくりが、町の仕事になった。") },
                    new EventPanel.Option { label = "大きな工場を、町の外から呼ぶ", note = $"資金 {cost}万円　目立つが、地元とのつながりは？",
                        onClick = () => Do(cost, 150, -10, "大きな工場がやって来て、町の名前が知られるようになった。\nでも、働く人の多くは町の外から通っていて、\n地元の人の仕事は、あまりふえなかった。") },
                    new EventPanel.Option { label = "やめておく", onClick = OpenTownPlan },
                }, null);
        }

        public void OpenTownPlan()
        {
            Sound.Play("se_click");
            int party = nextPartyMonth - time.CurrentMonth, cleanup = nextCleanupMonth - time.CurrentMonth;
            const int partyCost = 20;
            var exchangeIcon = Resources.Load<Sprite>("Art/Icons/stat_exchange");
            // はじめは2つだけ。移住者をむかえるころに4つ、交流の目標で6つになる
            var options = Plans.Where(p => Goals.Step > Goals.ForPlan || p.env == Env.Work || p.env == Env.Transport).Select(p => Invest(p.env)).ToList();
            if (Goals.Step >= Goals.ForExchange) options.Add(new EventPanel.Option
            {
                label = "住民と移住者の交流会をひらく", icon = exchangeIcon, color = Green,
                note = party > 0 ? $"次にひらけるまで あと{party}か月" : life.Funds < partyCost ? $"資金が足りない（{partyCost}万円）" : $"資金 {partyCost}万円　交流度 +15",
                enabled = party <= 0 && life.Funds >= partyCost,
                onClick = () =>
                {
                    Gatherings++;
                    nextPartyMonth = time.CurrentMonth + balance.partyMonths;
                    life.AddFunds(-partyCost);
                    life.AddExchange(15);
                    stats.CompleteTask();
                    Result("交流会をひらいた", exchangeIcon, "公民館に、おにぎりと笑い声がならんだ。\n「どこから来たの？」「困ったら、いつでも言いなさいね」\n\n<color=#2f7d46>交流度 +15</color>", true);
                },
            });
            if (Goals.Step >= Goals.ForExchange) options.Add(new EventPanel.Option
            {
                label = "みんなで町をそうじする", icon = exchangeIcon, color = Green,
                note = cleanup > 0 ? $"次にできるまで あと{cleanup}か月" : "資金はいらない　ごみ拾いのミニゲーム　交流度 +5",
                enabled = cleanup <= 0,
                onClick = () =>
                {
                    nextCleanupMonth = time.CurrentMonth + balance.cleanupMonths;
                    Gatherings++;
                    panel.Close();
                    pick.Show(PickGame.Cleanup, rank =>
                    {
                        var changes = new ChangeLog(stats, life);
                        bool perfect = rank == PickPanel.Rank.Perfect, good = rank != PickPanel.Rank.Retry;
                        life.AddExchange(perfect ? 7 : good ? 5 : 2);
                        stats.AddAttraction(perfect ? 20 : good ? 10 : 5);
                        Result(perfect ? "町が、ぴかぴかになった！" : good ? "町がきれいになった" : "少し、きれいになった", exchangeIcon,
                            (good ? "ほうきとちりとりを持って、みんなで集まった。\nとなりの人の名前を、はじめて知った人もいる。" : "ごみはまだ残っているけれど、\n「また集まろうね」と声をかけ合った。") + $"\n\n{changes.Text()}", good);
                    });
                },
            });
            panel.Show("町づくり　暮らしと交流", null,
                $"暮らしがととのうと、住みたい人が来る。　いまの資金 <color=#b3472a>{life.Funds}万円</color>（毎月 +{life.MonthlyIncome}）", options);
        }

        /// <summary>画面の左下に、短いお知らせを出す</summary>
        public void Notice(string message) => toast.Show(message, Toast.Good);
        public void Warn(string message) => toast.Show(message, Toast.Bad);
        // はじめは、できることをしぼる。目標が進むと、1つずつ使えるようになる
        public bool ProductsOpen => Goals.Step >= Goals.ForProducts;
        public bool SnsOpen => Goals.Step >= Goals.ForSns;
        public bool SnsReady => SnsOpen && time.CurrentMonth >= nextSnsMonth;
        bool Developing => developDoneMonth >= 0;
        bool SubsidyReady => time.CurrentMonth >= nextSubsidyMonth;
        bool ShopReady => developed.Count > 0 && time.CurrentMonth >= nextShopMonth;
        int Facilities => town.Buildings.Count(b => b.State == BuildingState.Facility);
        bool CanOpenDirectShop => developed.Count > 0 && Facilities > directShops;

        public void Init(GameBalance b, TimeManager t, StatsManager s, TownManager tw, EventPanel p, Toast ts)
        {
            balance = b;
            time = t;
            stats = s;
            town = tw;
            panel = p;
            toast = ts;
            time.OnMonthPassed += HandleMonth;
        }

        void HandleMonth(int month)
        {
            if (!Developing || month < developDoneMonth) return;
            developDoneMonth = -1;
            developed.Add(developing);
            stats.CompleteTask();
            stats.AddAttraction(balance.attractionProduct);
            toast.Show($"特産品「{Products.Get(developing).name}」の商品が完成した！（魅力度 +{balance.attractionProduct}）", Toast.Good);
            Sound.Play("se_success");
        }

        void Update()
        {
            if (town == null) return;
            foreach (var s in town.Spots)
                s.SetMarker(s.Kind switch
                {
                    SpotKind.CityHall => Goals.Step >= Goals.ForResearch && SubsidyReady && stats.Subsidies == 0,
                    SpotKind.Company => ProductsOpen && CanOpenDirectShop,
                    _ => ShopReady && Goals.Step >= Goals.ForShop,
                });
        }

        public void Open(SpotKind kind)
        {
            if (kind == SpotKind.CityHall ? Goals.Step < Goals.ForPlan : !ProductsOpen)
            {
                toast.Show($"{Spot.Label(kind)}。まだ、用事はない");
                return;
            }
            Sound.Play("se_click");
            switch (kind)
            {
                case SpotKind.CityHall: OpenCityHall(); break;
                case SpotKind.Company: OpenCompany(); break;
                default: OpenShop(); break;
            }
        }

        // ===== 駅・案内所・加工場・直売所・港 =====

        public void OpenLandmark(LandmarkKind kind)
        {
            Sound.Play("se_click");
            EventPanel.Option Link(string label, string icon, System.Action go) =>
                new EventPanel.Option { label = label, icon = Resources.Load<Sprite>("Art/Icons/" + icon), strip = UIKit.Gold, onClick = go };
            var (body, option) = kind switch
            {
                LandmarkKind.Station => ("新幹線もとまる、町の玄関口。\n帰ってくる人も、はじめて来る人も、まずこの駅に立つ。\n\n駅長「もっと、この町のことを知ってもらえたらねえ」",
                    Link("町のことを発信する（広報）", "menu_sns", OpenSns)),
                LandmarkKind.Guide => ("玉石の石垣と生垣がつづく、武士の町のなごり。\n2003年に、国の「重要伝統的建造物群保存地区」に選ばれた。\n\n案内の人「古い家は、一度なくなると、もどせないんですよ」",
                    Link("町づくりを考える", "menu_town", OpenTownPlan)),
                LandmarkKind.Plant => ("畑のお茶や、海の魚を、商品にする所。\n\n工場長「いい材料は、もうそろっているよ。\n　あとは、どう売り出すかだね」",
                    Link("特産品をつくる", "menu_product", OpenCompany)),
                LandmarkKind.Market => ("朝とれた野菜やお茶が、ならんでいる。\n\n農家の人「つくる人がへって、使っていない畑もふえたよ。\n　だれか、いっしょにやってくれないかねえ」",
                    Link("特産品をつくる", "menu_product", OpenCompany)),
                _ => ("西の海にうかぶ、甑島（こしきしま）へ向かう船の港。\n\n船長「すまないね。島への船は、いま準備中なんだ」", null),
            };
            if (kind == LandmarkKind.Station ? !SnsOpen : kind == LandmarkKind.Guide ? Goals.Step < Goals.ForPlan : !ProductsOpen) option = null;
            panel.Show(Landmark.Label(kind), Landmark.Art(kind), body, option == null ? null : new List<EventPanel.Option> { option });
        }

        AshManager ash;
        public void SetAsh(AshManager a) => ash = a;

        // ===== 市役所 =====

        public void OpenCityHall()
        {
            var options = new List<EventPanel.Option>
            {
                new EventPanel.Option
                {
                    label = "補助金を申請する",
                    note = SubsidyReady ? $"補助金の枠が1つ増える（今の残り {stats.Subsidies}）" : $"次に申請できるまで あと{nextSubsidyMonth - time.CurrentMonth}か月",
                    enabled = SubsidyReady,
                    color = Green,
                    onClick = () =>
                    {
                        nextSubsidyMonth = time.CurrentMonth + balance.subsidyApplyMonths;
                        stats.AddSubsidy(1);
                        Result("申請が通った！", Spot.Art(SpotKind.CityHall),
                            "補助金の枠が1つ増えた。\n費用が心配な持ち主に紹介しよう。リフォームや解体の後押しになる。", true);
                    },
                },
            };
            options.Add(new EventPanel.Option
            {
                label = "灰のそうじを頼む",
                note = ash.Cleaning ? $"そうじ中（あと{ash.CleanUntilMonth - time.CurrentMonth}か月）" : $"{balance.ashCleanMonths}か月の間、火山灰の被害が半分になる",
                enabled = !ash.Cleaning,
                icon = Resources.Load<Sprite>("Art/Icons/stat_ash"),
                onClick = () =>
                {
                    ash.StartCleaning();
                    Result("ロードスイーパー出動！", Resources.Load<Sprite>("Art/Icons/sakurajima"),
                        $"道につもった灰を、そうじする車が走りだした。\n\nこれから{balance.ashCleanMonths}か月、火山灰で下がる魅力度が半分になる。", true);
                },
            });
            panel.Show("市役所　手続きの相談", Spot.Art(SpotKind.CityHall),
                "職員「空き家の手続きなら、こちらへどうぞ」", options);
        }

        // ===== 会社 =====

        public void OpenCompany()
        {
            Sound.Play("se_click");
            var options = new List<EventPanel.Option>();
            foreach (var p in Products.All)
            {
                var product = p;
                bool done = developed.Contains(p.id);
                bool now = Developing && developing == p.id;
                options.Add(new EventPanel.Option
                {
                    label = done ? $"{p.name}（商品化ずみ）" : now ? $"{p.name}（開発中・あと{Mathf.Max(1, developDoneMonth - time.CurrentMonth)}か月）" : $"「{p.name}」の商品をつくる",
                    note = p.intro,
                    icon = Icon(p),
                    enabled = !done && !Developing,
                    onClick = () =>
                    {
                        developing = product.id;
                        developDoneMonth = time.CurrentMonth + balance.productMonths;
                        toast.Show($"「{product.name}」の商品づくりが始まった（{balance.productMonths}か月）");
                        panel.Close();
                    },
                });
            }
            options.Add(new EventPanel.Option
            {
                label = "再生した空き家に、直売所をひらく",
                note = CanOpenDirectShop ? $"特産品を、再生した施設で売る（魅力度 +{balance.attractionDirectShop}）" : "特産品と、「施設として再利用」した空き家が必要",
                enabled = CanOpenDirectShop,
                color = Green,
                onClick = () =>
                {
                    directShops++;
                    stats.CompleteTask();
                    stats.AddAttraction(balance.attractionDirectShop);
                    Result("直売所がオープン！", BuildingArt.Facility,
                        $"空き家だった建物に、特産品を買いに来る人の列ができた。\n空き家と特産品は、組み合わせるともっと力になる。\n\n魅力度 +{balance.attractionDirectShop}", true);
                },
            });
            panel.Show("特産品づくり", Spot.Art(SpotKind.Company),
                "食品会社の社長「地元の味を、町の外にも届けたいんだ。\n　どれから、商品にしようか」", options);
        }

        // ===== お店 =====

        void OpenShop()
        {
            if (!ShopReady)
            {
                panel.Show("特産品のお店", Spot.Art(SpotKind.Shop),
                    developed.Count == 0
                        ? "店主「並べる商品がまだなくてね……。\n　会社で特産品の商品をつくってもらえるかい？」"
                        : $"店主「この前はありがとう！\n　次のお客さんが来るころ（あと{nextShopMonth - time.CurrentMonth}か月）に、また手伝ってね」", null);
                return;
            }

            var ready = Products.All.Where(p => developed.Contains(p.id)).ToList();
            var wanted = ready[Random.Range(0, ready.Count)];
            var options = ready.Select(p => new EventPanel.Option
            {
                label = $"「{p.name}」をすすめる",
                note = p.intro,
                icon = Icon(p),
                onClick = () =>
                {
                    nextShopMonth = time.CurrentMonth + balance.shopMonths;
                    bool hit = p == wanted;
                    int gain = hit ? balance.attractionShop : balance.attractionShop / 4;
                    life.AddFunds(hit ? 30 : 10);
                    if (hit) stats.CompleteTask();
                    stats.AddAttraction(gain);
                    Result(hit ? "お客さんは大よろこび！" : "お客さんは少し迷っている……", Icon(p),
                        (hit ? "「これこれ！ 帰ったらみんなに教えるね」" : "「おいしそうだけど、探していたのとはちがうかな」") +
                        $"\n\n{p.intro}\n\n魅力度 +{gain}／資金 +{(hit ? 30 : 10)}万円", hit);
                },
            }).ToList();
            panel.Show("特産品のお店　店頭アピール", Spot.Art(SpotKind.Shop),
                $"観光のお客さん\n{wanted.request}\n\nどの特産品をすすめる？", options, "あとにする");
        }

        // ===== 広報（SNS投稿） =====

        public void OpenSns()
        {
            var phone = Resources.Load<Sprite>("Art/Icons/marker_sns");
            if (!SnsReady)
            {
                panel.Show("広報　SNS投稿", phone, $"投稿したばかり。次の投稿まで あと{nextSnsMonth - time.CurrentMonth}か月。\n\nその間に町の中身を良くしよう。", null);
                return;
            }
            bool product = developed.Count > 0;
            bool revived = town.Buildings.Any(b => b.State == BuildingState.Renovated || b.State == BuildingState.Facility || b.State == BuildingState.Matched);
            bool combo = product && Facilities > 0;
            panel.Show("広報　SNS投稿", phone,
                "何を投稿する？\n\n町で実際に解決したことを組み合わせた投稿ほど、バズりやすい。",
                new List<EventPanel.Option>
                {
                    Post("町の風景", balance.buzzScenery, true, ""),
                    Post("特産品の紹介", balance.buzzProduct, product, "会社で特産品をつくると選べる"),
                    Post("再生した空き家", balance.buzzRevived, revived, "空き家を再生すると選べる"),
                    Post("再生した空き家カフェで、特産品を味わう", balance.buzzCombo, combo, "特産品と、「施設として再利用」した空き家があると選べる"),
                }, "あとにする");
        }

        EventPanel.Option Post(string label, int chance, bool enabled, string need)
        {
            int buzz = Mathf.Min(90, chance + stats.Stage * 5);
            return new EventPanel.Option
            {
                label = label,
                note = enabled ? $"バズる見込み {buzz}%" : need,
                enabled = enabled,
                onClick = () => DoPost(label, buzz),
            };
        }

        void DoPost(string label, int buzz)
        {
            nextSnsMonth = time.CurrentMonth + balance.snsMonths;
            Posts++;
            int roll = Random.Range(0, 100);
            // 残りのうち3分の2が「ふつう」、3分の1が「スベる」
            int normalUntil = buzz + (100 - buzz) * 2 / 3;
            var phone = Resources.Load<Sprite>("Art/Icons/marker_sns");
            if (roll < buzz)
            {
                int people = Random.Range(1, 4);
                stats.AddAttraction(balance.attractionBuzz);
                stats.AddNewcomers(people);
                Result("バズった！！", phone, $"「{label}」の投稿が、全国に広まった！\n「この町に行ってみたい」の声がたくさん届いている。\n\n魅力度 +{balance.attractionBuzz}／移住者 +{people}人", true, "se_buzz");
            }
            else if (roll < normalUntil)
            {
                stats.AddAttraction(balance.attractionPost);
                Result("ふつうの反応", phone, $"「{label}」の投稿に、いくつか「いいね」がついた。\n\n魅力度 +{balance.attractionPost}", true);
            }
            else
            {
                Result("スベった……", phone, $"「{label}」の投稿は、だれにも気づかれなかった。\n\n町の中身を良くしてから発信すると、届きやすくなる。", false);
            }
        }

        // ===== 結果を見せる =====

        ChangeShow show;
        public void SetShow(ChangeShow s) => show = s;

        /// <summary>町の中の場所を映して、前 ▶ 後 を見せる</summary>
        public void Change(string title, System.Func<string> body, Sprite before, Sprite after, Vector2 at, System.Action apply)
        {
            panel.Close();
            show.Play(title, body, before, after, at, apply);
        }

        /// <summary>結果を、画面の下に短く出す（自分で消える）</summary>
        public void Result(string title, Sprite picture, string body, bool good, string se = null)
        {
            panel.Close();
            show.Play(title, () => body, null, picture, null, null, se ?? (good ? "se_success" : "se_fail"));
        }

        static Sprite Icon(Product p) => Resources.Load<Sprite>("Art/Icons/" + p.icon);
    }
}
