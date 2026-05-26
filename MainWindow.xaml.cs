using System.IO;
using System.Windows;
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
        InitializeComponent();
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
            case nameof(MainViewModel.OnefetchData):
                UpdateOnefetchUI();
                break;
            case nameof(MainViewModel.TokeiData):
                UpdateTokeiUI();
                break;
        }
    }

    private void UpdateOnefetchUI()
    {
        var data = _vm.OnefetchData;
        if (data?.InfoFields is null)
        {
            DetailPanel.Visibility = Visibility.Collapsed;
            EmptyState.Visibility = Visibility.Visible;
            return;
        }

        DetailPanel.Visibility = Visibility.Visible;
        EmptyState.Visibility = Visibility.Collapsed;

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
                case Models.OnefetchProjectInfo pi:
                    repoName = pi.RepoName; branches = pi.NumberOfBranches; tags = pi.NumberOfTags; break;
                case Models.OnefetchDescriptionInfo di:
                    description = di.Description; break;
                case Models.OnefetchHeadInfo hi:
                    headCommit = hi.HeadRefs?.ShortCommitId; refs = hi.HeadRefs?.Refs ?? []; break;
                case Models.OnefetchPendingInfo pe:
                    pendingAdded = pe.Added; pendingDeleted = pe.Deleted; pendingModified = pe.Modified; break;
                case Models.OnefetchVersionInfo vi:
                    version = vi.Version; break;
                case Models.OnefetchCreatedInfo ci:
                    created = ci.CreationDate; break;
                case Models.OnefetchDependenciesInfo dep:
                    dependencies = dep.Dependencies; break;
                case Models.OnefetchLastChangeInfo lc:
                    lastChange = lc.LastChange; break;
                case Models.OnefetchContributorsInfo co:
                    totalContributors = co.TotalNumberOfAuthors; break;
                case Models.OnefetchUrlInfo ui:
                    repoUrl = ui.RepoUrl; break;
                case Models.OnefetchCommitsInfo cm:
                    numberOfCommits = cm.NumberOfCommits; break;
                case Models.OnefetchLocInfo loc:
                    linesOfCode = loc.LinesOfCode; break;
                case Models.OnefetchSizeInfo si:
                    repoSize = si.RepoSize; fileCount = si.FileCount; break;
                case Models.OnefetchLicenseInfo lic:
                    license = lic.License; break;
            }
        }

        RepoTitle.Text = repoName ?? "Unknown";
        RepoDesc.Text = description ?? "";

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
        LanguagePanel.ItemsSource = _vm.Languages.Select(l => new LanguageDisplayUI(l.Name, LanguageColors.GetBrush(l.Name), $"{l.Percentage:F1}%")).ToList();
        AuthorPanel.ItemsSource = _vm.Authors.Select(a => new AuthorDisplayUI(a.Name, $"{a.Commits} commits", $"{a.Contribution}%")).ToList();
        ChurnPanel.ItemsSource = _vm.Churns.Select(c => new ChurnDisplayUI(c.FilePath, $"{c.Commits} changes")).ToList();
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

    private record InfoDisplayItem(string Label, string Value);
    private record LanguageDisplayUI(string Name, System.Windows.Media.Brush Brush, string DisplayPercentage);
    private record AuthorDisplayUI(string Name, string DisplayCommits, string DisplayContribution);
    private record ChurnDisplayUI(string FilePath, string DisplayCommits);
    private record TokeiLanguageDisplayUI(string Name, System.Windows.Media.Brush Brush, string DisplayCode, string DisplayComments, string DisplayBlanks);
}
