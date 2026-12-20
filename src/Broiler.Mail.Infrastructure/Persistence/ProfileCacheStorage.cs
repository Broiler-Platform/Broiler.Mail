// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   12
// Annotated:        0/12
// Exempt:           2
// Human-reviewed:   0/12
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       12
//
// GENERATED - DO NOT EDIT MANUALLY

using Broiler.Mail.Core.Accounts;
using Broiler.Mail.Core.Services;

namespace Broiler.Mail.Infrastructure.Persistence;

internal interface IProfileCacheStorage
{
    string DatabasePath { get; }
    Task<T> WithStorageAsync<T>(Func<IProfileCacheSession, T> operation, CancellationToken token);
}

// Each operation holds the cache's writer gate for the lifetime of the session.
internal interface IProfileCacheSession
{
    (long Headers, long Bodies) CountMail(CancellationToken token);
    AccountDownloadedMailInfo CountMail(AccountId account, CancellationToken token);
    OrphanDownloadedMailPage FindOrphans(IReadOnlyCollection<AccountId> configured, CancellationToken token);
    void SetPolicy(ProfileStoragePolicy policy, Action persist);
    void CopyDatabase(string destination, CancellationToken token);
    bool SearchIndexEnabled { get; }
    void ClearMail(AccountId? account, CancellationToken token);
    bool Compact();
    void ReplaceWithEmptyCache(CancellationToken token);
    void SaveAccountLabel(AccountId account, string label, CancellationToken token);
}
