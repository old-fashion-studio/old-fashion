using UnityEngine;

namespace Kagosuki
{
    /// <summary>
    /// 建物の絵を Resources/Art/Buildings から読み込む。
    /// 絵がない・読み込めないときは null を返し、仮の四角で表示する。
    /// </summary>
    public static class BuildingArt
    {
        const string Folder = "Art/Buildings/";

        // 地区ごとに、家の見た目を変える
        static readonly string[] TownHouses = { "house_wood", "house_wood2", "house_plaster", "house_modern", "house_modern" };
        static readonly string[] FumotoHouses = { "house_samurai", "house_samurai", "house_plaster", "house_old" };
        static readonly string[] FarmHouses = { "house_thatch", "house_thatch", "house_old", "house_wood" };

        public static Sprite RandomHouse(Area a)
        {
            var names = a == Area.Town ? TownHouses : a == Area.Fumoto ? FumotoHouses : FarmHouses;
            return Load(names[Random.Range(0, names.Length)]);
        }

        public static Sprite Vacant => Load("akiya");
        public static Sprite Broken => Load("akiya_broken");
        public static Sprite Ruin => Load("akiya_ruin");
        public static Sprite Renovated => Load("house_renovated");
        public static Sprite Facility => Load("cafe");
        public static Sprite Plaza => Load("plaza");

        public static Sprite Load(string name) => Resources.Load<Sprite>(Folder + name);
    }
}
