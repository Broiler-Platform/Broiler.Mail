using System;
using System.IO;
using Broiler.Graphics.Geometry;
using Broiler.Graphics.Imaging;
using Broiler.Graphics.Rendering;
using Broiler.Graphics.RenderList;
using Broiler.Graphics.Resources;
using Broiler.Mail.Core.Accounts;
using Broiler.Mail.Core.Services;
using Broiler.Mail.Linux.Hosting;
using Broiler.UI;
using Broiler.UI.Label.Standard;
using Broiler.UI.Standard;

namespace Broiler.Mail.Linux.Tests;

public sealed class LinuxMailHostTests
{
    [Fact]
    public void LinuxMailUiHostForwardsClipboardCaretAndSystemSettings()
    {
        using var renderer = new RecordingRenderer();
        using var surface = new TestSurface();
        string? clipboardValue = null;
        var host = new LinuxMailUiHost(
            renderer,
            surface,
            () => clipboardValue,
            text => clipboardValue = text);

        Assert.False(host.TryGetText(out _));
        host.SetText("hello linux");
        Assert.True(host.TryGetText(out var pasted));
        Assert.Equal("hello linux", pasted);

        var owner = new StandardLabel();
        var caret = new UiTextCaretInfo(owner, new BRect(10, 20, 2, 16), 5, 5, 0, false);
        host.PublishCaret(caret);
        Assert.Equal(caret, host.CurrentCaret);
        host.ClearCaret(new StandardLabel());
        Assert.NotNull(host.CurrentCaret);
        host.ClearCaret(owner);
        Assert.Null(host.CurrentCaret);

        int settingsEvents = 0;
        host.SettingsChanged += (_, _) => settingsEvents++;
        host.UpdateSettings(UiSystemSettings.Default);
        Assert.Equal(0, settingsEvents);
        host.UpdateSettings(UiSystemSettings.Default with { ColorScheme = UiColorScheme.Dark });
        Assert.Equal(1, settingsEvents);
    }

