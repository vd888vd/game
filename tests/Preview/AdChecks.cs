using System;
using System.Linq;
using Match3.Ads;
using Match3.Core;
using Match3.Game;
using UnityEngine;

/// <summary>Поддельная рекламная сеть на настоящем AdSlot: проверка сама решает, когда ролик загрузился, открылся, дал награду и закрылся.</summary>
internal sealed class FakeSlot : AdSlot
{
    public bool Online = true;
    public int Shown;
    public Action OnShow = () => { };
    private bool has;
    private Action<bool> waiting;
    public FakeSlot() : base("тест") { }
    protected override bool CanShow => has;
    protected override void Request(Action<bool> result) { waiting = result; }
    protected override void Present() { Shown++; has = false; OnShow(); }
    protected override void Destroy() { has = false; }
    public void Deliver() { var w = waiting; waiting = null; if (w == null) return; has = Online; w(Online); }
    public void Open() { Opened(); }
    public void Reward() { Earned(); }
    public void End(bool mayEarn) { Closed(mayEarn); }
}

internal sealed class FakeAds : MonoBehaviour, IAdService
{
    public readonly FakeSlot Full = new FakeSlot(), Video = new FakeSlot();
    public void Begin() { Full.Load(); Video.Load(); }
    public void Deliver() { Full.Deliver(); Video.Deliver(); }
    public bool Ready => Full.Ready;
    public void Show(Action closed) { Full.Show(_ => closed()); }
    public bool RewardReady => Video.Ready;
    public void ShowReward(Action<bool> closed) { Video.Show(closed); }
    public bool PrivacyOptionsRequired => false;
    public void ShowPrivacyOptions() { }
    private void Update() { Full.Tick(); Video.Tick(); }
}

/// <summary>Реклама при проигрыше: ролик за ходы один раз за попытку, полноэкранная только после «Сдаться» и редко.</summary>
internal static class AdChecks
{
    private static string Video => Words.T("moves_for_video", 5);
    private static string Coins => Words.T("moves_for_coins", 5, Words.N("coins", 100));
    private const string GiveUp = "give_up";

