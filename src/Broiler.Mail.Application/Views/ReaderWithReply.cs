// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   8
// Annotated:        0/8
// Exempt:           2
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

/// <summary>Keeps independent viewports for the original message and its reply.</summary>
internal sealed class ReaderWithReply : UiElement
{
    private readonly UiElement _reader;
    private const double DividerHeight = 1;

    public ReaderWithReply(UiElement reader)
    {
        _reader = reader;
        AddChild(reader);
    }

    private UiElement? _reply;
    public UiElement? Reply
    {
        get => _reply;
        set
        {
            if (_reply == value) return;
            if (_reply is not null) RemoveChild(_reply);
            _reply = value;
            if (value is not null) AddChild(value);
        }
    }

    // Keep room for the original's header and body, even in the compact reader, and leave the editor
    // its own scrolling region. Keep the action bar and at least a few editor lines on short windows.
    private static double ReplyHeight(double height) => double.IsFinite(height)
        ? Math.Min(height, Math.Clamp(Math.Round(height * 0.53), 190, 400)) : 400;

    protected override BSize MeasureCore(BSize availableSize)
    {
        if (_reply is null) return _reader.Measure(availableSize);
        double reply = ReplyHeight(availableSize.Height);
        var original = _reader.Measure(new BSize(availableSize.Width, Math.Max(0, availableSize.Height - reply - DividerHeight)));
        _reply.Measure(new BSize(availableSize.Width, reply));
        return new BSize(Math.Max(original.Width, _reply.DesiredSize.Width), original.Height + DividerHeight + _reply.DesiredSize.Height);
    }

    protected override void ArrangeCore(BRect finalRect)
    {
        if (_reply is null)
        {
            _reader.Arrange(finalRect);
            return;
        }
        double reply = ReplyHeight(finalRect.Height);
        double line = Math.Min(DividerHeight, finalRect.Height - reply);
        double original = finalRect.Height - reply - line;
        _reader.Arrange(new BRect(finalRect.Left, finalRect.Top, finalRect.Width, original));
        _reply.Arrange(new BRect(finalRect.Left, finalRect.Bottom - reply, finalRect.Width, reply));
    }

    protected override void RenderCore(UiRenderContext context)
    {
        base.RenderCore(context);
        if (_reply is not null && _reply.Bounds.Top - Bounds.Top >= DividerHeight)
            context.RenderList.FillRect(new BRect(Bounds.Left, _reply.Bounds.Top - DividerHeight, Bounds.Width, DividerHeight),
                StandardControlPaint.GetTheme(this).Border);
    }
}
