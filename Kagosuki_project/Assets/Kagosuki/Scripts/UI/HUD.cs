using UnityEngine;
using UnityEngine.UI;

namespace Kagosuki
{
    /// <summary>
    /// 上部の数値、左のメニュー、「はやく」と「？」。
    /// 数値は、はじめは4つだけ。移住者と交流度は、必要になったときに出てくる。
    /// </summary>
    public class HUD : MonoBehaviour
    {
        GameBalance balance;
        TimeManager time;
        StatsManager stats;
        TownEvents events;

        StatCell date, vacant, attraction, newcomer, exchange, funds;
        TownLife life;
        int lastExchange, lastFunds;
        Text snsLabel, soundLabel, speedLabel;
        Image soundIcon, speedBack;
        int lastVacant = -1, lastAttraction, lastNewcomers;
        bool warned; // 空き家メータの注意を、もう出したか
        Season shownSeason = (Season)(-1);

        public static HUD Create(Transform canvas, GameBalance balance, TimeManager time, StatsManager stats)
        {
            var root = UIKit.CreateRect("HUD", canvas);
            UIKit.Stretch(root);
            var hud = root.gameObject.AddComponent<HUD>();
            hud.balance = balance;
            hud.time = time;
            hud.stats = stats;
            hud.Build(root);
            stats.OnChanged += hud.Refresh;
            return hud;
        }

        public void SetLife(TownLife l)
        {
            life = l;
            lastExchange = l.Exchange;
            lastFunds = l.Funds;
            l.OnChanged += RefreshLife;
            RefreshLife();
        }

        /// <summary>つづきから始めるとき、増えた・減ったの表示を出さずに数字だけ入れかえる</summary>
        public bool Silent { get; set; }

        void RefreshLife()
        {
            if (Silent) (lastExchange, lastFunds) = (life.Exchange, life.Funds);
            exchange.SetValue(life.Exchange.ToString());
            exchange.SetGauge(life.Exchange / 100f);
            funds.SetValue($"{life.Funds}万円");
            exchange.ShowDelta(life.Exchange - lastExchange);
            funds.ShowDelta(life.Funds - lastFunds);
            lastExchange = life.Exchange;
            lastFunds = life.Funds;
        }

