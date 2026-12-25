using UnityEngine;
using UnityEngine.UI;

namespace Kagosuki
{
    /// <summary>
    /// 空き家の相談画面。開いている間はゲーム内の時間が止まる。
    /// 持ち主の情報 → 提案（成功率の見込みつき） → 判定 → 結果
    /// </summary>
    public class ConsultationPanel : MonoBehaviour
    {
        GameBalance balance;
        TimeManager time;
        StatsManager stats;
        TownManager town;

        GameObject root;
        RectTransform content;
        Building current;
        bool useSubsidy;

        public bool IsOpen => root != null && root.activeSelf;

        public static ConsultationPanel Create(Transform canvas, GameBalance b, TimeManager t, StatsManager s)
        {
            var dim = UIKit.CreateImage(canvas, new Color(0f, 0f, 0f, 0.6f), "ConsultationPanel");
            UIKit.Stretch(dim.rectTransform);

            var window = UIKit.CreateImage(dim.transform, UIKit.Paper, "Window");
            UIKit.Place(window.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(1320f, 1010f));

            var content = UIKit.CreateRect("Content", window.transform);
            UIKit.Stretch(content, 40, 28, 40, 28);
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 8f;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;

            var panel = dim.gameObject.AddComponent<ConsultationPanel>();
            panel.balance = b;
            panel.time = t;
            panel.stats = s;
            panel.root = dim.gameObject;
            panel.content = content;
            dim.gameObject.SetActive(false);
            return panel;
        }

        public void SetTown(TownManager t) => town = t;

        public void Open(Building b)
        {
            current = b;
            useSubsidy = false;
            time.Paused = true;
            root.SetActive(true);
            BuildConsultation();
        }

        void Close()
        {
            root.SetActive(false);
            current = null;
            time.Paused = false;
            town.RecalcMeter();
        }

        void Clear()
        {
            for (int i = content.childCount - 1; i >= 0; i--)
                Destroy(content.GetChild(i).gameObject);
        }

        Text AddText(string text, int size, float height, Color? color = null, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var t = UIKit.CreateText(content, text, size, color ?? UIKit.Ink, align);
            t.supportRichText = true;
            return t.WithHeight(height);
        }

        Button AddButton(string label, int size, float height, System.Action onClick, Color? bg = null)
        {
            return UIKit.CreateButton(content, label, size, onClick, bg).WithHeight(height);
        }

        /// <summary>持ち主の顔（わかっている場合）と情報を横に並べる</summary>
        void AddOwnerRow(OwnerData o, string info)
        {
            var row = UIKit.CreateRect("OwnerRow", content);
            row.WithHeight(116);
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 20f;
            h.childAlignment = TextAnchor.MiddleLeft;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = false;

            var face = UIKit.CreateImage(row, new Color(0.9f, 0.85f, 0.75f), "Face");
            var le = face.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = 112;
            le.preferredHeight = 112;
            var sprite = o.known ? Resources.Load<Sprite>($"Art/Characters/owner_{o.portrait}") : null;
            if (sprite != null)
            {
                face.sprite = sprite;
                face.color = Color.white;
                face.preserveAspect = true;
            }
            else
            {
                // 持ち主不明・絵がないときは「？」を出す
                var q = UIKit.CreateText(face.transform, "？", 64, UIKit.Ink, TextAnchor.MiddleCenter);
                UIKit.Stretch(q.rectTransform);
            }

            var t = UIKit.CreateText(row, info, 30, UIKit.Ink);
            t.supportRichText = true;
            t.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        }

        void BuildConsultation()
        {
            Clear();
            var o = current.Owner;

            AddText("空き家の相談", 44, 60, UIKit.Accent);

            string stars = new string('■', current.Damage) + new string('□', 3 - current.Damage);
            string who = o.known ? $"{o.name}（{o.age}歳・{o.residence}）" : "不明";
            string collapsed = current.Collapsed ? "　<color=#c0392b>【倒壊】</color>" : "";
            AddOwnerRow(o, $"持ち主：{who}\n築{o.buildingAge}年　傷み：{stars}{collapsed}　信頼度：{o.trust}");

            if (!o.known)
            {
                AddText("持ち主がわからない。相続登記がされていないのかもしれない。\nまずは市役所で、登記をたどって持ち主をさがそう。", 30, 120);
                AddButton($"市役所に所有者さがしを依頼する（{balance.ownerSearchMonths}か月）", 32, 72, () =>
                {
                    town.RequestOwnerSearch(current);
                    Close();
                }, new Color(0.7f, 0.82f, 1f));
                AddButton("閉じる", 30, 60, Close, new Color(0.85f, 0.85f, 0.85f));
                return;
            }

            var concern = o.VisibleConcern;
            string head = o.revealed ? "本当の悩み" : "悩み";
            AddText($"{head}：<color=#b3472a>{Texts.ConcernLabel(concern)}</color>\n{Texts.ConcernLine(concern)}", 30, 96);

            bool canToggle = useSubsidy || stats.Subsidies > 0;
            var subBtn = AddButton($"補助金を紹介する：{(useSubsidy ? "する" : "しない")}（残り{stats.Subsidies}）", 28, 54, () =>
            {
                useSubsidy = !useSubsidy;
                BuildConsultation();
            }, useSubsidy ? new Color(0.75f, 0.9f, 0.7f) : new Color(0.9f, 0.9f, 0.85f));
            subBtn.interactable = canToggle;

            foreach (Proposal p in System.Enum.GetValues(typeof(Proposal)))
            {
                var est = SuccessRate.Calc(balance, current, p, useSubsidy, false);
                string label = est.allowed ? $"{Texts.ProposalLabel(p)}　成功率 {est.rate}%" : Texts.ProposalLabel(p);
                var proposal = p;
                var btn = AddButton(label, 32, 62, () => ShowResult(town.Propose(current, proposal, useSubsidy)));
                btn.interactable = est.allowed;
                AddText(est.breakdown, 22, 26, new Color(0.4f, 0.35f, 0.3f), TextAnchor.MiddleRight);
            }

            if (concern == Concern.Inheritance && !o.familyAgreed)
            {
                AddButton($"家族の話し合いの場をつくる（{balance.familyTalkMonths}か月）", 28, 56, () =>
                {
                    town.RequestFamilyTalk(current);
                    Close();
                }, new Color(0.7f, 0.82f, 1f));
            }

            AddText("※成功率は、今わかっている悩みからの見込み。本音が違えば外れることもある。", 22, 30, new Color(0.45f, 0.4f, 0.35f));
            AddButton("今日は帰る（閉じる）", 28, 54, Close, new Color(0.85f, 0.85f, 0.85f));
        }

        void ShowResult(TownManager.ConsultResult r)
        {
            Clear();
            AddText(r.success ? "相談成功！" : "相談はまとまらなかった……", 48, 80,
                r.success ? new Color(0.2f, 0.5f, 0.25f) : new Color(0.65f, 0.2f, 0.15f));
            AddText($"（成功率 {r.rate}%）", 26, 36, new Color(0.45f, 0.4f, 0.35f));
            AddText(r.message, 32, 560);
            AddButton("町にもどる", 32, 70, Close);
        }
    }
}
