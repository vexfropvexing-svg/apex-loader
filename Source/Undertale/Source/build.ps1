param([string]$Tool, [string]$Original, [string]$Out, [switch]$Test)
# Builds the modded data.win from an untouched Undertale 1.08 data.win
$ErrorActionPreference = 'Stop'
if ((Get-FileHash $Original).Hash -ne 'B718F8223A5BB31979FFEED10BE6140C857B882FC0D0462B89D6287AE38C81C7') { throw 'This is not the untouched data.win of Undertale 1.08' }
$env:APEX_SOURCE = $PSScriptRoot
$env:APEX_TEST = if ($Test) { '1' } else { $null }
& $Tool load $Original -s "$PSScriptRoot\build.csx" -o $Out --overwrite | Select-Object -Last 12
if ($LASTEXITCODE -ne 0 -or -not (Test-Path $Out)) { throw 'The build failed' }
"built $Out, $([math]::Round((Get-Item $Out).Length / 1MB, 1)) MB"
