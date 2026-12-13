// Иконки Hibi, часть 2. viewBox 0 0 128 128, японская палитра, тушевый контур.
const { SH, SHd, SK, SKd, AI, AId, SO, MA, MAd, KI, KId, WA, WAd, SU, WO, WOd, GR, GRd, WH } = require('./palette');
const o = (w = 4, c = SU) => `stroke="${c}" stroke-width="${w}" stroke-linejoin="round" stroke-linecap="round"`;
const jp = (t, x, y, size, fill = SU, extra = '', fam = 'Noto Serif JP') => `<text x="${x}" y="${y}" font-family="${fam}" font-size="${size}" font-weight="bold" text-anchor="middle" fill="${fill}" ${extra}>${t}</text>`;
const face = (cx, cy, r = 1) => `<circle cx="${cx - 9 * r}" cy="${cy}" r="${3.2 * r}" fill="${SU}"/><circle cx="${cx + 9 * r}" cy="${cy}" r="${3.2 * r}" fill="${SU}"/>
  <path d="M${cx - 5 * r} ${cy + 7 * r} C${cx - 2 * r} ${cy + 11 * r} ${cx + 2 * r} ${cy + 11 * r} ${cx + 5 * r} ${cy + 7 * r}" fill="none" ${o(3 * r)}/>
  <ellipse cx="${cx - 15 * r}" cy="${cy + 7 * r}" rx="${4 * r}" ry="${2.5 * r}" fill="${SK}"/><ellipse cx="${cx + 15 * r}" cy="${cy + 7 * r}" rx="${4 * r}" ry="${2.5 * r}" fill="${SK}"/>`;

