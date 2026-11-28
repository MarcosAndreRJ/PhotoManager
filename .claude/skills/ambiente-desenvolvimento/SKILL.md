---
name: ambiente-desenvolvimento
description: Diagnostica o ambiente do PhotoManager (SDK .NET, solução e projetos, NuGet, diretórios de saída, intermediários e dados locais) sem instalar nem alterar configuração global. Use antes do primeiro build de uma sessão, quando dotnet restore/build falhar por causa de SDK ou NuGet, ou ao perguntarem onde ficam saídas, logs e dados.
---

# Ambiente de desenvolvimento

## Quando usar
Primeiro build da sessão, erro de SDK, restore ou pacote, ou dúvida sobre onde algo é gravado.

## Passos
1. Rode `.\scripts\ambiente.ps1` (somente leitura). Mostra SDK, runtimes, projetos e `TargetFramework`, arquivos de configuração, fontes e caches NuGet e diretórios.
2. Confira: os projetos usam `net10.0` / `net10.0-windows` com WPF; é preciso Windows e SDK 10 ou superior. A referência é o que está nos `.csproj`; não há `global.json`.
3. Para pacotes: `dotnet restore PhotoManager.sln`. As versões estão em cada `.csproj` (não há gerenciamento central).
4. Registre no relatório os comandos executados, o código de saída e o que não foi verificado.

## Diretórios
| O quê | Onde |
|---|---|
| Saída e intermediários | `bin/` e `obj/` de cada projeto (há arquivos deles versionados no Git; não os inclua em commits) |
| Temporários, logs, resultados de teste, dados de desenvolvimento | `.local/` na raiz (ignorada pelo Git) |
| Distribuição | `dist/` na raiz (skill `build-dist`) |
| Dados reais do usuário | `%LocalAppData%\PhotoManager` — não ler nem alterar |

Para executar o app sem tocar nos dados reais, defina `PHOTOMANAGER_ROOT` só no processo:

```powershell
$env:PHOTOMANAGER_ROOT = "$PWD\.local\dev-data"; dotnet run --project src\PhotoManager.Wpf
```

O app tem instância única: se já houver um aberto, o novo encerra sem mensagem.

## Verificações
- `ambiente.ps1` saiu com código 0.
- Nenhuma variável, fonte NuGet, ferramenta ou configuração global foi alterada.

## Condições de parada
- SDK ou runtime ausente: informe o que falta e **peça autorização**; não instale nada.
- Correção que exija mudar configuração global, fonte NuGet ou PATH: pare e pergunte.
- Não restrinja o acesso ao SDK .NET, ao NuGet global ou aos programas do Windows para "isolar" o ambiente.
