namespace Kagosuki
{
    public enum Season { Spring, Summer, Autumn, Winter }

    /// <summary>季節の計算。1年は春（4〜6月）に始まり、冬（1〜3月）に終わる</summary>
    public static class Seasons
    {
        public static Season Of(int monthIndex) => (Season)(monthIndex / 3 % 4);

        public static string Name(Season s) => s switch
        {
            Season.Spring => "春",
            Season.Summer => "夏",
            Season.Autumn => "秋",
            _ => "冬",
        };

        public static string Message(Season s) => s switch
        {
            Season.Spring => "春がきた。桜が咲いている",
            Season.Summer => "夏がきた。青葉がまぶしい",
            Season.Autumn => "秋がきた。木々が赤く色づいた",
            _ => "冬がきた。木の葉が落ちた",
        };
    }
}
