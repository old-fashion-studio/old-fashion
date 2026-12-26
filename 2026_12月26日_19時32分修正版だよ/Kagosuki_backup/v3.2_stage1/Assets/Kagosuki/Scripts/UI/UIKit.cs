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
        public static readonly Color Ink = new Color32(0x33, 0x19, 0x18, 255);       // 墨
        public static readonly Color Paper = new Color(0.98f, 0.95f, 0.88f);
        public static readonly Color Accent = new Color(0.86f, 0.42f, 0.25f);
        public static readonly Color ButtonColor = new Color32(0xFD, 0xEB, 0xC3, 255); // 生成り

        public static readonly Color Indigo = new Color32(0x0D, 0x21, 0x44, 255); // 切子紺
        public static readonly Color Crimson = new Color32(0xB7, 0x0C, 0x2E, 255); // 切子紅
        public static readonly Color Sky = new Color32(0x7A, 0xB4, 0xF1, 255);     // 藍の照り
        public static readonly Color Gold = new Color32(0xE9, 0xBA, 0x72, 255);    // 金
        public static readonly Color Pale = new Color32(0xFC, 0xF8, 0xDF, 255);    // 生成りの淡（紺の上の文字）
        public static readonly Color Pink = new Color32(0xFD, 0xB4, 0xD1, 255);    // 桜色
        public const string NoteHex = "#5a3a2c"; // ボタンの小さい文字

        /// <summary>枠の絵（Resources/Art/UI）を使う。もようのある枠は、のばさずにくり返す</summary>
        public static Image Skin(this Image img, string name)
        {
            var s = Resources.Load<Sprite>("Art/UI/" + name);
            if (s == null) return img;
            img.sprite = s;
            img.type = name == "frame_window" || name.StartsWith("kiriko_") ? Image.Type.Tiled : Image.Type.Sliced;
            return img;
        }

        /// <summary>切子の枠と桜島の飾りがついた、イベント用の窓を作る</summary>
        public static RectTransform CreateWindow(Transform parent, Vector2 size)
        {
            var win = CreateImage(parent, Color.white, "Window").Skin("frame_window");
            Place(win.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, size);
            var top = CreateImage(win.transform, Color.white, "Ornament").Skin("emblem_sakurajima");
            top.raycastTarget = false;
            Place(top.rectTransform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(192f, 54f));
            top.rectTransform.pivot = new Vector2(0.5f, 0f);
            top.rectTransform.anchoredPosition = new Vector2(0f, -3f);
            return win.rectTransform;
        }

        /// <summary>窓の見出し。紺の帯に金の文字、右に桜島のかげ</summary>
        public static Text CreateTitle(RectTransform window, string text, int size, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var band = CreateImage(window, Indigo, "TitleBand");
            band.raycastTarget = false;
            var rt = band.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(48f, -118f);
            rt.offsetMax = new Vector2(-48f, -48f);
            var mt = CreateImage(rt, Color.white, "Sakurajima").Skin("bar_sakurajima");
            mt.raycastTarget = false;
            Place(mt.rectTransform, new Vector2(1f, 0f), new Vector2(-8f, 0f), new Vector2(220f, 64f));
            var line = CreateImage(rt, Gold, "Line");
            line.raycastTarget = false;
            line.rectTransform.anchorMin = Vector2.zero;
            line.rectTransform.anchorMax = new Vector2(1f, 0f);
            line.rectTransform.offsetMin = new Vector2(0f, -4f);
            line.rectTransform.offsetMax = Vector2.zero;
            var t = CreateText(rt, text, size, Gold, align, "Title");
            Stretch(t.rectTransform, 24, 0, 24, 0);
            return t;
        }

        /// <summary>ボタンの左に、色の帯と絵をつけて見分けやすくする</summary>
        public static void Decorate(Button button, Sprite icon, Color? strip, float iconSize)
        {
            float x = 24f;
            if (strip.HasValue)
            {
                var s = CreateImage(button.transform, strip.Value, "Strip");
                s.raycastTarget = false;
                s.rectTransform.anchorMin = Vector2.zero;
                s.rectTransform.anchorMax = new Vector2(0f, 1f);
                s.rectTransform.offsetMin = new Vector2(9f, 9f);
                s.rectTransform.offsetMax = new Vector2(27f, -9f);
                x = 42f;
            }
            if (icon == null) return;
            var ic = CreateImage(button.transform, Color.white, "Icon");
            ic.sprite = icon;
            ic.preserveAspect = true;
            ic.raycastTarget = false;
            Place(ic.rectTransform, new Vector2(0f, 0.5f), new Vector2(x, 1f), Vector2.one * iconSize);
        }

        /// <summary>窓の中身を消す（飾りは残す）</summary>
        public static void Clear(RectTransform window)
        {
            for (int i = window.childCount - 1; i >= 0; i--)
                if (window.GetChild(i).name != "Ornament") UnityEngine.Object.Destroy(window.GetChild(i).gameObject);
        }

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
            if (UnityEngine.Object.FindAnyObjectByType<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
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
            var img = CreateImage(parent, bg ?? ButtonColor, "Button").Skin("frame_button");
            var btn = img.gameObject.AddComponent<Button>();
            var colors = btn.colors;
            colors.highlightedColor = new Color(1f, 1f, 1f, 1f);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            colors.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.6f);
            btn.colors = colors;
            if (onClick != null) btn.onClick.AddListener(() => onClick());

            var t = CreateText(img.transform, label, size, Ink, TextAnchor.MiddleCenter, "Label");
            t.supportRichText = true;
            t.lineSpacing = 0.85f; // 2行のボタンでも、枠に文字がかからないように
            Stretch(t.rectTransform, 18, 10, 18, 2);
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
