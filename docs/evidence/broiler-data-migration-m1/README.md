# Broiler.Data migration milestone 1 benchmark evidence

The comparison uses Windows x64 build 26300, an AMD Ryzen 7 5800X, and .NET SDK 10.0.404. The Release probe restored `Microsoft.Data.Sqlite` 11.0.0 and `Broiler.Data.AdoNet` 0.1.0-preview.2 through Mail’s central package pins. The NuGet SHA-512 recorded for the Broiler.Data package is `4GoWoquDOBBySwjt4GLwwTULaxAAGAkfH/ckoxK9CgHXNeRYzxH6lDa51LQVKh9+Xoqs+BD8JL+klK7XgRWFxg==`. The two providers ran sequentially in separate processes with a 512 MiB managed heap limit. [Cutover targets](../../decisions/0011-broiler-data-cutover-targets.md)

## What the probes measure

- The header cohort uses two accounts, distinct sender data, and the same folder names, UIDs, and epochs in both accounts. It imports 500-row batches and verifies scope and content on each 20-row page. One warmup precedes seven measured trials for each backend and size. Reopen is an in-process store reopen and page read.
- On the SQLite branch, the cohort also verifies a literal search, rebuilds the optional index, searches a retained phrase beyond the display preview, creates a verified profile backup, and restores and reads the saved body. The restored profile ID is checked. These are small synthetic backup timings. The current Broiler.Data adapter has no equivalent search or profile backup service.
- The matched payload cohort runs once per shape, with up to 24 MiB logical input. It includes a fixture with four 1 MiB decoded HTML bodies, verifies payloads after reopen, and observes read-flag latency and disk growth. The common decoded-cache body limit excludes the 5 MiB HTML case from both providers.

## Findings

### Matched header workloads

All seven measured trials passed in each cohort. Times are medians in milliseconds. Peak is the highest process working set observed in the cohort.

| Headers | Backend | Import | Inbox page | Folder switch | Account switch | Reopen and page | Peak MiB |
| ---: | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 10,000 | SQLite | 568.86 | 1.69 | 1.39 | 1.36 | 1.60 | 78.4 |
| 10,000 | Broiler.Data journal | 356.24 | 1.34 | 1.26 | 1.19 | 17.84 | 78.9 |
| 100,000 | SQLite | 5,309.67 | 1.54 | 1.27 | 1.33 | 1.49 | 77.5 |
| 100,000 | Broiler.Data journal | 4,293.29 | 19.31 | 21.57 | 24.53 | 120.53 | 180.6 |

At 100,000 headers the journal imported faster, with a higher memory peak and slower page reads and reopen. Its slowest observed import was 4.84 s, its slowest page or switch was 36.55 ms, and its slowest in-process reopen and page was 154.01 ms. The SQLite working-set samples include the additional profile operations.

### SQLite profile operations

Times are medians in milliseconds across seven trials per size. The backup and restore checks include manifest validation and checksum verification.

| Operation | 10,000 headers | 100,000 headers |
| --- | ---: | ---: |
| Literal header search | 7.20 | 34.99 |
| Index rebuild | 433.00 | 3,274.78 |
| Indexed retained phrase search | 133.30 | 1,627.86 |
| Verified backup | 64.94 | 232.21 |
| Verified restore | 29.12 | 131.45 |

### Payload updates and maintenance

The 1 MiB decoded-body read-flag update took 20.34 ms on SQLite and 4.74 ms on Broiler.Data in the single payload trial. The latter appended 1,049,133 bytes to its journal, above the 64 KiB cutover budget. A separate body record or an equivalent small-update mechanism needs to pass this gate.

The installed journal package checkpointed the 10,000-header store in 23.57 ms and the four-body fixture in 17.84 ms in one run each. For the body fixture, the store shrank from 9,446,808 to 3,148,489 bytes. Both fixtures passed digest and reopen checks after child termination at the candidate-flushed and installed boundaries. The crash child came from the sibling Broiler.Data Release build.

Cold application startup, a verified 256 MiB backup and restore, and writer pause during a 256 MiB checkpoint require later qualification. These probes ran as managed builds.

## Repeat the comparison

Run from the Mail repository root with a fresh artifact directory. Keep providers sequential on the same host and retain the per-operation JSONL. The measured run applied a 100-second timeout to each process. Use a runner with the same timeout when comparing incomplete cohorts.

```powershell
dotnet build eng/Broiler.Mail.StorageProbe -c Release -m:1 -p:UseSharedCompilation=false -p:NuGetAudit=false
$probeDll = 'eng/Broiler.Mail.StorageProbe/bin/Release/net10.0/Broiler.Mail.StorageProbe.dll'
$migrationEvidence = New-Item -ItemType Directory -Path "artifacts/migration-m1-$([guid]::NewGuid().ToString('N'))"
$previousMigrationHeapLimit = $env:DOTNET_GCHeapHardLimit
$env:DOTNET_GCHeapHardLimit = '0x20000000'
try {
    foreach ($rowCount in @(10000, 100000)) {
        foreach ($provider in @('sqlite', 'journal')) {
            $name = "headers-$provider-$rowCount"
            dotnet $probeDll --migration-mail-benchmark $provider $rowCount (Join-Path $migrationEvidence.FullName $name) (Join-Path $migrationEvidence.FullName "$name.jsonl")
            if ($LASTEXITCODE -ne 0) { throw "$name failed" }
        }
    }
    foreach ($provider in @('sqlite', 'journal')) {
        $name = "payload-$provider-24"
        dotnet $probeDll --payload-mail $provider (Join-Path $migrationEvidence.FullName $name) (Join-Path $migrationEvidence.FullName "$name.jsonl") 24
        if ($LASTEXITCODE -ne 0) { throw "$name failed" }
    }
}
finally {
    $env:DOTNET_GCHeapHardLimit = $previousMigrationHeapLimit
}
```

With the sibling Broiler.Data Release crash child built, run the checkpoint cohort in the same artifact directory.

```powershell
$checkpointChild = '../Broiler.Data/tests/Broiler.Data.CrashTest/bin/Release/net10.0/Broiler.Data.CrashTest.dll'
dotnet $probeDll --checkpoint-mail (Join-Path $migrationEvidence.FullName 'checkpoint') (Join-Path $migrationEvidence.FullName 'checkpoint.jsonl') 10000 $checkpointChild
```