        /// <summary>左のメニュー（町づくり・施設・特産品・広報・セーブ・音）と、右上の「はやく」「？」を作る</summary>
        public void SetEvents(TownEvents e, FacilityPlacer placer, GameSaver saver, EventQueue queue)
        {
            events = e;
            var menu = (RectTransform)transform;
            void Item(string id, int index, string label, string icon, System.Action go, System.Func<bool> open)
            {
                actions[id] = () => { if (CanOpen) go(); };
                menuRects[id] = Add(MenuButton(menu, index, label, icon, actions[id]), open);
            }
            Item("plan", 1, "町づくり", "menu_town", events.OpenTownPlan, () => Goals.Step >= Goals.ForPlan);
            Item("facility", 2, "施設配置", "menu_facility", placer.OpenMenu, () => Goals.Step >= Goals.ForFacility);
            Item("product", 3, "特産品", "menu_product", events.OpenCompany, () => events.ProductsOpen);
            Item("sns", 4, "広報", "menu_sns", events.OpenSns, () => events.SnsOpen);
            snsLabel = menuRects["sns"].Find("Label").GetComponent<Text>();
            // 出来事が順番を待っている間は、保存しない（保存すると、その出来事が消えてしまうため）
            Add(MenuButton(menu, 5, "セーブ", "menu_save", () => { if (CanOpen && queue.Empty) saver.OpenDialog(); }));
            soundLabel = MenuButton(menu, 6, "音 ON", "menu_sound_on", () =>
            {
                Sound.ToggleMute();
                ShowSound();
            });
            Add(soundLabel);
            soundIcon = soundLabel.transform.parent.Find("Icon").GetComponent<Image>();
            ShowSound();

            // 時間を3倍で進める。することがない間を、待たなくてよいように
            var speed = UIKit.CreateButton(menu, "", 28, () =>
            {
                Sound.Play("se_click");
                time.Speed = time.Speed > 1f ? 1f : 3f;
            });
            UIKit.Place((RectTransform)speed.transform, new Vector2(1f, 1f), new Vector2(-98f, -18f), new Vector2(190f, 70f));
            speedLabel = speed.GetComponentInChildren<Text>();
            speedBack = speed.GetComponent<Image>();

            var help = UIKit.CreateButton(menu, "？", 40, () => { if (CanOpen) OpenBook(); });
            UIKit.Place((RectTransform)help.transform, new Vector2(1f, 1f), new Vector2(-16f, -18f), new Vector2(70f, 70f));
            help.GetComponentInChildren<Text>().horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        /// <summary>遊びかたの本。読みたいときだけ開く</summary>
        void OpenBook()
        {
            Sound.Play("se_page");
            time.Paused = true;
            AlbumBook book = null;
            book = AlbumBook.Create(transform.parent, Goals.Book(balance), () =>
            {
                Destroy(book.gameObject);
                time.Paused = false;
            }, "町にもどる");
        }

        readonly System.Collections.Generic.Dictionary<string, RectTransform> menuRects = new System.Collections.Generic.Dictionary<string, RectTransform>();
        readonly System.Collections.Generic.Dictionary<string, System.Action> actions = new System.Collections.Generic.Dictionary<string, System.Action>();
        /// <summary>メニューのボタンを押したのと同じことをする（目標のカードから使う）</summary>
        public void Press(string id) => actions[id]();

        // はじめは、使えるボタンだけを出す。目標が進むと、1つずつふえる
        readonly System.Collections.Generic.List<(RectTransform rect, System.Func<bool> open)> menuItems = new System.Collections.Generic.List<(RectTransform, System.Func<bool>)>();

        RectTransform Add(Text label, System.Func<bool> open = null)
        {
            var rect = (RectTransform)label.transform.parent;
            menuItems.Add((rect, open));
            return rect;
        }

        void UpdateMenu()
        {
            int row = 0;
            foreach (var (rect, open) in menuItems)
            {
                bool on = open == null || open();
                if (rect.gameObject.activeSelf != on) rect.gameObject.SetActive(on);
                if (on) rect.anchoredPosition = new Vector2(20f, -146f - 76f * row++);
            }
        }

        /// <summary>メニューのボタンの場所（目標の矢印用）</summary>
        public RectTransform MenuRect(string id) => menuRects[id];

        bool CanOpen => !time.Paused && !time.Finished;

        void ShowSound()
        {
            soundLabel.text = Sound.Muted ? "音 OFF" : "音 ON";
            soundIcon.sprite = Resources.Load<Sprite>("Art/Icons/menu_sound_" + (Sound.Muted ? "off" : "on"));
        }

        /// <summary>たての切子もよう</summary>
        static Image Side(Transform parent, Vector2 anchor, Vector2 pos, float height)
        {
            var s = UIKit.CreateImage(parent, Color.white, "KirikoSide").Skin("kiriko_side");
            s.raycastTarget = false;
            UIKit.Place(s.rectTransform, anchor, pos, new Vector2(30f, height));
            return s;
        }

        static Text MenuButton(RectTransform parent, int index, string label, string icon, System.Action onClick)
        {
            var b = UIKit.CreateButton(parent, label, 30, () => { Sound.Play("se_click"); onClick(); });
            UIKit.Place((RectTransform)b.transform, new Vector2(0f, 1f), new Vector2(20f, -146f - index * 76f), new Vector2(262f, 70f));
            Side(b.transform, new Vector2(0f, 0.5f), new Vector2(8f, 0f), 54f);
            var text = b.GetComponentInChildren<Text>();
            UIKit.Stretch(text.rectTransform, 96, 6, 8, 2);
            var ic = UIKit.CreateImage(b.transform, Color.white, "Icon");
            ic.sprite = Resources.Load<Sprite>("Art/Icons/" + icon);
            ic.preserveAspect = true;
            ic.raycastTarget = false;
            UIKit.Place(ic.rectTransform, new Vector2(0f, 0.5f), new Vector2(42f, 1f), new Vector2(54f, 54f));
            return text;
        }

        static void Divider(Transform row)
        {
            var le = Side(row, Vector2.zero, Vector2.zero, 92f).gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = le.minWidth = 30f;
            le.preferredHeight = 92f;
        }

        void Build(RectTransform root)
        {
            // ---- 上のバー（薩摩切子の模様の帯つき） ----
            var bar = UIKit.CreateImage(root, UIKit.Indigo, "TopBar");
            var barRt = bar.rectTransform;
            barRt.anchorMin = new Vector2(0f, 1f);
            barRt.anchorMax = new Vector2(1f, 1f);
            barRt.pivot = new Vector2(0.5f, 1f);
            barRt.sizeDelta = new Vector2(0f, 104f);
            barRt.anchoredPosition = Vector2.zero;
            var band = UIKit.CreateImage(root, Color.white, "KirikoBand").Skin("kiriko_band");
            band.raycastTarget = false;
            band.rectTransform.anchorMin = new Vector2(0f, 1f);
            band.rectTransform.anchorMax = new Vector2(1f, 1f);
            band.rectTransform.pivot = new Vector2(0.5f, 1f);
            band.rectTransform.sizeDelta = new Vector2(0f, 30f);
            band.rectTransform.anchoredPosition = new Vector2(0f, -100f);

            var mountain = UIKit.CreateImage(bar.transform, Color.white, "Sakurajima").Skin("bar_sakurajima");
            mountain.raycastTarget = false;
            UIKit.Place(mountain.rectTransform, new Vector2(1f, 0f), new Vector2(-4f, 4f), new Vector2(330f, 96f));

            var row = UIKit.CreateRect("Row", bar.transform);
            UIKit.Stretch(row, 24, 6, 300, 6);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 4f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            var gold = new Color(1f, 0.82f, 0.4f);
            date = StatCell.Create(row, 216, "season_spring", "いま", () =>
                $"<color=#ffd98a>いまの年と季節</color>\n5年目の冬が終わると、エンディング。\n残り {Mathf.Max(0, balance.totalMonths - time.CurrentMonth)}か月", gold);
            Divider(row);
            attraction = StatCell.Create(row, 250, "stat_attraction", $"魅力度（目標 {balance.goodAttraction}）", () =>
                $"<color=#ffd98a>町がどれだけ魅力的か（いちばん大事な数字）</color>\n5年で {balance.goodAttraction} をめざそう。\n上がる：空き家の再生・町づくり・行事\n下がる：空き家の倒壊・火山灰", new Color(1f, 0.55f, 0.6f));
            vacant = StatCell.Create(row, 190, "stat_vacant", "空き家", () =>
                "<color=#ffd98a>いま空き家になっている家の数</color>\n下の線は「空き家メータ」。家が傷むほどのびて、\nいっぱいになると、そこで終わり。", new Color(0.9f, 0.35f, 0.25f));
            funds = StatCell.Create(row, 210, "stat_funds", "資金", () =>
                $"<color=#ffd98a>町づくりや行事に使う、町のお金</color>\n毎月 +{(life != null ? life.MonthlyIncome : 0)}万円\n施設・仕事・移住者がふえると、\n毎月の収入もふえる。");
            newcomer = StatCell.Create(row, 160, "stat_newcomer", "移住者", () =>
                "<color=#ffd98a>町に引っこしてきた人の数</color>\n家を直すだけでは増えない。暮らしの環境が必要。\n" +
                (life != null ? $"仕事{life.Stars(Env.Work)}　買い物{life.Stars(Env.Shopping)}\n子育て{life.Stars(Env.Childcare)}　交通と医療{life.Stars(Env.Transport)}" : ""));
            exchange = StatCell.Create(row, 170, "stat_exchange", "交流度", () =>
                $"<color=#ffd98a>住民と移住者の、つながりの強さ</color>\n上がる：交流会・そうじ・地域の行事\n{balance.settleExchange}より低いと、年の終わりに移住者が\n町を出ていくことがある。", new Color(1f, 0.75f, 0.45f));
        }

        void Update()
        {
            if (time == null) return;
            var season = Seasons.Of(time.CurrentMonth);
            if (season != shownSeason)
            {
                shownSeason = season;
                date.SetIcon("season_" + season.ToString().ToLowerInvariant());
            }
            date.SetValue($"{time.CurrentMonth / 12 + 1}年目 {Seasons.Name(season)}");
            date.SetGauge((time.CurrentMonth % 3 + time.MonthProgress) / 3f);
            newcomer.gameObject.SetActive(Goals.Step >= Goals.ForMigrants);
            exchange.gameObject.SetActive(Goals.Step >= Goals.ForExchange);
            if (events == null) return;
            bool fast = time.Speed > 1f;
            speedLabel.text = fast ? "▶▶ 3倍" : "▶ はやく";
            speedBack.color = fast ? UIKit.Gold : UIKit.ButtonColor;
            UpdateMenu();
            snsLabel.text = events.SnsReady ? "広報 <color=#B70C2E>●</color>" : "広報";
        }

        public void Refresh()
        {
            vacant.SetValue($"{stats.VacantCount}軒");
            attraction.SetValue(stats.Attraction.ToString());
            newcomer.SetValue($"{stats.Newcomers}人");
            attraction.SetGauge((float)stats.Attraction / balance.goodAttraction);
            vacant.SetGauge(stats.Meter);
            if (stats.Meter >= 0.7f && !warned && events != null && !Silent)
            {
                warned = true;
                events.Warn("空き家メータが、いっぱいに近づいている！ 赤いマークの家から、いそいで相談しよう");
            }
            if (stats.Meter < 0.5f) warned = false;

            if (lastVacant >= 0 && !Silent)
            {
                vacant.ShowDelta(stats.VacantCount - lastVacant, false);
                attraction.ShowDelta(stats.Attraction - lastAttraction);
                newcomer.ShowDelta(stats.Newcomers - lastNewcomers);
            }
            lastVacant = stats.VacantCount;
            lastAttraction = stats.Attraction;
            lastNewcomers = stats.Newcomers;

        }
    }
}
