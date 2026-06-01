using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using FluentRepoInfo.Helpers;
using FluentRepoInfo.Models;
using FluentRepoInfo.Services;

namespace FluentRepoInfo.ViewModels;

public sealed class MainViewModel : INotifyPropertyChanged
{
    private readonly GitInfoService _service;
    private readonly RepoStore _store;
    private readonly ToolPathResolver _resolver;
    private readonly ToolSettings _settings;
    private readonly Code996Service _code996Service = new();
    private readonly HeatmapService _heatmapService = new();

    private ObservableCollection<RepositoryItem> _repositories = [];
    private RepositoryItem? _selectedRepository;
    private bool _isLoading;
    private string _statusText = "";
    private bool _toolsReady;
    private string _toolsStatusText = "";
    private string? _repoTitle;
    private string? _repoDescription;
    private bool _hasRepoDescription;
    private bool _hasData;
    private List<MetricDisplayItem> _metricItems = [];
    private List<GitInfoDisplayItem> _gitInfoItems = [];
    private List<LanguageBarSegment> _languageBarSegments = [];
    private List<LanguageLabelDisplayItem> _languageLabels = [];
    private bool _hasLanguages;
    private List<TokeiLanguageDisplayItem> _tokeiLanguageDisplay = [];
    private string _totalCode = "";
    private string _totalComments = "";
    private string _totalBlanks = "";
    private List<AuthorDisplayItem> _authorDisplayItems = [];
    private List<ChurnDisplayItem> _churnDisplayItems = [];
    private Code996Result? _code996Data;
    private string _index996Text = "";
    private System.Windows.Media.Brush _index996Brush = System.Windows.Media.Brushes.Gray;
    private string _index996Desc = "";
    private string _overtimeRatioText = "";
    private string _workScheduleText = "";
    private string _confidenceText = "";
    private string _eveningText = "";
    private string _lateNightText = "";
    private string _midnightText = "";
    private string _dawnText = "";
    private string _poweredByText = "";
    private string? _highlightedLanguage;
    private HeatmapResult? _heatmapData;
    private CancellationTokenSource? _loadCts;

    public MainViewModel()
    {
        _settings = ToolSettings.Load();
        _resolver = new ToolPathResolver(_settings);
        _service = new GitInfoService(_resolver);
        _store = new RepoStore();
        AddRepoCommand = new RelayCommand(() => AddRepoByDialog());
        RemoveRepoCommand = new RelayCommand(() => RemoveSelectedRepo(), () => SelectedRepository is not null);
        RefreshCommand = new RelayCommand(() => { if (SelectedRepository is not null) LoadRepoInfoSafe(SelectedRepository); }, () => SelectedRepository is not null && ToolsReady);
        OpenSettingsCommand = new RelayCommand(() => OpenSettings());
        RefreshToolStatus();
        LoadSavedRepos();
        StatusText = Loc.Instance["Ready"];
        UpdatePoweredBy();
        Loc.Instance.StringChanged += (_, _) => UpdatePoweredBy();
    }

    public ToolSettings Settings => _settings;
    public ToolPathResolver Resolver => _resolver;

    public ObservableCollection<RepositoryItem> Repositories { get => _repositories; set => SetField(ref _repositories, value); }
    public RepositoryItem? SelectedRepository
    {
        get => _selectedRepository;
        set { if (SetField(ref _selectedRepository, value) && value is not null) LoadRepoInfoSafe(value); }
    }
    public bool IsLoading { get => _isLoading; set => SetField(ref _isLoading, value); }
    public string StatusText { get => _statusText; set => SetField(ref _statusText, value); }
    public bool ToolsReady { get => _toolsReady; set => SetField(ref _toolsReady, value); }
    public string ToolsStatusText { get => _toolsStatusText; set => SetField(ref _toolsStatusText, value); }

