'use strict';
// Regras de Git.
// Bloqueia: commit --no-verify / -n, desvio de hooks ou assinatura, push forçado (e variantes),
// escrita em config global/de sistema e mudança de user.name/user.email.
// Pede confirmação: qualquer push e comandos que descartam ou escondem trabalho.
// Para os agentes somente leitura (revisor, executor-testes), restringe o shell a uma lista de comandos.
const { dividir, programa } = require('./comando');

// Opção longa por extenso ou abreviada (o Git aceita prefixos únicos).
function opcaoLonga(argumento, opcao, minimo) {
  const nome = argumento.split('=')[0];
  return nome.length >= minimo && opcao.startsWith(nome);
}

function avaliarCommit(resto) {
  const comValor = ['--message', '--file', '--date', '--reuse-message', '--reedit-message', '--fixup', '--squash', '--template', '--trailer'];
  for (let k = 0; k < resto.length; k++) {
    const a = resto[k];
    if (a === '--') break;
    if (comValor.includes(a)) { k++; continue; }
    if (a.startsWith('--')) {
      if (opcaoLonga(a, '--no-verify', 6)) return 'git commit --no-verify é proibido.';
      if (opcaoLonga(a, '--no-gpg-sign', 8)) return 'git commit --no-gpg-sign é proibido.';
      if (a === '--author' || a.startsWith('--author=')) return 'não altere a autoria do commit.';
      continue;
    }
    if (/^-[A-Za-z]/.test(a)) {
      for (let n = 1; n < a.length; n++) {
        const letra = a[n];
        if (letra === 'n') return 'git commit -n (--no-verify) é proibido.';
        if ('mFCct'.includes(letra)) { if (n === a.length - 1) k++; break; }   // o restante é o valor
        if (letra === 'S' || letra === 'u') break;
      }
    }
  }
  return null;
}

function avaliarPush(resto) {
  for (const a of resto) {
    if (a.startsWith('--')) {
      if (/^--(force|force-with-lease|force-if-includes|mirror|delete|prune)(=.*)?$/.test(a) || opcaoLonga(a, '--force', 4) || opcaoLonga(a, '--mirror', 4)) return `push forçado ou destrutivo é proibido (${a}).`;
      if (opcaoLonga(a, '--no-verify', 6)) return 'git push --no-verify é proibido.';
    } else if (/^-[A-Za-z]*[fd]/.test(a)) return `push forçado ou destrutivo é proibido (${a}).`;
    else if (/^\+./.test(a)) return `refspec com '+' força o push (${a}).`;
    else if (/^:./.test(a)) return `refspec ':ref' apaga a referência remota (${a}).`;
  }
  return null;
}

function avaliarConfig(resto) {
  const global = resto.some((a) => a === '--global' || a === '--system');
  const posicionais = resto.filter((a) => !a.startsWith('-') && !/^(\d?>|<)/.test(a));
  const leitura = resto.some((a) => /^--(get|get-all|get-regexp|get-urlmatch|list)$/.test(a) || a === '-l') || ['get', 'list'].includes(posicionais[0]);
  const acaoDeEscrita = resto.some((a) => /^(--unset|--unset-all|--add|--replace-all|--remove-section|--rename-section|--edit|-e|set|unset|edit|remove-section|rename-section)$/.test(a));
  if (leitura || !(posicionais.length >= 2 || acaoDeEscrita)) return null;
  if (global) return 'alterar configuração global ou de sistema do Git não é permitido.';
  if (posicionais.some((a) => /^user\.(name|email)$/i.test(a))) return 'não altere user.name/user.email.';
  if (posicionais.some((a) => /^(core\.hookspath|alias\.)/i.test(a))) return 'não redirecione hooks nem crie aliases do Git.';
  return null;
}

const GIT_LEITURA = /^\S*git(\.exe)?(\s+(-C\s+\S+|--no-pager|-c\s+core\.quotepath=\w+))*\s+(status|diff|log|show|ls-files|blame|check-ignore|rev-parse|merge-base|shortlog|describe|grep|cat-file|count-objects)(\s|$)/i;
const LIVRES = /^(cd|chdir|set-location|pwd|get-location|ls|dir|get-childitem|cat|get-content|head|tail|wc|measure-object|select-object|select-string|where-object|sort-object|group-object|format-table|format-list|out-string|rg|grep|echo|write-output|test-path|get-filehash)$/;
const SOMENTE_LEITURA = ['revisor', 'executor-testes'];

