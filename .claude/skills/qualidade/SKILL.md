---
name: qualidade
description: Compila a solução PhotoManager e roda os testes xUnit, resumindo erros, avisos e falhas por projeto, arquivo e linha, sem corrigir código. Use após alterar código ou testes, antes de commit ou distribuição, e quando pedirem para verificar se o projeto compila ou passa nos testes.
---

# Qualidade

## Quando usar
Depois de mudanças em código ou testes; antes de commit e de distribuição.

## Passos
1. Garanta que ninguém mais está compilando ou testando nesta pasta (outra sessão, IDE). O script detecta e para com código 3; use `-IgnorarConcorrencia` só se a outra execução for de outro repositório.
2. Rode: `.\scripts\qualidade.ps1` (compilação completa Debug + testes). Variações:
   - `-Configuracao Release`
   - `-Etapa Compilar` ou `-Etapa Testar`
   - `-Filtro "FullyQualifiedName~DuplicateTests"` (resultado parcial: diga que foi filtrado)
3. Os testes levam minutos e podem passar do limite padrão da ferramenta: rode em segundo plano e aguarde.
4. Resuma separando **compilação**, **testes** e **avisos**; cite cada falha como `arquivo:linha` e o nome do teste. Dê os caminhos do log e do TRX.
5. Só chame uma falha de **preexistente** com evidência: reprodução no commit base (cópia separada, sem `stash`, `reset` ou troca de ramo nesta pasta), registro em `docs/`, ou o arquivo envolvido não ter mudado e o teste também falhar sem a mudança. Sem isso, diga "origem não determinada".

## Verificações
- Código de saída: 0 sucesso, 1 compilação, 2 testes, 3 ambiente.
- "0 testes executados" não é sucesso.
- `UiSmokeTests` e as classes `[Collection("WpfUi")]` criam janelas WPF e têm limites de tempo: sob carga podem falhar. Repetir é válido para investigar, mas relate a falha intermitente, não a esconda.
- Um teste de exclusão envia um arquivo de teste para a Lixeira real do Windows.
- `RawSupportTests` lê as CR2 de `docs/Fotos` (somente leitura) e passam sem verificar nada se a pasta não existir.
- Compilar e passar nos testes não prova que a interface funciona; o que falta conferir está em `docs/MANUAL_TEST_CHECKLIST.md`.

## Condições de parada
- **Não corrija código** nesta skill; entregue o diagnóstico.
- Pare e informe se a falha for de ambiente (skill `ambiente-desenvolvimento`) ou se houver outra execução em andamento.
- Nunca desative, ignore ou apague teste para obter verde.