    public string? RepoTitle { get => _repoTitle; set => SetField(ref _repoTitle, value); }
    public string? RepoDescription { get => _repoDescription; set => SetField(ref _repoDescription, value); }
    public bool HasRepoDescription { get => _hasRepoDescription; set => SetField(ref _hasRepoDescription, value); }
    public bool HasData { get => _hasData; set => SetField(ref _hasData, value); }
    public bool IsEmptyState => !IsLoading && ToolsReady && !HasData;
    public List<MetricDisplayItem> MetricItems { get => _metricItems; set => SetField(ref _metricItems, value); }
    public List<GitInfoDisplayItem> GitInfoItems { get => _gitInfoItems; set => SetField(ref _gitInfoItems, value); }
    public List<LanguageBarSegment> LanguageBarSegments { get => _languageBarSegments; set => SetField(ref _languageBarSegments, value); }
    public List<LanguageLabelDisplayItem> LanguageLabels { get => _languageLabels; set => SetField(ref _languageLabels, value); }
    public bool HasLanguages { get => _hasLanguages; set => SetField(ref _hasLanguages, value); }
    public List<TokeiLanguageDisplayItem> TokeiLanguageDisplay { get => _tokeiLanguageDisplay; set => SetField(ref _tokeiLanguageDisplay, value); }
    public string TotalCode { get => _totalCode; set => SetField(ref _totalCode, value); }
    public string TotalComments { get => _totalComments; set => SetField(ref _totalComments, value); }
    public string TotalBlanks { get => _totalBlanks; set => SetField(ref _totalBlanks, value); }
    public List<AuthorDisplayItem> AuthorDisplayItems { get => _authorDisplayItems; set => SetField(ref _authorDisplayItems, value); }
    public List<ChurnDisplayItem> ChurnDisplayItems { get => _churnDisplayItems; set => SetField(ref _churnDisplayItems, value); }

    public Code996Result? Code996Data { get => _code996Data; set => SetField(ref _code996Data, value); }
    public bool Show996Index => _settings.Show996Index;
    public bool HasCode996Data => Code996Data is not null && Show996Index;
    public string Index996Text { get => _index996Text; set => SetField(ref _index996Text, value); }
    public System.Windows.Media.Brush Index996Brush { get => _index996Brush; set => SetField(ref _index996Brush, value); }
    public string Index996Desc { get => _index996Desc; set => SetField(ref _index996Desc, value); }
    public string OvertimeRatioText { get => _overtimeRatioText; set => SetField(ref _overtimeRatioText, value); }
    public string WorkScheduleText { get => _workScheduleText; set => SetField(ref _workScheduleText, value); }
    public string ConfidenceText { get => _confidenceText; set => SetField(ref _confidenceText, value); }
    public string EveningText { get => _eveningText; set => SetField(ref _eveningText, value); }
    public string LateNightText { get => _lateNightText; set => SetField(ref _lateNightText, value); }
    public string MidnightText { get => _midnightText; set => SetField(ref _midnightText, value); }
    public string DawnText { get => _dawnText; set => SetField(ref _dawnText, value); }
    public string PoweredByText { get => _poweredByText; set => SetField(ref _poweredByText, value); }
    public string? HighlightedLanguage { get => _highlightedLanguage; set => SetField(ref _highlightedLanguage, value); }

    public HeatmapResult? HeatmapData { get => _heatmapData; set => SetField(ref _heatmapData, value); }
    public bool HasHeatmapData => HeatmapData is not null;
    public bool ShowCommitsHeatmap => _settings.ShowCommitsHeatmap;
    public bool ShowLineChangesHeatmap => _settings.ShowLineChangesHeatmap;
    public bool HasCommitsHeatmap => HasHeatmapData && ShowCommitsHeatmap;
    public bool HasLineChangesHeatmap => HasHeatmapData && ShowLineChangesHeatmap;
    public List<HeatmapDayCell>? HeatmapCells => HeatmapData?.Cells;
    public int HeatmapMaxCommits => HeatmapData?.MaxCommits ?? 0;
    public int HeatmapMaxLineChanges => HeatmapData?.MaxLineChanges ?? 0;
    public string HeatmapSummaryText
    {
        get
        {
            if (HeatmapData is null) return "";
            var loc = Loc.Instance;
            return $"{HeatmapData.TotalCommits:N0}{loc["CommitsIn"]}{HeatmapData.TotalWeeks}{loc["WeeksLabel"]}";
        }
    }
    public string HeatmapLineChangesSummaryText
    {
        get
        {
            if (HeatmapData is null) return "";
            var loc = Loc.Instance;
            return $"+{HeatmapData.TotalLinesAdded:N0} / -{HeatmapData.TotalLinesDeleted:N0}{loc["LinesIn"]}{HeatmapData.TotalWeeks}{loc["WeeksLabel"]}";
        }
    }

