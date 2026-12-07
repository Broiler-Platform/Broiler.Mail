# Broiler.Data milestone 2 qualification

The Mail workspace exercised the pinned `Broiler.Data.AdoNet` `0.1.0-preview.2` package on Windows x64 with .NET SDK 10.0.404. Broiler.Data source tests were built from a copy of the sibling checkout and run separately. Milestone 2 remains open. [Cutover targets](../../decisions/0011-broiler-data-cutover-targets.md) · [Package pins](../../../Directory.Packages.props)

## Verified behavior

- New file-backed Mail caches use the journal. Existing snapshot and journal caches remain readable with their existing formats. The focused cache test exercises a newly journaled store through checkpoint and reopen and a pre-existing snapshot through reopen. All 13 focused tests passed. [Cache constructor](../../../src/Broiler.Mail.Infrastructure/Persistence/BroilerDataMailCache.cs) · [Cache tests](../../../tests/Broiler.Mail.Tests/BroilerDataMailCacheTests.cs)
- The Broiler.Data checkout passed all 238 unit tests and 11 integration tests. The suites cover format and transactional behavior, including competing opens, corrupt or truncated journal data, failed publication, and recovery after process termination. The xUnit executables ran directly after VSTest could not connect to its test host.
- The package-backed probe passed the existing 10,000-header and four-body process-termination cases and preserved the full database digest after termination at candidate flush and installation. The milestone 1 measurements also cover 500-row imports and account-scoped paging at 100,000 headers. [Milestone 1 evidence](../broiler-data-migration-m1/README.md)

## Capacity and payload measurements

The capacity probe imported 256 headers and 256 one-MiB HTML bodies, then changed flags, deleted one body, checkpointed, reopened, and matched the full logical digest. One initial run and seven measured fresh-process trials completed with a 1 GiB managed heap limit and a 320 MiB checkpoint candidate limit. Some measured trials overlapped other build activity on the same host. The timings are observations and do not establish an isolated reference-machine result.

| Metric | Observation |
| --- | ---: |
| Store bytes before checkpoint | 273,875,002 |
| Installed checkpoint bytes | 267,509,342 |
| Checkpoint duration, median and slowest | 1.92 s and 9.75 s |
| Reopen and verify after checkpoint, median and slowest | 286 ms and 343 ms |
| Largest process peak working set | 1,057 MiB |
| Journal growth from one read-flag update | 1,049,136 bytes |

The slowest checkpoint exceeded the 5 s gate even without measuring a contending writer. These runs verified ordinary checkpoint and reopen at this size. An earlier attempt to terminate a child during the 256 MiB checkpoint encountered a Windows sharing violation during cleanup, so the interruption evidence at this size remains incomplete.

A separate two-table ADO.NET experiment reduced the journal append for one flag change from 1,048,706 bytes with a colocated 1 MiB BLOB to 126 bytes when the body was in its own table.

## Mail body layout

Fresh opt-in caches use `mail-cache-v2.bdb`. Headers and flags live in the message table, and decoded bodies live in a separate table keyed by account, mailbox, UIDVALIDITY, and UID. Body saves and deletes update both tables in one transaction. Profiles with only an existing `mail-cache.bdb` keep using the embedded-body schema and can still be opened by earlier versions. Earlier versions look for the legacy filename, so they cannot select the new schema through the factory. The application still defaults to SQLite.

All 52 focused storage tests passed. They verify payload hashes after flag changes and reopen, check that deleting and re-adding a header cannot reveal its old body, and exercise the legacy filename and schema. Read and star updates each stay within the 64 KiB journal budget on a message with both 1 MiB of HTML and a 1 MiB inline image. Legacy caches keep their existing write costs. [Cache implementation](../../../src/Broiler.Mail.Infrastructure/Persistence/BroilerDataMailCache.cs) · [Cache tests](../../../tests/Broiler.Mail.Tests/BroilerDataMailCacheTests.cs)

