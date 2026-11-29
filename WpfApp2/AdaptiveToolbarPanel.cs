using System.Windows;
using System.Windows.Controls;

namespace WpfApp2;

/// <summary>
/// Child 0 = filter area (left); all remaining children = buttons (right).
/// Buttons that don't fit in row 1 move to row 2, left-aligned.
/// The leftmost button moves first; the rightmost stays in row 1 the longest.
/// </summary>
public class AdaptiveToolbarPanel : Panel
{
    // ---------- Properties ----------

    public static readonly DependencyProperty SpacingProperty =
        DependencyProperty.Register(nameof(Spacing), typeof(double), typeof(AdaptiveToolbarPanel),
            new FrameworkPropertyMetadata(6.0, FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static readonly DependencyProperty ItemSpacingProperty =
        DependencyProperty.Register(nameof(ItemSpacing), typeof(double), typeof(AdaptiveToolbarPanel),
            new FrameworkPropertyMetadata(6.0, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>Set by the panel and inherited by all descendants (for style triggers).</summary>
    public static readonly DependencyProperty IsCompactProperty =
        DependencyProperty.RegisterAttached("IsCompact", typeof(bool), typeof(AdaptiveToolbarPanel),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits));

    public static bool GetIsCompact(DependencyObject d) => (bool)d.GetValue(IsCompactProperty);
    public static void SetIsCompact(DependencyObject d, bool value) => d.SetValue(IsCompactProperty, value);

    public double Spacing
    {
        get => (double)GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    public double ItemSpacing
    {
        get => (double)GetValue(ItemSpacingProperty);
        set => SetValue(ItemSpacingProperty, value);
    }

    // ---------- Layout State ----------

    private int _split;            // Index of the first button in row 1
    private double _row1H, _row2H, _row2W;
    private double _fullRow2W;     // Width of row 2 with text, saved when switching to compact mode

    // ---------- Measure ----------

    protected override Size MeasureOverride(Size availableSize)
    {
        if (InternalChildren.Count == 0) return new Size();

        Size result = MeasureLayout(availableSize);
        bool compact = GetIsCompact(this);

        if (!compact && _row2W > availableSize.Width)
        {
            // Row 2 no longer fits -> icons only
            _fullRow2W = _row2W;
            SetIsCompact(this, true);
            result = MeasureLayout(availableSize);
        }
        else if (compact && availableSize.Width >= _fullRow2W)
        {
            // Enough space again -> show text
            SetIsCompact(this, false);
            result = MeasureLayout(availableSize);
        }

        return result;
    }

    private Size MeasureLayout(Size availableSize)
    {
        int n = InternalChildren.Count;
        var inf = new Size(double.PositiveInfinity, double.PositiveInfinity);
        foreach (UIElement child in InternalChildren)
            child.Measure(inf);

        Size filter = InternalChildren[0].DesiredSize;

        // Fill row 1 from the right
        double used = filter.Width + Spacing;
        bool first = true;
        _split = n;
        for (int i = n - 1; i >= 1; i--)
        {
            double add = InternalChildren[i].DesiredSize.Width + (first ? 0 : ItemSpacing);
            if (used + add > availableSize.Width) break;
            used += add;
            first = false;
            _split = i;
        }
        if (_split == n) used -= Spacing;

        _row1H = filter.Height;
        for (int i = _split; i < n; i++)
            _row1H = Math.Max(_row1H, InternalChildren[i].DesiredSize.Height);

        _row2H = 0;
        _row2W = 0;
        for (int i = 1; i < _split; i++)
        {
            Size s = InternalChildren[i].DesiredSize;
            _row2W += s.Width + (i > 1 ? ItemSpacing : 0);
            _row2H = Math.Max(_row2H, s.Height);
        }

        double height = _row1H + (_split > 1 ? Spacing + _row2H : 0);
        return new Size(Math.Max(used, _row2W), height);
    }

    // ---------- Arrange ----------

    protected override Size ArrangeOverride(Size finalSize)
    {
        int n = InternalChildren.Count;
        if (n == 0) return finalSize;

        UIElement filter = InternalChildren[0];
        Size f = filter.DesiredSize;
        filter.Arrange(new Rect(0, (_row1H - f.Height) / 2, f.Width, f.Height));

        double x = finalSize.Width;
        for (int i = n - 1; i >= _split; i--)
        {
            Size s = InternalChildren[i].DesiredSize;
            x -= s.Width;
            InternalChildren[i].Arrange(new Rect(x, (_row1H - s.Height) / 2, s.Width, s.Height));
            x -= ItemSpacing;
        }

        double y = _row1H + Spacing;
        x = 0;
        for (int i = 1; i < _split; i++)
        {
            Size s = InternalChildren[i].DesiredSize;
            InternalChildren[i].Arrange(new Rect(x, y + (_row2H - s.Height) / 2, s.Width, s.Height));
            x += s.Width + ItemSpacing;
        }

        return finalSize;
    }
}