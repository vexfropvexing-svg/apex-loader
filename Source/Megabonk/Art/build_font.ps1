param([string]$Font,[string]$Out)
# Turns the free Inter font (it comes with Blender, SIL Open Font License) into font.png and font.txt for the menu.
New-Item -ItemType Directory -Force $Out | Out-Null
Copy-Item $Font "$Out\Inter.woff2" -Force; Copy-Item "$PSScriptRoot\font_sheet.html" "$Out\font_sheet.html" -Force
$edge='C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe'; $page='file:///'+("$Out\font_sheet.html" -replace '\\','/')
$common=@('--headless=new','--disable-gpu','--hide-scrollbars','--allow-file-access-from-files','--no-first-run','--force-device-scale-factor=1','--virtual-time-budget=6000','--window-size=2048,2048')
$a=Start-Process $edge -ArgumentList ($common+@("--user-data-dir=`"$env:TEMP\claude\apex-edge`"","--screenshot=`"$Out\font.png`"","`"$page`"")) -PassThru -WindowStyle Hidden
$b=Start-Process $edge -ArgumentList ($common+@("--user-data-dir=`"$env:TEMP\claude\apex-edge2`"",'--dump-dom',"`"$page`"")) -PassThru -WindowStyle Hidden -RedirectStandardOutput "$Out\dom.txt"
foreach($p in $a,$b){ if(-not $p.WaitForExit(30000)){ $p.Kill() } }
# The browser hands its work to a second process, so the list can arrive a moment later
$dom=''; for($n=0;$n -lt 60 -and -not $dom.Contains("`nused ");$n++){ Start-Sleep -Milliseconds 200; try { $file=New-Object IO.FileStream "$Out\dom.txt",'Open','Read','ReadWrite'; $reader=New-Object IO.StreamReader $file,([Text.Encoding]::UTF8); $dom=$reader.ReadToEnd(); $reader.Close() } catch {} }
$i=$dom.IndexOf('<pre id="out">'); $j=$dom.IndexOf('</pre>',$i)
$list=$dom.Substring($i+14,$j-$i-14); [IO.File]::WriteAllText("$Out\font.txt",$list,(New-Object Text.UTF8Encoding $false)); Remove-Item "$Out\font_sheet.html"
"picture $(Test-Path "$Out\font.png"), $(($list -split "`n").Count) lines, $(($list -split "`n")[-1])"
