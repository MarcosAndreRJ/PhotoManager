<#
.SYNOPSIS
  Compila a solução e executa os testes, com resumo de erros, avisos e falhas por arquivo:linha. Não altera código.
.PARAMETER Etapa
  Tudo (padrão), Compilar ou Testar (Testar compila o necessário via dotnet test).
.PARAMETER Configuracao
  Debug (padrão) ou Release.
.PARAMETER Filtro
  Filtro do dotnet test, por exemplo "FullyQualifiedName~DuplicateTests".
.PARAMETER Incremental
  Pula --no-incremental. Por padrão a compilação é completa, porque a incremental esconde avisos.
.PARAMETER TempDoSistema
  Usa o TEMP do Windows nos testes. Por padrão os temporários ficam em .local\tmp.
.PARAMETER IgnorarConcorrencia
  Segue mesmo havendo outra execução do dotnet (use só se ela for de outro repositório).
.OUTPUTS
  0 = sucesso; 1 = falha de compilação; 2 = falha de teste; 3 = ambiente/parâmetro.
#>
[CmdletBinding()]
param(
    [ValidateSet('Tudo', 'Compilar', 'Testar')][string]$Etapa = 'Tudo',
    [ValidateSet('Debug', 'Release')][string]$Configuracao = 'Debug',
    [string]$Filtro,
    [switch]$Incremental,
    [switch]$TempDoSistema,
    [switch]$IgnorarConcorrencia
)
. (Join-Path $PSScriptRoot 'comum.ps1')
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) { Write-Host 'ERRO: dotnet não encontrado.'; exit 3 }
if (-not (Test-Path -LiteralPath $Solucao)) { Write-Host "ERRO: solução não encontrada: $Solucao"; exit 3 }
if ($Filtro -and $Etapa -eq 'Compilar') { Write-Host 'ERRO: -Filtro não se aplica a -Etapa Compilar.'; exit 3 }
Assert-SemExecucaoConcorrente -Ignorar:$IgnorarConcorrencia

$logs = Get-PastaLocal 'logs'
$carimbo = Get-Date -Format 'yyyyMMdd-HHmmss'

