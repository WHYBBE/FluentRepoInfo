using System.Text.Json;
using System.Text.Json.Serialization;

namespace FluentRepoInfo.Models;

public record TokeiResult
{
    public TokeiLanguageStats? Total { get; init; }
    public List<TokeiLanguageEntry> Languages { get; init; } = [];

    public static TokeiResult? Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        var languages = new List<TokeiLanguageEntry>();
        TokeiLanguageStats? total = null;

        foreach (var prop in root.EnumerateObject())
        {
            var val = prop.Value;
            var stats = new TokeiLanguageStats(
                val.TryGetProperty("blanks", out var b) ? b.GetInt64() : 0,
                val.TryGetProperty("code", out var c) ? c.GetInt64() : 0,
                val.TryGetProperty("comments", out var cm) ? cm.GetInt64() : 0
            );

            if (prop.NameEquals("Total"))
            {
                total = stats;
            }
            else
            {
                languages.Add(new TokeiLanguageEntry(prop.Name, stats));
            }
        }

        return new TokeiResult { Total = total, Languages = languages };
    }
}

public record TokeiLanguageStats(long Blanks, long Code, long Comments);

public record TokeiLanguageEntry(string Name, TokeiLanguageStats Stats);
