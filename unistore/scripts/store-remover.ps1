$p = Get-AppxPackage Microsoft.WindowsStore
if (-not $p) { exit 0 }
$p | Remove-AppxPackage
if (Get-AppxPackage Microsoft.WindowsStore) { throw (M 'p_failrem' 'Microsoft Store') }
