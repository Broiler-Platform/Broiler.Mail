# Linux host

> **Current host guidance.** This standalone X11/EGL executable also serves Mail launched
> through Broiler.Office on Linux. It supersedes earlier guidance about an embedded Office
> Mail host. Use the [Calm reader checklist](ui-manual-acceptance-checklist.md#linux-and-android-device-acceptance)
> for remaining device checks.

`Broiler.Mail.Linux` is a `net10.0` desktop executable referencing the shared Core, Application, and Infrastructure projects together with `Broiler.Hosting.Linux`, `Broiler.Graphics.Linux.OpenGL`, and `Broiler.Media.Image.Managed`. It has no dependency on `Broiler.Mail.Windows`.

The [Publish workflow](../.github/workflows/publish.yml) packages
`Broiler.Mail-<version>-linux-x64-self-contained.zip` for Bluebird Preview 0.
Extract the ZIP and run `./Broiler.Mail.Linux` in an X11 session. The package
includes the .NET runtime in the single executable. Debug symbols are attached
to the release in a separate `-symbols.zip`. The workflow launches the extracted app under Xvfb
and checks that it renders a frame before it adds the archive to the release.

## Implemented components

- **Entry point & CLI (`Program.cs`, `LinuxMailOptions.cs`)**: Supports `--help`, `--diagnostics`, `--offscreen` / `--no-window`, `--open-window`, `--data-directory <path>`, `--width <px>`, `--height <px>`, `--duration <ms>`, `--run-until-close`, `--artifact-dir <path>`, `--no-evdev`, and `--ignore-input-focus`. Unknown or invalid arguments exit with code `2` before native probing.
- **Event loop & window host (`LinuxMailRunner.cs`, `Hosting/UiThreadSynchronizationContext.cs`)**: Runs `LinuxOpenGlRenderer` over an X11/EGL window (`CreateX11WindowSurface`) or an offscreen OpenGL surface (`CreateSurface`), coordinates `LinuxInputCoordinator` and `LinuxX11Clipboard`, keeps the X11 window title synchronized with `MailShellViewModel.WindowTitle`, and flushes/saves drafts via `PrepareCloseAsync()` before exiting.
- **UI host & session (`Hosting/LinuxMailUiHost.cs`, `Hosting/LinuxMailSession.cs`)**: Adapts `LinuxUiHost` together with `IUiClipboardHost`, `IUiTextInputHost`, `IUiImageHost`, and `IUiSystemSettingsHost`. Plain-text message preview is used while process-isolated HTML preview remains a separate security milestone.
- **XDG storage (`LinuxMailPaths.cs`, `CompositionRoot.cs`)**: Resolves `$XDG_DATA_HOME/broiler-mail` (default `~/.local/share/broiler-mail`) and `$XDG_CONFIG_HOME/broiler-mail` (default `~/.config/broiler-mail`), ignoring relative XDG overrides, and applies owner-only (`0700`) permissions on Linux.
- **Credentials (`Services/LinuxCredentialStore.cs`)**: Uses D-Bus Secret Service via `secret-tool` (passing secrets over stdin, never command-line arguments) while preserving `CredentialKey` identity binding, and falls back to session-only in-memory storage if Secret Service is unavailable.

## Build and test

Use the SDK pinned in `global.json`. The project and its managed test suite build and run on both Windows and Linux:

```powershell
dotnet build src/Broiler.Mail.Linux/Broiler.Mail.Linux.csproj -c Release
dotnet test tests/Broiler.Mail.Linux.Tests/Broiler.Mail.Linux.Tests.csproj -c Release
dotnet run --project src/Broiler.Mail.Linux -c Release --no-build -- --help
dotnet run --project src/Broiler.Mail.Linux -c Release --no-build -- --offscreen --data-directory /tmp/broiler-mail-smoke
```

On Linux, check X11/EGL prerequisites:

```bash
dotnet run --project src/Broiler.Mail.Linux -c Release --no-build -- --diagnostics
```

Diagnostics reuse `LinuxBackendDiagnostics` to check `libEGL.so.1`, a desktop OpenGL loader (`libGL.so.1` or `libOpenGL.so.0`), and `libX11.so.6`, plus `DISPLAY` and x64/ARM64 architecture.

| Invocation | Exit behavior |
| --- | --- |
| `--help`, `-h` | `0` on any OS; prints usage and options. |
| `--diagnostics` | `0` when Linux X11/EGL preflight checks pass; `1` on non-Linux, unsupported architecture, or missing prerequisites. |
| `--offscreen`, `--no-window` | `0` on any OS after rendering a frame offscreen and flushing close state. |
| No arguments / `--open-window` | Runs the interactive X11/EGL window loop on Linux; falls back to offscreen on non-Linux OSes. |
| Unknown or invalid arguments | `2`, with usage text, before native probing. |

> **Validation note:** Synthetic native X11 verification under WSL2 with Xvfb and Mesa EGL/OpenGL confirmed that a draft’s subject and body persisted after the window-manager close request. Full Linux desktop acceptance, including Secret Service on a configured session, remains in the manual checklist. See [UX-08.4](ui-ux-roadmap.md#ux-084-platform-parity-verification).
