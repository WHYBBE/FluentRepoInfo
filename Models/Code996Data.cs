namespace FluentRepoInfo.Models;

public record Code996Result
{
    public int Index996 { get; init; }
    public double OvertimeRatio { get; init; }
    public string DescriptionKey { get; init; } = "ideal";
    public bool IsStandard { get; init; }
    public int TotalCommits { get; init; }

    public WorkTimeDetectionResult? WorkTime { get; init; }

    public List<TimeCount> HourData { get; init; } = [];
    public List<TimeCount> DayData { get; init; } = [];
    public WorkPieData WorkHourPie { get; init; } = new();
    public WorkPieData WorkWeekPie { get; init; } = new();

    public LateNightAnalysis LateNight { get; init; } = new();
}

public record WorkTimeDetectionResult
{
    public double StartHour { get; init; }
    public double EndHour { get; init; }
    public double Confidence { get; init; }
    public string Method { get; init; } = "default";
}

public record TimeCount(string Time, int Count);

public record WorkPieData(int WorkCount = 0, int OvertimeCount = 0);

public record LateNightAnalysis
{
    public int EveningCommits { get; init; }
    public int LateNightCommits { get; init; }
    public int MidnightCommits { get; init; }
    public int DawnCommits { get; init; }
    public double MidnightRate { get; init; }
}

public record IndexDescription(string Key, string EnLabel, string ZhLabel, int Min, int Max);

public static class Index996Descriptions
{
    public static readonly IndexDescription[] All =
    [
        new("ideal", "No overtime — enviable!", "没有加班 — 令人羡慕！", 0, 0),
        new("healthy", "Very little overtime", "加班很少，很健康", 1, 21),
        new("ok", "Occasional overtime", "偶尔加班，可以接受", 22, 48),
        new("poor", "Noticeable overtime culture", "加班明显，需要注意", 49, 63),
        new("bad", "Close to 996 schedule", "接近 996 工作制", 64, 100),
        new("veryBad", "Severe overtime", "严重加班", 101, 130),
        new("extreme", "Extreme overtime culture", "极端加班文化", 131, int.MaxValue),
    ];

    public static string GetKey(int index996)
    {
        foreach (var d in All)
            if (index996 >= d.Min && index996 <= d.Max) return d.Key;
        return "extreme";
    }

    public static string GetLabel(string key, bool isZh)
    {
        var d = All.FirstOrDefault(d => d.Key == key);
        return d is null ? key : isZh ? d.ZhLabel : d.EnLabel;
    }
}
