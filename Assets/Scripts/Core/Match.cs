using System;
using System.Collections.Generic;

namespace Match3.Core
{
    public enum MatchState { Playing, Won, Lost }

    public struct Move
    {
        public int A, B;
        public Move(int a, int b) { A = a; B = b; }
    }

    /// <summary>
    /// Одна попытка пройти уровень: поле, ходы, цели и все правила. Каждое действие игрока возвращает список шагов для экрана.
    /// Класс не знает про Unity, поэтому проверяется обычными тестами (папка tests).
    /// </summary>
    public sealed class Match
    {
        public const int MaxCombo = 60;

        public readonly Level Level;
        public readonly Board Board;
        public readonly List<Goal> Goals;
        public int Moves { get; private set; }
        public MatchState State { get; private set; }

        private readonly IRng rng;
        private List<Step> log = new List<Step>();
        private bool bramblesCut;

        private Tile[] Tiles => Board.Tiles;

        public Match(Level level, IRng rng, IEnumerable<Special> gifts = null)
        {
            Level = level;
            this.rng = rng;
            Board = new Board(level.Map);
            Goals = level.Goals;
            Moves = level.Moves;
            for (int k = 0; k < Board.Size; k++) if (Board.Free(k)) Tiles[k] = Board.NewTile(0);
            Recolor();
            if (gifts != null) PlaceGifts(new List<Special>(gifts));
        }

        /* ---------- действия игрока ---------- */

        /// <summary>Обмен соседних фишек.</summary>
        public List<Step> Swap(int k, int j)
        {
            Begin();
            if (State != MatchState.Playing || !Board.AreNear(k, j) || !Board.Movable(k) || !Board.Movable(j)) return log;
            Exchange(k, j);
            log.Add(new SwapStep { A = k, B = j });
            Tile a = Tiles[j], b = Tiles[k];
            Seed seed = null;
            if (a.Special != Special.None && b.Special != Special.None) seed = Combine(j, k);
            else if (a.Special != Special.None || b.Special != Special.None)
            {
                int s = a.Special != Special.None ? j : k;
                int color = (a.Special != Special.None ? b : a).Color;
                seed = new Seed();
                seed.Hit.Add(s);
                if (Tiles[s].Special == Special.Rainbow)
                {
                    var targets = OfColor(color);
                    seed.Effects.Add(new Effect { Kind = EffectKind.Bolts, Cell = s, Color = color, Targets = targets });
                    seed.Hit.AddRange(targets);
                    seed.Fired.Add(s);
                }
            }
            else if (Matcher.Find(Board.Colors(), Board.Ice).Count == 0)
            {
                Exchange(k, j);
                log.Add(new SwapStep { A = k, B = j, Back = true });
                return log;
            }
            return SpendMove(seed, j, k);
        }

        /// <summary>Касание спецфишки взрывает её на месте.</summary>
        public List<Step> Tap(int k)
        {
            Begin();
            if (State != MatchState.Playing || !Board.Movable(k) || Tiles[k].Special == Special.None) return log;
            var seed = new Seed();
            seed.Hit.Add(k);
            return SpendMove(seed);
        }

        /// <summary>Молоток: удар по одной клетке, ход не тратится.</summary>
        public List<Step> Hammer(int k)
        {
            Begin();
            if (State != MatchState.Playing || Board.Hole[k]) return log;
            var seed = new Seed();
            seed.Hit.Add(k);
            Resolve(seed);
            return End(false);
        }

        /// <summary>Вихрь: очищает ряд, ход не тратится.</summary>
        public List<Step> Wind(int k)
        {
            Begin();
            if (State != MatchState.Playing || Board.Hole[k]) return log;
            var seed = new Seed();
            seed.Effects.Add(new Effect { Kind = EffectKind.RocketRow, Cell = Board.Cell(Board.Row(k), 0) });
            seed.Hit.AddRange(RowCells(Board.Row(k)));
            Resolve(seed);
            return End(false);
        }

        /// <summary>Перемешивает поле, ход не тратится.</summary>
        public List<Step> Shuffle()
        {
            Begin();
            if (State != MatchState.Playing) return log;
            Recolor();
            LogShuffle(false);
            Resolve(null);
            return End(false);
        }

