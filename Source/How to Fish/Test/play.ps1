param([string[]]$Parts,[int]$Seconds=50)
# Starts the test copy once per part on a desktop of its own, so no window or key ever reaches the person at the PC
Add-Type @"
using System;using System.Runtime.InteropServices;
public class Hidden{
[StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]struct SI{public int cb;public string r;public string desk;public string title;public int x,y,xs,ys,xc,yc,fill,flags;public short show,r2;public IntPtr r3,i,o,e;}
[StructLayout(LayoutKind.Sequential)]struct PI{public IntPtr p,t;public int pid,tid;}
[DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern IntPtr CreateDesktop(string n,IntPtr d,IntPtr m,int f,uint a,IntPtr s);
[DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern bool CreateProcess(string a,string c,IntPtr p,IntPtr t,bool i,uint f,IntPtr e,string dir,ref SI si,out PI pi);
static IntPtr d;
public static int Run(string exe,string dir){ if(d==IntPtr.Zero)d=CreateDesktop("ApexTest",IntPtr.Zero,IntPtr.Zero,0,0x10000000,IntPtr.Zero); if(d==IntPtr.Zero)throw new Exception("no desktop"); var s=new SI();s.cb=Marshal.SizeOf(s);s.desk="ApexTest"; PI p; if(!CreateProcess(exe,null,IntPtr.Zero,IntPtr.Zero,false,0,IntPtr.Zero,dir,ref s,out p))throw new Exception("start "+Marshal.GetLastWin32Error()); return p.pid; }
}
"@
$c="$PSScriptRoot\game"; $o="$PSScriptRoot\out"; New-Item -ItemType Directory -Force $o | Out-Null; $env:APEX_OUT=$o
foreach($p in $Parts){ Remove-Item "$o\log_$p.txt" -ErrorAction SilentlyContinue; $env:APEX_PART=$p; $id=[Hidden]::Run("$c\How to Fish.exe",$c); $q=Get-Process -Id $id; $end=(Get-Date).AddSeconds($Seconds); while((Get-Date) -lt $end -and -not $q.HasExited){ Start-Sleep -Milliseconds 500 }
 "=== $p finished: $($q.HasExited)"; if(-not $q.HasExited){ Stop-Process -Id $id -Force }; if(Test-Path "$o\log_$p.txt"){ Get-Content "$o\log_$p.txt" } else { 'no log' } }