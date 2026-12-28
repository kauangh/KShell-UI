$guid = '{56EB18F8-B008-4CBD-B6D2-8C97FE7E9062}'
$pf86 = ${env:ProgramFiles(x86)}; if (-not $pf86) { $pf86 = $env:ProgramFiles }
$pastas = @("$pf86\Microsoft\Edge", "$env:ProgramFiles\Microsoft\Edge", "$env:LOCALAPPDATA\Microsoft\Edge") | Select-Object -Unique

function Edge-Existe { [bool]($pastas | Where-Object { Test-Path "$_\Application\msedge.exe" }) }
function Fechar-Edge { Get-Process msedge, MicrosoftEdgeUpdate -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue; Start-Sleep -Seconds 1 }
function Esperar-Saida([int]$s) { for ($i = 0; $i -lt $s -and (Edge-Existe); $i++) { Start-Sleep -Seconds 1 } }

function Rodar-Setup([bool]$semWindir) {
    Fechar-Edge
    foreach ($p in $pastas) {
        $setup = Get-Item "$p\Application\*\Installer\setup.exe" -ErrorAction SilentlyContinue | Sort-Object LastWriteTime | Select-Object -Last 1
        if (-not $setup) { continue }
        $nivel = if ($p -like "$env:LOCALAPPDATA*") { '--user-level' } else { '--system-level' }
        $i = New-Object System.Diagnostics.ProcessStartInfo $setup.FullName, "--uninstall --msedge --channel=stable $nivel --verbose-logging --force-uninstall"
        $i.UseShellExecute = $false
        if ($semWindir) { $i.EnvironmentVariables.Remove('windir') }
        $x = [System.Diagnostics.Process]::Start($i)
        if ($x.WaitForExit(180000)) { Diga (M 'p_code' $x.ExitCode) } else { Diga (M 'p_code' '-') }
    }
    Esperar-Saida 20
}

if (Edge-Existe) {
    $dev = 'HKLM:\SOFTWARE\WOW6432Node\Microsoft\EdgeUpdateDev'
    if (-not (Test-Path $dev)) { New-Item $dev -Force | Out-Null }
    Set-ItemProperty $dev -Name AllowUninstall -Value '' -Type String -Force
    Remove-ItemProperty "HKLM:\SOFTWARE\WOW6432Node\Microsoft\EdgeUpdate\ClientState\$guid" -Name experiment_control_labels -Force -ErrorAction SilentlyContinue

    Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\*', 'HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\*' -ErrorAction SilentlyContinue |
        Where-Object { $_.DisplayName -eq 'Microsoft Edge' -and $_.PSChildName -match '^\{[0-9A-Fa-f\-]{36}\}$' } | ForEach-Object {
            Diga (M 'p_remove' 'Edge MSI')
            Fechar-Edge
            Start-Process msiexec.exe -ArgumentList "/x $($_.PSChildName) /qn /norestart REBOOT=ReallySuppress" -Wait
        }
}

if (Edge-Existe) {
    Diga (M 'p_method' 1)
    $uwp = "$env:SystemRoot\SystemApps\Microsoft.MicrosoftEdge_8wekyb3d8bbwe"
    $criouPasta = -not (Test-Path $uwp); $criouArq = -not (Test-Path "$uwp\MicrosoftEdge.exe")
    try {
        if ($criouArq) { New-Item "$uwp\MicrosoftEdge.exe" -ItemType File -Force | Out-Null }
        Rodar-Setup $false
    } catch { Diga "  $($_.Exception.Message)" }
    finally {
        if ($criouPasta) { Remove-Item $uwp -Recurse -Force -ErrorAction SilentlyContinue }
        elseif ($criouArq) { Remove-Item "$uwp\MicrosoftEdge.exe" -Force -ErrorAction SilentlyContinue }
    }
}
if (Edge-Existe) {
    Diga (M 'p_method' 2)
    try { Rodar-Setup $true } catch { Diga "  $($_.Exception.Message)" }
}
if (Edge-Existe) {
    Diga (M 'p_method' 3)
    Fechar-Edge
    foreach ($p in $pastas) { if (Test-Path "$p\Application") { Remove-Item "$p\Application" -Recurse -Force -ErrorAction SilentlyContinue } }
    if (-not (Edge-Existe)) {
        foreach ($k in 'HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\Microsoft Edge', "HKLM:\SOFTWARE\WOW6432Node\Microsoft\EdgeUpdate\Clients\$guid", "HKLM:\SOFTWARE\WOW6432Node\Microsoft\EdgeUpdate\ClientState\$guid", 'HKLM:\SOFTWARE\Clients\StartMenuInternet\Microsoft Edge', 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\msedge.exe') {
            Remove-Item $k -Recurse -Force -ErrorAction SilentlyContinue
        }
        Remove-ItemProperty 'HKLM:\SOFTWARE\RegisteredApplications' -Name 'Microsoft Edge' -Force -ErrorAction SilentlyContinue
    }
}
if (Edge-Existe) { throw (M 'p_edgefail') }

foreach ($l in "$env:ProgramData\Microsoft\Windows\Start Menu\Programs\Microsoft Edge.lnk", "$env:PUBLIC\Desktop\Microsoft Edge.lnk", "$env:USERPROFILE\Desktop\Microsoft Edge.lnk", "$env:APPDATA\Microsoft\Internet Explorer\Quick Launch\Microsoft Edge.lnk", "$env:APPDATA\Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar\Microsoft Edge.lnk") {
    Remove-Item $l -Force -ErrorAction SilentlyContinue
}
if ($env:US_BLOQUEAR -eq '1') {
Diga (M 'p_noblock')
$pol = 'HKLM:\SOFTWARE\Policies\Microsoft\EdgeUpdate'
if (-not (Test-Path $pol)) { New-Item $pol -Force | Out-Null }
Set-ItemProperty $pol -Name "Install$guid" -Value 0 -Type DWord -Force
}
