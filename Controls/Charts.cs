using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using FluentRepoInfo.Models;
using WControl = System.Windows.Controls.Control;
using WColor = System.Windows.Media.Color;
using WBrush = System.Windows.Media.Brush;
using WPen = System.Windows.Media.Pen;
using WPoint = System.Windows.Point;
using WSize = System.Windows.Size;
using WRect = System.Windows.Rect;

namespace FluentRepoInfo.Controls;

public sealed class BarChart : WControl
{
    public static readonly DependencyProperty DataProperty =
        DependencyProperty.Register(nameof(Data), typeof(List<TimeCount>), typeof(BarChart),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty BarColorProperty =
        DependencyProperty.Register(nameof(BarColor), typeof(WColor), typeof(BarChart),
            new FrameworkPropertyMetadata(WColor.FromRgb(96, 156, 255), FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty HighlightColorProperty =
        DependencyProperty.Register(nameof(HighlightColor), typeof(WColor), typeof(BarChart),
            new FrameworkPropertyMetadata(WColor.FromRgb(255, 140, 60), FrameworkPropertyMetadataOptions.AffectsRender));

    public List<TimeCount>? Data
    {
        get => (List<TimeCount>?)GetValue(DataProperty);
        set => SetValue(DataProperty, value);
    }

    public WColor BarColor
    {
        get => (WColor)GetValue(BarColorProperty);
        set => SetValue(BarColorProperty, value);
    }

    public WColor HighlightColor
    {
        get => (WColor)GetValue(HighlightColorProperty);
        set => SetValue(HighlightColorProperty, value);
    }

    private WorkTimeDetectionResult? _workTime;

    public void SetWorkTime(WorkTimeDetectionResult? wt) { _workTime = wt; InvalidateVisual(); }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        var data = Data;
        if (data is null || data.Count == 0) return;

        var w = RenderSize.Width;
        var h = RenderSize.Height;
        if (w < 20 || h < 20) return;

        var isDark = App.IsDarkMode;
        var labelH = 16.0;
        var topPad = 4.0;
        var bottomPad = 2.0;
        var chartH = h - labelH - topPad - bottomPad;
        if (chartH < 10) return;

        var max = Math.Max(data.Max(d => d.Count), 1);
        var barSpacing = 1.5;
        var slotW = w / data.Count;
        var barW = slotW - barSpacing;
        if (barW < 1) barW = 1;

        var gridBrush = isDark
            ? new SolidColorBrush(WColor.FromArgb(30, 255, 255, 255))
            : new SolidColorBrush(WColor.FromArgb(20, 0, 0, 0));

        for (int i = 1; i <= 3; i++)
        {
            var y = topPad + chartH * (1 - i / 4.0);
            dc.DrawLine(new WPen(gridBrush, 0.5), new WPoint(0, y), new WPoint(w, y));
        }

        var barBrush = new SolidColorBrush(BarColor);
        var highlightBrush = new SolidColorBrush(HighlightColor);
        var startH = (int)(_workTime?.StartHour ?? 9);
        var endH = (int)(_workTime?.EndHour ?? 18);

        var labelBrush = isDark
            ? new SolidColorBrush(WColor.FromArgb(160, 200, 200, 200))
            : new SolidColorBrush(WColor.FromArgb(160, 80, 80, 80));
        var typeface = new Typeface("Segoe UI");

        for (int i = 0; i < data.Count; i++)
        {
            var x = i * slotW + barSpacing / 2;
            var barH = (double)data[i].Count / max * chartH;
            var y = topPad + chartH - barH;

            var isOvertime = _workTime is not null && int.TryParse(data[i].Time, out var hour) && (hour < startH || hour >= endH);
            var brush = isOvertime ? highlightBrush : barBrush;

            if (barH >= 1)
            {
                var geo = new RectangleGeometry(new WRect(x, y, barW, barH), 2, 2);
                dc.DrawGeometry(brush, null, geo);
            }

            var showLabel = data.Count <= 8 || (i % 3 == 0) || i == data.Count - 1;
            if (showLabel)
            {
                var label = data[i].Time;
                var ft = new FormattedText(label, System.Globalization.CultureInfo.CurrentCulture,
                    System.Windows.FlowDirection.LeftToRight, typeface, 9, labelBrush, 1.0);
                dc.DrawText(ft, new WPoint(x + barW / 2 - ft.Width / 2, topPad + chartH + 3));
            }
        }
    }

    static BarChart() => DefaultStyleKeyProperty.OverrideMetadata(typeof(BarChart),
        new FrameworkPropertyMetadata(typeof(BarChart)));
}

public sealed class PieChart : WControl
{
    public static readonly DependencyProperty WorkCountProperty =
        DependencyProperty.Register(nameof(WorkCount), typeof(int), typeof(PieChart),
            new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty OvertimeCountProperty =
        DependencyProperty.Register(nameof(OvertimeCount), typeof(int), typeof(PieChart),
            new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty WorkLabelProperty =
        DependencyProperty.Register(nameof(WorkLabel), typeof(string), typeof(PieChart),
            new FrameworkPropertyMetadata("Work", FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty OvertimeLabelProperty =
        DependencyProperty.Register(nameof(OvertimeLabel), typeof(string), typeof(PieChart),
            new FrameworkPropertyMetadata("Overtime", FrameworkPropertyMetadataOptions.AffectsRender));

    public int WorkCount { get => (int)GetValue(WorkCountProperty); set => SetValue(WorkCountProperty, value); }
    public int OvertimeCount { get => (int)GetValue(OvertimeCountProperty); set => SetValue(OvertimeCountProperty, value); }
    public string WorkLabel { get => (string)GetValue(WorkLabelProperty); set => SetValue(WorkLabelProperty, value); }
    public string OvertimeLabel { get => (string)GetValue(OvertimeLabelProperty); set => SetValue(OvertimeLabelProperty, value); }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        var total = WorkCount + OvertimeCount;
        if (total == 0) return;

        var w = RenderSize.Width;
        var h = RenderSize.Height;
        if (w < 40 || h < 20) return;

        var isDark = App.IsDarkMode;
        var labelBrush = isDark
            ? new SolidColorBrush(WColor.FromArgb(220, 220, 220, 220))
            : new SolidColorBrush(WColor.FromArgb(200, 30, 30, 30));
        var valueBrush = isDark
            ? System.Windows.Media.Brushes.White
            : System.Windows.Media.Brushes.Black;
        var typeface = new Typeface("Segoe UI");
        var typefaceBold = new Typeface("Segoe UI");

        var workColor = WColor.FromRgb(96, 156, 255);
        var overtimeColor = WColor.FromRgb(255, 140, 60);
        var workBrush = new SolidColorBrush(workColor);
        var otBrush = new SolidColorBrush(overtimeColor);

        var outlinePen = new WPen(isDark
            ? new SolidColorBrush(WColor.FromArgb(80, 0, 0, 0))
            : new SolidColorBrush(WColor.FromArgb(60, 255, 255, 255)), 1.5);

        var workPct = (double)WorkCount / total;
        var otPct = (double)OvertimeCount / total;

        var pieSize = Math.Min(h, w * 0.5);
        if (pieSize < 20) pieSize = 20;
        var r = pieSize / 2 - 2;
        if (r < 8) r = 8;
        var innerR = r * 0.52;

        var cx = r + 4;
        var cy = h / 2;

        var workAngle = workPct * 360;
        var otAngle = otPct * 360;

        if (workAngle >= 359.5 || otAngle >= 359.5)
        {
            var solidBrush = workAngle >= 359.5 ? workBrush : otBrush;
            var outer = new EllipseGeometry(new WPoint(cx, cy), r, r);
            var inner = new EllipseGeometry(new WPoint(cx, cy), innerR, innerR);
            var combined = new CombinedGeometry(GeometryCombineMode.Exclude, outer, inner);
            dc.DrawGeometry(solidBrush, null, combined);
        }
        else
        {
            var gap = 1.5;
            dc.DrawDonutSlice(workBrush, null, cx, cy, r, innerR, -90 + gap / 2, workAngle - gap);
            dc.DrawDonutSlice(otBrush, null, cx, cy, r, innerR, -90 + workAngle + gap / 2, otAngle - gap);
        }

        var centerFt = new FormattedText($"{workPct * 100:F0}%",
            System.Globalization.CultureInfo.CurrentCulture,
            System.Windows.FlowDirection.LeftToRight, typefaceBold, 13, valueBrush, 1.0);
        dc.DrawText(centerFt, new WPoint(cx - centerFt.Width / 2, cy - centerFt.Height / 2));

        var legendX = cx + r + 12;
        var legendW = w - legendX;
        if (legendW < 30) legendW = 30;

        var workPctStr = $"{WorkCount} ({workPct * 100:F0}%)";
        var otPctStr = $"{OvertimeCount} ({otPct * 100:F0}%)";

        var labelFt = new FormattedText(WorkLabel, System.Globalization.CultureInfo.CurrentCulture,
            System.Windows.FlowDirection.LeftToRight, typeface, 10, labelBrush, 1.0);
        var valFt = new FormattedText(workPctStr, System.Globalization.CultureInfo.CurrentCulture,
            System.Windows.FlowDirection.LeftToRight, typeface, 10, valueBrush, 1.0);

        var itemH = Math.Max(labelFt.Height + valFt.Height + 6, 28);
        var startY = cy - itemH + 2;

        dc.DrawRectangle(workBrush, null, new WRect(legendX, startY, 8, 8));
        dc.DrawText(labelFt, new WPoint(legendX + 14, startY - 1));
        dc.DrawText(valFt, new WPoint(legendX + 14, startY + labelFt.Height + 1));

        var otLabelFt = new FormattedText(OvertimeLabel, System.Globalization.CultureInfo.CurrentCulture,
            System.Windows.FlowDirection.LeftToRight, typeface, 10, labelBrush, 1.0);
        var otValFt = new FormattedText(otPctStr, System.Globalization.CultureInfo.CurrentCulture,
            System.Windows.FlowDirection.LeftToRight, typeface, 10, valueBrush, 1.0);

        var otStartY = startY + itemH + 4;
        dc.DrawRectangle(otBrush, null, new WRect(legendX, otStartY, 8, 8));
        dc.DrawText(otLabelFt, new WPoint(legendX + 14, otStartY - 1));
        dc.DrawText(otValFt, new WPoint(legendX + 14, otStartY + otLabelFt.Height + 1));
    }

    static PieChart() => DefaultStyleKeyProperty.OverrideMetadata(typeof(PieChart),
        new FrameworkPropertyMetadata(typeof(PieChart)));
}

public sealed class HeatmapChart : WControl
{
    public static readonly DependencyProperty CellsProperty =
        DependencyProperty.Register(nameof(Cells), typeof(List<HeatmapDayCell>), typeof(HeatmapChart),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ModeProperty =
        DependencyProperty.Register(nameof(Mode), typeof(HeatmapMode), typeof(HeatmapChart),
            new FrameworkPropertyMetadata(HeatmapMode.Commits, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty MaxValueProperty =
        DependencyProperty.Register(nameof(MaxValue), typeof(int), typeof(HeatmapChart),
            new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsRender));

    public List<HeatmapDayCell>? Cells
    {
        get => (List<HeatmapDayCell>?)GetValue(CellsProperty);
        set => SetValue(CellsProperty, value);
    }

    public HeatmapMode Mode
    {
        get => (HeatmapMode)GetValue(ModeProperty);
        set => SetValue(ModeProperty, value);
    }

    public int MaxValue
    {
        get => (int)GetValue(MaxValueProperty);
        set => SetValue(MaxValueProperty, value);
    }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        var cells = Cells;
        if (cells is null || cells.Count == 0) return;

        var w = RenderSize.Width;
        var h = RenderSize.Height;
        if (w < 80 || h < 40) return;

        var isDark = App.IsDarkMode;
        var maxVal = Math.Max(MaxValue, 1);
        var typeface = new Typeface("Segoe UI");

        var dayLabelW = 28.0;
        var monthLabelH = 16.0;
        var cellSize = 11.0;
        var cellGap = 2.0;
        var cellStep = cellSize + cellGap;

        var totalWeeks = cells.Max(c => c.WeekIndex) + 1;
        var gridW = totalWeeks * cellStep;
        var gridH = 7 * cellStep;

        var availW = w - dayLabelW - 8;
        var availH = h - monthLabelH - 4;
        if (availW < gridW || availH < gridH)
        {
            cellSize = Math.Min((availW - (totalWeeks - 1) * cellGap) / totalWeeks,
                                (availH - 6 * cellGap) / 7);
            if (cellSize < 4) cellSize = 4;
            cellStep = cellSize + cellGap;
            gridW = totalWeeks * cellStep;
            gridH = 7 * cellStep;
        }

        var offsetX = dayLabelW;
        var offsetY = monthLabelH;

        var emptyBrush = isDark
            ? new SolidColorBrush(WColor.FromArgb(28, 200, 200, 200))
            : new SolidColorBrush(WColor.FromArgb(22, 0, 0, 0));

        var labelBrush = isDark
            ? new SolidColorBrush(WColor.FromArgb(160, 200, 200, 200))
            : new SolidColorBrush(WColor.FromArgb(160, 80, 80, 80));

        var dayLabels = new[] { "", "Mon", "", "Wed", "", "Fri", "" };
        for (int row = 0; row < 7; row++)
        {
            if (string.IsNullOrEmpty(dayLabels[row])) continue;
            var ft = new FormattedText(dayLabels[row],
                System.Globalization.CultureInfo.CurrentCulture,
                System.Windows.FlowDirection.LeftToRight, typeface, 9, labelBrush, 1.0);
            dc.DrawText(ft, new WPoint(offsetX - ft.Width - 4,
                offsetY + row * cellStep + (cellSize - ft.Height) / 2));
        }

        var months = new[] { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" };
        var drawnMonths = new HashSet<int>();
        var yearStart = cells[0].Date;

        foreach (var cell in cells)
        {
            var month = cell.Date.Month;
            if (!drawnMonths.Contains(month) && cell.DayOfWeekIndex == 0)
            {
                drawnMonths.Add(month);
                var ft = new FormattedText(months[month - 1],
                    System.Globalization.CultureInfo.CurrentCulture,
                    System.Windows.FlowDirection.LeftToRight, typeface, 9, labelBrush, 1.0);
                dc.DrawText(ft, new WPoint(offsetX + cell.WeekIndex * cellStep,
                    offsetY - ft.Height - 2));
            }
        }

        foreach (var cell in cells)
        {
            var x = offsetX + cell.WeekIndex * cellStep;
            var y = offsetY + cell.DayOfWeekIndex * cellStep;
            var value = cell.GetValue(Mode);

            var brush = value == 0 ? emptyBrush
                : new SolidColorBrush(GetHeatColor(value, maxVal, isDark));

            var geo = new RectangleGeometry(new WRect(x, y, cellSize, cellSize), 1.5, 1.5);
            dc.DrawGeometry(brush, null, geo);
        }

        var legendX = offsetX + totalWeeks * cellStep - 5 * (cellSize + cellGap + 4);
        var legendY = offsetY + 7 * cellStep + 6;
        if (legendY + cellSize > h) legendY = offsetY - cellSize - cellGap - 2;

        var lessFt = new FormattedText(isDark ? "Less" : "Less",
            System.Globalization.CultureInfo.CurrentCulture,
            System.Windows.FlowDirection.LeftToRight, typeface, 9, labelBrush, 1.0);
        var moreFt = new FormattedText(isDark ? "More" : "More",
            System.Globalization.CultureInfo.CurrentCulture,
            System.Windows.FlowDirection.LeftToRight, typeface, 9, labelBrush, 1.0);

        dc.DrawText(lessFt, new WPoint(legendX - lessFt.Width - 4, legendY + (cellSize - lessFt.Height) / 2));

        for (int i = 0; i < 5; i++)
        {
            var lx = legendX + i * (cellSize + cellGap + 4);
            var levelVal = i switch { 0 => 0, _ => (int)(maxVal * i / 4.0) };
            var lbrush = levelVal == 0 ? emptyBrush
                : new SolidColorBrush(GetHeatColor(levelVal, maxVal, isDark));
            dc.DrawRectangle(lbrush, null, new WRect(lx, legendY, cellSize, cellSize));
        }

        dc.DrawText(moreFt, new WPoint(legendX + 5 * (cellSize + cellGap + 4) + 4, legendY + (cellSize - moreFt.Height) / 2));
    }

    private static WColor GetHeatColor(int value, int maxVal, bool isDark)
    {
        if (value <= 0) return isDark ? WColor.FromArgb(28, 200, 200, 200) : WColor.FromArgb(22, 0, 0, 0);

        var ratio = Math.Min((double)value / maxVal, 1.0);
        var level = ratio switch
        {
            <= 0.25 => 1,
            <= 0.5 => 2,
            <= 0.75 => 3,
            _ => 4
        };

        return (isDark, level) switch
        {
            (true, 1) => WColor.FromRgb(14, 68, 41),
            (true, 2) => WColor.FromRgb(0, 109, 50),
            (true, 3) => WColor.FromRgb(38, 166, 65),
            (true, 4) => WColor.FromRgb(57, 211, 83),
            (false, 1) => WColor.FromRgb(223, 241, 225),
            (false, 2) => WColor.FromRgb(154, 212, 158),
            (false, 3) => WColor.FromRgb(64, 160, 64),
            (false, 4) => WColor.FromRgb(30, 106, 30),
            _ => WColor.FromRgb(96, 156, 255)
        };
    }

    static HeatmapChart() => DefaultStyleKeyProperty.OverrideMetadata(typeof(HeatmapChart),
        new FrameworkPropertyMetadata(typeof(HeatmapChart)));
}

public static class DrawingContextExtensions
{
    public static void DrawPieSlice(this DrawingContext dc, WBrush fill, WPen? pen, double cx, double cy, double r, double startDeg, double sweepDeg)
    {
        if (Math.Abs(sweepDeg) < 0.5) return;

        var startRad = startDeg * Math.PI / 180;
        var endRad = (startDeg + sweepDeg) * Math.PI / 180;

        var p1 = new WPoint(cx + r * Math.Cos(startRad), cy + r * Math.Sin(startRad));
        var p2 = new WPoint(cx + r * Math.Cos(endRad), cy + r * Math.Sin(endRad));
        var center = new WPoint(cx, cy);

        var isLarge = Math.Abs(sweepDeg) > 180;
        var seg = new PathFigure { StartPoint = center };
        seg.Segments.Add(new LineSegment(p1, true));
        seg.Segments.Add(new ArcSegment(p2, new WSize(r, r), 0, isLarge, SweepDirection.Clockwise, true));
        seg.Segments.Add(new LineSegment(center, true));

        var geo = new PathGeometry(new List<PathFigure> { seg });
        dc.DrawGeometry(fill, pen, geo);
    }

    public static void DrawDonutSlice(this DrawingContext dc, WBrush fill, WPen? pen, double cx, double cy, double outerR, double innerR, double startDeg, double sweepDeg)
    {
        if (Math.Abs(sweepDeg) < 0.5) return;
        if (outerR <= innerR) return;

        if (Math.Abs(sweepDeg) >= 359.9)
        {
            dc.DrawDonutSlice(fill, pen, cx, cy, outerR, innerR, startDeg, sweepDeg / 2);
            dc.DrawDonutSlice(fill, pen, cx, cy, outerR, innerR, startDeg + sweepDeg / 2, sweepDeg / 2);
            return;
        }

        var startRad = startDeg * Math.PI / 180;
        var endRad = (startDeg + sweepDeg) * Math.PI / 180;

        var op1 = new WPoint(cx + outerR * Math.Cos(startRad), cy + outerR * Math.Sin(startRad));
        var op2 = new WPoint(cx + outerR * Math.Cos(endRad), cy + outerR * Math.Sin(endRad));
        var ip1 = new WPoint(cx + innerR * Math.Cos(endRad), cy + innerR * Math.Sin(endRad));
        var ip2 = new WPoint(cx + innerR * Math.Cos(startRad), cy + innerR * Math.Sin(startRad));

        var isLarge = Math.Abs(sweepDeg) > 180;

        var seg = new PathFigure { StartPoint = op1, IsClosed = true };
        seg.Segments.Add(new ArcSegment(op2, new WSize(outerR, outerR), 0, isLarge, SweepDirection.Clockwise, true));
        seg.Segments.Add(new LineSegment(ip1, true));
        seg.Segments.Add(new ArcSegment(ip2, new WSize(innerR, innerR), 0, isLarge, SweepDirection.Counterclockwise, true));

        var geo = new PathGeometry(new List<PathFigure> { seg });
        dc.DrawGeometry(fill, pen, geo);
    }
}
