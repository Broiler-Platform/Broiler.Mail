# Convert a SQLite Mail profile

The separate Broiler.Mail Profile Converter uses .NET 10. Run it offline with Mail closed. It reads a SQLite profile or verified v1 Mail backup and prepares a Broiler.Data profile in a new directory. It preserves the source as a recovery copy. The converter supports SQLite cache schema versions 1 through 6.

```powershell
.\Broiler.Mail.ProfileConverter.exe --profile 'D:\Mail\Current' 'D:\Mail\Converted'
.\Broiler.Mail.ProfileConverter.exe --backup 'D:\Mail\VerifiedBackup' 'D:\Mail\Restored'
```

Choose one command and an unused destination. Open the converted profile with `Broiler.Mail.Windows.exe --data-directory 'D:\Mail\Converted'`. Confirm the accounts, saved messages, and any pending recovery actions before receiving mail or changing server state. Use the same Windows account for access to the existing Credential Manager entries. The converter carries the profile and account IDs and leaves credentials in the operating system.

A live-profile import carries downloaded headers and bodies, flags, attachment state, mailbox checkpoints, drafts, saved originals and exports, and pending actions. An import from a verified backup carries the files included in that backup. Run `--profile` against the closed live profile to retain files that were outside the backup boundary. Derived search data can be rebuilt in Settings → Storage.

An interrupted run can be retried from the same source. The destination appears only after verification. A process killed during import can leave a sibling `.mail-pending-*` staging directory. Identify the directory from that run and remove it after the process has exited if you need to reclaim disk space.

## Return to the SQLite profile

Before using the converted profile, you can reopen the original SQLite profile. Keep only one profile active for the account while moving between them.

Once the converted profile has new activity, close it and create a verified Broiler.Data backup. Preserve the converted profile for access to newer offline mail and drafts. Review pending actions and refresh affected mailboxes against the server before resuming the original SQLite profile. Server-side changes already confirmed in the new profile may be visible on the next receive in the old profile. The converter works in one direction, so the verified Broiler.Data backup is the recovery path for changes stored only in the converted profile.

## Build from source

```powershell
./scripts/Publish-Windows.ps1 -Runtime win-x64 -Variant framework-dependent -ProfileConverter
```

Run the matching Windows ARM64 command on an ARM64 host to build that distribution. The converter and its SQLite dependency are packaged separately from the Mail release archives.
