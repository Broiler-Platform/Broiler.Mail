// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   44
// Annotated:        0/44
// Exempt:           13
// Human-reviewed:   0/44
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       44
//
// GENERATED - DO NOT EDIT MANUALLY

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using Broiler.Mail.Core.Services;
using Broiler.Mail.Core.Accounts;

namespace Broiler.Mail.Infrastructure.Persistence;

/// <summary>Verified snapshots and non-overwriting restores. Config locks and the cache gate define the snapshot boundary.</summary>
public sealed partial class ProfileStorageService(MailProfile profile, IMailCache cache) : IProfileStorage, IMailCacheRecovery, IMailSearchIndex, IAccountDownloadedMailStorage, IOrphanDownloadedMailStorage
{
    private static readonly string[] ConfigurationFiles = ["accounts.json", "account-collection.json", "settings.json",
        "drafts.json", "recipients.json", "local-originals.json", "offline-folders.json", "account-navigation.json"];
    private readonly IProfileCacheStorage _storage = BindProfileCache(profile, cache);
    private readonly IMailCacheRecovery _recovery = (IMailCacheRecovery)cache;
    private readonly IMailSearchIndex _search = (IMailSearchIndex)cache;

    public ProfileStorageService(MailProfile profile) : this(profile, profile.OpenCache()) { }

    private static IProfileCacheStorage BindProfileCache(MailProfile profile, IMailCache cache)
    {
        if (cache is not IProfileCacheStorage storage || storage.Backend != profile.CacheBackend ||
            !Path.GetFullPath(profile.CachePath).Equals(storage.DatabasePath, PathComparison))
            throw new ArgumentException("Profile storage requires the cache at the profile's database path.", nameof(cache));
        return storage;
    }

    internal static IEnumerable<string> ConfigurationFileNames(int version)
    {
        string database = MailProfile.CacheName(version);
        return ConfigurationFiles.Concat([database + ".recovery.json", database + ".intents.json"]);
    }

    private static string[] BackupFileNames(int version) =>
        [.. ConfigurationFileNames(version), "profile.json", MailProfile.CacheName(version)];

    internal static AccountId ParseStoredAccount(string value) =>
        Guid.TryParseExact(value, "D", out var id) && id != Guid.Empty && value == id.ToString("D")
            ? new(id)
            : throw new InvalidDataException("Downloaded mail has an invalid account identity; repair the profile before cleanup.");

    public async Task<IReadOnlyList<MailUncertainAction>> ReadUncertainActionsAsync(CancellationToken token = default)
    {
        var actions = await _recovery.ReadUncertainActionsAsync(token).ConfigureAwait(false);
        IReadOnlyList<Broiler.Mail.Core.Accounts.AccountProfile> accounts = File.Exists(Path.Combine(ProfileDirectory, "account-collection.json"))
            ? await new JsonAccountCollectionStore(ProfileDirectory).LoadAsync(token).ConfigureAwait(false)
            : await new JsonAccountStore(profile.AccountsPath).LoadAsync(token).ConfigureAwait(false);
        return actions.Select(action => action with { Description = (accounts.FirstOrDefault(account => account.Id == action.Source.AccountId)?.EmailAddress ?? "Removed account") + " — " + action.Description }).ToArray();
    }
    public async Task DismissUncertainActionAsync(Guid id, CancellationToken token = default)
    {
        if (!(await _recovery.ReadUncertainActionsAsync(token).ConfigureAwait(false)).Any(action => action.Id == id)) throw new InvalidOperationException("The unresolved action changed; refresh the list.");
        await CreateBackupAsync(Path.Combine(ProfileDirectory, "backups", "uncertain-" + Guid.NewGuid().ToString("N")), token).ConfigureAwait(false);
        await _recovery.DismissUncertainActionAsync(id, token).ConfigureAwait(false);
    }
    public Task<MailSearchIndexInfo> GetSearchIndexInfoAsync(CancellationToken token = default) => _search.GetSearchIndexInfoAsync(token);
    public Task RebuildSearchIndexAsync(CancellationToken token = default) => _search.RebuildSearchIndexAsync(token);
    public Task DisableSearchIndexAsync(CancellationToken token = default) => _search.DisableSearchIndexAsync(token);
    public int PendingRecoveryCount => _recovery.PendingRecoveryCount;
    public Task<int> GetPendingRecoveryCountAsync(CancellationToken token = default) => _recovery.GetPendingRecoveryCountAsync(token);
    public Task<MailCacheRecoveryReport> RepairAsync(CancellationToken token = default) => _recovery.RepairAsync(token);
    public string ProfileDirectory => profile.DirectoryPath;
    internal string CachePath => profile.CachePath;
    public ProfileStoragePolicy Policy => new(profile.Manifest.CacheMaximumBytes, profile.Manifest.DownloadPolicy);

