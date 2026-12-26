using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Kagosuki
{
    /// <summary>
    /// 空き家の相談画面。開いている間はゲーム内の時間が止まる。
    /// 左に家と持ち主の情報、中央に持ち主、右の吹き出しに悩み、下に4つの提案を2行2列で並べる。
    /// 成功率は出さない。家の傷みと持ち主の悩みを手がかりに、合う提案をプレイヤーが考える（判定は Judge）。
    /// </summary>
    public class ConsultationPanel : MonoBehaviour
    {
        static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        static readonly Color Gray = new Color(0.85f, 0.85f, 0.85f);
        static readonly Color Blue = new Color(0.7f, 0.82f, 1f);

        GameBalance balance;
        TimeManager time;
        StatsManager stats;
        TownManager town;

        GameObject root;
        RectTransform window;
        Building current;
        bool useSubsidy;

        public bool IsOpen => root != null && root.activeSelf;

        public static ConsultationPanel Create(Transform canvas, GameBalance b, TimeManager t, StatsManager s)
        {
            var dim = UIKit.CreateImage(canvas, new Color(0f, 0f, 0f, 0.6f), "ConsultationPanel");
            UIKit.Stretch(dim.rectTransform);
            var win = UIKit.CreateWindow(dim.transform, new Vector2(1640f, 976f));

            var panel = dim.gameObject.AddComponent<ConsultationPanel>();
            panel.balance = b;
            panel.time = t;
            panel.stats = s;
            panel.root = dim.gameObject;
            panel.window = win;
            dim.gameObject.SetActive(false);
            return panel;
        }

        public void SetTown(TownManager t) => town = t;

        bool typing; // 補助金ボタンで画面を作り直したときは、文字を流し直さない
        string hint = ""; // 相談クイズの結果のひとこと

        public void Open(Building b, string hintText = "")
        {
            current = b;
            hint = hintText;
            useSubsidy = false;
            time.Paused = true;
            root.SetActive(true);
            Sound.Play("se_click");
            typing = true;
            BuildConsultation();
        }

        void Close()
        {
            StopAllCoroutines();
            root.SetActive(false);
            current = null;
            time.Paused = false;
            town.RecalcMeter();
        }

        // ===== 部品 =====

        void Clear() => UIKit.Clear(window);

        Text Label(string text, int size, float x, float y, float w, float h, Color? color = null, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var t = UIKit.CreateText(window, text, size, color ?? UIKit.Ink, align);
            t.supportRichText = true;
            UIKit.Place(t.rectTransform, TopLeft, new Vector2(x, -y), new Vector2(w, h));
            return t;
        }

        Button AddButton(string label, int size, float x, float y, float w, float h, System.Action onClick, Color? bg = null)
        {
            var b = UIKit.CreateButton(window, label, size, onClick, bg);
            UIKit.Place((RectTransform)b.transform, TopLeft, new Vector2(x, -y), new Vector2(w, h));
            return b;
        }

        Image Picture(Sprite s, float x, float y, float size, Color? tint = null)
        {
            var img = UIKit.CreateImage(window, tint ?? Color.white, "Picture");
            img.sprite = s;
            img.preserveAspect = true;
            UIKit.Place(img.rectTransform, TopLeft, new Vector2(x, -y), new Vector2(size, size));
            return img;
        }

        /// <summary>中央の持ち主。わからないときは「？」を出す</summary>
        RectTransform Portrait(OwnerData o)
        {
            var bg = UIKit.CreateImage(window, Color.white, "PortraitFrame").Skin("frame_bubble");
            UIKit.Place(bg.rectTransform, TopLeft, new Vector2(630f, -132f), new Vector2(320f, 312f));
            var face = o.known ? Resources.Load<Sprite>($"Art/Characters/owner_{o.portrait}") : null;
            if (face == null)
            {
                var q = UIKit.CreateText(bg.transform, "？", 160, UIKit.Ink, TextAnchor.MiddleCenter);
                UIKit.Stretch(q.rectTransform);
                return q.rectTransform;
            }
            var img = UIKit.CreateImage(bg.transform, Color.white, "Portrait");
            img.sprite = face;
            img.preserveAspect = true;
            UIKit.Stretch(img.rectTransform, 12, 12, 12, 12);
            return img.rectTransform;
        }

        /// <summary>右の吹き出し</summary>
        void Bubble(string text)
        {
            var bubble = UIKit.CreateImage(window, Color.white, "Bubble").Skin("frame_bubble");
            UIKit.Place(bubble.rectTransform, TopLeft, new Vector2(970f, -132f), new Vector2(610f, 312f));
            var t = UIKit.CreateText(bubble.transform, text, 32, UIKit.Ink);
            t.supportRichText = true;
            UIKit.Stretch(t.rectTransform, 30, 20, 30, 20);
            if (typing) t.Type();
        }

        // ===== 相談 =====

        void BuildConsultation()
        {
            Clear();
            var o = current.Owner;

            UIKit.CreateTitle(window, $"空き家の相談　{current.Label}", 44);

            string damage = new string('■', current.Damage) + new string('□', 3 - current.Damage);
            string who = o.known ? $"持ち主：{o.name}\n{o.age}歳・{o.residence}" : "持ち主：不明";
            string warn = current.Collapsed ? "\n<color=#c0392b>【倒壊している】</color>" : "";
            if (o.asbestosChecked || current.Collapsed) warn += o.asbestos ? "\n<color=#c0392b>石綿（アスベスト）あり</color>" : "\n石綿（アスベスト）なし";
            else if (Survey.NeedsExpert(o)) warn += "\n<color=#c0392b>石綿のうたがい（専門家の調査がまだ）</color>";
            else if (o.known && !o.surveyed[(int)SurveySpot.Wall]) warn += "\n石綿：壁をまだ調べていない";
            if (Survey.TraitFound(o)) warn += $"\n<color=#2f7d46>長所：{Survey.TraitLabel(o.trait)}</color>";
            Picture(current.CurrentSprite, 64f, 128f, 172f, current.CurrentTint);
            Label($"築{o.buildingAge}年\n傷み：{damage}", 28, 256f, 132f, 370f, 150f);
            Label(who + warn, 28, 64f, 296f, 560f, 160f);
            Portrait(o);

            if (!o.known)
            {
                Bubble("持ち主がわからない。\n相続登記がされていないのかもしれない。\n\nまずは市役所で、登記をたどって持ち主をさがそう。");
                AddButton("市役所へ行く", 34, 400f, 560f, 800f, 100f, () =>
                {
                    Close();
                    town.OpenCityHall();
                }, Blue);
                AddButton("今日は帰る", 30, 580f, 860f, 480f, 68f, Close, Gray);
                return;
            }

            var concern = o.VisibleConcern;
            Bubble($"{Texts.ConcernLine(concern)}\n\n<size=26>{(o.revealed ? "本当の悩み" : "悩み")}：<color=#b3472a>{Texts.ConcernLabel(concern)}</color></size>");

            // 提案の後押し
            bool talk = concern == Concern.Inheritance && !o.familyAgreed;
            var sub = AddButton($"補助金を紹介する：{(useSubsidy ? "する" : "しない")}（残り{stats.Subsidies}）", 28, 64f, 512f, talk ? 745f : 1512f, 62f, () =>
            {
                useSubsidy = !useSubsidy;
                Sound.Play("se_click");
                typing = false;
                BuildConsultation();
            }, useSubsidy ? new Color(0.75f, 0.9f, 0.7f) : new Color(0.9f, 0.9f, 0.85f));
            sub.interactable = useSubsidy || stats.Subsidies > 0;
            if (talk)
            {
                AddButton($"先に、家族の話し合いの場をつくる（{balance.familyTalkMonths}か月）", 28, 831f, 512f, 745f, 62f, () =>
                {
                    town.RequestFamilyTalk(current);
                    Close();
                }, Blue);
            }

            // 4つの提案（2行2列）
            Label($"<color=#b3472a>{hint}</color>　この家と持ち主に、いちばん合う提案は？", 28, 64f, 456f, 1512f, 50f, UIKit.Indigo, TextAnchor.MiddleCenter);
            int i = 0;
            foreach (Proposal p in System.Enum.GetValues(typeof(Proposal)))
            {
                var proposal = p;
                bool blocked = !current.Collapsed && Survey.IsWork(p) && Survey.NeedsExpert(o);
                string note = blocked ? "先に、専門家の石綿の調査が必要" : Survey.Fits(o, p) ? $"「{Survey.TraitLabel(o.trait)}」を生かせそう" : Texts.ProposalNote(p);
                var btn = AddButton($"{Texts.ProposalLabel(p)}\n<size=22><color={UIKit.NoteHex}>{note}</color></size>", 32,
                    64f + i % 2 * 767f, 584f + i / 2 * 130f, 745f, 120f,
                    () => ShowResult(town.Propose(current, proposal, useSubsidy)));
                UIKit.Decorate(btn,
                    p == Proposal.Renovate ? BuildingArt.Renovated : p == Proposal.Reuse ? BuildingArt.Facility
                        : p == Proposal.FindUser ? Resources.Load<Sprite>("Art/Icons/stat_newcomer") : BuildingArt.Plaza,
                    p == Proposal.Renovate ? UIKit.Gold : p == Proposal.Reuse ? UIKit.Crimson : p == Proposal.FindUser ? UIKit.Sky : new Color32(0x24, 0x87, 0x30, 255), 88f);
                UIKit.Stretch(btn.GetComponentInChildren<Text>().rectTransform, 132, 10, 16, 2);
                btn.interactable = !blocked && (!current.Collapsed || p == Proposal.Demolish);
                i++;
            }

            if (current.Collapsed)
            {
                AddButton("今日は帰る", 30, 580f, 856f, 480f, 68f, Close, Gray);
                return;
            }
            var house = current;
            AddButton("調査にもどる", 30, 330f, 856f, 480f, 68f, () =>
            {
                Close();
                town.OpenSurvey(house);
            }, Blue);
            AddButton("今日は帰る", 30, 830f, 856f, 480f, 68f, Close, Gray);
        }

        void ShowResult(TownManager.ConsultResult r)
        {
            Clear();
            typing = true;
            var o = current.Owner;
            bool ok = r.verdict != Verdict.Wrong;
            Label(r.title ?? (r.verdict == Verdict.Best ? "◎ ぴったりの提案！" : ok ? "○ 悪くない提案" : "× 今は、合わなかった……"), 48, 64f, 48f, 1500f, 70f,
                ok ? new Color(0.2f, 0.5f, 0.25f) : new Color(0.65f, 0.2f, 0.15f));

            // 家の見た目の変化（左）、持ち主（中央）、返事（右）
            Picture(current.CurrentSprite, 170f, 124f, 320f, current.CurrentTint);
            var face = Portrait(o);
            Bubble(r.line);
            Label(r.detail, 32, 90f, 470f, 1460f, 360f, null, TextAnchor.MiddleCenter).Type(0.8f);
            AddButton("町にもどる", 32, 580f, 846f, 480f, 76f, Close);

            Sound.Play(ok ? "se_success" : "se_fail");
            StartCoroutine(React(face, ok));
        }

        /// <summary>成功ならうれしそうにはね、失敗なら首をふる</summary>
        IEnumerator React(RectTransform face, bool happy)
        {
            var home = face.anchoredPosition;
            for (float t = 0f; t < 1.2f && face != null; t += Time.unscaledDeltaTime)
            {
                float k = 1f - t / 1.2f;
                face.anchoredPosition = home + (happy
                    ? new Vector2(0f, Mathf.Abs(Mathf.Sin(t * 10f)) * 26f * k)
                    : new Vector2(Mathf.Sin(t * 18f) * 14f * k, 0f));
                yield return null;
            }
            if (face != null) face.anchoredPosition = home;
        }
    }
}
