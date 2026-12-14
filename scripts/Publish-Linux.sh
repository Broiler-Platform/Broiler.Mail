#!/usr/bin/env bash
set -euo pipefail

cd "$(dirname "$0")/.."
version=$1
[[ "$version" =~ ^[0-9]+\.[0-9]+\.[0-9]+-preview\.[1-9][0-9]*$ ]]
[[ "$(uname -s)" == Linux && "$(uname -m)" == x86_64 ]]

stage=$(mktemp -d)
trap 'rm -rf "$stage"' EXIT
package="$stage/package"
archive="Broiler.Mail-$version-linux-x64-self-contained.zip"
project=src/Broiler.Mail.Linux

dotnet publish "$project" -c Release -r linux-x64 --self-contained true \
  -p:PublishAot=false "-p:BroilerMailVersion=$version" -o "$package"
test -x "$package/Broiler.Mail.Linux"
test -f "$package/libcoreclr.so"
cp LICENSE docs/linux-host.md docs/html-renderer-security.md "$package/"

python3 - "$project/obj/project.assets.json" "$package" "$version" <<'PY'
import json
from pathlib import Path
import shutil
import subprocess
import sys
import xml.etree.ElementTree as ET

assets = json.loads(Path(sys.argv[1]).read_text(encoding="utf-8-sig"))
package = Path(sys.argv[2])
folders = [Path(folder) for folder in assets["packageFolders"]]
runtime_name = "Microsoft.NETCore.App.Runtime.linux-x64"
runtime = next(
    item for framework in assets["project"]["frameworks"].values()
    for item in framework.get("downloadDependencies", []) if item["name"] == runtime_name
)
runtime_version = runtime["version"].strip("[]").split(",", 1)[0].strip()
runtime_package = next(
    folder / runtime_name.lower() / runtime_version for folder in folders
    if (folder / runtime_name.lower() / runtime_version).is_dir()
)
for name in ("LICENSE.TXT", "THIRD-PARTY-NOTICES.TXT"):
    shutil.copyfile(runtime_package / name, package / name)

notices = ["# Third-party components", "", "See LICENSE.TXT and THIRD-PARTY-NOTICES.TXT for the included .NET runtime."]
for name, entry in sorted(assets["libraries"].items()):
    if entry["type"] != "package":
        continue
    restored = next(folder / entry["path"] for folder in folders if (folder / entry["path"]).is_dir())
    metadata = ET.parse(next(restored.glob("*.nuspec")))
    license_text = metadata.findtext(".//{*}license") or metadata.findtext(".//{*}licenseUrl") or ""
    notices.extend(["", f"## {name}", "", f"License: {license_text}"])
    for file in sorted(restored.iterdir()):
        if file.is_file() and file.name.lower().startswith(("license", "notice", "copying", "third-party-notices")):
            notices.extend(["", file.read_text(encoding="utf-8-sig", errors="replace")])
(package / "PACKAGE-NOTICES.md").write_text("\n".join(notices) + "\n", encoding="utf-8")

manifest = dict(
    schemaVersion=1, applicationVersion=sys.argv[3], runtime="linux-x64",
    variant="self-contained", compilation="IL (self-contained)", runtimeVersion=runtime_version,
    sourceRevision=subprocess.check_output(["git", "rev-parse", "HEAD"], text=True).strip(),
    sdkVersion=subprocess.check_output(["dotnet", "--version"], text=True).strip(),
    signingStatus="unsigned"
)
(package / "build-manifest.json").write_text(json.dumps(manifest, indent=2) + "\n", encoding="utf-8")
PY

# Test the archive users receive, including the executable bit and the X11 startup path.
(cd "$package" && zip -q -r "$stage/$archive" .)
unzip -q "$stage/$archive" -d "$stage/extracted"
exe="$stage/extracted/Broiler.Mail.Linux"
test -x "$exe"
"$exe" --help
LIBGL_ALWAYS_SOFTWARE=1 xvfb-run -a timeout 60s "$exe" --open-window --no-evdev \
  --duration 750 --data-directory "$stage/profile" --artifact-dir "$stage/frames"
test -s "$stage/frames/broiler-mail-linux-opengl.png"

mkdir -p artifacts
mv "$stage/$archive" "artifacts/$archive"
(cd artifacts && sha256sum "$archive" > "$archive.sha256")
