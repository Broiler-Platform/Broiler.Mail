// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   2
// Annotated:        0/2
// Exempt:           0
// Human-reviewed:   0/2
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       2
//
// GENERATED - DO NOT EDIT MANUALLY

namespace Broiler.Mail.Infrastructure.Persistence;

public sealed partial class FileMessageSourceExports
{
    internal async Task CopySavedFilesForConversionAsync(string destination, CancellationToken token)
    {
        CheckDirectory(_profile);
        await using var sourceLease = await LockAsync(token).ConfigureAwait(false);
        await using var attachmentLease = await AttachmentLockAsync(token).ConfigureAwait(false);
        CheckCatalogFile();
        var catalog = await Catalog.ReadAsync(token).ConfigureAwait(false);
        var copied = CopyDirectory(ExportDirectory);
        foreach (var receipt in catalog.Entries)
            if (copied.TryGetValue(receipt.FileName, out var file) &&
                (file.Bytes != receipt.Bytes || !string.Equals(file.Sha256, receipt.Sha256, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidDataException("A saved original no longer matches its receipt. Restore it before conversion.");
        if (File.Exists(CatalogPath))
            ProfileStorageService.CopyAndHash(CatalogPath, Path.Combine(destination, "source-export-catalog.json"),
                "source-export-catalog.json", token);
        _ = CopyDirectory(AttachmentDirectory);

        Dictionary<string, ProfileBackupFile> CopyDirectory(string source)
        {
            var files = new Dictionary<string, ProfileBackupFile>(StringComparer.Ordinal);
            if (!Directory.Exists(source)) return files;
            CheckDirectory(source);
            string target = Path.Combine(destination, Path.GetFileName(source));
            Directory.CreateDirectory(target);
            long total = 0;
            foreach (string path in Directory.EnumerateFileSystemEntries(source))
            {
                token.ThrowIfCancellationRequested();
                var info = new FileInfo(path);
                if ((info.Attributes & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0)
                    throw new InvalidDataException("Saved export folders must contain local files without links.");
                if (info.Name.EndsWith(".part", StringComparison.Ordinal)) continue;
                total += info.Length;
                if (total > MaximumDirectoryBytes || files.Count == MaximumFiles)
                    throw new InvalidDataException("Saved exports exceed the supported profile limits.");
                files.Add(info.Name, ProfileStorageService.CopyAndHash(path, Path.Combine(target, info.Name), info.Name, token, info.Length));
            }
            return files;
        }
    }
}
