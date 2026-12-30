using System.Collections.Generic;
using System.Globalization;

namespace TslGameTrim
{
    /// <summary>Interface texts. To add a language, add a column and its code to Languages.</summary>
    public static class Strings
    {
        public static readonly string[] Languages = { "en", "ru" };
        private static int column;

        public static void Use(string language)
        {
            if (language == "auto") language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            column = System.Math.Max(0, System.Array.IndexOf(Languages, language));
        }

        public static string T(string key, params object[] args)
        {
            string s = Table[key][column];
            return args.Length == 0 ? s : string.Format(s, args);
        }

        private static readonly Dictionary<string, string[]> Table = new Dictionary<string, string[]>
        {
            { "subtitle",   new[] { "Closes the leftover helper process of the game", "Закрывает лишний процесс игры" } },
            { "nogame",     new[] { "Waiting for the game to start", "Жду запуска игры" } },
            { "loading",    new[] { "The game is loading", "Игра загружается" } },
            { "waiting",    new[] { "Helper found, closing in {0} s", "Найден лишний процесс, закрою через {0} с" } },
            { "settling",   new[] { "Waiting for loading to finish", "Жду окончания загрузки" } },
            { "watching",   new[] { "All good, no extra process", "Всё в порядке, лишних процессов нет" } },
            { "stopped",    new[] { "Stopped until the next game launch", "Остановлено до следующего запуска игры" } },
            { "paused",     new[] { "Paused", "Пауза" } },
            { "closenow",   new[] { "Close now", "Закрыть сейчас" } },
            { "pause",      new[] { "Pause", "Приостановить" } },
            { "settings",   new[] { "Settings...", "Настройки..." } },
            { "openlog",    new[] { "Open log", "Открыть лог" } },
            { "exit",       new[] { "Exit", "Выход" } },
            { "delay",      new[] { "Pause after the game has loaded", "Пауза после загрузки игры" } },
            { "delayhint",  new[] { "Choose a longer pause on a slow PC", "На слабом компьютере лучше поставить больше" } },
            { "gamemin",    new[] { "Game counts as loaded from", "Игра считается загруженной от" } },
            { "smallmax",   new[] { "Extra process is smaller than", "Лишний процесс меньше" } },
            { "language",   new[] { "Language", "Язык" } },
            { "auto",       new[] { "Same as Windows", "Как в Windows" } },
            { "autostart",  new[] { "Start with Windows", "Запускать вместе с Windows" } },
            { "notify",     new[] { "Show notifications", "Показывать уведомления" } },
            { "log",        new[] { "Keep a log", "Вести лог" } },
            { "save",       new[] { "Save", "Сохранить" } },
            { "cancel",     new[] { "Cancel", "Отмена" } },
            { "remove",     new[] { "Remove program...", "Удалить программу..." } },
            { "donate",     new[] { "Support the project", "Поддержать проект" } },
            { "donateurl",  new[] { "https://app.lava.top/products/9632184a-2d1f-4216-9f99-16419bec3c95/51a44e8b-2345-4471-9d82-011fc63f6ef1?currency=USD",
                                    "https://app.lava.top/products/9632184a-2d1f-4216-9f99-16419bec3c95/51a44e8b-2345-4471-9d82-011fc63f6ef1?currency=RUB" } },
            { "removeask",  new[] { "Remove TslGameTrim from this computer?\n\nAutostart, settings, the log and the copy in Program Files will be deleted.",
                                    "Удалить TslGameTrim с компьютера?\n\nБудут удалены автозапуск, настройки, лог и копия в Program Files." } },
            { "updateask",  new[] { "Another version of TslGameTrim is installed. Replace it with this one?",
                                    "Установлена другая версия TslGameTrim. Заменить её этой?" } },
            { "sec",        new[] { "{0} s", "{0} с" } },
            { "mb",         new[] { "{0} MB", "{0} МБ" } },
            { "closed",     new[] { "Extra process closed ({0} MB)", "Лишний процесс закрыт ({0} МБ)" } },
            { "failed",     new[] { "Could not close the process: {0}", "Не удалось закрыть процесс: {0}" } },
            { "nothing",    new[] { "Nothing to close: no extra process, or the game is still loading",
                                    "Закрывать нечего: лишнего процесса нет или игра ещё загружается" } },
            { "longer",     new[] { "The game exited right after the cleanup. The pause is now {0} s.",
                                    "Игра закрылась сразу после очистки. Пауза увеличена до {0} с." } },
            { "error",      new[] { "Something went wrong: {0}", "Произошла ошибка: {0}" } }
        };
    }
}
