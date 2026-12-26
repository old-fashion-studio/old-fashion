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

        static readonly string[] HouseNames = { "house_wood", "house_wood2", "house_samurai", "house_old", "house_plaster" };

        public static Sprite RandomHouse() => Load(HouseNames[Random.Range(0, HouseNames.Length)]);
        public static Sprite Vacant => Load("akiya");
        public static Sprite Broken => Load("akiya_broken");
        public static Sprite Ruin => Load("akiya_ruin");
        public static Sprite Renovated => Load("house_renovated");
        public static Sprite Facility => Load("cafe");
        public static Sprite Plaza => Load("plaza");

        static Sprite Load(string name) => Resources.Load<Sprite>(Folder + name);
    }
}
