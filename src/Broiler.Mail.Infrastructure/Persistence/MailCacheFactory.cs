// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   11
// Annotated:        0/11
// Exempt:           3
// Human-reviewed:   0/11
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       11
//
// GENERATED - DO NOT EDIT MANUALLY

using Broiler.Mail.Core.Services;

namespace Broiler.Mail.Infrastructure.Persistence;

/// <summary>
/// Available local mail cache storage backends.
/// The default is selected by the Mail build. Both values are retained for transition diagnostics.
/// </summary>
public enum MailCacheBackend
{
    /// <summary>Default SQLite-backed local mail cache (<c>mail-cache.db</c>).</summary>
    Sqlite = 0,

    /// <summary>Experimental fully managed Broiler.Data backend. PREVIEW pending human review.</summary>
    BroilerData = 1
}

/// <summary>
/// Resolves the local cache backend and its database path.
/// </summary>
public static class MailCacheFactory
{
    public const string BackendEnvironmentVariable = "BROILER_MAIL_CACHE_BACKEND";

    private const MailCacheBackend BuildDefault =
#if BROILER_MAIL_DATA_ONLY
        MailCacheBackend.BroilerData;
#else
        MailCacheBackend.Sqlite;
#endif

    public static MailCacheBackend DefaultBackend => BuildDefault;

    public static bool SupportsLegacySqlite =>
#if BROILER_MAIL_DATA_ONLY
        false;
#else
        true;
#endif

    internal const string LegacyConversionRequired =
        "This Mail build requires a Broiler.Data profile. Use the separate Profile Converter to import the SQLite profile or backup into a new directory.";

    public static MailCacheBackend ResolveBackend(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return DefaultBackend;
        }

        return value.Trim().ToLowerInvariant() switch
        {
            "sqlite" when SupportsLegacySqlite => MailCacheBackend.Sqlite,
            "sqlite" => throw new InvalidOperationException(LegacyConversionRequired),
            "broilerdata" or "broiler.data" or "broiler-data" => MailCacheBackend.BroilerData,
            _ => throw new ArgumentException($"Unsupported mail cache backend '{value}'.", nameof(value))
        };
    }

    public static MailCacheBackend ResolveBackendFromEnvironment() =>
        ResolveBackend(Environment.GetEnvironmentVariable(BackendEnvironmentVariable));

    public static string GetCachePath(string profileDirectory, MailCacheBackend backend = BuildDefault)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(profileDirectory);
        string root = Path.GetFullPath(profileDirectory);
        return backend switch
        {
            MailCacheBackend.Sqlite when SupportsLegacySqlite => Path.Combine(root, MailProfile.SqliteCacheName),
            MailCacheBackend.Sqlite => throw new InvalidOperationException(LegacyConversionRequired),
            MailCacheBackend.BroilerData => GetBroilerDataPath(root),
            _ => throw new ArgumentOutOfRangeException(nameof(backend), backend, "Unsupported mail cache backend.")
        };
    }

    private static string GetBroilerDataPath(string root)
    {
        // Earlier clients only look for the legacy filename.
        string current = Path.Combine(root, MailProfile.BroilerDataCacheName);
        string legacy = Path.Combine(root, "mail-cache.bdb");
        return !File.Exists(current) && File.Exists(legacy) ? legacy : current;
    }

    public static IMailCache Create(
        string profileDirectory,
        MailCacheBackend backend = BuildDefault,
        long maximumBytes = MailProfile.DefaultCacheBytes)
    {
        string cachePath = GetCachePath(profileDirectory, backend);
        return backend switch
        {
#if !BROILER_MAIL_DATA_ONLY
            MailCacheBackend.Sqlite => new SqliteMailCache(cachePath, maximumBytes),
#endif
            MailCacheBackend.BroilerData => new BroilerDataMailCache(cachePath),
            _ => throw new ArgumentOutOfRangeException(nameof(backend), backend, "Unsupported mail cache backend.")
        };
    }
}