# Linhas de diagnóstico do MSBuild: arquivo(linha,coluna): error|warning CÓDIGO: mensagem [projeto]
function Show-Diagnosticos {
    param([string]$Log)
    $regex = '^\s*(?<origem>.+?)(\((?<linha>\d+),\d+\))?\s*:\s*(?<tipo>error|warning)\s+(?<codigo>[A-Za-z]+\d+)\s*:\s*(?<msg>.*?)(\s+\[(?<projeto>[^\]]+?\.[a-z]*proj)[^\]]*\])?\s*$'
    $itens = @(Get-Content -LiteralPath $Log -Encoding UTF8 | ForEach-Object {
            if ($_ -match $regex) {
                $m = $Matches
                $arquivo = $m['origem'].Trim().Replace($RaizRepositorio + '\', '')
                [pscustomobject]@{
                    Tipo    = $m['tipo']
                    Projeto = $(if ($m.ContainsKey('projeto')) { Split-Path $m['projeto'] -Leaf } else { '(sem projeto)' })
                    Local   = $(if ($m.ContainsKey('linha')) { '{0}:{1}' -f $arquivo, $m['linha'] } else { $arquivo })
                    Texto   = '{0}: {1}' -f $m['codigo'], $m['msg']
                }
            }
        } | Sort-Object Tipo, Projeto, Local, Texto -Unique)
    foreach ($tipo in 'error', 'warning') {
        $lista = @($itens | Where-Object { $_.Tipo -eq $tipo })
        $rotulo = $(if ($tipo -eq 'error') { 'Erros' } else { 'Avisos' })
        Write-Host ("{0}: {1}" -f $rotulo, $lista.Count)
        $lista | Group-Object Projeto | ForEach-Object {
            Write-Host "  [$($_.Name)]"
            $_.Group | Select-Object -First 50 | ForEach-Object { Write-Host ("    {0}  {1}" -f $_.Local, $_.Texto) }
            if ($_.Count -gt 50) { Write-Host "    ... mais $($_.Count - 50) (veja o log)" }
        }
    }
}

if ($Etapa -ne 'Testar') {
    $log = Join-Path $logs "build-$Configuracao-$carimbo.log"
    $argumentos = @('build', $Solucao, '-c', $Configuracao, '-nologo', '-clp:NoSummary')
    if (-not $Incremental) { $argumentos += '--no-incremental' }
    $codigo = Invoke-Dotnet -Argumentos $argumentos -Log $log
    Write-Host '=== COMPILAÇÃO ==='
    Show-Diagnosticos -Log $log
    Write-Host "Log: $log"
    if ($codigo -ne 0) { Write-Host "Resultado: FALHA de compilação (dotnet saiu com $codigo)."; exit 1 }
    Write-Host 'Resultado: compilação OK.'
    if ($Etapa -eq 'Compilar') { exit 0 }
}

$resultados = Join-Path (Get-PastaLocal 'test-results') $carimbo
$log = Join-Path $logs "test-$Configuracao-$carimbo.log"
$argumentos = @('test', $Solucao, '-c', $Configuracao, '-nologo', '--logger', 'trx', '--results-directory', $resultados)
if ($Etapa -eq 'Tudo') { $argumentos += '--no-build' }
if ($Filtro) { $argumentos += @('--filter', $Filtro) }

$tempOriginal = @($env:TEMP, $env:TMP)
try {
    if (-not $TempDoSistema) { $env:TEMP = Get-PastaLocal 'tmp'; $env:TMP = $env:TEMP }
    $codigo = Invoke-Dotnet -Argumentos $argumentos -Log $log
}
finally { $env:TEMP = $tempOriginal[0]; $env:TMP = $tempOriginal[1] }

Write-Host '=== TESTES ==='
$trx = @(Get-ChildItem -LiteralPath $resultados -Filter *.trx -ErrorAction SilentlyContinue)
if ($trx.Count -eq 0) {
    Write-Host 'Nenhum relatório TRX gerado.'
    if ($Etapa -eq 'Testar') { Show-Diagnosticos -Log $log }
    Write-Host "Log: $log"
    if ($codigo -ne 0) { Write-Host 'Resultado: FALHA antes da execução dos testes.'; exit 1 }
    Write-Host 'Resultado: nada foi executado; não considere os testes aprovados.'; exit 2
}
$total = 0; $aprovados = 0; $falhas = 0
foreach ($arquivo in $trx) {
    $xml = [xml](Get-Content -LiteralPath $arquivo.FullName -Raw -Encoding UTF8)
    $c = $xml.TestRun.ResultSummary.Counters
    $total += [int]$c.total; $aprovados += [int]$c.passed; $falhas += [int]$c.failed
    foreach ($r in @($xml.GetElementsByTagName('UnitTestResult') | Where-Object { $_.GetAttribute('outcome') -eq 'Failed' })) {
        $mensagem = $r.GetElementsByTagName('Message') | Select-Object -First 1
        $pilha = $r.GetElementsByTagName('StackTrace') | Select-Object -First 1
        Write-Host "FALHOU: $($r.GetAttribute('testName'))"
        if ($mensagem) { Write-Host ('    ' + (($mensagem.InnerText -split "`r?`n" | Select-Object -First 6) -join "`n    ")) }
        if ($pilha -and $pilha.InnerText -match '(?m)\s(?:in|em)\s+(?<arq>[A-Za-z]:\\.+?):(?:line|linha)\s+(?<n>\d+)') {
            Write-Host ('    em {0}:{1}' -f $Matches['arq'].Replace($RaizRepositorio + '\', ''), $Matches['n'])
        }
    }
}
Write-Host ("Total: {0}  Aprovados: {1}  Falhas: {2}  Não executados: {3}" -f $total, $aprovados, $falhas, ($total - $aprovados - $falhas))
Write-Host "Log: $log"
Write-Host "TRX: $resultados"
if ($codigo -ne 0 -or $falhas -gt 0) { Write-Host 'Resultado: FALHA nos testes.'; exit 2 }
if ($total -eq 0) { Write-Host 'Resultado: nenhum teste correspondeu; não considere aprovado.'; exit 2 }
Write-Host 'Resultado: testes OK.'
exit 0
