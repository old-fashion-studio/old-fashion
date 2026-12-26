using System.Text;
using UnityEngine;

namespace Kagosuki
{
    /// <summary>
    /// 成功率 ＝ 基本値（傷みで変わる） ＋ 信頼度 ＋ 悩みに合った提案か ＋ 補助金
    /// 内訳の文字列も返し、画面に出してプレイヤーが理由を読めるようにする。
    /// </summary>
    public static class SuccessRate
    {
        public struct Result
        {
            public int rate;
            public bool allowed;
            public string breakdown;
        }

        /// <summary>悩みに合う提案。相続でもめている場合は、話し合いが済むとリフォームが合う</summary>
        public static bool Matches(Concern c, OwnerData o, Proposal p) => c switch
        {
            Concern.Cost => p == Proposal.Demolish,
            Concern.Memories => p == Proposal.Reuse,
            Concern.FarAway => p == Proposal.FindUser,
            Concern.Inheritance => o.familyAgreed && p == Proposal.Renovate,
            _ => false,
        };

        /// <summary>
        /// useTrueConcern = false：画面に出す見込み（プレイヤーが知っている悩みで計算）
        /// useTrueConcern = true ：実際の判定（本音で計算）。本音を知らないと見込みが外れる。
        /// </summary>
        public static Result Calc(GameBalance b, Building bld, Proposal p, bool useSubsidy, bool useTrueConcern)
        {
            var o = bld.Owner;
            var concern = useTrueConcern ? o.trueConcern : o.VisibleConcern;
            var sb = new StringBuilder();

            if (!o.known)
                return new Result { rate = 0, allowed = false, breakdown = "所有者がわからないため提案できない" };
            if (bld.Collapsed && p != Proposal.Demolish)
                return new Result { rate = 0, allowed = false, breakdown = "倒壊しているため解体しかできない" };

            int rate = b.BaseRate(p, bld.Damage);
            sb.Append($"基本{rate}");

            if (o.trust != 0)
            {
                rate += o.trust;
                sb.Append($"  信頼{o.trust:+#;-#}");
            }

            if (Matches(concern, o, p))
            {
                rate += b.matchBonus;
                sb.Append($"  悩みに合う+{b.matchBonus}");
            }

            if (concern == Concern.Inheritance && !o.familyAgreed)
            {
                rate -= b.inheritancePenalty;
                sb.Append($"  相続もめ-{b.inheritancePenalty}");
            }

            // 古い家の解体は、石綿の対策で費用がかさむ。補助金があれば心配がなくなる
            if (p == Proposal.Demolish && o.asbestos && !useSubsidy)
            {
                rate -= b.asbestosPenalty;
                sb.Append($"  石綿の費用-{b.asbestosPenalty}");
            }

            if (useSubsidy)
            {
                int bonus = concern == Concern.Cost ? b.subsidyBonusForCost : b.subsidyBonus;
                rate += bonus;
                sb.Append($"  補助金+{bonus}");
            }

            rate = Mathf.Clamp(rate, b.minRate, b.maxRate);
            return new Result { rate = rate, allowed = true, breakdown = sb.ToString() };
        }
    }
}
