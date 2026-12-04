using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace MythArmy
{
    public class ToastView : MonoBehaviour
    {
        const float Seconds = 2.5f;
        const int MaxQueue = 8;

        [SerializeField] TMP_Text text;
        [SerializeField] CanvasGroup group;

        readonly Queue<string> queue = new Queue<string>();
        float remaining;

        public void Bind(GameUi ui)
        {
            ui.Style(transform);
            Clear();
        }

        public void Show(string message)
        {
            if (queue.Count < MaxQueue)
            {
                queue.Enqueue(message);
            }
        }

        public void Clear()
        {
            queue.Clear();
            remaining = 0f;
            group.alpha = 0f;
        }

        public void Tick(float deltaTime)
        {
            if (remaining > 0f)
            {
                remaining -= deltaTime;
                group.alpha = remaining > 0f ? Mathf.Clamp01(remaining * 4f) : 0f;
                return;
            }

            if (queue.Count > 0)
            {
                text.text = queue.Dequeue();
                remaining = Seconds;
                group.alpha = 1f;
            }
        }
    }
}
