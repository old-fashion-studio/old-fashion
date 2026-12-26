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

            var survey = SurveyPanel.Create(canvas.transform, balance, time);
            var eventPanel = EventPanel.Create(canvas.transform, time);
            var quiz = QuizPanel.Create(canvas.transform, balance, time, stats);
            banner = StageBanner.Create(canvas.transform, time);
            var queue = gameObject.AddComponent<EventQueue>();
            queue.Init(time);

            stats.OnStageUp += OnStageUp;
            stats.OnMeterFull += EndGame;
            time.OnFinished += EndGame;
            stats.Init(balance);

            var town = new GameObject("Town").AddComponent<TownManager>();
            panel.SetTown(town);
            survey.SetTown(town);
            town.SetSurvey(survey);
            town.SetQuiz(quiz, queue, eventPanel);
            town.Init(balance, time, stats, panel, toast);
            this.town = town;

            var events = gameObject.AddComponent<TownEvents>();
            events.Init(balance, time, stats, town, eventPanel, toast);
            town.SetEvents(events);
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
            gameObject.AddComponent<Festivals>().Init(time, stats, life, eventPanel, queue, events, tug, scenery);
            hud.SetAsh(ash);
            hud.SetEvents(events);
            stats.OnChanged += town.UpdatePopulation;
            town.UpdatePopulation();
            Sound.PlayBgm("bgm_town_" + stats.Stage);

            cam.backgroundColor = StageColors[Mathf.Clamp(stats.Stage, 0, StageColors.Length - 1)];
            town.SetStageTint(stats.Stage);

            if (town.MapBounds.HasValue)
            {
                // 広いマップ：ドラッグで移動、ホイールで拡大縮小。相談中は動かさない
                var cc = cam.gameObject.AddComponent<CameraController>();
                cc.IsBlocked = () => time.Paused;
                // 祖母の家と、すぐ上の市役所・会社・お店のマークまで見えるように、少し上を映す
                cc.Init(town.MapBounds.Value, town.Grandma.transform.position + new Vector3(0f, 2.5f, 0f), 7f);
                town.SetCamera(cc);
                AreaBar.Create(hud.transform, town, cc);
                toast.Show("下のボタンで、地区をえらべる。ドラッグとホイールでも動かせる");
            }
            toast.Show("空き家のマークをクリックして、持ち主の相談に乗ろう");

            new Tutorial(eventPanel, town).Start();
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
            else if (stats.Achievement >= balance.goodAchievement && stats.Attraction >= balance.goodAttraction && life.Exchange >= balance.goodExchange)
                GameResult.Ending = EndingType.Machizukuri;
            else GameResult.Ending = EndingType.Normal;

            var missing = new System.Collections.Generic.List<string>();
            if (stats.Achievement < balance.goodAchievement) missing.Add($"達成度{balance.goodAchievement}%");
            if (stats.Attraction < balance.goodAttraction) missing.Add($"魅力度{balance.goodAttraction}");
            if (life.Exchange < balance.goodExchange) missing.Add($"交流度{balance.goodExchange}");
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
