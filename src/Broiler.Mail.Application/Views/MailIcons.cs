// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   19
// Annotated:        0/19
// Exempt:           0
// Human-reviewed:   0/19
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       19
//
// GENERATED - DO NOT EDIT MANUALLY

using Broiler.Graphics.Color;
using Broiler.Graphics.Geometry;
using Broiler.Graphics.RenderList;

namespace Broiler.Mail.Application.Views;

/// <summary>Mail toolbar icons in a 16 by 16 coordinate space.</summary>
internal static class MailIcons
{
    internal static void Close(BRenderList list, BRect box, BColor color)
    {
        var pen = new Pen(list, box, color);
        pen.Line(4, 4, 12, 12);
        pen.Line(12, 4, 4, 12);
    }

    internal static void More(BRenderList list, BRect box, BColor color)
    {
        var pen = new Pen(list, box, color);
        foreach (int x in new[] { 3, 8, 13 }) pen.Dot(x, 8);
    }

    internal static void Folders(BRenderList list, BRect box, BColor color)
    {
        var pen = new Pen(list, box, color);
        pen.Line(2, 3, 14, 3);
        pen.Line(2, 8, 14, 8);
        pen.Line(2, 13, 14, 13);
    }

    internal static void Previous(BRenderList list, BRect box, BColor color) => Arrow(list, box, color, -1, 0);
    internal static void Next(BRenderList list, BRect box, BColor color) => Arrow(list, box, color, 1, 0);
    internal static void Up(BRenderList list, BRect box, BColor color) => Arrow(list, box, color, 0, -1);
    internal static void Down(BRenderList list, BRect box, BColor color) => Arrow(list, box, color, 0, 1);

    private static void Arrow(BRenderList list, BRect box, BColor color, int dx, int dy)
    {
        var pen = new Pen(list, box, color);
        double x = 8 + 5 * dx, y = 8 + 5 * dy;
        pen.Line(8 - 5 * dx, 8 - 5 * dy, x, y);
        pen.Line(x - 4 * dx + 4 * dy, y - 4 * dy - 4 * dx, x, y);
        pen.Line(x - 4 * dx - 4 * dy, y - 4 * dy + 4 * dx, x, y);
    }

    internal static void Minus(BRenderList list, BRect box, BColor color) => new Pen(list, box, color).Line(3, 8, 13, 8);

    internal static void Plus(BRenderList list, BRect box, BColor color)
    {
        Minus(list, box, color);
        new Pen(list, box, color).Line(8, 3, 8, 13);
    }

    internal static void AccountTools(BRenderList list, BRect box, BColor color)
    {
        var pen = new Pen(list, box, color);
        for (int i = 0; i < 3; i++)
        {
            double y = 3 + i * 5, x = i == 1 ? 10 : 6;
            pen.Line(2, y, 14, y);
            pen.Line(x, y - 1.8, x, y + 1.8);
        }
    }

    internal static void Star(BRenderList list, BRect box, BColor color, bool filled)
    {
        var pen = new Pen(list, box, color);
        var previous = Vertex(9);
        for (int i = 0; i < 10; i++)
        {
            var next = Vertex(i);
            if (filled) pen.Triangle(new BPoint(8, 8), previous, next);
            else pen.Line(previous.X, previous.Y, next.X, next.Y, 1.15);
            previous = next;
        }

        static BPoint Vertex(int i)
        {
            double angle = Math.PI * i / 5 - Math.PI / 2;
            double radius = i % 2 == 0 ? 7 : 3.2;
            return new BPoint(8 + radius * Math.Cos(angle), 8 + radius * Math.Sin(angle));
        }
    }

    private readonly struct Pen(BRenderList list, BRect box, BColor color)
    {
        private double Scale => Math.Min(box.Width, box.Height) / 16;
        private BPoint Point(BPoint p) => new(
            box.Left + box.Width / 2 + (p.X - 8) * Scale,
            box.Top + box.Height / 2 + (p.Y - 8) * Scale);

        internal void Triangle(BPoint a, BPoint b, BPoint c) => list.FillTriangle(Point(a), Point(b), Point(c), color);

        internal void Dot(double x, double y)
        {
            var p = Point(new BPoint(x, y));
            double r = 1.35 * Scale;
            list.FillRoundedRect(new BRect(p.X - r, p.Y - r, 2 * r, 2 * r), color, r, r);
        }

        internal void Line(double x1, double y1, double x2, double y2, double width = 1.6)
        {
            double dx = x2 - x1, dy = y2 - y1;
            double normal = width / (2 * Math.Sqrt(dx * dx + dy * dy));
            double nx = -dy * normal, ny = dx * normal;
            var a = new BPoint(x1 + nx, y1 + ny);
            var b = new BPoint(x2 + nx, y2 + ny);
            var c = new BPoint(x2 - nx, y2 - ny);
            var d = new BPoint(x1 - nx, y1 - ny);
            Triangle(a, b, c);
            Triangle(a, c, d);
        }
    }
}
