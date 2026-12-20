// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   2
// Annotated:        0/2
// Exempt:           2
// Human-reviewed:   0/2
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       2
//
// GENERATED - DO NOT EDIT MANUALLY

using Broiler.Mail.Core.Accounts;

namespace Broiler.Mail.Core.Services;

/// <summary>Recovery-backed account removal with optional downloaded mail cleanup. Server mail is kept.</summary>
public interface IAccountRemovalService
{
    bool CanClearLocalMail => false;
    Task RemoveAndClearLocalMailAsync(AccountProfile expected, Action<string> backupCreated, CancellationToken token = default) =>
        throw new NotSupportedException("Account mail cleanup is unavailable.");

    Task RemoveAsync(AccountProfile expected, bool forgetPasswords, Action<string> backupCreated,
        CancellationToken cancellationToken = default);
}
