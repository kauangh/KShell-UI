$raiz = if ($env:SCOOP) { $env:SCOOP } else { Join-Path $env:USERPROFILE 'scoop' }
$scoop = Join-Path $raiz 'shims\scoop.ps1'
if (-not (Test-Path $scoop)) { throw (M 'p_fail' 'Scoop') }
$ErrorActionPreference = 'Continue'
$nome = $env:US_NOME
$app = ($nome -split '/')[-1]
$atual = Join-Path $raiz "apps\$app\current"
switch ($env:US_ACAO) {
    'buscar'  { & $scoop search ([regex]::Escape($nome)) | Where-Object { $_.Name } | ForEach-Object { "@@`t$($_.Name)`t$($_.Version)`t$($_.Source)" }; exit 0 }
    'listar'  { & $scoop list | Where-Object { $_.Name } | ForEach-Object { "@@`t$($_.Name)`t$($_.Version)`t$($_.Source)" }; exit 0 }
    'novas'   { & $scoop update | Out-Null; & $scoop status | Where-Object { $_.'Latest Version' } | ForEach-Object { "@@`t$($_.Name)`t$($_.'Installed Version')`t$($_.'Latest Version')" }; exit 0 }
    'instalar' {
        if ($nome -match '/') {
            $b = ($nome -split '/')[0]
            if (-not (Test-Path (Join-Path $raiz "buckets\$b"))) {
                if (-not (Get-Command git.exe -ErrorAction SilentlyContinue)) { Diga (M 'p_dep' 'Git'); & $scoop install git; Atualizar-Path }
                Diga (M 'p_dep' $b)
                & $scoop bucket add $b
            }
        }
        & $scoop install $nome
        if (-not (Test-Path $atual)) { throw (M 'p_fail' $nome) }
    }
    'atualizar' { & $scoop update $app; if (-not (Test-Path $atual)) { throw (M 'p_fail' $app) } }
    'remover'   { & $scoop uninstall $app; if (Test-Path $atual) { throw (M 'p_failrem' $app) } }
}
exit 0
