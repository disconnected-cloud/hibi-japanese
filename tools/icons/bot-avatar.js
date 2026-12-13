// аватар Telegram-бота: круг, кошка-дух и журавлик-оригами с письмом
const { Resvg } = require('@resvg/resvg-js'); const fs = require('fs');
const { SH, WA, KI } = require('./palette');
const fonts = [__dirname + '/../../xplat/Assets/fonts/NotoSerifJP-Regular.otf'];
const head = 'data:image/png;base64,' + fs.readFileSync(__dirname + '/art/hibi-head.png').toString('base64');
const L = '#3A2630';
const crane = (x, y, s) => `<g transform="translate(${x} ${y}) scale(${s})" stroke="${L}" stroke-width="1.4" stroke-linejoin="round">
  <path d="M-2 -1 L-8 -24 L6 0 Z" fill="#E9E4F2"/>
  <path d="M-12 3 L-27 -12 L-7 6 Z" fill="#FFFFFF"/>
  <path d="M12 3 L25 -13 L22 -6 L16 6 Z" fill="#FFFFFF"/><path d="M25 -13 L30 -11 L23.5 -9 Z" fill="${SH}"/>
  <path d="M-14 4 L0 -3 L16 4 L0 9 Z" fill="#FFFFFF"/>
  <path d="M2 0 L18 -22 L9 4 Z" fill="#FFF3F6"/>
  <g transform="rotate(-6 2 16)"><rect x="-5" y="10" width="15" height="10" rx="1.5" fill="${KI}"/><path d="M-5 11 L2.5 16 L10 11" fill="none"/></g></g>`;
const body = `<defs>
  <linearGradient id="bg" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#2B3F78"/><stop offset="1" stop-color="#E5608A"/></linearGradient>
  <clipPath id="c"><circle cx="64" cy="64" r="64"/></clipPath></defs>
  <g clip-path="url(#c)">
    <rect width="128" height="128" fill="url(#bg)"/>
    <circle cx="64" cy="70" r="40" fill="#FBE3EA" opacity="0.25"/>
    ${[[20, 26, 1.6], [30, 100, 1.2], [108, 96, 1.4], [16, 70, 1]].map(([x, y, r]) => `<circle cx="${x}" cy="${y}" r="${r}" fill="#fff" opacity="0.8"/>`).join('')}
    <path d="M14 40 C30 26 50 22 70 26" fill="none" stroke="#fff" stroke-width="1.5" stroke-dasharray="3 4" opacity="0.7"/>
    <image href="${head}" x="18" y="26" width="104" height="104"/>
    ${crane(98, 34, 1.05)}
    <g transform="rotate(-8 30 100)"><rect x="19" y="89" width="22" height="22" rx="6" fill="${SH}" stroke="${WA}" stroke-width="2"/>
      <text x="30" y="106" font-family="Noto Serif JP" font-weight="bold" font-size="16" text-anchor="middle" fill="${WA}">日</text></g>
  </g>`;
const svg = (w) => `<svg xmlns="http://www.w3.org/2000/svg" width="${w}" height="${w}" viewBox="0 0 128 128">${body}</svg>`;
const r = (s, w) => new Resvg(s, { font: { fontFiles: fonts, loadSystemFonts: false }, fitTo: { mode: 'width', value: w } }).render().asPng();
fs.writeFileSync(__dirname + '/out/hibi-bot-avatar.png', r(svg(640), 640));
// просмотр: большой, как в списке чатов (56) и в сообщении (36)
const prev = `<svg xmlns="http://www.w3.org/2000/svg" width="520" height="300"><rect width="520" height="300" fill="#17212B"/>
  <g transform="translate(20 20) scale(2)">${body}</g><g transform="translate(300 40) scale(0.4375)">${body}</g><g transform="translate(300 130) scale(0.28)">${body}</g>
  <text x="370" y="74" font-size="18" fill="#fff" font-family="Noto Serif JP">Hibi бот</text><text x="350" y="150" font-size="14" fill="#8a9aa9" font-family="Noto Serif JP">Новый пост!</text></svg>`;
fs.writeFileSync(__dirname + '/out/hibi-bot-preview.png', r(prev, 520));
