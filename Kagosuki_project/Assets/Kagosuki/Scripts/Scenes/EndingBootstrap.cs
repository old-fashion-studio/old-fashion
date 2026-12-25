using UnityEngine;
using UnityEngine.SceneManagement;

namespace Kagosuki
{
    /// <summary>エンディング画面。GameResult の結果で3種類に分かれる</summary>
    public class EndingBootstrap : MonoBehaviour
    {
        void Start()
        {
            var (title, body, bg) = GameResult.Ending switch
            {
                EndingType.Machizukuri => ("◎ まちづくりエンド",
                    "空き家に明かりがともり、移住者の笑い声が町に戻ってきた。\n持ち主ひとりひとりの話に耳をかたむけたからこそ、町は動き出した。",
                    new Color(0.98f, 0.85f, 0.55f)),
                EndingType.Akiya => ("× 空き家エンド",
                    "空き家が増えすぎて、町から人の気配が消えてしまった……\n空き家は、放っておくほど問題が大きくなる。",
                    new Color(0.45f, 0.45f, 0.5f)),
                _ => ("△ ふつうエンド",
                    "空き家は少し減った。\nでも、町に人が戻りきるには、もう少し時間がかかりそうだ。",
                    new Color(0.78f, 0.85f, 0.78f)),
            };

            UIKit.EnsureCamera(bg, 5.6f);
            // タイトルと同じ夕焼けの絵を、エンディングごとの色で染めて使う
            UIKit.AddBackground("title_bg", Color.Lerp(Color.white, bg, 0.5f));
            UIKit.EnsureEventSystem();
            var canvas = UIKit.CreateCanvas("UI", 0);
            var root = canvas.transform;

            // 文字が読みやすいよう、半透明の板を敷く
            var board = UIKit.CreateImage(root, new Color(1f, 0.97f, 0.9f, 0.82f), "Board");
            UIKit.Place(board.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(1760f, 920f));

            var t = UIKit.CreateText(root, title, 96, UIKit.Ink, TextAnchor.MiddleCenter, "EndingTitle");
            UIKit.Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 330f), new Vector2(1600f, 140f));

            var b = UIKit.CreateText(root, body, 44, UIKit.Ink, TextAnchor.MiddleCenter, "Body");
            UIKit.Place(b.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(1600f, 200f));

            string stats =
                $"{Texts.MonthLabel(Mathf.Max(0, GameResult.MonthsPlayed - 1))}まで\n" +
                $"魅力度 {GameResult.Attraction}　達成度 {GameResult.Achievement}%　移住者 {GameResult.Newcomers}人　残った空き家 {GameResult.VacantCount}軒";
            var s = UIKit.CreateText(root, stats, 36, UIKit.Ink, TextAnchor.MiddleCenter, "Stats");
            UIKit.Place(s.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -20f), new Vector2(1700f, 120f));

            var note = UIKit.CreateText(root,
                "空き家の相談窓口や空き家バンクは、実際に多くの市町村にあります。\nあなたの実家や、おじいちゃん・おばあちゃんの家のこと、一度家族で話してみませんか。",
                30, UIKit.Ink, TextAnchor.MiddleCenter, "Note");
            UIKit.Place(note.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -170f), new Vector2(1700f, 120f));

            var back = UIKit.CreateButton(root, "タイトルへ", 40, () => SceneManager.LoadScene("Title"));
            UIKit.Place((RectTransform)back.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -340f), new Vector2(420f, 90f));
        }
    }
}
