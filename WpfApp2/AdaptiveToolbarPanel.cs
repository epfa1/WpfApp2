using System.Windows;
using System.Windows.Controls;

namespace WpfApp2
{
    /// <summary>
    /// A toolbar panel that arranges a filter area and a set of buttons in one or two rows
    /// and adapts to the available width, so that no element is ever hidden behind another.
    /// </summary>
    /// <remarks>
    /// <para><b>Expected children</b></para>
    /// <list type="bullet">
    /// <item><description>
    /// <b>Child 0</b> is the filter area, e.g. a horizontal <see cref="StackPanel"/> containing
    /// a <see cref="TextBox"/> and some <see cref="CheckBox"/> controls. It is always placed at
    /// the top left and is never stretched or wrapped.
    /// </description></item>
    /// <item><description>
    /// <b>Children 1..n</b> are the buttons, declared in the order in which they should appear
    /// from left to right. They must be <i>direct</i> children of the panel; if they are wrapped
    /// in another container (e.g. a <see cref="StackPanel"/>), the panel can only move them
    /// as a single block.
    /// </description></item>
    /// </list>
    ///
    /// <para><b>Layout stages</b></para>
    /// <para>When the available width shrinks, the panel goes through the following stages:</para>
    /// <list type="number">
    /// <item><description>
    /// <b>Single row:</b> the filter area on the left, all buttons right-aligned in the same row.
    /// </description></item>
    /// <item><description>
    /// <b>Two rows:</b> buttons that no longer fit wrap one by one to row 2, starting with the
    /// leftmost button. The rightmost button (usually the primary action) stays in row 1 the
    /// longest. In row 2 the buttons keep their original order and are aligned according to
    /// <see cref="WrappedAlignment"/>.
    /// </description></item>
    /// <item><description>
    /// <b>Compact mode:</b> if even row 2 does not fit, the panel sets
    /// <see cref="IsCompactProperty"/> to <c>true</c>. Styles can react to it and display
    /// the buttons with their icons only (see <see cref="IsCompactProperty"/>).
    /// </description></item>
    /// </list>
    ///
    /// <para><b>Sizing</b></para>
    /// <para>
    /// All children are measured with unlimited space and arranged at their natural
    /// (<see cref="UIElement.DesiredSize"/>) size. Nothing is stretched, so a TextBox with a
    /// fixed width and height keeps its size in every layout stage.
    /// </para>
    ///
    /// <para><b>Limitations</b></para>
    /// <list type="bullet">
    /// <item><description>A maximum of two rows is supported.</description></item>
    /// <item><description>
    /// The filter area never wraps. If the panel is narrower than the filter area, or narrower
    /// than row 2 even in compact mode, the content is clipped. Set a <c>MinWidth</c> on the
    /// window to prevent this.
    /// </description></item>
    /// <item><description>
    /// Spacing between elements is controlled by <see cref="Spacing"/> and
    /// <see cref="ItemSpacing"/>. Do not set an additional <c>Margin</c> on the buttons,
    /// otherwise the gaps are added twice.
    /// </description></item>
    /// </list>
    /// </remarks>
    /// <example>
    /// <code language="xml"><![CDATA[
    /// <local:AdaptiveToolbarPanel Margin="6" VerticalAlignment="Top"
    ///                             Spacing="6" ItemSpacing="6"
    ///                             WrappedAlignment="Right">
    ///
    ///     <!-- Child 0: filter area -->
    ///     <StackPanel Orientation="Horizontal">
    ///         <TextBox  Style="{StaticResource ToolbarTextBox}"  Text="Filter"/>
    ///         <CheckBox Style="{StaticResource ToolbarCheckBox}" Content="Option A"/>
    ///     </StackPanel>
    ///
    ///     <!-- Children 1..n: buttons, from left to right -->
    ///     <Button Style="{StaticResource ToolbarButton}" ToolTip="Import data">
    ///         <StackPanel Orientation="Horizontal">
    ///             <Image Source="/Images/import_32.png" Style="{StaticResource ToolbarIcon}"/>
    ///             <TextBlock Text="Import" Style="{StaticResource ToolbarText}"/>
    ///         </StackPanel>
    ///     </Button>
    ///     <!-- further buttons ... -->
    ///
    /// </local:AdaptiveToolbarPanel>
    /// ]]></code>
    /// </example>
    public class AdaptiveToolbarPanel : Panel
    {
        #region Dependency properties