        /// <summary>Добавляет ходы после проигрыша и продолжает ту же попытку.</summary>
        public List<Step> AddMoves(int count)
        {
            Begin();
            if (State == MatchState.Won) return log;
            Moves += count;
            State = MatchState.Playing;
            return End(false);
        }

        /// <summary>Салют после победы: оставшиеся ходы (до 12) превращаются в спецфишки и взрываются.</summary>
        public List<Step> Celebrate()
        {
            Begin();
            if (State != MatchState.Won) return log;
            var pool = rng.Shuffle(Cells(k => Board.ColorAt(k) >= 0 && !Board.Ice[k]));
            int count = Math.Min(Math.Min(Moves, 12), pool.Count);
            for (int i = 0; i < count; i++)
            {
                var special = rng.Pick(FinaleSpecials);
                Tiles[pool[i]].MakeSpecial(special);
                Moves--;
                log.Add(new BonusMoveStep { Cell = pool[i], TileId = Tiles[pool[i]].Id, Special = special, MovesLeft = Moves });
            }
            Moves = 0;
            for (int i = 0; i < 3; i++)
            {
                var seed = new Seed();
                seed.Hit.AddRange(Cells(k => Tiles[k] != null && Tiles[k].Special != Special.None));
                if (seed.Hit.Count == 0) break;
                Resolve(seed);
            }
            return log;
        }

        private static readonly Special[] FinaleSpecials = { Special.RocketRow, Special.RocketColumn, Special.Bomb };
        private static readonly Special[] Rockets = { Special.RocketRow, Special.RocketColumn };

        private void Begin() { log = new List<Step>(); }

        private List<Step> SpendMove(Seed seed, params int[] hot)
        {
            Moves--;
            bramblesCut = false;
            Resolve(seed, hot);
            return End(true);
        }

        /// <summary>Что бывает после каждого действия: победа, рост колючек, проигрыш, перемешивание без ходов.</summary>
        private List<Step> End(bool turn)
        {
            if (Goals.TrueForAll(g => g.Done)) { State = MatchState.Won; return log; }
            if (turn && !bramblesCut) SpreadBrambles();
            if (Moves <= 0) { State = MatchState.Lost; return log; }
            if (BestMove() == null) { Recolor(); LogShuffle(true); }
            return log;
        }

        /* ---------- подсказка ---------- */

        /// <summary>Лучший ход для подсказки или null, если ходов нет.</summary>
        public Move? BestMove()
        {
            var colors = Board.Colors();
            Move? best = null;
            double top = 0;
            for (int k = 0; k < Board.Size; k++)
                for (int side = 0; side < 2; side++)
                {
                    int j = side == 0 ? (Board.Column(k) < Board.Columns - 1 ? k + 1 : -1) : (Board.Row(k) < Board.Rows - 1 ? k + Board.Columns : -1);
                    if (j < 0 || !Board.Movable(k) || !Board.Movable(j)) continue;
                    double value = Rate(k, j, colors);
                    if (value <= 0) continue;
                    value += rng.Next();
                    if (value > top) { top = value; best = new Move(k, j); }
                }
            return best;
        }

        private double Rate(int k, int j, int[] colors)
        {
            Tile a = Tiles[k], b = Tiles[j];
            if (a.Special != Special.None || b.Special != Special.None)
            {
                if (a.Special != Special.None && b.Special != Special.None) return 25;
                return a.Special == Special.Rainbow || b.Special == Special.Rainbow ? 16 : 9;
            }
            if (a.Color == b.Color) return 0;
            double value = 0;
            colors[k] = b.Color; colors[j] = a.Color;
            foreach (var g in Matcher.Find(colors, Board.Ice))
            {
                value += g.Cells.Count + MakeValue(g.Make);
                bool wanted = NeedColor(g.Color);
                foreach (int x in g.Cells)
                {
                    if (wanted) value += 1;
                    if (Board.Moss[x] > 0 || Board.Ice[x]) value += 3;
                    foreach (int y in Board.Near(x)) if (Board.Block[y] > 0) value += 3;
                }
            }
            colors[k] = a.Color; colors[j] = b.Color;
            return value;
        }

