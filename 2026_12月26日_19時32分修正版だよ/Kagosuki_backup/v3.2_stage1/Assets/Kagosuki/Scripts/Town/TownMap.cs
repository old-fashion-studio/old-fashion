using System.Collections.Generic;
using UnityEngine;

namespace Kagosuki
{
    public enum Ground : byte { Water, Sand, Grass, Road }

    /// <summary>
    /// 薩摩川内をイメージした広いマップを作る。
    /// 西に東シナ海と甑島、町の真ん中を川内川が流れ、川の北に麓（武家屋敷）の通り、
    /// 南に茶畑、北東に竹林、海辺に松林。
    ///
    /// 地面は「角の地形」で選ぶタイル（Wangタイル）を、ゲーム開始時に1枚の絵へ貼り合わせる。
    /// 1マス = 1ワールド単位 = 32px。マップの左下が (0,0)。
    /// </summary>
    public class TownMap
    {
        public const int W = 60, H = 40, Tile = 32;
        public Rect Bounds => new Rect(0, 0, W, H);

        // 地形は格子の「角」(W+1)×(H+1) に持つ。タイルは4つの角の組み合わせで決まる
        readonly Ground[,] v = new Ground[W + 1, H + 1];

        public readonly List<Vector2> Lots = new List<Vector2>();
        public SpriteRenderer GroundRenderer { get; private set; }

        // 道の位置（角の座標）
        static readonly int[] RoadX = { 22, 36, 50 };
        const int MainRoadY = 27, SouthRoadY = 5, FumotoRoadY = 33;
        const int FumotoFromX = 16, FumotoToX = 46;
        const int MaxLots = 40;

        static float SeaEdge(float y) => 10f + 1.5f * Mathf.Sin(y * 0.22f);
        static float RiverY(float x) => 17f + 2.5f * Mathf.Sin(x * 0.12f + 0.5f);

        readonly System.Random rng = new System.Random(7); // 毎回同じマップになるよう種を固定

        /// <summary>タイルの絵があればマップを作って true。なければ何もせず false</summary>
        public bool Build(Transform parent)
        {
            var sheet = Resources.Load<Texture2D>("Art/Tiles/terrain_tiles");
            if (sheet == null) return false;
            if (!sheet.isReadable)
            {
                Debug.LogWarning("terrain_tiles が読めません。Kagosuki → Reimport Art を実行してください");
                return false;
            }

            Layout();
            GroundRenderer = PaintGround(sheet, parent);
            FindLots();
            PlaceDecor(parent);
            return true;
        }

        Texture2D groundTex;
        Color32[] basePixels, seasonPixels;
        readonly List<SpriteRenderer> seasonTrees = new List<SpriteRenderer>();
        readonly List<GameObject> festival = new List<GameObject>();

        /// <summary>季節に合わせて、草の色と木の絵を替える</summary>
        public void SetSeason(Season s)
        {
            var sprite = Load("tree_" + s.ToString().ToLowerInvariant());
            foreach (var t in seasonTrees)
                if (sprite != null) t.sprite = sprite;

            // 緑のピクセルだけ、赤・緑・青の強さを変える
            Vector3 k = s switch
            {
                Season.Spring => new Vector3(1.12f, 1.08f, 1.0f),
                Season.Summer => new Vector3(0.95f, 1.0f, 0.95f),
                Season.Autumn => new Vector3(1.75f, 0.95f, 0.8f),
                _ => new Vector3(1.6f, 0.95f, 1.25f),
            };
            for (int i = 0; i < basePixels.Length; i++)
            {
                var c = basePixels[i];
                if (c.g > c.r && c.g > c.b)
                {
                    c.r = (byte)Mathf.Min(255, (int)(c.r * k.x));
                    c.g = (byte)Mathf.Min(255, (int)(c.g * k.y));
                    c.b = (byte)Mathf.Min(255, (int)(c.b * k.z));
                }
                seasonPixels[i] = c;
            }
            groundTex.SetPixels32(seasonPixels);
            groundTex.Apply(false, false);
        }

        /// <summary>段階3から大通りにのぼり、段階4でちょうちんが並ぶ</summary>
        public void SetStage(Transform parent, int stage)
        {
            while (stage >= 2 && festival.Count < stage - 1)
            {
                bool lantern = festival.Count == 1;
                var sprite = Load(lantern ? "lantern" : "nobori");
                var root = new GameObject(lantern ? "Lanterns" : "Nobori");
                root.transform.SetParent(parent, false);
                festival.Add(root);
                if (sprite == null) continue;
                int row = lantern ? FumotoRoadY : MainRoadY;
                for (int x = 17; x < W - 2; x += 3)
                    if (v[x, row] == Ground.Road) Put(root.transform, sprite, new Vector2(x + 0.5f, row + 0.9f), Order(row + 0.5f));
            }
        }

