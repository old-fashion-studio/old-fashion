using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Kagosuki
{
    /// <summary>
    /// 地区を選ぶ画面。下のボタンで地区へ移動し、「町の全体」では地図の上に大きな看板を出す。
    /// 近くで見ているときは、市役所や駅の名前も地図の上に出す。
    /// </summary>
    public class AreaBar : MonoBehaviour
    {
        class Follow
        {
            public RectTransform rt;
            public Vector2 world;
            public Text text;
            public Area area;
        }

        static Area[] All => Areas.All;

        TownManager town;
        CameraController cam;
        Camera view;
        RectTransform root;
        readonly List<Text> labels = new List<Text>();
        readonly List<Image> backs = new List<Image>();
        readonly List<Follow> signs = new List<Follow>();
        readonly List<Follow> names = new List<Follow>();
        int shown = -99;

        public static AreaBar Create(Transform hud, TownManager town, CameraController cam)
        {
            var rt = UIKit.CreateRect("AreaBar", hud);
            UIKit.Stretch(rt);
            rt.SetAsFirstSibling(); // 上のバーやメニューの下にかくれるように
            var bar = rt.gameObject.AddComponent<AreaBar>();
            bar.root = rt;
            bar.town = town;
            bar.cam = cam;
            bar.view = cam.GetComponent<Camera>();
            bar.Build();
            return bar;
        }

        void Build()
        {
            foreach (var (label, pos) in town.PlaceNames) AddName(label, pos);
            BuildButtons();
        }

        /// <summary>地図の上に名前を出す</summary>
        public void AddName(string label, Vector2 pos)
        {
            var bg = UIKit.CreateImage(root, new Color(0.05f, 0.13f, 0.27f, 0.85f), "Name");
            bg.raycastTarget = false;
            bg.transform.SetAsFirstSibling(); // 地区のボタンの下に出す
            Center(bg.rectTransform, new Vector2(label.Length * 24f + 22f, 34f));
            var t = UIKit.CreateText(bg.transform, label, 22, UIKit.Pale, TextAnchor.MiddleCenter);
            UIKit.Stretch(t.rectTransform);
            names.Add(new Follow { rt = bg.rectTransform, world = pos, text = t });
        }

        void BuildButtons()
        {
            foreach (var a in All)
            {
                var area = a;
                var b = UIKit.CreateButton(root, "", 32, () => Go(area));
                Center((RectTransform)b.transform, new Vector2(400f, 104f));
                signs.Add(new Follow { rt = (RectTransform)b.transform, world = Areas.Center(a), text = b.GetComponentInChildren<Text>(), area = a });
            }

            for (int i = 0; i <= All.Length; i++)
            {
                int n = i;
                var b = UIKit.CreateButton(root, "", 28, () =>
                {
                    if (n == 0) { Sound.Play("se_click"); cam.ShowAll(); }
                    else Go(All[n - 1]);
                });
                UIKit.Place((RectTransform)b.transform, new Vector2(0.5f, 0f), new Vector2(-571f + i * 246f, 20f), new Vector2(238f, 80f));
                labels.Add(b.GetComponentInChildren<Text>());
                backs.Add(b.GetComponent<Image>());
            }
        }

        static void Center(RectTransform rt, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
        }

        void Go(Area a)
        {
            Sound.Play("se_click");
            cam.GoTo(Areas.Center(a), Areas.ViewSize(a));
        }

        void LateUpdate()
        {
            bool wide = cam.IsWide;
            bool use = Goals.Step >= Goals.ForFacility || wide; // 近くだけで足りる間は、出さない
            if (backs[0].gameObject.activeSelf != use) foreach (var b in backs) b.gameObject.SetActive(use);
            int now = wide ? 0 : 1 + System.Array.IndexOf(All, Areas.At(view.transform.position));
            if (now != shown)
            {
                shown = now;
                for (int i = 0; i < backs.Count; i++) backs[i].color = i == now ? UIKit.Gold : UIKit.ButtonColor;
            }
            labels[0].text = $"町の全体\n<size=22><color={UIKit.NoteHex}>地図を広く見る</color></size>";
            for (int i = 0; i < All.Length; i++)
            {
                int vacant = town.VacantIn(All[i]);
                labels[i + 1].text = $"{Areas.Short(All[i])}\n<size=22><color={UIKit.NoteHex}>空き家 {vacant}軒</color></size>";
                signs[i].text.text = $"{Areas.Name(All[i])}\n<size=24><color={UIKit.NoteHex}>空き家 {vacant}軒　クリックで近くへ</color></size>";
            }
            float scale = root.rect.width / Screen.width;
            foreach (var s in signs)
            {
                Move(s, wide, scale);
                // 左のメニューや、上の目標にかくれないようにする
                var p = s.rt.anchoredPosition;
                if (wide) s.rt.anchoredPosition = new Vector2(Mathf.Clamp(p.x, 520f, root.rect.width - 230f), Mathf.Clamp(p.y, 280f, root.rect.height - 320f));
            }
            foreach (var s in names) Move(s, !wide, scale);
        }

        void Move(Follow f, bool show, float scale)
        {
            if (f.rt.gameObject.activeSelf != show) f.rt.gameObject.SetActive(show);
            if (show) f.rt.anchoredPosition = (Vector2)view.WorldToScreenPoint(f.world) * scale;
        }
    }
}
