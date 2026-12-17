// Shared glyphs follow the points, rings and brass inlay of the court.
const paths = {
  sun:'M2 17h20M6 21h12M6 17a6 6 0 0 1 12 0M12 3v4M3 8l3 3M21 8l-3 3M2 13h1m18 0h1',
  dice:'M12 2 2 7.4v9.2L12 22l10-5.4V7.4zM2 7.4 12 13l10-5.6M12 13v9M11.6 7.5h.8M5.2 12h.4m2.8 4.4h.4m7.2-2.1h.4m2-2.7h.4m-2.6 5.3h.4',
  seed:'M10 3 6 21M18 3l-4 18M4 9h17M3 15h17',
  cup:'M6 3h12v4c0 5-2.4 8-6 8s-6-3-6-8zM6 5H2c0 4 1.7 7 5.2 7M18 5h4c0 4-1.7 7-5.2 7M12 15v4M7 21h10M9 19h6',
  settings:'M3 6h7m4 0h7M3 12h13m4 0h1M3 18h2m4 0h12M14 6a2 2 0 1 0-4 0 2 2 0 0 0 4 0M20 12a2 2 0 1 0-4 0 2 2 0 0 0 4 0M9 18a2 2 0 1 0-4 0 2 2 0 0 0 4 0',
  help:'M21.5 12a9.5 9.5 0 1 1-19 0 9.5 9.5 0 1 1 19 0M9.3 9a2.8 2.8 0 1 1 4.4 2.3Q12 12.4 12 14m0 3v.1',
  fullscreen:'M3 9V3h6m6 0h6v6M3 15v6h6m6 0h6v-6',
  restore:'M9 3v6H3m18 0h-6V3M3 15h6v6m6 0v-6h6',
  back:'M10 5l-7 7 7 7M3 12h18',
  home:'M2 11 12 2l10 9M5 9v12h5v-7h4v7h5V9',
  next:'m9 5 7 7-7 7',
  retry:'M4 11a8 8 0 1 1 1.1 5M4 4v7h7',
  delete:'M10 5h11v14H10l-8-7zm2 4 6 6m-6 0 6-6',
  play:'M6 3v18l14-9z',
  map:'M3 5 9 3l6 2 6-2v16l-6 2-6-2-6 2zM9 3v16M15 5v16',
  pause:'M8 5v14m8-14v14',
  close:'M6 6l12 12M6 18 18 6',
  check:'m4 12 5 5L20 6',
  skill:'M12 1 15 9 23 12l-8 3-3 8-3-8-8-3 8-3zM12 8v8M8 12h8',
  dash:'M4 4l8 8-8 8M12 4l8 8-8 8',
  mage:'M19 2l3 5-5 5-5-5 5-5zM14.5 9.5 3 21m4-8 4 4m-5-14v5M3.5 5.5h5',
  warrior:'M7 17 18 6M9 15 6 12 16 2h6v6L12 18zM3 11l10 10M3 19l2 2',
  archer:'M3 3q-2 20 18 18L3 3zM6 18 21 3M14 4l7-1-1 7',
  sound:'M4 9v6h4l5 5V4L8 9zM16 8q4 4 0 8m2-11q7 7 0 14',
  music:'M9 17V5l11-2v12M9 17a3 3 0 1 1-6 0 3 3 0 1 1 6 0M20 15a3 3 0 1 1-6 0 3 3 0 1 1 6 0',
  touch:'M7 13V5a2 2 0 0 1 4 0v5l6 1q3 .5 3 4v1l-2 5H9l-6-7q-1.2-2 1-3z',
  shield:'M12 2 3 5v6q1 8 9 11 8-3 9-11V5zM12 6v11M7 10h10',
  time:'M7.5 3h9M12 3v3M19 8l2-2M12 10v4l3 2M20 14a8 8 0 1 1-16 0 8 8 0 1 1 16 0',
  user:'M16 7a4 4 0 1 1-8 0 4 4 0 1 1 8 0M4 21a8 8 0 0 1 16 0z'
};
export function icon(name) {
  return `<svg class="glyph" viewBox="0 0 24 24" aria-hidden="true"><path d="${paths[name]}"/></svg>`;
}

export const crest = `<svg class="crest" viewBox="-40 -40 80 80" aria-hidden="true" fill="none" stroke="currentColor">
 <circle r="27"/><circle r="22" stroke-opacity=".55"/>
 <path d="M-23-23 0-12 23-23 12 0 23 23 0 12-23 23-12 0Z"/>
 <path d="M0-39 9-9 34 0 9 9 0 39-9 9-34 0-9-9Z" fill="#10262a" stroke-width="1.7"/>
 <path d="M0-29 0 29M-26 0h52" stroke-width="1.7"/>
 <path d="m0-11 9 11-9 11-9-11Z" fill="#95e4e4" stroke="#142629" stroke-width="4"/>
</svg>`;

export function esc(value) {
  return String(value ?? '').replaceAll('&','&amp;').replaceAll('<','&lt;').replaceAll('>','&gt;')
    .replaceAll('"','&quot;').replaceAll("'","&#39;");
}
export function clock(ms) {
  const n = Math.max(0, Math.floor(ms || 0));
  const pad = n=>String(n).padStart(2,'0');
  return pad(Math.floor(n / 60000))+':'+pad(Math.floor(n / 1000)%60)+'.'+String(n%1000).padStart(3,'0');
}
export const modes = {lesson:'First Light', random:'Random run', seed:'Seeded run', ranked:'Weekly trial', practice:'Weekly practice'};
