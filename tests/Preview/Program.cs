using System;
using System.IO;
using System.Linq;
using Match3.Core;
using Match3.Game;
using UnityEngine;

/// <summary>Проходит по всем экранам настоящим кодом игры. dotnet run --project tests/Preview -- папка_проекта папка_кадров</summary>
public static class Program
{
    private static int problems;
    private static void Check(bool ok, string what) { if (ok) return; problems++; Console.WriteLine("ОШИБКА: " + what); }

    public static int Main(string[] args)
    {
        string root = args.Length > 0 ? args[0] : ".", output = args.Length > 1 ? args[1] : "preview";
        if (args.Length > 2 && args[2] == "store") { Store(root, output, "phone", 1170, 2532, 141, 102); Store(root, output, "tablet", 1668, 2224, 48, 40); return problems == 0 ? 0 : 1; }
        Tour(new Player(root, output, 1170, 2532, 141, 102), "phone");
        Sizes(root, output);
        PlayMany(root, output);
        Owed(root, output);
        AdChecks.Run(root, output, Check);
        Console.WriteLine(problems == 0 ? "Экраны проверены, ошибок нет" : "Ошибок: " + problems);
        return problems == 0 ? 0 : 1;
    }

    private static GameScreen Game(Player p) => Player.Get<GameScreen>(p.App, "game");
    private static Match Match(Player p) => Player.Get<Match>(Game(p), "match");
    private static BoardView View(Player p) => Player.Get<BoardView>(Game(p), "view");
    private static bool Busy(Player p) => Player.Get<bool>(Game(p), "busy");

    private static Vector2 Cell(Player p, int k) => Fx.Layer.TransformPoint(View(p).PointAt(k));

    private static void Tour(Player p, string name)
    {
        p.Wait(1.2f); p.Shot(name + "-01-home");
        p.Press("Сад"); p.Wait(.5f); p.Shot(name + "-02-tasks");
        p.Back(); Check(!p.App.Popup.IsOpen, "«Назад» не закрыла список дел");
        p.Press("Бонусы"); p.Wait(.5f); p.Shot(name + "-03-bonus-menu");
        p.Press("Закрыть"); p.App.Menu(); p.Wait(.5f); p.Shot(name + "-04-menu"); p.Press("Закрыть");
        p.Press("Играть"); p.Wait(.5f); p.Shot(name + "-05-intro");
        p.Press("Играть"); p.Wait(1.6f); p.Shot(name + "-06-level1");
        Check(!Busy(p), "поле не ожило после старта");
        p.Back(); Check(p.App.Popup.IsOpen, "«Назад» в уровне не спросила о выходе"); p.Wait(.5f); p.Shot(name + "-07-quit"); p.Back(); Check(!p.App.Popup.IsOpen && Game(p).Playing, "«Назад» в окне выхода не вернула в игру");
        var m = Match(p);
        var move = m.BestMove().Value;
        p.Touch(Cell(p, move.A), Cell(p, move.B)); p.Wait(.45f); p.Shot(name + "-08-match");
        Check(m.Moves == m.Level.Moves - 1, "ход жестом не засчитан");
        Finish(p, name, true);
    }

    /// <summary>Играет подсказанными ходами, пока уровень не кончится.</summary>
    private static bool Finish(Player p, string name, bool shots)
    {
        var m = Match(p);
        bool combo = false;
        for (int i = 0; i < 200 && m.State == MatchState.Playing; i++)
        {
            Check(p.WaitFor(() => !Busy(p) || m.State != MatchState.Playing, 25), "поле зависло на уровне " + m.Level.Number);
            if (m.State != MatchState.Playing) break;
            Check(View(p).Matches(), "экран разошёлся с правилами на уровне " + m.Level.Number);
            var move = m.BestMove().Value;
            if (i % 5 == 4) { p.Touch(Cell(p, move.A)); p.Wait(.1f); if (!Busy(p)) p.Touch(Cell(p, move.B)); }
            else p.Touch(Cell(p, move.A), Cell(p, move.B));
            if (shots && !combo && i > 2) { p.Wait(.62f); p.Shot(name + "-09-play"); combo = true; }
        }
        bool won = m.State == MatchState.Won;
        if (won && shots) { p.WaitFor(() => p.Sees("Коснитесь поля, чтобы пропустить"), 20); p.Wait(1.2f); p.Shot(name + "-10-finale"); }
        Check(p.WaitFor(() => p.App.Popup.IsOpen, 60), "нет окна в конце уровня " + m.Level.Number);
        p.Wait(.5f);
        if (shots) p.Shot(name + (won ? "-11-won" : "-12-lost"));
        return won;
    }

