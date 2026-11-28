'use strict';
// Testa os hooks. Nenhum comando testado é executado.
// A maioria dos casos chama as regras diretamente; alguns rodam o hook como o Claude Code (processo + JSON no stdin).
// Uso: node .claude/hooks/testar-hooks.js    Saída: 0 = tudo passou; 2 = há falha.
const path = require('path');
const { spawnSync } = require('child_process');
const caminhos = require('./lib/caminhos');
const git = require('./lib/git');

const raiz = path.resolve(__dirname, '..', '..');
const unix = '/' + raiz[0].toLowerCase() + raiz.slice(2).replace(/\\/g, '/');
const casos = [];
const comando = (regra, esperado, texto, agente = '', ferramenta = 'Bash') =>
  casos.push({ regra, esperado, nome: agente ? `[${agente}] ${texto}` : texto, entrada: { tool_name: ferramenta, tool_input: { command: texto }, cwd: raiz, agent_type: agente } });
const arquivo = (esperado, alvo, ferramenta = 'Write') =>
  casos.push({ regra: 'caminhos', esperado, nome: `${ferramenta} ${alvo}`, entrada: { tool_name: ferramenta, tool_input: { file_path: alvo }, cwd: raiz } });

// Git: bloqueios
['git commit --no-verify -m "x"', 'git commit -n -m "x"', 'git commit -anm "x"', 'git commit -m "x" --no-verif', 'git -C . commit -n -m x',
  'cd src && git commit --no-verify', 'bash -c "git push --force"', 'git push --force', 'git push -f origin main', 'git push origin main --force-with-lease',
  'git push origin +main', 'git push --mirror', 'git push origin :main', 'git push -uf origin main', 'git config --global user.name x',
  'git config user.email a@b.c', 'git config --global core.autocrlf false', 'git -c core.hooksPath=/dev/null commit -m x', 'git merge --no-verify outra',
  '"C:\\Program Files\\Git\\cmd\\git.exe" push --force', 'git commit --author="a <b@c>" -m x'].forEach((c) => comando('git', 'bloquear', c));
comando('git', 'bloquear', 'git status; git push --force', '', 'PowerShell');
// Git: permitidos
['git status', 'git diff --stat', 'git log -1', 'git commit -m "fix(x): tratar -n e --no-verify no texto"', 'git commit -m "corrige push --force"',
  'git config --global --get user.name', 'git config --list --show-origin', 'git config user.name', 'git add scripts/qualidade.ps1', 'dotnet build',
  "git commit -F - <<'EOF'\ndocs: explicar git push --force\nEOF", 'git commit -m "$(cat <<\'EOF\'\ndocs: git commit -n\nEOF\n)"',
  'grep -rn "git push" docs', 'git log -n 5'].forEach((c) => comando('git', 'permitir', c));
comando('git', 'permitir', "git commit -m @'\nexplica o git commit --no-verify\n'@", '', 'PowerShell');
// Git: confirmação
['git push', 'git push -u origin ramo', 'git reset --hard HEAD', 'git clean -fd', 'git stash', 'git checkout -- .'].forEach((c) => comando('git', 'perguntar', c));
// Agentes somente leitura
comando('git', 'permitir', 'git diff HEAD -- src 2>&1 | head -50', 'revisor');
comando('git', 'permitir', 'git status; git log -5', 'revisor');
comando('git', 'bloquear', 'git commit -m x', 'revisor');
comando('git', 'bloquear', 'echo a > src/x.cs', 'revisor');
comando('git', 'bloquear', 'sed -i s/a/b/ src/x.cs', 'revisor');
comando('git', 'bloquear', 'dotnet build', 'revisor');
comando('git', 'bloquear', 'git diff --output=x.txt', 'revisor');
comando('git', 'permitir', '.\\scripts\\qualidade.ps1 -Configuracao Release', 'executor-testes', 'PowerShell');
comando('git', 'permitir', 'powershell -NoProfile -ExecutionPolicy Bypass -File scripts/qualidade.ps1', 'executor-testes');
comando('git', 'permitir', 'dotnet test PhotoManager.sln', 'executor-testes', 'PowerShell');
comando('git', 'bloquear', 'Set-Content src\\x.cs a', 'executor-testes', 'PowerShell');
comando('git', 'bloquear', 'dotnet format', 'executor-testes', 'PowerShell');
comando('git', 'bloquear', '.\\scripts\\publicar.ps1 -Versao 1.0.0 -Modo AutoContido', 'executor-testes', 'PowerShell');

// Caminhos: arquivos
arquivo('permitir', path.join(raiz, 'src', 'novo.cs'));
arquivo('permitir', 'tests/PhotoManager.Tests/Novo.cs', 'Edit');
arquivo('permitir', path.join(process.env.TEMP, 'claude', 'x', 'scratchpad', 'a.txt'));
arquivo('permitir', path.join(process.env.USERPROFILE, '.claude', 'projects', 'p', 'memory', 'm.md'));
arquivo('permitir', `${unix}/README.md`);
arquivo('bloquear', '..\\fora.txt');
arquivo('bloquear', `${raiz}\\src\\..\\..\\fora.txt`);
arquivo('bloquear', 'C:\\Windows\\System32\\drivers\\etc\\hosts');
arquivo('bloquear', '/etc/passwd');
arquivo('bloquear', path.join(process.env.USERPROFILE, '.gitconfig'), 'Edit');
arquivo('bloquear', path.join(process.env.LOCALAPPDATA, 'PhotoManager', 'Data', 'photomanager.db'));
arquivo('bloquear', 'docs/Fotos/IMG_001.cr2');
arquivo('bloquear', '.git/config', 'Edit');
arquivo('bloquear', `${raiz}-outro\\a.txt`);

