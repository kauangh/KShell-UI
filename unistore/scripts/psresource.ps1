Preparar-NuGetProvider
Diga (M 'p_install' 'PSResourceGet')
Install-Module Microsoft.PowerShell.PSResourceGet -Repository PSGallery -Scope CurrentUser -Force -AllowClobber
$m = Get-Module Microsoft.PowerShell.PSResourceGet -ListAvailable | Sort-Object Version -Descending | Select-Object -First 1
if (-not $m) { throw (M 'p_fail' 'PSResourceGet') }
Diga (M 'p_ok' "PSResourceGet $($m.Version)")