    private static string Save(Action<SaveData> change) { var d = new SaveData(); change(d); return JsonUtility.ToJson(d); }

    /// <summary>Разные экраны и состояния, в том числе полный сад, планшет и короткий телефон.</summary>
    private static void Sizes(string root, string output)
    {
        string full = Save(d => { d.level = 24; d.stars = 3; d.coins = 1240; d.streak = 3; foreach (var t in Progress.Garden) if (t.Id != "ball") d.built.Add(t.Id); });
        var p = new Player(root, output, 1170, 2532, 141, 102, full);
        p.Wait(1.2f); p.Shot("garden-full");
        p.App.Build(Progress.Garden.Last()); p.Wait(1); p.Shot("garden-built"); Check(p.App.Progress.TasksLeft().Count == 0, "шар не построен");
        p.App.Intro(); p.Wait(.5f); p.Shot("intro-gifts"); p.Press("Играть"); p.Wait(1.5f); p.Shot("level-24");
        Boosters(p);

        foreach (var (name, w, h, top, bottom) in new[] { ("tablet", 1668, 2224, 48, 40), ("short", 1080, 1920, 60, 0), ("tall", 1080, 2520, 100, 60) })
        {
            p = new Player(root, output, w, h, top, bottom, Save(d => { d.level = 20; d.stars = 2; d.coins = 95; }));
            p.Wait(1); p.Shot(name + "-home");
            p.App.Menu(); p.Wait(.5f); p.Shot(name + "-menu"); p.Press("Закрыть");
            p.Press("Играть"); p.Wait(.4f); p.Press("Играть"); p.Wait(1.5f); p.Shot(name + "-level");
        }
        Bonuses(root, output);
        Losing(root, output);
    }

    /// <summary>Кадры, из которых tools/make-store-shots.mjs собирает картинки для магазинов.</summary>
    private static void Store(string root, string output, string name, int w, int h, int top, int bottom)
    {
        Player Open(Action<SaveData> change) { var x = new Player(root, output, w, h, top, bottom, Save(d => { d.coins = 1240; d.stars = 3; change(d); })); x.Wait(1); return x; }
        void Start(Player x) { x.Press("Играть"); x.Wait(.4f); x.Press("Играть"); x.Wait(3); }

        var p = Open(d => { d.level = 24; foreach (var t in Progress.Garden) d.built.Add(t.Id); });
        p.Shot(name + "-garden");
        p = Open(d => { d.level = 24; d.streak = 3; }); Start(p); p.Shot(name + "-level");
        var m = Match(p);
        int bomb = Enumerable.Range(0, Board.Size).First(k => m.Board.Tiles[k] != null && m.Board.Tiles[k].Special == Special.Bomb);
        p.Touch(Cell(p, bomb)); p.Wait(.2f); p.Shot(name + "-blast");
        p = Open(d => d.level = 20); Start(p); p.Shot(name + "-hard");
        p = Open(d => { }); p.App.BonusMenu(); p.Wait(.4f); p.Press("Колесо дня"); p.Wait(.6f); p.Shot(name + "-wheel");
        p = Open(d => { }); p.App.BonusMenu(); p.Wait(.4f); p.Press("Тренировка: Сундуки"); p.Wait(.6f); p.Shot(name + "-chests");
    }

