// Иконки Kotodama, часть 1. viewBox 0 0 128 128, японская палитра, тушевый контур.
const P = require('./palette');
const { SH, SHd, SK, SKd, AI, AId, SO, MA, MAd, KI, KId, WA, WAd, SU, WO, WOd, GR, GRd, WH } = P;
const o = (w = 4, c = SU) => `stroke="${c}" stroke-width="${w}" stroke-linejoin="round" stroke-linecap="round"`;
const jp = (t, x, y, size, fill = SU, extra = "", fam = "Noto Serif JP") => `<text x="${x}" y="${y}" font-family="${fam}" font-size="${size}" font-weight="bold" text-anchor="middle" fill="${fill}" ${extra}>${t}</text>`;

module.exports = {
  alarm_clock: `
    <path d="M30 30 L20 20 M98 30 L108 20" ${o(6)}/>
    <circle cx="30" cy="28" r="13" fill="${KI}" ${o()}/><circle cx="98" cy="28" r="13" fill="${KI}" ${o()}/>
    <path d="M38 108 L32 118 M90 108 L96 118" ${o(6)}/>
    <circle cx="64" cy="70" r="42" fill="${SH}" ${o()}/>
    <circle cx="64" cy="70" r="33" fill="${WA}" ${o(3)}/>
    ${jp('時', 64, 66, 22, SKd, 'opacity="0.55"')}
    <path d="M64 70 L64 48 M64 70 L80 78" ${o(5)}/><circle cx="64" cy="70" r="4" fill="${SU}"/>`,

  artist_palette: `
    <path d="M64 14 C34 14 12 36 12 62 C12 90 34 112 60 112 C70 112 72 104 68 98 C63 90 68 82 78 82 L94 82 C108 82 116 72 116 60 C116 34 92 14 64 14 Z" fill="${WAd}" ${o()}/>
    <circle cx="40" cy="46" r="9" fill="${SH}" ${o(3)}/><circle cx="64" cy="34" r="9" fill="${KI}" ${o(3)}/>
    <circle cx="88" cy="44" r="9" fill="${MA}" ${o(3)}/><circle cx="36" cy="74" r="9" fill="${AI}" ${o(3)}/>
    <path d="M86 112 L112 70" stroke="${SU}" stroke-width="11" stroke-linecap="round"/><path d="M86 112 L112 70" stroke="${WO}" stroke-width="5" stroke-linecap="round"/>
    <path d="M106 66 C112 56 122 58 118 68 Z" fill="${SU}"/>`,

  backpack: `
    <path d="M44 30 C44 14 84 14 84 30" fill="none" ${o(6)}/>
    <rect x="22" y="28" width="84" height="88" rx="22" fill="${SH}" ${o()}/>
    <path d="M22 60 C40 70 88 70 106 60" fill="none" ${o(3)}/>
    <rect x="38" y="72" width="52" height="34" rx="10" fill="${SHd}" ${o()}/>
    <path d="M38 84 L90 84" ${o(3)}/><rect x="58" y="80" width="12" height="9" rx="2" fill="${KI}" ${o(2.5)}/>`,

  bento_box: `
    <rect x="12" y="28" width="104" height="80" rx="10" fill="${SU}" ${o()}/>
    <rect x="18" y="34" width="92" height="68" rx="6" fill="${SHd}"/>
    <path d="M60 34 L60 102 M60 68 L110 68" stroke="${SU}" stroke-width="4"/>
    <ellipse cx="38" cy="68" rx="16" ry="26" fill="${WH}"/><circle cx="38" cy="68" r="6" fill="${SH}"/>
    <ellipse cx="78" cy="52" rx="10" ry="8" fill="${KI}" ${o(2.5)}/><ellipse cx="96" cy="52" rx="8" ry="9" fill="${MA}" ${o(2.5)}/>
    <path d="M70 90 C74 78 100 78 104 90 Z" fill="${WOd}" ${o(2.5)}/><circle cx="76" cy="94" r="4" fill="${SK}"/>`,

  bookmark_tabs: `
    <rect x="26" y="20" width="76" height="94" rx="6" fill="${WA}" ${o()}/>
    <path d="M40 42 L88 42 M40 58 L88 58 M40 74 L76 74 M40 90 L82 90" ${o(3)} opacity="0.6"/>
    <path d="M64 12 L64 46 L74 38 L84 46 L84 12 Z" fill="${SH}" ${o()}/>
    <path d="M100 30 L112 30 L112 44 L100 44 M100 52 L112 52 L112 66 L100 66" fill="${KI}" ${o(3)}/>`,

  books: `
    <rect x="16" y="22" width="24" height="90" rx="4" fill="${AI}" ${o()}/>
    <rect x="40" y="14" width="24" height="98" rx="4" fill="${SH}" ${o()}/>
    <path d="M70 26 L92 20 L114 106 L92 112 Z" fill="${MA}" ${o()}/>
    <path d="M22 40 L34 40 M22 94 L34 94 M46 32 L58 32 M46 94 L58 94" ${o(3, KI)}/>
    ${jp('本', 52, 70, 18, WA)}`,

  briefcase: `
    <path d="M46 34 L46 24 C46 20 48 18 52 18 L76 18 C80 18 82 20 82 24 L82 34" fill="none" ${o(5)}/>
    <rect x="12" y="34" width="104" height="76" rx="10" fill="${WO}" ${o()}/>
    <path d="M12 62 C40 72 88 72 116 62" fill="none" ${o(3)}/>
    <rect x="54" y="58" width="20" height="16" rx="3" fill="${KI}" ${o(3)}/>`,

  bullet_train: `
    <path d="M10 92 L10 60 C10 46 20 40 34 40 L78 40 C98 40 114 60 120 86 L120 92 Z" fill="${WH}" ${o()}/>
    <path d="M10 80 L118 80" stroke="${AI}" stroke-width="8"/>
    <path d="M78 46 C92 48 104 58 110 72 L80 72 Z" fill="${SO}" ${o(3)}/>
    <rect x="22" y="50" width="14" height="14" rx="3" fill="${SO}" ${o(3)}/><rect x="44" y="50" width="14" height="14" rx="3" fill="${SO}" ${o(3)}/>
    <path d="M6 108 L122 108" ${o(5)}/><circle cx="32" cy="96" r="6" fill="${GRd}" ${o(3)}/><circle cx="92" cy="96" r="6" fill="${GRd}" ${o(3)}/>`,

  calendar: `
    <rect x="16" y="22" width="96" height="92" rx="10" fill="${WA}" ${o()}/>
    <path d="M16 32 C16 26 20 22 26 22 L102 22 C108 22 112 26 112 32 L112 46 L16 46 Z" fill="${SH}" ${o()}/>
    <path d="M40 14 L40 30 M88 14 L88 30" ${o(6)}/>
    ${jp('月', 64, 98, 46, SU)}`,

  cherry_blossom: (() => {
    let petals = '';
    for (let i = 0; i < 5; i++) petals += `<path d="M64 64 C48 52 46 26 58 18 L64 26 L70 18 C82 26 80 52 64 64 Z" fill="${SK}" ${o()} transform="rotate(${i * 72} 64 64)"/>`;
    let st = '';
    for (let i = 0; i < 5; i++) st += `<path d="M64 64 L64 44" stroke="${SKd}" stroke-width="3" stroke-linecap="round" transform="rotate(${i * 72 + 36} 64 64)"/><circle cx="64" cy="42" r="3" fill="${KI}" transform="rotate(${i * 72 + 36} 64 64)"/>`;
    return petals + st + `<circle cx="64" cy="64" r="9" fill="${SKd}" ${o(3)}/>`;
  })(),

  chopsticks: `
    <path d="M30 116 L100 12" stroke="${SU}" stroke-width="12" stroke-linecap="round"/><path d="M30 116 L100 12" stroke="${SH}" stroke-width="6" stroke-linecap="round"/>
    <path d="M44 118 L112 22" stroke="${SU}" stroke-width="12" stroke-linecap="round"/><path d="M44 118 L112 22" stroke="${SH}" stroke-width="6" stroke-linecap="round"/>
    <path d="M92 24 L104 30" stroke="${KI}" stroke-width="4"/><path d="M102 34 L114 38" stroke="${KI}" stroke-width="4"/>
    <rect x="16" y="104" width="44" height="14" rx="7" fill="${WAd}" ${o(3)}/>`,

  cityscape: `
    <circle cx="96" cy="30" r="14" fill="${KI}"/>
    <rect x="14" y="50" width="28" height="64" fill="${AI}" ${o()}/>
    <rect x="42" y="26" width="30" height="88" fill="${SO}" ${o()}/>
    <rect x="72" y="58" width="22" height="56" fill="${AId}" ${o()}/><rect x="94" y="72" width="20" height="42" fill="${SH}" ${o()}/>
    ${[38, 54, 70, 86].map(y => `<rect x="49" y="${y}" width="6" height="8" fill="${KI}"/><rect x="60" y="${y}" width="6" height="8" fill="${KI}"/>`).join('')}
    ${[62, 78, 94].map(y => `<rect x="21" y="${y}" width="14" height="6" fill="${KI}"/>`).join('')}
    <path d="M8 114 L120 114" ${o(5)}/>`,

  clapper_board: `
    <rect x="14" y="48" width="100" height="66" rx="6" fill="${SU}" ${o()}/>
    <path d="M14 48 L110 26 L114 40 L18 62 Z" fill="${WH}" ${o()}/>
    <path d="M32 44 L40 58 M56 38 L64 52 M80 33 L88 47 M100 28 L106 42" stroke="${SU}" stroke-width="7"/>
    ${jp('映画', 64, 96, 24, WA)}`,

  cloud_with_rain: `
    <path d="M34 76 C18 76 14 58 26 52 C24 36 44 28 54 38 C60 22 90 22 94 42 C110 40 116 62 102 76 Z" fill="${WH}" ${o()}/>
    <path d="M40 90 L34 106 M64 90 L58 106 M88 90 L82 106" stroke="${AI}" stroke-width="6" stroke-linecap="round"/>
    <path d="M52 96 L48 108 M76 96 L72 108" stroke="${SO}" stroke-width="5" stroke-linecap="round"/>`,

  convenience_store: `
    <rect x="14" y="40" width="100" height="74" fill="${WH}" ${o()}/>
    <path d="M14 40 L114 40 L114 58 L14 58 Z" fill="${MA}" ${o()}/>
    <path d="M14 52 L114 52" stroke="${SH}" stroke-width="5"/><path d="M14 46 L114 46" stroke="${AI}" stroke-width="4"/>
    <rect x="24" y="70" width="38" height="44" fill="${SO}" ${o(3)}/><path d="M43 70 L43 114" ${o(3)}/>
    <rect x="72" y="68" width="32" height="26" fill="${SO}" ${o(3)}/><path d="M76 84 L100 84" stroke="${KI}" stroke-width="4"/>
    ${jp('24', 64, 34, 22, SH)}`,

  couch_and_lamp: `
    <path d="M90 22 L110 22 L114 42 L86 42 Z" fill="${KI}" ${o()}/><path d="M100 42 L100 106 M90 106 L110 106" ${o(4)}/>
    <rect x="16" y="54" width="62" height="30" rx="10" fill="${SK}" ${o()}/>
    <rect x="8" y="70" width="78" height="30" rx="10" fill="${SKd}" ${o()}/>
    <path d="M16 100 L16 110 M78 100 L78 110" ${o(5)}/>`,

  department_store: `
    <path d="M10 40 L64 14 L118 40 Z" fill="${SH}" ${o()}/>
    <rect x="16" y="40" width="96" height="74" fill="${WA}" ${o()}/>
    ${[52, 74].map(y => [24, 46, 68, 90].map(x => `<rect x="${x}" y="${y}" width="14" height="14" fill="${SO}" ${o(2.5)}/>`).join('')).join('')}
    <rect x="52" y="94" width="24" height="20" fill="${AI}" ${o(3)}/>
    ${jp('百', 64, 36, 16, WA)}`,

  ear: `
    <path d="M44 56 C44 26 96 20 96 56 C96 76 80 80 78 96 C76 112 58 116 52 104" fill="${SK}" ${o()}/>
    <path d="M60 58 C60 42 82 42 82 56 C82 66 70 66 70 76" fill="none" ${o(4)}/>
    <path d="M22 40 C16 52 16 64 22 76 M32 46 C29 54 29 62 32 70" fill="none" stroke="${AI}" stroke-width="5" stroke-linecap="round"/>`,

  eyes: `
    <ellipse cx="40" cy="64" rx="24" ry="36" fill="${WH}" ${o()}/><ellipse cx="88" cy="64" rx="24" ry="36" fill="${WH}" ${o()}/>
    <circle cx="46" cy="70" r="12" fill="${SU}"/><circle cx="94" cy="70" r="12" fill="${SU}"/>
    <circle cx="50" cy="65" r="4" fill="${WH}"/><circle cx="98" cy="65" r="4" fill="${WH}"/>`,

  fire: `
    <path d="M64 116 C34 116 20 96 22 74 C24 52 44 44 42 18 C62 28 74 46 70 62 C78 56 82 48 82 40 C100 56 108 76 104 92 C100 108 86 116 64 116 Z" fill="${SH}" ${o()}/>
    <path d="M64 114 C48 114 42 102 44 90 C46 78 58 74 58 62 C70 70 76 80 74 90 C80 86 82 82 84 78 C92 92 88 114 64 114 Z" fill="${KI}"/>`,

  fireworks: (() => {
    let r = '';
    const burst = (cx, cy, n, len, col, w) => { for (let i = 0; i < n; i++) { const a = i * 2 * Math.PI / n; r += `<path d="M${cx + Math.cos(a) * 8} ${cy + Math.sin(a) * 8} L${cx + Math.cos(a) * len} ${cy + Math.sin(a) * len}" stroke="${col}" stroke-width="${w}" stroke-linecap="round"/><circle cx="${cx + Math.cos(a) * (len + 6)}" cy="${cy + Math.sin(a) * (len + 6)}" r="${w / 2 + 1}" fill="${col}"/>`; } };
    burst(56, 54, 12, 34, SH, 5); burst(56, 54, 12, 18, KI, 4); burst(98, 92, 8, 18, SK, 4);
    return `<rect x="0" y="0" width="128" height="128" rx="24" fill="${AId}"/>` + r + `<circle cx="56" cy="54" r="5" fill="${WH}"/>`;
  })(),

  game_die: `
    <path d="M64 12 L112 36 L112 88 L64 116 L16 88 L16 36 Z" fill="${WH}" ${o()}/>
    <path d="M16 36 L64 60 L112 36 M64 60 L64 116" fill="none" ${o()}/>
    <path d="M64 60 L112 36 L112 88 L64 116 Z" fill="${WAd}" ${o()}/>
    <circle cx="64" cy="36" r="8" fill="${SH}"/>
    <circle cx="32" cy="64" r="5" fill="${SU}"/><circle cx="48" cy="90" r="5" fill="${SU}"/>
    <circle cx="80" cy="72" r="5" fill="${SU}"/><circle cx="96" cy="88" r="5" fill="${SU}"/><circle cx="88" cy="56" r="5" fill="${SU}"/><circle cx="104" cy="60" r="5" fill="${SU}"/>`,

  gear: (() => {
    let teeth = '';
    for (let i = 0; i < 8; i++) teeth += `<rect x="56" y="10" width="16" height="22" rx="4" fill="${GR}" ${o()} transform="rotate(${i * 45} 64 64)"/>`;
    return teeth + `<circle cx="64" cy="64" r="40" fill="${GR}" ${o()}/><circle cx="64" cy="64" r="16" fill="${AI}" ${o()}/>`;
  })(),

  graduation_cap: `
    <path d="M36 62 L36 88 C36 100 92 100 92 88 L92 62" fill="${AId}" ${o()}/>
    <path d="M64 24 L120 48 L64 72 L8 48 Z" fill="${AI}" ${o()}/>
    <path d="M64 48 L104 60 L104 92" fill="none" stroke="${KI}" stroke-width="4" stroke-linecap="round"/>
    <path d="M98 92 L110 92 L112 108 L96 108 Z" fill="${KI}" ${o(3)}/>`,

  headphone: `
    <path d="M22 76 L22 62 C22 34 42 18 64 18 C86 18 106 34 106 62 L106 76" fill="none" stroke="${SU}" stroke-width="12" stroke-linecap="round"/>
    <path d="M22 76 L22 62 C22 34 42 18 64 18 C86 18 106 34 106 62 L106 76" fill="none" stroke="${AI}" stroke-width="5" stroke-linecap="round"/>
    <rect x="12" y="66" width="28" height="44" rx="12" fill="${SH}" ${o()}/><rect x="88" y="66" width="28" height="44" rx="12" fill="${SH}" ${o()}/>`,

  hot_beverage: `
    <path d="M48 12 C40 22 56 26 48 36 M66 12 C58 22 74 26 66 36" fill="none" stroke="${GR}" stroke-width="5" stroke-linecap="round"/>
    <path d="M90 60 C112 60 112 90 88 90" fill="none" ${o(8)}/>
    <path d="M18 46 L96 46 L90 98 C88 108 80 112 72 112 L42 112 C34 112 26 108 24 98 Z" fill="${WH}" ${o()}/>
    <path d="M22 60 L94 60" stroke="${WOd}" stroke-width="10"/><path d="M28 74 L88 74" stroke="${SH}" stroke-width="4"/>`,

  hot_springs: `
    <path d="M38 60 C28 46 50 38 40 22 M64 60 C54 46 76 38 66 22 M90 60 C80 46 102 38 92 22" fill="none" stroke="${SH}" stroke-width="8" stroke-linecap="round"/>
    <ellipse cx="64" cy="92" rx="52" ry="24" fill="${SO}" ${o()}/>
    <path d="M28 92 C40 86 50 98 64 92 C78 86 88 98 100 92" fill="none" stroke="${WH}" stroke-width="4" stroke-linecap="round"/>
    ${jp('湯', 64, 110, 14, AId)}`,

  hotel: `
    <rect x="20" y="22" width="88" height="92" fill="${WA}" ${o()}/>
    <rect x="12" y="14" width="104" height="14" rx="4" fill="${AI}" ${o()}/>
    ${[38, 58, 78].map(y => [30, 50, 70, 90].map(x => `<rect x="${x - 2}" y="${y}" width="12" height="12" fill="${SO}" ${o(2.5)}/>`).join('')).join('')}
    <rect x="52" y="94" width="24" height="20" fill="${SH}" ${o(3)}/>`,

  hourglass_done: `
    <rect x="22" y="12" width="84" height="12" rx="4" fill="${WO}" ${o()}/><rect x="22" y="104" width="84" height="12" rx="4" fill="${WO}" ${o()}/>
    <path d="M32 24 L96 24 C96 48 70 56 70 64 C70 72 96 80 96 104 L32 104 C32 80 58 72 58 64 C58 56 32 48 32 24 Z" fill="${SO}" fill-opacity="0.35" ${o()}/>
    <path d="M40 102 C44 88 58 82 64 78 C70 82 84 88 88 102 Z" fill="${KI}"/>
    <path d="M64 66 L64 80" stroke="${KI}" stroke-width="3"/>`,

  house: `
    <path d="M8 60 L64 16 L120 60" fill="none" ${o(6)}/>
    <path d="M22 54 L64 22 L106 54 L106 112 L22 112 Z" fill="${WA}" ${o()}/>
    <path d="M4 62 L64 14 L124 62 L112 64 L64 28 L16 64 Z" fill="${SH}" ${o()}/>
    <rect x="52" y="76" width="24" height="36" fill="${WO}" ${o()}/><rect x="30" y="72" width="16" height="16" fill="${SO}" ${o(3)}/><rect x="82" y="72" width="16" height="16" fill="${SO}" ${o(3)}/>`,

  house_with_garden: `
    <circle cx="104" cy="72" r="18" fill="${MA}" ${o()}/><path d="M104 90 L104 112" ${o(5)}/>
    <path d="M16 62 L50 32 L84 62 L84 112 L16 112 Z" fill="${WA}" ${o()}/>
    <path d="M8 64 L50 26 L92 64 L84 66 L50 38 L16 66 Z" fill="${AI}" ${o()}/>
    <rect x="40" y="80" width="20" height="32" fill="${WO}" ${o()}/>
    <path d="M6 112 L122 112" stroke="${MAd}" stroke-width="6" stroke-linecap="round"/>
    <circle cx="20" cy="104" r="5" fill="${SK}"/><circle cx="30" cy="106" r="4" fill="${KI}"/>`,

  input_numbers: `
    <rect x="12" y="12" width="104" height="104" rx="16" fill="${AI}" ${o()}/>
    ${jp('一', 36, 58, 30, WH)}${jp('二', 64, 58, 30, KI)}${jp('三', 92, 58, 30, SK)}
    ${jp('123', 64, 102, 30, WA, '', 'Noto Sans JP')}`,

  japanese_symbol_for_beginner: `
    <path d="M64 22 L64 118 L22 92 L22 10 Z" fill="${KI}" ${o()}/>
    <path d="M64 22 L64 118 L106 92 L106 10 Z" fill="${MA}" ${o()}/>`,

  keyboard: `
    <rect x="8" y="34" width="112" height="64" rx="10" fill="${WA}" ${o()}/>
    ${[46, 62].map(y => [18, 34, 50, 66, 82, 98].map(x => `<rect x="${x}" y="${y}" width="12" height="11" rx="2" fill="${WH}" ${o(2.5)}/>`).join('')).join('')}
    <rect x="32" y="78" width="64" height="11" rx="2" fill="${WH}" ${o(2.5)}/>
    ${jp('あ', 24, 56, 10, SH)}`,

  light_bulb: `
    <path d="M64 12 C38 12 24 32 24 50 C24 70 42 78 44 92 L84 92 C86 78 104 70 104 50 C104 32 90 12 64 12 Z" fill="${KI}" ${o()}/>
    <path d="M54 92 L54 70 C54 62 74 62 74 70 L74 92" fill="none" stroke="${KId}" stroke-width="4"/>
    <rect x="44" y="92" width="40" height="22" rx="5" fill="${GR}" ${o()}/><path d="M46 103 L82 103" ${o(3)}/>
    <path d="M44 30 C40 36 38 42 38 48" stroke="${WH}" stroke-width="5" stroke-linecap="round" fill="none"/>`,

  link: `
    <rect x="12" y="44" width="62" height="40" rx="20" fill="none" stroke="${SU}" stroke-width="16"/>
    <rect x="12" y="44" width="62" height="40" rx="20" fill="none" stroke="${GR}" stroke-width="8"/>
    <rect x="54" y="44" width="62" height="40" rx="20" fill="none" stroke="${SU}" stroke-width="16"/>
    <rect x="54" y="44" width="62" height="40" rx="20" fill="none" stroke="${SH}" stroke-width="8"/>`,

  man_office_worker: `
    <path d="M18 120 C18 92 36 80 64 80 C92 80 110 92 110 120 Z" fill="${AI}" ${o()}/>
    <path d="M54 80 L64 98 L74 80 Z" fill="${WH}" ${o(3)}/><path d="M64 88 L60 112 L64 118 L68 112 Z" fill="${SH}" ${o(3)}/>
    <circle cx="64" cy="48" r="26" fill="${SK}" ${o()}/>
    <path d="M38 46 C36 20 92 18 90 46 C84 34 50 32 38 46 Z" fill="${SU}"/>
    <circle cx="55" cy="52" r="3" fill="${SU}"/><circle cx="73" cy="52" r="3" fill="${SU}"/><path d="M58 62 C62 65 66 65 70 62" ${o(3)} fill="none"/>`,

  map_of_japan: `
    <rect x="6" y="10" width="116" height="108" rx="16" fill="${SO}" ${o()}/>
    <path d="M86 18 C96 16 106 22 102 30 C98 36 88 34 84 28 Z" fill="${MA}" ${o(3)}/>
    <path d="M88 40 C94 50 90 66 80 74 C72 82 60 84 50 90 C44 94 36 92 34 88 C42 82 54 78 62 70 C72 60 80 50 88 40 Z" fill="${MA}" ${o(3)}/>
    <path d="M38 94 C44 96 46 102 40 104 C34 104 32 98 38 94 Z" fill="${MA}" ${o(3)}/>
    <path d="M22 100 C30 100 32 108 26 112 C18 114 16 104 22 100 Z" fill="${MA}" ${o(3)}/>
    <circle cx="74" cy="70" r="4" fill="${SH}"/>`,

  memo: `
    <rect x="20" y="14" width="76" height="100" rx="6" fill="${WA}" ${o()}/>
    <path d="M34 36 L82 36 M34 54 L82 54 M34 72 L66 72" ${o(3)} opacity="0.55"/>
    <path d="M70 104 L108 46 L118 54 L80 112 L66 116 Z" fill="${KI}" ${o()}/><path d="M66 116 L70 104 L80 112 Z" fill="${SU}"/>
    <path d="M104 52 L114 60" ${o(3)}/>`,

  microphone: `
    <rect x="44" y="10" width="40" height="66" rx="20" fill="${GR}" ${o()}/>
    <path d="M48 32 L80 32 M48 44 L80 44 M48 56 L80 56" stroke="${GRd}" stroke-width="3"/>
    <path d="M28 60 C28 84 44 94 64 94 C84 94 100 84 100 60" fill="none" ${o(6)}/>
    <path d="M64 94 L64 112 M44 114 L84 114" ${o(6)}/>
    <circle cx="96" cy="22" r="6" fill="${SH}"/>`,

  mobile_phone: `
    <rect x="34" y="8" width="60" height="112" rx="12" fill="${SU}" ${o()}/>
    <rect x="40" y="20" width="48" height="84" rx="4" fill="${SO}"/>
    <rect x="46" y="28" width="36" height="16" rx="4" fill="${WH}"/>
    ${jp('こんにちは', 64, 40, 7, SU)}
    <rect x="46" y="50" width="26" height="12" rx="4" fill="${SK}"/><rect x="56" y="68" width="26" height="12" rx="4" fill="${WH}"/>
    <rect x="56" y="110" width="16" height="4" rx="2" fill="${GR}"/>`,

  money_bag: `
    <path d="M46 34 C34 52 18 66 18 88 C18 108 36 116 64 116 C92 116 110 108 110 88 C110 66 94 52 82 34 Z" fill="${WAd}" ${o()}/>
    <path d="M42 18 C50 26 78 26 86 18 L80 34 L48 34 Z" fill="${WAd}" ${o()}/>
    <path d="M44 34 L84 34" stroke="${SH}" stroke-width="7" stroke-linecap="round"/>
    ${jp('円', 64, 98, 38, KId)}`,

  moon_viewing_ceremony: `
    <rect x="0" y="0" width="128" height="128" rx="24" fill="${AId}"/>
    <circle cx="80" cy="44" r="26" fill="${KI}"/>
    <path d="M22 48 C24 60 26 74 26 110 M34 40 C34 56 32 70 34 110" fill="none" stroke="${WAd}" stroke-width="4" stroke-linecap="round"/>
    <path d="M18 46 C22 40 28 40 26 50 M30 38 C34 32 40 34 36 44" fill="${WA}"/>
    <path d="M58 112 L98 112 L92 104 L64 104 Z" fill="${WO}" ${o(3)}/>
    <circle cx="70" cy="96" r="7" fill="${WH}" ${o(2.5)}/><circle cx="86" cy="96" r="7" fill="${WH}" ${o(2.5)}/><circle cx="78" cy="84" r="7" fill="${WH}" ${o(2.5)}/>`,

  mount_fuji: `
    <rect x="0" y="0" width="128" height="128" rx="24" fill="${SO}"/>
    <circle cx="96" cy="32" r="14" fill="${SH}"/>
    <path d="M4 108 L46 40 C52 32 76 32 82 40 L124 108 Z" fill="${AI}" ${o()}/>
    <path d="M46 40 C52 32 76 32 82 40 L94 58 C88 54 84 62 78 56 C72 64 66 56 62 62 C56 56 50 64 46 58 C40 64 38 56 34 60 Z" fill="${WH}"/>
    <path d="M0 108 L128 108 L128 104 C128 118 118 128 104 128 L24 128 C10 128 0 118 0 104 Z" fill="${AId}"/>`,

  musical_note: `
    <path d="M50 96 L50 28 L106 16 L106 82" fill="none" stroke="${SU}" stroke-width="12" stroke-linejoin="round" stroke-linecap="round"/>
    <path d="M50 96 L50 28 L106 16 L106 82" fill="none" stroke="${WAd}" stroke-width="5" stroke-linejoin="round" stroke-linecap="round"/>
    <path d="M52 30 L104 19 L104 33 L52 44 Z" fill="${AI}" ${o(3)}/>
    <ellipse cx="38" cy="98" rx="16" ry="12" fill="${SH}" ${o()} transform="rotate(-20 38 98)"/>
    <ellipse cx="94" cy="84" rx="16" ry="12" fill="${SH}" ${o()} transform="rotate(-20 94 84)"/>`,

  name_badge: `
    <path d="M18 30 L110 30 L110 98 C110 108 102 114 92 114 L36 114 C26 114 18 108 18 98 Z" fill="${WH}" ${o()}/>
    <path d="M18 30 L110 30 L110 52 L18 52 Z" fill="${SH}" ${o()}/>
    ${jp('名前', 64, 92, 28, SU)}
    <rect x="54" y="18" width="20" height="16" rx="3" fill="${GR}" ${o(3)}/>`,

  office_building: `
    <rect x="24" y="12" width="80" height="104" fill="${SO}" ${o()}/>
    ${[22, 40, 58, 76].map(y => [34, 58, 82].map(x => `<rect x="${x - 2}" y="${y}" width="16" height="12" fill="${WH}" ${o(2.5)}/>`).join('')).join('')}
    <rect x="52" y="94" width="24" height="22" fill="${AI}" ${o(3)}/><path d="M12 116 L116 116" ${o(5)}/>`,
};
