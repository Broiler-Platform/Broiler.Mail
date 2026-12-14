"""Run the actual Mail release packager with fixture outputs and a local gh stub."""
import hashlib
import json
import os
from pathlib import Path
import shutil
import subprocess
import tempfile
import unittest
import zipfile

ROOT = Path(__file__).resolve().parents[1]
VERSION = '2.0.0-preview.999'
BASH = 'C:/Program Files/Git/bin/bash.exe' if os.name == 'nt' else shutil.which('bash')


@unittest.skipUnless(BASH and Path(BASH).exists(), 'Bash is required')
class ReleasePackagingTests(unittest.TestCase):
    def exercise(self, targets, missing=False, label='', nested=False):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            (root / 'eng').mkdir(parents=True)
            for name in ('release-draft.sh', 'write-component-manifest.py'):
                shutil.copy2(ROOT / 'eng' / name, root / 'eng' / name)
            subprocess.run(['git', 'init', '-q', str(root)], check=True)
            subprocess.run(['git', '-C', str(root), '-c', 'user.name=Test', '-c', 'user.email=test@example.invalid', 'commit', '--allow-empty', '-qm', 'fixture'], check=True)
            artifacts = root / 'artifacts'
            artifacts.mkdir()
            if 'WINDOWS' in targets:
                for rid in ('win-x64', 'win-arm64'):
                    for variant in ('self-contained', 'framework-dependent'):
                        zip_path = artifacts / f'Broiler.Mail-{VERSION}-{rid}-{variant}.zip'
                        with zipfile.ZipFile(zip_path, 'w') as z:
                            z.writestr('Broiler.Mail.Windows.exe', b'executable')
                        (zip_path.with_suffix('.zip.sha256')).write_text('0' * 64 + '  ' + zip_path.name + '\n')
                    conv = artifacts / f'Broiler.Mail.ProfileConverter-{VERSION}-{rid}-framework-dependent.zip'
                    with zipfile.ZipFile(conv, 'w') as z:
                        z.writestr('Broiler.Mail.ProfileConverter.exe', b'converter')
                    (conv.with_suffix('.zip.sha256')).write_text('0' * 64 + '  ' + conv.name + '\n')
            if 'ANDROID' in targets:
                for pkg in (f'Broiler.Mail-{VERSION}-android-arm64.apk', f'Broiler.Mail-{VERSION}-all.aab'):
                    pkg_path = artifacts / pkg
                    pkg_path.write_bytes(b'signed fixture')
                    Path(str(pkg_path) + '.sha256').write_text('0' * 64 + '  ' + pkg + '\n')
            if 'LINUX' in targets:
                zip_path = artifacts / f'Broiler.Mail-{VERSION}-linux-x64-self-contained.zip'
                with zipfile.ZipFile(zip_path, 'w') as archive:
                    archive.writestr('Broiler.Mail.Linux', b'executable')
                zip_path.with_suffix('.zip.sha256').write_text('0' * 64 + '  ' + zip_path.name + '\n')
            for package in list(artifacts.glob('*.zip')):
                symbols = package.with_name(package.stem + '-symbols.zip')
                with zipfile.ZipFile(symbols, 'w') as archive:
                    archive.writestr('Mail.pdb', b'symbol fixture')
                symbols.with_suffix('.zip.sha256').write_text('0' * 64 + '  ' + symbols.name + '\n')
            if nested:
                with zipfile.ZipFile(zip_path, 'a') as archive:
                    archive.writestr('extra.zip', b'nested fixture')
            if missing:
                (artifacts / f'Broiler.Mail-{VERSION}-win-x64-self-contained-symbols.zip').unlink()
            stub = root / 'stub'
            stub.mkdir()
            (stub / 'gh').write_text('''#!/usr/bin/env bash
printf '%s\\n' "$@" > "$CAPTURE/args"
while [ "$#" -gt 0 ]; do
  if [ "$1" = --notes-file ]; then cp "$2" "$CAPTURE/notes"; fi
  case "$1" in *.json|*.txt) if [ -f "$1" ]; then cp "$1" "$CAPTURE/"; fi ;; esac
  shift
done
''')
            (stub / 'gh').chmod(0o755)
            env = dict(os.environ, PATH=str(stub) + os.pathsep + os.environ['PATH'], CAPTURE=str(root),
                       CREATE_DRAFT='false', RELEASE_LABEL=label)
            env.update({f'PUBLISH_{key}': str(key in targets).lower() for key in ('WINDOWS', 'LINUX', 'ANDROID')})
            result = subprocess.run([BASH, 'eng/release-draft.sh', VERSION, 'artifacts'], cwd=root, env=env, capture_output=True, text=True)
            if missing or nested or not targets:
                self.assertNotEqual(result.returncode, 0)
                self.assertFalse((root / 'args').exists())
                return
            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            args = (root / 'args').read_text()
            self.assertIn('--draft', args)
            for symbols in artifacts.glob('*-symbols.zip'):
                self.assertIn(symbols.name, args)
                self.assertIn(symbols.name, (root / 'SHA256SUMS.txt').read_text())
            notes = (root / 'notes').read_text()
            if label:
                self.assertIn(label, notes)
            self.assertEqual('win-x64-self-contained.zip' in args, 'WINDOWS' in targets)
            self.assertEqual('linux-x64-self-contained.zip' in args, 'LINUX' in targets)
            self.assertEqual('-android-arm64.apk' in args, 'ANDROID' in targets)
            manifest = json.loads((root / 'component-release.json').read_text())
            self.assertEqual('mail-v' + VERSION, manifest['tag'])
            expected_rids = set()
            if 'WINDOWS' in targets:
                expected_rids.update(('win-x64', 'win-arm64'))
            if 'LINUX' in targets:
                expected_rids.add('linux-x64')
            self.assertEqual(expected_rids, {a['rid'] for a in manifest['artifacts']})
            for artifact in manifest['artifacts']:
                self.assertEqual('mail', artifact['id'])
                if artifact['rid'] == 'linux-x64':
                    self.assertEqual('self-contained', artifact['publishMode'])
                    self.assertEqual('Broiler.Mail.Linux', artifact['entryPoint'])
                elif '-self-contained.zip' in artifact['asset']:
                    self.assertEqual('native-aot', artifact['publishMode'])
            manifest_hash = hashlib.sha256((root / 'component-release.json').read_bytes()).hexdigest()
            self.assertIn(f'{manifest_hash}  component-release.json', (root / 'SHA256SUMS.txt').read_text())

    def test_all_platforms_with_bluebird_label(self):
        self.exercise({'WINDOWS', 'LINUX', 'ANDROID'}, label='Bluebird - Preview 0')

    def test_linux_only(self):
        self.exercise({'LINUX'})

    def test_windows_only(self):
        self.exercise({'WINDOWS'})

    def test_missing_output_fails(self):
        self.exercise({'WINDOWS'}, missing=True)

    def test_nested_desktop_archive_fails(self):
        self.exercise({'LINUX'}, nested=True)

    def test_empty_selection_fails(self):
        self.exercise(set())


if __name__ == '__main__':
    unittest.main()
