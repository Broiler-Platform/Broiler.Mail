// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   2
// Annotated:        0/2
// Exempt:           0
// Human-reviewed:   0/2
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       2
//
// GENERATED - DO NOT EDIT MANUALLY

using Broiler.Mail.Core.Services;

namespace Broiler.Mail.Infrastructure.Persistence;

public sealed partial class ProfileStorageService
{
    public Task<OrphanDownloadedMailPage> FindOrphanDownloadedMailAsync(CancellationToken token = default)
        => _storage.WithStorageAsync(session =>
        {
            using var locks = AcquireConfigurationLocks(token);
            var configured = new JsonAccountCollectionStore(ProfileDirectory).ReadExistingAccountsAsync(token).GetAwaiter().GetResult();
            return session.FindOrphans(configured.Select(row => row.Id).ToArray(), token);
        }, token);
}
