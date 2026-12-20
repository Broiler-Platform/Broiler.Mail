// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   13
// Annotated:        0/13
// Exempt:           7
// Human-reviewed:   0/13
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       13
//
// GENERATED - DO NOT EDIT MANUALLY

using System.Text;
using Broiler.Graphics.Geometry;
using Broiler.Graphics.RenderList;
using Broiler.Mail.Application;
using Broiler.Mail.Application.Preview;
using Broiler.Mail.Application.Views;
using Broiler.Mail.Core.Accounts;
using Broiler.Mail.Core.Messages;
using Broiler.Mail.Core.Services;
using Broiler.Mail.Infrastructure.Persistence;
using Broiler.UI;
using Broiler.UI.Standard;

namespace Broiler.Mail.Windows.Hosting;

internal static class SavedOriginalLibrarySmokeCheck
{
    internal static async Task RunAsync(string directory,AccountProfile account)
    {
        using var profile=MailProfile.Open(directory);var cache=profile.OpenCache();var storage=new ProfileStorageService(profile,cache);var exports=new FileMessageSourceExports(directory,storage);var key=new MailMessageKey(account.Id,"Archive",9,1);
        byte[] original=Encoding.ASCII.GetBytes("Subject: Native library\r\nContent-Type: multipart/mixed; boundary=x\r\n\r\n--x\r\nContent-Type: text/plain\r\n\r\nSaved body\r\n--x\r\nContent-Type: application/octet-stream\r\nContent-Disposition: attachment; filename=fixture.bin\r\nContent-Transfer-Encoding: base64\r\n\r\nAP+ADQoq\r\n--x--\r\n");
        await exports.SaveAsync(new(key,original));await exports.SaveAsync(new(key with{AccountId=AccountId.New()},original));
        var cleaned=await new ProfileStorageService(profile,cache).ClearDownloadedMailAsync(directory+"-backup");
        if(File.Exists(Path.Combine(cleaned.BackupDirectory,"source-export-catalog.json")) || (await new FileMessageSourceExports(directory).ListAccountExportsAsync(account.Id)).Count!=1)throw new InvalidOperationException("Published account catalog cleanup/backup boundary failed.");
        var accounts=new JsonAccountCollectionStore(directory);await accounts.SaveAndSelectAsync(account with{IsEnabled=false});
        using var application=new MailApplication(accounts,new JsonSettingsStore(profile.SettingsPath),new Receiver(),new Sender(),new Credentials(),sourceExports:new FileMessageSourceExports(directory,storage));
        await application.InitializeAsync();
        var dispatcher = new StandardQueuedUiDispatcher();
        var model = application.CreateViewModel(dispatcher);
        using var shell = new MailShellView(model);
        using var session = new StandardUiSessionBuilder().WithDispatcher(dispatcher).Build(new Host());
        shell.Attach(session);

        void Complete(Task task)
        {
            // Keep each UI operation and its queued commits on the current thread. The fixture
            // has no native message loop to pump the dispatcher for us.
            var completed = task.WaitAsync(TimeSpan.FromSeconds(15));
            while (!completed.IsCompleted)
            {
                dispatcher.Drain();
                Task.WhenAny(completed, Task.Delay(1)).GetAwaiter().GetResult();
            }
            completed.GetAwaiter().GetResult();
            dispatcher.Drain();
            session.RenderFrame();
        }
        if(!shell.CreateKeyboardNavigation(session).Execute(MailCommand.SavedOriginals) || shell.ActiveViewId!="originals")throw new InvalidOperationException("Published Saved originals navigation failed.");
        var library = shell.SavedOriginals;
        Complete(library.LoadTask);
        if (shell.ActiveDialog is not null || model.Inbox.Body is not null || model.Inbox.Messages.Count != 0 ||
            library.Exports.Count != 1 || library.Exports[0].Export.Key != key)
            throw new InvalidOperationException("Published library did not load the owning account's receipts inline.");
        Complete(library.VerifyAsync(library.Exports[0]));var inspection=All(library).OfType<MessageSourceInspection>().Single();if(inspection.IsPreviewVisible)throw new InvalidOperationException("Published library preview opened automatically.");Complete(inspection.ReadPreviewAsync());
        var attachments=All(library).OfType<MessageAttachmentActions>().Single();Complete(attachments.ListAsync());if(attachments.Attachments.Count!=1)throw new InvalidOperationException("Published library attachment inventory failed.");Complete(attachments.SaveAsync(attachments.Attachments[0]));session.RenderFrame();
        if(!inspection.IsPreviewVisible || !File.ReadAllBytes(Directory.GetFiles(exports.AttachmentDirectory).Single()).AsSpan().SequenceEqual(new byte[]{0,255,128,13,10,42}) || model.Inbox.Body is not null)throw new InvalidOperationException("Published library changed source/attachment bytes or required an inbox body.");
        string input = directory + "-local.eml"; Complete(File.WriteAllBytesAsync(input, original));
        var local = library.LocalImports;
        Complete(local.LoadTask);
        if (local.Imports.Count != 0 || local.PreviewText.Length != 0)
            throw new InvalidOperationException("Published local inventory unexpectedly opened a file.");
        Complete(local.OpenFileAsync(input));
        if (!local.PreviewText.Contains("Saved body")) throw new InvalidOperationException("Published local .eml opening failed.");
        Complete(local.DecodeAsync());
        if (!local.PreviewText.Contains("Subject: Native library") || !local.PreviewText.Contains("Saved body")) throw new InvalidOperationException("Published standalone MIME decoding failed.");
        local.ShowSource(); local.ShowSource();
        if (All(local).OfType<Broiler.Mail.Application.Preview.ScrollableMessageText>().Count() != 1 || !local.PreviewText.Contains("Content-Type:")) throw new InvalidOperationException("Published source/text switching retained duplicate previews.");
        Complete(local.ImportOpenedAsync()); Complete(local.ListAsync());
        var imported = local.Imports.Single(); Complete(local.ReadAsync(imported)); session.RenderFrame();
        if (imported.AccountId != account.Id || !(exports.ReadImportAsync(imported).GetAwaiter().GetResult()).Bytes.AsSpan().SequenceEqual(original))
            throw new InvalidOperationException("Published local-original identity or byte fidelity failed.");
        var importBackup = new ProfileStorageService(profile, cache).ClearDownloadedMailAsync(directory + "-import-backup").GetAwaiter().GetResult();
        string restored = new ProfileStorageService(profile, cache).RestoreBackupAsync(importBackup.BackupDirectory, directory + "-import-restored").GetAwaiter().GetResult();
        if (!(new JsonLocalMessageOriginals(restored).ReadImportAsync(imported).GetAwaiter().GetResult()).Bytes.AsSpan().SequenceEqual(original))
            throw new InvalidOperationException("Published local-original backup/restore failed.");
        string copy = directory + "-local-copy.eml";
        Complete(local.ExportAsync(imported, copy));
        if (!File.ReadAllBytes(copy).AsSpan().SequenceEqual(original)) throw new InvalidOperationException("Published local original export changed bytes.");
        local.RequestRemoval(imported); local.Keep();
        if ((exports.ListImportsAsync(account.Id).GetAwaiter().GetResult()).Count != 1) throw new InvalidOperationException("Published Keep deleted an import.");
        local.RequestRemoval(imported); Complete(local.ConfirmRemovalAsync()); session.RenderFrame();
        if ((exports.ListImportsAsync(account.Id).GetAwaiter().GetResult()).Count != 0 || !local.PreviewText.Contains("Verified recovery backup") || !File.ReadAllBytes(input).AsSpan().SequenceEqual(original))
            throw new InvalidOperationException("Published recovery-backed import removal failed.");
        string removalBackup = Directory.GetDirectories(Path.Combine(directory,"backups"),"before-local-original-removal-*").Single();
        string removalRestored = storage.RestoreBackupAsync(removalBackup, directory + "-removal-restored").GetAwaiter().GetResult();
        if (!(new JsonLocalMessageOriginals(removalRestored).ReadImportAsync(imported).GetAwaiter().GetResult()).Bytes.AsSpan().SequenceEqual(original))
            throw new InvalidOperationException("Published removed import did not restore exactly.");
        // UX-M2: a 12 MiB .eml opens decoded by default and its raw source stays one toggle away; one byte more is refused.
        string large = directory + "-large.eml"; byte[] largeOriginal = LargeOriginal(IStreamingMessageSourceExports.MaximumBytes);
        Complete(File.WriteAllBytesAsync(large, largeOriginal)); Complete(local.OpenFileAsync(large)); session.RenderFrame();
        if (!local.ShowsDecoded || !local.PreviewText.Contains("Subject: Native twelve MiB") || !local.PreviewText.Contains("Large saved body"))
            throw new InvalidOperationException("Published 12 MiB .eml did not open decoded.");
        local.ShowSource();
        if (local.ShowsDecoded || !local.PreviewText.Contains("Content-Disposition: attachment"))
            throw new InvalidOperationException("Published 12 MiB .eml raw source toggle failed.");
        Complete(File.WriteAllBytesAsync(large, [.. largeOriginal, (byte)'\n'])); Complete(local.OpenFileAsync(large));
        if (!local.Status.Contains("12 MiB") || !File.ReadAllBytes(input).AsSpan().SequenceEqual(original))
            throw new InvalidOperationException("Published .eml over 12 MiB was not refused.");
        shell.ShowView("inbox");
        shell.ShowView("originals");
        if (shell.ActiveDialog is not null || library.Exports.Count != 1 ||
            !All(library).OfType<MessageSourceInspection>().Any())
            throw new InvalidOperationException("Published library did not preserve its local state across workspace changes.");
    }
    /// <summary>An .eml of exactly <paramref name="total"/> octets: a short text part and one base64 attachment.</summary>
    private static byte[] LargeOriginal(int total)
    {
        const string head = "Subject: Native twelve MiB\r\nMIME-Version: 1.0\r\nContent-Type: multipart/mixed; boundary=x\r\n\r\n--x\r\nContent-Type: text/plain\r\n\r\nLarge saved body\r\n";
        const string part = "--x\r\nContent-Type: application/octet-stream\r\nContent-Disposition: attachment; filename=large.bin\r\nContent-Transfer-Encoding: base64\r\n\r\n";
        const string tail = "--x--\r\n";
        // Whole lines of 76 base64 characters, and a filler line in the text part takes up the rest.
        int lines = (total - head.Length - part.Length - tail.Length - 100) / 78;
        int filler = total - head.Length - part.Length - tail.Length - lines * 78;
        var text = new StringBuilder(total).Append(head).Append('.', filler - 2).Append("\r\n").Append(part);
        for (int line = 0; line < lines; line++) text.Append('A', 76).Append("\r\n");
        return Encoding.ASCII.GetBytes(text.Append(tail).ToString());
    }
    private static IEnumerable<UiElement> All(UiElement root){yield return root;foreach(var child in root.Children)foreach(var nested in All(child))yield return nested;}
    private sealed class Receiver:IMailReceiver
    {
        public Task TestConnectionAsync(AccountProfile account,CancellationToken token=default)=>throw new InvalidOperationException("No network in library fixture.");
        public Task<MailInboxPage> GetInboxAsync(AccountProfile account,int count,MailInboxCursor? older=null,CancellationToken cancellationToken=default)=>throw new InvalidOperationException("No receive in library fixture.");
        public Task<MailMessageBody> GetBodyAsync(AccountProfile account,MailMessageKey key,CancellationToken token=default)=>throw new InvalidOperationException("No body fetch in library fixture.");
    }
    private sealed class Sender:IMailSender{public Task<SendResult> SendAsync(AccountProfile account,MailDraft draft,CancellationToken token=default)=>throw new InvalidOperationException("No send in library fixture.");}
    private sealed class Credentials:ICredentialStore
    {
        public Task<string?> ReadAsync(CredentialKey key,CancellationToken token=default)=>Task.FromResult<string?>(null);
        public Task WriteAsync(CredentialKey key,string value,CancellationToken token=default)=>throw new InvalidOperationException("No credential write in library fixture.");
        public Task DeleteAsync(CredentialKey key,CancellationToken token=default)=>throw new InvalidOperationException("No credential deletion in library fixture.");
    }
    private sealed class Host:IUiHost{public BSize ViewportSize=>new(1100,720);public double Scale=>1;public BRenderList CreateRenderList(int capacity=0)=>new(capacity);public void Invalidate(UiInvalidation value){}public void Present(BRenderList value){}}
}
