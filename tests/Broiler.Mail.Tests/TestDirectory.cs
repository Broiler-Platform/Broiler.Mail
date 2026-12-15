using Broiler.Mail.Core.Accounts;
using Broiler.Mail.Infrastructure.Persistence;

namespace Broiler.Mail.Tests;

public sealed class TestDirectory : IDisposable
{
    private readonly List<BroilerDataMailCache> _caches = [];

    public string Root { get; } = Path.Combine(Path.GetTempPath(), "Broiler.Mail.Tests", Guid.NewGuid().ToString("N"));
    public string File(string name) => Path.Combine(Root, name);
    public void Create() => Directory.CreateDirectory(Root);
    public BroilerDataMailCache OpenCache(string name = "mail.bdb")
    {
        var cache = new BroilerDataMailCache(File(name));
        _caches.Add(cache);
        return cache;
    }

    public void Dispose()
    {
        foreach (var cache in _caches) cache.Dispose();
        if (Directory.Exists(Root))
            Directory.Delete(Root, recursive: true);
    }

    public static AccountProfile Profile() => new()
    {
        Id = AccountId.New(), DisplayName = "Test account", EmailAddress = "test@example.test",
        IncomingServer = new() { Host = "imap.example.test", Port = 993, UserName = "test@example.test" },
    };
}
