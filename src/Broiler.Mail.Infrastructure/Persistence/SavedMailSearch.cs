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

using Broiler.Mail.Core.Messages;
using Broiler.Mail.Core.Services;

namespace Broiler.Mail.Infrastructure.Persistence;

internal static class SavedMailSearch
{
    internal static void Validate(MailHeaderSearchQuery query)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (query.AccountId.Value == Guid.Empty) throw new ArgumentException("An account is required.", nameof(query));
        if (query.Text is null || query.Text.Length > 256 || query.Text.Any(char.IsControl) || !Enum.IsDefined(query.Field) ||
            (string.IsNullOrWhiteSpace(query.Text) && query.SenderContains is null && query.IsRead is null && query.IsStarred is null && query.IsBodyCached is null && query.ReceivedFrom is null && query.ReceivedBefore is null) ||
            query.SenderContains is {} senderFilter && (string.IsNullOrWhiteSpace(senderFilter) || senderFilter.Length > 256 || senderFilter.Any(char.IsControl)))
            throw new ArgumentException("Choose bounded search text or at least one sender/flag/date filter and a supported search field.", nameof(query));
        if (query.Scope is { } requestedScope && (!Enum.IsDefined(requestedScope) || query.Field != default) || query.Engine is { } requestedEngine &&
            (!Enum.IsDefined(requestedEngine) || query.Scope is null || query.Scope == MailSearchScope.SenderOrSubject && requestedEngine == MailSearchEngine.Indexed))
            throw new ArgumentException("A search scope replaces the field, and an engine applies only to a scope that searches message text.", nameof(query));
        if (query.MailboxId is { } name) _ = new MailboxKey(query.AccountId, name, 1);
        if (query.ReceivedFrom is { } start && query.ReceivedBefore is { } end && start >= end)
            throw new ArgumentException("The received-date interval must have a positive duration.", nameof(query));
        if (query.AccountMailboxSnapshot is {} snapshot && (query.MailboxId is not null || snapshot.Length != 64 || !snapshot.All(Uri.IsHexDigit)))
            throw new ArgumentException("Invalid all-folder mailbox snapshot.", nameof(query));
        if (query.BeforeMessage is { } cursor)
        {
            _ = new MailboxKey(cursor.AccountId, cursor.MailboxId, cursor.UidValidity);
            if (cursor.Uid == 0 || cursor.AccountId != query.AccountId || query.MailboxId is {} explicitFolder && explicitFolder != cursor.MailboxId || query.MailboxId is null && query.AccountMailboxSnapshot is null)
                throw new ArgumentException("Search continuation must belong to the explicit account and mailbox.", nameof(query));
        }
        if (query.BeforeReceivedAt is not null && (query.BeforeMessage is null || query.MailboxId is not null))
            throw new ArgumentException("Search continuation date belongs only to an all-folder continuation.", nameof(query));
        if (query.MaximumCount is < 1 or > 500) throw new ArgumentOutOfRangeException(nameof(query));
    }
}
