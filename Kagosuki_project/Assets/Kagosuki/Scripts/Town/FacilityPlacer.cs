using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Kagosuki
{
    /// <summary>自分で町に置ける施設。同じ施設は、1つの地区に1つまで</summary>
    public enum FacilityKind { Park, Cafe, Market, BusStop }

    public static class FacilityInfo
    {
        public static readonly FacilityKind[] All = { FacilityKind.Park, FacilityKind.Cafe, FacilityKind.Market, FacilityKind.BusStop };

        public static string Name(FacilityKind k) => k switch
        {
            FacilityKind.Park => "公園",
            FacilityKind.Cafe => "カフェ",
            FacilityKind.Market => "直売所",
            _ => "バス停",
        };

        public static string Story(FacilityKind k) => k switch
        {
            FacilityKind.Park => "すべり台と木かげのある、小さな公園。\n子どもの声が聞こえて、大人どうしも話すようになる。",
            FacilityKind.Cafe => "だれでもふらっと立ちよれるカフェ。\n町の人と、町の外から来た人が、となりの席になる。",
            FacilityKind.Market => "とれたての野菜やお茶がならぶ直売所。\n作った人の顔が見えて、買いに来る人もふえる。",
            _ => "屋根とベンチのあるバス停。\n車がなくても、出かけられる人がふえる。",
        };

        public static Sprite Art(FacilityKind k) => Resources.Load<Sprite>("Art/Buildings/fac_" + k.ToString().ToLowerInvariant());

        /// <summary>カフェは、農村・自然には置けない</summary>
        public static bool CanPlace(FacilityKind k, Area a) => k != FacilityKind.Cafe || a != Area.Farm;
        public static int Exchange(GameBalance b, FacilityKind k, Area a) => b.facilityExchange[(int)k] + b.facilityBonusExchange[(int)k * 3 + (int)a];
        public static int Attraction(GameBalance b, FacilityKind k, Area a) => b.facilityAttraction[(int)k] + b.facilityBonusAttraction[(int)k * 3 + (int)a];
        public static int Income(GameBalance b, FacilityKind k, Area a) => k == FacilityKind.Market && a == Area.Farm ? b.farmMarketIncome : 0;

        /// <summary>どの地区でも入る、基本の効果</summary>
        public static string Effect(GameBalance b, FacilityKind k) => $"魅力度 +{b.facilityAttraction[(int)k]}／交流度 +{b.facilityExchange[(int)k]}";

        /// <summary>地区の上乗せをふくめた効果</summary>
        public static string Effect(GameBalance b, FacilityKind k, Area a)
        {
            int income = Income(b, k, a);
            return $"魅力度 +{Attraction(b, k, a)}／交流度 +{Exchange(b, k, a)}" + (income > 0 ? $"／毎月の収入 +{income}万円" : "");
        }

        /// <summary>その地区だけの上乗せ</summary>
        public static string Bonus(GameBalance b, FacilityKind k, Area a)
        {
            int at = b.facilityBonusAttraction[(int)k * 3 + (int)a], ex = b.facilityBonusExchange[(int)k * 3 + (int)a], income = Income(b, k, a);
            var parts = new List<string>();
            if (at > 0) parts.Add($"魅力度 +{at}");
            if (ex > 0) parts.Add($"交流度 +{ex}");
            if (income > 0) parts.Add($"毎月の収入 +{income}万円");
            return string.Join("／", parts);
        }
    }

    /// <summary>
    /// 施設の配置。施設をえらぶ → 地区をえらぶ → 光っている場所をクリック → 費用と効果を確認して置く。
    /// 場所をえらんでいる間も時間は止まるが、地図は動かせる。
    /// </summary>
    public class FacilityPlacer : MonoBehaviour
    {
        public class Placed
        {
            public FacilityKind kind;
            public Area area;
            public int site;
        }

        public readonly List<Placed> Items = new List<Placed>();
        /// <summary>いま、置く場所をえらんでいるか</summary>
        public bool Placing { get; private set; }

        GameBalance balance;
        TimeManager time;
        StatsManager stats;
        TownManager town;
        TownLife life;
        EventPanel panel;
        TownEvents events;
        CameraController cam;
        AreaBar areaBar;

        FacilityKind kind;
        RectTransform bar;
        Text barText;
        readonly List<GameObject> marks = new List<GameObject>();

        public void Init(GameBalance b, TimeManager t, StatsManager s, TownManager tw, TownLife l, EventPanel p, TownEvents ev, CameraController c, AreaBar ab, Transform hud)
        {
            balance = b;
            time = t;
            stats = s;
            town = tw;
            life = l;
            panel = p;
            events = ev;
            cam = c;
            areaBar = ab;

            for (int i = 0; i < Sites.Count; i++) marks.Add(MakeMark(i));

            var back = UIKit.CreateImage(hud, Color.white, "PlacingBar").Skin("frame_dark");
            bar = back.rectTransform;
            UIKit.Place(bar, new Vector2(0.5f, 0f), new Vector2(0f, 114f), new Vector2(1100f, 92f));
            barText = UIKit.CreateText(bar, "", 28, UIKit.Pale, TextAnchor.MiddleLeft);
            barText.supportRichText = true;
            UIKit.Stretch(barText.rectTransform, 30, 8, 250, 8);
            var stop = UIKit.CreateButton(bar, "やめる", 30, Cancel);
            UIKit.Place((RectTransform)stop.transform, new Vector2(1f, 0.5f), new Vector2(-18f, 0f), new Vector2(210f, 66f));
            bar.gameObject.SetActive(false);
        }

        List<(Area area, Vector2 pos)> Sites => town.Map.Sites;

        public bool Has(FacilityKind k, Area a) => Items.Any(i => i.kind == k && i.area == a);
        bool Blocked(FacilityKind k, Area a) => Has(k, a) || !FacilityInfo.CanPlace(k, a);
        bool Full(FacilityKind k) => Areas.All.All(a => Blocked(k, a));
        /// <summary>置いた施設からの、毎月の収入</summary>
        public int MonthlyIncome => Items.Sum(i => FacilityInfo.Income(balance, i.kind, i.area));

        // ===== 1. 施設をえらぶ =====

        public void OpenMenu()
        {
            Sound.Play("se_click");
            var options = FacilityInfo.All.Select(k =>
            {
                int cost = balance.facilityCost[(int)k];
                bool rich = life.Funds >= cost, full = Full(k);
                var done = Areas.All.Where(a => Has(k, a)).Select(Areas.Short).ToArray();
                return new EventPanel.Option
                {
                    label = $"{FacilityInfo.Name(k)}　資金 {cost}万円",
                    note = full ? "置ける地区には、すべて置いた" : (rich ? "" : "<color=#c0392b>資金が不足しています</color>　") + FacilityInfo.Effect(balance, k) + (k == FacilityKind.Cafe ? "　市街地・入来麓だけ" : "") + (done.Length > 0 ? $"　設置ずみ：{string.Join("・", done)}" : ""),
                    icon = FacilityInfo.Art(k),
                    strip = UIKit.Gold,
                    enabled = rich && !full,
                    onClick = () => Begin(k),
                };
            }).ToList();
            panel.Show("施設配置", null,
                "町に置く施設をえらぼう。<color=#b3472a>置く地区によって、効果が上乗せされる。</color>\n" +
                $"同じ施設は、1つの地区に1つまで。　いまの資金 {life.Funds}万円", options);
        }

        // ===== 2. 場所をえらぶ =====

        void Begin(FacilityKind k)
        {
            Sound.Play("se_click");
            kind = k;
            panel.Close();
            Placing = true;
            time.Paused = true;
            bar.gameObject.SetActive(true);
            cam.ShowAll();
            for (int i = 0; i < marks.Count; i++) marks[i].SetActive(!Blocked(k, Sites[i].area) && Items.All(p => p.site != i));
        }

        void End()
        {
            Placing = false;
            bar.gameObject.SetActive(false);
            foreach (var m in marks) m.SetActive(false);
            panel.Close();
        }

        void Cancel()
        {
            Sound.Play("se_click");
            End();
        }

        void Update()
        {
            if (!Placing) return;
            string name = FacilityInfo.Name(kind);
            if (cam.IsWide) barText.text = $"<color=#FDD66D>{name}</color> を置く地区をえらぼう（地区の名前をクリック）";
            else
            {
                var a = Areas.At(cam.transform.position);
                barText.text = !FacilityInfo.CanPlace(kind, a) ? $"{Areas.Short(a)}に、{name}は置けない。下のボタンで、ほかの地区へ"
                    : Has(kind, a) ? $"{Areas.Short(a)}には、もう{name}がある。下のボタンで、ほかの地区へ"
                    : $"<color=#FDD66D>{name}</color> を置く場所をえらぼう（光っている丸をクリック）";
            }
            float s = 1f + 0.08f * Mathf.Sin(Time.unscaledTime * 5f);
            foreach (var m in marks) m.transform.localScale = Vector3.one * s;
        }

        GameObject MakeMark(int i)
        {
            var go = new GameObject("Site_" + i);
            go.transform.SetParent(town.transform, false);
            go.transform.localPosition = Sites[i].pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Resources.Load<Sprite>("Art/Decor/site");
            sr.sortingOrder = 900;
            go.AddComponent<BoxCollider2D>().size = new Vector2(1.9f, 1.7f);
            go.AddComponent<ClickTarget>().onClick = () => ClickSite(i);
            go.SetActive(false);
            return go;
        }

        /// <summary>3. 費用と効果を確かめてから置く</summary>
        public void ClickSite(int i)
        {
            if (!Placing || panel.IsOpen) return;
            var (area, pos) = Sites[i];
            if (cam.IsWide)
            {
                Sound.Play("se_click");
                cam.GoTo(Areas.Center(area), Areas.ViewSize(area));
                return;
            }
            if (Blocked(kind, area)) return;
            Sound.Play("se_click");
            int cost = balance.facilityCost[(int)kind];
            string bonus = FacilityInfo.Bonus(balance, kind, area);
            panel.Show($"{FacilityInfo.Name(kind)}を、ここに置く？", FacilityInfo.Art(kind),
                $"地区：{Areas.Name(area)}\n費用：<color=#b3472a>資金 {cost}万円</color>（いま {life.Funds}万円 → {life.Funds - cost}万円）\n効果：<color=#2f7d46>{FacilityInfo.Effect(balance, kind, area)}</color>\n<size=26>{(bonus == "" ? "この地区の上乗せはない" : $"うち、この地区の上乗せ：{bonus}")}</size>\n\n一度置くと、動かしたり、なくしたりはできない。",
                new List<EventPanel.Option>
                {
                    new EventPanel.Option { label = "配置する", strip = UIKit.Gold, note = life.Funds >= cost ? null : "資金が不足しています", enabled = life.Funds >= cost, onClick = () => Place(i) },
                    new EventPanel.Option { label = "別の場所をえらぶ", onClick = () => { Sound.Play("se_click"); panel.Close(); time.Paused = true; } },
                    new EventPanel.Option { label = "キャンセル", color = new Color(0.85f, 0.85f, 0.85f), onClick = Cancel },
                }, null);
        }

        void Place(int i)
        {
            int cost = balance.facilityCost[(int)kind];
            var at = Sites[i].area;
            if (life.Funds < cost || Blocked(kind, at)) return;
            End();
            ChangeLog changes = null;
            events.Change($"{Areas.Short(at)}に、{FacilityInfo.Name(kind)}ができた！",
                () => $"{FacilityInfo.Story(kind)}\n{changes.Text()}" + (FacilityInfo.Income(balance, kind, at) > 0 ? $"／毎月の収入 +{FacilityInfo.Income(balance, kind, at)}万円" : ""),
                Resources.Load<Sprite>("Art/Decor/site"), FacilityInfo.Art(kind), Sites[i].pos, () =>
                {
                    changes = new ChangeLog(stats, life);
                    life.AddFunds(-cost);
                    life.AddExchange(FacilityInfo.Exchange(balance, kind, at));
                    stats.AddAttraction(FacilityInfo.Attraction(balance, kind, at));
                    Build(kind, i);
                });
        }

        /// <summary>地図に施設の絵を出す（つづきから始めたときも、これを使う）</summary>
        public void Build(FacilityKind k, int site)
        {
            var (area, pos) = Sites[site];
            var item = new Placed { kind = k, area = area, site = site };
            Items.Add(item);
            var go = new GameObject("Facility_" + k);
            go.transform.SetParent(town.transform, false);
            go.transform.localPosition = pos + new Vector2(0f, 0.25f);
            go.transform.localScale = Vector3.one * 2.4f;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = FacilityInfo.Art(k);
            sr.sortingOrder = -Mathf.RoundToInt(go.transform.position.y * 10f);
            go.AddComponent<BoxCollider2D>().size = Vector2.one * 0.95f;
            go.AddComponent<ClickTarget>().onClick = () => ShowInfo(item, pos);
            areaBar.AddName(FacilityInfo.Name(k), pos + new Vector2(0f, -1.15f));
        }

        void ShowInfo(Placed item, Vector2 pos)
        {
            if (time.Paused || time.Finished || town.ZoomInFirst(pos)) return;
            Sound.Play("se_click");
            panel.Show(FacilityInfo.Name(item.kind), FacilityInfo.Art(item.kind),
                $"配置した地区：{Areas.Name(item.area)}\n効果：<color=#2f7d46>{FacilityInfo.Effect(balance, item.kind, item.area)}</color>\n\n{FacilityInfo.Story(item.kind)}", null);
        }
    }

    /// <summary>地図の上の物をクリックできるようにする（ドラッグのあとの指離しは数えない）</summary>
    public class ClickTarget : MonoBehaviour, IPointerClickHandler
    {
        public System.Action onClick;

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left || CameraController.SuppressClick) return;
            onClick();
        }
    }

    /// <summary>はじめの数値を覚えておき、あとで、変わった数字だけを「前 → 後」の形で文にする</summary>
    public class ChangeLog
    {
        readonly StatsManager stats;
        readonly TownLife life;
        readonly int funds, exchange, attraction, vacant, newcomers;

        public ChangeLog(StatsManager s, TownLife l)
        {
            stats = s;
            life = l;
            funds = l.Funds;
            exchange = l.Exchange;
            attraction = s.Attraction;
            vacant = s.VacantCount;
            newcomers = s.Newcomers;
        }

        public string Text()
        {
            var parts = new List<string>();
            void Part(string name, int from, int to, string unit, bool upIsGood = true)
            {
                if (to != from) parts.Add($"<color={(to > from == upIsGood ? "#2f7d46" : "#c0392b")}>{name} {from} → {to}{unit}</color>");
            }
            Part("魅力度", attraction, stats.Attraction, "");
            Part("空き家", vacant, stats.VacantCount, "軒", false);
            Part("移住者", newcomers, stats.Newcomers, "人");
            if (Goals.Step >= Goals.ForExchange) Part("交流度", exchange, life.Exchange, "");
            Part("資金", funds, life.Funds, "万円");
            return string.Join("　", parts);
        }
    }
}
