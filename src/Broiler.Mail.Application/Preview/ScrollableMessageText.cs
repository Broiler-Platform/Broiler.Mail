// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   24
// Annotated:        5/24
// Exempt:           12
// Human-reviewed:   0/24
// IP risk:          Low
// Security risk:    Medium
// Criteria:         3/0
// Resource impact:  4/10 max
// Unverified:       24
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using Broiler.Documents.Model;
using Broiler.Graphics.Geometry;
using Broiler.Graphics.Text;
using Broiler.UI;
using Broiler.UI.RichEdit;
using Broiler.UI.RichEdit.Standard;
using Broiler.UI.ScrollView;
using Broiler.UI.ScrollView.Standard;
using Broiler.UI.Standard;
using Broiler.Mail.Application.Views;

namespace Broiler.Mail.Application.Preview;

/// <summary>Readable and selectable message reader.</summary>
// Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=4; Fingerprint=E9A74D
// Hairs-Falsified-If: message text containing an ampersand is displayed with it dropped or turned into an access-key underline
// Hairs-Human:        PENDING
public sealed class ScrollableMessageText : UiElement, IReaderViewport
{
    private readonly StandardRichEdit _editor = new()
    {
        IsReadOnly = true,
        // Without a name a read-only editor would be announced by its placeholder, or not at all.
        AccessibleName = "Message text",
        VerticalScrollPolicy = RichEditScrollPolicy.Never,
        HorizontalScrollPolicy = RichEditScrollPolicy.Never,
        Wrapping = RichEditWrapping.Wrap,
        BorderThickness = 0,
        // Its own ring would run around the whole document, mostly scrolled away; RenderCore rings the view.
        FocusRingThickness = 0,
        PaddingX = 0,
        PaddingY = 0,
        Background = StandardControlPaint.Surface,
        Foreground = StandardControlPaint.Text,
    };
    private readonly StandardScrollView _scroll = new()
    {
        Constraint = UiScrollConstraint.ConstrainWidth,
    };
    // Above and below the text, inside the scroll view.
    private const double VerticalMargin = 8;
    private readonly float _lineSpacing;
    private const double FooterGap = 8;
    private readonly TextAndFooter _content = new();
    private UiElement? _footer;

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=1; Fingerprint=A54C88
    // Hairs-Human:        PENDING
    public ScrollableMessageText() : this(1) { }

    internal ScrollableMessageText(float lineSpacing, double maximumWidth = ReadingColumn.DefaultMaximumWidth)
    {
        _lineSpacing = lineSpacing;
        // Margins and a bounded line length come from the column; the scroll view still spans the pane.
        // Its scroll bar takes the right margin, so the text is wrapped once per width, not again beside the bar.
        // The optional footer below the text scrolls with it; without one the column holds only the editor.
        _content.AddChild(_editor);
        _scroll.AddChild(new ReadingColumn(_content, VerticalMargin)
        {
            MaximumWidth = maximumWidth,
            ReservedScrollbarWidth = maximumWidth == ReadingColumn.InboxMaximumWidth
                ? () => _scroll.ShowScrollbars ? _scroll.ScrollbarThickness + _scroll.ScrollbarGap : 0 : null,
            MeasureContentAtNaturalHeight = maximumWidth == ReadingColumn.InboxMaximumWidth,
            PaneWidth = () => _paneWidth,
        });
        AddChild(_scroll);
        // Only the reader moves the place; the scroll view also clamps its offset while it lays out,
        // and a hidden view's extent and viewport come from a layout at no size at all.
        _scroll.OffsetChanged += (_, _) =>
        {
            if (!_inLayout && _shown) _readFraction = ReadFraction();
        };
    }

    public StandardRichEdit Editor => _editor;

    /// <summary>
    /// An element shown below the text, inside the scrolled content, such as a command that extends the text.
    /// The view owns neither its state nor its disposal; null (the default) shows the text alone.
    /// </summary>
    public UiElement? Footer
    {
        get => _footer;
        set
        {
            if (ReferenceEquals(_footer, value)) return;
            if (_footer is not null) _content.RemoveChild(_footer);
            _footer = value;
            if (value is not null) _content.AddChild(value);
            Invalidate(UiInvalidationKind.Measure | UiInvalidationKind.Render);
        }
    }

