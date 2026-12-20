using Broiler.Graphics.Geometry;
using Broiler.Graphics.RenderList;
using Broiler.Mail.Application.Preview;
using Broiler.Mail.Application.Views;
using Broiler.Mail.Core.Accounts;
using Broiler.Mail.Core.Services;
using Broiler.Mail.Infrastructure.Mail;
using Broiler.Mail.Infrastructure.Mime;
using Broiler.Mail.Tests;
using Broiler.UI;
using Broiler.UI.Button.Standard;
using Broiler.UI.Standard;

internal static class AttachmentSaveProbe
{
    internal static async Task RunAsync()
    {
        const string filename = "Bericht – März.pdf";
        var payload = new byte[3 * 1024 * 1024];
        new Random(5).NextBytes(payload);
        var original = "From: sender@example.test\r\nTo: fixture@example.test\r\nSubject: Attachment fixture\r\n" +
            "Content-Type: multipart/mixed; boundary=fixture\r\n\r\n--fixture\r\nContent-Type: text/plain\r\n\r\nFixture body\r\n" +
            "--fixture\r\nContent-Type: application/pdf\r\nContent-Disposition: attachment; filename*=UTF-8''Bericht%20%E2%80%93%20M%C3%A4rz.pdf\r\n" +
            "Content-Transfer-Encoding: base64\r\n\r\n" + Convert.ToBase64String(payload, Base64FormattingOptions.InsertLineBreaks) + "\r\n--fixture--\r\n";
        using var files = new IntentProbeDirectory();
        await using var imap = new LocalImapServer(TransportSecurity.Tls);
        imap.Messages.Add(new(1, original));
        var account = new AccountProfile
        {
            Id = AccountId.New(), DisplayName = "Fixture", EmailAddress = "fixture@example.test",
            IncomingServer = new() { Host = "127.0.0.1", Port = imap.Port, UserName = "test", Security = TransportSecurity.Tls },
        };
        var credentials = new FixtureCredentials();
        await credentials.WriteAsync(CredentialKey.For(account, MailProtocol.Imap), LocalImapServer.Password);
        var receiver = new ImapMailReceiver(credentials, (_, certificate, _, _) =>
            certificate?.GetCertHashString() == imap.Certificate.GetCertHashString(), TimeSpan.FromSeconds(12));

        // Decode the received MIME and use the reader's actual Save as button with a fixture picker.
        var row = (await receiver.GetInboxAsync(account, 1)).Messages.Single();
        var body = await receiver.GetBodyAsync(account, row.Key);
        Check(body.Attachments?.Single().FileName == filename, "RFC 2231 filename");
        int before = Fetches();
        string destination = Path.Combine(files.Path, filename);
        var picker = new Picker(destination);
        var dispatcher = new StandardQueuedUiDispatcher();
        using var strip = new MessageAttachmentStrip(account, body, new MessageAttachmentReader(receiver, receiver),
            picker, () => true, () => { }, null);
        using var session = new StandardUiSessionBuilder().WithDispatcher(dispatcher).Build(new Host());
        session.AddRoot(strip);
        session.RenderFrame();
        FindSave(strip).Click();
        var deadline = System.Diagnostics.Stopwatch.StartNew();
        while (strip.IsBusy && deadline.Elapsed < TimeSpan.FromSeconds(15))
        {
            dispatcher.Drain();
            Thread.Sleep(10);
        }

        Check(!strip.IsBusy && picker.Requests == 1 && picker.SuggestedName == filename, "one Save as invocation and suggested filename");
        Check(File.Exists(destination) && File.ReadAllBytes(destination).AsSpan().SequenceEqual(payload), "saved bytes");
        Check(Fetches() == before + 1 && !imap.Commands.Any(command => command is "STORE" or "EXPUNGE"), "one read-only source fetch");
        Check(strip.Status.Contains("3.0 MiB", StringComparison.Ordinal), "completion status");
        Console.WriteLine("PASS 3 MiB reader Save as: RFC 2231 name, exact bytes and one read-only loopback TLS source fetch.");

        int Fetches() => imap.MailCommands.Count(command => command.Contains("BODY.PEEK[]", StringComparison.Ordinal));
    }

    private static StandardButton FindSave(UiElement element)
    {
        foreach (var child in Descendants(element))
            if (child is StandardButton { Text: "Save as…" } button) return button;
        throw new InvalidOperationException("Save as button missing.");
    }

    private static IEnumerable<UiElement> Descendants(UiElement element)
    {
        yield return element;
        foreach (var child in element.Children)
            foreach (var descendant in Descendants(child))
                yield return descendant;
    }

    private static void Check(bool success, string check)
    {
        if (!success) throw new InvalidOperationException($"3 MiB attachment save failed: {check}.");
    }

    private sealed class Picker(string destination) : IMailFilePicker
    {
        public int Requests { get; private set; }
        public string? SuggestedName { get; private set; }
        public MailFilePickerCapabilities Capabilities => MailFilePickerCapabilities.SaveFile | MailFilePickerCapabilities.LocalPaths;
        public Task<MailFilePick<IMailWritableFile>> PickSaveFileAsync(MailFileRequest request, CancellationToken token = default)
        {
            Requests++;
            SuggestedName = request.SuggestedFileName;
            return Task.FromResult(MailFilePick<IMailWritableFile>.Picked(new LocalMailWritableFile(destination)));
        }
        public Task<MailFilePick<IMailReadableFile>> PickOpenFileAsync(MailFileRequest request, CancellationToken token = default) =>
            Task.FromResult(MailFilePick<IMailReadableFile>.Canceled);
        public Task<MailFilePick<IMailPickedDirectory>> PickDirectoryAsync(MailFileRequest request, CancellationToken token = default) =>
            Task.FromResult(MailFilePick<IMailPickedDirectory>.Canceled);
    }

    private sealed class Host : IUiHost
    {
        public BSize ViewportSize => new(1100, 720);
        public double Scale => 1;
        public BRenderList CreateRenderList(int capacity = 0) => new(capacity);
        public void Invalidate(UiInvalidation value) { }
        public void Present(BRenderList value) { }
    }
}
