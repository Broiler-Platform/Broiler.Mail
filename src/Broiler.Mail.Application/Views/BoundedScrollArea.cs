// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   7
// Annotated:        0/7
// Exempt:           11
// Human-reviewed:   0/7
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       7
//
// GENERATED - DO NOT EDIT MANUALLY

using Broiler.Graphics.Geometry;
using Broiler.UI;
using Broiler.UI.ScrollView;
using Broiler.UI.ScrollView.Standard;

namespace Broiler.Mail.Application.Views;

/// <summary>
/// Shows its content at its natural height up to a fraction of the space available, and scrolls the
/// rest. Docked areas such as the reader header then cannot push the main content off screen when
/// text is large (for example, at a 200 % system text size).
/// </summary>
public sealed class BoundedScrollArea : UiElement
{
    private readonly UiElement _content;
    private readonly StandardScrollView _scroll = new() { Constraint = UiScrollConstraint.ConstrainWidth };
    private double _maximumFraction;

    /// <param name="name">What a screen reader announces when the area scrolls and so takes focus.</param>
    public BoundedScrollArea(UiElement content, double maximumFraction, string name)
    {
        _content = content;
        MaximumFraction = maximumFraction;
        _scroll.AccessibleName = name;
        // A keyboard stop of its own, with a focus ring, while it scrolls and nothing inside can take focus.
        _scroll.FocusWhenScrollable = true;
        _scroll.AddChild(content);
        AddChild(_scroll);
    }

    /// <summary>The largest share of the available height the area takes.</summary>
    public double MaximumFraction
    {
        get => _maximumFraction;
        set
        {
            if (!(value > 0 && value <= 1)) throw new ArgumentOutOfRangeException(nameof(value));
            if (value == _maximumFraction) return;
            _maximumFraction = value;
            InvalidateMeasure();
        }
    }

    /// <summary>
    /// The rows of the content, top to bottom, as it was last measured: where each starts and ends, in
    /// DIP from the content's top, whether the area may take more than its share to show it whole, and,
    /// for a row of text lines of one height, that height (0 for any other row). With them, the area
    /// does not end inside a row or a line. When its share would hide part of the content, the area
    /// shows the whole content if its rows leave <see cref="MinimumRemaining"/> of the space, or else
    /// ends below the first row from the share's end that may grow it, if that leaves the minimum, and
    /// below the gap between that row and the next, which may take from the minimum.
    /// Otherwise it ends above the row the share would cut, or below that row's last whole line, unless
    /// that leaves less than half its share: a row so near the top, such as Back to inbox in a very short
    /// window, is cut at the share instead. If the share already includes most of the first command row,
    /// the area includes that row in full. When the share is the whole space, nothing below would take
    /// what the area gives back, so the area takes its share and scrolls.
    /// </summary>
    public Func<IEnumerable<(double Start, double End, bool Grows, double LineHeight)>>? Rows { get; init; }

    /// <summary>
    /// The height the area leaves of the space when it takes more than its share, less the gap below a row
    /// it ends below to show that row whole (see <see cref="Rows"/>). Without <see cref="Rows"/>, the area
    /// takes its content's whole height up to what leaves this, or its share where that is more, and scrolls
    /// the rest (see <see cref="HeightIn"/>). Without it, the area takes no more than its share.
    /// </summary>
    public Func<double>? MinimumRemaining { get; init; }

    /// <summary>
    /// With <see cref="Rows"/>, the area never ends inside a line of text: where its share would cut the
    /// first line of the row it ends in, or end above its first row, it takes more to show that line whole,
    /// so a short notice still says something. Without it, such a row is cut at the share, as described there.
    /// </summary>
    public bool KeepsLinesWhole { get; init; }

    /// <summary>
    /// With <see cref="MinimumRemaining"/>, the area leaves that minimum even within its share: its share is
    /// then at most the space less the minimum, so content under the share does not take what is kept below
    /// it. Without it, the minimum applies only once the content passes the share.
    /// </summary>
    public bool KeepsMinimumWithinShare { get; init; }

    /// <summary>The scroll view that scrolls the content once it passes the cap.</summary>
    public StandardScrollView Scroll => _scroll;

    /// <summary>The height the area was last measured in, of which it takes its share.</summary>
    public double AvailableHeight { get; private set; }

    /// <summary>
    /// The area's whole width, scroll bar included, in the layout pass under way. A <see cref="ReadingColumn"/>
    /// inside can follow it (<see cref="ReadingColumn.PaneWidth"/>), so its rows keep one layout with and
    /// without the bar.
    /// </summary>
    public double PaneWidth { get; private set; } = double.PositiveInfinity;

