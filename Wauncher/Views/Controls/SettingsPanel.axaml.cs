using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using Wauncher.Services;
using Wauncher.Utils;
using Wauncher.ViewModels;

namespace Wauncher.Views.Controls
{
    public partial class SettingsPanel : UserControl
    {
        private bool _allowHardwareAccelerationRestart;
        private bool _isRefreshingSteamButton;

        public event EventHandler? CloseRequested;
        public static event Action<SettingsWindowViewModel>? AutoConfigModalRequested;
        public static event Action<SettingsWindowViewModel>? FontModalRequested;

        public SettingsPanel()
        {
            InitializeComponent();
            DataContext = new SettingsWindowViewModel();

            SettingsWindowViewModel.DiscordRpcChanged += OnDiscordRpcChangedExternally;

            ClosePanelButton.Click += (_, _) => CloseRequested?.Invoke(this, EventArgs.Empty);

            UpdateLanguageButtons();
            UpdateGameDirectoryStatus();
            UpdateNoscopeStatus();
            UpdateFontStatus();
            UpdateBackgroundStatuses();
        }

        private void LangRu_Click(object? sender, RoutedEventArgs e)
        {
            if (DataContext is SettingsWindowViewModel vm)
            {
                vm.Language = "ru";
                UpdateLanguageButtons();
                UpdateNoscopeStatus();
                UpdateBackgroundStatuses();
            }
        }

        private void LangEn_Click(object? sender, RoutedEventArgs e)
        {
            if (DataContext is SettingsWindowViewModel vm)
            {
                vm.Language = "en";
                UpdateLanguageButtons();
                UpdateNoscopeStatus();
                UpdateBackgroundStatuses();
            }
        }

        private void UpdateLanguageButtons()
        {
            var isEn = (DataContext as SettingsWindowViewModel)?.IsEnglish ?? false;
            if (this.FindControl<Button>("LangRuButton") is Button ruBtn)
            {
                ruBtn.Background = !isEn ? new SolidColorBrush(Color.Parse("#1B6EA8")) : new SolidColorBrush(Color.FromArgb(40, 255, 255, 255));
                ruBtn.FontWeight = !isEn ? Avalonia.Media.FontWeight.Bold : Avalonia.Media.FontWeight.Normal;
            }

            if (this.FindControl<Button>("LangEnButton") is Button enBtn)
            {
                enBtn.Background = isEn ? new SolidColorBrush(Color.Parse("#1B6EA8")) : new SolidColorBrush(Color.FromArgb(40, 255, 255, 255));
                enBtn.FontWeight = isEn ? Avalonia.Media.FontWeight.Bold : Avalonia.Media.FontWeight.Normal;
            }
        }

        private void ConfigureAutoConfigButton_Click(object? sender, RoutedEventArgs e)
        {
            var vm = DataContext as SettingsWindowViewModel ?? SettingsWindowViewModel.LoadGlobal();
            AutoConfigModalRequested?.Invoke(vm);
        }

        private void ConfigureFontButton_Click(object? sender, RoutedEventArgs e)
        {
            var vm = DataContext as SettingsWindowViewModel ?? SettingsWindowViewModel.LoadGlobal();
            FontModalRequested?.Invoke(vm);
        }

        private void ResetFontDirectButton_Click(object? sender, RoutedEventArgs e)
        {
            try
            {
                CustomFontService.ResetToDefault();
                if (DataContext is SettingsWindowViewModel vm)
                {
                    vm.CustomFontEnabled = false;
                    vm.CustomFontName = string.Empty;
                    vm.CustomFontPath = string.Empty;
                    vm.Save();
                }

                if (this.FindControl<TextBlock>("CustomFontStatusText") is TextBlock textBlock)
                {
                    textBlock.Text = CustomFontService.GetCurrentFontDisplayName(string.Empty);
                }
            }
            catch (Exception ex)
            {
                ConsoleManager.ShowError($"Failed to reset font: {ex.Message}");
            }
        }

