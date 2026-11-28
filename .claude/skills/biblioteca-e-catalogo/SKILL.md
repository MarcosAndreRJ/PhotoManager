---
name: biblioteca-e-catalogo
description: Orienta mudanças na Biblioteca e no catálogo do PhotoManager (indexação, atualização, arquivos ausentes, miniaturas, cache, grade virtualizada, busca, filtros, ordenação, coleções), avaliando desempenho, concorrência, cancelamento e a camada correta. Use ao alterar LibraryViewModel, CatalogService, consultas do catálogo ou os painéis virtualizados.
---

# Biblioteca e catálogo

## Como funciona hoje (o código prevalece sobre os docs)
- Indexação: `CatalogService.ImportPathsAsync` — enumeração recursiva ignorando inacessíveis, um arquivo por vez, idempotente por caminho; falha individual é registrada e não interrompe.
- Ausentes: `UpdateMissingStatesAsync` consulta o disco para cada item; `GetPhotosAsync` o chama a cada carga.
- **O catálogo inteiro é carregado em memória** (`LibraryViewModel._all`); `PhotoFilter.Matches`, `LibraryQuery`, filtros e sidebar operam sobre essa lista. Só a renderização é virtualizada (`VirtualizingWrapPanel`, `VirtualizingJustifiedPanel`).
- Respostas obsoletas são descartadas por contadores (`_loadVersion`, `_viewVersion`, `_previewVersion`).
- Miniaturas: `ThumbnailService`, cache `Cache/Thumbnails/{PhotoId}.jpg` (arquivos fora do catálogo: `Files/<hash de caminho+tamanho+data>.jpg`), geradas em segundo plano com concorrência limitada. A grade não usa originais.
- Coleções são virtuais: nomes únicos entre irmãs, sem ciclos, profundidade máxima 8 (`CollectionService` valida; os planners antecipam na UI). Detalhes em `docs/ARCHITECTURE.md` e `docs/LIBRARY_PRO.md`.
- A `LibraryViewModel` é única por sessão e compartilhada com outras áreas.

## Passos
1. Leia o fluxo atual e os testes relacionados (`Library*Tests`, `Collections*Tests`, `MissingAndTreeTests`).
2. Escolha a camada: regra pura → `Application`/`Domain`; consulta e transação → `Persistence`; disco, imagem, vídeo → `Infrastructure`; apresentação e estado de tela → ViewModel; code-behind só para o que é do WPF. Sem SQLite na UI e sem regra de negócio em ViewModel.
3. Avalie para bibliotecas grandes (milhares a centenas de milhares de itens): custo por item, E/S na thread de UI, consultas por item, alocações, o que é recalculado a cada filtro, arquivos em disco lento ou rede. Não aumente o que é carregado sem necessidade.
4. Concorrência e cancelamento: token propagado, resultado obsoleto descartado, coleções da UI alteradas só na thread de UI, arquivos liberados.
5. Considere itens ausentes, inacessíveis ou renomeados fora do app.
6. Preserve seleção, filtros e identidade por `Id` após recarregar.
7. Testes e skill `qualidade`. O que depende de mouse, rolagem ou tela real vai para o checklist manual.

## Verificações
Não declare ganho de desempenho sem medição. Diga o que foi medido e com quantos itens.

## Condições de parada
Mudar o modelo de carga (paginação, filtro em SQL, índice de busca) ou o contrato da `LibraryViewModel` é decisão arquitetural: proponha antes. Mudança de esquema → skill `migracao-catalogo`; arquivos físicos → skill `operacoes-arquivos`.
