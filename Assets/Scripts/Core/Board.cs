using System;
using System.Collections.Generic;

namespace Match3.Core
{
    /// <summary>Поле: что лежит в клетках. Клетка k = строка * 8 + столбец, строка 0 сверху.</summary>
    public sealed class Board
    {
        public const int Rows = 9, Columns = 8, Size = Rows * Columns;

        public readonly Tile[] Tiles = new Tile[Size];
        public readonly bool[] Hole = new bool[Size];
        /// <summary>Сколько ударов держит препятствие в клетке; 0: препятствия нет.</summary>
        public readonly int[] Block = new int[Size];
        public readonly Obstacle[] Kind = new Obstacle[Size];
        public readonly int[] Moss = new int[Size];
        public readonly bool[] Ice = new bool[Size];

        private static readonly int[] NearRow = { -1, 1, 0, 0 }, NearColumn = { 0, 0, -1, 1 };
        private static readonly int[][] NearCells = BuildNear();

        private int nextId;

        public Board(string map)
        {
            if (map.Length != Size) throw new ArgumentException("Неверный размер поля");
            for (int k = 0; k < Size; k++)
            {
                switch (map[k])
                {
                    case '#': Hole[k] = true; break;
                    case 'c': Block[k] = 1; Kind[k] = Obstacle.Crate; break;
                    case 'C': Block[k] = 2; Kind[k] = Obstacle.Crate; break;
                    case 'f': Block[k] = 3; Kind[k] = Obstacle.Pot; break;
                    case 'b': Block[k] = 1; Kind[k] = Obstacle.Bramble; break;
                    case 'm': Moss[k] = 1; break;
                    case 'M': Moss[k] = 2; break;
                    case 'i': Ice[k] = true; break;
                }
            }
        }

        public static int Cell(int row, int column) => row * Columns + column;
        public static int Row(int cell) => cell / Columns;
        public static int Column(int cell) => cell % Columns;
        public static bool Inside(int row, int column) => row >= 0 && column >= 0 && row < Rows && column < Columns;
        /// <summary>Соседи по сторонам: сверху, снизу, слева, справа.</summary>
        public static int[] Near(int cell) => NearCells[cell];
        public static bool AreNear(int a, int b) => Array.IndexOf(NearCells[a], b) >= 0;

        public Tile NewTile(int color) => new Tile(nextId++, color);
        /// <summary>Фишку можно двигать: она есть и не во льду.</summary>
        public bool Movable(int k) => Tiles[k] != null && !Ice[k];
        /// <summary>Клетка ждёт фишку.</summary>
        public bool Free(int k) => !Hole[k] && Block[k] == 0 && Tiles[k] == null;
        /// <summary>Цвет обычной фишки или -1.</summary>
        public int ColorAt(int k) => Tiles[k] != null && Tiles[k].Special == Special.None ? Tiles[k].Color : -1;

        public int[] Colors()
        {
            var t = new int[Size];
            for (int k = 0; k < Size; k++) t[k] = ColorAt(k);
            return t;
        }

        private static int[][] BuildNear()
        {
            var all = new int[Size][];
            var list = new List<int>(4);
            for (int k = 0; k < Size; k++)
            {
                list.Clear();
                for (int i = 0; i < 4; i++)
                {
                    int r = Row(k) + NearRow[i], c = Column(k) + NearColumn[i];
                    if (Inside(r, c)) list.Add(Cell(r, c));
                }
                all[k] = list.ToArray();
            }
            return all;
        }
    }

    /// <summary>Совпадение: одна или несколько слившихся линий и квадратов одного цвета.</summary>
    public sealed class Group
    {
        public int Color;
        public readonly List<int> Cells = new List<int>();
        /// <summary>Какая спецфишка получится, или None.</summary>
        public Special Make;
        /// <summary>Клетка, где она появится, или -1.</summary>
        public int MakeAt = -1;

