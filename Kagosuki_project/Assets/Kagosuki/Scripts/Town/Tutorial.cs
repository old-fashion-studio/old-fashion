using System.Collections.Generic;
using UnityEngine;

namespace Kagosuki
{
    /// <summary>
    /// はじめの体験。相続した祖母の家で、相続登記からリフォームまでを行い、最初の明かりを灯す。
    /// 自分の家なので、持ち主の判断を待たずに自分で決められる。
    /// </summary>
    public class Tutorial
    {
        static readonly Color Skip = new Color(0.85f, 0.85f, 0.85f);

        readonly EventPanel panel;
        readonly TownManager town;

        public Tutorial(EventPanel p, TownManager t)
        {
            panel = p;
            town = t;
        }

        public void Start()
        {
            Page("祖母の家", BuildingArt.Vacant,
                "子どもの頃によく過ごした、祖母の家。\n今は私が相続した、明かりの消えた空き家だ。\n\nまずは、この家に明かりを灯そう。",
                "家のことを調べる", Registration);
        }

        void Registration()
        {
            Page("① 相続登記をする", Spot.Art(SpotKind.CityHall),
                "家の名義は、まだ祖母のままだった。\n名義を私に変える手続きが「相続登記」。2024年4月から義務になった。\n\n登記をしないままだと、いつか「持ち主のわからない家」になってしまう。",
                "相続登記の手続きをする", Renovation);
        }

        void Renovation()
        {
            Sound.Play("se_click");
            Page("② リフォームをする", BuildingArt.Vacant,
                "名義が私になった。\nここは自分の家だから、どうするかを自分で決められる。\n\n傷みはまだ少ない。リフォームすれば、また住める。",
                "リフォームして、ここに住む", Lit);
        }

        void Lit()
        {
            town.LightGrandmaHouse();
            Sound.Play("se_success");
            Page("最初の明かりが灯った", BuildingArt.Renovated,
                "祖母の家の窓に、あたたかい明かりがもどった。\n\nでも、町にはまだ暗い窓がたくさんある。\nほかの家をどうするかを決めるのは、その家の持ち主。\n私にできるのは、話を聞いて、提案することだ。",
                "町づくりの進め方を見る", HowTo, false);
        }

        void HowTo()
        {
            Page("5年間でできること", null,
                "・<color=#b3472a>空き家のマーク</color>：家を調べ、話を聞いて、合う提案を考える\n" +
                "・<color=#b3472a>市役所</color>：補助金の申請、所有者さがし、火山灰のそうじ\n" +
                "・<color=#b3472a>町づくり</color>：仕事・買い物・子育て・交通をととのえ、移住する人をむかえる\n" +
                "・<color=#b3472a>会社とお店</color>：特産品をつくる　・<color=#b3472a>広報</color>：SNSで発信　・<color=#b3472a>？</color>：バーの見かた\n" +
                "空き家を放っておくと傷み、右の<color=#b3472a>空き家メータ</color>が満タンになると終わり。",
                "町づくりをはじめる", panel.Close, false);
        }

        void Page(string title, Sprite picture, string body, string next, System.Action onNext, bool canSkip = true)
        {
            var options = new List<EventPanel.Option> { new EventPanel.Option { label = next, onClick = onNext } };
            if (canSkip)
                options.Add(new EventPanel.Option
                {
                    label = "説明をとばす",
                    color = Skip,
                    onClick = () =>
                    {
                        town.LightGrandmaHouse();
                        panel.Close();
                    },
                });
            panel.Show(title, picture, body, options, null);
        }
    }
}
