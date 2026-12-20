// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   6
// Annotated:        0/6
// Exempt:           0
// Human-reviewed:   0/6
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       6
//
// GENERATED - DO NOT EDIT MANUALLY

using Broiler.Data.AdoNet;

namespace Broiler.Mail.Infrastructure.Persistence;

public sealed partial class BroilerDataMailCache
{
    private string EmptyCachePath => _path + ".empty";

    internal void TryPrepareEmergencyCache()
    {
        try { PrepareEmptyCache(); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException) { }
    }

    private void PrepareEmptyCache()
    {
        if (File.Exists(EmptyCachePath)) return;
        string stage = EmptyCachePath + "." + Guid.NewGuid().ToString("N") + ".partial";
        try
        {
            using (new BroilerDataMailCache(stage)) { }
            ValidateProfileSnapshot(stage, CancellationToken.None);
            File.Move(stage, EmptyCachePath);
        }
        finally { File.Delete(stage); File.Delete(stage + ".lock"); }
    }

    private void ReplaceWithEmptyCache(CancellationToken token)
    {
        PrepareEmptyCache();
        if ((File.GetAttributes(EmptyCachePath) & FileAttributes.ReparsePoint) != 0)
            throw new InvalidDataException("The empty recovery cache is not a regular file.");
        using (var empty = OpenRecoveryConnection(EmptyCachePath))
        {
            ValidateProfileSchema(empty);
            using var command = empty.CreateCommand();
            foreach (string table in new[] { "messages", "message_bodies", "mailbox_heads", "mailbox_checkpoints" })
            {
                command.CommandText = $"SELECT account FROM {table} LIMIT 1";
                using var rows = command.ExecuteReader();
                if (rows.Read())
                    throw new InvalidDataException("The reserved recovery cache is not empty.");
            }
        }
        token.ThrowIfCancellationRequested();
        CloseSearchIndex();
        // An index built for the old store could share a revision with newly received mail after reset.
        File.Delete(SearchIndexPath);
        _connection!.Dispose();
        try { File.Move(EmptyCachePath, _path, overwrite: true); }
        finally { _connection = OpenRecoveryConnection(_path); }
        TryPrepareEmergencyCache();
    }

    private static BroilerConnection OpenRecoveryConnection(string path)
    {
        var connection = new BroilerConnection(new BroilerConnectionStringBuilder { DataSource = path }.ConnectionString);
        try { connection.Open(); return connection; }
        catch { connection.Dispose(); throw; }
    }
}
