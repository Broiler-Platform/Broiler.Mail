// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   3
// Annotated:        0/3
// Exempt:           0
// Human-reviewed:   0/3
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       3
//
// GENERATED - DO NOT EDIT MANUALLY

namespace Broiler.Mail.Infrastructure.Persistence;

/// <summary>Opens a standalone Broiler.Data cache.</summary>
public static class MailCacheFactory
{
    public static string GetCachePath(string profileDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(profileDirectory);
        string root = Path.GetFullPath(profileDirectory);
        string current = Path.Combine(root, MailProfile.BroilerDataCacheName);
        string earlier = Path.Combine(root, "mail-cache.bdb");
        return !File.Exists(current) && File.Exists(earlier) ? earlier : current;
    }

    public static BroilerDataMailCache Create(string profileDirectory) => new(GetCachePath(profileDirectory));
}
