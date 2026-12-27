using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Kagosuki
{
    /// <summary>
    /// 町全体。建物を並べ、月ごとに空き家の増加・傷み・手続き待ちを処理し、
    /// 相談の結果を数値に反映する。
    /// </summary>
    public class TownManager : MonoBehaviour
    {
        public IReadOnlyList<Building> Buildings => buildings;

        readonly List<Building> buildings = new List<Building>();
        GameBalance balance;
        TimeManager time;
        StatsManager stats;
        ConsultationPanel panel;
        Toast toast;

        public IReadOnlyList<Spot> Spots => spots;
        readonly List<Spot> spots = new List<Spot>();
        Building grandma;
        TownEvents events;
        Townsfolk folk;
        CameraController cameraController;

        public Building Grandma => grandma;

        TownLife life;
        public void SetLife(TownLife l) => life = l;
        public TownMap Map => map;
        public void SetEvents(TownEvents e) => events = e;
        public void SetCamera(CameraController c) => cameraController = c;
        public void FocusOn(Vector2 p) { if (cameraController != null) cameraController.Focus(p); }

        public const float Spacing = 1.75f;
        public const string FamilyTalk = "家族の話し合い";

        QuizPanel quiz;
        EventQueue queue;
        EventPanel eventPanel;

        public void SetQuiz(QuizPanel q, EventQueue eq, EventPanel ep)
        {
            quiz = q;
            queue = eq;
            eventPanel = ep;
        }

        // ===== 洗濯物 =====

        readonly List<(Building house, SpriteRenderer pole)> laundry = new List<(Building, SpriteRenderer)>();
        Sprite laundryOn, laundryOff;

        void SetupLaundry()
        {
            laundryOn = Resources.Load<Sprite>("Art/Decor/laundry");
            laundryOff = Resources.Load<Sprite>("Art/Decor/laundry_empty");
            if (laundryOn == null || laundryOff == null) return;
            for (int i = 0; i < buildings.Count; i += 2)
            {
                var sr = new GameObject("Laundry").AddComponent<SpriteRenderer>();
                sr.transform.SetParent(transform, false);
                sr.transform.position = buildings[i].transform.position + new Vector3(0.75f, -0.75f, 0f);
                sr.sortingOrder = -Mathf.RoundToInt(sr.transform.position.y * 10f) + 3;
                laundry.Add((buildings[i], sr));
            }
            SetLaundry(true);
        }

        /// <summary>人が住む家の物干しざお。灰がふっている間は、洗濯物をしまう</summary>
        public void SetLaundry(bool dry)
        {
            foreach (var (house, pole) in laundry)
            {
                pole.enabled = house.State == BuildingState.Occupied || house.State == BuildingState.Renovated || house.State == BuildingState.Matched;
                pole.sprite = dry ? laundryOn : laundryOff;
            }
        }

        public void Init(GameBalance b, TimeManager t, StatsManager s, ConsultationPanel p, Toast tst)
        {
            balance = b;
            time = t;
            stats = s;
            panel = p;
            toast = tst;

            BuildGrid();
            foreach (var g in buildings.GroupBy(b => b.Area))
            {
                int n = 1;
                foreach (var b2 in g) b2.Label = $"{Areas.Prefix(g.Key)}{n++}番地";
            }
            SetupGrandma();
            SeedInitialVacancies();
            SetupLaundry();
            RecalcMeter();

            time.OnMonthPassed += HandleMonth;
        }

        // 地面の絵（town_ground.png, 400×224px）の区画の中心（ピクセル）。測った値
        static readonly float[] BlockCentersX = { 57f, 150f, 246f, 340f };
        static readonly float[] BlockCentersY = { 56f, 150f }; // 画像の上から
        const float GroundPPU = 20f;

        /// <summary>広いマップ（スクロール用）を作ったときの範囲。作れなかったら null</summary>
        public Rect? MapBounds { get; private set; }
        /// <summary>はじめにカメラを向ける場所（大通りのあたり）</summary>
        public Vector2 StartView { get; private set; }

        TownMap map;

        void BuildGrid()
        {
            map = new TownMap();
            if (map.Build(transform))
            {
                StartView = TownMap.StartView;
                foreach (var (kind, pos) in TownMap.SpotPlaces)
                {
                    var go = new GameObject("Spot_" + kind);
                    go.transform.SetParent(transform, false);
                    go.transform.localPosition = new Vector3(pos.x, pos.y + 0.25f, 0f);
                    // 市役所と会社の絵は余白が多いので、少し大きくする
                    go.transform.localScale = Vector3.one * (kind == SpotKind.Shop ? 2.4f : 3.2f);
                    var spot = go.AddComponent<Spot>();
                    spot.Init(kind, OnSpotClicked);
                    spots.Add(spot);
                    PlaceNames.Add((Spot.Label(kind), pos + new Vector2(0f, -1.15f)));
                }
                PlaceNames.Add(("商店街", new Vector2(28.2f, 33.75f)));
                foreach (var (kind, pos) in TownMap.LandmarkPlaces)
                {
                    var go = new GameObject("Landmark_" + kind);
                    go.transform.SetParent(transform, false);
                    go.transform.localPosition = new Vector3(pos.x, pos.y + 0.25f, 0f);
                    go.transform.localScale = Vector3.one * (kind == LandmarkKind.Station ? 3f : 2.6f);
                    go.AddComponent<Landmark>().Init(kind, OnLandmarkClicked);
                    PlaceNames.Add((Landmark.Label(kind), pos + new Vector2(0f, kind == LandmarkKind.Station ? -1.6f : -1.3f)));
                }
                // 家の絵は 64px。マップは 32px = 1マス。絵のまわりに余白があるので、少し大きめ（2.4マス）にして町を密に見せる
                foreach (var lot in map.Lots)
                {
                    var go = new GameObject($"Building_{buildings.Count}");
                    go.transform.SetParent(transform, false);
                    go.transform.localPosition = new Vector3(lot.x, lot.y + 0.25f, 0f);
                    go.transform.localScale = Vector3.one * 2.4f;
                    var bld = go.AddComponent<Building>();
                    bld.Init(this);
                    buildings.Add(bld);
                }
                MapBounds = map.Bounds;
                folk = new GameObject("Townsfolk").AddComponent<Townsfolk>();
                folk.transform.SetParent(transform, false);
                folk.Init(map);
                map.SetSeason(Season.Spring);
                return;
            }
            map = null;

            var ground = Resources.Load<Sprite>("Art/Backgrounds/town_ground");
            if (ground != null)
            {
                BuildOnGround(ground);
                return;
            }

            // 地面の絵がないときは、これまでどおり格子状に並べる
            float ox = -(balance.gridWidth - 1) * Spacing / 2f;
            float oy = -(balance.gridHeight - 1) * Spacing / 2f - 0.4f;
            for (int y = 0; y < balance.gridHeight; y++)
            {
                for (int x = 0; x < balance.gridWidth; x++)
                {
                    var go = new GameObject($"Building_{x}_{y}");
                    go.transform.SetParent(transform, false);
                    go.transform.localPosition = new Vector3(ox + x * Spacing, oy + y * Spacing, 0f);
                    go.transform.localScale = Vector3.one * 1.6f;
                    var bld = go.AddComponent<Building>();
                    bld.Init(this);
                    buildings.Add(bld);
                }
            }
        }

        /// <summary>地面の絵を敷き、各区画に 2×2 軒ずつ建物を置く（4×2区画 = 32軒）</summary>
        void BuildOnGround(Sprite ground)
        {
            // 上のバーと右の空き家メータに建物が隠れないよう、町全体を少し左下にずらす
            transform.position = new Vector3(-0.6f, -0.45f, 0f);

            var bg = new GameObject("Ground").AddComponent<SpriteRenderer>();
            bg.transform.SetParent(transform, false);
            bg.sprite = ground;
            bg.sortingOrder = -10000;

            float w = ground.texture.width, h = ground.texture.height;
            const float offX = 0.8f, offY = 0.72f, scale = 1.4f;

            foreach (var py in BlockCentersY)
            foreach (var px in BlockCentersX)
            {
                var center = new Vector2((px - w / 2f) / GroundPPU, (h / 2f - py) / GroundPPU);
                for (int j = 1; j >= -1; j -= 2)   // 奥の列から先に
                for (int i = -1; i <= 1; i += 2)
                {
                    var go = new GameObject($"Building_{buildings.Count}");
                    go.transform.SetParent(transform, false);
                    go.transform.localPosition = new Vector3(center.x + i * offX, center.y + j * offY + 0.2f, 0f);
                    go.transform.localScale = Vector3.one * scale;
                    var bld = go.AddComponent<Building>();
                    bld.Init(this);
                    buildings.Add(bld);
                }
            }
        }

        /// <summary>町の段階が上がるほど、地面を明るく色づかせる（さびれた町は少しくすんで見える）</summary>
        public void SetStageTint(int stage)
        {
            if (map == null || map.GroundRenderer == null) return;
            Color[] tints =
            {
                new Color(0.80f, 0.80f, 0.76f),
                new Color(0.88f, 0.90f, 0.86f),
                new Color(0.95f, 0.97f, 0.94f),
                Color.white,
            };
            map.GroundRenderer.color = tints[Mathf.Clamp(stage, 0, tints.Length - 1)];
            map.SetStage(transform, stage);
        }

        /// <summary>歩く住民の数を、町の段階と移住者の数に合わせる</summary>
        public void UpdatePopulation()
        {
            if (folk != null) folk.SetPopulation(stats.Stage, stats.Newcomers);
        }

        /// <summary>はじめの場所にいちばん近い家を、相続した祖母の家にする</summary>
        void SetupGrandma()
        {
            grandma = buildings.OrderBy(b => ((Vector2)b.transform.position - StartView).sqrMagnitude).First();
            grandma.IsGrandma = true;
            grandma.Label = "祖母の家";
            grandma.MakeVacant(new OwnerData { name = "私", known = true, buildingAge = 52 }, 0);
        }

        /// <summary>祖母の家をリフォームして、最初の明かりを灯す</summary>
        public void LightGrandmaHouse()
        {
            if (grandma.State == BuildingState.Renovated) return;
            grandma.SetState(BuildingState.Renovated);
            grandma.SetInhabited(true);
            stats.CompleteTask();
            stats.AddAttraction(balance.attractionGrandma);
            RecalcMeter();
        }

        /// <summary>祖母の家：自分の家なので、すぐに決められる</summary>
        void GrandmaHouse()
        {
            Sound.Play("se_click");
            eventPanel.Show("相続した、祖母の家", BuildingArt.Vacant,
                "子どもの頃によく過ごした家。いまは、窓が暗い。\n\n名義を祖母から私に変えて（相続登記）、\nリフォームすれば、また住める。",
                new List<EventPanel.Option>
                {
                    new EventPanel.Option
                    {
                        label = "登記をして、リフォームする", strip = UIKit.Gold,
                        onClick = () =>
                        {
                            eventPanel.Close();
                            ChangeLog changes = null;
                            show.Play("祖母の家に、明かりがともった！", () => $"町に、あたたかい窓が1つもどった。\n{changes.Text()}", grandma.CurrentSprite, BuildingArt.Renovated,
                                grandma.transform.position, () =>
                                {
                                    changes = new ChangeLog(stats, life);
                                    LightGrandmaHouse();
                                });
                        },
                    },
                }, null);
        }

        void OnSpotClicked(Spot s)
        {
            if (time.Paused || time.Finished || ZoomInFirst(s.transform.position)) return;
            events.Open(s.Kind);
        }

        void OnLandmarkClicked(Landmark l)
        {
            if (time.Paused || time.Finished || ZoomInFirst(l.transform.position)) return;
            events.OpenLandmark(l.Kind);
        }

        /// <summary>地図の上に出す、施設の名前と場所</summary>
        public readonly List<(string label, Vector2 pos)> PlaceNames = new List<(string, Vector2)>();

        public int VacantIn(Area a) => buildings.Count(b => b.State == BuildingState.Vacant && b.Area == a);

        /// <summary>町の全体を見ているときは、クリックした地区へ近づく。近づいたら true</summary>
        public bool ZoomInFirst(Vector2 p)
        {
            if (cameraController == null || !cameraController.IsWide || time.Paused) return false;
            Sound.Play("se_click");
            var a = Areas.At(p);
            cameraController.GoTo(Areas.Center(a), Areas.ViewSize(a));
            return true;
        }

        void SeedInitialVacancies()
        {
            // どの地区にも、はじめから1軒は空き家があるようにする
            var order = buildings.Where(b => !b.IsGrandma).OrderBy(_ => Random.value).ToList();
            var first = order.GroupBy(b => b.Area).Select(g => g.First()).ToList();
            var picks = first.Concat(order.Except(first)).Take(balance.initialVacant).OrderBy(_ => Random.value).ToList();
            for (int i = 0; i < picks.Count; i++)
            {
                bool known = i >= balance.initialUnknownOwner;
                picks[i].MakeVacant(OwnerFactory.Create(balance, known), 0);
                // 最初からある空き家は、少し傷んだ状態から始める
                int dmg = Random.Range(0, 2);
                for (int d = 0; d < dmg; d++) picks[i].AddDamage();
            }
        }

        void HandleMonth(int month)
        {
            // 0. 季節が変わる
            if (month % 3 == 0)
            {
                var season = Seasons.Of(month);
                if (map != null) map.SetSeason(season);
            }

            // 1. 新しい空き家が増える
            // 空き家が3軒以下になったら、少し早く増やして、することがなくならないようにする
            int interval = stats.VacantCount <= 3 ? Mathf.Max(1, balance.monthsPerNewVacancy - 1) : balance.monthsPerNewVacancy;
            if (Goals.Step >= Goals.ForPlan && balance.monthsPerNewVacancy > 0 && month % interval == 0)
            {
                var candidates = buildings.Where(b => b.State == BuildingState.Occupied && !b.IsGrandma).ToList();
                if (candidates.Count > 0)
                {
                    var b = candidates[Random.Range(0, candidates.Count)];
                    bool known = Goals.Step < Goals.ForResearch || Random.value >= balance.unknownOwnerChance;
                    b.MakeVacant(OwnerFactory.Create(balance, known), month);
                    toast.Show("住民が町を出て、新しい空き家ができた");
                }
            }

            // 2. 空き家が傷む → 治安悪化・倒壊
            foreach (var b in buildings.Where(b => b.State == BuildingState.Vacant && !b.Collapsed))
            {
                int age = month - b.VacantSinceMonth;
                if (age <= 0 || balance.monthsPerDamage <= 0 || age % balance.monthsPerDamage != 0) continue;

                int dmg = b.AddDamage();
                if (dmg == 2)
                {
                    if (!QuizOk(month)) SecurityLoss(b);
                    else
                    {
                        LastQuizMonth = month;
                        var house = b;
                        queue.Add(() => SecurityQuiz(house));
                    }
                }
                else if (dmg >= 3)
                {
                    var house = b;
                    queue.Add(() => ShowCollapse(house));
                }
            }

            // 3. 手続き待ちが終わる
            foreach (var b in buildings.Where(b => b.IsWaiting && month >= b.WaitUntilMonth))
            {
                if (!b.Owner.known)
                {
                    b.Owner.known = true;
                    stats.CompleteTask();
                    toast.Show($"{b.Label}の所有者がわかった！ 持ち主は{b.Owner.name}", Toast.Good);
                }
                else if (b.WaitingReason == Survey.AsbestosWait)
                {
                    b.Owner.asbestosChecked = true;
                    toast.Show(b.Owner.asbestos ? $"{b.Label}の調査が終わった。石綿が見つかった。解体するなら補助金が必要だ"
                        : $"{b.Label}の調査が終わった。石綿はなかった！", b.Owner.asbestos ? Toast.Bad : Toast.Good);
                }
                else if (b.WaitingReason != FamilyTalk)
                {
                    toast.Show($"{b.Owner.name}が、もう一度話を聞いてくれるそうだ（{b.Label}）");
                }
                else if (!b.Owner.familyAgreed)
                {
                    b.Owner.familyAgreed = true;
                    b.Owner.trust += 10;
                    if (b.Owner.trueConcern == Concern.Inheritance)
                    {
                        toast.Show($"{b.Owner.name}の家族の話し合いがまとまった！", Toast.Good);
                    }
                    else
                    {
                        // 相続の悩みは口実で、本音は別にあった
                        b.Owner.revealed = true;
                        toast.Show($"話し合いで{b.Owner.name}の本音がわかった：{Texts.ConcernLabel(b.Owner.trueConcern)}", Toast.Good);
                    }
                }
                b.EndWaiting();
            }

            // 4. 補助金の枠が増える
            if (balance.monthsPerSubsidy > 0 && month % balance.monthsPerSubsidy == 0)
            {
                stats.AddSubsidy(1);
            }

            RecalcMeter();
        }

        void SecurityLoss(Building b)
        {
            stats.AddAttraction(-balance.securityPenalty);
            toast.Show(b.Owner.asbestos
                ? $"{b.Label}の空き家の壁がくずれ、石綿（アスベスト）が心配されている……（魅力度 -{balance.securityPenalty}）"
                : $"{b.Label}の空き家に不審者が出入りしている……（魅力度 -{balance.securityPenalty}）", Toast.Bad);
            Sound.Play("se_bad");
        }

        void SecurityQuiz(Building b)
        {
            if (b.State != BuildingState.Vacant || b.Collapsed) return;
            FocusOn(b.transform.position);
            Sound.Play("se_bad");
            bool asbestos = b.Owner.asbestos;
            quiz.Show(asbestos ? "石綿" : "治安", asbestos ? "空き家トラブル　くずれた壁" : "空き家トラブル　あやしい人影", b.CurrentSprite,
                asbestos ? $"{b.Label}の空き家の壁がくずれてきた。\n近所の人が「石綿（アスベスト）は大丈夫？」と心配している。"
                         : $"{b.Label}の空き家に、知らない人が出入りしているらしい。\n近所の人が不安そうに相談に来た。",
                ok =>
                {
                    if (ok) toast.Show("正しい対応で、近所の人が安心した！", Toast.Good);
                    else SecurityLoss(b);
                });
        }

        /// <summary>倒壊の結果画面 → 倒壊クイズ（正解すると、下がった魅力度の半分がもどる）</summary>
        void ShowCollapse(Building b)
        {
            // 順番を待っている間に解決していたら、倒れない
            if (b.State != BuildingState.Vacant || b.Collapsed) return;
            b.MarkCollapsed();
            FocusOn(b.transform.position);
            if (cameraController != null) cameraController.Shake();
            stats.AddAttraction(-balance.collapsePenalty);
            RecalcMeter();
            Sound.Play("se_collapse");
            time.Paused = true; // 土ぼこりが見えるよう、少しおいてから結果を出す
            StartCoroutine(After(1.8f, () => eventPanel.Show($"{b.Label}の空き家が、倒壊した……", BuildingArt.Ruin,
                $"築{b.Owner.buildingAge}年。だれも住まないまま、とうとう屋根から落ちてしまった。\n\n" +
                $"<color=#c0392b>魅力度 -{balance.collapsePenalty}</color>／空き家メータ 上昇\nこの家はもう直せない。できるのは「解体」だけだ。",
                new List<EventPanel.Option>
                {
                    new EventPanel.Option
                    {
                        label = "周りの人を守る（クイズ）", note = $"正解すると、魅力度が {balance.collapsePenalty / 2} もどる",
                        onClick = () =>
                        {
                            eventPanel.Close();
                            quiz.Show("倒壊", "倒壊のあとしまつ", BuildingArt.Ruin, "道にまで、かわらや柱が散らばっている。\n次の事故をふせぐために、正しい知識が必要だ。", ok =>
                            {
                                if (!ok) return;
                                stats.AddAttraction(balance.collapsePenalty / 2);
                                toast.Show($"すばやい対応で、町の信頼を取りもどした（魅力度 +{balance.collapsePenalty / 2}）", Toast.Good);
                            });
                        },
                    },
                }, null)));
        }

        System.Collections.IEnumerator After(float seconds, System.Action next)
        {
            yield return new WaitForSecondsRealtime(seconds);
            next();
        }

        public void RecalcMeter()
        {
            var vacants = buildings.Where(b => b.State == BuildingState.Vacant).ToList();
            float meter = vacants.Sum(b => 1f + b.Damage * balance.damageWeight);
            stats.SetVacancy(vacants.Count, meter);
            UpdateMarks();
        }

        public void OnBuildingClicked(Building b)
        {
            if (time.Paused || time.Finished) return;
            if (b.IsGrandma && b.State == BuildingState.Vacant)
            {
                GrandmaHouse();
                return;
            }

            if (b.State != BuildingState.Vacant)
            {
                toast.Show(b.IsGrandma ? "祖母の家。窓に明かりが灯っている"
                    : b.NeedsResident ? $"{b.Label}：住む人を待っている家"
                    : $"{b.Label}：{Texts.StateLabel(b.State)}");
                return;
            }
            if (b.IsWaiting)
            {
                int left = Mathf.Max(1, b.WaitUntilMonth - time.CurrentMonth);
                toast.Show($"{b.WaitingReason}中（あと{left}か月）");
                return;
            }
            if (!b.Asking && Goals.Step < Goals.ForPlan)
            {
                toast.Show(Goals.Step == 0 ? "まずは、祖母の家から" : "この家の相談は、またあとで。まずはマークの出ている家から");
                return;
            }
            Sound.Play("se_click");
            panel.Open(b);
        }

        public int Funds => life.Funds;

        // ===== 相談の順番：マークは、慣れるまで1軒だけに出す =====

        /// <summary>よみがえらせた空き家の数（祖母の家は数えない）</summary>
        public int Solved => buildings.Count(b => !b.IsGrandma && b.State != BuildingState.Vacant && b.State != BuildingState.Occupied);
        /// <summary>最後にクイズの事件が起きた月</summary>
        public int LastQuizMonth { get; set; } = -99;
        public bool QuizOk(int month) => Goals.Step >= Goals.ForFacility && month - LastQuizMonth >= balance.quizGapMonths;

        public void UpdateMarks()
        {
            int limit = Goals.Step == 0 ? 0 : Goals.Step < Goals.ForResearch ? 1 : Goals.Step < 13 ? 2 : 3;
            var home = grandma.transform.position;
            var picks = buildings.Where(b => !b.IsGrandma && b.State == BuildingState.Vacant && !b.IsWaiting)
                .OrderByDescending(b => b.Collapsed || b.Damage >= 2).ThenByDescending(b => b.Asking)
                .ThenBy(b => (b.transform.position - home).sqrMagnitude).Take(limit).ToList();
            foreach (var b in buildings)
            {
                bool on = picks.Contains(b);
                if (on && !b.Asking) Prepare(b);
                b.SetAsking(on);
            }
        }

        /// <summary>はじめの3軒は、遠方 → 思い出 → 費用 の順に、ちがう悩みを1つずつ見せる</summary>
        void Prepare(Building b)
        {
            int n = Solved;
            if (Goals.Step >= Goals.ForPlan || n >= 3 || b.Damage >= 2) return;
            var o = b.Owner;
            o.statedConcern = o.trueConcern = n == 0 ? Concern.FarAway : n == 1 ? Concern.Memories : Concern.Cost;
            if (n == 0 && (o.residence.StartsWith("市内") || o.residence.StartsWith("鹿児島市"))) o.residence = "東京都在住";
        }

        /// <summary>くわしく調べる：本当の悩み・長所・石綿のうたがいが、1回でぜんぶわかる</summary>
        public void Research(Building b)
        {
            Sound.Play("se_correct");
            life.AddFunds(-balance.researchCost);
            var o = b.Owner;
            for (int i = 0; i < o.surveyed.Length; i++) o.surveyed[i] = true;
            o.revealed = true;
            o.asbestosChecked = true;
        }

        public void RequestAsbestosCheck(Building b)
        {
            life.AddFunds(-balance.asbestosCost);
            b.StartWaiting(time.CurrentMonth + balance.asbestosMonths, Survey.AsbestosWait);
            UpdateMarks();
        }

        // ===== 相談の画面から呼ばれる処理 =====

        /// <summary>この提案に、補助金がいるか。いるときは、枠があれば自動で使う</summary>
        public bool NeedsSubsidy(Building b, Proposal p) =>
            p == Proposal.Demolish && b.Owner.known && (b.Owner.VisibleConcern == Concern.Cost || b.Owner.asbestosChecked && b.Owner.asbestos);

        /// <summary>提案が合わないときは、その理由を返す。合うときは null。stop なら、今日はもう話せない</summary>
        public string WhyNot(Building b, Proposal p, out bool stop)
        {
            var o = b.Owner;
            stop = false;
            // 調べずに工事を決めると、直前の確認で石綿のうたがいが見つかって止まる
            if (!b.Collapsed && Survey.IsWork(p) && o.asbestosSuspect && !o.asbestosChecked)
            {
                stop = true;
                RequestAsbestosCheck(b);
                return $"「えっ、うちの壁に石綿があるかもしれないのかい？」\n\n工事の前の確認で、石綿（アスベスト）のうたがいが見つかった。専門家に調査をたのむ（資金 -{balance.asbestosCost}万円、{balance.asbestosMonths}か月）。\n<color=#b3472a>先に「くわしく調べる」と、ふせげる。</color>";
            }
            var (verdict, reason) = Judge.Evaluate(b, p, stats.Subsidies > 0);
            if (verdict != Verdict.Wrong) return null;
            bool hidden = o.VisibleConcern != o.trueConcern;
            o.revealed = true;
            return $"「うーん……うちには、合わないな」\n\n{reason}" + (hidden ? $"\n<color=#b3472a>本当の悩み：{Texts.ConcernLabel(o.trueConcern)}</color>" : "");
        }

        /// <summary>続けて外したので、日を改める</summary>
        public string Rethink(Building b)
        {
            b.StartWaiting(time.CurrentMonth + balance.rethinkMonths, $"{b.Owner.name}が考え");
            UpdateMarks();
            return $"<color=#b3472a>また{balance.rethinkMonths}か月後に、話を聞いてもらおう。</color>";
        }

        ChangeShow show;
        public void SetShow(ChangeShow s) => show = s;

        /// <summary>提案が決まった。家を映して、変わるところを見せる</summary>
        public void Accept(Building b, Proposal p, int misses)
        {
            var o = b.Owner;
            var before = b.CurrentSprite;
            bool wasRuin = b.Collapsed;
            var (verdict, reason) = Judge.Evaluate(b, p, stats.Subsidies > 0);
            bool best = verdict == Verdict.Best, fits = Survey.Fits(o, p);
            bool subsidy = stats.Subsidies > 0 && p == Proposal.Demolish && (o.trueConcern == Concern.Cost || o.asbestos);
            var after = p switch
            {
                Proposal.Renovate => BuildingArt.Renovated,
                Proposal.Reuse => BuildingArt.Facility,
                Proposal.FindUser => b.HouseSprite,
                _ => BuildingArt.Plaza,
            };
            ChangeLog changes = null;
            show.Play((best ? "◎ ぴったり！　" : "○ ") + Texts.ProposalSuccess(p), () =>
                    $"{reason}\n{changes.Text()}" + (fits ? $"　<color=#2f7d46>（長所「{Survey.TraitLabel(o.trait)}」を生かせた）</color>" : ""),
                before, after, b.transform.position, () =>
                {
                    changes = new ChangeLog(stats, life);
                    if (p == Proposal.Demolish && !wasRuin) life.Demolished++;
                    if (subsidy) stats.AddSubsidy(-1);
                    b.SetState(p switch
                    {
                        Proposal.Renovate => BuildingState.Renovated,
                        Proposal.Reuse => BuildingState.Facility,
                        Proposal.FindUser => BuildingState.Matched,
                        _ => BuildingState.Plaza,
                    });
                    float gain = balance.AttractionGain(p) * (best ? 1f : balance.goodProposalRate) * (misses > 0 ? balance.missRate : 1f);
                    stats.CompleteTask();
                    stats.AddAttraction(Mathf.RoundToInt(gain) + (fits ? balance.traitBonus : 0));
                    RecalcMeter();
                });
        }

        public void RequestOwnerSearch(Building b)
        {
            b.StartWaiting(time.CurrentMonth + balance.ownerSearchMonths, "市役所で所有者さがし（相続登記の確認）");
            UpdateMarks();
            toast.Show($"市役所に所有者さがしを依頼した（{balance.ownerSearchMonths}か月）");
        }

        public void RequestFamilyTalk(Building b)
        {
            b.StartWaiting(time.CurrentMonth + balance.familyTalkMonths, FamilyTalk);
            UpdateMarks();
            toast.Show($"{b.Owner.name}の家族が話し合う場をつくった（{balance.familyTalkMonths}か月）");
        }
    }
}
