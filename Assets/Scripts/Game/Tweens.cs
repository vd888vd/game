using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Match3.Game
{
    public sealed class Tween
    {
        internal Component Owner;
        internal float Age, Length, Delay;
        internal Action<float> Step;
        internal Func<float, float> Ease;
        internal Action Finished;
        internal bool Loop;
        public bool Done { get; internal set; }

        /// <summary>Останавливает движение на месте; действие в конце не вызывается.</summary>
        public void Stop() { Done = true; }
    }

    public static class Ease
    {
        public static float Linear(float t) => t;
        public static float Out(float t) => 1 - (1 - t) * (1 - t);
        public static float In(float t) => t * t;
        public static float InOut(float t) => t < .5f ? 2 * t * t : 1 - (2 - 2 * t) * (2 - 2 * t) / 2;
        /// <summary>С перелётом за цель и возвратом.</summary>
        public static float Back(float t) { t -= 1; return 1 + t * t * (2.7f * t + 1.7f); }
        public static float OutLong(float t) => 1 - Mathf.Pow(1 - t, 4);
    }

    /// <summary>Все движения игры. Время в миллисекундах; Speed меньше 1 ускоряет (так пропускается салют).</summary>
    public sealed class Tweens : MonoBehaviour
    {
        private static Tweens instance;
        private readonly List<Tween> list = new List<Tween>();

        public static float Speed = 1;

        private void Awake() { instance = this; Speed = 1; }

        /// <summary>Вызывает step с долей от 0 до 1. Движение прекращается, если owner удалён.</summary>
        public static Tween Run(Component owner, float ms, Action<float> step, Func<float, float> ease = null, float delay = 0, Action done = null)
        {
            var t = new Tween { Owner = owner, Length = ms * Speed / 1000, Delay = delay * Speed / 1000, Step = step, Ease = ease ?? Ease.Linear, Finished = done };
            instance.list.Add(t);
            return t;
        }

        /// <summary>Бесконечное повторение от 0 до 1.</summary>
        public static Tween Loop(Component owner, float ms, Action<float> step, float startAt = 0)
        {
            var t = new Tween { Owner = owner, Length = ms / 1000, Age = startAt * ms / 1000, Step = step, Ease = Ease.Linear, Loop = true };
            instance.list.Add(t);
            return t;
        }

        public static Tween Later(Component owner, float ms, Action action) => Run(owner, 0, _ => { }, null, ms, action);

        /// <summary>Пауза внутри сопрограммы с учётом Speed.</summary>
        public static IEnumerator Wait(float ms)
        {
            for (float left = ms * Speed / 1000; left > 0; left -= Time.deltaTime) yield return null;
        }

        public static IEnumerator Until(Tween t) { while (!t.Done) yield return null; }

        private void Update()
        {
            // длинный кадр после сворачивания не должен проматывать движения
            float dt = Mathf.Min(Time.deltaTime, .05f);
            int count = list.Count;
            for (int i = 0; i < count; i++)
            {
                var t = list[i];
                if (t.Done) continue;
                if (t.Owner == null) { t.Done = true; continue; }
                if (t.Delay > 0) { t.Delay -= dt; if (t.Delay > 0) continue; t.Age -= t.Delay; } else t.Age += dt;
                if (t.Loop) { t.Step(Mathf.Repeat(t.Age / t.Length, 1)); continue; }
                float p = t.Length <= 0 ? 1 : Mathf.Clamp01(t.Age / t.Length);
                t.Step(t.Ease(p));
                if (p < 1) continue;
                t.Done = true;
                t.Finished?.Invoke();
            }
            list.RemoveAll(t => t.Done);
        }
    }
}