        private static int MakeValue(Special s)
        {
            switch (s)
            {
                case Special.Rainbow: return 14;
                case Special.Bomb: return 9;
                case Special.RocketRow:
                case Special.RocketColumn: return 6;
                case Special.Dragonfly: return 5;
                default: return 0;
            }
        }

        /* ---------- раскраска ---------- */

        /// <summary>Раздаёт цвета заново: без готовых совпадений и так, чтобы был хотя бы один ход.</summary>
        private void Recolor()
        {
            for (int attempt = 0; attempt < 80; attempt++)
            {
                var t = new int[Board.Size];
                for (int k = 0; k < t.Length; k++) t[k] = -1;
                for (int k = 0; k < Board.Size; k++)
                {
                    if (Tiles[k] == null || Tiles[k].Special != Special.None) continue;
                    int color, n = 0;
                    do color = rng.Pick(Level.Colors);
                    while (n++ < 40 && Completes(t, k, color));
                    t[k] = color;
                }
                for (int k = 0; k < Board.Size; k++) if (t[k] >= 0) Tiles[k].Color = t[k];
                if (Matcher.Find(t, Board.Ice).Count == 0 && BestMove() != null) break;
            }
            if (BestMove() != null) return;
            var free = rng.Shuffle(Cells(Board.Movable));
            if (free.Count > 0) Tiles[free[0]].MakeSpecial(Special.Rainbow);
        }

        private static bool Completes(int[] t, int k, int color)
        {
            int r = Board.Row(k), c = Board.Column(k), up = k - Board.Columns;
            return c > 1 && t[k - 1] == color && t[k - 2] == color
                || r > 1 && t[up] == color && t[up - Board.Columns] == color
                || c > 0 && r > 0 && t[k - 1] == color && t[up] == color && t[up - 1] == color;
        }

        private void LogShuffle(bool noMoves)
        {
            var step = new ShuffleStep { NoMoves = noMoves };
            foreach (var t in Tiles) if (t != null) step.Tiles.Add(new Recolored { TileId = t.Id, Color = t.Color, Special = t.Special });
            log.Add(step);
        }

        private void PlaceGifts(List<Special> gifts)
        {
            var pool = rng.Shuffle(Cells(k => Board.ColorAt(k) >= 0 && !Board.Ice[k]));
            for (int i = 0; i < gifts.Count && i < pool.Count; i++)
                Tiles[pool[i]].MakeSpecial(gifts[i] == Special.RocketRow || gifts[i] == Special.RocketColumn ? Special.RocketRow : gifts[i]);
        }

        /* ---------- цели ---------- */

        private Goal FindGoal(GoalKind kind, int color) => Goals.Find(g => g.Kind == kind && g.Color == color);
        private bool Need(GoalKind kind) { var g = FindGoal(kind, -1); return g != null && g.Left > 0; }
        private bool NeedColor(int color) { var g = FindGoal(GoalKind.Color, color); return g != null && g.Left > 0; }
        private static GoalKind GoalOf(Obstacle o) => o == Obstacle.Pot ? GoalKind.Pot : o == Obstacle.Bramble ? GoalKind.Bramble : GoalKind.Crate;

        private void Collect(ref Hit hit, GoalKind kind, int color)
        {
            hit.Goal = -1;
            var g = FindGoal(kind, color);
            if (g == null || g.Left <= 0) return;
            g.Left--;
            hit.Goal = Goals.IndexOf(g);
            hit.GoalLeft = g.Left;
        }

        /* ---------- взрывы ---------- */

        /// <summary>С чего начинается волна: битые клетки, уже сработавшие спецфишки, вылетевшие стрекозы.</summary>
        private sealed class Seed
        {
            public readonly List<int> Hit = new List<int>();
            public readonly HashSet<int> Fired = new HashSet<int>();
            public readonly List<Launch> Launches = new List<Launch>();
            public readonly List<Effect> Effects = new List<Effect>();
        }

        private struct Launch { public int From; public Special Load; }

        /// <summary>Битые клетки в том порядке, в каком их задело, с задержкой каждой.</summary>
        private sealed class HitMap
        {
            public readonly List<int> Order = new List<int>();
            private readonly Dictionary<int, int> delay = new Dictionary<int, int>();
            public int this[int k] => delay[k];
            public bool Has(int k) => delay.ContainsKey(k);
            public bool Add(int k, int d)
            {
                if (delay.ContainsKey(k)) return false;
                delay[k] = d; Order.Add(k);
                return true;
            }
        }

