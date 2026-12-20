using Android.App;
using Android.Content;
using Android.Provider;
using Broiler.Mail.Core.Services;
using DocumentUri = global::Android.Net.Uri;

namespace Broiler.Mail.Android;

internal sealed class AndroidFilePicker(Activity activity) : IMailFilePicker, IDisposable
{
    private TaskCompletionSource<DocumentUri?>? _pending;
    private int _requestCode = 4100;
    private bool _disposed;

    public MailFilePickerCapabilities Capabilities => MailFilePickerCapabilities.OpenFile |
        MailFilePickerCapabilities.SaveFile | MailFilePickerCapabilities.PickDirectory;

    public Task<MailFilePick<IMailReadableFile>> PickOpenFileAsync(MailFileRequest request, CancellationToken token = default) =>
        PickAsync<IMailReadableFile>(Intent.ActionOpenDocument, request, (resolver, uri) => new Readable(resolver, uri), token);

    public Task<MailFilePick<IMailWritableFile>> PickSaveFileAsync(MailFileRequest request, CancellationToken token = default) =>
        PickAsync<IMailWritableFile>(Intent.ActionCreateDocument, request, (resolver, uri) => new Writable(resolver, uri, ScratchDirectory), token);

    public Task<MailFilePick<IMailPickedDirectory>> PickDirectoryAsync(MailFileRequest request, CancellationToken token = default) =>
        PickAsync<IMailPickedDirectory>(Intent.ActionOpenDocumentTree, request, (resolver, uri) => new Folder(resolver, uri, ScratchDirectory), token);

    private string ScratchDirectory => activity.CacheDir?.AbsolutePath ?? throw new IOException("Private temporary storage is unavailable.");

    private async Task<MailFilePick<T>> PickAsync<T>(string action, MailFileRequest request,
        Func<ContentResolver, DocumentUri, T> makeHandle, CancellationToken token) where T : class
    {
        ArgumentNullException.ThrowIfNull(request);
        if (token.IsCancellationRequested) return MailFilePick<T>.Canceled;
        if (_disposed || _pending is not null || activity.ContentResolver is not { } resolver)
            return MailFilePick<T>.Unavailable("The Android document picker is busy or unavailable.");
        using var intent = new Intent(action);
        if (action != Intent.ActionOpenDocumentTree)
        {
            intent.AddCategory(Intent.CategoryOpenable);
            intent.SetType(action == Intent.ActionCreateDocument && request.SuggestedFileName?.EndsWith(".eml", StringComparison.OrdinalIgnoreCase) == true
                ? "message/rfc822" : action == Intent.ActionCreateDocument ? "application/octet-stream" : "*/*");
            if (action == Intent.ActionCreateDocument && request.SuggestedFileName is { } name) intent.PutExtra(Intent.ExtraTitle, name);
        }
        var pending = _pending = new(TaskCreationOptions.RunContinuationsAsynchronously);
        int code = _requestCode = _requestCode == 60000 ? 4100 : _requestCode + 1;
        try
        {
            activity.StartActivityForResult(intent, code);
            using var registration = token.Register(() => activity.RunOnUiThread(() =>
            {
                if (_pending != pending || pending.Task.IsCompleted) return;
                activity.FinishActivity(code);
                pending.TrySetResult(null);
            }));
            var uri = await pending.Task;
            if (uri is null) return MailFilePick<T>.Canceled;
            if (uri.Scheme != "content") return MailFilePick<T>.Rejected("Choose a document from an Android storage provider.");
            return MailFilePick<T>.Picked(makeHandle(resolver, uri));
        }
        catch (ActivityNotFoundException) { return MailFilePick<T>.Unavailable("No Android document picker is available."); }
        catch (Exception error) when (error is IOException or Java.Lang.SecurityException or Java.Lang.IllegalArgumentException)
        { return MailFilePick<T>.Rejected("Android could not access the selected document."); }
        finally { if (_pending == pending) _pending = null; }
    }

    internal bool Complete(int code, Result result, Intent? data)
    {
        if (code != _requestCode || _pending is not { } pending) return false;
        pending.TrySetResult(result == Result.Ok ? data?.Data : null);
        return true;
    }

    public void Dispose()
    {
        _disposed = true;
        _pending?.TrySetResult(null);
    }

