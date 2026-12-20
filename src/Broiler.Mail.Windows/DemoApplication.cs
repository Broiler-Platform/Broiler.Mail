// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   36
// Annotated:        13/36
// Exempt:           11
// Human-reviewed:   0/36
// IP risk:          Low
// Security risk:    Low
// Criteria:         5/0
// Resource impact:  2/10 max
// Unverified:       36
//
// GENERATED - DO NOT EDIT MANUALLY

using System.Globalization;
using Broiler.Mail.Application;
using Broiler.Mail.Application.Persistence;
using Broiler.Mail.Application.Views;
using Broiler.Mail.Core.Accounts;
using Broiler.Mail.Core.Messages;
using Broiler.Mail.Core.Services;
using Broiler.Mail.Core.Settings;

namespace Broiler.Mail.Windows;

/// <summary>Synthetic UI preview. The saved-workspace scenario uses a temporary cache and originals catalog.</summary>
// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=2; Fingerprint=2673CB
// Hairs-Falsified-If: demo mode opens a network connection, reads the Windows credential store, or reads or writes a configuration file
// Hairs-Human:        PENDING
internal static class DemoApplication
{
    private static readonly DateTimeOffset Newest = new(2026, 9, 28, 10, 0, 0, TimeSpan.FromHours(2));
    private static readonly AccountId DemoAccount = new(new Guid("6d1f3a52-4b8e-4c27-9a3e-1f2b8c7d5e01"));

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=1; Fingerprint=FE81CA
    // Hairs-Falsified-If: the returned application uses a live receiver, sender, credential store or the user's profile
    // Hairs-Human:        PENDING
    public static MailApplication Create(DemoOptions? options = null)
    {
        options ??= new(DemoScenario.Inbox, Interactive: true);
        var store = new DemoStore(options);
        var receiver = new DemoReceiver(options.Scenario, options.Interactive, options.ServerChange);
        var sender = new DemoSender(options.Scenario);
        if (options.Scenario == DemoScenario.SavedWorkspace)
        {
            var fixture = DemoSavedWorkspace.Create(store.Profile, Newest);
            return new(store, store, receiver, sender, store, drafts: fixture.Drafts, cache: fixture.Cache,
                profileLifetime: fixture, sourceExports: fixture.Exports);
        }
        return new(store, store, receiver, sender, store, CreateDrafts(options.Scenario, store.Profile),
            outgoingTester: new DemoOutgoingTester(options.Scenario));
    }

    /// <summary>Dates relative to a fixed moment, zone, and culture, so gallery captures are reproducible.</summary>
    public static MessageDateFormatter CreateDateFormatter() => new(FixedClock.Instance, CultureInfo.GetCultureInfo("en-US"));

