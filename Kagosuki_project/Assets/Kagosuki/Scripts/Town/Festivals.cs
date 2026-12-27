using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Kagosuki
{
    /// <summary>
    /// 薩摩川内市の行事と、住民からの依頼・町の出来事。どれも、選んだことで町の数値が変わる。
    ///  毎年：8月 川内大綱引の準備 → 9月 本番（綱引きのミニゲーム）
    ///  2・4年目：5月 新茶まつり、12月 入来麓めぐり / 1・3・5年目：4月 甑島フェア（3年目から）、12月 住民の依頼や出来事
    /// </summary>
    public class Festivals : MonoBehaviour
    {
        /// <summary>選んだときの変化。need が満たされないと選べない</summary>
        class Choice
        {
            public string label, result;
            public int cost, attraction, exchange, funds;
            public Env? env;
            public Func<bool> need;
            public string needText;
            public bool task = true; // 解決したタスクに数えるか
            public bool harvest;     // えらんだあとに、新茶の収穫のミニゲームをする
        }

        class Story
        {
            public string title, body, icon;
            public Choice[] choices;
        }

        TimeManager time;
        StatsManager stats;
        TownLife life;
        EventPanel panel;
        EventQueue queue;
        TownEvents events;
        TugPanel tug;
        TownScenery scenery;
        PickPanel pick;
        List<Story> stories;
        readonly Queue<Story> deck = new Queue<Story>();
        int ropeScale; // 0=中止 1=小 2=中 3=大
        int ropeShort;
        /// <summary>これまでに大綱引をひらいた回数</summary>
        public int Ropes { get; private set; }

        public void Init(TimeManager t, StatsManager s, TownLife l, EventPanel p, EventQueue q, TownEvents ev, TugPanel tp, TownScenery sc, PickPanel pp)
        {
            time = t;
            stats = s;
            life = l;
            panel = p;
            queue = q;
            events = ev;
            tug = tp;
            scenery = sc;
            pick = pp;
            stories = MakeStories();
            time.OnMonthPassed += HandleMonth;
        }

        public void Save(SaveData d)
        {
            (d.ropeScale, d.ropeShort, d.fair, d.ropes) = (ropeScale, ropeShort, scenery.Fair, Ropes);
            foreach (var s in deck) d.storyDeck.Add(stories.IndexOf(s));
        }

        public void Load(SaveData d)
        {
            (ropeScale, ropeShort, Ropes) = (d.ropeScale, d.ropeShort, d.ropes);
            deck.Clear();
            foreach (int i in d.storyDeck)
                if (i >= 0 && i < stories.Count) deck.Enqueue(stories[i]);
            scenery.SetFestival(d.fair > 0, d.fair == 2);
        }

        void HandleMonth(int month)
        {
            scenery.SetFestival(false, false);
            // 行事は1年に3つまで。大綱引のほかは、年ごとに入れかわる
            if (Goals.Step < Goals.ForExchange) return;
            int year = month / 12;
            switch (month % 12) // 0 = 4月
            {
                case 1: if (year % 2 == 1) queue.Add(() => Open(TeaFestival(), true)); break;
                case 3: events.Notice("来月は、川内大綱引の準備。資金を用意しておこう"); break;
                case 4: queue.Add(RopePlan); break;
                case 5: if (ropeScale > 0) queue.Add(RopeDay); break;
                case 0: if (year > 0 && year % 2 == 0) queue.Add(() => Open(KoshikiFair(), true)); break;
                case 8: queue.Add(() => Open(year % 2 == 1 ? FumotoWalk() : NextStory(), year % 2 == 1)); break;
            }
        }

        // ===== 共通の画面 =====

        void Open(Story s, bool festival)
        {
            var picture = Icon(s.icon);
            Sound.Play("se_buzz");
            panel.Show(s.title, picture, s.body, s.choices.Select(c =>
            {
                bool ok = c.need == null || c.need();
                bool rich = life.Funds >= c.cost;
                return new EventPanel.Option
                {
                    label = c.label,
                    note = !ok ? c.needText : !rich ? $"資金が足りない（{c.cost}万円）" : c.cost > 0 ? $"資金 {c.cost}万円" : "資金はいらない",
                    enabled = ok && rich,
                    onClick = () =>
                    {
                        if (!c.harvest) { Apply(c, picture, festival); return; }
                        panel.Close();
                        pick.Show(PickGame.Tea, rank => Apply(c, picture, festival, rank));
                    },
                };
            }).ToList(), null);
        }

        void Apply(Choice c, Sprite picture, bool festival, PickPanel.Rank rank = PickPanel.Rank.Good)
        {
            // 新茶の収穫：たくさんつめると、効果が大きくなる
            float rate = rank == PickPanel.Rank.Perfect ? 1.25f : rank == PickPanel.Rank.Good ? 1f : 0.5f;
            int attraction = Mathf.RoundToInt(c.attraction * rate), exchange = Mathf.RoundToInt(c.exchange * rate), funds = Mathf.RoundToInt(c.funds * rate) - c.cost;
            string harvest = !c.harvest ? "" : rank == PickPanel.Rank.Perfect ? "新芽をぜんぶつめた！ みんなびっくり。\n" : rank == PickPanel.Rank.Good ? "かごいっぱいに、新芽がつめた！\n" : "つめた新芽は少なめ。でも、いい香りだ。\n";
            life.AddFunds(funds);
            life.AddExchange(exchange);
            stats.AddAttraction(attraction);
            if (c.env.HasValue) life.RaiseEnv(c.env.Value);
            if (c.task) stats.CompleteTask();
            if (festival && c.task) scenery.SetFestival(true, false);
            events.Result(c.task ? "やってみた結果" : "今回は見送った", picture,
                $"{harvest}{c.result}\n\n{Changes(attraction, exchange, funds, c.env)}", c.task);
        }

        static string Changes(int attraction, int exchange, int funds, Env? env)
        {
            var parts = new List<string>();
            void Add(string name, int n, string unit = "")
            {
                if (n != 0) parts.Add($"<color={(n > 0 ? "#2f7d46" : "#c0392b")}>{name} {n:+#;-#}{unit}</color>");
            }
            Add("魅力度", attraction);
            Add("交流度", exchange);
            Add("資金", funds, "万円");
            if (env.HasValue) parts.Add($"<color=#2f7d46>{TownLife.EnvName(env.Value)} ★+1</color>");
            return string.Join("／", parts);
        }

        static Sprite Icon(string name) => Resources.Load<Sprite>("Art/Icons/" + name);
        static Choice Pass(string label, string result, int attraction = 0, int exchange = 0) =>
            new Choice { label = label, result = result, attraction = attraction, exchange = exchange, task = false };

        // ===== 川内大綱引 =====

        int People => 10 + stats.Newcomers + life.Exchange;
        int Sponsors => life.Level(Env.Work) + events.ProductCount;
        static readonly (string name, int cost, int people, int sponsors, int attraction, int exchange)[] Sizes =
        {
            ("", 0, 0, 0, 0, 0),
            ("町内だけで、小さく開く", 40, 0, 0, 60, 8),
            ("となりの地区もさそって開く", 100, 45, 1, 150, 12),
            ("昔のような大きな綱で開く！", 200, 80, 3, 350, 20),
        };

        void RopePlan()
        {
            ropeScale = 0;
            var options = new List<EventPanel.Option>();
            for (int i = 3; i >= 1; i--)
            {
                int scale = i;
                var r = Sizes[i];
                options.Add(new EventPanel.Option
                {
                    label = r.name,
                    note = life.Funds < r.cost ? $"資金が足りない（{r.cost}万円）" : $"資金 {r.cost}万円" + (r.people > 0 ? $"　めやす：引く人 {r.people}・協力する会社 {r.sponsors}" : "　だれでもできる"),
                    enabled = life.Funds >= r.cost,
                    onClick = () =>
                    {
                        ropeScale = scale;
                        ropeShort = (People < r.people ? 1 : 0) + (Sponsors < r.sponsors ? 1 : 0);
                        life.AddFunds(-r.cost);
                        events.Result("準備が始まった！", Icon("tsunahiki"), "町のあちこちで、わらを集める声がする。\n\n本番は来月。みんなで力を合わせて、綱を引こう。", true);
                    },
                });
            }
            options.Add(new EventPanel.Option
            {
                label = "今年は中止にする",
                note = "資金はかからないが、交流度が10下がる",
                onClick = () =>
                {
                    life.AddExchange(-10);
                    events.Result("今年は中止になった", Icon("tsunahiki"), "「毎年、これだけが楽しみだったのに……」\n\n<color=#c0392b>交流度 -10</color>", false);
                },
            });
            Sound.Play("se_buzz");
            panel.Show("来月は、川内大綱引！", Icon("tsunahiki"),
                "400年以上つづくと伝わる、薩摩川内の秋の行事。\n本物の綱は長さ365m、重さ7トン。約3000人が引き合う。\n\n" +
                $"今の町　引く人 <color=#b3472a>{People}</color>（移住者と交流度でふえる）　協力する会社 <color=#b3472a>{Sponsors}</color>", options, null);
        }

        void RopeDay()
        {
            scenery.SetFestival(true, true);
            float power = Mathf.Clamp01(People / 120f);
            tug.Show(power, win =>
            {
                var r = Sizes[ropeScale];
                Ropes++;
                // 人や会社が足りないまま大きく開くと、効果が小さくなる
                int attraction = Mathf.RoundToInt(r.attraction * (ropeShort == 0 ? 1f : ropeShort == 1 ? 0.6f : 0.3f)) + (win ? 30 : 0);
                int exchange = r.exchange + (win ? 5 : 2);
                int funds = ropeShort == 0 ? r.cost * 3 / 4 : 0;
                stats.AddAttraction(attraction);
                life.AddExchange(exchange);
                life.AddFunds(funds);
                stats.CompleteTask();
                string body = win ? "よいしょの声が一つになって、勝った！" : "負けたけれど、みんな笑顔で手をたたいた。";
                body += ropeShort == 0
                    ? "\n見物の人で道がうまり、出店もにぎわった。"
                    : "\n<color=#c0392b>でも、綱の大きさのわりに人手や協力が足りず、準備の人はくたくただ。</color>\nまず町のつながりを育てると、大きな行事もうまくいく。";
                events.Result(win ? "川内大綱引　勝ち！" : "川内大綱引　おつかれさま！", Icon("tsunahiki"),
                    $"{body}\n\n{Changes(attraction, exchange, funds, null)}", true, "se_stageup");
            });
        }

        // ===== 季節の行事 =====

        Story TeaFestival() => new Story
        {
            title = "5月　新茶の季節", icon = "product_tea",
            body = "茶畑の緑がいちばんきれいな季節。\n農家さん「せっかくだから、何かやりたいねえ」\n\nどんな行事にする？（えらんだら、新茶の収穫がはじまる）",
            choices = new[]
            {
                new Choice { label = "新茶の飲みくらべ市をひらく", harvest = true, cost = 60, attraction = 100, exchange = 5, funds = 90, need = () => events.HasProduct(ProductId.Tea), needText = "会社で「お茶」を商品にすると選べる",
                    result = "お茶の香りにさそわれて、町の外からもお客さんが来た。\n売り上げで、使ったお金ももどってきた。" },
                new Choice { label = "親子で茶つみ体験をする", harvest = true, cost = 30, attraction = 40, exchange = 12,
                    result = "移住してきた家族と、農家さんが友だちになった。\nもうけは出ないけれど、町のつながりが強くなった。" },
                Pass("今年は見送る", "茶畑は静かなまま、季節がすぎた。"),
            },
        };

        Story KoshikiFair() => new Story
        {
            title = "4月　甑島（こしきしま）フェア", icon = "koshiki",
            body = "薩摩川内市の西の海にうかぶ、甑島。\n断崖の景色と、きびなごなどの海の幸が自慢だ。\n\n島のみりょくを、どう伝える？",
            choices = new[]
            {
                new Choice { label = "きびなごの食べくらべ市をひらく", cost = 70, attraction = 120, exchange = 5, funds = 110, need = () => events.HasProduct(ProductId.Kibinago), needText = "会社で「きびなご」を商品にすると選べる",
                    result = "銀色にかがやくきびなごに、行列ができた！\n島の漁師さんも大よろこび。" },
                new Choice { label = "観光客をたくさん呼ぶ宣伝をする", cost = 90, attraction = 150, exchange = -8,
                    result = "船は満員になった。でも島の人は、\n「急に人が増えて、ゴミや混雑にこまっているよ」\n観光客が増えることと、暮らしやすさは同じではない。" },
                new Choice { label = "島の人と、少人数のツアーを考える", cost = 50, attraction = 70, exchange = 10,
                    result = "島の人が案内する、ゆっくりした旅。\n「また会いに来るね」と、お客さんが約束して帰った。" },
                Pass("今年は見送る", "島の海は、今日も青い。"),
            },
        };

        Story FumotoWalk()
        {
            int lost = Mathf.Min(70, life.Demolished * 12);
            return new Story
            {
                title = "12月　入来麓（いりきふもと）めぐり", icon = "fumoto",
                body = "玉石の石垣がつづく、武士の町のなごり「入来麓」。\n古い町並みを、どう生かす？" +
                    (lost > 0 ? $"\n\n<color=#b3472a>これまでに {life.Demolished}軒を解体した。安全になったが、町並みの見どころは少しへった。</color>" : ""),
                choices = new[]
                {
                    new Choice { label = "町並みを歩く案内ツアーをひらく", cost = 50, attraction = 120 - lost, exchange = 4, funds = 40,
                        result = "ガイドの話を聞きながら、石垣の道を歩いた。\n古い建物は、こわすともう元にはもどらない。" },
                    new Choice { label = "住民と移住者で、石垣と庭を手入れする", cost = 10, attraction = 30, exchange = 14,
                        result = "「この石はね、川から運んだんだよ」\n昔の話を聞きながら、いっしょに汗を流した。" },
                    Pass("今年は見送る", "落ち葉が、静かに石垣につもった。"),
                },
            };
        }

        // ===== 住民の依頼と、町の出来事 =====

        Story NextStory()
        {
            if (deck.Count == 0)
                foreach (var s in stories.OrderBy(_ => UnityEngine.Random.value)) deck.Enqueue(s);
            return deck.Dequeue();
        }

        List<Story> MakeStories() => new List<Story>
        {
            new Story
            {
                title = "住民の依頼　子どもの遊び場", icon = "env_childcare",
                body = "お母さん「近所に、子どもが遊べる場所がないんです。\n　道路で遊ぶのは、あぶなくて……」",
                choices = new[]
                {
                    new Choice { label = "新しい公園をつくる", cost = 110, attraction = 40, exchange = 5, env = Env.Childcare, result = "すべり台のある公園ができた！\n夕方になると、子どもの声が聞こえる。" },
                    new Choice { label = "空き地を、みんなで草かりして広場にする", cost = 20, attraction = 20, exchange = 10, result = "お年寄りも移住者も集まって、草かりをした。\n手づくりの広場に、笑い声がひびく。" },
                    Pass("今はむずかしいと伝える", "「そうですか……」と、お母さんは肩を落とした。", 0, -5),
                },
            },
            new Story
            {
                title = "町の出来事　商店街の店が閉まりそう", icon = "env_shopping",
                body = "八百屋さん「お客さんがへってね。今月で店をたたもうかと」\n\nこの店がなくなると、近くで買い物ができない人が出る。",
                choices = new[]
                {
                    new Choice { label = "配達を始める費用を応援する", cost = 90, attraction = 40, exchange = 6, env = Env.Shopping, result = "お年寄りの家まで野菜をとどける配達が大人気に。\n店も続けられることになった。" },
                    new Choice { label = "「商店街で買おう」とよびかける", cost = 0, attraction = 20, exchange = 6, result = "みんなが少しずつ買いに来て、しばらくは続けられそうだ。" },
                    Pass("しかたないと、見守る", "シャッターが1つ、しまったままになった。", -60, -4),
                },
            },
            new Story
            {
                title = "住民の依頼　買い物に行く足がない", icon = "env_transport",
                body = "おばあちゃん「免許を返したら、買い物にも病院にも行けなくてね」",
                choices = new[]
                {
                    new Choice { label = "予約して乗る小さなバスを走らせる", cost = 110, attraction = 30, exchange = 4, env = Env.Transport, result = "電話で予約すると、家の近くまで来てくれる。\n「これで、友だちにも会いに行けるよ」" },
                    new Choice { label = "近所で乗り合わせるしくみをつくる", cost = 10, attraction = 10, exchange = 10, result = "「ついでだから乗っていきなよ」\n車の中で、おしゃべりの花がさいた。" },
                    Pass("家族にたのんでもらう", "おばあちゃんは、外に出る日が少なくなった。", 0, -6),
                },
            },
            new Story
            {
                title = "町の出来事　台風が近づいている", icon = "typhoon",
                body = "ラジオ「大型の台風が、鹿児島に近づいています」\n\n空き家の屋根がわらや、川の水が心配だ。",
                choices = new[]
                {
                    new Choice { label = "業者にたのんで、空き家を点検する", cost = 70, attraction = 20, exchange = 2, result = "あぶない屋根を先に直して、けが人は出なかった。" },
                    new Choice { label = "住民で声をかけ合って、見回りをする", cost = 0, attraction = 10, exchange = 8, result = "ひとり暮らしの家にも声をかけ、早めに避難できた。\nふだんのつながりが、いざというとき力になる。" },
                    Pass("何もしないで待つ", "とんだかわらで、近所の家の窓がわれてしまった。", -100, -5),
                },
            },
            new Story
            {
                title = "住民の依頼　移住者と話すきっかけがない", icon = "stat_exchange",
                body = "自治会長「新しく来た人と、何を話せばいいのか……。\n　向こうも、えんりょしているみたいでね」",
                choices = new[]
                {
                    new Choice { label = "郷土料理を作る会をひらく", cost = 30, attraction = 20, exchange = 15, result = "さつま揚げをあげながら、話がはずんだ。\n「今度うちにも遊びに来なさい」" },
                    new Choice { label = "町の案内パンフレットをくばる", cost = 40, attraction = 30, exchange = 3, result = "ごみの日や行事はわかったけれど、\n顔を合わせるきっかけには、あまりならなかった。" },
                    Pass("自然になかよくなるのを待つ", "おたがいに、えんりょしたまま時間がすぎた。", 0, -6),
                },
            },
            new Story
            {
                title = "住民の依頼　若い人が商店街に来ない", icon = "env_work",
                body = "店主「若い人は、みんな町の外へ買い物に行くんだ。\n　何かいい方法はないかな」",
                choices = new[]
                {
                    new Choice { label = "高校生に、店の企画をまかせる", cost = 40, attraction = 60, exchange = 10, result = "高校生が考えた「さつま揚げバーガー」が大当たり！\n「この町で働くのも、いいかも」" },
                    new Choice { label = "有名な店を、町の外から呼ぶ", cost = 120, attraction = 120, exchange = -6, result = "行列はできた。でも、昔からの店のお客さんはへってしまった。" },
                    Pass("今のままでいいと伝える", "商店街は、今日も静かだ。", -20, 0),
                },
            },
        };
    }
}
