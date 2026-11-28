<#
.SYNOPSIS
  Resumo do repositório para revisão e commit: separa alterações de código das de bin/obj versionados e
  aponta arquivos que não deveriam entrar no Git. Somente leitura.
.OUTPUTS
  0 = nada indevido entre os arquivos novos ou preparados; 4 = há arquivo indevido preparado ou novo; 3 = não é repositório Git.
#>
[CmdletBinding()]
param()
. (Join-Path $PSScriptRoot 'comum.ps1')
$ErrorActionPreference = 'Continue'
$status = @(& git -C $RaizRepositorio -c core.quotepath=false status --porcelain --untracked-files=all)
if ($LASTEXITCODE -ne 0) { Write-Host 'ERRO: git status falhou.'; exit 3 }

$ramo = & git -C $RaizRepositorio rev-parse --abbrev-ref HEAD
Write-Host "Ramo: $ramo"
$gerados = @($status | Where-Object { $_ -match '(^...|/)(bin|obj)/' })
$fontes = @($status | Where-Object { $_ -notmatch '(^...|/)(bin|obj)/' })
Write-Host "Alterações fora de bin/obj: $($fontes.Count)"
$fontes | ForEach-Object { Write-Host "  $_" }
Write-Host "Alterações em bin/obj versionados (não incluir em commit): $($gerados.Count)"

$versionados = @(& git -C $RaizRepositorio ls-files)
$binObj = @($versionados | Where-Object { $_ -match '(^|/)(bin|obj)/' })
Write-Host "Arquivos de bin/obj ainda versionados: $($binObj.Count)"
$ignoradosVersionados = @(& git -C $RaizRepositorio ls-files -ci --exclude-standard | Where-Object { $_ -notmatch '(^|/)(bin|obj)/' })
if ($ignoradosVersionados.Count -gt 0) { Write-Host 'Versionados que o .gitignore cobre (fora bin/obj):'; $ignoradosVersionados | ForEach-Object { Write-Host "  $_" } }

$padrao = '(?i)(^|/)(bin|obj|dist|publish|\.local|TestResults)/|\.(db|db-wal|db-shm|db-journal|sqlite|sqlite3|log|bak|tmp|pmpart|pm-tmp|pm-bak|trx|zip)$|(^|/)(\.env(\..+)?|settings\.local\.json|CLAUDE\.local\.md)$'
$preparados = @(& git -C $RaizRepositorio -c core.quotepath=false diff --cached --name-only --diff-filter=ACMR)
$novos = @(& git -C $RaizRepositorio -c core.quotepath=false ls-files --others --exclude-standard)
$indevidos = @(@($preparados) + @($novos) | Where-Object { $_ -match $padrao } | Sort-Object -Unique)
if ($indevidos.Count -gt 0) {
    Write-Host 'ATENÇÃO: arquivos indevidos novos ou preparados:'
    $indevidos | ForEach-Object { Write-Host "  $_" }
    exit 4
}
Write-Host 'Nenhum arquivo indevido novo ou preparado.'
exit 0