    [Fact]
    public async Task LinuxMailSessionRendersAndFlushesDraftOnClose()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), "broiler-mail-linux-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            using var renderer = new RecordingRenderer();
            using var surface = new TestSurface();
            var host = new LinuxMailUiHost(renderer, surface, () => null, _ => { });
            var credentials = new InMemoryCredentialStore();

            using (var app = CompositionRoot.CreateApplication(tempDir, credentials))
            {
                await app.Accounts.SaveAsync(new AccountProfile
                {
                    Id = AccountId.New(),
                    DisplayName = "Linux User",
                    EmailAddress = "linux@example.test",
                    IncomingServer = new MailServerSettings { Host = "imap.example.test", Port = 993, UserName = "linux@example.test", Security = TransportSecurity.Tls },
                    OutgoingServer = new MailServerSettings { Host = "smtp.example.test", Port = 465, UserName = "linux@example.test", Security = TransportSecurity.Tls },
                });
                await app.InitializeAsync();

                using var session = new LinuxMailSession(app, host);
                var renderList = session.RenderFrame();
                Assert.NotNull(renderList);
                Assert.Same(renderList, host.LastRenderList);

                Assert.True(session.Model.Composer.StartNew());
                session.Model.Composer.Edit("to@example.test", "", "", "Linux Draft", "Persisted on close");
                Assert.True(await session.TryCloseAsync(message => throw new InvalidOperationException(message)));
            }

            using var reopened = CompositionRoot.CreateApplication(tempDir, credentials);
            await reopened.InitializeAsync();
            Assert.Equal("Linux Draft", reopened.LoadedDraft.Draft?.Draft.Subject);
        }
        finally
        {
            StandardControlPaint.ApplyTheme(StandardThemeTokens.Light);
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public async Task RefusedCloseKeepsDraftEditableAndAllowsRetry()
    {
        using var renderer = new RecordingRenderer();
        using var surface = new TestSurface();
        var credentials = new InMemoryCredentialStore();
        string directory = Path.Combine(Path.GetTempPath(), "broiler-mail-close-" + Guid.NewGuid().ToString("N"));
        try
        {
            using var seed = CompositionRoot.CreateApplication(directory, credentials);
            await seed.Accounts.SaveAsync(new AccountProfile
            {
                Id = AccountId.New(), DisplayName = "Fixture", EmailAddress = "reader@example.test",
                IncomingServer = new MailServerSettings { Host = "imap.example.test", Port = 993, UserName = "reader" },
            });
            var drafts = new RejectingDraftStore();
            using var app = new Application.MailApplication(seed.Accounts, seed.Settings, seed.Receiver, seed.Sender, credentials, drafts);
            await app.InitializeAsync();
            using var mail = new LinuxMailSession(app, new LinuxMailUiHost(renderer, surface));
            Assert.True(mail.Model.Composer.StartNew());
            mail.Model.Composer.Edit("", "", "", "First draft", "Synthetic");
            var messages = new List<string>();
            Assert.False(await DrainCloseAsync(mail, messages));
            Assert.Single(messages);
            mail.Model.Composer.Edit("", "", "", "Retry draft", "Synthetic");
            drafts.Reject = false;
            Assert.True(await DrainCloseAsync(mail, messages));
            Assert.Equal("Retry draft", (await drafts.LoadAsync()).Draft?.Draft.Subject);
        }
        finally
        {
            StandardControlPaint.ApplyTheme(StandardThemeTokens.Light);
            if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
        }
    }

    private static async Task<bool> DrainCloseAsync(LinuxMailSession mail, List<string> messages)
    {
        var close = mail.TryCloseAsync(messages.Add);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        while (!close.IsCompleted)
        {
            mail.Drain();
            await Task.Delay(1, timeout.Token);
        }
        return await close;
    }

    private sealed class RejectingDraftStore : IDraftStore
    {
        private readonly Application.Persistence.MemoryDraftStore _inner = new();
        public bool Reject { get; set; } = true;
        public bool IsPersistent => true;
        public Task<Core.Messages.DraftStoreState> LoadAsync(CancellationToken token = default) => _inner.LoadAsync(token);
        public Task<Core.Messages.DraftStoreState> SaveAsync(long revision, Core.Messages.DraftSnapshot? draft, CancellationToken token = default) =>
            Reject ? Task.FromException<Core.Messages.DraftStoreState>(new IOException("Synthetic draft write failure.")) : _inner.SaveAsync(revision, draft, token);
    }

    private sealed class InMemoryCredentialStore : ICredentialStore
    {
        private readonly Dictionary<CredentialKey, string> _items = new();
        public Task<string?> ReadAsync(CredentialKey key, CancellationToken cancellationToken = default) =>
            Task.FromResult(_items.TryGetValue(key, out var secret) ? secret : null);
        public Task WriteAsync(CredentialKey key, string secret, CancellationToken cancellationToken = default)
        {
            _items[key] = secret;
            return Task.CompletedTask;
        }
        public Task DeleteAsync(CredentialKey key, CancellationToken cancellationToken = default)
        {
            _items.Remove(key);
            return Task.CompletedTask;
        }
    }

    private sealed class TestSurface : IBroilerSurface
    {
        public BSize Size { get; private set; } = new(1280, 800);
        public double DpiScale { get; private set; } = 1.0;
        public void Resize(BSize size, double dpiScale) { Size = size; DpiScale = dpiScale; }
        public void Dispose() { }
    }

    private sealed class RecordingRenderer : IBroilerRenderer
    {
        public BRenderList? LastList { get; private set; }
        public void Render(IBroilerSurface surface, BRenderList renderList, BFrameContext frameContext) => LastList = renderList;
        public IBroilerSurface CreateSurface(BSurfaceDescriptor descriptor) => throw new NotSupportedException();
        public BImageHandle CreateImage(ReadOnlySpan<byte> encodedImage) => BImageHandle.Invalid;
        public BImageHandle CreateImage(BPixelBuffer pixels) => BImageHandle.Invalid;
        public void ReleaseImage(BImageHandle image) { }
        public BBitmap RenderToImage(BRenderList renderList, BSurfaceDescriptor descriptor, BFrameContext frameContext) => throw new NotSupportedException();
        public void Dispose() { }
    }
}
