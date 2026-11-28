---
name: documentacao
description: Atualiza a documentação do PhotoManager (README, arquitetura, status, limitações, funcionalidades, histórico, desenvolvimento e distribuição) conferindo cada afirmação no código e nos testes. Use após concluir mudanças que alterem comportamento, ou quando pedirem para revisar ou atualizar documentos.
---

# Documentação

## Mapa
| Documento | Conteúdo |
|---|---|
| `README.md` | visão geral, uso e desenvolvimento |
| `docs/ARCHITECTURE.md` | camadas, dependências, decisões, fluxos |
| `docs/IMPLEMENTATION_STATUS.md` | o que está pronto e histórico por etapa |
| `docs/KNOWN_LIMITATIONS.md` | limitações reais |
| `docs/HANDOFF.md` | estado, regras aprendidas, próximos passos |
| `docs/MANUAL_TEST_CHECKLIST.md` | conferências manuais |
| `docs/LIBRARY_PRO.md`, `docs/*_PLAN.md`, `docs/prompt*/` | funcionalidades e planos (plano não é prova de implementação) |
| `scripts/README.md` | scripts de desenvolvimento e distribuição |
| `CLAUDE.md` | instruções do Claude Code (enxuto; não duplica os acima) |

## Passos
1. Delimite a mudança (`git diff`, `git log`).
2. Para cada afirmação, confira no código e nos testes. Sem evidência, não afirme.
3. Separe: **implementado e testado**, **implementado sem teste**, **parcial**, **planejado**.
4. Procure o mesmo assunto nos outros documentos e deixe-os coerentes; aponte seções antigas contraditórias em vez de apenas acrescentar texto no fim.
5. Remova uma limitação só com evidência (código e teste ou conferência registrada); cite-a no resumo.
6. Números (testes, versões) só com execução real nesta tarefa; identifique a data.
7. Escreva em português, mantendo identificadores como no código.

## Divergências já observadas (reconfira antes de usar)
- README: o roadmap marca como pendentes recursos que aparecem no código (por exemplo, Transferência).
- `ARCHITECTURE.md`: formatos e edição somente em JPEG não refletem CR2, vídeo e sidecar `.xmp`.
- `HANDOFF.md` e `TRANSFER_MODULE_PLAN.md` discordam sobre as etapas 3–6 da Transferência.

## Verificações
Links e caminhos citados existem; comandos citados correspondem aos reais.

## Condições de parada
Código e documento divergem e não dá para saber qual é o comportamento pretendido: relate e pergunte. Não altere código nesta skill.
