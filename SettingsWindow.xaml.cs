using System.Windows;
using System.Windows.Controls;
using FluentRepoInfo.Models;
using FluentRepoInfo.Services;
using Microsoft.Win32;

namespace FluentRepoInfo;

public partial class SettingsWindow : Window
{
    private readonly ToolPathResolver _resolver;
    private readonly ToolSettings _originalSettings;
    private ToolSettings _settings;
    private bool _suppressEvents;

    public SettingsWindow(ToolSettings settings, ToolPathResolver resolver)
    {
        _originalSettings = settings;
        _settings = CloneSettings(settings);
        _resolver = resolver;
        _suppressEvents = true;
        InitializeComponent();
        LoadSettings();
        _suppressEvents = false;
        ApplyLoc();
        Loc.Instance.StringChanged += (_, _) => ApplyLoc();
    }

    private static ToolSettings CloneSettings(ToolSettings s) => new()
    {
        UseEnvVarTokei = s.UseEnvVarTokei,
        TokeiPath = s.TokeiPath,
        UseEnvVarOnefetch = s.UseEnvVarOnefetch,
        OnefetchPath = s.OnefetchPath,
        Language = s.Language,
        Theme = s.Theme
    };

    private void PopulateCombos()
    {
        var loc = Loc.Instance;
        _suppressEvents = true;
        ThemeCombo.Items.Clear();
        ThemeCombo.Items.Add(new ThemeItem(loc["ThemeSystem"], "System"));
        ThemeCombo.Items.Add(new ThemeItem(loc["ThemeLight"], "Light"));
        ThemeCombo.Items.Add(new ThemeItem(loc["ThemeDark"], "Dark"));

        LangCombo.Items.Clear();
        LangCombo.Items.Add(new LangItem("English", "EN"));
        LangCombo.Items.Add(new LangItem("中文", "ZH"));

        ThemeCombo.SelectedIndex = _settings.Theme switch
        {
            "Light" => 1, "Dark" => 2, _ => 0
        };
        LangCombo.SelectedIndex = _settings.Language switch
        {
            "ZH" => 1, _ => 0
        };
        _suppressEvents = false;
    }

    private void LoadSettings()
    {
        TokeiEnvCheckBox.IsChecked = _settings.UseEnvVarTokei;
        OnefetchEnvCheckBox.IsChecked = _settings.UseEnvVarOnefetch;
        TokeiPathBox.Text = _settings.TokeiPath ?? "";
        OnefetchPathBox.Text = _settings.OnefetchPath ?? "";
        PopulateCombos();
        UpdateTokeiPathEnabled();
        UpdateOnefetchPathEnabled();
        RefreshVersions();
    }

    private void ApplyLoc()
    {
        var loc = Loc.Instance;
        Title = loc["Settings"];
        TitleText.Text = loc["ToolConfiguration"];
        AppearanceHeader.Text = loc["Appearance"];
        ThemeLabel.Text = loc["Theme"];
        LangLabel.Text = loc["LanguageLabel"];
        TokeiEnvCheckBox.Content = loc["UsePathEnvVar"];
        TokeiBrowseBtn.Content = loc["Browse"];
        TokeiVersionLabel.Text = loc["VersionLabel"];
        OnefetchEnvCheckBox.Content = loc["UsePathEnvVar"];
        OnefetchBrowseBtn.Content = loc["Browse"];
        OnefetchVersionLabel.Text = loc["VersionLabel"];
        OkBtn.Content = loc["OK"];
        CancelBtn.Content = loc["Cancel"];
        PopulateCombos();
    }

    private void UpdateTokeiPathEnabled()
    {
        var useEnv = TokeiEnvCheckBox.IsChecked == true;
        TokeiPathSection.IsEnabled = !useEnv;
        TokeiPathSection.Opacity = useEnv ? 0.6 : 1.0;
    }

    private void UpdateOnefetchPathEnabled()
    {
        var useEnv = OnefetchEnvCheckBox.IsChecked == true;
        OnefetchPathSection.IsEnabled = !useEnv;
        OnefetchPathSection.Opacity = useEnv ? 0.6 : 1.0;
    }