    private static IDraftStore CreateDrafts(DemoScenario scenario, AccountProfile profile)
    {
        var drafts = new MemoryDraftStore();
        DraftSnapshot? snapshot = scenario switch
        {
            DemoScenario.LargeDraft => new DraftSnapshot
            {
                Draft = new MailDraft
                {
                    Id = new Guid("0b7c2f4e-8d1a-4e5b-9c3f-2a6d8e1b4c70"), AccountId = profile.Id, FromAddress = profile.EmailAddress,
                    Subject = "Quarterly planning notes — draft for review before the Friday meeting",
                    PlainText = string.Join("\n\n", Enumerable.Range(1, 60).Select(index =>
                        $"Section {index}: A recovered draft keeps its text and recipients. Grüße, naïve café, 東京, and & remain intact.")),
                },
                ToText = "Team <team@example.test>, planning-lead@example.test",
                CcText = "Reviewer One <reviewer.one@example.test>",
                BccText = "archive@example.test",
                State = DraftSubmissionState.Editing,
            },
            DemoScenario.SendUnknown => new DraftSnapshot
            {
                Draft = new MailDraft
                {
                    Id = new Guid("5e9a1c3b-7f2d-4a8e-b6c1-9d4f2e7a3b80"), AccountId = profile.Id, FromAddress = profile.EmailAddress,
                    To = ["team@example.test"], Subject = "Status update", SubmissionDate = Newest,
                    PlainText = "The server connection ended before it confirmed acceptance.",
                },
                ToText = "team@example.test", CcText = "", BccText = "",
                State = DraftSubmissionState.Unknown,
            },
            DemoScenario.DraftConflict or DemoScenario.SendRejected or DemoScenario.DraftInvalid => new DraftSnapshot
            {
                Draft = new MailDraft
                {
                    Id = new Guid("8a3e6b1d-2c7f-4d9a-a5e2-7b1c9f3d6e40"), AccountId = profile.Id, FromAddress = profile.EmailAddress,
                    Subject = "Workshop agenda",
                    PlainText = "Hello team,\n\nthe agenda for Friday is below. Please reply with any changes.\n\nThanks",
                },
                ToText = scenario == DemoScenario.SendRejected ? "former.colleague@example.test" : "team@example.test",
                CcText = "", BccText = "",
                State = DraftSubmissionState.Editing,
            },
            // A recovered record, like send-unknown: the demo sender itself never reports acceptance.
            DemoScenario.SentCopyFailed => new DraftSnapshot
            {
                Draft = new MailDraft
                {
                    Id = new Guid("3f7d9b2e-6a1c-4e8f-b2d5-8c4a1e6f9b30"), AccountId = profile.Id, FromAddress = profile.EmailAddress,
                    To = ["team@example.test"], Subject = "Workshop agenda", SubmissionDate = Newest,
                    PlainText = "Hello team,\n\nthe agenda for Friday is below.",
                },
                ToText = "team@example.test", CcText = "", BccText = "",
                State = DraftSubmissionState.Accepted,
                SentCopy = SentCopyState.Failed, SentCopyFolder = "Sent",
            },
            _ => null,
        };
        if (snapshot is not null) drafts.SaveAsync(0, snapshot).GetAwaiter().GetResult();
        return scenario == DemoScenario.DraftConflict ? new ConflictingDraftStore(drafts) : drafts;
    }

    /// <summary>Loads the recovered draft, then refuses every save as if another instance had written it.</summary>
    private sealed class ConflictingDraftStore(MemoryDraftStore inner) : IDraftStore
    {
        public bool IsPersistent => true;
        public Task<DraftStoreState> LoadAsync(CancellationToken cancellationToken = default) => inner.LoadAsync(cancellationToken);
        public Task<DraftStoreState> SaveAsync(long expectedRevision, DraftSnapshot? draft, CancellationToken cancellationToken = default) =>
            Task.FromException<DraftStoreState>(new DraftConflictException());
    }

    private sealed class FixedClock : TimeProvider
    {
        public static FixedClock Instance { get; } = new();
        private static readonly TimeZoneInfo Zone = TimeZoneInfo.CreateCustomTimeZone("Broiler demo", TimeSpan.FromHours(2), "Broiler demo", "Broiler demo");
        public override DateTimeOffset GetUtcNow() => Newest.AddHours(2).ToUniversalTime();
        public override TimeZoneInfo LocalTimeZone => Zone;
    }

