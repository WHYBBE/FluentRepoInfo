using System.IO;
using System.Windows;
using System.Windows.Controls;
using FluentRepoInfo.Helpers;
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
        InitializeComponent();
        UpdateToolsReadyUI();
        if (_vm.ToolsReady && _vm.OnefetchData is null)
            EmptyState.Visibility = Visibility.Visible;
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
                case Models.OnefetchLocInfo loc: linesOfCode = loc.LinesOfCode; break;
                case Models.OnefetchSizeInfo si: repoSize = si.RepoSize; fileCount = si.FileCount; break;
                case Models.OnefetchLicenseInfo lic: license = lic.License; break;
            }
        }

        RepoTitle.Text = repoName ?? "Unknown";
        RepoDesc.Text = description ?? "";

        BuildLanguageBar(_vm.Languages);
        LanguageBarLabels.ItemsSource = _vm.Languages.Select(l => new LanguageDisplayUI(l.Name, LanguageColors.GetBrush(l.Name), $"{l.Percentage:F1}%")).ToList();
        LanguagePanel.ItemsSource = _vm.Languages.Select(l => new LanguageDisplayUI(l.Name, LanguageColors.GetBrush(l.Name), $"{l.Percentage:F1}%")).ToList();

        var gitInfoItems = new List<InfoDisplayItem>
        {
            new("Branch", branches.ToString()),
            new("Tags", tags.ToString()),
            new("Head", headCommit is not null ? $"{headCommit} ({string.Join(", ", refs)})" : "N/A"),
            new("Version", version ?? "N/A"),
            new("Commits", numberOfCommits.ToString()),
            new("Contributors", totalContributors.ToString()),
            new("Created", created ?? "N/A"),
            new("Last Change", lastChange ?? "N/A"),
            new("Lines of Code", linesOfCode.ToString("N0")),
            new("Size", repoSize ?? "N/A"),
            new("Files", fileCount.ToString("N0")),
            new("License", license ?? "N/A"),
            new("Dependencies", dependencies ?? "N/A"),
            new("URL", repoUrl ?? "N/A"),
        };
        if (pendingAdded > 0 || pendingDeleted > 0 || pendingModified > 0)
            gitInfoItems.Add(new InfoDisplayItem("Pending", $"+{pendingAdded} -{pendingDeleted} ~{pendingModified}"));

        GitInfoPanel.ItemsSource = gitInfoItems;

        AuthorPanel.ItemsSource = _vm.Authors.Select(a => new AuthorDisplayUI(
            a.Name,
            a.Name.Length > 0 ? a.Name[..1].ToUpper() : "?",
            $"{a.Commits} commits",
            $"{a.Contribution}%"
        )).ToList();

        ChurnPanel.ItemsSource = _vm.Churns.Select(c => new ChurnDisplayUI(c.FilePath, $"{c.Commits} changes")).ToList();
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
                Opacity = 0.85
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
            labelBorder.Background = isTarget
                ? new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(25, 128, 128, 128))
                : System.Windows.Media.Brushes.Transparent;
            labelBorder.Opacity = isTarget ? 1.0 : 0.35;
        }
    }

    private void ResetLanguageHighlight()
    {
        foreach (Border child in LanguageBarGrid.Children.OfType<Border>())
        {
            child.Opacity = 0.85;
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
}
