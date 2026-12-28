Preparar-NuGetProvider
Diga (M 'p_install' 'PowerShellGet')
Install-Module PowerShellGet -Repository PSGallery -Scope CurrentUser -Force -AllowClobber -SkipPublisherCheck
$m = Get-Module PowerShellGet -ListAvailable | Sort-Object Version -Descending | Select-Object -First 1
if (-not $m -or $m.Version -lt [version]'2.0') { throw (M 'p_fail' 'PowerShellGet') }
Diga (M 'p_ok' "PowerShellGet $($m.Version)")
