using System.Text.Json;
using System.Text.Json.Serialization;

namespace FluentRepoInfo.Models;

public record OnefetchResult
{
    public OnefetchTitle? Title { get; init; }
    public List<OnefetchInfoField>? InfoFields { get; init; }

    public static OnefetchResult? Parse(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            var title = root.TryGetProperty("title", out var titleEl)
                ? new OnefetchTitle(
                    titleEl.TryGetProperty("gitUsername", out var gu) ? gu.GetString() : null,
                    titleEl.TryGetProperty("gitVersion", out var gv) ? gv.GetString() : null
                )
                : null;

            if (!root.TryGetProperty("infoFields", out var fieldsEl) || fieldsEl.ValueKind != JsonValueKind.Array)
                return null;

            var fields = new List<OnefetchInfoField>();
            foreach (var fieldEl in fieldsEl.EnumerateArray())
            {
                var parsed = ParseField(fieldEl);
                if (parsed is not null)
                    fields.Add(parsed);
            }

            return new OnefetchResult { Title = title, InfoFields = fields };
        }
        catch
        {
            return null;
        }
    }

    private static OnefetchInfoField? ParseField(JsonElement el)
    {
        foreach (var prop in el.EnumerateObject())
        {
            return prop.Name switch
            {
                "ProjectInfo" => new OnefetchProjectInfo(
                    prop.Value.TryGetProperty("repoName", out var rn) ? rn.GetString() : null,
                    prop.Value.TryGetProperty("numberOfBranches", out var nb) ? nb.GetInt32() : 0,
                    prop.Value.TryGetProperty("numberOfTags", out var nt) ? nt.GetInt32() : 0
                ),
                "DescriptionInfo" => new OnefetchDescriptionInfo(
                    prop.Value.TryGetProperty("description", out var d) ? d.GetString() : null
                ),
                "HeadInfo" => ParseHeadInfo(prop.Value),
                "PendingInfo" => new OnefetchPendingInfo(
                    prop.Value.TryGetProperty("added", out var a) ? a.GetInt32() : 0,
                    prop.Value.TryGetProperty("deleted", out var dd) ? dd.GetInt32() : 0,
                    prop.Value.TryGetProperty("modified", out var m) ? m.GetInt32() : 0
                ),
                "VersionInfo" => new OnefetchVersionInfo(
                    prop.Value.TryGetProperty("version", out var v) ? v.GetString() : null
                ),
                "CreatedInfo" => new OnefetchCreatedInfo(
                    prop.Value.TryGetProperty("creationDate", out var c) ? c.GetString() : null
                ),
                "LanguagesInfo" => ParseLanguagesInfo(prop.Value),
                "DependenciesInfo" => new OnefetchDependenciesInfo(
                    prop.Value.TryGetProperty("dependencies", out var dep) ? dep.GetString() : null
                ),
                "AuthorsInfo" => ParseAuthorsInfo(prop.Value),
                "LastChangeInfo" => new OnefetchLastChangeInfo(
                    prop.Value.TryGetProperty("lastChange", out var lc) ? lc.GetString() : null
                ),
                "ContributorsInfo" => new OnefetchContributorsInfo(
                    prop.Value.TryGetProperty("totalNumberOfAuthors", out var co) ? co.GetInt32() : 0
                ),
                "UrlInfo" => new OnefetchUrlInfo(
                    prop.Value.TryGetProperty("repoUrl", out var u) ? u.GetString() : null
                ),
                "CommitsInfo" => new OnefetchCommitsInfo(
                    prop.Value.TryGetProperty("numberOfCommits", out var cm) ? cm.GetInt32() : 0,
                    prop.Value.TryGetProperty("isShallow", out var ish) ? ish.GetBoolean() : false
                ),
                "ChurnInfo" => ParseChurnInfo(prop.Value),
                "LocInfo" => new OnefetchLocInfo(
                    prop.Value.TryGetProperty("linesOfCode", out var li) ? li.GetInt64() : 0
                ),
                "SizeInfo" => new OnefetchSizeInfo(
                    prop.Value.TryGetProperty("repoSize", out var si) ? si.GetString() : null,
                    prop.Value.TryGetProperty("fileCount", out var fc) ? fc.GetInt64() : 0
                ),
                "LicenseInfo" => new OnefetchLicenseInfo(
                    prop.Value.TryGetProperty("license", out var lic) ? lic.GetString() : null
                ),
                _ => null
            };
        }
        return null;
    }

    private static OnefetchHeadInfo ParseHeadInfo(JsonElement el)
    {
        OnefetchHeadRefs? refs = null;
        if (el.TryGetProperty("headRefs", out var hr))
        {
            var id = hr.TryGetProperty("shortCommitId", out var ci) ? ci.GetString() : null;
            var refList = hr.TryGetProperty("refs", out var rl) && rl.ValueKind == JsonValueKind.Array
                ? rl.EnumerateArray().Select(r => r.GetString() ?? "").ToList()
                : [];
            refs = new OnefetchHeadRefs(id, refList);
        }
        return new OnefetchHeadInfo(refs);
    }

    private static OnefetchLanguagesInfo ParseLanguagesInfo(JsonElement el)
    {
        var langs = new List<OnefetchLanguageEntry>();
        if (el.TryGetProperty("languagesWithPercentage", out var lp) && lp.ValueKind == JsonValueKind.Array)
        {
            foreach (var entry in lp.EnumerateArray())
            {
                var lang = entry.TryGetProperty("language", out var l) ? l.GetString() : null;
                var pct = entry.TryGetProperty("percentage", out var p) ? p.GetDouble() : 0;
                langs.Add(new OnefetchLanguageEntry(lang, pct));
            }
        }
        return new OnefetchLanguagesInfo(langs);
    }

    private static OnefetchAuthorsInfo ParseAuthorsInfo(JsonElement el)
    {
        var authors = new List<OnefetchAuthorEntry>();
        if (el.TryGetProperty("authors", out var al) && al.ValueKind == JsonValueKind.Array)
        {
            foreach (var entry in al.EnumerateArray())
            {
                var name = entry.TryGetProperty("name", out var n) ? n.GetString() : null;
                var email = entry.TryGetProperty("email", out var e) && e.ValueKind != JsonValueKind.Null ? e.GetString() : null;
                var commits = entry.TryGetProperty("nbrOfCommits", out var nc) ? nc.GetInt32() : 0;
                var contrib = entry.TryGetProperty("contribution", out var c) ? c.GetInt32() : 0;
                authors.Add(new OnefetchAuthorEntry(name, email, commits, contrib));
            }
        }
        return new OnefetchAuthorsInfo(authors);
    }

    private static OnefetchChurnInfo ParseChurnInfo(JsonElement el)
    {
        var churns = new List<OnefetchChurnEntry>();
        if (el.TryGetProperty("file_churns", out var fc) && fc.ValueKind == JsonValueKind.Array)
        {
            foreach (var entry in fc.EnumerateArray())
            {
                var path = entry.TryGetProperty("filePath", out var fp) ? fp.GetString() : null;
                var commits = entry.TryGetProperty("nbrOfCommits", out var nc) ? nc.GetInt32() : 0;
                churns.Add(new OnefetchChurnEntry(path, commits));
            }
        }
        var poolSize = el.TryGetProperty("churn_pool_size", out var ps) ? ps.GetInt32() : 0;
        return new OnefetchChurnInfo(churns, poolSize);
    }
}