The split-body capacity probe passed all data checks in one warmup and seven measured trials of the same 256-body workload. The package was still `0.1.0-preview.2`. The read and unread operations each appended 265 bytes per trial, down from 1,049,136 bytes with the old layout. Median times were 3.32 ms for read and 14.30 ms for unread. Their slowest trials were 30.55 ms and 29.11 ms. The payload probe passed, as did the small checkpoint interruption probe in both managed and Windows x64 NativeAOT builds. Checkpoint duration at capacity was 4.05 s median and 14.16 s at its slowest, so the maintenance time gate remains open.

## Broiler.Data source changes

The sibling Broiler.Data checkout now provides writer-locked snapshot export and database file limits through the file store and ADO.NET. Export flushes and verifies a temporary file before publishing to a new path. Journal-backed exports carry a fresh journal header so derived table membership reopens without conversion. The file limit covers committed snapshot or journal bytes and rejects oversized writes before publication. It applies for the life of the open store. Mail continues to reference the earlier preview package.

The initial 256 MiB export succeeded, but reopening it exceeded the 1 GiB managed heap limit. The snapshot reader now verifies and reads the file without renting an image-sized buffer. A managed repeat exported 268,446,960 bytes in 1.89 s and reopened and verified all 256 payload hashes in 453 ms. Peak working set was 629 MiB. This was a single storage-engine workload, with neither profile files nor competing writers. The reader still keeps live values in memory.

All 244 unit tests and 11 integration tests passed on the updated source, including six new export and file-limit cases. Windows x64 NativeAOT verification succeeded after running MSBuild outside the sandbox. The same 256-payload fixture exported in 1.30 s, reopened and verified in 423 ms, and peaked at 545 MiB. This was a source build, with no change to Mail’s NuGet pin.

## Large journal candidate

Broiler.Data now supports an opt-in BRDJ v3 journal with a 16 GiB file limit. The store keeps committed value offsets in memory and loads payloads on demand. Checkpoint and export stream payloads into a verified candidate. The existing journal formats remain readable and retain their limits. An earlier reader refuses the new format rather than opening a partial view. A file-backed ADO.NET caller selects it with `Large Journal=true` when creating a journal.

The local candidate is `0.1.0-m2.local.1`. Its ADO.NET package SHA-256 is `0D20FA911389FD7F61EA5B864436475F557C657424B0C9B2DF09A5B2493C53AD` and its file store package SHA-256 is `0F5875A05239FC82E8ECBFA19F7A4C274E1CA99246BAEC653732DB8887D41B9C`. A staged Mail build restored these exact packages, opted into the new format, and set its file limit from the cache factory. Its Windows x64 NativeAOT small checkpoint probe verified recovery after terminating the writer before and after checkpoint installation. The regular Mail package pin is still `0.1.0-preview.2`.

All 249 Data unit tests and 11 integration tests passed for the source revision. The added cases cover offset reads after commits, failed checkpoint replacement, successful replacement, export, and process termination at both sides of publication.

### Near-limit engine workload

The managed engine probe wrote 1,022 deterministic 16 MiB values under a 16 GiB configured quota and a 768 MiB managed heap limit. A quota-rejected write left the file length and key set intact. The probe reopened the journal, checkpointed it, exported a standalone snapshot, and verified all 1,022 restored SHA-256 hashes. This was a file-store workload without the Mail search index, profile files, or concurrent writers.

| Metric | Observation |
| --- | ---: |
| Committed file size | 17,146,424,174 bytes (15.97 GiB) |
| Import | 99.31 s |
| Reopen and replay | 23.01 s |
| Checkpoint | 216.36 s |
| Verified export | 199.88 s |
| Restore and verify | 38.25 s |
| Peak process working set | 208.4 MiB |

The Broiler.Data benchmark exposes this workload as `--large-journal-capacity 1022`. Its temporary volume needs approximately 33 GiB free because the source and one candidate can coexist.

### Mail checkpoint workload with the local candidate

The staged Mail build completed one warmup and seven measured trials for each Windows x64 runtime with the 256-body fixture. Each read or unread update appended 265 bytes and all reopen checks passed.

| Runtime | Checkpoint median | Slowest checkpoint | Peak working set |
| --- | ---: | ---: | ---: |
| Managed | 2.49 s | 14.66 s | 103.0 MiB |
| NativeAOT | 6.41 s | 8.25 s | 76.9 MiB |

