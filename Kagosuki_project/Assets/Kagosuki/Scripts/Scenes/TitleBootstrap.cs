using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Kagosuki
{
    /// <summary>タイトル画面（はじめから・つづきから）と、文章がゆっくり流れるプロローグ</summary>
    public class TitleBootstrap : MonoBehaviour
    {
        // 文章を変えたいときは、ここを書きかえる。空の行は、間をあけるところ
        static readonly string[] PrologueLines =
        {
            "薩摩川内市で生まれた私は、",
            "子どもの頃、祖母の家でよく過ごした。",
            "",
            "夏は縁側で、あつあつのさつま揚げ。",
            "秋には、近所の人に手を引かれて",
            "大綱引を見に行った。",
            "",
            "私は、この町が大好きだった。",
            "",
            "",
            "進学で町を出て、私は20歳になった。",
            "祖母が亡くなり、あの家を",
            "私が相続することになった。",
            "",
            "久しぶりに歩く、夕方の商店街。",
            "シャッターの下りた店。暗い窓。",
            "「こんなに、静かだったっけ……」",
            "",
            "",
            "祖母の家で、古い日記を見つけた。",
            "最後のページには、こうあった。",
            "",
            "<color=#FDD66D>「となりの家も、空き家になった。</color>",
            "<color=#FDD66D>この通りに、また人の声がもどりますように」</color>",
            "",
            "",
            "この5年で、薩摩川内市の人口は",
            "約5,000人減った。",
            "鹿児島県の「使い道のない空き家」の割合は",
            "13.6％。全国1位。",
            "",
            "明かりの消えた家の一軒一軒に、",
            "手放せない理由や、動けない事情がある。",
            "",
            "",
            "まずは、祖母の家に明かりを灯そう。",
            "そして5年で、みんなが",
            "暮らし続けたいと思える町にしたい。",
            "",
            "この町を、もう一度好きになれる町に。",
        };

        const float ScrollSpeed = 72f; // 1秒に流れる長さ。大きくすると速い
        const float FastSpeed = 360f;  // 押している間の速さ

        GameObject titleRoot, prologueRoot;
        RectTransform prologueText;
        float textHeight;
        bool scrolling;

        void Start()
        {
            UIKit.EnsureCamera(new Color(0.96f, 0.72f, 0.5f), 5.6f);
            UIKit.AddBackground("title_bg");
            UIKit.EnsureEventSystem();
            Sound.PlayBgm("bgm_title");
            var canvas = UIKit.CreateCanvas("UI", 0);

            // ---- タイトル ----
            titleRoot = UIKit.CreateRect("Title", canvas.transform).gameObject;
            UIKit.Stretch((RectTransform)titleRoot.transform);
            var center = new Vector2(0.5f, 0.5f);
            var shadow = new Color(0.35f, 0.16f, 0.1f);
            var logo = UIKit.CreateText(titleRoot.transform, "カゴスキ", 180, Color.white, TextAnchor.MiddleCenter, "Logo").WithOutline(shadow, 6f);
            UIKit.Place(logo.rectTransform, center, new Vector2(0f, 300f), new Vector2(1400f, 240f));
            var sub = UIKit.CreateText(titleRoot.transform, "〜今日、鹿児島を好きになりました〜", 56, Color.white, TextAnchor.MiddleCenter, "Subtitle").WithOutline(shadow, 4f);
            UIKit.Place(sub.rectTransform, center, new Vector2(0f, 150f), new Vector2(1400f, 90f));

            var start = UIKit.CreateButton(titleRoot.transform, "はじめから", 46, StartPrologue);
            UIKit.Place((RectTransform)start.transform, center, new Vector2(0f, -120f), new Vector2(520f, 116f));

            var save = SaveSystem.Read();
            var resume = UIKit.CreateButton(titleRoot.transform,
                $"つづきから\n<size=26><color={UIKit.NoteHex}>{(save != null ? $"{Texts.MonthLabel(save.month)}　魅力度 {save.attraction}" : "まだ保存したデータがない")}</color></size>", 46, () =>
                {
                    Sound.Play("se_click");
                    SaveSystem.Pending = save;
                    SceneManager.LoadScene("Main");
                });
            resume.interactable = save != null;
            var tint = resume.colors;
            tint.disabledColor = new Color(0.66f, 0.63f, 0.6f, 1f); // 選べないときも、文字は読めるように
            resume.colors = tint;
            UIKit.Place((RectTransform)resume.transform, center, new Vector2(0f, -262f), new Vector2(520f, 124f));

            // ---- プロローグ ----
            var black = UIKit.CreateImage(canvas.transform, Color.black, "Prologue");
            UIKit.Stretch(black.rectTransform);
            prologueRoot = black.gameObject;
            var text = UIKit.CreateText(black.transform, string.Join("\n", PrologueLines), 48, Color.white, TextAnchor.UpperCenter, "Lines");
            text.supportRichText = true;
            text.lineSpacing = 1.6f;
            prologueText = text.rectTransform;
            UIKit.Place(prologueText, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(1600f, 100f));
            prologueText.pivot = new Vector2(0.5f, 1f);
            textHeight = text.preferredHeight;

            var skip = UIKit.CreateButton(black.transform, "スキップ ▶▶", 32, GoToMain, new Color(1f, 1f, 1f, 0.85f));
            UIKit.Place((RectTransform)skip.transform, new Vector2(1f, 0f), new Vector2(-40f, 40f), new Vector2(300f, 70f));
            var guide = UIKit.CreateText(black.transform, "画面を押している間は、速く流れる", 24, new Color(1f, 1f, 1f, 0.6f), TextAnchor.MiddleLeft, "Guide");
            UIKit.Place(guide.rectTransform, Vector2.zero, new Vector2(40f, 40f), new Vector2(560f, 60f));
            prologueRoot.SetActive(false);
        }

        void StartPrologue()
        {
            Sound.Play("se_click");
            SaveSystem.Pending = null;
            titleRoot.SetActive(false);
            prologueRoot.SetActive(true);
            prologueText.anchoredPosition = new Vector2(0f, 200f); // 画面の下から、すぐ見えはじめるように
            scrolling = true;
        }

        static bool Held()
        {
#if ENABLE_INPUT_SYSTEM
            return (Pointer.current != null && Pointer.current.press.isPressed) || (Keyboard.current != null && Keyboard.current.spaceKey.isPressed);
#else
            return Input.GetMouseButton(0) || Input.GetKey(KeyCode.Space);
#endif
        }

        void Update()
        {
            if (!scrolling) return;
            prologueText.anchoredPosition += new Vector2(0f, (Held() ? FastSpeed : ScrollSpeed) * Mathf.Min(Time.deltaTime, 0.1f));
            float screen = ((RectTransform)prologueRoot.transform).rect.height;
            if (prologueText.anchoredPosition.y > screen + textHeight) GoToMain(); // 最後の行が上へ消えたら、町へ
        }

        void GoToMain()
        {
            if (!scrolling) return;
            scrolling = false;
            SceneManager.LoadScene("Main");
        }
    }
}