        /// <summary>Identifies the <see cref="Spacing"/> dependency property.</summary>
        public static readonly DependencyProperty SpacingProperty =
            DependencyProperty.Register(nameof(Spacing), typeof(double), typeof(AdaptiveToolbarPanel),
                new FrameworkPropertyMetadata(6.0, FrameworkPropertyMetadataOptions.AffectsMeasure));

        /// <summary>Identifies the <see cref="ItemSpacing"/> dependency property.</summary>
        public static readonly DependencyProperty ItemSpacingProperty =
            DependencyProperty.Register(nameof(ItemSpacing), typeof(double), typeof(AdaptiveToolbarPanel),
                new FrameworkPropertyMetadata(6.0, FrameworkPropertyMetadataOptions.AffectsMeasure));

        /// <summary>Identifies the <see cref="WrappedAlignment"/> dependency property.</summary>
        public static readonly DependencyProperty WrappedAlignmentProperty =
            DependencyProperty.Register(nameof(WrappedAlignment), typeof(HorizontalAlignment),
                typeof(AdaptiveToolbarPanel),
                new FrameworkPropertyMetadata(HorizontalAlignment.Right,
                    FrameworkPropertyMetadataOptions.AffectsArrange));

        /// <summary>
        /// Identifies the <c>IsCompact</c> attached property. It indicates whether the toolbar
        /// is in compact mode, i.e. whether the buttons should display their icons only,
        /// without text.
        /// </summary>
        /// <remarks>
        /// <para><b>Purpose</b></para>
        /// <para>
        /// When the available width is so small that the buttons no longer fit even in row 2,
        /// the panel switches to compact mode. The buttons themselves are ordinary
        /// <see cref="Button"/> controls; the panel cannot change their content directly.
        /// Instead, it sets this property to <c>true</c>, and the styles of the buttons, icons
        /// and texts react to it via triggers, typically by:
        /// </para>
        /// <list type="bullet">
        /// <item><description>collapsing the button text (<see cref="TextBlock"/>),</description></item>
        /// <item><description>removing the margin between icon and text,</description></item>
        /// <item><description>reducing the <c>MinWidth</c> and <c>Padding</c> of the button.</description></item>
        /// </list>
        /// <para>
        /// As a result, all buttons stay visible, but only show their icons. A <c>ToolTip</c>
        /// should be set on every button, so users can still find out what an icon does.
        /// When enough space is available again, the panel resets the property to <c>false</c>
        /// and the texts are shown again.
        /// </para>
        ///
        /// <para><b>How it works</b></para>
        /// <list type="bullet">
        /// <item><description>
        /// The property is <b>set by the panel itself</b> during measure. It is not intended
        /// to be set manually in XAML or code.
        /// </description></item>
        /// <item><description>
        /// It is registered with <see cref="FrameworkPropertyMetadataOptions.Inherits"/>, so the
        /// value set on the panel is automatically inherited by all descendants (buttons,
        /// images, text blocks). This allows style triggers on any of these elements to react
        /// to it without bindings.
        /// </description></item>
        /// <item><description>
        /// It is intentionally registered <b>without</b>
        /// <see cref="FrameworkPropertyMetadataOptions.AffectsMeasure"/>. Because the panel
        /// changes the value during its own measure pass, <c>AffectsMeasure</c> would cause
        /// the panel to invalidate itself endlessly.
        /// </description></item>
        /// <item><description>
        /// Unlike a binding to the window width, the decision is based on the space actually
        /// available to the panel, so it also works correctly with longer (e.g. translated)
        /// texts, additional buttons or a larger system text size.
        /// </description></item>
        /// </list>
        /// </remarks>
        /// <example>
        /// Style triggers that display the buttons with icons only in compact mode:
        /// <code language="xml"><![CDATA[
        /// <Style x:Key="ToolbarButton" TargetType="Button">
        ///     <Setter Property="MinWidth" Value="80"/>
        ///     <Setter Property="Padding"  Value="8,0"/>
        ///     <Style.Triggers>
        ///         <Trigger Property="local:AdaptiveToolbarPanel.IsCompact" Value="True">
        ///             <Setter Property="MinWidth" Value="32"/>
        ///             <Setter Property="Padding"  Value="6,0"/>
        ///         </Trigger>
        ///     </Style.Triggers>
        /// </Style>
        ///
        /// <Style x:Key="ToolbarIcon" TargetType="Image">
        ///     <Setter Property="Margin" Value="0,0,6,0"/>
        ///     <Style.Triggers>
        ///         <Trigger Property="local:AdaptiveToolbarPanel.IsCompact" Value="True">
        ///             <Setter Property="Margin" Value="0"/>
        ///         </Trigger>
        ///     </Style.Triggers>
        /// </Style>
        ///
        /// <Style x:Key="ToolbarText" TargetType="TextBlock">
        ///     <Style.Triggers>
        ///         <Trigger Property="local:AdaptiveToolbarPanel.IsCompact" Value="True">
        ///             <Setter Property="Visibility" Value="Collapsed"/>
        ///         </Trigger>
        ///     </Style.Triggers>
        /// </Style>
        /// ]]></code>
        /// </example>
        public static readonly DependencyProperty IsCompactProperty =
            DependencyProperty.RegisterAttached("IsCompact", typeof(bool), typeof(AdaptiveToolbarPanel),
                new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits));

