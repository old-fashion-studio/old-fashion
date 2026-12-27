using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kagosuki
{
    /// <summary>
    /// 倒壊・行事などの割りこみイベントを、ほかの画面が閉じてから1つずつ出す。
    /// 画面が閉じたすぐあとには出さず、町を見る時間をおく。
    /// </summary>
    public class EventQueue : MonoBehaviour
    {
        readonly Queue<Action> queue = new Queue<Action>();
        const float Gap = 4f; // 前の画面が閉じてから、次を出すまでの秒数
        TimeManager time;
        float wait;

        public void Init(TimeManager t) => time = t;
        public bool Empty => queue.Count == 0;
        public void Add(Action open) => queue.Enqueue(open);

        void Update()
        {
            if (time == null || time.Finished) return;
            if (time.Paused) { wait = Gap; return; }
            wait -= Time.deltaTime;
            if (wait <= 0f && queue.Count > 0) queue.Dequeue()();
        }
    }
}
