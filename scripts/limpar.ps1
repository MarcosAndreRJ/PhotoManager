<#
.SYNOPSIS
  Limpa somente diretórios autorizados dentro de .local. Sem -Confirmar apenas lista o que seria apagado.
.DESCRIPTION
  Não toca em bin/obj (há arquivos versionados), em dist\ nem fora do repositório.
.PARAMETER Alvo
  Um ou mais entre: tmp, test-results, logs, fumaca. Padrão: tmp e test-results.
.OUTPUTS
  0 = concluído; 3 = recusado ou falha.
#>
[CmdletBinding()]
param(
    [ValidateSet('tmp', 'test-results', 'logs', 'fumaca')][string[]]$Alvo = @('tmp', 'test-results'),
    [switch]$Confirmar
)
. (Join-Path $PSScriptRoot 'comum.ps1')
$falhou = $false
foreach ($nome in $Alvo) {
    $pasta = Join-Path $PastaLocal $nome
    if (-not (Test-Path -LiteralPath $pasta)) { Write-Host "$pasta não existe."; continue }
    # Junção ou link simbólico poderia levar a exclusão para fora do repositório.
    $links = @(@(Get-Item -LiteralPath $PastaLocal -Force) + @(Get-Item -LiteralPath $pasta -Force) + @(Get-ChildItem -LiteralPath $pasta -Recurse -Force -Directory -ErrorAction SilentlyContinue) |
        Where-Object { $_.Attributes -band [System.IO.FileAttributes]::ReparsePoint })
    if ($links.Count -gt 0) { Write-Host "ERRO: há junção/link em $($links[0].FullName); limpeza recusada."; $falhou = $true; continue }
    $arquivos = @(Get-ChildItem -LiteralPath $pasta -Recurse -Force -File -ErrorAction SilentlyContinue)
    $bytes = 0; if ($arquivos.Count -gt 0) { $bytes = ($arquivos | Measure-Object Length -Sum).Sum }
    Write-Host ("{0}: {1} arquivo(s), {2:N1} MB" -f $pasta, $arquivos.Count, ($bytes / 1MB))
    if ($Confirmar) {
        try { Get-ChildItem -LiteralPath $pasta -Force | Remove-Item -Recurse -Force -Confirm:$false; Write-Host '  apagado.' }
        catch { Write-Host "  ERRO: $($_.Exception.Message)"; $falhou = $true }
    }
}
if (-not $Confirmar) { Write-Host 'Simulação: nada foi apagado. Use -Confirmar para apagar.' }
if ($falhou) { exit 3 }
exit 0
