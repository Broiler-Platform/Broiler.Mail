namespace Broiler.Mail.StorageProbe;

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using Broiler.Data.File;
using Broiler.Data.Indexes;
using Broiler.Data.Tables;

internal static class MailCheckpointProbe
{
    internal static string Digest(string path)
    {
        using var store = new FileKeyValueStore(path);
        using var database = new TableDatabase(store);
        using var indexes = new IndexManager(database, store);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        int keys = 0;
        Append("sys.catalog.tables");
        Append("sys.catalog.indexes");
        foreach (string name in indexes.GetIndexNames().Order(StringComparer.Ordinal)) Append($"sys.index.{name}");
        foreach (string name in database.GetTableNames().Order(StringComparer.Ordinal))
        {
            Append($"sys.table.{name}");
            foreach (long id in database.GetTable(name).GetRecordIds().Order())
                Append($"data.{name}.rec.{id}");
        }
        if (keys != store.Count) throw new InvalidDataException("Unexpected keys outside the Mail catalogs and records.");
        return Convert.ToHexString(hash.GetHashAndReset());

        void Append(string key)
        {
            if (!store.TryGetImmutablePayload(key, out byte[]? value))
                throw new InvalidDataException($"Missing persisted Mail key {key}.");
            byte[] encodedKey = Encoding.UTF8.GetBytes(key);
            hash.AppendData(BitConverter.GetBytes(encodedKey.Length));
            hash.AppendData(encodedKey);
            hash.AppendData(BitConverter.GetBytes(value.Length));
            hash.AppendData(value);
            keys++;
        }
    }

    internal static async Task KillAt(string child, string path, string boundary)
    {
        var info = new ProcessStartInfo("dotnet")
        {
            UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardInput = true
        };
        info.ArgumentList.Add(child);
        info.ArgumentList.Add(path);
        info.ArgumentList.Add("checkpoint-" + boundary);
        using var process = Process.Start(info) ?? throw new IOException("Could not start the checkpoint child.");
        try
        {
            string? reached = await process.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(15));
            if (reached != boundary) throw new IOException($"Child did not reach checkpoint boundary {boundary}.");
        }
        finally
        {
            if (!process.HasExited) process.Kill();
            await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(15));
        }

        long start = Stopwatch.GetTimestamp();
        while (true)
        {
            try
            {
                using var owner = File.Open(path + ".lock", FileMode.Open, FileAccess.ReadWrite, FileShare.None);
                using var main = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.None);
                return;
            }
            catch (IOException error) when (OperatingSystem.IsWindows() && (error.HResult & 0xFFFF) == 32 &&
                Stopwatch.GetElapsedTime(start) < TimeSpan.FromSeconds(5))
            {
                await Task.Delay(25);
            }
        }
    }
}
