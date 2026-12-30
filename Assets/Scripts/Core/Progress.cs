using System;
using System.Collections.Generic;

namespace Match3.Core
{
    public enum Booster { Hammer, Wind, Shuffle }

    /// <summary>Приз бонусной игры.</summary>
    public enum Prize { Hammer, Wind, Shuffle, Rocket, Bomb, Rainbow, Coins, Chest }

    public enum BonusGame { Wheel, Chests, Rain, Pairs }

    public sealed class GardenTask
    {
        public readonly string Id;
        /// <summary>Цена в звёздах.</summary>
        public readonly int Stars;
        public GardenTask(string id, int stars) { Id = id; Stars = stars; }
        public string Title => Words.T("task." + Id);
    }

    /// <summary>Сохранение: записывается целиком через JsonUtility.</summary>
    [Serializable]
    public sealed class SaveData
    {
        public int level = 1;
        public int stars;
        public int coins = 150;
        public List<string> built = new List<string>();
        public int streak;
        public bool sound = true;
        public bool music = true;
        /// <summary>Игрок выбрал русский. Без выбора игра на английском.</summary>
        public bool russian;
        /// <summary>День, когда колесо дня уже крутили: ГГГГ-ММ-ДД.</summary>
        public string daily = "";
        /// <summary>Призовая игра, которую начислили, но ещё не доиграли: номер из BonusGame плюс один, 0 значит ничего.</summary>
        public int owed;
        /// <summary>Сколько раз игрок сдался с последней рекламы: полноэкранной или ролика за ходы.</summary>
        public int losses;
        public int hammer = 2, wind = 1, shuffle = 1;
        public int rocket = 1, bomb = 1, rainbow = 1;
    }

    public struct Reward { public int Level, Stars, Coins, Streak; public bool Bonus; public BonusGame Game; }

    /// <summary>Всё, что игрок накопил между уровнями: звёзды, монеты, усилители, сад, серия побед.</summary>
    public sealed class Progress
    {
        public const int MaxStreak = 3, ExtraMoves = 5, ExtraMovesPrice = 100, BuildReward = 30;

        public static readonly GardenTask[] Garden =
        {
            new GardenTask("path", 1), new GardenTask("bed", 1),
            new GardenTask("bench", 1), new GardenTask("tree", 2),
            new GardenTask("fount", 2), new GardenTask("lamp", 2),
            new GardenTask("green", 3), new GardenTask("gaz", 3),
            new GardenTask("garl", 2), new GardenTask("ball", 3)
        };

        private static readonly Special[] StreakGifts = { Special.RocketRow, Special.Bomb, Special.Rainbow };
        private static readonly BonusGame[] BonusOrder = { BonusGame.Wheel, BonusGame.Chests, BonusGame.Rain, BonusGame.Pairs };
        /// <summary>Обычные призы; сундук с монетами бывает только на колесе.</summary>
        public static readonly Prize[] CommonPrizes = { Prize.Hammer, Prize.Wind, Prize.Shuffle, Prize.Rocket, Prize.Bomb, Prize.Rainbow, Prize.Coins };

        public SaveData Data { get; private set; }

        public Progress(SaveData data)
        {
            Data = data ?? new SaveData();
            if (Data.level < 1) Data.level = 1;
            if (Data.built == null) Data.built = new List<string>();
        }

        /// <summary>Начать с нуля. Язык и звук остаются: это настройки, а не успехи.</summary>
        public void Reset() { Data = new SaveData { russian = Data.russian, sound = Data.sound, music = Data.music }; }

        /* ---------- уровни ---------- */

        /// <summary>Подарки на старте: по одному за каждую победу подряд, до трёх.</summary>
        public List<Special> Gifts()
        {
            var list = new List<Special>();
            for (int i = 0; i < Data.streak && i < StreakGifts.Length; i++) list.Add(StreakGifts[i]);
            return list;
        }

        public Reward Win(int movesLeft)
        {
            int n = Data.level;
            bool hard = Level.IsHard(n);
            var r = new Reward { Level = n, Stars = hard ? 2 : 1, Coins = 40 + movesLeft * 5 + (hard ? 40 : 0), Bonus = n % 2 == 0 };
            if (r.Bonus) Owe(r.Game = BonusOrder[(n / 2 - 1) % BonusOrder.Length]);
            Data.level++;
            Data.stars += r.Stars;
            Data.coins += r.Coins;
            r.Streak = Data.streak = Math.Min(MaxStreak, Data.streak + 1);
            return r;
        }

