# Builds ApexFish.dll. -Game is the folder with "How to Fish.exe", -Bep the unpacked BepInEx 5, -Ref a folder with a public copy of Assembly-CSharp.dll
param([Parameter(Mandatory)][string]$Game,[Parameter(Mandatory)][string]$Bep,[Parameter(Mandatory)][string]$Ref,[Parameter(Mandatory)][string]$Out,[switch]$Test)
$ErrorActionPreference='Stop'
$csc=(Get-ChildItem 'C:\Program Files\dotnet\sdk\*\Roslyn\bincore\csc.dll' | Select-Object -Last 1).FullName; $m="$Game\How to Fish_Data\Managed"
$a=@('exec',$csc,'/nologo','/noconfig','/nostdlib+','/target:library','/optimize+','/unsafe+','/langversion:latest','/nowarn:1701,1702,0649,0169',"/out:$Out")
if($Test){ $a+='/define:TEST' }
$a+=Get-ChildItem "$m\*.dll" | Where-Object { $_.Name -ne 'Assembly-CSharp.dll' } | ForEach-Object { "/r:$($_.FullName)" }
$a+="/r:$Ref\Assembly-CSharp.dll","/r:$Bep\BepInEx\core\BepInEx.dll","/r:$Bep\BepInEx\core\0Harmony.dll"
$a+=Get-ChildItem "$PSScriptRoot\*.cs" | ForEach-Object FullName
& dotnet $a; if($LASTEXITCODE){ throw 'build failed' }; "built $Out, $((Get-Item $Out).Length) bytes"
