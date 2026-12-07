using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using Broiler.Data.AdoNet;

namespace Broiler.Mail.StorageProbe;

internal static class Program
{
    private static int Main(string[] args)
    {
        if (args is ["--verify-data-profile", var profileWork, var quota])
            return MailProfileProbe.RunAsync(profileWork, int.Parse(quota, System.Globalization.CultureInfo.InvariantCulture))
                .GetAwaiter().GetResult();

        if (args is ["--checkpoint-mail", var checkpointWork, var checkpointOutput, var checkpointRows, var crashChild])
            return MailPayloadProbe.Run("journal", checkpointWork, checkpointOutput, 24,
                optimizationRows: int.Parse(checkpointRows, System.Globalization.CultureInfo.InvariantCulture),
                checkpointChild: crashChild).GetAwaiter().GetResult();

        if (args is ["--checkpoint-capacity-mail", var capacityWork, var capacityOutput])
            return MailPayloadProbe.Run("journal", capacityWork, capacityOutput, 260,
                capacityCheckpoint: true).GetAwaiter().GetResult();

        if (args is ["--optimization-mail", var optimizationWork, var optimizationOutput, var optimizationRows])
            return MailPayloadProbe.Run("journal", optimizationWork, optimizationOutput, 24,
                optimizationRows: int.Parse(optimizationRows, System.Globalization.CultureInfo.InvariantCulture)).GetAwaiter().GetResult();

        if (args is ["--payload-mail", var payloadBackend, var payloadWork, var payloadOutput, var payloadCap])
            return MailPayloadProbe.Run(payloadBackend, payloadWork, payloadOutput, int.Parse(payloadCap, System.Globalization.CultureInfo.InvariantCulture)).GetAwaiter().GetResult();

        if (args is ["--trace-mail-import", var traceWork, var traceOutput])
            return MailPayloadProbe.Run("journal", traceWork, traceOutput, 24, traceImportOnly: true).GetAwaiter().GetResult();

        if (args is ["--mail-benchmark", var backend, var rows, var work, var output])
            return MailBenchmark.Run(backend, int.Parse(rows, System.Globalization.CultureInfo.InvariantCulture), work, output).GetAwaiter().GetResult();

        if (args is ["--migration-mail-benchmark", var migrationBackend, var migrationRows, var migrationWork, var migrationOutput])
            return MailBenchmark.Run(migrationBackend, int.Parse(migrationRows, System.Globalization.CultureInfo.InvariantCulture),
                migrationWork, migrationOutput, multipleAccounts: true).GetAwaiter().GetResult();

        if (args is ["--interrupted-writer", var database, var ready])
        {
            using var connection = Open(database);
            using var transaction = connection.BeginTransaction();
            Execute(connection, "INSERT INTO messages VALUES ('account-a','INBOX',7,999999,'uncommitted')", transaction);
            File.WriteAllText(ready, "ready");
            Thread.Sleep(TimeSpan.FromSeconds(30)); // Parent kills only this isolated child after its uncommitted write.
            return 2;
        }
        if (args.Length != 0) return 2;

        string root = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "Broiler.Mail.StorageProbe")) + Path.DirectorySeparatorChar;
        string directory = Path.GetFullPath(Path.Combine(root, Guid.NewGuid().ToString("N")));
        if (!directory.StartsWith(root, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Invalid probe path.");
        Directory.CreateDirectory(directory);
        try
        {
            var report = Run(directory);
            Console.WriteLine(JsonSerializer.Serialize(report, ProbeJsonContext.Default.ProbeReport));
            return 0;
        }
        catch (Exception error) { Console.Error.WriteLine(error); return 1; }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static ProbeReport Run(string directory)
    {
        string database = Path.Combine(directory, "mail.bdb");
        var checks = new List<string>();
        using var connection = Open(database);
        Execute(connection, """
            CREATE TABLE messages(account TEXT NOT NULL, mailbox TEXT NOT NULL, epoch INTEGER NOT NULL,
                uid INTEGER NOT NULL, subject TEXT NOT NULL);
            CREATE INDEX probe_uid ON messages(uid);
            CREATE TABLE schema_version(version INTEGER NOT NULL);
            INSERT INTO schema_version VALUES(1);
            """);

        var watch = Stopwatch.StartNew();
        using (var transaction = connection.BeginTransaction())
        using (var insert = connection.CreateCommand())
        {
            insert.Transaction = transaction;
            insert.CommandText = "INSERT INTO messages VALUES ('account-a','INBOX',7,@uid,@subject)";
            var uid = insert.Parameters.AddWithValue("@uid", 0L);
            var subject = insert.Parameters.AddWithValue("@subject", string.Empty);
            insert.Prepare();
            for (int i = 1; i <= 20000; i++) { uid.Value = (long)i; subject.Value = $"Synthetic message {i}"; insert.ExecuteNonQuery(); }
            transaction.Commit();
        }
        long insertMs = watch.ElapsedMilliseconds;
        Execute(connection, "INSERT INTO messages VALUES ('account-b','INBOX',7,14999,'Other account'); INSERT INTO messages VALUES ('account-a','INBOX',8,14999,'Other epoch');");
        watch.Restart();
        using (var page = connection.CreateCommand())
        {
            page.CommandText = "SELECT uid FROM messages WHERE account=@account AND mailbox=@mailbox AND epoch=@epoch AND uid<@before ORDER BY uid DESC LIMIT 50";
            page.Parameters.AddWithValue("@account", "account-a"); page.Parameters.AddWithValue("@mailbox", "INBOX");
            page.Parameters.AddWithValue("@epoch", 7); page.Parameters.AddWithValue("@before", 15000);
            using var reader = page.ExecuteReader();
            int count = 0;
            while (reader.Read()) { Require(reader.GetInt64(0) == 14999 - count, "Scoped keyset page mismatch."); count++; }
            Require(count == 50, "Bounded page missing rows.");
        }
        long pageMs = watch.ElapsedMilliseconds;
        checks.Add("20000-row keyset paging; account and UIDVALIDITY isolation");

        using (var migration = connection.BeginTransaction())
        {
            Execute(connection, "UPDATE schema_version SET version=2;", migration);
            migration.Rollback();
        }
        Require(Scalar(connection, "SELECT version FROM schema_version") == 1, "Rolled-back migration advanced schema.");
        using (var migration = connection.BeginTransaction())
        {
            Execute(connection, "UPDATE schema_version SET version=2;", migration);
            migration.Commit();
        }
        Require(Scalar(connection, "SELECT version FROM schema_version") == 2, "Committed migration did not persist.");
        Execute(connection, "UPDATE schema_version SET version=99");
        bool refused = false;
        try { CheckSchema(connection, 2); } catch (InvalidDataException) { refused = true; }
        Require(refused && Scalar(connection, "SELECT version FROM schema_version") == 99, "Newer schema was not preserved.");
        Execute(connection, "UPDATE schema_version SET version=2");
        checks.Add("transactional migration commit/rollback; newer-schema refusal without reset");

        using (var transaction = connection.BeginTransaction())
        {
            Execute(connection, "INSERT INTO messages VALUES ('account-a','INBOX',7,999998,'rollback')", transaction);
            transaction.Rollback();
        }
        Require(CountRows(connection, "SELECT uid FROM messages WHERE uid=999998") == 0, "Rollback lost isolation.");
        checks.Add("explicit transaction rollback");
        connection.Close();

        // Kill a separate published process after it confirms its uncommitted write.
        string ready = Path.Combine(directory, "writer-ready");
        var start = new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = false, CreateNoWindow = true };
        if (string.Equals(Path.GetFileNameWithoutExtension(Environment.ProcessPath), "dotnet", StringComparison.OrdinalIgnoreCase))
            start.ArgumentList.Add(Environment.GetCommandLineArgs()[0]);
        start.ArgumentList.Add("--interrupted-writer"); start.ArgumentList.Add(database); start.ArgumentList.Add(ready);
        using (var child = Process.Start(start) ?? throw new IOException("Could not start interrupted writer."))
        {
            try
            {
                var deadline = Stopwatch.StartNew();
                while (!File.Exists(ready) && !child.HasExited && deadline.Elapsed < TimeSpan.FromSeconds(10)) Thread.Sleep(20);
                Require(File.Exists(ready), "Interrupted writer did not reach its write.");
            }
            finally { if (!child.HasExited) child.Kill(); child.WaitForExit(); }
        }
        using (var reopened = Open(database))
        {
            Require(CountRows(reopened, "SELECT uid FROM messages WHERE uid=999999") == 0, "Uncommitted child write survived.");
            Require(CountRows(reopened, "SELECT uid FROM messages WHERE account='account-a' AND epoch=7") == 20000, "Crash lost committed rows.");
        }
        checks.Add("process-kill before commit; reopen preserves committed rows");

        connection.Open();
        const int bytes = 8 * 1024 * 1024;
        byte[] chunk = new byte[64 * 1024]; RandomNumberGenerator.Fill(chunk);
        string blobPath = Path.Combine(directory, "message.mime");
        watch.Restart();
        using (var file = new FileStream(blobPath, FileMode.CreateNew, FileAccess.Write))
        { for (int i = 0; i < bytes / chunk.Length; i++) file.Write(chunk); file.Flush(flushToDisk: true); }
        long fileWriteMs = watch.ElapsedMilliseconds;
        Execute(connection, "CREATE TABLE bodies(id INTEGER NOT NULL, data BLOB NOT NULL)");
        byte[] payload = File.ReadAllBytes(blobPath);
        watch.Restart();
        using (var insert = connection.CreateCommand())
        {
            insert.CommandText = "INSERT INTO bodies VALUES(1,@data)";
            insert.Parameters.AddWithValue("@data", payload);
            insert.ExecuteNonQuery();
        }
        long databaseWriteMs = watch.ElapsedMilliseconds;
        connection.Close();
        connection.Open();
        using (var read = connection.CreateCommand())
        {
            read.CommandText = "SELECT data FROM bodies WHERE id=1";
            var saved = (byte[])read.ExecuteScalar()!;
            Require(SHA256.HashData(saved).SequenceEqual(SHA256.HashData(payload)), "Broiler.Data blob hash mismatch.");
        }
        checks.Add("8 MiB Broiler.Data blob round trip across reopen with matching SHA-256");

        // Split-store commit discipline: rename completed blob first, then metadata reference.
        // A crash in between leaves an orphan; scan only the dedicated blob directory in M1.
        string orphan = Path.Combine(directory, "orphan.mime"); File.WriteAllText(orphan, "completed but unreferenced");
        using (var transaction = connection.BeginTransaction())
        { Execute(connection, "INSERT INTO messages VALUES ('account-a','INBOX',7,999996,'orphan reference')", transaction); transaction.Rollback(); }
        Require(File.Exists(orphan) && CountRows(connection, "SELECT uid FROM messages WHERE uid=999996") == 0, "Split-store orphan simulation failed.");
        File.Delete(orphan);
        checks.Add("split-store orphan classification after metadata rollback (simulation; no recovery engine)");

        return new ProbeReport(RuntimeInformation.RuntimeIdentifier, RuntimeInformation.FrameworkDescription,
            connection.ServerVersion, 20000, insertMs, pageMs, fileWriteMs, databaseWriteMs,
            Process.GetCurrentProcess().PeakWorkingSet64, checks.ToArray());
    }

    private static void CheckSchema(BroilerConnection connection, int supported)
    { if (Scalar(connection, "SELECT version FROM schema_version") > supported) throw new InvalidDataException("Newer schema; no writes permitted."); }

    private static BroilerConnection Open(string path)
    {
        var connection = new BroilerConnection(new BroilerConnectionStringBuilder { DataSource = path, UseJournal = true }.ToString());
        connection.Open(); return connection;
    }

    private static void Execute(BroilerConnection connection, string sql, BroilerTransaction? transaction = null)
    { using var command = connection.CreateCommand(); command.Transaction = transaction; command.CommandText = sql; command.ExecuteNonQuery(); }
    private static long Scalar(BroilerConnection connection, string sql)
    { using var command = connection.CreateCommand(); command.CommandText = sql; return Convert.ToInt64(command.ExecuteScalar()); }
    private static int CountRows(BroilerConnection connection, string sql)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        using var reader = command.ExecuteReader();
        int count = 0;
        while (reader.Read()) count++;
        return count;
    }

    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}

internal sealed record ProbeReport(string RuntimeIdentifier, string Framework, string BroilerDataVersion, int Rows,
    long InsertMilliseconds, long PageMilliseconds, long FileBlobWriteMilliseconds, long BroilerDataBlobWriteMilliseconds,
    long PeakWorkingSetBytes, string[] Checks);

[JsonSerializable(typeof(ProbeReport))]
internal partial class ProbeJsonContext : JsonSerializerContext;
