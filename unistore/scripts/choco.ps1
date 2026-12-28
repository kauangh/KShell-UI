$choco = Join-Path $env:ProgramData 'chocolatey\bin\choco.exe'
if (-not (Test-Path $choco)) {
    Diga (M 'p_download' 'Chocolatey')
    $f = Join-Path $env:TEMP ('us_choco_' + [guid]::NewGuid().ToString('N') + '.ps1')
    Invoke-WebRequest 'https://community.chocolatey.org/install.ps1' -OutFile $f -UseBasicParsing
    try { & $f } finally { Remove-Item $f -Force -ErrorAction SilentlyContinue }
}
if (-not (Test-Path $choco)) { throw (M 'p_fail' 'Chocolatey') }
Diga (M 'p_ok' "Chocolatey $(& $choco --version)")
