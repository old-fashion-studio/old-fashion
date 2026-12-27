using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Kagosuki
{
    /// <summary>
    /// 何かをしたあとの「前 ▶ 後」を見せる帯。町の画面のまま、変わった場所を映して、
    /// 絵と数字がどう変わったかを出す。何もしなくても、読みおわるころに自分で消える（クリックで先へ進める）。
    /// </summary>
    public class ChangeShow : MonoBehaviour
    {
        const float ApplyAt = 0.9f; // カメラが着いてから、町を変える

        TimeManager time;
        CameraController cam;
        RectTransform band;
        Image before, after;
        Text arrow, title, body;

        string titleText, sound;
        Func<string> bodyText;
        Action apply;
        Sprite afterSprite;
        Vector2? at;
        float clock, end;
        bool applied;
        readonly List<(SpriteRenderer sr, Vector2 v)> sparks = new List<(SpriteRenderer, Vector2)>();

        public bool Playing => gameObject.activeSelf;

        public static ChangeShow Create(Transform canvas, TimeManager t)
        {
            var hit = UIKit.CreateImage(canvas, Color.clear, "ChangeShow"); // 画面のどこをクリックしても、先へ進む
            UIKit.Stretch(hit.rectTransform);
            var s = hit.gameObject.AddComponent<ChangeShow>();
            s.time = t;
            var b = hit.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            b.onClick.AddListener(s.Skip);

            var back = UIKit.CreateImage(hit.transform, Color.white, "Band").Skin("frame_bubble");
            back.raycastTarget = false;
            s.band = back.rectTransform;
            s.before = Picture(back.transform, "Before", 40f);
            s.arrow = UIKit.CreateText(back.transform, "▶", 48, UIKit.Crimson, TextAnchor.MiddleCenter, "Arrow");
            UIKit.Place(s.arrow.rectTransform, new Vector2(0f, 0.5f), new Vector2(222f, 0f), new Vector2(56f, 60f));
            s.after = Picture(back.transform, "After", 280f);
            s.title = UIKit.CreateText(back.transform, "", 40, UIKit.Crimson, TextAnchor.MiddleLeft, "Title");
            UIKit.Place(s.title.rectTransform, new Vector2(0f, 1f), new Vector2(490f, -22f), new Vector2(1050f, 56f));
            s.body = UIKit.CreateText(back.transform, "", 28, UIKit.Ink, TextAnchor.UpperLeft, "Body");
            s.body.supportRichText = true;
            UIKit.Place(s.body.rectTransform, new Vector2(0f, 1f), new Vector2(490f, -86f), new Vector2(1050f, 150f));
            hit.gameObject.SetActive(false);
            return s;
        }

        static Image Picture(Transform parent, string name, float x)
        {
            var img = UIKit.CreateImage(parent, Color.white, name);
            img.raycastTarget = false;
            img.preserveAspect = true;
            UIKit.Place(img.rectTransform, new Vector2(0f, 0.5f), new Vector2(x, 0f), new Vector2(180f, 180f));
            return img;
        }

        public void SetCamera(CameraController c) => cam = c;

        /// <param name="from">前の絵。null なら、後の絵だけを出す</param>
        /// <param name="place">町の中の場所。あれば、そこを映してから変える</param>
        /// <param name="change">町と数字を変える処理。before の絵を見せたあとで呼ぶ</param>
        public void Play(string heading, Func<string> text, Sprite from, Sprite to, Vector2? place = null, Action change = null, string se = "se_success")
        {
            (titleText, bodyText, afterSprite, at, apply, sound) = (heading, text, to, place, change, se);
            clock = 0f;
            applied = false;
            end = float.MaxValue;
            time.Paused = true;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            before.sprite = from;
            before.enabled = from != null;
            arrow.enabled = false;
            after.enabled = false;
            UIKit.Place(after.rectTransform, new Vector2(0f, 0.5f), new Vector2(from != null ? 280f : 150f, 0f), new Vector2(180f, 180f));
            title.text = body.text = "";
            band.gameObject.SetActive(from != null);
            Resize(224f);
            if (place.HasValue && cam != null) cam.GoTo(place.Value + new Vector2(0f, -1.4f), 5.6f); // 帯にかくれないよう、少し上に映す
            else if (from == null) Apply();
        }

        void Resize(float h) => UIKit.Place(band, new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(1580f, h));

        void Apply()
        {
            applied = true;
            clock = Mathf.Max(clock, ApplyAt);
            apply?.Invoke();
            Sound.Play(sound);
            band.gameObject.SetActive(true);
            arrow.enabled = before.enabled;
            after.sprite = afterSprite;
            after.enabled = afterSprite != null;
            title.text = titleText;
            body.text = bodyText().Replace("\n\n", "\n");
            Resize(Mathf.Clamp(body.preferredHeight + 116f, 224f, 420f));
            body.rectTransform.sizeDelta = new Vector2(1050f, body.preferredHeight + 10f);
            end = clock + Mathf.Clamp(1.8f + body.text.Length * 0.035f, 3f, 7f);
            if (!at.HasValue) return;
            for (int i = 0; i < 18; i++)
            {
                var sr = new GameObject("Spark").AddComponent<SpriteRenderer>();
                sr.sprite = PlaceholderArt.Glow;
                sr.sortingOrder = 1500;
                sr.transform.position = at.Value + UnityEngine.Random.insideUnitCircle * 0.7f;
                sr.transform.localScale = Vector3.one * UnityEngine.Random.Range(0.35f, 0.8f);
                sparks.Add((sr, new Vector2(UnityEngine.Random.Range(-1.2f, 1.2f), UnityEngine.Random.Range(0.8f, 2.6f))));
            }
        }

        /// <summary>クリック：まだ変わる前なら変える。変わったあとなら閉じる</summary>
        public void Skip()
        {
            if (clock < 0.25f) return; // 直前のボタンの二度押しで、とばさない
            if (!applied) Apply();
            else if (clock > ApplyAt + 0.4f) Finish();
        }

        void Finish()
        {
            foreach (var (sr, _) in sparks) if (sr != null) Destroy(sr.gameObject);
            sparks.Clear();
            gameObject.SetActive(false);
            time.Paused = false;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            clock += dt;
            if (!applied && clock >= ApplyAt) Apply();
            float pop = Mathf.Clamp01((clock - ApplyAt) * 4f);
            after.transform.localScale = Vector3.one * (1f + 0.35f * Mathf.Sin(pop * Mathf.PI));
            foreach (var (sr, v) in sparks)
            {
                sr.transform.position += (Vector3)(v * dt);
                sr.color = new Color(1f, 0.85f, 0.4f, Mathf.Clamp01(1.6f - (clock - ApplyAt)));
            }
            if (clock >= end) Finish();
        }
    }
}
