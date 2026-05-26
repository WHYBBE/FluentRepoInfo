using System.Windows;
using System.Windows.Media;
using FluentRepoInfo.Models;
using FluentRepoInfo.Services;

namespace FluentRepoInfo;

public partial class App : System.Windows.Application
{
    public static void Log(string message) { }

    private static AppTheme _currentTheme = AppTheme.System;

    public static bool IsDarkMode =>
        _currentTheme == AppTheme.Dark ||
        (_currentTheme == AppTheme.System && IsSystemDarkMode());

    protected override void OnStartup(StartupEventArgs e)
    {
        var settings = ToolSettings.Load();
        Loc.Instance.Current = settings.GetLanguage();
        ApplyTheme(settings.GetTheme());
        base.OnStartup(e);
    }

    public static void ApplyTheme(AppTheme theme)
    {
        if (Current is null) return;
        _currentTheme = theme;

        Current.ThemeMode = theme switch
        {
            AppTheme.Light => System.Windows.ThemeMode.Light,
            AppTheme.Dark => System.Windows.ThemeMode.Dark,
            _ => System.Windows.ThemeMode.System
        };

        var isDark = IsDarkMode;

        Current.Resources["CardBackgroundBrush"] = new SolidColorBrush(
            isDark ? System.Windows.Media.Color.FromRgb(44, 44, 44) : System.Windows.Media.Color.FromRgb(255, 255, 255));
        Current.Resources["DividerStrokeBrush"] = new SolidColorBrush(
            isDark ? System.Windows.Media.Color.FromRgb(76, 76, 76) : System.Windows.Media.Color.FromRgb(229, 229, 229));
        Current.Resources["ControlAltBrush"] = new SolidColorBrush(
            isDark ? System.Windows.Media.Color.FromRgb(32, 32, 32) : System.Windows.Media.Color.FromRgb(245, 245, 245));
        Current.Resources["SidebarBackgroundBrush"] = new SolidColorBrush(
            isDark ? System.Windows.Media.Color.FromRgb(32, 32, 32) : System.Windows.Media.Color.FromRgb(245, 245, 245));
        Current.Resources["StatusBarBackgroundBrush"] = new SolidColorBrush(
            isDark ? System.Windows.Media.Color.FromRgb(32, 32, 32) : System.Windows.Media.Color.FromRgb(245, 245, 245));
        Current.Resources["AuthorAvatarBrush"] = new SolidColorBrush(
            isDark ? System.Windows.Media.Color.FromRgb(76, 76, 76) : System.Windows.Media.Color.FromRgb(234, 234, 234));
        Current.Resources["SubtleTextBrush"] = new SolidColorBrush(
            isDark ? System.Windows.Media.Color.FromArgb(180, 200, 200, 200) : System.Windows.Media.Color.FromArgb(130, 100, 100, 100));
        Current.Resources["VerySubtleTextBrush"] = new SolidColorBrush(
            isDark ? System.Windows.Media.Color.FromArgb(110, 200, 200, 200) : System.Windows.Media.Color.FromArgb(70, 100, 100, 100));
        Current.Resources["DropHighlightBrush"] = new SolidColorBrush(
            isDark ? System.Windows.Media.Color.FromArgb(60, 96, 156, 255) : System.Windows.Media.Color.FromArgb(48, 0, 120, 215));
        Current.Resources["ErrorTextBrush"] = new SolidColorBrush(
            isDark ? System.Windows.Media.Color.FromRgb(255, 109, 97) : System.Windows.Media.Color.FromRgb(196, 43, 28));
        Current.Resources["HoverHighlightBrush"] = new SolidColorBrush(
            isDark ? System.Windows.Media.Color.FromArgb(40, 200, 200, 200) : System.Windows.Media.Color.FromArgb(25, 128, 128, 128));
        Current.Resources["DisabledSectionBrush"] = new SolidColorBrush(
            isDark ? System.Windows.Media.Color.FromArgb(150, 200, 200, 200) : System.Windows.Media.Color.FromArgb(100, 100, 100, 100));
        Current.Resources["SidebarHoverBrush"] = new SolidColorBrush(
            isDark ? System.Windows.Media.Color.FromRgb(55, 55, 55) : System.Windows.Media.Color.FromRgb(234, 234, 234));
        Current.Resources["SidebarButtonForegroundBrush"] = new SolidColorBrush(
            isDark ? System.Windows.Media.Color.FromRgb(220, 220, 220) : System.Windows.Media.Color.FromRgb(60, 60, 60));
        Current.Resources["SidebarButtonHoverBrush"] = new SolidColorBrush(
            isDark ? System.Windows.Media.Color.FromRgb(60, 60, 60) : System.Windows.Media.Color.FromRgb(220, 220, 220));
    }

    public static bool IsSystemDarkMode()
    {
        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("AppsUseLightTheme") is int value && value == 0;
        }
        catch { return false; }
    }
}