    /// <summary>Put the caret, with nothing selected, at a UTF-16 offset of the displayed text and reveal its line.</summary>
    public bool RevealOffset(int offset)
    {
        if (offset < 0 || offset > Text.Length) return false;
        _editor.SetEditorSelection(offset, offset); _findReveal = (offset, offset); _zoomFraction = null;
        Invalidate(UiInvalidationKind.Measure | UiInvalidationKind.Render); return true;
    }
    private (int Start, int End)? _findReveal;
    /// <summary>Select and reveal a valid UTF-16 range in the displayed text without rewriting the message.</summary>
    public bool SelectFindMatch(int start, int length)
    {
        if (start < 0 || length <= 0 || start > Text.Length - length) return false;
        _editor.SetEditorSelection(start, start + length); _findReveal = (start, start + length); _zoomFraction = null;
        Invalidate(UiInvalidationKind.Measure | UiInvalidationKind.Render); return true;
    }
    private void RevealFindMatch()
    {
        if (_findReveal is not { } match || _editor.Bounds.Width <= 0) return;
        _findReveal = null;
        // Reuse the same plain-text layout engine/font/zoom to locate the matching line in the outer scroll view.
        using var measure = new StandardRichEdit { Font = _editor.Font, Zoom = _editor.Zoom, Wrapping = _editor.Wrapping,
            VerticalScrollPolicy = RichEditScrollPolicy.Never, HorizontalScrollPolicy = RichEditScrollPolicy.Never,
            PaddingX = _editor.PaddingX, PaddingY = _editor.PaddingY, IndentWidth = _editor.IndentWidth, TabStopWidth = _editor.TabStopWidth };
        string value = Text;
        double Height(int end)
        { SetReaderText(measure, value[..end] + "\u200b"); return measure.Measure(new BSize(_editor.Bounds.Width, double.PositiveInfinity)).Height; }
        double line = BTextMeasurer.GetLineHeight(_editor.Font) * _editor.Zoom * _lineSpacing;
        double top = Math.Max(0, Height(match.Start) - line), bottom = Height(match.End);
        _scroll.MakeVisible(new BRect(_editor.Bounds.Left, _editor.Bounds.Top + top, _editor.Bounds.Width, Math.Max(line, bottom - top)));
    }


    /// <summary>
    /// The height that shows <paramref name="lines"/> lines of text at the text's font size, which
    /// follows the system text size, with the margins above and below the text. Zoom is not included.
    /// </summary>
    public double HeightOfLines(int lines) => (lines * BTextMeasurer.GetLineHeight(_editor.Font) * _lineSpacing) + (2 * VerticalMargin);

    // The relative place in the text as last shown, and the one a zoom keeps until the next layout.
    private double _readFraction;
    private double? _zoomFraction;
    private bool _inLayout;
    private bool _shown;
    // The width of the whole view in the layout pass under way, scroll bar included.
    private double _paneWidth = double.PositiveInfinity;

    /// <summary>
    /// How large the text is drawn on top of its font's size; 1 is the font's size. The reader stays
    /// at the same relative place in the text, also through a zoom while the view is hidden.
    /// </summary>
    public double Zoom
    {
        get => _editor.Zoom;
        set
        {
            double before = _editor.Zoom;
            _editor.Zoom = value;
            if (_editor.Zoom == before) return;
            _zoomFraction ??= _readFraction;
        }
    }

    public double ReadingPosition => _zoomFraction ?? _readFraction;
    public void RestoreReadingPosition(double fraction)
    {
        if (!double.IsFinite(fraction)) throw new ArgumentOutOfRangeException(nameof(fraction));
        _zoomFraction = _readFraction = Math.Clamp(fraction, 0, 1);
        Invalidate(UiInvalidationKind.Measure | UiInvalidationKind.Render);
    }

