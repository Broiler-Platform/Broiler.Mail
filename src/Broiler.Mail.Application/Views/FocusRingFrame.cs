// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   8
// Annotated:        0/8
// Exempt:           3
// Human-reviewed:   0/8
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       8
//
// GENERATED - DO NOT EDIT MANUALLY

using Broiler.Graphics.Geometry;
using Broiler.UI;
using Broiler.UI.Standard;

namespace Broiler.Mail.Application.Views;

/// <summary>
/// Draws the theme's focus ring around a frameless control while it has focus. The reader's read-only
/// editors draw no border, so their text lines up with the labels beside them, and a ring of their own
/// would sit on the text; this one sits the theme's ring offset outside the control instead.
/// </summary>
public sealed class FocusRingFrame : UiElement
{
    private readonly UiElement _content;

    private readonly UiElement? _leading;

    public FocusRingFrame(UiElement content) : this(content, null) { }

    internal FocusRingFrame(UiElement content, UiElement? leading)
    {
        _content = content;
        AddChild(content);
        _leading = leading;
        if (leading is not null) InsertChild(0, leading);
    }

    /// <summary>The control the frame rings.</summary>
    public UiElement Content => _content;

    protected override BSize MeasureCore(BSize availableSize)
    {
        double leadingWidth = MeasureLeading(availableSize).Width;
        var content = _content.Measure(new BSize(availableSize.Width - leadingWidth, availableSize.Height));
        return new BSize(leadingWidth + content.Width, content.Height);
    }

    protected override void ArrangeCore(BRect finalRect)
    {
        var leading = MeasureLeading(finalRect.Size);
        _leading?.Arrange(new BRect(finalRect.Left, finalRect.Top, leading.Width, Math.Min(leading.Height, finalRect.Height)));
        _content.Arrange(new BRect(finalRect.Left + leading.Width, finalRect.Top, finalRect.Width - leading.Width, finalRect.Height));
    }

    private BSize MeasureLeading(BSize availableSize) =>
        _leading is { Visibility: UiVisibility.Visible } && availableSize.Width >= 400 ? _leading.Measure(availableSize) : BSize.Empty;

    protected override void RenderCore(UiRenderContext context)
    {
        base.RenderCore(context);
        if (Session?.FocusedElement != _content || _content.Visibility != UiVisibility.Visible) return;
        double offset = StandardControlPaint.GetTheme(this).FocusRingOffset;
        BRect bounds = _content.Bounds;
        Draw(context, this, new BRect(bounds.X - offset, bounds.Y - offset, bounds.Width + (2 * offset), bounds.Height + (2 * offset)));
    }

    /// <summary>Strokes the focus ring of <paramref name="owner"/>'s theme along <paramref name="ring"/>.</summary>
    internal static void Draw(UiRenderContext context, UiElement owner, BRect ring)
    {
        var theme = StandardControlPaint.GetTheme(owner);
        if (ring.IsEmpty || theme.FocusRingThickness <= 0) return;
        context.RenderList.StrokeRect(ring, theme.FocusRing, theme.FocusRingThickness);
    }
}
