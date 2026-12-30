param([string]$Original, [string]$Modded, [string]$Package)
# Turns the modded file into a patch for Apex Loader and proves that it gives back exactly the same file
$ErrorActionPreference = 'Stop'
Add-Type -Path "$PSScriptRoot\..\..\Apex Loader\Source\Patch.cs"
New-Item -ItemType Directory -Force $Package | Out-Null
$p = "$Package\changes.apex"
$new = [ApexLoader.Patch]::Make($Original, $Modded, $p)
$back = "$env:TEMP\apex-undertale-check.win"
[ApexLoader.Patch]::Apply($Original, $p, $back)
$same = [ApexLoader.Patch]::Hash($back) -eq [ApexLoader.Patch]::Hash($Modded)
Remove-Item $back
if (-not $same) { throw 'The patch does not give the same file back' }
"patch $([math]::Round((Get-Item $p).Length / 1KB)) KB, $([math]::Round($new / 1KB)) KB of the file are new, gives back the same file: $same"
