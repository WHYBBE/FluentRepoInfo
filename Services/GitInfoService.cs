using FluentRepoInfo.Models;

namespace FluentRepoInfo.Services;

public sealed class GitInfoService
{
    private readonly ToolPathResolver _resolver;

    public GitInfoService(ToolPathResolver resolver)
    {
        _resolver = resolver;
    }

    public string TokeiPath => _resolver.ResolveTokeiPath() ?? "tokei";
    public string OnefetchPath => _resolver.ResolveOnefetchPath() ?? "onefetch";
    public bool IsReady => _resolver.IsReady;

    public async Task<TokeiResult?> GetTokeiAsync(string repoPath, CancellationToken ct = default)
    {
        var path = _resolver.ResolveTokeiPath();
        if (path is null) return null;

        var result = await RunProcessAsync(path, $"--output json \"{repoPath}\"", ct);
        if (result.ExitCode != 0 || string.IsNullOrWhiteSpace(result.Output))
            return null;

        try { return TokeiResult.Parse(result.Output); }
        catch { return null; }
    }

    public async Task<OnefetchResult?> GetOnefetchAsync(string repoPath, CancellationToken ct = default)
    {
        var path = _resolver.ResolveOnefetchPath();
        if (path is null) return null;

        var result = await RunProcessAsync(path, $"--output json \"{repoPath}\"", ct);
        if (result.ExitCode != 0 || string.IsNullOrWhiteSpace(result.Output))
            return null;

        try { return OnefetchResult.Parse(result.Output); }
        catch { return null; }
    }

    public async Task<List<RepositoryItem>> ScanForRepositoriesAsync(string rootPath, CancellationToken ct = default)
    {
        var repos = new List<RepositoryItem>();
        if (!System.IO.Directory.Exists(rootPath)) return repos;

        var gitDirs = System.IO.Directory.GetDirectories(rootPath, ".git", System.IO.SearchOption.AllDirectories);
        foreach (var gitDir in gitDirs)
        {
            ct.ThrowIfCancellationRequested();
            var repoPath = System.IO.Path.GetDirectoryName(gitDir)!;
            var name = System.IO.Path.GetFileName(repoPath);
            repos.Add(new RepositoryItem { Name = name, Path = repoPath });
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
        return (outputBuilder.ToString(), process.ExitCode, errorBuilder.ToString());
    }
}
