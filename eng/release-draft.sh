#!/usr/bin/env bash
# Creates the draft GitHub pre-release for one Broiler.Mail version.
#
#   eng/release-draft.sh <version> <artifacts-dir>
#
# <artifacts-dir> holds the Windows, Linux and Android packages from the Publish workflow, downloaded
# side by side (actions/download-artifact with merge-multiple):
#
#   Broiler.Mail-<version>-<runtime>-<variant>.zip   (+ .zip.sha256)
#   Broiler.Mail.ProfileConverter-<version>-<runtime>-framework-dependent.zip (+ .zip.sha256)
#   Broiler.Mail-<version>-android-arm64.apk         (+ .apk.sha256)
#   Broiler.Mail-<version>-all.aab                   (+ .aab.sha256)
#
# for <runtime> win-x64 and win-arm64 and <variant> self-contained and framework-dependent.
# The manifest of expected files is checked before creating the draft.
#
# The tag mail-v<version> must already exist on the remote; the release is created for it
# as a draft, so nothing is public until someone publishes it. Needs the GitHub CLI with
# GH_TOKEN (or a login) that may write releases.
set -euo pipefail

version=${1:?usage: eng/release-draft.sh <version> <artifacts-dir>}
artifacts=${2:?usage: eng/release-draft.sh <version> <artifacts-dir>}
tag="mail-v$version"
out=$(mktemp -d)
trap 'rm -rf "$out"' EXIT
manifest_dir="$out/manifest"
mkdir -p "$manifest_dir"
: "${PUBLISH_WINDOWS:=true}" "${PUBLISH_LINUX:=false}" "${PUBLISH_ANDROID:=true}" "${RELEASE_LABEL:=}"
if [ "$PUBLISH_WINDOWS$PUBLISH_LINUX$PUBLISH_ANDROID" = falsefalsefalse ]; then
  echo 'Select at least one publish target.' >&2; exit 1
fi
python=$(command -v python3 || command -v python) || { echo "needs python3" >&2; exit 1; }

assets=()
desktop_assets=()
add_desktop() {
  local zip=$1 symbols="${1%.zip}-symbols.zip" file
  for file in "$zip" "$zip.sha256" "$symbols" "$symbols.sha256"; do
    [ -f "$file" ] || { echo "missing $file" >&2; exit 1; }
    assets+=("$file")
  done
  desktop_assets+=("$zip")
}
if [ "$PUBLISH_WINDOWS" = true ]; then
  for runtime in win-x64 win-arm64; do
    for variant in self-contained framework-dependent; do
      zip="$artifacts/Broiler.Mail-$version-$runtime-$variant.zip"
      add_desktop "$zip"
      cp "$zip" "$manifest_dir/"
    done
    zip="$artifacts/Broiler.Mail.ProfileConverter-$version-$runtime-framework-dependent.zip"
    add_desktop "$zip"
  done
fi

if [ "$PUBLISH_LINUX" = true ]; then
  zip="$artifacts/Broiler.Mail-$version-linux-x64-self-contained.zip"
  add_desktop "$zip"
  cp "$zip" "$manifest_dir/"
fi

android_assets=()
if [ "$PUBLISH_ANDROID" = true ]; then
  for android_pkg in "Broiler.Mail-$version-android-arm64.apk" "Broiler.Mail-$version-all.aab"; do
    file="$artifacts/$android_pkg"
    for f in "$file" "$file.sha256"; do
      [ -f "$f" ] || { echo "missing $f" >&2; exit 1; }
      assets+=("$f")
    done
    android_assets+=("$file")
  done
fi

