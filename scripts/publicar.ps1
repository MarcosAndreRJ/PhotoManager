<#
.SYNOPSIS
  Gera uma distribuição em dist\PhotoManager-<versão>\, com .zip, .sha256 e dist\ULTIMA.txt.
.DESCRIPTION
  O repositório não declara versão nem modo de publicação, por isso -Versao e -Modo são obrigatórios.
  Nunca sobrescreve nem apaga versões anteriores. Roda a qualidade (Release) antes de publicar.
.PARAMETER Versao
  Ex.: 0.1.0 ou 0.1.0-beta.1.
.PARAMETER Modo
  AutoContido (leva o runtime .NET junto) ou DependenteDoFramework (exige o .NET Desktop Runtime na máquina).
.PARAMETER Rid
  win-x64 (padrão), win-x86 ou win-arm64.
.PARAMETER TesteDeFumaca
  Abre o executável publicado com PHOTOMANAGER_ROOT isolado em .local\fumaca, confere que continua vivo
  e que o banco foi criado, e fecha o processo. Abre uma janela na tela. Falha se o app já estiver aberto.
.OUTPUTS
  0 = sucesso; 1 = falha de compilação/publicação; 2 = falha de teste; 3 = parâmetro/ambiente; 4 = artefato inválido.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][ValidatePattern('^\d+\.\d+\.\d+(-[0-9A-Za-z]+(\.[0-9A-Za-z]+)*)?$')][string]$Versao,
    [Parameter(Mandatory = $true)][ValidateSet('AutoContido', 'DependenteDoFramework')][string]$Modo,
    [ValidateSet('win-x64', 'win-x86', 'win-arm64')][string]$Rid = 'win-x64',
    [switch]$TesteDeFumaca,
    [switch]$IgnorarConcorrencia
)
. (Join-Path $PSScriptRoot 'comum.ps1')

$nome = "PhotoManager-$Versao"
$destino = Join-Path $PastaDist $nome
$zip = Join-Path $PastaDist "$nome.zip"
$hashArquivo = "$zip.sha256"
foreach ($caminho in $destino, $zip, $hashArquivo) {
    if (Test-Path -LiteralPath $caminho) { Write-Host "ERRO: já existe $caminho. Versões anteriores não são sobrescritas; escolha outra versão."; exit 3 }
}

$qualidade = @{ Etapa = 'Tudo'; Configuracao = 'Release' }
if ($IgnorarConcorrencia) { $qualidade['IgnorarConcorrencia'] = $true }
& (Join-Path $PSScriptRoot 'qualidade.ps1') @qualidade
if ($LASTEXITCODE -ne 0) { Write-Host 'ERRO: a qualidade falhou; nada foi publicado.'; exit $LASTEXITCODE }

New-Item -ItemType Directory -Force -Path $PastaDist | Out-Null
$log = Join-Path (Get-PastaLocal 'logs') ("publish-$nome-{0}.log" -f (Get-Date -Format 'yyyyMMdd-HHmmss'))
$autoContido = $(if ($Modo -eq 'AutoContido') { 'true' } else { 'false' })
$codigo = Invoke-Dotnet -Log $log -Argumentos @('publish', $ProjetoApp, '-c', 'Release', '-r', $Rid, '--self-contained', $autoContido, "-p:Version=$Versao", '-o', $destino, '-nologo')
if ($codigo -ne 0) { Write-Host "ERRO: publicação falhou. Log: $log. A pasta parcial $destino foi mantida para análise."; exit 1 }
if (-not (Test-Path -LiteralPath (Join-Path $destino 'PhotoManager.exe'))) { Write-Host 'ERRO: PhotoManager.exe não está na saída.'; exit 4 }

Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory($destino, $zip, [System.IO.Compression.CompressionLevel]::Optimal, $true)
$hash = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
[System.IO.File]::WriteAllText($hashArquivo, "$hash  $nome.zip`n")

& (Join-Path $PSScriptRoot 'verificar-artefato.ps1') -Zip $zip -PastaPublicada $destino
if ($LASTEXITCODE -ne 0) { Write-Host 'ERRO: o artefato não passou na verificação; ULTIMA.txt não foi atualizado.'; exit 4 }

$fumaca = 'não executado'
if ($TesteDeFumaca) {
    if (Get-Process -Name PhotoManager -ErrorAction SilentlyContinue) { Write-Host 'ERRO: há um PhotoManager aberto (instância única); feche-o e rode o teste de fumaça. Artefato gerado, fumaça pendente.'; exit 3 }
    $raizFumaca = Join-Path (Get-PastaLocal 'fumaca') (Get-Date -Format 'yyyyMMdd-HHmmss')
    New-Item -ItemType Directory -Force -Path $raizFumaca | Out-Null
    $anterior = $env:PHOTOMANAGER_ROOT
    try {
        $env:PHOTOMANAGER_ROOT = $raizFumaca
        $processo = Start-Process -FilePath (Join-Path $destino 'PhotoManager.exe') -WorkingDirectory $destino -PassThru
        Start-Sleep -Seconds 8
        $vivo = -not $processo.HasExited
        $banco = Test-Path -LiteralPath (Join-Path $raizFumaca 'Data\photomanager.db')
        if ($vivo) { Stop-Process -Id $processo.Id -Force -Confirm:$false }
    }
    finally { $env:PHOTOMANAGER_ROOT = $anterior }
    if (-not ($vivo -and $banco)) { Write-Host "ERRO: teste de fumaça falhou (processo vivo: $vivo; banco isolado criado: $banco). ULTIMA.txt não foi atualizado."; exit 4 }
    $fumaca = 'OK (abriu, criou banco isolado; não valida telas nem funções)'
}

$ultima = @("versao=$Versao", "diretorio=dist/$nome", "zip=dist/$nome.zip", "sha256=$hash", "rid=$Rid", "modo=$Modo",
    ("commit=" + (& git -C $RaizRepositorio rev-parse --short HEAD 2>$null)),
    ("alteracoes_nao_commitadas=" + $(if (& git -C $RaizRepositorio status --porcelain -- . ':(exclude)**/bin/**' ':(exclude)**/obj/**' 2>$null) { 'sim' } else { 'nao' })),
    "teste_de_fumaca=$fumaca", ("gerado_em=" + (Get-Date -Format 's')))
[System.IO.File]::WriteAllLines((Join-Path $PastaDist 'ULTIMA.txt'), [string[]]$ultima)

Write-Host '=== DISTRIBUIÇÃO ==='
$ultima | ForEach-Object { Write-Host "  $_" }
Write-Host "  caminho completo: $destino"
exit 0
