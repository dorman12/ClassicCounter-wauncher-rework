using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Wauncher.ViewModels
{
    public partial class AppearanceWindowViewModel : ViewModelBase
    {
        public static event EventHandler<ColorTheme>? ColorThemeChanged;
        public static ColorTheme? CurrentActiveTheme { get; private set; }

        [ObservableProperty]
        private ColorTheme _currentTheme = ColorTheme.Glass();

        public IReadOnlyList<ColorTheme> BuiltInThemes { get; } = ColorTheme.GetPredefinedThemes().ToArray();
        public IReadOnlyList<ColorTheme> CustomProfiles { get; private set; } = Array.Empty<ColorTheme>();


        public AppearanceWindowViewModel()
        {
            ReloadThemes();
            LoadSavedTheme();
        }

        private void ReloadThemes() => CustomProfiles = SettingsWindowViewModel.LoadCustomProfiles();

        public void SelectTheme(ColorTheme theme)
        {
            CurrentTheme = new ColorTheme(theme);
            ApplyTheme();
        }

        public void SaveCurrentAsNewProfile(string name)
        {
            var custom = SettingsWindowViewModel.LoadCustomProfiles(throwOnError: true);
            name = name.Trim();
            if (name.Length == 0)
            {
                var usedNames = custom.Select(t => t.ThemeName).ToHashSet(StringComparer.OrdinalIgnoreCase);
                int number = 1;
                while (usedNames.Contains($"Profile {number}"))
                    number++;
                name = $"Profile {number}";
            }

            var profile = new ColorTheme(CurrentTheme) { ThemeName = name };
            custom.RemoveAll(t => string.Equals(t.ThemeName, name, StringComparison.OrdinalIgnoreCase));
            custom.Add(profile);
            SettingsWindowViewModel.SaveCustomProfiles(custom);

            ReloadThemes();
            SelectTheme(profile);
        }

        public void DeleteCustomProfile(string name)
        {
            var custom = SettingsWindowViewModel.LoadCustomProfiles(throwOnError: true);
            if (custom.RemoveAll(t => string.Equals(t.ThemeName, name, StringComparison.OrdinalIgnoreCase)) == 0)
                return;

            SettingsWindowViewModel.SaveCustomProfiles(custom);
            ReloadThemes();
            if (string.Equals(CurrentTheme.ThemeName, name, StringComparison.OrdinalIgnoreCase))
                ResetToDefault();
        }


        public void ResetToDefault()
        {
            CurrentTheme = new ColorTheme(ColorTheme.Glass());
            ApplyTheme();
        }

        public void ApplyThemeChanges()
        {
            ApplyTheme();
        }

        private void ApplyTheme()
        {
            CurrentActiveTheme = CurrentTheme;
            ColorThemeChanged?.Invoke(this, CurrentTheme);
            SaveCurrentTheme();
        }

        private void SaveCurrentTheme()
        {
            try
            {
                var settings = SettingsWindowViewModel.LoadGlobal();
                settings.SaveColorTheme(CurrentTheme);
            }
            catch { }
        }

        private void LoadSavedTheme()
        {
            try
            {
                var settings = SettingsWindowViewModel.LoadGlobal();
                var savedTheme = settings.LoadColorTheme();
                if (savedTheme != null)
                {
                    CurrentTheme = savedTheme;
                }
                CurrentActiveTheme = CurrentTheme;
            }
            catch { }
        }
    }
}