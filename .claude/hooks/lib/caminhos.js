'use strict';
// Proteção de caminhos.
// - Escrita só dentro da raiz do projeto ou nas pastas temporárias/de trabalho do Claude Code.
// - Dentro da raiz, protege .git/ e docs/Fotos/ (CR2 reais usadas só para leitura pelos testes).
// - Protege o catálogo real em %LOCALAPPDATA%\PhotoManager.
// - Em comandos, analisa apenas os que apagam ou movem arquivos. Não restringe a EXECUÇÃO de nada:
//   SDK .NET, NuGet global, programas do PATH e diretórios do sistema continuam livres.
const path = require('path').win32;
const { dividir, programa } = require('./comando');

function ambientePadrao(raiz) {
  const perfil = process.env.USERPROFILE || process.env.HOME || 'C:\\Users\\desconhecido';
  const local = process.env.LOCALAPPDATA || path.join(perfil, 'AppData', 'Local');
  const temp = process.env.TEMP || path.join(local, 'Temp');
  return {
    raiz: semBarra(path.resolve(raiz)),
    perfil,
    local,
    appdata: process.env.APPDATA || path.join(perfil, 'AppData', 'Roaming'),
    temp,
    externos: [temp, path.join(local, 'Temp'), path.join(local, 'Claude-Data'), path.join(perfil, '.claude', 'projects'), path.join(perfil, '.claude', 'plans')],
    catalogoReal: path.join(local, 'PhotoManager'),
  };
}

function semBarra(p) { return p.replace(/\\+$/, ''); }

