# Funções compartilhadas pelos scripts do repositório. Carregue com: . (Join-Path $PSScriptRoot 'comum.ps1')
# Compatível com Windows PowerShell 5.1. Nada aqui altera configuração global: variáveis de ambiente valem só para o processo.

Set-StrictMode -Version 2.0
$ErrorActionPreference = 'Stop'
try { [Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false) } catch {}

$script:RaizRepositorio = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$script:Solucao = Join-Path $RaizRepositorio 'PhotoManager.sln'
$script:ProjetoApp = Join-Path $RaizRepositorio 'src\PhotoManager.Wpf\PhotoManager.Wpf.csproj'
$script:PastaLocal = Join-Path $RaizRepositorio '.local'
$script:PastaDist = Join-Path $RaizRepositorio 'dist'

function Get-PastaLocal {
    param([Parameter(Mandatory = $true)][string]$Nome)
    $caminho = Join-Path $PastaLocal $Nome
    if (-not (Test-Path -LiteralPath $caminho)) { New-Item -ItemType Directory -Force -Path $caminho | Out-Null }
    return $caminho
}

# Processos de outra compilação/teste em andamento. Servidores de build ociosos (nodemode) não contam.
function Get-ExecucaoDotnetConcorrente {
    $lista = @(Get-CimInstance Win32_Process -Filter "Name='dotnet.exe' OR Name='testhost.exe' OR Name='testhost.x86.exe'" -ErrorAction SilentlyContinue |
        Where-Object {
            $_.Name -like 'testhost*' -or
            ($_.CommandLine -match '(?i)(dotnet(\.exe)?"?\s+(build|test|publish|restore|msbuild|run)(\s|$))|vstest\.console')
        })
    return , $lista
}

function Assert-SemExecucaoConcorrente {
    param([switch]$Ignorar)
    $outros = Get-ExecucaoDotnetConcorrente
    if ($outros.Count -eq 0) { return }
    foreach ($p in $outros) { Write-Host ("  PID {0}: {1}" -f $p.ProcessId, $p.CommandLine) }
    if ($Ignorar) { Write-Warning 'Há outra execução do dotnet; seguindo porque -IgnorarConcorrencia foi informado.'; return }
    Write-Host 'ERRO: há outra execução do dotnet. Duas execuções na mesma pasta corrompem bin/obj e derrubam testes de janela. Aguarde ou use -IgnorarConcorrencia se ela for de outro repositório.'
    exit 3
}

# Roda o dotnet, grava a saída em log e devolve o código de saída.
function Invoke-Dotnet {
    param(
        [Parameter(Mandatory = $true)][string[]]$Argumentos,
        [Parameter(Mandatory = $true)][string]$Log
    )
    Write-Host ('> dotnet ' + ($Argumentos -join ' '))
    $anterior = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        & dotnet @Argumentos 2>&1 | ForEach-Object { "$_" } | Out-File -FilePath $Log -Encoding utf8
        $codigo = $LASTEXITCODE
    }
    finally { $ErrorActionPreference = $anterior }
    return $codigo
}
