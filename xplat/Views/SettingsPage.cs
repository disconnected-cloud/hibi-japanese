using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using RadioButton = Matsubakira.Compat.RadioButton;
using CheckBox = Matsubakira.Compat.CheckBox;
using ToggleButton = Matsubakira.Compat.ToggleButton;
using Matsubakira.Controls;
using Matsubakira.Services;

namespace Matsubakira.Views;

public sealed partial class SettingsPage : UserControl, IPage
{
    public string Title => _only == null ? "Настройки" : Tabs.First(t => t.key == _only).title;
    bool _confirmReset;

    /// <summary>Телефон: страница одного раздела настроек (на корне — только список разделов).</summary>
    readonly string? _only;
    public SettingsPage() { }
    public SettingsPage(string only) => _only = only;

    // на телефоне нет микрофонной модели — этот раздел не показываем
    static IEnumerable<(string key, string icon, string title, string sub)> VisibleTabs => U.Phone
        ? Tabs.Select(t => t.key switch { "voice" => (t.key, t.icon, t.title, "Голос телефона, кэш"), "data" => (t.key, t.icon, t.title, "Копия, место"), "learn" => (t.key, t.icon, t.title, "Цель, темп, подсказки"), _ => t })
        : Tabs;


    internal static string _tab = "learn";

    static readonly (string key, string icon, string title, string sub)[] Tabs =
    {
        ("learn", "target", "Обучение", "Цель, темп, говорение"),
        ("voice", "voice", "Голос и озвучка", "Голоса, VOICEVOX"),
        ("mic", "mic", "Микрофон", "Проверка, распознавание"),
        ("look", "palette", "Оформление", "Тема, цвет, масштаб"),
        ("notify", "bell", "Уведомления", "Напоминания, слово дня"),
        ("data", "storage", "Данные", "Копия, место, обновления"),
        ("awards", "trophy", "Достижения", "Награды за учёбу"),
        ("about", "info", "О программе", "Отзывы, лицензии"),
    };

    public void OnShown()
    {
        if (U.Phone) { PhoneShown(); return; }
        var root = new StackPanel { MaxWidth = 1080, HorizontalAlignment = HorizontalAlignment.Left };
        root.Children.Add(U.Header("設", "Настройки", "Всё, что можно настроить под себя — по разделам"));

        var tabs = new StackPanel();
        foreach (var (key, icon, title, sub) in Tabs)
        {
            bool on = key == _tab;
            var g = U.Cols("auto", "*");
            g.Children.Add(Art.Icon(icon, 34).CenterV());
            g.Children.Add(U.Stack(U.T(title, "H3", 14, U.B(on ? "Text" : "Muted")), U.T(sub, "Muted", 12)).CenterV().M(12, 0, 0, 0).Col(1));
            var item = new Border
            {
                Child = g, Padding = new Thickness(10, 8), Margin = new Thickness(0, 0, 0, 4), CornerRadius = new CornerRadius(14), Cursor = Cursors.Hand,
                Background = on ? U.B("AccentSoft") : Brushes.Transparent, BorderBrush = on ? U.B("Stroke") : Brushes.Transparent, BorderThickness = new Thickness(1),
            };
            var k = key;
            item.PointerEntered += (_, _) => { if (k != _tab) item.Background = U.B("SelectedTint"); };
            item.PointerExited += (_, _) => { if (k != _tab) item.Background = Brushes.Transparent; };
            item.OnClick(() => { _tab = k; OnShown(); });
            tabs.Children.Add(item);
        }

        var body = new StackPanel();
        foreach (var c in Build(_tab)) body.Children.Add(c);
        var layout = U.Cols("250", "28", "*");
        layout.Children.Add(tabs);
        layout.Children.Add(body.Col(2));
        root.Children.Add(layout);
        Content = U.Page(root);
        Anim.Stagger(body, 40);
    }

    /// <summary>Телефон: список разделов строками под палец; раздел — отдельным экраном с «Назад».</summary>
    void PhoneShown()
    {
        var root = new StackPanel();
        if (_only != null)
        {
            foreach (var c in Build(_only)) root.Children.Add(c);
            Content = U.Page(root);
            return;
        }
        foreach (var (key, icon, title, sub) in VisibleTabs)
        {
            var g = U.Cols("auto", "*", "auto");
            g.Children.Add(Art.Icon(icon, 40).CenterV());
            g.Children.Add(U.Stack(U.T(title, "H3", 16), U.T(sub, "Muted", 13)).CenterV().M(14, 0, 8, 0).Col(1));
            g.Children.Add(Art.Glyph("back", 18, U.B("Faint")).Also(x => x.RenderTransform = new ScaleTransform(-1, 1)).CenterV().Col(2));
            var k = key;
            root.Children.Add(new Border { Classes = { "Card" }, Child = g, Padding = new Thickness(14, 12), Margin = new Thickness(0, 0, 0, 8) }.OnClick(() => Shell.Open(new SettingsPage(k))));
        }
        root.Children.Add(U.T($"Hibi {Updater.Current.ToString(3)} для Android", "Muted", 12).Center().M(0, 12, 0, 0));
        Content = U.Page(root);
    }

