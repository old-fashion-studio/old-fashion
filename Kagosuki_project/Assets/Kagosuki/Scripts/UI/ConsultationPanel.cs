using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Kagosuki
{
    /// <summary>
    /// 空き家の相談画面。家・持ち主・悩みを読んで、合う提案を1つえらぶ。それだけで終わる。
    /// 合っていれば画面を閉じて、町がどう変わったかを見せる（ChangeShow）。
    /// 合わなければ、その場で理由がわかり、もう一度えらべる（2回外すと、日を改める）。
    /// 提案の数は、慣れるにつれて 2 → 3 → 4 とふえる。
    /// </summary>
    public class ConsultationPanel : MonoBehaviour
    {
        const int MaxMisses = 2;
        static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        static readonly Color Gray = new Color(0.85f, 0.85f, 0.85f);

        GameBalance balance;
        TimeManager time;
        StatsManager stats;
        TownManager town;

        RectTransform window;
        Building current;
        int misses;
        readonly HashSet<Proposal> tried = new HashSet<Proposal>();
        string reply;  // 提案が合わなかったときの、持ち主の返事

        public bool IsOpen => gameObject.activeSelf;
        public Building Current => current;

        public static ConsultationPanel Create(Transform canvas, GameBalance b, TimeManager t, StatsManager s)
        {
            var dim = UIKit.CreateImage(canvas, new Color(0f, 0f, 0f, 0.6f), "ConsultationPanel");
            UIKit.Stretch(dim.rectTransform);
            var panel = dim.gameObject.AddComponent<ConsultationPanel>();
            panel.window = UIKit.CreateWindow(dim.transform, new Vector2(1560f, 860f));
            (panel.balance, panel.time, panel.stats) = (b, t, s);
            dim.gameObject.SetActive(false);
            return panel;
        }

        public void SetTown(TownManager t) => town = t;

        public void Open(Building b)
        {
            current = b;
            misses = 0;
            tried.Clear();
            reply = null;
            time.Paused = true;
            gameObject.SetActive(true);
            Build(true);
        }

        void Close()
        {
            StopAllCoroutines();
            gameObject.SetActive(false);
            current = null;
            time.Paused = false;
        }

        // ===== 部品 =====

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

        // ===== 画面 =====

        void Build(bool typing)
        {
            UIKit.Clear(window);
            var o = current.Owner;
            UIKit.CreateTitle(window, $"空き家の相談　{current.Label}", 42);

            // 左：家と、わかっていること（大事なことだけ）
            var house = UIKit.CreateImage(window, current.CurrentTint, "House");
            house.sprite = current.CurrentSprite;
            house.preserveAspect = true;
            UIKit.Place(house.rectTransform, TopLeft, new Vector2(60f, -134f), new Vector2(230f, 230f));
            string state = current.Collapsed ? "<color=#c0392b>倒壊している</color>"
                : current.Damage >= 2 ? "<color=#c0392b>傷みがひどい。もう直せない</color>" : current.Damage == 1 ? "少し傷んでいる" : "まだ、きれい";
            if (Survey.TraitFound(o)) state += $"\n<color=#2f7d46>長所：{Survey.TraitLabel(o.trait)}</color>";
            if (o.asbestosChecked && o.asbestos) state += "\n<color=#c0392b>石綿あり</color>";
            Label(state, 26, 60f, 364f, 350f, 110f, null, TextAnchor.UpperLeft);

            // 中央：持ち主
            var bg = UIKit.CreateImage(window, Color.white, "PortraitFrame").Skin("frame_bubble");
            UIKit.Place(bg.rectTransform, TopLeft, new Vector2(420f, -138f), new Vector2(250f, 250f));
            var face = o.known ? Resources.Load<Sprite>($"Art/Characters/owner_{o.portrait}") : null;
            if (face != null)
            {
                var img = UIKit.CreateImage(bg.transform, Color.white, "Portrait");
                img.sprite = face;
                img.preserveAspect = true;
                UIKit.Stretch(img.rectTransform, 12, 12, 12, 12);
            }
            else UIKit.Stretch(UIKit.CreateText(bg.transform, "？", 130, UIKit.Ink, TextAnchor.MiddleCenter).rectTransform);
            Label(o.known ? $"{o.name}\n<size=22>{o.residence}</size>" : "持ち主は不明", 28, 420f, 392f, 250f, 76f, null, TextAnchor.MiddleCenter);

            // 右：話していること
            var bubble = UIKit.CreateImage(window, reply != null ? new Color(1f, 0.93f, 0.9f) : Color.white, "Bubble").Skin("frame_bubble");
            UIKit.Place(bubble.rectTransform, TopLeft, new Vector2(690f, -138f), new Vector2(810f, 326f));
            string say = !o.known ? "登記がされていなくて、だれの家かわからない。\n\n市役所にたのむと、記録をたどって\n持ち主をさがしてくれる。"
                : reply ?? $"{Texts.ConcernLine(o.VisibleConcern)}\n\n<color=#b3472a>{(o.revealed ? "本当の悩み" : "悩み")}：{Texts.ConcernLabel(o.VisibleConcern)}</color>";
            var t = UIKit.CreateText(bubble.transform, say, 32, UIKit.Ink);
            t.supportRichText = true;
            UIKit.Stretch(t.rectTransform, 34, 20, 30, 20);
            if (typing) t.Type();
            if (reply != null) StartCoroutine(Shake(bg.rectTransform));

            if (o.known && misses < MaxMisses) BuildChoices(o);
            else if (!o.known)
                AddButton($"市役所に、持ち主をさがしてもらう（{balance.ownerSearchMonths}か月）", 34, 330f, 540f, 900f, 110f, () =>
                {
                    var b = current;
                    Close();
                    town.RequestOwnerSearch(b);
                }, UIKit.Gold);

            // 本音や石綿がからむようになってから使う、1クリックの調査
            bool research = o.known && Goals.Step >= Goals.ForResearch && !current.Collapsed && misses < MaxMisses && !o.surveyed[(int)SurveySpot.Room];
            if (research)
            {
                bool rich = town.Funds >= balance.researchCost;
                var b = AddButton($"くわしく調べる（資金 {balance.researchCost}万円）", 28, 230f, 762f, 540f, 64f, () =>
                {
                    town.Research(current);
                    Build(true);
                }, new Color(0.7f, 0.82f, 1f));
                b.interactable = rich;
            }
            AddButton(misses < MaxMisses ? "あとにする" : "町にもどる", 28, research ? 790f : 510f, 762f, 540f, 64f, Close, Gray);
        }

        void BuildChoices(OwnerData o)
        {
            Label(misses == 0 ? "この人と家に、合う提案は？" : "ほかの提案を、えらんでみよう", 28, 60f, 474f, 1440f, 40f, UIKit.Indigo, TextAnchor.MiddleCenter);
            var list = new List<Proposal>();
            if (current.Collapsed) list.Add(Proposal.Demolish);
            else
            {
                if (town.Solved >= 2 || Goals.Step > 2) list.Add(Proposal.Renovate);
                if (town.Solved >= 1) list.Add(Proposal.Reuse);
                list.Add(Proposal.FindUser);
                list.Add(Proposal.Demolish);
            }
            // 相続でもめている家は、まず話し合い。「施設」のかわりに出す
            bool talk = o.VisibleConcern == Concern.Inheritance && !o.familyAgreed && !current.Collapsed;

            const float w = 710f, h = 112f;
            for (int i = 0; i < list.Count; i++)
            {
                var p = list[i];
                float x = list.Count == 1 ? 425f : list.Count == 3 && i == 2 ? 425f : 60f + i % 2 * 730f, y = 520f + i / 2 * 118f;
                if (talk && p == Proposal.Reuse)
                {
                    var tb = AddButton($"家族の話し合いの場をつくる\n<size=22><color={UIKit.NoteHex}>みんなで決める（{balance.familyTalkMonths}か月）</color></size>", 30, x, y, w, h, () =>
                    {
                        var b = current;
                        Close();
                        town.RequestFamilyTalk(b);
                    });
                    Icon(tb, Resources.Load<Sprite>("Art/Icons/stat_exchange"), UIKit.Pink);
                    continue;
                }
                bool sub = town.NeedsSubsidy(current, p), noSub = sub && stats.Subsidies == 0;
                string note = noSub ? "補助金の枠がない（市役所で申請できる）" : sub ? $"安全な広場になる　補助金を使う（のこり{stats.Subsidies}）"
                    : Survey.Fits(o, p) ? $"「{Survey.TraitLabel(o.trait)}」を生かせそう" : Texts.ProposalNote(p);
                var btn = AddButton($"{Texts.ProposalLabel(p)}\n<size=22><color={UIKit.NoteHex}>{note}</color></size>", 30, x, y, w, h, () => Choose(p));
                Icon(btn, p == Proposal.Renovate ? BuildingArt.Renovated : p == Proposal.Reuse ? BuildingArt.Facility
                        : p == Proposal.FindUser ? Resources.Load<Sprite>("Art/Icons/stat_newcomer") : BuildingArt.Plaza,
                    p == Proposal.Renovate ? UIKit.Gold : p == Proposal.Reuse ? UIKit.Crimson : p == Proposal.FindUser ? UIKit.Sky : new Color32(0x24, 0x87, 0x30, 255));
                btn.interactable = !noSub && !tried.Contains(p);
            }
        }

        static void Icon(Button b, Sprite s, Color strip)
        {
            UIKit.Decorate(b, s, strip, 80f);
            UIKit.Stretch(b.GetComponentInChildren<Text>().rectTransform, 130, 10, 16, 2);
        }

        void Choose(Proposal p)
        {
            var b = current;
            string no = town.WhyNot(b, p, out bool stop);
            if (no == null)
            {
                int m = misses;
                Close();
                town.Accept(b, p, m);
                return;
            }
            Sound.Play("se_fail");
            tried.Add(p);
            misses = stop ? MaxMisses : misses + 1;
            reply = no;
            if (misses >= MaxMisses && !stop) reply += "\n" + town.Rethink(b);
            Build(true);
        }

        /// <summary>首をふる</summary>
        IEnumerator Shake(RectTransform face)
        {
            var home = face.anchoredPosition;
            for (float t = 0f; t < 0.8f && face != null; t += Time.unscaledDeltaTime)
            {
                face.anchoredPosition = home + new Vector2(Mathf.Sin(t * 18f) * 14f * (1f - t / 0.8f), 0f);
                yield return null;
            }
            if (face != null) face.anchoredPosition = home;
        }
    }
}
