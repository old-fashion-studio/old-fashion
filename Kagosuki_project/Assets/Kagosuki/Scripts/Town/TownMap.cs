using System.Collections.Generic;
using UnityEngine;

namespace Kagosuki
{
    public enum Ground : byte { Water, Sand, Grass, Road }

    /// <summary>地区。甑島は別のマップにする予定なので、ここには入れない</summary>
    public enum Area { Town, Fumoto, Farm }

    public static class Areas
    {
        public static readonly Area[] All = { Area.Town, Area.Fumoto, Area.Farm };

        /// <summary>場所から地区を決める。東側の北が入来麓、南が農村・自然</summary>
        public static Area At(Vector2 p) => p.x < 48.5f ? Area.Town : p.y > 23f ? Area.Fumoto : Area.Farm;

        public static string Name(Area a) => a == Area.Town ? "川内中心市街地" : a == Area.Fumoto ? "入来麓エリア" : "農村・自然エリア";
        public static string Short(Area a) => a == Area.Town ? "市街地" : a == Area.Fumoto ? "入来麓" : "農村・自然";
        /// <summary>「農村3番地」のように、番地の前につける名前</summary>
        public static string Prefix(Area a) => a == Area.Farm ? "農村" : Short(a);
        public static Vector2 Center(Area a) => a == Area.Town ? new Vector2(29f, 29.5f) : a == Area.Fumoto ? new Vector2(63f, 35f) : new Vector2(61f, 12f);
        public static float ViewSize(Area a) => a == Area.Town ? 11.5f : 8.5f;
    }

    /// <summary>
    /// 薩摩川内市をイメージした、3つの地区のマップを作る（本当の地図を縮めて、遊びやすく並べかえたもの）。
    /// 西に東シナ海、町の真ん中を川内川が流れる。
    ///  川内中心市街地 … 川の両側。北に大通りと商店街、南に駅と線路
    ///  入来麓         … 北東。石垣の道がまがりくねる、武家屋敷の町
    ///  農村・自然     … 南東。田んぼと茶畑
    ///
    /// 地面は「角の地形」で選ぶタイル（Wangタイル）を、ゲーム開始時に1枚の絵へ貼り合わせる。
    /// 1マス = 1ワールド単位 = 32px。マップの左下が (0,0)。
    /// </summary>
    public class TownMap
    {
        public const int W = 76, H = 48, Tile = 32;
        public Rect Bounds => new Rect(0, 0, W, H);

        // 地形は格子の「角」(W+1)×(H+1) に持つ。タイルは4つの角の組み合わせで決まる
        readonly Ground[,] v = new Ground[W + 1, H + 1];

        public readonly List<Vector2> Lots = new List<Vector2>();
        public SpriteRenderer GroundRenderer { get; private set; }

        public const int MainRoadY = 32;     // 大通り
        public const int MainFromX = 13, MainToX = 50;
        public const float TrackY = 4f;      // 線路

        /// <summary>はじめに映す場所（大通りのまん中）</summary>
        public static readonly Vector2 StartView = new Vector2(29f, 31f);

        // 道は、角の座標をつないだ折れ線で決める。入来麓は、まがり角の多い道にする
        static readonly int[][] RoadLines =
        {
            new[] { MainFromX, MainRoadY, MainToX, MainRoadY }, // 大通り
            new[] { 18, 39, 42, 39 },                           // 北の住宅街
            new[] { 22, 39, 22, 11 }, new[] { 36, 39, 36, 11 }, // 川をわたる道
            new[] { 16, 11, 47, 11, 47, 13, 73, 13 },           // 駅前の道から、農村へ
            new[] { 29, 11, 29, 9 },                            // 駅の前
            new[] { 54, 13, 54, 8, 67, 8, 67, 13 },             // 田んぼの道
        };
        static readonly int[][] FumotoLines =
        {
            new[] { MainToX, MainRoadY, 54, MainRoadY, 54, 36, 61, 36, 61, 40, 71, 40, 71, 32, 61, 32 },
            new[] { 61, 36, 61, 13 },
        };
        static readonly int[] BridgeX = { 22, 36, 61 };

