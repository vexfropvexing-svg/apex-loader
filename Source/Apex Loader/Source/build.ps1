param([switch]$Test)
# Builds the app and the installer with what is already on this PC: the .NET compiler and the .NET Framework that comes with Windows
$ErrorActionPreference='Stop'
$src=$PSScriptRoot; $top=Split-Path $src; $work=Join-Path $env:TEMP $(if($Test){'apex-loader-test'}else{'apex-loader-build'})
$fw='C:\Windows\Microsoft.NET\Framework64\v4.0.30319'; $csc=(Get-ChildItem 'C:\Program Files\dotnet\sdk\*\Roslyn\bincore\csc.dll' | Select-Object -Last 1).FullName
New-Item -ItemType Directory -Force $work | Out-Null
$refs=@('mscorlib','System','System.Core','System.Drawing','System.Windows.Forms','System.Xaml','System.Web.Extensions','System.IO.Compression','System.IO.Compression.FileSystem' | ForEach-Object { "$fw\$_.dll" })+@('WindowsBase','PresentationCore','PresentationFramework','UIAutomationTypes','UIAutomationProvider' | ForEach-Object { "$fw\WPF\$_.dll" })

# The icon, drawn from the same mountain as the logo
if (-not (Test-Path "$src\Icon.ico")) {
  Add-Type -AssemblyName System.Drawing
  $sizes=16,24,32,48,64,128,256; $pngs=foreach($n in $sizes){
    $b=New-Object Drawing.Bitmap $n,$n; $g=[Drawing.Graphics]::FromImage($b); $g.SmoothingMode='AntiAlias'; $k=$n/64.0
    $p=New-Object Drawing.Drawing2D.GraphicsPath; $r=14*$k; $e=$n-1; $p.AddArc(0,0,2*$r,2*$r,180,90); $p.AddArc($e-2*$r,0,2*$r,2*$r,270,90); $p.AddArc($e-2*$r,$e-2*$r,2*$r,2*$r,0,90); $p.AddArc(0,$e-2*$r,2*$r,2*$r,90,90); $p.CloseFigure()
    $g.FillPath((New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(16,32,51))),$p)
    $f={ param($pts,$c) $a=[Drawing.PointF[]]@($pts | ForEach-Object { New-Object Drawing.PointF ([float](($_[0]*1.15+9)*$k)),([float](($_[1]*1.15+12.5)*$k)) }); $g.FillPolygon((New-Object Drawing.SolidBrush $c),$a) }
    & $f @(@(20,0),@(40,34),@(29,34),@(20,18),@(11,34),@(0,34)) ([Drawing.Color]::FromArgb(243,248,252)); & $f @(@(20,0),@(26.5,11),@(22.5,14.5),@(20,11.5),@(17.5,14.5),@(13.5,11)) ([Drawing.Color]::FromArgb(127,220,255))
    $m=New-Object IO.MemoryStream; $b.Save($m,[Drawing.Imaging.ImageFormat]::Png); ,$m.ToArray() }
  $o=New-Object IO.MemoryStream; $w=New-Object IO.BinaryWriter $o; $w.Write([int16]0); $w.Write([int16]1); $w.Write([int16]$sizes.Count); $at=6+16*$sizes.Count
  for($i=0;$i -lt $sizes.Count;$i++){ $w.Write([byte]($sizes[$i]%256)); $w.Write([byte]($sizes[$i]%256)); $w.Write([int16]0); $w.Write([int16]1); $w.Write([int16]32); $w.Write([int]$pngs[$i].Length); $w.Write([int]$at); $at+=$pngs[$i].Length }
  foreach($x in $pngs){ $w.Write([byte[]]$x) }; [IO.File]::WriteAllBytes("$src\Icon.ico",$o.ToArray())
}

function Build($out,$files,$res){
  $a=@('exec',$csc,'/nologo','/noconfig','/nostdlib+','/target:winexe','/platform:x64','/optimize+','/langversion:latest','/nowarn:1701,1702',"/out:$out","/win32icon:$src\Icon.ico","/win32manifest:$src\App.manifest")
  if($Test){$a+='/define:TEST'}; $a+=$refs | ForEach-Object { "/r:$_" }; $a+=$res | ForEach-Object { "/resource:$($_[0]),$($_[1])" }; $a+=$files | ForEach-Object { "$src\$_" }
  & dotnet $a; if($LASTEXITCODE){ throw "build failed: $out" }
}
$look=@(@("$src\Style.xaml",'Style.xaml'),@("$src\Icon.ico",'Icon.ico'))
$pay="$work\payload"; New-Item -ItemType Directory -Force $pay | Out-Null
Build "$pay\Apex Loader.exe" @('Core.cs','Patch.cs','Undertale.cs','Teardown.cs','Update.cs','Feedback.cs','Push.cs','Options.cs','Injector.cs','Ui.cs','App.cs','Test.cs') ($look+@(,@("$src\App.xaml",'App.xaml'))+@(,@("$src\License.txt",'License.txt')))
"app $((Get-Item "$pay\Apex Loader.exe").Length)"

# What goes into the games
Copy-Item "$src\License.txt" "$pay\License.txt" -Force
foreach($d in 'Packages','Licenses'){ & robocopy "$top\$d" "$pay\$d" /MIR /NJH /NJS /NDL /NFL /NP | Out-Null }; $global:LASTEXITCODE=0
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip="$work\payload.zip"; if(Test-Path $zip){ Remove-Item $zip }
[IO.Compression.ZipFile]::CreateFromDirectory($pay,$zip,'Optimal',$false)
$setup=if($Test){"$work\Setup.exe"}else{"$top\Apex Loader Setup.exe"}
Build $setup @('Core.cs','Patch.cs','Undertale.cs','Teardown.cs','Ui.cs','Setup.cs') ($look+@(,@("$src\Setup.xaml",'Setup.xaml'))+@(,@("$src\License.txt",'License.txt'))+@(,@($zip,'Payload.zip')))
"setup $([math]::Round((Get-Item $setup).Length/1MB,1)) MB: $setup"
