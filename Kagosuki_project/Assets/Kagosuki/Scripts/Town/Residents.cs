using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Kagosuki
{
    /// <summary>
    /// 名前のある移住者3人との会話。1人につき2回。1回目が終わると、2回目ができる。
    /// えらんだ結果は変えられず、同じ会話で何度も効果が入ることはない。
    /// 会話で使う資金は、行事や広報の応援のお金。施設を置くのは、かならず「施設」のメニューから。
    /// </summary>
    public class Residents : MonoBehaviour
    {
        class Answer
        {
            public string label, result;
            public int cost, exchange, attraction;
            public bool idea; // 施設を考えるだけの提案（ここでは何も建たない）
        }

        class Talk
        {
            public string line, question;
            public Answer[] answers;
        }

        class Person
        {
            public string id, name, job, about, worry, thanks;
            public Talk[] talks;
        }

        // 文章や数字を変えたいときは、ここを書きかえる
        static readonly Person[] People =
        {
            new Person
            {
                id = "aoi", name = "佐藤 葵", job = "27歳・Webデザイナー", about = "27歳・Webデザイナー（在宅勤務）\n落ち着いていて、新しいことに興味がある。", worry = "近所に、同世代の知り合いが少ない",
                thanks = "「最近、名前で呼んでもらえるんです。うれしいな」",
                talks = new[]
                {
                    new Talk
                    {
                        line = "「仕事は家でできるので、住む場所には困っていないんです。\n　でも、近くに気軽に話せる人がいなくて……。」",
                        question = "葵さんに、何と言う？",
                        answers = new[]
                        {
                            new Answer { label = "「地域の交流会に参加してみませんか？」", exchange = 3, attraction = 10, result = "公民館の交流会に、葵さんが来てくれた。\n「あら、おとなりさんだったのね！」" },
                            new Answer { label = "「まずは自分の時間を大切にしてみてください。」", result = "「そうですね。あせらなくて、いいですよね」\n葵さんは、少しほっとした顔をした。" },
                            new Answer { label = "「近くに住んでいる人を紹介しますね。」", cost = 5, exchange = 2, result = "お茶を飲みながら、近所の人と顔合わせ。\n同じ年ごろの人が、すぐ近くに住んでいた。" },
                        },
                    },
                    new Talk
                    {
                        line = "「この前、交流会に参加してみました。\n　少しずつ知り合いが増えてきて、町にも慣れてきました。」",
                        question = "葵さんに、何と言う？",
                        answers = new[]
                        {
                            new Answer { label = "「今度は地域のイベントにも参加してみませんか？」", exchange = 3, attraction = 10, result = "「参加してもいいんですか？」\n帰り道、葵さんは近所の人と、来年の話をしていた。" },
                            new Answer { label = "「無理せず、自分のペースで生活してください。」", exchange = 1, result = "「はい。この町のペース、わたしに合ってるみたいです」" },
                            new Answer { label = "「地域の広報活動を手伝ってみませんか？」", cost = 5, attraction = 20, result = "葵さんの作ったポスターが、町のあちこちに。\n「これ、だれがかいたの？」と評判になった。" },
                        },
                    },
                },
            },
            new Person
            {
                id = "kenta", name = "山本 健太", job = "35歳・農業", about = "35歳・農業（お茶の生産）\nまじめな努力家。地元の特産品を広めたい。", worry = "お茶を売る場所が少なく、知られていない",
                thanks = "「次の新茶、楽しみにしていてください！」",
                talks = new[]
                {
                    new Talk
                    {
                        line = "「この町でお茶を作っているんですが、販売する場所が\n　少なくて困っています。もっと多くの人に\n　知ってもらいたいんです。」",
                        question = "健太さんに、何と言う？",
                        answers = new[]
                        {
                            new Answer { label = "「直売所を設置して、販売できる場所を増やしましょう。」", cost = 5, attraction = 20, idea = true, result = "まずは、直売所にならべる見本づくりを応援した。\n「買う人の顔が見えるのは、いいなあ」" },
                            new Answer { label = "「SNSでお茶を紹介してみましょう。」", attraction = 15, result = "朝もやの茶畑の写真に、「いいね」がついた。\n「一度、行ってみたい」という声もとどいた。" },
                            new Answer { label = "「まずは地域の人に知ってもらうことから始めましょう。」", exchange = 2, result = "近所の人に、いれたてのお茶をふるまった。\n「こんなにおいしいお茶、近くにあったのね」" },
                        },
                    },
                    new Talk
                    {
                        line = "「直売所や宣伝のおかげで、少しずつ\n　お茶を買ってくれる人が増えてきました。」",
                        question = "健太さんに、何と言う？",
                        answers = new[]
                        {
                            new Answer { label = "「お茶の試飲イベントを開いてみませんか？」", cost = 10, exchange = 2, attraction = 20, result = "「あまい！ これ、どこで買えるの？」\n用意した100杯が、昼すぎにはなくなった。" },
                            new Answer { label = "「ほかの特産品も一緒に販売してみましょう。」", attraction = 15, result = "お茶のとなりに、さつま揚げときびなご。\n「セットでおみやげにするわ」と、よろこばれた。" },
                            new Answer { label = "「地域の農家と協力してみませんか？」", exchange = 3, result = "「うちの畑も、手伝ってくれんか」\n農家どうしの、助け合いが始まった。" },
                        },
                    },
                },
            },
            new Person
            {
                id = "misaki", name = "田中 美咲", job = "32歳・会社員", about = "32歳・会社員（夫と子ども1人）\n明るく社交的。家族との時間を大切にする。", worry = "子どもの遊び場が少なく、移動も不便",
                thanks = "「うちの子、ここが地元だって言うんですよ」",
                talks = new[]
                {
                    new Talk
                    {
                        line = "「子どもが外で遊べる場所がもう少しあるとうれしいです。\n　安心して遊べる公園が近くにあればいいのですが……。」",
                        question = "美咲さんに、何と言う？",
                        answers = new[]
                        {
                            new Answer { label = "「近くに公園を設置してみましょう。」", cost = 5, exchange = 3, attraction = 20, idea = true, result = "どんな公園がいいか、親子で集まって話し合った。\n子どもが、地図のうらに公園の絵をかいた。" },
                            new Answer { label = "「地域の子ども向けイベントを紹介します。」", exchange = 2, result = "「同じ年の子がいるんです！」\n次の週末のやくそくが、もうできていた。" },
                            new Answer { label = "「家族で遊べる場所を一緒に探しましょう。」", exchange = 1, result = "川ぞいの原っぱで、親子3人が走りまわった。\n「こんな所があったんですね」" },
                        },
                    },
                    new Talk
                    {
                        line = "「子どもが遊べる場所ができて、近所の方とも\n　話す機会が増えました。ただ、買い物に行くときの\n　移動が少し大変です。」",
                        question = "美咲さんに、何と言う？",
                        answers = new[]
                        {
                            new Answer { label = "「バス停を設置して、移動しやすくしましょう。」", cost = 5, exchange = 2, attraction = 20, idea = true, result = "どこにバス停があると便利か、みんなで歩いて調べた。\n「ここなら、この子と2人でも出かけられます」" },
                            new Answer { label = "「近所の方と買い物に行ける機会をつくりましょう。」", exchange = 3, result = "「うちも同じ方向だから、乗っていって」\n困ったときに、たのめる人ができた。" },
                            new Answer { label = "「買い物ができる直売所を紹介します。」", attraction = 10, result = "とれたての野菜を手に、にっこり。\n「子どもが、野菜を食べるようになりました」" },
                        },
                    },
                },
            },
        };

        public const int Count = 3, TalksEach = 2;

        /// <summary>それぞれの人と、何回話しおわったか（0〜2）</summary>
        public readonly int[] Progress = new int[Count];

        StatsManager stats;
        TimeManager time;
        TownManager town;
        TownLife life;
        EventPanel panel;
        TownEvents events;
        readonly Transform[] bodies = new Transform[Count];
        readonly SpriteRenderer[] marks = new SpriteRenderer[Count];

        public Transform Body(int i) => bodies[i];
        public static string NameOf(int i) => People[i].name;
        public static string WorryOf(int i) => People[i].worry;
        public static Sprite Face(int i) => Resources.Load<Sprite>("Art/Characters/migrant_" + People[i].id);
        // 2回目の会話は、町がもう少し育ってから
        static readonly int[] SecondTalk = { 8, 11, 13 }, NeedStep = { Goals.ForAoi, Goals.ForProducts, Goals.ForShop };
        public bool CanTalk(int i) => IsHere(i) && (Progress[i] == 0 || Progress[i] < TalksEach && Goals.Step >= SecondTalk[i]);

        // ===== 町に来るタイミング：目標が進み、移住者がふえるか、年月がたつと来る =====

        static readonly int[] NeedNewcomers = { 0, 1, 4 }, OrMonth = { 0, 12, 24 };
        /// <summary>町に来ている人（1人目=1、2人目=2、3人目=4 の合計）</summary>
        public int Arrived { get; private set; }
        public bool IsHere(int i) => (Arrived & (1 << i)) != 0;

        void Arrive(int i, bool silent)
        {
            Arrived |= 1 << i;
            bodies[i].gameObject.SetActive(true);
            if (!silent) events.Notice($"{People[i].name}さんが、町に引っこしてきた。「！」をクリックして話してみよう");
        }

        public void Restore(int arrived)
        {
            for (int i = 0; i < Count; i++) if ((arrived & (1 << i)) != 0) Arrive(i, true);
        }

        public void Init(TimeManager t, StatsManager s, TownManager tw, TownLife l, EventPanel p, TownEvents ev)
        {
            time = t;
            stats = s;
            town = tw;
            life = l;
            panel = p;
            events = ev;
            for (int i = 0; i < Count; i++)
            {
                int n = i;
                var go = new GameObject("Resident_" + People[i].id);
                go.transform.SetParent(town.transform, false);
                go.transform.localPosition = town.Map.PeoplePlaces[i];
                go.transform.localScale = Vector3.one * 1.6f;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = Resources.Load<Sprite>("Art/Decor/npc_" + People[i].id);
                sr.sortingOrder = -Mathf.RoundToInt((go.transform.position.y - 0.6f) * 10f);
                go.AddComponent<BoxCollider2D>().size = new Vector2(0.9f, 1.1f);
                go.AddComponent<ClickTarget>().onClick = () => Click(n);
                bodies[i] = go.transform;

                var m = new GameObject("TalkMarker").AddComponent<SpriteRenderer>();
                m.transform.SetParent(go.transform, false);
                m.transform.localScale = Vector3.one * 0.85f;
                m.sprite = Resources.Load<Sprite>("Art/Icons/talk_marker");
                m.sortingOrder = 1001;
                marks[i] = m;
                go.SetActive(false);
            }
        }

        void Update()
        {
            for (int i = 0; i < Count; i++)
            {
                if (marks[i] == null) continue;
                if (!IsHere(i) && Goals.Step >= NeedStep[i] && (stats.Newcomers >= NeedNewcomers[i] || time.CurrentMonth >= OrMonth[i])) Arrive(i, false);
                marks[i].enabled = CanTalk(i);
                marks[i].transform.localPosition = new Vector3(0f, 0.72f + Mathf.Abs(Mathf.Sin(Time.time * 3f + i)) * 0.08f, 0f);
            }
        }

        void Click(int i)
        {
            if (time.Paused || time.Finished || town.ZoomInFirst(bodies[i].position)) return;
            Open(i);
        }

        public void Open(int i)
        {
            var p = People[i];
            Sound.Play("se_click");
            if (!CanTalk(i))
            {
                panel.Show($"移住者　{p.name}さん", Face(i), $"{p.about}\n\n{(Progress[i] < TalksEach ? "「また、お話ししましょうね」" : p.thanks)}\n\n（いまは、話すことはないようだ）", null);
                return;
            }
            int no = Progress[i];
            var talk = p.talks[no];
            panel.Show($"{p.name}さん（{p.job}）　会話 {no + 1}/{TalksEach}", Face(i), talk.line,
                talk.answers.Select(a => new EventPanel.Option
                {
                    label = a.label,
                    note = a.cost > life.Funds ? $"資金が不足しています（{a.cost}万円）" : (a.cost > 0 ? $"支援の費用 {a.cost}万円" : "費用はかからない") + (a.idea ? "　※提案だけ。施設は「施設配置」から置く" : ""),
                    strip = a.idea ? UIKit.Sky : a.cost > 0 ? UIKit.Gold : UIKit.Pink,
                    enabled = a.cost <= life.Funds,
                    onClick = () => Choose(i, no, a),
                }).ToList(), "また今度にする", talk.question);
        }

        void Choose(int i, int no, Answer a)
        {
            if (Progress[i] != no || a.cost > life.Funds) return; // 同じ会話の効果は、1回だけ
            Progress[i] = no + 1;
            var changes = new ChangeLog(stats, life);
            life.AddFunds(-a.cost);
            life.AddExchange(a.exchange);
            stats.AddAttraction(a.attraction);
            events.Result($"{People[i].name}さんと話した", Face(i), $"{a.result}\n{changes.Text()}", true);
        }
    }
}
