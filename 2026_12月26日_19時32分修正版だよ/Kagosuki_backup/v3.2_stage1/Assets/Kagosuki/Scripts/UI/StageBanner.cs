using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Kagosuki
{
    /// <summary>町の段階が上がったときの演出。相談中なら、終わるのを待ってから出す</summary>
    public class StageBanner : MonoBehaviour
    {
        TimeManager time;
        CanvasGroup group;
        RectTransform band;
        Text text;

        public static StageBanner Create(Transform canvas, TimeManager time)
        {
            var root = UIKit.CreateRect("StageBanner", canvas);
            UIKit.Stretch(root);
            var b = root.gameObject.AddComponent<StageBanner>();
            b.time = time;
            b.group = root.gameObject.AddComponent<CanvasGroup>();
            b.group.alpha = 0f;
            b.group.blocksRaycasts = false;
            var img = UIKit.CreateImage(root, new Color(0.86f, 0.42f, 0.25f, 0.94f), "Band");
            b.band = img.rectTransform;
            UIKit.Place(b.band, new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(2400f, 260f));
            b.text = UIKit.CreateText(img.transform, "", 64, Color.white, TextAnchor.MiddleCenter);
            b.text.supportRichText = true;
            UIKit.Stretch(b.text.rectTransform);
            return b;
        }

        static string Message(int stage) => stage switch
        {
            1 => "再生した家に明かりがつき、移住者が歩きはじめた",
            2 => "特産品のお店が並び、観光客もやってきた",
            _ => "町のあちこちで、お祭りが開かれている",
        };

        public void Show(int stage) => StartCoroutine(Run(stage));

        IEnumerator Run(int stage)
        {
            while (time.Paused) yield return null;
            if (time.Finished) yield break;
            time.Paused = true;
            Sound.Play("se_stageup");
            text.text = $"町が「{Texts.StageName(stage)}」になった！\n<size=36>{Message(stage)}</size>";
            for (float t = 0f; t < 3.2f; t += Time.unscaledDeltaTime)
            {
                group.alpha = Mathf.Clamp01(Mathf.Min(t * 4f, (3.2f - t) * 3f));
                band.localScale = new Vector3(1f, Mathf.SmoothStep(0.2f, 1f, t * 4f), 1f);
                yield return null;
            }
            group.alpha = 0f;
            time.Paused = false;
        }
    }
}