        private void UpdateNoscopeStatus()
        {
            try
            {
                Wauncher.Services.QuakeSoundService.EnsureOriginalBackup();
                string? savedName = (DataContext as SettingsWindowViewModel)?.NoscopeSoundName;
                if (this.FindControl<TextBlock>("NoscopeSoundStatusText") is TextBlock statusText)
                {
                    statusText.Text = Wauncher.Services.QuakeSoundService.GetCurrentSoundStatus(savedName);
                }
            }
            catch { }
        }

        private void OnDiscordRpcChangedExternally(bool enabled)
        {
            if (DataContext is SettingsWindowViewModel vm && vm.DiscordRpc != enabled)
                vm.DiscordRpc = enabled;
        }

        public async Task OnOpenAsync()
        {
            _allowHardwareAccelerationRestart = true;
            UpdateLanguageButtons();
            UpdateGameDirectoryStatus();
            UpdateNoscopeStatus();
            UpdateFontStatus();
            UpdateBackgroundStatuses();
            await RefreshSteamButtonStateAsync();
        }

        private void UpdateFontStatus()
        {
            try
            {
                string? savedName = (DataContext as SettingsWindowViewModel)?.CustomFontName;
                if (this.FindControl<TextBlock>("CustomFontStatusText") is TextBlock textBlock)
                {
                    textBlock.Text = CustomFontService.GetCurrentFontDisplayName(savedName);
                }
            }
            catch { }
        }

        private void UpdateBackgroundStatuses()
        {
            if (DataContext is SettingsWindowViewModel vm)
                vm.RefreshBackgroundDisplays();
            RefreshMapBackgroundStatus();
        }

        private bool _changingBackground;

        private async void ChooseMenuBackgroundButton_Click(object? sender, RoutedEventArgs e) =>
            await ChangeBackgroundAsync(menu: true, reset: false);

        private async void ChooseLoadingBackgroundButton_Click(object? sender, RoutedEventArgs e) =>
            await ChangeBackgroundAsync(menu: false, reset: false);

        private async void ResetMenuBackgroundButton_Click(object? sender, RoutedEventArgs e) =>
            await ChangeBackgroundAsync(menu: true, reset: true);

        private async void ResetLoadingBackgroundButton_Click(object? sender, RoutedEventArgs e) =>
            await ChangeBackgroundAsync(menu: false, reset: true);

        private async Task ChangeBackgroundAsync(bool menu, bool reset)
        {
            if (_changingBackground || DataContext is not SettingsWindowViewModel vm)
                return;

            _changingBackground = true;
            try
            {
                string? imagePath = null;
                if (!reset)
                {
                    imagePath = await PickBackgroundImageAsync();
                    if (imagePath == null)
                        return;
                }

                var result = await Task.Run(() => reset
                    ? (menu ? CustomBackgroundService.ResetMenuBackground() : CustomBackgroundService.ResetLoadingBackground())
                    : (menu ? CustomBackgroundService.InstallMenuBackground(imagePath!) : CustomBackgroundService.InstallLoadingBackground(imagePath!)));
                if (!result.Success)
                {
                    ConsoleManager.ShowError(result.Message);
                    return;
                }

                string name = reset ? string.Empty : Path.GetFileName(imagePath!);
                if (menu)
                    vm.MenuBackgroundName = name;
                else
                    vm.LoadingBackgroundName = name;
                vm.Save();
            }
            catch (Exception ex)
            {
                ConsoleManager.ShowError(ex.Message);
            }
            finally
            {
                _changingBackground = false;
                UpdateBackgroundStatuses();
            }
        }