    public string Code996WorkLabel => Loc.Instance["Work"];
    public string Code996OvertimeLabel => Loc.Instance["Overtime"];
    public string Code996WeekdayLabel => Loc.Instance["Weekday"];
    public string Code996WeekendLabel => Loc.Instance["Weekend"];

    public ICommand AddRepoCommand { get; }
    public ICommand RemoveRepoCommand { get; }
    public ICommand RefreshCommand { get; }
    public ICommand OpenSettingsCommand { get; }

    public event EventHandler? SettingsChanged;

    private void UpdatePoweredBy()
    {
        var loc = Loc.Instance;
        PoweredByText = $"{loc["PoweredBy"]}tokei{loc["And"]}onefetch";
    }

    public void RefreshToolStatus()
    {
        ToolsReady = _resolver.IsReady;
        ToolsStatusText = ToolsReady ? "" : $"{string.Join(" & ", MissingTools())} {Loc.Instance["NotConfigured"]}";
        CommandManager.InvalidateRequerySuggested();
    }

    private List<string> MissingTools()
    {
        var missing = new List<string>();
        if (!_resolver.IsTokeiAvailable) missing.Add("tokei");
        if (!_resolver.IsOnefetchAvailable) missing.Add("onefetch");
        return missing;
    }

    private void OpenSettings() => SettingsChanged?.Invoke(this, EventArgs.Empty);

    public void ApplySettings()
    {
        _resolver.UpdateSettings(_settings);
        RefreshToolStatus();
        OnPropertyChanged(nameof(Show996Index));
        OnPropertyChanged(nameof(ShowCommitsHeatmap));
        OnPropertyChanged(nameof(ShowLineChangesHeatmap));
        OnPropertyChanged(nameof(HasCode996Data));
        OnPropertyChanged(nameof(HasCommitsHeatmap));
        OnPropertyChanged(nameof(HasLineChangesHeatmap));
    }

    private void LoadSavedRepos()
    {
        foreach (var path in _store.Load())
        {
            if (Directory.Exists(path) && Directory.Exists(Path.Combine(path, ".git")))
                Repositories.Add(new RepositoryItem { Name = Path.GetFileName(path), Path = path });
        }
        if (Repositories.Count > 0)
            StatusText = $"{Repositories.Count}{Loc.Instance["ReposLoaded"]}";
    }

    private void SaveRepos() => _store.Save(Repositories.Select(r => r.Path));