        /// <summary>
        /// Gets whether the toolbar is in compact mode, i.e. whether buttons should display
        /// their icons only. See <see cref="IsCompactProperty"/>.
        /// </summary>
        /// <param name="d">The element to read the value from (the panel or any descendant).</param>
        /// <returns><c>true</c> if the toolbar is in compact mode; otherwise <c>false</c>.</returns>
        public static bool GetIsCompact(DependencyObject d) => (bool)d.GetValue(IsCompactProperty);

        /// <summary>
        /// Sets whether the toolbar is in compact mode. Intended to be called by the panel only;
        /// see <see cref="IsCompactProperty"/>.
        /// </summary>
        /// <param name="d">The element to set the value on.</param>
        /// <param name="value"><c>true</c> to display icons only; <c>false</c> to display icons and texts.</param>
        public static void SetIsCompact(DependencyObject d, bool value) => d.SetValue(IsCompactProperty, value);

        /// <summary>
        /// Gets or sets the distance between the filter area and the buttons in row 1,
        /// and the vertical distance between row 1 and row 2. Default is 6.
        /// </summary>
        public double Spacing
        {
            get => (double)GetValue(SpacingProperty);
            set => SetValue(SpacingProperty, value);
        }

        /// <summary>
        /// Gets or sets the horizontal distance between two adjacent buttons. Default is 6.
        /// </summary>
        public double ItemSpacing
        {
            get => (double)GetValue(ItemSpacingProperty);
            set => SetValue(ItemSpacingProperty, value);
        }

        /// <summary>
        /// Gets or sets the horizontal alignment of the buttons that wrap to row 2.
        /// <see cref="HorizontalAlignment.Right"/> aligns them with the right edge (default),
        /// <see cref="HorizontalAlignment.Left"/> aligns them below the filter area,
        /// <see cref="HorizontalAlignment.Center"/> centers them.
        /// <see cref="HorizontalAlignment.Stretch"/> is treated like <c>Right</c>.
        /// </summary>
        public HorizontalAlignment WrappedAlignment
        {
            get => (HorizontalAlignment)GetValue(WrappedAlignmentProperty);
            set => SetValue(WrappedAlignmentProperty, value);
        }

        #endregion

        #region Layout state

        /// <summary>
        /// Index of the first button that stays in row 1. Buttons with an index from 1 to
        /// <c>_split - 1</c> are in row 2. If <c>_split</c> equals the number of children,
        /// all buttons are in row 2.
        /// </summary>
        private int _split;

        /// <summary>Height of row 1 (the tallest element in row 1).</summary>
        private double _row1H;

        /// <summary>Height of row 2 (the tallest button in row 2), or 0 if row 2 is empty.</summary>
        private double _row2H;

        /// <summary>Total width of row 2 including item spacing, or 0 if row 2 is empty.</summary>
        private double _row2W;

        /// <summary>
        /// Width of row 2 including button texts, remembered when switching to compact mode.
        /// Needed to decide when to switch back, because in compact mode the buttons can no
        /// longer be measured with their texts.
        /// </summary>
        private double _fullRow2W;

        #endregion

        #region Measure

        /// <summary>
        /// Measures all children at their natural size and decides the layout:
        /// buttons are placed in row 1 from right to left as long as they fit next
        /// to the filter area; remaining buttons wrap to row 2. If row 2 still does
        /// not fit, the panel switches to compact mode (<see cref="IsCompactProperty"/>)
        /// so that buttons show icons only. If enough space is available again,
        /// compact mode is switched off.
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
        /// <param name="available">The space available from the parent.</param>
        /// <returns>The size required for the calculated one- or two-row layout.</returns>
        private Size MeasureLayout(Size available)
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
                if (used + add > available.Width)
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
