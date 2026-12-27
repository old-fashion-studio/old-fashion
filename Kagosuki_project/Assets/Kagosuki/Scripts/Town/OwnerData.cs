using System;
using UnityEngine;

namespace Kagosuki
{
    /// <summary>空き家の持ち主</summary>
    [Serializable]
    public class OwnerData
    {
        public string name;
        public int age;
        public string residence;
        public int buildingAge;
        public Concern statedConcern; // 最初に口にする悩み
        public Concern trueConcern;   // 本当の悩み（成功率の判定に使う）
        public bool revealed;         // 本音がわかったか
        public bool openedUp;         // 相談クイズに正解して、心を開いてくれたか
        public int trust;
        public bool known = true;     // 所有者がわかっているか
        public bool familyAgreed;     // 相続の話し合いが済んだか
        public bool asbestos;         // 石綿（アスベスト）の心配があるか
        public bool asbestosSuspect;  // 壁を見て、石綿のうたがいがあるか（石綿がなくても、うたがわしい家がある）
        public bool asbestosChecked;  // 専門家の調査がすんだか
        public HouseTrait trait;      // 家の長所
        public bool[] surveyed = new bool[5]; // 調べた場所（SurveySpot の順）
        public int surveyMonth = -1, surveyCount; // 最後に調べた月と、その月に調べた数
        public int quizMonth = -1;    // 最後に相談クイズをした月
        public int portrait;          // 顔の絵の番号（Resources/Art/Characters/owner_N）

        /// <summary>プレイヤーが今知っている悩み</summary>
        public Concern VisibleConcern => revealed ? trueConcern : statedConcern;
    }

    public static class OwnerFactory
    {
        static readonly string[] Surnames =
        {
            "田中", "有村", "東", "川畑", "福留", "迫田", "上村", "前田", "中村", "山下",
            "久保", "宮原", "鮫島", "今村", "西園", "松元", "有馬", "濵田", "永田", "新原",
        };

        static readonly string[] Residences =
        {
            "鹿児島市在住", "福岡市在住", "東京都在住", "大阪府在住", "熊本市在住", "市内の施設に入居中",
        };

        public static OwnerData Create(GameBalance b, bool known)
        {
            var stated = (Concern)UnityEngine.Random.Range(0, 4);
            var real = stated;
            bool easy = Goals.Step < Goals.ForResearch; // 慣れるまでは、悩みをそのまま話し、石綿の心配もない
            if (!easy && UnityEngine.Random.value < b.hiddenConcernChance)
            {
                while (real == stated) real = (Concern)UnityEngine.Random.Range(0, 4);
            }

            var residence = Residences[UnityEngine.Random.Range(0, Residences.Length)];
            // 「遠くに住んでいる」が本音なら、住んでいる所も遠方にそろえる
            if (real == Concern.FarAway && residence == "市内の施設に入居中") residence = "東京都在住";

            int age = UnityEngine.Random.Range(58, 88);
            // 70歳以上はおじいさん・おばあさん（0, 1）、それより下は 2, 3 の顔
            int portrait = (age >= 70 ? 0 : 2) + UnityEngine.Random.Range(0, 2);

            bool asbestos = !easy && UnityEngine.Random.value < b.asbestosChance;
            return new OwnerData
            {
                name = Surnames[UnityEngine.Random.Range(0, Surnames.Length)] + "さん",
                age = age,
                portrait = portrait,
                residence = residence,
                buildingAge = UnityEngine.Random.Range(30, 71),
                statedConcern = stated,
                trueConcern = real,
                revealed = false,
                trust = UnityEngine.Random.Range(0, 11),
                known = known,
                asbestos = asbestos,
                asbestosSuspect = asbestos || !easy && UnityEngine.Random.value < b.asbestosFalseAlarm,
                trait = (HouseTrait)UnityEngine.Random.Range(0, 4),
            };
        }
    }
}
