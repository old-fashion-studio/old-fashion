using UnityEngine;
using UnityEngine.UI;

namespace Kagosuki
{
    /// <summary>上部の数値（絵・名前・値・説明つき）、左のメニュー、右側の空き家メータ</summary>
    public class HUD : MonoBehaviour
    {
        GameBalance balance;
        TimeManager time;
        StatsManager stats;
        AshManager ash;
        TownEvents events;

        StatCell date, vacant, attraction, achievement, newcomer, exchange, funds, subsidy, ashCell, stage;
        TownLife life;
        int lastExchange, lastFunds;
        Text pausedText, snsLabel, soundLabel;
        Image soundIcon;
        RectTransform meterFill;
        Image meterFillImage;
        int lastVacant = -1, lastAttraction, lastAchievement, lastNewcomers, lastSubsidies;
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

        public void SetAsh(AshManager a) => ash = a;

        public void SetLife(TownLife l)
        {
            life = l;
            lastExchange = l.Exchange;
            lastFunds = l.Funds;
            l.OnChanged += RefreshLife;
            RefreshLife();
        }

        void RefreshLife()
        {
            exchange.SetValue(life.Exchange.ToString());
            exchange.SetGauge(life.Exchange / 100f);
            funds.SetValue($"{life.Funds}万円");
            exchange.ShowDelta(life.Exchange - lastExchange);
            funds.ShowDelta(life.Funds - lastFunds);
            lastExchange = life.Exchange;
            lastFunds = life.Funds;
        }

