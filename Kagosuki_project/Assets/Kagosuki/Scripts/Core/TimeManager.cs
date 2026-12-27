using System;
using UnityEngine;

namespace Kagosuki
{
    /// <summary>
    /// ゲーム内の時間を進める。イベント中（Paused = true）は止まる。
    /// Time.timeScale は使わず、自前のタイマーで進める（UIのアニメーションは止めないため）。
    /// </summary>
    public class TimeManager : MonoBehaviour
    {
        public event Action<int> OnMonthPassed; // 引数：新しい月番号（0始まり）
        public event Action OnFinished;

        public int CurrentMonth { get; private set; }
        public bool Paused { get; set; }
        public bool Finished { get; private set; }
        /// <summary>チュートリアルの間、月が進まないようにする（画面の操作はできる）</summary>
        public bool Hold { get; set; }
        /// <summary>時間の速さ。「はやく」のボタンで 1 と 3 を切りかえる</summary>
        public float Speed { get; set; } = 1f;
        public float Timer => timer;
        /// <summary>今の月の進み具合（0〜1）</summary>
        public float MonthProgress => Mathf.Clamp01(timer / balance.secondsPerMonth);

        GameBalance balance;
        float timer;

        public void Init(GameBalance b)
        {
            balance = b;
            CurrentMonth = 0;
        }

        /// <summary>つづきから始めるとき</summary>
        public void Restore(int month, float t)
        {
            CurrentMonth = month;
            timer = t;
        }

        void Update()
        {
            if (balance == null || Paused || Hold || Finished) return;

            timer += Time.deltaTime * Speed;
            if (timer < balance.secondsPerMonth) return;

            timer -= balance.secondsPerMonth;
            CurrentMonth++;
            if (CurrentMonth >= balance.totalMonths)
            {
                Finished = true;
                OnFinished?.Invoke();
                return;
            }
            OnMonthPassed?.Invoke(CurrentMonth);
        }

        public void Stop() => Finished = true;
    }
}
