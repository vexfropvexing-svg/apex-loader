param([string]$Notes,[switch]$PageOnly,[switch]$AppOnly)
if(-not $Notes -and -not $PageOnly){ throw 'say what is new with -Notes, or use -PageOnly for the page and the source alone' }
# Puts the signed build online: the page's own files, then one release with both files. Run build.ps1 and publish.ps1 first.
$ErrorActionPreference='Stop'; $top=Split-Path $PSScriptRoot; $gh='C:\Program Files\GitHub CLI\gh.exe'; $repo='vexfropvexing-svg/apex-loader'; $enc=New-Object Text.UTF8Encoding $false
function Invoke-Hub { $o=& $gh @args; if($LASTEXITCODE){ throw "GitHub said no to: $($args[0..2] -join ' ')" }; $o }
$me=Invoke-Hub api user | Out-String | ConvertFrom-Json; if("$($me.login)/apex-loader" -ne $repo){ throw "signed in as $($me.login), not as the owner" }
$rel="$top\Release"; $v=(Get-Content "$rel\update.txt" -TotalCount 3)
if((Get-FileHash "$rel\Apex-Loader-Setup.exe").Hash -ne $v[2]){ throw 'the note does not belong to this installer' }
$tag='v'+(($v[0] -split '\.')[0..2] -join '.'); $there=@(Invoke-Hub release list --repo $repo --json tagName --jq '.[].tagName') -contains $tag
if($there -and -not $PageOnly){ $now=(& curl.exe -sSfL "https://github.com/$repo/releases/download/$tag/update.txt")[0]; if([version]$v[0] -le [version]$now){ throw "$now is already online, raise the build number first" } }

