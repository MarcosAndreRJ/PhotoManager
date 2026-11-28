---
name: duplicatas
description: Orienta mudanças na detecção de duplicatas exatas por SHA-256 do PhotoManager (pré-filtro por tamanho, leitura em blocos, cache e invalidação, arquivos alterados ou inacessíveis), separando-a da busca por imagens parecidas. Use ao mexer em DuplicateDetectionService, hashes, grupos ignorados ou na tela de duplicatas.
---

# Duplicatas

## Como funciona hoje (confira o código)
- `Application/Catalog/DuplicateModels.cs`: `DuplicateDetectionService` e `Sha256FileHashService`.
- Pré-filtro: só itens presentes cujo `FileSize` **no catálogo** se repete.
- Hash em blocos de 1 MiB, leitura assíncrona com compartilhamento amplo; arquivos processados em sequência, com cancelamento entre blocos.
- Cache em `Photos.ContentHash`, `HashedAtSize`, `HashedAtModified`: reutilizado se tamanho e data reais coincidirem; nova versão de metadados limpa os três.
- Falha em um arquivo vira aviso e não interrompe.
- Grupos ignorados: `DuplicateIgnores` (por hash). A lista "Duplicadas" usa só hashes já calculados.
- Sem exclusão automática: é preciso marcar a cópia mantida; mesclar organização é opcional e explícito.
- A Transferência compara em `TransferOrganizer.FindDuplicatesAsync` e aceita o hash salvo conferindo **apenas o tamanho** (não a data): pode estar desatualizado.

## Exata ≠ parecida
"Parecidas e desfocadas" (`Application/Library/ImageAnalysis.cs`, `PhotoAnalysisService`: dHash e nitidez sobre a miniatura) é **similaridade**, descrita em `docs/LIBRARY_PRO.md`. Nunca a trate como duplicata nem a use para justificar exclusão. Não crie nem mude hash perceptual ou critério de similaridade sem especificação.

## Passos
1. Leia serviço, repositório (`SaveHashAsync` e consultas) e `DuplicateTests`.
2. Preserve a ordem tamanho → hash e a invalidação.
3. Cubra: arquivo modificado (mesmo e outro tamanho), data preservada com conteúdo diferente, inacessível, apagado durante a busca, cancelamento e retomada, mesmo tamanho com conteúdo diferente.
4. Concorrência nova exige limite, cancelamento e atenção a disco lento.
5. Ações sobre cópias passam pela skill `operacoes-arquivos`.
6. Rode a skill `qualidade`.

## Verificações
Cache obsoleto nunca pode levar a excluir um arquivo diferente: antes de ação destrutiva, o hash precisa corresponder ao conteúdo atual.

## Condições de parada
Exclusão automática, critério que não seja conteúdo idêntico ou similaridade sem especificação: pare e pergunte.
