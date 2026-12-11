using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Threading;

namespace Wauncher.Services
{
    public class LocalizationService
    {
        private static readonly Lazy<LocalizationService> _instance = new(
            () => new LocalizationService(),
            System.Threading.LazyThreadSafetyMode.ExecutionAndPublication);
        public static LocalizationService Instance => _instance.Value;

        public static event Action<string>? LanguageChanged;

        public string CurrentLanguage { get; private set; } = "ru";

        private readonly Dictionary<string, string> _en = new(StringComparer.OrdinalIgnoreCase)
        {
            // Main Window
            ["ServersTitle"] = "RECOMMENDED SERVERS",
            ["ServersLiveBrowser"] = "LIVE BROWSER",
            ["ServerNone"] = "None",
            ["ServerNoneSub"] = "Play without selecting a server",
            ["NewsTitle"] = "NEWS & PATCH NOTES",
            ["NewsLatestUpdates"] = "LATEST UPDATES",
            ["FriendsTitle"] = "FRIENDS",
            ["FriendsOnline"] = "ONLINE",
            ["FriendsOffline"] = "OFFLINE",
            ["CustomizationTitle"] = "CUSTOMIZATION",
            ["CustomizationSub"] = "Themes, colors & settings",
            ["StatusWhitelisted"] = "Whitelisted",
            ["NotWhitelisted"] = "Not Whitelisted",
            ["Unknown"] = "Unknown",
            ["StatusNoServer"] = "Server not selected...",
            ["LaunchGame"] = "Launch Game",
            ["InstallGame"] = "Install Game",
            ["UpdateGame"] = "Update",
            ["Installing"] = "Installing...",
            ["Updating"] = "Updating...",
            ["Downloading"] = "Downloading",
            ["CheckingUpdates"] = "Checking for updates...",
            ["InGame"] = "In Game",

            // Settings Panel
            ["SettingsTitle"] = "Settings",
            ["InfoTitle"] = "Info",
            ["LangSettingTitle"] = "Language / Язык интерфейса",
            ["LangSettingSub"] = "Select launcher display language",
            ["EnableGcTitle"] = "Enable In-Game Inventory (Beta)",
            ["EnableGcSub"] = "Launch through the game coordinator (cc.exe) instead of csgo.exe.",
            ["SkipUpdatesTitle"] = "Skip Updates",
            ["SkipUpdatesSub"] = "Allow launching without patching first",
            ["DiscordRpcTitle"] = "Discord RPC",
            ["DiscordRpcSub"] = "Show game activity in Discord",
            ["WindowSizeTitle"] = "Window Size Presets",
            ["WindowSizeSub"] = "Quickly scale launcher dimensions (or drag window borders freely)",
            ["SizeCompact"] = "Compact (960×540)",
            ["SizeStandard"] = "Standard (1080×600)",
            ["SizeLarge"] = "Large (1280×720)",
            ["GameDirTitle"] = "Game Folder",
            ["GameDirSub"] = "Location of ClassicCounter installation (csgo.exe)",
            ["AutoDetect"] = "Auto-Detect",
            ["InstallToGame"] = "Install to Game",
            ["MusicSettingTitle"] = "Background Music",
            ["ChooseFolder"] = "Choose Folder",
            ["Reset"] = "Reset",
            ["TrickshotTitle"] = "Trickshot Sound",
            ["ChangeSound"] = "Change Sound...",
            ["ResetDefault"] = "Reset",
            ["PlayNoscopeSound"] = "Play trickshot sound",
            ["ResetNoscopeSound"] = "Reset to original Quake sound",
            ["OpenQuakeFolder"] = "Open csgo\\sound\\quake folder",
            ["DisableHwTitle"] = "Disable Hardware Acceleration",
            ["DisableHwSub"] = "Use software rendering instead of GPU rendering.",
            ["AddToSteamTitle"] = "Add ClassicCounter to Steam",
            ["AddToSteamSub"] = "Adds Wauncher to Steam.",
            ["AddedToSteam"] = "✓ Added",
            ["ClearCacheTitle"] = "Clear Download Cache",
            ["ClearCacheSub"] = "Delete leftover .7z files if an update got stuck.",
            ["ClearCache"] = "Clear Cache",
            ["LaunchOptionsTitle"] = "LAUNCH OPTIONS",

            // Appearance Panel
            ["ThemeCustomizerTitle"] = "THEME CUSTOMIZER & PROFILES",
            ["SavedProfilesTitle"] = "SAVED PROFILES & PRESETS",
            ["ClickToActivate"] = "Click theme to activate",
            ["SaveCurrentProfile"] = "Save Current as Profile:",
            ["ProfileNameWatermark"] = "Enter profile name (e.g. My Cyber Cyan)...",
            ["SaveProfileBtn"] = "+ Save Profile",
            ["DeleteProfile"] = "Delete profile «{0}»",
            ["ThemeProfilesWriteError"] = "Could not save changes to theme profiles.",
            ["AccentColorTitle"] = "ACCENT COLOR (BUTTONS & GLOW)",
            ["BgColorTitle"] = "BACKGROUND SHADE (BASE COLOR)",
            ["VisualColor"] = "Visual Color:",
            ["VisualColorTooltip"] = "Click to open palette and select any accent color",
            ["VisualBgTooltip"] = "Click to open palette and select any background shade",
            ["Apply"] = "Apply",
            ["GlassOpacityTitle"] = "Window Glass Opacity",
            ["GlowIntensityTitle"] = "Neon Glow Intensity",
            ["GlowPreview"] = "GLOW PREVIEW",
            ["AllChangesSaved"] = "All changes are previewed live and saved automatically",
            ["ResetDefaultTheme"] = "Reset to Default Theme",

            // Bottom Bar / Music Player / Menus
            ["VerifyFiles"] = "Verify Game Files",
            ["OpenGameFolder"] = "Open Game Folder",
            ["PrevTrack"] = "Previous track",
            ["NextTrack"] = "Next track",
            ["RefreshPlaylist"] = "Refresh music playlist in folder",

            // Music status
            ["MusicDefaultTracks"] = "Default (Built-in 2 tracks)",
            ["MusicNoFolder"] = "Music folder not selected",
            ["MuteMusicTitle"] = "Mute Music on Startup",
            ["MuteMusicSub"] = "Do not play music automatically when opening the launcher until manually started",
            ["TrickshotDefaultStatus"] = "Original Quake sound",
            ["TrickshotCustomStatus"] = "Custom sound: ",

            // Auto-Config (Exec)
            ["AutoConfigTitle"] = "Auto-Config (Exec)",
            ["AutoConfigSub"] = "Prevents viewmodel, crosshair & binds from resetting (+exec)",
            ["AutoConfigConfigureBtn"] = "Configure Exec...",
            ["AutoConfigModalTitle"] = "AUTO-CONFIG & SETTINGS PRESERVATION (EXEC)",
            ["AutoConfigModalSub"] = "Commands execute on every launch, locking viewmodel, crosshairs, and custom binds.",
            ["AutoConfigTabSelectFile"] = "📄 Choose File (.cfg / .txt)",
            ["AutoConfigTabInsertCommands"] = "✍️ Edit Commands",
            ["AutoConfigActiveToggle"] = "Enable auto-exec on launch (+exec)",
            ["AutoConfigSaveBtn"] = "Save and Activate",
            ["AutoConfigInsertTemplateBtn"] = "Reset to Default Preset",
            ["AutoConfigClearBtn"] = "Clear",
            ["AutoConfigEditableHint"] = "Text is fully editable",
            ["AutoConfigDefaultInserted"] = "✓ Default preset restored",
            ["AutoConfigStatusActive"] = "✓ Auto-config is active (+exec wauncher_autoexec.cfg)",
            ["AutoConfigStatusDisabled"] = "Auto-config is disabled",
            ["AutoConfigSavedSuccess"] = "✓ Auto-config saved and activated!",

            // In-Game Font
            ["CustomFontTitle"] = "In-Game Font",
            ["CustomFontSub"] = "Replace HUD, menu & scoreboard fonts (.ttf, .otf, .swf)",
            ["CustomFontConfigureBtn"] = "Change Font...",
            ["CustomFontModalTitle"] = "CUSTOM IN-GAME FONT",
            ["CustomFontModalSub"] = "Install any custom font for game menus, HUD, and damage indicators.",
            ["CustomFontCurrentLabel"] = "Current font in game:",
            ["CustomFontDefault"] = "Default (Stratum2)",
            ["CustomFontChooseBtn"] = "📁 Choose Font File (.ttf, .otf, .swf)...",
            ["CustomFontResetBtn"] = "Reset to Default",
            ["CustomFontSuccess"] = "✓ Font successfully installed into the game!",
            ["CustomFontResetSuccess"] = "✓ Font reset to original Stratum2.",

            ["BackgroundCloseGame"] = "Close ClassicCounter before changing its background.",
            ["BackgroundMissing"] = "The selected game folder does not contain {0}.",
            ["BackgroundInvalidImage"] = "Could not read the selected image.",
            ["BackgroundUnsupported"] = "Could not find a supported background image in {0}.",
            ["BackgroundChooseImage"] = "Choose a background image",
            ["BackgroundImageTypes"] = "Images",
            // Custom Game Backgrounds
            ["MenuBackgroundTitle"] = "Main Menu Background",
            ["MenuBackgroundSub"] = "Custom wallpaper for the main menu (background.swf)",
            ["ChooseMenuBackgroundBtn"] = "Choose Art...",
            ["ResetMenuBackgroundBtn"] = "Reset",
            ["MenuBackgroundDefault"] = "Default (CS:GO)",
            ["MenuBackgroundCustom"] = "Custom Art Installed",
            ["MenuBackgroundSuccess"] = "✓ Main menu background updated successfully!",
            ["MenuBackgroundResetSuccess"] = "✓ Restored default main menu background.",

            ["LoadingBackgroundTitle"] = "General Loading Screen Background",
            ["MapBackgroundTitle"] = "Map Avatar",
            ["FullMapBackgroundTitle"] = "Full-Screen Map Background",
            ["FullMapBackgroundDefault"] = "Uses the general background",
            ["FullMapBackgroundCustom"] = "Uses a map-specific background",
            ["LoadingScreenUnsupported"] = "This version of the game's loading screen could not be edited.",
            ["MapBackgroundSelect"] = "Select map",
            ["MapBackgroundHelp"] = "Choose an installed map to change its loading image.",
            ["MapBackgroundCustom"] = "Custom map image",
            ["MapBackgroundDefault"] = "Standard map image",
            ["LoadingBackgroundSub"] = "Custom wallpaper for map loading (loading.swf)",
            ["ChooseLoadingBackgroundBtn"] = "Choose Art...",
            ["ResetLoadingBackgroundBtn"] = "Reset",
            ["LoadingBackgroundDefault"] = "Default (CS:GO)",
            ["LoadingBackgroundCustom"] = "Custom Art Installed",
            ["LoadingBackgroundSuccess"] = "✓ Loading screen background updated successfully!",
            ["LoadingBackgroundResetSuccess"] = "✓ Restored default loading screen background."
        };