        private async Task<string?> PickBackgroundImageAsync()
        {
            var provider = TopLevel.GetTopLevel(this)?.StorageProvider;
            if (provider == null)
                return null;

            var localization = LocalizationService.Instance;
            var files = await provider.OpenFilePickerAsync(new Avalonia.Platform.Storage.FilePickerOpenOptions
            {
                Title = localization.Get("BackgroundChooseImage"),
                AllowMultiple = false,
                FileTypeFilter = new[]
                {
                    new Avalonia.Platform.Storage.FilePickerFileType(localization.Get("BackgroundImageTypes"))
                    {
                        Patterns = new[] { "*.png", "*.jpg", "*.jpeg", "*.webp", "*.bmp" }
                    }
                }
            });
            return files.Count > 0 ? files[0].Path.LocalPath : null;
        }

        private void RefreshMapBackgroundList()
        {
            string[] installed;
            try
            {
                installed = CustomBackgroundService.GetInstalledMaps();
            }
            catch (Exception ex)
            {
                ErrorLogger.LogError(nameof(RefreshMapBackgroundList), ex, "Could not enumerate installed maps");
                installed = Array.Empty<string>();
            }

            foreach (var selector in new[] { MapBackgroundSelector, FullMapBackgroundSelector })
            {
                string? previous = selector.SelectedItem as string;
                selector.ItemsSource = installed;
                selector.SelectedItem = previous;
            }

            RefreshMapBackgroundStatus();
        }

        private void RefreshMapBackgroundStatus()
        {
            Update(MapBackgroundSelector, MapBackgroundStatus, ChooseMapBackgroundButton, ResetMapBackgroundButton, fullScreen: false);
            Update(FullMapBackgroundSelector, FullMapBackgroundStatus, ChooseFullMapBackgroundButton, ResetFullMapBackgroundButton, fullScreen: true);

            void Update(ComboBox selector, TextBlock status, Button choose, Button reset, bool fullScreen)
            {
                if (selector == null || status == null || choose == null || reset == null)
                    return;

                string? selected = selector.SelectedItem as string;
                bool custom = false;
                if (selected != null)
                {
                    try
                    {
                        custom = fullScreen
                            ? CustomBackgroundService.HasFullMapBackground(selected)
                            : CustomBackgroundService.HasMapBackground(selected);
                    }
                    catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
                    {
                        ErrorLogger.LogError(nameof(RefreshMapBackgroundStatus), ex, selected);
                    }
                }

                choose.IsEnabled = selected != null && !_changingBackground;
                reset.IsEnabled = custom && !_changingBackground;
                string prefix = fullScreen ? "FullMapBackground" : "MapBackground";
                string key = selected == null ? "MapBackgroundHelp" : prefix + (custom ? "Custom" : "Default");
                status.Text = LocalizationService.Instance.Get(key);
            }
        }

        private void MapBackgroundSelector_SelectionChanged(object? sender, SelectionChangedEventArgs e) =>
            RefreshMapBackgroundStatus();

        private async void ChooseMapBackgroundButton_Click(object? sender, RoutedEventArgs e) =>
            await ChangeMapBackgroundAsync(MapBackgroundSelector, CustomBackgroundService.ChangeMapBackground, reset: false);

        private async void ResetMapBackgroundButton_Click(object? sender, RoutedEventArgs e) =>
            await ChangeMapBackgroundAsync(MapBackgroundSelector, CustomBackgroundService.ChangeMapBackground, reset: true);

        private async void ChooseFullMapBackgroundButton_Click(object? sender, RoutedEventArgs e) =>
            await ChangeMapBackgroundAsync(FullMapBackgroundSelector, CustomBackgroundService.ChangeFullMapBackground, reset: false);

        private async void ResetFullMapBackgroundButton_Click(object? sender, RoutedEventArgs e) =>
            await ChangeMapBackgroundAsync(FullMapBackgroundSelector, CustomBackgroundService.ChangeFullMapBackground, reset: true);

