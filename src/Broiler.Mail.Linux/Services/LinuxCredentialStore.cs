using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Broiler.Mail.Core.Accounts;
using Broiler.Mail.Core.Services;

namespace Broiler.Mail.Linux.Services;

/// <summary>Abstraction over a Linux Secret Service provider (e.g., <c>secret-tool</c>).</summary>
internal interface ISecretServiceTransport
{
    bool IsAvailable();
    Task<string?> ReadAsync(string accountId, string protocol, string binding, CancellationToken cancellationToken);
    Task WriteAsync(string accountId, string protocol, string binding, string secret, CancellationToken cancellationToken);
    Task DeleteAsync(string accountId, string protocol, CancellationToken cancellationToken);
}

/// <summary>
/// Linux credential store backed by D-Bus Secret Service (<c>secret-tool</c>) when available,
/// with an explicit in-memory session-only fallback that never writes plaintext secrets to disk.
/// </summary>
internal sealed class LinuxCredentialStore : ICredentialStore
{
    private const int MaximumSecretLength = 1280;
    private readonly ISecretServiceTransport _transport;
    private readonly ConcurrentDictionary<(string AccountId, string Protocol), (string Binding, string Secret)> _sessionSecrets = new();

    public LinuxCredentialStore()
        : this(new SecretToolTransport())
    {
    }

    internal LinuxCredentialStore(ISecretServiceTransport transport)
    {
        _transport = transport ?? throw new ArgumentNullException(nameof(transport));
    }

    /// <summary>True when the most recent operation used persistent Secret Service storage rather than session-only memory.</summary>
    public bool IsUsingSessionFallback { get; private set; }

    public async Task<string?> ReadAsync(CredentialKey key, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(key);
        cancellationToken.ThrowIfCancellationRequested();

        if (_transport.IsAvailable())
        {
            try
            {
                string? secret = await _transport.ReadAsync(key.AccountId.ToString(), key.Protocol.ToString(), key.Binding, cancellationToken).ConfigureAwait(false);
                IsUsingSessionFallback = false;
                if (secret is not null)
                    return secret;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex) when (ex is IOException or InvalidOperationException)
            {
                IsUsingSessionFallback = true;
            }
        }
        else
        {
            IsUsingSessionFallback = true;
        }

        if (_sessionSecrets.TryGetValue(Slot(key), out var entry) &&
            string.Equals(entry.Binding, key.Binding, StringComparison.Ordinal))
        {
            return entry.Secret;
        }

        return null;
    }

    public async Task WriteAsync(CredentialKey key, string secret, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(secret);
        if (secret.Length is 0 or > MaximumSecretLength || secret.Contains('\0'))
            throw new ArgumentException("Enter a password of 1–1280 characters without null characters.", nameof(secret));

        cancellationToken.ThrowIfCancellationRequested();

        if (_transport.IsAvailable())
        {
            try
            {
                await _transport.WriteAsync(key.AccountId.ToString(), key.Protocol.ToString(), key.Binding, secret, cancellationToken).ConfigureAwait(false);
                _sessionSecrets.TryRemove(Slot(key), out _);
                IsUsingSessionFallback = false;
                return;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex) when (ex is IOException or InvalidOperationException)
            {
                IsUsingSessionFallback = true;
            }
        }
        else
        {
            IsUsingSessionFallback = true;
        }

        _sessionSecrets[Slot(key)] = (key.Binding, secret);
    }

    public async Task DeleteAsync(CredentialKey key, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(key);
        cancellationToken.ThrowIfCancellationRequested();

        _sessionSecrets.TryRemove(Slot(key), out _);

        if (_transport.IsAvailable())
        {
            try
            {
                await _transport.DeleteAsync(key.AccountId.ToString(), key.Protocol.ToString(), cancellationToken).ConfigureAwait(false);
                IsUsingSessionFallback = false;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex) when (ex is IOException or InvalidOperationException)
            {
                IsUsingSessionFallback = true;
            }
        }
        else
        {
            IsUsingSessionFallback = true;
        }
    }

