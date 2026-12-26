using System;
using UnityEngine;
using UnityEngine.UI;

namespace Kagosuki
{
    /// <summary>
    /// 空き家をたずねたときの画面。家の5か所を調べて、右の「調査ノート」に結果をためる。
    /// ここから、持ち主との話（相談クイズ）、専門家への依頼、提案へ進む。どれをするかは自由。
    /// </summary>
    public class SurveyPanel : MonoBehaviour
    {
        static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        static readonly Color Gray = new Color(0.85f, 0.85f, 0.85f);

        // 家の絵（左上が 0,0）の上に置く、調べる場所のボタン
        static readonly Vector2[] SpotAt =
        {
            new Vector2(330f, 30f), new Vector2(440f, 210f), new Vector2(300f, 330f), new Vector2(60f, 400f), new Vector2(50f, 190f),
        };

        GameBalance balance;
        TimeManager time;
        TownManager town;
        RectTransform window;
        Building current;
        string message;

        public static SurveyPanel Create(Transform canvas, GameBalance b, TimeManager t)
        {
            var dim = UIKit.CreateImage(canvas, new Color(0f, 0f, 0f, 0.6f), "SurveyPanel");
            UIKit.Stretch(dim.rectTransform);
            var p = dim.gameObject.AddComponent<SurveyPanel>();
            p.window = UIKit.CreateWindow(dim.transform, new Vector2(1640f, 976f));
            p.balance = b;
            p.time = t;
            dim.gameObject.SetActive(false);
            return p;
        }

        public void SetTown(TownManager t) => town = t;

        public void Open(Building b, string text = null)
        {
            current = b;
            message = text ?? "家のようすを調べて、どう生かせるかを考えよう。";
            time.Paused = true;
            gameObject.SetActive(true);
            Build();
        }

        void Close()
        {
            gameObject.SetActive(false);
            time.Paused = false;
        }

        /// <summary>今月、あと何か所調べられるか</summary>
        int Left(OwnerData o) => balance.surveyPerMonth - (o.surveyMonth == time.CurrentMonth ? o.surveyCount : 0);

        void Look(SurveySpot s)
        {
            var o = current.Owner;
            if (o.surveyMonth != time.CurrentMonth)
            {
                o.surveyMonth = time.CurrentMonth;
                o.surveyCount = 0;
            }
            o.surveyCount++;
            o.surveyed[(int)s] = true;
            Sound.Play("se_click");
            message = s == SurveySpot.Wall && Survey.NeedsExpert(o) ? "壁に、石綿（アスベスト）のうたがいがある。工事の前に、専門家の調査が必要だ。"
                : s == SurveySpot.Room ? "室内のようすは、持ち主の本当の気持ちを知る手がかりになりそうだ。"
                : Survey.TraitFound(o) && Survey.Finding(current, s).Contains("長所") ? $"この家の長所が見つかった！　「{Survey.TraitLabel(o.trait)}」を生かせる提案はどれだろう。"
                : $"{Survey.Name(s)}を調べて、ノートに書いた。";
            Build();
        }

