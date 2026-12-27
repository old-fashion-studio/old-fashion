using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Kagosuki
{
    /// <summary>
    /// 写真アルバムのような本。左のページに絵、右のページに文章を出し、めくって読む。
    /// 画面のクリック・ボタン・左右の矢印キーで動かす。最後のページの次で onFinish を呼ぶ。
    /// </summary>
    public class AlbumBook : MonoBehaviour
    {
        public struct Page
        {
            public string picture; // Resources/Art/Prologue/ の絵の名前
            public string title;
            public string body;
        }

        const float HalfTurn = 0.22f; // 半分めくるのにかかる秒数
        static readonly Vector2 PageSize = new Vector2(820f, 800f);

        Page[] pages;
        Action onFinish;
        string finishLabel; // 最後のページのボタン
        RectTransform book;
        RectTransform left, right; // 今見えている左右のページ
        Button back;
        Text nextLabel;
        int index;
        bool turning;

        public static AlbumBook Create(Transform canvas, Page[] pages, Action onFinish, string finishLabel)
        {
            var bg = UIKit.CreateImage(canvas, new Color32(0x3A, 0x22, 0x1A, 255), "Album");
            UIKit.Stretch(bg.rectTransform);
            var a = bg.gameObject.AddComponent<AlbumBook>();
            a.pages = pages;
            a.onFinish = onFinish;
            a.finishLabel = finishLabel;

            // 画面のどこをクリックしても、次のページへ
            var click = bg.gameObject.AddComponent<Button>();
            click.transition = Selectable.Transition.None;
            click.navigation = new Navigation { mode = Navigation.Mode.None };
            click.onClick.AddListener(a.Next);

            // 本の表紙（切子紅に金のふち）
            var edge = Box(bg.transform, UIKit.Gold, "CoverEdge", new Vector2(1716f, 856f), new Vector2(0f, 30f));
            var cover = Box(edge.transform, new Color32(0x7E, 0x0C, 0x30, 255), "Cover", new Vector2(1704f, 844f), Vector2.zero);
            a.book = cover.rectTransform;

            a.left = a.BuildLeft(0);
            a.right = a.BuildRight(0);

            a.back = UIKit.CreateButton(bg.transform, "◀ もどる", 32, a.Back);
            UIKit.Place((RectTransform)a.back.transform, new Vector2(0f, 0f), new Vector2(110f, 34f), new Vector2(300f, 78f));
            var next = UIKit.CreateButton(bg.transform, "次へ ▶", 32, a.Next);
            UIKit.Place((RectTransform)next.transform, new Vector2(1f, 0f), new Vector2(-110f, 34f), new Vector2(380f, 78f));
            a.nextLabel = next.GetComponentInChildren<Text>();
            var skip = UIKit.CreateButton(bg.transform, "スキップ ▶▶", 28, onFinish, new Color(1f, 1f, 1f, 0.9f));
            UIKit.Place((RectTransform)skip.transform, new Vector2(1f, 1f), new Vector2(-24f, -12f), new Vector2(260f, 62f));
            var guide = UIKit.CreateText(bg.transform, "クリックか ← → キーで、ページをめくる", 26, UIKit.Pale, TextAnchor.MiddleCenter, "Guide");
            UIKit.Place(guide.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(800f, 60f));
            a.UpdateButtons();
            return a;
        }

        static Image Box(Transform parent, Color c, string name, Vector2 size, Vector2 pos)
        {
            var img = UIKit.CreateImage(parent, c, name);
            img.raycastTarget = false;
            UIKit.Place(img.rectTransform, new Vector2(0.5f, 0.5f), pos, size);
            return img;
        }

        /// <summary>本のまん中（とじ目）を軸にした、1枚の紙</summary>
        RectTransform Paper(bool isLeft)
        {
            var img = UIKit.CreateImage(book, Color.white, isLeft ? "Left" : "Right");
            img.raycastTarget = false;
            img.sprite = Resources.Load<Sprite>("Art/Prologue/paper");
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(isLeft ? 1f : 0f, 0.5f);
            rt.sizeDelta = PageSize;
            rt.anchoredPosition = Vector2.zero;
            // とじ目のかげ
            var shade = UIKit.CreateImage(rt, new Color(0.35f, 0.2f, 0.1f, 0.16f), "Shade");
            shade.raycastTarget = false;
            UIKit.Place(shade.rectTransform, new Vector2(isLeft ? 1f : 0f, 0.5f), Vector2.zero, new Vector2(26f, PageSize.y));
            return rt;
        }

        RectTransform BuildLeft(int n)
        {
            var paper = Paper(true);
            Box(paper, new Color(0.3f, 0.18f, 0.1f, 0.25f), "PhotoShadow", new Vector2(752f, 560f), new Vector2(6f, 2f));
            var photo = Box(paper, Color.white, "Photo", new Vector2(752f, 560f), new Vector2(-2f, 10f));
            var img = Box(photo.transform, Color.white, "Picture", new Vector2(720f, 528f), Vector2.zero);
            img.sprite = Resources.Load<Sprite>("Art/Prologue/" + pages[n].picture);
            // 写真の角をとめる、三角の台紙のかわりの小さな紙
            foreach (var c in new[] { new Vector2(-1, 1), new Vector2(1, 1), new Vector2(-1, -1), new Vector2(1, -1) })
            {
                var tape = Box(photo.transform, UIKit.Gold, "Corner", new Vector2(74f, 26f), new Vector2(c.x * 368f, c.y * 272f));
                tape.rectTransform.localRotation = Quaternion.Euler(0f, 0f, c.x * c.y < 0 ? 45f : -45f);
            }
            var no = UIKit.CreateText(paper, $"{n + 1} / {pages.Length}", 26, new Color32(0xA8, 0x71, 0x38, 255), TextAnchor.MiddleCenter, "Number");
            UIKit.Place(no.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(300f, 40f));
            return paper;
        }

        RectTransform BuildRight(int n)
        {
            var paper = Paper(false);
            var title = UIKit.CreateText(paper, pages[n].title, 44, UIKit.Crimson, TextAnchor.MiddleLeft, "Title");
            UIKit.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(10f, -56f), new Vector2(690f, 70f));
            var line = UIKit.CreateImage(paper, UIKit.Gold, "Line");
            line.raycastTarget = false;
            UIKit.Place(line.rectTransform, new Vector2(0.5f, 1f), new Vector2(10f, -134f), new Vector2(690f, 4f));
            var body = UIKit.CreateText(paper, pages[n].body, 34, UIKit.Ink, TextAnchor.UpperLeft, "Body");
            body.supportRichText = true;
            body.lineSpacing = 1.35f;
            UIKit.Place(body.rectTransform, new Vector2(0.5f, 1f), new Vector2(10f, -166f), new Vector2(690f, 600f));
            return paper;
        }

        void UpdateButtons()
        {
            back.gameObject.SetActive(index > 0);
            nextLabel.text = index + 1 < pages.Length ? "次へ ▶" : finishLabel;
        }

        public void Next()
        {
            if (turning) return;
            if (index + 1 >= pages.Length) onFinish();
            else StartCoroutine(Turn(index + 1, true));
        }

        public void Back()
        {
            if (!turning && index > 0) StartCoroutine(Turn(index - 1, false));
        }

        void Update()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.rightArrowKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) Next();
            else if (kb.leftArrowKey.wasPressedThisFrame) Back();
