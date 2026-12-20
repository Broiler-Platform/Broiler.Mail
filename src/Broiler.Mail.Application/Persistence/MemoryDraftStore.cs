// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   7
// Annotated:        3/7
// Exempt:           4
// Human-reviewed:   0/7
// IP risk:          Low
// Security risk:    High
// Criteria:         3/3
// Resource impact:  1/10 max
// Unverified:       7
//
// GENERATED - DO NOT EDIT MANUALLY

using Broiler.Mail.Core.Messages;
using Broiler.Mail.Core.Services;

namespace Broiler.Mail.Application.Persistence;

/// <summary>Explicit demo/headless storage; the production Windows composition uses JsonDraftStore.</summary>
// Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=1; Fingerprint=DFCE79
// Hairs-Falsified-If: two SaveAsync calls made with the same expected revision both succeed, so the second replaces the first draft without a DraftConflictException
// Hairs-Human:        PENDING
public sealed class MemoryDraftStore(bool libraryEnabled = false) : IDraftLibraryStore
{
    private readonly object _gate = new();
    private DraftStoreState _state = new(0, null);
    public bool IsPersistent => false;
    internal bool LibraryEnabled { get; } = libraryEnabled;
    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=1; Fingerprint=759050
    // Hairs-Falsified-If: LoadAsync returns a revision number paired with a draft that belongs to a different revision while a SaveAsync runs concurrently
    // Hairs-Human:        PENDING
    public Task<DraftStoreState> LoadAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate) return Task.FromResult(_state);
    }
    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=1; Fingerprint=E5CEB2
    // Hairs-Falsified-If: two SaveAsync calls made with the same expected revision both succeed, so the second replaces the first draft without a DraftConflictException
    // Hairs-Human:        PENDING
    public Task<DraftStoreState> SaveAsync(long expectedRevision, DraftSnapshot? draft, CancellationToken cancellationToken = default)
    {
        return Change(expectedRevision, state => state with { Draft = draft }, cancellationToken);
    }

    public Task<DraftStoreState> ParkAsync(long expectedRevision, CancellationToken token = default) =>
        Change(expectedRevision, state =>
        {
            var active = state.Draft ?? throw new InvalidOperationException("No active draft to park.");
            var saved = state.SavedDrafts ?? [];
            if (saved.Count >= 20) throw new InvalidOperationException("The draft library is full.");
            return state with { Draft = null, SavedDrafts = saved.Append(active).ToArray() };
        }, token);

    public Task<DraftStoreState> ActivateAsync(long expectedRevision, Guid id, CancellationToken token = default) =>
        Change(expectedRevision, state =>
        {
            var saved = state.SavedDrafts ?? [];
            var selected = saved.SingleOrDefault(row => row.Draft.Id == id)
                ?? throw new InvalidOperationException("The saved draft no longer exists.");
            var remaining = saved.Where(row => row.Draft.Id != id).ToList();
            if (state.Draft is { } active) remaining.Add(active);
            return state with { Draft = selected, SavedDrafts = remaining.ToArray() };
        }, token);

    public Task<DraftStoreState> RemoveSavedAsync(long expectedRevision, Guid id, CancellationToken token = default) =>
        Change(expectedRevision, state =>
        {
            var saved = state.SavedDrafts ?? [];
            var remaining = saved.Where(row => row.Draft.Id != id).ToArray();
            if (remaining.Length == saved.Count) throw new InvalidOperationException("The saved draft no longer exists.");
            return state with { SavedDrafts = remaining };
        }, token);

    private Task<DraftStoreState> Change(long revision, Func<DraftStoreState, DraftStoreState> change, CancellationToken token)
    {
        lock (_gate)
        {
            token.ThrowIfCancellationRequested();
            if (_state.Revision != revision) throw new DraftConflictException();
            return Task.FromResult(_state = change(_state) with { Revision = checked(revision + 1) });
        }
    }
}
