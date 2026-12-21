using System.Net;
using System.Net.Sockets;
using Broiler.Mail.Core.Messages;
using Broiler.Mail.Windows.Hosting;
using Broiler.Mail.Windows.Preview;
using Broiler.Media.Image;
using Broiler.Media.Image.Managed;

namespace Broiler.Mail.Windows.Tests;

[Collection("UI theme")]
public sealed class InlineHtmlTests
{
    [Fact]
    public void EmbeddedGifsArePaintedBeyondTheFormerImageLimit()
    {
        const int count = 24;
        byte[] gif = GifImageCodec.Encode(new ImageBuffer(1, 1, [255, 0, 0, 255]));
        var images = Enumerable.Range(0, count).ToDictionary(i => $"gif{i}",
            i => new MailEmbeddedImage($"gif{i}", "image/gif", gif));
        string markup = string.Concat(images.Keys.Select(id => $"<img src='cid:{id}' width='8' height='8'>"));
        var key = new MailMessageKey(new(Guid.NewGuid()), "INBOX", 7, 1);
        using var host = new WindowsHtmlPreviewHost();
        using var surface = Assert.IsType<ScrollableHtmlView>(host.CreateInlineContent(new(key, "Fallback", markup)
        {
            EmbeddedImages = images,
        }));

        var layout = surface.Content.CalculateLayout(640);
        Assert.Equal(count, layout.Diagnostics.Count(box => box.TagName == "img"));
        using var bitmap = surface.Content.PaintTile(0, 1, 640, 100);
        var pixels = bitmap.ToPixelBuffer().Rgba;
        int redPixels = Enumerable.Range(0, pixels.Length / 4).Count(i =>
            pixels[i * 4] == 255 && pixels[i * 4 + 1] == 0 && pixels[i * 4 + 2] == 0 && pixels[i * 4 + 3] == 255);
        Assert.Equal(count * 8 * 8, redPixels);
    }

    [Fact]
    public void LegacyCellAlignmentPositionsLinkedImagesAcrossTheHeader()
    {
        string pixel = RemoteImageBrokerSmokeCheck.Pixel;
        string markup = $$"""
            <table width="640" align="center" border="0" cellpadding="0" cellspacing="0"><tr>
              <td width="112"><img src="data:image/png;base64,{{pixel}}" style="display:block;width:112px;height:32px"></td>
              <td width="10"></td>
              <td align="right"><a href="https://example.test/explicit" style="line-height:0">
                <img src="data:image/png;base64,{{pixel}}" width="72" height="19" style="display:block;width:72px;height:19px;margin:0">
              </a><p style="text-align:right">Account</p></td>
            </tr></table>
            """;
        using var host = new WindowsHtmlPreviewHost();
        var key = new MailMessageKey(new(Guid.NewGuid()), "INBOX", 7, 1);
        using var surface = Assert.IsType<ScrollableHtmlView>(host.CreateInlineContent(new(key, "Fallback", markup)));
        var layout = surface.Content.CalculateLayout(720);
        var table = Assert.Single(layout.Diagnostics, box => box.TagName == "table");
        var images = layout.Diagnostics.Where(box => box.TagName == "img").ToArray();

        Assert.Equal(2, images.Length);
        Assert.InRange(table.BorderBox.X, 39, 41);
        Assert.InRange(table.BorderBox.Width, 639, 641);
        Assert.InRange(images[1].BorderBox.Width, 71, 73);
        Assert.InRange(images[1].BorderBox.X, 607, 609);
    }