    /// <summary>The height of the whole content, without bounds, as it was last measured.</summary>
    public double NaturalHeight { get; private set; }

    /// <summary>
    /// For an area without <see cref="Rows"/>, the height it takes of <paramref name="availableHeight"/> for
    /// content of <see cref="NaturalHeight"/>: all of it, up to its share, or up to what leaves
    /// <see cref="MinimumRemaining"/> where that is more. So a caller can ask what the area would take in
    /// another space without measuring it there.
    /// </summary>
    public double HeightIn(double availableHeight)
    {
        if (!double.IsFinite(availableHeight)) return NaturalHeight;
        double cap = availableHeight * MaximumFraction;
        if (NaturalHeight <= cap) return NaturalHeight;
        double limit = MinimumRemaining is null ? cap : Math.Max(cap, availableHeight - MinimumRemaining());
        return Math.Min(NaturalHeight, limit);
    }

    protected override BSize MeasureCore(BSize availableSize)
    {
        AvailableHeight = availableSize.Height;
        PaneWidth = availableSize.Width;
        double natural = NaturalHeight = _content.Measure(new BSize(availableSize.Width, double.PositiveInfinity)).Height;
        double cap = double.IsFinite(availableSize.Height) ? availableSize.Height * MaximumFraction : double.PositiveInfinity;
        if (KeepsMinimumWithinShare && MinimumRemaining is not null && double.IsFinite(cap))
            cap = Math.Min(cap, Math.Max(0, availableSize.Height - MinimumRemaining()));
        double height = Math.Min(natural, cap);
        _scroll.Measure(new BSize(availableSize.Width, height));
        if (natural > cap && Rows is not null && MaximumFraction < 1)
        {
            double limit = MinimumRemaining is null ? cap : Math.Max(cap, availableSize.Height - MinimumRemaining());
            height = EndBetweenRows(natural, cap, limit);
            if (height != cap) _scroll.Measure(new BSize(availableSize.Width, height));
        }
        else if (natural > cap && Rows is null && MinimumRemaining is not null)
        {
            height = HeightIn(availableSize.Height);
            if (height != cap) _scroll.Measure(new BSize(availableSize.Width, height));
        }
        return new BSize(double.IsFinite(availableSize.Width) ? availableSize.Width : _content.DesiredSize.Width, height);
    }

    // Measured at the cap, the content is laid out beside the scroll bar, as it is shown when it scrolls,
    // and the rows are where they are shown.
    private double EndBetweenRows(double natural, double cap, double limit)
    {
        var rows = Rows!().ToArray();
        // A scroll bar that only scrolls the trailing margin would narrow every row.
        // For wrapping notices, use the measured line boundaries when narrowing the
        // content for the scroll bar adds lines.
        if (KeepsLinesWhole)
        {
            if (rows.Length == 0) return cap;
            if (rows[^1].End <= limit) return Math.Max(natural, rows[^1].End);
        }
        else if (natural <= limit || (rows.Length > 0 && rows[^1].End <= limit))
            return natural;
        int next = Array.FindIndex(rows, row => row.End > cap);
        if (next < 0) return cap;
        int grows = Array.FindIndex(rows, next, row => row.Grows);
        // Below the gap that separates the row from the next too, so the row is not flush with what follows
        // the area, such as the line above the message text.
        if (grows >= 0 && rows[grows].End <= limit) return grows + 1 < rows.Length ? rows[grows + 1].Start : rows[grows].End;
        // Keep the first action intact when the pane is too short to show it at its share.
        if (next == 0 && rows[next].Grows && cap >= rows[next].End * 0.8)
            return rows[next].End;
        var (start, _, _, lineHeight) = rows[next];
        bool keepsLine = KeepsLinesWhole && lineHeight > 0;
        // Between two rows the share cuts neither, unless it would show nothing of the first.
        if (start >= cap && !(keepsLine && next == 0)) return cap;
        double end = lineHeight > 0 ? start + (Math.Floor(Math.Max(0, cap - start) / lineHeight) * lineHeight) : start;
        if (keepsLine) return Math.Max(end, start + lineHeight);
        // Ending above the first row would show none of it.
        return end > cap / 2 && end > rows[0].Start ? end : cap;
    }

    protected override void ArrangeCore(BRect finalRect)
    {
        PaneWidth = finalRect.Width;
        _scroll.Arrange(finalRect);
    }
}