        internal enum Shape { Row, Column, Square }
        internal struct Run { public Shape Shape; public int[] Cells; }
        internal readonly List<Run> Runs = new List<Run>();

        internal void AddCells(IEnumerable<int> cells) { foreach (int k in cells) if (!Cells.Contains(k)) Cells.Add(k); }
    }

    public static class Matcher
    {
        /// <summary>
        /// Ищет ряды и столбцы от трёх и квадраты 2×2. hot: клетки последнего обмена, в них охотнее появляется спецфишка.
        /// </summary>
        public static List<Group> Find(int[] colors, bool[] ice, params int[] hot)
        {
            var list = new List<Group>();
            for (int r = 0; r < Board.Rows; r++) Scan(list, colors, Board.Columns, Group.Shape.Row, r);
            for (int c = 0; c < Board.Columns; c++) Scan(list, colors, Board.Rows, Group.Shape.Column, c);
            for (int r = 0; r < Board.Rows - 1; r++)
                for (int c = 0; c < Board.Columns - 1; c++)
                {
                    int k = Board.Cell(r, c), t = colors[k], d = k + Board.Columns;
                    if (t >= 0 && colors[k + 1] == t && colors[d] == t && colors[d + 1] == t) Join(list, t, Group.Shape.Square, k, k + 1, d, d + 1);
                }
            foreach (var g in list) Finish(g, ice, hot);
            return list;
        }

        private static void Scan(List<Group> list, int[] colors, int length, Group.Shape shape, int line)
        {
            int Id(int b) => shape == Group.Shape.Row ? Board.Cell(line, b) : Board.Cell(b, line);
            for (int b = 0; b < length;)
            {
                int e = b + 1, t = colors[Id(b)];
                while (e < length && colors[Id(e)] == t) e++;
                if (t >= 0 && e - b >= 3)
                {
                    var cells = new int[e - b];
                    for (int i = 0; i < cells.Length; i++) cells[i] = Id(b + i);
                    Join(list, t, shape, cells);
                }
                b = e;
            }
        }

        /// <summary>Добавляет линию и сливает её со всеми группами, которых она касается.</summary>
        private static void Join(List<Group> list, int color, Group.Shape shape, params int[] cells)
        {
            var group = new Group { Color = color };
            group.AddCells(cells);
            group.Runs.Add(new Group.Run { Shape = shape, Cells = cells });
            for (int i = 0; i < list.Count;)
            {
                var other = list[i];
                if (Array.Exists(cells, other.Cells.Contains))
                {
                    group.AddCells(other.Cells);
                    group.Runs.AddRange(other.Runs);
                    list.RemoveAt(i);
                }
                else i++;
            }
            list.Add(group);
        }

        private static void Finish(Group g, bool[] ice, int[] hot)
        {
            int longest = 0;
            var direction = Group.Shape.Row;
            bool hasRow = false, hasColumn = false, hasSquare = false;
            foreach (var run in g.Runs)
            {
                if (run.Shape == Group.Shape.Square) { hasSquare = true; continue; }
                if (run.Shape == Group.Shape.Row) hasRow = true; else hasColumn = true;
                if (run.Cells.Length > longest) { longest = run.Cells.Length; direction = run.Shape; }
            }
            g.Make = longest >= 5 ? Special.Rainbow
                : hasRow && hasColumn ? Special.Bomb
                : longest == 4 ? (direction == Group.Shape.Column ? Special.RocketRow : Special.RocketColumn)
                : hasSquare ? Special.Dragonfly : Special.None;

            var open = g.Cells.FindAll(k => !ice[k]);
            foreach (int k in hot) if (open.Contains(k)) { g.MakeAt = k; return; }
            foreach (int k in open) if (g.Runs.FindAll(run => Array.IndexOf(run.Cells, k) >= 0).Count > 1) { g.MakeAt = k; return; }
            if (open.Count > 0) g.MakeAt = open[open.Count >> 1];
        }
    }
}
