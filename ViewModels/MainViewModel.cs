using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using FluentRepoInfo.Models;
using FluentRepoInfo.Services;

namespace FluentRepoInfo.ViewModels;

public sealed class MainViewModel : INotifyPropertyChanged
{
    private readonly GitInfoService _service;

    private ObservableCollection<RepositoryItem> _repositories = [];
    private RepositoryItem? _selectedRepository;
    private bool _isLoading;
    private string _statusText = "Ready";
    private OnefetchResult? _onefetchData;
    private TokeiResult? _tokeiData;
    private List<LanguageDisplayItem> _languages = [];
    private List<AuthorDisplayItem> _authors = [];
    private List<ChurnDisplayItem> _churns = [];
    private List<TokeiLanguageDisplayItem> _tokeiLanguages = [];
    private string _scanPath = @"E:\02-DIY\FluentRepoInfo\sample";

    public MainViewModel()
    {
        _service = new GitInfoService();
        ScanCommand = new RelayCommand(async () => await ScanAsync());
        RefreshCommand = new RelayCommand(async () => await RefreshSelectedAsync(), () => SelectedRepository is not null);
        BrowseCommand = new RelayCommand(() => BrowseFolder());
    }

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
            {
                LoadRepoInfoSafe(value);
            }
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

    public string ScanPath
    {
        get => _scanPath;
        set => SetField(ref _scanPath, value);
    }

    public ICommand ScanCommand { get; }
    public ICommand RefreshCommand { get; }
    public ICommand BrowseCommand { get; }

    private async void LoadRepoInfoSafe(RepositoryItem repo)
    {
        try
        {
            IsLoading = true;
            StatusText = $"Loading {repo.Name}...";

            var onefetchTask = _service.GetOnefetchAsync(repo.Path);
            var tokeiTask = _service.GetTokeiAsync(repo.Path);

            await Task.WhenAll(onefetchTask, tokeiTask);

            var onefetchResult = onefetchTask.Result;
            var tokeiResult = tokeiTask.Result;

            ParseOnefetchData(onefetchResult);
            ParseTokeiData(tokeiResult);

            OnefetchData = onefetchResult;
            TokeiData = tokeiResult;

            StatusText = $"Loaded {repo.Name}";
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

    private async Task ScanAsync()
    {
        if (string.IsNullOrWhiteSpace(ScanPath)) return;

        IsLoading = true;
        StatusText = "Scanning...";

        try
        {
            var repos = await _service.ScanForRepositoriesAsync(ScanPath);
            Repositories = new ObservableCollection<RepositoryItem>(repos);
            StatusText = $"Found {repos.Count} repositories";
        }
        catch (Exception ex)
        {
            App.Log($"ScanAsync: {ex}");
            StatusText = $"Error: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task RefreshSelectedAsync()
    {
        if (SelectedRepository is not null)
            LoadRepoInfoSafe(SelectedRepository);
    }

    private void BrowseFolder()
    {
        using var dialog = new System.Windows.Forms.FolderBrowserDialog
        {
            Description = "Select a folder to scan for Git repositories",
            UseDescriptionForTitle = true
        };

        if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
        {
            ScanPath = dialog.SelectedPath;
            _ = ScanAsync();
        }
    }

    private void ParseOnefetchData(OnefetchResult? data)
    {
        if (data?.InfoFields is null)
        {
            Languages = [];
            Authors = [];
            Churns = [];
            return;
        }

        var langs = new List<LanguageDisplayItem>();
        var auths = new List<AuthorDisplayItem>();
        var churns = new List<ChurnDisplayItem>();

        foreach (var field in data.InfoFields)
        {
            try
            {
                if (field is OnefetchLanguagesInfo li && li.LanguagesWithPercentage is not null)
                {
                    langs = li.LanguagesWithPercentage.Select(l => new LanguageDisplayItem(
                        l.Language ?? "Unknown",
                        l.Percentage
                    )).ToList();
                }
                else if (field is OnefetchAuthorsInfo ai && ai.Authors is not null)
                {
                    auths = ai.Authors.Select(a => new AuthorDisplayItem(
                        a.Name ?? "Unknown",
                        a.NbrOfCommits,
                        a.Contribution
                    )).ToList();
                }
                else if (field is OnefetchChurnInfo ci && ci.FileChurns is not null)
                {
                    churns = ci.FileChurns.Select(c => new ChurnDisplayItem(
                        c.FilePath ?? "Unknown",
                        c.NbrOfCommits
                    )).ToList();
                }
            }
            catch (Exception ex)
            {
                App.Log($"ParseOnefetchData field: {ex}");
            }
        }

        Languages = langs;
        Authors = auths;
        Churns = churns;
    }

    private void ParseTokeiData(TokeiResult? data)
    {
        if (data is null)
        {
            TokeiLanguages = [];
            return;
        }

        try
        {
            var langs = data.Languages
                .Where(l => l.Stats.Code > 0 || l.Stats.Comments > 0 || l.Stats.Blanks > 0)
                .Select(l => new TokeiLanguageDisplayItem(l.Name, l.Stats.Code, l.Stats.Comments, l.Stats.Blanks))
                .OrderByDescending(l => l.Code)
                .ToList();

            TokeiLanguages = langs;
        }
        catch (Exception ex)
        {
            App.Log($"ParseTokeiData: {ex}");
            TokeiLanguages = [];
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    private bool SetField<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        OnPropertyChanged(name);
        return true;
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

    public RelayCommand(Action execute, Func<bool>? canExecute = null)
    {
        _execute = execute;
        _canExecute = canExecute;
    }

    public bool CanExecute(object? parameter) => _canExecute?.Invoke() ?? true;
    public void Execute(object? parameter) => _execute();

    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }
}
