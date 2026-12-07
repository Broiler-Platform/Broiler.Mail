// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   3
// Annotated:        0/3
// Exempt:           3
// Human-reviewed:   0/3
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       3
//
// GENERATED - DO NOT EDIT MANUALLY

using Broiler.Mail.Application.ViewModels;
using Broiler.Mail.Core.Accounts;
using Broiler.Mail.Core.Messages;
using Broiler.Mail.Core.Services;
using Broiler.Mail.Infrastructure.Persistence;
using Broiler.UI.Standard;

namespace Broiler.Mail.Windows.Hosting;

internal static class SearchPagingSmokeCheck
{
    internal static async Task RunAsync(string directory, AccountProfile account, MailCacheBackend backend)
    {
        var cache = MailCacheFactory.Create(directory, backend); using var cacheLifetime = cache as IDisposable; var mailbox = new MailboxKey(account.Id, "INBOX", 7);
        var rows = Enumerable.Range(1, 501).Select(uid => new MailMessageSummary
        {
            Key = new(account.Id, "INBOX", 7, (uint)uid), Sender = "Synthetic sender", Subject = "Paging fixture",
            ReceivedAt = DateTimeOffset.UtcNow.AddDays(-1), IsStarred = true,
        }).ToArray();
        await cache.SaveSummariesAsync(mailbox, rows.Take(500).ToArray(), DateTimeOffset.UtcNow);
        await cache.SaveSummariesAsync(mailbox, rows.Skip(500).ToArray(), DateTimeOffset.UtcNow);
        await cache.SaveBodyAsync(mailbox, new(rows[0].Key, "Older saved paging body") { Composition = new() { MessageId = "paging@example.test" } });
        using var model = new InboxViewModel(new NoNetworkReceiver(), new ImmediateUiDispatcher(), cache);
        model.SetAccount(account with { IsEnabled = false }); await model.CacheLoadTask;
        model.SetSearch("Paging", true, true); model.SetSearchScope(MailSearchScope.SenderOrSubject); model.SetSearchReceivedWithinDays(7);
        await model.SearchSavedHeadersAsync();
        if (model.Messages.Count != 500 || !model.CanLoadNextSearchPage || model.SearchPageNumber != 1)
            throw new InvalidOperationException("Published saved-search first page failed.");
        model.SetSearchScope(MailSearchScope.MessageBody); model.SetSearch("different edited query"); model.SetSearchReceivedWithinDays(null);
        await model.LoadNextSearchPageAsync();
        if (model.Messages.Single().Key != rows[0].Key || model.CanLoadNextSearchPage || model.SearchPageNumber != 2)
            throw new InvalidOperationException("Published saved-search continuation failed.");
        await model.SelectAsync(rows[0].Key);
        if (model.Body?.PlainText != "Older saved paging body" || !model.IsBodyFromCache)
            throw new InvalidOperationException("Published saved-search continuation body failed.");
        if (!Broiler.Mail.Application.Views.ParsedMessageHeaders.Lines(model.Messages.Single(), model.Body!.Composition, true).Any(line => line == "Message-ID: paging@example.test"))
            throw new InvalidOperationException("Published parsed-header inspection failed.");
        await model.LoadPreviousSearchPageAsync();
        if (model.SearchPageNumber != 1 || model.Messages.Count != 500 || model.CanLoadPreviousSearchPage)
            throw new InvalidOperationException("Published previous search page failed.");
        await model.LoadNextSearchPageAsync();
        if (model.SearchPageNumber != 2 || model.Messages.Single().Key != rows[0].Key)
            throw new InvalidOperationException("Published next page after previous failed.");
        model.SetSearch("Synthetic sender"); model.SetSearchScope(MailSearchScope.SenderOrSubject); await model.SearchSavedHeadersAsync();
        if (model.Messages.Count != 500) throw new InvalidOperationException("Published sender-or-subject search failed.");
        model.SetSearchScope(MailSearchScope.MessageBody); await model.SearchSavedHeadersAsync();
        if (model.Messages.Count != 0) throw new InvalidOperationException("Published message-body search included sender matches.");
        model.SetSearch("", true, true); model.SetSearchScope(MailSearchScope.SenderOrSubject); await model.SearchSavedHeadersAsync();
        if (model.Messages.Count != 500) throw new InvalidOperationException("Published filter-only search failed.");
        model.SetSearch("Older saved"); model.SetSearchScope(MailSearchScope.MessageBody);
        await model.SearchSavedHeadersAsync();
        if (model.Messages.Single().Key != rows[0].Key || model.SearchEngineUsed != MailSearchEngine.Literal || model.SearchCoverageNote?.Contains("headers only") != true)
            throw new InvalidOperationException("Published message-body search without an index failed.");
        await model.SelectAsync(rows[0].Key);
        if (model.Body?.PlainText != "Older saved paging body" || !model.IsBodyFromCache)
            throw new InvalidOperationException("Published body-preview search could not open its saved match.");
        model.SetSearch("Paging fixture"); model.SetSearchScope(MailSearchScope.Everywhere);
        await model.SearchSavedHeadersAsync();
        if (model.Messages.Count != 500) throw new InvalidOperationException("Published combined header/body search failed.");
        model.SetSearchCustomDateRange("0001-01-01..9999-12-31");
        await model.SearchSavedHeadersAsync();
        if (model.Messages.Count != 500 || model.SearchDateError is not null) throw new InvalidOperationException("Published custom UTC dates failed.");
        model.SetSearchCustomDateRange("2026-11-02..2026-11-01");
        if (model.CanSearch || model.SearchDateError is null || model.Messages.Count != 500)
            throw new InvalidOperationException("Published invalid UTC dates changed search results.");
        await ((IMailReadStateCache)cache).UpdateReadStateAsync(rows[0].Key, true);
        await ((IMailStarStateCache)cache).UpdateStarStateAsync(rows[0].Key, false);
        model.SetSearchReceivedWithinDays(null); model.SetSearchText(""); model.SetSearchScope(MailSearchScope.Everywhere);
        model.SetSearchFilters(true, false, true); await model.SearchSavedHeadersAsync();
        if (model.Messages.Single().Key != rows[0].Key) throw new InvalidOperationException("Published read/unstarred/downloaded filters failed.");
        model.SetSearchFilters(true, false, false); await model.SearchSavedHeadersAsync();
        if (model.Messages.Count != 0) throw new InvalidOperationException("Published missing-body filter ignored saved body.");
        var index = (IMailSearchIndex)cache;
        await index.RebuildSearchIndexAsync();
        model.SetSearchFilters(null, null, null); model.SetSearch("Paging fixture");
        await model.SearchSavedHeadersAsync();
        if (model.Messages.Count != 500 || !model.CanLoadNextSearchPage || model.SearchEngineUsed != MailSearchEngine.Indexed)
            throw new InvalidOperationException("Published indexed first page failed.");
        await model.LoadNextSearchPageAsync();
        if (model.Messages.Single().Key != rows[0].Key || model.SearchEngineUsed != MailSearchEngine.Indexed)
            throw new InvalidOperationException("Published indexed continuation failed.");
        model.SetSearch("Older saved"); model.SetSearchScope(MailSearchScope.MessageBody);
        await model.SearchSavedHeadersAsync();
        if (model.Messages.Single().Key != rows[0].Key || model.SearchEngineUsed != MailSearchEngine.Indexed)
            throw new InvalidOperationException("Published indexed saved-preview search failed.");
        await cache.SaveBodyAsync(mailbox, new(rows[0].Key, "Updated indexed preview"));
        model.SetSearch("Updated indexed"); await model.SearchSavedHeadersAsync();
        if (model.Messages.Single().Key != rows[0].Key || !(await index.GetSearchIndexInfoAsync()).Ready)
            throw new InvalidOperationException("Published transactional index maintenance failed.");
        await cache.SaveBodyAsync(mailbox, new(rows[1].Key, "Bounded retained-body preview") { RetainedBodyText = new string('x', 34000) + " full retained tail phrase" });
        model.SetSearch("full retained tail phrase"); model.SetSearchSenderText("SYNTHETIC sender"); await model.SearchSavedHeadersAsync();
        if (model.Messages.Single().Key != rows[1].Key || !model.SearchNotice!.Contains("beyond the preview") || (await index.GetSearchIndexInfoAsync()).RetainedBodyDocuments != 1)
            throw new InvalidOperationException("Published retained-body search/coverage failed.");
        await model.SelectAsync(rows[1].Key);
        if (model.Body?.PlainText != "Bounded retained-body preview" || !model.IsBodyFromCache) throw new InvalidOperationException("Published retained-body hit changed preview or fetched mail.");
        model.SetSearchSenderText("unmatched sender"); await model.SearchSavedHeadersAsync();
        if (model.Messages.Count != 0) throw new InvalidOperationException("Published full-body phrase ignored sender filter.");
        model.SetSearchSenderText("SYNTHETIC sender");
        var previewOnly = await ((IMailLocalSearch)cache).SearchHeadersAsync(new(account.Id, "full retained tail phrase") { Field = MailHeaderSearchField.IndexedHeadersOrBodyPreview, MailboxId = "INBOX" });
        if (previewOnly.Messages.Count != 0) throw new InvalidOperationException("Published preview search included retained-only text.");
        await index.DisableSearchIndexAsync();
        if ((await index.GetSearchIndexInfoAsync()).Ready || (await cache.ReadBodyAsync(mailbox, rows[0].Key.Uid))?.PlainText != "Updated indexed preview")
            throw new InvalidOperationException("Published derived-index removal changed saved mail.");
        model.SetSearchScope(MailSearchScope.Everywhere); await model.SearchSavedHeadersAsync();
        if (model.Messages.Single().Key != rows[1].Key || model.SearchEngineUsed != MailSearchEngine.Literal || model.ListProblem is not null)
            throw new InvalidOperationException("Published search without an index did not scan retained text directly.");
        await model.ClearSearchAsync();
        if (model.IsSearchActive || model.SearchPageNumber != 0)
            throw new InvalidOperationException("Published saved-search continuation exit failed.");
    }

    private sealed class NoNetworkReceiver : IMailReceiver
    {
        public Task TestConnectionAsync(AccountProfile account, CancellationToken token = default) => throw new InvalidOperationException("No network in paging fixture.");
        public Task<MailInboxPage> GetInboxAsync(AccountProfile account, int count, MailInboxCursor? older = null, CancellationToken token = default) => throw new InvalidOperationException("No network in paging fixture.");
        public Task<MailMessageBody> GetBodyAsync(AccountProfile account, MailMessageKey key, CancellationToken token = default) => throw new InvalidOperationException("No network in paging fixture.");
    }
}