        private void Exchange(int k, int j) { (Tiles[k], Tiles[j]) = (Tiles[j], Tiles[k]); }

        private static List<int> Cells(Predicate<int> test)
        {
            var list = new List<int>();
            for (int k = 0; k < Board.Size; k++) if (test(k)) list.Add(k);
            return list;
        }

        private List<int> OfColor(int color) => Cells(k => Board.ColorAt(k) == color);

        private static List<int> RowCells(int r)
        {
            var list = new List<int>();
            if (r >= 0 && r < Board.Rows) for (int c = 0; c < Board.Columns; c++) list.Add(Board.Cell(r, c));
            return list;
        }

        private static List<int> ColumnCells(int c)
        {
            var list = new List<int>();
            if (c >= 0 && c < Board.Columns) for (int r = 0; r < Board.Rows; r++) list.Add(Board.Cell(r, c));
            return list;
        }

        /// <summary>Квадрат вокруг клетки без самых дальних углов.</summary>
        private static List<int> Disc(int k, int d)
        {
            var list = new List<int>();
            for (int i = -d; i <= d; i++)
                for (int j = -d; j <= d; j++)
                {
                    int r = Board.Row(k) + i, c = Board.Column(k) + j;
                    if (Math.Abs(i) + Math.Abs(j) < d * 2 && Board.Inside(r, c)) list.Add(Board.Cell(r, c));
                }
            return list;
        }

        private static List<int> AreaOf(Special s, int k)
        {
            switch (s)
            {
                case Special.RocketRow: return RowCells(Board.Row(k));
                case Special.RocketColumn: return ColumnCells(Board.Column(k));
                case Special.Bomb: return Disc(k, 2);
                default:
                    var list = new List<int> { k };
                    list.AddRange(Board.Near(k));
                    return list;
            }
        }

        private static EffectKind EffectOf(Special s) =>
            s == Special.RocketRow ? EffectKind.RocketRow : s == Special.RocketColumn ? EffectKind.RocketColumn : s == Special.Bomb ? EffectKind.Bomb : EffectKind.Dragonfly;

        /// <summary>Самый частый цвет на поле; нужные для цели считаются в полтора раза.</summary>
        private int CommonColor()
        {
            var n = new double[6];
            for (int k = 0; k < Board.Size; k++) { int t = Board.ColorAt(k); if (t >= 0) n[t] += NeedColor(t) ? 1.5 : 1; }
            int best = 0;
            for (int t = 1; t < n.Length; t++) if (n[t] > n[best]) best = t;
            return best;
        }

        /// <summary>Обмен двух спецфишек. j: куда игрок потянул фишку.</summary>
        private Seed Combine(int j, int k)
        {
            Special a = Tiles[j].Special, b = Tiles[k].Special;
            bool Has(Special s) => a == s || b == s;
            var seed = new Seed();
            seed.Hit.Add(j); seed.Hit.Add(k);
            seed.Fired.Add(j); seed.Fired.Add(k);

            if (a == Special.Rainbow && b == Special.Rainbow)
            {
                seed.Effects.Add(new Effect { Kind = EffectKind.RainbowPair, Cell = j });
                seed.Hit.Clear();
                for (int i = 0; i < Board.Size; i++) { seed.Hit.Add(i); seed.Fired.Add(i); }
                return seed;
            }
            if (Has(Special.Rainbow))
            {
                var other = a == Special.Rainbow ? b : a;
                int color = CommonColor();
                var targets = OfColor(color);
                var bolts = new BlastStep { Length = 280 };
                bolts.Effects.Add(new Effect { Kind = EffectKind.Bolts, Cell = a == Special.Rainbow ? j : k, Color = color, Targets = targets });
                log.Add(bolts);
                var step = new SpecialStep();
                foreach (int x in targets)
                {
                    if (Board.Ice[x]) continue;
                    Tiles[x].MakeSpecial(other == Special.RocketRow || other == Special.RocketColumn ? rng.Pick(Rockets) : other);
                    step.Items.Add(new NewSpecial { Cell = x, TileId = Tiles[x].Id, Special = Tiles[x].Special });
                }
                log.Add(step);
                seed.Hit.AddRange(targets);
                return seed;
            }
            if (Has(Special.Dragonfly))
            {
                seed.Hit.AddRange(Board.Near(j));
                var load = a != Special.Dragonfly ? a : b != Special.Dragonfly ? b : Special.None;
                if (load != Special.None) seed.Launches.Add(new Launch { From = j, Load = load });
                else { seed.Launches.Add(new Launch { From = j }); seed.Launches.Add(new Launch { From = k }); seed.Launches.Add(new Launch { From = j }); }
                return seed;
            }
            if (a == Special.Bomb && b == Special.Bomb)
            {
                seed.Hit.AddRange(Disc(j, 3));
                seed.Effects.Add(new Effect { Kind = EffectKind.Bomb, Cell = j, Size = 4 });
                return seed;
            }
            int wide = Has(Special.Bomb) ? 1 : 0;
            for (int d = -wide; d <= wide; d++)
            {
                int r = Board.Row(j) + d, c = Board.Column(j) + d;
                if (r >= 0 && r < Board.Rows) { seed.Hit.AddRange(RowCells(r)); seed.Effects.Add(new Effect { Kind = EffectKind.RocketRow, Cell = Board.Cell(r, 0) }); }
                if (c >= 0 && c < Board.Columns) { seed.Hit.AddRange(ColumnCells(c)); seed.Effects.Add(new Effect { Kind = EffectKind.RocketColumn, Cell = Board.Cell(0, c) }); }
            }
            return seed;
        }

