---
name: operacoes-arquivos
description: Procedimento obrigatório de segurança para código ou ação que copie, mova, renomeie, substitua ou exclua arquivos do acervo no PhotoManager, tratando conflitos, arquivo em uso, permissões, volume removível, falha de I/O, interrupção e reconciliação entre SQLite e disco. Use antes de criar ou alterar qualquer operação física em arquivos ou pastas.
---

# Operações em arquivos

Os arquivos são o acervo do usuário. **Nada destrutivo antes de entender o fluxo inteiro. Havendo risco de perda, pare e pergunte.**

## Onde estão os fluxos (confira no código)
| Fluxo | Código |
|---|---|
| Itens catalogados: mover, copiar, renomear, lote, Lixeira, soltar do Explorer | `Infrastructure/Files/FileOperationService.cs` (`IFileOperationService`) |
| Módulo Transferência: pastas, copiar/mover, conflitos, desfazer | `Infrastructure/Files/TransferOrganizer.cs` (`ITransferOrganizer`) |
| Planejamento e validação puros | `ExternalDropPlanner`, `FolderDropPlanner` (`Application/Catalog`); `TransferConflicts`, `TransferNames`, `DateFolderPlanner`, `BatchRenamePlanner` (`Application/Transfer`) |
| Exportação e backup | `ExportService.cs`, `BackupVerifier.cs` |
| Gravação de metadados | skill `metadados-fotograficos` |

`DropPlanner` e `CollectionDropPlanner` são só organização virtual: não tocam o disco.

## Passos obrigatórios
1. **Identifique o fluxo** completo: quem chama, confirmação na UI, serviço, repositório.
2. **Planner/pré-validação:** verifique o que existe e reutilize; não duplique regra nem crie segundo planejador.
3. **Efeitos físicos:** liste cada criação, escrita, renomeação e exclusão, inclusive o sidecar `.xmp` e temporários (`.pmpart`, `.pm-tmp`, `.pm-bak`).
4. **Efeitos no catálogo:** quais linhas e caminhos mudam (e cores de pasta).
5. **Falhas parciais:** para cada ponto (conflito, arquivo em uso, sem permissão, disco cheio, volume removido, cancelamento, queda do processo, falha do SQLite), descreva o estado que sobra e como é detectado.
6. **Preserve o original** até o destino estar completo e conferido. Entre volumes: copiar → conferir → só então remover.
7. **Confira o resultado físico** (existência e tamanho; hash quando o risco justificar) antes de declarar sucesso.
8. **Atualize o catálogo** conforme o que de fato aconteceu, inclusive após falha parcial ou cancelamento.
9. **Reconciliação:** SQLite + disco **não é transação atômica**. Defina como divergências e operações interrompidas ficam identificáveis e recuperáveis.
10. Teste com `TestEnvironment` e a skill `midias-de-teste`: sucesso, destino existente, falha no meio, cancelamento, arquivo bloqueado, sidecar já existente no destino, catálogo coerente com o disco.

## Garantias atuais que devem ser mantidas
- Mover/renomear de itens catalogados nunca sobrescreve; soltar do Explorer ignora nomes existentes.
- Exclusão de mídia pelo usuário vai para a Lixeira; na Transferência, `ConflictPolicy.Replace` envia o destino para a Lixeira.
- Cópia da Transferência usa `.pmpart` e renomeia só no fim, preservando datas.
- Remover do catálogo reconfere no disco que o arquivo não existe.

## Pontos fracos conhecidos no código atual (não copie; não presuma corrigidos)
- Mover entre volumes em `TransferOrganizer.TransferAsync` apaga o original após a cópia **sem conferir tamanho ou hash**.
- No mesmo fluxo, se o destino já tem um `.xmp`, a cópia do sidecar é pulada e o sidecar de origem é **apagado definitivamente**.
- `MovePathsAsync` entre volumes copia sem `.pmpart` e tem o mesmo comportamento com o sidecar.
- `FileOperationService` move o arquivo antes de atualizar o catálogo; operações em lote param no primeiro erro, sem rollback.
- Não há diário de operações para retomar após queda do processo.

## Condições de parada
- Fluxo não compreendido, exclusão permanente, sobrescrita fora do mecanismo seguro ou remoção de confirmação/validação: **pare e pergunte**.
- Corrigir os pontos fracos acima fora do escopo pedido: relate, não altere por conta própria.
- Nunca teste operações destrutivas em fotos reais ou fora de pastas temporárias.
