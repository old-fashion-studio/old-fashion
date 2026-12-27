using UnityEngine;
using UnityEngine.SceneManagement;

namespace Kagosuki
{
    /// <summary>
    /// Main シーンの起動役。町・数値・UIをすべてコードで組み立て、つなぐ。
    /// シーンには、このコンポーネントを付けた GameObject を1つ置くだけでよい。
    /// </summary>
    public class MainBootstrap : MonoBehaviour
    {
        static readonly Color[] StageColors =
        {
            new Color(0.72f, 0.74f, 0.70f), // さびれた町
            new Color(0.70f, 0.82f, 0.70f), // 人が戻りはじめた町
            new Color(0.62f, 0.84f, 0.74f), // にぎわう町
            new Color(0.62f, 0.82f, 0.92f), // 活気ある町
        };

        GameBalance balance;
        TimeManager time;
        StatsManager stats;
        Camera cam;
        Toast toast;
        bool ended;

        void Start()
        {
            Goals.Clear();
            balance = GameBalance.Load();
            cam = UIKit.EnsureCamera(StageColors[0], 5.6f);
            UIKit.EnsureEventSystem();
            var canvas = UIKit.CreateCanvas("UI", 0);

            time = gameObject.AddComponent<TimeManager>();
            time.Init(balance);
            stats = gameObject.AddComponent<StatsManager>();

            var hud = HUD.Create(canvas.transform, balance, time, stats);
            toast = Toast.Create(canvas.transform);
            var panel = ConsultationPanel.Create(canvas.transform, balance, time, stats);

            var eventPanel = EventPanel.Create(canvas.transform, time);
            var quiz = QuizPanel.Create(canvas.transform, balance, time, stats);
            banner = StageBanner.Create(canvas.transform, time);
            var show = ChangeShow.Create(canvas.transform, time);
            var queue = gameObject.AddComponent<EventQueue>();
            queue.Init(time);

            stats.OnStageUp += OnStageUp;
            stats.OnMeterFull += EndGame;
            time.OnFinished += EndGame;
            stats.Init(balance);

            var town = new GameObject("Town").AddComponent<TownManager>();
            panel.SetTown(town);
            town.SetQuiz(quiz, queue, eventPanel);
            town.SetShow(show);
            town.Init(balance, time, stats, panel, toast);
            this.town = town;

            var events = gameObject.AddComponent<TownEvents>();
            events.Init(balance, time, stats, town, eventPanel, toast);
            town.SetEvents(events);
            events.SetShow(show);
            var ash = gameObject.AddComponent<AshManager>();
            ash.Init(balance, time, stats, town, toast, quiz, queue);
            events.SetAsh(ash);
            life = gameObject.AddComponent<TownLife>();
            life.Init(balance, time, stats, town, eventPanel, queue, events);
            events.SetLife(life);
            town.SetLife(life);
            hud.SetLife(life);
            var scenery = new GameObject("Scenery").AddComponent<TownScenery>();
            scenery.transform.SetParent(town.transform, false);
            scenery.Init(town.Map, life, time, town.StartView);
            stats.OnChanged += scenery.Refresh;
            scenery.Refresh();
            var tug = TugPanel.Create(canvas.transform, time);
            var pick = PickPanel.Create(canvas.transform, time);
            events.SetPick(pick);
            var festivals = gameObject.AddComponent<Festivals>();
            festivals.Init(time, stats, life, eventPanel, queue, events, tug, scenery, pick);

            // 広いマップ：ドラッグで移動、ホイールで拡大縮小。相談中は動かさない（施設の場所をえらぶ間は動かせる）
            var placer = gameObject.AddComponent<FacilityPlacer>();
            var cc = cam.gameObject.AddComponent<CameraController>();
            cc.IsBlocked = () => time.Paused && (!placer.Placing || eventPanel.IsOpen);
            // 祖母の家と、すぐ上の市役所・会社・お店のマークまで見えるように、少し上を映す
            cc.Init(town.MapBounds.Value, town.Grandma.transform.position + new Vector3(0f, 2.5f, 0f), 7f);
            town.SetCamera(cc);
            show.SetCamera(cc);
            var areaBar = AreaBar.Create(hud.transform, town, cc);
            placer.Init(balance, time, stats, town, life, eventPanel, events, cc, areaBar, hud.transform);
            life.PlacedIncome = () => placer.MonthlyIncome;
            var residents = gameObject.AddComponent<Residents>();
            residents.Init(time, stats, town, life, eventPanel, events);
            events.SetResidents(residents);
            var goals = Goals.Create(balance, time, stats, town, life, events, festivals, placer, residents, cc, hud);
            var saver = new GameSaver(time, stats, town, life, events, ash, festivals, placer, residents, eventPanel, goals);
            hud.SetEvents(events, placer, saver, queue);

            // 「つづきから」なら、保存した町にもどす
            var save = SaveSystem.Pending;
            SaveSystem.Pending = null;
            if (save != null)
            {
                hud.Silent = true;
                saver.Apply(save);
                hud.Silent = false;
            }

            stats.OnChanged += town.UpdatePopulation;
            town.UpdatePopulation();
            Sound.PlayBgm("bgm_town_" + stats.Stage);
            cam.backgroundColor = StageColors[Mathf.Clamp(stats.Stage, 0, StageColors.Length - 1)];
            town.SetStageTint(stats.Stage);

            if (save != null) toast.Show($"{Texts.MonthLabel(time.CurrentMonth)}から、町づくりを再開した", Toast.Good);
            else goals.Begin();
        }

        TownManager town;
        TownLife life;
        StageBanner banner;

        void OnStageUp(int stage)
        {
            cam.backgroundColor = StageColors[Mathf.Clamp(stage, 0, StageColors.Length - 1)];
            if (town != null) town.SetStageTint(stage);
            Sound.PlayBgm("bgm_town_" + stage);
            banner.Show(stage);
        }

        void EndGame()
        {
            if (ended) return;
            ended = true;
            time.Stop();

            if (stats.Meter >= 1f) GameResult.Ending = EndingType.Akiya;
            else if (stats.Achievement >= balance.goodAchievement && stats.Attraction >= balance.goodAttraction)
                GameResult.Ending = EndingType.Machizukuri;
            else GameResult.Ending = EndingType.Normal;

            var missing = new System.Collections.Generic.List<string>();
            if (stats.Achievement < balance.goodAchievement) missing.Add($"達成度{balance.goodAchievement}%");
            if (stats.Attraction < balance.goodAttraction) missing.Add($"魅力度{balance.goodAttraction}");
            GameResult.Missing = string.Join("・", missing);
            GameResult.Exchange = life.Exchange;
            GameResult.LeftPeople = life.LeftPeople;
            GameResult.Voice = life.Voice();
            GameResult.Attraction = stats.Attraction;
            GameResult.Achievement = stats.Achievement;
            GameResult.Newcomers = stats.Newcomers;
            GameResult.VacantCount = stats.VacantCount;
            GameResult.MonthsPlayed = time.CurrentMonth;

            SceneManager.LoadScene("Ending");
        }
    }
}
