'use strict';
// Hook PreToolUse (Bash|PowerShell|Write|Edit|NotebookEdit): aplica a proteção de caminhos e as regras de Git.
// Saída: código 2 + stderr bloqueia; JSON com permissionDecision "ask" pede confirmação; silêncio não decide nada.
// É uma barreira contra enganos, não um isolamento: comando ofuscado ou programa chamado pelo comando escapa.
// Em Node porque a inicialização do PowerShell é lenta demais para rodar a cada ferramenta.
const fs = require('fs');
const path = require('path');
const caminhos = require('./lib/caminhos');
const git = require('./lib/git');

const raiz = path.resolve(process.env.CLAUDE_PROJECT_DIR || path.join(__dirname, '..', '..'));

function registrar(resultado, hook, agente) {
  try {
    const pasta = path.join(raiz, '.local', 'logs');
    fs.mkdirSync(pasta, { recursive: true });
    const alvo = String(resultado.alvo)                              // credenciais não vão para o log
      .replace(/(:\/\/)[^/\s@]+@/g, '$1***@')
      .replace(/((password|senha|token|api[_-]?key|secret)\s*[=:]\s*)\S+/gi, '$1***')
      .replace(/\s+/g, ' ').slice(0, 300);
    const decisao = resultado.decisao === 'bloquear' ? 'BLOQUEADO' : 'PERGUNTAR';
    fs.appendFileSync(path.join(pasta, 'hooks-bloqueios.log'), `${new Date().toISOString()}\t${decisao}\t${hook}\t${agente || ''}\t${resultado.motivo.replace(/\s+/g, ' ')}\t${alvo}\n`);
  } catch { /* falha de log não libera nem trava a ferramenta */ }
}

let entrada;
try {
  const texto = fs.readFileSync(0, 'utf8').replace(/^﻿/, '');
  entrada = JSON.parse(texto);
} catch (erro) {
  process.stderr.write(`pre-tool-use: entrada ilegível (${erro.message})`);
  process.exit(1);
}

let pergunta = null;
for (const [hook, regra] of [['proteger-caminhos', caminhos], ['proteger-git', git]]) {
  const resultado = regra.avaliar(entrada, raiz);
  if (!resultado) continue;
  registrar(resultado, hook, entrada.agent_type);
  if (resultado.decisao === 'bloquear') {
    process.stderr.write(`Bloqueado pelo hook ${hook}: ${resultado.motivo}`);
    process.exitCode = 2;
    pergunta = null;
    break;
  }
  pergunta = pergunta || resultado;
}
if (pergunta && process.exitCode !== 2) {
  process.stdout.write(JSON.stringify({ hookSpecificOutput: { hookEventName: 'PreToolUse', permissionDecision: 'ask', permissionDecisionReason: pergunta.motivo } }));
}
