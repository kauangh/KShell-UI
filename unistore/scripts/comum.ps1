$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
try { [Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false) } catch {}
try { [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12 } catch {}

function Diga([string]$t) { Write-Host $t }
function M([string]$chave, $valor) { if ($null -eq $valor) { return $Textos[$chave] }; return $Textos[$chave] -f $valor }

function Atualizar-Path {
    $m = [Environment]::GetEnvironmentVariable('Path', 'Machine')
    $u = [Environment]::GetEnvironmentVariable('Path', 'User')
    $env:Path = "$m;$u"
}

function Achar-Winget {
    $p = Join-Path $env:LOCALAPPDATA 'Microsoft\WindowsApps\winget.exe'
    if (Test-Path $p) { return $p }
    $c = Get-Command winget.exe -ErrorAction SilentlyContinue
    if ($c) { return $c.Source }
    return $null
}

function Instalar-PeloWinget([string]$id) {
    $w = Achar-Winget
    if (-not $w) { throw (M 'p_fail' 'Winget') }
    Diga "winget install $id"
    & $w install --id $id --exact --source winget --silent --accept-package-agreements --accept-source-agreements --disable-interactivity | ForEach-Object { Diga $_ }
    $rc = $LASTEXITCODE
    if (@(0, -1978335189, -1978335135, -1978334967) -notcontains $rc) {
        throw ((M 'p_fail' $id) + (' 0x{0:X8}' -f $rc))
    }
    Atualizar-Path
}

function Confirmar-Comando([string]$nome, [string[]]$lugares) {
    Atualizar-Path
    $c = Get-Command $nome -CommandType Application -ErrorAction SilentlyContinue |
        Where-Object { $_.Source -notlike '*\Microsoft\WindowsApps\python*' } | Select-Object -First 1
    if ($c) { Diga (M 'p_ok' $c.Source); return }
    foreach ($l in $lugares) {
        $a = Get-Item $l -ErrorAction SilentlyContinue | Select-Object -First 1
        if ($a) { Diga (M 'p_ok' $a.FullName); return }
    }
    throw (M 'p_relogin' $nome)
}

function Preparar-NuGetProvider {
    $p = Get-PackageProvider -ListAvailable -ErrorAction SilentlyContinue | Where-Object { $_.Name -eq 'NuGet' -and $_.Version -ge [version]'2.8.5.201' }
    if (-not $p) {
        Diga (M 'p_dep' 'NuGet')
        Install-PackageProvider -Name NuGet -MinimumVersion 2.8.5.201 -Scope CurrentUser -Force | Out-Null
    }
    if (-not (Get-PSRepository -Name PSGallery -ErrorAction SilentlyContinue)) { Register-PSRepository -Default }
}
