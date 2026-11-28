# PhotoManager — instruções para o Claude Code

Escreva instruções, documentação, comentários relevantes e commits em **português**; identificadores seguem o código.

## 1. Projeto

Aplicativo desktop Windows para gerenciar acervos de fotos e vídeos (biblioteca, organização virtual, metadados, duplicatas, transferência, workflow microstock local).
C#, .NET 10, WPF, MVVM, SQLite (`Microsoft.Data.Sqlite`, SQL manual), `Microsoft.Extensions.DependencyInjection` e `Logging`, xUnit.

| Projeto | Papel | Referencia |
|---|---|---|
| `src/PhotoManager.Domain` | entidades | — |
| `src/PhotoManager.Application` | contratos, regras, planners | Domain |
| `src/PhotoManager.Infrastructure` | disco, imagens, metadados, logging | Application |
| `src/PhotoManager.Persistence` | esquema e repositórios SQLite | Application, Domain, Infrastructure |
| `src/PhotoManager.Wpf` | views, view models, composição (`App.xaml.cs`) | todos |
| `tests/PhotoManager.Tests` | xUnit | Wpf |

Leia conforme a tarefa: [arquitetura](docs/ARCHITECTURE.md), [status](docs/IMPLEMENTATION_STATUS.md), [limitações](docs/KNOWN_LIMITATIONS.md), [handoff](docs/HANDOFF.md).
**O código prevalece**: há trechos desatualizados nesses documentos. Planejado não é implementado.

## 2. Regras invioláveis

**Acervo**
- Nunca modifique ou exclua um arquivo original sem operação explicitamente autorizada; não sobrescreva fora do mecanismo seguro; preserve os dados que não mudam.
- Confira no disco o resultado de copiar, mover e excluir. Respeite confirmação, planejamento e validação.
- Operações destrutivas tratam conflitos e falhas. SQLite + disco **nunca** é uma transação atômica.
- Havendo risco de perda de dados, **pare e pergunte**.

**Catálogo**
- Mantenha integridade referencial, transações e regras de domínio; não deixe registros inconsistentes.
- Considere arquivos ausentes, inacessíveis ou renomeados por fora. Operações interrompidas devem ser identificáveis.
- Migrações versionadas no Git, idempotentes e testadas (skill `migracao-catalogo`; hoje não há número de versão de esquema).
- Testes e experimentos nunca tocam bancos reais (`%LocalAppData%\PhotoManager`) nem fotos reais. `docs/Fotos` é somente leitura.

**Arquitetura**
- Respeite camadas e contratos; sem dependência indevida, sem SQLite na UI, sem regra de negócio em ViewModel ou code-behind, sem regra duplicada.
- Procure solução existente antes de criar abstração; justifique mudança relevante.

**Ambiente e distribuição**
- Distribuição somente em `dist/` na raiz, sem misturar com o código; intermediários ficam nos diretórios dos projetos.
- Não apague versões sem autorização. Compilar não prova que funciona: teste antes.
- Temporários, dados de desenvolvimento, logs e resultados em `.local/` quando possível. Não altere configuração ou instalação global; não restrinja SDK .NET, NuGet ou Windows. Limpeza só em diretórios autorizados.
- `bin/` e `obj/` têm arquivos versionados: não os inclua em commits nem os remova do índice sem autorização.
- A pasta pode ter outras sessões trabalhando: não use `stash`, `reset` ou troca de ramo sem combinar, e não rode dois `dotnet build/test` ao mesmo tempo.

## 3. Skills e agentes

Antes de qualquer tarefa, consulte a tabela abaixo. Se houver Skill ou agente aplicável, utilize-o primeiro. Trabalhe diretamente apenas quando nenhum se aplicar, explicando brevemente o motivo.

- Delegue tarefas mecânicas ou de saída longa. Use agentes para testes, revisão, build de distribuição, migrações e documentação.
- Este arquivo autoriza o uso dos agentes abaixo nas tarefas indicadas.
- Não delegue decisão arquitetural sem contexto. Se o resultado de um agente for duvidoso, assuma a análise.
- Tarefa recorrente sem cobertura: avalie criar uma skill e proponha.

