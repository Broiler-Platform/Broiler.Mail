namespace Broiler.Mail.StorageProbe;

using System.Diagnostics;
using System.Globalization;
using Broiler.Data.AdoNet;
using Broiler.Mail.Core.Messages;
using Broiler.Mail.Infrastructure.Persistence;

// Read-only diagnostic runs against the same committed data, plus a controlled replay of the
// application import SQL. The control never changes the production implementation.
internal static class MailLookupProbe
{
    internal sealed record Phase(string Name, double Ms, long Bytes, int Operations);

    internal static IEnumerable<Phase> Run(string path, MailboxKey[] folders, MailMessageSummary[][] metadata)
    {
        using (var loaded = Connection(path))
        {
            yield return ProbeReads(loaded, "indexed_without_transaction", null, folders[0]);
            using var tx = loaded.BeginTransaction();
            yield return ProbeReads(loaded, "same_query_inside_transaction", tx, folders[0]);
            tx.Rollback();
        }

        string directory = Directory.CreateDirectory(Path.Combine(Path.GetDirectoryName(path)!, "lookup-control")).FullName;
        foreach (bool lookup in new[] { false, true })
        {
            string control = Path.Combine(directory, lookup ? "with" : "without");
            string controlPath = MailCacheFactory.GetCachePath(control, MailCacheBackend.BroilerData);
            using (Connection(controlPath, journal: true)) { }
            (MailCacheFactory.Create(control, MailCacheBackend.BroilerData) as IDisposable)?.Dispose();
            using var db = Connection(controlPath);
            long lookupAlloc = 0, insertAlloc = 0, commitAlloc = 0;
            double lookupMs = 0, insertMs = 0, commitMs = 0;
            int queries = 0, writes = 0, commits = 0;
            for (int folder = 0; folder < folders.Length; folder++)
            {
                MailboxKey mailbox = folders[folder];
                foreach (MailMessageSummary[] batch in metadata[folder].Chunk(500))
                {
                    using var tx = db.BeginTransaction();
                    using var search = Search(db, tx, mailbox);
                    using var insert = db.CreateCommand();
                    insert.Transaction = tx;
                    insert.CommandText = "INSERT INTO messages (account,mailbox,epoch,uid,sender,subject,received,is_read,is_starred,is_body_cached,has_attachments) VALUES (@a,@m,@e,@uid,@sender,@subject,@date,false,false,false,NULL)";
                    insert.Parameters.AddWithValue("@a", mailbox.AccountId.ToString());
                    insert.Parameters.AddWithValue("@m", mailbox.MailboxId);
                    insert.Parameters.AddWithValue("@e", (long)mailbox.UidValidity);
                    var uid = insert.Parameters.AddWithValue("@uid", 0L);
                    var sender = insert.Parameters.AddWithValue("@sender", "");
                    var subject = insert.Parameters.AddWithValue("@subject", "");
                    var date = insert.Parameters.AddWithValue("@date", "");
                    foreach (var row in batch)
                    {
                        if (lookup)
                        {
                            search.Parameters[3].Value = (long)row.Key.Uid;
                            long startBytes = GC.GetAllocatedBytesForCurrentThread(), start = Stopwatch.GetTimestamp();
                            RequireMiss(search);
                            lookupAlloc += GC.GetAllocatedBytesForCurrentThread() - startBytes;
                            lookupMs += Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                            queries++;
                        }
                        uid.Value = (long)row.Key.Uid;
                        sender.Value = row.Sender;
                        subject.Value = row.Subject;
                        date.Value = row.ReceivedAt!.Value.ToString("O", CultureInfo.InvariantCulture);
                        long before = GC.GetAllocatedBytesForCurrentThread(), now = Stopwatch.GetTimestamp();
                        if (insert.ExecuteNonQuery() != 1) throw new InvalidDataException("Control insert failed.");
                        insertAlloc += GC.GetAllocatedBytesForCurrentThread() - before;
                        insertMs += Stopwatch.GetElapsedTime(now).TotalMilliseconds;
                        writes++;
                    }
                    long c = GC.GetAllocatedBytesForCurrentThread(), t = Stopwatch.GetTimestamp();
                    tx.Commit();
                    commitAlloc += GC.GetAllocatedBytesForCurrentThread() - c;
                    commitMs += Stopwatch.GetElapsedTime(t).TotalMilliseconds;
                    commits++;
                }
            }

            var table = db.TableDatabase.GetTable("messages");
            if (table.Count != writes) throw new InvalidDataException("Control count differs.");
            string suffix = lookup ? "with_lookup" : "without_lookup";
            if (lookup) yield return new Phase("control_lookup", lookupMs, lookupAlloc, queries);
            yield return new Phase($"control_insert_{suffix}", insertMs, insertAlloc, writes);
            yield return new Phase($"control_commit_{suffix}", commitMs, commitAlloc, commits);
        }
    }

    private static BroilerConnection Connection(string path, bool journal = false)
    {
        var db = new BroilerConnection(new BroilerConnectionStringBuilder { DataSource = path, UseJournal = journal }.ConnectionString);
        db.Open();
        return db;
    }

    private static Phase ProbeReads(BroilerConnection db, string name, BroilerTransaction? tx, MailboxKey mailbox)
    {
        using var search = Search(db, tx, mailbox);
        RequireMiss(search);
        long bytes = GC.GetAllocatedBytesForCurrentThread(), time = Stopwatch.GetTimestamp();
        for (int i = 0; i < 100; i++) RequireMiss(search);
        return new Phase(name, Stopwatch.GetElapsedTime(time).TotalMilliseconds, GC.GetAllocatedBytesForCurrentThread() - bytes, 100);
    }

    private static BroilerCommand Search(BroilerConnection db, BroilerTransaction? tx, MailboxKey mailbox)
    {
        var command = db.CreateCommand();
        command.Transaction = tx;
        command.CommandText = "SELECT has_attachments FROM messages WHERE account = @a AND mailbox = @m AND epoch = @e AND uid = @uid";
        command.Parameters.AddWithValue("@a", mailbox.AccountId.ToString());
        command.Parameters.AddWithValue("@m", mailbox.MailboxId);
        command.Parameters.AddWithValue("@e", (long)mailbox.UidValidity);
        command.Parameters.AddWithValue("@uid", 999999L);
        return command;
    }

    private static void RequireMiss(BroilerCommand command)
    {
        using var reader = command.ExecuteReader();
        if (reader.Read()) throw new InvalidDataException("Control lookup returned an existing key.");
    }
}