    // Hairs-AI:           Origin=AI; IP=None; Security=Low; Resources=1; Fingerprint=37BD7B
    // Hairs-Human:        PENDING
    private sealed class DemoSender(DemoScenario scenario) : IMailSender
    {
        // Only the rejected-send fixture offers Send; its synthetic server refuses the recipient.
        public bool IsAvailable => scenario == DemoScenario.SendRejected;
        // Hairs-AI:           Origin=AI; IP=None; Security=Low; Resources=1; Fingerprint=EDABFE
        // Hairs-Falsified-If: a demo send returns Accepted or Unknown, so a draft is marked sent although nothing was submitted
        // Hairs-Human:        PENDING
        public Task<SendResult> SendAsync(AccountProfile account, MailDraft draft, CancellationToken cancellationToken = default) =>
            Task.FromResult(new SendResult(SubmissionStatus.Rejected, scenario == DemoScenario.SendRejected
                ? "The demo server refused the recipient: 550 5.1.1 former.colleague@example.test mailbox unavailable."
                : "Demo mode never sends mail."));
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=1; Fingerprint=108CBA
    // Hairs-Human:        PENDING
    private sealed class DemoStore(DemoOptions options) : IAccountStore, ISettingsStore, ICredentialStore
    {
        private AccountProfile _profile = FixtureProfile(options.Scenario);
        // The SMTP sign-in fixtures show an SMTP password as saved, for their own outgoing server only.
        private readonly CredentialKey? _savedSmtpPassword = options.Scenario is DemoScenario.SmtpTestFailed or DemoScenario.SmtpTestPassed
            ? CredentialKey.For(FixtureProfile(options.Scenario), MailProtocol.Smtp) : null;
        private static AccountProfile FixtureProfile(DemoScenario scenario) => new()
        {
            Id = DemoAccount, DisplayName = "Demo inbox", EmailAddress = "reader@example.test",
            IncomingServer = new() { Host = "imap.example.test", Port = 993, UserName = "reader" },
            // The send fixtures need outgoing mail and a Sent folder to describe their outcomes; the SMTP test
            // fixtures need outgoing mail only.
            OutgoingServer = scenario is DemoScenario.SendRejected or DemoScenario.SentCopyFailed
                ? new() { Host = "smtp.example.test", Port = 465, UserName = "reader" }
                : scenario is DemoScenario.SmtpTestFailed or DemoScenario.SmtpTestPassed
                ? new() { Host = "smtp.example.test", Port = 587, UserName = "reader", Security = TransportSecurity.StartTls } : null,
            SentCopyMode = scenario is DemoScenario.SendRejected or DemoScenario.SentCopyFailed ? SentCopyMode.AppendToFolder : SentCopyMode.NotConfigured,
            SentFolder = scenario is DemoScenario.SendRejected or DemoScenario.SentCopyFailed ? "Sent" : null,
        };
        private ApplicationSettings _settings = new() { Theme = options.Theme, WindowWidth = options.Width, WindowHeight = options.Height };
        public AccountProfile Profile => _profile;
        // Hairs-AI:           Origin=AI; IP=None; Security=Low; Resources=1; Fingerprint=BC503C
        // Hairs-Human:        PENDING
        public Task<IReadOnlyList<AccountProfile>> LoadAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<AccountProfile>>([_profile]);
        // Hairs-AI:           Origin=AI; IP=None; Security=Low; Resources=0; Fingerprint=3A9CDB
        // Hairs-Human:        PENDING
        public Task SaveAsync(AccountProfile profile, CancellationToken cancellationToken = default) { _profile = profile; return Task.CompletedTask; }
        public Task RemoveAsync(AccountId accountId, CancellationToken cancellationToken = default) => throw new InvalidOperationException("Account removal is not available in version 1.");
        // Hairs-AI:           Origin=AI; IP=None; Security=Low; Resources=1; Fingerprint=45FDAE
        // Hairs-Human:        PENDING
        Task<ApplicationSettings> ISettingsStore.LoadAsync(CancellationToken cancellationToken) => Task.FromResult(_settings);
        // Hairs-AI:           Origin=AI; IP=None; Security=Low; Resources=0; Fingerprint=E13BA4
        // Hairs-Human:        PENDING
        public Task SaveAsync(ApplicationSettings settings, CancellationToken cancellationToken = default)
        {
            if (options.Scenario == DemoScenario.SaveError) throw new IOException("The demo settings file is read-only.");
            _settings = settings;
            if (options.Scenario == DemoScenario.ThemeSettings)
                Console.WriteLine($"Synthetic Settings saved theme: {settings.Theme}");
            return Task.CompletedTask;
        }
        // Hairs-AI:           Origin=AI; IP=None; Security=Low; Resources=1; Fingerprint=15E384
        // Hairs-Falsified-If: a credential lookup in demo mode returns a non-null secret
        // Hairs-Human:        PENDING
        public Task<string?> ReadAsync(CredentialKey key, CancellationToken cancellationToken = default) => Task.FromResult<string?>(null);
        // Presence only: no secret exists, so no lookup returns one, and the demo tester and sender never read one.
        public Task<bool> ContainsAsync(CredentialKey key, CancellationToken cancellationToken = default) => Task.FromResult(key == _savedSmtpPassword);
        public Task WriteAsync(CredentialKey key, string secret, CancellationToken cancellationToken = default) => throw new InvalidOperationException("Demo mode does not store passwords. Restart without --demo to configure an account.");
        public Task DeleteAsync(CredentialKey key, CancellationToken cancellationToken = default) => throw new InvalidOperationException("Demo mode does not access saved passwords.");
    }

