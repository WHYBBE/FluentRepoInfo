using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace FluentRepoInfo.Services;

public enum AppLanguage { EN, ZH }
public enum AppTheme { System, Light, Dark }

public sealed class Loc : INotifyPropertyChanged
{
    private static readonly Lazy<Loc> _instance = new(() => new Loc());
    public static Loc Instance => _instance.Value;

    private AppLanguage _current = AppLanguage.EN;

    public AppLanguage Current
    {
        get => _current;
        set
        {
            if (_current == value) return;
            _current = value;
            OnPropertyChanged(nameof(Current));
            OnPropertyChanged("Item[]");
            StringChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public event EventHandler? StringChanged;

    private static readonly Dictionary<string, string[]> Strings = new()
    {
        ["Repositories"] = ["Repositories", "仓库列表"],
        ["AddRepository"] = ["Add repository", "添加仓库"],
        ["Remove"] = ["Remove", "移除"],
        ["Refresh"] = ["Refresh", "刷新"],
        ["Settings"] = ["Settings", "设置"],
        ["DropRepoHere"] = ["Drop repo here", "拖放仓库到此处"],
        ["ToolsNotConfigured"] = ["Tools not configured", "工具未配置"],
        ["SelectRepoToExplore"] = ["Select a repository to explore", "选择一个仓库以查看详情"],
        ["DragOrClickAdd"] = ["Drag a folder or click Add to get started", "拖放文件夹或点击添加按钮开始"],
        ["GitInfo"] = ["Git Info", "Git 信息"],
        ["Languages"] = ["Languages", "语言分布"],
        ["TopAuthors"] = ["Top Authors", "主要贡献者"],
        ["CodeStatistics"] = ["Code Statistics", "代码统计"],
        ["MostChangedFiles"] = ["Most Changed Files", "变更最多的文件"],
        ["Total"] = ["Total", "合计"],
        ["Language"] = ["Language", "语言"],
        ["Code"] = ["Code", "代码"],
        ["Comments"] = ["Comments", "注释"],
        ["Blanks"] = ["Blanks", "空行"],
        ["Branch"] = ["Branch", "分支"],
        ["Tags"] = ["Tags", "标签"],
        ["Head"] = ["Head", "HEAD"],
        ["Version"] = ["Version", "版本"],
        ["Commits"] = ["Commits", "提交"],
        ["Contributors"] = ["Contributors", "贡献者"],
        ["Created"] = ["Created", "创建时间"],
        ["LastChange"] = ["Last Change", "最后变更"],
        ["LinesOfCode"] = ["Lines of Code", "代码行数"],
        ["Size"] = ["Size", "大小"],
        ["Files"] = ["Files", "文件"],
        ["License"] = ["License", "许可证"],
        ["Dependencies"] = ["Dependencies", "依赖"],
        ["URL"] = ["URL", "URL"],
        ["Pending"] = ["Pending", "待提交"],
        ["Changes"] = ["changes", "次变更"],
        ["CommitsLabel"] = ["commits", "次提交"],
        ["PoweredBy"] = ["Powered by ", "基于 "],
        ["And"] = [" & ", " 与 "],
        ["ToolConfiguration"] = ["Tool Configuration", "工具配置"],
        ["UsePathEnvVar"] = ["Use PATH environment variable", "使用 PATH 环境变量"],
        ["Browse"] = ["Browse", "浏览"],
        ["VersionLabel"] = ["Version: ", "版本："],
        ["NotConfigured"] = ["not configured — open Settings", "未配置 — 请打开设置"],
        ["Checking"] = ["Checking...", "检查中..."],
        ["NotFound"] = ["Not found", "未找到"],
        ["NotFoundPleaseInstall"] = ["not found — please install or specify path", "未找到 — 请安装或指定路径"],
        ["SelectTokeiExe"] = ["Select tokei executable", "选择 tokei 可执行文件"],
        ["SelectOnefetchExe"] = ["Select onefetch executable", "选择 onefetch 可执行文件"],
        ["OK"] = ["OK", "确定"],
        ["Cancel"] = ["Cancel", "取消"],
        ["Appearance"] = ["Appearance", "外观"],
        ["Theme"] = ["Theme", "主题"],
        ["ThemeSystem"] = ["System", "跟随系统"],
        ["ThemeLight"] = ["Light", "浅色"],
        ["ThemeDark"] = ["Dark", "深色"],
        ["LanguageLabel"] = ["Language", "语言"],
        ["LangEN"] = ["English", "English"],
        ["LangZH"] = ["中文", "中文"],
        ["Ready"] = ["Ready", "就绪"],
        ["ReposLoaded"] = [" repositories loaded", " 个仓库已加载"],
        ["NotGitRepo"] = ["Not a git repository", "不是 Git 仓库"],
        ["RepoAlreadyAdded"] = ["Repository already added", "仓库已添加"],
        ["Added"] = ["Added ", "已添加 "],
        ["Removed"] = ["Removed ", "已移除 "],
        ["Loading"] = ["Loading ", "加载中 "],
        ["Loaded"] = ["Loaded ", "已加载 "],
        ["SelectGitFolder"] = ["Select a Git repository folder", "选择一个 Git 仓库文件夹"],
        ["Index996"] = ["996 Index", "996 指数"],
        ["OvertimeAnalysis"] = ["Overtime Analysis", "加班分析"],
        ["OvertimeRatio"] = ["Overtime Ratio", "加班占比"],
        ["WorkSchedule"] = ["Work Schedule", "工作制"],
        ["LateNight"] = ["Late Night", "深夜加班"],
        ["HourDistribution"] = ["Commit Distribution by Hour", "按小时提交分布"],
        ["DayDistribution"] = ["Commit Distribution by Day", "按天提交分布"],
        ["WorkOvertimeRatio"] = ["Work / Overtime (by Hour)", "工作 / 加班（按时）"],
        ["WeekdayWeekendRatio"] = ["Weekday / Weekend", "工作日 / 周末"],
        ["Work"] = ["Work", "工作"],
        ["Overtime"] = ["Overtime", "加班"],
        ["Weekday"] = ["Weekday", "工作日"],
        ["Weekend"] = ["Weekend", "周末"],
        ["Evening"] = ["Evening", "晚间"],
        ["LateNightLabel"] = ["Late Night", "深夜"],
        ["Midnight"] = ["Midnight", "午夜"],
        ["Dawn"] = ["Dawn", "凌晨"],
        ["Ideal"] = ["No overtime — enviable!", "没有加班 — 令人羡慕！"],
        ["Healthy"] = ["Very little overtime", "加班很少，很健康"],
        ["Ok"] = ["Occasional overtime", "偶尔加班，可以接受"],
        ["Poor"] = ["Noticeable overtime culture", "加班明显，需要注意"],
        ["Bad"] = ["Close to 996 schedule", "接近 996 工作制"],
        ["VeryBad"] = ["Severe overtime", "严重加班"],
        ["Extreme"] = ["Extreme overtime culture", "极端加班文化"],
        ["DaysPerWeek"] = ["{0} days/week", "一周{0}天"],
        ["Detected"] = ["Detected", "检测到"],
        ["Confidence"] = ["Confidence", "置信度"],
        ["MidnightRate"] = ["Midnight Rate", "午夜加班率"],
        ["OvertimeHours"] = ["Overtime commits after {0}:00", "{0}:00 后加班提交数"],
        ["AutoDetectWorkHours"] = ["Auto-detect work hours", "自动检测工作时间"],
        ["WorkStart"] = ["Start", "上班"],
        ["WorkEnd"] = ["End", "下班"],
        ["ContributionHeatmap"] = ["Contribution Heatmap", "贡献热力图"],
        ["CommitHeatmap"] = ["Commit Heatmap", "提交热力图"],
        ["LineChangesHeatmap"] = ["Line Changes Heatmap", "行变更热力图"],
        ["ShowCommitHeatmap"] = ["Show commit heatmap", "显示提交热力图"],
        ["ShowLineChangesHeatmap"] = ["Show line changes heatmap", "显示行变更热力图"],
        ["Show996Index"] = ["Show 996 index", "显示 996 指数"],
        ["WeeksLabel"] = [" weeks", " 周"],
        ["CommitsIn"] = [" commits in ", " 次提交于 "],
        ["LinesIn"] = [" lines in ", " 行变更于 "],
    };

    public string this[string key] => Get(key);

    public string Get(string key)
    {
        if (!Strings.TryGetValue(key, out var values)) return key;
        return _current == AppLanguage.ZH ? values[1] : values[0];
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? n = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));
}
