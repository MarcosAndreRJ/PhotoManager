---
name: migracao-catalogo
description: Altera o esquema SQLite do catálogo do PhotoManager (tabelas, colunas, índices, chaves estrangeiras) preservando dados, com testes a partir do esquema anterior e de banco vazio. Use antes de qualquer mudança em SqliteCatalogRepository que toque DDL, InitializeAsync ou o mapeamento de colunas.
---

# Migração do catálogo

## Mecanismo atual (confira no código antes: ele prevalece)
Tudo está em `SqliteCatalogRepository.InitializeAsync` (`src/PhotoManager.Persistence/SqliteCatalogRepository.cs`):
- **Não há número de versão do esquema** (`PRAGMA user_version` não é usado) nem arquivos de migração. A inicialização é idempotente e roda a cada abertura.
- Ordem: (1) migração legada de `Collections` para hierarquia, detectada pela ausência de `ParentCollectionId`; (2) `CREATE TABLE/INDEX IF NOT EXISTS`; (3) lista de colunas novas de `Photos` com `ALTER TABLE ... ADD COLUMN`; (4) seeds idempotentes (`ValidationProfiles`, `Agencies`).
- O laço de `ADD COLUMN` ignora **qualquer** `SqliteException`, não só "coluna duplicada": um erro de digitação passa em silêncio. Prove por teste que a coluna existe.
- A migração legada copia o banco para `photomanager.db.pre-colecoes.bak`, usa conexão com `ForeignKeys = false`, transação, compara contagens, procura órfãos e roda `PRAGMA foreign_key_check`.
- Conexões normais usam `ForeignKeys = true`.
- Há `SELECT` compartilhado (`PhotoSelect`) lido **por posição** em `ReadPhoto`: coluna nova entra no fim, nos dois.

## Passos
1. Leia `InitializeAsync`, `SqliteCatalogRepository.Library.cs` e liste o esquema afetado.
2. Liste contratos afetados: entidade (`Domain`), interfaces `I*Repository` (`Application`), `PhotoSelect`/`ReadPhoto`, serviços e ViewModels que usam o dado.
3. Descreva o efeito em bancos existentes: o que é criado, transformado ou pode se perder.
4. Siga a convenção: aditivo → `IF NOT EXISTS` ou lista de colunas (com `NULL` ou `DEFAULT`). Recriação de tabela → o padrão da migração de `Collections` (backup, FK desligada, transação, contagens, órfãos, `foreign_key_check`, rollback).
5. Mantenha FKs (e o `ON DELETE` correto), índices e restrições. Lembre que `DROP TABLE` com FK ligada pode apagar relações em cascata.
6. Testes em `tests/PhotoManager.Tests`, sempre em pasta temporária (veja `TestEnvironment` e a montagem de banco legado em `CollectionsEtapaC1Tests`):
   - banco vazio; banco no **esquema anterior com dados**; executar `InitializeAsync` duas vezes;
   - dados preservados (contagens e valores), `PRAGMA foreign_key_check` sem linhas, falha no meio sem estado parcial;
   - repositórios e serviços continuam lendo e gravando.
7. Rode a skill `qualidade` e atualize a documentação (skill `documentacao`).

## Verificações
Compatibilidade: abrir um banco antigo funciona; informe se uma versão antiga do app ainda abre o banco novo.

## Condições de parada
- **Nunca** execute migração, consulta de escrita ou teste em banco real (`%LocalAppData%\PhotoManager`) ou em banco que o usuário não tenha indicado como cópia descartável.
- Qualquer ambiguidade sobre perda ou transformação de dados: pare e pergunte antes de escrever código.
- Introduzir versionamento de esquema ou outra ferramenta de migração é decisão arquitetural: proponha antes.