        /// <summary>左のメニュー（タスク一覧・特産品・広報・音）と、右上の「？」を作る</summary>
        public void SetEvents(TownEvents e)
        {
            events = e;
            var menu = (RectTransform)transform;
            MenuButton(menu, 0, "タスク一覧", "stat_achievement", () => { if (CanOpen) events.OpenTaskList(); });
            MenuButton(menu, 1, "町づくり", "menu_town", () => { if (CanOpen) events.OpenTownPlan(); });
            MenuButton(menu, 2, "特産品", "menu_product", () => { if (CanOpen) events.OpenProducts(); });
            snsLabel = MenuButton(menu, 3, "広報", "menu_sns", () => { if (CanOpen) events.OpenSns(); });
            soundLabel = MenuButton(menu, 4, "音 ON", "menu_sound_on", () =>
            {
                Sound.ToggleMute();
                ShowSound();
            });
            soundIcon = soundLabel.transform.parent.Find("Icon").GetComponent<Image>();
            ShowSound();

            var help = UIKit.CreateButton(menu, "？", 40, () => { if (CanOpen) events.OpenHelp(); });
            UIKit.Place((RectTransform)help.transform, new Vector2(1f, 1f), new Vector2(-16f, -18f), new Vector2(70f, 70f));
            help.GetComponentInChildren<Text>().horizontalOverflow = HorizontalWrapMode.Overflow;
        }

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
            UIKit.Place((RectTransform)b.transform, new Vector2(0f, 1f), new Vector2(20f, -146f - index * 86f), new Vector2(262f, 78f));
            Side(b.transform, new Vector2(0f, 0.5f), new Vector2(8f, 0f), 62f);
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
            UIKit.Stretch(row, 14, 6, 92, 6);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 4f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            var gold = new Color(1f, 0.82f, 0.4f);
            // 「時間｜人｜お金｜町の状態」の4組に分け、切子もようで区切る
            date = StatCell.Create(row, 196, "season_spring", "いま", () =>
                $"<color=#ffd98a>いまの年と季節</color>\n5年目の冬が終わると、エンディング。\n残り {Mathf.Max(0, balance.totalMonths - time.CurrentMonth)}か月", gold);
            Divider(row);
            vacant = StatCell.Create(row, 136, "stat_vacant", "空き家", () =>
                "<color=#ffd98a>いま空き家になっている家の数</color>\n傷んだ家ほど、右の空き家メータが上がる。\nマークをクリックして、相談に乗ろう。");
            newcomer = StatCell.Create(row, 136, "stat_newcomer", "移住者", () =>
                "<color=#ffd98a>町に引っこしてきた人の数</color>\n家を直すだけでは増えない。暮らしの環境が必要。\n" +
                (life != null ? $"仕事{life.Stars(Env.Work)}　買い物{life.Stars(Env.Shopping)}\n子育て{life.Stars(Env.Childcare)}　交通と医療{life.Stars(Env.Transport)}" : ""));
            exchange = StatCell.Create(row, 142, "stat_exchange", "交流度", () =>
                $"<color=#ffd98a>住民と移住者の、つながりの強さ</color>\n上がる：交流会・そうじ・地域の行事\n{balance.settleExchange}より低いと、年の終わりに移住者が\n町を出ていくことがある。", new Color(1f, 0.75f, 0.45f));
            Divider(row);
            funds = StatCell.Create(row, 186, "stat_funds", "資金", () =>
                $"<color=#ffd98a>行事や町づくりに使う、町のお金</color>\n毎月 +{(life != null ? life.MonthlyIncome : 0)}万円\n再生した施設・仕事・移住者がふえると、\n毎月の収入もふえる。");
            subsidy = StatCell.Create(row, 136, "stat_subsidy", "補助金", () =>
                "<color=#ffd98a>持ち主に紹介できる補助金の枠</color>\n費用の心配や、石綿のある家の解体に必要。\n市役所で申請すると増える。");
            Divider(row);
            attraction = StatCell.Create(row, 162, "stat_attraction", "魅力度", () =>
                "<color=#ffd98a>町にどれだけ行きたいと思われるか</color>\n上がる：空き家の再生・特産品・SNS・クイズ\n下がる：火山灰・治安の悪化・倒壊\n" +
                (stats.Stage < balance.stageThresholds.Length ? $"次の段階まで あと {balance.stageThresholds[stats.Stage] - stats.Attraction}" : "町はいちばん上の段階！"),
                new Color(1f, 0.55f, 0.6f));
            achievement = StatCell.Create(row, 142, "stat_achievement", "達成度", () =>
                $"<color=#ffd98a>解決したタスクの割合</color>\nいま {stats.CompletedTasks}件（{balance.targetTasks}件で100%）\n◎エンドには、達成度{balance.goodAchievement}%と\n魅力度{balance.goodAttraction}、交流度{balance.goodExchange}が必要。",
                new Color(0.55f, 0.9f, 0.5f));
            ashCell = StatCell.Create(row, 152, "stat_ash", "火山灰", () =>
                $"<color=#ffd98a>今月ふった桜島の灰の量</color>\nふると洗濯物が干せず、魅力度が下がる。\n" +
                (ash != null && ash.Cleaning ? $"灰のそうじ中：被害が半分（あと{ash.CleanUntilMonth - time.CurrentMonth}か月）" : "市役所で、灰のそうじを頼める。"));
            stage = StatCell.Create(row, 304, "stat_stage", "町のようす", () =>
                "<color=#ffd98a>町の段階（ぜんぶで4段階）</color>\nさびれた町 → 人が戻りはじめた町\n→ にぎわう町 → 活気ある町\n魅力度が上がると、次の段階へ進む。");

            // ---- 右の空き家メータ ----
            var meterPanel = UIKit.CreateImage(root, Color.white, "MeterPanel").Skin("frame_dark");
            UIKit.Place(meterPanel.rectTransform, new Vector2(1f, 0.5f), new Vector2(-20f, 38f), new Vector2(136f, 596f));
            var meterLabel = UIKit.CreateText(meterPanel.transform, "空き家\nメータ", 28, UIKit.Pale, TextAnchor.MiddleCenter, "MeterLabel");
            UIKit.Place(meterLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(130f, 84f));
            Side(meterPanel.transform, new Vector2(0f, 0f), new Vector2(12f, 14f), 476f);
            Side(meterPanel.transform, new Vector2(1f, 0f), new Vector2(-12f, 14f), 476f);
            var meterBg = UIKit.CreateImage(meterPanel.transform, new Color(0f, 0f, 0f, 0.45f), "MeterBg");
            UIKit.Place(meterBg.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(52f, 476f));
            meterFillImage = UIKit.CreateImage(meterBg.transform, Color.green, "MeterFill");
            meterFill = meterFillImage.rectTransform;
            meterFill.anchorMin = Vector2.zero;
            meterFill.anchorMax = new Vector2(1f, 0f);

