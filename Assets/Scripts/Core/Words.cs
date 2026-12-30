using System;
using System.Collections.Generic;

namespace Match3.Core
{
    public enum Language { English, Russian }

    /// <summary>
    /// Все слова игры: ключ, английский, русский. Английский основной, русский игрок включает в меню.
    /// {0}, {1}: сюда подставляются числа и названия. Формы числа разделены чертой: в английском две, в русском три.
    /// Название игры здесь не хранится: оно на логотипе (title_en и title) и в GameSettings.productName.
    /// </summary>
    public static class Words
    {
        public static Language Language = Language.English;

        private static readonly string[,] Table =
        {
            // общие кнопки
            { "play", "Play", "Играть" },
            { "close", "Close", "Закрыть" },
            { "next", "Next", "Дальше" },
            { "later", "Later", "Позже" },
            { "to_garden", "Garden", "В сад" },

            // сад
            { "garden", "Garden", "Сад" },
            { "bonuses", "Bonuses", "Бонусы" },
            { "level", "Level {0}", "Уровень {0}" },
            { "level_hard", "Hard level {0}", "Сложный уровень {0}" },
            { "task.path", "Lay the path", "Проложить дорожку" },
            { "task.bed", "Plant flower beds", "Посадить клумбы" },
            { "task.bench", "Set up a bench", "Поставить скамейку" },
            { "task.tree", "Grow an apple tree", "Вырастить яблоню" },
            { "task.fount", "Start the fountain", "Запустить фонтан" },
            { "task.lamp", "Light the lamps", "Зажечь фонари" },
            { "task.green", "Build a greenhouse", "Построить оранжерею" },
            { "task.gaz", "Build a gazebo", "Возвести беседку" },
            { "task.garl", "Hang the garlands", "Развесить гирлянды" },
            { "task.ball", "Launch the balloon", "Поднять воздушный шар" },
            { "garden_progress", "{0} of {1} done. Win levels to earn stars.", "Готово {0} из {1}. Звёзды дают за уровни." },
            { "garden_done", "The garden is fully restored. Thank you!", "Сад полностью восстановлен. Спасибо!" },
            { "stars_of", "{0} of {1}", "{0} из {1}" },
            { "stars_needed", "Win a level to earn stars.", "Пройдите уровень, чтобы получить звёзды." },
            { "built", "Beautiful!", "Как красиво!" },
            { "built_all", "Garden restored!", "Сад восстановлен!" },

            // Тиша говорит
            { "say.done1", "Look how lovely it is! Thank you.", "Посмотрите, какая красота! Спасибо вам." },
            { "say.done2", "Nothing left to do but stroll and play.", "Осталось только гулять и играть." },
            { "say.enough", "You have enough stars! Tap a star sign.", "Звёзд хватает! Нажмите на значок со звездой." },
            { "say.time.path", "Time to lay the path!", "Пора проложить дорожку!" },
            { "say.time.bed", "Time to plant flower beds!", "Пора посадить клумбы!" },
            { "say.time.bench", "Time to set up a bench!", "Пора поставить скамейку!" },
            { "say.time.tree", "Time to grow an apple tree!", "Пора вырастить яблоню!" },
            { "say.time.fount", "Time to start the fountain!", "Пора запустить фонтан!" },
            { "say.time.lamp", "Time to light the lamps!", "Пора зажечь фонари!" },
            { "say.time.green", "Time to build a greenhouse!", "Пора построить оранжерею!" },
            { "say.time.gaz", "Time to build a gazebo!", "Пора возвести беседку!" },
            { "say.time.garl", "Time to hang the garlands!", "Пора развесить гирлянды!" },
            { "say.time.ball", "Time to launch the balloon!", "Пора поднять воздушный шар!" },
            { "say.hello1", "Hi, I'm Tisha! Will you help me with my garden?", "Привет! Я Тиша. Поможете мне с садом?" },
            { "say.hello2", "Win a level to earn a star.", "Пройдите уровень и получите звезду." },
            { "say.tip1", "A few more stars and we'll build something new!", "Ещё немного звёзд, и построим новое!" },
            { "say.tip2", "Match a square of four to make a dragonfly.", "Квадрат из четырёх фишек даёт стрекозу." },
            { "say.tip3", "Two special pieces side by side? Swap them!", "Две спецфишки рядом? Поменяйте их местами!" },
            { "say.tip4", "There's a bonus game after every second level.", "После каждого второго уровня ждёт бонусная игра." },

            // уровень
            { "moves", "Moves", "Ходы" },
            { "hard_tip", "Hard level: bigger reward", "Сложный уровень: награда больше" },
            { "aim_hammer", "Tap a square to smash it", "Коснитесь клетки, чтобы ударить" },
            { "aim_wind", "Tap a row to blow it away", "Коснитесь ряда, чтобы его сдуть" },
            { "coins_needed", "You need {0}, you have {1}", "Нужно {0}, у вас {1}" },
            { "coins", "{0} coin|{0} coins", "{0} монета|{0} монеты|{0} монет" },
            { "won", "Level complete!", "Уровень пройден!" },
            { "lost", "Out of moves", "Ходы закончились" },
            { "tap_to_skip", "Tap the board to skip", "Коснитесь поля, чтобы пропустить" },
            { "brambles_grow", "The brambles have spread!", "Колючки разрослись!" },
            { "no_moves", "No moves left, shuffling", "Ходов нет, перемешиваю" },
            { "praise1", "Nice!", "Хорошо!" },
            { "praise2", "Great!", "Отлично!" },
            { "praise3", "Wonderful!", "Чудесно!" },
            { "praise4", "Incredible!", "Невероятно!" },

            // подсказки уровней: в levels.json стоит ключ
            { "tip.swap", "Swap neighbors: three in a row disappear.", "Меняйте соседние фишки: три одинаковые в ряд исчезают." },
            { "tip.rocket", "Four in a row make a rocket that clears a whole line.", "Четыре в ряд дают ракету: она сносит весь ряд." },
            { "tip.crate", "Make matches next to crates to break them.", "Ящики ломаются от совпадений рядом." },
            { "tip.dragonfly", "A 2×2 square makes a dragonfly that flies to a goal.", "Квадрат 2×2 даёт стрекозу: она сама летит к цели." },
            { "tip.moss", "Make matches right on the moss to clear it.", "Чтобы убрать мох, собирайте фишки прямо на нём." },
            { "tip.bomb", "Five in an L or T shape make a bomb.", "Уголок из пяти фишек даёт бомбу." },
            { "tip.ice", "Frozen pieces can't move, but you can match them in place.", "Фишку во льду нельзя двигать, но можно собрать на месте." },
            { "tip.rainbow", "Five in a row make a rainbow ball that clears a color.", "Пять в ряд дают радужный шар: он убирает целый цвет." },
            { "tip.combine", "Combine two special pieces for a stronger effect.", "Соедините две спецфишки: эффект усилится." },
            { "tip.crate2", "Reinforced crates take two hits.", "Окованные ящики выдерживают два удара." },
            { "tip.pot", "Match next to a pot three times and it will bloom.", "Бейте по горшку совпадениями рядом: через три удара он расцветёт." },
            { "tip.bramble", "Brambles grow! Cut at least one every move.", "Колючки растут! Срезайте хотя бы одну за ход." },
            { "tip.moss2", "Dark moss has two layers: match on it twice.", "Тёмный мох лежит в два слоя: собирайте на нём дважды." },
            { "tip.ice_gate", "Ice blocks the way. Melt it and pieces will pour down.", "Лёд держит проход. Растопите его, и фишки посыплются вниз." },
            { "tip.bomb_pots", "One bomb can hit several pots at once.", "Бомба бьёт сразу по нескольким горшкам." },
            { "tip.brambles_first", "Cut the brambles first, then work on the moss.", "Сначала срежьте колючки, потом беритесь за мох." },
            { "tip.halves", "The two halves of the board only meet in the middle.", "Половинки поля соединяются только в середине." },
            { "tip.save_rockets", "Save your rockets for the far corners.", "Берегите ракеты для дальних углов." },
            { "tip.edge_moss", "Rockets are the best way to clear moss along the edges.", "Мох по краям лучше убирать ракетами." },
            { "tip.top_crates", "Start with the top crates: pieces can't fall through them.", "Начинайте с верхних ящиков: сквозь них фишки не падают." },
            { "tip.two_pots", "A pot takes three hits. A match next to two pots hits both.", "Горшку нужно три удара. Ход рядом с двумя бьёт по обоим." },
            { "tip.hold_brambles", "Cut at least one bramble each move and the rest won't grow.", "Пока за ход срезана хотя бы одна колючка, остальные не растут." },
            { "tip.holes", "Pieces fall through holes in the board. Look below them.", "Фишки пролетают сквозь дырки в поле. Ищите ходы под ними." },
            { "tip.save_specials", "Save special pieces: a rainbow ball takes a whole color.", "Копите спецфишки: радужный шар собирает целый цвет сразу." },
            { "tip.top_ice", "Nothing falls below the ice until you break it. Start at the top.", "Под лёд ничего не упадёт, пока он цел. Начните с верхнего." },
            { "tip.order", "Not sure where to start? Brambles first, then pots.", "Не знаете, с чего начать? Сначала колючки, потом горшки." },
            { "tip.pictures", "These boards are pictures. Dragonflies find far squares.", "Здесь карты-картинки. Стрекоза сама найдёт дальние клетки." },
            { "tip.two_specials", "Combine two special pieces: the fastest way to clear the board.", "Соединяйте две спецфишки: так быстрее всего расчистить поле." },

            // окна уровня
            { "streak_gift", "Win streak gift", "Подарок за серию побед" },
            { "take_along", "Take with you", "Взять с собой" },
            { "level_won", "Level {0} complete!", "Уровень {0} пройден!" },
            { "bonus_ahead", "A bonus game with prizes is next.", "Впереди бонусная игра с призами." },
            { "streak", "Win streak: {0}. Gifts are waiting at the start.", "Серия побед: {0}. Подарки ждут на старте." },
            { "gift_next", "A gift is waiting at the start of the next level.", "На старте следующего уровня вас ждёт подарок." },
            { "to_bonus", "Bonus game", "К бонусной игре" },
            { "moves_for_video", "+{0} moves for a video ad", "+{0} ходов за ролик" },
            { "moves_for_coins", "+{0} moves for {1}", "+{0} ходов за {1}" },
            { "give_up", "Give up", "Сдаться" },
            { "still_needed", "Still to collect:", "Осталось собрать:" },
            { "your_coins", "Your coins: {0}", "У вас монет: {0}" },
            { "attempt_over", "Attempt over", "Попытка окончена" },
            { "ad_next", "An ad is coming up.", "Сейчас будет реклама." },
            { "quit_title", "Leave the level?", "Выйти из уровня?" },
            { "quit_text", "Your win streak will end.", "Серия побед прервётся." },
            { "keep_playing", "Keep playing", "Играть дальше" },
            { "leave", "Leave", "Выйти" },
            { "buy_hammer", "Buy a hammer", "Купить: молоток" },
            { "buy_wind", "Buy a gust", "Купить: вихрь" },
            { "buy_shuffle", "Buy a shuffle", "Купить: мешалка" },
            { "price", "Price: {0}. Your coins: {1}", "Цена: {0}. У вас монет: {1}" },
            { "buy", "Buy", "Купить" },
            { "not_now", "Not now", "Не сейчас" },

            // бонусные игры
            { "bonus_games", "Bonus games", "Бонусные игры" },
            { "daily_ready", "You have one free prize spin today. There's also a prize game after every second level.", "Сегодня одно вращение колеса бесплатно и с призом. Призовая игра ждёт и после каждого второго уровня." },
            { "daily_taken", "You've had today's prize. Come back tomorrow! There's also a prize game after every second level.", "Приз дня уже получен. Возвращайтесь завтра. Призовая игра ждёт и после каждого второго уровня." },
            { "daily_wheel", "Daily wheel", "Колесо дня" },
            { "practice", "Practice: {0}", "Тренировка: {0}" },
            { "game.wheel", "Lucky Wheel", "Колесо удачи" },
            { "game.chests", "Treasure Chests", "Сундуки" },
            { "game.rain", "Fruit Rain", "Фруктопад" },
            { "game.pairs", "Find the Pairs", "Найди пару" },
            { "prize.hammer", "hammer", "молоток" },
            { "prize.wind", "gust", "вихрь" },
            { "prize.shuffle", "shuffle", "мешалка" },
            { "prize.rocket", "rocket", "ракета" },
            { "prize.bomb", "bomb", "бомба" },
            { "prize.rainbow", "rainbow ball", "радужный шар" },
            { "claim", "Claim", "Забрать" },
            { "practice_note", "This is practice, so no prizes.", "Это тренировка, призы не начисляются." },
            { "play_again", "Play again", "Сыграть ещё" },
            { "no_prize", "No prize this time", "В этот раз без приза" },
            { "wheel_note", "Every spin wins a prize.", "Приз будет в любом случае." },
            { "spin", "Spin", "Крутить" },
            { "chests_note", "Open 3 of the 9 chests.", "Откройте 3 сундука из 9." },
            { "empty", "empty", "пусто" },
            { "tries_left", "Tries left: {0}", "Осталось попыток: {0}" },
            { "chests_rest", "Here's what was in the others.", "Вот что было в остальных." },
            { "pairs_note", "Find 6 pairs. Found: {0} · {1} s", "Найдите 6 пар. Найдено: {0} · {1} с" },
            { "pairs_end", "Pairs found: {0}. Prizes at 3, 5 and 6.", "Найдено пар: {0}. Призы дают за 3, 5 и 6." },
            { "rain_note", "Catch fruit, not bombs! Caught: {0} · {1} s", "Ловите фрукты, не бомбы! Поймано: {0} · {1} с" },
            { "rain_end", "Caught: {0}. Prizes at 8, 15 and 22.", "Поймано: {0}. Призы дают за 8, 15 и 22." },

            // меню
            { "how_to_play", "How to play", "Как играть" },
            { "rule.rocket", "Rocket: 4 in a row. Clears a row or column.", "Ракета: 4 в ряд. Сносит ряд или столбец." },
            { "rule.dragonfly", "Dragonfly: a 2×2 square. Flies to a goal.", "Стрекоза: квадрат 2×2. Летит к цели." },
            { "rule.bomb", "Bomb: 5 in an L or T shape.", "Бомба: уголок или крест из 5." },
            { "rule.rainbow", "Rainbow ball: 5 in a row. Clears a color.", "Радужный шар: 5 в ряд. Убирает цвет." },
            { "rule.note", "Tap or swap a special piece to set it off. Your progress is saved on this device.", "Спецфишку можно взорвать касанием или обменом. Прогресс хранится на этом устройстве." },
            { "sound_off", "Turn sound off", "Выключить звук" },
            { "sound_on", "Turn sound on", "Включить звук" },
            { "music_off", "Turn music off", "Выключить музыку" },
            { "music_on", "Turn music on", "Включить музыку" },
            { "other_language", "Русский язык", "English" },
            { "ad_settings", "Ad settings", "Настройки рекламы" },
            { "privacy", "Privacy policy", "Политика конфиденциальности" },
            { "reset", "Start over", "Начать игру с нуля" },
            { "reset_title", "Start over?", "Начать с нуля?" },
            { "reset_text", "Your levels, garden, coins and boosters will be reset.", "Уровни, сад, монеты и усилители сбросятся." },
            { "reset_no", "Keep my progress", "Оставить как есть" },
            { "reset_yes", "Reset everything", "Сбросить всё" },
        };

