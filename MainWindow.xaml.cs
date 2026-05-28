using System.IO;
using System.Windows;
using System.Windows.Controls;
using FluentRepoInfo.Helpers;
using FluentRepoInfo.Models;
using FluentRepoInfo.Services;
using FluentRepoInfo.ViewModels;

namespace FluentRepoInfo;

public partial class MainWindow : Window
{
    private readonly MainViewModel _vm;

    public MainWindow()
    {
        _vm = new MainViewModel();
        DataContext = _vm;
        _vm.PropertyChanged += ViewModel_PropertyChanged;
        _vm.SettingsChanged += ViewModel_SettingsChanged;
        Loc.Instance.StringChanged += (_, _) => UpdateLocStrings();
        InitializeComponent();
        UpdateToolsReadyUI();
        UpdateLocStrings();
        if (_vm.ToolsReady && _vm.OnefetchData is null)
            EmptyState.Visibility = Visibility.Visible;
    }

    private void UpdateLocStrings()
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(new Action(UpdateLocStrings));
            return;
        }
        var loc = Loc.Instance;
        PoweredByText.Text = $"{loc["PoweredBy"]}tokei{loc["And"]}onefetch";
    }

    protected override void OnDragEnter(System.Windows.DragEventArgs e)
    {
        base.OnDragEnter(e);
        if (e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop))
        {
            e.Effects = System.Windows.DragDropEffects.Copy;
            e.Handled = true;
            DropZone.Visibility = Visibility.Visible;
        }
    }

    protected override void OnDragOver(System.Windows.DragEventArgs e)
    {
        base.OnDragOver(e);
        if (e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop))
        {
            e.Effects = System.Windows.DragDropEffects.Copy;
            e.Handled = true;
        }
    }

    protected override void OnDragLeave(System.Windows.DragEventArgs e)
    {
        base.OnDragLeave(e);
        DropZone.Visibility = Visibility.Collapsed;
    }

    protected override void OnDrop(System.Windows.DragEventArgs e)
    {
        base.OnDrop(e);
        DropZone.Visibility = Visibility.Collapsed;
        if (!e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop)) return;
        var paths = (string[]?)e.Data.GetData(System.Windows.DataFormats.FileDrop);
        if (paths is null) return;
        foreach (var path in paths)
        {
            if (Directory.Exists(path))
                _vm.AddRepoByPath(path);
        }
    }

    private void ViewModel_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(new Action(() => ViewModel_PropertyChanged(sender, e)));
            return;
        }
        switch (e.PropertyName)
        {
            case nameof(MainViewModel.OnefetchData): UpdateOnefetchUI(); break;
            case nameof(MainViewModel.TokeiData): UpdateTokeiUI(); break;
            case nameof(MainViewModel.Code996Data): UpdateCode996UI(); break;
            case nameof(MainViewModel.ToolsReady): UpdateToolsReadyUI(); break;
        }
    }

    private void ViewModel_SettingsChanged(object? sender, EventArgs e)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(new Action(() => ViewModel_SettingsChanged(sender, e)));
            return;
        }

        var settingsWindow = new SettingsWindow(_vm.Settings, _vm.Resolver)
        {
            Owner = this
        };
        if (settingsWindow.ShowDialog() == true)
        {
            _vm.ApplySettings();
        }
    }

    private void UpdateToolsReadyUI()
    {
        if (!_vm.ToolsReady)
        {
            DetailScroll.Visibility = Visibility.Collapsed;
            EmptyState.Visibility = Visibility.Collapsed;
            ToolsNotReadyOverlay.Visibility = Visibility.Visible;
        }
        else
        {
            ToolsNotReadyOverlay.Visibility = Visibility.Collapsed;
        }
    }

    private void UpdateOnefetchUI()
    {
        var data = _vm.OnefetchData;
        var loc = Loc.Instance;
        if (data?.InfoFields is null)
        {
            DetailScroll.Visibility = Visibility.Collapsed;
            EmptyState.Visibility = _vm.ToolsReady ? Visibility.Visible : Visibility.Collapsed;
            return;
        }

        DetailScroll.Visibility = Visibility.Visible;
        EmptyState.Visibility = Visibility.Collapsed;
        ToolsNotReadyOverlay.Visibility = Visibility.Collapsed;

        string? repoName = null, description = null, headCommit = null, version = null, created = null;
        string? dependencies = null, lastChange = null, repoUrl = null, repoSize = null, license = null;
        var refs = new List<string>();
        int pendingAdded = 0, pendingDeleted = 0, pendingModified = 0;
        int totalContributors = 0, numberOfCommits = 0, branches = 0, tags = 0;
        long linesOfCode = 0, fileCount = 0;

        foreach (var field in data.InfoFields)
        {
            if (field is null) continue;
            switch (field)
            {
                case Models.OnefetchProjectInfo pi: repoName = pi.RepoName; branches = pi.NumberOfBranches; tags = pi.NumberOfTags; break;
                case Models.OnefetchDescriptionInfo di: description = di.Description; break;
                case Models.OnefetchHeadInfo hi: headCommit = hi.HeadRefs?.ShortCommitId; refs = hi.HeadRefs?.Refs ?? []; break;
                case Models.OnefetchPendingInfo pe: pendingAdded = pe.Added; pendingDeleted = pe.Deleted; pendingModified = pe.Modified; break;
                case Models.OnefetchVersionInfo vi: version = vi.Version; break;
                case Models.OnefetchCreatedInfo ci: created = ci.CreationDate; break;
                case Models.OnefetchDependenciesInfo dep: dependencies = dep.Dependencies; break;
                case Models.OnefetchLastChangeInfo lc: lastChange = lc.LastChange; break;
                case Models.OnefetchContributorsInfo co: totalContributors = co.TotalNumberOfAuthors; break;
                case Models.OnefetchUrlInfo ui: repoUrl = ui.RepoUrl; break;
                case Models.OnefetchCommitsInfo cm: numberOfCommits = cm.NumberOfCommits; break;
                case Models.OnefetchLocInfo lco: linesOfCode = lco.LinesOfCode; break;
                case Models.OnefetchSizeInfo si: repoSize = si.RepoSize; fileCount = si.FileCount; break;
                case Models.OnefetchLicenseInfo lic: license = lic.License; break;
            }
        }

        RepoTitle.Text = repoName ?? "Unknown";
        if (!string.IsNullOrWhiteSpace(description))
        {
            RepoDesc.Text = description;
            RepoDesc.Visibility = Visibility.Visible;
        }
        else
        {
            RepoDesc.Text = "";
            RepoDesc.Visibility = Visibility.Collapsed;
        }

        BuildLanguageBar(_vm.Languages);
        LanguageBarLabels.ItemsSource = _vm.Languages.Select(l => new LanguageDisplayUI(l.Name, LanguageColors.GetBrush(l.Name), $"{l.Percentage:F1}%")).ToList();

        var metrics = new List<FrameworkElement>
        {
            new MetricUI(loc["Commits"], numberOfCommits.ToString("N0")),
            new MetricUI(loc["Contributors"], totalContributors.ToString()),
            new MetricUI(loc["LinesOfCode"], linesOfCode.ToString("N0")),
            new MetricUI(loc["Files"], fileCount.ToString("N0")),
            new MetricUI(loc["Branch"], branches.ToString()),
            new MetricUI(loc["Tags"], tags.ToString()),
        };
        if (pendingAdded > 0 || pendingDeleted > 0 || pendingModified > 0)
            metrics.Add(new MetricUI(loc["Pending"], $"+{pendingAdded} -{pendingDeleted} ~{pendingModified}"));
        MetricsPanel.Children.Clear();
        foreach (var m in metrics) MetricsPanel.Children.Add(m);

        var gitInfoItems = new List<InfoDisplayItem>
        {
            new(loc["Head"], headCommit is not null ? $"{headCommit} ({string.Join(", ", refs)})" : "N/A"),
            new(loc["Version"], version ?? "N/A"),
            new(loc["Created"], created ?? "N/A"),
            new(loc["LastChange"], lastChange ?? "N/A"),
            new(loc["Size"], repoSize ?? "N/A"),
            new(loc["License"], license ?? "N/A"),
            new(loc["Dependencies"], dependencies ?? "N/A"),
            new(loc["URL"], repoUrl ?? "N/A"),
        };

        GitInfoPanel.ItemsSource = gitInfoItems;

        AuthorPanel.ItemsSource = _vm.Authors.Select(a => new AuthorDisplayUI(
            a.Name,
            a.Name.Length > 0 ? a.Name[..1].ToUpper() : "?",
            $"{a.Commits} {loc["CommitsLabel"]}",
            $"{a.Contribution}%"
        )).ToList();

        ChurnPanel.ItemsSource = _vm.Churns.Select(c => new ChurnDisplayUI(c.FilePath, $"{c.Commits} {loc["Changes"]}")).ToList();
    }

    private void BuildLanguageBar(List<LanguageDisplayItem> languages)
    {
        LanguageBarGrid.ColumnDefinitions.Clear();
        LanguageBarGrid.Children.Clear();

        var significant = languages.Where(l => l.Percentage >= 0.1).ToList();
        if (significant.Count == 0)
        {
            LanguageBarSection.Visibility = Visibility.Collapsed;
            return;
        }

        LanguageBarSection.Visibility = Visibility.Visible;

        LanguageBarGrid.UpdateLayout();
        var availableWidth = LanguageBarGrid.ActualWidth;
        if (availableWidth <= 0) availableWidth = 600;

        var total = significant.Sum(l => l.Percentage);
        var minWidth = 1.0;

        var widths = new double[significant.Count];
        for (int i = 0; i < significant.Count; i++)
        {
            var raw = (significant[i].Percentage / total) * availableWidth;
            widths[i] = Math.Max(raw, minWidth);
        }

        var excess = widths.Sum() - availableWidth;
        if (excess > 0)
        {
            var biggestIdx = Array.IndexOf(widths, widths.Max());
            widths[biggestIdx] -= excess;
        }

        for (int i = 0; i < significant.Count; i++)
        {
            var lang = significant[i];
            var isFirst = i == 0;
            var isLast = i == significant.Count - 1;

            LanguageBarGrid.ColumnDefinitions.Add(new ColumnDefinition
            {
                Width = new GridLength(Math.Max(widths[i], minWidth), GridUnitType.Pixel)
            });

            var border = new Border
            {
                Tag = lang.Name,
                Background = LanguageColors.GetBrush(lang.Name),
                CornerRadius = new CornerRadius(
                    topLeft: isFirst ? 4 : 0,
                    topRight: isLast ? 4 : 0,
                    bottomRight: isLast ? 4 : 0,
                    bottomLeft: isFirst ? 4 : 0),
                HorizontalAlignment = System.Windows.HorizontalAlignment.Stretch,
                VerticalAlignment = System.Windows.VerticalAlignment.Stretch,
                Cursor = System.Windows.Input.Cursors.Hand,
                Opacity = App.IsDarkMode ? 1.0 : 0.85
            };
            border.MouseEnter += LanguageBarSegment_MouseEnter;
            border.MouseLeave += LanguageBarSegment_MouseLeave;
            Grid.SetColumn(border, i);
            LanguageBarGrid.Children.Add(border);
        }
    }

    private void UpdateTokeiUI()
    {
        TokeiPanel.ItemsSource = _vm.TokeiLanguages.Select(l => new TokeiLanguageDisplayUI(l.Name, LanguageColors.GetBrush(l.Name), l.Code.ToString("N0"), l.Comments.ToString("N0"), l.Blanks.ToString("N0"))).ToList();
        var total = _vm.TokeiData?.Total;
        if (total is not null)
        {
            TotalCode.Text = total.Code.ToString("N0");
            TotalComments.Text = total.Comments.ToString("N0");
            TotalBlanks.Text = total.Blanks.ToString("N0");
        }
    }

    private void UpdateCode996UI()
    {
        var data = _vm.Code996Data;
        if (data is null)
        {
            Code996Card.Visibility = Visibility.Collapsed;
            return;
        }

        Code996Card.Visibility = Visibility.Visible;
        var loc = Loc.Instance;
        var isZh = loc.Current == AppLanguage.ZH;

        Index996Value.Text = data.Index996.ToString();

        var badgeBrush = Index996Color(data.Index996);
        Index996Badge.Background = new System.Windows.Media.SolidColorBrush(badgeBrush);

        var descKey = data.DescriptionKey;
        Index996Desc.Text = Index996Descriptions.GetLabel(descKey, isZh);

        OvertimeRatioValue.Text = $"{data.OvertimeRatio:F0}%";

        var startH = data.WorkTime?.StartHour ?? 9;
        var endH = data.WorkTime?.EndHour ?? 18;
        WorkScheduleValue.Text = $"{(int)startH}-{(int)endH}";

        ConfidenceValue.Text = data.WorkTime is not null
            ? $"{data.WorkTime.Confidence:F0}%"
            : "—";

        EveningValue.Text = data.LateNight.EveningCommits.ToString();
        LateNightValue.Text = data.LateNight.LateNightCommits.ToString();
        MidnightValue.Text = data.LateNight.MidnightCommits.ToString();
        DawnValue.Text = data.LateNight.DawnCommits.ToString();

        HourBarChart.Data = data.HourData;
        HourBarChart.SetWorkTime(data.WorkTime);
        DayBarChart.Data = data.DayData;

        HourPieChart.WorkCount = data.WorkHourPie.WorkCount;
        HourPieChart.OvertimeCount = data.WorkHourPie.OvertimeCount;
        HourPieChart.WorkLabel = loc["Work"];
        HourPieChart.OvertimeLabel = loc["Overtime"];

        WeekPieChart.WorkCount = data.WorkWeekPie.WorkCount;
        WeekPieChart.OvertimeCount = data.WorkWeekPie.OvertimeCount;
        WeekPieChart.WorkLabel = loc["Weekday"];
        WeekPieChart.OvertimeLabel = loc["Weekend"];
    }

    private static System.Windows.Media.Color Index996Color(int index)
    {
        return index switch
        {
            <= 0 => System.Windows.Media.Color.FromRgb(76, 175, 80),
            <= 21 => System.Windows.Media.Color.FromRgb(139, 195, 74),
            <= 48 => System.Windows.Media.Color.FromRgb(255, 193, 7),
            <= 63 => System.Windows.Media.Color.FromRgb(255, 152, 0),
            <= 100 => System.Windows.Media.Color.FromRgb(244, 67, 54),
            <= 130 => System.Windows.Media.Color.FromRgb(183, 28, 28),
            _ => System.Windows.Media.Color.FromRgb(136, 14, 79)
        };
    }

    private void LanguageBarSegment_MouseEnter(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (sender is not FrameworkElement fe || fe.Tag is not string langName) return;
        HighlightLanguage(langName);
    }

    private void LanguageBarSegment_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
    {
        ResetLanguageHighlight();
    }

    private void LanguageLabel_MouseEnter(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (sender is not FrameworkElement fe) return;
        var dataCtx = fe.DataContext as LanguageDisplayUI;
        if (dataCtx is null) return;
        HighlightLanguage(dataCtx.Name);
    }

    private void LanguageLabel_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
    {
        ResetLanguageHighlight();
    }

    private void HighlightLanguage(string langName)
    {
        foreach (Border child in LanguageBarGrid.Children.OfType<Border>())
        {
            var isTarget = child.Tag as string == langName;
            child.Opacity = isTarget ? 1.0 : 0.3;
            if (isTarget)
            {
                var transform = new System.Windows.Media.ScaleTransform(1.0, 1.3);
                child.RenderTransform = transform;
                child.RenderTransformOrigin = new System.Windows.Point(0.5, 0.5);
            }
            else
            {
                child.RenderTransform = null;
            }
        }

        for (int i = 0; i < LanguageBarLabels.Items.Count; i++)
        {
            var container = (FrameworkElement)LanguageBarLabels.ItemContainerGenerator.ContainerFromIndex(i);
            if (container == null) continue;
            var labelBorder = FindVisualChild<Border>(container);
            if (labelBorder == null) continue;
            var data = labelBorder.DataContext as LanguageDisplayUI;
            var isTarget = data?.Name == langName;
            var isDark = App.IsDarkMode;
            labelBorder.Background = isTarget
                ? (System.Windows.Media.Brush?)System.Windows.Application.Current.FindResource("HoverHighlightBrush")
                : System.Windows.Media.Brushes.Transparent;
            labelBorder.Opacity = isTarget ? 1.0 : (isDark ? 0.55 : 0.35);
        }
    }

    private void ResetLanguageHighlight()
    {
        foreach (Border child in LanguageBarGrid.Children.OfType<Border>())
        {
            child.Opacity = App.IsDarkMode ? 1.0 : 0.85;
            child.RenderTransform = null;
        }

        for (int i = 0; i < LanguageBarLabels.Items.Count; i++)
        {
            var container = (FrameworkElement)LanguageBarLabels.ItemContainerGenerator.ContainerFromIndex(i);
            if (container == null) continue;
            var labelBorder = FindVisualChild<Border>(container);
            if (labelBorder == null) continue;
            labelBorder.Background = System.Windows.Media.Brushes.Transparent;
            labelBorder.Opacity = 1.0;
        }
    }

    private static T? FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
    {
        for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = System.Windows.Media.VisualTreeHelper.GetChild(parent, i);
            if (child is T result) return result;
            var nested = FindVisualChild<T>(child);
            if (nested != null) return nested;
        }
        return null;
    }

    private record InfoDisplayItem(string Label, string Value);
    private record LanguageDisplayUI(string Name, System.Windows.Media.Brush Brush, string DisplayPercentage);
    private record AuthorDisplayUI(string Name, string Initial, string DisplayCommits, string DisplayContribution);
    private record ChurnDisplayUI(string FilePath, string DisplayCommits);
    private record TokeiLanguageDisplayUI(string Name, System.Windows.Media.Brush Brush, string DisplayCode, string DisplayComments, string DisplayBlanks);

    private class MetricUI : StackPanel
    {
        public MetricUI(string label, string value)
        {
            Margin = new Thickness(0, 0, 28, 0);
            Children.Add(new TextBlock
            {
                Text = value,
                Style = (System.Windows.Style)System.Windows.Application.Current.FindResource("SubtitleTextBlockStyle"),
                Foreground = (System.Windows.Media.Brush)System.Windows.Application.Current.FindResource("SidebarButtonForegroundBrush")
            });
            Children.Add(new TextBlock
            {
                Text = label,
                Style = (System.Windows.Style)System.Windows.Application.Current.FindResource("CaptionTextBlockStyle"),
                Foreground = (System.Windows.Media.Brush)System.Windows.Application.Current.FindResource("SubtleTextBrush"),
                Margin = new Thickness(0, 2, 0, 0)
            });
        }
    }
}
