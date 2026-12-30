using System.Collections.Generic;
using Match3.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Match3.Game
{
    /// <summary>Главный экран: сад, который игрок восстанавливает за звёзды.</summary>
    public sealed class HomeScreen : MonoBehaviour
    {
        // где на рисунке сада (390 × 844) стоят значки дел
        private static readonly Dictionary<string, Vector2> Pins = new Dictionary<string, Vector2>
        {
            ["path"] = new Vector2(138, 652), ["bed"] = new Vector2(62, 632), ["bench"] = new Vector2(66, 536), ["tree"] = new Vector2(334, 540), ["fount"] = new Vector2(195, 470),
            ["lamp"] = new Vector2(122, 520), ["green"] = new Vector2(74, 400), ["gaz"] = new Vector2(322, 400), ["garl"] = new Vector2(195, 300), ["ball"] = new Vector2(64, 262)
        };

        private App app;
        private RectTransform root, scene, hog;
        private readonly Dictionary<string, RectTransform> items = new Dictionary<string, RectTransform>();
        private RectTransform bubble;
        private Tween bubbleTimer;
        private int phrase;

        public static HomeScreen Create(App app, RectTransform root)
        {
            var s = root.gameObject.AddComponent<HomeScreen>();
            s.app = app; s.root = root;
            return s;
        }

        /// <summary>Собирает экран. fresh: дело, которое только что сделали, появится с анимацией.</summary>
        public void Open(GardenTask fresh = null)
        {
            Ui.Clear(root);
            items.Clear();
            bubble = null;
            var f = app.Frame;
            var data = app.Progress.Data;

            var cover = App.Cover(f);
            // на широком экране сад не помещается по высоте: срезается больше неба и меньше тропинки с ёжиком
            float zoom = cover.width / 390, top = cover.y * 1.6f;
            scene = Ui.Node("scene", root, cover.x + (cover.width - 390) / 2, top + (cover.height - 844) / 2, 390, 844);
            scene.localScale = new Vector3(zoom, zoom, 1);
            Ui.Picture(scene, "garden", 0, 0, 390, 844);
            // порядок как на рисунке: дальнее раньше ближнего
            foreach (string id in new[] { "ball", "path", "garl", "green", "gaz", "fount", "bench", "tree", "lamp", "bed" }) AddItem(id, fresh);
            for (int i = 0; i < 3; i++) AddCloud(i);
            for (int i = 0; i < 3; i++) AddSmoke(i / 3f);
            var title = app.Assets.Find("title");
            Ui.Picture(scene, "title", title.at.x, Mathf.Max(title.at.y, (f.Top + 62 - top) / zoom), title.size.x, title.size.y); // под звёздами и монетами
            AddPins();
            hog = Hog.Create(scene, HogMood.Hello, 172, 590, 116, true);
            hog.GetChild(0).gameObject.AddComponent<PressButton>().Clicked = Talk;
            AddFly(0, "wing_orange"); AddFly(1, "wing_blue"); AddFly(2, "wing_pink");
            if (app.Progress.Built(Progress.Garden[4])) Tweens.Loop(scene, 110, Splash());

            float y = f.Top + 19;
            Chip("star", data.stars, 16, y);
            Chip("coin", data.coins, 16 + ChipWidth(data.stars) + 26, y);
            Ui.Button(root, "round_menu", f.Width - 58, y - 5, 46, 46, app.Menu);

            float bottom = f.Height - f.Bottom - 22 - 84;
            SideButton("p4", "Сад", 14, bottom, app.Progress.CanBuildNow(), app.TaskList);
            var play = Ui.Button(root, "btn_play", 104, bottom, f.Width - 208, 84, app.Intro);
            Ui.Outline(Ui.Label(play.Content, "Играть", 28, app.Assets.black, Color.white, 0, 11, f.Width - 208, 34), Ui.GreenDark, 2.4f, 1.6f);
            Ui.Outline(Ui.Label(play.Content, "Уровень " + data.level, 15.5f, app.Assets.bold, Color.white, 0, 46, f.Width - 208, 20), Ui.GreenDark, 1.6f, 1);
            SideButton("chest", "Бонусы", f.Width - 92, bottom, app.Progress.DailyReady(System.DateTime.Now) ? 1 : 0, app.BonusMenu);
            Tweens.Later(scene, 700, () => { if (app.AtHome) Talk(); });
        }

        public RectTransform Item(string id) => items[id];

        private Image Drawn(string art)
        {
            var a = app.Assets.Find(art);
            return Ui.Picture(scene, art, a.at.x, a.at.y, a.size.x, a.size.y);
        }

        private void AddItem(string id, GardenTask fresh)
        {
            bool built = app.Progress.Data.built.Contains(id);
            if (id != "ball" && id != "path" && id != "garl" && id != "lamp")
            {
                var weed = Drawn("weed_" + id);
                if (built && fresh != null && fresh.Id == id) Tweens.Run(weed, 400, p => weed.color = new Color(1, 1, 1, 1 - p));
                else weed.gameObject.SetActive(!built);
            }
            var rt = Drawn("it_" + id).rectTransform;
            items[id] = rt;
            rt.gameObject.SetActive(built);
            if (!built || fresh == null || fresh.Id != id) return;
            Ui.Pivot(rt, .5f, 0);
            Tweens.Run(rt, 700, p => { float s = .3f + .7f * p; rt.localScale = new Vector3(s, s, 1); }, Ease.Back);
        }

        private void AddCloud(int i)
        {
            var rt = Drawn("cloud" + i).rectTransform;
            var home = rt.anchoredPosition;
            Tweens.Loop(rt, i == 0 ? 52000 : 76000, p => rt.anchoredPosition = home + new Vector2(2 + 28 * Mathf.Cos(p * Mathf.PI * 2 + (i == 0 ? Mathf.PI : 0)), 0));
        }

        private void AddSmoke(float at)
        {
            var image = Ui.Picture(scene, "dot", 240, 237, 18, 18);
            var home = image.rectTransform.anchoredPosition;
            Tweens.Loop(image, 5000, p =>
            {
                image.color = new Color(1, 1, 1, p < .2f ? p / .2f * .85f : .85f * (1 - p) / .8f);
                float s = .4f + 1.3f * p;
                image.rectTransform.localScale = new Vector3(s, s, 1);
                image.rectTransform.anchoredPosition = home + new Vector2(26 * p, 62 * p);
            }, at);
        }

        private void AddPins()
        {
            var left = app.Progress.TasksLeft();
            for (int i = 0; i < left.Count && i < 3; i++)
            {
                var task = left[i];
                bool enough = task.Stars <= app.Progress.Data.stars;
                var at = Pins[task.Id];
                var art = app.Assets.Find("pin");
                // на рисунке значок стоял на месте первой дорожки
                var shift = art.at - Pins["path"];
                var image = Ui.Picture(scene, "pin", at.x + shift.x, at.y + shift.y, art.size.x, art.size.y, true);
                var rt = image.rectTransform;
                Ui.Outline(Ui.Label(rt, task.Stars.ToString(), 19, app.Assets.black, Color.white, -shift.x - 20, -shift.y - 12, 40, 24), Ui.Hex(0x7a3a00), 2.2f);
                rt.gameObject.AddComponent<PressButton>().Clicked = () => app.Build(task);
                if (!enough) { rt.gameObject.AddComponent<CanvasGroup>().alpha = .8f; continue; }
                var home = rt.anchoredPosition;
                Tweens.Loop(rt, 2000, p => rt.anchoredPosition = home + new Vector2(0, 3.5f - 3.5f * Mathf.Cos(p * Mathf.PI * 2)));
            }
        }

        private void AddFly(int index, string wing)
        {
            var path = app.Assets.flies[index];
            var fly = Ui.Node("fly", scene, 0, 0, 40, 30);
            var wings = new RectTransform[2];
            for (int i = 0; i < 2; i++)
            {
                wings[i] = Ui.Picture(fly, wing, 20, 0, 20, 30).rectTransform;
                Ui.Pivot(wings[i], 0, .5f);
            }
            var body = Ui.Solid(fly, "body", Ui.Hex(0x3b1905));
            Ui.Place(body.rectTransform, 18.5f, 8, 3, 14);
            int n = path.points.Length / 2;
            Vector2 P(int i) => new Vector2(path.points[i % n * 2], -path.points[i % n * 2 + 1]);
            Tweens.Loop(fly, path.seconds * 1000, p =>
            {
                float q = p * n; int i = (int)q;
                fly.anchoredPosition = Vector2.Lerp(P(i), P(i + 1), q - i);
            }, index * .3f);
            Tweens.Loop(fly, 440, p =>
            {
                float s = .625f + .375f * Mathf.Cos(p * Mathf.PI * 2);
                wings[0].localScale = new Vector3(s, 1, 1); wings[1].localScale = new Vector3(-s, 1, 1);
            });
        }

        private System.Action<float> Splash()
        {
            float last = 0;
            return p =>
            {
                bool turn = p < last;
                last = p;
                if (!turn || !app.AtHome) return;
                float s = scene.localScale.x;
                Vector2 at = Fx.Layer.InverseTransformPoint(scene.TransformPoint(new Vector3(0, 422 - 424, 0)));
                foreach (int d in new[] { -1, 1 }) Fx.Drop(at, new Vector2(d * (14 + Random.value * 34) * s, 50 * s), Random.value < .5f ? Color.white : Ui.Hex(0x9fe4ff));
            };
        }

        private static float ChipWidth(int n) => 58 + 10 * Mathf.Max(0, n.ToString().Length - 1);

        private void Chip(string icon, int n, float x, float y)
        {
            float w = ChipWidth(n);
            var chip = Ui.Panel(root, "chip", x + 12, y, w, 36);
            Ui.Picture(chip, icon, -15, -4, 42, 42);
            Ui.Label(chip, n.ToString(), 16, app.Assets.extraBold, Ui.Ink, 24, 0, w - 34, 35);
        }

        private void SideButton(string icon, string text, float x, float y, int badge, System.Action click)
        {
            var b = Ui.Button(root, "side", x, y, 78, 84, click);
            Ui.Picture(b.Content, icon, 13, -9, 52, 52);
            Ui.Label(b.Content, text, 14, app.Assets.extraBold, Ui.Ink, 0, 46, 78, 24);
            if (badge <= 0) return;
            var mark = Ui.Panel(b.Content, "badge_red", 57, -12, 28, 28);
            Ui.Label(mark, badge.ToString(), 14, app.Assets.extraBold, Color.white, 0, 0, 28, 27);
        }

        /* ---------- Тиша говорит ---------- */

        private string[] Phrases()
        {
            var left = app.Progress.TasksLeft();
            if (left.Count == 0) return new[] { "Посмотрите, какая красота! Спасибо вам.", "Осталось только гулять и играть." };
            if (left[0].Stars <= app.Progress.Data.stars) return new[] { "Звёзд хватает! Нажмите на значок со звездой.", "Пора " + char.ToLower(left[0].Title[0]) + left[0].Title.Substring(1) + "!" };
            if (app.Progress.Data.level == 1) return new[] { "Привет! Я Тиша. Поможете мне с садом?", "Пройдите уровень и получите звезду." };
            return new[] { "Ещё немного звёзд, и построим новое!", "Квадрат из четырёх фишек даёт стрекозу.", "Две спецфишки рядом? Поменяйте их местами!", "После каждого второго уровня ждёт бонусная игра." };
        }

        private void Talk()
        {
            var list = Phrases();
            string text = list[phrase++ % list.Length];
            bubbleTimer?.Stop();
            if (bubble != null) Destroy(bubble.gameObject);
            bubble = Ui.Panel(scene, "say", 91, 500, 240, 60);
            var t = Ui.Label(bubble, text, 15.7f, app.Assets.bold, Ui.Ink, 14, 10, 212, 20);
            float h = Ui.Height(t);
            Ui.Place(bubble, 91, 586 - h - 26, 240, h + 26);
            Ui.PlaceLabel(t, 14, 12, 212, h);
            Ui.Picture(bubble, "say_tail", 139, h + 22.5f, 24, 14);
            Ui.Pivot(bubble, .6f, 0);
            var box = bubble;
            Tweens.Run(box, 250, p => { float s = .7f + .3f * p; box.localScale = new Vector3(s, s, 1); }, Ease.Back);
            bubbleTimer = Tweens.Later(box, 5000, () => { if (box != null) Destroy(box.gameObject); });
        }
    }
}