        private async Task ChangeMapBackgroundAsync(ComboBox selector,
            Func<string, string?, (bool Success, string Message)> change, bool reset)
        {
            if (_changingBackground || selector.SelectedItem is not string mapName)
                return;

            _changingBackground = true;
            RefreshMapBackgroundStatus();
            try
            {
                string? imagePath = reset ? null : await PickBackgroundImageAsync();
                if (!reset && imagePath == null)
                    return;

                var result = await Task.Run(() => change(mapName, imagePath));
                if (!result.Success)
                    ConsoleManager.ShowError(result.Message);
            }
            catch (Exception ex)
            {
                ConsoleManager.ShowError(ex.Message);
            }
            finally
            {
                _changingBackground = false;
                RefreshMapBackgroundStatus();
            }
        }


        private void DisableHardwareAccelerationToggle_Changed(object? sender, RoutedEventArgs e)
        {
            if (!_allowHardwareAccelerationRestart)
                return;

            if (DataContext is SettingsWindowViewModel vm && sender is ToggleSwitch toggle)
            {
                vm.DisableHardwareAcceleration = toggle.IsChecked ?? false;
                vm.Save();
            }

            Dispatcher.UIThread.Post(() =>
            {
                try
                {
                    var exePath = Environment.ProcessPath;
                    if (!string.IsNullOrWhiteSpace(exePath))
                    {
                        Process.Start(new ProcessStartInfo
                        {
                            FileName = exePath,
                            Arguments = "rebootas",
                            UseShellExecute = true,
                            WorkingDirectory = Path.GetDirectoryName(exePath) ?? Environment.CurrentDirectory
                        });
                    }
                }
                catch { }

                if (Application.Current?.ApplicationLifetime is Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime desktop &&
                    desktop.MainWindow is MainWindow mainWindow)
                {
                    mainWindow.ForceQuit();
                    return;
                }

                Environment.Exit(0);
            }, DispatcherPriority.Background);
        }

        private async void AddToSteamButton_Click(object? sender, RoutedEventArgs e)
        {
            if (_isRefreshingSteamButton)
                return;

            try
            {
                var exePath = Environment.ProcessPath;
                if (string.IsNullOrWhiteSpace(exePath))
                {
                    ConsoleManager.ShowError("Couldn't find the running Wauncher executable path.");
                    return;
                }

                await SteamShortcutManager.AddClassicCounterToSteamAsync(exePath);
                await RefreshSteamButtonStateAsync();
            }
            catch (Exception ex)
            {
                ConsoleManager.ShowError($"Failed to add ClassicCounter to Steam:\n{ex.Message}");
            }
        }

        private async void ClearCacheButton_Click(object? sender, RoutedEventArgs e)
        {
            if (sender is not Button btn)
                return;

            btn.IsEnabled = false;
            btn.Content = "Clearing...";

            try
            {
                await Task.Run(DownloadManager.Cleanup7zFiles);
                btn.Content = "Cleared!";
            }
            catch
            {
                btn.Content = "Failed";
            }
            finally
            {
                await Task.Delay(2000);
                btn.Content = "Clear Cache";
                btn.IsEnabled = true;
            }
        }

        private void SizeCompact_Click(object? sender, RoutedEventArgs e)
        {
            if (TopLevel.GetTopLevel(this) is Window win)
            {
                win.WindowState = WindowState.Normal;
                win.Width = 960;
                win.Height = 540;
            }
        }

        private void SizeStandard_Click(object? sender, RoutedEventArgs e)
        {
            if (TopLevel.GetTopLevel(this) is Window win)
            {
                win.WindowState = WindowState.Normal;
                win.Width = 1080;
                win.Height = 600;
            }
        }

        private void SizeLarge_Click(object? sender, RoutedEventArgs e)
        {
            if (TopLevel.GetTopLevel(this) is Window win)
            {
                win.WindowState = WindowState.Normal;
                win.Width = 1280;
                win.Height = 720;
            }
        }

