using UnityEngine;

namespace Kagosuki
{
    /// <summary>
    /// ゲームの数値をまとめたデータ。Assets/Resources/GameBalance.asset をインスペクタで編集すると、
    /// プログラムを触らずにバランス調整できる。
    /// </summary>
    [CreateAssetMenu(menuName = "Kagosuki/GameBalance", fileName = "GameBalance")]
    public class GameBalance : ScriptableObject
    {
        [Header("時間")]
        [Tooltip("ゲーム全体の月数（5年 = 60）")]
        public int totalMonths = 60;
        [Tooltip("ゲーム内の1か月が、現実の何秒か")]
        public float secondsPerMonth = 12f;

        [Header("町")]
        public int gridWidth = 6;
        public int gridHeight = 4;
        [Tooltip("最初からある空き家の数")]
        public int initialVacant = 6;
        [Tooltip("最初の空き家のうち、所有者不明の数")]
        public int initialUnknownOwner = 2;
        [Tooltip("新しく空き家になった家が所有者不明になる確率")]
        [Range(0, 1)] public float unknownOwnerChance = 0.25f;
        [Tooltip("何か月ごとに新しい空き家が1軒増えるか")]
        public int monthsPerNewVacancy = 3;
        [Tooltip("空き家の傷みが1段階進むまでの月数")]
        public int monthsPerDamage = 10;
        [Tooltip("口にする悩みと本音が違う確率")]
        [Range(0, 1)] public float hiddenConcernChance = 0.3f;

        [Header("空き家メータ")]
        [Tooltip("メータが満タンになる値。空き家1軒 = 1、傷み1段階ごとに +damageWeight")]
        public float meterMax = 20f;
        public float damageWeight = 0.5f;

        [Header("数値")]
        public int startAttraction = 500;
        [Tooltip("達成度100%に必要な解決タスク数")]
        public int targetTasks = 25;
        public int startSubsidies = 2;
        [Tooltip("何か月ごとに補助金の枠が1つ増えるか")]
        public int monthsPerSubsidy = 12;
        public int ownerSearchMonths = 2;
        public int familyTalkMonths = 1;

        [Header("成功率（%）")]
        [Tooltip("傷み0〜3ごとの基本成功率")]
        public int[] renovateBase = { 45, 35, 20, 5 };
        public int[] reuseBase = { 40, 30, 15, 5 };
        public int[] findUserBase = { 40, 30, 15, 5 };
        public int[] demolishBase = { 15, 25, 40, 55 };
        public int matchBonus = 30;
        public int subsidyBonus = 15;
        [Tooltip("悩みが「費用」のときの補助金ボーナス")]
        public int subsidyBonusForCost = 25;
        [Tooltip("相続でもめていて話し合いが済んでいないときのマイナス")]
        public int inheritancePenalty = 20;
        public int failTrustPenalty = 10;
        public int minRate = 5;
        public int maxRate = 95;

        [Header("魅力度の増減")]
        public int attractionRenovate = 150;
        public int attractionReuse = 300;
        public int attractionFindUser = 120;
        public int attractionDemolish = 80;
        public int collapsePenalty = 200;
        public int securityPenalty = 50;

        [Header("町の段階（魅力度の境目）")]
        public int[] stageThresholds = { 1000, 2500, 5000 };

        [Header("エンディング")]
        public int goodAchievement = 70;
        public int goodAttraction = 2500;

        public static GameBalance Load()
        {
            var b = Resources.Load<GameBalance>("GameBalance");
            return b != null ? b : CreateInstance<GameBalance>();
        }

        public int BaseRate(Proposal p, int damage)
        {
            int[] table = p switch
            {
                Proposal.Renovate => renovateBase,
                Proposal.Reuse => reuseBase,
                Proposal.FindUser => findUserBase,
                _ => demolishBase,
            };
            return table[Mathf.Clamp(damage, 0, table.Length - 1)];
        }

        public int AttractionGain(Proposal p) => p switch
        {
            Proposal.Renovate => attractionRenovate,
            Proposal.Reuse => attractionReuse,
            Proposal.FindUser => attractionFindUser,
            _ => attractionDemolish,
        };
    }
}