    private double ReadFraction()
    {
        double range = _scroll.ExtentSize.Height - _scroll.ViewportSize.Height;
        return range > 0 ? _scroll.VerticalOffset / range : 0;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=3; Fingerprint=C4937E
    // Hairs-Falsified-If: message text containing an ampersand is displayed with it dropped or turned into an access-key underline
    // Hairs-Human:        PENDING
    public string Text
    {
        get => _editor.GetPlainText();
        set => SetReaderText(_editor, value ?? string.Empty);
    }

    private void SetReaderText(StandardRichEdit editor, string text)
    {
        if (_lineSpacing == 1)
        {
            editor.SetPlainText(text);
            return;
        }

        // Keep every paragraph and character offset, including blank lines, for selection and Find.
        var style = ParagraphStyle.Default with { LineSpacing = _lineSpacing };
        string normalized = text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
        editor.Document = RichTextDocument.FromParagraphs(normalized.Split('\n')
            .Select(line => RichTextParagraph.Create(line, InlineStyle.Default, style)));
    }

    // Hairs-AI:           Origin=AI; IP=None; Security=Low; Resources=0; Fingerprint=5CB21E
    // Hairs-Human:        PENDING
    public void ScrollToStart()
    {
        // The start wins over a place a zoom still has to restore.
        _findReveal = null;
        _zoomFraction = null;
        _readFraction = 0;
        _scroll.ScrollToStart();
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=4; Fingerprint=D4BDBB
    // Hairs-Falsified-If: an infinite available width reaches the label as its wrap width, so long message lines never wrap
    // Hairs-Human:        PENDING
    protected override BSize MeasureCore(BSize availableSize)
    {
        _inLayout = true;
        _paneWidth = availableSize.Width;
        try { return _scroll.Measure(availableSize); }
        finally { _inLayout = false; }
    }

    protected override void RenderCore(UiRenderContext context)
    {
        base.RenderCore(context);
        // While the text has focus, the ring goes around the part of it on screen, where the scroll view's
        // own ring would be, over its scrollbar.
        if (Session?.FocusedElement == _editor)
            FocusRingFrame.Draw(context, this, StandardControlPaint.Inset(_scroll.Bounds, StandardControlPaint.GetTheme(this).FocusRingOffset));
    }

    protected override void ArrangeCore(BRect finalRect)
    {
        _inLayout = true;
        _paneWidth = finalRect.Width;
        try
        {
            _scroll.Arrange(finalRect);
            // A hidden view keeps the place until it is shown and laid out at the new zoom.
            _shown = !finalRect.IsEmpty;
            if (!_shown) return;
            if (_zoomFraction is { } fraction)
            {
                _zoomFraction = null;
                double range = _scroll.ExtentSize.Height - _scroll.ViewportSize.Height;
                if (range > 0 && _scroll.SetOffset(new BPoint(_scroll.HorizontalOffset, Math.Round(fraction * range))))
                    _scroll.Arrange(finalRect);
            }
            if (_findReveal is not null) { RevealFindMatch(); _scroll.Arrange(finalRect); }
            _readFraction = ReadFraction();
        }
        finally { _inLayout = false; }
    }

    // The editor takes the whole content box, as it does without a footer; a visible footer sits below the
    // text with a gap, and the editor keeps the rest.
    private sealed class TextAndFooter : UiElement
    {
        private UiElement? Footer => Children.Count > 1 && Children[1].Visibility != UiVisibility.Collapsed ? Children[1] : null;
        protected override BSize MeasureCore(BSize availableSize)
        {
            var text = Children[0].Measure(availableSize);
            if (Footer is not { } footer) return text;
            var below = footer.Measure(new BSize(availableSize.Width, double.PositiveInfinity));
            return new BSize(Math.Max(text.Width, below.Width), text.Height + FooterGap + below.Height);
        }
        protected override void ArrangeCore(BRect finalRect)
        {
            if (Footer is not { } footer)
            {
                Children[0].Arrange(finalRect);
                if (Children.Count > 1) Children[1].Arrange(BRect.Empty);
                return;
            }
            double footerHeight = footer.DesiredSize.Height;
            double textHeight = Math.Max(Children[0].DesiredSize.Height, finalRect.Height - footerHeight - FooterGap);
            Children[0].Arrange(new BRect(finalRect.X, finalRect.Y, finalRect.Width, textHeight));
            footer.Arrange(new BRect(finalRect.X, finalRect.Y + textHeight + FooterGap, finalRect.Width, footerHeight));
        }
    }
}
