using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Kagosuki
{
    /// <summary>クイズ1問。choices[0] が正解（画面に出すときに並べかえる）</summary>
    public class Quiz
    {
        public string category;
        public string question;
        public readonly List<string> choices = new List<string>();
        public string explanation = "";
        public string source = "";
    }

    /// <summary>
    /// Resources/quiz.txt から問題を読み、分類ごとに出題する。
    /// 同じ問題がすぐに出ないよう、分類の全問を出しおわるまでくり返さない。
    /// </summary>
    public static class QuizBank
    {
        static Dictionary<string, List<Quiz>> all;
        static readonly Dictionary<string, Queue<Quiz>> decks = new Dictionary<string, Queue<Quiz>>();

        public static string CategoryOf(Concern c) => c switch
        {
            Concern.Cost => "費用",
            Concern.Memories => "思い出",
            Concern.Inheritance => "相続",
            _ => "遠方",
        };

        /// <summary>その分類の次の問題。問題がなければ null</summary>
        public static Quiz Next(string category)
        {
            all ??= Load();
            if (!all.TryGetValue(category, out var list) || list.Count == 0) return null;
            if (!decks.TryGetValue(category, out var deck) || deck.Count == 0)
                decks[category] = deck = new Queue<Quiz>(list.OrderBy(_ => Random.value));
            return deck.Dequeue();
        }

        static Dictionary<string, List<Quiz>> Load()
        {
            var result = new Dictionary<string, List<Quiz>>();
            var asset = Resources.Load<TextAsset>("quiz");
            if (asset == null)
            {
                Debug.LogWarning("Resources/quiz.txt が見つかりません");
                return result;
            }

            string category = "";
            Quiz q = null;
            void Finish()
            {
                if (q == null) return;
                if (q.choices.Count != 4 || q.choices[0] == null)
                    Debug.LogWarning($"quiz.txt：○を1つ、×を3つ書いてください → {q.question}");
                else
                {
                    if (!result.TryGetValue(q.category, out var list)) result[q.category] = list = new List<Quiz>();
                    list.Add(q);
                }
                q = null;
            }

            foreach (var raw in asset.text.Split('\n'))
            {
                string line = raw.Trim().TrimStart('\uFEFF');
                if (line.Length == 0 || line[0] == '#') continue;
                if (line[0] == '[')
                {
                    Finish();
                    category = line.Trim('[', ']', ' ');
                }
                else if (line.StartsWith("Q:"))
                {
                    Finish();
                    q = new Quiz { category = category, question = line.Substring(2).Trim() };
                    q.choices.Add(null); // 先頭は正解の場所
                }
                else if (q == null) continue;
                else if (line[0] == '○') q.choices[0] = line.Substring(1).Trim();
                else if (line[0] == '×') q.choices.Add(line.Substring(1).Trim());
                else if (line.StartsWith("解説:")) q.explanation = line.Substring(3).Trim();
                else if (line.StartsWith("出典:")) q.source = line.Substring(3).Trim();
            }
            Finish();
            return result;
        }
    }
}
