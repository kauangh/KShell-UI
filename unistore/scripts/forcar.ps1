$id = $env:US_NOME; $titulo = $env:US_TITULO
$raizes = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall', 'HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall', 'HKCU:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall'

function Pasta-Segura([string]$p) {
    if (-not $p) { return $null }
    $p = [Environment]::ExpandEnvironmentVariables($p.Trim().Trim('"')).TrimEnd('\')
    if ($p -notmatch '^[A-Za-z]:\\' -or $p -match '\\\.\.(\\|$)' -or -not (Test-Path -LiteralPath $p -PathType Container)) { return $null }
    $bases = @($env:ProgramFiles, ${env:ProgramFiles(x86)}, $env:ProgramData, $env:LOCALAPPDATA, $env:APPDATA, "$env:LOCALAPPDATA\Programs") | Where-Object { $_ }
    $dentro = $bases | Where-Object { $p.StartsWith("$_\", [StringComparison]::OrdinalIgnoreCase) }
    if (-not $dentro -or $bases -contains $p) { return $null }
    if ((Split-Path $p -Leaf) -match '^(Microsoft|Common Files|Windows.*|WindowsApps|Packages|Package Cache|Temp|Programs|Google|Adobe|Intel|NVIDIA.*|AMD|Mozilla|ModifiableWindowsApps|dotnet)$') { return $null }
    return $p
}
function Achar-Chaves {
    if ($id -match '^ARP\\(Machine|User)\\(X64|X86|Arm64|Arm)\\(.+)$') {
        $nome = $Matches[3]
        return @($raizes | ForEach-Object { Get-Item -LiteralPath "$_\$nome" -ErrorAction SilentlyContinue })
    }
    return @($raizes | ForEach-Object { Get-ChildItem $_ -ErrorAction SilentlyContinue } | Where-Object { $_.GetValue('DisplayName') -eq $titulo })
}
function Fechar-DaPasta([string]$p) {
    if (-not $p) { return }
    Get-Process | Where-Object { $_.Path -and $_.Path.StartsWith("$p\", [StringComparison]::OrdinalIgnoreCase) } | ForEach-Object { Diga (M 'p_closing' $_.ProcessName); Stop-Process $_ -Force -ErrorAction SilentlyContinue }
}

if ($env:US_RISCO -eq '1') {
    Diga (M 'p_restore')
    try { Checkpoint-Computer -Description 'Universal Store' -RestorePointType MODIFY_SETTINGS -WarningAction Stop }
    catch { Diga ((M 'p_norestore') + ' ' + $_.Exception.Message) }
}

$pacotes = @()
if ($id -like 'MSIX\*') { $cheio = $id.Substring(5); $pacotes = @(Get-AppxPackage -AllUsers | Where-Object { $_.PackageFullName -eq $cheio }) }
else {
    $chaves0 = @(Achar-Chaves)
    if ($chaves0.Count -eq 0) {
        $fam = @(Get-StartApps | Where-Object { $_.Name -eq $titulo -and $_.AppID -like '*!*' } | ForEach-Object { ($_.AppID -split '!')[0] } | Select-Object -Unique)
        if ($fam.Count -eq 1) { $pacotes = @(Get-AppxPackage -AllUsers | Where-Object { $_.PackageFamilyName -eq $fam[0] }) }
    }
}
if ($pacotes.Count -gt 0) {
    $loja = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Appx\AppxAllUserStore'
    foreach ($p in $pacotes) {
        $pfn = $p.PackageFamilyName
        Diga (M 'p_remove' $p.Name)
        $marcas = @()
        if ($p.NonRemovable -or $p.SignatureKind -eq 'System') {
            if (Get-Command Set-NonRemovableAppsPolicy -ErrorAction SilentlyContinue) { try { Set-NonRemovableAppsPolicy -Online -PackageFamilyName $pfn -NonRemovable 0 | Out-Null } catch {} }
            $sids = @('S-1-5-18') + @(Get-ChildItem $loja -ErrorAction SilentlyContinue | Where-Object { $_.PSChildName -like 'S-1-5-21-*' } | ForEach-Object { $_.PSChildName })
            foreach ($s in $sids) { $k = "$loja\EndOfLife\$s\$pfn"; if (-not (Test-Path $k)) { New-Item $k -Force | Out-Null; $marcas += $k } }
        }
        Get-AppxProvisionedPackage -Online | Where-Object { $_.DisplayName -eq $p.Name } | ForEach-Object { try { Remove-AppxProvisionedPackage -Online -PackageName $_.PackageName | Out-Null } catch {} }
        try { Remove-AppxPackage -Package $p.PackageFullName -AllUsers }
        catch { try { Remove-AppxPackage -Package $p.PackageFullName } catch { Diga "  $($_.Exception.Message)" } }
        foreach ($k in $marcas) { Remove-Item $k -Recurse -Force -ErrorAction SilentlyContinue }
        if (Get-AppxPackage -AllUsers | Where-Object { $_.PackageFullName -eq $p.PackageFullName -and ($_.PackageUserInformation | Where-Object { "$($_.InstallState)" -eq 'Installed' }) }) { throw (M 'p_failrem' $p.Name) }
    }
    exit 0
}

$chaves = @(Achar-Chaves)
if ($chaves.Count -eq 0) { throw (M 'p_nounins' $titulo) }
foreach ($c in $chaves) {
    $caminho = $c.PSPath
    $cmd = [string]$c.GetValue('QuietUninstallString'); $quieto = [bool]$cmd
    if (-not $cmd) { $cmd = [string]$c.GetValue('UninstallString') }
    $pasta = Pasta-Segura ([string]$c.GetValue('InstallLocation'))
    Fechar-DaPasta $pasta
    if ($c.PSChildName -match '^\{[0-9A-Fa-f\-]{36}\}$' -and ($c.GetValue('WindowsInstaller') -eq 1 -or $cmd -match 'msiexec')) {
        Diga (M 'p_remove' $titulo)
        $x = Start-Process msiexec.exe -ArgumentList "/x $($c.PSChildName) /qn /norestart REBOOT=ReallySuppress" -Wait -PassThru
        Diga (M 'p_code' $x.ExitCode)
    } elseif ($cmd) {
        $exe = $null; $arg = ''
        if ($cmd -match '^\s*"([^"]+)"\s*(.*)$') { $exe = $Matches[1]; $arg = $Matches[2] }
        elseif ($cmd -match '^\s*(.+?\.exe)\s*(.*)$') { $exe = $Matches[1]; $arg = $Matches[2] }
        if ($exe) { $exe = [Environment]::ExpandEnvironmentVariables($exe) }
        if ($exe -and (Test-Path -LiteralPath $exe)) {
            if (-not $quieto -and (Split-Path $exe -Leaf) -match '^unins\d+\.exe$') { $arg += ' /VERYSILENT /SUPPRESSMSGBOXES /NORESTART'; $quieto = $true }
            Diga $(if ($quieto) { M 'p_remove' $titulo } else { M 'p_uninst' })
            $h = @{ FilePath = $exe; PassThru = $true }; if ($arg.Trim()) { $h.ArgumentList = $arg.Trim() }
            $x = Start-Process @h
            [void]$x.WaitForExit(600000)
            for ($i = 0; $i -lt 60 -and (Test-Path -LiteralPath $caminho) -and (Test-Path -LiteralPath $exe); $i++) { Start-Sleep -Seconds 1 }
        } else { Diga (M 'p_nounins' $titulo) }
    }
    if (Test-Path -LiteralPath $caminho) {
        Diga (M 'p_force')
        if ($pasta) {
            Fechar-DaPasta $pasta
            Get-CimInstance Win32_Service | Where-Object { $_.PathName -and $_.PathName.Trim('"').StartsWith("$pasta\", [StringComparison]::OrdinalIgnoreCase) } | ForEach-Object { Diga (M 'p_remove' $_.Name); Stop-Service $_.Name -Force -ErrorAction SilentlyContinue; & sc.exe delete $_.Name | Out-Null }
            Diga (M 'p_remove' $pasta)
            Remove-Item -LiteralPath $pasta -Recurse -Force -ErrorAction SilentlyContinue
            if (Test-Path -LiteralPath $pasta) { throw (M 'p_inuse' $pasta) }
        }
        Remove-Item -LiteralPath $caminho -Recurse -Force
        if (Test-Path -LiteralPath $caminho) { throw (M 'p_failrem' $titulo) }
        if (-not $pasta) { Diga ('AVISO: ' + (M 'p_files' $titulo)); continue }
    }
}
