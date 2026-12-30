using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Match3.Game
{
    public sealed class SheetButton
    {
        public string Text;
        public Action Click;
        public bool Alt, Off;
        /// <summary>Эту кнопку «нажимает» системная «Назад». Только для безопасного выхода: ничего не тратит и не сбрасывает.</summary>
        public bool Back;

        public SheetButton(string text, Action click = null, bool alt = false, bool off = false, bool back = false) { Text = text; Click = click; Alt = alt; Off = off; Back = back; }
    }

    /// <summary>Содержимое окна: элементы ложатся сверху вниз.</summary>
    public sealed class Sheet
    {
        public const float Side = 22, Width = 310;
        public readonly RectTransform Root;
        public float Y = 84;
        private readonly GameAssets assets = Ui.Assets;

        public Sheet(RectTransform root) { Root = root; }

        public void Text(string text) { Add(text, 16, assets.medium, Ui.Mute, 12); }
        public void Caption(string text) { Y += 2; Add(text, 15, assets.bold, Ui.Ink, 8); }

        private void Add(string text, float size, Font font, Color color, float gap)
        {
            var t = Ui.Label(Root, text, size, font, color, Side, Y, Width, 20, TextAnchor.UpperCenter);
            float h = Ui.Height(t);
            Ui.PlaceLabel(t, Side, Y, Width, h);
            Y += h + gap;
        }

        public void Hog(HogMood mood) { Game.Hog.Create(Root, mood, Side + (Width - 132) / 2, Y - 8, 132); Y += 145; }

        /// <summary>Ряд значков с подписями.</summary>
        public void Icons(params (string art, string text)[] items)
        {
            float w = 74, gap = items.Length > 3 ? (Width - w * items.Length) / Mathf.Max(1, items.Length - 1) : 12;
            gap = Mathf.Min(gap, 12);
            float x = Side + (Width - w * items.Length - gap * (items.Length - 1)) / 2;
            bool captions = false;
            foreach (var i in items)
            {
                Ui.Picture(Root, i.art, x + 3, Y, 68, 68);
                if (!string.IsNullOrEmpty(i.text)) { captions = true; Ui.OneLine(Ui.Label(Root, i.text, 21, assets.black, Ui.Ink, x - 6, Y + 69, w + 12, 26)); }
                x += w + gap;
            }
            Y += (captions ? 97 : 68) + 12;
        }

        /// <summary>Строка со значком слева.</summary>
        public void Item(string art, string text)
        {
            var t = Ui.Label(Root, text, 15, assets.medium, Ui.Ink, Side + 46, Y, Width - 46, 20, TextAnchor.MiddleLeft);
            float h = Mathf.Max(36, Ui.Height(t));
            Ui.PlaceLabel(t, Side + 46, Y, Width - 46, h);
            Ui.Picture(Root, art, Side, Y + (h - 36) / 2, 36, 36);
            Y += h + 8;
        }

        /// <summary>Строка с делом и ценой в звёздах.</summary>
        public void Task(string text, int stars, bool enabled, Action click)
        {
            var line = Ui.Solid(Root, "line", Ui.Hex(0xf6dfb0));
            Ui.Place(line.rectTransform, Side, Y, Width, 2);
            Ui.Label(Root, text, 16, assets.bold, Ui.Ink, Side, Y + 2, Width - 90, 60, TextAnchor.MiddleLeft);
            var b = Ui.Button(Root, enabled ? "btn_small" : "btn_small_off", Side + Width - 76, Y + 9, 76, 44, click);
            b.Enabled = enabled;
            Ui.Outline(Ui.Label(b.Content, stars.ToString(), 17, assets.extraBold, Color.white, 12, 0, 22, 41), enabled ? Ui.GreenDark : Ui.Hex(0x3c4a3a), 1.4f, 1);
            Ui.Picture(b.Content, "star", 38, 9, 24, 24);
            Y += 62;
        }

        /// <summary>Что взять с собой: ряд кнопок, которые включаются и выключаются.</summary>
        public void Choice((string art, int count)[] items, Func<int, bool> toggle)
        {
            float x = Side + (Width - 76 * items.Length - 12 * (items.Length - 1)) / 2;
            for (int i = 0; i < items.Length; i++)
            {
                int index = i;
                PressButton b = null;
                b = Ui.Button(Root, "pre", x, Y, 76, 76, () => { Ui.SetPanel(b.Back, toggle(index) ? "pre_on" : "pre"); Sound.Play("swap"); });
                var icon = Ui.Picture(b.Content, items[i].art, 9, 7, 58, 58);
                var badge = Ui.Panel(b.Content, "badge_green", 54, 54, 28, 28);
                Ui.Label(badge, items[i].count.ToString(), 14, assets.extraBold, Color.white, 0, 0, 28, 27);
                b.Enabled = items[i].count > 0;
                if (!b.Enabled) { b.gameObject.AddComponent<CanvasGroup>().alpha = .45f; icon.color = Ui.Hex(0xdddddd); }
                x += 88;
            }
            Y += 88;
        }
    }

    /// <summary>Окно поверх игры. Любая кнопка сначала закрывает его, потом делает своё дело.</summary>
    public sealed class Popup : MonoBehaviour
    {
        private App app;
        private RectTransform root;
        private Action rebuild, back;

        public bool IsOpen { get; private set; }

        public static Popup Create(App app, RectTransform root)
        {
            var p = root.gameObject.AddComponent<Popup>();
            p.app = app; p.root = root;
            root.gameObject.SetActive(false);
            return p;
        }

        public void Show(string title, Action<Sheet> fill, params SheetButton[] buttons)
        {
            rebuild = () => Build(title, fill, buttons);
            root.gameObject.SetActive(true);
            IsOpen = true;
            Fx.ClearWords();
            var panel = Build(title, fill, buttons);
            float full = panel.localScale.x;
            var group = panel.gameObject.AddComponent<CanvasGroup>();
            Tweens.Run(panel, 300, p => { float s = full * (.8f + .2f * p); panel.localScale = new Vector3(s, s, 1); group.alpha = Mathf.Clamp01(p * 1.5f); }, Ease.Back);
        }

        /// <summary>Собирает окно заново под новый размер экрана.</summary>
        public void Layout() { if (IsOpen) rebuild(); }

        private RectTransform Build(string title, Action<Sheet> fill, SheetButton[] buttons)
        {
            Ui.Clear(root);
            var f = app.Frame;
            Ui.Fill(Ui.Solid(root, "shade", Ui.Hex(0x0b3a5c, .8f), true).rectTransform, -2000, -2000, -2000, -2000);
            var panel = Ui.Panel(root, "sheet", 0, 0, 354, 300, true);
            Ui.Panel(panel, "sheet_head", 4, 4, 346, 54);
            var head = Ui.OneLine(Ui.Label(panel, title, 25.6f, app.Assets.black, Color.white, 20, 14, 314, 38));
            Ui.Outline(head, Ui.HeadDark, .8f, 3);
            var sheet = new Sheet(panel);
            fill?.Invoke(sheet);
            float y = sheet.Y + 6;
            back = null;
            foreach (var b in buttons)
            {
                var button = b;
                Action click = () => { Close(); button.Click?.Invoke(); };
                Ui.TextButton(panel, b.Text, b.Alt, !b.Off, Sheet.Side, y, Sheet.Width, click);
                if (b.Back && !b.Off) back = click;
                y += 69;
            }
            float height = y - 13 + 30, room = f.Height - f.Top - f.Bottom - 40;
            Ui.Place(panel, (f.Width - 354) / 2, f.Top + 20 + (room - height) / 2, 354, height);
            float s = Mathf.Min(1, room / height);
            panel.localScale = new Vector3(s, s, 1);
            return panel;
        }

        public void Close()
        {
            IsOpen = false;
            root.gameObject.SetActive(false);
            Ui.Clear(root);
        }

        /// <summary>Кнопка «Назад»: нажимает безопасную кнопку, а если её нет, окно остаётся.</summary>
        public void Back() { back?.Invoke(); }
    }
}
