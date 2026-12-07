// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   25
// Annotated:        0/25
// Exempt:           11
// Human-reviewed:   0/25
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       25
//
// GENERATED - DO NOT EDIT MANUALLY

using System.Text.Json;
using System.Text.Json.Serialization;
using Broiler.Mail.Core.Services;

namespace Broiler.Mail.Infrastructure.Persistence;

/// <summary>Owns one process lease for a local profile. Existing configuration files are adopted in place.</summary>
public sealed class MailProfile : IDisposable
{
    public const long DefaultCacheBytes = 256L * 1024 * 1024;
    internal const long MinimumCacheBytes = 256L * 1024;
    internal const long MaximumCacheBytes = 16L * 1024 * 1024 * 1024;
    internal const string SqliteCacheName = "mail-cache.db";
    internal const string BroilerDataCacheName = "mail-cache-v2.bdb";
    private const string PendingProfileName = ".profile-initializing.json";
    private readonly FileStream _lease;
    private IMailCache? _cache;
    private bool _disposed;
    private MailProfile(string directory, ProfileManifest manifest, FileStream lease)
    { DirectoryPath = directory; Manifest = manifest; _lease = lease; }
    public string DirectoryPath { get; }
    public ProfileManifest Manifest { get; private set; }
    public string AccountsPath => Path.Combine(DirectoryPath, "accounts.json");
    public string SettingsPath => Path.Combine(DirectoryPath, "settings.json");
    public string DraftsPath => Path.Combine(DirectoryPath, "drafts.json");
    public MailCacheBackend CacheBackend => Manifest.SchemaVersion == 2 ? MailCacheBackend.BroilerData : MailCacheBackend.Sqlite;
    public string CachePath => Path.Combine(DirectoryPath, CacheName(Manifest.SchemaVersion));

    internal static string CacheName(int schemaVersion) => schemaVersion == 2 ? BroilerDataCacheName : SqliteCacheName;

    public static MailProfile Open(string directory) => Open(directory, MailCacheFactory.DefaultBackend);

