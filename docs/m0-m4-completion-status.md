# M0–M4 completion audit

Reviewed 2026-11-04. The active roadmap has 14 unfinished parent items. They combine already implemented slices with significant missing features and external acceptance. None is closed merely by building successfully. The current dirty Windows x64 checkout is not a matching-architecture CI revision.

| Gate | Existing evidence / implementation | Work still required |
| --- | --- | --- |
| M0 storage/platform certification | Windows x64 SQLite single-store, migration/recovery and NativeAOT probes; ARM64/Linux CI jobs configured | Execute the exact delivered revision on matching ARM64/Linux runners and retain evidence; investigate failures rather than infer support from x64 |
| M1 complete profile root | Versioned profile/configuration, account-scoped cache/drafts, derived index, manual durable offline checkpoints; imports now included in verified backups | Authoritative server sync state and complete target acceptance |
| M1 complete mailbox identity/state | Full account/mailbox/epoch/UID keys, flags/dates, local folder navigation, validated manual acquisition | Durable folder identity/rename mapping and authoritative synchronization checkpoints |
| M1 complete download/retention policies | Headers-only/on-demand, quotas, keep-until-cleared retention, bounded manual selected-folder batches | Complete-folder acquisition/reconciliation and non-inline attachment retention/streaming |
| M2 full host lifecycle refactor | Neutral inline/viewport/input/resource contracts and a native Windows adapter; legacy measurement adapter retained | Complete remaining legacy host lifecycle responsibilities and broader native adapter acceptance |
| M2 all resource-path acceptance | No scripting dependency; policy reduction, deny-all renderer transport, bounded CID, explicit image broker/reset and allowed links | Production network/TLS acceptance and adversarial all-resource-path acceptance against the delivered adapter |
| M2 renderer containment | Managed failure fallback and an explicit uncontained-build label | Restricted child process, bounded/versioned IPC/pixels, OS-enforced file/network/process/memory restrictions, deadlines, crash/hang termination and compromise probes |
| M2 full reader acceptance | Generation/disposal guards, theme/zoom/viewport/link/keyboard tests and selectable text alternative | Direct HTML selection/copy, wider resize/DPI/assistive-technology/native failure and switching acceptance |
| M3 full account isolation/orchestration | Stable account IDs, separate IMAP/SMTP credentials, account-scoped cache/drafts/navigation and cancellation guards | Independent background jobs/errors/fair scheduling and OAuth credential lifecycle if introduced |
| M3 full removal lifecycle | Separate disable, backed-up account removal, keep/forget-password choices, account/orphan mail cleanup and pending-change/override readiness guards | Broader removal recovery acceptance, orphan configuration/credential/import management and expanded provider/target recovery coverage |
| M4 provider/fault/target recovery | Durable mutation intents/confirmed receipts, uncertain-state review, local repair, loopback TLS fixtures and live IONOS read/authentication + one authorized self-message | Dedicated provider accounts/controlled fault environments, real power-loss/crash matrix and other-target evidence |
| M4 attachments | Bounded original retrieval, strict attachment inventory/filename decoding and exact atomic extraction | Stream larger MIME/attachments, compose/send attachments, durable draft attachment references, progress/cancel/quotas and restart/SMTP fidelity checks |
| M4 full-content indexed search | Rebuildable FTS5 saved-preview index with scope/filters/keyset paging and coverage labels | Index complete retained bodies rather than truncated previews; larger content ingestion and accessibility acceptance |
| M4 complete original-file workflows | Exact source export, verified receipts/library, source inspection; local .eml byte opening/import with backup retention now implemented | Decoded standalone opening, import management/export, larger originals and printing/export after renderer acceptance |

External acceptance requires suitable runners/devices and controlled provider/fault environments. The configured CI workflows can validate a committed/published revision, but remote results for a different revision do not certify this working tree. Renderer containment, streaming attachments, authoritative synchronization and unified views require implementation as well as tests; they are not merely missing checkmarks.

This audit accompanies actual implementation of [local-original opening/import](m4-local-originals.md), with regression and published smoke evidence. It does not replace the active roadmap or defer unfinished work by declaring it complete.

Live provider follow-up: [IONOS acceptance evidence](m4-provider-acceptance.md) now covers configured-account read-only operations and one separately authorized self-message. It does not close the broader provider/fault/target gate.

Completed since this audit began: the optional [unified saved-inbox navigation](m3-unified-saved-inbox.md) now aggregates configured accounts locally, attributes rows and saved-text previews, isolates failed account pages, and preserves the active account/pinned draft. Live unified synchronization/actions and cross-account search remain future work.

Removal follow-up: [readiness guards](m3-account-removal-guards.md) now protect unresolved mutation owners and recheck configuration/drafts around backup and final removal, including persisted sender overrides. The broader removal/orphan-management gate remains open.
