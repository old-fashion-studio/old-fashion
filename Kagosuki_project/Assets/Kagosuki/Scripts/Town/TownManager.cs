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

        public const float Spacing = 1.75f;

        public void Init(GameBalance b, TimeManager t, StatsManager s, ConsultationPanel p, Toast tst)
        {
            balance = b;
            time = t;
            stats = s;
            panel = p;
            toast = tst;

            BuildGrid();
            SeedInitialVacancies();
            RecalcMeter();

            time.OnMonthPassed += HandleMonth;
        }

        // 地面の絵（town_ground.png, 400×224px）の区画の中心（ピクセル）。測った値
        static readonly float[] BlockCentersX = { 57f, 150f, 246f, 340f };
        static readonly float[] BlockCentersY = { 56f, 150f }; // 画像の上から
        const float GroundPPU = 20f;

        /// <summary>広いマップ（スクロール用）を作ったときの範囲。作れなかったら null</summary>
        public Rect? MapBounds { get; private set; }
        /// <summary>はじめにカメラを向ける場所（麓の通りのあたり）</summary>
        public Vector2 StartView { get; private set; }

        TownMap map;

        void BuildGrid()
        {
            map = new TownMap();
            if (map.Build(transform))
            {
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
                StartView = new Vector2(34f, 27f);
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
        }

        void SeedInitialVacancies()
        {
            var picks = buildings.OrderBy(_ => Random.value).Take(balance.initialVacant).ToList();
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
            // 1. 新しい空き家が増える
            if (balance.monthsPerNewVacancy > 0 && month % balance.monthsPerNewVacancy == 0)
            {
                var candidates = buildings.Where(b => b.State == BuildingState.Occupied).ToList();
                if (candidates.Count > 0)
                {
                    var b = candidates[Random.Range(0, candidates.Count)];
                    bool known = Random.value >= balance.unknownOwnerChance;
                    b.MakeVacant(OwnerFactory.Create(balance, known), month);
                    toast.Show(known ? "住民が町を出て、新しい空き家ができた" : "新しい空き家ができた。持ち主がわからない……");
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
                    stats.AddAttraction(-balance.securityPenalty);
                    toast.Show($"空き家に不審者が出入りしている……（魅力度 -{balance.securityPenalty}）", Toast.Bad);
                }
                else if (dmg >= 3)
                {
                    b.MarkCollapsed();
                    stats.AddAttraction(-balance.collapsePenalty);
                    toast.Show($"放置された空き家が倒壊した！（魅力度 -{balance.collapsePenalty}）", Toast.Bad);
                }
            }

            // 3. 手続き待ちが終わる
            foreach (var b in buildings.Where(b => b.IsWaiting && month >= b.WaitUntilMonth))
            {
                if (!b.Owner.known)
                {
                    b.Owner.known = true;
                    toast.Show($"所有者がわかった！ 持ち主は{b.Owner.name}", Toast.Good);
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
                toast.Show("市の補助金の枠が1つ増えた");
            }

            RecalcMeter();
        }

        public void RecalcMeter()
        {
            var vacants = buildings.Where(b => b.State == BuildingState.Vacant).ToList();
            float meter = vacants.Sum(b => 1f + b.Damage * balance.damageWeight);
            stats.SetVacancy(vacants.Count, meter);
        }

        public void OnBuildingClicked(Building b)
        {
            if (time.Paused || time.Finished) return;

            if (b.State != BuildingState.Vacant)
            {
                toast.Show(Texts.StateLabel(b.State));
                return;
            }
            if (b.IsWaiting)
            {
                int left = Mathf.Max(1, b.WaitUntilMonth - time.CurrentMonth);
                toast.Show($"{b.WaitingReason}中（あと{left}か月）");
                return;
            }
            panel.Open(b);
        }

        // ===== 相談パネルから呼ばれる処理 =====

        public struct ConsultResult
        {
            public bool success;
            public int rate;
            public string message;
        }

        public ConsultResult Propose(Building b, Proposal p, bool useSubsidy)
        {
            var actual = SuccessRate.Calc(balance, b, p, useSubsidy, true);
            if (useSubsidy) stats.AddSubsidy(-1);

            bool success = actual.allowed && Random.Range(0, 100) < actual.rate;
            var o = b.Owner;

            if (success)
            {
                b.SetState(p switch
                {
                    Proposal.Renovate => BuildingState.Renovated,
                    Proposal.Reuse => BuildingState.Facility,
                    Proposal.FindUser => BuildingState.Matched,
                    _ => BuildingState.Plaza,
                });
                int gain = balance.AttractionGain(p);
                int newcomers = p switch
                {
                    Proposal.Renovate => Random.Range(2, 5),
                    Proposal.FindUser => Random.Range(1, 4),
                    Proposal.Reuse => 1,
                    _ => 0,
                };
                stats.CompleteTask();
                stats.AddNewcomers(newcomers);
                stats.AddAttraction(gain);
                RecalcMeter();

                string msg = $"{o.name}「お願いしてみようかね」\n\n{Texts.ProposalSuccess(p)}\n魅力度 +{gain}";
                if (newcomers > 0) msg += $"／移住者 +{newcomers}人";
                return new ConsultResult { success = true, rate = actual.rate, message = msg };
            }

            o.trust -= balance.failTrustPenalty;
            string fail = $"{o.name}「うーん……今はまだ決められないな」\n\n信頼度 -{balance.failTrustPenalty}";
            if (!o.revealed && o.statedConcern != o.trueConcern)
            {
                o.revealed = true;
                fail += $"\n\n帰りぎわに、{o.name}が本音をこぼした。\n{Texts.ConcernLine(o.trueConcern)}\n（本当の悩み：{Texts.ConcernLabel(o.trueConcern)}）";
            }
            else
            {
                o.revealed = true;
                fail += "\n\nもう一度、悩みに合う提案を考えてみよう。";
            }
            return new ConsultResult { success = false, rate = actual.rate, message = fail };
        }

        public void RequestOwnerSearch(Building b)
        {
            b.StartWaiting(time.CurrentMonth + balance.ownerSearchMonths, "市役所で所有者さがし（相続登記の確認）");
            toast.Show($"市役所に所有者さがしを依頼した（{balance.ownerSearchMonths}か月）");
        }

        public void RequestFamilyTalk(Building b)
        {
            b.StartWaiting(time.CurrentMonth + balance.familyTalkMonths, "家族の話し合い");
            toast.Show($"{b.Owner.name}の家族が話し合う場をつくった（{balance.familyTalkMonths}か月）");
        }
    }
}
