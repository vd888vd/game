using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.Json;
using Match3.Core;
using Xunit;

/// <summary>
/// Партии, записанные в веб-версии: то же зерно и те же действия должны дать то же поле, те же цели
/// и столько же потраченных случайных чисел после каждого хода.
/// </summary>
public class ReferenceGamesTests
{
    public class Game { public int level { get; set; } public uint seed { get; set; } public string gifts { get; set; } public Turn start { get; set; } public Turn[] turns { get; set; } }
    public class Turn { public string act { get; set; } public string state { get; set; } public string cells { get; set; } public string goals { get; set; } public int moves { get; set; } public uint rng { get; set; } }

    [Fact]
    public void SameAsWebVersion()
    {
        using var file = new GZipStream(File.OpenRead(Path.Combine(AppContext.BaseDirectory, "reference-games.json.gz")), CompressionMode.Decompress);
        var games = JsonSerializer.Deserialize<Game[]>(file);
        Assert.NotEmpty(games);
        var catalog = TestLevels.Load();
        int turns = 0;
        foreach (var g in games)
        {
            var rng = new Rng(g.seed);
            var match = new Match(catalog.Get(g.level), rng, g.gifts.Select(c => c == 'h' ? Special.RocketRow : c == 'b' ? Special.Bomb : Special.Rainbow).ToList());
            Same(g, "старт", g.start, match, rng);
            int i = 0;
            foreach (var t in g.turns)
            {
                var a = t.act.Split(' ');
                List<Step> steps = a[0] switch
                {
                    "swap" => match.Swap(int.Parse(a[1]), int.Parse(a[2])),
                    "tap" => match.Tap(int.Parse(a[1])),
                    "hammer" => match.Hammer(int.Parse(a[1])),
                    "wind" => match.Wind(int.Parse(a[1])),
                    "shuffle" => match.Shuffle(),
                    "moves" => match.AddMoves(int.Parse(a[1])),
                    "finale" => match.Celebrate(),
                    _ => throw new InvalidOperationException(a[0])
                };
                string where = $"действие {++i} ({t.act})";
                Same(g, where, t, match, rng);
                Assert.Equal(t.state switch { "won" => MatchState.Won, "lost" => MatchState.Lost, _ => MatchState.Playing }, match.State);
                turns++;
            }
        }
        Assert.True(turns > 3000, "Слишком мало действий для сверки: " + turns);
    }

    private static void Same(Game g, string where, Turn want, Match match, Rng rng)
    {
        string head = $"уровень {g.level}, зерно {g.seed}, {where}: ";
        Assert.Equal(head + want.cells, head + Snapshot(match.Board));
        Assert.Equal(head + want.goals, head + string.Join(",", match.Goals.Select(x => x.Left)));
        Assert.Equal(head + want.moves, head + match.Moves);
        Assert.Equal(head + want.rng, head + rng.State);
    }

    public static string Snapshot(Board b)
    {
        var s = new StringBuilder();
        for (int k = 0; k < Board.Size; k++)
        {
            if (k > 0) s.Append(' ');
            if (b.Hole[k]) { s.Append('#'); continue; }
            var x = b.Tiles[k];
            s.Append(x == null ? "_" : x.Special == Special.None ? x.Color.ToString() : "?hvbrp"[(int)x.Special].ToString());
            if (b.Block[k] > 0) s.Append(b.Kind[k] == Obstacle.Crate ? 'c' : b.Kind[k] == Obstacle.Pot ? 'f' : 'b').Append(b.Block[k]);
            if (b.Moss[k] > 0) s.Append('m').Append(b.Moss[k]);
            if (b.Ice[k]) s.Append('i');
        }
        return s.ToString();
    }
}

public static class TestLevels
{
    public static LevelCatalog Load() => new LevelCatalog(JsonSerializer.Deserialize<LevelFile>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "levels.json")), new JsonSerializerOptions { IncludeFields = true }));
}
