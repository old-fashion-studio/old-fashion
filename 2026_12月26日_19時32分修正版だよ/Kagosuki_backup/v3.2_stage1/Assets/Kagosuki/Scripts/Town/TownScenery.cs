using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Kagosuki
{
    /// <summary>
    /// 町づくりの成果を、町の見た目に出す。
    ///  買い物 → 大通りの屋台 / 仕事 → 工房 / 子育て → 公園 / 交通 → バス
    ///  交流度 → 広場に集まる人 / 行事の月 → 出店・人だかり・大綱
    /// </summary>
    public class TownScenery : MonoBehaviour
    {
        const float RoadY = 27f; // 大通り

        TownMap map;
        TownLife life;
        TimeManager time;
        Vector2 center;
        readonly List<GameObject> stalls = new List<GameObject>();
        readonly List<GameObject> workshops = new List<GameObject>();
        readonly List<GameObject> parks = new List<GameObject>();
        readonly List<GameObject> circles = new List<GameObject>();
        GameObject fair;
        SpriteRenderer bus;
        float busT;

        public void Init(TownMap m, TownLife l, TimeManager t, Vector2 focus)
        {
            map = m;
            life = l;
            time = t;
            center = focus;
            life.OnChanged += Refresh;
        }

        public void Refresh()
        {
            if (map == null) return;
            while (stalls.Count < life.Level(Env.Shopping) * 3) stalls.Add(Stall(transform, stalls.Count));
            Grow(workshops, life.Level(Env.Work), "workshop");
            Grow(parks, life.Level(Env.Childcare), "park");
            if (bus == null && life.Level(Env.Transport) > 0) bus = Put(transform, "bus", new Vector2(14f, RoadY));

            // 交流度が上がると、輪になって話す人が増える。下がるといなくなる
            int want = life.Exchange >= 80 ? 3 : life.Exchange >= 50 ? 2 : life.Exchange >= 25 ? 1 : 0;
            while (circles.Count < want)
            {
                var root = new GameObject("Circle");
                root.transform.SetParent(transform, false);
                circles.Add(root);
                var p = map.FreeSpot(center);
                if (!p.HasValue) continue;
                for (int i = 0; i < 5; i++)
                {
                    float a = i * Mathf.PI * 2f / 5f;
                    Person(root.transform, p.Value + new Vector2(Mathf.Cos(a) * 0.75f, Mathf.Sin(a) * 0.5f), i % 3 == 0);
                }
            }
            for (int i = 0; i < circles.Count; i++) circles[i].SetActive(i < want);
        }

        void Grow(List<GameObject> list, int want, string art)
        {
            while (list.Count < want)
            {
                var p = map.FreeSpot(center);
                if (!p.HasValue) return;
                list.Add(Put(transform, art, p.Value).gameObject);
            }
        }

        /// <summary>行事の月は、大通りに出店と人だかり。大綱引の月は、道いっぱいの綱も出す</summary>
        public void SetFestival(bool on, bool rope)
        {
            if (fair != null) Destroy(fair);
            fair = null;
            if (!on || map == null) return;
            fair = new GameObject("Fair");
            fair.transform.SetParent(transform, false);
            for (int i = 0; i < 6; i++) Stall(fair.transform, i, 28.1f);
            for (int i = 0; i < 34; i++)
            {
                float x = center.x - 9f + i * 0.55f;
                float y = rope ? RoadY + (i % 2 == 0 ? 0.28f : -0.35f) : RoadY + Random.Range(-0.7f, 0.8f);
                Person(fair.transform, new Vector2(x, y), i % 5 == 0);
            }
            if (!rope) return;
            for (int i = 0; i < 10; i++) Put(fair.transform, "rope", new Vector2(center.x - 9f + i * 2f, RoadY));
        }

        GameObject Stall(Transform root, int i, float y = 25.95f) =>
            Put(root, "yatai", new Vector2(center.x + (i % 2 == 0 ? 1 : -1) * (2f + i / 2 * 2.6f), y)).gameObject;

        SpriteRenderer Put(Transform root, string art, Vector2 p)
        {
            var sr = new GameObject(art).AddComponent<SpriteRenderer>();
            sr.transform.SetParent(root, false);
            sr.transform.localPosition = p;
            sr.sprite = Resources.Load<Sprite>("Art/Decor/" + art);
            sr.sortingOrder = -Mathf.RoundToInt((p.y - 0.4f) * 10f);
            return sr;
        }

        readonly List<(Transform tr, Vector2 home, float phase)> people = new List<(Transform, Vector2, float)>();

        void Person(Transform root, Vector2 p, bool senior)
        {
            var sr = new GameObject("Person").AddComponent<SpriteRenderer>();
            sr.transform.SetParent(root, false);
            sr.transform.localPosition = p;
            sr.sprite = Townsfolk.Portrait(senior);
            sr.sortingOrder = -Mathf.RoundToInt(p.y * 10f) + 1;
            people.Add((sr.transform, p, Random.value * 6f));
        }

        void Update()
        {
            for (int i = people.Count - 1; i >= 0; i--)
            {
                var (tr, home, phase) = people[i];
                if (tr == null) people.RemoveAt(i);
                else tr.localPosition = home + new Vector2(0f, Mathf.Abs(Mathf.Sin(Time.time * 4f + phase)) * 0.12f);
            }
            if (bus == null || time.Paused) return;
            busT += Time.deltaTime * 0.045f;
            float k = Mathf.PingPong(busT, 1f);
            bus.flipX = busT % 2f > 1f;
            bus.transform.localPosition = new Vector3(Mathf.Lerp(17f, 57f, k), RoadY + (bus.flipX ? 0.35f : -0.15f), 0f);
        }
    }
}
