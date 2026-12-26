using System.Collections.Generic;
using UnityEngine;

namespace Kagosuki
{
    /// <summary>道を歩く住民たち。町の段階が上がり、移住者が増えるほど人数が増える</summary>
    public class Townsfolk : MonoBehaviour
    {
        class Walker
        {
            public Transform tr;
            public SpriteRenderer sr;
            public Sprite[] frames;
            public Vector2Int from, to;
            public float t, speed;
        }

        static readonly int[] CountByStage = { 4, 10, 18, 28 };
        const int MaxWalkers = 45;

        // 10×15 ドットの人。H=髪 S=肌 K=目 C=服 P=ズボン B=くつ
        static readonly string[] Body =
        {
            "..HHHHHH..", ".HHHHHHHH.", ".HHSSSSHH.", ".HSKSSKSH.", ".HSSSSSSH.",
            "..SSSSSS..", "...CCCC...", "..CCCCCC..", ".SCCCCCCS.", ".SCCCCCCS.", "..CCCCCC..",
        };
        static readonly string[] LegsA = { "..PPPPPP..", "..PP..PP..", "..PP..PP..", "..BB..BB.." };
        static readonly string[] LegsB = { "..PPPPPP..", "...PPPP...", "...PPPP...", "...BBBB..." };

        static readonly Color32[] Hair = { C(60, 42, 34), C(35, 32, 40), C(120, 76, 45), C(200, 200, 205) };
        static readonly Color32[] Clothes = { C(214, 90, 70), C(80, 130, 200), C(240, 190, 80), C(110, 170, 100), C(160, 110, 180), C(245, 240, 230) };
        static readonly Color32[] Pants = { C(60, 70, 110), C(90, 75, 65), C(50, 50, 55) };

        static Color32 C(byte r, byte g, byte b) => new Color32(r, g, b, 255);

        readonly List<Walker> walkers = new List<Walker>();
        readonly List<Vector2Int> roads = new List<Vector2Int>();
        TownMap map;

        public int Count => walkers.Count;

        public void Init(TownMap m)
        {
            map = m;
            for (int x = 1; x < TownMap.W; x++)
            for (int y = 1; y < TownMap.H; y++)
                if (map.At(x, y) == Ground.Road) roads.Add(new Vector2Int(x, y));
        }

        /// <summary>段階と移住者の数に合わせて人数をそろえる</summary>
        public void SetPopulation(int stage, int newcomers)
        {
            if (roads.Count == 0) return;
            int target = Mathf.Min(MaxWalkers, CountByStage[Mathf.Clamp(stage, 0, 3)] + newcomers / 4);
            while (walkers.Count < target) Spawn();
        }

        void Spawn()
        {
            var go = new GameObject("Resident");
            go.transform.SetParent(transform, false);
            var w = new Walker
            {
                tr = go.transform,
                sr = go.AddComponent<SpriteRenderer>(),
                frames = MakeFrames(),
                from = roads[Random.Range(0, roads.Count)],
                speed = Random.Range(0.6f, 1.1f),
            };
            w.to = Next(w.from, w.from);
            walkers.Add(w);
        }

        /// <summary>となりの道の角を選ぶ。行き止まりでなければ、来た道にはもどらない</summary>
        Vector2Int Next(Vector2Int at, Vector2Int prev)
        {
            var options = new List<Vector2Int>();
            foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
            {
                var p = at + d;
                if (p != prev && p.x > 0 && p.y > 0 && p.x < TownMap.W && p.y < TownMap.H && map.At(p.x, p.y) == Ground.Road)
                    options.Add(p);
            }
            return options.Count > 0 ? options[Random.Range(0, options.Count)] : prev;
        }

        void Update()
        {
            foreach (var w in walkers)
            {
                w.t += Time.deltaTime * w.speed;
                if (w.t >= 1f)
                {
                    w.t = 0f;
                    var next = Next(w.to, w.from);
                    w.from = w.to;
                    w.to = next;
                }
                var pos = Vector2.Lerp(w.from, w.to, w.t);
                w.tr.localPosition = new Vector3(pos.x, pos.y + 0.25f, 0f);
                w.sr.sortingOrder = -Mathf.RoundToInt(pos.y * 10f);
                w.sr.sprite = w.frames[(int)(Time.time * 4f * w.speed) % 2];
            }
        }

        static readonly Dictionary<bool, List<Sprite>> portraits = new Dictionary<bool, List<Sprite>>();

        /// <summary>人の絵を1枚返す（画面やお祭りの人だかり用）。8人分だけ作って使い回す</summary>
        public static Sprite Portrait(bool senior)
        {
            if (!portraits.TryGetValue(senior, out var list) || list[0] == null)
            {
                list = new List<Sprite>();
                for (int i = 0; i < 8; i++)
                    list.Add(Draw(LegsA, senior ? Hair[3] : Hair[i % 3], Clothes[i % Clothes.Length], Pants[i % Pants.Length]));
                portraits[senior] = list;
            }
            return list[Random.Range(0, list.Count)];
        }

        static Sprite[] MakeFrames()
        {
            var hair = Hair[Random.Range(0, Hair.Length)];
            var cloth = Clothes[Random.Range(0, Clothes.Length)];
            var pants = Pants[Random.Range(0, Pants.Length)];
            return new[] { Draw(LegsA, hair, cloth, pants), Draw(LegsB, hair, cloth, pants) };
        }

        static Sprite Draw(string[] legs, Color32 hair, Color32 cloth, Color32 pants)
        {
            int w = 10, h = Body.Length + legs.Length;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            for (int row = 0; row < h; row++)
            {
                string line = row < Body.Length ? Body[row] : legs[row - Body.Length];
                for (int x = 0; x < w; x++)
                    px[(h - 1 - row) * w + x] = line[x] switch
                    {
                        'H' => hair,
                        'S' => C(245, 205, 170),
                        'K' => C(40, 30, 30),
                        'C' => cloth,
                        'P' => pants,
                        'B' => C(50, 38, 32),
                        _ => new Color32(0, 0, 0, 0),
                    };
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.3f), 18f);
        }
    }
}
