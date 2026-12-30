using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Match3.Game
{
    /// <summary>Искры, кольца, лучи, летящие значки и надписи поверх всего экрана. Точки задаются в координатах этого слоя.</summary>
    public sealed class Fx : MonoBehaviour
    {
        public static readonly Color[] Colors = { Ui.Hex(0xff4a4f), Ui.Hex(0xffd21f), Ui.Hex(0xa558ea), Ui.Hex(0x5fce4c), Ui.Hex(0xff8a2b), Ui.Hex(0x45b2ff) };
        private const int MaxParts = 260;
        private static Fx instance;

        private sealed class Part { public Image Image; public Vector2 At, Speed; public float Gravity, Size, Age, Life, Spin; public bool Flat, Alive; public Color Color; }

        private readonly List<Part> parts = new List<Part>();
        private RectTransform layer;

        public static RectTransform Layer => instance.layer;

        public static Fx Create(RectTransform layer)
        {
            instance = layer.gameObject.AddComponent<Fx>();
            instance.layer = layer;
            return instance;
        }

        public static Vector2 At(RectTransform target) => Ui.PointIn(instance.layer, target);

        private static bool Skip => Tweens.Speed < .1f;

        private Part Spawn(string art)
        {
            Part p = null;
            foreach (var x in parts) if (!x.Alive) { p = x; break; }
            if (p == null)
            {
                if (parts.Count >= MaxParts) return null;
                p = new Part { Image = Ui.Picture(layer, "dot", 0, 0, 10, 10) };
                Center(p.Image.rectTransform);
                parts.Add(p);
            }
            Ui.SetPicture(p.Image, art);
            p.Alive = true; p.Age = 0; p.Spin = 0; p.Flat = false;
            p.Image.gameObject.SetActive(true);
            return p;
        }

        private static void Center(RectTransform rt) { rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(.5f, .5f); }

        public static void Burst(Vector2 at, Color color, int count = 8, float power = 170)
        {
            if (Skip) return;
            for (int i = 0; i < count; i++)
            {
                var p = instance.Spawn("dot");
                if (p == null) return;
                float a = UnityEngine.Random.value * Mathf.PI * 2, v = power * (.35f + UnityEngine.Random.value);
                p.At = at; p.Speed = new Vector2(Mathf.Cos(a) * v, Mathf.Sin(a) * v + 60); p.Gravity = 520;
                p.Size = 5 + UnityEngine.Random.value * 5; p.Color = i % 4 != 0 ? color : Color.white; p.Life = .4f + UnityEngine.Random.value * .4f;
            }
        }

        /// <summary>Капля фонтана.</summary>
        public static void Drop(Vector2 at, Vector2 speed, Color color)
        {
            var p = instance.Spawn("dot");
            if (p == null) return;
            p.At = at; p.Speed = speed; p.Gravity = 260; p.Size = 4.5f; p.Color = color; p.Life = .85f;
        }

        public static void Confetti()
        {
            var size = instance.layer.rect.size;
            for (int i = 0; i < 130; i++)
            {
                var p = instance.Spawn("square");
                if (p == null) return;
                p.Flat = true; p.Spin = 400;
                p.At = new Vector2((UnityEngine.Random.value - .5f) * size.x, size.y / 2 + 20 + UnityEngine.Random.value * 160);
                p.Speed = new Vector2((UnityEngine.Random.value - .5f) * 120, -120 - UnityEngine.Random.value * 200); p.Gravity = 130;
                p.Size = 8 + UnityEngine.Random.value * 7; p.Color = Colors[UnityEngine.Random.Range(0, 6)]; p.Life = 2 + UnityEngine.Random.value;
            }
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .04f);
            foreach (var p in parts)
            {
                if (!p.Alive) continue;
                p.Age += dt;
                if (p.Age >= p.Life) { p.Alive = false; p.Image.gameObject.SetActive(false); continue; }
                float left = 1 - p.Age / p.Life;
                p.Speed += new Vector2(0, -p.Gravity * dt);
                p.At += p.Speed * dt;
                var rt = p.Image.rectTransform;
                rt.anchoredPosition = p.At;
                rt.sizeDelta = p.Flat ? new Vector2(p.Size, p.Size * .6f) : new Vector2(p.Size, p.Size) * (left * 1.2f + .2f);
                rt.localRotation = Quaternion.Euler(0, 0, p.Spin * p.Age);
                var c = p.Color; c.a = Mathf.Min(1, left * 1.8f); p.Image.color = c;
            }
        }

        private Image Temporary(string art, Vector2 at, float w, float h)
        {
            var image = Ui.Picture(layer, art, 0, 0, w, h);
            Center(image.rectTransform);
            image.rectTransform.anchoredPosition = at;
            return image;
        }

        private static void Fade(Graphic g, Color c, float a) { c.a = Mathf.Clamp01(a); g.color = c; }

        public static void Ring(Vector2 at, float radius, Color color)
        {
            if (Skip) return;
            var image = instance.Temporary("ring", at, radius * 2, radius * 2);
            Tweens.Run(image, 450, p => { float s = Mathf.Sqrt(p); image.rectTransform.localScale = new Vector3(s, s, 1); Fade(image, color, (1 - p) * 1.8f); }, null, 0, () => Destroy(image.gameObject));
        }

        public static void Beam(Vector2 a, Vector2 b, Color color, float width)
        {
            if (Skip) return;
            var d = b - a;
            foreach (bool core in new[] { false, true })
            {
                float w = width * (core ? .4f : 1);
                var image = instance.Temporary("beam", (a + b) / 2, d.magnitude + w, 20);
                image.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                var tint = core ? Color.white : color;
                Tweens.Run(image, 360, p => { image.rectTransform.localScale = new Vector3(1, (1 - p) * w / 20, 1); Fade(image, tint, (1 - p) * 1.8f); }, null, 0, () => Destroy(image.gameObject));
            }
        }

        /// <summary>Ракета, улетающая с поля.</summary>
        public static void Dart(string art, Vector2 at, Vector2 direction, float size)
        {
            if (Skip) return;
            var image = instance.Temporary(art, at, size, size);
            Tweens.Run(image, 380, p => { image.rectTransform.anchoredPosition = at + direction * (size * 9 * p); Fade(image, Color.white, 1 - p * .8f); }, Ease.In, 0, () => Destroy(image.gameObject));
        }

        /// <summary>Значок летит по дуге; done вызывается, когда долетел.</summary>
        public static Tween Fly(string art, Vector2 from, Vector2 to, float size, float ms, Action done, float delay = 0)
        {
            var image = instance.Temporary(art, from, size, size);
            var bend = (from + to) / 2 + new Vector2((UnityEngine.Random.value - .5f) * 120, -30);
            if (delay > 0) image.color = Color.clear;
            return Tweens.Run(image, ms, p =>
            {
                image.color = Color.white;
                image.rectTransform.anchoredPosition = Vector2.Lerp(Vector2.Lerp(from, bend, p), Vector2.Lerp(bend, to, p), p);
                float s = p < .45f ? Mathf.Lerp(1, 1.25f, p / .45f) : Mathf.Lerp(1.25f, .8f, (p - .45f) / .55f);
                image.rectTransform.localScale = new Vector3(s, s, 1);
            }, Ease.InOut, delay, () => { Destroy(image.gameObject); done?.Invoke(); });
        }

        public static void Text(Vector2 at, string text, float size, Color color)
        {
            if (Skip) return;
            var box = Ui.Node("words", instance.layer, 0, 0, 380, 60);
            Center(box);
            box.anchoredPosition = at;
            var t = Ui.OneLine(Ui.Label(box, text, size, Ui.Assets.black, color, 0, 0, 380, 60));
            Ui.Outline(t, Ui.Hex(0x6b1f0a), size / 9);
            var group = box.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            Tweens.Run(box, 1100, p => { float s = Mathf.Min(1, p * 7); box.localScale = new Vector3(s, s, 1); box.anchoredPosition = at + new Vector2(0, p * 30); group.alpha = Mathf.Min(1, (1 - p) * 1.8f); }, null, 0, () => Destroy(box.gameObject));
        }

        /// <summary>Убирает надписи: они не должны висеть поверх окна.</summary>
        public static void ClearWords()
        {
            for (int i = instance.layer.childCount - 1; i >= 0; i--) { var c = instance.layer.GetChild(i).gameObject; if (c.name == "words") Destroy(c); }
        }

        /// <summary>Убирает всё, что ещё летит: при выходе с экрана.</summary>
        public static void Clear()
        {
            instance.parts.Clear();
            Ui.Clear(instance.layer);
        }
    }
}
