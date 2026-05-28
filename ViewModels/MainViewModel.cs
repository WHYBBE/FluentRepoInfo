using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows.Input;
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

    private ObservableCollection<RepositoryItem> _repositories = [];
    private RepositoryItem? _selectedRepository;
    private bool _isLoading;
    private string _statusText = "";
    private OnefetchResult? _onefetchData;
    private TokeiResult? _tokeiData;
    private List<LanguageDisplayItem> _languages = [];
    private List<AuthorDisplayItem> _authors = [];
    private List<ChurnDisplayItem> _churns = [];
    private List<TokeiLanguageDisplayItem> _tokeiLanguages = [];
    private Code996Result? _code996Data;
    private bool _toolsReady;
    private string _toolsStatusText = "";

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
    }

    public ToolSettings Settings => _settings;
    public ToolPathResolver Resolver => _resolver;

    public ObservableCollection<RepositoryItem> Repositories
    {
        get => _repositories;
        set => SetField(ref _repositories, value);
    }

    public RepositoryItem? SelectedRepository
    {
        get => _selectedRepository;
        set
        {
            if (SetField(ref _selectedRepository, value) && value is not null)
                LoadRepoInfoSafe(value);
        }
    }

    public bool IsLoading
    {
        get => _isLoading;
        set => SetField(ref _isLoading, value);
    }

    public string StatusText
    {
        get => _statusText;
        set => SetField(ref _statusText, value);
    }

    public OnefetchResult? OnefetchData
    {
        get => _onefetchData;
        set => SetField(ref _onefetchData, value);
    }

    public TokeiResult? TokeiData
    {
        get => _tokeiData;
        set => SetField(ref _tokeiData, value);
    }

    public List<LanguageDisplayItem> Languages
    {
        get => _languages;
        set => SetField(ref _languages, value);
    }

    public List<AuthorDisplayItem> Authors
    {
        get => _authors;
        set => SetField(ref _authors, value);
    }

    public List<ChurnDisplayItem> Churns
    {
        get => _churns;
        set => SetField(ref _churns, value);
    }

    public List<TokeiLanguageDisplayItem> TokeiLanguages
    {
        get => _tokeiLanguages;
        set => SetField(ref _tokeiLanguages, value);
    }

    public Code996Result? Code996Data
    {
        get => _code996Data;
        set => SetField(ref _code996Data, value);
    }

    public bool ToolsReady
    {
        get => _toolsReady;
        set => SetField(ref _toolsReady, value);
    }

    public string ToolsStatusText
    {
        get => _toolsStatusText;
        set => SetField(ref _toolsStatusText, value);
    }

    public ICommand AddRepoCommand { get; }
    public ICommand RemoveRepoCommand { get; }
    public ICommand RefreshCommand { get; }
    public ICommand OpenSettingsCommand { get; }

    public event EventHandler? SettingsChanged;

    public void RefreshToolStatus()
    {
        ToolsReady = _resolver.IsReady;
        if (ToolsReady)
        {
            ToolsStatusText = "";
        }
        else
        {
            var missing = new List<string>();
            if (!_resolver.IsTokeiAvailable) missing.Add("tokei");
            if (!_resolver.IsOnefetchAvailable) missing.Add("onefetch");
            ToolsStatusText = $"{string.Join(" & ", missing)} {Loc.Instance["NotConfigured"]}";
        }
        CommandManager.InvalidateRequerySuggested();
    }

    private void OpenSettings()
    {
        SettingsChanged?.Invoke(this, EventArgs.Empty);
    }

    public void ApplySettings()
    {
        _resolver.UpdateSettings(_settings);
        RefreshToolStatus();
        if (ToolsReady && SelectedRepository is not null)
            LoadRepoInfoSafe(SelectedRepository);
    }

    private void LoadSavedRepos()
    {
        var paths = _store.Load();
        foreach (var path in paths)
        {
            if (Directory.Exists(path) && Directory.Exists(Path.Combine(path, ".git")))
            {
                var name = Path.GetFileName(path);
                Repositories.Add(new RepositoryItem { Name = name, Path = path });
            }
        }
        if (Repositories.Count > 0)
            StatusText = $"{Repositories.Count}{Loc.Instance["ReposLoaded"]}";
    }

    private void SaveRepos()
    {
        _store.Save(Repositories.Select(r => r.Path));
    }

    public void AddRepoByPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return;

        var repoPath = path;
        if (!Directory.Exists(Path.Combine(repoPath, ".git")))
        {
            var subGitDirs = Directory.GetDirectories(repoPath, ".git", SearchOption.TopDirectoryOnly);
            if (subGitDirs.Length > 0)
            {
                foreach (var _ in subGitDirs)
                {
                    var sp = Path.GetDirectoryName(_)!;
                    AddSingleRepo(sp);
                }
                return;
            }
            StatusText = Loc.Instance["NotGitRepo"];
            return;
        }

        AddSingleRepo(repoPath);
    }

    private void AddSingleRepo(string repoPath)
    {
        if (Repositories.Any(r => string.Equals(r.Path, repoPath, StringComparison.OrdinalIgnoreCase)))
        {
            StatusText = Loc.Instance["RepoAlreadyAdded"];
            return;
        }

        var name = Path.GetFileName(repoPath);
        var item = new RepositoryItem { Name = name, Path = repoPath };
        Repositories.Add(item);
        SaveRepos();
        StatusText = $"{Loc.Instance["Added"]}{name}";
    }

    private void AddRepoByDialog()
    {
        using var dialog = new System.Windows.Forms.FolderBrowserDialog
        {
            Description = Loc.Instance["SelectGitFolder"],
            UseDescriptionForTitle = true
        };

        if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
        {
            AddRepoByPath(dialog.SelectedPath);
        }
    }

    private void RemoveSelectedRepo()
    {
        if (SelectedRepository is null) return;
        var name = SelectedRepository.Name;
        Repositories.Remove(SelectedRepository);
        SelectedRepository = null;
        OnefetchData = null;
        TokeiData = null;
        SaveRepos();
        StatusText = $"{Loc.Instance["Removed"]}{name}";
    }

    private async void LoadRepoInfoSafe(RepositoryItem repo)
    {
        if (!ToolsReady)
        {
            StatusText = ToolsStatusText;
            return;
        }

        try
        {
            IsLoading = true;
            StatusText = $"{Loc.Instance["Loading"]}{repo.Name}...";

            var onefetchTask = _service.GetOnefetchAsync(repo.Path);
            var tokeiTask = _service.GetTokeiAsync(repo.Path);
            var code996Task = _code996Service.AnalyzeAsync(repo.Path,
                _settings.UseAutoWorkHours ? null : _settings.WorkStartHour,
                _settings.UseAutoWorkHours ? null : _settings.WorkEndHour);

            await Task.WhenAll(onefetchTask, tokeiTask, code996Task);

            var onefetchResult = onefetchTask.Result;
            var tokeiResult = tokeiTask.Result;
            var code996Result = code996Task.Result;

            ParseOnefetchData(onefetchResult);
            ParseTokeiData(tokeiResult);

            OnefetchData = onefetchResult;
            TokeiData = tokeiResult;
            Code996Data = code996Result;

            StatusText = $"{Loc.Instance["Loaded"]}{repo.Name}";
        }
        catch (Exception ex)
        {
            App.Log($"LoadRepoInfoSafe: {ex}");
            StatusText = $"Error: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    private void ParseOnefetchData(OnefetchResult? data)
    {
        if (data?.InfoFields is null)
        {
            Languages = []; Authors = []; Churns = []; return;
        }

        var langs = new List<LanguageDisplayItem>();
        var auths = new List<AuthorDisplayItem>();
        var churns = new List<ChurnDisplayItem>();

        foreach (var field in data.InfoFields)
        {
            if (field is OnefetchLanguagesInfo li && li.LanguagesWithPercentage is not null)
                langs = li.LanguagesWithPercentage.Select(l => new LanguageDisplayItem(l.Language ?? "Unknown", l.Percentage)).ToList();
            else if (field is OnefetchAuthorsInfo ai && ai.Authors is not null)
                auths = ai.Authors.Select(a => new AuthorDisplayItem(a.Name ?? "Unknown", a.NbrOfCommits, a.Contribution)).ToList();
            else if (field is OnefetchChurnInfo ci && ci.FileChurns is not null)
                churns = ci.FileChurns.Select(c => new ChurnDisplayItem(c.FilePath ?? "Unknown", c.NbrOfCommits)).ToList();
        }

        Languages = langs; Authors = auths; Churns = churns;
    }

    private void ParseTokeiData(TokeiResult? data)
    {
        if (data is null) { TokeiLanguages = []; return; }

        try
        {
            TokeiLanguages = data.Languages
                .Where(l => l.Stats.Code > 0 || l.Stats.Comments > 0 || l.Stats.Blanks > 0)
                .Select(l => new TokeiLanguageDisplayItem(l.Name, l.Stats.Code, l.Stats.Comments, l.Stats.Blanks))
                .OrderByDescending(l => l.Code)
                .ToList();
        }
        catch { TokeiLanguages = []; }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    private bool SetField<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value; OnPropertyChanged(name); return true;
    }
}

public record LanguageDisplayItem(string Name, double Percentage);
public record AuthorDisplayItem(string Name, int Commits, int Contribution);
public record ChurnDisplayItem(string FilePath, int Commits);
public record TokeiLanguageDisplayItem(string Name, long Code, long Comments, long Blanks);

public sealed class RelayCommand : ICommand
{
    private readonly Action _execute;
    private readonly Func<bool>? _canExecute;
    public RelayCommand(Action execute, Func<bool>? canExecute = null) { _execute = execute; _canExecute = canExecute; }
    public bool CanExecute(object? parameter) => _canExecute?.Invoke() ?? true;
    public void Execute(object? parameter) => _execute();
    public event EventHandler? CanExecuteChanged { add => CommandManager.RequerySuggested += value; remove => CommandManager.RequerySuggested -= value; }
}
