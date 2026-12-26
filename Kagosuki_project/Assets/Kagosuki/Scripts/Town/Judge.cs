namespace Kagosuki
{
    public enum Verdict { Best, Good, Wrong }

    /// <summary>
    /// 提案が合っているかの判定。運ではなく、家の傷みと持ち主の本当の悩みで決まる。
    ///  Best  … 悩みにぴったりの提案
    ///  Good  … 悪くないが、もっと合う提案があった（上がる魅力度が少ない）
    ///  Wrong … 合わない提案
    /// </summary>
    public static class Judge
    {
        public static (Verdict verdict, string reason) Evaluate(Building b, Proposal p, bool subsidy)
        {
            var o = b.Owner;
            var c = o.trueConcern;

            if (c == Concern.Inheritance && !o.familyAgreed)
                return (Verdict.Wrong, "相続した家族全員の同意がないと、何も決められない。先に「家族の話し合いの場」をつくろう。");

            // 傷みがひどい家は、もう直せない
            if (b.Collapsed || b.Damage >= 2)
            {
                if (p != Proposal.Demolish)
                    return (Verdict.Wrong, "傷みがひどく、このままでは危なくて使えない。安全のために、解体を考える段階だ。");
                return Demolish(o, subsidy, "危ない家がなくなり、近所の人も安心した。");
            }

            switch (c)
            {
                case Concern.Cost:
                    if (p == Proposal.Demolish) return Demolish(o, subsidy, "補助金で費用の心配がへり、これからの管理のお金もかからなくなった。");
                    if (p == Proposal.FindUser) return (Verdict.Good, "自分で直さず、借り手に任せる方法も悪くない。補助金を使った解体なら、管理のお金の心配までなくせた。");
                    return (Verdict.Wrong, "持ち主の悩みは「費用」。直したり店にしたりするお金は、すぐには用意できない。");

                case Concern.Memories:
                    if (p == Proposal.Reuse) return (Verdict.Best, "柱も縁側も残したまま、人が集まる場所になった。思い出を消さない提案が、心を動かした。");
                    if (p == Proposal.Renovate) return (Verdict.Good, "家を残せたのはよかった。みんなが集まる場所にすれば、思い出をもっと多くの人に伝えられた。");
                    return (Verdict.Wrong, "持ち主の悩みは「思い出」。こわしたり手放したりする提案は、まだ受け入れられない。");

                case Concern.FarAway:
                    if (p == Proposal.FindUser) return (Verdict.Best, "遠くに住む持ち主にかわって、住んで手入れしてくれる人が見つかった。");
                    return (Verdict.Wrong, "持ち主は遠くに住んでいて、工事や店の世話に通えない。かわりに使ってくれる人が必要だ。");

                default: // 相続（話し合いがすんでいる）
                    if (p == Proposal.Renovate) return (Verdict.Best, "家族みんなが納得して、また人が住める家になった。");
                    if (p == Proposal.FindUser) return (Verdict.Good, "貸して家賃を分ける方法も悪くない。家族が納得した今なら、直して価値を上げることもできた。");
                    return (Verdict.Wrong, "家族の話し合いで決まったのは「人が住む家として残したい」。その思いに合わなかった。");
            }
        }

        static (Verdict, string) Demolish(OwnerData o, bool subsidy, string good)
        {
            if (subsidy) return (Verdict.Best, good);
            if (o.asbestos) return (Verdict.Wrong, "石綿（アスベスト）の対策で、解体の費用が高くなる。補助金の紹介が必要だった。");
            if (o.trueConcern == Concern.Cost) return (Verdict.Wrong, "考え方は合っている。でも、解体の費用が用意できない。補助金もいっしょに紹介しよう。");
            return (Verdict.Best, good);
        }
    }
}
