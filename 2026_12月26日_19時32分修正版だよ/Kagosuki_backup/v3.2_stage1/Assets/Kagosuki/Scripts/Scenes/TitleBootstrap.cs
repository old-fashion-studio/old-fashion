using UnityEngine;
using UnityEngine.SceneManagement;

namespace Kagosuki
{
    /// <summary>タイトル画面と、アルバムをめくるプロローグ</summary>
    public class TitleBootstrap : MonoBehaviour
    {
        // 文章を変えたいときは、ここを書きかえる。絵は Resources/Art/Prologue/
        static readonly AlbumBook.Page[] Prologue =
        {
            new AlbumBook.Page
            {
                picture = "page1", title = "祖母の家",
                body = "薩摩川内市で生まれた私は、\n子どもの頃、祖母の家でよく過ごした。\n\n夏は縁側で、あつあつのさつま揚げ。\n秋には、近所の人に手を引かれて\n大綱引を見に行った。\n\n私は、この町が大好きだった。",
            },
            new AlbumBook.Page
            {
                picture = "page2", title = "久しぶりの町",
                body = "進学で町を出て、私は20歳になった。\n\n祖母が亡くなり、あの家を\n私が相続することになった。\n\n久しぶりに歩く、夕方の商店街。\nシャッターの下りた店。暗い窓。\n\n「こんなに、静かだったっけ……」",
            },
            new AlbumBook.Page
            {
                picture = "page3", title = "写真と日記",
                body = "祖母の家で、古い写真と日記を見つけた。\n写真の中で、祖母と私が笑っている。\n\n日記の最後のページには、こうあった。\n\n<color=#B70C2E>「となりの家も、空き家になった。\n　この通りに、また人の声が\n　もどりますように」</color>",
            },
            new AlbumBook.Page
            {
                picture = "page4", title = "明かりの消えた家",
                body = "調べてみて、初めて知った。\n\nこの5年で、薩摩川内市の人口は\n約5,000人減った。\n鹿児島県の「使い道のない空き家」の\n割合は13.6％。全国1位。\n\n明かりの消えた家の一軒一軒に、\n手放せない理由や、\n動けない事情がある。",
            },
            new AlbumBook.Page
            {
                picture = "page5", title = "私にできること",
                body = "くわしいことは、まだわからない。\nでも、祖母が好きだったこの町を、\nこのままにはしたくない。\n\nまずは、祖母の家に明かりを灯そう。\nそして5年で、みんなが\n暮らし続けたいと思える町にしたい。\n\nこの町を、もう一度\n好きになれる町に。",
            },
        };

        GameObject titleRoot;
        Canvas canvas;

        void Start()
        {
            UIKit.EnsureCamera(new Color(0.96f, 0.72f, 0.5f), 5.6f);
            UIKit.AddBackground("title_bg");
            UIKit.EnsureEventSystem();
            Sound.PlayBgm("bgm_title");
            canvas = UIKit.CreateCanvas("UI", 0);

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
        }

        void StartPrologue()
        {
            Sound.Play("se_page");
            titleRoot.SetActive(false);
            AlbumBook.Create(canvas.transform, Prologue, () => SceneManager.LoadScene("Main"));
        }
    }
}
