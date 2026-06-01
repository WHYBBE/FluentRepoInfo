using System.Diagnostics;
using FluentRepoInfo.Models;

namespace FluentRepoInfo.Services;

public sealed class HeatmapService
{
    public async Task<HeatmapResult?> AnalyzeAsync(string repoPath, CancellationToken ct = default)
    {
        var commits = await CollectGitLogAsync(repoPath, ct);
        if (commits is null || commits.Count == 0) return null;

        var today = DateOnly.FromDateTime(DateTime.Today);
        var startSunday = GetStartSunday(today);

        var cells = new List<HeatmapDayCell>();
        var maxCommits = 0;
        var maxLineChanges = 0;
        var totalCommits = 0;
        var totalAdded = 0;
        var totalDeleted = 0;

        var dateIndex = 0;
        while (dateIndex < commits.Count && commits[dateIndex].Date < startSunday)
            dateIndex++;

        var d = startSunday;
        var weekIdx = 0;

        while (d <= today)
        {
            var dowIdx = ((int)d.DayOfWeek + 6) % 7;

            if (dateIndex < commits.Count && commits[dateIndex].Date == d)
            {
                var c = commits[dateIndex];
                var cell = new HeatmapDayCell
                {
                    Date = d,
                    DayOfWeekIndex = dowIdx,
                    WeekIndex = weekIdx,
                    CommitCount = c.CommitCount,
                    LinesAdded = c.LinesAdded,
                    LinesDeleted = c.LinesDeleted
                };
                cells.Add(cell);
                maxCommits = Math.Max(maxCommits, c.CommitCount);
                maxLineChanges = Math.Max(maxLineChanges, c.LinesAdded + c.LinesDeleted);
                totalCommits += c.CommitCount;
                totalAdded += c.LinesAdded;
                totalDeleted += c.LinesDeleted;
                dateIndex++;
            }
            else
            {
                cells.Add(new HeatmapDayCell
                {
                    Date = d,
                    DayOfWeekIndex = dowIdx,
                    WeekIndex = weekIdx
                });
            }

            if (dowIdx == 6) weekIdx++;
            d = d.AddDays(1);
        }

        return new HeatmapResult
        {
            Cells = cells,
            MaxCommits = maxCommits,
            MaxLineChanges = maxLineChanges,
            StartDate = startSunday,
            EndDate = today,
            TotalWeeks = weekIdx + 1,
            TotalCommits = totalCommits,
            TotalLinesAdded = totalAdded,
            TotalLinesDeleted = totalDeleted
        };
    }

    private static DateOnly GetStartSunday(DateOnly today)
    {
        var oneYearAgo = today.AddYears(-1).AddDays(1);
        var dow = (int)oneYearAgo.DayOfWeek;
        return oneYearAgo.AddDays(-dow);
    }

    private async Task<List<GitDayEntry>?> CollectGitLogAsync(string repoPath, CancellationToken ct)
    {
        using var process = new Process();
        process.StartInfo = new ProcessStartInfo
        {
            FileName = "git",
            Arguments = "log --no-merges --format=\"%aI\" --numstat",
            WorkingDirectory = repoPath,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            StandardOutputEncoding = System.Text.Encoding.UTF8,
            StandardErrorEncoding = System.Text.Encoding.UTF8
        };

        try
        {
            process.Start();
            var output = await process.StandardOutput.ReadToEndAsync(ct);
            await process.WaitForExitAsync(ct);
            if (process.ExitCode != 0) return null;

            return ParseGitLogOutput(output);
        }
        catch (OperationCanceledException) { throw; }
        catch { return null; }
    }

    private static List<GitDayEntry> ParseGitLogOutput(string output)
    {
        var entries = new Dictionary<DateOnly, GitDayEntry>();
        DateOnly? currentDate = null;
        var linesAdded = 0;
        var linesDeleted = 0;

        foreach (var rawLine in output.Split('\n'))
        {
            var line = rawLine.Trim();
            if (string.IsNullOrEmpty(line)) continue;

            line = line.Trim('"');

        var tabParts = line.Split('\t');
            if (tabParts.Length >= 3 && IsNumStat(tabParts[0], tabParts[1]))
            {
                if (int.TryParse(tabParts[0], out var a)) linesAdded += a;
                if (int.TryParse(tabParts[1], out var d)) linesDeleted += d;
                continue;
            }

            if (DateTimeOffset.TryParse(line, out var dto))
            {
                if (currentDate.HasValue)
                {
                    var key = currentDate.Value;
                    if (entries.TryGetValue(key, out var existing))
                    {
                        existing.CommitCount++;
                        existing.LinesAdded += linesAdded;
                        existing.LinesDeleted += linesDeleted;
                    }
                    else
                    {
                        entries[key] = new GitDayEntry(key, 1, linesAdded, linesDeleted);
                    }
                }

                var local = dto.DateTime;
                currentDate = new DateOnly(local.Year, local.Month, local.Day);
                linesAdded = 0;
                linesDeleted = 0;
            }
        }

        if (currentDate.HasValue)
        {
            var key = currentDate.Value;
            if (entries.TryGetValue(key, out var existing))
            {
                existing.CommitCount++;
                existing.LinesAdded += linesAdded;
                existing.LinesDeleted += linesDeleted;
            }
            else
            {
                entries[key] = new GitDayEntry(key, 1, linesAdded, linesDeleted);
            }
        }

        return entries.Values.OrderBy(e => e.Date).ToList();
    }

    private static bool IsNumStat(string added, string deleted)
    {
        return (int.TryParse(added, out _) || added == "-")
            && (int.TryParse(deleted, out _) || deleted == "-");
    }

    private class GitDayEntry(DateOnly date, int commitCount, int linesAdded, int linesDeleted)
    {
        public DateOnly Date = date;
        public int CommitCount = commitCount;
        public int LinesAdded = linesAdded;
        public int LinesDeleted = linesDeleted;
    }
}
