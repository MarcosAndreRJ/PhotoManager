# Scripts do repositório

Windows PowerShell 5.1 ou superior. Execute a partir da raiz. Cada script tem ajuda: `Get-Help .\scripts\<nome>.ps1 -Full`.
Se a política de execução bloquear, use `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\<nome>.ps1` (vale só para o processo).

| Script | Função | Altera algo? |
|---|---|---|
| `ambiente.ps1` | SDK, runtimes, projetos, NuGet, diretórios | não |
| `qualidade.ps1` | compila e testa; erros, avisos e falhas por arquivo:linha | `bin/`, `obj/`, `.local/` |
| `diagnostico-repo.ps1` | separa código de `bin/obj`; acha arquivos indevidos | não |
| `publicar.ps1` | gera `dist/PhotoManager-<versão>/`, `.zip`, `.sha256`, `ULTIMA.txt` | `bin/`, `obj/`, `.local/`, `dist/` |
| `verificar-artefato.ps1` | confere hash e conteúdo de um pacote | não |
| `limpar.ps1` | limpa subpastas de `.local/` (simulação sem `-Confirmar`) | só com `-Confirmar` |
| `comum.ps1` | funções compartilhadas (não executar direto) | — |

Códigos de saída: `0` sucesso, `1` compilação/publicação, `2` testes, `3` parâmetro ou ambiente, `4` artefato ou arquivo indevido.
Parâmetro rejeitado pelo próprio PowerShell (fora do conjunto ou do padrão) sai com `1`, sem executar nada.

`.local/` guarda temporários, logs, resultados de teste e dados de desenvolvimento. Não é versionada.
Os hooks ficam em `.claude/hooks/` (teste com `.claude/hooks/testar-hooks.ps1`).
