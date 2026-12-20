// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   5
// Annotated:        0/5
// Exempt:           0
// Human-reviewed:   0/5
// IP risk:          not assessed
// Security risk:    not assessed
// Criteria:         0/0
// Resource impact:  not assessed
// Unverified:       5
//
// GENERATED - DO NOT EDIT MANUALLY

using Broiler.HTML.Image.Compat;
using Broiler.Layout.IR;

namespace Broiler.Mail.Windows.Preview;

/// <summary>Explicitly bind the shipped managed renderer's compatibility backend.</summary>
internal static class HtmlRuntime
{
    // Broiler.HTML reads it once, at the first fill it rasters; it has no public setting for it. The
    // variable is the process's: Broiler.Graphics' own software rasterizer (BCanvas) reads the same
    // name, and processes Mail starts, such as the browser a link opens in, inherit it.
    private const string RasterThreadsVariable = "BROILER_RASTER_THREADS";

    private static readonly Lazy<bool> Registration = new(() =>
    {
        StubCompatBootstrapper.EnsureRegistered();
        // A parallel raster join on the Windows STA can pump input and automation messages
        // while a frame is still being built. Configure both rasterizers before either runs.
        TileParallelReplay.MaxDegreeOfParallelism = 1;
        return true;
    });

    internal static void ConfigureWindowsRaster() => Environment.SetEnvironmentVariable(RasterThreadsVariable, "1");

    internal static void Initialize() => _ = Registration.Value;
}