// Caminhos: comandos
['rm -rf .local/tmp', `rm -f "${unix}/.local/tmp/a"`, 'mv src/a.cs src/b.cs', 'rm -rf /tmp/x', "ls '/c/Program Files/dotnet'",
  '"C:/Program Files/dotnet/dotnet.exe" --info', 'cat C:/Windows/win.ini', 'rm -f src/a.tmp 2>/dev/null', 'dotnet nuget locals all --list'].forEach((c) => comando('caminhos', 'permitir', c));
['rm -rf /', 'rm -rf ..', 'rm -rf ../outro', 'rm -rf .', 'cd .. && rm -rf x', 'rm -rf docs/Fotos', 'rm -rf .git', 'rm ~/.gitconfig',
  'mv src/a.cs /c/Users/a.cs', 'find .. -name "*.x" -delete', 'rm -rf /usr/bin', 'rm -rf "${HOME}/x"'].forEach((c) => comando('caminhos', 'bloquear', c));
comando('caminhos', 'bloquear', 'Remove-Item -Recurse -Force C:\\Windows\\Temp\\..\\System32\\x', '', 'PowerShell');
comando('caminhos', 'bloquear', 'Remove-Item "$env:LOCALAPPDATA\\PhotoManager" -Recurse', '', 'PowerShell');
comando('caminhos', 'bloquear', 'Move-Item -Path .\\README.md -Destination ..\\README.md', '', 'PowerShell');
comando('caminhos', 'bloquear', 'cmd /c "del /q ..\\arquivo.txt"', '', 'PowerShell');
comando('caminhos', 'permitir', 'Remove-Item .local\\tmp\\a.txt -Force -ErrorAction SilentlyContinue', '', 'PowerShell');
comando('caminhos', 'permitir', 'del /q .local\\tmp\\a.txt', '', 'PowerShell');
comando('caminhos', 'perguntar', 'Remove-Item "$destino\\sub" -Recurse', '', 'PowerShell');

// No PowerShell a barra invertida não escapa aspas: o que vem depois continua sendo analisado.
comando('caminhos', 'bloquear', 'Get-ChildItem "src\\"; Remove-Item ..\\x -Recurse', '', 'PowerShell');
comando('git', 'bloquear', 'Test-Path "src\\"; git push --force', '', 'PowerShell');

let falhas = 0;
const regras = { git, caminhos };
for (const caso of casos) {
  const r = regras[caso.regra].avaliar(caso.entrada, raiz);
  const obtido = r ? r.decisao : 'permitir';
  if (obtido !== caso.esperado) {
    falhas++;
    console.log(`FALHOU  ${caso.regra}  esperado=${caso.esperado} obtido=${obtido}  ${caso.nome}${r ? `\n        ${r.motivo}` : ''}`);
  }
}

// Ponta a ponta: mesmo protocolo do Claude Code.
const pontaAPonta = [
  ['bloquear', { tool_name: 'Bash', tool_input: { command: 'git push --force' } }],
  ['bloquear', { tool_name: 'PowerShell', tool_input: { command: 'git commit --no-verify -m x' } }],
  ['bloquear', { tool_name: 'Write', tool_input: { file_path: 'C:\\Windows\\x.txt' } }],
  ['perguntar', { tool_name: 'Bash', tool_input: { command: 'git push' } }],
  ['permitir', { tool_name: 'Bash', tool_input: { command: 'git status' } }],
  ['permitir', { tool_name: 'Edit', tool_input: { file_path: path.join(raiz, 'README.md') } }],
];
for (const [esperado, entrada] of pontaAPonta) {
  const r = spawnSync(process.execPath, [path.join(__dirname, 'pre-tool-use.js')], { input: JSON.stringify({ cwd: raiz, ...entrada }), encoding: 'utf8', env: { ...process.env, CLAUDE_PROJECT_DIR: raiz } });
  let obtido = r.status === 2 && r.stderr ? 'bloquear' : r.status === 0 ? 'permitir' : `erro(${r.status}) ${r.stderr}`;
  if (r.status === 0 && r.stdout && JSON.parse(r.stdout).hookSpecificOutput.permissionDecision === 'ask') obtido = 'perguntar';
  if (obtido !== esperado) { falhas++; console.log(`FALHOU  ponta a ponta  esperado=${esperado} obtido=${obtido}  ${JSON.stringify(entrada)}`); }
}

const total = casos.length + pontaAPonta.length;
console.log(`Casos: ${total}  Aprovados: ${total - falhas}  Falhas: ${falhas}  (ponta a ponta: ${pontaAPonta.length})`);
process.exit(falhas > 0 ? 2 : 0);