        void Build()
        {
            UIKit.Clear(window);
            var o = current.Owner;
            int left = Left(o);
            UIKit.CreateTitle(window, $"空き家の調査　{current.Label}", 44);
            Label($"今月 調べられる場所：あと{left}か所", 28, 1000f, 50f, 540f, 64f, UIKit.Pale, TextAnchor.MiddleRight);

            // 左：家の絵と、調べる場所
            var frame = UIKit.CreateImage(window, new Color(0.80f, 0.88f, 0.78f), "HouseFrame").Skin("frame_bubble");
            UIKit.Place(frame.rectTransform, TopLeft, new Vector2(64f, -138f), new Vector2(640f, 520f));
            var house = UIKit.CreateImage(frame.transform, current.CurrentTint, "House");
            house.sprite = current.CurrentSprite;
            house.preserveAspect = true;
            UIKit.Place(house.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(512f, 512f));
            for (int i = 0; i < SpotAt.Length; i++)
            {
                var s = (SurveySpot)i;
                bool done = o.surveyed[i];
                var b = UIKit.CreateButton(frame.transform, done ? $"{Survey.Name(s)} 済" : $"{Survey.Name(s)}？", 28, () => Look(s), done ? Gray : (Color?)null);
                if (done) b.transition = Selectable.Transition.None; // 調べた場所は、うすくせずに読めるようにする
                b.interactable = !done && left > 0;
                UIKit.Place((RectTransform)b.transform, TopLeft, new Vector2(SpotAt[i].x, -SpotAt[i].y), new Vector2(150f, 62f));
            }

            // 右：調査ノート
            var note = UIKit.CreateImage(window, Color.white, "Note").Skin("frame_bubble");
            UIKit.Place(note.rectTransform, TopLeft, new Vector2(724f, -138f), new Vector2(852f, 520f));
            Label($"調査ノート　築{o.buildingAge}年　持ち主：{o.name}（{o.residence}）", 26, 752f, 150f, 800f, 48f, UIKit.Indigo);
            for (int i = 0; i < SpotAt.Length; i++)
            {
                float y = 204f + i * 88f;
                Label(Survey.Name((SurveySpot)i), 28, 752f, y, 90f, 80f, UIKit.Crimson);
                Label(o.surveyed[i] ? Survey.Finding(current, (SurveySpot)i) : "<color=#8a7a70>まだ調べていない</color>", 26, 846f, y, 712f, 80f, UIKit.Ink);
            }

            Label(message, 28, 64f, 664f, 1512f, 62f, UIKit.Indigo, TextAnchor.MiddleCenter);

            // 下：次にすること
            bool talked = o.openedUp, tired = o.quizMonth == time.CurrentMonth;
            Action("持ち主と話す（クイズ）", talked ? "もう本音を聞いた" : tired ? "続きは、来月また話そう" : "正解すると、本当の悩みがわかる。しなくてもよい",
                Resources.Load<Sprite>($"Art/Characters/owner_{o.portrait}"), UIKit.Pink, 0, !talked && !tired, () => town.TalkQuiz(current));
            bool need = Survey.NeedsExpert(o), rich = town.Funds >= balance.asbestosCost;
            Action("専門家に、石綿の調査をたのむ",
                o.asbestosChecked ? "調査は終わっている" : !need ? "壁にうたがいが見つかったら、たのめる" : rich ? $"資金 {balance.asbestosCost}万円　{balance.asbestosMonths}か月かかる" : $"資金が足りない（{balance.asbestosCost}万円）",
                Resources.Load<Sprite>("Art/Icons/stat_achievement"), UIKit.Sky, 1, need && rich, () =>
                {
                    Close();
                    town.RequestAsbestosCheck(current);
                });
            Action("提案を考える", "調べたことと悩みから、合う提案を選ぶ", BuildingArt.Renovated, UIKit.Gold, 2, true, () => town.OpenProposal(current));
            Action("今日は帰る", null, null, null, 3, true, Close, Gray);
        }

        void Action(string label, string sub, Sprite icon, Color? strip, int i, bool on, Action onClick, Color? color = null)
        {
            string text = sub == null ? label : $"{label}\n<size=22><color={UIKit.NoteHex}>{sub}</color></size>";
            var b = UIKit.CreateButton(window, text, 30, () =>
            {
                gameObject.SetActive(false); // 次の画面が、もう一度時間を止める
                onClick();
            }, color);
            b.interactable = on;
            UIKit.Place((RectTransform)b.transform, TopLeft, new Vector2(64f + i % 2 * 767f, -732f - i / 2 * 98f), new Vector2(745f, 92f));
            UIKit.Decorate(b, icon, strip, 68f);
            if (icon != null) UIKit.Stretch(b.GetComponentInChildren<Text>().rectTransform, 120, 10, 16, 2);
        }

        Text Label(string text, int size, float x, float y, float w, float h, Color color, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var t = UIKit.CreateText(window, text, size, color, align);
            t.supportRichText = true;
            UIKit.Place(t.rectTransform, TopLeft, new Vector2(x, -y), new Vector2(w, h));
            return t;
        }
    }
}