        /// <summary>Волны: совпадения и взрывы, стрекозы, новые спецфишки, падение. И так, пока поле не успокоится.</summary>
        private void Resolve(Seed seed, params int[] hot)
        {
            for (int combo = 0; combo < MaxCombo; combo++)
            {
                var hit = new HitMap();
                var fired = seed != null ? seed.Fired : new HashSet<int>();
                var launches = seed != null ? new List<Launch>(seed.Launches) : new List<Launch>();
                var effects = seed != null ? seed.Effects : new List<Effect>();
                if (seed != null) foreach (int k in seed.Hit) hit.Add(k, 0);
                var beside = new List<int>();
                var make = new List<Group>();
                foreach (var g in Matcher.Find(Board.Colors(), Board.Ice, hot))
                {
                    foreach (int k in g.Cells)
                    {
                        hit.Add(k, 0);
                        foreach (int j in Board.Near(k)) if (Board.Block[j] > 0 && !beside.Contains(j)) beside.Add(j);
                    }
                    if (g.Make != Special.None && g.MakeAt >= 0) make.Add(g);
                }
                seed = null; hot = Array.Empty<int>();
                if (hit.Order.Count == 0 && launches.Count == 0) break;
                log.Add(new ComboStep { Combo = combo, Center = hit.Order.Count > 0 ? hit.Order[0] : -1 });

                while (true)
                {
                    var blast = new BlastStep();
                    blast.Effects.AddRange(effects);
                    effects = new List<Effect>();
                    Chain(hit, fired, launches, blast);
                    Damage(hit, beside, blast);
                    beside = new List<int>();
                    log.Add(blast);
                    if (launches.Count == 0) break;

                    var taken = new HashSet<int>();
                    var flight = new FlightStep();
                    foreach (var l in launches) { int to = AimAt(taken); if (to >= 0) flight.Flights.Add(new Flight { From = l.From, To = to, Load = l.Load }); }
                    launches = new List<Launch>();
                    hit = new HitMap();
                    foreach (var f in flight.Flights)
                    {
                        if (f.Load == Special.None) { hit.Add(f.To, 0); continue; }
                        effects.Add(new Effect { Kind = EffectOf(f.Load), Cell = f.To, Size = 2 });
                        foreach (int k in AreaOf(f.Load, f.To)) hit.Add(k, 0);
                    }
                    log.Add(flight);
                }

                var born = new SpecialStep();
                foreach (var g in make)
                {
                    if (!Board.Free(g.MakeAt)) continue;
                    var t = Tiles[g.MakeAt] = Board.NewTile(0);
                    t.MakeSpecial(g.Make);
                    born.Items.Add(new NewSpecial { Cell = g.MakeAt, TileId = t.Id, Special = g.Make, Born = true });
                }
                if (born.Items.Count > 0) log.Add(born);
                DropTiles();
            }
        }

