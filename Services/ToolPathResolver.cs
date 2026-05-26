using System.Diagnostics;
using FluentRepoInfo.Models;

namespace FluentRepoInfo.Services;

public sealed class ToolPathResolver
{
    private ToolSettings _settings;

    public ToolPathResolver(ToolSettings settings)
    {
        _settings = settings;
    }

    public void UpdateSettings(ToolSettings settings)
    {
        _settings = settings;
    }

    public string? ResolveTokeiPath()
    {
        if (_settings.UseEnvVarTokei)
            return FindInPath("tokei");
        return ValidatePath(_settings.TokeiPath) ? _settings.TokeiPath : null;
    }

    public string? ResolveOnefetchPath()
    {
        if (_settings.UseEnvVarOnefetch)
            return FindInPath("onefetch");
        return ValidatePath(_settings.OnefetchPath) ? _settings.OnefetchPath : null;
    }

    public bool IsTokeiAvailable => ResolveTokeiPath() is not null;
    public bool IsOnefetchAvailable => ResolveOnefetchPath() is not null;
    public bool IsReady => IsTokeiAvailable && IsOnefetchAvailable;

    public async Task<string?> GetTokeiVersionAsync()
    {
        var path = ResolveTokeiPath();
        if (path is null) return null;
        return await GetVersionAsync(path);
    }

    public async Task<string?> GetOnefetchVersionAsync()
    {
        var path = ResolveOnefetchPath();
        if (path is null) return null;
        return await GetVersionAsync(path);
    }

    private static string? FindInPath(string name)
    {
        try
        {
            using var process = new Process();
            process.StartInfo = new ProcessStartInfo
            {
                FileName = name,
                Arguments = "--version",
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
            process.OutputDataReceived += (_, e) => { if (e.Data is not null) outputBuilder.AppendLine(e.Data); };
            process.WaitForExit(5000);
            if (process.ExitCode == 0)
                return name;
        }
        catch { }
        return null;
    }

    private static bool ValidatePath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return false;
        return System.IO.File.Exists(path);
    }

    private static async Task<string?> GetVersionAsync(string path)
    {
        try
        {
            using var process = new Process();
            process.StartInfo = new ProcessStartInfo
            {
                FileName = path,
                Arguments = "--version",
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
            process.OutputDataReceived += (_, e) => { if (e.Data is not null) outputBuilder.AppendLine(e.Data); };
            await process.WaitForExitAsync();
            return process.ExitCode == 0 ? outputBuilder.ToString().Trim() : null;
        }
        catch { return null; }
    }
}
