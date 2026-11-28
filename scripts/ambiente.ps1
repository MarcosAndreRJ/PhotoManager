<#
.SYNOPSIS
  Diagnostica o ambiente de desenvolvimento. Somente leitura: não instala nem configura nada.
.OUTPUTS
  Código de saída: 0 = ambiente apto; 3 = falta algo obrigatório.
#>
[CmdletBinding()]
param()
. (Join-Path $PSScriptRoot 'comum.ps1')
$problemas = @()

Write-Host "Repositório: $RaizRepositorio"
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    Write-Host 'ERRO: dotnet não encontrado no PATH. Não instale nada sem autorização.'
    exit 3
}
$versao = (& dotnet --version)
Write-Host "SDK em uso: $versao"
Write-Host 'SDKs instalados:'; & dotnet --list-sdks | ForEach-Object { "  $_" }
Write-Host 'Runtimes de desktop:'; & dotnet --list-runtimes | Where-Object { $_ -like 'Microsoft.WindowsDesktop.App*' } | ForEach-Object { "  $_" }
if ([int]($versao.Split('.')[0]) -lt 10) { $problemas += 'Os projetos usam net10.0; é necessário o SDK 10 ou superior.' }

if (-not (Test-Path -LiteralPath $Solucao)) { $problemas += "Solução não encontrada: $Solucao" }
else {
    Write-Host 'Projetos da solução:'
    & dotnet sln $Solucao list | Where-Object { $_ -match '\.csproj$' } | ForEach-Object {
        $caminho = Join-Path $RaizRepositorio $_
        $xml = [xml](Get-Content -LiteralPath $caminho -Raw -Encoding UTF8)
        $alvo = $xml.SelectSingleNode('//TargetFramework')
        "  $_  [$(if ($alvo) { $alvo.InnerText })]"
    }
}

foreach ($arquivo in 'global.json', 'Directory.Build.props', 'Directory.Packages.props', 'nuget.config') {
    $existe = Test-Path -LiteralPath (Join-Path $RaizRepositorio $arquivo)
    Write-Host ("{0}: {1}" -f $arquivo, $(if ($existe) { 'presente' } else { 'ausente' }))
}

Write-Host 'Fontes NuGet:'; & dotnet nuget list source | ForEach-Object { "  $_" }
Write-Host 'Caches NuGet (globais, não são alterados):'; & dotnet nuget locals all --list | ForEach-Object { "  $_" }

Write-Host 'Diretórios:'
Write-Host '  intermediários e saída de build: src\<projeto>\bin e obj; tests\<projeto>\bin e obj (padrão do SDK)'
Write-Host "  dados de desenvolvimento, logs, temporários: $PastaLocal"
Write-Host "  distribuição: $PastaDist"
Write-Host ("PHOTOMANAGER_ROOT: {0}" -f $(if ($env:PHOTOMANAGER_ROOT) { $env:PHOTOMANAGER_ROOT } else { '(não definido: o app usa %LocalAppData%\PhotoManager, que contém dados reais)' }))

if ($problemas.Count -gt 0) { $problemas | ForEach-Object { Write-Host "ERRO: $_" }; exit 3 }
Write-Host 'Ambiente apto.'
exit 0