            // ---- 相談中の表示 ----
            pausedText = UIKit.CreateText(root, "イベント中：時間は止まっています", 30, Color.white, TextAnchor.MiddleCenter, "Paused").WithOutline(UIKit.Ink, 3f);
            UIKit.Place(pausedText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -132f), new Vector2(700f, 50f));

            // ---- マークの色の説明 ----
            var legendBg = UIKit.CreateImage(root, Color.white, "LegendBg").Skin("frame_dark");
            legendBg.raycastTarget = false;
            UIKit.Place(legendBg.rectTransform, new Vector2(1f, 0f), new Vector2(-20f, 20f), new Vector2(384f, 246f));
            var legend = UIKit.CreateText(legendBg.transform,
                "マークの色\n<color=#FDD66D>●</color> 相談できる\n<color=#7AB4F1>●</color> 持ち主がわからない\n<color=#F98C91>●</color> 傷みがひどい\n<color=#A1AAB3>●</color> 返事・手続き待ち",
                26, UIKit.Pale, TextAnchor.MiddleLeft, "Legend");
            UIKit.Stretch(legend.rectTransform, 54, 14, 10, 10);
            Side(legendBg.transform, new Vector2(0f, 0.5f), new Vector2(12f, 0f), 220f);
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
            if (ash != null) ashCell.SetValue(AshManager.LevelName(ash.Level));
            pausedText.gameObject.SetActive(time.Paused);
            if (events != null) snsLabel.text = events.SnsReady ? "広報 <color=#B70C2E>●</color>" : "広報";
        }

        public void Refresh()
        {
            vacant.SetValue($"{stats.VacantCount}軒");
            attraction.SetValue(stats.Attraction.ToString());
            achievement.SetValue($"{stats.Achievement}%");
            newcomer.SetValue($"{stats.Newcomers}人");
            subsidy.SetValue($"{stats.Subsidies}枠");
            stage.SetValue(Texts.StageName(stats.Stage));

            var th = balance.stageThresholds;
            float from = stats.Stage == 0 ? 0f : th[stats.Stage - 1];
            attraction.SetGauge(stats.Stage >= th.Length ? 1f : (stats.Attraction - from) / (th[stats.Stage] - from));
            achievement.SetGauge(stats.Achievement / 100f);

            if (lastVacant >= 0)
            {
                vacant.ShowDelta(stats.VacantCount - lastVacant, false);
                attraction.ShowDelta(stats.Attraction - lastAttraction);
                achievement.ShowDelta(stats.Achievement - lastAchievement);
                newcomer.ShowDelta(stats.Newcomers - lastNewcomers);
                subsidy.ShowDelta(stats.Subsidies - lastSubsidies);
            }
            lastVacant = stats.VacantCount;
            lastAttraction = stats.Attraction;
            lastAchievement = stats.Achievement;
            lastNewcomers = stats.Newcomers;
            lastSubsidies = stats.Subsidies;

            meterFill.anchorMax = new Vector2(1f, stats.Meter);
            meterFill.offsetMin = new Vector2(4f, 4f);
            meterFill.offsetMax = new Vector2(-4f, stats.Meter > 0.03f ? -4f : 4f);
            meterFillImage.color = Color.Lerp(new Color(0.4f, 0.75f, 0.35f), new Color(0.85f, 0.2f, 0.15f), stats.Meter);
        }
    }
}
