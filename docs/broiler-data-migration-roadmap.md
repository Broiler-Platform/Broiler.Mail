# Broiler.Data and Broiler.Mail migration roadmap

Replace SQLite in the Broiler.Mail application, tests, and engineering tools with a supported Broiler.Data release. Preserve offline mail behavior, account isolation, and verified profile recovery through the cutover. The milestones are ordered by dependency and carry no release dates.

## Current state

- Broiler.Mail pins `Broiler.Data.AdoNet` at `0.1.0-preview.2`. Windows opens converted and explicitly selected fresh profiles with Broiler.Data and supports their backup, restore, and cleanup workflows. SQLite remains the default for fresh profiles and continues to open existing SQLite profiles. [Package pins](../Directory.Packages.props) · [Windows composition](../src/Broiler.Mail.Windows/CompositionRoot.cs) · [Profile conversion](convert-sqlite-profile.md)
- A SQLite-free pilot build makes Broiler.Data the default for that build. It routes existing SQLite profiles and v1 backups to the separately packaged converter. Windows x64 pilot smoke and artifact checks passed. [Pilot validation and remaining gates](evidence/broiler-data-migration-m5/README.md)
- The standalone storage probe uses the Broiler.Data journal. Managed checks passed for 20,000-row paging, rollback, process interruption, and an 8 MiB payload round trip. The Windows x64 NativeAOT probe passed the Mail search benchmark and payload checks. SQLite remains available for comparison. [Standalone probe](../eng/Broiler.Mail.StorageProbe/Program.cs) · [Milestone 3 evidence](evidence/broiler-data-migration-m3/README.md)
- Broiler.Data has an opt-in journal and explicit checkpointing. P0–P2 results document improvements in transactional queries, journal growth, and payload allocations. Repeat representative workloads on the exact NuGet package Mail will ship. See `docs/SCALABILITY_OPTIMIZATION_SUMMARY.md` and `docs/CHECKPOINT_MAINTENANCE.md` in Broiler.Data.

## Delivery order

| Milestone | Repository | Completion gate |
| --- | --- | --- |
| 1. Set compatibility and performance targets | Both | Complete. [Decision and budgets](decisions/0011-broiler-data-cutover-targets.md) · [Baseline evidence](evidence/broiler-data-migration-m1/README.md) |
| 2. Qualify Broiler.Data storage | Broiler.Data | Local capacity and writer-pause targets met. Release review and desktop qualification remain open. [Evidence](evidence/broiler-data-migration-m2/README.md) |
| 3. Complete cache and workflow parity | Broiler.Mail | Complete at the cache workflow boundary. Both backends pass the shared contract suite. [Evidence](evidence/broiler-data-migration-m3/README.md) |
| 4. Port profile storage and transition | Broiler.Mail | Implemented and verified on Windows x64, including a near-256 MiB recovery run and interrupted import retry. [Evidence](evidence/broiler-data-migration-m4/README.md) |
| 5. Switch the default and remove SQLite | Both | SQLite-free pilot verified on Windows x64. The production default and removal of the legacy provider are pending the qualified published package and remaining platform checks. [Evidence](evidence/broiler-data-migration-m5/README.md) |

### 1. Set compatibility and performance targets

Import existing SQLite profiles and verified backups through a standalone converter. Preserve Mail’s current quota range and require Broiler.Data to qualify at that capacity before the default changes. Use `Broiler.Data.AdoNet` `0.1.0-preview.2` as the development and measurement baseline. The cutover package must satisfy the recorded gates. [Decision and budgets](decisions/0011-broiler-data-cutover-targets.md) · [Baseline evidence](evidence/broiler-data-migration-m1/README.md)

Milestones 2 and 3 can advance in parallel using the baseline contracts. Design the profile transition alongside them. The default switch depends on completing milestones 2–4.

### 2. Qualify Broiler.Data storage

- Select journal settings explicitly for new Mail stores. Provide consistent snapshot export and validation under the store’s writer boundary so Mail can back up committed state. Verify reopen across supported snapshot and journal versions, including interrupted upgrades, corrupt data, and newer-format refusal.
- Verify atomic scoped upserts, efficient exact-key lookup, ordered scans, and bounded deletes. Measure transactional behavior as batches grow. Use existing table or ADO.NET APIs and add upstream primitives where a demonstrated Mail workload requires them.
- Enforce the selected write and disk budgets before publication. Schedule checkpoints between transactions with bounded temporary space. Exercise full disk, partial append, interrupted replacement, competing opens, and failed reopen. Confirm committed rows survive rejected writes and maintenance failures.
- Measure retained-body imports, updates, and reopen. If flag writes still rewrite large bodies and exceed budget, evaluate storing body payloads separately from flags in the same transactional database. Review on-disk format and crash recovery changes through Broiler.Data’s HAIRS process and publish the exact package used by Mail.

**Exit criteria:** Data unit and integration suites, failure-injection tests, and published-package workload checks pass on the desktop validation targets. Record the supported capacity and limits with the package version.

### 3. Complete Broiler.Mail cache and workflow parity

