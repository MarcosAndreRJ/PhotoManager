---
name: midias-de-teste
description: Cria fixtures sintéticas e isoladas de imagem, vídeo e sidecar para testes do PhotoManager, cobrindo metadados controlados, duplicatas, arquivos corrompidos, ausentes e inacessíveis. Use ao escrever testes que precisem de arquivos de mídia.
---

# Mídias de teste

## O que já existe (reutilize antes de criar)
- `tests/PhotoManager.Tests/TestEnvironment.cs`: banco, cache e fotos em pasta temporária própria; `CreatePng(caminho, shade, largura, altura)` e `CreateJpeg(caminho, largura, altura, exifOrientation)`.
- `tests/PhotoManager.Tests/FakeMp4.cs`: MP4 montado à mão.
- `docs/Fotos/*.cr2`: arquivos reais versionados, usados **somente para leitura** por `RawSupportTests`. Não os modifique, não os use como modelo para gravação e não acrescente fotos reais.

## Formatos indexados
Imagem: `.jpg`, `.jpeg`, `.png`, `.webp`; RAW: `.cr2`; vídeo: veja `MediaFormats.Video`. A fonte é o código.

## Passos
1. Crie o arquivo dentro da pasta temporária do `TestEnvironment`; nunca em pastas do usuário.
2. Use imagens pequenas geradas em código, com conteúdo determinístico.
3. Monte o cenário necessário:
   - **metadados controlados**: grave pelo escritor real ou injete segmentos como em `CreateJpeg`; para conflito, valores diferentes em EXIF, IPTC, XMP e sidecar;
   - **ausentes/inválidos**: sem metadados, XMP malformado, IPTC truncado;
   - **duplicatas**: cópia byte a byte (mesmo hash) e arquivos de **mesmo tamanho** com conteúdo diferente;
   - **corrompidos/incompletos**: bytes aleatórios com extensão de imagem, JPEG cortado, arquivo vazio;
   - **ausentes/inacessíveis**: apague após catalogar; mantenha aberto com `FileShare.None`; destino já existente. Libere o bloqueio no fim para a limpeza funcionar.
4. Libere streams e deixe o `Dispose` do ambiente limpar.

## Verificações
O teste passa sozinho, repetido e em qualquer máquina com Windows; não depende de arquivos fora do repositório, de rede nem de `%LocalAppData%`. Codec ausente (ex.: WebP) deve ser previsto.

## Condições de parada
Se o cenário exigir foto real, arquivo de fora do projeto, rede, permissão de administrador ou mudança no sistema: pare e informe. Não acrescente binários grandes ao repositório.
