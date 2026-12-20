# Run from Windows PowerShell on an interactive Windows desktop.
param(
    [Parameter(Mandatory)][string]$Executable,
    [Parameter(Mandatory)][string]$Output,
    [ValidateSet('workspace', 'saved-workspace')]
    [string]$Check = 'workspace'
)
$ErrorActionPreference = 'Stop'
$Executable = (Resolve-Path -LiteralPath $Executable).Path
$matrix = @(
    @{ Name = 'light'; Theme = 'light'; TextScale = 100 }
    @{ Name = 'dark'; Theme = 'dark'; TextScale = 100 }
    @{ Name = 'light-200'; Theme = 'light'; TextScale = 200 }
    @{ Name = 'dark-200'; Theme = 'dark'; TextScale = 200 }
)
foreach ($contrast in 'aquatic', 'desert', 'dusk', 'night-sky') {
    $matrix += @{ Name = "$contrast-200"; Theme = 'light'; TextScale = 200; Contrast = $contrast }
}
New-Item -ItemType Directory -Force -Path $Output | Out-Null
$results = foreach ($case in $matrix) {
    $probeArgs = $case.Clone()
    $name = $probeArgs.Name
    $null = $probeArgs.Remove('Name')
    $caseOutput = Join-Path $Output $name
    Write-Host "Workspace UI Automation: $name"
    $global:LASTEXITCODE = 0
    try {
        & "$PSScriptRoot/Probe-Uia.ps1" -Executable $Executable -Checks $Check -Output $caseOutput @probeArgs
        $passed = $LASTEXITCODE -eq 0
        [pscustomobject]@{ configuration = $name; passed = $passed; evidence = "$name/results.json" }
    }
    catch {
        Write-Warning $_
        [pscustomobject]@{ configuration = $name; passed = $false; error = $_.Exception.Message }
    }
}
ConvertTo-Json -InputObject @($results) | Set-Content -LiteralPath (Join-Path $Output 'matrix.json') -Encoding utf8
if ($results | Where-Object { !$_.passed }) { exit 1 }
