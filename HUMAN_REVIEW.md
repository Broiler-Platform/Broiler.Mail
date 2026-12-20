# Human Review: Broiler.Mail

GENERATED - DO NOT EDIT MANUALLY. Regenerate with
`dotnet tool run hairs -- assurance generate --root .`, which rewrites this file,
`CODE-ASSURANCE.md`, `hairs.manifest.json` and every generated source header from the
product tree.

> **Status: PENDING.** Human-reviewed: 0 of 3608 relevant units. `dotnet tool run hairs -- assurance check --root . --release`
> fails while any relevant unit is without a decision bound to its current fingerprint.

## 1. How To Use This File

Read it; do not edit it. A decision about a code unit is the `// Hairs-Human:` line on that
unit's declaration, and every table below is read out of those lines. There is nothing here
to fill in and nothing here to leave blank.

## 2. How A Review Is Recorded

In one place: the `// Hairs-Human:` line of the assurance annotation that sits on the
declaration being read. Nothing in this file is edited by hand, no second document carries a
per-item checklist, and no list of permitted aliases exists to be added to.

```csharp
// Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=2; Fingerprint=4A3BFD
// Hairs-Falsified-If: a negative value reaches the running total
// Hairs-Human:        PENDING
```

The last line has four shapes. A human writes three of them; the generator writes the fourth
and may never invent an alias, which the check asserts in both directions.

| Line | Meaning |
|---|---|
| `PENDING` | Nobody has recorded a decision for this unit. The generator leaves it exactly as it stands. |
| `<alias>` | A human states their own alias and leaves the machine field to the generator, which fills it with the declaration's fingerprint at the next run. |
| `<alias>; Fingerprint=<six hex>` | A decision bound to one exact version of one declaration. |
| `STALE; Previous=<alias>@<fingerprint>` | Written by the generator when the code moved after a decision. Only a human clears it, by stating their alias again. |

A human may state their own `IP=`, `Security=`, `Resources=`, `CS=` and `CL=` assessment beside their alias,
which is how a reader disagrees with the machine assessment on the line above: an assessment is
a comment and moves no fingerprint, so there is nowhere else to say it.

**No branch, commit or tag is recorded in this file.** Each decision names the fingerprint of
the declaration it was made against, and the state machine compares that value with the
declaration as it now stands. A commit says a tree moved; a fingerprint says whether this unit
did, which is the narrower and the more useful of the two.

## 3. Summary

| Metric | Value |
|---|---:|
| Files scanned | 298 |
| Code units | 5516 |
| Relevant | 3608 |
| Exempt | 1908 |
| Assessed | 364 of 3608 (10%) |
| Human reviewed | 0 of 3608 (0%) |
| Unverified | 3608 |
| Aliases naming a decision | 0 |

## 4. Review States

One row per state of the machine that reads the two lines. The states are computed from the
annotations and the current fingerprints; nothing stores them.

| State | Units |
|---|---:|
| NEW | 3244 |
| AI_ASSESSED | 0 |
| HUMAN_PENDING | 364 |
| HUMAN_APPROVED_PENDING_FINGERPRINT | 0 |
| VERIFIED | 0 |
| STALE | 0 |
| EXEMPT | 1908 |

## 5. Aliases In The Tree

No alias appears on a human line anywhere in the product tree. Nobody has recorded a
decision about any unit of this component.

## 6. Coverage By File

One row per covered file, carrying that file's generated header. `Unverified` counts the
relevant units in a state that blocks a release.