    public Task<ProfileStoragePolicy> SetPolicyAsync(ProfileStoragePolicy policy, CancellationToken cancellationToken = default) =>
        _storage.WithStorageAsync(session =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            session.SetPolicy(policy, () => profile.SaveStoragePolicy(policy, cancellationToken));
            return Policy;
        }, cancellationToken);

    public Task<ProfileStorageInfo> GetInfoAsync(CancellationToken cancellationToken = default) =>
        _storage.WithStorageAsync(session =>
        {
            var (headers, bodies) = session.CountMail(cancellationToken);
            long backups = 0;
            string folder = Path.Combine(ProfileDirectory, "backups");
            if (Directory.Exists(folder))
                foreach (var file in Directory.EnumerateFiles(folder, "*", new EnumerationOptions
                { RecurseSubdirectories = true, MaxRecursionDepth = 32, AttributesToSkip = FileAttributes.ReparsePoint, IgnoreInaccessible = true }))
                { cancellationToken.ThrowIfCancellationRequested(); backups += new FileInfo(file).Length; }
            return new ProfileStorageInfo(new FileInfo(profile.CachePath).Length, profile.Manifest.CacheMaximumBytes, headers, bodies, backups);
        }, cancellationToken);

    public Task<string> CreateBackupAsync(string destinationDirectory, CancellationToken cancellationToken = default) =>
        _storage.WithStorageAsync(session =>
        {
            using var locks = AcquireConfigurationLocks(cancellationToken);
            return CreateSnapshot(session, destinationDirectory, cancellationToken);
        }, cancellationToken);

    public Task<ProfileCleanupResult> ClearDownloadedMailAsync(string recoveryDirectory, CancellationToken cancellationToken = default) =>
        _storage.WithStorageAsync(session =>
        {
            using var locks = AcquireConfigurationLocks(cancellationToken);
            if (_recovery.GetPendingRecoveryCountAsync(cancellationToken).GetAwaiter().GetResult() != 0)
                throw new InvalidOperationException("Repair pending confirmed cache changes before clearing downloaded mail.");
            string backup = CreateSnapshot(session, recoveryDirectory, cancellationToken);
            // Reset checkpoints before deleting the cache. An interruption can repeat saved work, never skip cleared bodies.
            string offline = Path.Combine(ProfileDirectory, "offline-folders.json");
            if (File.Exists(offline)) new JsonOfflineFolderStore(offline).ResetProgressWithLockHeldAsync(cancellationToken).GetAwaiter().GetResult();
            cancellationToken.ThrowIfCancellationRequested();
            session.ClearMail(null, cancellationToken);
            return new ProfileCleanupResult(backup, session.Compact());
        }, cancellationToken);

    private string CreateSnapshot(IProfileCacheSession session, string destination, CancellationToken token)
    {
        var target = NewDestination(destination);
        try
        {
            new JsonAccountStore(profile.AccountsPath).LoadAsync(token).GetAwaiter().GetResult();
            if (File.Exists(Path.Combine(profile.DirectoryPath, "account-collection.json")))
                new JsonAccountCollectionStore(profile.DirectoryPath).LoadStateAsync(token).GetAwaiter().GetResult();
            new JsonSettingsStore(profile.SettingsPath).LoadAsync(token).GetAwaiter().GetResult();
            new JsonDraftStore(profile.DraftsPath).LoadAsync(token).GetAwaiter().GetResult();
            var files = new List<ProfileBackupFile>();
            int version = profile.Manifest.SchemaVersion;
            string databaseName = MailProfile.CacheName(version);
            foreach (string name in BackupFileNames(version).Where(name => name != databaseName))
            {
                string source = Path.Combine(ProfileDirectory, name);
                if (File.Exists(source)) files.Add(CopyAndHash(source, Path.Combine(target.Stage, name), name, token));
            }
            string database = Path.Combine(target.Stage, databaseName);
            session.CopyDatabase(database, token);
            files.Add(HashFile(database, databaseName, token));
            var manifest = new ProfileBackupManifest { SchemaVersion = version, ProfileId = profile.Manifest.ProfileId,
                CreatedAt = DateTimeOffset.UtcNow, Files = files, RebuildSearchIndex = version == 2 && session.SearchIndexEnabled };
            WriteManifest(Path.Combine(target.Stage, "backup.json"), manifest);
            token.ThrowIfCancellationRequested();
            // Check the staged files as well, so a complete backup is never advertised before verification.
            ValidateBackup(target.Stage, token);
            token.ThrowIfCancellationRequested();
            Directory.Move(target.Stage, target.Destination);
            return target.Destination;
        }
        finally { target.Cleanup(); }
    }

    public Task<string> RestoreBackupAsync(string backupDirectory, string newProfileDirectory, CancellationToken cancellationToken = default) =>
        Task.Run(() =>
        {
            string source = Path.GetFullPath(backupDirectory);
            string destination = Path.GetFullPath(newProfileDirectory);
            if (Within(destination, source)) throw new ArgumentException("Restore into a new folder outside the backup.");
            var manifest = ReadBackupManifest(source);
            if (manifest.SchemaVersion == 1 && !MailCacheFactory.SupportsLegacySqlite)
                throw new InvalidDataException(MailCacheFactory.LegacyConversionRequired);
            var target = NewDestination(destination);
            try
            {
                CopyBackupFiles(source, target.Stage, manifest, cancellationToken);
                ValidateProfileDatabase(target.Stage, manifest.SchemaVersion, cancellationToken);
                if (manifest.RebuildSearchIndex)
                {
                    using var restored = MailProfile.Open(target.Stage);
                    ((IMailSearchIndex)restored.OpenCache()).RebuildSearchIndexAsync(cancellationToken).GetAwaiter().GetResult();
                }
                cancellationToken.ThrowIfCancellationRequested();
                Directory.Move(target.Stage, target.Destination); // Atomic publication; never overwrites an existing profile.
                return target.Destination;
            }
            finally { target.Cleanup(); }
        }, cancellationToken);

    internal static void CopyBackupFiles(string source, string destination, ProfileBackupManifest manifest, CancellationToken token)
    {
        foreach (var file in manifest.Files)
        {
            var copied = CopyAndHash(Path.Combine(source, file.Name), Path.Combine(destination, file.Name), file.Name, token, file.Bytes);
            if (!string.Equals(copied.Sha256, file.Sha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Backup checksum verification failed. No profile was restored.");
        }
        ValidateProfileConfiguration(destination, manifest.ProfileId, manifest.SchemaVersion, token);
    }

    private static void ValidateBackup(string directory, CancellationToken token)
    {
        var manifest = ReadBackupManifest(directory);
        foreach (var file in manifest.Files)
        {
            var actual = HashFile(Path.Combine(directory, file.Name), file.Name, token);
            if (actual.Bytes != file.Bytes || !string.Equals(actual.Sha256, file.Sha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Backup verification failed.");
        }
        ValidateProfileFiles(directory, manifest.ProfileId, manifest.SchemaVersion, token);
    }

    internal static ProfileBackupManifest ReadBackupManifest(string directory)
    {
        using var stream = File.OpenRead(Path.Combine(directory, "backup.json"));
        if (stream.Length > 65536) throw new InvalidDataException("Backup manifest exceeds the supported limit.");
        ProfileBackupManifest manifest;
        try { manifest = JsonSerializer.Deserialize(stream, BackupJsonContext.Default.ProfileBackupManifest) ?? throw new InvalidDataException("Missing backup manifest."); }
        catch (JsonException error) { throw new InvalidDataException("The backup manifest is invalid.", error); }
        var allowed = BackupFileNames(manifest.SchemaVersion);
        if (manifest.SchemaVersion is not (1 or 2) || manifest.SchemaVersion == 1 && manifest.RebuildSearchIndex ||
            manifest.ProfileId == Guid.Empty || manifest.Files is null || manifest.Files.Count < 2 || manifest.Files.Count > allowed.Length ||
            manifest.Files.Any(file => file is null || !allowed.Contains(file.Name, StringComparer.Ordinal) || file.Bytes < 0 ||
                file.Bytes > MaximumBackupFileBytes(file.Name) ||
                file.Sha256 is null || file.Sha256.Length != 64 || file.Sha256.Any(character => !Uri.IsHexDigit(character))) ||
            manifest.Files.Select(file => file.Name).Distinct(StringComparer.Ordinal).Count() != manifest.Files.Count ||
            !manifest.Files.Any(file => file.Name == "profile.json") || !manifest.Files.Any(file => file.Name == MailProfile.CacheName(manifest.SchemaVersion)))
            throw new InvalidDataException("Unsupported or incomplete backup. No profile was restored.");
        return manifest;
    }

    private static long MaximumBackupFileBytes(string name) => name switch
    {
        MailProfile.SqliteCacheName or MailProfile.BroilerDataCacheName => MailProfile.MaximumCacheBytes,
        "local-originals.json" => 8 * 1024 * 1024,
        "drafts.json" => JsonDraftStore.MaximumFileBytes,
        _ => 4 * 1024 * 1024,
    };

    internal static void ValidateProfileFiles(string directory, Guid expectedId, int version, CancellationToken token)
    {
        ValidateProfileConfiguration(directory, expectedId, version, token);
        ValidateProfileDatabase(directory, version, token);
    }

    private static void ValidateProfileConfiguration(string directory, Guid expectedId, int version, CancellationToken token)
    {
        var manifest = MailProfile.ReadManifest(Path.Combine(directory, "profile.json"));
        if (manifest.ProfileId != expectedId || manifest.SchemaVersion != version)
            throw new InvalidDataException("Backup profile identity or cache format mismatch.");
        string cachePath = Path.Combine(directory, MailProfile.CacheName(version));
        new JsonAccountStore(Path.Combine(directory, "accounts.json")).LoadAsync(token).GetAwaiter().GetResult();
        if (File.Exists(Path.Combine(directory, "account-collection.json")))
            new JsonAccountCollectionStore(directory).LoadStateAsync(token).GetAwaiter().GetResult();
        new JsonSettingsStore(Path.Combine(directory, "settings.json")).LoadAsync(token).GetAwaiter().GetResult();
        new JsonDraftStore(Path.Combine(directory, "drafts.json")).LoadAsync(token).GetAwaiter().GetResult();
        var receipts = new CacheRecoveryJournal(cachePath + ".recovery.json").ReadAsync(token).GetAwaiter().GetResult();
        var intents = new MutationIntentJournal(cachePath).ReadAsync(token).GetAwaiter().GetResult();
        MutationIntentJournal.ValidateReceiptLinks(intents, receipts);
        string recipients = Path.Combine(directory, "recipients.json");
        if (File.Exists(recipients)) new JsonRecipientBook(recipients).ValidateSnapshotAsync(token).GetAwaiter().GetResult();
        if (File.Exists(Path.Combine(directory, "local-originals.json"))) new JsonLocalMessageOriginals(directory).ValidateSnapshotAsync(token).GetAwaiter().GetResult();
        string offline = Path.Combine(directory, "offline-folders.json");
        if (File.Exists(offline)) new JsonOfflineFolderStore(offline).ValidateSnapshotAsync(token).GetAwaiter().GetResult();
        string navigation = Path.Combine(directory, "account-navigation.json");
        if (File.Exists(navigation)) new JsonAccountNavigationStore(navigation).ValidateSnapshotAsync(token).GetAwaiter().GetResult();
    }

    private static void ValidateProfileDatabase(string directory, int version, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        string cachePath = Path.Combine(directory, MailProfile.CacheName(version));
        if (version == 2)
        {
            try { BroilerDataMailCache.ValidateProfileSnapshot(cachePath, token); }
            finally { File.Delete(cachePath + ".lock"); }
        }
        else
        {
#if BROILER_MAIL_DATA_ONLY
            throw new InvalidDataException(MailCacheFactory.LegacyConversionRequired);
#else
            SqliteMailCache.ValidateSnapshot(cachePath);
#endif
        }
    }

    private IDisposable AcquireConfigurationLocks(CancellationToken token) =>
        AcquireConfigurationLocks(ProfileDirectory, profile.Manifest.SchemaVersion, token);

    internal static IDisposable AcquireConfigurationLocks(string directory, int version, CancellationToken token)
    {
        var locks = new List<FileStream>();
        try
        {
            foreach (var name in ConfigurationFileNames(version))
            {
                var elapsed = Stopwatch.StartNew();
                while (true)
                {
                    token.ThrowIfCancellationRequested();
                    try { locks.Add(new FileStream(Path.Combine(directory, name + ".lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None)); break; }
                    catch (IOException) when (elapsed.Elapsed < TimeSpan.FromSeconds(3)) { token.WaitHandle.WaitOne(25); }
                }
            }
            return new Locks(locks);
        }
        catch { foreach (var item in locks) item.Dispose(); throw; }
    }

    internal static ProfileBackupFile CopyAndHash(string source, string destination, string name, CancellationToken token, long? expectedBytes = null)
    {
        if ((File.GetAttributes(source) & FileAttributes.ReparsePoint) != 0)
            throw new InvalidDataException("Profile files must be local files without links.");
        using var input = File.OpenRead(source);
        if (expectedBytes is { } expected && input.Length != expected) throw new InvalidDataException("Backup file size does not match its manifest.");
        using var output = new FileStream(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        byte[] buffer = new byte[65536]; long count = 0; int read;
        while ((read = input.Read(buffer)) != 0)
        {
            token.ThrowIfCancellationRequested(); count += read;
            if (expectedBytes is { } limit && count > limit) throw new InvalidDataException("Backup file changed during restore.");
            output.Write(buffer, 0, read); hash.AppendData(buffer, 0, read);
        }
        output.Flush(flushToDisk: true);
        if (expectedBytes is { } total && total != count) throw new InvalidDataException("Backup file is incomplete.");
        return new() { Name = name, Bytes = count, Sha256 = Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant() };
    }

    private static ProfileBackupFile HashFile(string path, string name, CancellationToken token)
    {
        using var input = File.OpenRead(path); using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        byte[] buffer = new byte[65536]; int read; long count = 0;
        while ((read = input.Read(buffer)) != 0) { token.ThrowIfCancellationRequested(); hash.AppendData(buffer, 0, read); count += read; }
        return new() { Name = name, Bytes = count, Sha256 = Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant() };
    }

    private static void WriteManifest(string path, ProfileBackupManifest manifest)
    {
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        JsonSerializer.Serialize(stream, manifest, BackupJsonContext.Default.ProfileBackupManifest); stream.Flush(flushToDisk: true);
    }

    internal static StagedDirectory NewDestination(string directory)
    {
        string destination = Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory));
        if (Directory.Exists(destination) || File.Exists(destination)) throw new IOException("Choose a new, unused destination folder. Existing folders are never overwritten.");
        string parent = Path.GetDirectoryName(destination) ?? throw new ArgumentException("Choose a destination folder.");
        Directory.CreateDirectory(parent);
        string stage = Path.GetFullPath(Path.Combine(parent, ".mail-pending-" + Guid.NewGuid().ToString("N")));
        if (!Within(stage, parent) || stage == parent) throw new IOException("Invalid staging directory.");
        if (OperatingSystem.IsWindows()) Directory.CreateDirectory(stage);
        else Directory.CreateDirectory(stage, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        return new(destination, stage, parent);
    }
    internal static bool Within(string path, string parent) => path.Equals(parent, PathComparison) ||
        path.StartsWith(Path.TrimEndingDirectorySeparator(parent) + Path.DirectorySeparatorChar, PathComparison);
    private static StringComparison PathComparison => OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    internal sealed record StagedDirectory(string Destination, string Stage, string Parent)
    {
        public void Cleanup()
        {
            if (Within(Stage, Parent) && Stage != Parent && Path.GetFileName(Stage).StartsWith(".mail-pending-", StringComparison.Ordinal) && Directory.Exists(Stage))
                Directory.Delete(Stage, recursive: true);
        }
    }
    private sealed class Locks(List<FileStream> streams) : IDisposable
    { public void Dispose() { foreach (var stream in streams) stream.Dispose(); } }
}

internal sealed record ProfileBackupManifest
{
    [JsonRequired] public int SchemaVersion { get; init; }
    [JsonRequired] public Guid ProfileId { get; init; }
    [JsonRequired] public DateTimeOffset CreatedAt { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool RebuildSearchIndex { get; init; }
    public required IReadOnlyList<ProfileBackupFile> Files { get; init; }
}
internal sealed record ProfileBackupFile
{
    public required string Name { get; init; }
    [JsonRequired] public long Bytes { get; init; }
    public required string Sha256 { get; init; }
}
[JsonSourceGenerationOptions(UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow, WriteIndented = true)]
[JsonSerializable(typeof(ProfileBackupManifest))]
internal partial class BackupJsonContext : JsonSerializerContext;
