using System.Windows;
using System.Windows.Controls;

namespace WpfApp2
{
    /// <summary>
    /// A toolbar panel that adapts to the available width.
    /// <para>
    /// Child 0 is the filter area (e.g. a TextBox with CheckBoxes) and is always placed
    /// at the top left. All further children are buttons, in the order in which they
    /// appear from left to right.
    /// </para>
    /// <para>
    /// Layout stages when the available width shrinks:
    /// <list type="number">
    /// <item>All buttons are placed right-aligned in row 1 next to the filter area.</item>
    /// <item>Buttons that no longer fit wrap one by one to row 2, starting with the
    /// leftmost button. The rightmost button stays in row 1 the longest.</item>
    /// <item>If row 2 does not fit either, the panel switches to compact mode
    /// (<see cref="IsCompactProperty"/>), so styles can hide the button texts.</item>
    /// </list>
    /// </para>
    /// </summary>
    public class AdaptiveToolbarPanel : Panel
    {
        #region Dependency properties

        public static readonly DependencyProperty SpacingProperty =
            DependencyProperty.Register(nameof(Spacing), typeof(double), typeof(AdaptiveToolbarPanel),
                new FrameworkPropertyMetadata(6.0, FrameworkPropertyMetadataOptions.AffectsMeasure));

        public static readonly DependencyProperty ItemSpacingProperty =
            DependencyProperty.Register(nameof(ItemSpacing), typeof(double), typeof(AdaptiveToolbarPanel),
                new FrameworkPropertyMetadata(6.0, FrameworkPropertyMetadataOptions.AffectsMeasure));

        public static readonly DependencyProperty WrappedAlignmentProperty =
            DependencyProperty.Register(nameof(WrappedAlignment), typeof(HorizontalAlignment),
                typeof(AdaptiveToolbarPanel),
                new FrameworkPropertyMetadata(HorizontalAlignment.Right,
                    FrameworkPropertyMetadataOptions.AffectsArrange));

        /// <summary>
        /// Set by the panel itself and inherited by all descendants, so that style
        /// triggers can react to it (e.g. hide button texts and show icons only).
        /// Intentionally registered without AffectsMeasure, because the panel sets it
        /// during measure; otherwise it would trigger itself endlessly.
        /// </summary>
        public static readonly DependencyProperty IsCompactProperty =
            DependencyProperty.RegisterAttached("IsCompact", typeof(bool), typeof(AdaptiveToolbarPanel),
                new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits));

        /// <summary>Gets whether the toolbar is in compact (icons only) mode.</summary>
        public static bool GetIsCompact(DependencyObject d) => (bool)d.GetValue(IsCompactProperty);

        /// <summary>Sets whether the toolbar is in compact (icons only) mode.</summary>
        public static void SetIsCompact(DependencyObject d, bool value) => d.SetValue(IsCompactProperty, value);

        /// <summary>
        /// Distance between the filter area and the buttons, and between row 1 and row 2.
        /// </summary>
        public double Spacing
        {
            get => (double)GetValue(SpacingProperty);
            set => SetValue(SpacingProperty, value);
        }

        /// <summary>Distance between the buttons.</summary>
        public double ItemSpacing
        {
            get => (double)GetValue(ItemSpacingProperty);
            set => SetValue(ItemSpacingProperty, value);
        }

        /// <summary>
        /// Horizontal alignment of the buttons that wrap to row 2.
        /// <see cref="HorizontalAlignment.Right"/> aligns them with the right edge (default),
        /// <see cref="HorizontalAlignment.Left"/> aligns them below the filter area,
        /// <see cref="HorizontalAlignment.Center"/> centers them.
        /// </summary>
        public HorizontalAlignment WrappedAlignment
        {
            get => (HorizontalAlignment)GetValue(WrappedAlignmentProperty);
            set => SetValue(WrappedAlignmentProperty, value);
        }

        #endregion

        #region Layout state

        /// <summary>Index of the first button that stays in row 1. Buttons with a lower index are in row 2.</summary>
        private int _split;

        private double _row1H;
        private double _row2H;
        private double _row2W;

        /// <summary>
        /// Width of row 2 including button texts, remembered when switching to compact mode.
        /// Needed to decide when to switch back, because in compact mode the buttons
        /// can no longer be measured with their texts.
        /// </summary>
        private double _fullRow2W;

        #endregion

        #region Measure

