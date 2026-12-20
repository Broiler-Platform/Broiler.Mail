// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   8
// Annotated:        0/8
// Exempt:           3
// Human-reviewed:   0/8
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       8
//
// GENERATED - DO NOT EDIT MANUALLY

namespace Broiler.Mail.Application.ViewModels;

public sealed partial class ComposerViewModel
{
    private bool _warnOnBlankSubject = true;
    private (Guid Draft, string Subject)? _blankSubjectPending;
    private (Guid Draft, string Subject)? _blankSubjectApproved;
    private bool NeedsBlankSubjectConfirmation => _warnOnBlankSubject && CanSend && string.IsNullOrWhiteSpace(Subject);

    public bool ShowsBlankSubjectConfirmation => NeedsBlankSubjectConfirmation &&
        DraftId is { } id && _blankSubjectPending == (id, Subject);

    internal void SetBlankSubjectWarning(bool enabled)
    {
        if (_warnOnBlankSubject == enabled) return;
        _warnOnBlankSubject = enabled;
        ClearBlankSubjectConfirmation();
        Notify();
    }

    internal bool RequestBlankSubjectConfirmation()
    {
        if (!NeedsBlankSubjectConfirmation || DraftId is not { } id || _blankSubjectApproved == (id, Subject)) return false;
        if (_blankSubjectPending != (id, Subject))
        {
            _blankSubjectPending = (id, Subject);
            Notify();
        }
        return true;
    }

    internal void DismissBlankSubjectConfirmation()
    {
        ClearBlankSubjectConfirmation();
        Notify();
    }

    internal bool ApproveBlankSubject()
    {
        if (!ShowsBlankSubjectConfirmation) return false;
        _blankSubjectApproved = _blankSubjectPending;
        _blankSubjectPending = null;
        Notify();
        return true;
    }

    private void ClearBlankSubjectConfirmation() => _blankSubjectPending = _blankSubjectApproved = null;
}
