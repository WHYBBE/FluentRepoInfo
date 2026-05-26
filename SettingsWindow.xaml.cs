using System.Windows;
using FluentRepoInfo.Models;
using FluentRepoInfo.Services;
using Microsoft.Win32;

namespace FluentRepoInfo;

public partial class SettingsWindow : Window
{
    private readonly ToolPathResolver _resolver;
    private ToolSettings _settings;

    public SettingsWindow(ToolSettings settings, ToolPathResolver resolver)
    {
        _settings = settings;
        _resolver = resolver;
        InitializeComponent();
        LoadSettings();
    }

    private void LoadSettings()
    {
        TokeiEnvCheckBox.IsChecked = _settings.UseEnvVarTokei;
        OnefetchEnvCheckBox.IsChecked = _settings.UseEnvVarOnefetch;
        TokeiPathBox.Text = _settings.TokeiPath ?? "";
        OnefetchPathBox.Text = _settings.OnefetchPath ?? "";
        UpdateTokeiPathEnabled();
        UpdateOnefetchPathEnabled();
        RefreshVersions();
    }

    private void UpdateTokeiPathEnabled()
    {
        var useEnv = TokeiEnvCheckBox.IsChecked == true;
        TokeiPathSection.IsEnabled = !useEnv;
        TokeiPathSection.Opacity = useEnv ? 0.4 : 1.0;
    }

    private void UpdateOnefetchPathEnabled()
    {
        var useEnv = OnefetchEnvCheckBox.IsChecked == true;
        OnefetchPathSection.IsEnabled = !useEnv;
        OnefetchPathSection.Opacity = useEnv ? 0.4 : 1.0;
    }

    private async void RefreshVersions()
    {
        TokeiVersionText.Text = "Checking...";
        OnefetchVersionText.Text = "Checking...";

        var tokeiVer = await _resolver.GetTokeiVersionAsync();
        var onefetchVer = await _resolver.GetOnefetchVersionAsync();

        TokeiVersionText.Text = tokeiVer ?? "Not found";
        OnefetchVersionText.Text = onefetchVer ?? "Not found";

        TokeiStatusText.Visibility = tokeiVer is null ? Visibility.Visible : Visibility.Collapsed;
        TokeiStatusText.Text = "tokei not found — please install or specify path";
        OnefetchStatusText.Visibility = onefetchVer is null ? Visibility.Visible : Visibility.Collapsed;
        OnefetchStatusText.Text = "onefetch not found — please install or specify path";
    }

    private void TokeiEnvCheckBox_Changed(object sender, RoutedEventArgs e)
    {
        UpdateTokeiPathEnabled();
        RefreshWithCurrentSettings();
    }

    private void OnefetchEnvCheckBox_Changed(object sender, RoutedEventArgs e)
    {
        UpdateOnefetchPathEnabled();
        RefreshWithCurrentSettings();
    }

    private void TokeiBrowse_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "Executable files (*.exe)|*.exe|All files (*.*)|*.*",
            Title = "Select tokei executable"
        };
        if (dialog.ShowDialog() == true)
            TokeiPathBox.Text = dialog.FileName;
    }

    private void OnefetchBrowse_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "Executable files (*.exe)|*.exe|All files (*.*)|*.*",
            Title = "Select onefetch executable"
        };
        if (dialog.ShowDialog() == true)
            OnefetchPathBox.Text = dialog.FileName;
    }

    private void RefreshWithCurrentSettings()
    {
        var temp = new ToolSettings
        {
            UseEnvVarTokei = TokeiEnvCheckBox.IsChecked == true,
            TokeiPath = TokeiPathBox.Text.Trim(),
            UseEnvVarOnefetch = OnefetchEnvCheckBox.IsChecked == true,
            OnefetchPath = OnefetchPathBox.Text.Trim()
        };
        _resolver.UpdateSettings(temp);
        RefreshVersions();
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        _settings.UseEnvVarTokei = TokeiEnvCheckBox.IsChecked == true;
        _settings.TokeiPath = string.IsNullOrWhiteSpace(TokeiPathBox.Text) ? null : TokeiPathBox.Text.Trim();
        _settings.UseEnvVarOnefetch = OnefetchEnvCheckBox.IsChecked == true;
        _settings.OnefetchPath = string.IsNullOrWhiteSpace(OnefetchPathBox.Text) ? null : OnefetchPathBox.Text.Trim();
        _settings.Save();
        _resolver.UpdateSettings(_settings);
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        _resolver.UpdateSettings(_settings);
        DialogResult = false;
    }
}
