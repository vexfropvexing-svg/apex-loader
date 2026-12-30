param([string]$Setup,[string]$Out,[string]$Version)
# Signs an installer. The two files in the "Release" folder are what goes online, together, as one release.
$ErrorActionPreference='Stop'; $top=Split-Path $PSScriptRoot
if(-not $Setup){ $Setup="$top\Apex Loader Setup.exe" }; if(-not $Out){ $Out="$top\Release" }
if(-not $Version){ $Version=(Get-Item $Setup).VersionInfo.FileVersion }
$key=Join-Path (Split-Path $top) 'Apex Loader signing key (keep private)\key.xml'
New-Item -ItemType Directory -Force $Out | Out-Null; Copy-Item $Setup "$Out\Apex-Loader-Setup.exe" -Force
$note="$Version`n$((Get-Item $Setup).Length)`n$((Get-FileHash $Setup -Algorithm SHA256).Hash)"
$rsa=New-Object Security.Cryptography.RSACryptoServiceProvider; $rsa.PersistKeyInCsp=$false; $rsa.FromXmlString([IO.File]::ReadAllText($key))
$sign=[Convert]::ToBase64String($rsa.SignData([Text.Encoding]::UTF8.GetBytes($note),'SHA256')); $rsa.Dispose()
[IO.File]::WriteAllText("$Out\update.txt","$note`n$sign`n"); "signed $Version in $Out"