module.exports = {
  open_book: `
    <path d="M64 30 C48 20 26 20 10 26 L10 104 C26 98 48 98 64 108 Z" fill="${WA}" ${o()}/>
    <path d="M64 30 C80 20 102 20 118 26 L118 104 C102 98 80 98 64 108 Z" fill="${WH}" ${o()}/>
    <path d="M22 42 C34 38 46 38 54 42 M22 56 C34 52 46 52 54 56 M22 70 C34 66 46 66 54 70" fill="none" ${o(3)} opacity="0.5"/>
    ${jp('読', 92, 80, 36, SH)}`,

  party_popper: `
    <path d="M18 112 L44 46 L82 84 Z" fill="${KI}" ${o()}/>
    <path d="M30 82 L50 98 M37 64 L66 90" stroke="${SH}" stroke-width="6"/>
    <path d="M64 40 C70 28 84 30 86 18" fill="none" stroke="${SK}" stroke-width="5" stroke-linecap="round"/>
    <path d="M88 64 C100 58 106 70 118 62" fill="none" stroke="${AI}" stroke-width="5" stroke-linecap="round"/>
    <circle cx="98" cy="34" r="5" fill="${MA}"/><circle cx="110" cy="44" r="4" fill="${SH}"/><circle cx="74" cy="18" r="4" fill="${AI}"/>
    <rect x="100" y="84" width="8" height="8" fill="${KI}" transform="rotate(30 104 88)"/><rect x="58" y="52" width="7" height="7" fill="${SK}" transform="rotate(20 61 55)"/>`,

  pen: `
    <path d="M24 104 L30 82 L92 20 L108 36 L46 98 Z" fill="${AI}" ${o()}/>
    <path d="M82 30 L98 46" ${o(3)}/><path d="M24 104 L30 82 L46 98 Z" fill="${WA}" ${o()}/>
    <path d="M24 104 L28 92 L36 100 Z" fill="${SU}"/><path d="M92 20 L108 36 L114 30 C118 26 104 12 98 14 Z" fill="${SH}" ${o()}/>`,

  pill: `
    <g transform="rotate(-40 64 64)"><rect x="22" y="44" width="84" height="40" rx="20" fill="${WH}" ${o()}/>
    <path d="M64 44 L42 44 C31 44 22 53 22 64 C22 75 31 84 42 84 L64 84 Z" fill="${SH}" ${o()}/>
    <path d="M36 54 C34 56 32 60 32 64" fill="none" stroke="${WH}" stroke-width="4" stroke-linecap="round"/></g>`,

  post_office: `
    <rect x="16" y="44" width="96" height="70" fill="${WA}" ${o()}/>
    <path d="M10 46 L64 18 L118 46 Z" fill="${SH}" ${o()}/>
    <rect x="32" y="60" width="64" height="40" rx="4" fill="${WH}" ${o()}/>
    <path d="M32 62 L64 84 L96 62" fill="none" ${o()}/>
    ${jp('〒', 64, 44, 22, WA, '', 'Noto Sans JP')}`,

  puzzle_piece: `
    <path d="M20 36 L50 36 C46 24 54 16 62 16 C70 16 78 24 74 36 L104 36 L104 64 C116 60 122 68 122 76 C122 84 116 92 104 88 L104 112 L20 112 L20 86 C30 90 38 84 38 76 C38 68 30 62 20 66 Z" fill="${MA}" ${o()}/>
    <path d="M30 48 C34 44 40 42 46 44" fill="none" stroke="${WH}" stroke-width="4" stroke-linecap="round" opacity="0.7"/>`,

  radio: `
    <path d="M30 40 L98 14" ${o(5)}/><circle cx="98" cy="14" r="5" fill="${SH}" ${o(3)}/>
    <rect x="10" y="40" width="108" height="72" rx="14" fill="${SH}" ${o()}/>
    <circle cx="42" cy="76" r="22" fill="${WA}" ${o()}/>
    ${[0, 1, 2].map(i => `<circle cx="42" cy="76" r="${6 + i * 6}" fill="none" stroke="${SHd}" stroke-width="2.5"/>`).join('')}
    <rect x="74" y="56" width="32" height="16" rx="4" fill="${KI}" ${o(3)}/><circle cx="82" cy="92" r="6" fill="${WA}" ${o(3)}/><circle cx="100" cy="92" r="6" fill="${WA}" ${o(3)}/>`,

  red_paper_lantern: `
    <path d="M64 6 L64 18" ${o(4)}/>
    <rect x="40" y="16" width="48" height="12" rx="3" fill="${SU}"/><rect x="40" y="102" width="48" height="12" rx="3" fill="${SU}"/>
    <path d="M42 28 C14 40 14 90 42 102 L86 102 C114 90 114 40 86 28 Z" fill="${SH}" ${o()}/>
    <path d="M30 46 L98 46 M24 64 L104 64 M30 84 L98 84" stroke="${SHd}" stroke-width="3"/>
    ${jp('祭', 64, 78, 30, WA)}
    <path d="M56 114 L54 124 M64 114 L64 124 M72 114 L74 124" ${o(3, KI)}/>`,

  red_question_mark: `
    <circle cx="64" cy="64" r="54" fill="${WA}" ${o()}/>
    ${jp('？', 66, 96, 80, SH, '', 'Noto Sans JP')}`,

  rice_ball: `
    <path d="M64 12 C80 12 118 76 112 96 C108 110 92 114 64 114 C36 114 20 110 16 96 C10 76 48 12 64 12 Z" fill="${WH}" ${o()}/>
    <path d="M34 82 L94 82 L98 114 C86 116 42 116 30 114 Z" fill="${SU}"/>
    <path d="M44 88 L84 88" stroke="#2E3B2A" stroke-width="3"/>
    ${face(64, 56, 0.9)}`,

  rocket: `
    <path d="M64 8 C88 24 94 58 86 90 L42 90 C34 58 40 24 64 8 Z" fill="${WH}" ${o()}/>
    <path d="M64 8 C76 16 84 28 87 40 L41 40 C44 28 52 16 64 8 Z" fill="${SH}" ${o()}/>
    <circle cx="64" cy="58" r="11" fill="${SO}" ${o()}/>
    <path d="M42 72 L24 96 L44 92 Z M86 72 L104 96 L84 92 Z" fill="${SH}" ${o()}/>
    <path d="M52 92 C52 106 58 114 64 120 C70 114 76 106 76 92 Z" fill="${KI}" ${o(3)}/>`,

  round_pushpin: `
    <path d="M64 120 L60 64 L68 64 Z" fill="${GR}" ${o(3)}/>
    <circle cx="64" cy="44" r="30" fill="${SH}" ${o()}/>
    <circle cx="54" cy="34" r="8" fill="${WH}" opacity="0.7"/>`,

  school: `
    <rect x="12" y="52" width="104" height="62" fill="${WA}" ${o()}/>
    <rect x="46" y="22" width="36" height="92" fill="${WAd}" ${o()}/>
    <circle cx="64" cy="40" r="10" fill="${WH}" ${o(3)}/><path d="M64 34 L64 40 L69 43" ${o(2.5)}/>
    ${[64, 86].map(y => [20, 32, 90, 102].map(x => `<rect x="${x}" y="${y}" width="8" height="12" fill="${SO}" ${o(2)}/>`).join('')).join('')}
    <rect x="54" y="88" width="20" height="26" fill="${MA}" ${o(3)}/>
    <path d="M6 114 L122 114" ${o(5)}/>`,

  scroll: `
    <rect x="30" y="16" width="68" height="96" fill="${WA}" ${o()}/>
    <rect x="22" y="8" width="84" height="12" rx="6" fill="${WO}" ${o()}/><rect x="22" y="108" width="84" height="12" rx="6" fill="${WO}" ${o()}/>
    ${jp('日', 64, 58, 30, SU)}${jp('々', 64, 96, 30, SU)}
    <rect x="76" y="84" width="14" height="14" rx="2" fill="${SH}"/>`,

  shinto_shrine: `
    <path d="M6 26 C40 34 88 34 122 26 L118 40 C86 44 42 44 10 40 Z" fill="${SH}" ${o()}/>
    <rect x="18" y="52" width="92" height="10" fill="${SH}" ${o()}/>
    <rect x="28" y="40" width="12" height="78" fill="${SH}" ${o()}/><rect x="88" y="40" width="12" height="78" fill="${SH}" ${o()}/>
    <rect x="56" y="42" width="16" height="12" fill="${SU}"/>
    <path d="M6 26 C40 34 88 34 122 26" fill="none" stroke="${SU}" stroke-width="7"/>`,

  shortcake: `
    <path d="M14 70 L104 44 L114 82 L24 108 Z" fill="${WA}" ${o()}/>
    <path d="M14 70 L104 44 L106 56 L16 82 Z" fill="${WH}" ${o()}/>
    <path d="M20 88 L108 62" stroke="${SK}" stroke-width="6"/>
    <path d="M58 52 C58 36 76 34 78 46 Z" fill="${WH}" ${o(3)}/>
    <path d="M64 40 C60 26 78 22 80 34 C82 42 72 46 64 40 Z" fill="${SH}" ${o(3)}/><path d="M70 26 L74 20" ${o(3, MAd)}/>`,

  smiling_face_with_hearts: `
    <circle cx="64" cy="66" r="48" fill="${KI}" ${o()}/>
    <path d="M42 60 C46 52 54 52 58 60 M70 60 C74 52 82 52 86 60" fill="none" ${o(4)}/>
    <path d="M46 78 C54 92 74 92 82 78 Z" fill="${SHd}" ${o(3)}/>
    <ellipse cx="36" cy="76" rx="7" ry="4" fill="${SKd}"/><ellipse cx="92" cy="76" rx="7" ry="4" fill="${SKd}"/>
    ${[[20, 26, -20], [106, 22, 15], [112, 96, 25]].map(([x, y, r]) => `<path d="M${x} ${y + 8} C${x - 12} ${y} ${x - 8} ${y - 10} ${x} ${y - 4} C${x + 8} ${y - 10} ${x + 12} ${y} ${x} ${y + 8} Z" fill="${SH}" ${o(3)} transform="rotate(${r} ${x} ${y})"/>`).join('')}`,

  sparkles: `
    <path d="M56 14 C60 44 70 54 100 58 C70 62 60 72 56 102 C52 72 42 62 12 58 C42 54 52 44 56 14 Z" fill="${KI}" ${o()}/>
    <path d="M100 76 C102 90 106 94 120 96 C106 98 102 102 100 116 C98 102 94 98 80 96 C94 94 98 90 100 76 Z" fill="${SK}" ${o(3)}/>
    <path d="M98 10 C99 20 102 23 112 24 C102 25 99 28 98 38 C97 28 94 25 84 24 C94 23 97 20 98 10 Z" fill="${WH}" ${o(3)}/>`,

  speaking_head: `
    <path d="M70 118 L70 100 C46 104 30 96 28 76 L18 70 L28 60 C26 30 46 14 70 14 C94 14 108 30 108 52 C108 74 96 86 90 92 L92 118 Z" fill="${AI}" ${o()}/>
    <circle cx="58" cy="48" r="5" fill="${WH}"/>
    <path d="M114 64 C120 72 120 84 114 92 M104 72 C108 76 108 82 104 86" fill="none" ${o(5, SH)}/>`,

  speech_balloon: `
    <path d="M20 22 L108 22 C114 22 118 26 118 32 L118 78 C118 84 114 88 108 88 L54 88 L30 110 L34 88 L20 88 C14 88 10 84 10 78 L10 32 C10 26 14 22 20 22 Z" fill="${WH}" ${o()}/>
    ${jp('あ', 44, 70, 34, SH)}${jp('…', 86, 66, 28, SU)}`,

  spiral_calendar: `
    <rect x="16" y="24" width="96" height="92" rx="8" fill="${WA}" ${o()}/>
    <path d="M16 46 L112 46" ${o()}/>
    ${[30, 46, 62, 78, 94].map(x => `<rect x="${x - 3}" y="14" width="6" height="18" rx="3" fill="${GR}" ${o(2.5)}/>`).join('')}
    ${[[0, 0], [1, 0], [2, 0], [3, 0], [0, 1], [1, 1], [2, 1], [3, 1], [0, 2], [1, 2]].map(([c, r]) => `<rect x="${26 + c * 22}" y="${56 + r * 18}" width="14" height="11" rx="2" fill="${c === 1 && r === 1 ? SH : WAd}"/>`).join('')}`,

  station: `
    <path d="M8 40 L64 18 L120 40 Z" fill="${AI}" ${o()}/>
    <rect x="16" y="40" width="96" height="74" fill="${WA}" ${o()}/>
    <rect x="30" y="50" width="68" height="18" rx="3" fill="${WH}" ${o(3)}/>${jp('駅', 64, 66, 15, SU)}
    <rect x="28" y="78" width="30" height="36" fill="${SO}" ${o(3)}/><rect x="70" y="78" width="30" height="36" fill="${SO}" ${o(3)}/>`,

  stethoscope: `
    <path d="M34 14 L34 50 C34 70 70 70 70 50 L70 14" fill="none" ${o(7)}/>
    <path d="M52 66 L52 88 C52 108 92 108 92 88 L92 76" fill="none" ${o(7)}/>
    <circle cx="92" cy="66" r="14" fill="${GR}" ${o()}/><circle cx="92" cy="66" r="6" fill="${SO}"/>
    <rect x="28" y="10" width="12" height="8" rx="3" fill="${SH}"/><rect x="64" y="10" width="12" height="8" rx="3" fill="${SH}"/>`,

  stopwatch: `
    <rect x="54" y="8" width="20" height="12" rx="3" fill="${GR}" ${o()}/>
    <path d="M96 30 L104 22" ${o(6)}/>
    <circle cx="64" cy="72" r="46" fill="${SH}" ${o()}/><circle cx="64" cy="72" r="36" fill="${WA}" ${o(3)}/>
    <path d="M64 72 L64 44" ${o(5)}/><path d="M64 72 L64 44 A28 28 0 0 1 90 64 Z" fill="${SK}" opacity="0.6"/><circle cx="64" cy="72" r="4" fill="${SU}"/>`,

  sun_with_face: (() => {
    let r = '';
    for (let i = 0; i < 12; i++) r += `<path d="M64 6 L70 22 L58 22 Z" fill="${SH}" transform="rotate(${i * 30} 64 64)"/>`;
    return r + `<circle cx="64" cy="64" r="38" fill="${KI}" ${o()}/>` + face(64, 62, 1.2);
  })(),

  sunrise: `
    <rect x="4" y="4" width="120" height="120" rx="24" fill="${SK}"/>
    <circle cx="64" cy="78" r="30" fill="${SH}"/>
    ${[0, 1, 2, 3, 4].map(i => `<path d="M64 78 L${64 + Math.cos(Math.PI + i * Math.PI / 4) * 58} ${78 + Math.sin(Math.PI + i * Math.PI / 4) * 58}" stroke="${SH}" stroke-width="5" stroke-linecap="round" opacity="0.6"/>`).join('')}
    <path d="M4 82 L124 82 L124 100 C124 113 113 124 100 124 L28 124 C15 124 4 113 4 100 Z" fill="${AI}"/>
    <path d="M14 94 C26 88 36 100 48 94 C60 88 70 100 82 94 C94 88 104 100 116 94" fill="none" stroke="${SO}" stroke-width="4" stroke-linecap="round"/>`,

  sushi: `
    <ellipse cx="64" cy="94" rx="50" ry="14" fill="${GRd}" opacity="0.4"/>
    <path d="M20 70 C20 56 108 56 108 70 L108 90 C108 102 20 102 20 90 Z" fill="${WH}" ${o()}/>
    <path d="M14 66 C14 44 114 40 114 64 C114 74 14 78 14 66 Z" fill="#F08A5D" ${o()}/>
    <path d="M30 56 L40 70 M50 52 L60 68 M72 50 L82 66 M92 52 L100 64" stroke="${WH}" stroke-width="4" stroke-linecap="round" opacity="0.8"/>
    <rect x="56" y="58" width="16" height="40" fill="${SU}"/>`,

  taxi: `
    <rect x="50" y="18" width="28" height="12" rx="3" fill="${KI}" ${o(3)}/>
    <path d="M28 54 L40 30 L88 30 L100 54 Z" fill="${SO}" ${o()}/>
    <path d="M64 30 L64 54" ${o(3)}/>
    <rect x="10" y="52" width="108" height="40" rx="12" fill="${KI}" ${o()}/>
    <path d="M10 68 L118 68" stroke="${SU}" stroke-width="3" stroke-dasharray="8 6"/>
    <circle cx="36" cy="94" r="12" fill="${SU}"/><circle cx="92" cy="94" r="12" fill="${SU}"/><circle cx="36" cy="94" r="5" fill="${GR}"/><circle cx="92" cy="94" r="5" fill="${GR}"/>
    <rect x="12" y="58" width="12" height="6" rx="2" fill="${WH}"/><rect x="104" y="58" width="12" height="6" rx="2" fill="${SH}"/>`,

  teacup_without_handle: `
    <path d="M46 14 C40 24 54 28 48 38 M70 14 C64 24 78 28 72 38" fill="none" stroke="${GR}" stroke-width="5" stroke-linecap="round"/>
    <path d="M18 48 L110 48 C110 84 92 110 64 110 C36 110 18 84 18 48 Z" fill="${MA}" ${o()}/>
    <ellipse cx="64" cy="48" rx="46" ry="8" fill="${MAd}" ${o(3)}/>
    <path d="M30 70 C40 76 52 66 64 72 C76 78 88 68 98 72" fill="none" stroke="${WA}" stroke-width="4" stroke-linecap="round"/>
    <rect x="50" y="108" width="28" height="8" rx="3" fill="${MAd}" ${o(3)}/>`,

  thought_balloon: `
    <path d="M30 74 C12 74 10 52 24 46 C20 26 44 18 54 28 C62 12 92 14 96 32 C114 30 122 54 106 64 C110 80 90 88 80 80 C72 90 44 92 30 74 Z" fill="${WH}" ${o()}/>
    <circle cx="34" cy="96" r="8" fill="${WH}" ${o(3)}/><circle cx="20" cy="112" r="5" fill="${WH}" ${o(3)}/>
    ${jp('？', 66, 70, 34, AI, '', 'Noto Sans JP')}`,

  tokyo_tower: `
    <path d="M64 6 L64 22" ${o(4)}/>
    <path d="M56 22 L72 22 L96 120 L32 120 Z" fill="${SH}" ${o()}/>
    <path d="M46 62 L82 62 M38 92 L90 92" ${o(5)}/>
    <path d="M58 30 L70 30 M52 44 L76 44" stroke="${WH}" stroke-width="5"/>
    <path d="M50 120 C50 104 78 104 78 120 Z" fill="${WA}" ${o(3)}/>
    <path d="M44 76 L84 76" stroke="${WH}" stroke-width="5"/>`,

  tomato: `
    <circle cx="64" cy="72" r="46" fill="${SH}" ${o()}/>
    <path d="M64 28 L54 18 L64 24 L72 12 L72 26 L88 22 L74 32 L84 42 L66 36 L58 46 L58 34 L42 38 L54 30 Z" fill="${MA}" ${o(3)}/>
    <ellipse cx="44" cy="58" rx="8" ry="12" fill="${WH}" opacity="0.4" transform="rotate(30 44 58)"/>`,

  trophy: `
    <path d="M34 26 C12 26 14 60 40 60 M94 26 C116 26 114 60 88 60" fill="none" ${o(6)}/>
    <path d="M30 16 L98 16 L94 50 C92 68 80 76 64 76 C48 76 36 68 34 50 Z" fill="${KI}" ${o()}/>
    <rect x="56" y="76" width="16" height="16" fill="${KId}" ${o(3)}/>
    <rect x="38" y="92" width="52" height="22" rx="4" fill="${WO}" ${o()}/>
    ${jp('一', 64, 50, 26, SH)}`,

  tshirt: `
    <path d="M40 14 L20 24 L6 50 L26 60 L32 50 L32 116 L96 116 L96 50 L102 60 L122 50 L108 24 L88 14 C84 26 44 26 40 14 Z" fill="${AI}" ${o()}/>
    ${jp('日', 64, 90, 34, WA)}`,

  umbrella_with_rain_drops: `
    <path d="M64 56 L64 106 C64 116 50 116 50 106" fill="none" ${o(5)}/>
    <path d="M10 58 C14 28 38 12 64 12 C90 12 114 28 118 58 C110 52 100 52 92 58 C84 52 72 52 64 58 C56 52 44 52 36 58 C28 52 18 52 10 58 Z" fill="${SH}" ${o()}/>
    <path d="M64 12 C52 22 44 40 36 58 M64 12 C76 22 84 40 92 58" fill="none" ${o(3)}/>
    <path d="M18 82 L14 92 M100 76 L96 86 M110 96 L106 106 M28 102 L24 112" stroke="${SO}" stroke-width="5" stroke-linecap="round"/>`,

  video_game: `
    <path d="M30 38 L98 38 C114 38 122 54 122 76 C122 96 112 104 102 98 L86 84 L42 84 L26 98 C16 104 6 96 6 76 C6 54 14 38 30 38 Z" fill="${GR}" ${o()}/>
    <path d="M28 54 L28 74 M18 64 L38 64" stroke="${SU}" stroke-width="7" stroke-linecap="round"/>
    <circle cx="90" cy="56" r="6" fill="${SH}"/><circle cx="102" cy="66" r="6" fill="${KI}"/><circle cx="90" cy="76" r="6" fill="${MA}"/><circle cx="78" cy="66" r="6" fill="${AI}"/>`,

  world_map: `
    <path d="M8 26 L44 14 L84 26 L120 14 L120 102 L84 114 L44 102 L8 114 Z" fill="${SO}" ${o()}/>
    <path d="M44 14 L44 102 M84 26 L84 114" ${o(3)} opacity="0.6"/>
    <path d="M18 40 C30 34 38 44 34 54 C30 64 20 60 18 52 Z M54 38 C66 32 76 40 72 52 C68 70 60 80 56 92 C50 76 48 56 54 38 Z M92 44 C104 40 112 52 106 62 C100 72 92 66 92 58 Z" fill="${MA}" ${o(3)}/>
    <circle cx="104" cy="52" r="4" fill="${SH}"/>`,

  wrapped_gift: `
    <rect x="14" y="48" width="100" height="66" rx="6" fill="${SK}" ${o()}/>
    <rect x="8" y="36" width="112" height="22" rx="5" fill="${SKd}" ${o()}/>
    <rect x="56" y="36" width="16" height="78" fill="${SH}" ${o(3)}/>
    <path d="M64 36 C50 14 28 20 36 32 C40 38 54 38 64 36 C74 38 88 38 92 32 C100 20 78 14 64 36 Z" fill="${SH}" ${o()}/>
    <path d="M14 82 L114 82" stroke="${WA}" stroke-width="3" opacity="0.5" stroke-dasharray="4 6"/>`,

  writing_hand: `
    <rect x="12" y="30" width="76" height="88" rx="4" fill="${WA}" ${o()} transform="rotate(-6 50 74)"/>
    ${jp('書', 48, 96, 46, SU, 'transform="rotate(-6 50 74)"')}
    <path d="M118 10 L74 72" stroke="${SU}" stroke-width="14" stroke-linecap="round"/>
    <path d="M118 10 L80 64" stroke="${WO}" stroke-width="7" stroke-linecap="round"/>
    <path d="M104 26 L112 32" stroke="${SH}" stroke-width="5"/>
    <path d="M76 66 C70 72 64 82 62 92 C70 88 80 80 84 72 Z" fill="${SU}" ${o(3)}/>`,
};
