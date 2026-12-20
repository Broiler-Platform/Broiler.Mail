// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   13
// Annotated:        0/13
// Exempt:           10
// Human-reviewed:   0/13
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       13
//
// GENERATED - DO NOT EDIT MANUALLY

using Broiler.Mail.Core.Messages;

namespace Broiler.Mail.Application.ViewModels;

/// <summary>Where keyboard focus belongs after a composition request.</summary>
public enum CompositionFocus { Recipients, Body }

/// <summary>Raised when the composer should be shown, whether a draft was started or an existing one is kept.</summary>
public sealed class CompositionRequestedEventArgs(CompositionKind? kind, bool started, CompositionFocus focus) : EventArgs
{
    /// <summary>Null for a new message.</summary>
    public CompositionKind? Kind { get; } = kind;
    /// <summary>False when an existing draft was retained instead of starting another.</summary>
    public bool Started { get; } = started;
    public CompositionFocus Focus { get; } = focus;
}

/// <summary>
/// New, Reply, Reply all, and Forward, shared by the reader and the composer so both start drafts
/// identically. A modified editable draft is saved before another composition opens.
/// </summary>
public sealed class CompositionCommands
{
    private readonly ComposerViewModel _composer;
    private readonly InboxViewModel _inbox;

    public CompositionCommands(ComposerViewModel composer, InboxViewModel inbox)
    {
        _composer = composer;
        _inbox = inbox;
        composer.Changed += (_, _) => Changed?.Invoke(this, EventArgs.Empty);
        inbox.Changed += (_, _) => Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Raised when the composer or the open message changes command availability.</summary>
    public event EventHandler? Changed;
    public event EventHandler<CompositionRequestedEventArgs>? Requested;

    /// <summary>True when a draft can be started, or when an existing draft can be revealed instead.</summary>
    public bool CanCompose => _composer.CanStart || _composer.HasDraft;
    /// <summary>Reply and Forward also need the open message's loaded reply headers.</summary>
    public bool CanRespond => CanCompose && !_inbox.IsBusy && _inbox.Body?.Composition is not null;

    public Task StartNewAsync() => StartAsync(null);
    public Task RespondAsync(CompositionKind kind) => StartAsync(kind);
    internal void RevealCurrentDraft() => Reveal(null, false);

    // Keep repeated Reply on the same message bound to its current draft.
    private (Guid Draft, MailMessageKey Message, CompositionKind Kind)? _response;
    internal bool IsStarting { get; private set; }

    private async Task StartAsync(CompositionKind? kind)
    {
        if (IsStarting || (kind is null ? !CanCompose : !CanRespond)) return;
        var original = kind is null ? null : _inbox.Body;
        var account = _composer.OutboxAccount;
        var previous = _composer.DraftId;
        IsStarting = true;
        try
        {
            bool sameReply = original is not null && _response is { } response &&
                response.Draft == previous && response.Message == original.Key && response.Kind == kind;
            Guid? parked = null;
            if (previous is { } id && !sameReply && _composer.CanReplaceActiveDraft)
            {
                bool blank = _composer.IsBlankDraft;
                if (blank || _composer.CanParkDraft)
                {
                    bool replaced = blank ? await _composer.DiscardAsync().ConfigureAwait(false)
                        : await _composer.ParkDraftAsync().ConfigureAwait(false);
                    if (!replaced) { await _composer.ContinueCompositionOnUiAsync(() => Reveal(kind, false)); return; }
                    if (!blank) parked = id;
                    await _composer.ContinueCompositionOnUiAsync(() =>
                    {
                        if (_composer.OutboxAccount != account || original is not null && _inbox.Body?.Key != original.Key) return;
                        StartDraft(kind, original, parked);
                    });
                    return;
                }
            }

            if (previous is not null && !sameReply && _composer.CanReplaceActiveDraft &&
                _composer.SupportsDraftLibrary && _composer.SavedDraftLibraryCount >= 20)
            {
                _composer.ExplainFullDraftLibrary();
                Reveal(kind, false);
            }
            else if (sameReply) Reveal(kind, false);
            else StartDraft(kind, original, null);
        }
        finally { IsStarting = false; }
    }

    private void StartDraft(CompositionKind? kind, MailMessageBody? original, Guid? parked)
    {
        bool started = kind is null ? _composer.StartNew() : _composer.StartFromMessage(original!, kind.Value);
        if (started && _composer.DraftId is { } draft)
        {
            _response = kind is { } response && original is not null ? (draft, original.Key, response) : null;
            if (parked is { } saved) _composer.OfferSwitchBack(saved);
        }
        Reveal(kind, started);
    }

    private void Reveal(CompositionKind? kind, bool started)
    {
        if (!started && !_composer.HasDraft) return;
        var focus = started && kind is null or CompositionKind.Forward ? CompositionFocus.Recipients : CompositionFocus.Body;
        Requested?.Invoke(this, new(kind, started, focus));
    }
}
