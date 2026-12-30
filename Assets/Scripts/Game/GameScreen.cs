using System;
using System.Collections;
using System.Collections.Generic;
using Match3.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Match3.Game
{
    /// <summary>Экран уровня: цели, ходы, поле и усилители.</summary>
    public sealed class GameScreen : MonoBehaviour
    {
        private sealed class GoalView { public RectTransform Root; public Image Icon, Check; public Text Left; public int Shown; }
        private sealed class ToolView { public PressButton Button; public Image Badge; public Text Count; public float Y; }

        private App app;
        private RectTransform root, back, header, tip, tools;
        private Text moves;
        private RectTransform movesBox;
        private readonly List<GoalView> goals = new List<GoalView>();
        private readonly ToolView[] toolViews = new ToolView[3];
        private BoardView view;
        private Match match;
        private int selected = -1;
        private Booster? aim;
        private bool busy, videoUsed;
        private Tween tipTimer, hintTimer, lowPulse;
        private static readonly string[] ToolArt = { "hammer", "wind", "shuffle" };

        public bool Playing { get; private set; }

        public static GameScreen Create(App app, RectTransform root)
        {
            var s = root.gameObject.AddComponent<GameScreen>();
            s.app = app; s.root = root;
            return s;
        }

        /* ---------- постройка ---------- */

        public void Open(List<Special> gifts)
        {
            int number = app.Progress.Data.level;
            match = new Match(app.Levels.Get(number), Rng.FromClock(), gifts);
            videoUsed = false; aim = null; selected = -1; Playing = true; busy = true;
            StopAllCoroutines();
            Layout();
            view.Appear();
            Tweens.Later(root, 650, () => { if (gifts.Count > 0) Sound.Play("star"); busy = false; ArmHint(); });
            Tip(match.Level.Tip != null ? App.LevelTip(match.Level) : Level.IsHard(number) ? Words.T("hard_tip") : "");
        }

        public void Close()
        {
            Playing = false;
            StopAllCoroutines();
            hintTimer?.Stop(); tipTimer?.Stop();
            Tweens.Speed = 1;
            Fx.Clear();
        }

        /// <summary>Собирает экран под текущий размер. Можно вызвать посреди уровня.</summary>
        public void Layout()
        {
            Ui.Clear(root);
            goals.Clear();
            var f = app.Frame;
            back = Ui.Node("back", root, 0, 0, f.Width, f.Height);
            var scene = App.Cover(f);
            if (f.Sides) Ui.Mirror(back, "game_bg", scene.x, scene.y, scene.width, scene.height);
            Ui.Picture(back, "game_bg", scene.x, scene.y, scene.width, scene.height);

            float y = f.Top + 12;
            header = Ui.Node("header", root, 0, y, f.Width, 86);
            Ui.Button(header, "round_close", 12, 20, 46, 46, () => { if (!busy) app.AskQuit(); });
            var panel = Ui.Panel(header, "goals", 72, 4, f.Width - 184, 78);
            BuildGoals(panel, f.Width - 184);
            movesBox = Ui.Panel(header, "moves", f.Width - 94, 4, 78, 78);
            Ui.Label(movesBox, Words.T("moves"), 13, app.Assets.bold, Color.white, 0, 9, 78, 17);
            moves = Ui.Outline(Ui.Label(movesBox, "", 34, app.Assets.black, Color.white, 0, 27, 78, 34), Ui.Hex(0x7a1408), 2.4f);

            float shelf = f.Height - f.Bottom - 106;
            tools = Ui.Node("tools", root, 0, shelf, f.Width, 106 + f.Bottom);
            float plank = Mathf.Max(810, f.Full);
            Ui.Panel(tools, "shelf", (f.Width - plank) / 2, 0, plank, 200);
            for (int i = 0; i < 3; i++) BuildTool(i, f.Width / 2 - 37 + (i - 1) * 94);

            float top = y + 86 + 14, bottom = shelf - 10 - 4;
            float width = Mathf.Min(f.Width - 36, (bottom - top - 62 - 16) * Board.Columns / Board.Rows);
            float height = width * Board.Rows / Board.Columns, start = top + Mathf.Max(0, (bottom - top - height - 62) / 2);
            tip = Ui.Node("tip", root, 18, start, f.Width - 36, 44);
            view = BoardView.Create(root);
            view.Pressed = OnPress; view.Swiped = OnSwipe; view.Released = OnRelease;
            view.Collected = OnCollected; view.Notice = s => Tip(s);
            view.MovesLeft = n => moves.text = n.ToString();
            view.MovesPoint = () => Fx.At(movesBox);
            view.Place((f.Width - width) / 2, start + 62, width);
            view.Build(match.Board);
            ShowMoves();
            ShowTools();
        }

        private void BuildGoals(RectTransform panel, float width)
        {
            int n = match.Goals.Count;
            float gap = n > 3 ? 8 : 14, item = Mathf.Min(56, (width - 18 - gap * (n - 1)) / n), x = (width - item * n - gap * (n - 1)) / 2, icon = item - 4;
            foreach (var g in match.Goals)
            {
                var v = new GoalView { Root = Ui.Node("goal", panel, x, 11, item, 56), Shown = g.Left };
                v.Icon = Ui.Picture(v.Root, GoalArt(g), 2, (52 - icon) / 2, icon, icon);
                v.Left = Ui.Outline(Ui.Label(v.Root, "", 18.5f, app.Assets.black, Color.white, item - 32, 34, 44, 22), Ui.Dark, 2.2f);
                v.Check = Ui.Picture(v.Root, "check", item - 23, 34, 28, 24);
                goals.Add(v);
                ShowGoal(goals.Count - 1, g.Left);
                x += item + gap;
            }
        }

        public static string GoalArt(Goal g)
        {
            switch (g.Kind)
            {
                case GoalKind.Color: return "p" + g.Color;
                case GoalKind.Crate: return "crate";
                case GoalKind.Moss: return "moss";
                case GoalKind.Ice: return "ice";
                case GoalKind.Pot: return "pot";
                default: return "bramble";
            }
        }

        private void ShowGoal(int i, int left)
        {
            goals[i].Shown = left;
            goals[i].Left.text = left > 0 ? left.ToString() : "";
            goals[i].Check.gameObject.SetActive(left <= 0);
        }

        private void BuildTool(int i, float x)
        {
            var kind = (Booster)i;
            var t = toolViews[i] = new ToolView { Y = 16 };
            t.Button = Ui.Button(tools, "tool", x, t.Y, 74, 70, () => OnTool(kind));
            Ui.Picture(t.Button.Content, ToolArt[i], 10, 5, 54, 54);
            var badge = Ui.Panel(t.Button.Content, "badge_green", 48, 46, 30, 30);
            t.Badge = badge.GetChild(0).GetComponent<Image>();
            t.Count = Ui.Label(badge, "", 15, app.Assets.extraBold, Color.white, 0, 0, 30, 30);
        }

        public void ShowTools()
        {
            for (int i = 0; i < 3; i++)
            {
                var kind = (Booster)i;
                int n = app.Progress.Count(kind);
                var t = toolViews[i];
                t.Count.text = (n > 0 ? n : Progress.Price(kind)).ToString();
                float w = Mathf.Max(30, Ui.Width(t.Count) + 18);
                var badge = (RectTransform)t.Badge.transform.parent;
                Ui.Place(badge, 80 - w, 46, w, 30);
                Ui.PlaceLabel(t.Count, 0, 0, w, 29);
                Ui.SetPanel(t.Badge, n > 0 ? "badge_green" : "badge_buy");
                bool on = aim == kind;
                Ui.SetPanel(t.Button.Back, on ? "tool_on" : "tool");
                Ui.Place(t.Button.Content, t.Button.Content.anchoredPosition.x - 37, t.Y - (on ? 6 : 0), 74, 70);
            }
        }

        private void ShowMoves()
        {
            moves.text = match.Moves.ToString();
            bool low = match.Moves <= 5 && match.State == MatchState.Playing;
            if (low && lowPulse == null)
            {
                var rt = moves.rectTransform;
                lowPulse = Tweens.Loop(moves, 1000, p => { float s = (1 + .13f * Mathf.Abs(Mathf.Sin(p * Mathf.PI))) / Ui.TextScale; rt.localScale = new Vector3(s, s, 1); });
            }
            else if (!low && lowPulse != null)
            {
                lowPulse.Stop(); lowPulse = null;
                moves.rectTransform.localScale = new Vector3(1 / Ui.TextScale, 1 / Ui.TextScale, 1);
            }
        }

        /// <summary>Подсказка Тиши над полем. keep: не прятать.</summary>
        private void Tip(string text, bool keep = false)
        {
            tipTimer?.Stop();
            Ui.Clear(tip);
            if (string.IsNullOrEmpty(text)) return;
            float room = tip.sizeDelta.x, limit = room - 46 - 32;
            var pill = Ui.Panel(tip, "pill", 0, 0, room, 44);
            var label = Ui.Label(pill, text, 16, app.Assets.bold, Ui.Ink, 0, 0, limit, 44);
            for (float size = 15.5f; size > 12 && Ui.Height(label) > 44; size -= .5f) label.fontSize = Mathf.RoundToInt(size * Ui.TextScale); // над полем место для двух строк
            float w = Mathf.Min(limit, Ui.Width(label) + 2), h = Mathf.Max(38, Ui.Height(label) + 12), x = (room - 46 - w - 32) / 2;
            Ui.Place(pill, x + 46, (44 - h) / 2, w + 32, h);
            Ui.PlaceLabel(label, 16, 0, w, h);
            Hog.Create(tip, HogMood.Hello, x, -7, 52);
            if (!keep) tipTimer = Tweens.Later(tip, 3500, () => Ui.Clear(tip));
        }

        /* ---------- ход ---------- */

        private bool CanAct => Playing && !busy && match.State == MatchState.Playing && !app.Popup.IsOpen;

        private void OnPress(int k)
        {
            if (!CanAct) { view.ForgetTouch(); return; }
            ArmHint();
            if (aim == null) return;
            view.ForgetTouch();
            var kind = aim.Value;
            SetAim(null);
            app.Progress.Add(kind, -1);
            app.Save();
            ShowTools();
            if (kind == Booster.Hammer) { view.HammerHit(k); StartCoroutine(Act(match.Hammer(k))); }
            else StartCoroutine(Act(match.Wind(k)));
        }

        private void OnSwipe(int k, int j)
        {
            if (!CanAct) return;
            if (!match.Board.Movable(k) || !match.Board.Movable(j)) { Sound.Play("bad"); Select(-1); return; }
            Select(-1);
            StartCoroutine(Act(match.Swap(k, j)));
        }

        private void OnRelease(int k)
        {
            if (!CanAct) return;
            if (selected >= 0 && Board.AreNear(selected, k)) { OnSwipe(selected, k); return; }
            if (!match.Board.Movable(k)) { Select(-1); return; }
            if (match.Board.Tiles[k].Special != Special.None) { Select(-1); StartCoroutine(Act(match.Tap(k))); return; }
            Select(selected == k ? -1 : k);
        }

        private void Select(int k)
        {
            view.Unmark(selected);
            selected = k;
            if (k >= 0) view.Mark(k, 0);
        }

        private IEnumerator Act(List<Step> steps)
        {
            busy = true;
            hintTimer?.Stop();
            selected = -1;
            if (match.State != MatchState.Won) ShowMoves(); else moves.text = match.Moves.ToString();
            yield return view.Play(steps);
            ShowMoves();
            if (match.State == MatchState.Won) { yield return Finale(); yield break; }
            if (match.State == MatchState.Lost) { yield return Lose(); yield break; }
            busy = false;
            ArmHint();
        }

        private void OnCollected(int goal, int left, Vector2 from)
        {
            var v = goals[goal];
            bool grew = left > v.Shown;
            if (grew || Tweens.Speed < .1f) { ShowGoal(goal, left); return; }
            Fx.Fly(GoalArt(match.Goals[goal]), from, Fx.At(v.Icon.rectTransform), view.CellSize * .8f, 480 + UnityEngine.Random.value * 160, () =>
            {
                if (v.Root == null) return;
                // значки долетают не по порядку: счётчик только убывает, а рост колючек показан сразу
                if (left < v.Shown || match.Goals[goal].Kind == GoalKind.Bramble) ShowGoal(goal, Mathf.Min(v.Shown, Mathf.Max(left, match.Goals[goal].Left)));
                Sound.Play("goal");
                Tweens.Run(v.Root, 150, p => { float s = 1.2f - .2f * p; v.Root.localScale = new Vector3(s, s, 1); });
            });
        }

        private void ArmHint()
        {
            hintTimer?.Stop();
            hintTimer = Tweens.Later(root, 5000, () =>
            {
                if (!CanAct || aim != null || selected >= 0) return;
                var m = match.BestMove();
                if (m == null) return;
                view.Mark(m.Value.A, 3); view.Mark(m.Value.B, 3);
            });
        }

        /* ---------- усилители ---------- */

        private void SetAim(Booster? kind)
        {
            aim = kind;
            ShowTools();
            Tip(kind == Booster.Hammer ? Words.T("aim_hammer") : kind == Booster.Wind ? Words.T("aim_wind") : "", kind != null);
        }

        private void OnTool(Booster kind)
        {
            if (!CanAct) return;
            if (aim == kind) { SetAim(null); return; }
            if (app.Progress.Count(kind) <= 0)
            {
                if (app.Progress.Data.coins < Progress.Price(kind)) { Tip(Words.T("coins_needed", Words.N("coins", Progress.Price(kind)), app.Progress.Data.coins)); return; }
                app.AskBuy(kind, ShowTools);
                return;
            }
            Select(-1);
            if (kind != Booster.Shuffle) { SetAim(kind); return; }
            SetAim(null);
            app.Progress.Add(kind, -1);
            app.Save();
            ShowTools();
            StartCoroutine(Act(match.Shuffle()));
        }

        /* ---------- конец уровня ---------- */

        private IEnumerator Finale()
        {
            int left = match.Moves;
            yield return Tweens.Wait(350);
            Fx.Text(view.PointAt(3.6f, 3.5f), Words.T("won"), 34, Color.white);
            Sound.Play("win");
            Fx.Confetti();
            yield return Tweens.Wait(900);
            Tip(Words.T("tap_to_skip"), true);
            view.Pressed = _ => Tweens.Speed = .15f;
            yield return view.Play(match.Celebrate());
            moves.text = "0";
            Tweens.Speed = 1;
            Tip("");
            Playing = false;
            Fx.Confetti();
            app.Won(left);
        }

        private IEnumerator Lose()
        {
            Fx.Text(view.PointAt(3.6f, 3.5f), Words.T("lost"), 32, Color.white);
            yield return Tweens.Wait(1100);
            Sound.Play("lose");
            // ролик за ходы: один раз за попытку, дальше только монеты
            app.AskExtraMoves(match.Goals, !videoUsed, video => { videoUsed |= video; StartCoroutine(Act(match.AddMoves(Progress.ExtraMoves))); });
        }

        /// <summary>Кнопка «Назад». true: экран её использовал.</summary>
        public bool Back()
        {
            if (!Playing) return false;
            if (aim != null) SetAim(null);
            else if (!busy) app.AskQuit();
            return true;
        }
    }
}
