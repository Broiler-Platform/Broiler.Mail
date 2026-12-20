// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   13
// Annotated:        0/13
// Exempt:           1
// Human-reviewed:   0/13
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       13
//
// GENERATED - DO NOT EDIT MANUALLY

using Broiler.Mail.Core.Accounts;
using Broiler.Mail.Core.Messages;
using Broiler.Mail.Core.Validation;
using Broiler.UI.Forms;

namespace Broiler.Mail.Application.ViewModels;

public sealed partial class ComposerViewModel
{
    internal sealed record SenderChoice(AccountId AccountId, string Address, string Label);

    private Func<IReadOnlyList<AccountProfile>>? _configuredAccounts;
    internal void UseConfiguredAccounts(Func<IReadOnlyList<AccountProfile>> accounts) => _configuredAccounts = accounts;

    private IEnumerable<AccountProfile> SenderAccounts
    {
        get
        {
            if (_configuredAccounts is null) return _account is { } account ? [account] : [];
            return _configuredAccounts().Select(profile => _account is { } current && current.Id == profile.Id ? current : profile);
        }
    }

    private AccountProfile? DraftSenderAccount => _seed is { } draft
        ? SenderAccounts.FirstOrDefault(account => account.Id == draft.AccountId &&
            account.IsEnabled && account.HasSenderAddress(draft.FromAddress)) : null;

    internal AccountId? SelectedSenderAccountId => _seed?.AccountId ?? _account?.Id;
    internal bool CanSelectSender => _seed is null ? CanStart :
        CanEdit && SubmissionState == DraftSubmissionState.Editing && _seed.SubmissionDate is null;

    internal IReadOnlyList<SenderChoice> AvailableSenders
    {
        get
        {
            var accounts = (_seed is null ? SenderAccounts.Where(account => account.Id == _account?.Id) : SenderAccounts)
                .Where(account => account.IsEnabled).ToArray();
            return accounts.SelectMany(account => account.SenderAddresses().Where(address => address.Length > 0)
                .Select(address => new SenderChoice(account.Id, address, accounts.Length == 1
                    ? address : $"{address} · {account.DisplayName}"))).ToArray();
        }
    }

    public IReadOnlyList<string> SenderChoices => AvailableSenders.Select(choice => choice.Address).ToArray();

    public bool SelectSender(string address) =>
        SelectedSenderAccountId is { } account && SelectSender(account, address);

    public bool SelectSender(AccountId accountId, string address)
    {
        if (!CanSelectSender || SenderAccounts.FirstOrDefault(account => account.Id == accountId && account.IsEnabled) is not { } account ||
            !account.HasSenderAddress(address)) return false;
        if (_seed is not { } draft)
        {
            if (account.Id != _account?.Id) return false;
            _selectedSender = address;
            _senderWasExplicit = true;
            Notify();
            return true;
        }

        if (draft.AccountId == accountId && draft.FromAddress == address) return true;
        try
        {
            var identity = MailComposition.Create(account, address);
            var defaults = draft.CompositionDefaults;
            string body = PlainText;
            string to = To, cc = Cc;
            if (defaults?.SignatureBlock is { } previous)
            {
                int offset = FindSignature(body, previous, defaults.SignatureBeforeQuote);
                if (offset >= 0)
                {
                    string replacement = SignatureBlock(account, address, defaults.IsReply, defaults.SignatureBeforeQuote);
                    body = body[..offset] + replacement + body[(offset + previous.Length)..];
                    defaults = defaults with { SignatureBlock = replacement };
                }
            }
            if (defaults?.ReplyAll is { } recipients && draft.AccountId != accountId &&
                (recipients.AutomaticTo == to || recipients.AutomaticCc == cc))
            {
                var (toAddresses, ccAddresses) = MailComposition.ReplyRecipients(account, recipients.Originator, recipients.To, recipients.Cc);
                bool replaceTo = recipients.AutomaticTo == to;
                bool replaceCc = recipients.AutomaticCc == cc;
                if (replaceTo) to = string.Join(", ", toAddresses);
                if (replaceCc) cc = string.Join(", ", ccAddresses);
                defaults = defaults with { ReplyAll = recipients with
                    { AutomaticTo = replaceTo ? to : null, AutomaticCc = replaceCc ? cc : null } };
            }

            _seed = draft with
            {
                AccountId = identity.AccountId, FromAddress = identity.FromAddress, FromDisplayName = identity.FromDisplayName,
                CompositionDefaults = defaults,
            };
            To = to; Cc = cc; PlainText = body;
            _sendConfirmationPending = _reminderAcknowledged = null;
            ClearBlankSubjectConfirmation();
            Status = "";
            Persist();
            Notify();
            return true;
        }
        catch (ArgumentException error)
        {
            Status = error.Message;
            StatusKind = FeedbackKind.Error;
            Notify();
            return false;
        }
    }

    private static string SignatureBlock(AccountProfile account, string address, bool replying, bool beforeQuote)
    {
        string signature = account.SenderSignature(address, replying);
        ConfigurationValidator.ValidateSignature(signature);
        signature = signature.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
        return string.IsNullOrWhiteSpace(signature) ? "" : "\n\n-- \n" + signature + (beforeQuote ? "\n\n" : "");
    }

    private static int FindSignature(string body, string block, bool beforeQuote)
    {
        if (block.Length == 0)
        {
            if (!beforeQuote) return body.Length;
            // A generated quote has two leading newlines. If that boundary was edited, keep the body as written.
            int quote = body.IndexOf("\n\n> ", StringComparison.Ordinal);
            return quote >= 0 ? quote : body.IndexOf("\n\n[Quoted ", StringComparison.Ordinal);
        }
        if (!beforeQuote)
            return body.EndsWith(block, StringComparison.Ordinal) ? body.Length - block.Length : -1;
        int offset = body.IndexOf(block, StringComparison.Ordinal);
        return offset >= 0 && body.IndexOf(block, offset + block.Length, StringComparison.Ordinal) < 0 ? offset : -1;
    }
}