        public Ground At(int x, int y) => v[Mathf.Clamp(x, 0, W), Mathf.Clamp(y, 0, H)];

        // ===== 1. 地形を決める =====

        void Layout()
        {
            for (int x = 0; x <= W; x++)
            for (int y = 0; y <= H; y++)
            {
                var t = Ground.Grass;
                float sea = SeaEdge(y);
                if (x < sea) t = Ground.Water;
                else if (x < sea + 2f) t = Ground.Sand;

                // 甑島（海に浮かぶ島）
                if (t == Ground.Water)
                {
                    float dx = (x - 4.5f) / 3f, dy = (y - 30f) / 5f;
                    float d = dx * dx + dy * dy;
                    if (d < 0.4f) t = Ground.Grass;
                    else if (d < 1f) t = Ground.Sand;
                }

                // 川内川（東から西の海へ流れる）
                if (x > sea - 1f)
                {
                    float dr = Mathf.Abs(y - RiverY(x));
                    if (dr < 1.6f) t = Ground.Water;
                    else if (dr < 2.6f && t == Ground.Grass) t = Ground.Sand;
                }

                if (t == Ground.Grass && IsRoad(x, y, sea)) t = Ground.Road;
                v[x, y] = t;
            }

            // 1枚のタイルに3種類の地形が混ざらないよう直す
            // （草は水のとなりに置かない → 砂浜にする。道は砂・水のとなりに置かない → 草にする）
            var copy = (Ground[,])v.Clone();
            for (int x = 0; x <= W; x++)
            for (int y = 0; y <= H; y++)
            {
                if (copy[x, y] == Ground.Grass && Near(copy, x, y, Ground.Water)) v[x, y] = Ground.Sand;
            }
            copy = (Ground[,])v.Clone();
            for (int x = 0; x <= W; x++)
            for (int y = 0; y <= H; y++)
            {
                if (copy[x, y] == Ground.Road && (Near(copy, x, y, Ground.Sand) || Near(copy, x, y, Ground.Water)))
                    v[x, y] = Ground.Grass;
            }
        }

        static bool IsRoad(int x, int y, float sea)
        {
            bool inland = x > sea + 4f;
            if (inland && y == MainRoadY) return true;                                 // 大通り
            if (inland && y == SouthRoadY) return true;                                // 南の道
            if (x >= FumotoFromX && x <= FumotoToX && y == FumotoRoadY) return true;  // 麓の通り
            foreach (var rx in RoadX)
                if (x == rx && y >= 1 && y <= 38) return true;                         // 南北の道
            return false;
        }

        static bool Near(Ground[,] g, int x, int y, Ground t)
        {
            for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
            {
                int nx = x + dx, ny = y + dy;
                if (nx < 0 || ny < 0 || nx > W || ny > H) continue;
                if (g[nx, ny] == t) return true;
            }
            return false;
        }

        // ===== 2. タイルを貼り合わせて地面の絵を作る =====