    IEnumerable<Control> Build(string tab)
    {
        var p = ProgressStore.P;
        switch (tab)
        {
            case "learn":
                yield return Section("Дневная цель", "Сколько XP набирать в день. 50 XP ≈ 15 минут занятий.",
                    Choice(new[] { 20, 50, 100, 150 }, p.DailyGoal, v => p.DailyGoal = v, v => $"{v} XP"));
                yield return Section("Надёжность памяти", "Какую долю карточек ты должен помнить к моменту повторения. Выше — повторений больше, зато забываешь реже.",
                    Choice(new[] { 85, 90, 95 }, (int)Math.Round(p.Retention * 100), v => p.Retention = v / 100.0, v => v switch { 85 => "85 % — меньше повторений", 90 => "90 % — стандарт", _ => "95 % — максимум" }));
                yield return Section("Новых слов за раз", "Сколько новых слов показывать в одном уроке-знакомстве.",
                    Choice(new[] { 5, 10, 15, 20 }, p.NewPerSession, v => p.NewPerSession = v, v => v.ToString()));
                yield return Section("Проверка произношения", "Лёгкая — как в Duolingo: засчитывается, если фразу можно понять. Строгая — для отработки акцента.",
                    U.Stack(ChoiceS(new[] { "easy", "normal", "strict" }, p.SpeechMode, v => { p.SpeechMode = v; OnShown(); }, v => v switch { "easy" => "Лёгкая", "normal" => "Обычная", _ => "Строгая" }),
                        U.T(p.SpeechMode switch
                        {
                            "easy" => "Порог зачёта 55 из 100. Интонация не снижает балл, подробный разбор — по кнопке.",
                            "normal" => "Порог зачёта 70. Учитываются звуки, интонация и ритм.",
                            _ => "Порог зачёта 82. Для тех, кто хочет звучать как носитель.",
                        }, "Muted", 12.5).M(0, 10, 0, 0)));
                yield return Section("Подсказки на карточках", null, U.Stack(
                    Toggle("Показывать ромадзи (латиницу)", p.ShowRomaji, v => p.ShowRomaji = v),
                    Toggle("Автоматически озвучивать слова", p.AutoSpeak, v => p.AutoSpeak = v),
                    Toggle("Тихий режим: без звука и микрофона (только текстовые задания)", p.QuietMode, v => p.QuietMode = v)));
                if (OperatingSystem.IsWindows() && !U.Phone)
                    yield return Section("Всплывающий словарь", "Выдели японский текст в любой программе — браузере, PDF, игре, Telegram — и нажми сочетание: рядом с курсором всплывёт разбор по словам с чтением, переводом, озвучкой и кнопкой «в карточки». Ничего не выделено — разберу японский текст из буфера обмена. Работает, даже когда Hibi свёрнута в трей.",
                        PopupDictBlock());
                break;

            case "voice":
                if (U.Phone)
                {
                    yield return Section("Голос", "Порядок: VOICEVOX (если установлен), затем синтез речи телефона (Google, Samsung). Каждая фраза запоминается: второй раз звучит мгновенно и без интернета.", PhoneVoiceBlock());
                    yield return Section("Офлайн-голоса VOICEVOX", "Нейросетевые японские голоса без интернета — звучат живее голоса телефона. При публикации озвучки указывай «VOICEVOX:имя персонажа».", VoicevoxBlock());
                    break;
                }
                yield return Section("Голоса", "Вся озвучка работает без интернета. Порядок: VOICEVOX, затем системный голос.", VoiceBlock());
                yield return Section("Офлайн-голоса VOICEVOX", "Бесплатный японский синтез без интернета. Отобраны чёткие голоса с ровной дикцией, а звук чистится: без гула, щелчков и придыхания. У каждого персонажа свои условия: при публикации озвучки указывай «VOICEVOX:имя персонажа».", VoicevoxBlock());
                break;

            case "mic":
                yield return Section("Микрофон", $"Режим: {(p.MicMode == "auto" ? $"авто-стоп после паузы {p.MicPause:0.0} с" : "ручная остановка")}.",
                    U.Btn("Проверка и настройка микрофона", () => Shell.Open(new MicCheckPage()), "", "").Also(b => b.HorizontalAlignment = HorizontalAlignment.Left));
                yield return SpeechUi.ModelCard(OnShown).M(0, 0, 0, 16);
                if (Asr.Ready)
                    yield return Section("Модель распознавания", "«Точная» — лучшая по замерам, «Максимальная» (японская Kotoba-Whisper) медленнее и для мощных ПК, «Быстрая» — для слабых компьютеров. Переключение скачает выбранную модель. Модели обучены на речи носителей, поэтому оценка акцента приблизительная.",
                        Choice(Enumerable.Range(0, Asr.Models.Length).ToArray(), Math.Max(0, Array.FindIndex(Asr.Models, m => m.id == Asr.ModelId)), v => { ProgressStore.P.AsrModel = Asr.Models[v].id; _ = Asr.UnloadAsync(); OnShown(); }, v => Asr.Models[v].title));
                break;

            case "look":
                yield return Section("Тема", "Применяется после перезапуска.",
                    Choice(new[] { 3, 0, 2, 1 }, p.SystemTheme ? 3 : p.LightTheme ? 1 : p.NightTheme ? 2 : 0, v => { p.SystemTheme = v == 3; p.LightTheme = v == 1; p.NightTheme = v == 2; AskRestart(); }, v => v switch { 3 => U.Phone ? "Как в системе" : "Как в Windows", 0 => "Тёмная", 1 => "Светлая", _ => "Ночь" }));
                yield return Section("Маскот", null, Toggle("Показывать Википе-тан на главной", !p.HideMascot, v => p.HideMascot = !v));
                if (OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000) && !U.Phone)
                    yield return Section("Материал Mica", "Windows 11: сквозь боковое меню едва проступает цвет обоев рабочего стола — как в приложениях Windows. Применяется после перезапуска.",
                        Toggle("Боковое меню на Mica", p.Mica, v => { p.Mica = v; AskRestart(); }));
                var fonts = Enumerable.Range(0, App.JpFonts.Length).Where(i => App.FontInstalled(App.JpFonts[i].family)).ToArray();
                yield return Section("Шрифт японского текста", "«Учебник» — как в японских школьных прописях: формы знаков ближе к рукописным. Применяется после перезапуска.", U.Stack(
                    Choice(fonts, Math.Max(0, Array.FindIndex(App.JpFonts, f => f.name == p.JpFontName)), v => { p.JpFontName = App.JpFonts[v].name; AskRestart(); }, v => App.JpFonts[v].title),
                    U.Row(18, fonts.Select(i => (Control)new TextBlock
                    {
                        Text = "日本語 あア 字", FontSize = 20, Foreground = U.B("Text"),
                        FontFamily = App.JpFonts[i].family.Length > 0 ? new FontFamily(App.JpFonts[i].family) : U.R<FontFamily>("JpFont"),
                    }.Tip(App.JpFonts[i].title)).ToArray()).M(0, 12, 0, 0)));
                yield return Section("Размер японского текста", "Иероглифы и кана — крупнее или мельче, отдельно от остального интерфейса.",
                    Choice(new[] { 90, 100, 115, 130, 145 }, (int)Math.Round(p.JpScale * 100), v => { p.JpScale = v / 100.0; ProgressStore.Notify(); OnShown(); }, v => v + "%"));
                yield return Section("Высокий контраст", "Ярче текст, подписи и границы — легче читать на солнце и при слабом зрении. Применяется после перезапуска.",
                    Toggle("Включить высокий контраст", p.HighContrast, v => { p.HighContrast = v; AskRestart(); }));
                yield return Section("Акцентный цвет", null, Swatches());
                if (!U.Phone)
                yield return Section("Масштаб интерфейса", null,
                    Choice(new[] { 90, 100, 115, 130 }, (int)Math.Round(p.UiScale * 100), v => { p.UiScale = v / 100.0; AskRestart(); }, v => v + "%"));
                yield return Section("Плавность", "Без анимаций экраны открываются мгновенно — удобно на слабом компьютере.",
                    Choice(new[] { 0, 1, 2 }, p.Motion, v => { p.Motion = v; Anim.ApplyMotion(v); ProgressStore.Notify(); }, v => v switch { 0 => "Авто", 1 => "С анимацией", _ => "Без анимаций" }));
                yield return Section("Анимация и звук", null, U.Stack(
                    Toggle("Анимированное интро при запуске", p.Intro, v => p.Intro = v),
                    Toggle("Сезонное оформление главной: снег, сакура, светлячки, момидзи", p.SeasonFx, v => { p.SeasonFx = v; ProgressStore.Notify(); }),
                    Toggle("Звуки ответов", p.Sounds, v => { p.Sounds = v; if (v) Sfx.Ok(); })));
                break;

            case "notify":
                yield return Section("Напоминания", null, U.Stack(
                    Toggle("Системные напоминания (повторение, серия)", p.Reminders, v => p.Reminders = v),
                    Toggle("Мягкий звук уведомлений", p.NotifySound, v => { p.NotifySound = v; if (v) Sfx.Reminder(); }),
                    Toggle("Закрытие окна сворачивает в трей (напоминания продолжают приходить)", p.MinimizeToTray, v => p.MinimizeToTray = v).Also(t => t.IsVisible = !U.Phone)));
                yield return Section("Звук уведомлений", "Нажми, чтобы выбрать и послушать. Все звуки тихие и короткие.",
                    Choice(Enumerable.Range(0, Sfx.NotifyTones.Length).ToArray(), Math.Max(0, Array.FindIndex(Sfx.NotifyTones, t => t.id == p.NotifyTone)),
                        v => { p.NotifyTone = Sfx.NotifyTones[v].id; p.NotifySound = true; ProgressStore.Notify(); Sfx.Reminder(); }, v => Sfx.NotifyTones[v].title));
                var wod = new WrapPanel();
                foreach (var (t, label) in new[] { ("", "Выключено"), ("08:00", "08:00"), ("09:00", "09:00"), ("12:00", "12:00"), ("19:00", "19:00"), ("21:00", "21:00") })
                {
                    var rb = new RadioButton { Classes = { "ChipRadio" }, Content = label, GroupName = "wod", IsChecked = p.WordOfDayTime == t, Margin = new Thickness(0, 0, 8, 8) };
                    var tt = t;
                    rb.Checked += (_, _) => { p.WordOfDayTime = tt; ProgressStore.Notify(); };
                    wod.Children.Add(rb);
                }
                yield return Section("Слово дня", U.Phone ? "Каждый день в выбранное время — слово с примером и озвучкой, пока приложение открыто. Вечером, если не занимался, придёт напоминание." : "Каждый день в выбранное время — уведомление со словом, примером и озвучкой. Программа должна быть запущена (можно свёрнутой в трей).",
                    U.Stack(wod, Toggle("Произносить слово и пример вслух", p.WordOfDaySpeak, v => p.WordOfDaySpeak = v).M(0, 4, 0, 0),
                        U.Btn("Показать слово дня", () => WordOfDay.Show(force: true), "", "").Also(b => { b.HorizontalAlignment = HorizontalAlignment.Left; b.Margin = new Thickness(0, 8, 0, 0); })));
                break;

            case "data":
                yield return Section("Резервная копия", U.Phone
                        ? "Отправь прогресс файлом себе в Telegram или на Диск — пригодится при переустановке и чтобы открыть его на компьютере. Файл с компьютера (hibi-….json) открой здесь или прямо из Telegram и проводника: «Открыть с помощью» → Hibi. Если здесь уже есть свой прогресс, их можно объединить."
                        : "Сохрани прогресс в файл — пригодится при переустановке или переносе на другой компьютер. На телефоне его можно открыть в Hibi: Настройки → Данные → «Импорт из файла».", U.Row(10,
                    U.Btn(U.Phone ? "Отправить файл" : "Экспорт прогресса", U.Phone && Platform.Hooks.ShareFiles != null ? ShareProgress : ExportProgress, "", ""),
                    U.Btn("Сохранить в файл", ExportProgress, "", "").Also(b => b.IsVisible = U.Phone && Platform.Hooks.ShareFiles != null),
                    U.Btn("Импорт из файла", ImportProgress, "", "")));
                if (!U.Phone)
                yield return Section("Экспорт в Anki", "Карточки для Anki: слово, чтение, латиница, перевод, пример и твоя заметка. В Anki: Файл → Импорт.", U.Row(10,
                    U.Btn("Изучаемые", () => ExportAnki(AnkiExport.Set.Learning), "", ""),
                    U.Btn($"Весь уровень {p.Level}", () => ExportAnki(AnkiExport.Set.Level), "", ""),
                    U.Btn("Тетрадь ошибок", () => ExportAnki(AnkiExport.Set.Mistakes), "", "")));
                yield return Section("Автокопии", "Каждый день при запуске прогресс копируется сам — хранятся последние 14 дней. Если что-то пошло не так, можно вернуться к копии.", AutoBackupBlock());
                if (!U.Phone)
                yield return Section("Синхронизация между компьютерами", p.SyncFolder.Length > 0
                        ? $"Папка: {p.SyncFolder}. Прогресс сливается при запуске и закрытии: у карточки побеждает более позднее повторение."
                        : "Выбери папку облачного диска (OneDrive, Яндекс Диск, Dropbox), которая есть на всех компьютерах. Прогресс будет сливаться автоматически.",
                    U.Row(10,
                        U.Btn(p.SyncFolder.Length > 0 ? "Другая папка" : "Выбрать папку", PickSyncFolder, "", ""),
                        U.Btn("Синхронизировать сейчас", () => Shell.Toast(Sync.Run() ? "Прогресс синхронизирован" : "Папка недоступна", "同"), "", "").Also(b => b.IsEnabled = p.SyncFolder.Length > 0),
                        U.Btn("Выключить", () => { p.SyncFolder = ""; ProgressStore.Notify(); OnShown(); }, "Ghost", "").Also(b => b.IsVisible = p.SyncFolder.Length > 0)));
                yield return Section("Без сети", "Программа не обращается в интернет: не проверяет обновления, не скачивает модели и голоса, не открывает статьи по ссылке. Всё остальное работает как обычно.",
                    Toggle("Режим «Без сети»", p.NoNetwork, v => p.NoNetwork = v));
                if (!U.Phone)
                yield return Section("Обновления", $"Установлена версия {Updater.Current.ToString(3)}. Новые версии берутся из github.com/{Updater.Repo}.", UpdateBlock());
                yield return Section("Хранилище", $"Всего занято: {Storage.Format(Storage.Total)} · папка: {ProgressStore.Folder}", StorageBlock());
                var reset = U.Btn("Сбросить весь прогресс", () => { }, "", "");
                reset.HorizontalAlignment = HorizontalAlignment.Left;
                reset.Click += (_, _) =>
                {
                    if (!_confirmReset) { _confirmReset = true; ((TextBlock)((StackPanel)reset.Content!).Children[1]).Text = "Точно? Нажми ещё раз — это необратимо"; reset.BorderBrush = U.B("Bad"); return; }
                    ProgressStore.Reset();
                    _confirmReset = false;
                    Shell.Toast("Прогресс сброшен. Начинаем с чистого листа!", "新");
                    OnShown();
                };
                yield return Section("Сброс", $"Прогресс хранится локально: {ProgressStore.Folder}", reset);
                break;

            case "awards":
                yield return Section("Достижения", $"Открыто {p.Achievements.Count} из {Achievements.All.Length}", AchievementsGrid());
                break;

            default:
                var report = U.Row(10,
                    U.Btn("Сообщить об ошибке", () => CrashReport.Open(), "", ""),
                    U.Btn("Предложить идею", () => U.OpenUrl($"https://github.com/{Updater.Repo}/issues/new?labels=enhancement"), "Ghost", ""));
                yield return U.Card(Art.Say($"Hibi {Updater.Current.ToString(3)} · 日々 — «изо дня в день»: японский складывается из маленьких ежедневных шагов. Я Википе-тан — буду помогать тебе учиться!", Mood.Joy, 120)).M(0, 0, 0, 16);
                yield return Section("Обратная связь", CrashReport.LastEntry() is { } ? "В журнале есть ошибка — отчёт откроется на GitHub уже заполненным, ты только нажмёшь «Submit»." : "Нашёл ошибку или есть идея? Откроется форма на GitHub.", report);
                yield return Section("Открытые данные", null, U.Stack(
                    U.T("Словарь: JMdict © EDRDG, лицензия CC BY-SA 4.0 (сборка jmdict-simplified).", "Muted"),
                    U.T("Порядок черт: KanjiVG © Ulrich Apel, лицензия CC BY-SA 3.0.", "Muted"),
                    U.T("Питч-акцент: Kanjium (CC BY-SA 4.0). Части кандзи: KRADFILE, KANJIDIC2 © EDRDG (CC BY-SA 4.0).", "Muted"),
                    U.T("Распознавание речи: OpenAI Whisper (MIT) через whisper.cpp / Whisper.net.", "Muted"),
                    U.T("Иллюстрации: Microsoft Fluent Emoji (MIT); иконки — собственные.", "Muted"),
                    U.T("Аниме-маскот Википе-тан: Wikimedia Commons, CC BY-SA 3.0/4.0 — художники Kasuga, David Revoy, 燃灯, Di, SunRuikang, Tommyang.", "Muted"),
                    U.T("Офлайн-синтез: VOICEVOX (голоса — по условиям персонажей). Примеры фраз: Tatoeba (CC BY 2.0 FR).", "Muted"),
                    U.T(Voicevox.Credits() is { Length: > 0 } cr ? "Озвучка: " + cr : "Голоса VOICEVOX не установлены.", "Muted"),
                    U.T("Морфологический разбор при подготовке латиницы: MeCab + UniDic.", "Muted")));
                break;
        }
    }

    /// <summary>Акцентный цвет — круглыми образцами вместо списка названий.</summary>
    Control Swatches()
    {
        var p = ProgressStore.P;
        var row = new WrapPanel();
        foreach (var (key, name, hex) in new[] { ("sakura", "Сакура", "#F07AA0"), ("mint", "Мята", "#3DD6A8"), ("indigo", "Индиго", "#7C83FF"), ("amber", "Янтарь", "#F5B240") })
        {
            bool on = p.AccentColor == key;
            var dot = new Border
            {
                Width = 44, Height = 44, CornerRadius = new CornerRadius(22), Background = new SolidColorBrush(Color.Parse(hex)), Cursor = Cursors.Hand,
                BorderBrush = on ? U.B("Text") : Brushes.Transparent, BorderThickness = new Thickness(3),
                Child = on ? new TextBlock { Text = "✓", Foreground = Brushes.White, FontWeight = FontWeight.Bold, FontSize = 18, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } : null,
            };
            var k = key;
            dot.OnClick(() => { if (p.AccentColor == k) return; p.AccentColor = k; ProgressStore.Notify(); OnShown(); AskRestart(); });
            row.Children.Add(U.Stack(dot.Center(), U.T(name, "Muted", 12).Center().M(0, 6, 0, 0)).M(0, 0, 18, 0));
        }
        return row;
    }

    static async void AskRestart()
    {
        ProgressStore.Save();
        if (U.Phone)
        {
            if (Platform.Hooks.Restart is { } restart && await Shell.Confirm("Изменение применится после перезапуска. Перезапустить сейчас?", "Перезапустить")) restart();
            return;
        }
        if (await Shell.Confirm("Изменение применится после перезапуска. Перезапустить сейчас?", "Перезапустить"))
        {
            System.Diagnostics.Process.Start(Environment.ProcessPath!, SingleInstance.RestartArg);
            (Application.Current?.ApplicationLifetime as Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime)?.Shutdown();
        }
    }

    static WrapPanel ChoiceS(string[] values, string current, Action<string> set, Func<string, string> label)
    {
        var sp = new WrapPanel { Orientation = Orientation.Horizontal };
        var group = Guid.NewGuid().ToString();
        foreach (var v in values)
        {
            var rb = new RadioButton { Classes = { "ChipRadio" }, Content = label(v), GroupName = group, IsChecked = v == current };
            rb.Checked += (_, _) => { set(v); ProgressStore.Notify(); };
            sp.Children.Add(rb);
        }
        return sp;
    }

    // MimeTypes — для телефона: системный выбор файла показывает только JSON (фото, документы и прочее не видны)
    static readonly Avalonia.Platform.Storage.FilePickerFileType JsonType = new("Прогресс Hibi")
        { Patterns = new[] { "*.json" }, MimeTypes = new[] { "application/json", "text/json", "application/x-json" } };

    /// <summary>Прогресс — только .json: имя без расширения (некоторые хранилища его не отдают) не отклоняем, содержимое проверится.</summary>
    public static bool IsJsonName(string? name) =>
        string.IsNullOrEmpty(name) || !System.IO.Path.HasExtension(name) || name.EndsWith(".json", StringComparison.OrdinalIgnoreCase);

    async void PickSyncFolder()
    {
        var sp = TopLevel.GetTopLevel(Shell.Main)?.StorageProvider;
        if (sp == null) return;
        var dirs = await sp.OpenFolderPickerAsync(new() { Title = "Папка для синхронизации" });
        if (dirs.Count == 0 || Avalonia.Platform.Storage.StorageProviderExtensions.TryGetLocalPath(dirs[0]) is not { } path) return;
        ProgressStore.P.SyncFolder = path;
        ProgressStore.Notify();
        Shell.Toast(Sync.Run() ? "Синхронизация включена" : "В эту папку нельзя записать", "同");
        OnShown();
    }

    static async void ExportProgress()
    {
        var sp = TopLevel.GetTopLevel(Shell.Main)?.StorageProvider;
        if (sp == null) return;
        var file = await sp.SaveFilePickerAsync(new() { SuggestedFileName = $"hibi-{DateTime.Today:yyyy-MM-dd}.json", FileTypeChoices = new[] { JsonType }, DefaultExtension = "json" });
        if (file == null) return;
        try
        {
            // из памяти, а не копией progress.json: файла может ещё не быть, а в памяти — самые свежие изменения
            var bytes = ProgressStore.Serialize();
            await using (var dst = await file.OpenWriteAsync())
                await dst.WriteAsync(bytes);
            Shell.Toast("Прогресс сохранён в файл", "保存");
        }
        catch (Exception e)
        {
            CrashReport.Warn("Экспорт прогресса", e);
            Shell.Toast("Не удалось сохранить файл: " + e.Message, "!");
        }
    }

    /// <summary>Телефон: файл прогресса сразу в «Поделиться» — в Telegram «Избранное» или на Диск, откуда его откроет компьютер.</summary>
    static async void ShareProgress()
    {
        if (Platform.Hooks.ShareFiles is not { } share) return;
        try
        {
            var dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "share");
            System.IO.Directory.CreateDirectory(dir);
            var path = System.IO.Path.Combine(dir, $"hibi-{DateTime.Today:yyyy-MM-dd}.json");
            await System.IO.File.WriteAllBytesAsync(path, ProgressStore.Serialize());
            share(new[] { path }, "application/json", null);
        }
        catch (Exception e) { CrashReport.Warn("Отправка прогресса", e); Shell.Toast("Не получилось отправить файл: " + e.Message, "!"); }
    }

    static async void ExportAnki(AnkiExport.Set set)
    {
        var (text, count) = AnkiExport.Build(set);
        if (count == 0) { Shell.Toast(set == AnkiExport.Set.Learning ? "Пока нет изучаемых слов — начни с раздела «Слова»" : "Нечего экспортировать", "空"); return; }
        var sp = TopLevel.GetTopLevel(Shell.Main)?.StorageProvider;
        if (sp == null) return;
        var name = set switch { AnkiExport.Set.Level => "уровень-" + ProgressStore.P.Level, AnkiExport.Set.Mistakes => "ошибки", _ => "изучаемые" };
        var file = await sp.SaveFilePickerAsync(new()
        {
            SuggestedFileName = $"hibi-anki-{name}.txt", DefaultExtension = "txt",
            FileTypeChoices = new[] { new Avalonia.Platform.Storage.FilePickerFileType("Текст для Anki") { Patterns = new[] { "*.txt" } } },
        });
        if (file == null) return;
        await using (var dst = await file.OpenWriteAsync())
        await using (var w = new System.IO.StreamWriter(dst, new System.Text.UTF8Encoding(false)))
            await w.WriteAsync(text);
        Shell.Toast($"Сохранено карточек: {count}. В Anki: Файл → Импорт", "暗");
    }

    static async void ImportProgress()
    {
        var sp = TopLevel.GetTopLevel(Shell.Main)?.StorageProvider;
        if (sp == null) return;
        var files = await sp.OpenFilePickerAsync(new() { Title = "Файл прогресса Hibi", FileTypeFilter = new[] { JsonType }, AllowMultiple = false });
        if (files.Count == 0) return;
        if (!IsJsonName(files[0].Name)) { Shell.Toast($"Нужен файл прогресса .json, а это «{files[0].Name}»", "!"); return; }
        byte[] bytes;
        try
        {
            // телефон отдаёт файл как content:// без пути — читаем содержимое потоком
            await using var src = await files[0].OpenReadAsync();
            using var ms = new System.IO.MemoryStream();
            await src.CopyToAsync(ms);
            bytes = ms.ToArray();
        }
        catch (Exception e) { CrashReport.Warn("Импорт прогресса", e); Shell.Toast("Не удалось прочитать файл: " + e.Message, "!"); return; }
        await ImportBytes(bytes, files[0].Name, ask: false);
    }

    /// <summary>
    /// Импорт прогресса из содержимого файла: из настроек и из «Открыть с помощью → Hibi» на телефоне. Если здесь уже
    /// есть свой прогресс — выбор «Объединить / Заменить»: замена стёрла бы занятия на этом устройстве. Пустой прогресс
    /// заменяется сразу (ask — сначала спросить: файл мог открыться случайно). Текущий сохраняется в progress.json.before-import.
    /// </summary>
    public static async Task ImportBytes(byte[] bytes, string? name, bool ask)
    {
        if (ProgressStore.ParseExport(bytes) is not { } np) { Shell.Toast("Файл не похож на прогресс Hibi", "!"); return; }
        var old = ProgressStore.P;
        static string Cards(int n) => $"{n} {MainView.Plural(n, "карточка", "карточки", "карточек")}";
        string file = $"Файл{(string.IsNullOrEmpty(name) ? "" : $" «{name}»")}: {np.Xp} XP, {Cards(np.Cards.Count)}, уровень {np.Level}.";
        bool merge = false;
        if (old.Xp > 0 || old.Cards.Count > 0)
        {
            int c = await Shell.Choose($"{file}\nЗдесь сейчас: {old.Xp} XP, {Cards(old.Cards.Count)}.\n\n" +
                "«Объединить» — сложить оба: у каждой карточки останется последнее повторение, оценки — лучшие.\n" +
                "«Заменить» — взять только файл (текущий прогресс сохранится копией).", "Объединить", "Заменить", "Отмена");
            if (c is not (0 or 1)) return;
            merge = c == 0;
        }
        else if (ask && !await Shell.Confirm($"Открыть прогресс из файла?\n{file}", "Открыть")) return;
        if (!(merge ? ProgressStore.MergeImport(bytes) : ProgressStore.Import(bytes))) { Shell.Toast("Не удалось открыть прогресс — подробности в журнале", "!"); return; }
        Shell.Go("home");
        Shell.Toast(merge ? $"Прогресс объединён: {ProgressStore.P.Xp} XP, {Cards(ProgressStore.P.Cards.Count)}" : $"Прогресс восстановлен: {ProgressStore.P.Xp} XP", merge ? "合" : "復元");
        if (merge) return; // настройки остались здешними — перезапуск не нужен
        if (ProgressStore.LooksDiffer(old, ProgressStore.P))
        {
            await Task.Delay(1200);
            AskRestart();
        }
    }

    public static Control AchievementsGrid()
    {
        var p = ProgressStore.P;
        var wrap = new WrapPanel();
        foreach (var a in Achievements.All)
        {
            bool got = p.Achievements.Contains(a.Id);
            var sp = U.Stack(U.Jp(a.Jp, 22, U.B(got ? "Accent" : "Faint"), true).Center(), U.T(a.Title, "H3", 12.5, U.B(got ? "Text" : "Faint")).Also(t => { t.TextWrapping = TextWrapping.Wrap; t.TextAlignment = TextAlignment.Center; }).Center().M(0, 4, 0, 0),
                U.T(a.Desc, "Muted", 12).Also(t => { t.TextWrapping = TextWrapping.Wrap; t.TextAlignment = TextAlignment.Center; }).Center());
            wrap.Children.Add(new Border { Width = 132, MinHeight = 112, Margin = new Thickness(0, 0, 8, 8), CornerRadius = new CornerRadius(12), Padding = new Thickness(8),
                Background = U.B(got ? "AccentSoft" : "Surface2"), Child = sp.CenterV(), Opacity = got ? 1 : 0.6 });
        }
        return wrap;
    }

    CancellationTokenSource? _prefetchCts;

    /// <summary>Экран «Голоса»: что установлено, сколько занимает, «Прослушать» и «Удалить»; озвучка курса заранее.</summary>
    /// <summary>Телефон: голос синтеза речи системы, проверка и подсказка, как добавить японский.</summary>
    Control PhoneVoiceBlock()
    {
        var p = ProgressStore.P;
        var sp = new StackPanel();
        sp.Children.Add(U.T(Voicevox.Installed ? "Звучит VOICEVOX" : Platform.SystemVoice.HasJa ? "Японский: " + Platform.SystemVoice.JaName : "Японский голос не найден", "Body", 14, U.B(Voicevox.Installed || Platform.SystemVoice.HasJa ? "Good" : "Gold")));
        sp.Children.Add(U.T("Не звучит или звучит не по-японски: Настройки телефона → Специальные возможности → Синтез речи → Синтезатор Google → установи японский язык.", "Muted", 12.5).M(0, 6, 0, 10));
        sp.Children.Add(U.Row(8,
            U.Btn("Японский", () => Speech.Say("こんにちは、一緒に日本語を勉強しましょう。")),
            U.Btn("Русский", async () => { if (await Tts.GetRuAsync("Привет! Это русский голос.") is { } f) await Speech.PlayFileAsync(f); }, "Ghost")));
        var voices = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
        foreach (var (male, name) in new[] { (false, "Женский голос"), (true, "Мужской голос") })
        {
            var rb = new RadioButton { Classes = { "ChipRadio" }, Content = name, GroupName = "voice", IsChecked = p.MaleVoice == male };
            rb.Checked += (_, _) => { p.MaleVoice = male; ProgressStore.Notify(); };
            voices.Children.Add(rb);
        }
        sp.Children.Add(voices);
        sp.Children.Add(Toggle("Готовить озвучку следующей сессии заранее", p.PrefetchVoice, v => p.PrefetchVoice = v).M(0, 8, 0, 0));
        sp.Children.Add(U.T($"Кэш озвучки: {Storage.Format(Storage.Size(Storage.Items.First(i => i.Key == "audio")))}", "Muted", 12.5).M(0, 8, 0, 0));
        return sp;
    }

    Control VoiceBlock()
    {
        var p = ProgressStore.P;
        var sp = new StackPanel();
        Control Row(string title, string state, bool ok, params Control[] buttons)
        {
            var g = U.Cols("*", "auto");
            g.Children.Add(U.Stack(U.T(title, "Body", 14), U.T(state, "Muted", 12.5).Also(t => t.TextWrapping = TextWrapping.Wrap)).Also(x => x.Margin = new Thickness(0, 0, 12, 0)));
            var btns = U.Row(8, buttons).Col(1);
            btns.VerticalAlignment = VerticalAlignment.Center;
            g.Children.Add(btns);
            return new Border { Child = g, Padding = new Thickness(0, 8), BorderBrush = U.B(ok ? "Good" : "StrokeStrong"), BorderThickness = new Thickness(3, 0, 0, 0) }.Also(b => b.Padding = new Thickness(12, 8, 0, 8)).M(0, 0, 0, 8);
        }
        var vvItem = Storage.Items.First(i => i.Key == "voicevox");
        var cacheItem = Storage.Items.First(i => i.Key == "audio");
        sp.Children.Add(Row("VOICEVOX — основной японский голос",
            Voicevox.Installed ? $"Установлен · {Storage.Format(Storage.Size(vvItem))} · {VoiceNames.Name(Voicevox.InstalledStyles().FirstOrDefault(s => s.Id == Voicevox.PickStyle(false))?.Character ?? "")}"
            : Voicevox.Downloaded ? "Скачан, но проверка синтеза не пройдена — ниже кнопка проверки" : "Не установлен — установить можно ниже",
            Voicevox.Installed,
            U.Btn("Прослушать", () => Speech.Say("こんにちは、一緒に日本語を勉強しましょう。"), "Ghost", "").Also(b => b.IsEnabled = Voicevox.Installed),
            U.Btn("Удалить", async () =>
            {
                if (!await Shell.Confirm($"Удалить VOICEVOX ({Storage.Format(Storage.Size(vvItem))})? Озвучка перейдёт на системный голос.", "Удалить")) return;
                Shell.Toast(Storage.Clear(vvItem) ? "VOICEVOX удалён" : "Файлы заняты — удалятся при следующем запуске", "削");
                OnShown();
            }, "Ghost", "").Also(b => b.IsEnabled = Voicevox.Downloaded)));
        sp.Children.Add(Row("Системный японский голос — запасной",
            Platform.SystemVoice.JaName is { Length: > 0 } ja ? ja : "Нет. " + Platform.SystemVoice.HowToInstallJa,
            Platform.SystemVoice.HasJa));
        sp.Children.Add(Row("Русский голос — перевод в аудиоплеере",
            Platform.SystemVoice.RuName is { Length: > 0 } ru ? ru : OperatingSystem.IsWindows()
                ? "Нет. Параметры → Время и язык → Речь → Добавить голоса → Русский. Без голоса плеер показывает перевод текстом."
                : "Нет. Установи RHVoice или espeak-ng. Без голоса плеер показывает перевод текстом.",
            Platform.SystemVoice.HasRu,
            U.Btn("Прослушать", async () => { if (await Tts.GetRuAsync("Привет! Это русский голос.") is { } f) await Speech.PlayFileAsync(f); }, "Ghost", "").Also(b => b.IsEnabled = Platform.SystemVoice.HasRu)));
        if (!Tts.HasVoice)
            sp.Children.Add(U.T("Сейчас японский звучит только из кэша. Установи VOICEVOX ниже — это лучший вариант.", "Body", 13, U.B("Gold")).M(0, 4, 0, 8));

        var voices = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
        voices.Children.Add(U.T("Голос по умолчанию:", "Muted").CenterV().M(0, 0, 10, 0));
        foreach (var (male, name) in new[] { (false, "женский"), (true, "мужской") })
        {
            var rb = new RadioButton { Classes = { "ChipRadio" }, Content = name, GroupName = "voice", IsChecked = p.MaleVoice == male };
            rb.Checked += (_, _) => { p.MaleVoice = male; ProgressStore.Notify(); Speech.Say("こんにちは、よろしくお願いします。"); };
            voices.Children.Add(rb);
        }
        sp.Children.Add(voices);
        sp.Children.Add(Toggle("Готовить озвучку следующей сессии заранее (VOICEVOX в фоне, когда компьютер свободен)", p.PrefetchVoice, v => p.PrefetchVoice = v).M(0, 8, 0, 0));

        // Озвучка курса заранее: в фоне, с паузой и ограничением размера кэша
        var info = U.T($"Кэш озвучки: {Storage.Format(Storage.Size(cacheItem))}", "Muted").M(0, 14, 0, 6);
        var bar = new ProgressBar { Maximum = 1, IsVisible = false, Margin = new Thickness(0, 4, 0, 4) };
        var limits = new long[] { 500L << 20, 1L << 30, 2L << 30 };
        int limit = 1;
        var limitPick = ChoiceS(new[] { "0", "1", "2" }, "1", v => limit = int.Parse(v), v => "до " + Storage.Format(limits[int.Parse(v)]));
        var btn = U.Btn(_prefetchCts != null ? "Пауза" : "Озвучить весь курс заранее", () => { }, "", "");
        btn.IsEnabled = Tts.UseOffline;
        btn.Click += async (_, _) =>
        {
            if (_prefetchCts != null) { _prefetchCts.Cancel(); return; }
            _prefetchCts = new CancellationTokenSource();
            btn.Content = "Пауза"; bar.IsVisible = true;
            var texts = Db.Words.Select(w => w.Kana)
                .Concat(Db.SpeechLessons.SelectMany(l => l.Items).Select(i => i.Jp))
                .Concat(Db.Grammar.SelectMany(g => g.Points).SelectMany(pt => pt.Examples).Select(e => e.Jp))
                .Concat(Db.Course.SelectMany(u => u.Examples).Select(e => e.Jp))
                .Concat(Db.Kanji.SelectMany(k => k.Examples).Select(e => e.Kana))
                .Concat(Db.Dialogs.SelectMany(d => d.Lines).Select(l => l.Jp))
                .Distinct().ToList();
            var prog = new Progress<(int done, int total)>(v => { bar.Value = (double)v.done / v.total; info.Text = $"Озвучено {v.done} из {v.total}…"; });
            int ok = await Tts.PrefetchAsync(texts, prog, _prefetchCts.Token, limits[limit]);
            bool paused = _prefetchCts.IsCancellationRequested;
            _prefetchCts = null;
            info.Text = paused ? $"Пауза: озвучено {ok}. Нажми ещё раз, чтобы продолжить."
                : Tts.CacheSizeBytes() > limits[limit] ? $"Достигнут предел кэша. Озвучено {ok} из {texts.Count}."
                : $"Готово! Курс озвучен ({Storage.Format(Storage.Size(cacheItem))}).";
            btn.Content = "Озвучить весь курс заранее"; bar.IsVisible = false;
        };
        var clear = U.Btn("Очистить кэш", () => { Storage.Clear(cacheItem); info.Text = "Кэш озвучки очищен."; }, "Ghost", "");
        sp.Children.Add(info);
        if (!Tts.UseOffline) sp.Children.Add(U.T("Озвучка курса заранее работает с VOICEVOX.", "Muted", 12.5));
        sp.Children.Add(limitPick);
        sp.Children.Add(bar);
        sp.Children.Add(U.Row(8, btn, clear).M(0, 6, 0, 0));
        return sp;
    }

    static Border Section(string title, string? desc, Control body)
    {
        var sp = new StackPanel();
        sp.Children.Add(U.T(title, "H3", 16));
        if (desc != null) sp.Children.Add(U.T(desc, "Muted").M(0, 4, 0, 0));
        if (body is Control fe) fe.Margin = new Thickness(0, 14, 0, 0);
        sp.Children.Add(body);
        return U.Card(sp).M(0, 0, 0, 16);
    }

    static WrapPanel Choice(int[] values, int current, Action<int> set, Func<int, string> label)
    {
        var sp = new WrapPanel { Orientation = Orientation.Horizontal };
        var group = Guid.NewGuid().ToString();
        foreach (var v in values)
        {
            var rb = new RadioButton { Classes = { "ChipRadio" }, Content = label(v), GroupName = group, IsChecked = v == current };
            rb.Checked += (_, _) => { set(v); ProgressStore.Notify(); };
            sp.Children.Add(rb);
        }
        return sp;
    }

    static Control Toggle(string text, bool on, Action<bool> set) => U.Switch(text, on, v => { set(v); ProgressStore.Notify(); });

    /// <summary>Всплывающий словарь: включение и сочетание клавиш — применяются сразу, без перезапуска.</summary>
    Control PopupDictBlock()
    {
        var p = ProgressStore.P;
        var sp = U.Stack(Toggle("Включить", p.PopupDict, v => { p.PopupDict = v; QuickDict.Apply(); OnShown(); }));
        if (!p.PopupDict) return sp;
        sp.Children.Add(ChoiceS(QuickDict.Hotkeys.Select(h => h.id).ToArray(), QuickDict.Hotkey.id,
            v => { p.PopupDictKey = v; QuickDict.Apply(); OnShown(); }, v => QuickDict.Hotkeys.First(h => h.id == v).title).M(0, 8, 0, 0));
        // в отладочных снимках сочетание не регистрируется — тогда и состояние не показываем
        if (QuickDict.Available)
            sp.Children.Add(U.T(QuickDict.Registered ? $"Работает: выдели текст и нажми {QuickDict.Hotkey.title}." : $"{QuickDict.Hotkey.title} уже занято другой программой — выбери другое сочетание.",
                "Muted", 12.5, QuickDict.Registered ? null : U.B("Bad")).Also(t => t.TextWrapping = TextWrapping.Wrap).M(0, 10, 0, 0));
        return sp;
    }
}
