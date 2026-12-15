using Broiler.Mail.Core.Accounts;
using Broiler.Mail.Core.Messages;
using Broiler.Mail.Infrastructure.Persistence;

namespace Broiler.Mail.Tests;

public sealed class MailCachePersistenceTests
{
    [Fact]
    public async Task QuotaFailureDoesNotLoseTheExistingBodyOrPublishTheFailedBodyAsOffline()
    {
        using var directory = new TestDirectory(); using var cache = new BroilerDataMailCache(directory.File("mail.bdb")); cache.SetInitialProfileQuota(256 * 1024);
        var mailbox = new MailboxKey(AccountId.New(), "INBOX", 7);
        await cache.SaveSummariesAsync(mailbox, [Summary(mailbox, 1), Summary(mailbox, 2)], DateTimeOffset.UtcNow);
        await cache.SaveBodyAsync(mailbox, new(Key(mailbox, 1), "retained"));
        var tooLarge = new MailMessageBody(Key(mailbox, 2), "large")
        { EmbeddedImages = new Dictionary<string, MailEmbeddedImage> { ["big"] = new("big", "image/png", new byte[300 * 1024]) } };
        await Assert.ThrowsAsync<IOException>(() => cache.SaveBodyAsync(mailbox, tooLarge));
        Assert.Equal("retained", (await cache.ReadBodyAsync(mailbox, 1))!.PlainText);
        Assert.Null(await cache.ReadBodyAsync(mailbox, 2));
        Assert.False((await cache.ReadSummariesAsync(mailbox, 50)).Single(row => row.Key.Uid == 2).IsBodyCached);
    }

    [Fact]
    public void CorruptDatabaseIsReportedWithoutSilentlyCreatingAnEmptyCache()
    {
        using var directory = new TestDirectory(); directory.Create();
        byte[] corrupt = [1, 2, 3, 4, 5]; File.WriteAllBytes(directory.File("mail.bdb"), corrupt);
        Assert.Throws<InvalidDataException>(() => new BroilerDataMailCache(directory.File("mail.bdb")));
        Assert.Equal(corrupt, File.ReadAllBytes(directory.File("mail.bdb")));
    }

    public static MailMessageSummary Summary(MailboxKey mailbox, uint uid) => new()
    { Key = Key(mailbox, uid), Sender = "Sender", Subject = $"Message {uid}", ReceivedAt = DateTimeOffset.UtcNow };
    public static MailMessageKey Key(MailboxKey mailbox, uint uid) => new(mailbox.AccountId, mailbox.MailboxId, mailbox.UidValidity, uid);
}
