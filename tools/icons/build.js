// Иллюстрации Hibi (свои, в японском стиле): node build.js [папка] [лист.png] — PNG 128×128 в Assets/emoji (имена прежние) и лист для просмотра
const { Resvg } = require('@resvg/resvg-js');
const fs = require('fs'), path = require('path');
const fonts = ['NotoSerifJP-Regular.otf', 'NotoSansJP-Bold.otf'].map(f => path.join(__dirname, '../../xplat/Assets/fonts', f));
const all = Object.assign({}, ...fs.readdirSync(__dirname).filter(f => /^icons\d+\.js$/.test(f)).sort().map(f => require('./' + f)));
const out = process.argv[2] || path.join(__dirname, '../../Assets/emoji'); fs.mkdirSync(out, { recursive: true });
const svg = (body, size) => `<svg xmlns="http://www.w3.org/2000/svg" width="${size}" height="${size}" viewBox="0 0 128 128">${body}</svg>`;
const render = (s, w) => new Resvg(s, { font: { fontFiles: fonts, loadSystemFonts: false, defaultFontFamily: 'Noto Serif JP' }, fitTo: { mode: 'width', value: w } }).render().asPng();
const names = Object.keys(all).sort();
for (const n of names) fs.writeFileSync(path.join(out, n + '.png'), render(svg(all[n], 128), 128));
if (process.argv[3]) {
  const cols = 10, cell = 150, rows = Math.ceil(names.length / cols);
  let body = '';
  names.forEach((n, i) => {
    const x = (i % cols) * cell, y = Math.floor(i / cols) * cell;
    body += `<g transform="translate(${x + 11} ${y + 4}) scale(1)">${all[n]}</g><text x="${x + 75}" y="${y + 144}" font-size="10" fill="#bbb" text-anchor="middle" font-family="Noto Sans JP">${n.slice(0, 22)}</text>`;
  });
  const W = cols * cell, H = rows * cell;
  const sheet = `<svg xmlns="http://www.w3.org/2000/svg" width="${W}" height="${H}" viewBox="0 0 ${W} ${H}"><rect width="${W}" height="${H}" fill="#1B1C22"/>${body}</svg>`;
  fs.writeFileSync(process.argv[3], render(sheet, W));
}
console.log(names.length, 'icons');
