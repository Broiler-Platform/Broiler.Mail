using Broiler.Mail.ProfileConverter;

const string usage = "Usage: Broiler.Mail.ProfileConverter (--profile | --backup) <source-folder> <new-profile-folder>";
if (args is ["--help"])
{
    Console.WriteLine(usage);
    return 0;
}
if (args is not [("--profile" or "--backup"), _, _])
{
    Console.Error.WriteLine(usage);
    return 2;
}

using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, signal) =>
{
    signal.Cancel = true;
    stop.Cancel();
};

try
{
    var result = await LegacyProfileConverter.ConvertAsync(args[1], args[2], args[0] == "--backup", stop.Token);
    Console.WriteLine($"Converted {result.Headers} headers, {result.Bodies} bodies, {result.Mailboxes} mailbox heads, and {result.Checkpoints} checkpoints.");
    Console.WriteLine(result.Directory);
    return 0;
}
catch (OperationCanceledException) when (stop.IsCancellationRequested)
{
    Console.Error.WriteLine("Conversion cancelled. The source remains available for retry.");
    return 130;
}
catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or
    InvalidOperationException or ArgumentException or FormatException or OverflowException or
    System.Data.Common.DbException or System.Text.Json.JsonException)
{
    Console.Error.WriteLine($"Conversion failed: {error.Message}");
    return 1;
}