        /// <summary>
        /// Measures all children at their natural size and decides the layout:
        /// buttons are placed in row 1 from right to left as long as they fit next
        /// to the filter area; remaining buttons wrap to row 2. If row 2 still does
        /// not fit, the panel switches to compact mode (<see cref="IsCompactProperty"/>)
        /// so that buttons show icons only.
        /// </summary>
        /// <param name="availableSize">The space available from the parent.</param>
        /// <returns>The size this panel needs to display all its children.</returns>
        protected override Size MeasureOverride(Size availableSize)
        {
            if (InternalChildren.Count == 0)
            {
                return new Size();
            }

            Size result = MeasureLayout(availableSize);
            bool compact = GetIsCompact(this);

            if (!compact && _row2W > availableSize.Width)
            {
                // Row 2 does not fit -> icons only
                _fullRow2W = _row2W;
                SetIsCompact(this, true);
                result = MeasureLayout(availableSize);
            }
            else if (compact && availableSize.Width >= _fullRow2W)
            {
                // Enough space again -> show texts
                SetIsCompact(this, false);
                result = MeasureLayout(availableSize);
            }

            return result;
        }

        /// <summary>
        /// Performs the actual layout calculation without changing the compact mode.
        /// Measures all children with unlimited space so they keep their natural size,
        /// then fills row 1 from right to left with as many buttons as fit next to the
        /// filter area (child 0). Buttons that do not fit wrap to row 2 in their original
        /// order. Stores the result in <c>_split</c>, the row heights and the width of row 2
        /// for use by <see cref="MeasureOverride"/> and <see cref="ArrangeOverride"/>.
        /// </summary>
        /// <param name="availableSize">The space available from the parent.</param>
        /// <returns>The size required for the calculated one- or two-row layout.</returns>
        private Size MeasureLayout(Size availableSize)
        {
            int n = InternalChildren.Count;
            var unlimited = new Size(double.PositiveInfinity, double.PositiveInfinity);

            foreach (UIElement child in InternalChildren)
            {
                child.Measure(unlimited);
            }

            Size filter = InternalChildren[0].DesiredSize;

            // Fill row 1 from right to left
            double used = filter.Width + Spacing;
            bool first = true;
            _split = n;

            for (int i = n - 1; i >= 1; i--)
            {
                double add = InternalChildren[i].DesiredSize.Width + (first ? 0 : ItemSpacing);
                if (used + add > availableSize.Width)
                {  
                    // never true if available.Width is infinite
                    break;
                }

                used += add;
                first = false;
                _split = i;
            }

            if (_split == n)
            {                
                // no buttons in row 1
                used -= Spacing;

            }
            // Height of row 1
            _row1H = filter.Height;
            for (int i = _split; i < n; i++)
            {
                _row1H = Math.Max(_row1H, InternalChildren[i].DesiredSize.Height);
            }

            // Height and width of row 2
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

        #endregion

        #region Arrange

        /// <summary>
        /// Positions the children based on the layout calculated during measure.
        /// The filter area (child 0) is placed at the top left. Buttons in row 1 are
        /// right-aligned; buttons in row 2 are aligned according to
        /// <see cref="WrappedAlignment"/> (right-aligned by default).
        /// All children are arranged at their desired size and vertically centered
        /// within their row; none of them are stretched.
        /// </summary>
        /// <param name="finalSize">The final size assigned to this panel by its parent.</param>
        /// <returns>The size actually used by this panel.</returns>
        protected override Size ArrangeOverride(Size finalSize)
        {
            int n = InternalChildren.Count;
            if (n == 0)
            {
                return finalSize;
            }

            // Row 1: filter area at the top left
            UIElement filter = InternalChildren[0];
            Size f = filter.DesiredSize;
            filter.Arrange(new Rect(0, (_row1H - f.Height) / 2, f.Width, f.Height));

            // Row 1: buttons right-aligned, placed from right to left
            double x = finalSize.Width;
            for (int i = n - 1; i >= _split; i--)
            {
                Size s = InternalChildren[i].DesiredSize;
                x -= s.Width;
                InternalChildren[i].Arrange(new Rect(x, (_row1H - s.Height) / 2, s.Width, s.Height));
                x -= ItemSpacing;
            }

            // Row 2: wrapped buttons, in their original order
            double y = _row1H + Spacing;
            x = WrappedAlignment switch
            {
                HorizontalAlignment.Left => 0,
                HorizontalAlignment.Center => Math.Max(0, (finalSize.Width - _row2W) / 2),
                _ => Math.Max(0, finalSize.Width - _row2W)   // Right / Stretch
            };

            for (int i = 1; i < _split; i++)
            {
                Size s = InternalChildren[i].DesiredSize;
                InternalChildren[i].Arrange(new Rect(x, y + (_row2H - s.Height) / 2, s.Width, s.Height));
                x += s.Width + ItemSpacing;
            }

            return finalSize;
        }

        #endregion
    }
}