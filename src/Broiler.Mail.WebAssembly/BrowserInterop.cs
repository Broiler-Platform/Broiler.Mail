using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;

[assembly: SupportedOSPlatform("browser")]

namespace Broiler.Mail.WebAssembly;

internal static partial class BrowserInterop
{
    [JSImport("scheduleFrame", "mail-host")]
    internal static partial void ScheduleFrame();

    [JSImport("assetUrl", "mail-host")]
    internal static partial string AssetUrl(string name);

    [JSImport("simulateSubmission", "mail-host")]
    internal static partial bool SimulateSubmission();

    [JSImport("batchTriage", "mail-host")]
    internal static partial bool BatchTriage();

    [JSImport("storageMaintenance", "mail-host")]
    internal static partial bool StorageMaintenance();
    [JSImport("offlineSync", "mail-host")]
    internal static partial bool OfflineSync();
    [JSImport("accountSetup", "mail-host")]
    internal static partial bool AccountSetup();

    [JSImport("ready", "mail-host")]
    internal static partial void Ready();

    [JSImport("failed", "mail-host")]
    internal static partial void Failed(string message);

    [JSImport("publishCaret", "mail-host")]
    internal static partial void PublishCaret(bool active, double x, double y);
}
