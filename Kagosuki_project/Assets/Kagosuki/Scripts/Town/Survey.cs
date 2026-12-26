namespace Kagosuki
{
    /// <summary>空き家で調べられる場所</summary>
    public enum SurveySpot { Roof, Wall, Floor, Garden, Room }

    /// <summary>その家の長所。見つけてから合う提案をすると、魅力度が多く上がる</summary>
    public enum HouseTrait { None, Beams, Garden, Engawa }

    /// <summary>空き家の調査でわかること。家の傷み・石綿のうたがい・長所・本音の手がかり</summary>
    public static class Survey
    {
        public const string AsbestosWait = "石綿の調査";

        public static string Name(SurveySpot s) => s switch
        {
            SurveySpot.Roof => "屋根",
            SurveySpot.Wall => "壁",
            SurveySpot.Floor => "床",
            SurveySpot.Garden => "庭",
            _ => "室内",
        };

        /// <summary>長所が見つかる場所</summary>
        static SurveySpot SpotOf(HouseTrait t) => t switch
        {
            HouseTrait.Beams => SurveySpot.Roof,
            HouseTrait.Garden => SurveySpot.Garden,
            _ => SurveySpot.Floor,
        };

        public static bool TraitFound(OwnerData o) => o.trait != HouseTrait.None && o.surveyed[(int)SpotOf(o.trait)];

        public static string TraitLabel(HouseTrait t) => t switch
        {
            HouseTrait.Beams => "りっぱな梁",
            HouseTrait.Garden => "広い庭",
            HouseTrait.Engawa => "日当たりのよい縁側",
            _ => "",
        };

        /// <summary>見つけた長所を生かせる提案か</summary>
        public static bool Fits(OwnerData o, Proposal p) => TraitFound(o) && p == (o.trait switch
        {
            HouseTrait.Beams => Proposal.Reuse,
            HouseTrait.Garden => Proposal.FindUser,
            _ => Proposal.Renovate,
        });

        /// <summary>壁を調べて石綿のうたがいを見つけたが、まだ専門家の調査をしていない</summary>
        public static bool NeedsExpert(OwnerData o) => o.asbestosSuspect && !o.asbestosChecked && o.surveyed[(int)SurveySpot.Wall];

        /// <summary>建物に手を入れる提案。石綿のうたがいがあれば、先に専門家の調査がいる</summary>
        public static bool IsWork(Proposal p) => p != Proposal.FindUser;

        /// <summary>調査ノートに書く、1か所ぶんの結果</summary>
        public static string Finding(Building b, SurveySpot s)
        {
            var o = b.Owner;
            bool bad = b.Damage >= 2, worn = b.Damage == 1;
            bool trait = o.trait != HouseTrait.None && SpotOf(o.trait) == s;
            string good = $"　<color=#2f7d46>長所：{TraitLabel(o.trait)}</color>";
            switch (s)
            {
                case SurveySpot.Roof:
                    return (bad ? "<color=#c0392b>穴があき、柱までぬれている。もう直せない</color>" : worn ? "かわらがずれて、雨もりのあとがある" : "かわらはそろっている。雨もりなし") + (trait ? good : "");
                case SurveySpot.Wall:
                    if (o.asbestosChecked)
                        return o.asbestos ? "<color=#c0392b>専門家の調査：石綿あり。解体の費用が高い</color>" : "専門家の調査：石綿なし。安心して工事できる";
                    return o.asbestosSuspect ? "<color=#c0392b>古い建材。石綿かどうか、見ただけではわからない</color>"
                        : (bad ? "くずれかけている。" : worn ? "ひびがある。" : "しっかりしている。") + "図面に、石綿を使わない材料とある";
                case SurveySpot.Floor:
                    return (bad ? "<color=#c0392b>ふむと、しずむ。柱も弱っている</color>" : worn ? "少しきしむが、まだ使える" : "しっかりしている") + (trait ? good : "");
                case SurveySpot.Garden:
                    return (bad || worn ? "草がのびて、となりの家まで届きそう" : "少し草がのびている") + (trait ? good : "");
                default:
                    return Clue(o.trueConcern);
            }
        }

        /// <summary>室内で見つかる、持ち主の本音の手がかり。答えは書かず、考えてもらう</summary>
        static string Clue(Concern c) => c switch
        {
            Concern.Cost => "工事の見積書。金額に、何度も丸がついている",
            Concern.Memories => "柱に、子どもの背くらべのあとが残っている",
            Concern.FarAway => "ポストに、何か月分もの手紙がたまっている",
            _ => "兄弟の名前がならんだ、書きかけの書類",
        };
    }
}