function avaliarAgente(agente, comando, segmentos) {
  const semAspas = comando.replace(/'[^'\n]*'|"[^"\n]*"/g, '""').replace(/\d?>&\d/g, '').replace(/\d?>\s*(\$null|\/dev\/null|NUL)\b/gi, '');
  if (semAspas.includes('>')) return `o agente ${agente} não redireciona saída para arquivo.`;
  for (const segmento of segmentos) {
    const verbo = programa(segmento[0]);
    const texto = segmento.join(' ');
    if (LIVRES.test(verbo)) continue;
    if (verbo === 'git' && GIT_LEITURA.test(texto) && !/(^|\s)--output(=|\s|$)/.test(texto)) continue;
    if (agente === 'executor-testes') {
      if (verbo === 'dotnet' && /^\S+\s+(--version|--info|--list-sdks|--list-runtimes|build|test|restore|list|sln\s+\S+\s+list|nuget\s+(list|locals\s+\S+\s+--list))(\s|$)/i.test(texto)) continue;
      if (/^((powershell|pwsh)(\.exe)?\s+(-NoProfile\s+|-ExecutionPolicy\s+\S+\s+)*(-File\s+)?)?(\S*[\\/])?scripts[\\/](ambiente|qualidade|diagnostico-repo|verificar-artefato)\.ps1(\s|$)/i.test(texto)) continue;
    }
    return `o agente ${agente} é somente leitura; comando não permitido: ${texto}`;
  }
  return null;
}

// Devolve null ou { decisao: 'bloquear' | 'perguntar', motivo, alvo }.
function avaliar(entrada) {
  if (!['Bash', 'PowerShell'].includes(entrada.tool_name)) return null;
  const comando = entrada.tool_input && entrada.tool_input.command;
  if (!comando) return null;
  const segmentos = dividir(comando, entrada.tool_name === 'Bash');
  const bloquear = (motivo) => ({ decisao: 'bloquear', motivo, alvo: comando });
  let pergunta = null;
  const perguntar = (motivo) => { pergunta = pergunta || { decisao: 'perguntar', motivo, alvo: comando }; };

  for (const segmento of segmentos) {
    const i = segmento.findIndex((a) => programa(a) === 'git');
    if (i < 0) continue;
    let j = i + 1;
    while (j < segmento.length && segmento[j].startsWith('-')) {         // opções globais antes do subcomando
      if (segmento[j] === '-c' && j + 1 < segmento.length) {
        const valor = segmento[j + 1];
        if (/^core\.hookspath/i.test(valor)) return bloquear('git -c core.hooksPath desativa os hooks do repositório.');
        if (/^user\.(name|email)=/i.test(valor)) return bloquear('não altere user.name/user.email.');
        if (/^commit\.gpgsign=(false|0|no|off)/i.test(valor)) return bloquear('não desative a assinatura de commits.');
        j += 2;
        continue;
      }
      if (['-C', '--git-dir', '--work-tree', '--namespace'].includes(segmento[j])) { j += 2; continue; }
      j++;
    }
    if (j >= segmento.length) continue;
    const sub = segmento[j].toLowerCase();
    const resto = segmento.slice(j + 1);
    let motivo = null;
    if (sub === 'commit') motivo = avaliarCommit(resto);
    else if (sub === 'push') { motivo = avaliarPush(resto); perguntar('git push só com autorização explícita do usuário.'); }
    else if (sub === 'config') motivo = avaliarConfig(resto);
    else if (['merge', 'pull', 'cherry-pick', 'revert', 'rebase', 'am'].includes(sub)) {
      if (resto.some((a) => a.startsWith('--') && opcaoLonga(a, '--no-verify', 6))) motivo = `git ${sub} --no-verify é proibido.`;
      if (sub === 'rebase') perguntar('git rebase reescreve histórico.');
    }
    const descarta = (sub === 'reset' && resto.includes('--hard'))
      || (sub === 'clean' && resto.some((a) => /^(-[A-Za-z]*f|--force)/.test(a)))
      || sub === 'restore' || sub === 'stash' || sub === 'switch'
      || (sub === 'checkout' && resto.some((a) => ['--', '.', '-f', '--force'].includes(a)))
      || (sub === 'branch' && resto.includes('-D'))
      || ['filter-branch', 'filter-repo', 'update-ref'].includes(sub);
    if (descarta) perguntar(`git ${sub} pode descartar ou esconder trabalho; a pasta pode ser compartilhada entre sessões.`);
    if (motivo) return bloquear(motivo);
  }

  if (SOMENTE_LEITURA.includes(entrada.agent_type)) {
    const motivo = avaliarAgente(entrada.agent_type, comando, segmentos);
    if (motivo) return bloquear(motivo);
  }
  return pergunta;
}

module.exports = { avaliar };
