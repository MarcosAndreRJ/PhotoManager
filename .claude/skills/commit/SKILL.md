---
name: commit
description: Prepara e cria commits do PhotoManager em português no formato tipo(escopo), adicionando arquivos por nome após revisar o diff e rodar a qualidade, sem push. Use somente quando o usuário pedir para commitar.
---

# Commit

## Quando usar
Somente a pedido do usuário. Se o ramo atual for `main`, confirme se o commit deve ir nele ou em um ramo novo.

## Passos
1. `.\scripts\diagnostico-repo.ps1` e `git status`.
2. `git diff -- . ':(exclude)**/bin/**' ':(exclude)**/obj/**'` e `git diff --cached --stat`. Abra os arquivos novos.
3. Separe por arquivo: **novos**, **alterados**, **removidos**. Identifique o que pertence à tarefa. A pasta pode ser compartilhada com outras sessões: não inclua alterações que não são suas sem confirmação.
4. Rode a skill `qualidade` (ou o agente `executor-testes`). Com falha, não commite: informe.
5. Mensagem em português: `tipo(escopo): resumo no imperativo`.
   - Tipos: `feat`, `fix`, `refactor`, `test`, `docs`, `build`, `chore`.
   - Escopos já usados: `transfer`. Nomeie pela área (biblioteca, catalogo, metadados, microstock, persistencia, claude).
   - Corpo opcional explicando o porquê. Acrescente as linhas de coautoria que a sessão determinar.
6. Adicione **por nome**: `git add -- caminho1 caminho2`. Nunca `git add -A`, `git add .` ou `git commit -a`.
7. Confira `git diff --cached --stat` e rode de novo `diagnostico-repo.ps1`.
8. `git commit` e depois `git log -1 --stat`.

## Nunca incluir
`bin/`, `obj/` (mesmo os já versionados), `dist/`, `.local/`, bancos (`*.db`), logs, temporários, `*.pmpart`, `*.pm-tmp`, `*.pm-bak`, `.env`, `.claude/settings.local.json`, fotos reais.

## Verificações
- O `git log -1 --stat` mostra só os arquivos pretendidos.
- `user.name` e `user.email` não foram alterados.

## Condições de parada
- Nunca use `--no-verify`, `-n`, `--no-gpg-sign` nem altere hooks para o commit passar.
- **Sem push** sem pedido explícito; push forçado é proibido.
- Pare se houver segredo no diff, arquivo indevido preparado, conflito, ou dúvida sobre o que pertence à tarefa.
- Não use `amend`, `reset` ou `rebase` sem autorização.
