using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Kagosuki
{
    public enum PickGame { Tea, Cleanup }

    /// <summary>
    /// クリックするだけの、短いミニゲーム。
    ///  新茶 … 出てくる新芽をクリックしてつむ（しばらくすると、かくれる）
    ///  清掃 … 道に落ちているごみをクリックして拾う
    /// </summary>
    public class PickPanel : MonoBehaviour
    {
        const float Length = 12f;
        const int Total = 14;   // 出てくる数
        const int Goal = 8;     // 成功のめやす
        const float LeafStay = 2.6f; // 新芽が見えている秒数
        static readonly Vector2 Field = new Vector2(1440f, 510f);
        static readonly string[] Trash = { "trash_can", "trash_bottle", "trash_paper", "trash_bag" };

        public enum Rank { Retry, Good, Perfect }

        class Item
        {
            public RectTransform rt;
            public float born, dead;
            public bool taken;
        }

        TimeManager time;
        Text title, message, count;
        Image field;
        RectTransform fieldRt, timeFill;
        Button next;
        PickGame game;
        float clock, ready;
        int got;
        bool playing;
        readonly List<Item> items = new List<Item>();
        Action<Rank> onDone;

        public bool Playing => playing && ready <= 0f;

        public static PickPanel Create(Transform canvas, TimeManager t)
        {
            var dim = UIKit.CreateImage(canvas, new Color(0f, 0f, 0f, 0.6f), "PickPanel");
            UIKit.Stretch(dim.rectTransform);
            var p = dim.gameObject.AddComponent<PickPanel>();
            p.time = t;
            p.Build(UIKit.CreateWindow(dim.transform, new Vector2(1560f, 900f)));
            dim.gameObject.SetActive(false);
            return p;
        }

        void Build(RectTransform win)
        {
            var top = new Vector2(0.5f, 1f);
            title = UIKit.CreateTitle(win, "", 50, TextAnchor.MiddleCenter);
            message = UIKit.CreateText(win, "", 32, UIKit.Ink, TextAnchor.MiddleLeft);
            UIKit.Place(message.rectTransform, top, new Vector2(-150f, -126f), new Vector2(1140f, 60f));
            count = UIKit.CreateText(win, "", 38, UIKit.Crimson, TextAnchor.MiddleRight);
            UIKit.Place(count.rectTransform, top, new Vector2(520f, -126f), new Vector2(400f, 60f));
            field = UIKit.CreateImage(win, Color.white, "Field");
            fieldRt = field.rectTransform;
            UIKit.Place(fieldRt, top, new Vector2(0f, -192f), Field);
            var bar = UIKit.CreateImage(win, new Color(0.75f, 0.7f, 0.62f), "Time");
            UIKit.Place(bar.rectTransform, top, new Vector2(0f, -712f), new Vector2(Field.x, 20f));
            var fill = UIKit.CreateImage(bar.transform, UIKit.Accent, "Fill");
            timeFill = fill.rectTransform;
            UIKit.Stretch(timeFill);
            next = UIKit.CreateButton(win, "結果を見る", 38, Close);
            UIKit.Place((RectTransform)next.transform, top, new Vector2(0f, -746f), new Vector2(560f, 90f));
        }

        public void Show(PickGame g, Action<Rank> done)
        {
            game = g;
            onDone = done;
            time.Paused = true;
            gameObject.SetActive(true);
            bool tea = g == PickGame.Tea;
            title.text = tea ? "新茶の収穫" : "みんなで町のそうじ";
            message.text = tea ? "明るい緑の新芽が出たら、クリックしてつもう！" : "落ちているごみを、クリックして拾おう！";
            field.Skin(tea ? "pick_tea" : "pick_street");
            foreach (var i in items) if (i.rt != null) Destroy(i.rt.gameObject);
            items.Clear();
            clock = 0f;
            ready = 1.2f;
            got = 0;
            playing = true;
            next.gameObject.SetActive(false);
            timeFill.anchorMax = Vector2.one;
            for (int i = 0; i < Total; i++) items.Add(Make(i));
            ShowCount();
        }

        Item Make(int i)
        {
            bool tea = game == PickGame.Tea;
            var item = new Item { born = tea ? i * (Length - LeafStay) / (Total - 1) : 0f };
            item.dead = tea ? item.born + LeafStay : float.MaxValue;
            var hit = UIKit.CreateImage(fieldRt, Color.clear, "Pick"); // 少し外れても取れるよう、絵より広くする
            item.rt = hit.rectTransform;
            // 7列×2段に1つずつ置いて、重ならないようにする
            int cell = tea ? i * 5 % Total : i;
            float w = Field.x / 7f, h = tea ? 175f : 150f;
            var p = new Vector2((cell % 7 + 0.5f) * w + UnityEngine.Random.Range(-28f, 28f), 90f + cell / 7 * h + UnityEngine.Random.Range(-14f, 14f));
            UIKit.Place(item.rt, Vector2.zero, p, new Vector2(150f, 140f));
            item.rt.pivot = new Vector2(0.5f, 0.5f);
            var pic = UIKit.CreateImage(item.rt, Color.white, "Picture");
            pic.raycastTarget = false;
            pic.sprite = Resources.Load<Sprite>("Art/Icons/" + (tea ? "pick_leaf" : Trash[i % Trash.Length]));
            pic.preserveAspect = true;
            UIKit.Place(pic.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * 96f);
            hit.gameObject.AddComponent<PressTarget>().onPress = () => Take(item);
            item.rt.gameObject.SetActive(!tea);
            return item;
        }

        void Take(Item i)
        {
            if (!Playing || i.taken) return;
            i.taken = true;
            i.rt.gameObject.SetActive(false);
            got++;
            Sound.Play("se_click");
            ShowCount();
            if (got == Total) Finish();
        }

        /// <summary>見えているものを1つ取る（動作テスト用）</summary>
        public bool TakeOne()
        {
            var i = items.Find(x => !x.taken && x.rt.gameObject.activeSelf);
            if (i == null || !Playing) return false;
            Take(i);
            return true;
        }

        void ShowCount() => count.text = $"{got} / {Total}";

        void Update()
        {
            if (!playing) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (ready > 0f)
            {
                ready -= dt;
                return;
            }
            clock += dt;
            timeFill.anchorMax = new Vector2(Mathf.Clamp01(1f - clock / Length), 1f);
            if (game == PickGame.Tea)
                foreach (var i in items)
                {
                    bool on = !i.taken && clock >= i.born && clock < i.dead;
                    if (i.rt.gameObject.activeSelf != on) i.rt.gameObject.SetActive(on);
                    if (on) i.rt.localScale = Vector3.one * Mathf.Clamp01(Mathf.Min((clock - i.born) * 5f, (i.dead - clock) * 5f) + 0.2f); // のびて、かくれる
                }
            if (clock >= Length) Finish();
        }

        Rank Result => got == Total ? Rank.Perfect : got >= Goal ? Rank.Good : Rank.Retry;

        void Finish()
        {
            playing = false;
            foreach (var i in items) i.rt.gameObject.SetActive(false);
            var r = Result;
            message.text = r == Rank.Perfect ? "ぜんぶ取れた！ すごい！" : r == Rank.Good ? "大成功！" : "おつかれさま！ 次はもっと取れそう。";
            Sound.Play(r == Rank.Retry ? "se_fail" : "se_stageup");
            next.gameObject.SetActive(true);
        }

        void Close()
        {
            gameObject.SetActive(false);
            time.Paused = false;
            onDone(Result);
        }
    }

    /// <summary>押したしゅんかんに反応する（すばやいクリックを取りこぼさない）</summary>
    public class PressTarget : MonoBehaviour, IPointerDownHandler
    {
        public Action onPress;
        public void OnPointerDown(PointerEventData e) => onPress();
    }
}
