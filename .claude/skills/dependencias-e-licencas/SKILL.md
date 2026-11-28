---
name: dependencias-e-licencas
description: Avalia pacotes NuGet e componentes de terceiros do PhotoManager (finalidade, manutenção, compatibilidade com .NET, licença, transitivas, vulnerabilidades e impacto na distribuição). Use antes de adicionar, atualizar ou remover uma dependência, modelo ou serviço externo, e ao preparar avisos de terceiros.
---

# Dependências e licenças

## Passos
1. Justifique a necessidade: o que o .NET, o Windows ou uma dependência atual já resolve?
2. Inventário real (as referências estão nos `.csproj`):
   - `dotnet list PhotoManager.sln package --include-transitive`
   - `dotnet list PhotoManager.sln package --vulnerable --include-transitive`
   - `dotnet list PhotoManager.sln package --outdated` e `--deprecated` (consultam a fonte NuGet)
3. Licença: leia o `.nuspec` e o arquivo de licença no cache NuGet (`dotnet nuget locals global-packages --list`) ou a página oficial. Não deduza a licença pelo nome do pacote; registre a fonte consultada.
4. Avalie manutenção (última versão, status do repositório), compatibilidade com `net10.0-windows`, binários nativos por RID, tamanho e efeito na publicação.
5. Verifique serviços e downloads em tempo de execução: há geocodificação (Nominatim) e tiles do OpenStreetMap com consentimento, e infraestrutura de IA que baixa modelos sob demanda (sem motor instalado). Termos de uso e licença de modelos contam.
6. Distribuição: o repositório **não tem arquivo `LICENSE` nem avisos de terceiros**; o README diz que a licença está por definir. Liste os avisos necessários.
7. Entregue: tabela pacote / versão / finalidade / licença / fonte / transitivas relevantes / vulnerabilidades / riscos / recomendação.
8. Se adicionar ou atualizar: rode a skill `qualidade`.

## Verificações
Cada afirmação sobre licença ou vulnerabilidade indica a fonte e a data. Consulta que falhou (sem rede) é "não verificado", nunca "sem vulnerabilidades".

## Condições de parada
Licença restritiva, copyleft, uso comercial limitado, ausente ou incerta; pacote abandonado ou preterido; vulnerabilidade conhecida; ou mudança de versão maior: sinalize e aguarde decisão. Não escolha a licença do projeto.
