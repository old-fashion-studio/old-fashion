using System.Collections.Generic;
using UnityEngine;

namespace Kagosuki
{
    /// <summary>「セーブ」の画面と、町ぜんたいのデータ集め・もどし</summary>
    public class GameSaver
    {
        readonly TimeManager time;
        readonly StatsManager stats;
        readonly TownManager town;
        readonly TownLife life;
        readonly TownEvents events;
        readonly AshManager ash;
        readonly Festivals festivals;
        readonly FacilityPlacer placer;
        readonly Residents residents;
        readonly EventPanel panel;
        readonly Goals goals;

        public GameSaver(TimeManager t, StatsManager s, TownManager tw, TownLife l, TownEvents ev, AshManager a, Festivals f, FacilityPlacer p, Residents r, EventPanel ep, Goals g)
        {
            (time, stats, town, life, events, ash, festivals, placer, residents, panel, goals) = (t, s, tw, l, ev, a, f, p, r, ep, g);
        }

        public SaveData Collect()
        {
            var d = new SaveData { month = time.CurrentMonth, monthTimer = time.Timer };
            stats.Save(d);
            life.Save(d);
            events.Save(d);
            d.ashLevel = ash.Level;
            d.ashCleanUntil = ash.CleanUntilMonth;
            festivals.Save(d);
            foreach (var b in town.Buildings) d.buildings.Add(b.Save());
            foreach (var f in placer.Items) d.facilities.Add(new FacilitySave { kind = f.kind, site = f.site });
            d.talks = (int[])residents.Progress.Clone();
            d.arrived = residents.Arrived;
            d.lastQuizMonth = town.LastQuizMonth;
            goals.Save(d);
            return d;
        }

        public void Apply(SaveData d)
        {
            time.Restore(d.month, d.monthTimer);
            stats.Load(d);
            life.Load(d);
            events.Load(d);
            ash.Restore(d.ashLevel, d.ashCleanUntil);
            for (int i = 0; i < town.Buildings.Count && i < d.buildings.Count; i++) town.Buildings[i].Load(d.buildings[i]);
            foreach (var f in d.facilities)
                if (f.site >= 0 && f.site < town.Map.Sites.Count) placer.Build(f.kind, f.site);
            d.talks.CopyTo(residents.Progress, 0);
            residents.Restore(d.arrived);
            festivals.Load(d);
            if (town.Map != null) town.Map.SetSeason(Seasons.Of(d.month));
            town.LastQuizMonth = d.lastQuizMonth;
            town.RecalcMeter();
            goals.Load(d);
        }

        public void OpenDialog()
        {
            var old = SaveSystem.Read();
            panel.Show("セーブ", Resources.Load<Sprite>("Art/Icons/menu_save"),
                $"現在の進行状況を保存しますか？\n\nいま：<color=#b3472a>{Texts.MonthLabel(time.CurrentMonth)}</color>　魅力度 {stats.Attraction}\n" +
                (old != null ? $"前に保存したデータ：{Texts.MonthLabel(old.month)}（{old.savedAt}）\n保存すると、前のデータは新しいデータに入れかわる。" : "まだ、保存したデータはない。"),
                new List<EventPanel.Option>
                {
                    new EventPanel.Option
                    {
                        label = "保存する", strip = UIKit.Gold,
                        onClick = () =>
                        {
                            bool ok = SaveSystem.Write(Collect());
                            panel.Close();
                            events.Result(ok ? "保存しました" : "保存できませんでした", Resources.Load<Sprite>("Art/Icons/menu_save"),
                                ok ? "タイトル画面の「つづきから」で、ここから遊べる。" : "パソコンの空き容量をたしかめて、もう一度ためしてほしい。", ok);
                        },
                    },
                    new EventPanel.Option { label = "キャンセル", color = new Color(0.85f, 0.85f, 0.85f), onClick = panel.Close },
                }, null);
        }
    }
}
