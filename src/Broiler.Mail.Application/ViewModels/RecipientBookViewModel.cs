// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   11
// Annotated:        0/11
// Exempt:           12
// Human-reviewed:   0/11
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       11
//
// GENERATED - DO NOT EDIT MANUALLY

using Broiler.UI;
using Broiler.Mail.Core.Accounts;
using Broiler.Mail.Core.Services;

namespace Broiler.Mail.Application.ViewModels;

/// <summary>Local opt-in suggestions; late loads never cross account boundaries.</summary>
public sealed class RecipientBookViewModel(IRecipientBook store, IUiDispatcher dispatcher) : IDisposable
{
    private AccountId? _account;
    private CancellationTokenSource _context = new();
    private long _generation;
    private bool _disposed;
    public event EventHandler? Changed;
    internal event Action<AccountId>? EntriesChanged;
    internal AccountId? Account => _account;
    private bool _refreshPending;
    public IReadOnlyList<SavedRecipient> Recipients { get; private set; } = [];
    public bool IsBusy { get; private set; }
    public bool IsReady { get; private set; }
    public bool IsError { get; private set; }
    public string Status { get; private set; } = "Save recipients explicitly. Addresses are never collected from mail or Bcc.";
    public Task LoadTask { get; private set; } = Task.CompletedTask;
    public void SetAccount(AccountId? account)
    {
        if (_disposed || _account == account) return;
        _context.Cancel(); _context.Dispose(); _context = new(); _generation++;
        _account = account; _refreshPending = false; Recipients = []; IsReady = false; IsBusy = false; IsError = false;
        Status = "Contacts are saved separately for each account.";
        if (account is not null) LoadTask = ReloadAsync(); else Changed?.Invoke(this, EventArgs.Empty);
    }
    public IReadOnlyList<SavedRecipient> Suggest(string prefix, int limit = 8)
    {
        if (!IsReady || prefix is null || prefix.Length > 320 || prefix.Any(char.IsControl)) return [];
        prefix = prefix.Trim();
        return Array.AsReadOnly(Recipients.Where(row => row.Address.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) || row.Name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)).Take(Math.Clamp(limit, 0, 500)).ToArray());
    }
    internal void RefreshAccount(AccountId account)
    {
        if (_account != account || _disposed) return;
        if (IsBusy) _refreshPending = true;
        else _ = ReloadAsync();
    }

    public Task ReloadAsync() => RunAsync(null, "Loading saved recipients…");
    public Task SaveAsync(string address, string name) => RunAsync((account, token) => store.SaveAsync(SavedRecipient.Create(account, address, name), token), "Saving recipient…");
    public Task RemoveAsync(string address) => RunAsync((account, token) => store.RemoveAsync(account, address, token), "Removing saved recipient…");
    private async Task RunAsync(Func<AccountId, CancellationToken, Task>? change, string busy)
    {
        if (_disposed || IsBusy || _account is not { } account || change is not null && !IsReady) return;
        long generation = _generation; var token = _context.Token;
        IsBusy = true; IsError = false; Status = busy; Changed?.Invoke(this, EventArgs.Empty);
        IReadOnlyList<SavedRecipient>? rows = null; string? error = null; bool changed = false;
        try
        {
            if (change is not null)
            {
                await change(account, token).ConfigureAwait(false);
                changed = true;
            }
            rows = await store.LoadAsync(account, token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) { return; }
        catch (Exception failure) when (failure is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException or InvalidOperationException)
        { error = failure.Message; }
        if (_disposed || !changed && generation != _generation) return;
        try
        {
            dispatcher.Post(() =>
            {
                if (_disposed) return;
                if (changed) EntriesChanged?.Invoke(account);
                if (generation != _generation) return;
                IsBusy = false; IsError = error is not null;
                if (rows is not null) { Recipients = rows; IsReady = true; }
                Status = error is null ? $"{Recipients.Count} saved contacts for this account." : "Saved recipients could not be updated: " + error;
                Changed?.Invoke(this, EventArgs.Empty);
                if (_refreshPending)
                {
                    _refreshPending = false;
                    _ = ReloadAsync();
                }
            });
        }
        catch (ObjectDisposedException) { }
    }
    public void Dispose() { if (_disposed) return; _disposed = true; _context.Cancel(); _context.Dispose(); }
}
