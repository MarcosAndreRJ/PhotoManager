---
name: metadados-fotograficos
description: Orienta leitura e escrita de metadados EXIF, IPTC e XMP no PhotoManager, incluindo sidecar .xmp, escrita segura em temporário, validação e histórico de versões. Use ao mexer em MetadataExtractorReader, JpegMetadataWriter, SidecarXmpWriter, MetadataEditService, GPS, orientação ou no editor de metadados.
---

# Metadados fotográficos

## Suporte atual (confira no código; partes de `docs/` estão desatualizadas)
| Item | Situação |
|---|---|
| Leitura | `MetadataExtractorReader` (pacote MetadataExtractor); sidecar via `SidecarXmpReader`; GPS em `Location/GpsReader` |
| Escrita em JPEG | embutida: XMP (APP1, `dc:*`, com XmpCore) e IPTC-IIM (recurso 0x0404 do APP13) — `JpegMetadataWriter` |
| Escrita em CR2, PNG, WebP e vídeo | sidecar `nome.xmp` — `SidecarXmpWriter`; a mídia nunca é aberta para escrita |
| EXIF | nunca é alterado |
| Campos graváveis | título, descrição, palavras-chave, autor, copyright |
| Fontes únicas de formatos | `ImageFormats`, `MediaFormats`, `XmpSidecar`, `MetadataFormats` (`Application/Catalog`) |

## Antes de mudar
Escreva: (1) formatos e padrões com suporte hoje; (2) limitações (`docs/KNOWN_LIMITATIONS.md`); (3) o que exatamente muda no arquivo; (4) qual mecanismo seguro será usado.

## Mecanismo seguro (não substituir por escrita direta)
- Caminho único: `IMetadataEditService.SaveAsync` → `CompositeMetadataWriter`. Na UI, rascunho → `SaveAllAsync`/`SaveRowsAsync`.
- JPEG: grava `arquivo.pm-tmp` → valida (o restante permanece byte a byte igual) → confere que o original não mudou em tamanho/data → `File.Replace` com backup `.pm-bak` temporário.
- Sidecar: grava `.pm-tmp` → relê e compara os campos → substitui. XMP existente ilegível: recusa sem alterar.
- Depois: o catálogo atualiza tamanho/data e registra a versão em `MetadataHistory` (a versão 0 guarda o estado original). Isso invalida o hash de duplicatas.
- Arquivo e SQLite não são uma transação: se o catálogo falhar após a troca, o arquivo já mudou. Trate e informe essa divergência.

## Passos
1. Preserve segmentos, namespaces e campos não gerenciados.
2. Escreva testes com mídia sintética (skill `midias-de-teste`): original intacto quando há falha ou cancelamento, bytes não gerenciados preservados, releitura dos valores, UTF-8 e acentos, limite de 64 KB por segmento, sidecar preexistente.
3. Valide após gravar relendo pelo leitor real.
4. Rode a skill `qualidade`.

## Verificações
Nenhum teste grava em `docs/Fotos` nem em foto real. Nenhum temporário `.pm-tmp`/`.pm-bak` sobra após sucesso ou falha tratada.

## Condições de parada
- Pedido de escrever em formato sem suporte, alterar EXIF, escrever dentro de RAW/vídeo ou trocar o mecanismo seguro: pare e proponha antes.
- Qualquer dúvida sobre perda de metadados existentes: pare e pergunte.