    public void AddRepoByPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return;
        if (!Directory.Exists(Path.Combine(path, ".git")))
        {
            var subGitDirs = Directory.GetDirectories(path, ".git", SearchOption.TopDirectoryOnly);
            if (subGitDirs.Length > 0) { foreach (var d in subGitDirs) AddSingleRepo(Path.GetDirectoryName(d)!); return; }
            StatusText = Loc.Instance["NotGitRepo"]; return;
        }
        AddSingleRepo(path);
    }

    private void AddSingleRepo(string repoPath)
    {
        if (Repositories.Any(r => string.Equals(r.Path, repoPath, StringComparison.OrdinalIgnoreCase)))
        { StatusText = Loc.Instance["RepoAlreadyAdded"]; return; }
        Repositories.Add(new RepositoryItem { Name = Path.GetFileName(repoPath), Path = repoPath });
        SaveRepos();
        StatusText = $"{Loc.Instance["Added"]}{Path.GetFileName(repoPath)}";
    }

    private void AddRepoByDialog()
    {
        using var dialog = new System.Windows.Forms.FolderBrowserDialog { Description = Loc.Instance["SelectGitFolder"], UseDescriptionForTitle = true };
        if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            AddRepoByPath(dialog.SelectedPath);
    }

    private void RemoveSelectedRepo()
    {
        if (SelectedRepository is null) return;
        _loadCts?.Cancel();
        var name = SelectedRepository.Name;
        Repositories.Remove(SelectedRepository);
        SelectedRepository = null;
        ClearDisplayData();
        IsLoading = false;
        SaveRepos();
        StatusText = $"{Loc.Instance["Removed"]}{name}";
    }

    private void ClearDisplayData()
    {
        HasData = false;
        RepoTitle = null;
        RepoDescription = null;
        HasRepoDescription = false;
        MetricItems = [];
        GitInfoItems = [];
        LanguageBarSegments = [];
        LanguageLabels = [];
        HasLanguages = false;
        TokeiLanguageDisplay = [];
        TotalCode = TotalComments = TotalBlanks = "";
        AuthorDisplayItems = [];
        ChurnDisplayItems = [];
        Code996Data = null;
        HeatmapData = null;
        OnPropertyChanged(nameof(HasCode996Data));
        OnPropertyChanged(nameof(HasHeatmapData));
        OnPropertyChanged(nameof(HasCommitsHeatmap));
        OnPropertyChanged(nameof(HasLineChangesHeatmap));
        OnPropertyChanged(nameof(IsEmptyState));
    }

    private async void LoadRepoInfoSafe(RepositoryItem repo)
    {
        if (!ToolsReady) { StatusText = ToolsStatusText; return; }

        _loadCts?.Cancel();
        _loadCts = new CancellationTokenSource();
        var ct = _loadCts.Token;

        try
        {
            StatusText = $"{Loc.Instance["Loading"]}{repo.Name}...";

            var showLoadingTask = Task.Delay(500, ct).ContinueWith(_ =>
            {
                if (!ct.IsCancellationRequested)
                {
                    HasData = false;
                    IsLoading = true;
                }
            }, TaskScheduler.FromCurrentSynchronizationContext());

            var onefetchTask = _service.GetOnefetchAsync(repo.Path, ct);
            var tokeiTask = _service.GetTokeiAsync(repo.Path, ct);
            var need996 = Show996Index;
            var code996Task = need996 ? _code996Service.AnalyzeAsync(repo.Path,
                _settings.UseAutoWorkHours ? null : _settings.WorkStartHour,
                _settings.UseAutoWorkHours ? null : _settings.WorkEndHour, ct) : Task.FromResult<Code996Result?>(null);
            var needHeatmap = ShowCommitsHeatmap || ShowLineChangesHeatmap;
            var heatmapTask = needHeatmap ? _heatmapService.AnalyzeAsync(repo.Path, ct) : Task.FromResult<HeatmapResult?>(null);

            await Task.WhenAll(onefetchTask, tokeiTask, code996Task, heatmapTask, showLoadingTask);

            if (ct.IsCancellationRequested) return;

            ClearDisplayData();
            ApplyOnefetchDisplay(onefetchTask.Result);
            ApplyTokeiDisplay(tokeiTask.Result);
            if (need996) ApplyCode996Display(code996Task.Result);
            else ClearCode996Data();
            if (needHeatmap) ApplyHeatmapDisplay(heatmapTask.Result);
            else ClearHeatmapData();

            HasData = onefetchTask.Result?.InfoFields is not null;
            OnPropertyChanged(nameof(IsEmptyState));
            StatusText = $"{Loc.Instance["Loaded"]}{repo.Name}";
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            if (ct.IsCancellationRequested) return;
            App.Log($"LoadRepoInfoSafe: {ex}");
            StatusText = $"Error: {ex.Message}";
        }
        finally
        {
            if (!ct.IsCancellationRequested)
                IsLoading = false;
        }
    }

    private void ApplyOnefetchDisplay(OnefetchResult? data)
    {
        if (data?.InfoFields is null)
        {
            MetricItems = []; GitInfoItems = []; LanguageBarSegments = []; LanguageLabels = [];
            HasLanguages = false; AuthorDisplayItems = []; ChurnDisplayItems = [];
            return;
        }

        var loc = Loc.Instance;
        string? repoName = null, description = null, headCommit = null, version = null, created = null;
        string? dependencies = null, lastChange = null, repoUrl = null, repoSize = null, license = null;
        var refs = new List<string>();
        int pendingAdded = 0, pendingDeleted = 0, pendingModified = 0;
        int totalContributors = 0, numberOfCommits = 0, branches = 0, tags = 0;
        long linesOfCode = 0, fileCount = 0;
        List<OnefetchLanguageEntry> langs = [];
        List<OnefetchAuthorEntry> auths = [];
        List<OnefetchChurnEntry> churns = [];

        foreach (var field in data.InfoFields)
        {
            switch (field)
            {
                case OnefetchProjectInfo pi: repoName = pi.RepoName; branches = pi.NumberOfBranches; tags = pi.NumberOfTags; break;
                case OnefetchDescriptionInfo di: description = di.Description; break;
                case OnefetchHeadInfo hi: headCommit = hi.HeadRefs?.ShortCommitId; refs = hi.HeadRefs?.Refs ?? []; break;
                case OnefetchPendingInfo pe: pendingAdded = pe.Added; pendingDeleted = pe.Deleted; pendingModified = pe.Modified; break;
                case OnefetchVersionInfo vi: version = vi.Version; break;
                case OnefetchCreatedInfo ci: created = ci.CreationDate; break;
                case OnefetchDependenciesInfo dep: dependencies = dep.Dependencies; break;
                case OnefetchLastChangeInfo lc: lastChange = lc.LastChange; break;
                case OnefetchContributorsInfo co: totalContributors = co.TotalNumberOfAuthors; break;
                case OnefetchUrlInfo ui: repoUrl = ui.RepoUrl; break;
                case OnefetchCommitsInfo cm: numberOfCommits = cm.NumberOfCommits; break;
                case OnefetchLocInfo lco: linesOfCode = lco.LinesOfCode; break;
                case OnefetchSizeInfo si: repoSize = si.RepoSize; fileCount = si.FileCount; break;
                case OnefetchLicenseInfo lic: license = lic.License; break;
                case OnefetchLanguagesInfo li: langs = li.LanguagesWithPercentage ?? []; break;
                case OnefetchAuthorsInfo ai: auths = ai.Authors ?? []; break;
                case OnefetchChurnInfo ci: churns = ci.FileChurns ?? []; break;
            }
        }

        RepoTitle = repoName ?? "Unknown";
        RepoDescription = description;
        HasRepoDescription = !string.IsNullOrWhiteSpace(description);

        var metrics = new List<MetricDisplayItem>
        {
            new(loc["Commits"], numberOfCommits.ToString("N0")),
            new(loc["Contributors"], totalContributors.ToString()),
            new(loc["LinesOfCode"], linesOfCode.ToString("N0")),
            new(loc["Files"], fileCount.ToString("N0")),
            new(loc["Branch"], branches.ToString()),
            new(loc["Tags"], tags.ToString()),
        };
        if (pendingAdded > 0 || pendingDeleted > 0 || pendingModified > 0)
            metrics.Add(new(loc["Pending"], $"+{pendingAdded} -{pendingDeleted} ~{pendingModified}"));
        MetricItems = metrics;

        GitInfoItems = new List<GitInfoDisplayItem>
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

        var significant = langs.Where(l => l.Percentage >= 0.1).ToList();
        HasLanguages = significant.Count > 0;
        LanguageBarSegments = significant.Select(l => new LanguageBarSegment(l.Language ?? "Unknown", l.Percentage)).ToList();
        LanguageLabels = significant.Select(l => new LanguageLabelDisplayItem(l.Language ?? "Unknown", LanguageColors.GetBrush(l.Language), $"{l.Percentage:F1}%")).ToList();

        AuthorDisplayItems = auths.Select(a => new AuthorDisplayItem(a.Name ?? "Unknown", a.Name?.Length > 0 ? a.Name[..1].ToUpper() : "?", $"{a.NbrOfCommits} {loc["CommitsLabel"]}", $"{a.Contribution}%")).ToList();
        ChurnDisplayItems = churns.Select(c => new ChurnDisplayItem(c.FilePath ?? "Unknown", $"{c.NbrOfCommits} {loc["Changes"]}")).ToList();
    }

    private void ApplyTokeiDisplay(TokeiResult? data)
    {
        if (data is null) { TokeiLanguageDisplay = []; TotalCode = TotalComments = TotalBlanks = ""; return; }
        try
        {
            TokeiLanguageDisplay = data.Languages
                .Where(l => l.Stats.Code > 0 || l.Stats.Comments > 0 || l.Stats.Blanks > 0)
                .Select(l => new TokeiLanguageDisplayItem(l.Name, LanguageColors.GetBrush(l.Name), l.Stats.Code.ToString("N0"), l.Stats.Comments.ToString("N0"), l.Stats.Blanks.ToString("N0")))
                .OrderByDescending(l => l.DisplayCode)
                .ToList();
            TotalCode = data.Total?.Code.ToString("N0") ?? "";
            TotalComments = data.Total?.Comments.ToString("N0") ?? "";
            TotalBlanks = data.Total?.Blanks.ToString("N0") ?? "";
        }
        catch { TokeiLanguageDisplay = []; }
    }

    private void ApplyCode996Display(Code996Result? data)
    {
        Code996Data = data;
        OnPropertyChanged(nameof(HasCode996Data));
        if (data is null) return;
        var loc = Loc.Instance;
        var isZh = loc.Current == AppLanguage.ZH;

        Index996Text = data.Index996.ToString();
        Index996Brush = new System.Windows.Media.SolidColorBrush(Index996Color(data.Index996));
        Index996Desc = Index996Descriptions.GetLabel(data.DescriptionKey, isZh);
        OvertimeRatioText = $"{data.OvertimeRatio:F0}%";
        WorkScheduleText = $"{(int)(data.WorkTime?.StartHour ?? 9)}-{(int)(data.WorkTime?.EndHour ?? 18)}";
        ConfidenceText = data.WorkTime is not null ? $"{data.WorkTime.Confidence:F0}%" : "—";
        EveningText = data.LateNight.EveningCommits.ToString();
        LateNightText = data.LateNight.LateNightCommits.ToString();
        MidnightText = data.LateNight.MidnightCommits.ToString();
        DawnText = data.LateNight.DawnCommits.ToString();
    }

    private void ApplyHeatmapDisplay(HeatmapResult? data)
    {
        HeatmapData = data;
        OnPropertyChanged(nameof(HasHeatmapData));
        OnPropertyChanged(nameof(HasCommitsHeatmap));
        OnPropertyChanged(nameof(HasLineChangesHeatmap));
        OnPropertyChanged(nameof(HeatmapCells));
        OnPropertyChanged(nameof(HeatmapMaxCommits));
        OnPropertyChanged(nameof(HeatmapMaxLineChanges));
        OnPropertyChanged(nameof(HeatmapSummaryText));
        OnPropertyChanged(nameof(HeatmapLineChangesSummaryText));
    }

    private void ClearCode996Data()
    {
        Code996Data = null;
        OnPropertyChanged(nameof(HasCode996Data));
    }

    private void ClearHeatmapData()
    {
        HeatmapData = null;
        OnPropertyChanged(nameof(HasHeatmapData));
        OnPropertyChanged(nameof(HasCommitsHeatmap));
        OnPropertyChanged(nameof(HasLineChangesHeatmap));
    }

    private static System.Windows.Media.Color Index996Color(int index) => index switch
    {
        <= 0 => System.Windows.Media.Color.FromRgb(76, 175, 80),
        <= 21 => System.Windows.Media.Color.FromRgb(139, 195, 74),
        <= 48 => System.Windows.Media.Color.FromRgb(255, 193, 7),
        <= 63 => System.Windows.Media.Color.FromRgb(255, 152, 0),
        <= 100 => System.Windows.Media.Color.FromRgb(244, 67, 54),
        <= 130 => System.Windows.Media.Color.FromRgb(183, 28, 28),
        _ => System.Windows.Media.Color.FromRgb(136, 14, 79)
    };

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    private bool SetField<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value; OnPropertyChanged(name); return true;
    }
}

public record MetricDisplayItem(string Value, string Label);
public record GitInfoDisplayItem(string Label, string Value);
public record LanguageBarSegment(string Name, double Percentage);
public record LanguageLabelDisplayItem(string Name, System.Windows.Media.Brush Brush, string DisplayPercentage);
public record AuthorDisplayItem(string Name, string Initial, string DisplayCommits, string DisplayContribution);
public record ChurnDisplayItem(string FilePath, string DisplayCommits);
public record TokeiLanguageDisplayItem(string Name, System.Windows.Media.Brush Brush, string DisplayCode, string DisplayComments, string DisplayBlanks);

public sealed class RelayCommand : ICommand
{
    private readonly Action _execute;
    private readonly Func<bool>? _canExecute;
    public RelayCommand(Action execute, Func<bool>? canExecute = null) { _execute = execute; _canExecute = canExecute; }
    public bool CanExecute(object? parameter) => _canExecute?.Invoke() ?? true;
    public void Execute(object? parameter) => _execute();
    public event EventHandler? CanExecuteChanged { add => CommandManager.RequerySuggested += value; remove => CommandManager.RequerySuggested -= value; }
}
