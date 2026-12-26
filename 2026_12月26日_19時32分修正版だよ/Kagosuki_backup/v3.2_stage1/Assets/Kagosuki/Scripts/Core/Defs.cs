namespace Kagosuki
{
    /// <summary>建物の状態</summary>
    public enum BuildingState
    {
        Occupied,   // 人が住んでいる（元からの住民）
        Vacant,     // 空き家
        Renovated,  // リフォームして移住者が住む
        Facility,   // カフェ・特産品ショップとして再利用
        Matched,    // 空き家バンクで借り手・買い手が見つかった
        Plaza,      // 解体して広場・畑に
    }

    /// <summary>持ち主の悩み</summary>
    public enum Concern
    {
        Cost,        // 費用が心配
        Memories,    // 思い出があって手放したくない
        Inheritance, // 相続人がもめている
        FarAway,     // 遠くに住んでいて管理できない
    }

    /// <summary>持ち主への提案</summary>
    public enum Proposal
    {
        Renovate,  // リフォームをすすめる
        Reuse,     // 施設として再利用をすすめる
        FindUser,  // 利用者を探す（空き家バンク）
        Demolish,  // 解体をすすめる
    }

    public enum EndingType
    {
        Machizukuri, // ◎ まちづくりエンド
        Normal,      // △ ふつうエンド
        Akiya,       // ✕ 空き家エンド
    }

    /// <summary>画面に出す文言。企画側で書き換えやすいように一か所にまとめる</summary>
    public static class Texts
    {
        public static string ConcernLabel(Concern c) => c switch
        {
            Concern.Cost => "費用が心配",
            Concern.Memories => "思い出があって手放したくない",
            Concern.Inheritance => "相続人がもめている",
            Concern.FarAway => "遠くに住んでいて管理できない",
            _ => "",
        };

        public static string ConcernLine(Concern c) => c switch
        {
            Concern.Cost => "「正直、解体やリフォームのお金が出せなくてね……」",
            Concern.Memories => "「親が建てた家なんだ。壊すのも売るのも、気持ちが追いつかなくて」",
            Concern.Inheritance => "「実は兄弟で相続のことでもめていて、私ひとりじゃ決められないんだ」",
            Concern.FarAway => "「遠くに住んでいて、様子を見に行くこともできなくてね」",
            _ => "",
        };

        public static string ProposalLabel(Proposal p) => p switch
        {
            Proposal.Renovate => "リフォームをすすめる",
            Proposal.Reuse => "施設として再利用をすすめる",
            Proposal.FindUser => "利用者を探す（空き家バンク）",
            Proposal.Demolish => "解体をすすめる",
            _ => "",
        };

        /// <summary>提案ボタンの2行目の説明</summary>
        public static string ProposalNote(Proposal p) => p switch
        {
            Proposal.Renovate => "直して、また人が住める家にする",
            Proposal.Reuse => "建物を残して、カフェや特産品の店にする",
            Proposal.FindUser => "持ち主のかわりに、使ってくれる人をさがす",
            Proposal.Demolish => "家をなくして、安全な広場にする",
            _ => "",
        };

        public static string ProposalSuccess(Proposal p) => p switch
        {
            Proposal.Renovate => "リフォームが決まった！ これで、人をむかえる準備ができた。",
            Proposal.Reuse => "カフェ兼特産品ショップとして生まれ変わった！",
            Proposal.FindUser => "空き家バンクに登録できた！ 全国の人に、この家を見てもらえる。",
            Proposal.Demolish => "解体して広場になった。倒壊の心配がなくなった。",
            _ => "",
        };

        public static string StateLabel(BuildingState s) => s switch
        {
            BuildingState.Occupied => "住民が暮らしている家",
            BuildingState.Vacant => "空き家",
            BuildingState.Renovated => "リフォームした家（移住者が暮らしている）",
            BuildingState.Facility => "カフェ兼特産品ショップ",
            BuildingState.Matched => "空き家バンクで借り手が見つかり、人が暮らしている家",
            BuildingState.Plaza => "広場",
            _ => "",
        };

        public static string StageName(int stage) => stage switch
        {
            0 => "さびれた町",
            1 => "人が戻りはじめた町",
            2 => "にぎわう町",
            _ => "活気ある町",
        };

        /// <summary>ゲーム内の月番号（0始まり、4月スタート）を「1年目 4月」の形にする</summary>
        public static string MonthLabel(int monthIndex)
        {
            int year = monthIndex / 12 + 1;
            int month = (monthIndex + 3) % 12 + 1;
            return $"{year}年目 {Seasons.Name(Seasons.Of(monthIndex))} {month}月";
        }
    }
}
