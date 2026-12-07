namespace Broiler.Mail.StorageProbe;

using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using Broiler.Mail.Core.Accounts;
using Broiler.Mail.Core.Messages;
using Broiler.Mail.Core.Services;
using Broiler.Mail.Infrastructure.Persistence;

internal static class MailBenchmark
{
    internal static async Task<int> Run(string backend, int rows, string work, string output, bool multipleAccounts = false)
    {
        var storageBackend = backend switch
        {
            "journal" => MailCacheBackend.BroilerData,
            "sqlite" => MailCacheFactory.ResolveBackend("sqlite"),
            _ => throw new ArgumentException("Expected a supported storage backend.", nameof(backend))
        };
        if (rows < 100 || rows % 4 != 0) throw new ArgumentException("Expected a row count of at least 100 divisible by four.", nameof(rows));

        using var export = new StreamWriter(new FileStream(output, FileMode.CreateNew, FileAccess.Write)) { AutoFlush = true };
        bool failed = false;
        int perFolder = rows / 4;
        var account = new AccountId(Guid.Parse("11111111-2222-3333-4444-555555555555"));
        MailboxKey[] folders = new[] { "INBOX", "Sent", "Archive", "Projects" }.Select(name => new MailboxKey(account, name, 1)).ToArray();
        if (multipleAccounts)
        {
            var otherAccount = new AccountId(Guid.Parse("22222222-3333-4444-5555-666666666666"));
            folders[2] = new MailboxKey(otherAccount, "INBOX", 1);
            folders[3] = new MailboxKey(otherAccount, "Sent", 1);
        }
        DateTimeOffset epoch = new(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);

        for (int trial = -1; trial < 7; trial++)
        {
            string directory = Directory.CreateDirectory(Path.Combine(work, $"mail-{trial + 1}")).FullName;
            IMailCache? cache = null;
            MailProfile? profile = null;
            string operation = "initialize";
            try
            {
                await Measure("initialize", () =>
                {
                    cache = Open();
                    return Task.CompletedTask;
                });
                await Measure("import", async () =>
                {
                    foreach (MailboxKey folder in folders)
                        foreach (int[] batch in Enumerable.Range(1, perFolder).Chunk(500))
                            await cache!.SaveSummariesAsync(folder, batch.Select(uid => Summary(folder, uid)).ToArray(), epoch);
                });
                await Measure("inbox_page", () => Page(folders[0], perFolder));
                await Measure("switch_folder", () => Page(folders[1], perFolder));
                if (multipleAccounts)
                    await Measure("switch_account", () => Page(folders[2], perFolder));
                var key = Key(folders[0], perFolder);
                string bodyText = new('b', 2048);
                await Measure("save_body", () => cache!.SaveBodyAsync(folders[0], new MailMessageBody(key, bodyText)));
                await Measure("retrieve_body", async () =>
                {
                    var body = await cache!.ReadBodyAsync(folders[0], (uint)perFolder);
                    if (body?.PlainText != bodyText) throw new InvalidOperationException("Decoded body differs.");
                });
                await Measure("mark_read", () => ((IMailReadStateCache)cache!).UpdateReadStateAsync(key, true));
                if (!(await cache!.ReadSummariesAsync(folders[0], 1))[0].IsRead)
                    throw new InvalidOperationException("Read state differs.");
                await Measure("delete", () => ((IMailDeleteCache)cache!).ReconcilePermanentDeleteAsync(key));
                await Page(folders[0], perFolder - 1);
                await Measure("sync_25", () => cache!.SaveSummariesAsync(folders[0],
                    Enumerable.Range(perFolder + 1, 25).Select(uid => Summary(folders[0], uid)).ToArray(), epoch.AddMinutes(1)));
                await Measure("reopen_page", async () =>
                {
                    Close();
                    cache = Open();
                    await Page(folders[0], perFolder + 25);
                });

                if (multipleAccounts && cache is IMailLocalSearch localSearch && cache is IMailSearchIndex searchIndex)
                {
                    operation = "prepare_profile_workload";
                    var retainedKey = Key(folders[0], perFolder + 25);
                    await cache.SaveBodyAsync(folders[0], new MailMessageBody(retainedKey, "Saved preview")
                    {
                        RetainedBodyText = new string('a', 34_000) + " retained migration phrase"
                    });
                    var query = new MailHeaderSearchQuery(account, $"Subject {perFolder + 25}") { Field = MailHeaderSearchField.Subject };
                    await Measure("literal_search", () => VerifySearch(query));
                    await Measure("index_rebuild", () => searchIndex.RebuildSearchIndexAsync());
                    await Measure("retained_search", () => VerifySearch(query with
                    {
                        Text = "retained migration phrase", Field = MailHeaderSearchField.IndexedRetainedBody
                    }));

                    if (profile is { } current)
                    {
                        var storage = new ProfileStorageService(current);
                        string backup = string.Empty;
                        string restored = string.Empty;
                        await Measure("verified_backup", async () =>
                        {
                            backup = await storage.CreateBackupAsync(Path.Combine(directory, "backup"));
                        });
                        await Measure("verified_restore", async () =>
                        {
                            restored = await storage.RestoreBackupAsync(backup, Path.Combine(directory, "restored"));
                        });
                        using var restoredProfile = MailProfile.Open(restored);
                        var restoredCache = restoredProfile.OpenCache();
                        var body = await restoredCache.ReadBodyAsync(folders[0], retainedKey.Uid);
                        if (restoredProfile.Manifest.ProfileId != current.Manifest.ProfileId ||
                            body?.RetainedBodyText?.EndsWith(" retained migration phrase", StringComparison.Ordinal) != true)
                            throw new InvalidDataException("Profile or retained body differs after restore.");
                    }

                    async Task VerifySearch(MailHeaderSearchQuery search)
                    {
                        var result = await localSearch.SearchHeadersAsync(search);
                        if (result.Messages.Single().Key != retainedKey)
                            throw new InvalidDataException("Search returned an unexpected message.");
                    }
                }
            }
            catch (Exception ex)
            {
                failed = true;
                Write(new MailSample(backend, rows, trial, operation, "failed", null, null, null, ex.Message));
                break;
            }
            finally
            {
                Close();
                Directory.Delete(directory, recursive: true);
            }

            IMailCache Open()
            {
                if (!multipleAccounts) return MailCacheFactory.Create(directory, storageBackend);
                profile = MailProfile.Open(directory, storageBackend);
                return profile.OpenCache();
            }

            void Close()
            {
                if (profile is not null) profile.Dispose();
                else (cache as IDisposable)?.Dispose();
                profile = null;
                cache = null;
            }

            async Task Page(MailboxKey folder, int last)
            {
                var page = await cache!.ReadSummariesAsync(folder, 20);
                if (page.Count != 20 || page[0].Key.Uid != last ||
                    page.Any(row => !folder.Contains(row.Key) || row.Sender != Sender(folder, row.Key.Uid) || row.Subject != $"Subject {row.Key.Uid}"))
                    throw new InvalidOperationException("Mailbox summary page differs.");
            }

            async Task Measure(string name, Func<Task> action)
            {
                operation = name;
                long allocated = GC.GetTotalAllocatedBytes(precise: true);
                long start = Stopwatch.GetTimestamp();
                await action();
                double elapsed = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                long managed = GC.GetTotalAllocatedBytes(precise: true) - allocated;
                using var process = Process.GetCurrentProcess();
                Write(new MailSample(backend, rows, trial, name, "passed", elapsed, managed, process.PeakWorkingSet64, null));
            }
        }
        return failed ? 1 : 0;

        MailMessageSummary Summary(MailboxKey folder, int uid) => new()
        {
            Key = Key(folder, uid), Sender = Sender(folder, (uint)uid),
            Subject = $"Subject {uid}", ReceivedAt = epoch.AddSeconds(uid)
        };
        string Sender(MailboxKey folder, uint uid) => folder.AccountId == account
            ? $"sender{uid % 31}@example.test"
            : $"other{uid % 31}@example.test";
        static MailMessageKey Key(MailboxKey folder, int uid) => new(folder.AccountId, folder.MailboxId, folder.UidValidity, (uint)uid);
        void Write(MailSample sample) => export.WriteLine(JsonSerializer.Serialize(sample, MailBenchJson.Default.MailSample));
    }
}

internal sealed record MailSample(string Backend, int Rows, int Trial, string Operation, string Status,
    double? Milliseconds, long? ManagedBytes, long? PeakWorkingSet, string? Error);

[JsonSerializable(typeof(MailSample))]
internal partial class MailBenchJson : JsonSerializerContext;
