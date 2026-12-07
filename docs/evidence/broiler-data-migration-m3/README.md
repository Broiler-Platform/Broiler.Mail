# Broiler.Mail milestone 3 cache parity

The opt-in Broiler.Data cache passed the shared cache contract on Windows x64 using `Broiler.Data.AdoNet` `0.1.0-preview.2` and .NET SDK 10.0.404. At milestone 3, Windows profile composition still used the SQLite backend. [Migration roadmap](../../broiler-data-migration-roadmap.md)

## Cache and workflow verification

- The 341-case persistence and workflow regression suite and the 11-case factory-backed contract passed. The contract exercises confirmed MOVE retry and repair after reopen, permanent delete, confirmed read and star recovery, uncertain actions, attachment marks, mailbox membership and epoch isolation, and saved-search scopes, cursors, and accented phrases. The managed tokenizer uses .NET Unicode categories and preserves the combining marks accepted within words by SQLite. The suite also checks damaged Broiler.Data checkpoint membership and stale or damaged indexes. Account cleanup removes saved headers, bodies, heads, checkpoints, and index documents for the chosen account while preserving other accounts. [Cache contract tests](../../../tests/Broiler.Mail.Tests/MailCacheContractTests.cs)
- The managed Windows profile smoke and the published Windows x64 NativeAOT `--smoke-test` passed. Each ran nine existing cache workflows with both backends. These covered offline header and body downloads, move and undo, permanent delete, received attachments, receipt recovery, complete mailbox snapshots, account search, and search paging. The milestone 3 runs exercised profile backup and confirmed cleanup through SQLite. [Windows smoke entry point](../../../src/Broiler.Mail.Windows/Hosting/ProfileSmokeCheck.cs)
- File-backed version 2 caches support the derived search index. Legacy version 1 caches still support literal search. Keeping the index off for version 1 prevents earlier clients from editing cache content without advancing the index revision. The source commit advances its revision atomically. If the derived update fails, its older revision prevents indexed results from being treated as current and literal search stays available. [Index lifecycle](../../../src/Broiler.Mail.Infrastructure/Persistence/BroilerDataMailCache.SearchIndex.cs)

## Search and payload measurements

The 100,000-header managed probe used two accounts with overlapping message identities. Each cohort ran a warmup and seven measured trials. The indexed query matched a phrase stored beyond the preview. [Benchmark](../../../eng/Broiler.Mail.StorageProbe/MailBenchmark.cs)

| Windows x64 workload | Median | Slowest |
| --- | ---: | ---: |
| Managed literal header search, 100,000 headers | 22.9 ms | 47.6 ms |
| Managed index rebuild, 100,000 headers | 11.72 s | 18.58 s |
| Managed indexed retained-phrase search, 100,000 headers | 0.80 s | 1.21 s |
| NativeAOT literal header search, 10,000 headers | 2.5 ms | 5.9 ms |
| NativeAOT index rebuild, 10,000 headers | 0.67 s | 0.92 s |
| NativeAOT indexed retained-phrase search, 10,000 headers | 99.2 ms | 108.3 ms |

The 100,000-header search latencies met the milestone 1 targets. The managed search process peaked at 884 MiB with index rebuild included and no managed heap cap. The import-and-reopen memory budget applies to a separate workload. The Windows x64 NativeAOT payload probe verified all eight supported fixtures, including moves that preserved the decoded payload under its new message key. The 5 MiB HTML case exceeded the shared decoded-cache limit. [Cutover targets](../../decisions/0011-broiler-data-cutover-targets.md) · [Payload probe](../../../eng/Broiler.Mail.StorageProbe/MailPayloadProbe.cs)

## Reproduce the search workload

```powershell
dotnet build eng/Broiler.Mail.StorageProbe -c Release -m:1 -p:UseSharedCompilation=false -p:NuGetAudit=false
$probe = 'eng/Broiler.Mail.StorageProbe/bin/Release/net10.0/Broiler.Mail.StorageProbe.dll'
$run = New-Item -ItemType Directory -Path "artifacts/migration-m3-$([guid]::NewGuid().ToString('N'))"
dotnet $probe --migration-mail-benchmark journal 100000 (Join-Path $run.FullName 'managed') (Join-Path $run.FullName 'managed.jsonl')
```