#endif
        }

        /// <summary>めくる紙が、とじ目まで細くなってから、反対側へ広がる</summary>
        IEnumerator Turn(int to, bool forward)
        {
            turning = true;
            Sound.Play("se_page");
            var newLeft = BuildLeft(to);
            var newRight = BuildRight(to);
            // めくられる紙・めくった先の紙と、その下に見えるページ
            var lift = forward ? right : left;
            var land = forward ? newLeft : newRight;
            var under = forward ? newRight : newLeft;
            var covered = forward ? left : right;
            under.SetAsFirstSibling();
            land.localScale = new Vector3(0f, 1f, 1f);
            land.SetAsLastSibling();

            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / HalfTurn)
            {
                lift.localScale = new Vector3(Mathf.Cos(t * Mathf.PI / 2f), 1f, 1f);
                yield return null;
            }
            lift.gameObject.SetActive(false);
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / HalfTurn)
            {
                land.localScale = new Vector3(Mathf.Sin(t * Mathf.PI / 2f), 1f, 1f);
                yield return null;
            }
            land.localScale = Vector3.one;
            Destroy(lift.gameObject);
            Destroy(covered.gameObject);
            left = newLeft;
            right = newRight;
            index = to;
            turning = false;
            UpdateButtons();
        }
    }
}