        private readonly Dictionary<string, string> _ru = new(StringComparer.OrdinalIgnoreCase)
        {
            // Main Window
            ["ServersTitle"] = "РЕКОМЕНДУЕМЫЕ СЕРВЕРЫ",
            ["ServersLiveBrowser"] = "БРАУЗЕР СЕРВЕРОВ",
            ["ServerNone"] = "Не выбран",
            ["ServerNoneSub"] = "Играть без выбора сервера",
            ["NewsTitle"] = "НОВОСТИ И ОБНОВЛЕНИЯ",
            ["NewsLatestUpdates"] = "ПОСЛЕДНИЕ ОБНОВЛЕНИЯ",
            ["FriendsTitle"] = "ДРУЗЬЯ",
            ["FriendsOnline"] = "В СЕТИ",
            ["FriendsOffline"] = "НЕ В СЕТИ",
            ["CustomizationTitle"] = "КАСТОМИЗАЦИЯ",
            ["CustomizationSub"] = "Темы, цвета и настройки",
            ["StatusWhitelisted"] = "В белом списке",
            ["NotWhitelisted"] = "Не в белом списке",
            ["Unknown"] = "Неизвестно",
            ["StatusNoServer"] = "Сервер не выбран...",
            ["LaunchGame"] = "Войти в игру",
            ["InstallGame"] = "Установить",
            ["UpdateGame"] = "Обновить",
            ["Installing"] = "Установка...",
            ["Updating"] = "Обновление...",
            ["Downloading"] = "Загрузка",
            ["CheckingUpdates"] = "Проверка обновлений...",
            ["InGame"] = "В игре",

            // Settings Panel
            ["SettingsTitle"] = "Настройки",
            ["InfoTitle"] = "О программе",
            ["LangSettingTitle"] = "Язык интерфейса / Language",
            ["LangSettingSub"] = "Выберите язык отображения лаунчера",
            ["EnableGcTitle"] = "Внутриигровой инвентарь (Бета)",
            ["EnableGcSub"] = "Запуск через координатор (cc.exe) вместо csgo.exe.",
            ["SkipUpdatesTitle"] = "Пропустить обновления",
            ["SkipUpdatesSub"] = "Разрешить запуск без предварительной проверки патчей",
            ["DiscordRpcTitle"] = "Discord RPC",
            ["DiscordRpcSub"] = "Показывать игровую активность в Discord",
            ["WindowSizeTitle"] = "Пресеты размера окна",
            ["WindowSizeSub"] = "Быстрое масштабирование размеров окна лаунчера",
            ["SizeCompact"] = "Компактный (960×540)",
            ["SizeStandard"] = "Стандартный (1080×600)",
            ["SizeLarge"] = "Большой (1280×720)",
            ["GameDirTitle"] = "Папка с игрой",
            ["GameDirSub"] = "Расположение установленной ClassicCounter (csgo.exe)",
            ["AutoDetect"] = "Автопоиск",
            ["InstallToGame"] = "Установить в игру",
            ["MusicSettingTitle"] = "Фоновая музыка",
            ["ChooseFolder"] = "Выбрать папку",
            ["Reset"] = "Сбросить",
            ["TrickshotTitle"] = "Звук трикшота (Trickshot Sound)",
            ["ChangeSound"] = "Заменить звук...",
            ["ResetDefault"] = "Сбросить",
            ["PlayNoscopeSound"] = "Прослушать звук трикшота",
            ["ResetNoscopeSound"] = "Восстановить оригинальный звук Quake",
            ["OpenQuakeFolder"] = "Открыть папку csgo\\sound\\quake",
            ["DisableHwTitle"] = "Отключить аппаратное ускорение",
            ["DisableHwSub"] = "Использовать программный рендеринг вместо видеокарты.",
            ["AddToSteamTitle"] = "Добавить ClassicCounter в Steam",
            ["AddToSteamSub"] = "Добавляет лаунчер в вашу библиотеку Steam.",
            ["AddedToSteam"] = "✓ Добавлено",
            ["ClearCacheTitle"] = "Очистить кэш загрузок",
            ["ClearCacheSub"] = "Удалить временные файлы архивов .7z.",
            ["ClearCache"] = "Очистить",
            ["LaunchOptionsTitle"] = "ПАРАМЕТРЫ ЗАПУСКА",

            // Appearance Panel
            ["ThemeCustomizerTitle"] = "КАСТОМИЗАЦИЯ И ПРОФИЛИ ТЕМ",
            ["SavedProfilesTitle"] = "СОХРАНЕННЫЕ ПРОФИЛИ И ПРЕСЕТЫ",
            ["ClickToActivate"] = "Нажмите на тему для активации",
            ["SaveCurrentProfile"] = "Сохранить текущую как профиль:",
            ["ProfileNameWatermark"] = "Введите название (например, My Cyber Cyan)...",
            ["SaveProfileBtn"] = "+ Сохранить профиль",
            ["DeleteProfile"] = "Удалить профиль «{0}»",
            ["ThemeProfilesWriteError"] = "Не удалось сохранить изменения профилей оформления.",
            ["AccentColorTitle"] = "АКЦЕНТНЫЙ ЦВЕТ (КНОПКИ И СВЕЧЕНИЕ)",
            ["BgColorTitle"] = "ОТТЕНОК ФОНА (БАЗОВЫЙ ЦВЕТ)",
            ["VisualColor"] = "Выбрать цвет:",
            ["VisualColorTooltip"] = "Нажмите, чтобы открыть палитру и выбрать любой цвет",
            ["VisualBgTooltip"] = "Нажмите, чтобы открыть палитру и выбрать любой оттенок фона",
            ["Apply"] = "Применить",
            ["GlassOpacityTitle"] = "Прозрачность матового стекла",
            ["GlowIntensityTitle"] = "Интенсивность неонового свечения",
            ["GlowPreview"] = "СВЕЧЕНИЕ",
            ["AllChangesSaved"] = "Все изменения применяются в реальном времени и сохраняются",
            ["ResetDefaultTheme"] = "Сбросить тему по умолчанию",

            // Bottom Bar / Music Player / Menus
            ["VerifyFiles"] = "Проверить файлы игры",
            ["OpenGameFolder"] = "Открыть папку с игрой",
            ["PrevTrack"] = "Предыдущий трек",
            ["NextTrack"] = "Следующий трек",
            ["RefreshPlaylist"] = "Обновить список треков в папке",

            // Music status
            ["MusicDefaultTracks"] = "По умолчанию (Встроенные 2 трека)",
            ["MusicNoFolder"] = "Папка с музыкой не выбрана",
            ["MuteMusicTitle"] = "Мут музыки при запуске",
            ["MuteMusicSub"] = "Не запускать фоновую музыку при открытии лаунчера, пока вы сами её не включите",
            ["TrickshotDefaultStatus"] = "Оригинальный звук Quake",
            ["TrickshotCustomStatus"] = "Кастомный звук: ",

            // Auto-Config (Exec)
            ["AutoConfigTitle"] = "Авто-конфиг (Exec)",
            ["AutoConfigSub"] = "Защита viewmodel, прицела и биндов от сброса (+exec)",
            ["AutoConfigConfigureBtn"] = "Настроить (Exec)...",
            ["AutoConfigModalTitle"] = "АВТО-КОНФИГ И ЗАЩИТА НАСТРОЕК (EXEC)",
            ["AutoConfigModalSub"] = "Команды выполняются при каждом запуске игры, навсегда сохраняя viewmodel, прицел и бинды.",
            ["AutoConfigTabSelectFile"] = "📄 Выбрать файл (.cfg / .txt)",
            ["AutoConfigTabInsertCommands"] = "✍️ Редактор команд",
            ["AutoConfigActiveToggle"] = "Авто-выполнение при запуске (+exec)",
            ["AutoConfigSaveBtn"] = "Сохранить и активировать",
            ["AutoConfigInsertTemplateBtn"] = "Сбросить на стандартный",
            ["AutoConfigClearBtn"] = "Очистить",
            ["AutoConfigEditableHint"] = "Текст можно свободно редактировать",
            ["AutoConfigDefaultInserted"] = "✓ Восстановлен стандартный конфиг",
            ["AutoConfigStatusActive"] = "✓ Авто-конфиг активен (+exec wauncher_autoexec.cfg)",
            ["AutoConfigStatusDisabled"] = "Авто-конфиг выключен",
            ["AutoConfigSavedSuccess"] = "✓ Конфиг сохранен и успешно активирован!",

            // In-Game Font
            ["CustomFontTitle"] = "Свой шрифт в игре",
            ["CustomFontSub"] = "Смена шрифта меню, худа и киллфида (.ttf, .otf, .swf)",
            ["CustomFontConfigureBtn"] = "Свой шрифт...",
            ["CustomFontModalTitle"] = "СВОЙ ШРИФТ В ИГРЕ",
            ["CustomFontModalSub"] = "Установка любого шрифта для главного меню, HUD, таблицы счёта и уведомлений.",
            ["CustomFontCurrentLabel"] = "Текущий шрифт игры:",
            ["CustomFontDefault"] = "По умолчанию (Stratum2)",
            ["CustomFontChooseBtn"] = "📁 Выбрать файл шрифта (.ttf, .otf, .swf)...",
            ["CustomFontResetBtn"] = "Сбросить на стандартный",
            ["CustomFontSuccess"] = "✓ Шрифт успешно установлен в игру!",
            ["CustomFontResetSuccess"] = "✓ Шрифт сброшен на стандартный (Stratum2).",

            ["BackgroundCloseGame"] = "Закройте ClassicCounter перед изменением фона.",
            ["BackgroundMissing"] = "В выбранной папке игры не найден файл {0}.",
            ["BackgroundInvalidImage"] = "Не удалось прочитать выбранное изображение.",
            ["BackgroundUnsupported"] = "В файле {0} не найдено поддерживаемое фоновое изображение.",
            ["BackgroundChooseImage"] = "Выберите фоновое изображение",
            ["BackgroundImageTypes"] = "Изображения",
            // Custom Game Backgrounds
            ["MenuBackgroundTitle"] = "Фон главного меню",
            ["MenuBackgroundSub"] = "Кастомный арт для главного меню игры (background.swf)",
            ["ChooseMenuBackgroundBtn"] = "Выбрать арт...",
            ["ResetMenuBackgroundBtn"] = "Сбросить",
            ["MenuBackgroundDefault"] = "По умолчанию (CS:GO)",
            ["MenuBackgroundCustom"] = "Установлен свой арт",
            ["MenuBackgroundSuccess"] = "✓ Фон главного меню успешно обновлен!",
            ["MenuBackgroundResetSuccess"] = "✓ Восстановлен стандартный фон меню.",

            ["LoadingBackgroundTitle"] = "Общий фон экрана загрузки",
            ["MapBackgroundTitle"] = "Аватар для карты",
            ["FullMapBackgroundTitle"] = "Индивидуальный фон карты",
            ["FullMapBackgroundDefault"] = "Используется общий фон",
            ["FullMapBackgroundCustom"] = "Установлен индивидуальный фон",
            ["LoadingScreenUnsupported"] = "Не удалось изменить фон в этой версии экрана загрузки игры.",
            ["MapBackgroundSelect"] = "Выбрать карту",
            ["MapBackgroundHelp"] = "Выберите установленную карту.",
            ["MapBackgroundCustom"] = "Установлено своё изображение",
            ["MapBackgroundDefault"] = "Стандартное изображение карты",
            ["LoadingBackgroundSub"] = "Кастомный арт для экрана загрузки карты (loading.swf)",
            ["ChooseLoadingBackgroundBtn"] = "Выбрать арт...",
            ["ResetLoadingBackgroundBtn"] = "Сбросить",
            ["LoadingBackgroundDefault"] = "По умолчанию (CS:GO)",
            ["LoadingBackgroundCustom"] = "Установлен свой арт",
            ["LoadingBackgroundSuccess"] = "✓ Фон экрана загрузки успешно обновлен!",
            ["LoadingBackgroundResetSuccess"] = "✓ Восстановлен стандартный экран загрузки."
        };