    /// <summary>Answers the SMTP sign-in test synthetically; it never opens a connection or reads a credential.</summary>
    private sealed class DemoOutgoingTester(DemoScenario scenario) : IOutgoingConnectionTester
    {
        public Task TestConnectionAsync(AccountProfile account, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return scenario switch
            {
                DemoScenario.SmtpTestPassed => Task.CompletedTask,
                DemoScenario.SmtpTestFailed => Task.FromException(new MailConnectionException(
                    "The demo SMTP server rejected the sign-in. Check the SMTP username and password, then test again.", MailConnectionFailure.AuthenticationRejected)),
                _ => Task.FromException(new MailConnectionException(
                    "Demo mode does not connect to a server. Restart without --demo to test an account.", MailConnectionFailure.Setup)),
            };
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=2; Fingerprint=7B92C8
    // Hairs-Human:        PENDING
    private sealed class DemoReceiver(DemoScenario scenario, bool interactive, DemoServerChange change) : IMailReceiver
    {
        private const string LongSender = "Maximilian Alexander von Langenstein-Habsburg <maximilian.alexander.von.langenstein-habsburg.office@subdomain.example.test>";
        private const string LongSubject = "Re: Fwd: Agenda, travel arrangements, accessibility requirements, and the revised budget spreadsheet for the cross-team planning workshop in Zürich";
        private int _receives;
        // Only the new-mail fixture's server changes between receives; the others stay as recorded.
        private readonly DemoMailbox? _mailbox = scenario == DemoScenario.NewMail ? new(change) : null;

        // The large inbox holds more than a session loads, so its fixture ends at the session limit with older mail left.
        private int Total => scenario switch { DemoScenario.Empty => 0, DemoScenario.LargeInbox => 600, _ => 55 };
        // The interactive demo shows its busy states; gallery fixtures settle immediately.
        private TimeSpan Latency(int milliseconds) => interactive ? TimeSpan.FromMilliseconds(milliseconds) : TimeSpan.Zero;
        private string Subject(uint uid) => uid > DemoMailbox.InitialCount && scenario == DemoScenario.NewMail ? $"New message {uid}"
            : uid == 55 ? (scenario == DemoScenario.LongMessage ? LongSubject : "Welcome to Broiler.Mail")
            : uid == 54 ? (scenario == DemoScenario.LongHtml ? "Long HTML newsletter" : "HTML-only mail — text preview")
            : uid == 53 && scenario == DemoScenario.LongHtml ? "Short HTML note" : $"Sample message {uid}";

        /// <summary>
        /// Message 54 is taller than the preview's render budget, with a link in every section, so the
        /// shortened-preview notice and long link lists can be checked; message 53 is a short HTML note.
        /// </summary>
        private static MailMessageBody LongHtmlBody(MailMessageKey message, MailCompositionSource composition)
        {
            if (message.Uid == 53)
                return new(message, "A short HTML note.\n\nIts preview replaces the long newsletter's.",
                    "<h1>Short note</h1><p>Its preview replaces the long newsletter's. See <a href=\"https://example.test/note\">the note page</a>.</p>")
                { IsHtmlFallback = true, Composition = composition };
            var sections = Enumerable.Range(1, 400).Select(index =>
                $"<h2>Section {index}</h2><p>Section {index} of a newsletter long enough to pass the preview's render budget. " +
                $"Grüße, café, and &amp; stay readable. <a href=\"https://example.test/section/{index}\">Read section {index}</a></p>");
            string text = string.Join("\n\n", Enumerable.Range(1, 400).Select(index => $"Section {index}\n\nSection {index} of a newsletter long enough to pass the preview's render budget."));
            return new(message, text, "<h1>Long newsletter</h1>" + string.Concat(sections)) { IsHtmlFallback = true, Composition = composition };
        }

        public async Task TestConnectionAsync(AccountProfile account, CancellationToken cancellationToken = default)
        {
            // The canceled-test fixture waits for its cancellation, like a server that has not answered yet.
            if (scenario == DemoScenario.TestCanceled) await Task.Delay(Timeout.Infinite, cancellationToken);
            throw new MailConnectionException("Demo mode does not connect to a server. Restart without --demo to test an account.");
        }

        // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=2; Fingerprint=6AF2AE
        // Hairs-Falsified-If: following the returned cursor repeats or skips a synthetic message
        // Hairs-Human:        PENDING
        public async Task<MailInboxPage> GetInboxAsync(AccountProfile account, int maximumCount, MailInboxCursor? older = null, CancellationToken cancellationToken = default)
        {
            await Task.Delay(Latency(500), cancellationToken);
            // The first newest-page fetch succeeds so the failed refresh is shown over retained content.
            if (scenario == DemoScenario.ReceiveError && older is null && Interlocked.Increment(ref _receives) > 1)
                throw new MailConnectionException("The demo server did not respond. Check the connection, then retry.");
            // The canceled refresh waits for its cancellation, like a server that has not answered yet.
            if (scenario == DemoScenario.ReceiveCanceled && older is null && Interlocked.Increment(ref _receives) > 1)
                await Task.Delay(Timeout.Infinite, cancellationToken);
            if (scenario == DemoScenario.LoadError && older is not null)
                throw new MailConnectionException("The demo server did not respond while loading older messages. Check the connection, then retry.");
            // Dates follow the UID, so rows that were already listed keep their dates while mail arrives.
            if (_mailbox is not null)
                return _mailbox.GetInbox(account.Id, maximumCount, older, (key, isRead) => new MailMessageSummary
                {
                    Key = key, Sender = "Broiler team <hello@example.test>", Subject = Subject(key.Uid),
                    ReceivedAt = Newest.AddMinutes((int)key.Uid - (int)DemoMailbox.InitialCount), IsRead = isRead,
                });
            int total = Total;
            if (total == 0) return new([], null);
            int end = older?.NextIndex ?? total - 1;
            int start = Math.Max(0, end - maximumCount + 1);
            var messages = Enumerable.Range(start + 1, end - start + 1).Reverse().Select(uid => new MailMessageSummary
            {
                Key = new(account.Id, "INBOX", 1, (uint)uid),
                Sender = uid == 55 && scenario == DemoScenario.LongMessage ? LongSender : "Broiler team <hello@example.test>",
                Subject = Subject((uint)uid),
                // Spread a large inbox over several days so rows show times, dates, and older years.
                ReceivedAt = Newest.AddMinutes((uid - total) * (total > 55 ? 180 : 1)),
                // The large inbox counts from its newest row, so its rows keep the read states they had
                // when it held 500 messages: every third, starting with the third.
                IsRead = (scenario == DemoScenario.LargeInbox ? total - uid + 1 : uid) % 3 == 0,
            }).ToArray();
            return new(messages, start == 0 ? null : new(account.Id, 1, (uint)total + 1, total, start - 1));
        }

        // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=2; Fingerprint=1A961A
        // Hairs-Human:        PENDING
        public async Task<MailMessageBody> GetBodyAsync(AccountProfile account, MailMessageKey message, CancellationToken cancellationToken = default)
        {
            await Task.Delay(Latency(300), cancellationToken);
            if (scenario == DemoScenario.BodyError && message.Uid == 55)
                throw new MailConnectionException("The demo server closed the connection while sending this message.");
            if (_mailbox is not null)
            {
                if (!_mailbox.Contains(message)) throw new MailConnectionException("This message is no longer on the demo server. Receive mail to update the inbox.");
                _mailbox.Opened(message);
            }
            var composition = new MailCompositionSource
            {
                From = ["hello@example.test"], To = [account.EmailAddress],
                Subject = Subject(message.Uid),
                MessageId = $"demo-{message.Uid}@example.test",
            };
            if (scenario == DemoScenario.LongHtml && message.Uid is 53 or 54)
                return LongHtmlBody(message, composition);
            if (message.Uid == 54)
            {
                var embedded = new Dictionary<string, MailEmbeddedImage>(StringComparer.OrdinalIgnoreCase)
                {
                    ["demo-logo@example.test"] = new MailEmbeddedImage(
                        "demo-logo@example.test",
                        "image/png",
                        Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg=="))
                };
                // A table, and an address too long to wrap: zoomed in, the table reflows and the address
                // scrolls sideways.
                return new(message, "Hello & welcome!\n\nThis sample demonstrates the labeled text fallback for HTML-only mail.\n\nChoose HTML in the reader to view formatted HTML.",
                    "<h1>Hello &amp; welcome!</h1><p>This sample demonstrates the <b>HTML reading mode</b> with isolated rendering.</p><p><img src=\"cid:demo-logo@example.test\" alt=\"Demo dot\"></p><p>Links like <a href=\"https://example.test\">example.test</a> open in your default browser.</p>" +
                    "<h2>This week</h2><table><tr><th>Day</th><th>Session</th><th>Room</th></tr><tr><td>Monday</td><td>Keyboard and screen readers</td><td>North hall</td></tr>" +
                    "<tr><td>Wednesday</td><td>Text size and zoom</td><td>South hall</td></tr></table>" +
                    "<p>Full programme: <a href=\"https://example.test/newsletters/2026/october/programme_and_rooms_for_the_week\">https://example.test/newsletters/2026/october/programme_and_rooms_for_the_week</a></p>" +
                    (scenario == DemoScenario.HtmlOnly ? "<img src=\"https://example.test/fixture-image.png\" alt=\"Blocked fixture image\">" : ""))
                {
                    IsHtmlFallback = true,
                    Composition = composition,
                    EmbeddedImages = embedded,
                    Attachments = scenario == DemoScenario.HtmlOnly ? [new(2, "Fixture.pdf", "application/pdf", 1024)] : null,
                };
            }
            if (scenario == DemoScenario.LongMessage && message.Uid == 55)
            {
                return new(message, "Long lines, unbroken addresses, and mixed scripts must wrap without clipping.\n\n" +
                    "Unbroken: https://example.test/a/very/long/path/without/any/natural/break/opportunities/whatsoever/index.html\n\n" +
                    "Deutsch: Größenänderung und Donaudampfschifffahrtsgesellschaftskapitän.\n" +
                    "日本語: 長いメッセージの折り返しを確認します。\n" +
                    "العربية: هذا نص تجريبي من اليمين إلى اليسار.\n" +
                    "עברית: טקסט לדוגמה מימין לשמאל.\n" +
                    "Surrogate pairs: 📬 ✉️ 👩🏽‍💻\n\n" +
                    string.Join("\n\n", Enumerable.Range(1, 20).Select(index => $"Paragraph {index}: {LongSubject}.")))
                { Composition = composition };
            }
            return new(message, "Welcome to Broiler.Mail version 1.\n\nThis is a synthetic message. Demo mode never accesses your account, saved password, or network.\n\nUse Receive mail, Load older, and select a message.\n\nKeyboard: Tab / Shift+Tab moves focus, F10 opens the menu; Ctrl+1 returns to Inbox and Ctrl+2 to Ctrl+4 open dialogs, F5 receives, Ctrl+R replies, and Escape goes back or cancels. Settings lists every shortcut.\n\n" +
                string.Join("\n\n", Enumerable.Range(1, 35).Select(index => $"Paragraph {index}: The reading pane wraps and scrolls. Grüße, café, and literal ampersands & remain readable."))) { Composition = composition };
        }
    }
}
