// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   5
// Annotated:        0/5
// Exempt:           4
// Human-reviewed:   0/5
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       5
//
// GENERATED - DO NOT EDIT MANUALLY

using System.Text;
using Broiler.Mail.Application.Persistence;
using Broiler.Mail.Core.Accounts;
using Broiler.Mail.Core.Messages;
using Broiler.Mail.Core.Services;
using Broiler.Mail.Infrastructure.Persistence;

namespace Broiler.Mail.Windows;

/// <summary>Disposable synthetic profile for the native workspace acceptance scenario.</summary>
internal sealed class DemoSavedWorkspace : IDisposable
{
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("Broiler.Mail.Workspace-");
    private BroilerDataMailCache? _cache;
    public BroilerDataMailCache Cache => _cache!;
    public FileMessageSourceExports Exports { get; private set; } = null!;
    public MemoryDraftStore Drafts { get; } = new(libraryEnabled: true);

    public static DemoSavedWorkspace Create(AccountProfile account, DateTimeOffset now)
    {
        var fixture = new DemoSavedWorkspace();
        try
        {
            fixture.SeedAsync(account, now).GetAwaiter().GetResult();
            return fixture;
        }
        catch
        {
            fixture.Dispose();
            throw;
        }
    }

    private async Task SeedAsync(AccountProfile account, DateTimeOffset now)
    {
        _cache = new BroilerDataMailCache(Path.Combine(_directory.FullName, "mail.bdb"));
        Exports = new FileMessageSourceExports(_directory.FullName);
        var mailbox = new MailboxKey(account.Id, "INBOX", 7);
        var match = new MailMessageKey(account.Id, "INBOX", 7, 101);
        var other = match with { Uid = 102 };
        await Cache.SaveSummariesAsync(mailbox,
        [
            new() { Key = match, Subject = "Fixture planning note", Sender = "planner@example.test", ReceivedAt = now },
            new() { Key = other, Subject = "Fixture unrelated note", Sender = "other@example.test", ReceivedAt = now.AddMinutes(-1) },
        ], now);
        await Cache.SaveBodyAsync(mailbox, new(match, "Short planning preview.")
        {
            RetainedBodyText = "Short planning preview. The cobalt lantern is in the extended saved body.",
            IsTruncated = true,
        });
        await Cache.SaveBodyAsync(mailbox, new(other, "Unrelated synthetic body.") { RetainedBodyText = "Unrelated synthetic body." });
        await Cache.RebuildSearchIndexAsync();

        await Exports.SaveAsync(new(match, Encoding.ASCII.GetBytes(
            "From: planner@example.test\r\nSubject: Fixture original\r\nContent-Type: text/plain\r\n\r\nVerified original fixture body.\r\n")));
        var draft = new DraftSnapshot
        {
            Draft = MailComposition.Create(account) with { Subject = "Fixture retained submission", PlainText = "Outbox fixture body", SubmissionDate = now },
            ToText = "recipient@example.test", CcText = "", BccText = "",
            State = DraftSubmissionState.Unknown,
        };
        var state = await Drafts.SaveAsync(0, draft);
        await Drafts.ParkAsync(state.Revision);
    }

    public void Dispose()
    {
        _cache?.Dispose();
        if (_directory.Exists) _directory.Delete(recursive: true);
    }
}