        /// <summary>Задетые спецфишки срабатывают и задевают следующие.</summary>
        private void Chain(HitMap hit, HashSet<int> fired, List<Launch> launches, BlastStep blast)
        {
            var queue = new Queue<int>(hit.Order);
            while (queue.Count > 0)
            {
                int k = queue.Dequeue();
                var x = Tiles[k];
                if (x == null || x.Special == Special.None || Board.Ice[k] || !fired.Add(k)) continue;
                int start = hit[k];
                bool rainbow = x.Special == Special.Rainbow;
                List<int> area;
                if (rainbow)
                {
                    int color = CommonColor();
                    area = OfColor(color);
                    blast.Effects.Add(new Effect { Kind = EffectKind.Bolts, Cell = k, Delay = start, Color = color, Targets = area });
                }
                else
                {
                    area = AreaOf(x.Special, k);
                    if (x.Special == Special.Dragonfly) launches.Add(new Launch { From = k });
                    blast.Effects.Add(new Effect { Kind = EffectOf(x.Special), Cell = k, Delay = start, Size = 2 });
                }
                foreach (int j in area)
                {
                    int far = Math.Max(Math.Abs(Board.Row(j) - Board.Row(k)), Math.Abs(Board.Column(j) - Board.Column(k)));
                    if (hit.Add(j, start + (rainbow ? 120 : 24 * far + 20))) queue.Enqueue(j);
                }
            }
        }

        private void Damage(HitMap hit, List<int> beside, BlastStep blast)
        {
            foreach (int k in hit.Order)
            {
                int d = hit[k];
                blast.Length = Math.Max(blast.Length, d);
                if (Board.Hole[k]) continue;
                if (Board.Block[k] > 0) { HurtObstacle(k, d, blast); continue; }
                if (Board.Ice[k])
                {
                    Board.Ice[k] = false;
                    var h = new Hit { Kind = HitKind.Ice, Cell = k, Delay = d };
                    Collect(ref h, GoalKind.Ice, -1);
                    blast.Hits.Add(h);
                    continue;
                }
                var x = Tiles[k];
                if (x != null)
                {
                    Tiles[k] = null;
                    var h = new Hit { Kind = HitKind.Tile, Cell = k, Delay = d, TileId = x.Id, Color = x.Color, Special = x.Special, Goal = -1 };
                    if (x.Special == Special.None) Collect(ref h, GoalKind.Color, x.Color);
                    blast.Hits.Add(h);
                }
                if (Board.Moss[k] > 0)
                {
                    var h = new Hit { Kind = HitKind.Moss, Cell = k, Delay = d, Left = --Board.Moss[k], Goal = -1 };
                    if (h.Left == 0) Collect(ref h, GoalKind.Moss, -1);
                    blast.Hits.Add(h);
                }
            }
            foreach (int k in beside) if (!hit.Has(k) && Board.Block[k] > 0) HurtObstacle(k, 0, blast);
        }

        private void HurtObstacle(int k, int delay, BlastStep blast)
        {
            var h = new Hit { Kind = HitKind.Obstacle, Cell = k, Delay = delay, Obstacle = Board.Kind[k], Left = --Board.Block[k], Goal = -1 };
            if (h.Left == 0)
            {
                Collect(ref h, GoalOf(h.Obstacle), -1);
                if (h.Obstacle == Obstacle.Bramble) bramblesCut = true;
            }
            blast.Hits.Add(h);
        }

        /// <summary>Куда лететь стрекозе: к препятствию из целей, потом к нужному цвету, потом куда угодно.</summary>
        private int AimAt(HashSet<int> taken)
        {
            var all = Cells(k => !Board.Hole[k] && !taken.Contains(k));
            var list = all.FindAll(k => Board.Block[k] > 0 && Need(GoalOf(Board.Kind[k])) || Board.Moss[k] > 0 && Need(GoalKind.Moss) || Board.Ice[k] && Need(GoalKind.Ice));
            if (list.Count == 0) list = all.FindAll(k => Board.ColorAt(k) >= 0 && NeedColor(Board.ColorAt(k)));
            if (list.Count == 0) list = all.FindAll(k => Tiles[k] != null);
            // случайное число тратится всегда, даже на пустой список: так же ведёт себя веб-версия, с которой сверяются тесты
            int i = rng.Range(list.Count);
            if (list.Count == 0) return -1;
            taken.Add(list[i]);
            return list[i];
        }

