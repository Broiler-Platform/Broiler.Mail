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

using System.Globalization;
using Broiler.Graphics.Geometry;
using Broiler.Graphics.Text;
using Broiler.UI;
using Broiler.UI.Standard;

namespace Broiler.Mail.Application.Views;

/// <summary>A decorative sender monogram beside the existing selectable message details.</summary>
internal sealed class SenderMonogram : UiElement
{
    private const double Diameter = 34;
    private const double Gap = 10;
    private string? _sender;
    private string _initials = "";

    public SenderMonogram()
    {
        SetHiddenFromAccessibility(this, true);
        Visibility = UiVisibility.Collapsed;
    }

    public string? Sender
    {
        get => _sender;
        set
        {
            if (_sender == value) return;
            _sender = value;
            _initials = value is null ? "" : Initials(value);
            Visibility = _initials.Length != 0 ? UiVisibility.Visible : UiVisibility.Collapsed;
            Invalidate(UiInvalidationKind.Render);
        }
    }

    protected override BSize MeasureCore(BSize availableSize) => new(Diameter + Gap, Diameter);

    protected override void RenderCore(UiRenderContext context)
    {
        if (Bounds.IsEmpty) return;
        var theme = StandardControlPaint.GetTheme(this);
        double diameter = Bounds.Height;
        var badge = new BRect(Bounds.Left + (Diameter - diameter) / 2, Bounds.Top, diameter, diameter);
        var font = theme.FontCaption with { Size = Math.Min(theme.FontCaption.Size, diameter * 0.48), Weight = BFontWeight.Bold };
        var textSize = BTextMeasurer.Measure(_initials, font).Size;
        context.RenderList.FillRoundedRect(badge, theme.AccentSoft, diameter / 2, diameter / 2);
        context.RenderList.DrawText(StandardControlPaint.TextRun(_initials, font, theme.SelectionText),
            new BPoint(badge.Left + (diameter - textSize.Width) / 2, badge.Top + (diameter - textSize.Height) / 2));
    }

    private static string Initials(string sender)
    {
        string name = MailMessageItemPresenter.SenderName(sender).Trim();
        if (name.Length == 0 || name.Contains('@')) return "";
        string[] words = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        string first = StringInfo.GetNextTextElement(words[0]);
        return (words.Length > 1 ? first + StringInfo.GetNextTextElement(words[^1]) : first).ToUpperInvariant();
    }
}
