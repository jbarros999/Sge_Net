/** Coluna para impressão/CSV de um relatório tabular. */
export interface ColRelatorio<T> {
  titulo: string;
  valor: (row: T) => string;
  /** Alinha à direita (números). */
  n?: boolean;
}

const escHtml = (v: string) => v.replace(/[<>&]/g, (m) => ({ '<': '&lt;', '>': '&gt;', '&': '&amp;' }[m]!));

/** Abre uma página limpa (cabeçalho + tabela) e dispara a impressão do navegador (Ctrl+P → PDF). */
export function imprimirRelatorio<T>(titulo: string, subtitulo: string, cols: ColRelatorio<T>[], linhas: T[]): void {
  const cabec = cols.map((c) => `<th style="text-align:${c.n ? 'right' : 'left'}">${escHtml(c.titulo)}</th>`).join('');
  const corpo = linhas.map((row) =>
    '<tr>' + cols.map((c) => `<td style="text-align:${c.n ? 'right' : 'left'}">${escHtml(c.valor(row))}</td>`).join('') + '</tr>').join('');
  const html = `<!doctype html><html lang="pt-BR"><head><meta charset="utf-8"><title>${escHtml(titulo)}</title>
    <style>body{font-family:Arial,Helvetica,sans-serif;font-size:12px;margin:18px;color:#222}
    h2{color:#283593;margin:0 0 .2rem} .meta{color:#666;margin:0 0 .8rem;font-size:11px}
    table{width:100%;border-collapse:collapse} th,td{border-bottom:1px solid #ddd;padding:3px 8px}
    thead th{background:#eef0f8;color:#283593} tbody tr:nth-child(even){background:#f6f7fb}</style></head>
    <body><h2>${escHtml(titulo)}</h2><p class="meta">${escHtml(subtitulo)}</p>
    <table><thead><tr>${cabec}</tr></thead><tbody>${corpo}</tbody></table>
    <script>window.onload=function(){window.print()}<\/script></body></html>`;
  const w = window.open('', '_blank');
  if (w) { w.document.write(html); w.document.close(); }
}

/** Exporta um relatório tabular em CSV (separador ';', BOM UTF-8 — abre no Excel pt-BR). */
export function exportarCsvRelatorio<T>(titulo: string, cols: ColRelatorio<T>[], linhas: T[]): void {
  const esc = (v: string) => `"${v.replace(/"/g, '""')}"`;
  const cabec = cols.map((c) => esc(c.titulo)).join(';');
  const corpo = linhas.map((row) => cols.map((c) => esc(c.valor(row))).join(';'));
  const csv = '﻿' + [cabec, ...corpo].join('\r\n');
  const url = URL.createObjectURL(new Blob([csv], { type: 'text/csv;charset=utf-8' }));
  const a = document.createElement('a');
  a.href = url;
  a.download = `${titulo}.csv`;
  a.click();
  URL.revokeObjectURL(url);
}
