namespace Broiler.Mail.WebAssembly;

internal static class Program
{
    private static async Task Main()
    {
        try { await BrowserMail.StartAsync(); }
        catch (Exception error)
        {
            BrowserInterop.Failed(error.ToString());
            Environment.ExitCode = 1;
            return;
        }

        await Task.Delay(Timeout.InfiniteTimeSpan);
    }
}