        private async void ChooseGameFolderButton_Click(object? sender, RoutedEventArgs e)
        {
            try
            {
                var topLevel = TopLevel.GetTopLevel(this);
                if (topLevel == null) return;

                var folders = await topLevel.StorageProvider.OpenFolderPickerAsync(new Avalonia.Platform.Storage.FolderPickerOpenOptions
                {
                    Title = "Выберите папку с игрой ClassicCounter (где csgo.exe)",
                    AllowMultiple = false
                });

                if (folders != null && folders.Count > 0)
                {
                    var selectedPath = folders[0].Path.LocalPath;
                    if (Wauncher.Services.GamePathService.SetGameDirectory(selectedPath, out var err))
                    {
                        if (DataContext is SettingsWindowViewModel vm)
                        {
                            vm.GameDirectory = selectedPath;
                        }
                        UpdateGameDirectoryStatus();
                        if (VisualRoot is MainWindow win && win.DataContext is MainWindowViewModel mainVm)
                        {
                            _ = mainVm.UpdateService.CheckForUpdatesAsync();
                        }
                    }
                    else
                    {
                        ConsoleManager.ShowError(err);
                    }
                }
            }
            catch (Exception ex)
            {
                ConsoleManager.ShowError($"Ошибка: {ex.Message}");
            }
        }

        private void AutoDetectGameFolderButton_Click(object? sender, RoutedEventArgs e)
        {
            if (Wauncher.Services.GamePathService.TryAutoDetect(out var detectedPath))
            {
                Wauncher.Services.GamePathService.SetGameDirectory(detectedPath, out _);
                if (DataContext is SettingsWindowViewModel vm)
                {
                    vm.GameDirectory = detectedPath;
                }
                UpdateGameDirectoryStatus();
                if (VisualRoot is MainWindow win && win.DataContext is MainWindowViewModel mainVm)
                {
                    _ = mainVm.UpdateService.CheckForUpdatesAsync();
                }
                ConsoleManager.ShowInfo($"Папка с игрой успешно найдена:\n{detectedPath}");
            }
            else
            {
                ConsoleManager.ShowError("Не удалось автоматически найти папку с игрой ClassicCounter.\nПожалуйста, укажите папку вручную через кнопку «Выбрать папку».");
            }
        }

        private void InstallToGameFolderButton_Click(object? sender, RoutedEventArgs e)
        {
            if (Wauncher.Services.GamePathService.InstallToGameFolder(out var msg))
            {
                ConsoleManager.ShowInfo(msg);
            }
            else
            {
                ConsoleManager.ShowError(msg);
            }
        }

        private void UpdateGameDirectoryStatus()
        {
            RefreshMapBackgroundList();
            UpdateBackgroundStatuses();
            try
            {
                var currentDir = Wauncher.Services.GamePathService.GetGameDirectory();
                bool hasGame = Wauncher.Services.GamePathService.HasGame(currentDir);
                if (this.FindControl<TextBlock>("GameDirectoryStatusText") is TextBlock statusText)
                {
                    statusText.Text = hasGame ? currentDir : $"{currentDir} (csgo.exe не найден)";
                }
            }
            catch { }
        }

