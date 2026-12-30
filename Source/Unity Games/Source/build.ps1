# Builds the menu for games with normal .NET code (BepInEx 5) or, with -Cpp, for games turned into C++ (BepInEx 6).
# -Game: a folder of any such game whose Unity files to build against. For -Cpp that game has to have run once with BepInEx, so that BepInEx\interop is there
param([Parameter(Mandatory)][string]$Game,[Parameter(Mandatory)][string]$Bep,[Parameter(Mandatory)][string]$Out,[switch]$Cpp,[switch]$Test)
$ErrorActionPreference='Stop'
$csc=(Get-ChildItem 'C:\Program Files\dotnet\sdk\*\Roslyn\bincore\csc.dll' | Select-Object -Last 1).FullName
$a=@('exec',$csc,'/nologo','/noconfig','/nostdlib+','/target:library','/optimize+','/langversion:latest','/nowarn:1701,1702,0618,0649,0436',"/out:$Out")
if($Test){ $a+='/define:TEST' }
if($Cpp){
  $a+='/define:IL2CPP'; $a+=Get-ChildItem "$Game\dotnet\*.dll" | Where-Object { $_.Name -match '^(System|mscorlib|netstandard|Microsoft\.CSharp|Microsoft\.Win32)' -and $_.Name -notmatch 'Native' } | ForEach-Object { "/r:$($_.FullName)" }
  $a+='BepInEx.Core','BepInEx.Unity.IL2CPP','0Harmony','Il2CppInterop.Runtime','Il2CppInterop.Common' | ForEach-Object { "/r:$Bep\BepInEx\core\$_.dll" }
  $a+=Get-ChildItem "$Game\BepInEx\interop\*.dll" | Where-Object { $_.Name -match '^(UnityEngine|Il2Cppmscorlib|Il2CppSystem)' } | ForEach-Object { "/r:$($_.FullName)" }
} else {
  $m=(Get-ChildItem $Game -Directory -Filter '*_Data' | Select-Object -First 1).FullName+'\Managed'
  $a+=Get-ChildItem "$m\*.dll" | Where-Object { $_.Name -match '^(UnityEngine|System|mscorlib|netstandard)' } | ForEach-Object { "/r:$($_.FullName)" }
  $a+="/r:$Bep\BepInEx\core\BepInEx.dll","/r:$Bep\BepInEx\core\0Harmony.dll"
}
$a+=Get-ChildItem "$PSScriptRoot\*.cs" | ForEach-Object FullName
& dotnet $a; if($LASTEXITCODE){ throw 'build failed' }; "built $Out, $((Get-Item $Out).Length) bytes"
