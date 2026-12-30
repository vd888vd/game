using System;
using System.Collections.Generic;
using Match3.Ads;
using Match3.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Match3.Game
{
    /// <summary>Размер рабочей колонки в единицах интерфейса и отступы под вырез и системную полосу.</summary>
    public struct Frame { public float Width, Height, Top, Bottom; }

    /// <summary>
    /// Точка входа: висит на единственном объекте сцены Main, строит экраны и решает, что за чем следует.
    /// </summary>
    public sealed class App : MonoBehaviour
    {
        private const string SaveKey = "match3-save";

        [SerializeField] private GameAssets assets;
        [SerializeField] private GameSettings settings;

        private RectTransform canvas, column;
        private HomeScreen home;
        private GameScreen game;
        private BonusScreen bonus;
        private Sound sound;
        private IAdService ads;
        private Vector2 lastSize;
        private Rect lastSafe;

        public GameAssets Assets => assets;
        public Progress Progress { get; private set; }
        public LevelCatalog Levels { get; private set; }
        public Popup Popup { get; private set; }
        public Frame Frame { get; private set; }

        /// <summary>Открыт сад и ничего поверх него.</summary>
        public bool AtHome => home.gameObject.activeSelf && !Popup.IsOpen && !bonus.IsOpen;

        /* ---------- запуск ---------- */

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
            Input.multiTouchEnabled = false;
            Ui.Assets = assets;
            Levels = new LevelCatalog(JsonUtility.FromJson<LevelFile>(assets.levels.text));
            Progress = new Progress(Load());
            gameObject.AddComponent<Tweens>();
            sound = Sound.Create(gameObject, assets);
            sound.Apply(Progress.Data.sound, Progress.Data.music);
            BuildCanvas();
            ads = AdServices.Create(new AdUnits(settings.admobAndroidInterstitial, settings.admobAndroidRewarded), new AdUnits(settings.admobIosInterstitial, settings.admobIosRewarded));
        }

        private void Start()
        {
            // размеры холста известны только после первого расчёта разметки
            Canvas.ForceUpdateCanvases();
            Measure();
            home.Open();
            if (Progress.Owed is BonusGame owed) bonus.Open(owed, true, GoHome); // приложение закрыли до приза
            ads.Begin();
        }

        private void BuildCanvas()
        {
            var go = new GameObject("Canvas", typeof(RectTransform));
            canvas = go.GetComponent<RectTransform>();
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(390, 844);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            go.AddComponent<GraphicRaycaster>();
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            Ui.Fill(Ui.Solid(canvas, "sky", Ui.Sky).rectTransform);
            column = Ui.Node("column", canvas);
            column.gameObject.AddComponent<RectMask2D>();
            home = HomeScreen.Create(this, Layer("home"));
            game = GameScreen.Create(this, Layer("game"));
            game.gameObject.SetActive(false);
            bonus = BonusScreen.Create(this, Layer("bonus"));
            Popup = Popup.Create(this, Layer("popup"));
            var fx = Layer("fx");
            var group = fx.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false; group.interactable = false;
            Fx.Create(fx);
        }

        private RectTransform Layer(string id) => Ui.Fill(Ui.Node(id, column));

        /// <summary>На планшете игра занимает колонку посередине, на телефоне весь экран.</summary>
        private void Measure()
        {
            var size = canvas.rect.size;
            lastSize = size; lastSafe = Screen.safeArea;
            float unit = size.y / Mathf.Max(1, Screen.height), width = Mathf.Min(size.x, size.y * .6f);
            Ui.Place(column, (size.x - width) / 2, 0, width, size.y);
            Frame = new Frame { Width = width, Height = size.y, Top = Mathf.Max(0, (Screen.height - lastSafe.yMax) * unit), Bottom = Mathf.Max(0, lastSafe.yMin * unit) };
        }

        /// <summary>Как preserveAspectRatio="slice": рисунок 390 × 844 закрывает экран целиком.</summary>
        public static Rect Cover(Frame f)
        {
            float s = Mathf.Max(f.Width / 390, f.Height / 844);
            return new Rect((f.Width - 390 * s) / 2, (f.Height - 844 * s) / 2, 390 * s, 844 * s);
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) Back();
            if (videoLoaded != null && ads.RewardReady) { var show = videoLoaded; videoLoaded = null; show(); }
            if (canvas.rect.size == lastSize && Screen.safeArea == lastSafe) return;
            Measure();
            if (home.gameObject.activeSelf) home.Open();
            if (game.Playing) game.Layout();
            Popup.Layout();
        }

        /// <summary>Системная кнопка «Назад» на Android.</summary>
        private void Back()
        {
            if (Popup.IsOpen) Popup.Back();
            else if (bonus.IsOpen) bonus.Back();
            else if (!game.Back() && home.gameObject.activeSelf) Application.Quit();
        }

        /* ---------- сохранение ---------- */

        private static SaveData Load()
        {
            try { return JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(SaveKey, "")); }
            catch (ArgumentException) { return null; }
        }

        public void Save()
        {
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(Progress.Data));
            PlayerPrefs.Save();
        }

        /* ---------- переходы ---------- */

        private void ShowHome(GardenTask fresh = null)
        {
            game.Close();
            game.gameObject.SetActive(false);
            home.gameObject.SetActive(true);
            home.Open(fresh);
        }

        private void GoHome() { ShowHome(); }

        private static (string, string)[] GoalIcons(List<Goal> goals, bool onlyLeft)
        {
            var list = new List<(string, string)>();
            foreach (var g in goals) if (!onlyLeft || g.Left > 0) list.Add((GameScreen.GoalArt(g), g.Left.ToString()));
            return list.ToArray();
        }

        private static readonly Special[] Packable = { Special.RocketRow, Special.Bomb, Special.Rainbow };

        /// <summary>Окно перед уровнем: цели, подарки за серию и что взять с собой.</summary>
        public void Intro()
        {
            if (!home.gameObject.activeSelf || game.Playing) ShowHome();
            var level = Levels.Get(Progress.Data.level);
            var gifts = Progress.Gifts();
            var packed = new HashSet<Special>();
            Popup.Show((Level.IsHard(level.Number) ? "Сложный уровень " : "Уровень ") + level.Number, s =>
            {
                packed.Clear();
                s.Icons(GoalIcons(level.Goals, false));
                if (level.Tip != null) s.Text(level.Tip);
                if (gifts.Count > 0)
                {
                    s.Caption("Подарок за серию побед");
                    s.Icons(gifts.ConvertAll(g => (BoardView.PieceArt(0, g), "")).ToArray());
                }
                s.Caption("Взять с собой");
                var choice = new (string, int)[Packable.Length];
                for (int i = 0; i < choice.Length; i++) choice[i] = (BoardView.PieceArt(0, Packable[i]), Progress.Count(Packable[i]));
                s.Choice(choice, i => { if (packed.Add(Packable[i])) return true; packed.Remove(Packable[i]); return false; });
            },
            new SheetButton("Играть", () =>
            {
                foreach (var p in packed) { Progress.Add(p, -1); gifts.Add(p); }
                Save();
                home.gameObject.SetActive(false);
                game.gameObject.SetActive(true);
                Fx.Clear();
                game.Open(gifts);
            }),
            new SheetButton("В сад", null, true, false, true));
        }

        public void Won(int movesLeft)
        {
            var r = Progress.Win(movesLeft);
            Save();
            Action<Action> next = then => { if (r.Bonus) bonus.Open(r.Game, true, then); else then(); };
            Popup.Show($"Уровень {r.Level} пройден!", s =>
            {
                s.Hog(HogMood.Joy);
                s.Icons(("star", "+" + r.Stars), ("coin", "+" + r.Coins));
                s.Text(r.Bonus ? "Впереди бонусная игра с призами." : r.Streak > 1 ? "Серия побед: " + r.Streak + ". Подарки ждут на старте." : "На старте следующего уровня вас ждёт подарок.");
            },
            new SheetButton(r.Bonus ? "К бонусной игре" : "Дальше", () => next(Intro)),
            new SheetButton("В сад", () => next(GoHome), true, false, true));
        }

        /// <summary>
        /// Окно «Ходы закончились»: ролик за ходы, монеты или сдаться. more(true): ходы пришли за ролик.
        /// waiting: игрок закрыл ролик раньше времени, и новый ещё загружается, кнопка пока серая.
        /// </summary>
        public void AskExtraMoves(List<Goal> goals, bool offerVideo, Action<bool> more, bool waiting = false)
        {
            bool ready = offerVideo && ads.RewardReady;
            var buttons = new List<SheetButton>();
            if (ready || offerVideo && waiting) buttons.Add(new SheetButton($"+{Progress.ExtraMoves} ходов за ролик", () => WatchForMoves(goals, more), false, !ready));
            buttons.Add(new SheetButton($"+{Progress.ExtraMoves} ходов за {Progress.ExtraMovesPrice} монет", () => { videoLoaded = null; Progress.Spend(Progress.ExtraMovesPrice); Save(); more(false); }, false, Progress.Data.coins < Progress.ExtraMovesPrice));
            buttons.Add(new SheetButton("Сдаться", GiveUp, true));
            Popup.Show("Ходы закончились", s =>
            {
                s.Hog(HogMood.Sad);
                s.Text("Осталось собрать:");
                s.Icons(GoalIcons(goals, true));
                s.Text("У вас монет: " + Progress.Data.coins);
            }, buttons.ToArray());
            videoLoaded = waiting && !ready ? () => AskExtraMoves(goals, true, more, true) : (Action)null;
        }

        /// <summary>Что сделать, когда новый ролик загрузится: окно пересобирается, и серая кнопка оживает на том же месте.</summary>
        private Action videoLoaded;

        private void WatchForMoves(List<Goal> goals, Action<bool> more)
        {
            videoLoaded = null;
            Sound.Mute(true);
            ads.ShowReward(earned =>
            {
                Sound.Mute(false);
                if (!earned) { AskExtraMoves(goals, true, more, true); return; } // закрыли раньше или сбой: ничего не потеряно
                Progress.AdSeen();
                Save();
                more(true);
            });
        }

        /// <summary>Попытка закончена. Только здесь и только иногда бывает полноэкранная реклама: в начале уровня её нет никогда.</summary>
        private void GiveUp()
        {
            videoLoaded = null;
            bool due = Progress.GiveUp(settings.adFromLevel, settings.adEveryLosses);
            Save();
            if (!due || !ads.Ready) { Intro(); return; }
            // пауза без кнопок, чтобы никто не нажал на рекламу случайно
            Popup.Show("Попытка окончена", s => { s.Hog(HogMood.Sad); s.Text("Сейчас будет реклама."); });
            Tweens.Later(this, 1500, () =>
            {
                Sound.Mute(true);
                Progress.AdSeen();
                Save();
                ads.Show(() => { Sound.Mute(false); Intro(); });
            });
        }

        public void AskQuit()
        {
            Popup.Show("Выйти из уровня?", s => s.Text("Серия побед прервётся."),
                new SheetButton("Играть дальше", null, false, false, true),
                new SheetButton("Выйти", () => { Progress.BreakStreak(); Save(); ShowHome(); }, true));
        }

        public void AskBuy(Booster kind, Action bought)
        {
            string name = kind == Booster.Hammer ? "молоток" : kind == Booster.Wind ? "вихрь" : "мешалка";
            string art = kind == Booster.Hammer ? "hammer" : kind == Booster.Wind ? "wind" : "shuffle";
            Popup.Show("Купить: " + name, s =>
            {
                s.Icons((art, ""));
                s.Text($"Цена {Progress.Price(kind)}, у вас монет: {Progress.Data.coins}");
            },
            new SheetButton("Купить", () => { Progress.Buy(kind); Save(); bought(); }),
            new SheetButton("Не сейчас", null, true, false, true));
        }

        /* ---------- сад ---------- */

        public void Build(GardenTask task)
        {
            if (Progress.Built(task)) return;
            if (!Progress.Build(task))
            {
                Popup.Show(task.Title, s => { s.Icons(("star", $"{Progress.Data.stars} из {task.Stars}")); s.Text("Пройдите уровень, чтобы получить звёзды."); },
                    new SheetButton("Играть", Intro), new SheetButton("Позже", null, true, false, true));
                return;
            }
            Save();
            ShowHome(task);
            bool all = Progress.TasksLeft().Count == 0;
            Tweens.Later(home, 350, () =>
            {
                var at = Fx.At(home.Item(task.Id));
                Fx.Ring(at, 130, Ui.Glow);
                Fx.Burst(at, Ui.Glow, 36, 300);
                Fx.Text(new Vector2(0, Frame.Height * .14f), all ? "Сад восстановлен!" : "Как красиво!", 34, Color.white);
                Sound.Play("win");
                if (all) Fx.Confetti();
            });
        }

        public void TaskList()
        {
            var left = Progress.TasksLeft();
            Popup.Show("Сад", s =>
            {
                s.Text(left.Count > 0 ? $"Готово {Progress.Garden.Length - left.Count} из {Progress.Garden.Length}. Звёзды дают за уровни." : "Сад полностью восстановлен. Спасибо!");
                for (int i = 0; i < left.Count && i < 5; i++)
                {
                    var t = left[i];
                    s.Task(t.Title, t.Stars, t.Stars <= Progress.Data.stars, () => { Popup.Close(); Build(t); });
                }
            }, new SheetButton("Закрыть", null, true, false, true));
        }

        public void BonusMenu()
        {
            bool ready = Progress.DailyReady(DateTime.Now);
            Popup.Show("Бонусные игры", s => s.Text((ready ? "Сегодня одно вращение колеса бесплатно и с призом." : "Приз дня уже получен. Возвращайтесь завтра.") + " Призовая игра ждёт и после каждого второго уровня."),
                new SheetButton("Колесо дня", () => { Progress.TakeDaily(DateTime.Now); Save(); bonus.Open(BonusGame.Wheel, true, GoHome); }, false, !ready),
                Training(BonusGame.Chests), Training(BonusGame.Rain), Training(BonusGame.Pairs),
                new SheetButton("Закрыть", null, true, false, true));
        }

        private SheetButton Training(BonusGame g) => new SheetButton("Тренировка: " + BonusScreen.Title(g), () => bonus.Open(g, false, GoHome), true);

        /* ---------- меню ---------- */

        public void Menu()
        {
            var data = Progress.Data;
            var buttons = new List<SheetButton>
            {
                new SheetButton(data.sound ? "Выключить звук" : "Включить звук", () => { data.sound = !data.sound; Options(); Sound.Play("star"); Menu(); }, true),
                new SheetButton(data.music ? "Выключить музыку" : "Включить музыку", () => { data.music = !data.music; Options(); Menu(); }, true)
            };
            if (ads.PrivacyOptionsRequired) buttons.Add(new SheetButton("Настройки рекламы", ads.ShowPrivacyOptions, true));
            if (!string.IsNullOrEmpty(settings.privacyPolicyUrl)) buttons.Add(new SheetButton("Политика конфиденциальности", () => Application.OpenURL(settings.privacyPolicyUrl), true));
            buttons.Add(new SheetButton("Начать игру с нуля", AskReset, true));
            buttons.Add(new SheetButton("Закрыть", null, false, false, true));
            Popup.Show("Как играть", s =>
            {
                s.Item("sh", "Ракета: 4 в ряд. Сносит ряд или столбец.");
                s.Item("sp", "Стрекоза: квадрат 2×2. Летит к цели.");
                s.Item("sb", "Бомба: уголок или крест из 5.");
                s.Item("sr", "Радужный шар: 5 в ряд. Убирает цвет.");
                s.Text("Спецфишку можно взорвать касанием или обменом. Прогресс хранится на этом устройстве.");
            }, buttons.ToArray());
        }

        private void Options() { sound.Apply(Progress.Data.sound, Progress.Data.music); Save(); }

        private void AskReset()
        {
            Popup.Show("Начать с нуля?", s => s.Text("Уровни, сад, монеты и усилители сбросятся."),
                new SheetButton("Оставить как есть", null, false, false, true),
                new SheetButton("Сбросить всё", () => { Progress.Reset(); Options(); ShowHome(); }, true));
        }
    }
}