        public string this[string key] => Get(key);

        public string Get(string key)
        {
            var dict = string.Equals(CurrentLanguage, "en", StringComparison.OrdinalIgnoreCase) ? _en : _ru;
            if (dict.TryGetValue(key, out var val))
                return val;

            if (_en.TryGetValue(key, out var enVal))
                return enVal;

            return key;
        }

        public void SetLanguage(string lang)
        {
            if (string.IsNullOrWhiteSpace(lang)) lang = "ru";
            lang = lang.ToLower().Trim();
            if (lang != "en" && lang != "ru") lang = "ru";

            CurrentLanguage = lang;
            ApplyToApplicationResources();
            LanguageChanged?.Invoke(CurrentLanguage);
        }

        public void ApplyToApplicationResources()
        {
            void DoApply()
            {
                try
                {
                    var dict = string.Equals(CurrentLanguage, "en", StringComparison.OrdinalIgnoreCase) ? _en : _ru;
                    var res = Application.Current?.Resources;
                    if (res == null) return;

                    foreach (var (k, v) in dict)
                    {
                        res[$"Loc_{k}"] = v;
                    }
                }
                catch { }
            }

            if (Dispatcher.UIThread.CheckAccess())
            {
                DoApply();
            }
            else
            {
                Dispatcher.UIThread.Post(DoApply);
            }
        }
    }
}
