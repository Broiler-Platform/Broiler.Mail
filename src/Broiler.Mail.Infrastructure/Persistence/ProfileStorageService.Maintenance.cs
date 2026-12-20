// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   8
// Annotated:        0/8
// Exempt:           0
// Human-reviewed:   0/8
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       8
//
// GENERATED - DO NOT EDIT MANUALLY

using Broiler.Mail.Core.Services;

namespace Broiler.Mail.Infrastructure.Persistence;

public sealed partial class ProfileStorageService
{
    private string BackupRoot => Path.Combine(ProfileDirectory, "backups");

    public Task<IReadOnlyList<ProfileBackupInfo>> ListBackupsAsync(CancellationToken token = default) =>
        _storage.WithStorageAsync<IReadOnlyList<ProfileBackupInfo>>(_ =>
        {
            if (!Directory.Exists(BackupRoot)) return [];
            RequireLocalDirectory(ProfileDirectory);
            RequireLocalDirectory(BackupRoot);
            var results = new List<ProfileBackupInfo>();
            foreach (string path in Directory.EnumerateDirectories(BackupRoot))
            {
                token.ThrowIfCancellationRequested();
                if (Path.GetFileName(path).StartsWith(".mail-", StringComparison.Ordinal)) continue;
                try { results.Add(ReadOwnedBackup(path)); }
                catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException) { }
            }
            return results.OrderByDescending(row => row.CreatedAt).ThenBy(row => row.Name, StringComparer.Ordinal).ToArray();
        }, token);

    public Task DeleteBackupAsync(ProfileBackupInfo backup, CancellationToken token = default) =>
        _storage.WithStorageAsync(_ =>
        {
            ArgumentNullException.ThrowIfNull(backup);
            if (string.IsNullOrEmpty(backup.Name) || backup.Name is "." or ".." || backup.Name != Path.GetFileName(backup.Name) ||
                backup.Name.StartsWith(".mail-", StringComparison.Ordinal) || Path.IsPathRooted(backup.Name))
                throw new ArgumentException("Select a backup from this profile's backup list.");
            RequireLocalDirectory(ProfileDirectory);
            RequireLocalDirectory(BackupRoot);
            string path = Path.Combine(BackupRoot, backup.Name);
            if (ReadOwnedBackup(path) != backup) throw new InvalidOperationException("The selected backup changed. Refresh storage usage and select it again.");
            token.ThrowIfCancellationRequested();

            // Delete only regular files in the one verified backup, with the manifest last.
            foreach (var file in ReadBackupManifest(path).Files) File.Delete(Path.Combine(path, file.Name));
            File.Delete(Path.Combine(path, "backup.json"));
            Directory.Delete(path);
            return true;
        }, token);

    public Task ClearCacheWithoutBackupAsync(CancellationToken token = default) =>
        _storage.WithStorageAsync(session =>
        {
            using var locks = AcquireConfigurationLocks(token);
            if (_recovery.GetPendingRecoveryCountAsync(token).GetAwaiter().GetResult() != 0)
                throw new InvalidOperationException("Resolve pending confirmed or uncertain mail changes before replacing the cache.");
            session.ReplaceWithEmptyCache(token);
            string offline = Path.Combine(ProfileDirectory, "offline-folders.json");
            if (File.Exists(offline))
            {
                try { new JsonOfflineFolderStore(offline).ResetProgressWithLockHeldAsync(CancellationToken.None).GetAwaiter().GetResult(); }
                catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException)
                {
                    // Cleanup has committed. The unified sync starts from newest after cache replacement.
                }
            }
            return true;
        }, token);

    private ProfileBackupInfo ReadOwnedBackup(string path)
    {
        RequireLocalDirectory(path);
        string manifestPath = Path.Combine(path, "backup.json");
        RequireRegularFile(manifestPath);
        var manifest = ReadBackupManifest(path);
        if (manifest.ProfileId != profile.Manifest.ProfileId)
            throw new InvalidDataException("This backup belongs to a different profile.");
        var expected = manifest.Files.ToDictionary(file => file.Name, file => file.Bytes, StringComparer.Ordinal);
        expected.Add("backup.json", new FileInfo(manifestPath).Length);
        var entries = Directory.EnumerateFileSystemEntries(path).ToArray();
        if (entries.Length != expected.Count) throw new InvalidDataException("This backup has unexpected or missing entries.");
        foreach (string entry in entries)
        {
            RequireRegularFile(entry);
            if (!expected.TryGetValue(Path.GetFileName(entry), out long size) || new FileInfo(entry).Length != size)
                throw new InvalidDataException("This backup has unexpected or changed files.");
        }
        return new(Path.GetFileName(path), manifest.CreatedAt, expected.Values.Sum());
    }

    private static void RequireLocalDirectory(string path)
    {
        if ((File.GetAttributes(path) & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != FileAttributes.Directory)
            throw new InvalidDataException("The backup location must be a local directory without links.");
    }

    private static void RequireRegularFile(string path)
    {
        if ((File.GetAttributes(path) & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0)
            throw new InvalidDataException("A backup entry must be a regular file without links.");
    }
}