    private static (string Name, long? Length) Metadata(ContentResolver resolver, DocumentUri uri)
    {
        using var cursor = resolver.Query(uri, ["_display_name", "_size"], null, null, null);
        if (cursor?.MoveToFirst() != true) return ("Document", null);
        int name = cursor.GetColumnIndex("_display_name"), size = cursor.GetColumnIndex("_size");
        return (name >= 0 ? cursor.GetString(name) ?? "Document" : "Document",
            size >= 0 && !cursor.IsNull(size) && cursor.GetLong(size) >= 0 ? cursor.GetLong(size) : null);
    }

    private sealed class Readable(ContentResolver resolver, DocumentUri uri) : IMailReadableFile
    {
        private readonly (string Name, long? Length) _metadata = Metadata(resolver, uri);
        public string DisplayName => _metadata.Name;
        public long? Length => _metadata.Length;
        public string? LocalPath => null;

        public Task<Stream> OpenReadAsync(CancellationToken token = default)
        {
            token.ThrowIfCancellationRequested();
            try { return Task.FromResult(resolver.OpenInputStream(uri) ?? throw new IOException("The document could not be opened.")); }
            catch (Exception error) when (error is Java.Lang.SecurityException or Java.IO.IOException)
            { throw new IOException("Android could not read the selected document.", error); }
        }
    }

    private sealed class Writable(ContentResolver resolver, DocumentUri uri, string scratch) : IMailWritableFile
    {
        private int _used;
        public string DisplayName => Metadata(resolver, uri).Name;
        public string? LocalPath => null;

        public Task<MailWrittenFile> WriteNewAsync(Func<Stream, CancellationToken, Task> write, CancellationToken token = default)
        {
            if (Interlocked.Exchange(ref _used, 1) != 0) throw new IOException("Choose a new document for each save.");
            return WriteDocumentAsync(resolver, scratch, () => uri, write, token, uri);
        }
    }

    private sealed class Folder(ContentResolver resolver, DocumentUri tree, string scratch) : IMailPickedDirectory
    {
        private readonly DocumentUri _parent = DocumentsContract.BuildDocumentUriUsingTree(tree, DocumentsContract.GetTreeDocumentId(tree))!;
        public string DisplayName => Metadata(resolver, _parent).Name;
        public string? LocalPath => null;

        public Task<MailWrittenFile> WriteNewFileAsync(string fileName, Func<Stream, CancellationToken, Task> write, CancellationToken token = default)
        {
            if (string.IsNullOrWhiteSpace(fileName) || fileName is "." or ".." || fileName.IndexOfAny(['/', '\\']) >= 0)
                throw new IOException("Choose a valid document name.");
            return WriteDocumentAsync(resolver, scratch,
                () => DocumentsContract.CreateDocument(resolver, _parent, "application/octet-stream", fileName)
                    ?? throw new IOException("The selected folder could not create the document."), write, token);
        }
    }

    private static async Task<MailWrittenFile> WriteDocumentAsync(ContentResolver resolver, string scratch,
        Func<DocumentUri> create, Func<Stream, CancellationToken, Task> write, CancellationToken token, DocumentUri? destination = null)
    {
        string path = Path.Combine(scratch, Guid.NewGuid().ToString("N") + ".mail-export");
        bool complete = false;
        try
        {
            await using var staged = new FileStream(path, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 65536,
                FileOptions.Asynchronous | FileOptions.DeleteOnClose);
            await write(staged, token).ConfigureAwait(false);
            token.ThrowIfCancellationRequested();
            staged.Position = 0;
            destination ??= create();
            string name = Metadata(resolver, destination).Name;
            await using (var output = resolver.OpenOutputStream(destination, "w") ?? throw new IOException("The document could not be opened for writing."))
            {
                await staged.CopyToAsync(output, token).ConfigureAwait(false);
                await output.FlushAsync(token).ConfigureAwait(false);
            }
            complete = true;
            return new(name, null, staged.Length);
        }
        catch (Exception error) when (error is Java.Lang.SecurityException or Java.IO.IOException or Java.Lang.IllegalArgumentException)
        { throw new IOException("Android could not save the selected document.", error); }
        finally
        {
            if (!complete && destination is not null)
            {
                try { DocumentsContract.DeleteDocument(resolver, destination); }
                catch (Exception error) when (error is Java.IO.IOException or Java.Lang.RuntimeException) { }
            }
        }
    }
}
