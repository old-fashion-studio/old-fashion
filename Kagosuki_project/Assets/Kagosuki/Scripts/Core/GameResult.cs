namespace Kagosuki
{
    /// <summary>Main シーンから Ending シーンへ結果を渡すための入れ物</summary>
    public static class GameResult
    {
        public static EndingType Ending = EndingType.Normal;
        public static int Attraction;
        public static int Achievement;
        public static int Newcomers;
        public static int VacantCount;
        public static int MonthsPlayed;
        public static int Exchange;
        public static int LeftPeople;
        /// <summary>最後の「住民の声」</summary>
        public static string Voice = "";
        /// <summary>◎に足りなかったもの</summary>
        public static string Missing = "";
    }
}
