using System.Collections.Generic;

// Простая локализация: английский и русский.
// Язык выбирается в настройках и сохраняется (см. GameSettings).
public enum GameLanguage { English = 0, Russian = 1 }

public static class Loc
{
    public static GameLanguage Language { get; private set; } = GameLanguage.English;
    public static event System.Action Changed;

    // ключ -> { английский, русский }
    private static readonly Dictionary<string, string[]> table = new Dictionary<string, string[]>
    {
        // Главное меню
        { "menu.new_game",      new[] { "New game", "Новая игра" } },
        { "menu.settings",      new[] { "Settings", "Настройки" } },
        { "menu.exit",          new[] { "Exit", "Выход" } },
        // Пауза
        { "pause.title",        new[] { "Paused", "Пауза" } },
        { "pause.resume",       new[] { "Resume", "Продолжить" } },
        { "pause.main_menu",    new[] { "Main menu", "Главное меню" } },
        // Настройки
        { "settings.title",       new[] { "Settings", "Настройки" } },
        { "settings.sensitivity", new[] { "Mouse sensitivity", "Чувствительность мыши" } },
        { "settings.volume",      new[] { "Volume", "Громкость" } },
        { "settings.fullscreen",  new[] { "Fullscreen", "Полный экран" } },
        { "settings.quality",     new[] { "Graphics", "Графика" } },
        { "settings.language",    new[] { "Language", "Язык" } },
        { "settings.back",        new[] { "Back", "Назад" } },
        { "quality.low",          new[] { "Low", "Низкая" } },
        { "quality.high",         new[] { "High", "Высокая" } },
        { "common.on",           new[] { "On", "Вкл" } },
        { "common.off",           new[] { "Off", "Выкл" } },
        // меню настроек
        { "set.tab.graphics",     new[] { "Graphics", "Графика" } },
        { "set.tab.audio",        new[] { "Audio", "Звук" } },
        { "set.tab.controls",     new[] { "Controls", "Управление" } },
        { "set.tab.game",         new[] { "Game", "Игра" } },
        { "set.reset",            new[] { "Reset to defaults", "Сбросить" } },
        { "set.displayMode",      new[] { "Display mode", "Режим экрана" } },
        { "set.mode.fullscreen",  new[] { "Fullscreen", "Полный экран" } },
        { "set.mode.borderless",  new[] { "Borderless", "Без рамки" } },
        { "set.mode.windowed",    new[] { "Windowed", "В окне" } },
        { "set.resolution",       new[] { "Resolution", "Разрешение" } },
        { "set.vsync",            new[] { "V-Sync", "Вертикальная синхронизация" } },
        { "set.fps",              new[] { "Frame rate limit", "Ограничение FPS" } },
        { "set.unlimited",        new[] { "Unlimited", "Без ограничения" } },
        { "set.preset",           new[] { "Graphics quality", "Качество графики" } },
        { "set.preset.custom",    new[] { "Custom", "Своё" } },
        { "set.level.low",        new[] { "Low", "Низкое" } },
        { "set.level.medium",     new[] { "Medium", "Среднее" } },
        { "set.level.high",       new[] { "High", "Высокое" } },
        { "set.level.ultra",      new[] { "Ultra", "Ультра" } },
        { "set.renderScale",      new[] { "Render scale", "Разрешение рендера" } },
        { "set.aa",               new[] { "Anti-aliasing", "Сглаживание" } },
        { "set.shadows",          new[] { "Shadows", "Тени" } },
        { "set.textures",         new[] { "Texture quality", "Качество текстур" } },
        { "set.aniso",            new[] { "Anisotropic filtering", "Анизотропная фильтрация" } },
        { "set.bloom",            new[] { "Bloom", "Свечение (Bloom)" } },
        { "set.grain",            new[] { "Film grain", "Зерно плёнки" } },
        { "set.brightness",       new[] { "Brightness", "Яркость" } },
        { "set.fov",              new[] { "Field of view", "Поле зрения" } },
        { "set.vol.master",       new[] { "Master volume", "Общая громкость" } },
        { "set.vol.music",        new[] { "Music & radio", "Музыка и радио" } },
        { "set.vol.sfx",          new[] { "Effects", "Эффекты" } },
        { "set.vol.amb",          new[] { "Ambience", "Окружение" } },
        { "set.vol.ui",           new[] { "Interface", "Интерфейс" } },
        { "set.invertY",          new[] { "Invert Y axis", "Инверсия по вертикали" } },
        { "set.zoom",             new[] { "Zoom (right mouse)", "Приближение (ПКМ)" } },
        { "set.zoom.hold",        new[] { "Hold", "Удерживать" } },
        { "set.zoom.toggle",      new[] { "Toggle", "Переключать" } },
        { "set.subs",             new[] { "Subtitles", "Субтитры" } },
        { "set.subSize",          new[] { "Subtitle size", "Размер субтитров" } },
        { "set.size.small",       new[] { "Small", "Мелкие" } },
        { "set.size.normal",      new[] { "Normal", "Обычные" } },
        { "set.size.large",       new[] { "Large", "Крупные" } },
        { "set.hints",            new[] { "On-screen hints", "Подсказки на экране" } },
        { "set.crosshair",        new[] { "Crosshair", "Прицел" } },
        { "set.showFps",          new[] { "Show FPS", "Показывать FPS" } },
        // Подсказки в игре
        { "hint.chained",       new[] { "Your leg is chained. You need a key…", "Нога прикована цепью. Нужен ключ…" } },
        { "hint.freed",         new[] { "The chain is off! You can walk now (WASD).", "Цепь снята! Теперь можно ходить (WASD)." } },
        { "hint.door_opened",   new[] { "The lock clicks — the door is open!", "Замок щёлкнул — дверь открыта!" } },
        { "hint.level_done",    new[] { "Location complete!", "Локация пройдена!" } },
        // Замок шкафа
        { "cab.title",          new[] { "Cabinet lock", "Замок шкафа" } },
        { "cab.open",           new[] { "Open", "Открыть" } },
        { "cab.wrong",          new[] { "Doesn't fit", "Не подходит" } },
        { "cab.esc",            new[] { "Esc — close", "Esc — закрыть" } },

        // Инвентарь записок
        { "inv.title",          new[] { "Notes", "Записки" } },
        { "inv.counter",        new[] { "Notes: {0} / {1}   [Tab]", "Записки: {0} / {1}   [Tab]" } },
        { "inv.empty",          new[] { "No notes yet", "Записок пока нет" } },
        { "inv.footer",         new[] { "Tab or Esc — close", "Tab или Esc — закрыть" } },
        // Записки
        { "note.cabinet",       new[] { "Note from the cabinet", "Записка из шкафа" } },
        { "note.lights",        new[] { "Note from behind the lever", "Записка из-за рычага" } },
        { "note.clock",         new[] { "Note from the clock", "Записка из часов" } },
        { "card.cabinet",       new[] { "Card from the cabinet", "Карта из шкафа" } },
        { "card.lights",        new[] { "Card from behind the lever", "Карта из-за рычага" } },
        { "card.clock",         new[] { "Card from the clock", "Карта из часов" } },
        { "note.card",          new[] { "Card: {0}", "Карта: {0}" } },
        { "note.time",          new[] { "Time: {0}", "Время: {0}" } },
        { "inv.cards",          new[] { "Cards in hand:", "Карты в руке:" } },
        { "hint.card_found",    new[] { "You found a card: {0}", "Найдена карта: {0}" } },

        // Сюжетные записки
        { "note.iou",           new[] { "IOU", "Долговая расписка" } },
        { "note.iou.text",      new[] {
            "I, the undersigned, have received from Mr. K the sum of 2,000,000 (two million) and promise to return it by Friday, with interest.\n\nSignature: <i>illegible</i>\n\nFriday was yesterday.\n\n<size=70%><color=#7a6a55>This IOU is brought to you by Kind Uncle Loans — money without questions!</color></size>",
            "Я, нижеподписавшийся, получил от господина К. сумму в 2 000 000 (два миллиона) и обязуюсь вернуть её до пятницы вместе с процентами.\n\nПодпись: <i>неразборчиво</i>\n\nПятница была вчера.\n\n<size=70%><color=#7a6a55>Спонсор расписки — займы «Добрый дядя». Деньги без лишних вопросов!</color></size>" } },
        { "note.threat",        new[] { "Note on the door", "Записка на двери" } },
        { "note.threat.text",   new[] {
            "Sit tight.\n\nWant out? There is a way out. If you can find it.\n\nDebt isn't scary. Not paying it back is.\n\n— K.",
            "Сиди тихо.\n\nХочешь выйти? Выход есть. Если сможешь его найти.\n\nДолг — это не страшно. Страшно — не отдавать.\n\n— К." } },
        { "note.previous",      new[] { "Someone's note", "Чья-то записка" } },
        { "note.previous.text", new[] {
            "If you're reading this, you're next.\n\nEvery morning the radio says it's sunny outside. There are no windows here. How does it know when I wake up?\n\nI made it to the third door. Beyond it…",
            "Если ты это читаешь — значит, ты следующий.\n\nКаждое утро радио говорит, что на улице солнечно. Здесь нет окон. Откуда оно знает, когда я просыпаюсь?\n\nЯ дошёл до третьей двери. Дальше…" } },

        // Радио «Удача»
        { "speaker.radio",      new[] { "Lucky Radio", "Радио «Удача»" } },
        { "radio.intro_1",      new[] { "Good morning, dear listeners! This is Lucky Radio — the station for everyone who's bound to get lucky today!", "Доброе утро, дорогие слушатели! С вами радио «Удача» — радио для тех, кому сегодня обязательно повезёт!" } },
        { "radio.intro_2",      new[] { "The weather: sunny outside, not a cloud in the sky. A perfect day for a fresh start!", "Погода: на улице солнечно, ни облачка. Идеальный день, чтобы начать всё сначала!" } },
        { "radio.react_cabinet",new[] { "And we have our first caller! Word is, someone out there is pretty good at chess today. Bravo!", "А у нас первый звонок в студию! Говорят, кто-то сегодня неплохо разбирается в шахматах. Браво!" } },
        { "radio.react_lights", new[] { "The power company reminds you: save electricity! Unless you've earned it. Some of you have.", "Энергосбыт напоминает: свет нужно экономить! Если только вы его не заслужили. Некоторые заслужили." } },
        { "radio.react_clock",  new[] { "The exact time is… exactly what you set it to. Just kidding! Or am I?", "Точное время — ровно то, которое вы выставили. Шучу! Или нет?" } },
        { "radio.ad_loans",     new[] { "Need money right now? Kind Uncle Loans: no paperwork, no questions, no paying back… kidding! With paying back.", "Нужны деньги прямо сейчас? Займы «Добрый дядя»: без справок, без вопросов, без возврата… шучу! С возвратом." } },
        { "radio.ad_casino",    new[] { "Golden Ace Casino: bets accepted until your very last chip! Luck loves the brave.", "Казино «Золотой туз»: ставки принимаются до последней фишки! Удача любит смелых." } },
        { "radio.tip_watched",  new[] { "Today's handy tip: if it feels like someone is watching you — relax. It's all in your head. Probably.", "Рубрика «Полезный совет»: если вам кажется, что за вами следят, — расслабьтесь. Вам кажется. Наверное." } },
        // радио в казино
        { "radio.casino_intro_1", new[] { "Lucky Radio is back on the air! Tonight we're broadcasting live from the Golden Ace. Smell that? That's fortune.", "Радио «Удача» снова в эфире! Сегодня мы ведём трансляцию прямо из «Золотого туза». Чувствуете запах? Это удача." } },
        { "radio.casino_intro_2", new[] { "A warm welcome to our returning guest! We kept your table. And your bill.", "Тёплый привет нашему постоянному гостю! Ваш столик мы сохранили. И ваш счёт тоже." } },
        { "radio.casino_ad_bar",  new[] { "The Golden Ace bar: drinks on the house! …Well, on someone's house.", "Бар «Золотого туза»: напитки за счёт заведения! …Ну, за чей-то счёт." } },
        { "radio.casino_tip",     new[] { "Expert advice: in blackjack, always trust the dealer. The dealer would never lie to you.", "Совет эксперта: в блэкджеке всегда доверяйте дилеру. Дилер вас никогда не обманет." } },
        { "radio.casino_wheel",   new[] { "Ladies and gentlemen, the wheel is spinning! Remember — the house always wins. But tonight the house is generous.", "Дамы и господа, колесо крутится! Помните — заведение всегда выигрывает. Но сегодня заведение щедрое." } },
        { "radio.react_blackjack",new[] { "Blackjack! Somebody at the Golden Ace just beat the dealer. Our sponsors are… thrilled.", "Блэкджек! Кто-то в «Золотом тузе» только что обыграл дилера. Наши спонсоры… в восторге." } },
        { "radio.react_roulette", new[] { "Bingo — I mean, roulette! The number came in! Isn't it nice when everything goes according to plan?", "Бинго — то есть рулетка! Номер сыграл! Как приятно, когда всё идёт по плану, правда?" } },
        // радио в задней комнате
        { "radio.back_intro_1",   new[] { "Lucky Radio, late-night edition! For the most persistent players — a special draw in the back room!", "Радио «Удача», ночной выпуск! Для самых упорных — специальный розыгрыш в задней комнате!" } },
        { "radio.back_intro_2",   new[] { "The rules are simple: pull the lever, catch the luck. And no peeking at the dice. Everyone peeks.", "Правила простые: дёрни рычаг — поймай удачу. И не подглядывайте за костями. Все подглядывают." } },
        { "radio.back_ad_tokens", new[] { "Out of tokens? The change booth never sleeps! Five for one — a bargain, if you think about it. Don't think about it.", "Кончились жетоны? Разменная касса работает круглосуточно! Пять за один — выгодно, если подумать. Не думайте." } },
        { "radio.back_rating",    new[] { "Our ratings are climbing tonight! Thank you, contestant — I mean, dear listener.", "Наши рейтинги сегодня растут! Спасибо, участник — то есть, дорогой слушатель." } },
        { "radio.react_dice",     new[] { "Rumor has it one of the dice in the back room has a favorite number. Rumors, rumors…", "Ходят слухи, что у одного из кубиков в задней комнате есть любимое число. Слухи, слухи…" } },
        { "radio.react_ktoken",   new[] { "A golden token has left the booth! Someone is serious tonight.", "Золотой жетон покинул кассу! Кто-то сегодня настроен серьёзно." } },
        { "radio.react_siren",    new[] { "Oops! Wrong machine, wrong night. Don't worry, folks — losing builds character.", "Ой! Не тот автомат, не та ночь. Не переживайте, друзья, — проигрыш закаляет характер." } },
        { "radio.react_jackpot",  new[] { "JACKPOT! Our audience is on its feet! …I mean, our listeners. At home. Alone. Definitely.", "ДЖЕКПОТ! Наш зал аплодирует стоя! …То есть наши слушатели. Дома. Одни. Точно." } },
        // радио дома (комната 4)
        { "radio.home_intro_1",   new[] { "Good morning, dear listeners! Lucky Radio wishes you a wonderful morning at home. No debts, no worries — just you and your cozy kitchen!", "Доброе утро, дорогие слушатели! Радио «Удача» желает вам чудесного утра дома. Ни долгов, ни забот — только вы и ваша уютная кухня!" } },
        { "radio.home_intro_2",   new[] { "Today is a perfect day to start everything over. Isn't it nice to be home? Look around — everything's just where you left it.", "Сегодня идеальный день, чтобы начать всё сначала. Приятно быть дома, правда? Оглянитесь — всё лежит там, где вы оставили." } },
        { "radio.home_ad",        new[] { "Our sponsor reminds you: there's no place like home. Especially if someone built it for you.", "Наш спонсор напоминает: нет места лучше дома. Особенно если его для вас построили." } },
        { "radio.home_tip",       new[] { "Housekeeping tip of the day: don't eat the fruit in the bowl. Just admire it.", "Хозяйственный совет дня: не ешьте фрукты из вазы. Просто любуйтесь." } },
        { "hero.room4_wake1",     new[] { "…Sunlight. A pillow. My own bed?", "…Солнце. Подушка. Моя кровать?" } },
        { "hero.room4_wake2",     new[] { "Was it all a dream?..", "Это был сон?.." } },
        { "hero.room4_wake3",     new[] { "My apartment. Everything's in its place. Too much in its place.", "Моя квартира. Всё на своих местах. Слишком на своих местах." } },
        { "radio.music",        new[] { "And now, our hit of the week — \"Everything Will Be Fine\"! …Oh, the tape got chewed. Well, you get the idea.", "А теперь — хит недели, «Всё будет хорошо»! …Ой, кассету зажевало. Ну, вы поняли." } },

        // Мысли героя
        { "hero.wake_1",        new[] { "My head is splitting… Where am I?", "Голова раскалывается… Где я?" } },
        { "hero.wake_2",        new[] { "A chain on my leg. Great. So they found me after all.", "Цепь на ноге. Отлично. Значит, всё-таки нашли." } },
        { "hero.cabinet",       new[] { "A key… That easy? Who keeps the key to a chain in a cabinet with a code lock?", "Ключ… Неужели так просто? Кто вообще хранит ключ от цепи в шкафу с кодом?" } },
        { "hero.key",           new[] { "Free. Well, almost.", "Свободен. Ну, почти." } },
        { "hero.lights",        new[] { "A card behind a lever. Somebody really likes hide-and-seek.", "Карта за рычагом. Кто-то очень любит прятки." } },
        { "hero.clock",         new[] { "A stash inside a clock… This isn't a cell, it's some kind of quest.", "Тайник в часах… Это не камера, а какой-то квест." } },
        { "hero.door",          new[] { "It opened. Too easy. Do they actually want me to get out?", "Открылась. Слишком просто. Они что, хотят, чтобы я вышел?" } },
        { "hero.card",          new[] { "King of spades. Somebody left it here just for me.", "Король пик. Его оставили здесь специально для меня." } },
        { "hero.forgot_card",   new[] { "Wait. That card back there… I shouldn't leave it.", "Стоп. Та карта… Не стоит её оставлять." } },

        // Комната 2 — казино «Золотой туз»
        { "casino.sign",        new[] { "GOLDEN ACE", "ЗОЛОТОЙ ТУЗ" } },
        { "casino.welcome",     new[] { "Welcome\nback!", "Добро пожаловать\nобратно!" } },
        { "hero.casino_1",      new[] { "No… That's impossible. It's the same hall.", "Это невозможно… Это же тот самый зал." } },
        { "hero.casino_2",      new[] { "Everything's exactly like that night. Too exactly.", "Всё точь-в-точь как в ту ночь. Слишком точно." } },

        // Комната 3 — задняя комната «Золотого туза»
        { "hero.room3_wake1",   new[] { "Dark again… What is this place?", "Опять темнота… Где я теперь?" } },
        { "hero.room3_wake2",   new[] { "The back room. I came here when the chips ran out.", "Задняя комната. Сюда я пошёл, когда кончились фишки." } },
        { "hero.room3_1",       new[] { "Slot machines… I fed my last tokens into them.", "Автоматы… Я скормил им последние жетоны." } },
        { "hero.room3_door",    new[] { "Locked. Of course.", "Заперто. Кто бы сомневался." } },
        { "room3.jackpot",      new[] { "JACKPOT OF THE DAY", "ДЖЕКПОТ ДНЯ" } },
        { "room3.rating",       new[] { "CONTESTANT #7\nRATING 82%", "УЧАСТНИК №7\nРЕЙТИНГ 82%" } },
        { "room3.change",       new[] { "CHANGE", "РАЗМЕН" } },
        { "room3.slots",        new[] { "SLOTS", "АВТОМАТЫ" } },
        { "room3.rating_f",     new[] { "CONTESTANT #7\nRATING {0}%", "УЧАСТНИК №7\nРЕЙТИНГ {0}%" } },
        { "room3.thanks",       new[] { "Thank you\nfor playing!", "Спасибо\nза участие!" } },
        { "slot.sym_7",         new[] { "seven", "семёрка" } },
        { "slot.sym_bar",       new[] { "BAR", "BAR" } },
        { "slot.sym_cherry",    new[] { "cherry", "вишня" } },
        { "slot.sym_bell",      new[] { "bell", "колокол" } },
        { "slot.sym_lemon",     new[] { "lemon", "лимон" } },
        { "slot.sym_clover",    new[] { "clover", "клевер" } },
        { "slot.sym_diamond",   new[] { "diamond", "бубна" } },
        { "slot.sym_crown",     new[] { "crown", "корона" } },
        { "hint.tokens",        new[] { "Tokens: {0}", "Жетонов: {0}" } },
        { "hero.jackpot_seen",  new[] { "Jackpot of the day… One symbol, and it's gone. Will it show the rest later?", "Джекпот дня… Один символ — и погас. Остальные покажут потом?" } },
        { "hero.tokens_floor",  new[] { "Tokens on the floor. Someone lost here before me.", "Жетоны на полу. Кто-то проигрывал здесь до меня." } },
        { "hero.exchange_need", new[] { "The change window. {0} tokens for one… I have {1}.", "Окошко размена. {0} жетонов за один… А у меня {1}." } },
        { "hero.exchange_in",   new[] { "Five tokens into the slot… The shutter twitched.", "Пять жетонов в щель… Шторка дёрнулась." } },
        { "hero.exchange_take", new[] { "Something's glinting in the tray.", "В лотке что-то блестит." } },
        { "hero.exchange_done", new[] { "The booth has nothing more for me.", "Касса больше ничего не даёт." } },
        { "hero.ktoken",        new[] { "A gold token. A letter on the back — \"K\". Mr. K's token.", "Золотой жетон. На обороте буква «К». Жетон господина К." } },
        { "note.ktoken",        new[] { "Gold token \"K\"", "Золотой жетон «К»" } },
        { "note.ktoken.text",   new[] { "A heavy gold token, an ace on one side and the letter K on the other.\n\nThe change booth gave it for five ordinary ones.", "Тяжёлый золотой жетон: с одной стороны туз, с другой — буква «К».\n\nКасса выдала его за пять обычных." } },
        { "hero.slot_almost",   new[] { "Those symbols… The lamps flashed and died. As if it wanted a different token.", "Те самые символы… Лампы мигнули и погасли. Будто автомат ждал другой жетон." } },
        { "hero.slot_siren",    new[] { "A siren?! Wrong machine!", "Сирена?! Не тот автомат!" } },
        { "hero.slot_burned",   new[] { "All my tokens are gone. Mistakes cost a lot here.", "Все жетоны сгорели. Ошибаться здесь дорого." } },
        { "room3.everyone_wins", new[] { "EVERYONE\nWINS HERE", "ЗДЕСЬ\nВЫИГРЫВАЕТ КАЖДЫЙ" } },
        { "room3.exchange",     new[] { "CHANGE  5 → 1", "РАЗМЕН  5 → 1" } },
        { "room3.participants", new[] { "CONTESTANTS OF THE WEEK", "УЧАСТНИКИ НЕДЕЛИ" } },
        { "room3.participant_n", new[] { "No. {0}", "№{0}" } },
        { "hero.participants",  new[] { "Contestants of the week… All six crossed out. And the seventh is me.", "Участники недели… Все шесть перечёркнуты. А седьмой — я." } },
        { "hero.guard",         new[] { "Another dummy. And its eyes are watching me too.", "Ещё один манекен. И глаза у него тоже следят." } },
        { "hint.seat_slot",     new[] { "Slot machine: click it with a token to pull the lever,\nthen click again to stop each reel.\n[Space] — stand up", "Автомат: клик с жетоном — рычаг,\nдальше каждый клик останавливает барабан.\n[Пробел] — встать" } },
        { "hint.slot_stop",     new[] { "Click the machine to stop the next reel", "Клик по автомату — остановить следующий барабан" } },
        { "hero.dice_first",    new[] { "Five dice. Ordinary ones… by the look of them.", "Пять кубиков. Обычные… на вид." } },
        { "hero.dice_notice",   new[] { "One of these dice keeps showing the same thing. Too often.", "Один из кубиков всё время показывает одно и то же. Слишком часто." } },
        { "hero.tokens_cup",    new[] { "My tokens. The same cup I had that night.", "Мои жетоны. Тот самый стаканчик из той ночи." } },
        { "hero.tokens_cup_empty", new[] { "Empty.", "Пусто." } },
        { "hero.tokens_booth",  new[] { "Tokens in the change tray. Nobody behind the glass.", "Жетоны в лотке кассы. А за стеклом никого." } },
        { "hero.tokens_refill", new[] { "The shutter went up — more tokens. Someone's watching me play.", "Шторка поднялась — и снова жетоны. Кто-то смотрит, как я играю." } },
        { "hero.slot_notokens", new[] { "No tokens left.", "Жетоны кончились." } },
        { "hero.slot_lose1",    new[] { "Nothing. Just like that night.", "Ничего. Как в ту ночь." } },
        { "hero.slot_lose2",    new[] { "Missed. The reels don't wait.", "Мимо. Барабаны не ждут." } },
        { "hero.slot_three",    new[] { "Three in a row — and not a sound. Wrong symbols.", "Три в ряд — и ни звука. Не те символы." } },
        { "hero.slot_wrong_machine", new[] { "The right symbols… and nothing. Wrong machine.", "Те самые символы… и ничего. Не тот автомат." } },
        { "hero.slot_jackpot",  new[] { "Jackpot! …No money. A postcard?", "Джекпот! …Денег нет. Открытка?" } },
        { "hero.slot_paid",     new[] { "It's already paid out. Everything it had.", "Он уже выплатил. Всё, что было." } },
        { "hero.slot_enough",   new[] { "Enough. I've got what I came for.", "Хватит. Я получил, что нужно." } },
        { "hero.room3_card",    new[] { "King of diamonds. They paid me with a card again.", "Король бубен. Мне снова заплатили картой." } },
        { "hero.booth_locked",  new[] { "Bars, glass — and nobody inside. The door won't budge.", "Решётка, стекло — и никого. Дверь не поддаётся." } },
        { "hero.booth_open",    new[] { "The booth door opened. Now they're letting me through.", "Дверь кассы открылась. Теперь меня пропускают." } },
        { "note.waybill",       new[] { "Waybill", "Накладная" } },
        { "note.waybill.text",  new[] {
            "WAYBILL — BATCH No. 3\nFor: hall 3 (back room)\n\nDice, red — 5 pcs.\n<i>one of them weighted</i>\nTokens — 1 bag\nPostcards \"Thank you for playing!\" — 1 pack\n\nWhatever the weighted one shows — that machine pays.\n\n<i>Received:</i> ______   — K.",
            "НАКЛАДНАЯ — ПАРТИЯ №3\nКуда: зал 3 (задняя комната)\n\nКости красные — 5 шт.\n<i>одна с утяжелением</i>\nЖетоны — 1 мешок\nОткрытки «Спасибо за участие!» — 1 пачка\n\nСколько покажет утяжелённая — тот автомат и платит.\n\n<i>Принял:</i> ______   — К." } },
        { "note.receipt",       new[] { "Change booth receipt", "Чек разменной кассы" } },
        { "note.receipt.text",  new[] {
            "CHANGE — \"GOLDEN ACE\"\n\nTokens issued: 40\nPaid: —\n<b>Credit: Mr. K.</b>\n\nThe house always gets its money back.",
            "РАЗМЕН — «ЗОЛОТОЙ ТУЗ»\n\nВыдано жетонов: 40\nОплачено: —\n<b>Кредит: господин К.</b>\n\nЗаведение всегда получает своё." } },
        { "note.participant3",  new[] { "A crumpled note", "Скомканная записка" } },
        { "note.participant3.text", new[] {
            "If the machine gave you a postcard — they still need you.\nIf it gave you money — run.\n\nI got money.",
            "Если автомат выдал открытку — ты им ещё нужен.\nЕсли выдал деньги — беги.\n\nМне выдал деньги." } },
        { "note.thanks",        new[] { "Postcard", "Открытка" } },
        { "note.thanks.text",   new[] {
            "THANK YOU FOR PLAYING!\n\nOn the back, in pencil:\n<i>Two more to go. Smile — you're doing great.</i>",
            "СПАСИБО ЗА УЧАСТИЕ!\n\nНа обороте карандашом:\n<i>Осталось две. Улыбайтесь — у вас отлично получается.</i>" } },

        // Вступительная катсцена
        { "intro.1",            new[] { "The last stack. Everything I have left.", "Последняя стопка. Всё, что у меня осталось." } },
        { "intro.2",            new[] { "Come on… Seventeen. Just once.", "Ну же… Семнадцать. Хоть раз." } },
        { "intro.3",            new[] { "Twenty-five. Right next to it.", "Двадцать пять. Совсем рядом." } },
        { "intro.4",            new[] { "That wasn't my money. It was Mr. K's money.", "Это были не мои деньги. Это были деньги господина К." } },
        { "intro.5",            new[] { "They're already here.", "Они уже здесь." } },
        { "intro.6",            new[] { "Wait! I'll pay it all back! I swear!", "Подождите! Я всё верну! Клянусь!" } },
        { "intro.skip",         new[] { "[Space] — skip", "[Пробел] — пропустить" } },

        // Бар: «Что я пил в ту ночь?»
        { "casino.menu",        new[] { "Cocktail menu", "Меню коктейлей" } },
        { "casino.menu_sign",   new[] { "COCKTAILS", "КОКТЕЙЛИ" } },
        { "bar.menu_line",      new[] { "<b>{0}</b> — {1} ........ ${2}", "<b>{0}</b> — {1} ........ ${2}" } },
        { "note.bill",          new[] { "Bar bill", "Счёт из бара" } },
        { "note.bill.text",     new[] {
            "GOLDEN ACE — BAR\nTable {0}\n\nDrinks: {1}\nTotal: <i>(the numbers are soaked in whisky)</i>\n\n\"Put it on Mr. K's tab.\"",
            "«ЗОЛОТОЙ ТУЗ» — БАР\nСтолик {0}\n\nНапитков: {1}\nИтого: <i>(цифры залиты виски)</i>\n\n«Запишите на господина К.»" } },
        { "hero.glass",         new[] { "{0}. Did I drink this that night?", "{0}. Это я пил в ту ночь?" } },

        // Блэкджек: «Последняя раздача»
        { "bj.hit",             new[] { "HIT", "ЕЩЁ" } },
        { "bj.stand",           new[] { "STAND", "ХВАТИТ" } },
        { "bj.rules",           new[] { "BLACKJACK PAYS 3 TO 2 · DEALER MUST STAND ON 17", "БЛЭКДЖЕК 3 К 2 · ДИЛЕР ОСТАНАВЛИВАЕТСЯ НА 17" } },
        { "hero.bj_shoe",       new[] { "The top card in the shoe… something's scratched on its back.", "Верхняя карта в шузе… На рубашке что-то нацарапано." } },
        { "hero.bj_win21",      new[] { "Twenty-one… That night I was never this lucky.", "Двадцать одно… В ту ночь мне так не везло." } },
        { "hero.bj_win",        new[] { "I won… That night luck wasn't on my side.", "Выиграл… В ту ночь удача была не на моей стороне." } },
        { "hero.bj_win_stand",  new[] { "The dealer busted. That night I took a card — and lost everything.", "Дилер перебрал. А в ту ночь я взял карту — и спустил всё." } },
        { "hero.bj_bust",       new[] { "Bust. Just like that night.", "Перебор. Как в ту ночь." } },
        { "hero.bj_lose",       new[] { "The dealer wins. Again.", "Дилер выиграл. Опять." } },
        { "hero.bj_redeal",     new[] { "The cards are dealt again. By themselves.", "Карты снова розданы. Сами собой." } },
        { "hero.bj_chip",       new[] { "A chip. One bet — one chance.", "Фишка. Одна ставка — один шанс." } },
        { "casino.chip",        new[] { "Golden Ace chip", "Фишка «Золотой туз»" } },
        { "casino.chip.text",   new[] {
            "A red chip, heavy, with a golden ace in the center.\nEngraved on the back: \"For Mr. K's guest.\"",
            "Красная фишка, тяжёлая, в центре золотой туз.\nНа обороте гравировка: «Гостю господина К.»" } },

        // Кадр с камеры, рулетка, касса
        { "hero.cctv",          new[] { "Camera 03… That's me. My chips are on the {0}.", "Камера 03… Это же я. Мои фишки — на {0}." } },
        { "dozen.1",            new[] { "first dozen, 1 to 12", "первой дюжине, от 1 до 12" } },
        { "dozen.2",            new[] { "second dozen, 13 to 24", "второй дюжине, от 13 до 24" } },
        { "dozen.3",            new[] { "third dozen, 25 to 36", "третьей дюжине, от 25 до 36" } },
        { "hero.rl_nochip",     new[] { "I've got nothing to bet with.", "Мне нечего ставить." } },
        { "hero.rl_nobet",      new[] { "First the bet. Then the lever.", "Сначала ставка. Потом рычаг." } },
        { "hero.rl_bet",        new[] { "On {0}. Like that night…", "На {0}. Как в ту ночь…" } },
        { "hero.rl_win",        new[] { "I… won? For the first time in my life.", "Я… выиграл? Впервые в жизни." } },
        { "hero.rl_lose",       new[] { "{0}. Missed. The chip's gone… and the blackjack table deals again.", "{0}. Мимо. Фишки больше нет… А за блэкджеком снова раздают." } },
        { "hero.rl_card",       new[] { "The king of hearts. Two kings now.", "Червовый король. Уже два короля." } },
        { "hero.cashier_locked",new[] { "The cashier's closed. No winnings — no entry.", "Касса закрыта. Без выигрыша сюда не пускают." } },
        { "hero.cashier_open",  new[] { "The cashier's door opened. By itself.", "Дверь кассы открылась. Сама." } },
        { "hero.casino_wake1",  new[] { "Light… Where am I? I was just in the corridor.", "Свет… Где я? Я же только что был в коридоре." } },
        { "hero.casino_wake2",  new[] { "How did I get here?..", "Как я тут оказался?.." } },
        { "hero.casino_door",   new[] { "Locked. I didn't come in through here… did I?", "Заперто. Я ведь не входил через эту дверь… или входил?" } },
        { "hint.seat_roulette", new[] { "Roulette: click a number to place your chip, then pull the croupier's lever.\n[Space] — stand up", "Рулетка: клик по номеру — поставить фишку, потом дёрни рычаг крупье.\n[Пробел] — встать" } },
        { "hint.seat_blackjack",new[] { "Blackjack: HIT — take a card, STAND — stop.\n[Space] — stand up", "Блэкджек: ЕЩЁ — взять карту, ХВАТИТ — остановиться.\n[Пробел] — встать" } },
        { "hint.seat_bar",      new[] { "Bar: click the glasses and read the cocktail menu.\n[Space] — stand up", "Бар: кликай по бокалам и почитай меню коктейлей.\n[Пробел] — встать" } },
        { "hint.seat",          new[] { "[Space] — stand up", "[Пробел] — встать" } },
        { "casino.cashier",     new[] { "CASHIER", "КАССА" } },
        { "note.journal",       new[] { "Croupier's log", "Журнал крупье" } },
        { "note.journal.text",  new[] {
            "Table 3. Night shift.\n\n02:10 — client K. lost his stake. Credit approved by Mr. K.\n02:55 — lost again. Credit approved.\n03:30 — client asks for \"the last one\". Approved.\n03:46 — last bet.\n\n<i>Do not stop the client. Orders from above.</i>",
            "Стол 3. Ночная смена.\n\n02:10 — клиент К. проиграл ставку. Кредит одобрен господином К.\n02:55 — снова проигрыш. Кредит одобрен.\n03:30 — клиент просит «последнюю». Одобрено.\n03:46 — последняя ставка.\n\n<i>Клиента не останавливать. Распоряжение сверху.</i>" } },
        { "note.jacket",        new[] { "Note in the jacket pocket", "Записка в кармане пиджака" } },
        { "note.jacket.text",   new[] {
            "It's not my handwriting.\n\n\"They let me win here.\nDon't trust the win.\nIt's not a reward. It's a shot for the camera.\"",
            "Почерк не мой.\n\n«Здесь они дали мне выиграть.\nНе верь выигрышу.\nЭто не награда. Это кадр.»" } },

        { "glass.Highball",     new[] { "a tall highball glass", "высокий стакан-хайбол" } },
        { "glass.Rocks",        new[] { "a low rocks glass", "низкий стакан-рокс" } },
        { "glass.Martini",      new[] { "a cone cocktail glass", "коктейльный бокал-конус" } },
        { "glass.Wine",         new[] { "a wine glass", "винный бокал" } },
        { "glass.Flute",        new[] { "a champagne flute", "узкий бокал-флюте" } },
        { "glass.Coupe",        new[] { "a wide coupe", "широкая чаша-купе" } },
        { "glass.Shot",         new[] { "a shot glass", "стопка" } },
        { "glass.Mug",          new[] { "a beer mug", "пивная кружка" } },

        { "garnish.Olive",      new[] { "olive", "оливка" } },
        { "garnish.Lemon",      new[] { "lemon slice", "долька лимона" } },
        { "garnish.Cherry",     new[] { "cherry", "вишня" } },
        { "garnish.Umbrella",   new[] { "paper umbrella", "бумажный зонтик" } },
        { "garnish.Mint",       new[] { "mint", "мята" } },
        { "garnish.Ice",        new[] { "ice", "лёд" } },
        { "garnish.Straw",      new[] { "straw", "трубочка" } },

        { "drink.martini",      new[] { "Dry Martini", "Сухой мартини" } },
        { "drink.cosmo",        new[] { "Cosmopolitan", "Космополитен" } },
        { "drink.oldfashioned", new[] { "Old Fashioned", "Олд фэшн" } },
        { "drink.whisky",       new[] { "Whisky on the rocks", "Виски со льдом" } },
        { "drink.mojito",       new[] { "Mojito", "Мохито" } },
        { "drink.lagoon",       new[] { "Blue Lagoon", "Голубая лагуна" } },
        { "drink.gintonic",     new[] { "Gin & Tonic", "Джин-тоник" } },
        { "drink.longisland",   new[] { "Long Island", "Лонг-Айленд" } },
        { "drink.champagne",    new[] { "Champagne", "Шампанское" } },
        { "drink.wine",         new[] { "Red wine", "Красное вино" } },
        { "drink.tequila",      new[] { "Tequila shot", "Текила" } },
        { "drink.manhattan",    new[] { "Manhattan", "Манхэттен" } },
        { "drink.daiquiri",     new[] { "Daiquiri", "Дайкири" } },
        { "drink.beer",         new[] { "Draft beer", "Разливное пиво" } },
    };

    public static string T(string key)
    {
        if (string.IsNullOrEmpty(key)) return "";
        if (table.TryGetValue(key, out var v)) return v[(int)Language];
        return key;
    }

    public static string F(string key, params object[] args)
    {
        return string.Format(T(key), args);
    }

    public static void SetLanguage(GameLanguage language)
    {
        if (Language == language) return;
        Language = language;
        Changed?.Invoke();
    }

    public static string LanguageName(GameLanguage language)
    {
        return language == GameLanguage.Russian ? "Русский" : "English";
    }
}
