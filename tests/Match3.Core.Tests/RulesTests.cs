using System;
using System.Collections.Generic;
using System.Linq;
using Match3.Core;
using Xunit;

public class RulesTests
{
    private static readonly LevelCatalog Catalog = TestLevels.Load();

    private static int[] Field(params string[] rows)
    {
        var t = new int[Board.Size];
        for (int k = 0; k < t.Length; k++) t[k] = -1;
        for (int r = 0; r < rows.Length; r++) for (int c = 0; c < rows[r].Length; c++) if (rows[r][c] != '.') t[Board.Cell(r, c)] = rows[r][c] - '0';
        return t;
    }

    [Theory]
    [InlineData(Special.None, "111")]
    [InlineData(Special.RocketColumn, "1111")]
    [InlineData(Special.Rainbow, "11111")]
    [InlineData(Special.RocketRow, "1", "1", "1", "1")]
    [InlineData(Special.Dragonfly, "11", "11")]
    [InlineData(Special.Bomb, "111", "1..", "1..")]
    [InlineData(Special.Bomb, ".1.", "111", ".1.")]
    public void ShapesMakeSpecials(Special want, params string[] rows)
    {
        var groups = Matcher.Find(Field(rows), new bool[Board.Size]);
        Assert.Single(groups);
        Assert.Equal(want, groups[0].Make);
    }

    [Fact]
    public void EveryLevelStartsWithoutMatchesAndWithAMove()
    {
        for (int n = 1; n <= Catalog.Count + 40; n++)
        {
            var m = new Match(Catalog.Get(n), new Rng((uint)n));
            Assert.Empty(Matcher.Find(m.Board.Colors(), m.Board.Ice));
            Assert.NotNull(m.BestMove());
            Assert.True(m.Goals.Count > 0 && m.Moves > 0, "уровень " + n);
        }
    }

    /// <summary>Простой бот проходит каждый описанный уровень хотя бы раз, то есть непроходимых среди них нет.</summary>
    [Fact]
    public void EveryLevelCanBeWon()
    {
        var report = new List<string>();
        for (int n = 1; n <= Catalog.Count; n++)
        {
            int wins = 0, games = 0;
            for (uint seed = 1; seed <= 60 && !(wins >= 1 && games >= 10); seed++, games++) if (Play(n, seed).State == MatchState.Won) wins++;
            if (wins == 0) report.Add($"уровень {n}: ни одной победы из {games}");
        }
        Assert.True(report.Count == 0, string.Join("; ", report));
    }

    /// <summary>Шаги для экрана описывают ровно то, что случилось с полем: экран, который им следует, не разойдётся с правилами.</summary>
    [Fact]
    public void StepsRebuildTheBoard()
    {
        for (int n = 1; n <= Catalog.Count; n++) Play(n, (uint)(n * 31), true);
    }

    private static Match Play(int level, uint seed, bool follow = false)
    {
        var m = new Match(Catalog.Get(level), new Rng(seed));
        var screen = follow ? new Screen(m) : null;
        while (m.State == MatchState.Playing)
        {
            var move = m.BestMove().Value;
            var steps = m.Swap(move.A, move.B);
            Assert.NotEmpty(steps);
            screen?.Follow(steps, m);
        }
        if (follow && m.State == MatchState.Won) { screen.Follow(m.Celebrate(), m); Assert.Equal(0, m.Moves); }
        return m;
    }

    private sealed class Screen
    {
        private readonly Dictionary<int, int> at = new Dictionary<int, int>();
        private readonly Dictionary<int, Special> special = new Dictionary<int, Special>();
        private readonly int[] goals;

        public Screen(Match m) { goals = m.Goals.Select(g => g.Left).ToArray(); for (int k = 0; k < Board.Size; k++) if (m.Board.Tiles[k] != null) { at[m.Board.Tiles[k].Id] = k; special[m.Board.Tiles[k].Id] = m.Board.Tiles[k].Special; } }

