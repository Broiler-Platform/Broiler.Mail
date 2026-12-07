# Broiler.Mail SQLite-free pilot

The Windows x64 pilot uses Broiler.Data by default. It requires the standalone converter for SQLite profiles and v1 backups and preserves those inputs. The compatibility build remains the production default while the published-package and platform gates are open. [Migration roadmap](../../broiler-data-migration-roadmap.md) · [Conversion and rollback](../../convert-sqlite-profile.md)

## Local results

| Lane | Result |
| --- | --- |
| Windows x64 application | Framework-dependent and NativeAOT packages passed `--smoke-test` with the pilot default. Verified profile backup and restore, cleanup, saved search, and receipt recovery ran through Broiler.Data. |
| Windows x64 test assembly | 133 pilot cases passed, covering storage, profile ownership, offline workflows, snapshots, search, and account removal. The normal compatibility regression selection also passed 120 cases. |
| Windows x64 NativeAOT probes | Storage, loopback IMAP/SMTP, and network session fixtures passed. The 10,000-header storage benchmark completed one warmup and seven measured trials including verified backup and restore. |
| Windows ARM64 | The framework-dependent package cross-published from x64 and passed the dependency audit. The NativeAOT cross-publish stopped because the Windows ARM64 linker was unavailable. The matching hosted runner is configured for both variants. |
| Linux x64 | The framework-dependent output cross-published and passed the dependency audit. Three managed Linux adapter tests also passed on the Windows host. The installed WSL distributions reported missing virtual disks. Linux execution and NativeAOT probes are configured in CI. |
| Android | The ARM64 APK and the ARM64/x64 app bundle built and passed the dependency audit. Android composition currently has no durable mail profile cache. |
| SQLite converter | The separate Windows x64 archive built against SQLite-free Mail libraries and imported 50,000 headers from a synthetic SQLite profile. Its own package carries SQLite for read-only import. |

The audit checks restore graphs, published dependency manifests, and library names in directories and archives. It rejected the compatibility graph and fixtures containing an injected SQLite native asset. The normal app, tests, and storage comparison modes remain available in the compatibility build. [Dependency audit](../../../scripts/Confirm-SqliteFreeMail.ps1) · [CI configuration](../../../.github/workflows/ci.yml)

## Published-package gate

On 2026-12-06, the NuGet index listed `0.1.0-preview.1` and `0.1.0-preview.2`. Preview 2 remains the engineering baseline. Its package SHA-256 digests are shown below. [NuGet version index](https://api.nuget.org/v3-flatcontainer/broiler.data.adonet/index.json)

| Package | SHA-256 |
| --- | --- |
| Broiler.Data.AdoNet `0.1.0-preview.2` | `469771966C2E18E6E1FFCB4C04CE38211CFCA82A2629514E054B665251FD81B7` |
| Broiler.Data.File `0.1.0-preview.2` | `D33EF1462915881C957B506967533C726EB6F11F87B4809A07725AC5FA888981` |

The 15.97 GiB engine test and off-lock checkpoint qualification used the unpublished `0.1.0-m2.local.2` candidate. The published baseline is qualified for the near-256 MiB Mail profile integration test. Production cutover still depends on a reviewed published package, full-range Mail profile quota and recovery qualification, and the remaining ARM64 Windows and Linux execution lanes. [Capacity and release qualification](../broiler-data-migration-m2/README.md) · [Profile backup and restore evidence](../broiler-data-migration-m4/README.md)

## Repeat the pilot

```powershell
dotnet test tests/Broiler.Mail.Tests -c Release -p:BroilerMailDataOnly=true
./scripts/Publish-Windows.ps1 -Runtime win-x64 -Variant framework-dependent -DataOnly
./scripts/Publish-Windows.ps1 -Runtime win-x64 -Variant self-contained -DataOnly
./scripts/Confirm-M0Probes.ps1 -Runtime win-x64 -DataOnly
```

The Windows pilot archives use a `-data-only` suffix. The publish workflow uses its existing release package names and keeps the separate converter available for the cutover. [Windows packaging](../../../scripts/Publish-Windows.ps1) · [Release workflow](../../../.github/workflows/publish.yml)
