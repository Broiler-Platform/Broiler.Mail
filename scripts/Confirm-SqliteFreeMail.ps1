[CmdletBinding()]
param(
    [string[]]$AssetsPath = @(),
    [string[]]$ArtifactPath = @()
)

$ErrorActionPreference = 'Stop'
if ($AssetsPath.Count + $ArtifactPath.Count -eq 0) { throw 'Supply a restore graph or published artifact to inspect.' }

$blocked = '(?i)Microsoft[.]Data[.]Sqlite|SQLitePCLRaw|e_sqlite3'
$findings = [System.Collections.Generic.List[string]]::new()

function Test-InventoryEntry([string]$Name, [string]$Origin) {
    if ($Name -match $blocked) { $findings.Add("$Origin -> $Name") }
}

function Read-DependencyGraph($Graph, [string]$Origin) {
    if ($null -eq $Graph.libraries -or $null -eq $Graph.targets) {
        throw "The dependency graph is incomplete: $Origin"
    }
    foreach ($entry in $Graph.libraries.PSObject.Properties.Name) {
        Test-InventoryEntry $entry $Origin
    }
    foreach ($target in $Graph.targets.PSObject.Properties.Value) {
        foreach ($entry in $target.PSObject.Properties) {
            Test-InventoryEntry $entry.Name $Origin
            foreach ($kind in @('runtime', 'native', 'runtimeTargets', 'compile')) {
                foreach ($asset in $entry.Value.$kind.PSObject.Properties.Name) {
                    Test-InventoryEntry $asset $Origin
                }
            }
        }
    }
}

function Read-Package([System.IO.FileInfo]$File) {
    Test-InventoryEntry $File.Name $File.FullName
    if ($File.Name.EndsWith('.deps.json', [StringComparison]::OrdinalIgnoreCase)) {
        Read-DependencyGraph (Get-Content -LiteralPath $File.FullName -Raw | ConvertFrom-Json) $File.FullName
    }
    elseif ($File.Extension -in @('.zip', '.apk', '.aab')) {
        $archive = [System.IO.Compression.ZipFile]::OpenRead($File.FullName)
        try {
            foreach ($entry in $archive.Entries) {
                Test-InventoryEntry $entry.FullName $File.FullName
                if ($entry.Name.EndsWith('.deps.json', [StringComparison]::OrdinalIgnoreCase)) {
                    $reader = [System.IO.StreamReader]::new($entry.Open())
                    try { Read-DependencyGraph ($reader.ReadToEnd() | ConvertFrom-Json) "$($File.FullName)/$($entry.FullName)" }
                    finally { $reader.Dispose() }
                }
            }
        }
        finally { $archive.Dispose() }
    }
}

foreach ($graph in $AssetsPath) {
    Read-DependencyGraph (Get-Content -LiteralPath $graph -Raw | ConvertFrom-Json) $graph
}
foreach ($path in $ArtifactPath) {
    $item = Get-Item -LiteralPath $path
    if ($item.PSIsContainer) {
        $files = @(Get-ChildItem -LiteralPath $item.FullName -File -Recurse)
        if ($files.Count -eq 0) { throw "No files in artifact directory: $path" }
        foreach ($file in $files) { Read-Package $file }
    }
    else { Read-Package $item }
}

if ($findings.Count -ne 0) {
    throw "SQLite dependencies in the Mail pilot:`n$($findings | Sort-Object -Unique | Out-String)"
}
Write-Output 'Mail dependency graphs and supplied artifacts contain no SQLite libraries.'