        private static readonly Dictionary<string, int> Rows = Index();

        private static Dictionary<string, int> Index()
        {
            var rows = new Dictionary<string, int>();
            for (int i = 0; i < Table.GetLength(0); i++) rows.Add(Table[i, 0], i);
            return rows;
        }

        public static IEnumerable<string> Keys => Rows.Keys;
        public static bool Has(string key) => Rows.ContainsKey(key);

        /// <summary>Слова по ключу на языке игрока.</summary>
        public static string T(string key, params object[] args)
        {
            if (!Rows.TryGetValue(key, out int row)) throw new KeyNotFoundException("Нет слов с ключом «" + key + "»");
            string text = Table[row, Language == Language.Russian ? 2 : 1];
            return args.Length == 0 ? text : string.Format(text, args);
        }

        /// <summary>Слова с числом: 1 coin, 5 coins; 1 монета, 3 монеты, 5 монет.</summary>
        public static string N(string key, int n)
        {
            var forms = T(key).Split('|');
            return string.Format(forms[Math.Min(Form(n), forms.Length - 1)], n);
        }

        private static int Form(int n)
        {
            n = Math.Abs(n);
            if (Language == Language.English) return n == 1 ? 0 : 1;
            int tens = n % 100, ones = n % 10;
            return tens >= 11 && tens <= 14 ? 2 : ones == 1 ? 0 : ones >= 2 && ones <= 4 ? 1 : 2;
        }
    }
}
