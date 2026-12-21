// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   7
// Annotated:        0/7
// Exempt:           9
// Human-reviewed:   0/7
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       7
//
// GENERATED - DO NOT EDIT MANUALLY

using Broiler.Mail.Application.Preview;
using Broiler.Mail.Core.Diagnostics;
using Broiler.Mail.Core.Messages;
using Broiler.Mail.Infrastructure.Preview;
using Broiler.UI;

namespace Broiler.Mail.Windows.Preview;

/// <summary>UI-thread-owned consent state; background results commit only to the same live surface.</summary>
internal sealed class InlineRemoteImageSession : IDisposable
{
    private readonly ScrollableHtmlView _surface;
    private readonly string _rawHtml;
    private readonly IReadOnlyDictionary<string, MailEmbeddedImage> _embedded;
    private readonly Func<RemoteImageBroker> _createBroker;
    private Dictionary<string, MailEmbeddedImage> _permittedDownloads = new(StringComparer.OrdinalIgnoreCase);
    private CancellationTokenSource? _active;
    private int _generation;
    private bool _disposed;
    internal event EventHandler? Changed;
    internal RemoteImageState State { get; private set; }

    internal InlineRemoteImageSession(ScrollableHtmlView surface, string rawHtml,
        IReadOnlyDictionary<string, MailEmbeddedImage> embedded, int total, Func<RemoteImageBroker> createBroker)
    {
        (_surface, _rawHtml, _embedded, _createBroker) = (surface, rawHtml, embedded, createBroker);
        State = new(total, 0, false, total is > 0 and <= RemoteImageBroker.MaximumImages,
            total > RemoteImageBroker.MaximumImages ? $"This message exceeds the {RemoteImageBroker.MaximumImages} remote-image limit." : "Remote images are blocked.");
    }

    internal async Task LoadAsync()
    {
        if (_disposed || !State.CanLoad || State.IsLoading) return;
        long attempt = HtmlResourceLoader.StartAttempt();
        int requested = State.Total;
        int generation = ++_generation;
        var cancellation = _active = new CancellationTokenSource();
        var dispatcher = _surface.Session?.Dispatcher;
        var permitted = _permittedDownloads;
        State = State with { IsLoading = true, CanLoad = false, Status = "Loading remote images for this message…" };
        Changed?.Invoke(this, EventArgs.Empty);
        try
        {
            using var broker = _createBroker();
            var batch = await Task.Run(() => broker.LoadBatchAsync(_rawHtml, _embedded, permitted, cancellation.Token, attempt)).ConfigureAwait(false);
            Post(() =>
            {
                if (!Current()) return;
                try
                {
                    _surface.UpdateHtml(batch.Document.Html, preserveReadingPosition: true);
                    _permittedDownloads = batch.Images;
                    int loaded = batch.Result.TotalSucceeded;
                    bool onlyPolicyBlocks = batch.Result.TotalBlocked > 0 && batch.Result.TotalFailed == 0 && batch.Result.TotalBudgetExceeded == 0;
                    State = new(State.Total, loaded, false, loaded < State.Total,
                        loaded == State.Total ? $"Loaded {loaded} remote images for this message. Permission is not saved."
                        : onlyPolicyBlocks ? $"Loaded {loaded} of {State.Total} remote images. The remaining images were blocked by the preview policy."
                        : $"Loaded {loaded} of {State.Total} remote images. Unavailable images can be retried.");
                    _active = null;
                    Changed?.Invoke(this, EventArgs.Empty);
                }
                catch (Exception error) when (error is not OutOfMemoryException)
                {
                    MailLogger.Error("HtmlPreview", $"Could not apply image load | attempt={attempt} | stage=update_preview", error);
                    Failed();
                }
            });
        }
        catch (OperationCanceledException)
        {
            Post(() => { if (Current()) Failed("Remote image loading timed out. Loaded images are kept."); });
        }
        catch (InvalidDataException error) when (RemoteImageBroker.IsPolicyRejection(error))
        {
            Post(() => { if (Current()) Failed(error.Message); });
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            MailLogger.Error("HtmlPreview", $"Image load finished | attempt={attempt} | outcome=unexpected_failure | requested={requested}", error);
            Post(() => { if (Current()) Failed(); });
        }
        finally { cancellation.Dispose(); }

        bool Current() => !_disposed && !_surface.IsDisposed && generation == _generation && !cancellation.IsCancellationRequested;
        void Failed(string status = "Remote images could not be loaded. The current message remains available; you can retry.")
        {
            _active = null;
            State = State with { IsLoading = false, CanLoad = true, Status = status };
            Changed?.Invoke(this, EventArgs.Empty);
        }
        void Post(Action action)
        {
            try { if (dispatcher is null) action(); else dispatcher.Post(action); }
            catch (ObjectDisposedException) { }
        }
    }

    internal void Cancel()
    {
        if (_disposed || !State.IsLoading) return;
        ++_generation;
        try { _active?.Cancel(); } catch (ObjectDisposedException) { }
        _active = null;
        State = State with { IsLoading = false, CanLoad = true, Status = "Remote image loading canceled. Previously loaded images are kept." };
        Changed?.Invoke(this, EventArgs.Empty);
    }

    internal void Block()
    {
        if (_disposed || _surface.IsDisposed) return;
        ++_generation;
        try { _active?.Cancel(); } catch (ObjectDisposedException) { }
        _active = null; _permittedDownloads = new(StringComparer.OrdinalIgnoreCase);
        try
        {
            // Rebuild from original HTML and original embedded resources, with no remote approval map.
            _surface.UpdateHtml(HtmlPreviewPolicy.Create(_rawHtml, _embedded).Html, preserveReadingPosition: true);
            State = new(State.Total, 0, false, State.Total is > 0 and <= RemoteImageBroker.MaximumImages,
                "Remote images are blocked again. Previously sent requests cannot be undone. Load explicitly to contact servers again.");
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            State = new(State.Total, 0, false, false, "The blocked preview could not be rebuilt. Use the text reader; remote permission was cleared.");
            _surface.HideAfterResourceResetFailure();
        }
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true; ++_generation;
        try { _active?.Cancel(); } catch (ObjectDisposedException) { }
        _active = null;
        _permittedDownloads = new(StringComparer.OrdinalIgnoreCase);
    }
}
