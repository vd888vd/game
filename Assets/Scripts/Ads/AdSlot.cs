using System;
using UnityEngine;

namespace Match3.Ads
{
    /// <summary>
    /// Одно рекламное место: загружает рекламу заранее, повторяет при неудаче и следит, чтобы игра не ждала вечно.
    /// О рекламной сети не знает, её подключают наследники.
    /// </summary>
    internal abstract class AdSlot
    {
        private const float FreshSeconds = 55 * 60; // загруженная реклама годна час
        private const float StuckSeconds = 6;       // столько ждём, пока она откроется
        private const float LateRewardSeconds = 1;  // награда иногда приходит чуть позже закрытия
        private const float LongestFrame = .1f;

        /// <summary>Переносит работу в основной поток Unity: сети зовут обработчики из своих.</summary>
        internal static Action<Action> Main = a => a();

        protected readonly string Unit;
        private Action<bool> done;
        private float loadedAt, retryAt = -1, stuckLeft, lateLeft;
        private int failures;
        private bool loading, loaded;
        private volatile bool opened, earned; // ставятся сразу, ещё до основного потока: он может стоять, пока идёт ролик

        protected AdSlot(string unit) { Unit = unit; }

        protected abstract void Request(Action<bool> result);
        protected abstract bool CanShow { get; }
        protected abstract void Present();
        protected abstract void Destroy();

        public bool Ready => loaded && done == null && CanShow && Time.realtimeSinceStartup - loadedAt < FreshSeconds;

        public void Load()
        {
            if (loading || loaded) return;
            loading = true;
            retryAt = -1;
            Request(ok => Main(() =>
            {
                loading = false;
                loaded = ok;
                loadedAt = Time.realtimeSinceStartup;
                if (ok) failures = 0;
                else retryAt = loadedAt + Mathf.Min(300, 10 * Mathf.Pow(2, failures++)); // 10, 20, 40 … секунд, но не реже раза в пять минут
            }));
        }

        /// <summary>closed вызывается ровно один раз; true, только если сеть подтвердила награду.</summary>
        public void Show(Action<bool> closed)
        {
            if (!Ready) { closed(false); return; }
            done = closed;
            opened = earned = false;
            stuckLeft = StuckSeconds;
            lateLeft = 0;
            Present();
        }

        protected void Opened() { opened = true; }
        protected void Failed() { Main(Finish); }
        protected void Earned() { earned = true; }
        protected void Closed(bool mayEarn)
        {
            opened = true;
            Main(() => { if (mayEarn && !earned) lateLeft = LateRewardSeconds; else Finish(); });
        }

        private void Finish()
        {
            var closed = done;
            if (closed == null) return; // уже закончили: закрытие и отказ могут прийти оба
            done = null;
            Renew();
            closed(earned);
        }

        private void Renew()
        {
            Destroy();
            loaded = false;
            Load();
        }

        /// <summary>Каждый кадр. Время считается по кадрам: пока ролик закрывает игру, она стоит, и часы ушли бы вперёд.</summary>
        public void Tick()
        {
            float now = Time.realtimeSinceStartup, frame = Mathf.Min(LongestFrame, Time.unscaledDeltaTime);
            if (done != null && lateLeft > 0)
            {
                lateLeft -= frame;
                if (earned || lateLeft <= 0) Finish();
            }
            else if (done != null && !opened)
            {
                stuckLeft -= frame;
                if (stuckLeft <= 0) Finish(); // реклама так и не открылась
            }
            if (retryAt >= 0 && now >= retryAt) Load();
            if (loaded && done == null && now - loadedAt >= FreshSeconds) Renew();
        }
    }
}
