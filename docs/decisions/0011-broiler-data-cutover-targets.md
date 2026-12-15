# Decision 0011 Broiler.Data cutover targets

The later cutover removed the standalone converter with the SQLite backend. [Current storage](../broiler-data-migration-roadmap.md)

Date 2026-12-06. These targets govern the storage migration and define the evidence required before Broiler.Data becomes the default.

## Existing profiles and backups

Support a one-time import of existing SQLite profiles and verified v1 profile backups. The converter ships separately from Mail and reads the SQLite source without mutating it. Validate the same SQLite cache schema versions 1–6 accepted for snapshot restore. An unverifiable source stays intact and produces an actionable error. New profiles use Broiler.Data after cutover. [Backup format](../../src/Broiler.Mail.Infrastructure/Persistence/ProfileStorageService.cs)

Import saved message keys, headers, decoded bodies and inline images, body and attachment state, flags, mailbox heads, and published checkpoints where present. Keep the profile ID, account IDs, credential bindings, drafts, saved originals, offline folder selections, and pending intents and receipts. Rebuild the derived search index from saved content. Validate the staged destination and activate it last under the profile lease. Preserve the source for recovery and verify interrupted imports can retry safely. Returning to the old application after activation requires a plan for writes made since the switch. [Durable profile and identity contract](0007-durable-profile-and-cache.md)

## Capacity and disk use

Keep the 256 KiB–16 GiB configured cache quota range and the 256 MiB default. Require Broiler.Data to support the full range before existing profiles switch. Pursue a versioned, bounded-memory storage format with streaming checkpoint, snapshot, and restore. Raising the journal length constant alone would leave the snapshot array and memory limits in place. If Broiler.Data proposes partitioning instead, require the same crash-safe commit and verified backup guarantees for operations spanning partitions. [Profile quota validation](../../src/Broiler.Mail.Infrastructure/Persistence/MailProfile.cs)

At commit admission, account for the active cache and journal against the configured quota. Track derived index storage and temporary checkpoint, index rebuild, import, and backup space separately, with explicit per-operation headroom. Verify that insufficient headroom produces a recoverable failure that preserves the last committed state. Qualify restore and maintenance on both sides of 4 GiB and near 16 GiB. Continue accepting old quota settings and preserve existing profiles while this gate is open.

## Package target

Use the pinned `Broiler.Data.AdoNet` `0.1.0-preview.2` and journal mode as the engineering baseline. The cutover target is the first published Broiler.Data package that qualifies the capacity, snapshot, recovery, and performance requirements below. Record its exact version and package hash and pin it centrally before the pilot. Repeat qualification against the restored package on the target build and platform lanes. [Current package pins](../../Directory.Packages.props)

The SQLite-free engineering pilot uses the baseline package. Production cutover still requires qualifying the published package at the full supported capacity. [Pilot results and package digests](../evidence/broiler-data-migration-m5/README.md)

## Performance and resource budgets

These are engineering acceptance targets for a Windows x64 Release reference run on local SSD storage. Use a fresh process per cohort, one warmup, and seven measured trials for time-based comparisons. All trials must finish and pass their data assertions. Use the maximum of the seven trials for the bounds in the peak column. Apply the same fixtures and verify current-epoch account isolation, content, and result counts on both backends.

| Workload | Median time | Peak or additional bound |
| --- | --- | --- |
| Import 10,000 headers in 500-row batches | ≤ 2 s | ≤ 4 s per trial |
| Import 100,000 headers in 500-row batches | ≤ 12 s | ≤ 20 s per trial |
| First 20-row page, folder switch, or account switch | ≤ 75 ms | ≤ 150 ms per operation |
| Startup to first verified offline page at 100,000 headers | ≤ 500 ms | ≤ 1 s per trial |
| Literal header search at 100,000 headers | ≤ 250 ms | ≤ 500 ms per query |
| Indexed retained phrase search at 100,000 headers | ≤ 2 s | ≤ 3 s per query |
| Rebuild the derived index for the 100,000-header fixture | ≤ 30 s | ≤ 60 s per trial |
| Verified backup or restore for a 256 MiB committed cache | ≤ 10 s | ≤ 20 s per operation |
| Checkpoint a 256 MiB committed cache after representative mutations | ≤ 2 s writer pause | ≤ 5 s writer pause and ≤ 320 MiB temporary candidate |
| Update a flag on a message with a 1 MiB decoded body | ≤ 50 ms | ≤ 100 ms and ≤ 64 KiB additional journal bytes per update |
| Import and reopen a 100,000-header profile | — | ≤ 512 MiB process peak working set and ≤ 128 MiB cache artifact footprint after maintenance |

Use two accounts with overlapping folder names, UIDs, and epochs for header and paging workloads. Use a retained phrase beyond the stored preview for search. For the 256 MiB and near-limit cases, use deterministic bodies and verify restored content hashes. Observe first page and peak memory during reopen of the near-limit fixture as well. Limit peak process working set to 1 GiB for this case and record checkpoint, backup, and restore duration separately. Byte limits apply to logical file lengths, including sidecars and temporary files where stated.

Measure the published desktop builds before enabling the default. Measure checkpoint support and crash safety separately from application search and backup parity. [Milestone 1 benchmark evidence](../evidence/broiler-data-migration-m1/README.md)
