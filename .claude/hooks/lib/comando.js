'use strict';
// Divide uma linha de comando (bash ou PowerShell) em segmentos; cada segmento é uma lista de argumentos.
// Entende aspas, separadores ; | & e quebras de linha, parênteses, chaves e crases; ignora corpo de heredoc e here-string.

// escapeBarra: no bash, \" dentro de aspas duplas é uma aspa literal; no PowerShell a barra é um caractere comum.
function dividir(comando, escapeBarra = true) {
  let texto = String(comando).replace(/\r/g, '');
  texto = texto.replace(/@'\n[\s\S]*?\n'@/g, " '<texto>' ").replace(/@"\n[\s\S]*?\n"@/g, ' "<texto>" ');
  texto = texto.replace(/<<-?[ \t]*(['"]?)(\w+)\1([^\n]*)\n(?:[\s\S]*?\n)??[ \t]*\2[ \t]*(?=\n|\)|$)/g, ' <texto> $3\n');
  texto = texto.replace(/\\\n/g, ' ').replace(/`\n/g, ' ');

  const segmentos = [];
  let atual = [];
  let palavra = '';
  let temPalavra = false;
  let aspas = '';
  for (let i = 0; i < texto.length; i++) {
    const c = texto[i];
    if (aspas) {
      if (c === aspas) aspas = '';
      else if (escapeBarra && aspas === '"' && c === '\\' && texto[i + 1] === '"') { palavra += '"'; i++; }
      else palavra += c;
      continue;
    }
    if (c === '"' || c === "'") { aspas = c; temPalavra = true; continue; }
    // ${VAR} faz parte da palavra
    if (c === '$' && texto[i + 1] === '{') {
      const fim = texto.indexOf('}', i);
      if (fim > 0) { palavra += texto.slice(i, fim + 1); temPalavra = true; i = fim; continue; }
    }
    // 2>&1 não separa comandos
    if (c === '&' && texto[i - 1] === '>') { palavra += c; temPalavra = true; continue; }
    const separa = ';|&\n(){}`'.includes(c);
    if (separa || /\s/.test(c)) {
      if (temPalavra) { atual.push(palavra); palavra = ''; temPalavra = false; }
      if (separa && atual.length) { segmentos.push(atual); atual = []; }
      continue;
    }
    palavra += c;
    temPalavra = true;
  }
  if (temPalavra) atual.push(palavra);
  if (atual.length) segmentos.push(atual);

  // Comandos embutidos: bash -c "...", powershell -Command "...", cmd /c "..."
  const embutidos = [];
  for (const s of segmentos) {
    for (let i = 1; i < s.length - 1; i++) {
      if (/^(-c|-lc|-command|\/c)$/i.test(s[i]) && /(^|[\\/ ])(bash|sh|pwsh|powershell|cmd)(\.exe)?( |$)/i.test(s.slice(0, i).join(' '))) {
        embutidos.push(...dividir(s.slice(i + 1).join(' '), escapeBarra));
        break;
      }
    }
  }
  return segmentos.concat(embutidos);
}

// Nome do programa sem pasta nem .exe, em minúsculas.
function programa(argumento) {
  return String(argumento).split(/[\\/]/).pop().toLowerCase().replace(/\.exe$/, '');
}

module.exports = { dividir, programa };
