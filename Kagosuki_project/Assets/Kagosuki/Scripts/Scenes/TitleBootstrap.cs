using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Kagosuki
{
    /// <summary>タイトル画面とプロローグ。背景・ロゴの絵ができたら差し替える</summary>
    public class TitleBootstrap : MonoBehaviour
    {
        static readonly string[] PrologueLines =
        {
            "鹿児島県 薩摩川内市では、",
            "令和2年から令和7年にかけて",
            "人口が約5,000人減っている……",
            "",
            "鹿児島県は「使い道のない空き家」の",
            "割合が13.6%で全国1位。",
            "",
            "祖母の家を相続したわたしは、",
            "数年ぶりにこの町へ帰ってきた。",
            "",
            "この町を、もう一度好きになれる町に。",
        };

        const float ScrollSpeed = 70f;

        GameObject titleRoot;
        GameObject prologueRoot;
        RectTransform prologueText;
        bool scrolling;

        void Start()
        {
            UIKit.EnsureCamera(new Color(0.96f, 0.72f, 0.5f), 5.6f);
            UIKit.AddBackground("title_bg");
            UIKit.EnsureEventSystem();
            var canvas = UIKit.CreateCanvas("UI", 0);

            // ---- タイトル ----
            titleRoot = UIKit.CreateRect("Title", canvas.transform).gameObject;
            UIKit.Stretch((RectTransform)titleRoot.transform);

            var shadow = new Color(0.35f, 0.16f, 0.1f);
            var logo = UIKit.CreateText(titleRoot.transform, "カゴスキ", 180, Color.white, TextAnchor.MiddleCenter, "Logo").WithOutline(shadow, 6f);
            UIKit.Place(logo.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 300f), new Vector2(1400f, 240f));
            var sub = UIKit.CreateText(titleRoot.transform, "〜今日、鹿児島を好きになりました〜", 56, Color.white, TextAnchor.MiddleCenter, "Subtitle").WithOutline(shadow, 4f);
            UIKit.Place(sub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(1400f, 90f));

            var start = UIKit.CreateButton(titleRoot.transform, "はじめる", 48, StartPrologue);
            UIKit.Place((RectTransform)start.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -170f), new Vector2(420f, 100f));

#if !UNITY_WEBGL
            // ブラウザ版では「おわる」は効かないので出さない
            var quit = UIKit.CreateButton(titleRoot.transform, "おわる", 40, Application.Quit, new Color(0.9f, 0.9f, 0.85f));
            UIKit.Place((RectTransform)quit.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -300f), new Vector2(420f, 90f));
#endif

            // ---- プロローグ ----
            var black = UIKit.CreateImage(canvas.transform, Color.black, "Prologue");
            UIKit.Stretch(black.rectTransform);
            prologueRoot = black.gameObject;

            var text = UIKit.CreateText(black.transform, string.Join("\n", PrologueLines), 52, Color.white, TextAnchor.UpperCenter, "Lines");
            text.lineSpacing = 1.4f;
            prologueText = text.rectTransform;
            prologueText.anchorMin = new Vector2(0.5f, 0f);
            prologueText.anchorMax = new Vector2(0.5f, 0f);
            prologueText.pivot = new Vector2(0.5f, 1f);
            prologueText.sizeDelta = new Vector2(1500f, 1200f);
            prologueText.anchoredPosition = Vector2.zero;

            var skip = UIKit.CreateButton(black.transform, "スキップ ▶▶", 32, GoToMain, new Color(1f, 1f, 1f, 0.85f));
            UIKit.Place((RectTransform)skip.transform, new Vector2(1f, 0f), new Vector2(-40f, 40f), new Vector2(300f, 70f));

            prologueRoot.SetActive(false);
        }

        void StartPrologue()
        {
            titleRoot.SetActive(false);
            prologueRoot.SetActive(true);
            scrolling = true;
        }

        void Update()
        {
            if (!scrolling) return;
            var p = prologueText.anchoredPosition;
            p.y += ScrollSpeed * Time.deltaTime;
            prologueText.anchoredPosition = p;
            // 文章がすべて画面の上に抜けたらメインへ
            if (p.y > 1080f + 1200f) GoToMain();
        }

        void GoToMain()
        {
            scrolling = false;
            SceneManager.LoadScene("Main");
        }
    }
}