cat > "$out/notes.md" <<EOF
Broiler Mail **$version**, an unsigned preview build for evaluation and testing, not for
production use. The HTML preview is not yet process-isolated (see
\`docs/html-renderer-security.md\`); treat this build as a validation package.

## Downloads

| Platform | File | Run |
| --- | --- | --- |
| Windows x64 | \`Broiler.Mail-$version-win-x64-self-contained.zip\` | unzip, start \`Broiler.Mail.Windows.exe\` |
| Windows x64 | \`Broiler.Mail-$version-win-x64-framework-dependent.zip\` | install the [.NET 10 runtime](https://dotnet.microsoft.com/download/dotnet/10.0), unzip, start \`Broiler.Mail.Windows.exe\` |
| Windows ARM64 | \`Broiler.Mail-$version-win-arm64-self-contained.zip\` | unzip, start \`Broiler.Mail.Windows.exe\` |
| Windows ARM64 | \`Broiler.Mail-$version-win-arm64-framework-dependent.zip\` | install the [.NET 10 runtime](https://dotnet.microsoft.com/download/dotnet/10.0), unzip, start \`Broiler.Mail.Windows.exe\` |
| Profile converter, Windows x64 | \`Broiler.Mail.ProfileConverter-$version-win-x64-framework-dependent.zip\` | install .NET 10, unzip, follow \`START-HERE.md\` |
| Profile converter, Windows ARM64 | \`Broiler.Mail.ProfileConverter-$version-win-arm64-framework-dependent.zip\` | install .NET 10, unzip, follow \`START-HERE.md\` |
| Android (ARM64) | \`Broiler.Mail-$version-android-arm64.apk\` | install on device (\`adb install -r\`) |
| Android (All) | \`Broiler.Mail-$version-all.aab\` | app bundle for distribution |

The Windows self-contained packages use NativeAOT. The Linux executable bundles the .NET runtime in a single file. The
framework-dependent packages are the smaller download for machines that already have the
.NET 10 runtime. Each zip has a \`.sha256\` beside it, and carries \`START-HERE.md\`,
\`build-manifest.json\` and the third-party notices. A checksum is not a signature: the
executables are not code-signed, so Windows SmartScreen may ask before the first start.
The Android packages are development-key signed validation builds.
Desktop symbols are attached separately as \`-symbols.zip\` assets.
EOF

if [ "$PUBLISH_LINUX" = true ]; then
  printf '\nLinux x64: extract `Broiler.Mail-%s-linux-x64-self-contained.zip` and run `./Broiler.Mail.Linux` in an X11 session.\n' "$version" >> "$out/notes.md"
fi

if [ -n "${RELEASE_LABEL:-}" ]; then
  {
    echo
    echo "Release line: **$RELEASE_LABEL**"
  } >> "$out/notes.md"
fi

"$python" eng/write-component-manifest.py --directory "$manifest_dir" --product mail --version "$version" --repository "${GITHUB_REPOSITORY:-Broiler-Platform/Broiler.Mail}" --tag "$tag" --commit "$(git rev-parse HEAD)" --self-contained-mode native-aot --additional "${android_assets[@]}"

"$python" - "$manifest_dir" "${desktop_assets[@]}" <<'PY'
import hashlib
import json
from pathlib import Path
import sys
import zipfile

directory, *desktop = map(Path, sys.argv[1:])
manifest = directory / "component-release.json"
data = json.loads(manifest.read_text(encoding="utf-8"))
for item in data["artifacts"]:
    if item["rid"] == "linux-x64":
        item["publishMode"] = "self-contained"
manifest.write_text(json.dumps(data, indent=2) + "\n", encoding="utf-8")
checksums = directory / "SHA256SUMS.txt"
lines = [line for line in checksums.read_text(encoding="ascii").splitlines()
         if not line.endswith("  component-release.json")]
symbols = (".pdb", ".dbg")
archives = (".zip", ".7z", ".rar", ".tar", ".tar.gz", ".tgz", ".apk", ".aab", ".jar", ".nupkg", ".snupkg")
for package in desktop:
    with zipfile.ZipFile(package) as archive:
        if any(name.lower().endswith(symbols + archives) for name in archive.namelist()):
            raise ValueError(f"{package.name} contains symbols or a nested archive")
    sidecar = package.with_name(package.stem + "-symbols.zip")
    with zipfile.ZipFile(sidecar) as archive:
        entries = [item for item in archive.infolist() if not item.is_dir()]
        if not entries or any(not item.filename.lower().endswith(symbols) for item in entries):
            raise ValueError(f"{sidecar.name} must contain only debug symbols")
    with sidecar.open("rb") as stream:
        lines.append(f"{hashlib.file_digest(stream, 'sha256').hexdigest()}  {sidecar.name}")
lines.append(f"{hashlib.sha256(manifest.read_bytes()).hexdigest()}  component-release.json")
checksums.write_text("\n".join(sorted(lines)) + "\n", encoding="ascii")
PY

gh release create "$tag" "${assets[@]}" "$manifest_dir/component-release.json" "$manifest_dir/SHA256SUMS.txt" \
  --verify-tag \
  --draft \
  --prerelease \
  --title "Broiler Mail $version" \
  --notes-file "$out/notes.md" \
  --generate-notes
