using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Match3.Game
{
    /// <summary>
    /// Строит интерфейс из кода. Координаты как на макете: от левого верхнего угла родителя, y вниз,
    /// экран 390 единиц в ширину. Центр каждого элемента служит осью вращения и масштаба.
    /// </summary>
    public static class Ui
    {
        public static GameAssets Assets;

        public static readonly Color Ink = Hex(0x4a2612), Mute = Hex(0x7d5434), Dark = Hex(0x5a2a0c), GreenDark = Hex(0x1d5c10), HeadDark = Hex(0x8a1a10), Glow = Hex(0xffe08a), Sky = Hex(0x7fd0f5);

        public static Color Hex(int rgb, float alpha = 1) => new Color((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f, alpha);

        public static RectTransform Node(string name, Transform parent)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(.5f, .5f);
            return rt;
        }

        public static RectTransform Node(string name, Transform parent, float x, float y, float w, float h) => Place(Node(name, parent), x, y, w, h);

        public static RectTransform Place(RectTransform rt, float x, float y, float w, float h)
        {
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(x + w * rt.pivot.x, -(y + h * (1 - rt.pivot.y)));
            return rt;
        }

        /// <summary>Растягивает элемент на всего родителя.</summary>
        public static RectTransform Fill(RectTransform rt, float left = 0, float top = 0, float right = 0, float bottom = 0)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom); rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        /// <summary>Меняет ось масштаба, не сдвигая элемент. y считается снизу: 0 низ, 1 верх.</summary>
        public static void Pivot(RectTransform rt, float x, float y)
        {
            var size = rt.sizeDelta; var old = rt.pivot; var next = new Vector2(x, y);
            rt.pivot = next;
            rt.anchoredPosition += new Vector2(size.x * (next.x - old.x), size.y * (next.y - old.y));
        }

        /* ---------- картинки ---------- */

        /// <summary>Картинка ровно в заданном прямоугольнике.</summary>
        public static Image Picture(Transform parent, string art, float x, float y, float w, float h, bool touch = false)
        {
            var image = Node(art, parent, x, y, w, h).gameObject.AddComponent<Image>();
            image.raycastTarget = touch;
            SetPicture(image, art);
            return image;
        }

        /// <summary>Фон колонки продолжается в обе стороны своим отражением: на стыке рисунок сходится сам.</summary>
        public static void Mirror(Transform parent, string art, float x, float y, float w, float h)
        {
            foreach (int side in new[] { -1, 1 })
            {
                var rt = Picture(parent, art, x + side * w, y, w, h).rectTransform;
                Pivot(rt, .5f, .5f);
                rt.localScale = new Vector3(-1, 1, 1);
            }
        }

        public static void SetPicture(Image image, string art)
        {
            var a = Assets.Find(art);
            image.sprite = a.sprite;
            image.type = a.sliced ? Image.Type.Sliced : Image.Type.Simple;
        }

        public static Image Solid(Transform parent, string name, Color color, bool touch = false)
        {
            var image = Node(name, parent).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = touch;
            return image;
        }

        /// <summary>Панель: логический прямоугольник, а тень и обводка картинки выходят за него.</summary>
        public static RectTransform Panel(Transform parent, string art, float x, float y, float w, float h, bool touch = false)
        {
            var root = Node(art, parent, x, y, w, h);
            var image = Node("bg", root).gameObject.AddComponent<Image>();
            image.raycastTarget = touch;
            SetPanel(image, art);
            return root;
        }

        public static void SetPanel(Image image, string art)
        {
            var a = Assets.Find(art);
            SetPicture(image, art);
            Fill(image.rectTransform, -a.pad.x, -a.pad.y, -a.pad.z, -a.pad.w);
        }

        /* ---------- текст ---------- */

        public static Text Label(Transform parent, string text, float size, Font font, Color color, float x, float y, float w, float h, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var t = Node("text", parent, x, y, w, h).gameObject.AddComponent<Text>();
            t.font = font;
            // шрифт набирается крупнее и уменьшается масштабом, иначе на плотных экранах буквы мутные
            t.fontSize = Mathf.RoundToInt(size * TextScale);
            PlaceLabel(t, x, y, w, h);
            t.color = color;
            t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.supportRichText = false;
            t.text = text;
            return t;
        }

        public const float TextScale = 2;

        public static void PlaceLabel(Text t, float x, float y, float w, float h)
        {
            Place(t.rectTransform, x, y, w, h);
            t.rectTransform.sizeDelta = new Vector2(w * TextScale, h * TextScale);
            t.rectTransform.localScale = new Vector3(1 / TextScale, 1 / TextScale, 1);
        }

        /// <summary>Уменьшает шрифт, если строка не входит по ширине.</summary>
        public static Text OneLine(Text t)
        {
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            float room = t.rectTransform.sizeDelta.x, need = t.preferredWidth;
            if (need > room && need > 0) t.fontSize = Mathf.FloorToInt(t.fontSize * room / need);
            return t;
        }

        public static float Height(Text t) => t.preferredHeight / TextScale;
        public static float Width(Text t) => t.preferredWidth / TextScale;

        public static Text Outline(Text t, Color color, float width, float drop = 0)
        {
            var s = t.gameObject.AddComponent<TextStroke>();
            s.Set(color, width * TextScale, drop * TextScale);
            return t;
        }

        /* ---------- кнопки ---------- */

        public static PressButton Button(Transform parent, string art, float x, float y, float w, float h, Action click)
        {
            var root = Panel(parent, art, x, y, w, h, true);
            var b = root.gameObject.AddComponent<PressButton>();
            b.Clicked = click;
            return b;
        }

        /// <summary>Зелёная, светлая или выключенная кнопка с надписью.</summary>
        public static PressButton TextButton(Transform parent, string text, bool alt, bool enabled, float x, float y, float w, Action click)
        {
            var b = Button(parent, enabled ? alt ? "btn_alt" : "btn" : "btn_off", x, y, w, 56, click);
            b.Enabled = enabled;
            var t = OneLine(Label(b.Content, text, 18, Assets.extraBold, alt && enabled ? Ink : Color.white, 14, 0, w - 28, 52));
            if (!alt || !enabled) Outline(t, enabled ? GreenDark : Hex(0x3c4a3a), 1.6f, 1.2f);
            return b;
        }

        /* ---------- места на экране ---------- */

        /// <summary>Центр элемента в координатах другого элемента.</summary>
        public static Vector2 PointIn(RectTransform space, RectTransform target) => space.InverseTransformPoint(target.TransformPoint(target.rect.center));

        public static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) { var c = t.GetChild(i).gameObject; c.transform.SetParent(null, false); UnityEngine.Object.Destroy(c); }
        }
    }

    /// <summary>Кнопка, которая проседает под пальцем.</summary>
    public sealed class PressButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        public Action Clicked;
        public bool Enabled = true;
        private Vector2 home;
        private bool down;

        public RectTransform Content => (RectTransform)transform;
        public Image Back => transform.GetChild(0).GetComponent<Image>();

        public void OnPointerDown(PointerEventData e)
        {
            if (!Enabled || down) return;
            down = true;
            home = Content.anchoredPosition;
            Content.anchoredPosition = home + new Vector2(0, -3);
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (!down) return;
            down = false;
            Content.anchoredPosition = home;
        }

        public void OnPointerClick(PointerEventData e) { if (Enabled) Clicked?.Invoke(); }
    }

    /// <summary>Обводка букв: копии текста по кругу под ним, со сдвигом вниз, если нужен объём.</summary>
    public sealed class TextStroke : BaseMeshEffect
    {
        private const int Copies = 12;
        public Color color;
        public float width, drop;

        public void Set(Color c, float w, float d) { color = c; width = w; drop = d; if (graphic != null) graphic.SetVerticesDirty(); }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || width <= 0) return;
            var source = new List<UIVertex>();
            vh.GetUIVertexStream(source);
            var all = new List<UIVertex>(source.Count * (Copies + 2));
            if (drop > 0) for (int i = 0; i < Copies; i++) Copy(source, all, i, -drop);
            for (int i = 0; i < Copies; i++) Copy(source, all, i, 0);
            all.AddRange(source);
            vh.Clear();
            vh.AddUIVertexTriangleStream(all);
        }

        private void Copy(List<UIVertex> source, List<UIVertex> all, int i, float down)
        {
            float a = i * Mathf.PI * 2 / Copies;
            var shift = new Vector3(Mathf.Cos(a) * width, Mathf.Sin(a) * width + down, 0);
            Color32 tint = color;
            foreach (var v in source)
            {
                var c = v;
                c.position += shift;
                tint.a = (byte)(color.a * v.color.a);
                c.color = tint;
                all.Add(c);
            }
        }
    }
}
