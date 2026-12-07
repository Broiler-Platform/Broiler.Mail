using Broiler.Mail.Core.Accounts;
using Broiler.Mail.Linux.Services;

namespace Broiler.Mail.Linux.Tests;

public sealed class LinuxCredentialStoreTests
{
    private static AccountProfile Profile(string host = "imap.example.test") => new()
    {
        Id = AccountId.New(),
        DisplayName = "Test",
        EmailAddress = "user@example.test",
        IncomingServer = new MailServerSettings { Host = host, Port = 993, UserName = "user@example.test", Security = TransportSecurity.Tls },
        OutgoingServer = new MailServerSettings { Host = "smtp.example.test", Port = 465, UserName = "user@example.test", Security = TransportSecurity.Tls },
    };

    [Fact]
    public async Task UsesSecretServiceTransportAndPreservesIdentityBinding()
    {
        var transport = new FakeSecretServiceTransport { Available = true };
        var store = new LinuxCredentialStore(transport);
        var profile = Profile();
        var original = CredentialKey.For(profile, MailProtocol.Imap);
        var changedServer = CredentialKey.For(profile with { IncomingServer = profile.IncomingServer with { Host = "other.example.test" } }, MailProtocol.Imap);

        Assert.Null(await store.ReadAsync(original));
        await store.WriteAsync(original, "s3cr3t-ä");
        Assert.False(store.IsUsingSessionFallback);
        Assert.Equal("s3cr3t-ä", await store.ReadAsync(original));
        Assert.Null(await store.ReadAsync(changedServer));

        await store.DeleteAsync(original);
        Assert.Null(await store.ReadAsync(original));
    }

    [Fact]
    public async Task FallsBackToSessionMemoryWhenSecretServiceIsUnavailable()
    {
        var transport = new FakeSecretServiceTransport { Available = false };
        var store = new LinuxCredentialStore(transport);
        var profile = Profile();
        var original = CredentialKey.For(profile, MailProtocol.Smtp);
        var changedServer = CredentialKey.For(profile with { OutgoingServer = profile.OutgoingServer! with { Host = "other-smtp.example.test" } }, MailProtocol.Smtp);

        await store.WriteAsync(original, "session-only");
        Assert.True(store.IsUsingSessionFallback);
        Assert.Equal("session-only", await store.ReadAsync(original));
        Assert.Null(await store.ReadAsync(changedServer));

        await store.DeleteAsync(original);
        Assert.Null(await store.ReadAsync(original));
    }

    [Fact]
    public async Task RejectsInvalidSecrets()
    {
        var store = new LinuxCredentialStore(new FakeSecretServiceTransport { Available = false });
        var key = CredentialKey.For(Profile(), MailProtocol.Imap);

        await Assert.ThrowsAsync<ArgumentException>(() => store.WriteAsync(key, ""));
        await Assert.ThrowsAsync<ArgumentException>(() => store.WriteAsync(key, "bad\0secret"));
        await Assert.ThrowsAsync<ArgumentException>(() => store.WriteAsync(key, new string('a', 1281)));
    }

    private sealed class FakeSecretServiceTransport : ISecretServiceTransport
    {
        private readonly Dictionary<(string AccountId, string Protocol), (string Binding, string Secret)> _items = new();
        public bool Available { get; set; }

        public bool IsAvailable() => Available;

        public Task<string?> ReadAsync(string accountId, string protocol, string binding, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (_items.TryGetValue((accountId, protocol), out var entry) && entry.Binding == binding)
                return Task.FromResult<string?>(entry.Secret);
            return Task.FromResult<string?>(null);
        }

        public Task WriteAsync(string accountId, string protocol, string binding, string secret, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            _items[(accountId, protocol)] = (binding, secret);
            return Task.CompletedTask;
        }

        public Task DeleteAsync(string accountId, string protocol, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            _items.Remove((accountId, protocol));
            return Task.CompletedTask;
        }
    }
}