| File | Units | Relevant | Exempt | Unverified | IP risk | Security risk | Criteria |
|---|---:|---:|---:|---:|---|---|---:|
| `src/Broiler.Mail.Application/MailApplication.cs` | 27 | 9 | 18 | 9 | Low | High | 3/2 |
| `src/Broiler.Mail.Application/Persistence/CoordinatedAccountCollectionStore.cs` | 14 | 13 | 1 | 13 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Persistence/DraftJournal.cs` | 17 | 9 | 8 | 9 | Low | High | 7/7 |
| `src/Broiler.Mail.Application/Persistence/MemoryDraftStore.cs` | 11 | 7 | 4 | 7 | Low | High | 3/3 |
| `src/Broiler.Mail.Application/Preview/EmlFileName.cs` | 8 | 8 | 0 | 8 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Preview/IInlineHtmlPreviewHost.cs` | 22 | 18 | 4 | 18 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Preview/IMessagePreview.cs` | 2 | 2 | 0 | 2 | Low | High | 2/2 |
| `src/Broiler.Mail.Application/Preview/IReaderViewport.cs` | 3 | 2 | 1 | 2 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Preview/MessageAttachmentActions.cs` | 29 | 15 | 14 | 15 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Preview/MessageAttachmentStrip.cs` | 79 | 50 | 29 | 50 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Preview/MessageSourceExportActions.cs` | 58 | 31 | 27 | 31 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Preview/MessageSourceInspection.cs` | 33 | 20 | 13 | 20 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Preview/MessageTextFindBar.cs` | 31 | 16 | 15 | 16 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Preview/MessageTextFinder.cs` | 6 | 6 | 0 | 6 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Preview/OriginalSourceText.cs` | 4 | 4 | 0 | 4 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Preview/PlainTextMessagePreview.cs` | 2 | 2 | 0 | 2 | Low | Medium | 2/0 |
| `src/Broiler.Mail.Application/Preview/ReaderBodyText.cs` | 8 | 8 | 0 | 8 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Preview/RemoteImageActions.cs` | 34 | 16 | 18 | 16 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Preview/SavedSourceExportPicker.cs` | 28 | 15 | 13 | 15 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Preview/ScrollableMessageText.cs` | 36 | 24 | 12 | 24 | Low | Medium | 3/0 |
| `src/Broiler.Mail.Application/ViewModels/AccountProfileViewModel.cs` | 104 | 46 | 58 | 46 | Low | High | 14/9 |
| `src/Broiler.Mail.Application/ViewModels/AccountReceiveQueueViewModel.cs` | 57 | 32 | 25 | 32 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/ViewModels/AccountSelectionViewModel.LocalMail.cs` | 17 | 12 | 5 | 12 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/ViewModels/AccountSelectionViewModel.OrphanMail.cs` | 19 | 13 | 6 | 13 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/ViewModels/AccountSelectionViewModel.cs` | 41 | 27 | 14 | 27 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/ViewModels/AttachmentReminder.cs` | 3 | 3 | 0 | 3 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/ViewModels/ComposerViewModel.Attachments.cs` | 35 | 31 | 4 | 31 | Low | Medium | 1/0 |
| `src/Broiler.Mail.Application/ViewModels/ComposerViewModel.Library.cs` | 25 | 20 | 5 | 20 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/ViewModels/ComposerViewModel.Outbox.cs` | 28 | 21 | 7 | 21 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/ViewModels/ComposerViewModel.Recipients.cs` | 3 | 2 | 1 | 2 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/ViewModels/ComposerViewModel.Sender.cs` | 14 | 13 | 1 | 13 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/ViewModels/ComposerViewModel.Subject.cs` | 11 | 8 | 3 | 8 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/ViewModels/ComposerViewModel.cs` | 88 | 52 | 36 | 52 | Low | High | 27/7 |
| `src/Broiler.Mail.Application/ViewModels/CompositionCommands.cs` | 23 | 13 | 10 | 13 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/ViewModels/InboxViewModel.Batch.cs` | 19 | 8 | 11 | 8 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/ViewModels/InboxViewModel.Folders.cs` | 14 | 7 | 7 | 7 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/ViewModels/InboxViewModel.MailboxSnapshot.cs` | 14 | 9 | 5 | 9 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/ViewModels/InboxViewModel.Navigation.cs` | 30 | 24 | 6 | 24 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/ViewModels/InboxViewModel.OfflineFolders.cs` | 31 | 21 | 10 | 21 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/ViewModels/InboxViewModel.OfflineHeaders.cs` | 32 | 25 | 7 | 25 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/ViewModels/InboxViewModel.OfflineSync.cs` | 8 | 5 | 3 | 5 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/ViewModels/InboxViewModel.cs` | 232 | 160 | 72 | 160 | Low | Medium | 15/0 |
| `src/Broiler.Mail.Application/ViewModels/MailNavigationTreeDataSource.cs` | 27 | 17 | 10 | 17 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/ViewModels/MailShellViewModel.cs` | 21 | 12 | 9 | 12 | Low | Low | 2/0 |
| `src/Broiler.Mail.Application/ViewModels/ProfileStorageViewModel.Maintenance.cs` | 17 | 12 | 5 | 12 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/ViewModels/ProfileStorageViewModel.cs` | 76 | 50 | 26 | 50 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/ViewModels/RecipientBookViewModel.cs` | 23 | 11 | 12 | 11 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/ViewModels/SaveViewModel.cs` | 22 | 12 | 10 | 12 | Low | Medium | 4/0 |
| `src/Broiler.Mail.Application/ViewModels/SettingsViewModel.cs` | 21 | 8 | 13 | 8 | Low | Medium | 2/0 |
| `src/Broiler.Mail.Application/ViewModels/UnifiedSavedInbox.cs` | 8 | 8 | 0 | 8 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Views/AccountProfileView.cs` | 12 | 8 | 4 | 8 | Low | High | 2/2 |
| `src/Broiler.Mail.Application/Views/AccountReceiveQueueView.cs` | 2 | 2 | 0 | 2 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Views/AccountSelectionView.cs` | 3 | 2 | 1 | 2 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Views/AdaptiveInboxLayout.cs` | 23 | 16 | 7 | 16 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Views/AppearanceController.cs` | 13 | 5 | 8 | 5 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Views/AppearancePolicy.cs` | 2 | 2 | 0 | 2 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Views/AttachmentGlyph.cs` | 4 | 4 | 0 | 4 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Views/BoundedScrollArea.cs` | 18 | 7 | 11 | 7 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Views/ComposerAttachments.cs` | 43 | 23 | 20 | 23 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Views/ComposerView.cs` | 20 | 7 | 13 | 7 | Low | High | 2/2 |
| `src/Broiler.Mail.Application/Views/ConfigurationForm.cs` | 9 | 9 | 0 | 9 | Low | Low | 2/0 |
| `src/Broiler.Mail.Application/Views/Divider.cs` | 4 | 3 | 1 | 3 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Views/FillLastStack.cs` | 7 | 4 | 3 | 4 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Views/FirstTakesRestStack.cs` | 9 | 5 | 4 | 5 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Views/FocusNavigation.cs` | 5 | 5 | 0 | 5 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Views/FocusRingFrame.cs` | 11 | 8 | 3 | 8 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Views/FormRow.cs` | 10 | 4 | 6 | 4 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Views/ICompactTouchMailHost.cs` | 3 | 2 | 1 | 2 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Views/InboxBatchSummary.cs` | 25 | 9 | 16 | 9 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Views/InboxHeading.cs` | 20 | 13 | 7 | 13 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Views/InboxView.cs` | 48 | 24 | 24 | 24 | Low | Medium | 3/0 |
| `src/Broiler.Mail.Application/Views/Inset.cs` | 7 | 4 | 3 | 4 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Views/LocalOriginalsView.cs` | 88 | 58 | 30 | 58 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Views/MailAbout.cs` | 5 | 5 | 0 | 5 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Views/MailByteSize.cs` | 4 | 4 | 0 | 4 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Views/MailContextMenu.cs` | 11 | 7 | 4 | 7 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Views/MailFileDialogs.cs` | 69 | 55 | 14 | 55 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Views/MailFolderDialog.cs` | 46 | 27 | 19 | 27 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Views/MailIcons.cs` | 19 | 19 | 0 | 19 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Views/MailKeyboardNavigation.cs` | 13 | 13 | 0 | 13 | Low | Medium | 5/0 |
| `src/Broiler.Mail.Application/Views/MailMenuButton.cs` | 25 | 20 | 5 | 20 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Views/MailMessageItemPresenter.cs` | 40 | 32 | 8 | 32 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Views/MailNavigationRail.cs` | 17 | 9 | 8 | 9 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Views/MailRecordWorkspace.cs` | 11 | 7 | 4 | 7 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Views/MailShellView.cs` | 118 | 63 | 55 | 63 | Low | Medium | 4/0 |
| `src/Broiler.Mail.Application/Views/MailShortcuts.cs` | 42 | 7 | 35 | 7 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Views/MailWorkspaceLayout.cs` | 31 | 20 | 11 | 20 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Views/MeasuredContent.cs` | 7 | 4 | 3 | 4 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Views/MessageDateFormatter.cs` | 12 | 10 | 2 | 10 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Views/OfflineFolderSyncView.cs` | 2 | 2 | 0 | 2 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Views/OutboxView.cs` | 5 | 3 | 2 | 3 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Views/ParsedMessageHeaders.cs` | 2 | 2 | 0 | 2 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Views/ProfileStorageMaintenanceView.cs` | 3 | 3 | 0 | 3 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Views/ProfileStorageView.cs` | 3 | 2 | 1 | 2 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Views/ReaderWithReply.cs` | 10 | 8 | 2 | 8 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Views/ReadingColumn.cs` | 21 | 15 | 6 | 15 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Views/RecipientAutocomplete.cs` | 31 | 20 | 11 | 20 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Views/SavedDraftsView.cs` | 16 | 12 | 4 | 12 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Views/SavedOriginalsView.cs` | 62 | 36 | 26 | 36 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Views/SavedRecipientsView.cs` | 2 | 2 | 0 | 2 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Views/SenderIdentitiesView.cs` | 2 | 2 | 0 | 2 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Views/SenderMonogram.cs` | 10 | 8 | 2 | 8 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Views/SettingsView.cs` | 4 | 2 | 2 | 2 | Low | Medium | 2/0 |
| `src/Broiler.Mail.Application/Views/ToolbarDisclosure.cs` | 13 | 11 | 2 | 11 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Views/UiAsync.cs` | 8 | 8 | 0 | 8 | None | Medium | 1/0 |
| `src/Broiler.Mail.Application/Views/UnavailableMailFilePicker.cs` | 7 | 5 | 2 | 5 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Application/Views/UnifiedSavedInboxView.cs` | 39 | 21 | 18 | 21 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Core/Accounts/AccountFolderOverrides.cs` | 6 | 1 | 5 | 1 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Core/Accounts/AccountId.cs` | 3 | 2 | 1 | 2 | None | Medium | 2/0 |
| `src/Broiler.Mail.Core/Accounts/AccountProfile.cs` | 28 | 12 | 16 | 12 | None | Medium | 1/0 |
| `src/Broiler.Mail.Core/Accounts/AccountProfileConfiguration.cs` | 2 | 2 | 0 | 2 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Core/Accounts/CredentialJsonContext.cs` | 2 | 2 | 0 | 2 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Core/Accounts/CredentialKey.cs` | 7 | 3 | 4 | 3 | Low | High | 2/2 |
| `src/Broiler.Mail.Core/Accounts/MailServerSettings.cs` | 15 | 4 | 11 | 4 | None | Medium | 4/0 |
| `src/Broiler.Mail.Core/Accounts/SenderIdentitySettings.cs` | 5 | 1 | 4 | 1 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Core/Accounts/SentCopyMode.cs` | 4 | 1 | 3 | 1 | None | Low | 1/0 |
| `src/Broiler.Mail.Core/Diagnostics/GlobalExceptionHandler.cs` | 29 | 19 | 10 | 19 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Core/Diagnostics/MailLogger.cs` | 16 | 9 | 7 | 9 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Core/Messages/DraftSnapshot.cs` | 23 | 4 | 19 | 4 | None | Medium | 2/0 |
| `src/Broiler.Mail.Core/Messages/MailAttachmentDescriptor.cs` | 4 | 4 | 0 | 4 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Core/Messages/MailComposition.cs` | 17 | 14 | 3 | 14 | Low | High | 11/8 |
| `src/Broiler.Mail.Core/Messages/MailCompositionSource.cs` | 9 | 1 | 8 | 1 | None | Medium | 1/0 |
| `src/Broiler.Mail.Core/Messages/MailDraft.cs` | 26 | 12 | 14 | 12 | None | Medium | 1/0 |
| `src/Broiler.Mail.Core/Messages/MailEmbeddedImage.cs` | 4 | 4 | 0 | 4 | None | High | 4/4 |
| `src/Broiler.Mail.Core/Messages/MailFolder.cs` | 1 | 1 | 0 | 1 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Core/Messages/MailFolderRoles.cs` | 9 | 4 | 5 | 4 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Core/Messages/MailInboxPage.cs` | 4 | 2 | 2 | 2 | None | Medium | 1/0 |
| `src/Broiler.Mail.Core/Messages/MailMessageBody.cs` | 11 | 2 | 9 | 2 | None | Medium | 0/0 |
| `src/Broiler.Mail.Core/Messages/MailMessageKey.cs` | 1 | 1 | 0 | 1 | None | High | 1/1 |
| `src/Broiler.Mail.Core/Messages/MailMessagePreview.cs` | 3 | 3 | 0 | 3 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Core/Messages/MailMessageSummary.cs` | 10 | 1 | 9 | 1 | None | Medium | 0/0 |
| `src/Broiler.Mail.Core/Messages/MailboxKey.cs` | 6 | 3 | 3 | 3 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Core/Messages/SendResult.cs` | 5 | 2 | 3 | 2 | None | Low | 1/0 |
| `src/Broiler.Mail.Core/Services/IAccountCollectionStore.cs` | 7 | 7 | 0 | 7 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Core/Services/IAccountDownloadedMailStorage.cs` | 8 | 6 | 2 | 6 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Core/Services/IAccountNavigationStore.cs` | 5 | 5 | 0 | 5 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Core/Services/IAccountRemovalService.cs` | 4 | 2 | 2 | 2 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Core/Services/IAccountStore.cs` | 4 | 4 | 0 | 4 | Low | High | 4/4 |
| `src/Broiler.Mail.Core/Services/ICredentialStore.cs` | 5 | 5 | 0 | 5 | Low | High | 4/4 |
| `src/Broiler.Mail.Core/Services/IDraftLibraryStore.cs` | 4 | 4 | 0 | 4 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Core/Services/IDraftStore.cs` | 5 | 4 | 1 | 4 | Low | High | 3/3 |
| `src/Broiler.Mail.Core/Services/ILocalMessageOriginals.cs` | 29 | 22 | 7 | 22 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Core/Services/IMailAttachmentStateCache.cs` | 6 | 6 | 0 | 6 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Core/Services/IMailCache.cs` | 7 | 7 | 0 | 7 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Core/Services/IMailCacheRecovery.cs` | 10 | 9 | 1 | 9 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Core/Services/IMailFilePicker.cs` | 49 | 21 | 28 | 21 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Core/Services/IMailFolderCache.cs` | 4 | 4 | 0 | 4 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Core/Services/IMailFolderReceiver.cs` | 3 | 3 | 0 | 3 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Core/Services/IMailLocalSearch.cs` | 48 | 13 | 35 | 13 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Core/Services/IMailMailboxSnapshot.cs` | 9 | 9 | 0 | 9 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Core/Services/IMailMover.cs` | 9 | 6 | 3 | 6 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Core/Services/IMailPermanentDeleter.cs` | 9 | 6 | 3 | 6 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Core/Services/IMailReadStateWriter.cs` | 9 | 6 | 3 | 6 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Core/Services/IMailReceiver.cs` | 4 | 4 | 0 | 4 | Low | High | 4/4 |
| `src/Broiler.Mail.Core/Services/IMailSearchIndex.cs` | 7 | 6 | 1 | 6 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Core/Services/IMailSender.cs` | 5 | 4 | 1 | 4 | Low | High | 2/2 |
| `src/Broiler.Mail.Core/Services/IMailSourceReceiver.cs` | 23 | 22 | 1 | 22 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Core/Services/IMailStarStateWriter.cs` | 5 | 5 | 0 | 5 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Core/Services/IMessageAttachmentExports.cs` | 6 | 5 | 1 | 5 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Core/Services/IMessageAttachmentReader.cs` | 8 | 5 | 3 | 5 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Core/Services/IOfflineFolderStore.cs` | 9 | 8 | 1 | 8 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Core/Services/IOrphanDownloadedMailStorage.cs` | 4 | 4 | 0 | 4 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Core/Services/IOutgoingConnectionTester.cs` | 2 | 2 | 0 | 2 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Core/Services/IProfileStorage.cs` | 20 | 16 | 4 | 16 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Core/Services/IRecipientBook.cs` | 8 | 8 | 0 | 8 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Core/Services/ISentCopyWriter.cs` | 2 | 2 | 0 | 2 | Low | High | 2/2 |
| `src/Broiler.Mail.Core/Services/ISettingsStore.cs` | 3 | 3 | 0 | 3 | Low | High | 3/3 |
| `src/Broiler.Mail.Core/Services/MailConnectionException.cs` | 2 | 1 | 1 | 1 | None | Low | 1/0 |
| `src/Broiler.Mail.Core/Services/MailConnectionFailure.cs` | 15 | 1 | 14 | 1 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Core/Settings/ApplicationSettings.cs` | 29 | 4 | 25 | 4 | None | Low | 1/0 |
| `src/Broiler.Mail.Core/Validation/ConfigurationValidationException.cs` | 2 | 1 | 1 | 1 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Core/Validation/ConfigurationValidator.cs` | 9 | 9 | 0 | 9 | Low | High | 5/4 |
| `src/Broiler.Mail.Infrastructure/Html/HtmlTokenizer.cs` | 42 | 24 | 18 | 24 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Mail/ImapMailReceiver.Snapshot.cs` | 2 | 2 | 0 | 2 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Mail/ImapMailReceiver.cs` | 34 | 30 | 4 | 30 | Low | High | 10/9 |
| `src/Broiler.Mail.Infrastructure/Mail/ImapSentCopyWriter.cs` | 8 | 5 | 3 | 5 | Low | High | 3/3 |
| `src/Broiler.Mail.Infrastructure/Mail/MessageTextDecoder.cs` | 14 | 14 | 0 | 14 | Low | High | 7/7 |
| `src/Broiler.Mail.Infrastructure/Mail/SmtpConnectionTester.cs` | 14 | 10 | 4 | 10 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Mail/SmtpMailSender.cs` | 14 | 9 | 5 | 9 | Low | High | 4/4 |
| `src/Broiler.Mail.Infrastructure/Mime/Encodings/Base64Decoder.cs` | 3 | 3 | 0 | 3 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Mime/Encodings/MimeTransferLength.cs` | 4 | 4 | 0 | 4 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Mime/Encodings/QuotedPrintable.cs` | 6 | 6 | 0 | 6 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Mime/Encodings/Rfc2047Decoder.cs` | 7 | 7 | 0 | 7 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Mime/MessageAttachmentReader.cs` | 22 | 16 | 6 | 16 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Mime/MimeAttachmentCatalog.cs` | 9 | 9 | 0 | 9 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Mime/MimeFileNameParameters.cs` | 5 | 5 | 0 | 5 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Mime/MimeParser.cs` | 30 | 30 | 0 | 30 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Mime/MimeSerializer.cs` | 7 | 7 | 0 | 7 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Mime/ParsedMimeMessage.cs` | 30 | 2 | 28 | 2 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Persistence/AccountRemovalService.cs` | 6 | 6 | 0 | 6 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Persistence/BroilerDataMailCache.Emergency.cs` | 6 | 6 | 0 | 6 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Persistence/BroilerDataMailCache.Folders.cs` | 5 | 5 | 0 | 5 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Persistence/BroilerDataMailCache.Profile.cs` | 21 | 20 | 1 | 20 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Persistence/BroilerDataMailCache.Search.cs` | 8 | 8 | 0 | 8 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Persistence/BroilerDataMailCache.SearchIndex.cs` | 19 | 17 | 2 | 17 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Persistence/BroilerDataMailCache.Workflows.cs` | 32 | 32 | 0 | 32 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Persistence/BroilerDataMailCache.cs` | 34 | 28 | 6 | 28 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Persistence/BroilerMailSearchIndex.cs` | 27 | 25 | 2 | 25 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Persistence/CacheJsonContext.cs` | 1 | 1 | 0 | 1 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Persistence/CacheMutationRecovery.cs` | 17 | 11 | 6 | 11 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Persistence/CacheRecoveryJournal.cs` | 15 | 11 | 4 | 11 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Persistence/ConfigurationJsonContext.cs` | 5 | 2 | 3 | 2 | None | High | 1/1 |
| `src/Broiler.Mail.Infrastructure/Persistence/EncryptedCredentialStore.cs` | 11 | 10 | 1 | 10 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Persistence/FileMessageSourceExports.Attachments.cs` | 5 | 5 | 0 | 5 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Persistence/FileMessageSourceExports.Catalog.cs` | 14 | 14 | 0 | 14 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Persistence/FileMessageSourceExports.Conversion.cs` | 2 | 2 | 0 | 2 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Persistence/FileMessageSourceExports.cs` | 27 | 22 | 5 | 22 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Persistence/JsonAccountCollectionStore.cs` | 18 | 15 | 3 | 15 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Persistence/JsonAccountNavigationStore.cs` | 8 | 7 | 1 | 7 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Persistence/JsonAccountStore.cs` | 6 | 5 | 1 | 5 | Low | High | 5/5 |
| `src/Broiler.Mail.Infrastructure/Persistence/JsonConfigurationFile.cs` | 6 | 5 | 1 | 5 | Low | High | 4/4 |
| `src/Broiler.Mail.Infrastructure/Persistence/JsonDraftStore.Library.cs` | 6 | 5 | 1 | 5 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Persistence/JsonDraftStore.cs` | 8 | 6 | 2 | 6 | Low | High | 4/4 |
| `src/Broiler.Mail.Infrastructure/Persistence/JsonLocalMessageOriginals.cs` | 23 | 23 | 0 | 23 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Persistence/JsonOfflineFolderStore.cs` | 10 | 9 | 1 | 9 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Persistence/JsonRecipientBook.cs` | 8 | 7 | 1 | 7 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Persistence/JsonSettingsStore.cs` | 4 | 3 | 1 | 3 | Low | High | 3/3 |
| `src/Broiler.Mail.Infrastructure/Persistence/MailCacheFactory.cs` | 3 | 3 | 0 | 3 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Persistence/MailProfile.cs` | 37 | 26 | 11 | 26 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Persistence/MutationIntentJournal.cs` | 28 | 21 | 7 | 21 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Persistence/ProfileCacheStorage.cs` | 14 | 12 | 2 | 12 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Persistence/ProfileStorageService.AccountMail.cs` | 7 | 7 | 0 | 7 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Persistence/ProfileStorageService.Maintenance.cs` | 8 | 8 | 0 | 8 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Persistence/ProfileStorageService.OrphanMail.cs` | 2 | 2 | 0 | 2 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Persistence/ProfileStorageService.cs` | 57 | 44 | 13 | 44 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Persistence/SavedMailSearch.cs` | 2 | 2 | 0 | 2 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Preview/HtmlPreviewPolicy.cs` | 19 | 19 | 0 | 19 | Low | High | 8/7 |
| `src/Broiler.Mail.Infrastructure/Preview/HtmlPreviewStyles.cs` | 31 | 30 | 1 | 30 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Protocols/Imap/ImapBodyStructure.cs` | 26 | 22 | 4 | 22 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Protocols/Imap/ImapEnvelopeParser.cs` | 28 | 12 | 16 | 12 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Protocols/Imap/ImapExceptions.cs` | 10 | 8 | 2 | 8 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Protocols/Imap/ImapFolderParser.cs` | 5 | 5 | 0 | 5 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Protocols/Imap/ImapMailboxName.cs` | 5 | 5 | 0 | 5 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Protocols/Imap/ImapProtocolClient.cs` | 48 | 38 | 10 | 38 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Protocols/Smtp/SmtpExceptions.cs` | 16 | 9 | 7 | 9 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Protocols/Smtp/SmtpProtocolClient.cs` | 18 | 13 | 5 | 13 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Infrastructure/Protocols/Transport/MailTransportConnection.cs` | 16 | 10 | 6 | 10 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/CompositionRoot.cs` | 4 | 4 | 0 | 4 | Low | High | 3/3 |
| `src/Broiler.Mail.Windows/DemoApplication.cs` | 47 | 36 | 11 | 36 | Low | Low | 5/0 |
| `src/Broiler.Mail.Windows/DemoMailbox.cs` | 16 | 9 | 7 | 9 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/DemoOptions.cs` | 41 | 10 | 31 | 10 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/DemoSavedWorkspace.cs` | 9 | 5 | 4 | 5 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/DemoScenarioDriver.cs` | 17 | 12 | 5 | 12 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/Hosting/AccountMailCleanupSmokeCheck.cs` | 14 | 8 | 6 | 8 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/Hosting/AccountNavigationSmokeCheck.cs` | 10 | 9 | 1 | 9 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/Hosting/AccountReceiveQueueSmokeCheck.cs` | 21 | 12 | 9 | 12 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/Hosting/AccountSearchSmokeCheck.cs` | 8 | 5 | 3 | 5 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/Hosting/AccountSelectionSmokeCheck.cs` | 14 | 8 | 6 | 8 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/Hosting/CacheRecoverySmokeCheck.cs` | 2 | 2 | 0 | 2 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/Hosting/DraftLibrarySmokeCheck.cs` | 7 | 4 | 3 | 4 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/Hosting/FolderNavigationSmokeCheck.cs` | 10 | 5 | 5 | 5 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/Hosting/HtmlRasterSmokeCheck.cs` | 2 | 2 | 0 | 2 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/Hosting/MailSystemSettings.cs` | 6 | 3 | 3 | 3 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/Hosting/MailTooltips.cs` | 13 | 7 | 6 | 7 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/Hosting/MailWindowIcon.cs` | 24 | 20 | 4 | 20 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/Hosting/MailboxSnapshotSmokeCheck.cs` | 15 | 10 | 5 | 10 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/Hosting/MessageFindSmokeCheck.cs` | 14 | 10 | 4 | 10 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/Hosting/MoveWorkflowSmokeCheck.cs` | 11 | 5 | 6 | 5 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/Hosting/OfflineFolderSmokeCheck.cs` | 10 | 5 | 5 | 5 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/Hosting/OfflineHeaderSmokeCheck.cs` | 10 | 6 | 4 | 6 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/Hosting/OriginalSourceSmokeCheck.cs` | 10 | 6 | 4 | 6 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/Hosting/OrphanMailSmokeCheck.cs` | 14 | 8 | 6 | 8 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/Hosting/OutboxSmokeCheck.cs` | 13 | 7 | 6 | 7 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/Hosting/PermanentDeleteSmokeCheck.cs` | 10 | 5 | 5 | 5 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/Hosting/ProfileSmokeCheck.cs` | 9 | 9 | 0 | 9 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/Hosting/ReceivedAttachmentSmokeCheck.cs` | 15 | 11 | 4 | 11 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/Hosting/RecipientBookSmokeCheck.cs` | 2 | 2 | 0 | 2 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/Hosting/RemoteImageBrokerSmokeCheck.cs` | 7 | 5 | 2 | 5 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/Hosting/SavedOriginalLibrarySmokeCheck.cs` | 20 | 13 | 7 | 13 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/Hosting/SearchPagingSmokeCheck.cs` | 6 | 3 | 3 | 3 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/Hosting/SenderIdentitySmokeCheck.cs` | 11 | 6 | 5 | 6 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/Hosting/ShellSmokeCheck.cs` | 8 | 7 | 1 | 7 | Low | Low | 2/0 |
| `src/Broiler.Mail.Windows/Hosting/SignatureSmokeCheck.cs` | 2 | 2 | 0 | 2 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/Hosting/UnifiedSavedInboxSmokeCheck.cs` | 18 | 10 | 8 | 10 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/Hosting/WindowGeometry.cs` | 29 | 28 | 1 | 28 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/Hosting/WindowsHostWindow.cs` | 65 | 45 | 20 | 45 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/Hosting/WindowsMailWindow.cs` | 70 | 43 | 27 | 43 | Low | Critical | 18/3 |
| `src/Broiler.Mail.Windows/Hosting/WindowsUiHost.cs` | 30 | 18 | 12 | 18 | Low | Critical | 5/4 |
| `src/Broiler.Mail.Windows/Measurement/AllocationSampler.cs` | 11 | 8 | 3 | 8 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/Measurement/FramePhaseTimer.cs` | 2 | 2 | 0 | 2 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/Measurement/FrameRecorder.cs` | 47 | 23 | 24 | 23 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/Measurement/HtmlMeasurementHost.cs` | 13 | 7 | 6 | 7 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/Measurement/HtmlTileStatistics.cs` | 17 | 11 | 6 | 11 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/Measurement/MeasurementReport.cs` | 16 | 13 | 3 | 13 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/Measurement/MeasurementRun.cs` | 50 | 26 | 24 | 26 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/Preview/HtmlLinkTarget.cs` | 22 | 20 | 2 | 20 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/Preview/HtmlPreviewWindow.cs` | 106 | 51 | 55 | 51 | Low | High | 21/8 |
| `src/Broiler.Mail.Windows/Preview/HtmlResourceOutcome.cs` | 37 | 20 | 17 | 20 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/Preview/HtmlRuntime.cs` | 5 | 5 | 0 | 5 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/Preview/InlineReaderTheme.cs` | 3 | 3 | 0 | 3 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/Preview/InlineRemoteImageSession.cs` | 16 | 7 | 9 | 7 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/Preview/PreviewZoom.cs` | 15 | 14 | 1 | 14 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/Preview/RemoteImageBroker.cs` | 22 | 20 | 2 | 20 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/Preview/ScrollableHtmlView.cs` | 188 | 115 | 73 | 115 | Low | High | 18/12 |
| `src/Broiler.Mail.Windows/Preview/WindowsHtmlPreviewHost.cs` | 17 | 9 | 8 | 9 | not assessed | not assessed | 0/0 |
| `src/Broiler.Mail.Windows/Program.cs` | 4 | 4 | 0 | 4 | Low | High | 2/2 |
| `src/Broiler.Mail.Windows/Services/WindowsCredentialStore.cs` | 10 | 10 | 0 | 10 | Low | Critical | 10/9 |
| `src/Broiler.Mail.Windows/Services/WindowsTextInput.cs` | 10 | 8 | 2 | 8 | Low | High | 2/2 |

## 7. Decisions Recorded

No unit in this component carries a decision on its human line. Every one of them reads
`PENDING`.

## 8. Decisions The Code Has Outrun

No unit carries a decision that the code has since moved past.

## 9. Where A Decision Is Required First

The units at the top of the security vocabulary, with the observation that would show each
one wrong and the human line it carries. The set is read from the assessments rather than
written out, so a unit that becomes `High` joins it at the next generation.

- `Broiler.Mail.Application.MailApplication` in `src/Broiler.Mail.Application/MailApplication.cs` - Security=High, Spec=ADR-0001, `3E6BDE`, PENDING
  - Falsified if: an unreadable drafts.json leaves DraftLoadError null, so the composer autosaves over the file
- `Broiler.Mail.Application.MailApplication.InitializeAsync(CancellationToken)` in `src/Broiler.Mail.Application/MailApplication.cs` - Security=High, Spec=ADR-0001, `E3D0F2`, PENDING
  - Falsified if: an unreadable drafts.json leaves DraftLoadError null, so the composer autosaves over the file
- `Broiler.Mail.Application.Persistence.DraftJournal` in `src/Broiler.Mail.Application/Persistence/DraftJournal.cs` - Security=High, Spec=none cited, `1817C8`, PENDING
  - Falsified if: an edit made while an older snapshot is being saved is reported as saved although the store holds only the older snapshot
- `Broiler.Mail.Application.Persistence.DraftJournal.IsSaved` in `src/Broiler.Mail.Application/Persistence/DraftJournal.cs` - Security=High, Spec=none cited, `4ABDDC`, PENDING
  - Falsified if: IsSaved reports true after an Update with save disabled whose snapshot the store has not written
- `Broiler.Mail.Application.Persistence.DraftJournal.Error` in `src/Broiler.Mail.Application/Persistence/DraftJournal.cs` - Security=High, Spec=none cited, `797535`, PENDING
  - Falsified if: Error still returns the previous failure message after a retry has started and the store accepted the write
- `Broiler.Mail.Application.Persistence.DraftJournal.Update(DraftSnapshot?, bool)` in `src/Broiler.Mail.Application/Persistence/DraftJournal.cs` - Security=High, Spec=none cited, `CB9BC3`, PENDING
  - Falsified if: an Update arriving while the worker is saving an older snapshot is never written, leaving the store with the older draft
- `Broiler.Mail.Application.Persistence.DraftJournal.FlushAsync()` in `src/Broiler.Mail.Application/Persistence/DraftJournal.cs` - Security=High, Spec=none cited, `792312`, PENDING
  - Falsified if: FlushAsync returns true while a snapshot passed to Update has not been written by the store
- `Broiler.Mail.Application.Persistence.DraftJournal.StartWorker()` in `src/Broiler.Mail.Application/Persistence/DraftJournal.cs` - Security=High, Spec=none cited, `447205`, PENDING
  - Falsified if: two WriteAsync loops run at once and the second save fails with a draft conflict against this instance's own write
- `Broiler.Mail.Application.Persistence.DraftJournal.WriteAsync()` in `src/Broiler.Mail.Application/Persistence/DraftJournal.cs` - Security=High, Spec=none cited, `A99010`, PENDING
  - Falsified if: an edit made while SaveAsync is in flight is marked saved because the saved version takes the current version rather than the version that was written
- `Broiler.Mail.Application.Persistence.MemoryDraftStore` in `src/Broiler.Mail.Application/Persistence/MemoryDraftStore.cs` - Security=High, Spec=none cited, `DFCE79`, PENDING
  - Falsified if: two SaveAsync calls made with the same expected revision both succeed, so the second replaces the first draft without a DraftConflictException
- `Broiler.Mail.Application.Persistence.MemoryDraftStore.LoadAsync(CancellationToken)` in `src/Broiler.Mail.Application/Persistence/MemoryDraftStore.cs` - Security=High, Spec=none cited, `759050`, PENDING
  - Falsified if: LoadAsync returns a revision number paired with a draft that belongs to a different revision while a SaveAsync runs concurrently
- `Broiler.Mail.Application.Persistence.MemoryDraftStore.SaveAsync(long, DraftSnapshot?, CancellationToken)` in `src/Broiler.Mail.Application/Persistence/MemoryDraftStore.cs` - Security=High, Spec=none cited, `E5CEB2`, PENDING
  - Falsified if: two SaveAsync calls made with the same expected revision both succeed, so the second replaces the first draft without a DraftConflictException
- `Broiler.Mail.Application.Preview.IMessagePreview` in `src/Broiler.Mail.Application/Preview/IMessagePreview.cs` - Security=High, Spec=none cited, `7E65E6`, PENDING
  - Falsified if: an implementation given an HTML message renders its HtmlText in the main window instead of through the isolated preview host
- `Broiler.Mail.Application.Preview.IMessagePreview.CreateContent(MailMessageBody)` in `src/Broiler.Mail.Application/Preview/IMessagePreview.cs` - Security=High, Spec=none cited, `5BDDB4`, PENDING
  - Falsified if: an implementation given an HTML message renders its HtmlText in the main window instead of through the isolated preview host
- `Broiler.Mail.Application.ViewModels.AccountSetupStep` in `src/Broiler.Mail.Application/ViewModels/AccountProfileViewModel.cs` - Security=High, Spec=ADR-0002, `CAB93C`, PENDING
  - Falsified if: a password is written under a credential key for connection details that differ from the saved profile
- `Broiler.Mail.Application.ViewModels.AccountProfileViewModel.SaveAsync(CancellationToken)` in `src/Broiler.Mail.Application/ViewModels/AccountProfileViewModel.cs` - Security=High, Spec=none cited, `92BFBD`, PENDING
  - Falsified if: Profile is replaced by field values edited after the store write began rather than by the candidate the store wrote
- `Broiler.Mail.Application.ViewModels.AccountProfileViewModel.SavePasswordAsync(string, CancellationToken)` in `src/Broiler.Mail.Application/ViewModels/AccountProfileViewModel.cs` - Security=High, Spec=ADR-0002, `5E5C0D`, PENDING
  - Falsified if: the one-argument SavePasswordAsync stores the secret in the SMTP slot instead of the IMAP slot
- `Broiler.Mail.Application.ViewModels.AccountProfileViewModel.SavePasswordAsync(string, MailProtocol, CancellationToken)` in `src/Broiler.Mail.Application/ViewModels/AccountProfileViewModel.cs` - Security=High, Spec=ADR-0002, `2E269E`, PENDING
  - Falsified if: a password is written while the form host, port, user name or security differs from the saved profile instead of being refused
- `Broiler.Mail.Application.ViewModels.AccountProfileViewModel.ForgetPasswordAsync(CancellationToken)` in `src/Broiler.Mail.Application/ViewModels/AccountProfileViewModel.cs` - Security=High, Spec=ADR-0002, `D33B47`, PENDING
  - Falsified if: the one-argument ForgetPasswordAsync deletes the SMTP credential slot instead of the IMAP one
- `Broiler.Mail.Application.ViewModels.AccountProfileViewModel.ForgetPasswordAsync(MailProtocol, CancellationToken)` in `src/Broiler.Mail.Application/ViewModels/AccountProfileViewModel.cs` - Security=High, Spec=ADR-0002, `A1F5C0`, PENDING
  - Falsified if: after the saved profile switches that protocol to OAuth2, Forget password is refused and the previously saved secret stays in the credential store
- `Broiler.Mail.Application.ViewModels.AccountProfileViewModel.TestConnectionAsync(CancellationToken)` in `src/Broiler.Mail.Application/ViewModels/AccountProfileViewModel.cs` - Security=High, Spec=ADR-0002, `96D352`, PENDING
  - Falsified if: a connection test runs while the form holds unsaved connection edits instead of being refused with the save-your-changes message
- `Broiler.Mail.Application.ViewModels.AccountProfileViewModel.RequireSavedProfile(MailProtocol)` in `src/Broiler.Mail.Application/ViewModels/AccountProfileViewModel.cs` - Security=High, Spec=ADR-0002, `4CBB0D`, PENDING
  - Falsified if: a form whose host differs from the saved Profile returns Profile, so a password is bound to or tested against details the user has not saved
- `Broiler.Mail.Application.ViewModels.AccountProfileViewModel.BuildProfile()` in `src/Broiler.Mail.Application/ViewModels/AccountProfileViewModel.cs` - Security=High, Spec=none cited, `6BB833`, PENDING
  - Falsified if: a host typed with a port, such as imap.example.com:993, yields a candidate profile without an ArgumentException
- `Broiler.Mail.Application.ViewModels.ComposerViewModel` in `src/Broiler.Mail.Application/ViewModels/ComposerViewModel.cs` - Security=High, Spec=ADR-0004, `57C6F9`, PENDING
  - Falsified if: a draft whose submission ended Accepted or Unknown is handed to the sender a second time
- `Broiler.Mail.Application.ViewModels.ComposerViewModel.RequestSendConfirmation()` in `src/Broiler.Mail.Application/ViewModels/ComposerViewModel.cs` - Security=High, Spec=none cited, `BA96BC`, PENDING
  - Falsified if: a Send click with the attachment reminder active reaches IMailSender without Send anyway
- `Broiler.Mail.Application.ViewModels.ComposerViewModel.SendAnywayAsync(CancellationToken)` in `src/Broiler.Mail.Application/ViewModels/ComposerViewModel.cs` - Security=High, Spec=none cited, `781E50`, PENDING
  - Falsified if: a Send click with the attachment reminder active reaches IMailSender without Send anyway
- `Broiler.Mail.Application.ViewModels.ComposerViewModel.Start(MailMessageBody?, CompositionKind?)` in `src/Broiler.Mail.Application/ViewModels/ComposerViewModel.cs` - Security=High, Spec=none cited, `75FE4E`, PENDING
  - Falsified if: a reply whose original sender address has a quoted local part containing a comma becomes two recipients when the joined To text is parsed again
- `Broiler.Mail.Application.ViewModels.ComposerViewModel.BuildDraft()` in `src/Broiler.Mail.Application/ViewModels/ComposerViewModel.cs` - Security=High, Spec=none cited, `982537`, PENDING
  - Falsified if: a draft started under one account builds after the saved account changed its EmailAddress, keeping the old From address instead of throwing
- `Broiler.Mail.Application.ViewModels.ComposerViewModel.CheckDraft()` in `src/Broiler.Mail.Application/ViewModels/ComposerViewModel.cs` - Security=High, Spec=none cited, `CF0FFB`, PENDING
  - Falsified if: an invalid recipient makes CheckDraft throw instead of setting the validation message as the status
- `Broiler.Mail.Application.ViewModels.ComposerViewModel.SendAsync(CancellationToken)` in `src/Broiler.Mail.Application/ViewModels/ComposerViewModel.cs` - Security=High, Spec=ADR-0004, `3CE3C1`, PENDING
  - Falsified if: the sender is invoked before the draft store has written the Sending snapshot
- `Broiler.Mail.Application.Views.AccountProfileView` in `src/Broiler.Mail.Application/Views/AccountProfileView.cs` - Security=High, Spec=none cited, `C09C5B`, PENDING
  - Falsified if: the text of the SMTP password field reaches SavePasswordAsync without MailProtocol.Smtp, so it is stored and later sent as the IMAP password
- `Broiler.Mail.Application.Views.AccountProfileView.CreateContent()` in `src/Broiler.Mail.Application/Views/AccountProfileView.cs` - Security=High, Spec=none cited, `535BCA`, PENDING
  - Falsified if: the text of the SMTP password field reaches SavePasswordAsync without MailProtocol.Smtp, so it is stored and later sent as the IMAP password
- `Broiler.Mail.Application.Views.ComposerView` in `src/Broiler.Mail.Application/Views/ComposerView.cs` - Security=High, Spec=none cited, `4B6B5C`, PENDING
  - Falsified if: text typed in the Bcc field reaches model.Edit as its to or cc argument, so Bcc recipients appear in the sent headers
- `Broiler.Mail.Application.Views.ComposerView.CreateContent()` in `src/Broiler.Mail.Application/Views/ComposerView.cs` - Security=High, Spec=none cited, `86A23E`, PENDING
  - Falsified if: text typed in the Bcc field reaches model.Edit as its to or cc argument, so Bcc recipients appear in the sent headers
- `Broiler.Mail.Core.Accounts.CredentialKey` in `src/Broiler.Mail.Core/Accounts/CredentialKey.cs` - Security=High, Spec=ADR-0002, `F383DF`, PENDING
  - Falsified if: keys for two accounts, two protocols, or two server settings that differ in anything but host letter case compare equal
- `Broiler.Mail.Core.Accounts.CredentialKey.For(AccountProfile, MailProtocol)` in `src/Broiler.Mail.Core/Accounts/CredentialKey.cs` - Security=High, Spec=ADR-0002, `9EA806`, PENDING
  - Falsified if: a profile whose server host, port, username, security or authentication changed yields the same Binding as before, so the old secret is released to the new server
- `Broiler.Mail.Core.Messages.MailComposition` in `src/Broiler.Mail.Core/Messages/MailComposition.cs` - Security=High, Spec=none cited, `659CA5`, PENDING
  - Falsified if: a draft whose subject or a References entry contains CR or LF passes ValidateDraft and reaches the outgoing MIME headers
- `Broiler.Mail.Core.Messages.MailComposition.MaximumRecipients` in `src/Broiler.Mail.Core/Messages/MailComposition.cs` - Security=High, Spec=none cited, `35F557`, PENDING
  - Falsified if: a draft naming 101 recipients across To, Cc and Bcc passes ValidateDraft
- `Broiler.Mail.Core.Messages.MailComposition.MaximumSubjectLength` in `src/Broiler.Mail.Core/Messages/MailComposition.cs` - Security=High, Spec=none cited, `4D7692`, PENDING
  - Falsified if: a 999-character subject passes ValidateDraft
- `Broiler.Mail.Core.Messages.MailComposition.MaximumBodyLength` in `src/Broiler.Mail.Core/Messages/MailComposition.cs` - Security=High, Spec=none cited, `82B420`, PENDING
  - Falsified if: a plain-text body of 100,001 characters passes ValidateDraft
- `Broiler.Mail.Core.Messages.MailComposition.MaximumReferences` in `src/Broiler.Mail.Core/Messages/MailComposition.cs` - Security=High, Spec=none cited, `49ECCA`, PENDING
  - Falsified if: a draft carrying 101 References entries passes ValidateDraft
- `Broiler.Mail.Core.Messages.MailComposition.ValidateDraft(AccountProfile, MailDraft)` in `src/Broiler.Mail.Core/Messages/MailComposition.cs` - Security=High, Spec=none cited, `5AF43D`, PENDING
  - Falsified if: a draft whose AccountId or FromAddress no longer matches the enabled account passes and is submitted under that account's credential
- `Broiler.Mail.Core.Messages.MailComposition.Create(AccountProfile, MailMessageBody, CompositionKind, string?)` in `src/Broiler.Mail.Core/Messages/MailComposition.cs` - Security=High, Spec=RFC-5322 s3.6.4, `5948BC`, PENDING
  - Falsified if: a reply-all to a received message that lists the account's own address in To or Cc, in any letter case, puts that address among the new recipients
- `Broiler.Mail.Core.Messages.MailComposition.ParseRecipients(string)` in `src/Broiler.Mail.Core/Messages/MailComposition.cs` - Security=High, Spec=none cited, `6E3EB3`, PENDING
  - Falsified if: recipient text naming 101 addresses is returned as a list instead of raising ArgumentException
- `Broiler.Mail.Core.Messages.MailEmbeddedImage` in `src/Broiler.Mail.Core/Messages/MailEmbeddedImage.cs` - Security=High, Spec=ADR-0005, `FE137F`, PENDING
  - Falsified if: the embedded images kept for one message add up to more than 2 MiB of decoded data
- `Broiler.Mail.Core.Messages.MailEmbeddedImage.MaximumImageBytes` in `src/Broiler.Mail.Core/Messages/MailEmbeddedImage.cs` - Security=High, Spec=ADR-0005, `025FBE`, PENDING
  - Falsified if: an inline image part that decodes to more than 1 MiB is kept among the message's embedded images
- `Broiler.Mail.Core.Messages.MailEmbeddedImage.MaximumTotalBytes` in `src/Broiler.Mail.Core/Messages/MailEmbeddedImage.cs` - Security=High, Spec=ADR-0005, `C03557`, PENDING
  - Falsified if: a message whose inline images decode to more than 2 MiB in total keeps every one of them
- `Broiler.Mail.Core.Messages.MailEmbeddedImage.MaximumImageCount` in `src/Broiler.Mail.Core/Messages/MailEmbeddedImage.cs` - Security=High, Spec=ADR-0005, `872EE4`, PENDING
  - Falsified if: a message with 17 distinct cid: image parts yields 17 embedded images
- `Broiler.Mail.Core.Messages.MailMessageKey` in `src/Broiler.Mail.Core/Messages/MailMessageKey.cs` - Security=High, Spec=ADR-0003, `4852D3`, PENDING
  - Falsified if: two keys that differ only in AccountId or UidValidity compare equal, so a body fetched for another account or UIDVALIDITY epoch is accepted for the selected message
- `Broiler.Mail.Core.Services.IAccountStore` in `src/Broiler.Mail.Core/Services/IAccountStore.cs` - Security=High, Spec=none cited, `D42B1A`, PENDING
  - Falsified if: an implementation writes a password or other secret into the saved account profile data
- `Broiler.Mail.Core.Services.IAccountStore.LoadAsync(CancellationToken)` in `src/Broiler.Mail.Core/Services/IAccountStore.cs` - Security=High, Spec=none cited, `D78755`, PENDING
  - Falsified if: a saved accounts file that fails ConfigurationValidator.Validate is returned as profiles instead of raising InvalidDataException
- `Broiler.Mail.Core.Services.IAccountStore.SaveAsync(AccountProfile, CancellationToken)` in `src/Broiler.Mail.Core/Services/IAccountStore.cs` - Security=High, Spec=none cited, `4728EA`, PENDING
  - Falsified if: a save interrupted before the replacement completes leaves the existing accounts file truncated or partly written
- `Broiler.Mail.Core.Services.IAccountStore.RemoveAsync(AccountId, CancellationToken)` in `src/Broiler.Mail.Core/Services/IAccountStore.cs` - Security=High, Spec=none cited, `F15C59`, PENDING
  - Falsified if: removing an account from a corrupt accounts file replaces that file with an empty list instead of refusing
- `Broiler.Mail.Core.Services.ICredentialStore` in `src/Broiler.Mail.Core/Services/ICredentialStore.cs` - Security=High, Spec=none cited, `ACF4A7`, PENDING
  - Falsified if: a secret saved for one host, port, user name, security mode or authentication method is returned after any of them changes
- `Broiler.Mail.Core.Services.ICredentialStore.ReadAsync(CredentialKey, CancellationToken)` in `src/Broiler.Mail.Core/Services/ICredentialStore.cs` - Security=High, Spec=none cited, `9746DD`, PENDING
  - Falsified if: ReadAsync returns the secret held in the account and protocol slot when the stored binding differs from the key's Binding
- `Broiler.Mail.Core.Services.ICredentialStore.WriteAsync(CredentialKey, string, CancellationToken)` in `src/Broiler.Mail.Core/Services/ICredentialStore.cs` - Security=High, Spec=none cited, `A1C5B7`, PENDING
  - Falsified if: after WriteAsync, ReadAsync with the key of the previous connection details still returns the earlier secret
- `Broiler.Mail.Core.Services.ICredentialStore.DeleteAsync(CredentialKey, CancellationToken)` in `src/Broiler.Mail.Core/Services/ICredentialStore.cs` - Security=High, Spec=none cited, `1D0FA6`, PENDING
  - Falsified if: DeleteAsync leaves readable a secret for the same account and protocol that was saved under older connection details
- `Broiler.Mail.Core.Services.IDraftStore` in `src/Broiler.Mail.Core/Services/IDraftStore.cs` - Security=High, Spec=none cited, `D7A595`, PENDING
  - Falsified if: two app instances that save against the same expected revision both succeed, so the later write overwrites the newer draft
- `Broiler.Mail.Core.Services.IDraftStore.LoadAsync(CancellationToken)` in `src/Broiler.Mail.Core/Services/IDraftStore.cs` - Security=High, Spec=none cited, `D25BF2`, PENDING
  - Falsified if: a saved draft file whose revision is negative is returned as a valid state instead of reported invalid
- `Broiler.Mail.Core.Services.IDraftStore.SaveAsync(long, DraftSnapshot?, CancellationToken)` in `src/Broiler.Mail.Core/Services/IDraftStore.cs` - Security=High, Spec=none cited, `FDDDAB`, PENDING
  - Falsified if: a save whose expectedRevision differs from the stored revision replaces the stored draft instead of raising DraftConflictException
- `Broiler.Mail.Core.Services.IMailReceiver` in `src/Broiler.Mail.Core/Services/IMailReceiver.cs` - Security=High, Spec=none cited, `5A7A72`, PENDING
  - Falsified if: an implementation sets the Seen flag on a message while listing the inbox or reading its body
- `Broiler.Mail.Core.Services.IMailReceiver.TestConnectionAsync(AccountProfile, CancellationToken)` in `src/Broiler.Mail.Core/Services/IMailReceiver.cs` - Security=High, Spec=none cited, `D97FB4`, PENDING
  - Falsified if: a connection test authenticates over a plaintext connection when the server offers neither implicit TLS nor STARTTLS
- `Broiler.Mail.Core.Services.IMailReceiver.GetInboxAsync(AccountProfile, int, MailInboxCursor?, CancellationToken)` in `src/Broiler.Mail.Core/Services/IMailReceiver.cs` - Security=High, Spec=none cited, `8A157C`, PENDING
  - Falsified if: a continuation cursor issued for one account yields messages when passed with another account's profile
- `Broiler.Mail.Core.Services.IMailReceiver.GetBodyAsync(AccountProfile, MailMessageKey, CancellationToken)` in `src/Broiler.Mail.Core/Services/IMailReceiver.cs` - Security=High, Spec=none cited, `D9E021`, PENDING
  - Falsified if: a body is returned for a key whose UIDVALIDITY no longer matches the mailbox's current UIDVALIDITY
- `Broiler.Mail.Core.Services.IMailSender` in `src/Broiler.Mail.Core/Services/IMailSender.cs` - Security=High, Spec=none cited, `140067`, PENDING
  - Falsified if: an implementation submits a draft whose AccountId or FromAddress differs from the account it is sent with
- `Broiler.Mail.Core.Services.IMailSender.SendAsync(AccountProfile, MailDraft, CancellationToken)` in `src/Broiler.Mail.Core/Services/IMailSender.cs` - Security=High, Spec=none cited, `F46089`, PENDING
  - Falsified if: a Bcc recipient appears in the header block of the message delivered to the To and Cc recipients
- `Broiler.Mail.Core.Services.ISentCopyWriter` in `src/Broiler.Mail.Core/Services/ISentCopyWriter.cs` - Security=High, Spec=none cited, `A3C8F8`, PENDING
  - Falsified if: an implementation resubmits the message by SMTP or repeats the APPEND after an append whose outcome is unknown
- `Broiler.Mail.Core.Services.ISentCopyWriter.AppendAsync(AccountProfile, MailDraft, CancellationToken)` in `src/Broiler.Mail.Core/Services/ISentCopyWriter.cs` - Security=High, Spec=none cited, `5A054F`, PENDING
  - Falsified if: an APPEND whose tagged response was lost is reported as Failed rather than Unknown, inviting a second copy
- `Broiler.Mail.Core.Services.ISettingsStore` in `src/Broiler.Mail.Core/Services/ISettingsStore.cs` - Security=High, Spec=none cited, `DBC5DD`, PENDING
  - Falsified if: a corrupt or future-version settings file is replaced by a save instead of being preserved and reported
- `Broiler.Mail.Core.Services.ISettingsStore.LoadAsync(CancellationToken)` in `src/Broiler.Mail.Core/Services/ISettingsStore.cs` - Security=High, Spec=none cited, `45B6DC`, PENDING
  - Falsified if: a settings file with an unknown member or an integer theme value is returned instead of reported invalid
- `Broiler.Mail.Core.Services.ISettingsStore.SaveAsync(ApplicationSettings, CancellationToken)` in `src/Broiler.Mail.Core/Services/ISettingsStore.cs` - Security=High, Spec=none cited, `DED35E`, PENDING
  - Falsified if: a save interrupted before the replacement completes leaves the existing settings file truncated or partly written
- `Broiler.Mail.Core.Validation.ConfigurationValidator` in `src/Broiler.Mail.Core/Validation/ConfigurationValidator.cs` - Security=High, Spec=none cited, `DCF2A3`, PENDING
  - Falsified if: an undefined TransportSecurity or AuthenticationMethod value in a saved profile passes validation
- `Broiler.Mail.Core.Validation.ConfigurationValidator.ValidateSenderAliases(AccountProfile)` in `src/Broiler.Mail.Core/Validation/ConfigurationValidator.cs` - Security=High, Spec=none cited, `A6E0AF`, PENDING
  - Falsified if: a profile whose EmailAddress carries a display name, such as Eve <eve@example.com>, passes Validate
- `Broiler.Mail.Core.Validation.ConfigurationValidator.ValidateServer(MailServerSettings, string)` in `src/Broiler.Mail.Core/Validation/ConfigurationValidator.cs` - Security=High, Spec=none cited, `E1B7EF`, PENDING
  - Falsified if: a host written with a port or scheme, such as mail.example.com:993 or imap://mail.example.com, passes ValidateServer
- `Broiler.Mail.Core.Validation.ConfigurationValidator.RequireText(string?, string, int, string)` in `src/Broiler.Mail.Core/Validation/ConfigurationValidator.cs` - Security=High, Spec=none cited, `432284`, PENDING
  - Falsified if: a value containing CR or LF within the length limit is accepted without an ArgumentException
- `Broiler.Mail.Infrastructure.Mail.ImapMailReceiver` in `src/Broiler.Mail.Infrastructure/Mail/ImapMailReceiver.cs` - Security=High, Spec=none cited, `51055A`, PENDING
  - Falsified if: the IMAP password is sent over a connection whose server certificate failed platform validation or that never upgraded to TLS
- `Broiler.Mail.Infrastructure.Mail.ImapMailReceiver.MaximumPageSize` in `src/Broiler.Mail.Infrastructure/Mail/ImapMailReceiver.cs` - Security=High, Spec=ADR-0003, `431894`, PENDING
  - Falsified if: GetInboxAsync accepts a maximumCount of 51 and fetches more than 50 envelopes in one request
- `Broiler.Mail.Infrastructure.Mail.ImapMailReceiver.MaximumMessageBytes` in `src/Broiler.Mail.Infrastructure/Mail/ImapMailReceiver.cs` - Security=High, Spec=ADR-0003, `9AFFEC`, PENDING
  - Falsified if: a message body of more than 2 MiB is transferred in full and passed to the MIME decoder
- `Broiler.Mail.Infrastructure.Mail.ImapMailReceiver.ImapMailReceiver(ICredentialStore, MutationIntentJournal?)` in `src/Broiler.Mail.Infrastructure/Mail/ImapMailReceiver.cs` - Security=High, Spec=ADR-0002, `CB43B1`, PENDING
  - Falsified if: a client made by the factory this constructor installs accepts a server certificate that fails platform chain validation
- `Broiler.Mail.Infrastructure.Mail.ImapMailReceiver.ImapMailReceiver(ICredentialStore, RemoteCertificateValidationCallback?, TimeSpan, MutationIntentJournal?)` in `src/Broiler.Mail.Infrastructure/Mail/ImapMailReceiver.cs` - Security=High, Spec=ADR-0002, `52D613`, PENDING
  - Falsified if: code outside the test assembly reaches this constructor with a client factory that replaces certificate validation
- `Broiler.Mail.Infrastructure.Mail.ImapMailReceiver.TestConnectionAsync(AccountProfile, CancellationToken)` in `src/Broiler.Mail.Infrastructure/Mail/ImapMailReceiver.cs` - Security=High, Spec=ADR-0002, `705856`, PENDING
  - Falsified if: a connection test selects or examines a mailbox, or fetches a message, after authenticating
- `Broiler.Mail.Infrastructure.Mail.ImapMailReceiver.WithConnectionAsync<T>(AccountProfile, Func<ImapProtocolClient, CancellationToken, Task<T>>, CancellationToken, string)` in `src/Broiler.Mail.Infrastructure/Mail/ImapMailReceiver.cs` - Security=High, Spec=ADR-0002, `11E53C`, PENDING
  - Falsified if: an account configured for STARTTLS authenticates in plaintext when the server does not advertise STARTTLS
- `Broiler.Mail.Infrastructure.Mail.ImapMailReceiver.SetReadStateAsync(AccountProfile, MailMessageKey, bool, CancellationToken)` in `src/Broiler.Mail.Infrastructure/Mail/ImapMailReceiver.cs` - Security=High, Spec=ADR-0003, `E2BA2C`, PENDING
  - Falsified if: a FETCH reply that omits the envelope or UID of a message in the requested range yields a page instead of the inbox-changed error
- `Broiler.Mail.Infrastructure.Mail.ImapMailReceiver.GetBodyAsync(AccountProfile, MailMessageKey, CancellationToken)` in `src/Broiler.Mail.Infrastructure/Mail/ImapMailReceiver.cs` - Security=High, Spec=ADR-0003, `DF6BAB`, PENDING
  - Falsified if: a message larger than 2 MiB reaches MessageTextDecoder.DecodeAsync instead of being refused with the reading-limit error
- `Broiler.Mail.Infrastructure.Mail.ImapSentCopyWriter` in `src/Broiler.Mail.Infrastructure/Mail/ImapSentCopyWriter.cs` - Security=High, Spec=ADR-0004, `6C5483`, PENDING
  - Falsified if: the IMAP password is sent to the Sent-copy server over a connection whose certificate failed platform validation or that never upgraded to TLS
- `Broiler.Mail.Infrastructure.Mail.ImapSentCopyWriter.ImapSentCopyWriter(ICredentialStore)` in `src/Broiler.Mail.Infrastructure/Mail/ImapSentCopyWriter.cs` - Security=High, Spec=none cited, `E11809`, PENDING
  - Falsified if: a client made by the factory this constructor installs accepts a server certificate that fails platform chain validation
- `Broiler.Mail.Infrastructure.Mail.ImapSentCopyWriter.AppendAsync(AccountProfile, MailDraft, CancellationToken)` in `src/Broiler.Mail.Infrastructure/Mail/ImapSentCopyWriter.cs` - Security=High, Spec=ADR-0004, `8AE4A8`, PENDING
  - Falsified if: an APPEND interrupted after it was sent is reported as Failed rather than Unknown
- `Broiler.Mail.Infrastructure.Mail.MessageTextDecoder` in `src/Broiler.Mail.Infrastructure/Mail/MessageTextDecoder.cs` - Security=High, Spec=ADR-0003, `B447E4`, PENDING
  - Falsified if: a decoded body exceeds one of its caps: more than 32,000 text characters, more than 16 images, an image over 1 MiB or more than 2 MiB of images in total
- `Broiler.Mail.Infrastructure.Mail.MessageTextDecoder.MaximumTextCharacters` in `src/Broiler.Mail.Infrastructure/Mail/MessageTextDecoder.cs` - Security=High, Spec=ADR-0003, `0ECAA8`, PENDING
  - Falsified if: a text body longer than 32,000 characters reaches the reading pane in full instead of being cut at this limit and marked truncated
- `Broiler.Mail.Infrastructure.Mail.MessageTextDecoder.DecodeAsync(MailMessageKey, Stream, CancellationToken)` in `src/Broiler.Mail.Infrastructure/Mail/MessageTextDecoder.cs` - Security=High, Spec=ADR-0003, `F04532`, PENDING
  - Falsified if: a message whose multiparts nest more than 32 levels deep is parsed into entities below that depth instead of stopping at the parser's depth limit
- `Broiler.Mail.Infrastructure.Mail.MessageTextDecoder.CompositionHeaders(ParsedMimeMessage)` in `src/Broiler.Mail.Infrastructure/Mail/MessageTextDecoder.cs` - Security=High, Spec=none cited, `9D8023`, PENDING
  - Falsified if: a received Message-ID, References or In-Reply-To value containing CR or LF is copied into the reply composition source
- `Broiler.Mail.Infrastructure.Mail.MessageTextDecoder.Header(string?, string)` in `src/Broiler.Mail.Infrastructure/Mail/MessageTextDecoder.cs` - Security=High, Spec=none cited, `666D03`, PENDING
  - Falsified if: an envelope subject or sender whose 512-character cut falls inside a surrogate pair is returned ending in a lone high surrogate
- `Broiler.Mail.Infrastructure.Mail.MessageTextDecoder.Clean(string, int, bool)` in `src/Broiler.Mail.Infrastructure/Mail/MessageTextDecoder.cs` - Security=High, Spec=none cited, `50B579`, PENDING
  - Falsified if: in single-line mode a CR, LF, TAB or NUL from the input survives into the returned string
- `Broiler.Mail.Infrastructure.Mail.MessageTextDecoder.ExtractHtmlText(string, CancellationToken, int)` in `src/Broiler.Mail.Infrastructure/Mail/MessageTextDecoder.cs` - Security=High, Spec=ADR-0003, `0F4C04`, PENDING
  - Falsified if: an HTML-only message that omits the optional </head> end tag yields no readable text because everything after <head> stays suppressed
- `Broiler.Mail.Infrastructure.Mail.SmtpMailSender` in `src/Broiler.Mail.Infrastructure/Mail/SmtpMailSender.cs` - Security=High, Spec=ADR-0004, `03D79A`, PENDING
  - Falsified if: an SMTP server configured for STARTTLS that does not offer it receives the AUTH password over the unencrypted connection
- `Broiler.Mail.Infrastructure.Mail.SmtpMailSender.SmtpMailSender(ICredentialStore)` in `src/Broiler.Mail.Infrastructure/Mail/SmtpMailSender.cs` - Security=High, Spec=ADR-0004, `F8A1A7`, PENDING
  - Falsified if: the client produced by the public constructor accepts a server certificate that system certificate validation rejects
- `Broiler.Mail.Infrastructure.Mail.SmtpMailSender.SmtpMailSender(ICredentialStore, RemoteCertificateValidationCallback?, TimeSpan)` in `src/Broiler.Mail.Infrastructure/Mail/SmtpMailSender.cs` - Security=High, Spec=none cited, `785B29`, PENDING
  - Falsified if: an assembly other than the component's test project can construct the sender with its own client factory or deadline
- `Broiler.Mail.Infrastructure.Mail.SmtpMailSender.SendAsync(AccountProfile, MailDraft, CancellationToken)` in `src/Broiler.Mail.Infrastructure/Mail/SmtpMailSender.cs` - Security=High, Spec=ADR-0004, `86DC32`, PENDING
  - Falsified if: a disconnect, timeout or cancellation after client.SendAsync has begun is reported as Rejected instead of Unknown
- `Broiler.Mail.Infrastructure.Persistence.ConfigurationJsonContext` in `src/Broiler.Mail.Infrastructure/Persistence/ConfigurationJsonContext.cs` - Security=High, Spec=none cited, `C943A6`, PENDING
  - Falsified if: a configuration file with an unknown property, or an integer where an enum name belongs, deserializes without a JsonException
- `Broiler.Mail.Infrastructure.Persistence.JsonAccountStore` in `src/Broiler.Mail.Infrastructure/Persistence/JsonAccountStore.cs` - Security=High, Spec=ADR-0001, `DFAA50`, PENDING
  - Falsified if: a load or save leaves the accounts file holding more than one profile, or a profile that ConfigurationValidator rejects
- `Broiler.Mail.Infrastructure.Persistence.JsonAccountStore.LoadAsync(CancellationToken)` in `src/Broiler.Mail.Infrastructure/Persistence/JsonAccountStore.cs` - Security=High, Spec=ADR-0001, `13CB12`, PENDING
  - Falsified if: a corrupt or oversized accounts file loads as an empty account list instead of throwing InvalidDataException
- `Broiler.Mail.Infrastructure.Persistence.JsonAccountStore.SaveAsync(AccountProfile, CancellationToken)` in `src/Broiler.Mail.Infrastructure/Persistence/JsonAccountStore.cs` - Security=High, Spec=ADR-0001, `446616`, PENDING
  - Falsified if: saving a profile whose Id differs from the stored account replaces that account instead of throwing
- `Broiler.Mail.Infrastructure.Persistence.JsonAccountStore.RemoveAsync(AccountId, CancellationToken)` in `src/Broiler.Mail.Infrastructure/Persistence/JsonAccountStore.cs` - Security=High, Spec=none cited, `4E1969`, PENDING
  - Falsified if: removing an AccountId that is not stored changes or deletes the stored profile
- `Broiler.Mail.Infrastructure.Persistence.JsonAccountStore.ValidateAccounts(AccountProfile[])` in `src/Broiler.Mail.Infrastructure/Persistence/JsonAccountStore.cs` - Security=High, Spec=ADR-0001, `795E38`, PENDING
  - Falsified if: an accounts file with two profiles, or with a profile that ConfigurationValidator rejects, passes without an exception
- `Broiler.Mail.Infrastructure.Persistence.JsonConfigurationFile<T>` in `src/Broiler.Mail.Infrastructure/Persistence/JsonConfigurationFile.cs` - Security=High, Spec=ADR-0001, `474A5B`, PENDING
  - Falsified if: two overlapping UpdateAsync calls, in one process or two, both apply their change to the same prior state so that one change is lost
- `Broiler.Mail.Infrastructure.Persistence.JsonConfigurationFile.ReadAsync(CancellationToken)` in `src/Broiler.Mail.Infrastructure/Persistence/JsonConfigurationFile.cs` - Security=High, Spec=ADR-0001, `5E5E32`, PENDING
  - Falsified if: an existing file that is corrupt, larger than maximumBytes or of another schema version yields the default value instead of an exception
- `Broiler.Mail.Infrastructure.Persistence.JsonConfigurationFile.UpdateAsync(Func<T, T>, CancellationToken)` in `src/Broiler.Mail.Infrastructure/Persistence/JsonConfigurationFile.cs` - Security=High, Spec=ADR-0001, `407654`, PENDING
  - Falsified if: a failure or cancellation while writing leaves the target file truncated or partly written instead of holding its previous content
- `Broiler.Mail.Infrastructure.Persistence.JsonConfigurationFile.AcquireWriteLockAsync(CancellationToken)` in `src/Broiler.Mail.Infrastructure/Persistence/JsonConfigurationFile.cs` - Security=High, Spec=none cited, `E7E027`, PENDING
  - Falsified if: a lock file held by another writer for more than 3 seconds lets the update proceed without the lock instead of throwing
- `Broiler.Mail.Infrastructure.Persistence.JsonDraftStore` in `src/Broiler.Mail.Infrastructure/Persistence/JsonDraftStore.cs` - Security=High, Spec=none cited, `60FB52`, PENDING
  - Falsified if: a save based on a stale revision overwrites a newer stored draft
- `Broiler.Mail.Infrastructure.Persistence.JsonDraftStore.LoadAsync(CancellationToken)` in `src/Broiler.Mail.Infrastructure/Persistence/JsonDraftStore.cs` - Security=High, Spec=none cited, `BC3C29`, PENDING
  - Falsified if: a corrupt or oversized drafts file loads as an empty store (revision 0, no draft) instead of throwing
- `Broiler.Mail.Infrastructure.Persistence.JsonDraftStore.SaveAsync(long, DraftSnapshot?, CancellationToken)` in `src/Broiler.Mail.Infrastructure/Persistence/JsonDraftStore.cs` - Security=High, Spec=none cited, `760835`, PENDING
  - Falsified if: a save whose expectedRevision differs from the stored revision writes the draft instead of throwing DraftConflictException
- `Broiler.Mail.Infrastructure.Persistence.JsonDraftStore.Validate(DraftStoreState)` in `src/Broiler.Mail.Infrastructure/Persistence/JsonDraftStore.cs` - Security=High, Spec=none cited, `702580`, PENDING
  - Falsified if: a saved draft whose Sent-copy state is Pending while its submission state is not Accepted loads without an exception
- `Broiler.Mail.Infrastructure.Persistence.JsonSettingsStore` in `src/Broiler.Mail.Infrastructure/Persistence/JsonSettingsStore.cs` - Security=High, Spec=ADR-0001, `801CCD`, PENDING
  - Falsified if: settings that ConfigurationValidator rejects are written to or returned from the settings file
- `Broiler.Mail.Infrastructure.Persistence.JsonSettingsStore.LoadAsync(CancellationToken)` in `src/Broiler.Mail.Infrastructure/Persistence/JsonSettingsStore.cs` - Security=High, Spec=ADR-0001, `C2AA06`, PENDING
  - Falsified if: a corrupt or oversized settings file loads as default settings instead of throwing InvalidDataException
- `Broiler.Mail.Infrastructure.Persistence.JsonSettingsStore.SaveAsync(ApplicationSettings, CancellationToken)` in `src/Broiler.Mail.Infrastructure/Persistence/JsonSettingsStore.cs` - Security=High, Spec=ADR-0001, `7B7A4B`, PENDING
  - Falsified if: settings with an undefined theme or a window size outside the validator's range are written to the settings file
- `Broiler.Mail.Infrastructure.Preview.HtmlPreviewPolicy` in `src/Broiler.Mail.Infrastructure/Preview/HtmlPreviewPolicy.cs` - Security=High, Spec=ADR-0005, `824183`, PENDING
  - Falsified if: a sender attribute other than validated passive layout attributes, safe CSS, or a permitted link or image source appears in the preview markup
- `Broiler.Mail.Infrastructure.Preview.HtmlPreviewPolicy.MaximumHtmlCharacters` in `src/Broiler.Mail.Infrastructure/Preview/HtmlPreviewPolicy.cs` - Security=High, Spec=none cited, `F7A59A`, PENDING
  - Falsified if: HTML between 128,001 and 1,280,000 characters is previewed although the component tells the user its preview limit is 128,000 characters
- `Broiler.Mail.Infrastructure.Preview.HtmlPreviewPolicy.AllowedTags` in `src/Broiler.Mail.Infrastructure/Preview/HtmlPreviewPolicy.cs` - Security=High, Spec=ADR-0005, `DE8B1A`, PENDING
  - Falsified if: the set contains a tag that loads a resource, submits a form or embeds active content, such as form, input, link, base, meta, video or object
- `Broiler.Mail.Infrastructure.Preview.HtmlPreviewPolicy.SuppressedTags` in `src/Broiler.Mail.Infrastructure/Preview/HtmlPreviewPolicy.cs` - Security=High, Spec=ADR-0005, `5B8650`, PENDING
  - Falsified if: an <embed> element, which HTML never closes, suppresses every later token so the rest of the message is missing from the preview
- `Broiler.Mail.Infrastructure.Preview.HtmlPreviewPolicy.Create(string)` in `src/Broiler.Mail.Infrastructure/Preview/HtmlPreviewPolicy.cs` - Security=High, Spec=none cited, `B34788`, PENDING
  - Falsified if: the one-argument overload emits an http or https img element instead of the blocked-image placeholder
- `Broiler.Mail.Infrastructure.Preview.HtmlPreviewPolicy.Create(string, IReadOnlyDictionary<string, MailEmbeddedImage>?, bool, bool)` in `src/Broiler.Mail.Infrastructure/Preview/HtmlPreviewPolicy.cs` - Security=High, Spec=ADR-0005, `A93792`, PENDING
  - Falsified if: one cid: image referenced by many img tags is inlined as a full base64 copy each time, so a message within the 2 MiB and 20,000-token limits produces gigabytes of markup
- `Broiler.Mail.Infrastructure.Preview.HtmlPreviewPolicy.TryExternalLink(string?, out Uri?)` in `src/Broiler.Mail.Infrastructure/Preview/HtmlPreviewPolicy.cs` - Security=High, Spec=ADR-0005, `6D2504`, PENDING
  - Falsified if: a value whose scheme is not http or https, or that carries userinfo or a control character, returns true
- `Broiler.Mail.Windows.CompositionRoot` in `src/Broiler.Mail.Windows/CompositionRoot.cs` - Security=High, Spec=none cited, `B958AC`, PENDING
  - Falsified if: the default data directory resolves to a location shared between Windows users instead of the current user's local application data
- `Broiler.Mail.Windows.CompositionRoot.DefaultDataDirectory` in `src/Broiler.Mail.Windows/CompositionRoot.cs` - Security=High, Spec=none cited, `3777B3`, PENDING
  - Falsified if: the returned path lies outside the current user's LocalApplicationData folder
- `Broiler.Mail.Windows.CompositionRoot.CreateApplication(string?)` in `src/Broiler.Mail.Windows/CompositionRoot.cs` - Security=High, Spec=none cited, `24DBD8`, PENDING
  - Falsified if: the accounts, settings or drafts store is given a file outside the data directory passed in
- `Broiler.Mail.Windows.Hosting.WindowsMailWindow` in `src/Broiler.Mail.Windows/Hosting/WindowsMailWindow.cs` - Security=Critical, Spec=none cited, `0A6203`, PENDING
  - Falsified if: a WM_GETMINMAXINFO or WM_DPICHANGED for the render child window reaches WindowsWindowSizing.OnMessage, whose Marshal reads and writes through lParam then act on the wrong window
- `Broiler.Mail.Windows.Hosting.WindowsMailWindow.RunCore()` in `src/Broiler.Mail.Windows/Hosting/WindowsMailWindow.cs` - Security=High, Spec=none cited, `DC0DA0`, PENDING
  - Falsified if: a GetMessage return of -1 is passed to TranslateMessage and DispatchMessage instead of ending the loop with a Win32Exception
- `Broiler.Mail.Windows.Hosting.WindowsMailWindow.OnNativeWindowMessage(nint, uint, nint, nint)` in `src/Broiler.Mail.Windows/Hosting/WindowsMailWindow.cs` - Security=Critical, Spec=none cited, `5BFC39`, PENDING
  - Falsified if: a WM_GETMINMAXINFO or WM_DPICHANGED addressed to a window other than NativeHandle is handed to WindowsWindowSizing.OnMessage, which then writes through that message's lParam
- `Broiler.Mail.Windows.Hosting.WindowsUiHost` in `src/Broiler.Mail.Windows/Hosting/WindowsUiHost.cs` - Security=Critical, Spec=none cited, `1C4409`, PENDING
  - Falsified if: a paste reads clipboard memory past the size GlobalSize reports for a block another process placed there
- `Broiler.Mail.Windows.Hosting.WindowsUiHost.TryGetText(out string)` in `src/Broiler.Mail.Windows/Hosting/WindowsUiHost.cs` - Security=Critical, Spec=none cited, `E01786`, PENDING
  - Falsified if: PtrToStringUni reads more characters than half the GlobalSize of the locked clipboard block, reading past memory another process allocated
- `Broiler.Mail.Windows.Hosting.WindowsUiHost.SetText(string)` in `src/Broiler.Mail.Windows/Hosting/WindowsUiHost.cs` - Security=Critical, Spec=none cited, `A65525`, PENDING
  - Falsified if: the global block passed to SetClipboardData is freed afterwards by the host although the clipboard now owns it
- `Broiler.Mail.Windows.Hosting.WindowsUiHost.PublishCaret(UiTextCaretInfo)` in `src/Broiler.Mail.Windows/Hosting/WindowsUiHost.cs` - Security=High, Spec=none cited, `80EB2A`, PENDING
  - Falsified if: an IMM input context obtained with ImmGetContext is left unreleased when positioning the composition window returns early or throws
- `Broiler.Mail.Windows.Preview.HtmlPreviewWindow` in `src/Broiler.Mail.Windows/Preview/HtmlPreviewWindow.cs` - Security=High, Spec=ADR-0005, `222A47`, PENDING
  - Falsified if: a link click in the preview hands the external browser a URL that is not in the current document's ExternalLinks set
- `Broiler.Mail.Windows.Preview.HtmlPreviewWindow.ImageHttpClient` in `src/Broiler.Mail.Windows/Preview/HtmlPreviewWindow.cs` - Security=High, Spec=ADR-0005, `75D67B`, PENDING
  - Falsified if: a remote image body still arriving 10 seconds after its request started keeps being read, because the client Timeout stops applying once response headers are in
- `Broiler.Mail.Windows.Preview.HtmlPreviewWindow.HtmlPreviewWindow()` in `src/Broiler.Mail.Windows/Preview/HtmlPreviewWindow.cs` - Security=High, Spec=ADR-0005, `AD9575`, PENDING
  - Falsified if: an embedded message image in the preview is decoded by a codec other than those ManagedImageCodecs.CreateCodecs returns, because an earlier registration made Use throw and the exception was swallowed
- `Broiler.Mail.Windows.Preview.HtmlPreviewWindow.HtmlPreviewWindow(HtmlPreviewDocument, string, Action<Uri>, string?, IReadOnlyDictionary<string, MailEmbeddedImage>?, StandardThemeTokens?, string?, PreviewMeasurement?)` in `src/Broiler.Mail.Windows/Preview/HtmlPreviewWindow.cs` - Security=High, Spec=ADR-0005, `0A0FD9`, PENDING
  - Falsified if: an ArgumentException from HtmlPreviewPolicy.Create inside LoadRemoteImagesAsync escapes the async Clicked handler of the Load remote images button and terminates the process
- `Broiler.Mail.Windows.Preview.HtmlPreviewWindow.LoadRemoteImages()` in `src/Broiler.Mail.Windows/Preview/HtmlPreviewWindow.cs` - Security=High, Spec=ADR-0005, `E8D147`, PENDING
  - Falsified if: an exception thrown by LoadRemoteImagesAsync is discarded while the status line already says that remote images were loaded
- `Broiler.Mail.Windows.Preview.HtmlPreviewWindow.LoadRemoteImagesAsync()` in `src/Broiler.Mail.Windows/Preview/HtmlPreviewWindow.cs` - Security=High, Spec=ADR-0005, `32B3C8`, PENDING
  - Falsified if: a remote image response larger than 5,000,000 bytes is read fully into memory before the size check discards it
- `Broiler.Mail.Windows.Preview.HtmlPreviewWindow.OpenLink(string, bool)` in `src/Broiler.Mail.Windows/Preview/HtmlPreviewWindow.cs` - Security=High, Spec=ADR-0005, `DA6972`, PENDING
  - Falsified if: a URL that is absent from the current document's ExternalLinks set, or arrives with userInitiated false, reaches the open-external callback
- `Broiler.Mail.Windows.Preview.HtmlPreviewWindow.RunCore()` in `src/Broiler.Mail.Windows/Preview/HtmlPreviewWindow.cs` - Security=High, Spec=none cited, `BCB653`, PENDING
  - Falsified if: a GetMessage return of -1 is passed to TranslateMessage and DispatchMessage instead of ending the loop with a Win32Exception
- `Broiler.Mail.Windows.Preview.ScrollableHtmlView` in `src/Broiler.Mail.Windows/Preview/ScrollableHtmlView.cs` - Security=High, Spec=none cited, `7F007E`, PENDING
  - Falsified if: a document shown through this view has an http(s) image or stylesheet it names fetched over the network instead of denied
- `Broiler.Mail.Windows.Preview.ScrollableHtmlView.ScrollableHtmlView(string, Func<IBroilerRenderer?>, Action<string>, Func<double>?, Func<string, bool>?, bool, bool)` in `src/Broiler.Mail.Windows/Preview/ScrollableHtmlView.cs` - Security=High, Spec=none cited, `EF8D9F`, PENDING
  - Falsified if: an http(s) image named in the html passed to the constructor is fetched over the network when the view renders
- `Broiler.Mail.Windows.Preview.ScrollableHtmlView.UpdateHtml(string, bool)` in `src/Broiler.Mail.Windows/Preview/ScrollableHtmlView.cs` - Security=High, Spec=none cited, `F2F519`, PENDING
  - Falsified if: an http(s) image named in the html passed to UpdateHtml is fetched over the network when the view next renders
- `Broiler.Mail.Windows.Preview.HtmlViewElement` in `src/Broiler.Mail.Windows/Preview/ScrollableHtmlView.cs` - Security=High, Spec=ADR-0005, `9D4E0E`, PENDING
  - Falsified if: rendering a document whose img src is an http(s) or file: URL sends a request for it instead of the load being denied
- `Broiler.Mail.Windows.Preview.HtmlViewElement.CreateIsolatedContainer(string)` in `src/Broiler.Mail.Windows/Preview/ScrollableHtmlView.cs` - Security=High, Spec=ADR-0005, `C923AD`, PENDING
  - Falsified if: an img whose src is not a data: URL, or a linked stylesheet, is loaded by the container instead of being blocked by the ImageLoad and StylesheetLoad handlers
- `Broiler.Mail.Windows.Preview.HtmlViewElement.HtmlViewElement(string, Func<IBroilerRenderer?>, Action<string>, Func<double>?, Func<string, bool>?, bool)` in `src/Broiler.Mail.Windows/Preview/ScrollableHtmlView.cs` - Security=High, Spec=none cited, `88D9BD`, PENDING
  - Falsified if: an http(s) image named in the html passed to the constructor is fetched over the network when the element renders
- `Broiler.Mail.Windows.Preview.HtmlViewElement.UpdateHtml(string)` in `src/Broiler.Mail.Windows/Preview/ScrollableHtmlView.cs` - Security=High, Spec=none cited, `9EFA01`, PENDING
  - Falsified if: after UpdateHtml a paint or link hit-test runs against the container that UpdateHtml disposed
- `Broiler.Mail.Windows.Preview.HtmlViewElement.OnInput(UiInputEvent)` in `src/Broiler.Mail.Windows/Preview/ScrollableHtmlView.cs` - Security=High, Spec=none cited, `6FEED3`, PENDING
  - Falsified if: the link callback fires for an input other than a left-button release, such as a pointer-down, a right click or a key press over a link
- `Broiler.Mail.Windows.Preview.DenyingRequestTransport` in `src/Broiler.Mail.Windows/Preview/ScrollableHtmlView.cs` - Security=High, Spec=ADR-0005, `B984F4`, PENDING
  - Falsified if: a request the renderer sends through this transport, including one for a file: or loopback URL, is dispatched to the network or the file system
- `Broiler.Mail.Windows.Preview.DenyingRequestTransport.Deny(HttpRequestMessage)` in `src/Broiler.Mail.Windows/Preview/ScrollableHtmlView.cs` - Security=High, Spec=ADR-0005, `5A1C67`, PENDING
  - Falsified if: Deny returns a response whose status is anything other than 403 Forbidden or whose body is not empty
- `Broiler.Mail.Windows.Preview.DenyingRequestTransport.SendAsync(HttpRequestMessage, RequestContext, CancellationToken)` in `src/Broiler.Mail.Windows/Preview/ScrollableHtmlView.cs` - Security=High, Spec=ADR-0005, `D8BAB5`, PENDING
  - Falsified if: SendAsync completes with a response other than the empty 403 that Deny builds
- `Broiler.Mail.Windows.Preview.DenyingRequestTransport.Send(HttpRequestMessage, RequestContext, CancellationToken)` in `src/Broiler.Mail.Windows/Preview/ScrollableHtmlView.cs` - Security=High, Spec=ADR-0005, `EF07AC`, PENDING
  - Falsified if: Send returns a response other than the empty 403 that Deny builds
- `Broiler.Mail.Windows.Program` in `src/Broiler.Mail.Windows/Program.cs` - Security=High, Spec=none cited, `D26BF0`, PENDING
  - Falsified if: a --smoke-test run creates or reads files under the default data directory instead of only a fresh directory under the temp path
- `Broiler.Mail.Windows.Program.Main(string[])` in `src/Broiler.Mail.Windows/Program.cs` - Security=High, Spec=none cited, `D9E590`, PENDING
  - Falsified if: an argument list other than none, --help, a valid --demo option list, --smoke-test or --data-directory with a non-blank path starts the application instead of returning exit code 2
- `Broiler.Mail.Windows.Services.WindowsCredentialStore` in `src/Broiler.Mail.Windows/Services/WindowsCredentialStore.cs` - Security=Critical, Spec=ADR-0002, `1D3EF1`, PENDING
  - Falsified if: ReadAsync returns the password of a stored credential whose UserName differs from the requested key's Binding
- `Broiler.Mail.Windows.Services.WindowsCredentialStore.Generic` in `src/Broiler.Mail.Windows/Services/WindowsCredentialStore.cs` - Security=High, Spec=none cited, `3019E7`, PENDING
  - Falsified if: the value is not CRED_TYPE_GENERIC (1), so the password is saved as a domain credential that Windows itself offers for network sign-in to the target
- `Broiler.Mail.Windows.Services.WindowsCredentialStore.PersistLocalMachine` in `src/Broiler.Mail.Windows/Services/WindowsCredentialStore.cs` - Security=High, Spec=none cited, `2D868A`, PENDING
  - Falsified if: the value is CRED_PERSIST_ENTERPRISE (3) rather than CRED_PERSIST_LOCAL_MACHINE (2), so the saved password roams to other machines with the user's profile
- `Broiler.Mail.Windows.Services.WindowsCredentialStore.NotFound` in `src/Broiler.Mail.Windows/Services/WindowsCredentialStore.cs` - Security=High, Spec=none cited, `E37452`, PENDING
  - Falsified if: the value is not ERROR_NOT_FOUND (1168), so a Win32 failure such as ERROR_ACCESS_DENIED is swallowed as an absent credential by ReadAsync and DeleteAsync
- `Broiler.Mail.Windows.Services.WindowsCredentialStore.MaximumBlobBytes` in `src/Broiler.Mail.Windows/Services/WindowsCredentialStore.cs` - Security=Critical, Spec=none cited, `FC2A69`, PENDING
  - Falsified if: a password longer than 1,280 characters passes the WriteAsync length check because the value exceeds CRED_MAX_CREDENTIAL_BLOB_SIZE (2,560 bytes)
- `Broiler.Mail.Windows.Services.WindowsCredentialStore.ReadAsync(CredentialKey, CancellationToken)` in `src/Broiler.Mail.Windows/Services/WindowsCredentialStore.cs` - Security=Critical, Spec=ADR-0002, `2CA972`, PENDING
  - Falsified if: a stored credential whose BlobSize is odd or larger than 2,560 bytes is decoded with PtrToStringUni instead of raising InvalidDataException
- `Broiler.Mail.Windows.Services.WindowsCredentialStore.WriteAsync(CredentialKey, string, CancellationToken)` in `src/Broiler.Mail.Windows/Services/WindowsCredentialStore.cs` - Security=Critical, Spec=ADR-0002, `D32843`, PENDING
  - Falsified if: the BlobSize handed to CredWrite is larger than the byte length of the unmanaged copy of the secret, so Credential Manager reads past its end
- `Broiler.Mail.Windows.Services.WindowsCredentialStore.DeleteAsync(CredentialKey, CancellationToken)` in `src/Broiler.Mail.Windows/Services/WindowsCredentialStore.cs` - Security=High, Spec=ADR-0002, `9FFB9A`, PENDING
  - Falsified if: a CredDelete failure other than ERROR_NOT_FOUND returns normally, so the caller treats a password that is still stored as forgotten
- `Broiler.Mail.Windows.Services.WindowsCredentialStore.Target(CredentialKey)` in `src/Broiler.Mail.Windows/Services/WindowsCredentialStore.cs` - Security=High, Spec=ADR-0002, `12FF9B`, PENDING
  - Falsified if: two different account and protocol pairs format to the same target name, so saving one slot's password replaces another's
- `Broiler.Mail.Windows.Services.WindowsTextInput` in `src/Broiler.Mail.Windows/Services/WindowsTextInput.cs` - Security=High, Spec=none cited, `4FCA45`, PENDING
  - Falsified if: ImmSetCompositionWindow is handed a form whose layout differs from Win32 COMPOSITIONFORM, so IMM32 reads the caret position from the wrong offsets
- `Broiler.Mail.Windows.Services.WindowsTextInput.PublishCaret(UiTextCaretInfo)` in `src/Broiler.Mail.Windows/Services/WindowsTextInput.cs` - Security=High, Spec=none cited, `2C4E46`, PENDING
  - Falsified if: an input context from ImmGetContext is left unreleased when the scale callback or ImmSetCompositionWindow throws

## 10. What This Record Does Not Say

It is not an approval of the component, and a full table above would not be one either. It
records which declarations somebody stated a decision about, and against which version of
each. It does not record what they read, how long they spent, or whether they were right.

A fingerprint is six hex characters of SHA-256 over a declaration's token texts. It answers
whether a unit changed since a decision was recorded against it. It is not a collision-free
identifier across units and it is not a cryptographic commitment, so it detects a change and
does not resist a forger with commit access.

An assessment is a comment, so changing one moves no fingerprint anywhere, and nothing
mechanical checks that it is right; the check holds its values to their vocabularies and no
further.

364 of the 364 assessed units declare `Origin=AI`. Reading a declaration is the only thing
that makes it read.
