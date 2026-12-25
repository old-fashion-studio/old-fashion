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

            HUD.Create(canvas.transform, time, stats);
            toast = Toast.Create(canvas.transform);
            var panel = ConsultationPanel.Create(canvas.transform, balance, time, stats);

            stats.OnStageUp += OnStageUp;
            stats.OnMeterFull += EndGame;
            time.OnFinished += EndGame;
            stats.Init(balance);

            var town = new GameObject("Town").AddComponent<TownManager>();
            panel.SetTown(town);
            town.Init(balance, time, stats, panel, toast);
            this.town = town;

            cam.backgroundColor = StageColors[Mathf.Clamp(stats.Stage, 0, StageColors.Length - 1)];
            town.SetStageTint(stats.Stage);

            if (town.MapBounds.HasValue)
            {
                // 広いマップ：ドラッグで移動、ホイールで拡大縮小。相談中は動かさない
                var cc = cam.gameObject.AddComponent<CameraController>();
                cc.IsBlocked = () => time.Paused;
                cc.Init(town.MapBounds.Value, town.StartView, 7f);
                toast.Show("ドラッグで町を見わたせる。ホイールで拡大・縮小");
            }
            toast.Show("空き家のマークをクリックして、持ち主の相談に乗ろう");
        }

        TownManager town;

        void OnStageUp(int stage)
        {
            cam.backgroundColor = StageColors[Mathf.Clamp(stage, 0, StageColors.Length - 1)];
            if (town != null) town.SetStageTint(stage);
            toast.Show($"町が「{Texts.StageName(stage)}」になった！", Toast.Good);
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

            GameResult.Attraction = stats.Attraction;
            GameResult.Achievement = stats.Achievement;
            GameResult.Newcomers = stats.Newcomers;
            GameResult.VacantCount = stats.VacantCount;
            GameResult.MonthsPlayed = time.CurrentMonth;

            SceneManager.LoadScene("Ending");
        }
    }
}
