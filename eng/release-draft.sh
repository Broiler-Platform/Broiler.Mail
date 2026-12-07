#!/usr/bin/env bash
# Creates the draft GitHub pre-release for one Broiler.Mail version.
#
#   eng/release-draft.sh <version> <artifacts-dir>
#
# <artifacts-dir> holds the packages scripts/Publish-Windows.ps1 and
# scripts/Publish-Android.ps1 wrote in the Publish workflow, downloaded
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
: "${PUBLISH_WINDOWS:=true}" "${PUBLISH_ANDROID:=true}" "${CREATE_DRAFT:=true}" "${RELEASE_LABEL:=}"
if [ "$PUBLISH_WINDOWS$PUBLISH_ANDROID" = falsefalse ]; then
  echo 'Select at least one publish target.' >&2; exit 1
fi
python=$(command -v python3 || command -v python) || { echo "needs python3" >&2; exit 1; }

assets=()
if [ "$PUBLISH_WINDOWS" = true ]; then
  for runtime in win-x64 win-arm64; do
    for variant in self-contained framework-dependent; do
      zip="$artifacts/Broiler.Mail-$version-$runtime-$variant.zip"
      for f in "$zip" "$zip.sha256"; do
        [ -f "$f" ] || { echo "missing $f" >&2; exit 1; }
        assets+=("$f")
      done
      cp "$zip" "$manifest_dir/"
    done
    zip="$artifacts/Broiler.Mail.ProfileConverter-$version-$runtime-framework-dependent.zip"
    for f in "$zip" "$zip.sha256"; do
      [ -f "$f" ] || { echo "missing $f" >&2; exit 1; }
      assets+=("$f")
    done
  done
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

The self-contained packages carry a NativeAOT executable: no .NET runtime to install. The
framework-dependent packages are the smaller download for machines that already have the
.NET 10 runtime. Each zip has a \`.sha256\` beside it, and carries \`START-HERE.md\`,
\`build-manifest.json\` and the third-party notices. A checksum is not a signature: the
executables are not code-signed, so Windows SmartScreen may ask before the first start.
The Android packages are development-key signed validation builds.
EOF

if [ -n "${RELEASE_LABEL:-}" ]; then
  {
    echo
    echo "Release line: **$RELEASE_LABEL**"
  } >> "$out/notes.md"
fi

"$python" eng/write-component-manifest.py --directory "$manifest_dir" --product mail --version "$version" --repository "${GITHUB_REPOSITORY:-Broiler-Platform/Broiler.Mail}" --tag "$tag" --commit "$(git rev-parse HEAD)" --self-contained-mode native-aot --additional "${android_assets[@]}"

draft_args=()
if [ "$CREATE_DRAFT" = true ]; then draft_args+=(--draft); fi
gh release create "$tag" "${assets[@]}" "$manifest_dir/component-release.json" "$manifest_dir/SHA256SUMS.txt" \
  --verify-tag \
  "${draft_args[@]}" \
  --prerelease \
  --title "Broiler Mail $version" \
  --notes-file "$out/notes.md" \
  --generate-notes