    public static MailProfile Open(string directory, MailCacheBackend newProfileBackend)
    {
        if (!Enum.IsDefined(newProfileBackend)) throw new ArgumentOutOfRangeException(nameof(newProfileBackend));
        if (newProfileBackend == MailCacheBackend.Sqlite && !MailCacheFactory.SupportsLegacySqlite)
            throw new InvalidOperationException(MailCacheFactory.LegacyConversionRequired);
        string root = Path.GetFullPath(directory);
        if (!Directory.Exists(root))
        {
            if (OperatingSystem.IsWindows()) Directory.CreateDirectory(root);
            else Directory.CreateDirectory(root, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
        FileStream lease = AcquireLease(root);
        try
        {
            string manifestPath = Path.Combine(root, "profile.json");
            ProfileManifest manifest;
            if (File.Exists(manifestPath))
            {
                manifest = ReadManifest(manifestPath);
                if (manifest.SchemaVersion == 1 && !MailCacheFactory.SupportsLegacySqlite)
                    throw new InvalidDataException(MailCacheFactory.LegacyConversionRequired);
                if (manifest.SchemaVersion == 2 && !File.Exists(Path.Combine(root, BroilerDataCacheName)))
                    throw new InvalidDataException("The Broiler.Data cache file is missing. Restore a verified backup before opening this profile.");
            }
            else
            {
                string pending = Path.Combine(root, PendingProfileName);
                if (File.Exists(pending))
                {
                    manifest = ReadManifest(pending);
                    if (manifest.SchemaVersion != 2 || File.Exists(Path.Combine(root, SqliteCacheName)))
                        throw new InvalidDataException("The interrupted profile initialization cannot be resumed safely.");
                    CompleteNewDataProfile(root, pending, manifestPath);
                    return new(root, manifest, lease);
                }
                if (File.Exists(Path.Combine(root, SqliteCacheName)) || File.Exists(Path.Combine(root, BroilerDataCacheName)) ||
                    File.Exists(Path.Combine(root, "mail-cache.bdb")))
                    throw new InvalidDataException("A cache exists without its profile manifest. Restore the manifest before opening this profile.");
                // Hold legacy write locks too: an old-version settings/draft writer cannot race adoption.
                var locks = new List<FileStream>();
                try
                {
                    string[] files = ["accounts.json", "settings.json", "drafts.json"];
                    foreach (string file in files)
                        locks.Add(new FileStream(Path.Combine(root, file + ".lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None));
                    // Validate everything before creating a manifest or claiming migration succeeded.
                    new JsonAccountStore(Path.Combine(root, "accounts.json")).LoadAsync().GetAwaiter().GetResult();
                    new JsonSettingsStore(Path.Combine(root, "settings.json")).LoadAsync().GetAwaiter().GetResult();
                    new JsonDraftStore(Path.Combine(root, "drafts.json")).LoadAsync().GetAwaiter().GetResult();
                    var existing = files.Where(file => File.Exists(Path.Combine(root, file))).ToArray();
                    string? backup = null;
                    if (existing.Length > 0)
                    {
                        backup = "legacy-" + Guid.NewGuid().ToString("N");
                        string backupRoot = Path.Combine(root, "backups", backup);
                        Directory.CreateDirectory(backupRoot);
                        foreach (string file in existing)
                        {
                            using var input = File.OpenRead(Path.Combine(root, file));
                            using var output = new FileStream(Path.Combine(backupRoot, file), FileMode.CreateNew, FileAccess.Write, FileShare.None);
                            input.CopyTo(output); output.Flush(flushToDisk: true);
                        }
                    }
                    manifest = new() { SchemaVersion = newProfileBackend == MailCacheBackend.BroilerData ? 2 : 1,
                        ProfileId = Guid.NewGuid(), CreatedAt = DateTimeOffset.UtcNow,
                        CacheMaximumBytes = DefaultCacheBytes, LegacyBackup = backup };
                    if (manifest.SchemaVersion == 2)
                    {
                        WriteManifest(pending, manifest, CancellationToken.None);
                        CompleteNewDataProfile(root, pending, manifestPath);
                    }
                    else WriteManifest(manifestPath, manifest, CancellationToken.None);
                }
                finally { foreach (var item in locks) item.Dispose(); }
            }
            return new(root, manifest, lease);
        }
        catch (JsonException error) { lease.Dispose(); throw new InvalidDataException("Profile manifest is corrupt; it was not reset.", error); }
        catch { lease.Dispose(); throw; }
    }

    internal static FileStream AcquireLease(string root)
    {
        try { return new FileStream(Path.Combine(root, "profile.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); }
        catch (IOException error) { throw new IOException("This Mail profile is already open or its lock is unavailable. Close its other instance before continuing.", error); }
    }

    private static void CompleteNewDataProfile(string root, string pending, string manifestPath)
    {
        string cache = Path.Combine(root, BroilerDataCacheName);
        if (!File.Exists(cache))
        {
            string stage = cache + "." + Guid.NewGuid().ToString("N") + ".partial";
            try
            {
                using (new BroilerDataMailCache(stage)) { }
                BroilerDataMailCache.ValidateProfileSnapshot(stage, CancellationToken.None);
                File.Move(stage, cache);
            }
            finally { File.Delete(stage); File.Delete(stage + ".lock"); }
        }
        else BroilerDataMailCache.ValidateProfileSnapshot(cache, CancellationToken.None);
        File.Move(pending, manifestPath);
    }

    public IMailCache OpenCache()
    {
        lock (_lease)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_cache is not null) return _cache;
            if (CacheBackend == MailCacheBackend.BroilerData)
            {
                if (!File.Exists(CachePath)) throw new InvalidDataException("The Broiler.Data cache file is missing.");
                var data = new BroilerDataMailCache(CachePath, requireProfileSchema: true);
                data.SetInitialProfileQuota(Manifest.CacheMaximumBytes);
                return _cache = data;
            }
#if BROILER_MAIL_DATA_ONLY
            throw new InvalidOperationException(MailCacheFactory.LegacyConversionRequired);
#else
            return _cache = new SqliteMailCache(CachePath, Manifest.CacheMaximumBytes);
#endif
        }
    }

    internal void SaveStoragePolicy(ProfileStoragePolicy policy, CancellationToken token)
    {
        string path = Path.Combine(DirectoryPath, "profile.json");
        var current = ReadManifest(path);
        if (current.SchemaVersion != Manifest.SchemaVersion || current.ProfileId != Manifest.ProfileId)
            throw new InvalidDataException("The profile changed or uses an unsupported schema; storage policy was not changed.");
        var candidate = current with { CacheMaximumBytes = policy.MaximumBytes, DownloadPolicy = policy.Downloads };
        WriteManifest(path, candidate, token, overwrite: true);
        Manifest = candidate;
    }

    internal static ProfileManifest ReadManifest(string path)
    {
        using var stream = File.OpenRead(path);
        if (stream.Length > 65536) throw new InvalidDataException("Profile manifest exceeds its supported size.");
        ProfileManifest manifest;
        try { manifest = JsonSerializer.Deserialize(stream, ProfileJsonContext.Default.ProfileManifest) ?? throw new InvalidDataException("Profile manifest is incomplete."); }
        catch (JsonException error) { throw new InvalidDataException("The profile manifest is invalid.", error); }
        if (manifest.SchemaVersion is not (1 or 2) || manifest.ProfileId == Guid.Empty || !Enum.IsDefined(manifest.DownloadPolicy) ||
            manifest.CacheMaximumBytes is < MinimumCacheBytes or > MaximumCacheBytes)
            throw new InvalidDataException("Unsupported profile manifest. Restore a compatible backup; existing files were not reset.");
        return manifest;
    }

    internal static void WriteManifest(string path, ProfileManifest manifest, CancellationToken token, bool overwrite = false)
    {
        string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            { JsonSerializer.Serialize(stream, manifest, ProfileJsonContext.Default.ProfileManifest); stream.Flush(flushToDisk: true); }
            token.ThrowIfCancellationRequested();
            File.Move(temporary, path, overwrite);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }

    public void Dispose()
    {
        lock (_lease)
        {
            if (_disposed) return;
            _disposed = true;
            try { (_cache as IDisposable)?.Dispose(); }
            finally { _lease.Dispose(); }
        }
    }
}

public sealed record ProfileManifest
{
    [JsonRequired] public int SchemaVersion { get; init; }
    [JsonRequired] public Guid ProfileId { get; init; }
    [JsonRequired] public DateTimeOffset CreatedAt { get; init; }
    [JsonRequired] public long CacheMaximumBytes { get; init; }
    public string? LegacyBackup { get; init; }
    [JsonConverter(typeof(JsonStringEnumConverter<OfflineDownloadPolicy>))]
    public OfflineDownloadPolicy DownloadPolicy { get; init; } = OfflineDownloadPolicy.OnDemand;
}

[JsonSourceGenerationOptions(UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow, WriteIndented = true)]
[JsonSerializable(typeof(ProfileManifest))]
internal partial class ProfileJsonContext : JsonSerializerContext;