public record OnefetchTitle(string? GitUsername, string? GitVersion);

public record OnefetchInfoField;

public record OnefetchProjectInfo(string? RepoName, int NumberOfBranches, int NumberOfTags) : OnefetchInfoField;
public record OnefetchDescriptionInfo(string? Description) : OnefetchInfoField;
public record OnefetchHeadInfo(OnefetchHeadRefs? HeadRefs) : OnefetchInfoField;
public record OnefetchHeadRefs(string? ShortCommitId, List<string> Refs);
public record OnefetchPendingInfo(int Added, int Deleted, int Modified) : OnefetchInfoField;
public record OnefetchVersionInfo(string? Version) : OnefetchInfoField;
public record OnefetchCreatedInfo(string? CreationDate) : OnefetchInfoField;
public record OnefetchLanguagesInfo(List<OnefetchLanguageEntry> LanguagesWithPercentage) : OnefetchInfoField;
public record OnefetchLanguageEntry(string? Language, double Percentage);
public record OnefetchDependenciesInfo(string? Dependencies) : OnefetchInfoField;
public record OnefetchAuthorsInfo(List<OnefetchAuthorEntry> Authors) : OnefetchInfoField;
public record OnefetchAuthorEntry(string? Name, string? Email, int NbrOfCommits, int Contribution);
public record OnefetchLastChangeInfo(string? LastChange) : OnefetchInfoField;
public record OnefetchContributorsInfo(int TotalNumberOfAuthors) : OnefetchInfoField;
public record OnefetchUrlInfo(string? RepoUrl) : OnefetchInfoField;
public record OnefetchCommitsInfo(int NumberOfCommits, bool IsShallow) : OnefetchInfoField;
public record OnefetchChurnInfo(List<OnefetchChurnEntry> FileChurns, int ChurnPoolSize) : OnefetchInfoField;
public record OnefetchChurnEntry(string? FilePath, int NbrOfCommits);
public record OnefetchLocInfo(long LinesOfCode) : OnefetchInfoField;
public record OnefetchSizeInfo(string? RepoSize, long FileCount) : OnefetchInfoField;
public record OnefetchLicenseInfo(string? License) : OnefetchInfoField;
