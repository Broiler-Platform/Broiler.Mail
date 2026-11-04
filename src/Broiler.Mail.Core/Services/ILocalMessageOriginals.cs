using Broiler.Mail.Core.Accounts;

namespace Broiler.Mail.Core.Services;

/// <summary>Local file identities are independent of IMAP UIDs. No operation contacts a server.</summary>
public interface ILocalMessageOriginals
{
    Task<LocalOriginalContent> OpenFileAsync(string path, CancellationToken token = default);
    Task<LocalOriginalReceipt> ImportAsync(AccountId account, LocalOriginalContent content, CancellationToken token = default);
    Task<IReadOnlyList<LocalOriginalReceipt>> ListImportsAsync(AccountId account, CancellationToken token = default);
    Task<LocalOriginalContent> ReadImportAsync(LocalOriginalReceipt receipt, CancellationToken token = default);
}
public sealed record LocalOriginalContent(string FileName, byte[] Bytes);
public sealed record LocalOriginalReceipt(Guid Id, AccountId AccountId, string FileName, int Bytes, string Sha256, DateTimeOffset ImportedAt);