        /// <summary>場所が決まっている建物</summary>
        public static readonly (SpotKind kind, Vector2 pos)[] SpotPlaces =
        {
            (SpotKind.CityHall, new Vector2(25.5f, 29.4f)), (SpotKind.Company, new Vector2(40.5f, 29.4f)), (SpotKind.Shop, new Vector2(32.5f, 34.9f)),
        };
        public static readonly (LandmarkKind kind, Vector2 pos)[] LandmarkPlaces =
        {
            (LandmarkKind.Station, new Vector2(29f, 7.2f)), (LandmarkKind.Guide, new Vector2(66f, 36.2f)),
            (LandmarkKind.Plant, new Vector2(70f, 16f)), (LandmarkKind.Market, new Vector2(57.5f, 15.9f)), (LandmarkKind.Port, new Vector2(9.6f, 30.5f)),
        };
        static readonly (string art, Vector2 pos)[] StreetShops =
        {
            ("shop_blue", new Vector2(26.8f, 34.9f)), ("shop_red", new Vector2(29.6f, 34.9f)), ("shop_blue", new Vector2(39f, 34.9f)),
        };

        /// <summary>田んぼ（rice）と茶畑の場所</summary>
        static readonly (bool rice, Rect area)[] Fields =
        {
            (true, new Rect(55.5f, 9.4f, 10f, 2f)), (true, new Rect(55.5f, 5.2f, 10f, 2f)),
            (false, new Rect(68.8f, 5.6f, 6f, 6f)), (false, new Rect(63.2f, 18.2f, 12f, 2f)),
        };

        // 地区ごとの家の数（市役所などは入れない）
        static int LotCount(Area a) => a == Area.Town ? 28 : a == Area.Fumoto ? 15 : 7;

        static float SeaEdge(float y) => 8f + 1.5f * Mathf.Sin(y * 0.22f);
        static float RiverY(float x) => 21f + 2.5f * Mathf.Sin(x * 0.11f + 0.6f);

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

            foreach (var p in SpotPlaces) Block(p.pos, 1.5f, 1.4f);
            foreach (var p in LandmarkPlaces) Block(p.pos, p.kind == LandmarkKind.Station ? 2.6f : 1.8f, 1.5f);
            foreach (var p in StreetShops) Block(p.pos, 1.3f, 1.3f);
            foreach (var f in Fields) blocks.Add(new Rect(f.area.x + 0.4f, f.area.y + 0.4f, f.area.width - 0.8f, f.area.height - 0.8f));
            blocks.Add(new Rect(0f, 0f, W, TrackY + 1f)); // 線路と、その南
            Block(new Vector2(48f, 40.2f), 2.6f, 1.6f); // 市街地と入来麓のあいだの山
            Block(new Vector2(46.5f, 36.6f), 2f, 1.2f);

            Layout();
            GroundRenderer = PaintGround(sheet, parent);
            FindLots();
            ReservePlaces();
            PlaceDecor(parent);
            return true;
        }

        /// <summary>施設を置ける場所。1つの地区に5か所まで（農村・自然は空き地が少なく4か所）。いつも同じ順になる（セーブデータは番号で覚える）</summary>
        public readonly List<(Area area, Vector2 pos)> Sites = new List<(Area, Vector2)>();
        /// <summary>葵・健太・美咲が立っている場所</summary>
        public readonly List<Vector2> PeoplePlaces = new List<Vector2>();

        static readonly Vector2[] SiteOffsets = { new Vector2(-6f, 4f), new Vector2(7f, 4f), new Vector2(-7f, -5f), new Vector2(6f, -5f), new Vector2(0f, 0f), new Vector2(9f, 0f), new Vector2(-10f, 0f), new Vector2(2f, 8f) };
        const int SitesPerArea = 5;
        static readonly Vector2[] PeopleNear = { new Vector2(30.5f, 30f), new Vector2(66f, 15.5f), new Vector2(64f, 34f) };

