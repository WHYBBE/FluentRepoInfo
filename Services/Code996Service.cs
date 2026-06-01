using FluentRepoInfo.Models;

namespace FluentRepoInfo.Services;

public sealed class Code996Service
{
    public async Task<Code996Result?> AnalyzeAsync(string repoPath, double? manualStartHour = null, double? manualEndHour = null, CancellationToken ct = default)
    {
        var commits = await CollectCommitTimestampsAsync(repoPath, ct);
        if (commits is null || commits.Count == 0) return null;

        var hourData = BuildHourData(commits);
        var dayData = BuildDayData(commits);

        WorkTimeDetectionResult workTime;
        if (manualStartHour.HasValue && manualEndHour.HasValue)
        {
            workTime = new WorkTimeDetectionResult
            {
                StartHour = manualStartHour.Value,
                EndHour = manualEndHour.Value,
                Confidence = 100,
                Method = "manual"
            };
        }
        else
        {
            workTime = DetectWorkTime(commits, hourData);
        }

        var workHourPie = CalculateWorkHourPie(commits, workTime);
        var workWeekPie = CalculateWorkWeekPie(commits);
        var lateNight = AnalyzeLateNight(commits, workTime);
        var index = Calculate996Index(workHourPie, workWeekPie, hourData);

        return new Code996Result
        {
            Index996 = index,
            OvertimeRatio = ComputeOvertimeRatio(workHourPie, workWeekPie),
            DescriptionKey = Index996Descriptions.GetKey(index),
            IsStandard = index < 200 && commits.Count > 50,
            TotalCommits = commits.Count,
            WorkTime = workTime,
            HourData = hourData,
            DayData = dayData,
            WorkHourPie = workHourPie,
            WorkWeekPie = workWeekPie,
            LateNight = lateNight
        };
    }

    private async Task<List<CommitTimestamp>?> CollectCommitTimestampsAsync(string repoPath, CancellationToken ct)
    {
        var commits = new List<CommitTimestamp>();

        using var process = new System.Diagnostics.Process();
        process.StartInfo = new System.Diagnostics.ProcessStartInfo
        {
            FileName = "git",
            Arguments = "log --no-merges --format=\"%aI\"",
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
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            var outputBuilder = new System.Text.StringBuilder();
            process.OutputDataReceived += (_, e) =>
            {
                if (e.Data is not null) outputBuilder.AppendLine(e.Data);
            };
            await process.WaitForExitAsync(ct);

            if (process.ExitCode != 0) return null;

            foreach (var line in outputBuilder.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                var trimmed = line.Trim().Trim('"');
                var ts = CommitTimestamp.FromIso(trimmed);
                if (ts is not null)
                    commits.Add(ts);
            }
        }
        catch (OperationCanceledException) { throw; }
        catch { return null; }

        return commits;
    }

    private static List<TimeCount> BuildHourData(List<CommitTimestamp> commits)
    {
        var counts = new int[24];
        foreach (var c in commits)
            counts[c.Hour]++;
        return Enumerable.Range(0, 24).Select(h => new TimeCount(h.ToString(), counts[h])).ToList();
    }

    private static List<TimeCount> BuildDayData(List<CommitTimestamp> commits)
    {
        var counts = new int[7];
        foreach (var c in commits)
        {
            var idx = ((int)c.DayOfWeek + 6) % 7;
            counts[idx]++;
        }
        return new List<TimeCount> {
            new("Mon", counts[0]), new("Tue", counts[1]), new("Wed", counts[2]),
            new("Thu", counts[3]), new("Fri", counts[4]), new("Sat", counts[5]), new("Sun", counts[6])
        };
    }

    private static WorkTimeDetectionResult DetectWorkTime(List<CommitTimestamp> commits, List<TimeCount> hourData)
    {
        var workdayCommits = commits.Where(c => c.DayOfWeek != DayOfWeek.Saturday && c.DayOfWeek != DayOfWeek.Sunday).ToList();
        var dailyFirst = workdayCommits
            .GroupBy(c => c.Date)
            .Select(g => g.Min(c => c.MinutesFromMidnight))
            .Where(m => m >= 300 && m <= 720)
            .OrderBy(m => m)
            .ToList();

        if (dailyFirst.Count < 3)
            return new WorkTimeDetectionResult { StartHour = 9, EndHour = 18, Confidence = 0.1, Method = "default" };

        var startHour = DetectStartHour(dailyFirst);
        var endHour = DetectEndHour(hourData, startHour);
        var confidence = Math.Min(90.0, 90.0 * dailyFirst.Count / (dailyFirst.Count + 50.0));

        return new WorkTimeDetectionResult
        {
            StartHour = startHour,
            EndHour = endHour,
            Confidence = confidence,
            Method = "detected"
        };
    }

    private static double DetectStartHour(List<int> dailyFirstMinutes)
    {
        var sorted = dailyFirstMinutes.OrderBy(m => m).ToList();
        var p10 = Percentile(sorted, 0.10);
        var p20 = Percentile(sorted, 0.20);
        var start = Math.Min(p10, p20);
        return Math.Floor(start / 30.0) * 0.5;
    }