Both lanes exceeded the 2 s median and 5 s maximum writer-pause targets while checkpointing held the writer lock for the entire operation.

### Off-lock checkpoint qualification

The current candidate is `0.1.0-m2.local.2`. Package SHA-256 values are `5D77C5311C5167640ADE24C8A289D7FB51F6F129E2BF65DA040B1108FA19EF51` for ADO.NET and `290DB619A2E823BD81EC203C678A611402AE93B99F88553CC9E1F471A599C811` for the file store. The repository feed verifier passed for all eight packages using an isolated consumer restore.

The large journal now captures committed offsets under its writer lock, streams and verifies the candidate off-lock, then rechecks the commit sequence before installation. It discards the candidate if a concurrent commit or active transaction could make installation unsafe. The caller can retry during a quiet interval. Disposal retains the database lease until staging cleans up.

One warmup and seven measured 256 MiB trials each started a writer at capture and another at installation. The reported writer pause is the larger of those two measured waits per trial. All payload hashes matched after checkpoint.

| Metric | Median | Slowest |
| --- | ---: | ---: |
| Writer pause | 22.39 ms | 23.45 ms |
| Whole checkpoint | 6.82 s | 7.74 s |

The installed candidate was 268,440,366 bytes in every trial, within the 320 MiB limit. Writer pause met the 2 s median and 5 s maximum targets. The call itself remains synchronous, so the caller schedules it away from UI work.

All 252 Data unit tests and 11 integration tests passed. The staged Windows x64 NativeAOT Mail build restored the new local packages and passed the checkpoint interruption and 256 MiB reopen probes. Those application probes verify correctness with the exact packages. The writer-pause trials use the Data benchmark and instrument the two lock intervals directly.

## Release gates still open

| Gate | Finding |
| --- | --- |
| 16 GiB capacity with bounded memory | The 15.97 GiB storage-engine run passed within the 1 GiB working-set budget. Near-limit Mail profile qualification on the release package remains open. |
| Write admission and full disk | The engine rejected an over-quota write at 15.97 GiB and the staged Mail build applies the profile quota. Production package wiring, sidecar and temporary-space accounting, and actual full-disk recovery remain open. This host lacks the Windows privileges needed to create an isolated volume, and the installed WSL distributions fail to mount their virtual disks. |
| Consistent snapshot export | The source API covers committed-state export and verification. Published-package validation and timings for a complete Mail profile backup and restore remain open. |
| Small flag writes | Fresh split-body caches pass the journal-byte gate. The profile transition must retain or convert embedded-body preview caches when broader adoption is planned. |
| Published desktop candidate | The local candidate passed Windows x64 NativeAOT checkpoint recovery. Remaining gates include human HAIRS review, the other desktop validation lanes, and publication and pinning of the reviewed package. |

## Repeat the capacity probe

Run from the Mail repository root with a fresh artifact directory. Keep other builds idle when collecting reference timings.

```powershell
dotnet build eng/Broiler.Mail.StorageProbe -c Release -m:1 -p:UseSharedCompilation=false -p:NuGetAudit=false
$probeDll = 'eng/Broiler.Mail.StorageProbe/bin/Release/net10.0/Broiler.Mail.StorageProbe.dll'
$capacityRun = New-Item -ItemType Directory -Path "artifacts/migration-m2-$([guid]::NewGuid().ToString('N'))"
$previousCapacityHeapLimit = $env:DOTNET_GCHeapHardLimit
$env:DOTNET_GCHeapHardLimit = '0x40000000'
try {
    foreach ($trial in 0..7) {
        dotnet $probeDll --checkpoint-capacity-mail (Join-Path $capacityRun.FullName "work-$trial") (Join-Path $capacityRun.FullName "capacity-$trial.jsonl")
        if ($LASTEXITCODE -ne 0) { throw "Capacity trial $trial failed" }
    }
}
finally {
    $env:DOTNET_GCHeapHardLimit = $previousCapacityHeapLimit
}
```