        public void Follow(List<Step> steps, Match m)
        {
            foreach (var s in steps)
                switch (s)
                {
                    case SwapStep w: foreach (int id in at.Keys.ToList()) at[id] = at[id] == w.A ? w.B : at[id] == w.B ? w.A : at[id]; break;
                    case BlastStep b:
                        foreach (var h in b.Hits)
                        {
                            if (h.Kind == HitKind.Tile) { Assert.Equal(h.Cell, at[h.TileId]); at.Remove(h.TileId); }
                            if (h.Goal >= 0) { goals[h.Goal]--; Assert.Equal(h.GoalLeft, goals[h.Goal]); }
                        }
                        break;
                    case SpecialStep p: foreach (var i in p.Items) { at[i.TileId] = i.Cell; special[i.TileId] = i.Special; } break;
                    case FallStep f:
                        foreach (var x in f.Falls)
                        {
                            var end = x.Points[^1];
                            if (!x.Born) Assert.Equal(at[x.TileId], Board.Cell(x.Points[0].Row, x.Points[0].Column));
                            at[x.TileId] = Board.Cell(end.Row, end.Column);
                            if (x.Born) special[x.TileId] = Special.None;
                            Assert.True(end.Tick <= f.Ticks);
                        }
                        break;
                    case SpreadStep q: Assert.Equal(q.Cell, at[q.TileId]); at.Remove(q.TileId); goals[q.Goal]++; Assert.Equal(q.GoalLeft, goals[q.Goal]); break;
                    case ShuffleStep u: foreach (var t in u.Tiles) special[t.TileId] = t.Special; break;
                    case BonusMoveStep o: special[o.TileId] = o.Special; break;
                }
            var want = Enumerable.Range(0, Board.Size).Where(k => m.Board.Tiles[k] != null).ToDictionary(k => m.Board.Tiles[k].Id, k => k);
            Assert.Equal(want.OrderBy(x => x.Key), at.OrderBy(x => x.Key));
            foreach (int k in want.Values) Assert.Equal(m.Board.Tiles[k].Special, special[m.Board.Tiles[k].Id]);
            Assert.Equal(m.Goals.Select(g => g.Left), goals);
        }
    }

    [Fact]
    public void ProgressFollowsTheRules()
    {
        var p = new Progress(null);
        var r = p.Win(3);
        Assert.Equal((1, 1, 55, false), (r.Level, r.Stars, r.Coins, r.Bonus));
        Assert.Equal(205, p.Data.coins);
        Assert.True(p.Win(0).Bonus);
        Assert.Equal(BonusGame.Chests, Skip(p, 4).Game);
        Assert.Equal(2, p.Win(0).Stars); // уровень 5 сложный
        Assert.Equal(3, p.Data.streak);
        Assert.Equal(3, p.Gifts().Count);
        Assert.True(p.Build(Progress.Garden[0]));
        Assert.False(p.Build(Progress.Garden[0]));
        Assert.False(new Progress(null).Build(Progress.Garden[0]));
        int coins = p.Data.coins;
        Assert.True(p.Buy(Booster.Wind));
        Assert.Equal((coins - 120, 2), (p.Data.coins, p.Count(Booster.Wind)));
        var day = new DateTime(2027, 1, 5);
        Assert.True(p.DailyReady(day)); p.TakeDaily(day); Assert.False(p.DailyReady(day)); Assert.True(p.DailyReady(day.AddDays(1)));
        Assert.Equal(20, Progress.Garden.Sum(t => t.Stars));
    }

    /// <summary>Приложение закрыли между победой и призом: игра с призом не пропадает и не начисляется дважды.</summary>
    [Fact]
    public void OwedPrizeSurvivesRestart()
    {
        var p = new Progress(null);
        p.Win(0); Assert.Null(p.Owed);
        var r = p.Win(0); Assert.True(r.Bonus); Assert.Equal(r.Game, p.Owed);
        p = new Progress(p.Data); Assert.Equal(r.Game, p.Owed);
        int coins = p.Data.coins;
        p.Settle(new List<Prize> { Prize.Coins }); Assert.Equal(coins + 50, p.Data.coins); Assert.Null(p.Owed);
        p.TakeDaily(new DateTime(2027, 1, 5)); Assert.Equal(BonusGame.Wheel, p.Owed);
        p.Settle(new List<Prize>()); Assert.Null(p.Owed);
        p.Reset(); Assert.Null(p.Owed);
    }

    /// <summary>Полноэкранная реклама: каждый третий проигрыш с 20-го уровня; без показа счёт не сбрасывается.</summary>
    [Fact]
    public void AdsAreRare()
    {
        var p = new Progress(new SaveData { level = 19, streak = 2 });
        for (int i = 0; i < 5; i++) Assert.False(p.GiveUp(20, 3));
        Assert.Equal((0, 0), (p.Data.streak, p.Data.losses));
        p.Data.level = 20;
        Assert.Equal(new[] { false, false, true, true }, Enumerable.Range(0, 4).Select(_ => p.GiveUp(20, 3)));
        p.AdSeen();
        Assert.Equal(new[] { false, false, true }, Enumerable.Range(0, 3).Select(_ => p.GiveUp(20, 3)));
        Assert.False(p.GiveUp(20, 0));
    }

    private static Reward Skip(Progress p, int level) { Reward r = default; while (p.Data.level <= level) r = p.Win(0); return r; }
}
