// Иконка Hibi: персонаж на красном солнце, бумажный фон васи.
// Персонаж — «Kemonomimi girl in chibi style», Niabot, CC BY-SA 3.0 (Wikimedia Commons), без фона; поэтому и иконка — CC BY-SA 3.0.
// node app-icon.js → ../../Assets/app.png (1024) и PNG 16–256 для app.ico (собирает make_ico.py)
const { Resvg } = require('@resvg/resvg-js'); const fs = require('fs'); const path = require('path');
const { SH, WA } = require('./palette');
const data = (f) => 'data:image/png;base64,' + fs.readFileSync(path.join(__dirname, 'art', f)).toString('base64');
const plate = (inner) => `<defs><clipPath id="c"><rect x="4" y="4" width="120" height="120" rx="28"/></clipPath></defs>
  <rect x="4" y="4" width="120" height="120" rx="28" fill="${WA}"/><g clip-path="url(#c)">${inner}</g>`;
// крупно — голова целиком; мелко (≤ 24 px) — лицо, плашка без скругления по краям
const big = plate(`<circle cx="64" cy="62" r="48" fill="${SH}"/><image href="${data('hibi-head.png')}" x="12" y="18" width="108" height="108"/>`);
const small = `<rect x="0" y="0" width="128" height="128" rx="22" fill="${WA}"/><circle cx="64" cy="60" r="54" fill="${SH}"/>
  <image href="${data('hibi-face.png')}" x="2" y="4" width="124" height="124"/>`;
const render = (body, w) => new Resvg(`<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 128 128">${body}</svg>`, { fitTo: { mode: 'width', value: w } }).render().asPng();
const out = process.argv[2] || path.join(__dirname, 'out'); fs.mkdirSync(out, { recursive: true });
fs.writeFileSync(path.join(__dirname, '../../Assets/app.png'), render(big, 1024));
for (const s of [16, 20, 24, 32, 40, 48, 64, 128, 256]) fs.writeFileSync(path.join(out, `app-${s}.png`), render(s <= 24 ? small : big, s));
console.log('ok');