    private async void RefreshVersions()
    {
        var loc = Loc.Instance;
        TokeiVersionText.Text = loc["Checking"];
        OnefetchVersionText.Text = loc["Checking"];

        var tokeiVer = await _resolver.GetTokeiVersionAsync();
        var onefetchVer = await _resolver.GetOnefetchVersionAsync();

        TokeiVersionText.Text = tokeiVer ?? loc["NotFound"];
        OnefetchVersionText.Text = onefetchVer ?? loc["NotFound"];

        TokeiStatusText.Visibility = tokeiVer is null ? Visibility.Visible : Visibility.Collapsed;
        TokeiStatusText.Text = $"tokei {loc["NotFoundPleaseInstall"]}";
        OnefetchStatusText.Visibility = onefetchVer is null ? Visibility.Visible : Visibility.Collapsed;
        OnefetchStatusText.Text = $"onefetch {loc["NotFoundPleaseInstall"]}";
    }

    private void TokeiEnvCheckBox_Changed(object sender, RoutedEventArgs e)
    {
        if (_suppressEvents) return;
        UpdateTokeiPathEnabled();
        RefreshWithCurrentSettings();
    }

    private void OnefetchEnvCheckBox_Changed(object sender, RoutedEventArgs e)
    {
        if (_suppressEvents) return;
        UpdateOnefetchPathEnabled();
        RefreshWithCurrentSettings();
    }

    private void TokeiBrowse_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "Executable files (*.exe)|*.exe|All files (*.*)|*.*",
            Title = Loc.Instance["SelectTokeiExe"]
        };
        if (dialog.ShowDialog() == true)
            TokeiPathBox.Text = dialog.FileName;
    }

    private void OnefetchBrowse_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "Executable files (*.exe)|*.exe|All files (*.*)|*.*",
            Title = Loc.Instance["SelectOnefetchExe"]
        };
        if (dialog.ShowDialog() == true)
            OnefetchPathBox.Text = dialog.FileName;
    }

    private void LangCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressEvents) return;
        if (LangCombo.SelectedItem is not LangItem item) return;
        _settings.Language = item.Value;
        Loc.Instance.Current = item.Value == "ZH" ? AppLanguage.ZH : AppLanguage.EN;
    }

    private void ThemeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressEvents) return;
        if (ThemeCombo.SelectedItem is not ThemeItem item) return;
        _settings.Theme = item.Value;
        App.ApplyTheme(_settings.GetTheme());
    }

    private void RefreshWithCurrentSettings()
    {
        var temp = new ToolSettings
        {
            UseEnvVarTokei = TokeiEnvCheckBox.IsChecked == true,
            TokeiPath = TokeiPathBox.Text.Trim(),
            UseEnvVarOnefetch = OnefetchEnvCheckBox.IsChecked == true,
            OnefetchPath = OnefetchPathBox.Text.Trim(),
            Language = _settings.Language,
            Theme = _settings.Theme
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

        if (ThemeCombo.SelectedItem is ThemeItem themeItem)
            _settings.Theme = themeItem.Value;
        if (LangCombo.SelectedItem is LangItem langItem)
            _settings.Language = langItem.Value;

        CopySettings(_settings, _originalSettings);
        _originalSettings.Save();
        _resolver.UpdateSettings(_originalSettings);
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        Loc.Instance.Current = _originalSettings.GetLanguage();
        App.ApplyTheme(_originalSettings.GetTheme());
        _resolver.UpdateSettings(_originalSettings);
        DialogResult = false;
    }

    private static void CopySettings(ToolSettings src, ToolSettings dst)
    {
        dst.UseEnvVarTokei = src.UseEnvVarTokei;
        dst.TokeiPath = src.TokeiPath;
        dst.UseEnvVarOnefetch = src.UseEnvVarOnefetch;
        dst.OnefetchPath = src.OnefetchPath;
        dst.Language = src.Language;
        dst.Theme = src.Theme;
    }

    private record ThemeItem(string Display, string Value) { public override string ToString() => Display; }
    private record LangItem(string Display, string Value) { public override string ToString() => Display; }
}