| Tarefa | Skill | Agente |
|---|---|---|
| Diagnosticar SDK, NuGet e diretórios | `ambiente-desenvolvimento` | `executor-testes` (se for parte de build/teste) |
| Compilar, testar, avisos | `qualidade` | `executor-testes` (proativo após mudanças) |
| Escrever testes | `midias-de-teste`, `qualidade` | `escritor-testes` |
| Criar fixtures de mídia | `midias-de-teste` | `escritor-testes` |
| Revisar antes de commit ou distribuição | — | `revisor` (proativo) |
| Commit (só a pedido) | `commit` | `redator-commit` |
| Publicar distribuição | `build-dist` | `empacotador` |
| Mudar esquema SQLite | `migracao-catalogo` | `migrador-banco` |
| Metadados EXIF/IPTC/XMP | `metadados-fotograficos` | direto; depois `escritor-testes` e `revisor` |
| Copiar, mover, renomear, excluir arquivos | `operacoes-arquivos` | direto; depois `escritor-testes` e `revisor` |
| Biblioteca, indexação, miniaturas, filtros, coleções | `biblioteca-e-catalogo` | direto; depois `executor-testes` |
| Duplicatas | `duplicatas` | direto; depois `executor-testes` |
| Atualizar documentação | `documentacao` | `documentador` |
| Adicionar ou avaliar dependência | `dependencias-e-licencas` | direto |

Organização virtual, transferência e microstock não têm agente próprio: transferência segue `operacoes-arquivos`; coleções e tags seguem `biblioteca-e-catalogo`; microstock é trabalho direto (hoje é só local, sem rede).

## 4. Comandos (Windows PowerShell, na raiz)

| Ação | Comando |
|---|---|
| Diagnóstico | `.\scripts\ambiente.ps1` |
| Restaurar | `dotnet restore PhotoManager.sln` |
| Compilar | `.\scripts\qualidade.ps1 -Etapa Compilar` |
| Testar | `.\scripts\qualidade.ps1 -Etapa Testar` |
| Qualidade completa | `.\scripts\qualidade.ps1` (`-Configuracao Release` se preciso) |
| Executar com dados isolados | `$env:PHOTOMANAGER_ROOT="$PWD\.local\dev-data"; dotnet run --project src\PhotoManager.Wpf` |
| Estado do repositório | `.\scripts\diagnostico-repo.ps1` |
| Publicar | `.\scripts\publicar.ps1 -Versao <x.y.z> -Modo <AutoContido\|DependenteDoFramework>` |
| Limpar `.local/` | `.\scripts\limpar.ps1` (simula; `-Confirmar` apaga) |
| Testar hooks | `node .claude/hooks/testar-hooks.js` |

Os hooks (`.claude/hooks/`) exigem `node` no PATH; **sem ele, nada é bloqueado**. Eles analisam o texto do comando e não são um isolamento de segurança. Bloqueios ficam em `.local/logs/hooks-bloqueios.log`.

Detalhes em [scripts/README.md](scripts/README.md). Não use `dotnet clean` sem avisar: altera `bin/` e `obj/` versionados.

## 5. Distribuição
Siga a skill `build-dist`.

## 6. Commits
Siga a skill `commit`. Sem `--no-verify`/`-n`; sem push sem pedido; push forçado proibido.

## 7. Convenções encontradas no código

- C#: `Nullable` e `ImplicitUsings` ativos; namespaces com `;`; classes `sealed`; `record` para dados imutáveis; construtores primários; sufixo `Async` e `CancellationToken` como último parâmetro. Em Infrastructure, Wpf e testes, `System.IO` entra por `<Using>` (o `UseWPF` o remove). Não há `.editorconfig` nem analisadores configurados.
- Nomes: tipos e membros em inglês; textos ao usuário, comentários e mensagens de exceção em português. Um tema por arquivo, podendo reunir tipos relacionados; classes grandes usam `partial` (`LibraryViewModel.Pro.cs`).
- WPF/MVVM: `RelayCommand`/`AsyncRelayCommand` e `ViewModelBase` próprios (sem framework MVVM); view models em `ViewModels/` e também em `Views/`; recursos de tema mesclados em `App.xaml`, nunca aninhados (ver regras aprendidas no [handoff](docs/HANDOFF.md)).
- Decisões puras em classes `*Planner`/validadores na Application, testáveis sem UI.
- DI composta em `App.xaml.cs`; um `SqliteCatalogRepository` implementa várias interfaces.
- Logging: `ILogger<T>` com parâmetros nomeados; arquivo em `Logs/photomanager.log`.
- Exceções: filtre tipos esperados (`catch ... when (ex is IOException or UnauthorizedAccessException)`); em lote, registre a falha por item.
- Testes: xUnit em um único projeto, serviços reais com `TestEnvironment`, arquivos `<Tema>Tests.cs`; janelas WPF em `[Collection("WpfUi")]`.
- Documentação: em `docs/`, atualizada junto com a etapa.

Não imponha padrão incompatível com o existente sem propor antes.