        /// <summary>木を植える前に、人の立つ場所と、施設を置ける空き地をあけておく</summary>
        void ReservePlaces()
        {
            foreach (var near in PeopleNear)
            {
                var p = FreeSpot(near) ?? near;
                PeoplePlaces.Add(p);
                Block(p, 0.7f, 0.9f);
            }
            foreach (var a in Areas.All)
            foreach (var o in SiteOffsets)
            {
                if (Sites.FindAll(s => s.area == a).Count >= SitesPerArea) break;
                var p = FreeSpot(Areas.Center(a) + o * (a == Area.Town ? 1.2f : 0.9f), a);
                if (!p.HasValue) continue;
                Sites.Add((a, p.Value));
                Block(p.Value, 1.25f, 1.25f);
            }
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
            foreach (var h in hills)
                h.color = s == Season.Autumn ? new Color(1f, 0.82f, 0.6f) : s == Season.Winter ? new Color(0.86f, 0.84f, 0.84f) : Color.white;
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
                if (!lantern)
                {
                    for (int x = MainFromX + 1; x < MainToX; x += 3)
                        if (v[x, MainRoadY] == Ground.Road) Put(root.transform, sprite, new Vector2(x + 0.5f, MainRoadY + 0.9f), Order(MainRoadY + 0.5f));
                    continue;
                }
                int n = 0;
                foreach (var c in Corners(FumotoLines[0]))
                    if (n++ % 3 == 1) Put(root.transform, sprite, new Vector2(c.x + 0.6f, c.y + 0.9f), Order(c.y + 0.5f));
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

                // 川内川（東から西の海へ流れる）
                if (x > sea - 1f)
                {
                    float dr = Mathf.Abs(y - RiverY(x));
                    if (dr < 1.6f) t = Ground.Water;
                    else if (dr < 2.6f && t == Ground.Grass) t = Ground.Sand;
                }

                v[x, y] = t;
            }

            foreach (var lines in new[] { RoadLines, FumotoLines })
            foreach (var line in lines)
            foreach (var c in Corners(line))
                if (v[c.x, c.y] == Ground.Grass) v[c.x, c.y] = Ground.Road;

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

        /// <summary>折れ線の上にある角を、順に返す</summary>
        static IEnumerable<Vector2Int> Corners(int[] line)
        {
            var p = new Vector2Int(line[0], line[1]);
            yield return p;
            for (int i = 2; i < line.Length; i += 2)
            {
                var to = new Vector2Int(line[i], line[i + 1]);
                while (p != to)
                {
                    p += new Vector2Int(System.Math.Sign(to.x - p.x), System.Math.Sign(to.y - p.y));
                    yield return p;
                }
            }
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
            // 道のすぐ横を家の候補にして、地区ごとに決まった数だけ選ぶ。
            // 種を固定した乱数で選ぶので、ところどころに空き地ができて、自然な町なみになる
            var candidates = new List<Vector2>();
            foreach (var lines in new[] { RoadLines, FumotoLines })
            foreach (var line in lines)
            foreach (var c in Corners(line))
            {
                if (v[c.x, c.y] != Ground.Road) continue;
                candidates.Add(new Vector2(c.x + 0.4f, c.y + 2.9f));
                candidates.Add(new Vector2(c.x + 0.4f, c.y - 2.6f));
                candidates.Add(new Vector2(c.x + 2.4f, c.y));
                candidates.Add(new Vector2(c.x - 2.4f, c.y));
            }
            for (int i = candidates.Count - 1; i > 0; i--)
            {
                int k = rng.Next(i + 1);
                (candidates[i], candidates[k]) = (candidates[k], candidates[i]);
            }
            foreach (Area a in System.Enum.GetValues(typeof(Area)))
            {
                int left = LotCount(a);
                foreach (var p in candidates)
                {
                    if (left == 0) break;
                    if (Areas.At(p) != a || !AllGrass(p.x, p.y, 1f) || InBlock(p, 1.2f)) continue;
                    bool close = false;
                    foreach (var l in Lots)
                        if (Mathf.Abs(l.x - p.x) < 2.5f && Mathf.Abs(l.y - p.y) < 2.3f) { close = true; break; }
                    if (close) continue;
                    Lots.Add(p);
                    left--;
                }
            }
        }

        readonly List<Rect> blocks = new List<Rect>(); // 家も木も置かない場所
        void Block(Vector2 c, float hw, float hh) => blocks.Add(new Rect(c.x - hw, c.y - hh, hw * 2f, hh * 2f));

