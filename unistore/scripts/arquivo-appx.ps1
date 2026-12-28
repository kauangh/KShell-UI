Diga (M 'p_install' (Split-Path $env:US_NOME -Leaf))
try { Add-AppxPackage -Path $env:US_NOME }
catch {
    if ($_.Exception.Message -match '0x80073CF3') { throw (M 'p_msixdep') }
    if ($_.Exception.Message -match '0x800B0109|0x800B0100') { throw (M 'p_msixsig') }
    throw
}
