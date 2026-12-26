using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kagosuki
{
    /// <summary>倒壊・クイズなどの割りこみイベントを、ほかの画面が閉じてから1つずつ出す</summary>
    public class EventQueue : MonoBehaviour
    {
        readonly Queue<Action> queue = new Queue<Action>();
        TimeManager time;

        public void Init(TimeManager t) => time = t;
        public void Add(Action open) => queue.Enqueue(open);

        void Update()
        {
            if (time != null && !time.Paused && !time.Finished && queue.Count > 0) queue.Dequeue()();
        }
    }
}
