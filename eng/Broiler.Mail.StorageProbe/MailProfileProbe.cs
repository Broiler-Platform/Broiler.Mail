using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Broiler.Mail.Core.Accounts;
using Broiler.Mail.Core.Messages;
using Broiler.Mail.Core.Services;
using Broiler.Mail.Infrastructure.Persistence;

namespace Broiler.Mail.StorageProbe;

internal static class MailProfileProbe
{
    internal static async Task<int> RunAsync(string directory, int quotaMiB)
    {
        if (quotaMiB is < 32 or > 256) throw new ArgumentOutOfRangeException(nameof(quotaMiB));
        if (Directory.Exists(directory) || File.Exists(directory)) throw new IOException("Choose a new probe directory.");
        long quota = quotaMiB * 1024L * 1024L;
        int count = quotaMiB - 2;
        using var profile = MailProfile.Open(Path.Combine(directory, "source"), MailCacheBackend.BroilerData);
        var storage = new ProfileStorageService(profile);
        await storage.SetPolicyAsync(new(quota, OfflineDownloadPolicy.HeadersOnly));
        var cache = profile.OpenCache();
        var mailbox = new MailboxKey(AccountId.New(), "INBOX", 7);
        var rows = Enumerable.Range(1, count).Select(i => new MailMessageSummary
        {
            Key = new(mailbox.AccountId, mailbox.MailboxId, mailbox.UidValidity, (uint)i),
            Subject = $"Saved fixture {i}", Sender = "sender@example.test"
        }).ToArray();
        await cache.SaveSummariesAsync(mailbox, rows, DateTimeOffset.UtcNow);
        foreach (var row in rows)
            await cache.SaveBodyAsync(mailbox, new(row.Key, "Saved preview", Html(row.Key.Uid)));
        long bytes = (await storage.GetInfoAsync()).DatabaseBytes;
        if (bytes < quota * 9 / 10 || bytes > quota) throw new InvalidDataException("Profile is outside the near-quota target.");
        await new CacheRecoveryJournal(profile.CachePath + ".recovery.json").RecordFlagAsync(rows[0].Key, "seen", true);
        var timer = Stopwatch.StartNew();
        string backup = await storage.CreateBackupAsync(Path.Combine(directory, "backup"));
        double backupMs = timer.Elapsed.TotalMilliseconds;
        timer.Restart();
        string restored = await storage.RestoreBackupAsync(backup, Path.Combine(directory, "restored"));
        double restoreMs = timer.Elapsed.TotalMilliseconds;
        using var restoredProfile = MailProfile.Open(restored);
        var restoredStorage = new ProfileStorageService(restoredProfile);
        if ((await restoredStorage.GetInfoAsync()).DownloadedBodyCount != count ||
            await restoredStorage.GetPendingRecoveryCountAsync() != 1)
            throw new InvalidDataException("Restored body count or pending receipt differs.");
        foreach (var row in new[] { rows[0], rows[count / 2], rows[^1] })
        {
            var actual = await restoredProfile.OpenCache().ReadBodyAsync(mailbox, row.Key.Uid);
            if (actual?.HtmlText is not { } html || Hash(html) != Hash(Html(row.Key.Uid)))
                throw new InvalidDataException("Restored body hash differs.");
        }
        if ((await restoredStorage.RepairAsync()).Repaired != 1 || await storage.GetPendingRecoveryCountAsync() != 1)
            throw new InvalidDataException("Restored recovery affected the live profile.");
        using var process = Process.GetCurrentProcess();
        Console.WriteLine(FormattableString.Invariant(
            $"rows={count} quotaBytes={quota} databaseBytes={bytes} backupMs={backupMs:F2} restoreMs={restoreMs:F2} peakWorkingSet={process.PeakWorkingSet64}"));
        return 0;
    }

    private static string Html(uint uid) => uid.ToString("D10", CultureInfo.InvariantCulture) + new string('a', 1024 * 1024 - 10);
    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