    private static double DetectEndHour(List<TimeCount> hourData, double startHour)
    {
        var standardEnd = startHour + 9;
        var peak = hourData.Max(h => h.Count);
        if (peak == 0) return standardEnd;

        var threshold = Math.Max(1, (int)Math.Floor(peak * 0.3));
        var lastActive = hourData
            .Where(h => h.Count >= threshold)
            .Select(h => int.Parse(h.Time))
            .DefaultIfEmpty(-1)
            .Max();

        if (lastActive < 0)
        {
            var allHours = hourData.Select(h => int.Parse(h.Time)).ToList();
            var counts = hourData.Select(h => h.Count).ToList();
            var p85Idx = (int)Math.Floor(allHours.Count * 0.85);
            return Math.Max(standardEnd, allHours.OrderBy(h => h).ElementAtOrDefault(p85Idx));
        }

        return Math.Max(lastActive, standardEnd);
    }

    private static double Percentile(List<int> sorted, double pct)
    {
        var n = sorted.Count;
        if (n == 0) return 0;
        var rank = pct * (n - 1);
        var lower = (int)Math.Floor(rank);
        var upper = Math.Min(lower + 1, n - 1);
        var frac = rank - lower;
        return sorted[lower] + frac * (sorted[upper] - sorted[lower]);
    }

    private static WorkPieData CalculateWorkHourPie(List<CommitTimestamp> commits, WorkTimeDetectionResult workTime)
    {
        var startMinutes = (int)(workTime.StartHour * 60);
        var endMinutes = (int)(workTime.EndHour * 60);

        var work = 0;
        var overtime = 0;
        foreach (var c in commits)
        {
            var m = c.MinutesFromMidnight;
            if (m >= startMinutes && m < endMinutes)
                work++;
            else
                overtime++;
        }
        return new WorkPieData(work, overtime);
    }

    private static WorkPieData CalculateWorkWeekPie(List<CommitTimestamp> commits)
    {
        var workday = 0;
        var weekend = 0;
        foreach (var c in commits)
        {
            if (c.DayOfWeek == DayOfWeek.Saturday || c.DayOfWeek == DayOfWeek.Sunday)
                weekend++;
            else
                workday++;
        }
        return new WorkPieData(workday, weekend);
    }

    private static LateNightAnalysis AnalyzeLateNight(List<CommitTimestamp> commits, WorkTimeDetectionResult workTime)
    {
        var endHour = Math.Ceiling(workTime.EndHour);
        var evening = 0;
        var lateNight = 0;
        var midnight = 0;
        var dawn = 0;

        foreach (var c in commits)
        {
            var h = c.Hour;
            if (h >= endHour && h < 21) evening++;
            else if (h >= 21 && h < 23) lateNight++;
            else if (h >= 23) midnight++;
            else if (h < 6) dawn++;
        }

        var workdayCommits = commits.Where(c => c.DayOfWeek != DayOfWeek.Saturday && c.DayOfWeek != DayOfWeek.Sunday).ToList();
        var workDays = workdayCommits.Select(c => c.Date).Distinct().Count();
        var midnightDays = commits.Where(c => c.Hour >= 23 || c.Hour < 6).Select(c => c.Date).Distinct().Count();
        var rate = workDays > 0 ? (double)midnightDays / workDays * 100 : 0;

        return new LateNightAnalysis
        {
            EveningCommits = evening,
            LateNightCommits = lateNight,
            MidnightCommits = midnight,
            DawnCommits = dawn,
            MidnightRate = rate
        };
    }

    private static int Calculate996Index(WorkPieData hourPie, WorkPieData weekPie, List<TimeCount> hourData)
    {
        var y = hourPie.WorkCount;
        var x = hourPie.OvertimeCount;
        var m = weekPie.WorkCount;
        var n = weekPie.OvertimeCount;

        var totalCount = y + x;
        if (totalCount == 0) return 0;

        var overTimeAmendCount = (m + n) > 0 ? x + (y * n) / (m + n) : x;
        var overTimeRadio = (int)Math.Ceiling((double)overTimeAmendCount / totalCount * 100);

        return overTimeRadio * 3;
    }

    private static double ComputeOvertimeRatio(WorkPieData hourPie, WorkPieData weekPie)
    {
        var y = hourPie.WorkCount;
        var x = hourPie.OvertimeCount;
        var m = weekPie.WorkCount;
        var n = weekPie.OvertimeCount;
        var total = y + x;
        if (total == 0) return 0;
        var amend = (m + n) > 0 ? x + (y * n) / (m + n) : x;
        return Math.Ceiling((double)amend / total * 100);
    }

    private record CommitTimestamp(int Hour, DayOfWeek DayOfWeek, string Date, int MinutesFromMidnight)
    {
        public static CommitTimestamp? FromIso(string iso)
        {
            if (!DateTimeOffset.TryParse(iso, out var dto))
                return null;

            var local = dto.DateTime;
            var hour = local.Hour;
            var minute = local.Minute;
            var dow = local.DayOfWeek;
            var date = local.ToString("yyyy-MM-dd");
            return new CommitTimestamp(hour, dow, date, hour * 60 + minute);
        }
    }
}
