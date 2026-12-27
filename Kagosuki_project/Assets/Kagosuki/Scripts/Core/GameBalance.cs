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
        public float secondsPerMonth = 15f;

        [Header("町")]
        public int gridWidth = 6;
        public int gridHeight = 4;
        [Tooltip("最初からある空き家の数")]
        public int initialVacant = 6;
        [Tooltip("最初の空き家のうち、所有者不明の数")]
        public int initialUnknownOwner = 0;
        [Tooltip("新しく空き家になった家が所有者不明になる確率")]
        [Range(0, 1)] public float unknownOwnerChance = 0.25f;
        [Tooltip("何か月ごとに新しい空き家が1軒増えるか")]
        public int monthsPerNewVacancy = 4;
        [Tooltip("空き家の傷みが1段階進むまでの月数")]
        public int monthsPerDamage = 12;
        [Tooltip("口にする悩みと本音が違う確率")]
        [Range(0, 1)] public float hiddenConcernChance = 0.3f;

        [Header("空き家メータ")]
        [Tooltip("メータが満タンになる値。空き家1軒 = 1、傷み1段階ごとに +damageWeight")]
        public float meterMax = 28f;
        public float damageWeight = 0.5f;

        [Header("数値")]
        public int startAttraction = 500;
        [Tooltip("「いまの目標」を1つクリアするごとの魅力度")]
        public int goalBonus = 100;
        [Tooltip("提案を1回外してから合ったときの、魅力度の割合")]
        [Range(0, 1)] public float missRate = 0.6f;
        [Tooltip("「くわしく調べる」の費用（万円）")]
        public int researchCost = 5;
        [Tooltip("クイズの出る事件（ドカ灰・治安）を、次に出すまでの月数")]
        public int quizGapMonths = 12;
        public int startSubsidies = 2;
        [Tooltip("何か月ごとに補助金の枠が1つ増えるか")]
        public int monthsPerSubsidy = 6;
        public int ownerSearchMonths = 2;
        public int familyTalkMonths = 1;

        [Header("成功率（%）…クイズ形式にする前の方式。今は使っていない")]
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
        [Tooltip("石綿の心配がある家を、補助金なしで解体するときのマイナス")]
        public int asbestosPenalty = 15;
        [Tooltip("古い家に石綿の心配がある確率")]
        [Range(0, 1)] public float asbestosChance = 0.35f;
        public int failTrustPenalty = 5;
        public int minRate = 5;
        public int maxRate = 95;

        [Header("魅力度の増減")]
        public int attractionRenovate = 150;
        public int attractionReuse = 300;
        public int attractionFindUser = 120;
        public int attractionDemolish = 80;
        public int collapsePenalty = 200;
        public int securityPenalty = 50;

        [Header("相談とクイズ")]
        [Tooltip("「悪くない提案」のとき、上がる魅力度に掛ける割合")]
        [Range(0, 1)] public float goodProposalRate = 0.5f;
        [Tooltip("提案が合わなかったとき、次に話を聞いてもらえるまでの月数")]
        public int rethinkMonths = 2;
        [Tooltip("クイズ正解の魅力度。連続正解で 2倍・3倍…になる（quizStreakMax 倍まで）")]
        public int quizBonus = 10;
        public int quizStreakMax = 3;

        [Header("空き家の調査")]
        [Tooltip("専門家にたのむ石綿の調査の費用（万円）と月数")]
        public int asbestosCost = 10;
        public int asbestosMonths = 1;
        [Tooltip("石綿がない家でも、壁を見て「うたがいあり」になる確率")]
        [Range(0, 1)] public float asbestosFalseAlarm = 0.2f;
        [Tooltip("見つけた長所を生かす提案をしたときの、魅力度の上乗せ")]
        public int traitBonus = 40;

        [Header("火山灰")]
        [Tooltip("灰が 少ない・多い・ドカ灰 の月に下がる魅力度")]
        public int[] ashLoss = { 0, 20, 80 };
        [Tooltip("ドカ灰になる確率。夏は2倍")]
        [Range(0, 0.5f)] public float ashHeavyChance = 0.08f;
        [Tooltip("市役所の「灰のそうじ」が続く月数。その間は被害が半分")]
        public int ashCleanMonths = 6;

        [Header("町づくり（資金・交流・移住）")]
        [Tooltip("はじめの町の資金（万円）")]
        public int startFunds = 150;
        [Tooltip("毎月の収入。施設と「仕事」の段階、移住者の数で増える")]
        public int baseIncome = 20;
        public int incomePerFacility = 5;
        public int incomePerWork = 6;
        [Tooltip("暮らしの環境を1段階上げる費用。段階ごとに envCostStep ずつ高くなる")]
        public int envCost = 80;
        public int envCostStep = 40;
        [Tooltip("はじめの地域交流度（0〜100）")]
        public int startExchange = 20;
        [Tooltip("毎月下がる交流度。つながりは、放っておくとうすれる")]
        public int exchangeDecay = 1;
        [Tooltip("交流度がこれ以上なら、移住者は町を出ていかない")]
        public int settleExchange = 40;
        [Tooltip("移住が決まったときの魅力度")]
        public int attractionSettle = 80;
        [Tooltip("交流会と清掃活動の間隔（月）")]
        public int partyMonths = 6;
        public int cleanupMonths = 4;

        [Header("施設の配置（公園・カフェ・直売所・バス停 の順）")]
        [Tooltip("置くときの費用（万円）")]
        public int[] facilityCost = { 40, 60, 40, 30 };
        [Tooltip("置いたときに上がる交流度と魅力度（1回だけ）")]
        public int[] facilityExchange = { 3, 2, 1, 3 };
        public int[] facilityAttraction = { 20, 40, 30, 20 };
        [Tooltip("地区ごとの上乗せ（交流度）。公園・カフェ・直売所・バス停の順に、市街地／入来麓／農村・自然")]
        public int[] facilityBonusExchange = { 2, 0, 2, 1, 2, 0, 0, 2, 0, 2, 1, 3 };
        [Tooltip("地区ごとの上乗せ（魅力度）。ならびは上と同じ")]
        public int[] facilityBonusAttraction = { 0, 10, 0, 20, 0, 0, 10, 0, 0, 0, 0, 0 };
        [Tooltip("農村・自然に直売所を置いたときの、毎月の収入（万円）")]
        public int farmMarketIncome = 2;

        [Header("市役所・特産品・広報")]
        [Tooltip("補助金を次に申請できるまでの月数")]
        public int subsidyApplyMonths = 9;
        [Tooltip("特産品の商品づくりにかかる月数")]
        public int productMonths = 2;
        [Tooltip("お店の店頭アピールの間隔（月）")]
        public int shopMonths = 5;
        [Tooltip("SNS投稿の間隔（月）")]
        public int snsMonths = 3;
        public int attractionGrandma = 100;
        public int attractionProduct = 80;
        public int attractionDirectShop = 150;
        public int attractionShop = 100;
        public int attractionBuzz = 200;
        public int attractionPost = 40;
        [Tooltip("SNSがバズる確率（%）。町の段階が上がるごとに +5")]
        public int buzzScenery = 10;
        public int buzzProduct = 20;
        public int buzzRevived = 25;
        public int buzzCombo = 45;

        [Header("町の段階（魅力度の境目）")]
        public int[] stageThresholds = { 1000, 3000, 6000 };

        [Header("エンディング")]
        public int goodAchievement = 80;
        public int goodAttraction = 6000;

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