    private static void Boosters(Player p)
    {
        int Count(Booster b) => p.App.Progress.Count(b);
        var game = Game(p); var m = Match(p);
        var tools = Player.Get<RectTransform>(game, "tools");
        Vector2 Tool(int i) { var t = (RectTransform)tools.GetChild(1 + i); return t.TransformPoint(t.rect.center); }
        int moves = m.Moves, hammers = Count(Booster.Hammer);
        p.WaitFor(() => !Busy(p), 5);
        p.Touch(Tool(0)); p.Wait(.2f); p.Shot("aim-hammer");
        int cell = Enumerable.Range(0, Board.Size).First(k => m.Board.ColorAt(k) >= 0);
        p.Touch(Cell(p, cell)); p.WaitFor(() => !Busy(p), 20);
        Check(Count(Booster.Hammer) == hammers - 1 && m.Moves == moves, "молоток потрачен неверно");
        p.Touch(Tool(1)); p.Touch(Cell(p, cell)); p.Wait(.12f); p.Shot("wind"); p.WaitFor(() => !Busy(p), 20);
        Check(Count(Booster.Wind) == 0, "вихрь не потрачен");
        p.Touch(Tool(1)); p.Wait(.4f); Check(p.Sees("Купить: вихрь"), "нет окна покупки"); p.Shot("buy"); p.Press("Купить"); Check(Count(Booster.Wind) == 1, "вихрь не куплен");
        p.Touch(Tool(2)); p.WaitFor(() => !Busy(p), 20); Check(Count(Booster.Shuffle) == 0 && View(p).Matches(), "мешалка сработала неверно");
    }

    private static void Bonuses(string root, string output)
    {
        var p = new Player(root, output, 1170, 2532, 141, 102);
        p.Wait(.5f);
        p.App.BonusMenu(); p.Wait(.4f); p.Press("Колесо дня"); p.Wait(.4f); p.Shot("bonus-wheel");
        p.Back(); Check(p.Sees("Колесо удачи"), "призовую игру закрыла кнопка «Назад»");
        p.Press("Крутить"); p.Wait(2); Check(p.WaitFor(() => p.Sees("Забрать"), 10), "колесо не остановилось"); p.Wait(.4f); p.Shot("bonus-wheel-won"); p.Press("Забрать");
        Check(p.App.AtHome && !p.App.Progress.DailyReady(DateTime.Now), "после колеса не вернулись в сад");

        p.App.BonusMenu(); p.Wait(.4f); p.Press("Тренировка: Сундуки"); p.Wait(.3f); p.Shot("bonus-chests");
        var bonus = Player.Get<BonusScreen>(p.App, "bonus");
        Vector2 Card(int i) { var t = (RectTransform)Player.Get<RectTransform>(bonus, "stage").GetChild(i); return t.TransformPoint(t.rect.center); }
        foreach (int i in new[] { 0, 4, 8 }) { p.Touch(Card(i)); p.Wait(.2f); }
        Check(p.WaitFor(() => p.Sees("Сыграть ещё"), 5), "сундуки не закончились"); p.Wait(.3f); p.Shot("bonus-chests-end"); p.Press("Закрыть");

        p.App.BonusMenu(); p.Wait(.4f); p.Press("Тренировка: Фруктопад"); p.Wait(3); p.Shot("bonus-rain");
        for (int i = 0; i < 60; i++) { p.Touch(new Vector2(200 + i * 137 % 780, 1000 + i * 91 % 500)); p.Wait(.15f); }
        Check(p.WaitFor(() => p.Sees("Сыграть ещё"), 20), "фруктопад не закончился"); p.Press("Закрыть");

        p.App.BonusMenu(); p.Wait(.4f); p.Press("Тренировка: Найди пару"); p.Wait(.3f);
        for (int i = 0; i < 12; i++) for (int j = i + 1; j < 12 && !p.Sees("Сыграть ещё"); j++) { p.Touch(Card(i)); p.Touch(Card(j)); if (i == 0 && j == 3) p.Shot("bonus-pairs"); p.Wait(.75f); }
        Check(p.WaitFor(() => p.Sees("Сыграть ещё"), 40), "пары не закончились"); p.Press("Закрыть");
        Check(p.App.AtHome, "после тренировок не вернулись в сад");
    }