        bool InBlock(Vector2 p, float margin)
        {
            foreach (var b in blocks)
                if (p.x > b.xMin - margin && p.x < b.xMax + margin && p.y > b.yMin - margin && p.y < b.yMax + margin) return true;
            return false;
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
            if (InBlock(p, dist - 1.2f)) return true;
            foreach (var l in Lots)
                if (Mathf.Abs(l.x - p.x) < dist && Mathf.Abs(l.y - p.y) < dist) return true;
            return false;
        }

        // ===== 4. 飾り（橋・松林・竹林・茶畑・ソテツ・石垣・舟） =====

        readonly List<Vector2> decorUsed = new List<Vector2>();

        readonly List<SpriteRenderer> hills = new List<SpriteRenderer>();

        void PlaceDecor(Transform parent)
        {
            var root = new GameObject("Decor").transform;
            root.SetParent(parent, false);
            Sprite bridge = Load("bridge"), pine = Load("pine"), bamboo = Load("bamboo"), wall = Load("stone_wall"),
                palm = Load("sotetsu"), seasonTree = Load("tree_spring"), track = Load("track"), hill = Load("hill"), boat = Load("boat");

            // 線路：南のはしを東西に走る
            for (float x = 12f; track != null && x < W + 0.5f; x += 1f) Put(root, track, new Vector2(x, TrackY), -9500);

            // 山：北のはしと、地区のあいだ。西の山は、線路のトンネルに見えるように手前に出す
            if (hill != null)
            {
                for (float x = 14f; x < W; x += 5.2f) Hill(root, hill, new Vector2(x, 45.9f + 0.4f * Mathf.Sin(x)));
                Hill(root, hill, new Vector2(48f, 40.5f));
                Hill(root, hill, new Vector2(46.5f, 36.9f), 0.7f);
                Hill(root, hill, new Vector2(12.6f, 4.9f), 0.8f);
                Hill(root, hill, new Vector2(74.3f, 26.6f), 0.7f);
            }

            // 石橋：道が川を渡るところ
            foreach (var rx in BridgeX)
            {
                if (bridge == null) break;
                // 道が川岸で途切れたところから、向こう岸の道までかける
                int ry = Mathf.RoundToInt(RiverY(rx));
                int yN = FirstRoad(rx, ry, 1);
                int yS = FirstRoad(rx, ry, -1);
                if (yN < 0 || yS < 0 || yN > H || yS > H) continue;
                float len = (yN - yS) + 0.6f;
                var sr = Put(root, bridge, new Vector2(rx, (yN + yS) / 2f), -9000);
                // 道は1マス幅なので、橋（2マス幅）は少し細くする
                sr.transform.localScale = new Vector3(0.75f, len / bridge.bounds.size.y, 1f);
            }

            // 商店街にならぶ店（見た目だけ）
            foreach (var (art, p) in StreetShops)
            {
                var sprite = Resources.Load<Sprite>("Art/Buildings/" + art);
                if (sprite != null) Put(root, sprite, p + new Vector2(0f, 0.25f), Order(p.y + 0.25f)).transform.localScale = Vector3.one * 2.4f;
            }

            // 田んぼと茶畑：決めた場所に、すきまなく並べる
            Sprite paddy = Load("paddy"), tea = Load("tea_field");
            foreach (var (rice, f) in Fields)
            {
                var s = rice ? paddy : tea;
                for (float x = f.xMin + 1f; s != null && x < f.xMax; x += 2f)
                for (float y = f.yMin + 1f; y < f.yMax; y += 2f)
                    if (AllGrass(x, y, 0.5f)) Put(root, s, new Vector2(x, y), rice ? -9000 : Order(y - 0.5f)); // 田んぼは平らなので、いちばん下に
            }

            // 麓の玉石垣と生垣：横にのびる道の両側
            if (wall != null)
            {
                foreach (var line in FumotoLines)
                {
                    int i = 0;
                    foreach (var c in Corners(line))
                    {
                        if (i++ % 2 != 0) continue;
                        foreach (var (row, wy) in new[] { (c.y - 1, c.y - 1.2f), (c.y + 1, c.y + 1.2f) })
                            if (v[c.x, c.y] == Ground.Road && Areas.At(c) == Area.Fumoto && RowIsGrass(c.x, row)) Put(root, wall, new Vector2(c.x, wy), Order(wy));
                    }
                }
            }

            // 松林：海辺の砂浜のすぐ内側
            for (float y = 6f; pine != null && y < H - 4f; y += 1.7f)
            {
                if (Mathf.Abs(y - RiverY(SeaEdge(y) + 3f)) < 4.5f) continue;
                TryDecor(root, pine, new Vector2(SeaEdge(y) + 3.2f + (float)rng.NextDouble() * 0.8f, y), 1.2f);
            }

            // 森：地区のあいだと、北の山すそ。入来麓のまわりは竹林にする
            for (int i = 0; i < 260; i++)
            {
                var p = rng.NextDouble() < 0.5 ? new Vector2(Rand(43f, 53f), Rand(6f, 44f)) : new Vector2(Rand(14f, W - 1f), Rand(41f, 45f));
                if (NearLot(p, 2.0f)) continue;
                TryDecor(root, Areas.At(p) == Area.Fumoto || rng.NextDouble() < 0.3 ? bamboo : pine, p, 1.3f);
            }

            // ソテツ：市街地の家のまわりに、南国らしさを少し
            for (int i = 0; palm != null && i < 40; i++)
            {
                var p = new Vector2(Rand(12f, 46f), Rand(6f, 41f));
                if (NearLot(p, 2.6f)) TryDecor(root, palm, p, 1.4f);
            }

            // 大通りと川ぞいの桜並木
            for (float x = 14f; x < W - 1f; x += 2.6f)
            foreach (var y in new[] { MainRoadY + 1.3f, RiverY(x) + 4.4f, RiverY(x) - 4.4f })
                AddSeasonTree(root, seasonTree, new Vector2(x, y), 1.8f);

            // 空き地にも木を少し散らす。半分くらいは、季節で姿が変わる木（桜→青葉→紅葉→葉の落ちた木）
            for (int i = 0; i < 150; i++)
            {
                var p = new Vector2(Rand(12f, W - 1f), Rand(5f, 43f));
                if (NearLot(p, 2.2f)) continue;
                if (rng.NextDouble() < 0.6) AddSeasonTree(root, seasonTree, p, 2.0f);
                else TryDecor(root, rng.NextDouble() < 0.6 ? pine : bamboo, p, 2.2f);
            }

            // 舟：海と川口。港には、島へわたる船
            foreach (var p in new[] { new Vector2(2.5f, 14f), new Vector2(5f, 23f), new Vector2(3f, 7f), new Vector2(5f, 41f) })
                if (boat != null && v[Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y)] == Ground.Water) Put(root, boat, p, -9000);
            var ferry = Load("ferry");
            if (ferry != null) Put(root, ferry, new Vector2(5f, 31.4f), -8999);
        }

        void Hill(Transform root, Sprite s, Vector2 p, float scale = 1f)
        {
            var sr = Put(root, s, p, Order(p.y - 1.5f * scale));
            sr.transform.localScale = Vector3.one * scale;
            hills.Add(sr);
            Block(p + new Vector2(0f, -0.3f), 2.6f * scale, 1.4f * scale);
        }

        void AddSeasonTree(Transform root, Sprite s, Vector2 p, float spacing)
        {
            var tree = TryDecor(root, s, p, spacing);
            if (tree != null) seasonTrees.Add(tree);
        }

        /// <summary>near に近い、草だけの空き地をさがして予約する。なければ null</summary>
        public Vector2? FreeSpot(Vector2 near, Area? only = null)
        {
            Vector2? best = null;
            float bestD = float.MaxValue;
            for (float x = 13f; x < W - 2f; x += 0.5f)
            for (float y = 6f; y < H - 5f; y += 0.5f)
            {
                var p = new Vector2(x, y);
                float d = (p - near).sqrMagnitude;
                if (only.HasValue && Areas.At(p) != only.Value) continue;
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
            if (s == null || !AllGrass(p.x, p.y, 0.5f)) return null;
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