- **Identity and offline state.** Preserve account ID, mailbox ID, UIDVALIDITY, and UID on every record and lookup. Port move reconciliation, attachment state including unknown values, mailbox snapshot publication and validation, and account/orphan cleanup. Verify that partial batches leave prior messages available, old epochs stay isolated, and commit precedes offline availability. [Mailbox snapshots](m1-mailbox-header-snapshots.md) · [Account cleanup](m3-account-downloaded-mail-cleanup.md)
- **Mutation and recovery.** Keep MOVE, delete, read, and star updates idempotent on retry. Carry durable intents and confirmed receipts through the storage change. Repair confirmed outcomes locally and preserve uncertain outcomes for review. Cover failures before and after each local commit and receipt update. [Mutation intents](m4-mutation-intents.md) · [Flag recovery](m4-flag-recovery.md)
- **Literal and indexed search.** Preserve current-folder and account scopes, deterministic pagination, sender/date/state filters, phrase matching, and preview versus retained-body coverage. Use a rebuildable index over saved content with source revision checks. Keep literal search available when the index is disabled, stale, or corrupt. Verify that a cancelled rebuild preserves the prior usable index and that mutations cannot publish stale results as current. [Account search](m4-account-search.md) · [Retained-body search](m4-retained-body-search.md)
- **Contract tests.** Run one behavioral suite against both backends during the transition. Port direct SQLite fault fixtures to equivalent Broiler.Data format and service-level tests. Assert public behavior for paging, rollback, data isolation, stale indexes, and recovery.

**Exit criteria:** The shared suite passes for both backends. Broiler.Data completes the offline, move/delete, attachment, recovery, snapshot, cleanup, and search cache workflows. Cleanup checks verify account isolation, orphan discovery, and derived index maintenance. Milestone 4 qualifies the protected cleanup and backup flows through Broiler.Data profile storage. [Verification](evidence/broiler-data-migration-m3/README.md)

### 4. Port profile storage and transition

- Move `ProfileStorageService` off concrete SQLite connections. Route cache creation, path resolution, disposal, storage inspection, quota changes, backup, restore, and cleanup through the profile-owned Broiler.Data store. Coordinate the profile lease and recovery sidecars with cache mutations. [Profile storage service](../src/Broiler.Mail.Infrastructure/Persistence/ProfileStorageService.cs) · [Persistence and recovery](m1-persistence.md)
- Version the backup manifest for Broiler.Data. Capture committed cache state and the associated profile and recovery files under the existing locks. Validate hashes, store format, schema, and sidecar consistency before publishing a backup or restored profile. Rebuild derived search data from the restored cache.
- Ship a separate one-time converter with read-only access to the old cache or verified backup. Stage the new store under the profile lease. Carry message keys, payloads, flags, checkpoints, and recovery files. Verify counts, representative hashes, and reads before activation. Preserve the old store and make interrupted imports safe to retry from the same source. Package the SQLite importer separately for the milestone 5 cutover.
- Define rollback before pilot use. Before activation the old profile stays available. After activation, any writes to the new store need an explicit preservation or reconciliation plan before returning to the earlier application.

**Exit criteria:** Fresh profile, upgrade, backup and restore, repeated startup, and interruption cases pass on the chosen path. Test a profile close to the supported quota and a backup with pending recovery records. Backup and restore work offline.

The converter publishes a verified profile into an unused directory, preserving the original profile as the rollback point. A pinned-package run restored 254 saved bodies from a cache at 99.3% of its configured 256 MiB quota. Full-range provider qualification remains a cutover dependency. [Conversion and rollback](convert-sqlite-profile.md) · [Milestone 4 evidence](evidence/broiler-data-migration-m4/README.md)

### 5. Switch the default and remove SQLite

- Pilot Broiler.Data through normal Windows composition and profile settings. Publish and run Windows x64 and ARM64 NativeAOT smoke checks and validate the managed variants. Run Linux and Android dependency and packaging checks, plus on-device or host storage scenarios wherever durable profiles are wired up. [CI workflow](../.github/workflows/ci.yml) · [Publish workflow](../.github/workflows/publish.yml)
- After the pilot passes, remove `SqliteMailCache`, the SQLite selector, direct test and smoke-check references, and the Mail central package pin. Replace SQLite modes in the Mail storage probe and update Broiler.Data benchmark runners that invoke those modes. Move any supported legacy converter into its own distribution before removing the Mail dependency.
- Keep Broiler.Data’s SQLite comparison tooling isolated from shipped libraries and the Mail build graph. If repository-wide SQLite removal is required there too, retire or relocate the managed and native benchmark baselines after archiving reproducible measurements.
- Update the storage decision and current documentation. Retain dated SQLite evidence as historical records. Inspect direct and transitive restore graphs and publish artifacts for `Microsoft.Data.Sqlite`, `SQLitePCLRaw`, and `e_sqlite3`. Re-run focused suites and package smoke checks after deleting the legacy implementation.

**Exit criteria:** A clean restore and publish produce SQLite-free Mail application, test, and probe artifacts. A fresh profile and a profile following the selected upgrade or restore path pass the offline acceptance flows using only Broiler.Data.

The pilot configuration is available as `BroilerMailDataOnly=true`. The current NuGet release still lacks the qualified large-journal and provider admission APIs. Keep legacy comparison modes and compatibility regression fixtures available until the published-package and desktop gates pass. [Pilot commands and evidence](evidence/broiler-data-migration-m5/README.md)
