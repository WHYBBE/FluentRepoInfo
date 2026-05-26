using System.IO;
using FluentRepoInfo.Models;

namespace FluentRepoInfo.Services;

public sealed class GitInfoService
{
    private string? _tokeiPath;
    private string? _onefetchPath;

    public string TokeiPath
    {
        get => _tokeiPath ?? "tokei";
        set => _tokeiPath = value;
    }

    public string OnefetchPath
    {
        get => _onefetchPath ?? "onefetch";
        set => _onefetchPath = value;
    }

    public async Task<TokeiResult?> GetTokeiAsync(string repoPath, CancellationToken ct = default)
    {
        var result = await RunProcessAsync(TokeiPath, $"--output json \"{repoPath}\"", ct);
        if (result.ExitCode != 0 || string.IsNullOrWhiteSpace(result.Output))
            return null;

        try
        {
            return TokeiResult.Parse(result.Output);
        }
        catch
        {
            return null;
        }
    }

    public async Task<OnefetchResult?> GetOnefetchAsync(string repoPath, CancellationToken ct = default)
    {
        var result = await RunProcessAsync(OnefetchPath, $"--output json \"{repoPath}\"", ct);
        if (result.ExitCode != 0 || string.IsNullOrWhiteSpace(result.Output))
            return null;

        try
        {
            return OnefetchResult.Parse(result.Output);
        }
        catch
        {
            return null;
        }
    }

    public async Task<List<RepositoryItem>> ScanForRepositoriesAsync(string rootPath, CancellationToken ct = default)
    {
        var repos = new List<RepositoryItem>();

        if (!Directory.Exists(rootPath))
            return repos;

        var gitDirs = Directory.GetDirectories(rootPath, ".git", SearchOption.AllDirectories);
        foreach (var gitDir in gitDirs)
        {
            ct.ThrowIfCancellationRequested();
            var repoPath = Path.GetDirectoryName(gitDir)!;
            var name = Path.GetFileName(repoPath);

            var item = new RepositoryItem
            {
                Name = name,
                Path = repoPath
            };

            repos.Add(item);
        }

        return repos;
    }

    private static async Task<(string Output, int ExitCode, string Error)> RunProcessAsync(string fileName, string arguments, CancellationToken ct)
    {
        using var process = new System.Diagnostics.Process();
        process.StartInfo = new System.Diagnostics.ProcessStartInfo
        {
            FileName = fileName,
            Arguments = arguments,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            StandardOutputEncoding = System.Text.Encoding.UTF8,
            StandardErrorEncoding = System.Text.Encoding.UTF8
        };

        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        var outputBuilder = new System.Text.StringBuilder();
        var errorBuilder = new System.Text.StringBuilder();
        process.OutputDataReceived += (_, e) => { if (e.Data is not null) outputBuilder.AppendLine(e.Data); };
        process.ErrorDataReceived += (_, e) => { if (e.Data is not null) errorBuilder.AppendLine(e.Data); };

        await process.WaitForExitAsync(ct);
        var output = outputBuilder.ToString();
        var error = errorBuilder.ToString();
        return (output, process.ExitCode, error);
    }
}
