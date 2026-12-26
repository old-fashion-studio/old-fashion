using System;
using UnityEngine;

namespace Kagosuki
{
    /// <summary>魅力度・達成度・空き家メータなど、町全体の数値を持つ</summary>
    public class StatsManager : MonoBehaviour
    {
        public event Action OnChanged;
        public event Action<int> OnStageUp; // 引数：新しい段階（0〜3）
        public event Action OnMeterFull;

        public int Attraction { get; private set; }
        public int CompletedTasks { get; private set; }
        public int Subsidies { get; private set; }
        public int Newcomers { get; private set; }
        public int VacantCount { get; private set; }
        /// <summary>空き家メータ（0〜1）</summary>
        public float Meter { get; private set; }
        public int Stage { get; private set; }

        public int Achievement => Mathf.Clamp(Mathf.RoundToInt(100f * CompletedTasks / Mathf.Max(1, balance.targetTasks)), 0, 100);

        GameBalance balance;

        public void Init(GameBalance b)
        {
            balance = b;
            Attraction = b.startAttraction;
            Subsidies = b.startSubsidies;
            Stage = CalcStage(Attraction);
            OnChanged?.Invoke();
        }

        public void AddAttraction(int amount)
        {
            Attraction = Mathf.Max(0, Attraction + amount);
            int s = CalcStage(Attraction);
            if (s > Stage)
            {
                Stage = s;
                OnStageUp?.Invoke(Stage);
            }
            OnChanged?.Invoke();
        }

        public int QuizCorrect { get; private set; }
        public int QuizTotal { get; private set; }
        public int QuizStreak { get; private set; }

        /// <summary>クイズの結果を記録する。正解なら、連続数に合わせた魅力度を足して返す</summary>
        public int RecordQuiz(bool correct, int bonus, int streakMax)
        {
            QuizTotal++;
            if (!correct)
            {
                QuizStreak = 0;
                return 0;
            }
            QuizCorrect++;
            QuizStreak++;
            int gain = bonus * Mathf.Min(QuizStreak, streakMax);
            AddAttraction(gain);
            return gain;
        }

        public void CompleteTask()
        {
            CompletedTasks++;
            OnChanged?.Invoke();
        }

        public void AddNewcomers(int n)
        {
            Newcomers = Mathf.Max(0, Newcomers + n);
            OnChanged?.Invoke();
        }

        public void AddSubsidy(int n)
        {
            Subsidies = Mathf.Max(0, Subsidies + n);
            OnChanged?.Invoke();
        }

        public void SetVacancy(int vacantCount, float meterValue)
        {
            VacantCount = vacantCount;
            Meter = Mathf.Clamp01(meterValue / balance.meterMax);
            OnChanged?.Invoke();
            if (Meter >= 1f) OnMeterFull?.Invoke();
        }

        int CalcStage(int attraction)
        {
            int s = 0;
            foreach (var t in balance.stageThresholds)
                if (attraction >= t) s++;
            return s;
        }
    }
}