        private async void ChooseMusicFolderButton_Click(object? sender, RoutedEventArgs e)
        {
            try
            {
                var topLevel = TopLevel.GetTopLevel(this);
                if (topLevel == null) return;

                var folders = await topLevel.StorageProvider.OpenFolderPickerAsync(new Avalonia.Platform.Storage.FolderPickerOpenOptions
                {
                    Title = "Select Folder with Music Tracks (.mp3, .wav, .ogg, .flac)",
                    AllowMultiple = false
                });

                if (folders != null && folders.Count > 0)
                {
                    var selectedPath = folders[0].Path.LocalPath;
                    if (DataContext is SettingsWindowViewModel vm)
                    {
                        vm.MusicFolder = selectedPath;
                        var music = Wauncher.Services.MusicPlayerService.Instance;
                        music.LoadTracksFromFolder(selectedPath);
                        if (music.HasTracks)
                        {
                            music.PlayWithFadeIn(music.Volume, 2.5);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ConsoleManager.ShowError($"Failed to choose folder: {ex.Message}");
            }
        }

        private void ResetMusicFolderButton_Click(object? sender, RoutedEventArgs e)
        {
            if (DataContext is SettingsWindowViewModel vm)
            {
                vm.MusicFolder = string.Empty;
                Wauncher.Services.MusicPlayerService.Instance.LoadTracksFromFolder(null);
            }
        }

        private void PlayNoscopeSound_Click(object? sender, RoutedEventArgs e)
        {
            Wauncher.Services.QuakeSoundService.PlayPreview();
        }

        private async void ChangeNoscopeSound_Click(object? sender, RoutedEventArgs e)
        {
            try
            {
                var topLevel = TopLevel.GetTopLevel(this);
                if (topLevel == null) return;

                var files = await topLevel.StorageProvider.OpenFilePickerAsync(new Avalonia.Platform.Storage.FilePickerOpenOptions
                {
                    Title = "Выберите звук для трикшота (Trickshot Sound)",
                    AllowMultiple = false,
                    FileTypeFilter = new[]
                    {
                        new Avalonia.Platform.Storage.FilePickerFileType("Audio Files (*.mp3;*.wav)")
                        {
                            Patterns = new[] { "*.mp3", "*.wav" }
                        },
                        new Avalonia.Platform.Storage.FilePickerFileType("All Files (*.*)")
                        {
                            Patterns = new[] { "*.*" }
                        }
                    }
                });

                if (files != null && files.Count > 0)
                {
                    var selectedFile = files[0].Path.LocalPath;
                    var fileName = Path.GetFileName(selectedFile);

                    if (Wauncher.Services.QuakeSoundService.ChangeSound(selectedFile, out var error))
                    {
                        if (DataContext is SettingsWindowViewModel vm)
                        {
                            vm.NoscopeSoundName = fileName;
                        }
                        UpdateNoscopeStatus();
                        Wauncher.Services.QuakeSoundService.PlayPreview();
                    }
                    else
                    {
                        ConsoleManager.ShowError($"Не удалось заменить звук: {error}");
                    }
                }
            }
            catch (Exception ex)
            {
                ConsoleManager.ShowError($"Ошибка при выборе звука: {ex.Message}");
            }
        }

        private void ResetNoscopeSound_Click(object? sender, RoutedEventArgs e)
        {
            if (Wauncher.Services.QuakeSoundService.ResetToDefault(out var error))
            {
                if (DataContext is SettingsWindowViewModel vm)
                {
                    vm.NoscopeSoundName = "Quake (Default)";
                }
                UpdateNoscopeStatus();
                Wauncher.Services.QuakeSoundService.PlayPreview();
            }
            else
            {
                ConsoleManager.ShowError($"Ошибка сброса звука: {error}");
            }
        }

        private void OpenQuakeFolder_Click(object? sender, RoutedEventArgs e)
        {
            Wauncher.Services.QuakeSoundService.OpenFolder();
        }

        private async Task RefreshSteamButtonStateAsync()
        {
            if (AddToSteamButton == null)
                return;

            try
            {
                _isRefreshingSteamButton = true;
                AddToSteamButton.IsEnabled = false;
                AddToSteamButton.Content = "Checking...";

                var exePath = Environment.ProcessPath;
                bool isAdded = !string.IsNullOrWhiteSpace(exePath) &&
                               await SteamShortcutManager.IsClassicCounterAddedToSteamAsync(exePath);

                AddToSteamButton.Content = isAdded ? "✓ Added" : "Add to Steam";
                AddToSteamButton.IsEnabled = !isAdded;
            }
            catch
            {
                AddToSteamButton.Content = "Add to Steam";
                AddToSteamButton.IsEnabled = true;
            }
            finally
            {
                _isRefreshingSteamButton = false;
            }
        }
    }
}