    /// <summary>Приложение закрыли до приза: при новом запуске призовая игра открывается сама, приз выдаётся один раз.</summary>
    private static void Owed(string root, string output)
    {
        var p = new Player(root, output, 1170, 2532, 141, 102, Save(d => { d.level = 3; d.owed = (int)BonusGame.Wheel + 1; }));
        p.Wait(.6f); Check(p.Sees("Крутить"), "обещанная игра не открылась при запуске");
        p.Press("Крутить"); Check(p.WaitFor(() => p.Sees("Забрать"), 12), "колесо не остановилось"); p.Press("Забрать");
        Check(p.App.AtHome && p.App.Progress.Owed == null, "после приза игра всё ещё должна приз");
    }

    /// <summary>Проигрыш: окно, докупленные ходы, сдача.</summary>
    private static void Losing(string root, string output)
    {
        for (int seed = 0; seed < 12; seed++)
        {
            var p = new Player(root, output, 1170, 2532, 141, 102, Save(d => { d.level = 14; d.coins = 260; }));
            p.Wait(.3f); p.Press("Играть"); p.Wait(.4f); p.Press("Играть"); p.Wait(1);
            var m = Match(p);
            if (Finish(p, "lost", false)) continue;
            p.Shot("lost");
            p.Back(); Check(p.App.Popup.IsOpen, "«Назад» закрыла окно проигрыша");
            p.Press("+5 ходов за 100 монет"); p.WaitFor(() => !Busy(p), 5);
            Check(m.State == MatchState.Playing && m.Moves == 5 && p.App.Progress.Data.coins == 160, "ходы не докуплены");
            if (!Finish(p, "lost2", false)) { p.Press("Сдаться"); p.Wait(.4f); Check(p.Sees("Уровень 14") && p.App.Progress.Data.streak == 0, "после сдачи нет окна уровня"); }
            return;
        }
        Check(false, "ни одного проигрыша за 12 партий");
    }

    /// <summary>Подряд первые уровни с бонусами: так ходят настоящие игроки.</summary>
    private static void PlayMany(string root, string output)
    {
        var p = new Player(root, output, 1080, 2340, 90, 60);
        p.Wait(.3f); p.Press("Играть"); p.Wait(.4f);
        int wins = 0;
        for (int game = 0; game < 14 && wins < 5; game++)
        {
            p.Press("Играть"); p.Wait(1);
            if (!Finish(p, "many", false)) { p.Press("Сдаться"); p.Wait(.4f); continue; }
            wins++;
            if (p.Sees("Дальше")) { p.Press("Дальше"); p.Wait(.5f); continue; }
            p.Press("К бонусной игре"); p.Wait(.5f);
            if (p.Sees("Крутить")) p.Press("Крутить");
            else
            {
                var stage = Player.Get<RectTransform>(Player.Get<BonusScreen>(p.App, "bonus"), "stage");
                for (int i = 0; i < 3; i++) { var t = (RectTransform)stage.GetChild(i); p.Touch(t.TransformPoint(t.rect.center)); p.Wait(.1f); }
            }
            Check(p.WaitFor(() => p.Sees("Забрать") || p.Sees("Дальше"), 60), "бонус не закончился");
            p.Press(p.Sees("Забрать") ? "Забрать" : "Дальше"); p.Wait(.5f);
        }
        Console.WriteLine($"Подряд пройдено уровней: {wins}, сейчас уровень {p.App.Progress.Data.level}, звёзд {p.App.Progress.Data.stars}, монет {p.App.Progress.Data.coins}");
        Check(wins >= 3, "мало побед подряд");
        Check(UnityEngine.Debug.Log_.Count == 0, "были предупреждения: " + string.Join("; ", UnityEngine.Debug.Log_.Take(3)));
    }
}
