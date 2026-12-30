using System;
using System.Collections.Generic;

namespace Match3.Core
{
    /// <summary>Источник случайных чисел. Правила берут случайность только отсюда, поэтому партию можно повторить по зерну.</summary>
    public interface IRng
    {
        /// <summary>Число от 0 (включительно) до 1 (не включая).</summary>
        double Next();
    }

    /// <summary>Mulberry32: маленький генератор с одинаковым результатом на всех платформах и в JavaScript.</summary>
    public sealed class Rng : IRng
    {
        private uint state;

        public Rng(uint seed) { state = seed; }

        public uint State => state;

        /// <summary>Для проверок: с этого числа партии раздаются одинаково при каждом запуске. В игре пусто.</summary>
        public static uint? Fixed;

        public static Rng FromClock() => Fixed != null ? new Rng((Fixed++).Value) : new Rng(unchecked((uint)DateTime.UtcNow.Ticks ^ (uint)Guid.NewGuid().GetHashCode()));

        public double Next()
        {
            unchecked
            {
                state += 0x6D2B79F5u;
                uint t = state;
                t = (t ^ (t >> 15)) * (t | 1u);
                t ^= t + (t ^ (t >> 7)) * (t | 61u);
                return (t ^ (t >> 14)) / 4294967296.0;
            }
        }
    }

    public static class RngExtensions
    {
        public static int Range(this IRng rng, int count) => (int)Math.Floor(rng.Next() * count);

        public static T Pick<T>(this IRng rng, IReadOnlyList<T> list) => list[rng.Range(list.Count)];

        /// <summary>Перемешивает список на месте (Фишер — Йетс) и возвращает его же.</summary>
        public static List<T> Shuffle<T>(this IRng rng, List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Range(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
            return list;
        }
    }
}
