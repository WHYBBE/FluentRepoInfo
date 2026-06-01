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
        Theme = s.Theme,
        UseAutoWorkHours = s.UseAutoWorkHours,
        WorkStartHour = s.WorkStartHour,
        WorkEndHour = s.WorkEndHour,
        ShowCommitsHeatmap = s.ShowCommitsHeatmap,
        ShowLineChangesHeatmap = s.ShowLineChangesHeatmap,
        Show996Index = s.Show996Index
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
        LoadWorkHoursSettings();
        LoadHeatmapSettings();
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
        WorkHoursHeader.Text = loc["Index996"];
        Show996IndexCheckBox.Content = loc["Show996Index"];
        AutoWorkHoursCheckBox.Content = loc["AutoDetectWorkHours"];
        WorkStartLabel.Text = loc["WorkStart"];
        WorkEndLabel.Text = loc["WorkEnd"];
        HeatmapHeader.Text = loc["ContributionHeatmap"];
        ShowCommitsHeatmapCheckBox.Content = loc["ShowCommitHeatmap"];
        ShowLineChangesHeatmapCheckBox.Content = loc["ShowLineChangesHeatmap"];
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

    private void LoadWorkHoursSettings()
    {
        _suppressEvents = true;
        Show996IndexCheckBox.IsChecked = _settings.Show996Index;
        AutoWorkHoursCheckBox.IsChecked = _settings.UseAutoWorkHours;
        PopulateWorkHourCombos();
        _suppressEvents = false;
        UpdateWorkHoursEnabled();
    }

    private void PopulateWorkHourCombos()
    {
        _suppressEvents = true;
        WorkStartCombo.Items.Clear();
        WorkEndCombo.Items.Clear();
        for (double h = 6; h <= 22; h += 0.5)
        {
            var label = h == (int)h ? $"{(int)h}:00" : $"{(int)h}:30";
            WorkStartCombo.Items.Add(new HourItem(label, h));
            if (h <= 23)
                WorkEndCombo.Items.Add(new HourItem(label, h));
        }

        SelectClosestHour(WorkStartCombo, _settings.WorkStartHour);
        SelectClosestHour(WorkEndCombo, _settings.WorkEndHour);
        _suppressEvents = false;
    }

    private static void SelectClosestHour(System.Windows.Controls.ComboBox combo, double target)
    {
        var best = 0;
        var bestDiff = double.MaxValue;
        for (int i = 0; i < combo.Items.Count; i++)
        {
            if (combo.Items[i] is HourItem item)
            {
                var diff = Math.Abs(item.Value - target);
                if (diff < bestDiff) { bestDiff = diff; best = i; }
            }
        }
        combo.SelectedIndex = best;
    }

    private void UpdateWorkHoursEnabled()
    {
        var enabled = Show996IndexCheckBox.IsChecked == true;
        var auto = AutoWorkHoursCheckBox.IsChecked == true;
        WorkHoursDetailSection.IsEnabled = enabled && !auto;
        WorkHoursDetailSection.Opacity = (enabled && !auto) ? 1.0 : 0.6;
        AutoWorkHoursCheckBox.IsEnabled = enabled;
        AutoWorkHoursCheckBox.Opacity = enabled ? 1.0 : 0.6;
    }

    private void Show996Index_Changed(object sender, RoutedEventArgs e)
    {
        if (_suppressEvents) return;
        _settings.Show996Index = Show996IndexCheckBox.IsChecked == true;
        UpdateWorkHoursEnabled();
    }

    private void AutoWorkHours_Changed(object sender, RoutedEventArgs e)
    {
        if (_suppressEvents) return;
        _settings.UseAutoWorkHours = AutoWorkHoursCheckBox.IsChecked == true;
        UpdateWorkHoursEnabled();
    }

    private void LoadHeatmapSettings()
    {
        _suppressEvents = true;
        ShowCommitsHeatmapCheckBox.IsChecked = _settings.ShowCommitsHeatmap;
        ShowLineChangesHeatmapCheckBox.IsChecked = _settings.ShowLineChangesHeatmap;
        _suppressEvents = false;
    }

    private void HeatmapCheckBox_Changed(object sender, RoutedEventArgs e)
    {
        if (_suppressEvents) return;
        _settings.ShowCommitsHeatmap = ShowCommitsHeatmapCheckBox.IsChecked == true;
        _settings.ShowLineChangesHeatmap = ShowLineChangesHeatmapCheckBox.IsChecked == true;
    }

    private void WorkStartCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressEvents) return;
        if (WorkStartCombo.SelectedItem is HourItem item)
            _settings.WorkStartHour = item.Value;
    }

    private void WorkEndCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressEvents) return;
        if (WorkEndCombo.SelectedItem is HourItem item)
            _settings.WorkEndHour = item.Value;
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

        _settings.UseAutoWorkHours = AutoWorkHoursCheckBox.IsChecked == true;
        _settings.Show996Index = Show996IndexCheckBox.IsChecked == true;
        if (WorkStartCombo.SelectedItem is HourItem startItem)
            _settings.WorkStartHour = startItem.Value;
        if (WorkEndCombo.SelectedItem is HourItem endItem)
            _settings.WorkEndHour = endItem.Value;

        _settings.ShowCommitsHeatmap = ShowCommitsHeatmapCheckBox.IsChecked == true;
        _settings.ShowLineChangesHeatmap = ShowLineChangesHeatmapCheckBox.IsChecked == true;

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
        dst.UseAutoWorkHours = src.UseAutoWorkHours;
        dst.WorkStartHour = src.WorkStartHour;
        dst.WorkEndHour = src.WorkEndHour;
        dst.ShowCommitsHeatmap = src.ShowCommitsHeatmap;
        dst.ShowLineChangesHeatmap = src.ShowLineChangesHeatmap;
        dst.Show996Index = src.Show996Index;
    }

    private record ThemeItem(string Display, string Value) { public override string ToString() => Display; }
    private record LangItem(string Display, string Value) { public override string ToString() => Display; }
    private record HourItem(string Display, double Value) { public override string ToString() => Display; }
}
