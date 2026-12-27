using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Kagosuki
{
    [Serializable]
    public class BuildingSave
    {
        public BuildingState state;
        public string house;      // 人が住んでいるときの、家の絵の名前
        public bool hasOwner;
        public OwnerData owner;
        public int damage, vacantSince, waitUntil;
        public string waitReason;
        public bool collapsed, inhabited;
    }

    [Serializable]
    public class FacilitySave
    {
        public FacilityKind kind;
        public int site;
    }

    /// <summary>保存する内容。項目をふやしたら Version を上げる（古いデータは読まない）</summary>
    [Serializable]
    public class SaveData
    {
        public const int Version = 1;

        public int version = Version;
        public string savedAt;

        // 時間
        public int month;
        public float monthTimer;
        // 町の数値
        public int attraction, completedTasks, subsidies, newcomers, stage;
        public int quizCorrect, quizTotal, quizStreak;
        // 資金・交流・移住・環境
        public int funds, exchange, demolished, leftPeople;
        public int[] env, households;
        public int nextMigrantMonth, lastVacant, lastNewcomers, lastAttraction, lastLine;
        // 市役所・特産品・広報・町づくり
        public List<ProductId> developed = new List<ProductId>();
        public ProductId developing;
        public int developDoneMonth, nextSubsidyMonth, nextShopMonth, nextSnsMonth, directShops, nextPartyMonth, nextCleanupMonth;
        // 火山灰
        public int ashLevel, ashCleanUntil;
        // 行事
        public int ropeScale, ropeShort, fair;
        public List<int> storyDeck = new List<int>();
        // 目標（-1 は、目標がなかった前の版のデータ）
        public int goalStep = -1;
        public int gatherings, posts, ropes, lastQuizMonth = -99;
        // 建物・施設・会話
        public List<BuildingSave> buildings = new List<BuildingSave>();
        public List<FacilitySave> facilities = new List<FacilitySave>();
        public int[] talks;
        public int arrived; // 町に来ている移住者（1人目=1、2人目=2、3人目=4 の合計）
    }

    /// <summary>セーブデータの読み書き。保存できるのは1つだけ。自動では保存しない</summary>
    public static class SaveSystem
    {
        static string FilePath => Path.Combine(Application.persistentDataPath, "kagosuki_save.json");

        /// <summary>「つづきから」で始めるときのデータ。Main シーンが受け取る</summary>
        public static SaveData Pending;

        /// <summary>保存する。できなかったら false</summary>
        public static bool Write(SaveData data)
        {
            try
            {
                data.savedAt = DateTime.Now.ToString("yyyy/MM/dd HH:mm");
                // 先に別の名前で書いてから入れかえる。途中で止まっても、前のデータがこわれない
                string temp = FilePath + ".tmp";
                File.WriteAllText(temp, JsonUtility.ToJson(data));
                if (File.Exists(FilePath)) File.Delete(FilePath);
                File.Move(temp, FilePath);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("保存できませんでした：" + e.Message);
                return false;
            }
        }

        /// <summary>読みこむ。データがない・こわれている・古い形のときは null</summary>
        public static SaveData Read()
        {
            try
            {
                if (!File.Exists(FilePath)) return null;
                var d = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
                bool ok = d != null && d.version == SaveData.Version && d.buildings.Count > 0
                    && d.env?.Length == 4 && d.households?.Length == 4 && d.talks?.Length == Residents.Count;
                return ok ? d : null;
            }
            catch (Exception e)
            {
                Debug.LogWarning("セーブデータを読めませんでした：" + e.Message);
                return null;
            }
        }
    }
}
