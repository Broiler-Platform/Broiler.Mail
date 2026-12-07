# Broiler.Mail milestone 4 profile storage

The Windows x64 checks used .NET SDK 10.0.404 and the pinned `Broiler.Data.AdoNet` `0.1.0-preview.2` package. Broiler.Data is used for converted profiles and for fresh profiles created with `BROILER_MAIL_CACHE_BACKEND=broiler-data`. The profile manifest identifies the backend on subsequent opens. [Migration roadmap](../../broiler-data-migration-roadmap.md) · [Profile ownership](../../../src/Broiler.Mail.Infrastructure/Persistence/MailProfile.cs)

## Verification

- The 106-case regression selection passed, including SQLite schema versions 1–6, a verified SQLite backup import, fresh profile publication and reopen, checksum rejection, policy persistence, backup and restore with pending actions, and protected cleanup cancellation and retry. Account removal checks use the active profile's mutation journal with both backends. Saved export bytes and decoded bodies with inline images survived live profile conversion. [Profile tests](../../../tests/Broiler.Mail.Tests/BroilerDataProfileStorageTests.cs) · [Account removal tests](../../../tests/Broiler.Mail.Tests/AccountRemovalTests.cs)
- The managed Windows profile smoke passed. The published Windows x64 NativeAOT `--smoke-test` exited successfully with Broiler.Data selected for fresh profile composition. Its cache workflows exercise both backends, including backup and restore, uncertain-action review, and account and orphan cleanup. [Smoke entry point](../../../src/Broiler.Mail.Windows/Hosting/ProfileSmokeCheck.cs)
- A separate converter process was terminated during a 50,000-header import after its staged cache exceeded 1 MiB. The destination was absent. Running the same command again imported all 50,000 headers and the mailbox head. The SHA-256 digests of the source SQLite cache and profile manifest matched before and after the interruption and retry. The packaged x64 converter also imported this fixture from the extracted archive. [Converter](../../../eng/Broiler.Mail.ProfileConverter/LegacyProfileConverter.cs) · [Packaging](../../../scripts/Publish-Windows.ps1)
- The backup manifest records each file's size and SHA-256, preserves confirmed receipts and uncertain intents, and records the search preference. Restore validates the staged profile and rebuilds any enabled search index from the restored cache before publication. [Profile storage](../../../src/Broiler.Mail.Infrastructure/Persistence/ProfileStorageService.cs)

## Near-quota backup and restore

The managed probe saved 254 deterministic 1 MiB HTML bodies under a 256 MiB policy. The committed cache was 266,590,133 bytes, or 99.3% of the quota. Both runs verified representative restored body hashes, replay of the saved receipt on the restored copy, and preservation of the live profile's pending receipt. [Probe](../../../eng/Broiler.Mail.StorageProbe/MailProfileProbe.cs)

| Windows x64 run | Verified backup | Verified restore | Process peak working set |
| --- | ---: | ---: | ---: |
| Default GC settings | 1.86 s | 1.12 s | 1,399 MiB |
| 640 MiB managed heap limit | 3.52 s | 9.42 s | 678 MiB |

These are individual integration runs. The measured process includes population, backup, restore, and receipt replay. The full 16 GiB policy range, strict provider-level quota admission, and desktop release qualification remain cutover dependencies. The pinned preview uses conservative Mail-side reservation for growing writes and checkpoints to reclaim journal space. [Capacity and cutover targets](../../decisions/0011-broiler-data-cutover-targets.md) · [Qualification status](../broiler-data-migration-m2/README.md)

```powershell
dotnet build eng/Broiler.Mail.StorageProbe -c Release -m:1 -p:UseSharedCompilation=false -p:NuGetAudit=false
$previous = $env:DOTNET_GCHeapHardLimit
try {
    $env:DOTNET_GCHeapHardLimit = '0x28000000'
    $probe = 'eng/Broiler.Mail.StorageProbe/bin/Release/net10.0/Broiler.Mail.StorageProbe.dll'
    dotnet $probe --verify-data-profile "artifacts/migration-m4-$([guid]::NewGuid().ToString('N'))" 256
}
finally {
    $env:DOTNET_GCHeapHardLimit = $previous
}
```
