$raiz = if ($env:SCOOP) { $env:SCOOP } else { Join-Path $env:USERPROFILE 'scoop' }
$scoop = Join-Path $raiz 'shims\scoop.ps1'
if (-not (Test-Path $scoop)) {
    Diga (M 'p_download' 'Scoop')
    $f = Join-Path $env:TEMP ('us_scoop_' + [guid]::NewGuid().ToString('N') + '.ps1')
    Invoke-WebRequest 'https://get.scoop.sh' -OutFile $f -UseBasicParsing
    $admin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
    try { if ($admin) { & $f -RunAsAdmin } else { & $f } } finally { Remove-Item $f -Force -ErrorAction SilentlyContinue }
    Atualizar-Path
}
if (-not (Test-Path $scoop)) { throw (M 'p_fail' 'Scoop') }
$ErrorActionPreference = 'Continue'
if (-not (Get-Command git.exe -ErrorAction SilentlyContinue)) {
    Diga (M 'p_dep' 'Git')
    & $scoop install git
    Atualizar-Path
}
if (-not (Test-Path (Join-Path $raiz 'buckets\extras'))) {
    Diga (M 'p_dep' 'extras')
    & $scoop bucket add extras
}
Diga (M 'p_ok' 'Scoop')
exit 0
