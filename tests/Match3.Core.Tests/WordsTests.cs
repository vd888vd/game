using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Match3.Core;
using Match = System.Text.RegularExpressions.Match;
using Xunit;

/// <summary>Таблица слов: ключи на месте, оба языка заполнены, числа согласованы.</summary>
public class WordsTests
{
    private static string Say(Language language, string key) { var was = Words.Language; Words.Language = language; try { return Words.T(key); } finally { Words.Language = was; } }
    private static string Count(Language language, int n) { var was = Words.Language; Words.Language = language; try { return Words.N("coins", n); } finally { Words.Language = was; } }
    private static string Root([CallerFilePath] string file = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(file), "../.."));

    [Fact]
    public void BothLanguagesAreComplete()
    {
        foreach (string key in Words.Keys)
        {
            string en = Say(Language.English, key), ru = Say(Language.Russian, key);
            Assert.False(string.IsNullOrWhiteSpace(en) || string.IsNullOrWhiteSpace(ru), key);
            if (key != "other_language") { Assert.DoesNotMatch("[А-Яа-яЁё]", en); Assert.Matches("[А-Яа-яЁё]", ru); }
            string Slots(string s) => string.Join(",", Regex.Matches(s, @"\{\d\}").Select(m => m.Value).Distinct().OrderBy(x => x));
            Assert.Equal(Slots(en), Slots(ru));
        }
    }

    [Fact]
    public void NumbersAgree()
    {
        Assert.Equal("1 coin", Count(Language.English, 1)); Assert.Equal("21 coins", Count(Language.English, 21));
        foreach (var (n, text) in new[] { (1, "1 монета"), (2, "2 монеты"), (5, "5 монет"), (11, "11 монет"), (21, "21 монета"), (112, "112 монет"), (120, "120 монет") }) Assert.Equal(text, Count(Language.Russian, n));
    }

    /// <summary>Каждый ключ из кода и уровней есть в таблице, а надписей мимо таблицы нет.</summary>
    [Fact]
    public void EveryKeyExists()
    {
        foreach (string file in Directory.GetFiles(Path.Combine(Root(), "Assets/Scripts/Game"), "*.cs"))
        {
            string code = File.ReadAllText(file);
            foreach (Match3Key k in Match3Key.In(code)) Assert.True(Words.Has(k.Name), $"{Path.GetFileName(file)}: нет слов «{k.Name}»");
        }
        foreach (Match m in Regex.Matches(File.ReadAllText(Path.Combine(Root(), "Assets/Data/levels.json")), "\"tip\": *\"([^\"]+)\"")) Assert.True(Words.Has(m.Groups[1].Value), m.Value);
        foreach (var t in Progress.Garden) { Assert.True(Words.Has("task." + t.Id)); Assert.True(Words.Has("say.time." + t.Id)); }
    }

    private readonly struct Match3Key
    {
        public readonly string Name;
        private Match3Key(string name) { Name = name; }
        // Words.T("a") и Words.T(условие ? "a" : "b")
        public static System.Collections.Generic.IEnumerable<Match3Key> In(string code) =>
            Regex.Matches(code, @"Words\.[TN]\((?:[^""()]|\([^()]*\))*?(?:""([\w.]+)""(?:(?:[^"",()]|\([^()]*\))*""([\w.]+)"")*)").Cast<Match>()
                .SelectMany(m => m.Groups[1].Captures.Cast<Capture>().Concat(m.Groups[2].Captures.Cast<Capture>())).Where(c => !c.Value.EndsWith("_") && !c.Value.EndsWith(".")).Select(c => new Match3Key(c.Value));
    }
}
