$build = [Environment]::OSVersion.Version.Build
if ($build -lt 17763) { throw (M 'p_oldwin' 'Winget') }
if (-not (Achar-Winget)) {
    try { Add-AppxPackage -RegisterByFamilyName -MainPackage Microsoft.DesktopAppInstaller_8wekyb3d8bbwe } catch {}
    Start-Sleep -Seconds 3
}
if (-not (Achar-Winget)) {
    $arq = switch ($env:PROCESSOR_ARCHITECTURE) { 'ARM64' { 'arm64' } 'AMD64' { 'x64' } default { 'x86' } }
    $dir = Join-Path $env:TEMP ('us_winget_' + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory $dir | Out-Null
    try {
        $base = 'https://github.com/microsoft/winget-cli/releases/latest/download'
        Diga (M 'p_download' 'VCLibs, Windows App Runtime')
        Invoke-WebRequest "$base/DesktopAppInstaller_Dependencies.zip" -OutFile "$dir\deps.zip" -UseBasicParsing
        Expand-Archive "$dir\deps.zip" "$dir\deps"
        Diga (M 'p_download' 'Winget')
        Invoke-WebRequest "$base/Microsoft.DesktopAppInstaller_8wekyb3d8bbwe.msixbundle" -OutFile "$dir\winget.msixbundle" -UseBasicParsing
        $deps = @(Get-ChildItem "$dir\deps" -Recurse -Include *.appx, *.msix | Where-Object { $_.Directory.Name -eq $arq } | ForEach-Object { $_.FullName })
        Diga (M 'p_install' 'Winget')
        try { Add-AppxPackage -Path "$dir\winget.msixbundle" -DependencyPath $deps -ForceApplicationShutdown }
        catch {
            foreach ($d in $deps) { try { Add-AppxPackage -Path $d } catch {} }
            Add-AppxPackage -Path "$dir\winget.msixbundle" -ForceApplicationShutdown
        }
    } finally { Remove-Item $dir -Recurse -Force -ErrorAction SilentlyContinue }
    Start-Sleep -Seconds 3
}
$w = Achar-Winget
if (-not $w) { throw (M 'p_relogin' 'Winget') }
$v = & $w --version
if ($LASTEXITCODE -ne 0) { throw (M 'p_relogin' 'Winget') }
Diga (M 'p_ok' "Winget $v")
