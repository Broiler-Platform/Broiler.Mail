using Broiler.Mail.Core.Messages;
using Broiler.Mail.Infrastructure.Persistence;

namespace Broiler.Mail.Tests;

public sealed class StarCacheTests
{
    [Fact]
    public async Task StarUpdateDoesNotAffectOtherMailboxEpochOrReceiveTime()
    {
        using var directory = new TestDirectory(); using var cache = new BroilerDataMailCache(directory.File("mail.bdb")); var account = TestDirectory.Profile().Id;
        var time = DateTimeOffset.UtcNow.AddDays(-1);
        foreach (string name in new[] { "INBOX", "Archive" })
            await cache.SaveSummariesAsync(new(account, name, 7), [MailCachePersistenceTests.Summary(new(account, name, 7), 1)], time);
        await cache.UpdateStarStateAsync(new(account, "Archive", 7, 1), true);
        Assert.False((await cache.ReadSummariesAsync(new(account, "INBOX", 7), 1))[0].IsStarred);
        Assert.True((await cache.ReadSummariesAsync(new(account, "Archive", 7), 1))[0].IsStarred);
        Assert.Equal(time, (await cache.GetLatestMailboxAsync(account, "Archive"))!.ReceivedAt);
        await Assert.ThrowsAsync<InvalidDataException>(() => cache.UpdateStarStateAsync(new(account, "Archive", 8, 1), true));
    }


}
