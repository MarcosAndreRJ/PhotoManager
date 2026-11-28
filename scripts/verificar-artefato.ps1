<#
.SYNOPSIS
  Confere um .zip de distribuição: hash contra o .sha256, presença do executável e (opcional) conteúdo igual à pasta publicada.
  Também recusa bancos, logs e dados locais dentro do pacote. Somente leitura.
.OUTPUTS
  0 = íntegro; 3 = parâmetro; 4 = artefato inválido.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$Zip,
    [string]$PastaPublicada
)
. (Join-Path $PSScriptRoot 'comum.ps1')
if (-not (Test-Path -LiteralPath $Zip -PathType Leaf)) { Write-Host "ERRO: zip não encontrado: $Zip"; exit 3 }
$Zip = (Resolve-Path -LiteralPath $Zip).Path
$arquivoHash = "$Zip.sha256"
if (-not (Test-Path -LiteralPath $arquivoHash)) { Write-Host "ERRO: falta $arquivoHash"; exit 4 }
$esperado = ((Get-Content -LiteralPath $arquivoHash -Raw).Trim() -split '\s+')[0].ToLowerInvariant()
$obtido = (Get-FileHash -LiteralPath $Zip -Algorithm SHA256).Hash.ToLowerInvariant()
if ($esperado -ne $obtido) { Write-Host "ERRO: SHA-256 divergente. Esperado $esperado, obtido $obtido."; exit 4 }

Add-Type -AssemblyName System.IO.Compression.FileSystem
$falhas = @()
$pacote = [System.IO.Compression.ZipFile]::OpenRead($Zip)
try {
    $entradas = @($pacote.Entries | Where-Object { $_.Name })
    if (-not ($entradas | Where-Object { $_.Name -eq 'PhotoManager.exe' })) { $falhas += 'PhotoManager.exe ausente no zip.' }
    $entradas | Where-Object { $_.FullName -match '(?i)\.(db|db-wal|db-shm|log|bak|cr2|trx)$|(^|[\\/])settings\.json$' } |
        ForEach-Object { $falhas += "Arquivo indevido no pacote: $($_.FullName)" }
    if ($PastaPublicada) {
        $locais = @(Get-ChildItem -LiteralPath $PastaPublicada -Recurse -File)
        if ($locais.Count -ne $entradas.Count) { $falhas += "Quantidade diverge: pasta $($locais.Count), zip $($entradas.Count)." }
        $sha = [System.Security.Cryptography.SHA256]::Create()
        $base = (Resolve-Path -LiteralPath $PastaPublicada).Path.TrimEnd('\')
        $prefixo = (Split-Path $base -Leaf)
        $porNome = @{}
        foreach ($e in $entradas) { $porNome[$e.FullName.Replace('\', '/')] = $e }
        foreach ($f in $locais) {
            $chave = $prefixo + '/' + $f.FullName.Substring($base.Length + 1).Replace('\', '/')
            if (-not $porNome.ContainsKey($chave)) { $falhas += "Ausente no zip: $chave"; continue }
            $fluxo = $porNome[$chave].Open()
            try { $noZip = [BitConverter]::ToString($sha.ComputeHash($fluxo)).Replace('-', '') } finally { $fluxo.Dispose() }
            if ($noZip -ne (Get-FileHash -LiteralPath $f.FullName -Algorithm SHA256).Hash) { $falhas += "Conteúdo diverge: $chave" }
        }
    }
    Write-Host "Arquivos no pacote: $($entradas.Count)"
}
finally { $pacote.Dispose() }
if ($falhas.Count -gt 0) { $falhas | Select-Object -First 30 | ForEach-Object { Write-Host "ERRO: $_" }; exit 4 }
Write-Host "Artefato íntegro. SHA-256: $obtido"
exit 0