// Normaliza caminhos Windows e Unix/Git Bash (/k/..., /c/...), ~ e variáveis comuns; resolve '..'.
// Devolve null quando não há como saber o destino.
function resolver(caminho, base, amb) {
  let p = String(caminho).trim().replace(/^["']+|["']+$/g, '');
  if (!p) return null;
  const variaveis = { USERPROFILE: amb.perfil, HOME: amb.perfil, LOCALAPPDATA: amb.local, APPDATA: amb.appdata, TEMP: amb.temp, TMP: amb.temp, CLAUDE_PROJECT_DIR: amb.raiz };
  p = p.replace(/^(\$env:|%|\$\{|\$)(USERPROFILE|HOME|LOCALAPPDATA|APPDATA|TEMP|TMP|CLAUDE_PROJECT_DIR)(?![A-Za-z0-9_])(%|\})?/i, (_, __, nome) => variaveis[nome.toUpperCase()]);
  if (/^(\$|%\w+%)/.test(p)) return null;
  if (p === '~' || /^~[\\/]/.test(p)) p = amb.perfil + p.slice(1);
  if (/^\/dev\/(null|stdout|stderr)$/.test(p)) return null;
  const unidade = /^\/(?:cygdrive\/|mnt\/)?([A-Za-z])(?:\/(.*))?$/.exec(p);
  if (unidade) p = `${unidade[1]}:\\${unidade[2] || ''}`;
  else if (/^\/tmp(\/|$)/.test(p)) p = amb.temp + p.slice(4);
  else if (p.startsWith('/')) return `\\\\unix${p.replace(/\//g, '\\')}`;   // caminho absoluto Unix: sempre fora da raiz
  p = p.replace(/\//g, '\\').replace(/^\\\\\?\\/, '');
  const curinga = p.search(/[*?[]/);
  if (curinga >= 0) {                                                     // com curinga, avalia a parte fixa
    const corte = p.slice(0, curinga).lastIndexOf('\\');
    p = corte >= 0 ? p.slice(0, corte + 1) : '.';
  }
  if (/^[A-Za-z]:$/.test(p)) p += '\\';
  return path.resolve(base, p);
}

function dentro(caminho, pasta) {
  const a = semBarra(caminho).toLowerCase() + '\\';
  const b = semBarra(pasta).toLowerCase() + '\\';
  return a.startsWith(b);
}

function igual(a, b) { return semBarra(a).toLowerCase() === semBarra(b).toLowerCase(); }

// Motivo do bloqueio, ou null quando alterar o caminho é aceitável.
function motivoBloqueio(alvo, amb, destrutivo) {
  if (dentro(alvo, amb.catalogoReal)) return 'catálogo real do usuário (%LOCALAPPDATA%\\PhotoManager); use PHOTOMANAGER_ROOT com uma pasta em .local\\';
  if (dentro(alvo, amb.raiz)) {
    if (dentro(alvo, path.join(amb.raiz, '.git'))) return 'alteração direta em .git\\';
    if (dentro(alvo, path.join(amb.raiz, 'docs', 'Fotos'))) return 'docs\\Fotos contém fotos RAW reais, somente leitura';
    if (destrutivo && igual(alvo, amb.raiz)) return 'apagar ou mover a raiz do projeto';
    return null;
  }
  for (const pasta of amb.externos) {
    if (dentro(alvo, pasta) && !(destrutivo && igual(alvo, pasta))) return null;
  }
  return 'caminho fora da raiz do projeto';
}

const DESTRUTIVOS = /^(rm|rmdir|rd|del|erase|ri|remove-item|mv|move|mi|move-item|rename-item|ren|rni|clear-content|clc|shred|truncate|robocopy)$/;
const COM_OPCOES_CMD = ['del', 'erase', 'rd', 'rmdir', 'move', 'ren', 'robocopy'];

// Devolve null (nada a objetar) ou { decisao: 'bloquear' | 'perguntar', motivo, alvo }.
function avaliar(entrada, raiz, amb = ambientePadrao(raiz)) {
  const ferramenta = entrada.tool_name;
  const parametros = entrada.tool_input || {};
  const cwd = entrada.cwd || amb.raiz;

  if (['Write', 'Edit', 'NotebookEdit'].includes(ferramenta)) {
    const arquivo = parametros.file_path || parametros.notebook_path;
    if (!arquivo) return null;
    const alvo = resolver(arquivo, cwd, amb);
    if (!alvo) return { decisao: 'bloquear', motivo: 'não foi possível resolver o caminho', alvo: arquivo };
    const motivo = motivoBloqueio(alvo, amb, false);
    return motivo ? { decisao: 'bloquear', motivo: `${motivo} (${alvo})`, alvo: arquivo } : null;
  }
  if (!['Bash', 'PowerShell'].includes(ferramenta) || !parametros.command) return null;

  let pergunta = null;
  let atual = cwd;
  for (const segmento of dividir(parametros.command, ferramenta === 'Bash')) {
    let i = 0;
    while (i < segmento.length && (/^\w+=/.test(segmento[i]) || ['sudo', 'command', 'nohup', 'time', 'xargs', 'env'].includes(segmento[i]))) i++;
    if (i >= segmento.length) continue;
    const verbo = programa(segmento[i]);
    const resto = segmento.slice(i + 1);

    if (['cd', 'chdir', 'set-location', 'sl', 'pushd'].includes(verbo)) {
      const novo = resto.find((a) => !a.startsWith('-'));
      const resolvido = novo && resolver(novo, atual, amb);
      if (resolvido) atual = resolvido;
      continue;
    }
    const findApaga = verbo === 'find' && (resto.includes('-delete') || /-exec\s+rm\b/.test(resto.join(' ')));
    if (!DESTRUTIVOS.test(verbo) && !findApaga) continue;
    if (verbo === 'robocopy' && !resto.some((a) => /^\/(mir|purge|mov|move)$/i.test(a))) continue;

    let argumentos = resto.filter((a) => !a.startsWith('-') && !/^(\d?>|<)/.test(a) && a !== '<texto>');
    if (COM_OPCOES_CMD.includes(verbo)) argumentos = argumentos.filter((a) => !/^\/[A-Za-z]{1,6}(:\S*)?$/.test(a));  // opções do cmd (/q, /s)
    if (findApaga) argumentos = resto.slice(0, 1);

    for (const parte of argumentos.flatMap((a) => a.split(','))) {
      if (/^(\$null|nul|null|\$true|\$false|SilentlyContinue|Stop|Ignore|Continue)?$/i.test(parte)) continue;
      const alvo = resolver(parte, atual, amb);
      if (!alvo) {
        if (/^(\$|%)/.test(parte)) pergunta = pergunta || { decisao: 'perguntar', motivo: `comando destrutivo (${verbo}) com variável que o hook não resolve: ${parte}`, alvo: parametros.command };
        continue;
      }
      const motivo = motivoBloqueio(alvo, amb, true);
      if (motivo) return { decisao: 'bloquear', motivo: `${verbo} em ${alvo}: ${motivo}`, alvo: parametros.command };
    }
  }
  return pergunta;
}

module.exports = { avaliar, resolver, ambientePadrao };