    private static (string AccountId, string Protocol) Slot(CredentialKey key) =>
        (key.AccountId.ToString(), key.Protocol.ToString());

    private sealed class SecretToolTransport : ISecretServiceTransport
    {
        private static readonly TimeSpan CommandTimeout = TimeSpan.FromSeconds(10);

        public bool IsAvailable() =>
            OperatingSystem.IsLinux() &&
            !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("DBUS_SESSION_BUS_ADDRESS")) &&
            FindSecretTool() is not null;

        public async Task<string?> ReadAsync(string accountId, string protocol, string binding, CancellationToken cancellationToken)
        {
            var result = await RunAsync(
                ["lookup", "application", "broiler-mail", "account-id", accountId, "protocol", protocol, "binding", binding],
                stdin: null,
                cancellationToken).ConfigureAwait(false);

            if (result.ExitCode == 0)
                return result.Stdout.TrimEnd('\r', '\n');

            // secret-tool exits with 1 when no matching item is found.
            if (result.ExitCode == 1 && string.IsNullOrWhiteSpace(result.Stderr))
                return null;

            throw new IOException($"Secret Service lookup failed (exit {result.ExitCode}).");
        }

        public async Task WriteAsync(string accountId, string protocol, string binding, string secret, CancellationToken cancellationToken)
        {
            string label = $"Broiler Mail ({protocol})";
            var result = await RunAsync(
                ["store", "--label", label, "application", "broiler-mail", "account-id", accountId, "protocol", protocol, "binding", binding],
                stdin: secret,
                cancellationToken).ConfigureAwait(false);

            if (result.ExitCode != 0)
                throw new IOException($"Secret Service store failed (exit {result.ExitCode}).");
        }

        public async Task DeleteAsync(string accountId, string protocol, CancellationToken cancellationToken)
        {
            var result = await RunAsync(
                ["clear", "application", "broiler-mail", "account-id", accountId, "protocol", protocol],
                stdin: null,
                cancellationToken).ConfigureAwait(false);

            if (result.ExitCode is not (0 or 1))
                throw new IOException($"Secret Service clear failed (exit {result.ExitCode}).");
        }

        private static string? FindSecretTool()
        {
            string? pathEnv = Environment.GetEnvironmentVariable("PATH");
            if (string.IsNullOrWhiteSpace(pathEnv))
                return null;

            foreach (string dir in pathEnv.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
            {
                string candidate = Path.Combine(dir, "secret-tool");
                if (File.Exists(candidate))
                    return candidate;
            }

            return null;
        }

        private static async Task<(int ExitCode, string Stdout, string Stderr)> RunAsync(
            IReadOnlyList<string> arguments,
            string? stdin,
            CancellationToken cancellationToken)
        {
            string executable = FindSecretTool() ?? throw new InvalidOperationException("secret-tool is unavailable.");
            var startInfo = new ProcessStartInfo(executable)
            {
                UseShellExecute = false,
                RedirectStandardInput = stdin is not null,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
            };
            foreach (string arg in arguments)
                startInfo.ArgumentList.Add(arg);

            using var process = Process.Start(startInfo) ?? throw new IOException("Could not start secret-tool.");
            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            linkedCts.CancelAfter(CommandTimeout);

            try
            {
                if (stdin is not null)
                {
                    await process.StandardInput.WriteAsync(stdin.AsMemory(), linkedCts.Token).ConfigureAwait(false);
                    process.StandardInput.Close();
                }

                Task<string> stdoutTask = process.StandardOutput.ReadToEndAsync(linkedCts.Token);
                Task<string> stderrTask = process.StandardError.ReadToEndAsync(linkedCts.Token);
                await process.WaitForExitAsync(linkedCts.Token).ConfigureAwait(false);
                return (process.ExitCode, await stdoutTask.ConfigureAwait(false), await stderrTask.ConfigureAwait(false));
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                try { process.Kill(entireProcessTree: true); } catch { }
                throw new IOException("Secret Service operation timed out.");
            }
            catch
            {
                try { if (!process.HasExited) process.Kill(entireProcessTree: true); } catch { }
                throw;
            }
        }
    }
}
