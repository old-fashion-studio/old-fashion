using UnityEngine;
using UnityEngine.UI;

namespace Kagosuki
{
    /// <summary>上部の数値表示と、右側の空き家メータ</summary>
    public class HUD : MonoBehaviour
    {
        TimeManager time;
        StatsManager stats;

        Text monthText, vacantText, attractionText, achievementText, newcomerText, subsidyText, stageText, pausedText;
        RectTransform monthFill;
        RectTransform meterFill;
        Image meterFillImage;

        public static HUD Create(Transform canvas, TimeManager time, StatsManager stats)
        {
            var root = UIKit.CreateRect("HUD", canvas);
            UIKit.Stretch(root);
            var hud = root.gameObject.AddComponent<HUD>();
            hud.time = time;
            hud.stats = stats;
            hud.Build(root);
            stats.OnChanged += hud.Refresh;
            return hud;
        }

        void Build(RectTransform root)
        {
            // ---- 上のバー ----
            var bar = UIKit.CreateImage(root, new Color(0.16f, 0.13f, 0.12f, 0.88f), "TopBar");
            var barRt = bar.rectTransform;
            barRt.anchorMin = new Vector2(0f, 1f);
            barRt.anchorMax = new Vector2(1f, 1f);
            barRt.pivot = new Vector2(0.5f, 1f);
            barRt.sizeDelta = new Vector2(0f, 96f);
            barRt.anchoredPosition = Vector2.zero;

            var row = UIKit.CreateRect("Row", bar.transform);
            UIKit.Stretch(row, 32, 14, 32, 10);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 32f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childForceExpandWidth = false;

            monthText = Stat(row, 260);
            vacantText = Stat(row, 200);
            attractionText = Stat(row, 230);
            achievementText = Stat(row, 210);
            newcomerText = Stat(row, 210);
            subsidyText = Stat(row, 180);
            stageText = Stat(row, 340);
            stageText.color = new Color(1f, 0.85f, 0.45f);

            // 月の進み具合（バーの下の細い線）
            var monthBg = UIKit.CreateImage(bar.transform, new Color(1f, 1f, 1f, 0.15f), "MonthProgress");
            monthBg.rectTransform.anchorMin = new Vector2(0f, 0f);
            monthBg.rectTransform.anchorMax = new Vector2(1f, 0f);
            monthBg.rectTransform.pivot = new Vector2(0.5f, 0f);
            monthBg.rectTransform.sizeDelta = new Vector2(0f, 6f);
            var mf = UIKit.CreateImage(monthBg.transform, new Color(1f, 0.85f, 0.45f), "Fill");
            monthFill = mf.rectTransform;
            monthFill.anchorMin = Vector2.zero;
            monthFill.anchorMax = new Vector2(0f, 1f);
            monthFill.offsetMin = Vector2.zero;
            monthFill.offsetMax = Vector2.zero;

            // ---- 右の空き家メータ ----
            var meterLabel = UIKit.CreateText(root, "空き家\nメータ", 26, UIKit.Ink, TextAnchor.MiddleCenter, "MeterLabel");
            UIKit.Place(meterLabel.rectTransform, new Vector2(1f, 0.5f), new Vector2(-40f, 360f), new Vector2(140f, 80f));
            var meterBg = UIKit.CreateImage(root, new Color(0.16f, 0.13f, 0.12f, 0.85f), "MeterBg");
            UIKit.Place(meterBg.rectTransform, new Vector2(1f, 0.5f), new Vector2(-75f, -30f), new Vector2(70f, 620f));
            meterFillImage = UIKit.CreateImage(meterBg.transform, Color.green, "MeterFill");
            meterFill = meterFillImage.rectTransform;
            meterFill.anchorMin = Vector2.zero;
            meterFill.anchorMax = new Vector2(1f, 0f);
            meterFill.offsetMin = new Vector2(6f, 6f);
            meterFill.offsetMax = new Vector2(-6f, -6f);

            // ---- 相談中の表示 ----
            pausedText = UIKit.CreateText(root, "相談中：時間は止まっています", 30, Color.white, TextAnchor.MiddleCenter, "Paused");
            UIKit.Place(pausedText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(700f, 50f));

            // ---- マークの色の説明 ----
            var legend = UIKit.CreateText(root,
                "マークの色\n<color=#d9a400>●</color> 相談できる\n<color=#5c84d6>●</color> 持ち主がわからない\n<color=#d9453a>●</color> 傷みがひどい\n<color=#808080>●</color> 手続き待ち",
                24, UIKit.Ink, TextAnchor.LowerLeft, "Legend");
            legend.supportRichText = true;
            UIKit.Place(legend.rectTransform, new Vector2(1f, 0f), new Vector2(-180f, 24f), new Vector2(330f, 170f));
        }

        Text Stat(RectTransform parent, float width)
        {
            var t = UIKit.CreateText(parent, "", 30, Color.white);
            var le = t.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = width;
            return t;
        }

        void Update()
        {
            if (time == null) return;
            monthText.text = Texts.MonthLabel(time.CurrentMonth);
            monthFill.anchorMax = new Vector2(time.MonthProgress, 1f);
            pausedText.gameObject.SetActive(time.Paused);
        }

        public void Refresh()
        {
            vacantText.text = $"空き家 {stats.VacantCount}軒";
            attractionText.text = $"魅力度 {stats.Attraction}";
            achievementText.text = $"達成度 {stats.Achievement}%";
            newcomerText.text = $"移住者 {stats.Newcomers}人";
            subsidyText.text = $"補助金 {stats.Subsidies}";
            stageText.text = $"町：{Texts.StageName(stats.Stage)}";

            meterFill.anchorMax = new Vector2(1f, stats.Meter);
            meterFillImage.color = Color.Lerp(new Color(0.4f, 0.75f, 0.35f), new Color(0.85f, 0.2f, 0.15f), stats.Meter);
        }
    }
}
