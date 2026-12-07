namespace Broiler.Mail.StorageProbe;

using System.Diagnostics;
using System.Diagnostics.Tracing;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Broiler.Data.AdoNet;
using Broiler.Data.File;
using Broiler.Data.Tables;
using Broiler.Mail.Core.Accounts;
using Broiler.Mail.Core.Messages;
using Broiler.Mail.Core.Services;
using Broiler.Mail.Infrastructure.Persistence;

internal static class MailPayloadProbe
{
    private static readonly DateTimeOffset Epoch = new(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);

    internal static async Task<int> Run(string mode, string work, string output, int maxInputMib, bool traceImportOnly = false,
        int? optimizationRows = null, string? checkpointChild = null, bool capacityCheckpoint = false)
    {
        MailCacheBackend backend = mode switch
        {
            "journal" => MailCacheBackend.BroilerData,
            "sqlite" => MailCacheFactory.ResolveBackend("sqlite"),
            _ => throw new ArgumentException("Expected a supported storage backend.", nameof(mode))
        };
        long cap = maxInputMib * 1024L * 1024L;
        var account = new AccountId(Guid.Parse("11111111-2222-3333-4444-555555555555"));
        string[] names = ["INBOX", "Sent", "Archive", "Projects"];
        using var export = new StreamWriter(new FileStream(output, FileMode.CreateNew, FileAccess.Write)) { AutoFlush = true };
        bool failed = false;
        int id = 0;
        var cases = new (int Rows, int Body, int Image)[]
        {
            (100, 0, 0), (1_000, 0, 0), (10_000, 0, 0), (32, 1024, 0), (32, 10 * 1024, 0),
            (32, 100 * 1024, 0), (4, 1024 * 1024, 0), (4, 10 * 1024, 64 * 1024), (4, 5 * 1024 * 1024, 0)
        };
        if (capacityCheckpoint)
        {
            cases = [(256, 1024 * 1024, 0)];
        }
        else if (optimizationRows.HasValue)
        {
            if (optimizationRows is not (10_000 or 100_000)) throw new ArgumentOutOfRangeException(nameof(optimizationRows));
            cases = optimizationRows == 10_000 ? [(10_000, 0, 0), (4, 1024 * 1024, 0)] : [(100_000, 0, 0)];
        }
        foreach (var group in cases)
        {
            if (traceImportOnly && group.Rows != 10_000) continue;
            string dir = Directory.CreateDirectory(Path.Combine(work, $"mail-payload-{id++}")).FullName;
            string path = MailCacheFactory.GetCachePath(dir, backend);
            long logical = (long)(group.Body + group.Image) * group.Rows;
            IMailCache? cache = null;
            var folders = names.Select(name => new MailboxKey(account, name, 1)).ToArray();
            if (group.Body > 1_280_000 || logical > cap)
            {
                Write("case", "skipped", group.Body > 1_280_000 ? "Exceeds common decoded-cache HTML limit." : "Logical input limit.");
                continue;
            }

            try
            {
                if (backend == MailCacheBackend.BroilerData)
                {
                    using var provision = new FileKeyValueStore(path, useJournal: true);
                }
                cache = MailCacheFactory.Create(dir, backend);
                MailMessageSummary[][] metadata = [];
                long startBytes = GC.GetTotalAllocatedBytes(precise: true);
                long start = Stopwatch.GetTimestamp();
                metadata = folders.Select(folder => Enumerable.Range(1, group.Rows / 4).Select(uid => new MailMessageSummary
                {
                    Key = new MailMessageKey(account, folder.MailboxId, 1, (uint)uid),
                    Sender = $"sender{uid % 31}@example.test",
                    Subject = $"Subject {uid}",
                    ReceivedAt = Epoch.AddSeconds(uid)
                }).ToArray()).ToArray();
                double generationMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                long generation = GC.GetTotalAllocatedBytes(precise: true) - startBytes;
                // Canonical benchmark metadata: 16-byte account, 8-byte epoch, 4-byte UID, 8-byte timestamp,
                // four one-byte flags and UTF-8 folder, sender and subject. Excludes encoding/container overhead.
                long metadataBytes = metadata.SelectMany(rows => rows).Sum(row => 40L + Encoding.UTF8.GetByteCount(row.Key.MailboxId) +
                    Encoding.UTF8.GetByteCount(row.Subject) + Encoding.UTF8.GetByteCount(row.Sender));
                logical += metadataBytes;
                if (logical > cap)
                {
                    Write("case", "skipped", "Logical input limit including metadata.");
                    continue;
                }
                Write("fixture", "observed", null, generationMs, generation, input: metadataBytes);
                int batches = metadata.Sum(rows => (rows.Length + 499) / 500);
                await Measure("import_summaries", metadataBytes, async () =>
                {
                    if (traceImportOnly) AllocationMarkers.Log.ImportStart();
                    try
                    {
                        for (int i = 0; i < folders.Length; i++)
                            foreach (var batch in metadata[i].Chunk(500))
                                await cache.SaveSummariesAsync(folders[i], batch, Epoch);
                    }
                    finally
                    {
                        if (traceImportOnly) AllocationMarkers.Log.ImportStop();
                    }
                }, transactions: batches);
                var all = metadata.SelectMany(rows => rows).ToArray();
                string html = new('b', group.Body);
                byte[] image = new byte[group.Image];
                new Random(1729).NextBytes(image);
                byte[] expected = SHA256.HashData(image);
                if (group.Body > 0)
                    await Measure("store_bodies", (long)(group.Body + group.Image) * group.Rows, async () =>
                    {
                        for (int f = 0; f < folders.Length; f++)
                            foreach (MailMessageSummary row in metadata[f])
                                await cache.SaveBodyAsync(folders[f], new MailMessageBody(row.Key, "", html)
                                {
                                    EmbeddedImages = image.Length == 0 ? new Dictionary<string, MailEmbeddedImage>() :
                                        new Dictionary<string, MailEmbeddedImage> { ["payload"] = new("payload", "image/png", image) }
                                });
                    }, transactions: group.Rows);

                (cache as IDisposable)?.Dispose();
                cache = null;
                long? serialized = null, membership = null;
                if (mode == "journal")
                {
                    using var store = new FileKeyValueStore(path);
                    using var database = new TableDatabase(store);
                    long bytes = 0;
                    long catalogBytes = 0;
                    foreach (string name in new[] { "messages", "message_bodies" })
                    {
                        if (!database.TryGetTable(name, out var table)) continue;
                        foreach (long record in table.GetRecordIds())
                            bytes += store.Get($"data.{name}.rec.{record}").Length;
                        catalogBytes += store.Get($"sys.table.{name}").Length;
                    }
                    serialized = bytes;
                    membership = catalogBytes;
                }
                Write("stored_records", "observed", null, serialized: serialized, membership: membership);
                await Measure("reopen_page", 0, async () =>
                {
                    cache = MailCacheFactory.Create(dir, backend);
                    await VerifyPage();
                });
                await Measure("summary_lookup", 0, VerifyPage);
                await Measure("body_lookup", group.Body + group.Image, async () =>
                {
                    var stored = await cache!.ReadBodyAsync(folders[0], all[0].Key.Uid);
                    if (group.Body == 0)
                    {
                        if (stored != null) throw new InvalidDataException("Metadata-only message has a body.");
                    }
                    else if (stored?.HtmlText != html || (image.Length > 0 &&
                        (!stored.EmbeddedImages.TryGetValue("payload", out var resource) ||
                        !SHA256.HashData(resource.Data).AsSpan().SequenceEqual(expected))))
                        throw new InvalidDataException("Body or inline image differs after reopen.");
                });
                MailMessageSummary newest = metadata[0][^1];
                await Measure("sync_existing", 0, () => cache!.SaveSummariesAsync(folders[0], [newest], Epoch.AddMinutes(1)), transactions: 1);
                await Measure("mark_read", 0, () => ((IMailReadStateCache)cache!).UpdateReadStateAsync(newest.Key, true), transactions: 1);
                if (!(await cache!.ReadSummariesAsync(folders[0], 1)).Single().IsRead)
                    throw new InvalidDataException("Read state differs.");
                await Measure("mark_unread", 0, () => ((IMailReadStateCache)cache!).UpdateReadStateAsync(newest.Key, false), transactions: 1);
                if ((await cache.ReadSummariesAsync(folders[0], 1)).Single().IsRead)
                    throw new InvalidDataException("Unread state differs.");
                var mover = (IMailMoveCache)cache!;
                var destination = new MailMessageKey(folders[1].AccountId, folders[1].MailboxId,
                    folders[1].UidValidity, checked((uint)metadata[1].Length + 1));
                await Measure("move", 0, () => mover.ReconcileMoveAsync(newest.Key, destination), transactions: 1);
                var moved = await cache.ReadBodyAsync(folders[1], destination.Uid);
                if (group.Body == 0 ? moved is not null : moved?.Key != destination || moved.HtmlText != html)
                    throw new InvalidDataException("Moved body did not match its saved content and new identity.");
                await mover.ReconcileMoveAsync(destination, newest.Key);
                await Measure("delete", 0, () => ((IMailDeleteCache)cache!).ReconcilePermanentDeleteAsync(newest.Key), transactions: 1);
                if ((await cache.ReadSummariesAsync(folders[0], 1)).Any(row => row.Key.Uid == newest.Key.Uid))
                    throw new InvalidDataException("Deleted message was visible.");
                if (checkpointChild != null || capacityCheckpoint)
                {
                    MailMessageKey retained = metadata[1][^1].Key;
                    await ((IMailReadStateCache)cache!).UpdateReadStateAsync(retained, true);
                    await ((IMailStarStateCache)cache!).UpdateStarStateAsync(retained, true);
                    (cache as IDisposable)?.Dispose();
                    cache = null;
                    string digest = MailCheckpointProbe.Digest(path);
                    await Measure("checkpoint_reopen_before", 0, () => VerifyMaintenanceState(dir, retained));
                    if (checkpointChild != null)
                    {
                        foreach (string boundary in new[] { "SnapshotFlushed", "Installed" })
                        {
                            var copy = Directory.CreateDirectory(Path.Combine(dir, "crash-" + boundary));
                            string copyPath = MailCacheFactory.GetCachePath(copy.FullName, backend);
                            try
                            {
                                File.Copy(path, copyPath);
                                await MailCheckpointProbe.KillAt(checkpointChild, copyPath, boundary);
                                await VerifyMaintenanceState(copy.FullName, retained);
                                if (MailCheckpointProbe.Digest(copyPath) != digest)
                                    throw new InvalidDataException($"Mail checksum changed after {boundary}.");
                                Write("checkpoint_crash_" + boundary, "passed", null);
                            }
                            finally { copy.Delete(recursive: true); }
                        }
                    }
                    using (var store = new FileKeyValueStore(path))
                    {
                        await Measure("checkpoint", 0, () =>
                        {
                            long temporaryLimit = capacityCheckpoint ? 320L * 1024 * 1024 : 64L * 1024 * 1024;
                            if (!store.Checkpoint(minimumJournalBytes: 1, maximumTemporaryBytes: temporaryLimit))
                                throw new InvalidDataException("Expected a Mail journal checkpoint.");
                            return Task.CompletedTask;
                        });
                    }
                    await Measure("checkpoint_reopen_after", 0, () => VerifyMaintenanceState(dir, retained));
                    if (MailCheckpointProbe.Digest(path) != digest)
                        throw new InvalidDataException("Mail checksum changed after completed checkpoint.");
                }
                Write("verified", "passed", null);

                if (!traceImportOnly && optimizationRows == null && mode == "journal" && group.Rows == 10_000 && group.Body == 0)
                {
                    (cache as IDisposable)?.Dispose();
                    cache = null;
                    foreach (var sample in MailLookupProbe.Run(path, folders, metadata))
                        Write(sample.Name, "observed", null, sample.Ms, sample.Bytes, operations: sample.Operations);
                }

                async Task VerifyPage()
                {
                    int take = Math.Min(8, metadata[0].Length);
                    var page = await cache!.ReadSummariesAsync(folders[0], take);
                    if (page.Count != take || !page.Select(row => row.Subject).SequenceEqual(metadata[0].Reverse().Take(take).Select(row => row.Subject)))
                        throw new InvalidDataException("Reopened summary order or content differs.");
                }

                async Task VerifyMaintenanceState(string location, MailMessageKey retained)
                {
                    IMailCache current = MailCacheFactory.Create(location, backend);
                    using var owner = (IDisposable)current;
                    var mailboxes = await ((IMailFolderCache)current).GetCachedMailboxIdsAsync(account);
                    if (!mailboxes.SequenceEqual(names.Order(StringComparer.Ordinal)))
                        throw new InvalidDataException("Recovered mailbox identifiers differ.");
                    for (int f = 0; f < folders.Length; f++)
                    {
                        CachedMailbox? head = await current.GetLatestMailboxAsync(account, folders[f].MailboxId);
                        if (head == null || head.Key != folders[f] || head.ReceivedAt != (f == 0 ? Epoch.AddMinutes(1) : Epoch))
                            throw new InvalidDataException("Recovered mailbox head differs.");
                        var page = await current.ReadSummariesAsync(folders[f], 8);
                        var expectedRows = metadata[f].Reverse().Where(row => row.Key != newest.Key).Take(8).ToArray();
                        if (page.Count != expectedRows.Length)
                            throw new InvalidDataException("Recovered page length differs.");
                        for (int i = 0; i < page.Count; i++)
                        {
                            var actual = page[i];
                            var reference = expectedRows[i];
                            bool flagged = reference.Key == retained;
                            if (actual.Key != reference.Key || actual.Subject != reference.Subject ||
                                actual.IsRead != flagged || actual.IsStarred != flagged ||
                                actual.IsBodyCached != (group.Body > 0))
                                throw new InvalidDataException("Recovered UID, subject or flags differ.");
                        }
                    }
                    var body = await current.ReadBodyAsync(folders[1], retained.Uid);
                    if (group.Body == 0 ? body != null : body?.HtmlText != html)
                        throw new InvalidDataException("Recovered Mail body differs.");
                }
            }
            catch (Exception ex)
            {
                failed = true;
                Write("case", "failed", ex.ToString());
            }
            finally
            {
                (cache as IDisposable)?.Dispose();
                Directory.Delete(dir, recursive: true);
            }

            async Task Measure(string name, long input, Func<Task> action, int? transactions = null)
            {
                long before = File.Exists(path) ? new FileInfo(path).Length : 0;
                long allocations = GC.GetTotalAllocatedBytes(precise: true);
                int a = GC.CollectionCount(0), b = GC.CollectionCount(1), c = GC.CollectionCount(2);
                long t = Stopwatch.GetTimestamp();
                await action();
                double time = Stopwatch.GetElapsedTime(t).TotalMilliseconds;
                long bytes = GC.GetTotalAllocatedBytes(precise: true) - allocations;
                long after = File.Exists(path) ? new FileInfo(path).Length : 0;
                Write(name, "observed", null, time, bytes, input, transactions,
                    gc: [GC.CollectionCount(0)-a, GC.CollectionCount(1)-b, GC.CollectionCount(2)-c],
                    journalBytes: mode == "journal" ? after - before : null);
            }

            void Write(string phase, string status, string? error, double? ms = null, long? alloc = null,
                long? input = null, int? transactions = null, long? serialized = null, long? membership = null,
                int? operations = null, int[]? gc = null, long? journalBytes = null)
            {
                using var process = Process.GetCurrentProcess();
                long length = new[] { "", "-wal", "-shm", "-journal" }.Sum(suffix => File.Exists(path + suffix) ? new FileInfo(path + suffix).Length : 0L);
                export.WriteLine(JsonSerializer.Serialize(new MailPayloadRow(mode, group.Rows, group.Body, group.Image,
                    phase, status, error, ms, input ?? logical, alloc, process.PeakWorkingSet64, length,
                    transactions, serialized, membership, operations, gc, journalBytes), MailPayloadJson.Default.MailPayloadRow));
            }
        }
        return failed ? 1 : 0;
    }
}

[EventSource(Name = "Broiler-PayloadProbe")]
internal sealed class AllocationMarkers : EventSource
{
    internal static readonly AllocationMarkers Log = new();
    [Event(1)]
    public void ImportStart() => WriteEvent(1);
    [Event(2)]
    public void ImportStop() => WriteEvent(2);
}

internal sealed record MailPayloadRow(string Engine, int Rows, int BodyBytes, int InlineBytes, string Phase,
    string Status, string? Error, double? Ms, long LogicalInputBytes, long? AllocatedBytes, long PeakWorkingSet,
    long FileBytes, int? Transactions, long? SerializedRows, long? MembershipBytes, int? Operations, int[]? GcCollections, long? JournalBytes);

[JsonSerializable(typeof(MailPayloadRow))]
internal partial class MailPayloadJson : JsonSerializerContext;