    [Fact]
    public void InlineZoomUsesSystemTextDefaultAndClampsWhileReflowingLongMail()
    {
        using var host = new WindowsHtmlPreviewHost(() => Broiler.UI.Standard.StandardThemeTokens.Light.WithTextScale(1.5));
        var key = new MailMessageKey(new(Guid.NewGuid()), "INBOX", 7, 1);
        using var surface = host.CreateInlineContent(new(key, "Fallback", string.Concat(Enumerable.Repeat("<p>Long inline message with readable text.</p>", 100))));
        var html = Assert.IsType<ScrollableHtmlView>(surface);
        Assert.Equal(1.5, html.Zoom);
        html.Measure(new(640, 480)); html.Arrange(new(0, 0, 640, 480));
        double normalHeight = html.Scroll.ExtentSize.Height;
        for (int i = 0; i < 30; i++) html.ZoomBy(1);
        Assert.Equal(3, html.Zoom); Assert.False(html.CanZoomIn);
        html.Measure(new(640, 480)); html.Arrange(new(0, 0, 640, 480));
        Assert.True(html.Scroll.ExtentSize.Height > normalHeight);
        for (int i = 0; i < 30; i++) html.ZoomBy(-1);
        Assert.Equal(0.5, html.Zoom); Assert.False(html.CanZoomOut);
        html.ResetZoom(); Assert.Equal(1.5, html.Zoom);
        host.ApplyTheme(Broiler.UI.Standard.StandardThemeTokens.Dark.WithTextScale(1.25));
        Assert.Equal(1.25, html.Zoom);
        html.ZoomBy(1); double custom = html.Zoom;
        host.ApplyTheme(Broiler.UI.Standard.StandardThemeTokens.Light.WithTextScale(1.75));
        Assert.Equal(custom, html.Zoom);
        html.ResetZoom(); Assert.Equal(1.75, html.Zoom);
    }

    [Fact]
    public void ManagedPaintFailureIsReportedOnceAndStopsRepeatedRendering()
    {
        using var host = new WindowsHtmlPreviewHost { RendererProvider = () => throw new InvalidOperationException("Fixture renderer unavailable") };
        var key = new MailMessageKey(new(Guid.NewGuid()), "INBOX", 7, 1);
        using var surface = host.CreateInlineContent(new(key, "Fallback", "<p>Readable</p>"));
        int failures = 0;
        ((Broiler.Mail.Application.Preview.IInlineHtmlReader)surface).RenderingFailed += (_, _) => failures++;
        using var session = new Broiler.UI.Standard.StandardUiSessionBuilder().Build(new UiHost());
        session.AddRoot(surface); session.RenderFrame(); session.RenderFrame();
        Assert.Equal(1, failures);
    }

    private sealed class UiHost : Broiler.UI.IUiHost
    {
        public Broiler.Graphics.Geometry.BSize ViewportSize => new(640, 480); public double Scale => 1;
        public Broiler.Graphics.RenderList.BRenderList CreateRenderList(int capacity = 0) => new(capacity);
        public void Invalidate(Broiler.UI.UiInvalidation invalidation) { }
        public void Present(Broiler.Graphics.RenderList.BRenderList renderList) { }
    }

    [Fact]
    public void InlineSurfaceRendersRestrictedMailWithoutOpeningAWindowOrFetchingResources()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0); listener.Start();
        string target = $"http://127.0.0.1:{((IPEndPoint)listener.LocalEndpoint).Port}/blocked";
        var key = new MailMessageKey(new(Guid.NewGuid()), "INBOX", 7, 1);
        using var host = new WindowsHtmlPreviewHost();
        string markup = $$"""
            <base href="{{target}}"><meta http-equiv="refresh" content="0;url={{target}}">
            <link rel="stylesheet" href="{{target}}">
            <style>@import url('{{target}}'); @font-face { font-family: hostile; src: url('{{target}}'); }</style>
            <h1>Inline fixture</h1><table><tr><td>Readable</td></tr></table>
            <p style="background-image:url('{{target}}')" onclick="fetch('{{target}}')">Body</p>
            <script>fetch('{{target}}')</script><iframe src="{{target}}"></iframe><object data="{{target}}"></object>
            <video poster="{{target}}"><source src="{{target}}"></video><img src="{{target}}" srcset="{{target}} 2x">
            <a href="file:///C:/private.txt">Local file</a><a href="javascript:alert(1)">Active link</a>
            <a href="https://example.test/explicit" ping="{{target}}">Explicit link</a>
            """;
        using var surface = host.CreateInlineContent(new(key, "Fallback", markup));
        var html = Assert.IsType<ScrollableHtmlView>(surface);
        var layout = html.Content.CalculateLayout(640);
        Assert.True(layout.ContentHeight > 0); Assert.Contains(layout.Diagnostics, box => box.TagName == "table");
        Assert.All(layout.Links, link => Assert.Equal("https://example.test/explicit", link.Href));
        using var bitmap = html.Content.PaintTile(0, 1, 640, 256);
        Assert.NotEmpty(bitmap.ToPixelBuffer().Rgba);
        Assert.False(listener.Pending());
    }
}
