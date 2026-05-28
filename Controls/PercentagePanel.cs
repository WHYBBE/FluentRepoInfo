using WSize = System.Windows.Size;

namespace FluentRepoInfo;

public class PercentagePanel : System.Windows.Controls.Panel
{
    protected override WSize MeasureOverride(WSize availableSize)
    {
        double totalPct = 0;
        foreach (System.Windows.FrameworkElement child in InternalChildren)
        {
            child.Measure(new WSize(double.PositiveInfinity, availableSize.Height));
            if (child.DataContext is ViewModels.LanguageBarSegment seg)
                totalPct += seg.Percentage;
        }
        if (totalPct <= 0) return base.MeasureOverride(availableSize);
        return new WSize(availableSize.Width, 8);
    }

    protected override WSize ArrangeOverride(WSize finalSize)
    {
        double totalPct = 0;
        foreach (System.Windows.FrameworkElement child in InternalChildren)
        {
            if (child.DataContext is ViewModels.LanguageBarSegment seg)
                totalPct += seg.Percentage;
        }
        if (totalPct <= 0) return finalSize;

        double x = 0;
        int i = 0;
        for (; i < InternalChildren.Count; i++)
        {
            var child = (System.Windows.FrameworkElement)InternalChildren[i];
            if (child.DataContext is not ViewModels.LanguageBarSegment seg) continue;
            var w = Math.Max(seg.Percentage / totalPct * finalSize.Width, 1);
            var isFirst = x < 0.5;
            var isLast = i == InternalChildren.Count - 1;
            child.Arrange(new System.Windows.Rect(x, 0, w, finalSize.Height));
            if (child is System.Windows.Controls.Border border)
                border.CornerRadius = new System.Windows.CornerRadius(isFirst ? 4 : 0, isLast ? 4 : 0, isLast ? 4 : 0, isFirst ? 4 : 0);
            x += w;
        }
        return finalSize;
    }
}