        /* ---------- падение ---------- */

        /// <summary>
        /// Такт за тактом: фишка падает прямо вниз, дырки пролетает насквозь; если сверху пусто навсегда
        /// (ящик, лёд), соскальзывает с соседнего столбца. Сверху приходят новые.
        /// </summary>
        private void DropTiles()
        {
            var paths = new Dictionary<int, Fall>();
            var step = new FallStep();
            int tick = 0;
            for (; tick < 60; tick++)
            {
                var moved = new HashSet<int>();
                bool any = false;

                void Go(Tile x, int fromRow, int fromColumn, int k, bool born)
                {
                    if (!paths.TryGetValue(x.Id, out var p))
                    {
                        p = new Fall { TileId = x.Id, Color = x.Color, Born = born };
                        paths[x.Id] = p; step.Falls.Add(p);
                    }
                    if (p.Points.Count == 0 || p.Points[p.Points.Count - 1].Tick != tick) p.Points.Add(new FallPoint { Tick = tick, Row = fromRow, Column = fromColumn });
                    p.Points.Add(new FallPoint { Tick = tick + 1, Row = Board.Row(k), Column = Board.Column(k) });
                    Tiles[k] = x; moved.Add(x.Id); any = true;
                }

                for (int r = Board.Rows - 1; r >= 0; r--)
                    for (int c = 0; c < Board.Columns; c++)
                    {
                        int k = Board.Cell(r, c);
                        if (!Board.Free(k)) continue;
                        int u = r - 1;
                        while (u >= 0 && Board.Hole[Board.Cell(u, c)]) u--;
                        if (u < 0) { Go(Board.NewTile(rng.Pick(Level.Colors)), r - 1, c, k, true); continue; }
                        int uk = Board.Cell(u, c);
                        var above = Tiles[uk];
                        if (above != null && !Board.Ice[uk])
                        {
                            if (!moved.Contains(above.Id)) { Tiles[uk] = null; Go(above, u, c, k, false); }
                            continue;
                        }
                        if (above == null && Board.Block[uk] == 0 && Supplied(u, c)) continue;
                        int side = rng.Next() < .5 ? -1 : 1;
                        for (int i = 0; i < 2; i++, side = -side)
                        {
                            if (!Board.Inside(r - 1, c + side)) continue;
                            int s = Board.Cell(r - 1, c + side);
                            var x = Tiles[s];
                            if (x == null || Board.Ice[s] || moved.Contains(x.Id) || Board.Free(Board.Cell(r, c + side))) continue;
                            Tiles[s] = null;
                            Go(x, r - 1, c + side, k, false);
                            break;
                        }
                    }
                if (!any) break;
            }
            if (tick == 0) return;
            step.Ticks = tick;
            log.Add(step);
        }

        /// <summary>Придёт ли сюда фишка сверху сама.</summary>
        private bool Supplied(int r, int c)
        {
            for (; r >= 0; r--)
            {
                int k = Board.Cell(r, c);
                if (Board.Block[k] > 0 || Tiles[k] != null && Board.Ice[k]) return false;
                if (Tiles[k] != null) return true;
            }
            return true;
        }

        private void SpreadBrambles()
        {
            var list = rng.Shuffle(Cells(k => Board.ColorAt(k) >= 0 && !Board.Ice[k] && Array.Exists(Board.Near(k), j => Board.Block[j] > 0 && Board.Kind[j] == Obstacle.Bramble)));
            var goal = FindGoal(GoalKind.Bramble, -1);
            if (list.Count == 0 || goal == null) return;
            int cell = list[0];
            var step = new SpreadStep { Cell = cell, TileId = Tiles[cell].Id, Goal = Goals.IndexOf(goal), GoalLeft = ++goal.Left };
            Tiles[cell] = null;
            Board.Block[cell] = 1;
            Board.Kind[cell] = Obstacle.Bramble;
            log.Add(step);
        }
    }
}