        SpriteRenderer PaintGround(Texture2D sheet, Transform parent)
        {
            var src = sheet.GetPixels32();
            int sw = sheet.width, sh = sheet.height;
            var tex = new Texture2D(W * Tile, H * Tile, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = "TownGround",
            };
            var dst = new Color32[W * Tile * H * Tile];
            int dw = W * Tile;

            for (int cx = 0; cx < W; cx++)
            for (int cy = 0; cy < H; cy++)
            {
                PickTile(cx, cy, out int set, out int mask);
                // シートは上から 0〜3行目が set0、4〜7行目が set1 …（1行 = 4タイル）
                int col = mask % 4, rowFromTop = set * 4 + mask / 4;
                int sx = col * Tile, sy = sh - (rowFromTop + 1) * Tile; // Unity のピクセルは下から数える
                if (sy < 0) continue; // シートが足りないときは空けておく
                for (int py = 0; py < Tile; py++)
                {
                    int si = (sy + py) * sw + sx;
                    int di = (cy * Tile + py) * dw + cx * Tile;
                    System.Array.Copy(src, si, dst, di, Tile);
                }
                if (set == 1 && mask == 15) AddGrassTufts(dst, dw, cx, cy);
            }
            // 季節の色替えに使うので、元の色を取っておく
            groundTex = tex;
            basePixels = dst;
            seasonPixels = new Color32[dst.Length];
            tex.SetPixels32(dst);
            tex.Apply(false, false);

            var sr = new GameObject("Ground").AddComponent<SpriteRenderer>();
            sr.transform.SetParent(parent, false);
            sr.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), Vector2.zero, Tile);
            sr.sortingOrder = -10000;
            return sr;
        }

        readonly System.Random tuftRng = new System.Random(11);

        /// <summary>
        /// 草だけのマスは同じ絵が並んで単調になるので、ところどころに草むら（明るい・暗い点）を描き足す
        /// </summary>
        void AddGrassTufts(Color32[] dst, int dw, int cx, int cy)
        {
            if (tuftRng.NextDouble() < 0.45) return;
            int baseIdx = (cy * Tile + Tile / 2) * dw + cx * Tile + Tile / 2;
            Color32 g = dst[baseIdx];
            Color32 light = Scale(g, 1.25f), dark = Scale(g, 0.72f);
            int n = tuftRng.Next(2, 5);
            for (int k = 0; k < n; k++)
            {
                int px = tuftRng.Next(2, Tile - 4), py = tuftRng.Next(2, Tile - 4);
                // 「V」の形の小さな草むら。下に影、上に明るい葉先
                Set(dst, dw, cx * Tile + px, cy * Tile + py, dark);
                Set(dst, dw, cx * Tile + px + 2, cy * Tile + py, dark);
                Set(dst, dw, cx * Tile + px + 1, cy * Tile + py, dark);
                Set(dst, dw, cx * Tile + px, cy * Tile + py + 1, light);
                Set(dst, dw, cx * Tile + px + 2, cy * Tile + py + 1, light);
                if (tuftRng.NextDouble() < 0.25) // たまに小さな花
                    Set(dst, dw, cx * Tile + px + 1, cy * Tile + py + 2,
                        tuftRng.NextDouble() < 0.5 ? new Color32(250, 240, 200, 255) : new Color32(250, 200, 90, 255));
            }
        }

        static void Set(Color32[] dst, int dw, int x, int y, Color32 c) => dst[y * dw + x] = c;

        static Color32 Scale(Color32 c, float k) => new Color32(
            (byte)Mathf.Clamp(c.r * k, 0, 255), (byte)Mathf.Clamp(c.g * k, 0, 255), (byte)Mathf.Clamp(c.b * k, 0, 255), 255);

        /// <summary>
        /// セル (cx,cy) の4つの角から、使うタイルセットと角の並び（mask）を決める。
        /// set0 = 海↔砂浜、set1 = 砂浜↔草、set2 = 道↔草。mask = 北西8 + 北東4 + 南西2 + 南東1（upper の角）
        /// </summary>
        void PickTile(int cx, int cy, out int set, out int mask)
        {
            Ground nw = v[cx, cy + 1], ne = v[cx + 1, cy + 1], sw = v[cx, cy], se = v[cx + 1, cy];
            bool hasWater = nw == Ground.Water || ne == Ground.Water || sw == Ground.Water || se == Ground.Water;
            bool hasRoad = nw == Ground.Road || ne == Ground.Road || sw == Ground.Road || se == Ground.Road;

            System.Func<Ground, bool> upper;
            if (hasWater) { set = 0; upper = t => t != Ground.Water; }
            else if (hasRoad) { set = 2; upper = t => t != Ground.Road; }
            else { set = 1; upper = t => t == Ground.Grass; }

            mask = (upper(nw) ? 8 : 0) | (upper(ne) ? 4 : 0) | (upper(sw) ? 2 : 0) | (upper(se) ? 1 : 0);
        }

        // ===== 3. 家を建てる区画 =====

        void FindLots()
        {
            // 道にはさまれた帯ごとに、2×2マスの区画を横に並べる
            float[] rows = { 30f, 24.5f, 8.5f, 2.5f };
            foreach (var ry in rows)
            {
                for (float x = 12f; x <= W - 1.5f; x += 2.5f)
                {
                    if (ry < 4f && x > 40f) continue; // 南東は茶畑にする
                    if (AllGrass(x, ry, 1f)) Lots.Add(new Vector2(x, ry));
                }
            }
            // 多すぎるときは間引く（ゲームのバランスが変わりすぎないように）
            while (Lots.Count > MaxLots) Lots.RemoveAt(rng.Next(Lots.Count));
        }

        /// <summary>中心 (x,y)、半径 r の四角の中がすべて草なら true</summary>
        bool AllGrass(float x, float y, float r)
        {
            for (int ix = Mathf.FloorToInt(x - r); ix <= Mathf.CeilToInt(x + r); ix++)
            for (int iy = Mathf.FloorToInt(y - r); iy <= Mathf.CeilToInt(y + r); iy++)
            {
                if (ix < 0 || iy < 0 || ix > W || iy > H) return false;
                if (v[ix, iy] != Ground.Grass) return false;
            }
            return true;
        }

        bool NearLot(Vector2 p, float dist)
        {
            foreach (var l in Lots)
                if (Mathf.Abs(l.x - p.x) < dist && Mathf.Abs(l.y - p.y) < dist) return true;
            return false;
        }

        // ===== 4. 飾り（橋・松林・竹林・茶畑・ソテツ・石垣・舟） =====

        readonly List<Vector2> decorUsed = new List<Vector2>();

        void PlaceDecor(Transform parent)
        {
            var root = new GameObject("Decor").transform;
            root.SetParent(parent, false);

            // 石橋：南北の道が川を渡るところ
            var bridge = Load("bridge");
            if (bridge != null)
            {
                foreach (var rx in RoadX)
                {
                    // 道が川岸で途切れたところから、向こう岸の道までかける
                    int ry = Mathf.RoundToInt(RiverY(rx));
                    int yN = FirstRoad(rx, ry, 1);
                    int yS = FirstRoad(rx, ry, -1);
                    if (yN < 0 || yS < 0 || yN > H || yS > H) continue;
                    float len = (yN - yS) + 0.6f;
                    var sr = Put(root, bridge, new Vector2(rx, (yN + yS) / 2f), -9000);
                    float spriteLen = bridge.bounds.size.y;
                    // 道は1マス幅なので、橋（2マス幅）は少し細くする
                    sr.transform.localScale = new Vector3(0.75f, len / spriteLen, 1f);
                }
            }

            // 松林：海辺の砂浜のすぐ内側に並べる（吹上浜のような松原）
            var pine = Load("pine");
            if (pine != null)
            {
                for (float y = 1f; y < H - 0.5f; y += 1.7f)
                {
                    if (Mathf.Abs(y - RiverY(SeaEdge(y) + 3f)) < 4.5f) continue;
                    var p = new Vector2(SeaEdge(y) + 3.2f + (float)rng.NextDouble() * 0.8f, y);
                    TryDecor(root, pine, p, 1.2f);
                }
                // 甑島にも少し
                TryDecor(root, pine, new Vector2(4.3f, 31.2f), 1f);
                TryDecor(root, pine, new Vector2(5f, 28.8f), 1f);
            }

            // 竹林：北東の山すそ
            var bamboo = Load("bamboo");
            if (bamboo != null)
            {
                for (int i = 0; i < 60; i++)
                {
                    var p = new Vector2(Rand(14f, W - 1f), Rand(36f, H - 0.8f));
                    if (p.x < 44f && rng.NextDouble() < 0.6) continue; // 西側はまばらに
                    TryDecor(root, bamboo, p, 1.3f);
                }
            }

            // 茶畑：南東の畑。うね（列）にそって並べる
            var tea = Load("tea_field");
            if (tea != null)
            {
                for (float x = 41.5f; x < W - 0.5f; x += 2.1f)
                for (float y = 1.2f; y < 4.2f; y += 2f)
                    TryDecor(root, tea, new Vector2(x, y), 1.9f);
            }

            // 麓の玉石垣と生垣：麓の通りの両側
            var wall = Load("stone_wall");
            if (wall != null)
            {
                float wlen = wall.bounds.size.x;
                for (float x = FumotoFromX + 1f; x < FumotoToX - 0.5f; x += wlen)
                {
                    // 通りの南側（角の行 FumotoRoadY-1）と北側（FumotoRoadY+2）。南北の道と重なるところは空ける
                    foreach (var (row, wy) in new[] { (FumotoRoadY - 1, FumotoRoadY - 1.2f), (FumotoRoadY + 1, FumotoRoadY + 1.2f) })
                    {
                        if (!RowIsGrass(x, row)) continue;
                        var p = new Vector2(x, wy);
                        Put(root, wall, p, Order(p.y));
                    }
                }
            }

            // ソテツ：家のまわりと海辺に、南国らしさを少し
            var palm = Load("sotetsu");
            if (palm != null)
            {
                for (int i = 0; i < 40; i++)
                {
                    var p = new Vector2(Rand(12f, W - 2f), Rand(1f, 35f));
                    if (!NearLot(p, 2.6f)) continue;
                    TryDecor(root, palm, p, 1.4f);
                }
            }

            var seasonTree = Load("tree_spring");
            // 大通りと川ぞいの桜並木
            if (seasonTree != null)
            {
                for (float x = 14f; x < W - 1f; x += 2.6f)
                {
                    foreach (var y in new[] { MainRoadY + 1.3f, RiverY(x) + 4.4f, RiverY(x) - 4.4f })
                    {
                        var tree = TryDecor(root, seasonTree, new Vector2(x, y), 1.8f);
                        if (tree != null) seasonTrees.Add(tree);
                    }
                }
            }

            // 空き地にも木を少し散らす（松と竹）
            if (pine != null || bamboo != null)
            {
                for (int i = 0; i < 110; i++)
                {
                    var p = new Vector2(Rand(12f, W - 1f), Rand(1f, 36f));
                    if (NearLot(p, 2.2f)) continue;
                    var s = rng.NextDouble() < 0.6 ? pine : bamboo;
                    if (s == null) s = pine != null ? pine : bamboo;
                    // 半分くらいは、季節で姿が変わる木（桜→青葉→紅葉→葉の落ちた木）
                    if (seasonTree != null && rng.NextDouble() < 0.6)
                    {
                        var tree = TryDecor(root, seasonTree, p, 2.0f);
                        if (tree != null) seasonTrees.Add(tree);
                    }
                    else TryDecor(root, s, p, 2.2f);
                }
            }

            // 舟：海と川口
            var boat = Load("boat");
            if (boat != null)
            {
                foreach (var p in new[] { new Vector2(2.5f, 12f), new Vector2(6f, 20f), new Vector2(3f, 5f), new Vector2(7.5f, 36f) })
                {
                    if (v[Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y)] != Ground.Water) continue;
                    Put(root, boat, p, -9000);
                }
            }
        }

        /// <summary>near に近い、草だけの空き地をさがして予約する。なければ null</summary>
        public Vector2? FreeSpot(Vector2 near)
        {
            Vector2? best = null;
            float bestD = float.MaxValue;
            for (float x = 13f; x < W - 2f; x += 0.5f)
            for (float y = 2f; y < H - 2f; y += 0.5f)
            {
                var p = new Vector2(x, y);
                float d = (p - near).sqrMagnitude;
                if (d >= bestD || !AllGrass(x, y, 0.9f) || NearLot(p, 2.2f)) continue;
                bool used = false;
                foreach (var u in decorUsed)
                    if ((u - p).sqrMagnitude < 2.2f) { used = true; break; }
                if (used) continue;
                best = p;
                bestD = d;
            }
            if (best.HasValue) decorUsed.Add(best.Value);
            return best;
        }

        /// <summary>列 x を y から dir（+1 北／-1 南）へ進んで、最初に道になる角の y。なければ北は H+1、南は -1</summary>
        int FirstRoad(int x, int y, int dir)
        {
            for (int yy = y; yy >= 0 && yy <= H; yy += dir)
                if (v[x, yy] == Ground.Road) return yy;
            return dir > 0 ? H + 1 : -1;
        }

        /// <summary>角の行 row の、x-1〜x+1 がすべて草なら true</summary>
        bool RowIsGrass(float x, int row)
        {
            for (int ix = Mathf.FloorToInt(x - 1f); ix <= Mathf.CeilToInt(x + 1f); ix++)
                if (ix < 0 || ix > W || v[ix, row] != Ground.Grass) return false;
            return true;
        }

        float Rand(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        static Sprite Load(string name) => Resources.Load<Sprite>("Art/Decor/" + name);

        static int Order(float y) => -Mathf.RoundToInt(y * 10f);

        /// <summary>草の上で、家やほかの飾りと重ならなければ置く</summary>
        SpriteRenderer TryDecor(Transform root, Sprite s, Vector2 p, float spacing)
        {
            if (!AllGrass(p.x, p.y, 0.5f)) return null;
            if (NearLot(p, 1.6f)) return null;
            foreach (var u in decorUsed)
                if ((u - p).sqrMagnitude < spacing * spacing) return null;
            decorUsed.Add(p);
            return Put(root, s, p, Order(p.y - 0.5f));
        }

        static SpriteRenderer Put(Transform root, Sprite s, Vector2 p, int order)
        {
            var sr = new GameObject(s.name).AddComponent<SpriteRenderer>();
            sr.transform.SetParent(root, false);
            sr.transform.localPosition = p;
            sr.sprite = s;
            sr.sortingOrder = order;
            return sr;
        }
    }
}
