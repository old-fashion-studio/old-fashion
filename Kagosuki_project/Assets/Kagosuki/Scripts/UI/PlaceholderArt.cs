using UnityEngine;

namespace Kagosuki
{
    /// <summary>PixelLabの絵ができるまでの仮の絵（四角と丸）をコードで作る</summary>
    public static class PlaceholderArt
    {
        static Sprite square;
        static Sprite circle;

        public static Sprite Square
        {
            get
            {
                if (square == null)
                {
                    const int n = 16;
                    var tex = NewTexture(n);
                    var px = new Color[n * n];
                    for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        bool edge = x == 0 || y == 0 || x == n - 1 || y == n - 1;
                        px[y * n + x] = edge ? new Color(0.55f, 0.55f, 0.55f) : Color.white;
                    }
                    tex.SetPixels(px);
                    tex.Apply();
                    square = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
                }
                return square;
            }
        }

        public static Sprite Circle
        {
            get
            {
                if (circle == null)
                {
                    const int n = 16;
                    var tex = NewTexture(n);
                    var px = new Color[n * n];
                    var c = new Vector2((n - 1) / 2f, (n - 1) / 2f);
                    for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x, y), c);
                        px[y * n + x] = d <= n / 2f - 0.5f ? (d >= n / 2f - 2f ? new Color(0.3f, 0.3f, 0.3f) : Color.white) : Color.clear;
                    }
                    tex.SetPixels(px);
                    tex.Apply();
                    circle = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
                }
                return circle;
            }
        }

        static Sprite glow;

        /// <summary>まん中が明るく、外へ消えていく丸い光</summary>
        public static Sprite Glow
        {
            get
            {
                if (glow == null)
                {
                    const int n = 32;
                    var tex = NewTexture(n);
                    var px = new Color[n * n];
                    var c = new Vector2((n - 1) / 2f, (n - 1) / 2f);
                    for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float a = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(x, y), c) / (n / 2f));
                        px[y * n + x] = new Color(1f, 1f, 1f, a * a);
                    }
                    tex.SetPixels(px);
                    tex.Apply();
                    glow = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
                }
                return glow;
            }
        }

        static Texture2D NewTexture(int n)
        {
            return new Texture2D(n, n, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
        }
    }
}
