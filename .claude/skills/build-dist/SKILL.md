---
name: build-dist
description: Publica o aplicativo WPF PhotoManager em dist/ com zip, SHA-256 e ULTIMA.txt, depois de testar e verificando a integridade, sem apagar versões anteriores. Use quando pedirem build de distribuição, publicação, release, pacote ou executável para entrega.
---

# Distribuição

## Quando usar
Sempre que for gerar algo para entregar. Nenhum artefato de distribuição é criado fora de `dist/`.

## Fatos do repositório
- Projeto de inicialização: `src/PhotoManager.Wpf/PhotoManager.Wpf.csproj` (`AssemblyName` = `PhotoManager`, `net10.0-windows`).
- **Não há versão declarada**, perfil de publicação (`.pubxml`) nem definição de RID ou self-contained. Esses valores são decisões do usuário.

## Passos
1. Obtenha **versão** e **modo** (`AutoContido` ou `DependenteDoFramework`). Se não foram informados, apresente as opções e pergunte; veja `dist/ULTIMA.txt`, se existir, para o que foi usado antes.
   - `AutoContido`: maior, não exige .NET instalado; o restore pode baixar pacotes de runtime.
   - `DependenteDoFramework`: menor, exige o .NET 10 Desktop Runtime na máquina de destino.
2. RID: `win-x64` por padrão; outro só a pedido.
3. Verifique `git status`: informe se há alterações não commitadas (o script registra isso em `ULTIMA.txt`).
4. Rode (em segundo plano; demora):
   `.\scripts\publicar.ps1 -Versao <x.y.z> -Modo <modo> [-TesteDeFumaca]`
   O script roda a qualidade em Release, publica em `dist/PhotoManager-<versão>/`, gera `.zip` e `.zip.sha256`, verifica a integridade e atualiza `dist/ULTIMA.txt`.
5. `-TesteDeFumaca` abre uma janela por alguns segundos com dados isolados em `.local/fumaca`; avise o usuário antes. Ele só prova que o app abre e cria o banco.
6. Para rechecar um pacote: `.\scripts\verificar-artefato.ps1 -Zip dist\PhotoManager-<versão>.zip`.
7. Informe versão, commit, diretório, zip, SHA-256, modo, RID, resultado do teste de fumaça e o que ficou sem teste.

## Verificações
- Códigos: 0 ok, 1 compilação/publicação, 2 testes, 3 parâmetro/ambiente, 4 artefato inválido.
- Antes de distribuir, o agente `revisor` deve ter revisado as mudanças.
- Dependência nova desde a última versão: skill `dependencias-e-licencas` (avisos de terceiros).
- Publicar grava em `bin/` e `obj/`, inclusive arquivos versionados: eles aparecem no `git status` e não vão para commit.

## Condições de parada
- Versão já existente em `dist/`: não sobrescreva nem apague; peça outra versão.
- Qualidade falhou: nada é publicado.
- Nunca apague versões anteriores sem autorização. Compilar não prova que o app funciona.