    public static void Run(string root, string output, Action<bool, string> check)
    {
        (Player, FakeAds) Open(int level, bool online = true)
        {
            var d = new SaveData { level = level, coins = 260, streak = 2 };
            var p = new Player(root, output, 1170, 2532, 141, 102, JsonUtility.ToJson(d));
            var ads = new GameObject("FakeAds").AddComponent<FakeAds>();
            p.App.GetType().GetField("ads", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(p.App, ads);
            ads.Full.Online = ads.Video.Online = online;
            ads.Begin(); ads.Deliver();
            p.Wait(.3f); p.Press("play"); p.Wait(.4f);
            return (p, ads);
        }
        Match Current(Player p) => Player.Get<Match>(Player.Get<GameScreen>(p.App, "game"), "match");
        bool Busy(Player p) => Player.Get<bool>(Player.Get<GameScreen>(p.App, "game"), "busy");
        // последний ход без победы: цели уровня за один ход не собрать
        void LastMove(Player p)
        {
            p.WaitFor(() => !Busy(p), 10);
            var m = Current(p);
            typeof(Match).GetProperty("Moves").SetValue(m, 1);
            var move = m.BestMove().Value;
            var view = Player.Get<BoardView>(Player.Get<GameScreen>(p.App, "game"), "view");
            p.Touch(Fx.Layer.TransformPoint(view.PointAt(move.A)), Fx.Layer.TransformPoint(view.PointAt(move.B)));
            check(p.WaitFor(() => p.Sees("lost") && p.App.Popup.IsOpen, 30), "нет окна «Ходы закончились»");
            p.Wait(.5f);
        }
        void Lose(Player p) { p.Press("play"); p.Wait(1); LastMove(p); }

        // досмотрел: ходы пришли, монеты целы, второй раз за попытку ролика нет
        var (a, ads1) = Open(24);
        a.App.Progress.Data.losses = 2;
        Lose(a);
        check(ads1.Full.Shown == 0, "реклама включилась сама");
        check(a.Sees(Video) && a.Sees(Coins) && a.Sees(GiveUp), "в окне проигрыша не все кнопки"); a.Shot("lost-video");
        a.Press(Video); check(ads1.Video.Shown == 1 && !a.App.Popup.IsOpen, "ролик не начался");
        ads1.Video.Open(); Time.realtimeSinceStartup += 40; a.Wait(.2f); // ролик шёл 40 секунд, игра стояла
        check(Current(a).State == MatchState.Lost, "ходы пришли до награды");
        ads1.Video.Reward(); ads1.Video.End(true); a.WaitFor(() => !Busy(a), 5);
        check(Current(a).State == MatchState.Playing && Current(a).Moves == 5 && a.App.Progress.Data.coins == 260, "за досмотренный ролик не пришли 5 ходов");
        check(a.App.Progress.Data.losses == 0, "ролик не обнулил счёт до полноэкранной рекламы");
        ads1.Deliver(); LastMove(a);
        check(ads1.RewardReady && !a.Sees(Video) && a.Sees(Coins), "ролик предложен второй раз за попытку");
        a.Press(Coins); a.WaitFor(() => !Busy(a), 5);
        check(Current(a).Moves == 5 && a.App.Progress.Data.coins == 160, "после ролика не купить ходы за монеты");
        LastMove(a); a.Press(GiveUp); a.Wait(.5f);
        check(ads1.Full.Shown == 0 && a.Sees(Words.T("level", 24)), "после первой сдачи показана реклама или нет окна уровня");
        Lose(a); check(a.Sees(Video), "в новой попытке ролик не предложен");

        // закрыл раньше: ходов нет, окно на месте, кнопка серая до загрузки нового ролика и снова работает
        var (b, ads2) = Open(5);
        Lose(b); b.Press(Video); ads2.Video.Open(); ads2.Video.End(true); b.Wait(1.4f);
        check(b.App.Popup.IsOpen && b.Sees(Video) && Current(b).State == MatchState.Lost, "после закрытого ролика нет окна или ходы пришли даром");
        b.Shot("lost-video-loading");
        try { b.Press(Video); } catch (Exception) { }
        check(ads2.Video.Shown == 1, "серая кнопка сработала");
        ads2.Deliver(); b.Wait(.5f); b.Press(Video); check(ads2.Video.Shown == 2, "кнопка не ожила после загрузки");
        ads2.Video.Open(); ads2.Video.End(true); b.Wait(.4f); ads2.Video.Reward(); b.WaitFor(() => !Busy(b), 5); // награда опоздала
        check(Current(b).Moves == 5, "опоздавшая награда потеряна");

        // сбой: ролик так и не открылся; окно возвращается само. Потом сдача: новый ролик не должен открыть старое окно
        var (c, ads3) = Open(5);
        Lose(c); c.Press(Video); c.Wait(5); check(!c.App.Popup.IsOpen, "окно вернулось слишком рано");
        c.Wait(2); check(c.App.Popup.IsOpen && c.Sees(GiveUp), "игра застряла на ролике, который не открылся");
        c.Press(GiveUp); c.Wait(.5f); ads3.Deliver(); c.Wait(.5f);
        check(c.Sees(Words.T("level_hard", 5)) && !c.Sees("lost"), "окно проигрыша вернулось после сдачи");

        // без интернета: кнопки с роликом нет, всё остальное работает
        var (e, ads4) = Open(24, false);
        for (int i = 0; i < 4; i++)
        {
            Lose(e); check(!e.Sees(Video) && e.Sees(Coins), "без интернета предложен ролик");
            e.Press(GiveUp); e.Wait(.5f); check(e.Sees(Words.T("level", 24)), "без интернета сдача не сработала");
        }
        check(ads4.Full.Shown == 0 && ads4.Video.Shown == 0, "без интернета показана реклама");

        // полноэкранная: на третий проигрыш, после паузы, не раньше 20-го уровня
        foreach (var (level, expected) in new[] { (24, "001001"), (20, "001"), (19, "0000") })
        {
            var (f, ads5) = Open(level);
            string shown = "";
            foreach (char _ in expected)
            {
                Lose(f); int before = ads5.Full.Shown;
                check(before == shown.Count(x => x == '1'), "полноэкранная реклама вне очереди");
                f.Press(GiveUp); f.Wait(.4f);
                if (f.Sees("attempt_over"))
                {
                    if (level == 24) f.Shot("lost-pause");
                    f.Back(); check(f.Sees("attempt_over") && ads5.Full.Shown == before, "паузу перед рекламой можно закрыть");
                    f.Wait(1.5f); ads5.Full.Open(); f.Wait(.3f); ads5.Full.End(false); f.Wait(.5f); ads5.Deliver();
                }
                shown += ads5.Full.Shown > before ? '1' : '0';
                check(f.Sees(Words.T("level", level)) || f.Sees(Words.T("level_hard", level)), "после сдачи нет окна уровня");
                check(f.App.Progress.Data.streak == 0, "серия не прервалась");
            }
            check(shown == expected, $"уровень {level}: полноэкранная реклама показана как {shown}, а нужно {expected}");
        }
        check(UnityEngine.Debug.Log_.Count == 0, "были предупреждения: " + string.Join("; ", UnityEngine.Debug.Log_.Take(3)));
    }
}
