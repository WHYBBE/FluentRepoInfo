using System.IO;
using System.Text.Json;
using FluentRepoInfo.Services;

namespace FluentRepoInfo.Models;

public sealed class ToolSettings
{
    public bool UseEnvVarTokei { get; set; } = true;
    public string? TokeiPath { get; set; }
    public bool UseEnvVarOnefetch { get; set; } = true;
    public string? OnefetchPath { get; set; }
    public string Language { get; set; } = "EN";
    public string Theme { get; set; } = "System";
    public bool UseAutoWorkHours { get; set; } = true;
    public double WorkStartHour { get; set; } = 9.0;
    public double WorkEndHour { get; set; } = 18.0;
    public bool ShowCommitsHeatmap { get; set; } = true;
    public bool ShowLineChangesHeatmap { get; set; } = true;
    public bool Show996Index { get; set; } = true;

    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "FluentRepoInfo", "settings.json");

    public static ToolSettings Load()
    {
        try
        {
            if (!File.Exists(SettingsPath)) return new ToolSettings();
            var json = File.ReadAllText(SettingsPath);
            return JsonSerializer.Deserialize<ToolSettings>(json) ?? new ToolSettings();
        }
        catch { return new ToolSettings(); }
    }

    public void Save()
    {
        try
        {
            var dir = Path.GetDirectoryName(SettingsPath)!;
            Directory.CreateDirectory(dir);
            var json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(SettingsPath, json);
        }
        catch { }
    }

    public AppLanguage GetLanguage() => Language switch
    {
        "ZH" => AppLanguage.ZH,
        _ => AppLanguage.EN
    };

    public AppTheme GetTheme() => Theme switch
    {
        "Light" => AppTheme.Light,
        "Dark" => AppTheme.Dark,
        _ => AppTheme.System
    };
}