if(-not $AppOnly){
# The source, copied fresh each time. Only these folders and kinds of files go out: no games, no saves, no key
$all=Split-Path $top; $out="$top\GitHub\Source"; if(Test-Path $out){ Remove-Item $out -Recurse -Force }
$parts=@('Apex Loader\Source','Apex Loader\Source'),@('Megabonk Mod\Source','Megabonk\Source'),@('Megabonk Mod\Art','Megabonk\Art'),@('Apex Loader\Packages\poppy\mods\ApexPoppyPlaytime\mod','Poppy Playtime'),@('Apex Undertale\Source','Undertale\Source'),@('Apex How to Fish\Source','How to Fish\Source'),@('Apex How to Fish\Test','How to Fish\Test'),@('Apex Teardown\Source','Teardown\Source'),@('Apex Teardown\Test','Teardown\Test'),@('Apex Unity Games\Source','Unity Games\Source'),@('Apex Choo-Choo Charles\Source','Choo-Choo Charles\Source'),@('Apex Garrys Mod\Source','Garrys Mod\Source'),@('Apex Garrys Mod\Test','Garrys Mod\Test')
foreach($x in $parts){ $from="$all\$($x[0])"; if(-not (Test-Path $from)){ throw "$from is gone" }
  foreach($f in Get-ChildItem $from -Recurse -File | Where-Object { $_.Extension -in '.cs','.xaml','.ps1','.lua','.gml','.csx','.csproj','.py','.txt','.html','.manifest','.ico','.png','.jpg' -and $_.FullName -notmatch '\\(bin|obj|__pycache__)\\' }){ $to="$out\$($x[1])\$($f.FullName.Substring($from.Length+1))"; New-Item -ItemType Directory -Force (Split-Path $to) | Out-Null; Copy-Item -LiteralPath $f.FullName $to } }
$never=@("$env:USERNAME\",'<P>','<D>','BEGIN PRIVATE','@gmail','github_pat_','gho_','7656119',(Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Cryptography').MachineGuid)
foreach($f in Get-ChildItem "$top\GitHub" -Recurse -File -Force | Where-Object { $_.Name -ne 'push.ps1' }){ $x=[Text.Encoding]::GetEncoding(28591).GetString([IO.File]::ReadAllBytes($f.FullName)); foreach($w in $never){ if($x.IndexOf($w,[StringComparison]::OrdinalIgnoreCase) -ge 0){ throw "$($f.FullName) holds something private, nothing was sent" } } }

# The page, as one change. The address on it is GitHub's own one, so no private mail address gets out
Copy-Item "$PSScriptRoot\License.txt" "$top\GitHub\License.txt" -Force
$who=@{name='Apex Studios';email="$($me.id)+$($me.login)@users.noreply.github.com"}; $temp=[IO.Path]::GetTempFileName()
function Send-Hub($to,$what,$how='POST'){ [IO.File]::WriteAllText($temp,($what | ConvertTo-Json -Depth 6 -Compress),$enc); Invoke-Hub api -X $how "repos/$repo/git/$to" --input $temp | Out-String | ConvertFrom-Json }
$last=(Invoke-Hub api "repos/$repo/git/ref/heads/main" | Out-String | ConvertFrom-Json).object.sha; $base=(Invoke-Hub api "repos/$repo/git/commits/$last" | Out-String | ConvertFrom-Json).tree.sha
$known=@{}; foreach($x in (Invoke-Hub api "repos/$repo/git/trees/${base}?recursive=1" | Out-String | ConvertFrom-Json).tree){ $known[$x.sha]=1 }; $list=@(); $sent=0
foreach($f in Get-ChildItem "$top\GitHub" -Recurse -File -Force){
  $b=[IO.File]::ReadAllBytes($f.FullName); $h=[Security.Cryptography.SHA1]::Create(); $m=New-Object IO.MemoryStream; $head=[Text.Encoding]::ASCII.GetBytes("blob $($b.Length)`0"); $m.Write($head,0,$head.Length); $m.Write($b,0,$b.Length)
  $sha=[BitConverter]::ToString($h.ComputeHash($m.ToArray())).Replace('-','').ToLower()
  if(-not $known[$sha]){ $got=(Send-Hub 'blobs' @{content=[Convert]::ToBase64String($b);encoding='base64'}).sha; if($got -ne $sha){ throw "$($f.Name) arrived broken" }; $known[$sha]=1; $sent++ }
  $list+=@{path=$f.FullName.Substring("$top\GitHub\".Length).Replace('\','/');mode='100644';type='blob';sha=$sha} }
$tree=(Send-Hub 'trees' @{tree=$list}).sha
if($tree -ne $base){ $c=(Send-Hub 'commits' @{message=$(if($PageOnly){'Source and page'}else{"Apex Loader $($v[0])"});tree=$tree;parents=@($last);author=$who;committer=$who}).sha; Send-Hub 'refs/heads/main' @{sha=$c;force=$false} 'PATCH' | Out-Null }
Remove-Item $temp; "page: $($list.Count) files, $sent new or changed"; if($PageOnly){ return }
}
foreach($l in @('bug','d73a4a','Something does not work'),@('game suggestion','36a6ff','A game to add'),@('feedback','7fdcff','What people think'),@('planned','5ff0b0','Will be done')){ Invoke-Hub label create $l[0] --repo $repo --color $l[1] --description $l[2] --force | Out-Null }

$p=[version]$v[0]; $short=if($p.Build -gt 0){ $p.ToString(3) }else{ $p.ToString(2) }; $text=[IO.Path]::GetTempFileName(); [IO.File]::WriteAllText($text,$Notes,$enc)
if($there){ Invoke-Hub release upload $tag "$rel\Apex-Loader-Setup.exe" --repo $repo --clobber; Invoke-Hub release upload $tag "$rel\update.txt" --repo $repo --clobber; Invoke-Hub release edit $tag --repo $repo --notes-file $text --latest }
else { Invoke-Hub release create $tag "$rel\Apex-Loader-Setup.exe" "$rel\update.txt" --repo $repo --title "Apex Loader $short" --notes-file $text --latest }
Remove-Item $text

# What everybody gets now
$got="$env:TEMP\apex-loader-check"; New-Item -ItemType Directory -Force $got | Out-Null; $until=(Get-Date).AddMinutes(4)
# GitHub hands out the old files for a while after a change
while($true){
foreach($n in 'update.txt','Apex-Loader-Setup.exe'){ & curl.exe -sSfL --retry 3 -o "$got\$n" "https://github.com/$repo/releases/latest/download/$n"; if($LASTEXITCODE){ throw "$n cannot be downloaded" } }
if((Get-FileHash "$got\Apex-Loader-Setup.exe").Hash -ne $v[2] -or (Get-FileHash "$got\update.txt").Hash -ne (Get-FileHash "$rel\update.txt").Hash){ if((Get-Date) -gt $until){ throw 'It is on GitHub, but the download still gives the old file. Look again in a few minutes.' }; Start-Sleep 10 } else { break } }
"$tag is online, and the download is exactly the signed file"
