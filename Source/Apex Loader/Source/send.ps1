param([ValidateSet('update','full')][string]$Kind='update',[Parameter(Mandatory)][string]$NotesFile,[switch]$Try)
# What the admin page of the app starts. "update": a new version for everybody. "full": also the page, the source and the installer in Downloads.
# -Try does it all but sends nothing. Lines with STEP and TROUBLE are what the app shows.
$ErrorActionPreference='Stop'; $src=$PSScriptRoot; $top=Split-Path $src; $utf=New-Object Text.UTF8Encoding $false; $core="$src\Core.cs"; $old=$null
function Step($n,$words){ "STEP $n $words" }
function Start-Part($file,$with=@{}){ $global:LASTEXITCODE=0; & "$src\$file" @with }
try {
  Step 5 'Getting ready'
  $notes=[IO.File]::ReadAllText($NotesFile).Trim(); if(-not $notes){ throw 'Write what is new first.' }
  if(-not (Test-Path (Join-Path (Split-Path $top) 'Apex Loader signing key (keep private)\key.xml'))){ throw 'The signing key is not on this PC.' }
  $online=(& curl.exe -sSfL --retry 2 'https://github.com/vexfropvexing-svg/apex-loader/releases/latest/download/update.txt' | Select-Object -First 1); if($LASTEXITCODE -or -not $online){ throw 'GitHub did not answer. Check your internet.' }
  $old=[IO.File]::ReadAllText($core); $m=[regex]::Match($old,'(?<= Version = ")[\d.]+(?=")'); if(-not $m.Success){ throw 'No version found in Core.cs.' }
  $v=@([version]$m.Value,[version]$online) | Sort-Object | Select-Object -Last 1; $new="$($v.Major).$($v.Minor).$($v.Build).$($v.Revision+1)"
  [IO.File]::WriteAllText($core,$old.Remove($m.Index,$m.Length).Insert($m.Index,$new),$utf)

  Step 15 "Building $new"
  Start-Part 'build.ps1'; $pay="$env:TEMP\apex-loader-build\payload"; $setup="$top\Apex Loader Setup.exe"
  foreach($f in $setup,"$pay\Apex Loader.exe"){ if((Get-Item $f).VersionInfo.FileVersion -ne $new){ throw "$(Split-Path $f -Leaf) is not the new version." } }

  Step 45 'Checking for private things'
  $guid=(Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Cryptography').MachineGuid; $latin=[Text.Encoding]::GetEncoding(28591)
  $words=@("\Users\$env:USERNAME\",$guid,('</Inverse'+'Q>'),('APEXLOADER'+'_FEED'),('github'+'_pat_')); $words+=$words | ForEach-Object { $_.ToCharArray() -join "`0" }
  foreach($f in Get-ChildItem $pay -Recurse -File){ $x=$latin.GetString([IO.File]::ReadAllBytes($f.FullName)); foreach($w in $words){ if($x.IndexOf($w,[StringComparison]::OrdinalIgnoreCase) -ge 0){ throw "$($f.Name) holds something private. Nothing was sent." } } }

  Step 60 'Signing it'
  $rel=if($Try){ "$env:TEMP\apex-loader-try" }else{ "$top\Release" }; Start-Part 'publish.ps1' @{Out=$rel;Version=$new}

  Step 65 'Sending it to GitHub'
  if($Try){ 'nothing sent, only a try' } else { $with=@{Notes=$notes}; if($Kind -eq 'update'){ $with.AppOnly=$true }; Start-Part 'push.ps1' $with; $old=$null }

  if($Kind -eq 'full' -and -not $Try){
    Step 95 'Copying the installer to Downloads'
    $down=(Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\User Shell Folders').'{374DE290-123F-4565-9164-39C4925E467B}'; if(-not $down){ $down="$env:USERPROFILE\Downloads" }
    try { Copy-Item $setup (Join-Path ([Environment]::ExpandEnvironmentVariables($down)) 'Apex Loader Setup.exe') -Force } catch { "not copied: $($_.Exception.Message)" }
  }
  Step 100 'Done'
} catch { "TROUBLE $($_.Exception.Message)"; $failed=$true }
# Nothing went out: the number goes back
if($old -and ($Try -or $failed)){ [IO.File]::WriteAllText($core,$old,$utf) }
if($failed){ exit 1 }; exit 0