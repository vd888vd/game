using System;
using System.Collections;
using System.Collections.Generic;
using Match3.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace Match3.Game
{
    /// <summary>Мини-игры: колесо удачи, сундуки, фруктопад, найди пару.</summary>
    public sealed class BonusScreen : MonoBehaviour
    {
        private App app;
        private RectTransform root, stage, end, words;
        private float width;
        private List<Prize> won;
        private Action finished;
        private bool open;

        public bool IsOpen => open;

        public static BonusScreen Create(App app, RectTransform root)
        {
            var s = root.gameObject.AddComponent<BonusScreen>();
            s.app = app; s.root = root;
            root.gameObject.SetActive(false);
            return s;
        }

        public static string Title(BonusGame g) => Words.T(g == BonusGame.Wheel ? "game.wheel" : g == BonusGame.Chests ? "game.chests" : g == BonusGame.Rain ? "game.rain" : "game.pairs");

        private static (string art, string text) Info(Prize p)
        {
            switch (p)
            {
                case Prize.Hammer: return ("hammer", Words.T("prize.hammer"));
                case Prize.Wind: return ("wind", Words.T("prize.wind"));
                case Prize.Shuffle: return ("shuffle", Words.T("prize.shuffle"));
                case Prize.Rocket: return ("sh", Words.T("prize.rocket"));
                case Prize.Bomb: return ("sb", Words.T("prize.bomb"));
                case Prize.Rainbow: return ("sr", Words.T("prize.rainbow"));
                case Prize.Coins: return ("coin", Words.N("coins", 50));
                default: return ("chest", Words.N("coins", 200));
            }
        }

        /// <summary>real: призы настоящие; иначе это тренировка.</summary>
        public void Open(BonusGame game, bool real, Action then)
        {
            StopAllCoroutines();
            open = true;
            won = null;
            finished = then;
            root.gameObject.SetActive(true);
            Ui.Clear(root);
            var f = app.Frame;
            width = Mathf.Min(f.Width - 28, 432);
            Ui.Fill(Ui.Solid(root, "back", Ui.Hex(0xe8432e), true).rectTransform, -2000, -2000, -2000, -2000);
            float s = Mathf.Max(f.Full / 520, f.Height / 740);
            Ui.Picture(root, "bonus_bg", (f.Width - 520 * s) / 2, (f.Height - 740 * s) / 2, 520 * s, 740 * s);

            float stageHeight = game == BonusGame.Wheel ? 330 : game == BonusGame.Chests ? 340 : game == BonusGame.Rain ? 440 : 386;
            float total = 44 + 12 + 40 + 14 + stageHeight + 14 + 190, y = f.Top + Mathf.Max(20, (f.Height - f.Top - f.Bottom - total) / 2);
            Ui.Outline(Ui.OneLine(Ui.Label(root, Title(game), 33.6f, app.Assets.black, Color.white, 14, y, f.Width - 28, 44)), Ui.HeadDark, 1.6f, 3);
            words = Ui.Node("words", root, 0, y + 56, f.Width, 40);
            stage = Ui.Node("stage", root, (f.Width - width) / 2, y + 110, width, stageHeight);
            end = Ui.Node("end", root, 0, y + 124 + stageHeight, f.Width, 190);
            if (!real) EndButton(Words.T("close"), 0, true, Close);
            StartCoroutine(Run(game, real));
        }

        private void Close()
        {
            StopAllCoroutines();
            open = false;
            root.gameObject.SetActive(false);
            Ui.Clear(root);
            Fx.Clear();
            var then = finished;
            finished = null;
            then?.Invoke();
        }

        /// <summary>«Назад» закрывает тренировку; настоящую игру с призом бросить нельзя.</summary>
        private Action back;
        public void Back() { back?.Invoke(); }

        private void EndButton(string text, float y, bool alt, Action click)
        {
            Ui.TextButton(end, text, alt, true, (app.Frame.Width - 240) / 2, y, 240, click);
            back = click;
        }

        private void Say(string text)
        {
            Ui.Clear(words);
            var pill = Ui.Panel(words, "pill", 0, 0, 100, 38);
            var t = Ui.OneLine(Ui.Label(pill, text, 16, app.Assets.bold, Ui.Ink, 0, 0, width - 32, 38));
            float w = Mathf.Min(width, Ui.Width(t) + 34);
            Ui.Place(pill, (app.Frame.Width - w) / 2, 0, w, 38);
            Ui.PlaceLabel(t, 0, 0, w, 37);
        }

        private IEnumerator Run(BonusGame game, bool real)
        {
            back = real ? null : (Action)Close;
            switch (game)
            {
                case BonusGame.Wheel: yield return Wheel(); break;
                case BonusGame.Chests: yield return Chests(); break;
                case BonusGame.Rain: yield return Rain(); break;
                default: yield return Pairs(); break;
            }
            Ui.Clear(end);
            ShowPrizes();
            if (won.Count > 0) { Sound.Play("win"); Fx.Confetti(); }
            if (real)
            {
                app.Progress.Settle(won);
                app.Save();
                EndButton(won.Count > 0 ? Words.T("claim") : Words.T("next"), 118, false, Close);
                yield break;
            }
            Say(Words.T("practice_note"));
            Ui.TextButton(end, Words.T("play_again"), false, true, app.Frame.Width / 2 - 166, 118, 160, () => { var then = finished; Open(game, false, then); });
            Ui.TextButton(end, Words.T("close"), true, true, app.Frame.Width / 2 + 6, 118, 160, Close);
        }

        private void ShowPrizes()
        {
            float w = Mathf.Max(150, won.Count * 96 + 24), f = app.Frame.Width;
            var box = Ui.Panel(end, "prize", (f - w) / 2, 0, w, 104);
            if (won.Count == 0) { Ui.Label(box, Words.T("no_prize"), 15, app.Assets.bold, Ui.Ink, 10, 0, w - 20, 104); return; }
            for (int i = 0; i < won.Count; i++)
            {
                var (art, text) = Info(won[i]);
                float x = (w - won.Count * 96) / 2 + i * 96;
                Ui.Picture(box, art, x + 16, 10, 64, 64);
                Ui.OneLine(Ui.Label(box, text, 13.5f, app.Assets.extraBold, Ui.Ink, x + 2, 76, 92, 20));
            }
        }

        private static List<Prize> Some(int n)
        {
            var list = new List<Prize>();
            for (int i = 0; i < n; i++) list.Add(Progress.CommonPrizes[Random.Range(0, Progress.CommonPrizes.Length)]);
            return list;
        }

        private static void Mix<T>(IList<T> list) { for (int i = list.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (list[i], list[j]) = (list[j], list[i]); } }

        /* ---------- колесо ---------- */

        private static readonly Prize[] Sectors = { Prize.Hammer, Prize.Rainbow, Prize.Coins, Prize.Wind, Prize.Rocket, Prize.Bomb, Prize.Chest, Prize.Shuffle };

        private IEnumerator Wheel()
        {
            Say(Words.T("wheel_note"));
            var disc = Ui.Panel(stage, "disc", (width - 300) / 2, 20, 300, 300);
            for (int i = 0; i < 8; i++)
            {
                float a = (i * 45 + 22.5f) * Mathf.Deg2Rad;
                var icon = Ui.Picture(disc, Info(Sectors[i]).art, 0, 0, 52, 52).rectTransform;
                icon.anchoredPosition = new Vector2(150 + Mathf.Sin(a) * 95, -150 + Mathf.Cos(a) * 95);
                icon.localRotation = Quaternion.Euler(0, 0, -(i * 45 + 22.5f));
            }
            Ui.Picture(stage, "pointer", width / 2 - 15, 4, 30, 28);
            bool go = false;
            // кнопка живёт в нижнем блоке; в тренировке она встаёт под «Закрыть»
            var spin = Ui.TextButton(end, Words.T("spin"), false, true, (app.Frame.Width - 240) / 2, back == null ? 0 : 68, 240, () => go = true);
            while (!go) yield return null;
            spin.gameObject.SetActive(false);
            back = null;
            Ui.Clear(end);
            int win = Random.Range(0, 8);
            float angle = 2160 - (win * 45 + 22.5f) + Random.Range(-15f, 15f);
            int ticks = 0;
            var turn = Tweens.Run(disc, 4000, p =>
            {
                float now = angle * p;
                disc.localRotation = Quaternion.Euler(0, 0, -now);
                if ((int)(now / 45) != ticks) { ticks = (int)(now / 45); Sound.Play("tick"); }
            }, Ease.OutLong);
            yield return Tweens.Until(turn);
            yield return Tweens.Wait(300);
            Fx.Burst(Fx.At(disc), Ui.Glow, 30, 380);
            won = new List<Prize> { Sectors[win] };
        }

        /* ---------- карточки ---------- */

        private PressButton Card(int i, float w, float h, Action click)
        {
            float x = (width - w * 3 - 20) / 2 + i % 3 * (w + 10), y = i / 3 * (h + 10);
            return Ui.Button(stage, "card", x, y, w, h, click);
        }

        private static void Turn(PressButton b, string art, bool open)
        {
            Ui.SetPanel(b.Back, open ? "card_open" : "card");
            for (int i = b.Content.childCount - 1; i > 0; i--) { var c = b.Content.GetChild(i).gameObject; c.transform.SetParent(null, false); Destroy(c); }
            if (art == null) return;
            var size = b.Content.sizeDelta;
            float s = Mathf.Min(size.x, size.y) * .78f;
            Ui.Picture(b.Content, art, (size.x - s) / 2, (size.y - s) / 2, s, s);
        }

        private IEnumerator Chests()
        {
            var loot = new List<Prize?>();
            foreach (var p in Progress.CommonPrizes) loot.Add(p);
            loot.Add(null); loot.Add(null);
            Mix(loot);
            Say(Words.T("chests_note"));
            var got = new List<Prize>();
            int left = 3;
            var cards = new PressButton[9];
            var opened = new bool[9];
            void Reveal(int i)
            {
                opened[i] = true;
                Turn(cards[i], loot[i] == null ? null : Info(loot[i].Value).art, true);
                if (loot[i] == null) Ui.Label(cards[i].Content, Words.T("empty"), 15, app.Assets.bold, Ui.Mute, 0, 0, 106, 106);
            }
            for (int i = 0; i < 9; i++)
            {
                int n = i;
                cards[i] = Card(i, 106, 106, () =>
                {
                    if (left == 0 || opened[n]) return;
                    left--;
                    Reveal(n);
                    if (loot[n] != null) { got.Add(loot[n].Value); Sound.Play("star"); Fx.Burst(Fx.At(cards[n].Content), Ui.Hex(0xffcf5c), 20, 260); } else Sound.Play("bad");
                    Say(left > 0 ? Words.T("tries_left", left) : Words.T("chests_rest"));
                });
                Turn(cards[i], "chest", false);
            }
            while (left > 0) yield return null;
            yield return Tweens.Wait(600);
            for (int i = 0; i < 9; i++) if (!opened[i]) { Reveal(i); cards[i].gameObject.AddComponent<CanvasGroup>().alpha = .45f; }
            yield return Tweens.Wait(500);
            won = got;
        }

        private IEnumerator Pairs()
        {
            var deck = new List<int> { 0, 1, 2, 3, 4, 5, 0, 1, 2, 3, 4, 5 };
            Mix(deck);
            int found = 0, first = -1;
            float left = 35, hide = 0;
            int a = -1, b = -1, shown = -1;
            var cards = new PressButton[12];
            var opened = new bool[12];
            for (int i = 0; i < 12; i++)
            {
                int n = i;
                cards[i] = Card(i, 106, 88, () =>
                {
                    if (hide > 0 || opened[n] || left <= 0) return;
                    opened[n] = true;
                    Turn(cards[n], "p" + deck[n], true);
                    Sound.Play("swap");
                    if (first < 0) { first = n; return; }
                    int j = first;
                    first = -1;
                    if (deck[n] == deck[j])
                    {
                        found++;
                        shown = -1;
                        Sound.Match(found);
                        foreach (int k in new[] { n, j }) Fx.Burst(Fx.At(cards[k].Content), Fx.Colors[deck[k]], 14, 220);
                    }
                    else { a = n; b = j; hide = .65f; }
                });
            }
            while (left > 0 && found < 6)
            {
                int now = Mathf.CeilToInt(left);
                if (now != shown) { shown = now; Say(Words.T("pairs_note", found, now)); }
                yield return null;
                left -= Time.deltaTime;
                if (hide <= 0) continue;
                hide -= Time.deltaTime;
                if (hide > 0) continue;
                foreach (int k in new[] { a, b }) { opened[k] = false; Turn(cards[k], null, false); }
            }
            left = 0;
            yield return Tweens.Wait(400);
            Say(Words.T("pairs_end", found));
            won = Some(found == 6 ? 3 : found == 5 ? 2 : found >= 3 ? 1 : 0);
        }

        /* ---------- фруктопад ---------- */

        private sealed class Falling { public RectTransform View; public bool Bomb; public int Color; public float X, Y, Speed; }

        /// <summary>Ловит касание в любом месте площадки, чтобы не промахиваться мимо быстрых фруктов.</summary>
        private sealed class Catcher : MonoBehaviour, IPointerDownHandler
        {
            public Action<Vector2> Touched;
            public void OnPointerDown(PointerEventData e)
            {
                var rt = (RectTransform)transform;
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, e.pressEventCamera, out var p)) Touched?.Invoke(new Vector2(p.x - rt.rect.xMin, rt.rect.yMax - p.y));
            }
        }

        private IEnumerator Rain()
        {
            const float Height = 440, Size = 60;
            var arena = Ui.Panel(stage, "arena", 0, 0, width, Height, true);
            var field = Ui.Node("field", arena, 4, 4, width - 8, Height - 8);
            field.gameObject.AddComponent<RectMask2D>();
            var things = new List<Falling>();
            int got = 0, shown = -1;
            float left = 15, next = 0;
            var touch = Ui.Fill(Ui.Solid(arena, "touch", Color.clear, true).rectTransform).gameObject.AddComponent<Catcher>();
            touch.Touched = p =>
            {
                Falling best = null;
                float near = 48;
                foreach (var t in things) { float d = Vector2.Distance(new Vector2(t.X + Size / 2, t.Y + Size / 2), p - new Vector2(4, 4)); if (d < near) { near = d; best = t; } }
                if (best == null) return;
                var at = Fx.At(best.View);
                things.Remove(best);
                Destroy(best.View.gameObject);
                if (best.Bomb) { got = Mathf.Max(0, got - 3); Fx.Ring(at, 90, Ui.Hex(0xff7a3d)); Fx.Text(at, "−3", 30, Ui.Hex(0xff9f9f)); Sound.Play("boom"); }
                else { got++; Fx.Burst(at, Fx.Colors[best.Color], 10); Fx.Text(at, "+1", 26, Ui.Glow); Sound.Match(got % 10); }
                shown = -1;
            };
            while (left > 0)
            {
                float dt = Mathf.Min(.05f, Time.deltaTime);
                left -= dt; next -= dt;
                int now = Mathf.CeilToInt(left);
                if (now != shown) { shown = now; Say(Words.T("rain_note", got, Mathf.Max(0, now))); }
                if (next <= 0)
                {
                    next = .28f + left * .015f;
                    var t = new Falling { Bomb = Random.value < .2f, Color = Random.Range(0, 5), X = Random.value * (width - 8 - Size), Y = -Size, Speed = 140 + Random.value * 90 + (15 - left) * 7 };
                    t.View = Ui.Picture(field, t.Bomb ? "sb" : "p" + t.Color, t.X, t.Y, Size, Size).rectTransform;
                    things.Add(t);
                }
                for (int i = things.Count - 1; i >= 0; i--)
                {
                    var t = things[i];
                    t.Y += t.Speed * dt;
                    Ui.Place(t.View, t.X, t.Y, Size, Size);
                    if (t.Y < Height) continue;
                    Destroy(t.View.gameObject);
                    things.RemoveAt(i);
                }
                yield return null;
            }
            foreach (var t in things) Destroy(t.View.gameObject);
            things.Clear();
            Say(Words.T("rain_end", got));
            won = Some(got >= 22 ? 3 : got >= 15 ? 2 : got >= 8 ? 1 : 0);
        }
    }
}
