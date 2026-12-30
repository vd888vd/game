using System;
using System.Collections;
using System.Collections.Generic;
using Match3.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Match3.Game
{
    /// <summary>Поле на экране. Показывает шаги, которые посчитали правила, и ловит касания.</summary>
    public sealed class BoardView : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        /// <summary>Сторона клетки в своих единицах; под экран поле подгоняется масштабом.</summary>
        public const float Cell = 44;
        private const float FallTick = 62;

        private sealed class TileView
        {
            public int Color;
            public Special Special;
            public RectTransform Root, Body;
            public Image Picture, Glow;
            public Tween Pulse, Mark;
        }

        public Action<int> Pressed;
        public Action<int, int> Swiped;
        /// <summary>Клетку отпустили, не потянув.</summary>
        public Action<int> Released;
        /// <summary>Цель номер i засчитана: осталось left; откуда лететь значку.</summary>
        public Action<int, int, Vector2> Collected;
        public Action<string> Notice;
        public Action<int> MovesLeft;
        /// <summary>Куда смотрит луч салюта: счётчик ходов.</summary>
        public Func<Vector2> MovesPoint;

        private Board board;
        private RectTransform root, cellLayer, mossLayer, tileLayer, coverLayer;
        private readonly Dictionary<int, TileView> tiles = new Dictionary<int, TileView>();
        private readonly int[] tileAt = new int[Board.Size];
        private readonly Image[] moss = new Image[Board.Size], covers = new Image[Board.Size];
        private Vector2 basePosition;
        private int downCell = -1;
        private Vector2 downPoint;

        public static BoardView Create(Transform parent)
        {
            var rt = Ui.Node("board", parent, 0, 0, Cell * Board.Columns, Cell * Board.Rows);
            var view = rt.gameObject.AddComponent<BoardView>();
            var touch = rt.gameObject.AddComponent<Image>();
            touch.color = Color.clear;
            view.root = rt;
            view.cellLayer = Layer("cells", rt);
            view.mossLayer = Layer("moss", rt);
            view.tileLayer = Layer("tiles", rt);
            view.coverLayer = Layer("covers", rt);
            return view;
        }

        private static RectTransform Layer(string name, Transform parent) => Ui.Fill(Ui.Node(name, parent));

        public void Place(float x, float y, float width)
        {
            float s = width / (Cell * Board.Columns);
            root.localScale = new Vector3(s, s, 1);
            root.anchoredPosition = basePosition = new Vector2(x + width / 2, -(y + width * Board.Rows / Board.Columns / 2));
        }

        /* ---------- постройка ---------- */

        public void Build(Board source)
        {
            board = source;
            foreach (var layer in new[] { cellLayer, mossLayer, tileLayer, coverLayer }) Ui.Clear(layer);
            tiles.Clear();
            downCell = -1;
            BuildFrame();
            for (int k = 0; k < Board.Size; k++)
            {
                tileAt[k] = -1;
                if (board.Hole[k]) continue;
                float x = Board.Column(k) * Cell, y = Board.Row(k) * Cell;
                moss[k] = Ui.Picture(mossLayer, "moss", x, y, Cell, Cell);
                covers[k] = Ui.Picture(coverLayer, "crate", x, y, Cell, Cell);
                ShowMoss(k, board.Moss[k]);
                if (board.Block[k] > 0) ShowObstacle(k, board.Kind[k], board.Block[k]);
                else ShowIce(k, board.Ice[k]);
                var t = board.Tiles[k];
                if (t != null) Put(NewTile(t.Id, t.Color, t.Special), k, t.Id);
            }
        }

        /// <summary>Рамка вокруг поля любой формы: слои одного и того же контура, каждый чуть меньше предыдущего.</summary>
        private void BuildFrame()
        {
            FrameLayer(24, 13, 21, Ui.Hex(0x000000, .22f), 8);
            FrameLayer(24, 13, 7, Ui.Hex(0x3b1905));
            FrameLayer(24, 13, 0, Ui.Dark);
            FrameLayer(21, 10, 0, Ui.Hex(0xe8902a));
            FrameLayer(20, 9, 0, Ui.Hex(0xffcf57), 0, -4);
            FrameLayer(14, 4, 0, Ui.Hex(0x8a4310));
            FrameLayer(9, .6f, 0, Ui.Hex(0xe9c684));
            for (int k = 0; k < Board.Size; k++)
                if (!board.Hole[k]) Ui.Picture(cellLayer, (Board.Row(k) + Board.Column(k)) % 2 == 0 ? "cell" : "cell_odd", Board.Column(k) * Cell + 1, Board.Row(k) * Cell + 1, Cell - 2, Cell - 2);
        }

        private void FrameLayer(float radius, float grow, float down, Color color, float shrink = 0, float bottom = 0)
        {
            for (int k = 0; k < Board.Size; k++)
            {
                if (board.Hole[k]) continue;
                float g = grow - shrink;
                var image = Ui.Picture(cellLayer, "corner" + Corners(k), Board.Column(k) * Cell - g, Board.Row(k) * Cell - g + down, Cell + g * 2, Cell + g * 2 + bottom);
                image.pixelsPerUnitMultiplier = 24 / radius;
                image.color = color;
            }
        }

        private int Corners(int k)
        {
            bool Solid(int dr, int dc) { int r = Board.Row(k) + dr, c = Board.Column(k) + dc; return Board.Inside(r, c) && !board.Hole[Board.Cell(r, c)]; }
            int mask = 0;
            if (!Solid(-1, 0) && !Solid(0, -1)) mask |= 1;
            if (!Solid(-1, 0) && !Solid(0, 1)) mask |= 2;
            if (!Solid(1, 0) && !Solid(0, 1)) mask |= 4;
            if (!Solid(1, 0) && !Solid(0, -1)) mask |= 8;
            return mask;
        }

        private static string SpecialArt(Special s) => s == Special.RocketRow ? "sh" : s == Special.RocketColumn ? "sv" : s == Special.Bomb ? "sb" : s == Special.Rainbow ? "sr" : "sp";
        public static string PieceArt(int color, Special s) => s == Special.None ? "p" + color : SpecialArt(s);

        private TileView NewTile(int id, int color, Special special)
        {
            var v = new TileView { Root = Ui.Node("tile", tileLayer, 0, 0, Cell, Cell) };
            v.Body = Ui.Node("body", v.Root, 0, 0, Cell, Cell);
            v.Glow = Ui.Picture(v.Body, "tile_shadow", 0, 0, 10, 10);
            v.Picture = Ui.Picture(v.Body, "p0", Cell * .05f, Cell * .05f, Cell * .9f, Cell * .9f);
            tiles[id] = v;
            Paint(v, color, special);
            return v;
        }

        private static void Paint(TileView v, int color, Special special)
        {
            v.Color = color; v.Special = special;
            Ui.SetPicture(v.Picture, PieceArt(color, special));
            bool glow = special != Special.None;
            Ui.SetPicture(v.Glow, glow ? "glow" : "tile_shadow");
            if (glow) Ui.Place(v.Glow.rectTransform, -Cell * .06f, -Cell * .06f, Cell * 1.12f, Cell * 1.12f);
            else Ui.Place(v.Glow.rectTransform, Cell * .14f, Cell * .79f, Cell * .72f, Cell * .2f);
            v.Pulse?.Stop();
            v.Pulse = null;
            v.Picture.rectTransform.localScale = Vector3.one;
            if (glow) v.Pulse = Tweens.Loop(v.Picture, 1600, p => { float s = 1 + .07f * Mathf.Sin(p * Mathf.PI * 2); v.Picture.rectTransform.localScale = new Vector3(s, s, 1); });
        }

        private static Vector2 Spot(float row, float column) => new Vector2((column + .5f) * Cell, -(row + .5f) * Cell);
        private static Vector2 Spot(int k) => Spot(Board.Row(k), Board.Column(k));

        private void Put(TileView v, int k, int id) { v.Root.anchoredPosition = Spot(k); tileAt[k] = id; }

        private void ShowMoss(int k, int layers)
        {
            moss[k].gameObject.SetActive(layers > 0);
            if (layers > 0) Ui.SetPicture(moss[k], layers > 1 ? "moss2" : "moss");
        }

        private void ShowIce(int k, bool ice) { Ui.SetPicture(covers[k], "ice"); covers[k].gameObject.SetActive(ice); }

        private void ShowObstacle(int k, Obstacle kind, int left)
        {
            covers[k].gameObject.SetActive(left > 0);
            if (left > 0) Ui.SetPicture(covers[k], kind == Obstacle.Pot ? "pot" + left : kind == Obstacle.Bramble ? "bramble" : left > 1 ? "crate2" : "crate");
        }

        /// <summary>Фишки высыпаются на поле волной из угла.</summary>
        public void Appear()
        {
            for (int k = 0; k < Board.Size; k++)
            {
                if (tileAt[k] < 0) continue;
                var body = tiles[tileAt[k]].Body;
                body.localScale = Vector3.zero;
                Tweens.Run(body, 320, p => Scale(body, p), Ease.Back, (Board.Row(k) + Board.Column(k)) * 22);
            }
        }

        private static void Scale(RectTransform rt, float s) { rt.localScale = new Vector3(s, s, 1); }

        /* ---------- точки на экране ---------- */

        public Vector2 PointAt(float row, float column) => Fx.Layer.InverseTransformPoint(root.TransformPoint(new Vector3(root.rect.xMin + (column + .5f) * Cell, root.rect.yMax - (row + .5f) * Cell, 0)));
        public Vector2 PointAt(int k) => PointAt(Board.Row(k), Board.Column(k));
        /// <summary>Сторона клетки на экране.</summary>
        public float CellSize => Cell * root.localScale.x;

        /* ---------- касания ---------- */

        private int CellUnder(Vector2 screen, Camera cam)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, cam, out var p)) return -1;
            int c = Mathf.FloorToInt((p.x - root.rect.xMin) / Cell), r = Mathf.FloorToInt((root.rect.yMax - p.y) / Cell);
            return Board.Inside(r, c) && !board.Hole[Board.Cell(r, c)] ? Board.Cell(r, c) : -1;
        }

        public void OnPointerDown(PointerEventData e)
        {
            int k = CellUnder(e.position, e.pressEventCamera);
            if (k < 0) return;
            downCell = k; downPoint = e.position;
            Pressed?.Invoke(k);
        }

        /// <summary>Отменяет начатое касание: его уже использовал усилитель.</summary>
        public void ForgetTouch() { downCell = -1; }

        public void OnDrag(PointerEventData e)
        {
            if (downCell < 0) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, downPoint, e.pressEventCamera, out var a);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, e.position, e.pressEventCamera, out var b);
            var d = b - a;
            if (Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.y)) < Cell * .35f) return;
            int k = downCell, r = Board.Row(k), c = Board.Column(k);
            downCell = -1;
            if (Mathf.Abs(d.x) > Mathf.Abs(d.y)) c += d.x > 0 ? 1 : -1; else r += d.y > 0 ? -1 : 1;
            if (Board.Inside(r, c)) Swiped?.Invoke(k, Board.Cell(r, c));
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (downCell < 0) return;
            int k = downCell;
            downCell = -1;
            Released?.Invoke(k);
        }

        /// <summary>Фишка подпрыгивает: выбрана (times = 0, бесконечно) или подсказка.</summary>
        public void Mark(int k, int times)
        {
            if (k < 0 || tileAt[k] < 0) return;
            var v = tiles[tileAt[k]];
            Unmark(k);
            int n = 0;
            float last = 0;
            v.Mark = Tweens.Loop(v.Body, 900, p =>
            {
                if (p < last) n++;
                last = p;
                if (times > 0 && n >= times) { v.Mark.Stop(); Scale(v.Body, 1); return; }
                Scale(v.Body, 1 + .13f * Mathf.Sin(p * Mathf.PI));
            });
        }

        public void Unmark(int k)
        {
            if (k < 0 || tileAt[k] < 0) return;
            var v = tiles[tileAt[k]];
            if (v.Mark == null) return;
            v.Mark.Stop(); v.Mark = null;
            Scale(v.Body, 1);
        }

        /* ---------- показ шагов ---------- */

        public IEnumerator Play(List<Step> steps)
        {
            for (int k = 0; k < Board.Size; k++) Unmark(k);
            for (int i = 0; i < steps.Count; i++)
            {
                var next = i + 1 < steps.Count ? steps[i + 1] : null;
                switch (steps[i])
                {
                    case SwapStep s: yield return Swap(s); break;
                    case ComboStep s: Combo(s); break;
                    case BlastStep s: yield return Blast(s, next is FallStep); break;
                    case FlightStep s: yield return Fly(s); break;
                    case SpecialStep s: yield return MakeSpecials(s); break;
                    case FallStep s: yield return Fall(s); break;
                    case SpreadStep s: yield return Spread(s); break;
                    case ShuffleStep s: yield return Shuffle(s); break;
                    case BonusMoveStep s: yield return BonusMove(s, !(next is BonusMoveStep)); break;
                }
            }
            if (!Matches())
            {
                Debug.LogWarning("Экран разошёлся с правилами, поле перерисовано");
                Build(board);
            }
        }

        /// <summary>Сверяет картинку с правилами: после показа шагов они обязаны совпасть.</summary>
        public bool Matches()
        {
            for (int k = 0; k < Board.Size; k++)
            {
                if (board.Hole[k]) continue;
                var t = board.Tiles[k];
                if ((t == null ? -1 : t.Id) != tileAt[k]) return false;
                if (t != null && (tiles[t.Id].Color != t.Color || tiles[t.Id].Special != t.Special)) return false;
                if (covers[k].gameObject.activeSelf != (board.Block[k] > 0 || board.Ice[k]) || moss[k].gameObject.activeSelf != board.Moss[k] > 0) return false;
            }
            return true;
        }

        private IEnumerator Swap(SwapStep s)
        {
            int a = tileAt[s.A], b = tileAt[s.B];
            if (s.Back) Sound.Play("bad"); else Sound.Play("swap");
            Slide(tiles[a], s.A, s.B);
            Slide(tiles[b], s.B, s.A);
            tileAt[s.A] = b; tileAt[s.B] = a;
            yield return Tweens.Wait(165);
        }

        private static void Slide(TileView v, int from, int to)
        {
            Vector2 a = Spot(from), b = Spot(to);
            Tweens.Run(v.Root, 160, p => v.Root.anchoredPosition = Vector2.Lerp(a, b, p), Ease.Out);
        }

        private static readonly string[] Praise = { "praise1", "praise2", "praise3", "praise4" };

        private void Combo(ComboStep s)
        {
            Sound.Match(s.Combo);
            if (s.Combo > 1) Fx.Text(PointAt(3.2f, 3.5f), Words.T(Praise[Mathf.Min(s.Combo - 2, 3)]), 38, Color.white);
        }

        private IEnumerator Blast(BlastStep s, bool thenFall)
        {
            foreach (var e in s.Effects) { var fx = e; At(e.Delay, () => Show(fx)); }
            foreach (var h in s.Hits)
            {
                var hit = h;
                if (h.Kind == HitKind.Tile) tileAt[h.Cell] = -1;
                At(h.Delay, () => Break(hit, s.Hits.Count));
            }
            yield return Tweens.Wait(s.Length + 60);
            if (thenFall) yield return Tweens.Wait(90);
        }

        private void At(float ms, Action action) { if (ms <= 0) action(); else Tweens.Later(root, ms, action); }

        private void Break(Hit h, int total)
        {
            var at = PointAt(h.Cell);
            if (h.Goal >= 0) Collected?.Invoke(h.Goal, h.GoalLeft, at);
            switch (h.Kind)
            {
                case HitKind.Tile:
                    Fx.Burst(at, h.Special != Special.None ? Ui.Glow : Fx.Colors[h.Color], total > 20 ? 4 : 7);
                    Remove(h.TileId, 170);
                    break;
                case HitKind.Moss:
                    ShowMoss(h.Cell, h.Left);
                    Fx.Burst(at, Ui.Hex(0x86c94f), 6);
                    break;
                case HitKind.Ice:
                    ShowIce(h.Cell, false);
                    Fx.Burst(at, Ui.Hex(0xdff8ff), 10);
                    Sound.Play("crack");
                    break;
                case HitKind.Obstacle:
                    ShowObstacle(h.Cell, h.Obstacle, h.Left);
                    Fx.Burst(at, Ui.Hex(h.Obstacle == Obstacle.Pot ? 0xff6fa8 : h.Obstacle == Obstacle.Bramble ? 0x6cc43a : 0xd99a55), 9);
                    Sound.Play("crack");
                    if (h.Left > 0) { var rt = covers[h.Cell].rectTransform; Tweens.Run(rt, 180, p => rt.localRotation = Quaternion.Euler(0, 0, 7 * Mathf.Sin(p * Mathf.PI * 2))); }
                    break;
            }
        }

        private void Remove(int id, float ms)
        {
            if (!tiles.TryGetValue(id, out var v)) return;
            tiles.Remove(id);
            v.Pulse?.Stop(); v.Mark?.Stop();
            v.Root.SetAsLastSibling();
            Tweens.Run(v.Body, ms, p => Scale(v.Body, 1.15f * (1 - p)), null, 0, () => Destroy(v.Root.gameObject));
        }

        private void Show(Effect e)
        {
            int r = Board.Row(e.Cell), c = Board.Column(e.Cell);
            var at = PointAt(e.Cell);
            float size = CellSize;
            switch (e.Kind)
            {
                case EffectKind.RocketRow:
                    Fx.Dart("sh", at, Vector2.right, size); Fx.Dart("sh", at, Vector2.left, size);
                    Fx.Beam(PointAt(r, -.5f), PointAt(r, Board.Columns - .5f), Ui.Hex(0xff9a3d), size * .8f);
                    Sound.Play("rocket");
                    break;
                case EffectKind.RocketColumn:
                    Fx.Dart("sv", at, Vector2.up, size); Fx.Dart("sv", at, Vector2.down, size);
                    Fx.Beam(PointAt(-.5f, c), PointAt(Board.Rows - .5f, c), Ui.Hex(0xff9a3d), size * .8f);
                    Sound.Play("rocket");
                    break;
                case EffectKind.Bomb:
                    int d = Mathf.Max(2, e.Size);
                    Fx.Ring(at, size * (d + 1), Ui.Hex(0xffb03a)); Fx.Ring(at, size * d, Color.white);
                    Fx.Burst(at, Ui.Hex(0xff8a2b), 12 + d * 6, 170 * d);
                    Shake(); Sound.Play("boom");
                    break;
                case EffectKind.Dragonfly:
                    Fx.Ring(at, size * 1.2f, Ui.Hex(0xa8f3ff));
                    break;
                case EffectKind.Bolts:
                    foreach (int k in e.Targets) Fx.Beam(at, PointAt(k), e.Color >= 0 ? Fx.Colors[e.Color] : Color.white, 10);
                    Sound.Play("star");
                    break;
                case EffectKind.RainbowPair:
                    Fx.Ring(at, size * 9, Ui.Hex(0xffe94d)); Fx.Ring(at, size * 6, Ui.Hex(0x45b2ff));
                    Shake(); Sound.Play("boom");
                    break;
            }
        }

        public void Shake()
        {
            if (Tweens.Speed < .1f) return;
            Tweens.Run(root, 320, p => root.anchoredPosition = basePosition + new Vector2(Mathf.Sin(p * 25) * 5, Mathf.Cos(p * 31) * 3) * (1 - p), null, 0, () => root.anchoredPosition = basePosition);
        }

        public void HammerHit(int k) { Fx.Ring(PointAt(k), CellSize * 1.4f, Ui.Glow); Sound.Play("boom"); Shake(); }

        private IEnumerator Fly(FlightStep s)
        {
            for (int i = 0; i < s.Flights.Count; i++)
            {
                var f = s.Flights[i];
                Tweens.Later(root, i * 40, () => Sound.Play("fly"));
                Fx.Fly("sp", PointAt(f.From), PointAt(f.To), CellSize, 520, () => Fx.Burst(PointAt(f.To), Ui.Hex(0xa8f3ff), 10), i * 40);
            }
            yield return Tweens.Wait(530 + (s.Flights.Count - 1) * 40);
        }

        private IEnumerator MakeSpecials(SpecialStep s)
        {
            bool born = false;
            foreach (var i in s.Items)
            {
                if (i.Born) { born = true; Put(NewTile(i.TileId, -1, i.Special), i.Cell, i.TileId); Fx.Ring(PointAt(i.Cell), CellSize, Ui.Glow); }
                else Paint(tiles[i.TileId], -1, i.Special);
                Pop(tiles[i.TileId]);
            }
            yield return Tweens.Wait(born ? 200 : 480);
        }

        private static void Pop(TileView v)
        {
            Tweens.Run(v.Body, 320, p => { Scale(v.Body, .2f + .8f * p); v.Body.localRotation = Quaternion.Euler(0, 0, 90 * (1 - Mathf.Clamp01(p))); }, Ease.Back);
        }

        private IEnumerator Fall(FallStep s)
        {
            foreach (var f in s.Falls)
            {
                var v = f.Born ? NewTile(f.TileId, f.Color, Special.None) : tiles[f.TileId];
                var points = f.Points;
                if (!f.Born) { int from = Board.Cell(points[0].Row, points[0].Column); if (tileAt[from] == f.TileId) tileAt[from] = -1; }
            }
            foreach (var f in s.Falls)
            {
                var v = tiles[f.TileId];
                var points = f.Points;
                var end = points[points.Count - 1];
                tileAt[Board.Cell(end.Row, end.Column)] = f.TileId;
                v.Root.anchoredPosition = Spot(points[0].Row, points[0].Column);
                bool born = f.Born;
                if (born) Fade(v, 0);
                Tweens.Run(v.Root, end.Tick * FallTick, p =>
                {
                    float tick = p * end.Tick;
                    if (born) { float seen = Mathf.Clamp01(tick - points[0].Tick); Fade(v, seen); born = seen < 1; } // проступает, пока входит на поле
                    int i = 1;
                    while (i < points.Count - 1 && points[i].Tick < tick) i++;
                    var a = points[i - 1]; var b = points[i];
                    float part = b.Tick == a.Tick ? 1 : Mathf.Clamp01((tick - a.Tick) / (b.Tick - a.Tick));
                    v.Root.anchoredPosition = Vector2.Lerp(Spot(a.Row, a.Column), Spot(b.Row, b.Column), part);
                }, null, 0, () => Land(v));
            }
            yield return Tweens.Wait(s.Ticks * FallTick + 50);
        }

        private static void Fade(TileView v, float alpha) { v.Picture.color = v.Glow.color = new Color(1, 1, 1, alpha); }

        private static void Land(TileView v)
        {
            Tweens.Run(v.Body, 190, p =>
            {
                float k = Mathf.Sin(p * Mathf.PI * 1.5f) * (1 - p);
                v.Body.localScale = new Vector3(1 + .14f * k, 1 - .18f * k, 1);
            }, null, 0, () => v.Body.localScale = Vector3.one);
        }

        private IEnumerator Spread(SpreadStep s)
        {
            tileAt[s.Cell] = -1;
            Remove(s.TileId, 170);
            ShowObstacle(s.Cell, Obstacle.Bramble, 1);
            var rt = covers[s.Cell].rectTransform;
            Tweens.Run(rt, 350, p => { Scale(rt, p); rt.localRotation = Quaternion.Euler(0, 0, 60 * (1 - Mathf.Clamp01(p))); }, Ease.Back);
            Sound.Play("bad");
            Collected?.Invoke(s.Goal, s.GoalLeft, PointAt(s.Cell));
            Notice?.Invoke(Words.T("brambles_grow"));
            yield return Tweens.Wait(300);
        }

        private IEnumerator Shuffle(ShuffleStep s)
        {
            if (s.NoMoves) { Notice?.Invoke(Words.T("no_moves")); yield return Tweens.Wait(400); }
            foreach (var t in s.Tiles)
            {
                var v = tiles[t.TileId];
                Paint(v, t.Color, t.Special);
                Tweens.Run(v.Body, 260, p => Scale(v.Body, .5f + .5f * p), Ease.Back);
            }
            Sound.Play("star");
            yield return Tweens.Wait(250);
        }

        private IEnumerator BonusMove(BonusMoveStep s, bool last)
        {
            Fx.Beam(MovesPoint(), PointAt(s.Cell), Ui.Glow, 10);
            MovesLeft?.Invoke(s.MovesLeft);
            Paint(tiles[s.TileId], -1, s.Special);
            Pop(tiles[s.TileId]);
            Sound.Play("tick");
            yield return Tweens.Wait(last ? 340 : 90);
        }
    }
}
