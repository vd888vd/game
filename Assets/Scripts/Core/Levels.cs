using System;
using System.Collections.Generic;

namespace Match3.Core
{
    // Поля этих классов совпадают с Assets/Data/levels.json: файл читается через JsonUtility.

    [Serializable]
    public sealed class LevelFile
    {
        public LevelData[] levels;
        /// <summary>Поля, из которых собираются уровни после последнего описанного.</summary>
        public LoopData[] loop;
    }

    [Serializable]
    public sealed class LevelData
    {
        /// <summary>
        /// 9 строк по 8 знаков: . пусто, # дырка, c/C ящик (1 или 2 удара), m/M мох (1 или 2 слоя),
        /// i лёд, f горшок (3 удара), b колючка.
        /// </summary>
        public string[] map;
        public ColorGoalData[] collect;
        public int moves;
        public string tip;
    }

    [Serializable]
    public sealed class ColorGoalData
    {
        public int color;
        public int count;
    }

    [Serializable]
    public sealed class LoopData
    {
        public string name;
        public string[] map;
        public int moves;
    }

    /// <summary>Готовое описание уровня: поле, цвета, цели, ходы.</summary>
    public sealed class Level
    {
        public int Number;
        public string Map;
        public List<int> Colors;
        public List<Goal> Goals;
        public int Moves;
        public string Tip;

        /// <summary>Каждый пятый уровень сложный: за него больше награда.</summary>
        public static bool IsHard(int number) => number % 5 == 0;
    }

    public sealed class LevelCatalog
    {
        private readonly LevelFile file;

        public LevelCatalog(LevelFile file)
        {
            if (file?.levels == null || file.levels.Length == 0) throw new ArgumentException("Файл уровней пуст");
            if (file.loop == null || file.loop.Length == 0) throw new ArgumentException("В файле уровней нет раздела loop");
            for (int i = 0; i < file.levels.Length; i++) Check(file.levels[i].map, "уровень " + (i + 1));
            foreach (var l in file.loop) Check(l.map, l.name);
            this.file = file;
        }

        /// <summary>Сколько уровней описано вручную. Дальше игра не кончается: уровни собираются из loop.</summary>
        public int Count => file.levels.Length;

        public Level Get(int number)
        {
            string[] rows;
            var want = new List<ColorGoalData>();
            int moves;
            string tip = null;
            if (number <= file.levels.Length)
            {
                var d = file.levels[number - 1];
                rows = d.map; moves = d.moves; tip = d.tip;
                if (d.collect != null) want.AddRange(d.collect);
                want.Sort((a, b) => a.color.CompareTo(b.color));
            }
            else
            {
                var d = file.loop[number * 7 % file.loop.Length];
                rows = d.map;
                want.Add(new ColorGoalData { color = number % 5, count = 20 + number % 7 });
                moves = (int)Math.Floor(d.moves * (Level.IsHard(number) ? .88 : 1) + .5);
            }

            var level = new Level { Number = number, Map = string.Concat(rows), Moves = moves, Tip = string.IsNullOrEmpty(tip) ? null : tip, Colors = new List<int>(), Goals = new List<Goal>() };
            foreach (var w in want) { level.Colors.Add(w.color); level.Goals.Add(new Goal(GoalKind.Color, w.color, w.count)); }
            for (int i = 0; level.Colors.Count < 5; i++) { int c = (number + i) % 6; if (!level.Colors.Contains(c)) level.Colors.Add(c); }
            AddGoal(level, GoalKind.Crate, "cC");
            AddGoal(level, GoalKind.Moss, "mM");
            AddGoal(level, GoalKind.Ice, "i");
            AddGoal(level, GoalKind.Pot, "f");
            AddGoal(level, GoalKind.Bramble, "b");
            return level;
        }

        private static void AddGoal(Level level, GoalKind kind, string signs)
        {
            int n = 0;
            foreach (char ch in level.Map) if (signs.IndexOf(ch) >= 0) n++;
            if (n > 0) level.Goals.Add(new Goal(kind, -1, n));
        }

        private static void Check(string[] map, string where)
        {
            if (map == null || map.Length != Board.Rows) throw new ArgumentException($"{where}: в поле должно быть {Board.Rows} строк");
            foreach (string row in map)
            {
                if (row.Length != Board.Columns) throw new ArgumentException($"{where}: в строке «{row}» должно быть {Board.Columns} знаков");
                foreach (char ch in row) if (".#cCmMifb".IndexOf(ch) < 0) throw new ArgumentException($"{where}: неизвестный знак «{ch}»");
            }
        }
    }
}