        /// <summary>Призовая игра ждёт игрока, даже если приложение закроют раньше, чем он заберёт приз.</summary>
        public BonusGame? Owed => Data.owed > 0 && Data.owed <= 4 ? (BonusGame)(Data.owed - 1) : (BonusGame?)null;
        private void Owe(BonusGame g) { Data.owed = (int)g + 1; }

        /// <summary>Призы призовой игры начислены, больше она ничего не должна.</summary>
        public void Settle(List<Prize> won) { foreach (var p in won) Give(p); Data.owed = 0; }

        /// <summary>Игрок вышел из уровня.</summary>
        public void BreakStreak() { Data.streak = 0; }

        /// <summary>
        /// Игрок нажал «Сдаться». true: пора показать полноэкранную рекламу. До уровня fromLevel проигрыши не считаются.
        /// Счёт начинается заново только после показа, поэтому без интернета реклама просто переносится на следующий проигрыш.
        /// </summary>
        public bool GiveUp(int fromLevel, int every)
        {
            BreakStreak();
            if (Data.level < fromLevel || every <= 0) return false;
            return ++Data.losses >= every;
        }

        /// <summary>Игрок посмотрел рекламу любого вида: до следующей полноэкранной снова полный счёт.</summary>
        public void AdSeen() { Data.losses = 0; }

        public bool Spend(int coins)
        {
            if (Data.coins < coins) return false;
            Data.coins -= coins;
            return true;
        }

        /* ---------- усилители ---------- */

        public static int Price(Booster b) => b == Booster.Hammer ? 80 : b == Booster.Wind ? 120 : 60;
        public int Count(Booster b) => b == Booster.Hammer ? Data.hammer : b == Booster.Wind ? Data.wind : Data.shuffle;
        public void Add(Booster b, int n) { if (b == Booster.Hammer) Data.hammer += n; else if (b == Booster.Wind) Data.wind += n; else Data.shuffle += n; }

        public bool Buy(Booster b)
        {
            if (!Spend(Price(b))) return false;
            Add(b, 1);
            return true;
        }

        /// <summary>Сколько в запасе спецфишек, которые можно взять на уровень (ракета, бомба, шар).</summary>
        public int Count(Special s) => s == Special.Bomb ? Data.bomb : s == Special.Rainbow ? Data.rainbow : Data.rocket;
        public void Add(Special s, int n) { if (s == Special.Bomb) Data.bomb += n; else if (s == Special.Rainbow) Data.rainbow += n; else Data.rocket += n; }

        public void Give(Prize p)
        {
            switch (p)
            {
                case Prize.Hammer: Add(Booster.Hammer, 1); break;
                case Prize.Wind: Add(Booster.Wind, 1); break;
                case Prize.Shuffle: Add(Booster.Shuffle, 1); break;
                case Prize.Rocket: Add(Special.RocketRow, 1); break;
                case Prize.Bomb: Add(Special.Bomb, 1); break;
                case Prize.Rainbow: Add(Special.Rainbow, 1); break;
                case Prize.Coins: Data.coins += 50; break;
                case Prize.Chest: Data.coins += 200; break;
            }
        }

        /* ---------- сад ---------- */

        public bool Built(GardenTask t) => Data.built.Contains(t.Id);
        public List<GardenTask> TasksLeft() { var list = new List<GardenTask>(); foreach (var t in Garden) if (!Built(t)) list.Add(t); return list; }
        public int CanBuildNow() { int n = 0; foreach (var t in Garden) if (!Built(t) && t.Stars <= Data.stars) n++; return n; }

        public bool Build(GardenTask t)
        {
            if (Built(t) || t.Stars > Data.stars) return false;
            Data.stars -= t.Stars;
            Data.coins += BuildReward;
            Data.built.Add(t.Id);
            return true;
        }

        /* ---------- колесо дня ---------- */

        public static string Day(DateTime now) => now.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        public bool DailyReady(DateTime now) => Data.daily != Day(now);
        public void TakeDaily(DateTime now) { Data.daily = Day(now); Owe(BonusGame.Wheel); }
    }
}
