using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Kagosuki
{
    /// <summary>画面左下に短いお知らせを出す（時間は止めない）</summary>
    public class Toast : MonoBehaviour
    {
        public static readonly Color Normal = new Color(0.16f, 0.13f, 0.12f, 0.85f);
        public static readonly Color Good = new Color(0.2f, 0.45f, 0.25f, 0.9f);
        public static readonly Color Bad = new Color(0.6f, 0.18f, 0.15f, 0.9f);

        const int MaxItems = 5;
        const float Lifetime = 4f;

        RectTransform container;

        public static Toast Create(Transform canvas)
        {
            var rt = UIKit.CreateRect("Toasts", canvas);
            UIKit.Place(rt, new Vector2(0f, 0f), new Vector2(24f, 116f), new Vector2(1150f, 360f));
            var layout = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.LowerLeft;
            layout.spacing = 8f;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = false;
            var toast = rt.gameObject.AddComponent<Toast>();
            toast.container = rt;
            return toast;
        }

        public void Show(string message) => Show(message, Normal);

        public void Show(string message, Color color)
        {
            while (container.childCount >= MaxItems)
                DestroyImmediate(container.GetChild(0).gameObject);

            var bg = UIKit.CreateImage(container, color, "Toast");
            bg.raycastTarget = false; // お知らせの下の建物もクリックできるように
            var fitter = bg.gameObject.AddComponent<HorizontalLayoutGroup>();
            fitter.padding = new RectOffset(20, 20, 10, 10);
            fitter.childControlWidth = true;
            fitter.childControlHeight = true;
            var csf = bg.gameObject.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var t = UIKit.CreateText(bg.transform, message, 28, Color.white);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;

            StartCoroutine(FadeAndDestroy(bg));
        }

        IEnumerator FadeAndDestroy(Image bg)
        {
            yield return new WaitForSecondsRealtime(Lifetime);
            if (bg == null) yield break;
            var group = bg.gameObject.AddComponent<CanvasGroup>();
            for (float a = 1f; a > 0f; a -= Time.unscaledDeltaTime * 2f)
            {
                if (bg == null) yield break;
                group.alpha = a;
                yield return null;
            }
            if (bg != null) Destroy(bg.gameObject);
        }
    }
}
