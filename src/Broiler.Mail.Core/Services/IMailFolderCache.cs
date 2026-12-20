// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   4
// Annotated:        0/4
// Exempt:           0
// Human-reviewed:   0/4
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       4
//
// GENERATED - DO NOT EDIT MANUALLY

using Broiler.Mail.Core.Accounts;
using Broiler.Mail.Core.Messages;

namespace Broiler.Mail.Core.Services;

/// <summary>Mailbox identities with saved headers, including successfully received empty mailboxes.</summary>
public interface IMailFolderCache
{
    Task<IReadOnlyList<string>> GetCachedMailboxIdsAsync(AccountId account, CancellationToken cancellationToken = default);

    /// <summary>The last complete folder listing, if one has been saved for this account.</summary>
    Task<IReadOnlyList<MailFolder>?> ReadDiscoveredFoldersAsync(AccountId account, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<MailFolder>?>(null);

    Task SaveDiscoveredFoldersAsync(AccountId account, IReadOnlyList<MailFolder> folders, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;
}
