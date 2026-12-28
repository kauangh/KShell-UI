$ErrorActionPreference = 'SilentlyContinue'
$s = Get-AppxPackage Microsoft.WindowsStore | Select-Object -First 1
if ($s) { "@@`tstore`t$($s.Version)" }
$g = Get-Module PowerShellGet -ListAvailable | Sort-Object Version -Descending | Select-Object -First 1
if ($g) { "@@`tpsget`t$($g.Version)" }
$r = Get-Module Microsoft.PowerShell.PSResourceGet -ListAvailable | Sort-Object Version -Descending | Select-Object -First 1
if ($r) { "@@`tpsresource`t$($r.Version)" }
exit 0
