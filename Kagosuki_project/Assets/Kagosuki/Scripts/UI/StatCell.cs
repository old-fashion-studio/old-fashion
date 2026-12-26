using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Kagosuki
{
    /// <summary>
    /// 上のバーの1マス。絵・名前・値と、必要なら進み具合のゲージを出す。
    /// マウスをのせる（タッチならタップする）と、意味の説明が出る。値が変わると、増えた・減った数が光る。
    /// </summary>
    public class StatCell : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        Text value;
        Image icon, gauge;
        RectTransform gaugeFill;
        Text delta;
        System.Func<string> help;
        GameObject tip;
        Text tipText;

        public static StatCell Create(Transform parent, float width, string iconName, string label, System.Func<string> help, Color? gaugeColor = null)
        {
            var rt = UIKit.CreateRect("Stat_" + label, parent);
            var hit = rt.gameObject.AddComponent<Image>(); // マウスを受け取るための透明な板
            hit.color = Color.clear;
            var le = rt.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = le.minWidth = width;
            le.preferredHeight = 92f;
            var c = rt.gameObject.AddComponent<StatCell>();
            c.help = help;

            var ring = UIKit.CreateImage(rt, Color.white, "Ring").Skin("icon_ring");
            ring.raycastTarget = false;
            UIKit.Place(ring.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 1f), new Vector2(66f, 66f));
            c.icon = UIKit.CreateImage(ring.transform, Color.white, "Icon");
            c.icon.raycastTarget = false;
            c.icon.preserveAspect = true;
            UIKit.Place(c.icon.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(46f, 46f));
            c.SetIcon(iconName);

            var name = UIKit.CreateText(rt, label, 20, UIKit.Pale, TextAnchor.MiddleLeft, "Name");
            name.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIKit.Place(name.rectTransform, new Vector2(0f, 1f), new Vector2(74f, -4f), new Vector2(width - 74f, 28f));
            c.value = UIKit.CreateText(rt, "", 28, UIKit.Gold, TextAnchor.MiddleLeft, "Value");
            c.value.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIKit.Place(c.value.rectTransform, new Vector2(0f, 1f), new Vector2(74f, -31f), new Vector2(width - 74f, 38f));

            if (gaugeColor.HasValue)
            {
                c.gauge = UIKit.CreateImage(rt, new Color(1f, 1f, 1f, 0.2f), "Gauge");
                c.gauge.raycastTarget = false;
                UIKit.Place(c.gauge.rectTransform, new Vector2(0f, 1f), new Vector2(72f, -72f), new Vector2(width - 90f, 10f));
                var f = UIKit.CreateImage(c.gauge.transform, gaugeColor.Value, "Fill");
                f.raycastTarget = false;
                c.gaugeFill = f.rectTransform;
                UIKit.Stretch(c.gaugeFill);
                c.SetGauge(0f);
            }
            return c;
        }

        public void SetIcon(string iconName) => icon.sprite = Resources.Load<Sprite>("Art/Icons/" + iconName);
        public void SetValue(string text)
        {
            value.text = text;
            value.fontSize = text.Length > 7 ? 24 : 28; // 長い名前は、少し小さくして収める
        }
        public void SetGauge(float t) => gaugeFill.anchorMax = new Vector2(Mathf.Clamp01(t), 1f);

        /// <summary>増えた・減った数を、マスの下に少しの間出す</summary>
        public void ShowDelta(int amount, bool upIsGood = true)
        {
            if (amount == 0 || !isActiveAndEnabled) return;
            if (delta == null)
            {
                delta = UIKit.CreateText(transform, "", 32, Color.white, TextAnchor.MiddleLeft, "Delta").WithOutline(UIKit.Ink, 3f);
                UIKit.Place(delta.rectTransform, new Vector2(0f, 0f), new Vector2(72f, -66f), new Vector2(200f, 40f));
            }
            StopAllCoroutines();
            delta.text = amount.ToString("+#;-#");
            StartCoroutine(FadeDelta(amount > 0 == upIsGood ? new Color(0.6f, 1f, 0.5f) : new Color(1f, 0.55f, 0.45f)));
        }

        IEnumerator FadeDelta(Color c)
        {
            for (float t = 0f; t < 1.6f; t += Time.unscaledDeltaTime)
            {
                c.a = Mathf.Clamp01((1.6f - t) * 2f);
                delta.color = c;
                delta.rectTransform.anchoredPosition = new Vector2(72f, -66f - t * 10f);
                yield return null;
            }
            delta.color = Color.clear;
        }

        void ShowTip(bool on)
        {
            if (on && tip == null)
            {
                // ほかのマスより手前に出すため、画面全体の下に置く
                var canvas = GetComponentInParent<Canvas>().transform;
                var bg = UIKit.CreateImage(canvas, Color.white, "Tip").Skin("frame_dark");
                bg.raycastTarget = false;
                tip = bg.gameObject;
                tipText = UIKit.CreateText(tip.transform, "", 26, Color.white);
                UIKit.Stretch(tipText.rectTransform, 26, 18, 22, 18);
            }
            if (tip == null) return;
            tip.SetActive(on);
            if (!on) return;
            tipText.text = help();
            var canvasRt = (RectTransform)tip.transform.parent;
            float x = canvasRt.InverseTransformPoint(transform.position).x + canvasRt.rect.width / 2f - 60f;
            UIKit.Place((RectTransform)tip.transform, new Vector2(0f, 1f),
                new Vector2(Mathf.Clamp(x, 10f, canvasRt.rect.width - 590f), -128f), new Vector2(580f, 56f + tipText.text.Split('\n').Length * 34f));
            tip.transform.SetAsLastSibling();
        }

        public void OnPointerEnter(PointerEventData e) => ShowTip(true);
        public void OnPointerExit(PointerEventData e) => ShowTip(false);
        public void OnPointerClick(PointerEventData e) => ShowTip(true);
        void OnDisable() => ShowTip(false);
    }
}
