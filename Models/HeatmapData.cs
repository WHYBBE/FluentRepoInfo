namespace FluentRepoInfo.Models;

public enum HeatmapMode { Commits, LineChanges }

public record HeatmapDayCell
{
    public required DateOnly Date { get; init; }
    public int DayOfWeekIndex { get; init; }
    public int WeekIndex { get; init; }
    public int CommitCount { get; init; }
    public int LinesAdded { get; init; }
    public int LinesDeleted { get; init; }
    public int TotalChanges => LinesAdded + LinesDeleted;
    public int GetValue(HeatmapMode mode) => mode == HeatmapMode.LineChanges ? TotalChanges : CommitCount;
}

public record HeatmapResult
{
    public List<HeatmapDayCell> Cells { get; init; } = [];
    public int MaxCommits { get; init; }
    public int MaxLineChanges { get; init; }
    public DateOnly StartDate { get; init; }
    public DateOnly EndDate { get; init; }
    public int TotalWeeks { get; init; }
    public int TotalCommits { get; init; }
    public int TotalLinesAdded { get; init; }
    public int TotalLinesDeleted { get; init; }
}
