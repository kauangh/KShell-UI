$nome = $env:US_NOME
$novo = $env:US_METODO -eq 'psresource'
if ($novo) { Import-Module Microsoft.PowerShell.PSResourceGet }
switch ($env:US_ACAO) {
    'listar' {
        if ($novo) { Get-InstalledPSResource -Scope CurrentUser -ErrorAction SilentlyContinue | Group-Object Name | ForEach-Object { $m = $_.Group | Sort-Object Version -Descending | Select-Object -First 1; "@@`t$($m.Name)`t$($m.Version)" } }
        else { Get-InstalledModule -ErrorAction SilentlyContinue | ForEach-Object { "@@`t$($_.Name)`t$($_.Version)" } }
    }
    'instalar' {
        if ($novo) { Install-PSResource -Name $nome -Scope CurrentUser -TrustRepository -AcceptLicense }
        else { Preparar-NuGetProvider; Install-Module -Name $nome -Repository PSGallery -Scope CurrentUser -Force -AllowClobber }
        if (-not (Get-Module $nome -ListAvailable)) { throw (M 'p_fail' $nome) }
        Diga (M 'p_ok' $nome)
    }
    'atualizar' {
        if ($novo) { Update-PSResource -Name $nome -Scope CurrentUser -TrustRepository -AcceptLicense } else { Update-Module -Name $nome -Force }
    }
    'remover' {
        if ($novo) { Uninstall-PSResource -Name $nome -Scope CurrentUser -SkipDependencyCheck } else { Uninstall-Module -Name $nome -AllVersions -Force }
    }
}
exit 0
