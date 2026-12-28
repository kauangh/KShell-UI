function Versao-Store { (Get-AppxPackage Microsoft.WindowsStore -ErrorAction SilentlyContinue | Select-Object -First 1).Version }
$v = Versao-Store
if (-not $v) {
    if ([Environment]::OSVersion.Version.Build -lt 19041) { throw (M 'p_oldwin' 'Microsoft Store') }
    Diga (M 'p_storewait')
    Start-Process "$env:SystemRoot\System32\wsreset.exe" -ArgumentList '-i' -WindowStyle Hidden
    for ($i = 0; $i -lt 72 -and -not $v; $i++) { Start-Sleep -Seconds 5; $v = Versao-Store }
}
if (-not $v) { throw (M 'p_storefail') }
Diga (M 'p_ok' "Microsoft Store $v")
