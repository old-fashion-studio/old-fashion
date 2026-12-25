using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Kagosuki
{
    /// <summary>
    /// UIをコードで組み立てるための小さな道具箱。
    /// 日本語フォントは Assets/Kagosuki/Resources/Fonts/DotGothic16-Regular.ttf を使う。
    /// </summary>
    public static class UIKit
    {
        public static readonly Color Ink = new Color(0.16f, 0.13f, 0.12f);
        public static readonly Color Paper = new Color(0.98f, 0.95f, 0.88f);
        public static readonly Color Accent = new Color(0.86f, 0.42f, 0.25f);
        public static readonly Color ButtonColor = new Color(0.97f, 0.87f, 0.66f);

        static Font font;

        public static Font Font
        {
            get
            {
                if (font == null)
                {
                    font = Resources.Load<Font>("Fonts/DotGothic16-Regular");
                    if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                }
                return font;
            }
        }

        public static Camera EnsureCamera(Color background, float orthoSize)
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
                go.transform.position = new Vector3(0f, 0f, -10f);
            }
            cam.orthographic = true;
            cam.orthographicSize = orthoSize;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = background;
            if (cam.GetComponent<Physics2DRaycaster>() == null) cam.gameObject.AddComponent<Physics2DRaycaster>();
            return cam;
        }

        /// <summary>Resources/Art/Backgrounds の絵を画面いっぱいの背景として敷く。絵がなければ何もしない</summary>
        public static SpriteRenderer AddBackground(string name, Color? tint = null)
        {
            var sprite = Resources.Load<Sprite>("Art/Backgrounds/" + name);
            if (sprite == null) return null;
            var sr = new GameObject("Background_" + name).AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = tint ?? Color.white;
            sr.sortingOrder = -10000;
            return sr;
        }

        /// <summary>文字に縁取りをつけて、背景の上でも読みやすくする</summary>
        public static T WithOutline<T>(this T graphic, Color color, float size = 3f) where T : Graphic
        {
            var o = graphic.gameObject.AddComponent<Outline>();
            o.effectColor = color;
            o.effectDistance = new Vector2(size, -size);
            return graphic;
        }

        public static void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
        }

        public static Canvas CreateCanvas(string name, int sortingOrder)
        {
            var go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        /// <summary>親いっぱいに広げる（余白つき）</summary>
        public static void Stretch(RectTransform rt, float left = 0, float bottom = 0, float right = 0, float top = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        /// <summary>anchor（0〜1）を基準に、位置と大きさを決めて置く</summary>
        public static void Place(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }

        public static Image CreateImage(Transform parent, Color color, string name = "Image")
        {
            var rt = CreateRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            return img;
        }

        public static Text CreateText(Transform parent, string text, int size, Color color,
            TextAnchor align = TextAnchor.MiddleLeft, string name = "Text")
        {
            var rt = CreateRect(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.lineSpacing = 1.1f;
            t.raycastTarget = false;
            return t;
        }

        public static Button CreateButton(Transform parent, string label, int size, Action onClick, Color? bg = null)
        {
            var img = CreateImage(parent, bg ?? ButtonColor, "Button");
            var btn = img.gameObject.AddComponent<Button>();
            var colors = btn.colors;
            colors.highlightedColor = new Color(1f, 1f, 1f, 1f);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            colors.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.6f);
            btn.colors = colors;
            if (onClick != null) btn.onClick.AddListener(() => onClick());

            var t = CreateText(img.transform, label, size, Ink, TextAnchor.MiddleCenter, "Label");
            Stretch(t.rectTransform, 12, 4, 12, 4);
            return btn;
        }

        /// <summary>レイアウトグループの中で使う高さを指定する</summary>
        public static T WithHeight<T>(this T c, float height) where T : Component
        {
            if (!c.TryGetComponent<LayoutElement>(out var le)) le = c.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;
            return c;
        }
    }
}
