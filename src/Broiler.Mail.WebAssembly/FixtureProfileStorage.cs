using Broiler.Mail.Core.Services;

namespace Broiler.Mail.WebAssembly;

internal sealed class FixtureProfileStorage(Action clearMail) : IProfileStorage, IProfileStorageMaintenance
{
    private const long MiB = 1024 * 1024;
    private readonly List<ProfileBackupInfo> _backups =
    [
        new("December recovery", FixtureMailbox.FixtureDate, 48 * MiB),
        new("November recovery", FixtureMailbox.FixtureDate.AddMonths(-1), 32 * MiB),
    ];
    private bool _cleared;

    public string ProfileDirectory => Path.GetFullPath("/fixture-profile");
    public ProfileStoragePolicy Policy { get; private set; } = new(256 * MiB, OfflineDownloadPolicy.OnDemand);

    public Task<ProfileStorageInfo> GetInfoAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(new ProfileStorageInfo(_cleared ? 0 : 24 * MiB, Policy.MaximumBytes,
            _cleared ? 0 : 6, _cleared ? 0 : 6, _backups.Sum(row => row.Bytes)));
    }

    public Task<IReadOnlyList<ProfileBackupInfo>> ListBackupsAsync(CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        return Task.FromResult<IReadOnlyList<ProfileBackupInfo>>(_backups.ToArray());
    }

    public Task DeleteBackupAsync(ProfileBackupInfo backup, CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        if (!_backups.Remove(backup)) throw new InvalidOperationException("The selected fixture backup changed.");
        return Task.CompletedTask;
    }

    public Task ClearCacheWithoutBackupAsync(CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        clearMail();
        _cleared = true;
        return Task.CompletedTask;
    }

    public Task<ProfileStoragePolicy> SetPolicyAsync(ProfileStoragePolicy policy, CancellationToken cancellationToken = default) =>
        Task.FromResult(Policy = policy);

    public Task<string> CreateBackupAsync(string destinationDirectory, CancellationToken cancellationToken = default) =>
        Task.FromException<string>(new ProfileBackupDiskFullException(new IOException("Synthetic disk full.")));

    public Task<ProfileCleanupResult> ClearDownloadedMailAsync(string recoveryDirectory, CancellationToken cancellationToken = default) =>
        Task.FromException<ProfileCleanupResult>(new ProfileBackupDiskFullException(new IOException("Synthetic disk full.")));

    public Task<string> RestoreBackupAsync(string backupDirectory, string newProfileDirectory, CancellationToken cancellationToken = default) =>
        Task.FromException<string>(new IOException("Restore is unavailable in this fixture."));
}
