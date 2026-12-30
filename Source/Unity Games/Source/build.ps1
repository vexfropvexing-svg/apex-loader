# Builds the menu for games with normal .NET code (BepInEx 5) or, with -Cpp, for games turned into C++ (BepInEx 6).
# -Prison (with -Cpp) adds what only Prison Escape Simulator has. That build needs the game's own code and runs in that game alone.
# -Game: a folder of any such game whose Unity files to build against. For -Cpp that game has to have run once with BepInEx, so that BepInEx\interop is there
param([Parameter(Mandatory)][string]$Game,[Parameter(Mandatory)][string]$Bep,[Parameter(Mandatory)][string]$Out,[switch]$Cpp,[switch]$Prison,[switch]$Test)
$ErrorActionPreference='Stop'
$csc=(Get-ChildItem 'C:\Program Files\dotnet\sdk\*\Roslyn\bincore\csc.dll' | Select-Object -Last 1).FullName
$a=@('exec',$csc,'/nologo','/noconfig','/nostdlib+','/target:library','/optimize+','/langversion:latest','/nowarn:1701,1702,0618,0649,0436',"/out:$Out")
if($Test){ $a+='/define:TEST','/unsafe' }; if($Prison){ $a+='/define:PRISON' }
if($Cpp){
  $a+='/define:IL2CPP'; $a+=Get-ChildItem "$Game\dotnet\*.dll" | Where-Object { $_.Name -match '^(System|mscorlib|netstandard|Microsoft\.CSharp|Microsoft\.Win32)' -and $_.Name -notmatch 'Native' } | ForEach-Object { "/r:$($_.FullName)" }
  $a+='BepInEx.Core','BepInEx.Unity.IL2CPP','0Harmony','Il2CppInterop.Runtime','Il2CppInterop.Common' | ForEach-Object { "/r:$Bep\BepInEx\core\$_.dll" }
  $a+=Get-ChildItem "$Game\BepInEx\interop\*.dll" | Where-Object { $_.Name -match '^(UnityEngine|Il2Cppmscorlib|Il2CppSystem)' -or ($Prison -and $_.Name -match '^(Assembly-CSharp|Digger|Unity\.(Addressables|ResourceManager|Mathematics|InputSystem|TextMeshPro|RenderPipelines\.Core\.Runtime|Cinemachine)|com\.rlabrecque|DOTween)') } | ForEach-Object { "/r:$($_.FullName)" }
} else {
  $m=(Get-ChildItem $Game -Directory -Filter '*_Data' | Select-Object -First 1).FullName+'\Managed'
  $a+=Get-ChildItem "$m\*.dll" | Where-Object { $_.Name -match '^(UnityEngine|System|mscorlib|netstandard)' } | ForEach-Object { "/r:$($_.FullName)" }
  $a+="/r:$Bep\BepInEx\core\BepInEx.dll","/r:$Bep\BepInEx\core\0Harmony.dll"
}
$a+=Get-ChildItem "$PSScriptRoot\*.cs" | ForEach-Object FullName
# So many files do not fit in one command line, so they go through a file
$rsp="$Out.rsp"; $a[4..($a.Count-1)] | ForEach-Object { if($_ -match '^/(r|out):(.*)$'){ "/$($Matches[1]):`"$($Matches[2])`"" } elseif($_ -match '^/'){ $_ } else { "`"$_`"" } } | Set-Content $rsp -Encoding UTF8
& dotnet exec $csc /noconfig "@$rsp"; $bad=$LASTEXITCODE; Remove-Item $rsp; if($bad){ throw 'build failed' }; "built $Out, $((Get-Item $Out).Length) bytes"
